using Godot;
using System;
using System.Linq;
using System.Text.Json;

public partial class WoodlandTests : Node
{
	private int _checks;

	private void Check(bool success, string reason)
	{
		if (!success)
			throw new InvalidOperationException(reason);
		_checks++;
	}

	public override void _Ready()
	{
		try
		{
			CheckBoard();
			CheckDewAndObjective();
			CheckDeterminism();
			CheckSave();
			CheckLossAndContinue();
			CheckDailyGames(90);
			GD.Print($"PASS {_checks} Waldprüfungen");
			GetTree().Quit();
		}
		catch (Exception error)
		{
			GD.PushError(error.ToString());
			GetTree().Quit(1);
		}
	}

	private sealed class Match : IDisposable
	{
		public readonly BoardManager Board = new();
		public readonly TurnManager Turn = new();
		public GameState State => Turn.State;

		public Match(RunPlan plan = default, ForestSave save = null)
		{
			Turn._Ready();
			Board.BoardData.Generate(Turn.Config.BoardRadius, default);
			Turn.Setup(Board);
			Turn.Config.EventsUnlocked = true;
			Turn.Config.ForceRainAsFirstEvent = false;
			Turn.StartGame(plan, save);
			if (save == null)
				Place(default, PlantType.Oak);
		}

		public HexTileData Place(HexCoord coord, PlantType type, bool mature = false)
		{
			var tile = Board.GetTileData(coord);
			var plant = new PlantInstance(PlantDatabase.Get(type), false);
			if (mature)
				while (!plant.IsMature)
					plant.GrowOneRound();
			tile.PlacePlant(plant);
			Board.RecalculateLightLevels();
			return tile;
		}

		public bool Play(PlantType type, int q, int r)
		{
			var card = State.HandCards.First(c => c.PlantType == type);
			return Turn.TryPlayCardOnTile(card, Board.GetTileData(new(q, r)), out _);
		}

		public void Dispose()
		{
			Turn.Free();
			Board.Free();
		}
	}

	private void CheckBoard()
	{
		var board = new BoardData();
		board.Generate(4, default);
		Check(board.Tiles.Count == 61 && board.GetNeighbors(default).Count == 6, "Hexagon");
		var first = board.GetNeighbors(default);
		board.GenerateRectangle(3, 5);
		Check(!ReferenceEquals(first, board.GetNeighbors(default)), "Neue Nachbarschaften nach Kartenwechsel");
		using var match = new Match();
		Check(!match.Play(PlantType.Moss, 2, 0), "Moos in der Sonne abweisen");
		Check(!match.Play(PlantType.Flower, 0, 0), "Eiche schützen");
		Check(match.Play(PlantType.Moss, 1, 0), "Moos im Halbschatten");
		Check(!match.Play(PlantType.Mushroom, 1, 0), "Belegte Felder sperren");
		Check(match.Turn.UndoPlacement() && match.State.HandCards[0].PlantType == PlantType.Moss, "Rückgängig");
		Check(!match.Turn.UndoPlacement() && !match.Turn.CanUseDew, "Klassische Regeln");
	}

