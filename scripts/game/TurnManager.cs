using Godot;
using System;
using System.Collections.Generic;

public partial class TurnManager : Node
{
	private const int FirstCardDrawPityRound = 2;
	internal const int SecondCardDrawPityRound = 3;
	private const int FirstCardDrawPityMultiplier = 2;
	private const int SecondCardDrawPityMultiplier = 3;

	public event Action<int> TurnStarted;
	public event Action<int> EndTurnRequested;
	public event Action<PlantType, HexCoord> PlantPlaced;
	public event Action<WaterPhaseResult> WaterPhaseResolved;
	public event Action<SpreadPhaseResult> SpreadPhaseResolved;
	public event Action<GrowthPhaseResult> GrowthPhaseResolved;
	public event Action<EventPhaseResult> EventPhaseResolved;
	public event Action<GameEventType> EventActivated;
	public event Action<RoundStatisticsEntry> RoundFullyResolved;
	public event Action<GameState> GameEnded;

	[Export] public GameConfig Config;

	[ExportGroup("Developer Testing")]
	[Export] public WaterManagementMode WaterManagement =
		WaterManagementMode.CurrentAllPlants;

	public GameState State { get; private set; }
	public bool CanDiscardHand =>
		State != null &&
		!State.IsGameOver &&
		State.CurrentRound >= Config.HandDiscardAvailableFromRound &&
		State.HandCards.Count > 0;

	public bool CanUseShovel =>
		State != null &&
		!State.IsGameOver &&
		_placedCardsThisTurn.Count > 0;

	private readonly RandomNumberGenerator _rng = new();
	private readonly WaterPhase _waterPhase = new();
	private readonly SpreadPhase _spreadPhase = new();
	private readonly GrowthPhase _growthPhase = new();
	private readonly EventPhase _eventPhase = new();
	private readonly Dictionary<HexCoord, CardData> _placedCardsThisTurn = new();

	private BoardManager _boardManager;
	private GameConfig _matchConfig;

	public override void _Ready()
	{
		// Keep per-run flags and chapter balances out of the shared .tres resource.
		_matchConfig = (GameConfig)(Config ?? GameConfig.LoadDefault()).Duplicate();
		Config = _matchConfig;
	}

	public override void _Notification(int what)
	{
		// Release the native objects owned by this match before the engine
		// unloads C#. Never dispose the inspector resource or shared plants.
		if (what != NotificationPredelete) return;
		_rng.Dispose();
		_matchConfig?.Dispose();
	}

	public void Setup(BoardManager boardManager)
	{
		_boardManager = boardManager;
		_rng.Randomize();
	}

	public void StartGame(RunPlan plan = default, ForestSave save = null)
	{
		if (_boardManager == null)
		{
			GD.PushError("TurnManager: BoardManager fehlt. Setup muss vor StartGame aufgerufen werden.");
			return;
		}

		if (!PlantDatabase.IsValid || !EventDatabase.IsValid)
		{
			GD.PushError(
				"TurnManager: Pflanzen- oder Wetterdaten sind ungültig. " +
				"Die vorherigen Fehlermeldungen nennen die betroffenen Ressourcen.");
		}

		Plan = save?.Plan ?? plan;
		if (Plan.Habitat is { } habitat)
		{
			Config.StartingWater = habitat.StartingWater;
			Config.WinWaterLimit = habitat.TargetWater;
		}
		if (Plan.IsMill)
		{
			Config.StartingWater = MillYear.Start(Plan.Rapids);
			Config.WinWaterLimit = MillYear.Capacity;
			Config.EventsUnlocked = false;
			Config.ForceRainAsFirstEvent = false;
			Config.SpreadCheckInterval = 0;
		}
		if (Plan.IsDaily)
			_rng.Seed = Plan.Seed;
		State = new GameState(Config);
		if (Plan.IsMill)
			State.Mill = new MillYear(State, Plan.Rapids, save?.Gate ?? Sluice.Store);
		if (save != null)
		{
			Restore(save);
			return;
		}
		InitializeCardDrawMissedRounds();
		DrawConfiguredStartingCards();
		StartTurn();
	}

