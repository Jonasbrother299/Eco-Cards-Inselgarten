using System;
using System.Collections.Generic;

public enum Chapter { Classic, Fox, Butterfly, Owl, Duck, Mill }

public sealed record Habitat(
	Chapter Id, string Title, string Animal, string Story, string Goal, string Tip,
	PlantType Host, int Required, int StartingWater, int TargetWater)
{
	public static readonly Habitat[] Chapters =
	{
		new(Chapter.Fox, "Moosgrund", "Fuchs",
			"Unter der Eiche sucht ein junger Fuchs ein weiches Bett.",
			"Ein Moos neben einem Pilz",
			"Setze beide im Halbschatten der Eiche. Der Pilz verstärkt die Wasserproduktion des Mooses.",
			PlantType.Moss, 1, 16, 25),
		new(Chapter.Butterfly, "Blütenpfad", "Falter",
			"Eine Lichtung voller Nektar lockt den ersten Falter an.",
			"Drei Blumen mit je einem Nachbarn anderer Art",
			"Auch die Eiche zählt. Ausgewachsene Blumen fördern die Ausbreitung ihrer Nachbarn.",
			PlantType.Flower, 3, 18, 35),
		new(Chapter.Owl, "Mondhain", "Waldkauz",
			"Im Schutz der Birken wagt sich der Kauz aus dem Wald.",
			"Zwei Birken mit je einem Moos als Nachbarn",
			"Birken brauchen viel Wasser. Baue erst einen Vorrat auf und nutze ihren Schatten für neues Moos.",
			PlantType.Birch, 2, 22, 45),
		new(Chapter.Duck, "Schilfbucht", "Entenfamilie",
			"Zwei Küken folgen ihrer Mutter vom Schilf zur Insel.",
			"Ein Pflanzenweg von der Eiche bis zum Steg",
			"Mit L siehst du den Weg. Beginne mit Moos am Stamm. Draußen in der Sonne wachsen Blumen.",
			PlantType.None, 1, 21, 40)
	};

	public bool IsPartner(PlantType type) => Id switch
	{
		Chapter.Fox => type == PlantType.Mushroom,
		Chapter.Butterfly => type != PlantType.None && type != Host,
		Chapter.Owl => type == PlantType.Moss,
		_ => false
	};

	// The guide can suggest pairs that still need to grow. Avoid suggesting a
	// second partner for a host which already has one, even if it is immature.
	public bool WouldHelp(BoardData board, HexTileData tile, PlantType type) =>
		WouldHelp(board, tile, type, Id == Chapter.Duck ? LightPath.ToBridge(board) : null);

	internal bool WouldHelp(BoardData board, HexTileData tile, PlantType type, LightPath path)
	{
		if (tile == null || tile.IsOccupied || tile.IsBlocked)
			return false;
		if (Id == Chapter.Duck)
			return type is not (PlantType.None or PlantType.Oak) && path?.Steps.Contains(tile) == true;
		if (type == Host)
			return HasPartner(board, tile, false);
		if (!IsPartner(type))
			return false;
		foreach (var other in board.GetNeighbors(tile.Coord))
			if (other.Plant?.Definition.Type == Host && !HasPartner(board, other, false))
				return true;
		return false;
	}

	private bool HasPartner(BoardData board, HexTileData host, bool mature)
	{
		foreach (var other in board.GetNeighbors(host.Coord))
			if (other.Plant is { } plant && (!mature || plant.IsMature) && IsPartner(plant.Definition.Type))
				return true;
		return false;
	}

	// Count hosts, not edges. Multiple hosts may share one partner.
	public int Count(BoardData board)
	{
		if (Id == Chapter.Duck)
			return LightPath.ToBridge(board)?.Connected == true ? 1 : 0;
		int count = 0;
		foreach (HexTileData tile in board.Tiles.Values)
		{
			if (tile.Plant?.Definition.Type == Host && tile.Plant.IsMature && HasPartner(board, tile, true))
				count++;
		}
		return count;
	}
}

public readonly record struct RunPlan(Chapter Chapter, int DailyNumber = 0, int DailyPool = 0, bool Rapids = false)
{
	// Original saves have no pool field. They use the three habitats from
	// 1.0 even when today's rotation would now select another habitat.
	internal const int OriginalPool = 3;
	public static RunPlan Daily(DateOnly day) =>
		new(Habitat.Chapters[day.DayNumber % Habitat.Chapters.Length].Id, day.DayNumber, Habitat.Chapters.Length);

	public bool IsMill => Chapter == Chapter.Mill;
	public bool HasBridge => Habitat != null || IsMill;
	public bool IsDaily => DailyNumber > 0;
	public bool IsValid
	{
		get
		{
			if (!Enum.IsDefined(Chapter) || (Rapids && !IsMill)) return false;
			if (DailyNumber == 0) return DailyPool == 0;
			if (DailyNumber < 0 || DailyNumber > DateOnly.MaxValue.DayNumber) return false;
			int pool = DailyPool == 0 ? OriginalPool : DailyPool;
			return pool >= OriginalPool && pool <= Habitat.Chapters.Length &&
				Habitat.Chapters[DailyNumber % pool].Id == Chapter;
		}
	}
	public Habitat Habitat => Chapter is Chapter.Classic or Chapter.Mill ? null : Habitat.Chapters[(int)Chapter - 1];
	public string Title => IsMill ? "Mühlenjahr" : IsDaily ? $"Tageswald · {Habitat.Title}" : Habitat?.Title ?? "Klassisch";
	public string DateLabel => IsDaily ? DateOnly.FromDayNumber(DailyNumber).ToString("dd.MM.yyyy") : "";
	public ulong Seed => 0xEC0CA4DUL + (ulong)DailyNumber * 1000003UL;
}

public enum DewGift { Water, Growth }