	private void CheckDewAndObjective()
	{
		using var fox = new Match(new(Chapter.Fox));
		Check(fox.State.Water == 16 && GameConfig.LoadDefault().StartingWater == 10, "Getrenntes Balancing");
		Check(!fox.Turn.UseDew(DewGift.Growth), "Keine Gabe verschwenden");
		fox.Turn.Config.EventsUnlocked = false;
		fox.Turn.Config.SpreadCheckInterval = 0;
		Check(fox.Play(PlantType.Moss, 1, 0) && fox.Play(PlantType.Mushroom, 0, 1), "Fuchsbau");
		Check(fox.Turn.UseDew(DewGift.Growth) && !fox.Turn.UseDew(DewGift.Water), "Genau eine Gabe");
		fox.State.Water = 100;
		fox.Turn.EndTurn();
		Check(!fox.State.HasWon && !fox.Turn.HabitatFound, "Wasser allein reicht nicht");
		fox.State.Water = 12;
		fox.Turn.EndTurn();
		Check(fox.Turn.HabitatFound && !fox.State.HasWon, "Lebensraum ohne vollen Vorrat");
		fox.Board.GetTileData(new(0, 1)).RemovePlant();
		fox.State.Water = fox.Turn.Config.WinWaterLimit;
		fox.Turn.EndTurn();
		Check(fox.State.HasWon, "Einmal erreichter Lebensraum bleibt erhalten");
		using var meadow = new Match(new(Chapter.Butterfly));
		foreach (var cell in new HexCoord[] { new(1, 0), new(0, 1), new(-1, 1) })
			meadow.Place(cell, PlantType.Flower, true);
		Check(meadow.Turn.HabitatCount == 0, "Nur ausgewachsene Nachbarn");
		meadow.Place(default, PlantType.Oak, true);
		Check(meadow.Turn.HabitatCount == 3, "Geteilte Nachbarn");
		using var owl = new Match(new(Chapter.Owl));
		owl.Place(new(1, 0), PlantType.Moss, true);
		owl.Place(new(0, 1), PlantType.Birch, true);
		owl.Place(new(1, -1), PlantType.Birch, true);
		Check(owl.Turn.HabitatCount == 2, "Mondhain");
		Check(owl.Turn.UseDew(DewGift.Water) && owl.State.Water == 27, "Wassergabe");
	}

	private void CheckDeterminism()
	{
		var day = new DateOnly(2026, 12, 24);
		var plan = RunPlan.Daily(day);
		Check(plan.IsValid && plan != RunPlan.Daily(day.AddDays(1)), "Tageswechsel");
		using var a = new Match(plan);
		using var b = new Match(plan);
		for (int i = 0; i < 10; i++)
		{
			a.Turn.DiscardHand();
			b.Turn.DiscardHand();
			a.Turn.EndTurn();
			b.Turn.EndTurn();
			Check(a.State.Water == b.State.Water && a.State.HandCards.Select(c => c.PlantType)
				.SequenceEqual(b.State.HandCards.Select(c => c.PlantType)), "Gleicher Tageswald");
		}
	}

	private void CheckSave()
	{
		using var match = new Match(RunPlan.Daily(new DateOnly(2026, 12, 25)));
		match.Turn.AddEvent(GameEventType.HeavyRain);
		match.Turn.EndTurn();
		match.Place(new(3, 0), PlantType.Flower).RemovePlantAndBlockTile(2);
		match.Play(PlantType.Mushroom, 1, 0);
		match.Play(PlantType.Moss, 0, 1);
		var save = match.Turn.Capture();
		string json = JsonSerializer.Serialize(save, new JsonSerializerOptions { IgnoreReadOnlyProperties = true });
		save = JsonSerializer.Deserialize<ForestSave>(json);
		Check(save.IsValid(GameConfig.LoadDefault()), "Spielstand verifizieren");
		using var loaded = new Match(save: save);
		Check(loaded.Turn.Plan == match.Turn.Plan && loaded.State.ActiveEvents.Single().RemainingRounds == 1, "Wetter");
		Check(loaded.Board.GetTileData(new(3, 0)).BlockedRounds == 2, "Gesperrtes Feld");
		Check(loaded.Turn.UndoPlacement() && loaded.State.HandCards[0].PlantType == PlantType.Moss, "Rückgängig nach Laden");
		match.Turn.UndoPlacement();
		for (int i = 0; i < 5; i++)
		{
			match.Turn.EndTurn();
			loaded.Turn.EndTurn();
			Check(loaded.Turn.Capture().RandomState == match.Turn.Capture().RandomState &&
				match.State.Water == loaded.State.Water, "Zufall nach Laden");
		}
		save.Plots.Add(save.Plots[0]);
		Check(!save.IsValid(GameConfig.LoadDefault()), "Doppelte Felder abweisen");
		save.Plots.Clear();
		Check(!save.IsValid(GameConfig.LoadDefault()), "Eiche muss existieren");
	}