	public void ResetProgressStateForNewGame()
	{
		Config.EventsUnlocked = false;
		Config.ForceRainAsFirstEvent = true;
		Config.HasTriggeredFirstTutorialEvent = false;
	}

	public void StartTurn()
	{
		if (State == null)
			return;

		State.CardsPlayedThisTurn = 0;
		_placedCardsThisTurn.Clear();
		_placements.Clear();
		_handIndices.Clear();

		GD.Print("----------------------------------------");
		GD.Print($"Round {State.CurrentRound} started.");
		PrintState();

		TurnStarted?.Invoke(State.CurrentRound);
	}

	public bool ContinueAfterVictory()
	{
		if (State == null || _boardManager == null || !State.HasWon ||
			State.HasLost || State.IsContinuingAfterVictory)
		{
			return false;
		}

		State.IsContinuingAfterVictory = true;
		State.HasWon = false;
		DrawCardsUntilTargetHandSize(updateMissedRounds: true);
		State.CurrentRound++;
		StartTurn();
		return true;
	}

	public void EndTurn()
	{
		if (State == null || State.IsGameOver || _boardManager == null)
			return;

		int resolvedRound = State.CurrentRound;
		TurnPhaseContext context = CreatePhaseContext();

		EndTurnRequested?.Invoke(resolvedRound);

		var weather = State.ActiveEvents.Count == 0 ? GameEventType.None : State.ActiveEvents[0].Definition.Type;
		WaterPhaseResult waterResult = _waterPhase.Resolve(
			context,
			resolvedRound,
			WaterManagement);
		WaterPhaseResolved?.Invoke(waterResult);

		SpreadPhaseResult spreadResult = _spreadPhase.Resolve(context, resolvedRound);
		SpreadPhaseResolved?.Invoke(spreadResult);

		GrowthPhaseResult growthResult = _growthPhase.Resolve(
			context,
			resolvedRound,
			GetSpreadTargetCoords(spreadResult));
		GrowthPhaseResolved?.Invoke(growthResult);

		EventPhaseResult eventResult = _eventPhase.Resolve(context, resolvedRound);
		if (eventResult.ActivatedEvent.HasValue)
		{
			EventActivated?.Invoke(eventResult.ActivatedEvent.Value);
		}
		EventPhaseResolved?.Invoke(eventResult);

		_boardManager.RecalculateLightLevels();
		CheckHabitat();
		State.CheckWinLose(Config, !Plan.IsMill && (Plan.Habitat == null || HabitatFound));
		State.PlantsDiedTotal += eventResult.PlantDeaths.Count;
		RoundStatisticsEntry statisticsEntry = RecordRoundStatistics(
			resolvedRound,
			eventResult.PlantDeaths.Count,
			new DayBalance(waterResult.StartingWater, waterResult.PlantWaterProduction,
				waterResult.PlantWaterConsumption, waterResult.EventWaterModifier, weather));

		if (State.Mill is { } year)
		{
			statisticsEntry.Mill = year.Settle(_boardManager.BoardData);
			if (!State.HasLost && !State.IsContinuingAfterVictory && year.Today == MillYear.Days)
			{
				State.HasWon = year.Score.Power >= year.Target;
				State.HasLost = !State.HasWon;
			}
		}

		if (State.IsGameOver)
		{
			RoundFullyResolved?.Invoke(statisticsEntry);
			GameEnded?.Invoke(State);
			PrintGameOver();
			return;
		}

		DrawCardsUntilTargetHandSize(updateMissedRounds: true);
		State.CurrentRound++;
		RoundFullyResolved?.Invoke(statisticsEntry);
		StartTurn();
	}

