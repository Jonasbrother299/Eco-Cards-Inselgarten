using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

// A place to return to from the album. There is deliberately no playable
// hand, deck, RNG state or turn history here. The real autosave has its own
// lifecycle, including when a trip is interrupted by closing the window.
internal sealed record ForestVisit(Chapter Species, int Day, int Water, bool Lit, List<ForestSave.Plot> Plants)
{
	private static string Folder => ProjectSettings.GlobalizePath("user://Waldalbum");
	private static string Location(Chapter id) => Folder.PathJoin($"{id}.json");

	// Reuse the board's normal validation and restoration path. This scene
	// never settles a day. Its original date is used on the postcard.
	[JsonIgnore]
	public ForestSave Scene => new()
	{
		Version = 1, Plan = new RunPlan(Species), Found = true, Round = 1,
		Water = Water, Plots = Plants, VisitDay = Day
	};

	internal static ForestVisit Read(Chapter species)
	{
		string path = Location(species);
		try
		{
			if (!File.Exists(path)) return null;
			using var file = File.OpenRead(path);
			if (file.Length > 131072) return null;
			var visit = JsonSerializer.Deserialize<ForestVisit>(file);
			if (visit == null || visit.Species != species || species is Chapter.Classic or Chapter.Mill ||
				visit.Day <= 0 || !visit.Scene.IsValid(GameConfig.LoadDefault()))
				return null;
			return visit;
		}
		catch (Exception error) when (error is JsonException or IOException or UnauthorizedAccessException)
		{
			return null;
		}
	}

	internal static bool Remember(TurnManager turn, BoardData board, bool lit)
	{
		var chapter = turn.Plan.Chapter;
		var state = turn.State;
		if (turn.Plan.Habitat == null || !turn.HabitatFound || state.Water <= 0)
			return false;
		// Once a lit crossing has been earned, a subsequent playthrough
		// with an incomplete path should not take the twilight view away.
		if (!lit && Read(chapter)?.Lit == true) return true;
		var plants = new List<ForestSave.Plot>();
		foreach (var cell in board.Tiles.Values)
		{
			if (cell.Plant is not { } plant) continue;
			plants.Add(new(cell.Coord.Q,cell.Coord.R,plant.Definition.Type,
				plant.RemainingGrowthRounds,plant.WasCreatedBySpread,0,null));
		}
		// HabitatCompleted fires just before the reservoir is capped. A
		// profitable final day can otherwise make this record look invalid.
		var water = Math.Min(state.Water,turn.Config.WinWaterLimit);
		var memory = new ForestVisit(chapter,state.CurrentRound,water,lit,plants);
		if (!memory.Scene.IsValid(turn.Config)) return false;
		string path = Location(chapter);
		try
		{
			Directory.CreateDirectory(Folder);
			using (var file = File.Create(path + ".tmp"))
				JsonSerializer.Serialize(file,memory);
			File.Move(path + ".tmp",path,true);
			return true;
		}
		catch (Exception error) when (error is JsonException or IOException or UnauthorizedAccessException)
		{
			GD.PushWarning($"Tierbesuch konnte nicht vorgemerkt werden. {error.Message}");
			return false;
		}
	}
}
