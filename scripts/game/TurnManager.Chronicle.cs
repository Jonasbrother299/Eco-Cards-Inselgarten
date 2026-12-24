using Godot;
using System;
using System.Collections.Generic;

public partial class TurnManager
{
	public RunPlan Plan { get; private set; }
	public bool HabitatFound { get; private set; }
	public bool DewUsed { get; private set; }
	public bool CanUseDew => Plan.Habitat != null && !DewUsed && State is { IsGameOver: false };
	public bool CanGrow => CanUseDew && HasSeedlings();
	public int HabitatCount => Plan.Habitat?.Count(_boardManager.BoardData) ?? 0;
	public event Action HabitatCompleted;

	// Dictionary lookup serves the shovel, chronological order serves Ctrl+Z.
	private readonly List<HexCoord> _placements = new();
	private readonly Dictionary<HexCoord, int> _handIndices = new();

	private bool HasSeedlings()
	{
		foreach (var tile in _boardManager.BoardData.Tiles.Values)
			if (tile.Plant is { IsMature: false } && tile.Plant.Definition.Type != PlantType.Oak)
				return true;
		return false;
	}

	public bool UseDew(DewGift gift)
	{
		if (!CanUseDew)
			return false;
		switch (gift)
		{
			case DewGift.Water:
				if (State.Water >= Config.WinWaterLimit)
					return false;
				State.Water = Math.Min(Config.WinWaterLimit, State.Water + 5);
				break;
			case DewGift.Growth:
				if (!HasSeedlings())
					return false;
				foreach (var tile in _boardManager.BoardData.Tiles.Values)
				{
					if (tile.Plant == null || tile.Plant.IsMature || tile.Plant.Definition.Type == PlantType.Oak)
						continue;
					tile.Plant.GrowOneRound();
					_boardManager.GetTileView(tile.Coord)?.UpdateVisualState();
				}
				_boardManager.RecalculateLightLevels();
				break;
			default:
				return false;
		}
		DewUsed = true;
		return true;
	}

	private void CheckHabitat()
	{
		if (!HabitatFound && Plan.Habitat is { } habitat && HabitatCount >= habitat.Required)
		{
			HabitatFound = true;
			HabitatCompleted?.Invoke();
		}
	}

	public bool UndoPlacement()
	{
		return CanUseShovel && _placements.Count > 0 &&
			TryRemoveYoungPlant(_boardManager.GetTileData(_placements[^1]), out _);
	}

	public ForestSave Capture()
	{
		if (State == null || State.IsGameOver)
			throw new InvalidOperationException("Nur laufende Partien können gespeichert werden.");

		var save = new ForestSave
		{
			Version = 1, Plan = Plan, Round = State.CurrentRound, Water = State.Water,
			CardsPlayed = State.CardsPlayedTotal, PlantsDied = State.PlantsDiedTotal,
			Seconds = State.PlayTimeSeconds, Continuing = State.IsContinuingAfterVictory,
			Found = HabitatFound, DewUsed = DewUsed, RandomState = _rng.State,
			HadWeather = _eventPhase.HasActivatedEvent,
			Hand = State.HandCards.ConvertAll(c => c.PlantType),
			Pile = State.DrawPile.ConvertAll(c => c.PlantType),
			Missed = new(State.CardDrawMissedRounds),
			History = new(State.RoundHistory)
		};
		if (State.ActiveEvents.Count > 0)
		{
			var active = State.ActiveEvents[0];
			save.Event = new(active.Definition.Type, active.RemainingRounds);
		}

		foreach (var tile in _boardManager.BoardData.Tiles.Values)
			if (!_placedCardsThisTurn.ContainsKey(tile.Coord))
				Append(tile, null);
		foreach (var coord in _placements)
			Append(_boardManager.GetTileData(coord), _handIndices[coord]);
		return save;

		void Append(HexTileData tile, int? index)
		{
			var plant = tile.Plant ?? tile.DeadPlant;
			if (plant != null)
				save.Plots.Add(new(tile.Coord.Q, tile.Coord.R, plant.Definition.Type,
					plant.RemainingGrowthRounds, plant.WasCreatedBySpread, tile.BlockedRounds, index));
		}
	}

	private void Restore(ForestSave save)
	{
		State.CurrentRound = save.Round;
		State.Water = save.Water;
		State.CardsPlayedTotal = save.CardsPlayed;
		State.PlantsDiedTotal = save.PlantsDied;
		State.PlayTimeSeconds = save.Seconds;
		State.IsContinuingAfterVictory = save.Continuing;
		HabitatFound = save.Found;
		DewUsed = save.DewUsed;
		_eventPhase.HasActivatedEvent = save.HadWeather;
		_rng.State = save.RandomState;
		foreach (var plant in save.Hand)
			State.HandCards.Add(CardData.CreatePlantCard(plant));
		foreach (var plant in save.Pile)
			State.DrawPile.Add(CardData.CreatePlantCard(plant));
		foreach (var pair in save.Missed)
			State.CardDrawMissedRounds[pair.Key] = pair.Value;
		State.RoundHistory.AddRange(save.History);
		if (save.Event is { } weather)
		{
			var active = new ActiveGameEvent(EventDatabase.Get(weather.Type));
			while (active.RemainingRounds > weather.Remaining)
				active.TickDown();
			State.ActiveEvents.Add(active);
		}
		foreach (var plot in save.Plots)
		{
			HexCoord coord = new(plot.Q, plot.R);
			var tile = _boardManager.GetTileData(coord);
			var plant = new PlantInstance(PlantDatabase.Get(plot.Type), plot.Spread);
			while (plant.RemainingGrowthRounds > plot.Remaining)
				plant.GrowOneRound();
			tile.PlacePlant(plant);
			if (plot.Blocked > 0)
				tile.RemovePlantAndBlockTile(plot.Blocked);
			if (plot.HandIndex is int index)
			{
				_placedCardsThisTurn[coord] = CardData.CreatePlantCard(plot.Type);
				_handIndices[coord] = index;
				_placements.Add(coord);
			}
		}
		State.CardsPlayedThisTurn = _placements.Count;
		foreach (var plot in save.Plots)
			_boardManager.GetTileView(new HexCoord(plot.Q, plot.R))?.UpdateVisualState();
		_boardManager.RecalculateLightLevels();
		TurnStarted?.Invoke(State.CurrentRound);
	}
}