	public bool TryPlayCardOnTile(CardData card, HexTileData tile, out string errorMessage)
	{
		errorMessage = "";

		if (State == null)
		{
			errorMessage = "GameState missing. Call StartGame first.";
			GD.PrintErr(errorMessage);
			return false;
		}

		if (State.IsGameOver)
		{
			errorMessage = "Game is already over.";
			return false;
		}

		if (card == null)
		{
			errorMessage = "Card is null.";
			GD.PrintErr(errorMessage);
			return false;
		}

		if (card.CardType != CardType.Plant)
		{
			errorMessage = "Only plant cards can be played on tiles.";
			return false;
		}

		if (!State.HandCards.Contains(card))
		{
			errorMessage = "Card is not in the current hand.";
			return false;
		}

		if (tile == null)
		{
			errorMessage = "Tile is null.";
			GD.PrintErr(errorMessage);
			return false;
		}

		if (State.CardsPlayedThisTurn >= Config.CardsPerTurnLimit)
		{
			errorMessage = "Card limit for this turn reached.";
			return false;
		}

		PlantDefinition plantDefinition = PlantDatabase.Get(card.PlantType);
		if (plantDefinition == null)
		{
			errorMessage = $"Plant definition is missing for {card.PlantType}.";
			GD.PrintErr(errorMessage);
			return false;
		}

		if (!tile.CanPlacePlant(plantDefinition))
		{
			errorMessage =
				$"Cannot place {plantDefinition.DisplayName} on {tile.Coord}. Light: {tile.LightLevel}";
			return false;
		}

		PlantInstance plantInstance = new PlantInstance(
			plantDefinition,
			wasCreatedBySpread: false);

		State.CardsPlayedThisTurn++;
		State.CardsPlayedTotal++;
		tile.PlacePlant(plantInstance);

		_boardManager.GetTileView(tile.Coord)?.UpdateVisualState();
		_boardManager.RecalculateLightLevels();
		_handIndices[tile.Coord] = State.HandCards.IndexOf(card);
		_placements.Add(tile.Coord);
		State.HandCards.Remove(card);
		_placedCardsThisTurn[tile.Coord] = card;

		PlantPlaced?.Invoke(card.PlantType, tile.Coord);
		return true;
	}

	public bool CanRemoveYoungPlant(HexTileData tile)
	{
		return State != null &&
			!State.IsGameOver &&
			tile?.Plant != null &&
			_placedCardsThisTurn.ContainsKey(tile.Coord);
	}

	public bool TryRemoveYoungPlant(HexTileData tile, out string errorMessage)
	{
		errorMessage = "";

		if (State == null)
		{
			errorMessage = "Das Spiel wurde noch nicht gestartet.";
			return false;
		}

		if (State.IsGameOver)
		{
			errorMessage = "Die Partie ist bereits beendet.";
			return false;
		}

		if (tile?.Plant == null)
		{
			errorMessage = "Auf diesem Feld steht keine lebende Pflanze.";
			return false;
		}

		if (!_placedCardsThisTurn.TryGetValue(tile.Coord, out CardData playedCard))
		{
			errorMessage = "Diese Pflanze wurde nicht in dieser Runde gesetzt.";
			return false;
		}

		tile.RemovePlant();
		_placedCardsThisTurn.Remove(tile.Coord);
		// Each stored index belongs to the hand at the time the card was played.
		// Rebase later placements when the shovel undoes one out of order.
		int insertion = _handIndices[tile.Coord];
		int placement = _placements.IndexOf(tile.Coord);
		for (int i = placement + 1; i < _placements.Count; i++)
		{
			HexCoord later = _placements[i];
			if (_handIndices[later] < insertion)
				insertion--;
			else
				_handIndices[later]++;
		}
		State.HandCards.Insert(Math.Min(insertion, State.HandCards.Count), playedCard);
		_placements.RemoveAt(placement);
		_handIndices.Remove(tile.Coord);
		State.CardsPlayedThisTurn = Mathf.Max(State.CardsPlayedThisTurn - 1, 0);
		State.CardsPlayedTotal = Mathf.Max(State.CardsPlayedTotal - 1, 0);

		_boardManager.GetTileView(tile.Coord)?.UpdateVisualState();
		_boardManager.RecalculateLightLevels();
		return true;
	}

