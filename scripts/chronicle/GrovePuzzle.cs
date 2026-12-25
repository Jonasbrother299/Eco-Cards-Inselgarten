using System.Collections.Generic;
using static PlantType;

// An arrangement, not a match. All cards mature when placed. There is no
// random spread, weather or time. The normal light, water and habitat rules
// still apply. The challenge is to use the whole hand in a suitable order.
public sealed record GrovePuzzle(string Id, string Title, string Hint, int Water, int Fox, int Butterfly, int Owl,
	PlantType[] Hand, params (int Q, int R, PlantType Type)[] Initial)
{
	public int Radius { get; init; } = 2;
	public HexCoord? Gateway { get; init; }

	public static readonly GrovePuzzle[] All =
	{
		new("nest", "Ein weiches Bett",
			"Ein Pilz kann mehrere Nachbarn stärken. Suche den freien Platz, der an beide Moospolster grenzt.",
			4, 2, 0, 0, new[] { Mushroom },
			(-1, 0, Moss), (0, 1, Moss)),

		new("nectar", "Drei Blüten",
			"Auch eine Blume bekommt durch einen Pilz ein Wasser extra. Alle drei Blumen können denselben Pilz berühren.",
			3, 0, 3, 0, new[] { Mushroom, Flower },
			(-1, 0, Flower), (0, 1, Flower)),

		new("bridge", "Zwischen den Birken",
			"Ein Moos kann beide Birken versorgen. Ein zusätzlicher Pilz kann neben einem anderen Pilz stehen.",
			2, 0, 0, 2, new[] { Moss, Mushroom },
			(0, 2, Birch), (2, 0, Birch), (-1, 0, Moss), (-1, 1, Mushroom), (0, -1, Moss), (1, -1, Mushroom)),

		new("shade", "Ein neuer Schatten",
			"Pflanze die Birke am rechten Rand. In ihrem Halbschatten kann ein Pilz wachsen, der zugleich die Blüten stärkt.",
			4, 0, 3, 1, new[] { Birch, Mushroom },
			(1, -1, Moss), (0, 1, Moss), (1, 0, Mushroom), (0, 2, Flower), (1, 1, Flower), (1, -2, Flower)),

		new("pair", "Das Pilzgeflecht",
			"Zwei Pilze können sich gegenseitig stärken. Jeder Nachbar profitiert aber nur einmal, auch zwischen zwei Pilzen.",
			9, 2, 3, 0, new[] { Mushroom, Mushroom, Flower },
			(-1, 0, Moss), (1, 0, Moss), (1, 1, Flower), (-2, 1, Flower)),

		new("grove", "Der ganze Wald",
			"Die beiden Birken können sich ein Moospolster teilen. Suche am oberen Rand Platz für einen neuen Pilz.",
			3, 3, 3, 2, new[] { Birch, Moss, Mushroom },
			(2, -1, Birch), (1, -1, Moss), (0, 1, Moss), (-1, 1, Mushroom), (-2, 1, Flower), (0, -1, Flower), (-2, 2, Flower)),

		new("bank", "Blüte am Steg",
			"Das neue Moos braucht die Birke für den Schatten und den Pilz für das Wasser. Die Blume darf bis ans Ufer.",
			2, 2, 1, 0, new[] { Moss, Flower },
			(1, 0, Moss), (0, 1, Moss), (1, -1, Mushroom), (3, -1, Birch))
			{ Radius = 3, Gateway = new(3, -2) },

		new("lanterns", "Die Westbrücke",
			"Der zweite Pilz soll den ersten Pilz und beide Uferblumen berühren. Gib ihm zuerst mit der Birke Schatten.",
			5, 0, 3, 1, new[] { Mushroom, Moss, Birch },
			(-1, 0, Moss), (-1, 1, Mushroom), (-2, 2, Flower), (-3, 2, Flower), (0, -1, Flower))
			{ Radius = 3, Gateway = new(-3, 1) },

		new("bend", "Der lange Weg",
			"Nimm den Umweg über die alte Birke. Teile ihr Moos mit der neuen Birke und stärke ganz rechts die Uferblume.",
			4, 3, 0, 2, new[] { Moss, Birch, Mushroom },
			(1, -1, Moss), (0, -1, Mushroom), (0, 1, Mushroom), (-1, 1, Moss), (1, 0, Flower),
			(2, -3, Birch), (3, -4, Moss), (4, -4, Flower), (2, -4, Flower), (1, -3, Mushroom))
			{ Radius = 4, Gateway = new(4, -3) }
	};
}

public sealed class PuzzleBoard
{
	public GrovePuzzle Level { get; }
	public BoardData Board { get; } = new();
	internal LightPath Path { get; private set; }
	public int NetWater { get; private set; }
	public int Fox { get; private set; }
	public int Butterfly { get; private set; }
	public int Owl { get; private set; }
	public bool AllPlanted => _moves.Count == Level.Hand.Length;
	public bool Solved => AllPlanted && NetWater >= Level.Water && Fox >= Level.Fox &&
		Butterfly >= Level.Butterfly && Owl >= Level.Owl && (Level.Gateway == null || Path?.Connected == true);
	public bool CanUndo => _moves.Count > 0;
	private readonly bool[] _used;
	private readonly Stack<(int Slot, HexTileData Field)> _moves = new();

	public PuzzleBoard(GrovePuzzle level)
	{
		Level = level;
		_used = new bool[level.Hand.Length];
		Board.Generate(level.Radius, default);
		Grow(Board.GetTile(default), Oak);
		foreach (var (q, r, type) in Level.Initial)
			Grow(Board.GetTile(new(q, r)), type);
		Update();
	}

	public bool Available(int slot) => slot >= 0 && slot < _used.Length && !_used[slot];

	public bool CanPlant(int slot, HexTileData field) => Available(slot) && field != null &&
		Board.GetTile(field.Coord) == field && field.CanPlacePlant(PlantDatabase.Get(Level.Hand[slot]));

	public bool Plant(int slot, HexTileData field)
	{
		if (!CanPlant(slot, field))
			return false;
		_used[slot] = true;
		_moves.Push((slot, field));
		Grow(field, Level.Hand[slot]);
		Update();
		return true;
	}

	public int Undo()
	{
		if (!_moves.TryPop(out var move))
			return -1;
		move.Field.RemovePlant();
		_used[move.Slot] = false;
		Update();
		return move.Slot;
	}

	private static void Grow(HexTileData tile, PlantType type)
	{
		var plant = new PlantInstance(PlantDatabase.Get(type), false);
		while (!plant.IsMature)
			plant.GrowOneRound();
		tile.PlacePlant(plant);
	}

	private void Update()
	{
		Board.RecalculateLightLevels();
		if (Level.Gateway is { } gateway)
			Path = LightPath.Find(Board, Board.GetTile(gateway));
		NetWater = WaterBalanceCalculator.CalculateBoard(Board).NetChange;
		Fox = new RunPlan(Chapter.Fox).Habitat.Count(Board);
		Butterfly = new RunPlan(Chapter.Butterfly).Habitat.Count(Board);
		Owl = new RunPlan(Chapter.Owl).Habitat.Count(Board);
	}
}
