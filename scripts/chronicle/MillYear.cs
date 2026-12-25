using System;

// The order is part of the save format and of the seasonal scorecard.
public enum Season { Spring, Summer, Autumn, Winter }
public enum Sluice { Store, Irrigate, Mill }

public sealed record MillEntry(Sluice Sluice, bool Seal);

internal sealed class MillYear
{
	public const int DaysPerSeason = 5;
	public const int Days = DaysPerSeason * 4;
	public const int Capacity = 30;
	public static int Start(bool rapids) => rapids ? 15 : 18;
	public static int Goal(bool rapids) => rapids ? 20 : 16;
	public static string Stream(bool rapids) => rapids ? "Wildbach" : "Mühlbach";
	public static int Day(int round) => 1 + (round - 1) % Days;
	public static Season SeasonAt(int round) => (Season)((Day(round) - 1) / DaysPerSeason);
	public static int InSeason(int round) => (round - 1) % DaysPerSeason + 1;
	public static int LastDay(Season season) => ((int)season + 1) * DaysPerSeason;

	// Predictable runoff replaces random weather. Each row is one season.
	private static readonly int[] Brook =
	{
		3,  2,  1,  1,  2,
		0, -2, -3, -2, -1,
		1,  3,  2,  1,  1,
		0, -1, -2, -3, -1
	};
	private static readonly int[] Rapids =
	{
		4,  0,  2, -1,  3,
	   -2, -3, -4,  1, -3,
		2,  4, -1,  3,  1,
	   -1, -3,  0, -4, -3
	};

	public static int Flow(int round, bool rapids) => (rapids ? Rapids : Brook)[Day(round) - 1];
	public static int Water(Sluice gate) => gate switch
	{
		Sluice.Store => 2,
		Sluice.Irrigate => -2,
		Sluice.Mill => -4,
		_ => throw new ArgumentOutOfRangeException(nameof(gate))
	};
	public static string Action(Sluice gate) => gate switch
	{
		Sluice.Store => "Stauen",
		Sluice.Irrigate => "Gießen",
		Sluice.Mill => "Mahlen",
		_ => throw new ArgumentOutOfRangeException(nameof(gate))
	};
	public static string Name(Season season) => season switch
	{
		Season.Spring => "Frühling",
		Season.Summer => "Sommer",
		Season.Autumn => "Herbst",
		_ => "Winter"
	};
	public static string Task(Season season) => season switch
	{
		Season.Spring => "Ein Pilz neben Moos und Blume",
		Season.Summer => "Drei verbundene Blumen",
		Season.Autumn => "Eine Birke mit zwei Nachbarn",
		_ => "Lichterpfad von der Eiche zum Steg"
	};
	public static string Hint(Season season) => season switch
	{
		Season.Spring => "Setze den Pilz in den Halbschatten. Moos und Blume müssen beide direkt an ihn grenzen.",
		Season.Summer => "Pflanze drei Blumen so, dass die mittlere an beide anderen grenzt. Auch ein Dreieck zählt.",
		Season.Autumn => "Setze eine Birke neben zwei andere Pflanzen. Auch die Eiche zählt. Eine Birke braucht vier Tage.",
		_ => "Schließe alle Lücken bis zur Brücke. Die Lichtkarte zeigt dir den Weg. Jede Pflanzenart zählt."
	};

	private readonly GameState _state;
	public readonly bool IsRapids;
	public int Today => Day(_state.CurrentRound);
	public Season Current => SeasonAt(_state.CurrentRound);
	public int Target => Goal(IsRapids);
	public Sluice Gate { get; set; }
	public int Modifier => Flow(_state.CurrentRound, IsRapids) + Water(Gate);

	public MillYear(GameState state, bool rapids, Sluice gate)
	{
		_state = state;
		IsRapids = rapids;
		Gate = gate;
	}

	// Derive the score from at most 20 immutable entries. No parallel totals
	// can drift after resuming, or bleed into the next free-play year.
	public int SealDay(Season season)
	{
		int start = _state.CurrentRound - Today;
		int end = Math.Min(start + LastDay(season), _state.RoundHistory.Count);
		for (int i = start + (int)season * DaysPerSeason; i < end; i++)
			if (_state.RoundHistory[i].Mill?.Seal == true)
				return i + 1 - start;
		return 0;
	}

	public (int Power, int Seals) Score
	{
		get
		{
			int power = 0, seals = 0;
			for (int i = _state.CurrentRound - Today; i < _state.RoundHistory.Count; i++)
			{
				if (_state.RoundHistory[i].Mill is not { } entry) continue;
				if (entry.Sluice == Sluice.Mill) power++;
				if (entry.Seal) seals++;
			}
			return (power + seals, seals);
		}
	}

	// A ceiling, not a forecast. Count every remaining day as a possible
	// milling day and every outstanding seal, even when water will be tight.
	public int PowerCeiling => Score.Power + (Days - Today + 1) +
		((int)Season.Winter - (int)Current) + (SealDay(Current) == 0 ? 1 : 0);

	public bool LastChance(BoardData board)
	{
		if (_state.IsContinuingAfterVictory || _state.IsGameOver) return false;
		int before = PowerCeiling;
		if (before < Target || before > Target + 1) return false;
		int after = before - (Gate == Sluice.Mill ? 0 : 1);
		if (Today == LastDay(Current) && SealDay(Current) == 0 &&
			!MeetsGoal(board, Current, Gate == Sluice.Irrigate ? 2 : 1))
			after--;
		return after < Target;
	}

	public MillEntry Settle(BoardData board) =>
		new(Gate, SealDay(Current) == 0 && MeetsGoal(board, Current));

	public static bool MeetsGoal(BoardData board, Season season, int growth = 0)
	{
		if (season == Season.Winter)
			return LightPath.ToBridge(board, growth)?.Connected == true;

		var host = Host(season);
		foreach (var tile in board.Tiles.Values)
		{
			if (tile.Plant?.Definition.Type != host || tile.Plant.RemainingGrowthRounds > growth)
				continue;
			int neighbors = 0;
			bool flower = false, moss = false;
			foreach (var other in board.GetNeighbors(tile.Coord))
			{
				if (other.Plant == null || other.Plant.RemainingGrowthRounds > growth) continue;
				var type = other.Plant.Definition.Type;
				if (type == PlantType.Flower) flower = true;
				if (type == PlantType.Moss) moss = true;
				if (season != Season.Summer || type == PlantType.Flower) neighbors++;
			}
			if (season == Season.Spring ? flower && moss : neighbors >= 2)
				return true;
		}
		return false;
	}

	private static PlantType Host(Season season) => season switch
	{
		Season.Spring => PlantType.Mushroom,
		Season.Summer => PlantType.Flower,
		Season.Autumn => PlantType.Birch,
		_ => PlantType.None
	};

	public bool Helps(BoardData board, HexTileData tile, PlantType type)
	{
		if (tile == null || tile.IsOccupied || tile.IsBlocked || SealDay(Current) > 0) return false;
		foreach (var neighbor in board.GetNeighbors(tile.Coord))
		{
			if (neighbor.Plant == null) continue;
			var next = neighbor.Plant.Definition.Type;
			if (Current == Season.Spring && (type == PlantType.Mushroom && next is PlantType.Moss or PlantType.Flower
				|| next == PlantType.Mushroom && type is PlantType.Moss or PlantType.Flower))
				return true;
			if (Current == Season.Summer && type == PlantType.Flower && next == type) return true;
			if (Current == Season.Autumn && (type == PlantType.Birch || next == PlantType.Birch)) return true;
		}
		return false;
	}
}