	public bool DiscardHand()
	{
		if (!CanDiscardHand)
			return false;

		State.HandCards.Clear();
		return true;
	}

	public bool AddEvent(GameEventType eventType)
	{
		if (Plan.IsMill || State == null || State.IsGameOver || State.ActiveEvents.Count > 0)
			return false;

		EventDefinition eventDefinition = EventDatabase.Get(eventType);
		if (eventDefinition == null)
		{
			GD.PrintErr($"Event definition is missing for {eventType}.");
			return false;
		}

		State.ActiveEvents.Add(new ActiveGameEvent(eventDefinition));
		EventActivated?.Invoke(eventType);
		return true;
	}

	public CompletedGameStatisticsEntry CaptureCompletedGameStatistics()
	{
		if (State == null || _boardManager == null || !State.IsGameOver)
		{
			throw new InvalidOperationException(
				"Eine Partiestatistik kann nur nach einem Spielende erfasst werden.");
		}

		HexCoord mainTreeCoord = FindMainTreeCoord();
		return new CompletedGameStatisticsEntry
		{
			CompletedAt = DateTimeOffset.UtcNow,
			HasWon = State.HasWon,
			Chapter = Plan.Chapter,
			DailyNumber = Plan.DailyNumber,
			MillPower = State.Mill?.Score.Power ?? 0,
			Seals = State.Mill?.Score.Seals ?? 0,
			Rapids = Plan.Rapids,
			DewUsed = DewUsed,
			FinalRound = State.CurrentRound,
			FinalWater = State.Water,
			MainTreeProgress = GetMainTreeProgress(mainTreeCoord),
			LivingPlantCount = CountLivingPlants(),
			PlantsDiedTotal = State.PlantsDiedTotal,
			CardsPlayedTotal = State.CardsPlayedTotal,
			PlayTimeSeconds = State.PlayTimeSeconds
		};
	}

	public bool TryGetMainTreeCoord(out HexCoord coord)
	{
		if (_boardManager != null)
		{
			foreach (HexTileData tile in _boardManager.BoardData.Tiles.Values)
			{
				if (tile.Plant?.Definition.Type == PlantType.Oak)
				{
					coord = tile.Coord;
					return true;
				}
			}
		}

		coord = default;
		return false;
	}

	private TurnPhaseContext CreatePhaseContext()
	{
		return new TurnPhaseContext(State, _boardManager, Config, _rng);
	}

	private static HashSet<HexCoord> GetSpreadTargetCoords(
		SpreadPhaseResult spreadResult)
	{
		HashSet<HexCoord> result = new();

		foreach (PlantSpreadResult spread in spreadResult.Spreads)
		{
			result.Add(spread.TargetCoord);
		}

		return result;
	}

	private void DrawConfiguredStartingCards()
	{
		int targetHandSize = Mathf.Min(
			Config.StartingHandSize,
			Config.MaxHandSize);

		foreach (PlantDefinition plant in PlantDatabase.GetAll())
		{
			int copies = Math.Max(plant.StartingHandCopies, 0);

			for (int index = 0;
				index < copies && State.HandCards.Count < targetHandSize;
				index++)
			{
				if (WouldCompleteUniformHand(plant.Type, targetHandSize))
					continue;

				DrawCard(CardData.CreatePlantCard(plant.Type));
			}
		}

		DrawCardsUntilTargetHandSize();
	}

