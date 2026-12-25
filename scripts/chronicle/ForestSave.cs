using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using FileAccess = System.IO.FileAccess;

// Saves are taken between player actions. No Godot objects or asset paths are
// deserialized. A placement keeps its card index so undo survives a restart.
public sealed class ForestSave
{
	public sealed record Plot(int Q, int R, PlantType Type, int Remaining, bool Spread, int Blocked, int? HandIndex);
	public sealed record Weather(GameEventType Type, int Remaining);

	[JsonIgnore] public bool Recovered { get; private set; }
	// Set only on a temporary presentation scene built by ForestVisit.
	[JsonIgnore] internal int VisitDay { get; init; }
	public int Version { get; set; }
	public RunPlan Plan { get; set; }
	public int Round { get; set; }
	public int Water { get; set; }
	public int CardsPlayed { get; set; }
	public int PlantsDied { get; set; }
	public double Seconds { get; set; }
	public bool Continuing { get; set; }
	public bool Found { get; set; }
	public Sluice? Gate { get; set; }
	public bool DewUsed { get; set; }
	public int NextTradeDay { get; set; } = TurnManager.TradeInterval;
	public ulong RandomState { get; set; }
	public bool HadWeather { get; set; }
	public Weather Event { get; set; }
	public List<Plot> Plots { get; set; } = new();
	public List<PlantType> Hand { get; set; } = new();
	public List<PlantType> Pile { get; set; } = new();
	public Dictionary<PlantType, int> Missed { get; set; } = new();
	public List<RoundStatisticsEntry> History { get; set; } = new();

	private static string SavePath(bool mill) =>
		ProjectSettings.GlobalizePath(mill ? "user://muehlenjahr.json" : "user://waldpartie.json");
	private static readonly JsonSerializerOptions Options = new() { IgnoreReadOnlyProperties = true };

	public static ForestSave Load(bool mill = false) => LoadFrom(SavePath(mill), mill);

	internal static ForestSave LoadFrom(string path, bool? mill = null)
	{
		var save = Read(path, mill, out string error);
		if (save != null)
			return save;
		save = Read(path + ".bak", mill, out string backupError);
		if (save != null)
			save.Recovered = true;
		else if (error != null || backupError != null)
			GD.PushWarning($"Waldpartie konnte nicht geladen werden: {error ?? backupError}");
		return save;
	}