	private void CheckLossAndContinue()
	{
		using var match = new Match();
		match.State.Water = 50;
		match.Turn.EndTurn();
		Check(match.State.HasWon && match.Turn.ContinueAfterVictory() && !match.State.HasWon, "Weiterspielen");
		match.Turn.EndTurn();
		Check(!match.State.IsGameOver, "Kein doppelter Sieg");
		match.State.Water = -10;
		match.Turn.EndTurn();
		Check(match.State.HasLost && !match.Turn.ContinueAfterVictory(), "Niederlage");
	}

	// Exercise complete matches using only legal hand and turn actions.
	// This deliberately simple player never reads future cards or weather.
	private void CheckDailyGames(int count)
	{
		int[] wins = new int[4], losses = new int[4], lengths = new int[4], stalls = new int[4];
		var first = new DateOnly(2026, 12, 1);
		for (int i = 0; i < count; i++)
		{
			var plan = RunPlan.Daily(first.AddDays(i));
			using var match = new Match(plan);
			var turn = match.Turn;
			var state = match.State;
			int chapter = (int)plan.Chapter;
			while (!state.IsGameOver && state.CurrentRound <= 55)
			{
				PlayDay(match);
				int before = state.CurrentRound;
				turn.EndTurn();
				if (!state.IsGameOver && state.CurrentRound != before + 1)
					throw new InvalidOperationException("Ein Morgen fehlt");
			}

			if (state.HasWon)
			{
				wins[chapter]++;
				lengths[chapter] += state.CurrentRound;
				Check(turn.HabitatFound && state.Water == turn.Config.WinWaterLimit,
					"Ein Kapitel braucht beide Ziele");
			}
			else if (state.HasLost)
				losses[chapter]++;
			else
				stalls[chapter]++;
		}

		foreach (var level in Habitat.Chapters)
		{
			int k = (int)level.Id;
			GD.Print($"TEST {level.Title} Siege {wins[k]}, Niederlagen {losses[k]}, nach 55 Tagen offen {stalls[k]}, Ø Siege {lengths[k] / (double)Math.Max(1, wins[k]):0.0} Tage");
			Check(wins[k] > 0, $"Kein erreichbarer Sieg in {level.Title}");
		}
	}

	private static void PlayDay(Match match)
	{
		var turn = match.Turn;
		var board = match.Board.BoardData;
		var state = match.State;
		PlantType Type(HexTileData tile) => tile.Plant?.Definition.Type ?? PlantType.None;
		int Count(PlantType plant) => board.Tiles.Values.Count(t => Type(t) == plant);

		bool TryPlay(PlantType type, PlantType neighbor, bool requireNeighbor = false)
		{
			if (!state.HandCards.Any(c => c.PlantType == type))
				return false;
			var choice = board.Tiles.Values.Where(t => t.CanPlacePlant(PlantDatabase.Get(type)))
				.Select(t => (t.Coord, Score: board.GetNeighbors(t.Coord).Count(n => Type(n) == neighbor)))
				.Where(t => !requireNeighbor || t.Score > 0)
				.OrderByDescending(t => t.Score).ThenBy(t => Math.Abs(t.Coord.Q) + Math.Abs(t.Coord.R))
				.FirstOrDefault();
			return !choice.Coord.Equals(default) && match.Play(type, choice.Coord.Q, choice.Coord.R);
		}

		if (Count(PlantType.Moss) < 3 && state.Water >= 7)
			TryPlay(PlantType.Moss, PlantType.Mushroom);
		if (Count(PlantType.Mushroom) < 1 && state.Water >= 8)
			TryPlay(PlantType.Mushroom, PlantType.Moss, true);
		if (state.CurrentRound == 1)
			turn.UseDew(DewGift.Growth);
		if (turn.Plan.Chapter == Chapter.Butterfly && Count(PlantType.Flower) < 3 && state.Water > 14)
			TryPlay(PlantType.Flower, PlantType.Moss, true);
		if (turn.Plan.Chapter == Chapter.Owl && Count(PlantType.Birch) < 2 && state.Water > 30)
			TryPlay(PlantType.Birch, PlantType.Moss, true);
		if (state.CardsPlayedThisTurn == 0)
			turn.DiscardHand();
	}
}