	private void DrawCardsUntilTargetHandSize(bool updateMissedRounds = false)
	{
		int targetHandSize = Mathf.Min(Config.StartingHandSize, Config.MaxHandSize);
		HashSet<PlantType> drawnPlantTypes = new();

		while (State.HandCards.Count < targetHandSize)
		{
			PlantType drawnPlantType = DrawRandomCard(targetHandSize);

			if (drawnPlantType == PlantType.None)
				break;

			drawnPlantTypes.Add(drawnPlantType);
		}

		if (updateMissedRounds)
			UpdateCardDrawMissedRounds(drawnPlantTypes);
	}

	private PlantType DrawRandomCard(int targetHandSize)
	{
		if (State.HandCards.Count >= Config.MaxHandSize)
			return PlantType.None;

		EnsureDrawPile(targetHandSize);
		if (State.DrawPile.Count == 0)
			return PlantType.None;

		CardData card = State.DrawPile[0];
		State.DrawPile.RemoveAt(0);
		DrawCard(card);
		return card?.PlantType ?? PlantType.None;
	}

	private void EnsureDrawPile(int targetHandSize)
	{
		if (State.DrawPile.Count > 0)
			return;

		int drawBatchSize = 1;
		for (int index = 0; index < drawBatchSize; index++)
		{
			CardData card = CardData.CreatePlantCard(
				GetRandomPlantType(targetHandSize));
			if (card != null)
				State.DrawPile.Add(card);
		}
	}

	private void DrawCard(CardData card)
	{
		if (card == null || State.HandCards.Count >= Config.MaxHandSize)
			return;

		State.HandCards.Add(card);
	}

	private PlantType GetRandomPlantType(int targetHandSize)
	{
		List<PlantDefinition> plants = PlantDatabase.GetAll();
		int totalWeight = 0;

		foreach (PlantDefinition plant in plants)
		{
			if (plant.Type is PlantType.None or PlantType.Oak ||
				WouldCompleteUniformHand(plant.Type, targetHandSize))
				continue;

			totalWeight += GetAdjustedDrawWeight(plant);
		}

		if (totalWeight <= 0)
			return GetFallbackPlantType(plants, targetHandSize);

		int selection = _rng.RandiRange(1, totalWeight);

		foreach (PlantDefinition plant in plants)
		{
			if (plant.Type is PlantType.None or PlantType.Oak ||
				WouldCompleteUniformHand(plant.Type, targetHandSize))
				continue;

			selection -= GetAdjustedDrawWeight(plant);

			if (selection <= 0)
				return plant.Type;
		}

		return GetFallbackPlantType(plants, targetHandSize);
	}

	private void InitializeCardDrawMissedRounds()
	{
		foreach (PlantDefinition plant in PlantDatabase.GetAll())
		{
			if (plant.Type is PlantType.None or PlantType.Oak)
				continue;

			State.CardDrawMissedRounds[plant.Type] = 0;
		}
	}

	private void UpdateCardDrawMissedRounds(
		HashSet<PlantType> drawnPlantTypes)
	{
		foreach (PlantDefinition plant in PlantDatabase.GetAll())
		{
			if (plant.Type is PlantType.None or PlantType.Oak)
				continue;

			if (drawnPlantTypes.Contains(plant.Type))
			{
				State.CardDrawMissedRounds[plant.Type] = 0;
				continue;
			}

			State.CardDrawMissedRounds.TryGetValue(
				plant.Type,
				out int missedRounds);
			State.CardDrawMissedRounds[plant.Type] = Math.Min(
				missedRounds + 1,
				SecondCardDrawPityRound);
		}
	}

	private int GetAdjustedDrawWeight(PlantDefinition plant)
	{
		int baseWeight = Math.Max(plant.DrawWeight, 0);
		State.CardDrawMissedRounds.TryGetValue(
			plant.Type,
			out int missedRounds);

		if (missedRounds >= SecondCardDrawPityRound)
			return baseWeight * SecondCardDrawPityMultiplier;

		if (missedRounds >= FirstCardDrawPityRound)
			return baseWeight * FirstCardDrawPityMultiplier;

		return baseWeight;
	}