	private static ForestSave Read(string path, bool? mill, out string error)
	{
		error = null;
		try
		{
			if (!File.Exists(path))
				return null;
			using var file = File.OpenRead(path);
			var save = JsonSerializer.Deserialize<ForestSave>(file, Options);
			if (save == null || (mill.HasValue && save.Plan.IsMill != mill) || !save.IsValid(GameConfig.LoadDefault()))
				throw new InvalidDataException("Unpassende Version oder ungültiger Spielstand.");
			return save;
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
		{
			error = e.Message;
			return null;
		}
	}

	internal bool IsValid(GameConfig config)
	{
		if (Version != 1 || !Plan.IsValid || Round < 1 || CardsPlayed < 0 ||
			PlantsDied < 0 || !double.IsFinite(Seconds) || Seconds < 0 ||
			NextTradeDay < TurnManager.TradeInterval || (long)NextTradeDay > (long)Round + TurnManager.TradeInterval ||
			(Plan.Habitat == null && (DewUsed || Found)) ||
			(!Plan.HasBridge && NextTradeDay != TurnManager.TradeInterval) ||
			(Plan.IsMill != Gate.HasValue) ||
			(Plan.IsMill && (!Enum.IsDefined(Gate.Value) || Event != null || HadWeather ||
				Continuing != (Round > MillYear.Days))) ||
			Water <= config.LoseWaterLimit ||
			Hand == null || Hand.Count > config.MaxHandSize || Pile == null ||
			!Hand.TrueForAll(IsCard) || !Pile.TrueForAll(IsCard) ||
			Missed == null || Plots == null || History == null || History.Count != Round - 1)
			return false;

		int target = Plan.IsMill ? MillYear.Capacity : Plan.Habitat?.TargetWater ?? config.WinWaterLimit;
		if (Water > target) return false;
		bool sealedSeason = false;
		int firstYearPower = 0;
		for (int i = 0; i < History.Count; i++)
		{
			var day = History[i];
			if (day?.RoundNumber != i + 1 || !double.IsFinite(day.PlayTimeSeconds) || day.PlayTimeSeconds < 0 ||
				day.WaterAtRoundEnd <= config.LoseWaterLimit || day.WaterAtRoundEnd > target)
				return false;
			if (Plan.IsMill != (day.Mill != null)) return false;
			if (day.Mill is { } entry)
			{
				if (MillYear.InSeason(i + 1) == 1) sealedSeason = false;
				if (!Enum.IsDefined(entry.Sluice) || (entry.Seal && sealedSeason) ||
					day.Balance is not { Weather: GameEventType.None } balance ||
					balance.Modifier != MillYear.Flow(i + 1, Plan.Rapids) + MillYear.Water(entry.Sluice))
					return false;
				sealedSeason |= entry.Seal;
				if (i < MillYear.Days)
					firstYearPower += (entry.Seal ? 1 : 0) + (entry.Sluice == Sluice.Mill ? 1 : 0);
			}
			// Earlier versions stored only the total. Do not invent a breakdown for them.
			if (day.Balance is { } b && (!Enum.IsDefined(b.Weather) || b.Supply <= config.LoseWaterLimit ||
				b.Supply > target || b.Production < 0 || b.Consumption < 0 ||
				Math.Min((long)b.Supply + b.Production - b.Consumption + b.Modifier, target) != day.WaterAtRoundEnd))
				return false;
		}
		if (Plan.IsMill && Continuing && firstYearPower < MillYear.Goal(Plan.Rapids))
			return false;
		foreach (var pair in Missed)
			if (!IsCard(pair.Key) || pair.Value < 0 || pair.Value > TurnManager.SecondCardDrawPityRound)
				return false;
		if (Event != null && (Event.Remaining < 1 || EventDatabase.Get(Event.Type) is not { } weather ||
			Event.Remaining > weather.DurationRounds))
			return false;

		var board = new BoardData();
		if (config.UseRectangularBoard)
			board.GenerateRectangle(config.BoardColumns, config.BoardRows);
		else
			board.Generate(config.BoardRadius, default);
		bool oak = false;
		int placed = 0;
		foreach (Plot plot in Plots)
		{
			if (plot == null || PlantDatabase.Get(plot.Type) is not { } plant ||
				plot.Remaining < 0 || plot.Remaining > plant.GrowthRounds ||
				plot.Blocked < 0 || plot.Blocked > config.DeadPlantBlockedRounds)
				return false;
			var tile = board.GetTile(new HexCoord(plot.Q, plot.R));
			if (tile == null || tile.IsOccupied)
				return false;
			tile.PlacePlant(new PlantInstance(plant, plot.Spread));
			if (plot.Type == PlantType.Oak)
			{
				if (plot.Q != 0 || plot.R != 0 || plot.Blocked > 0 || plot.HandIndex.HasValue)
					return false;
				oak = true;
			}
			if (plot.HandIndex is int index)
			{
				if (plot.Blocked > 0 || plot.Spread || index < 0 || index >= config.MaxHandSize)
					return false;
				placed++;
			}
		}
		return oak && placed <= config.CardsPerTurnLimit && placed <= CardsPlayed &&
			placed + Hand.Count <= config.MaxHandSize;
	}

	private static bool IsCard(PlantType plant) =>
		plant != PlantType.Oak && plant != PlantType.None && Enum.IsDefined(plant);

	internal bool Write(bool rotate) => WriteTo(SavePath(Plan.IsMill), rotate);

	// Rotate only within the same game. A fresh game and a recovery both
	// seed the backup with the new valid state, never with a damaged file.
	internal bool WriteTo(string path, bool rotate)
	{
		try
		{
			using (var file = new FileStream(path + ".tmp", FileMode.Create, FileAccess.Write, FileShare.None))
				JsonSerializer.Serialize(file, this, Options);
			if (rotate && File.Exists(path))
				File.Replace(path + ".tmp", path, path + ".bak");
			else
			{
				File.Move(path + ".tmp", path, true);
				File.Copy(path, path + ".bak", true);
			}
			return true;
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
		{
			GD.PushWarning($"Waldpartie konnte nicht gespeichert werden: {e.Message}");
			return false;
		}
	}

	internal static void Clear(bool mill = false) => ClearAt(SavePath(mill));

	internal static void ClearAt(string path)
	{
		try
		{
			File.Delete(path + ".bak");
			File.Delete(path);
			File.Delete(path + ".tmp");
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			GD.PushWarning($"Waldpartie konnte nicht entfernt werden: {e.Message}");
		}
	}
}