	private bool WouldCompleteUniformHand(
		PlantType candidateType,
		int targetHandSize)
	{
		if (targetHandSize <= 1 ||
			State.HandCards.Count == 0 ||
			State.HandCards.Count + 1 < targetHandSize)
		{
			return false;
		}

		foreach (CardData card in State.HandCards)
		{
			if (card.CardType != CardType.Plant ||
				card.PlantType != candidateType)
			{
				return false;
			}
		}

		return true;
	}

	private PlantType GetFallbackPlantType(
		List<PlantDefinition> plants,
		int targetHandSize)
	{
		foreach (PlantDefinition plant in plants)
		{
			if (plant.Type is PlantType.None or PlantType.Oak ||
				WouldCompleteUniformHand(plant.Type, targetHandSize))
			{
				continue;
			}

			return plant.Type;
		}

		return PlantType.None;
	}

	private HexCoord FindMainTreeCoord()
	{
		foreach (HexTileData tile in _boardManager.BoardData.Tiles.Values)
		{
			if (tile.Plant?.Definition.Type == PlantType.Oak)
				return tile.Coord;
		}

		throw new InvalidOperationException(
			"Der Spielzustand enthält keine Haupteiche.");
	}

	private int CountLivingPlants()
	{
		int count = 0;
		foreach (HexTileData tile in _boardManager.BoardData.Tiles.Values)
		{
			if (tile.Plant != null)
				count++;
		}

		return count;
	}

	private int GetMainTreeProgress(HexCoord mainTreeCoord)
	{
		PlantInstance mainTree = _boardManager.GetTileData(mainTreeCoord)?.Plant;
		if (mainTree == null)
			return 0;

		return Mathf.RoundToInt(mainTree.GrowthProgress * 100.0f);
	}

	private RoundStatisticsEntry RecordRoundStatistics(
		int roundNumber,
		int plantsDiedThisRound,
		DayBalance balance)
	{
		// A resolved round can only be appended or already be the newest one.
		if (State.RoundHistory.Count > 0 && State.RoundHistory[^1].RoundNumber == roundNumber)
			return State.RoundHistory[^1];

		HexCoord mainTreeCoord = FindMainTreeCoord();
		RoundStatisticsEntry entry = new()
		{
			RoundNumber = roundNumber,
			CompletedAt = DateTimeOffset.UtcNow,
			WaterAtRoundEnd = State.Water,
			Balance = balance,
			LivingPlantCount = CountLivingPlants(),
			PlantsDiedThisRound = plantsDiedThisRound,
			DeadPlantCountTotal = State.PlantsDiedTotal,
			CardsPlayedTotal = State.CardsPlayedTotal,
			MainTreeProgress = GetMainTreeProgress(mainTreeCoord),
			PlayTimeSeconds = State.PlayTimeSeconds
		};

		State.RoundHistory.Add(entry);
		return entry;
	}

	private void PrintState()
	{
		GD.Print($"Water: {State.Water}");
		GD.Print($"Hand cards: {State.HandCards.Count}");
		GD.Print(
			$"Cards played: {State.CardsPlayedThisTurn}/{Config.CardsPerTurnLimit}");
		GD.Print($"Active events: {State.ActiveEvents.Count}");
	}

	private void PrintGameOver()
	{
		if (State.Mill is { } year)
		{
			GD.Print($"Mühlenjahr: {year.Score.Power}/{year.Target} Kraft, {State.Water} Wasser.");
			return;
		}
		if (State.HasWon)
		{
			GD.Print($"You won. Water reached {Config.WinWaterLimit}.");
		}

		if (State.HasLost)
		{
			GD.Print("You lost. Water reached 0.");
		}
	}

}
