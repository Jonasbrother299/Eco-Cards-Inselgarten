using System;
using System.Collections.Generic;

public enum Chapter { Classic, Fox, Butterfly, Owl }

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
			PlantType.Birch, 2, 22, 45)
	};

	public bool IsPartner(PlantType type) => Id switch
	{
		Chapter.Fox => type == PlantType.Mushroom,
		Chapter.Butterfly => type != PlantType.None && type != Host,
		Chapter.Owl => type == PlantType.Moss,
		_ => false
	};

	// Count hosts, not edges. Multiple hosts may share one partner.
	public int Count(BoardData board)
	{
		int count = 0;
		foreach (HexTileData tile in board.Tiles.Values)
		{
			if (tile.Plant?.Definition.Type != Host || !tile.Plant.IsMature)
				continue;
			foreach (HexTileData other in board.GetNeighbors(tile.Coord))
			{
				if (other.Plant?.IsMature == true && IsPartner(other.Plant.Definition.Type))
				{
					count++;
					break;
				}
			}
		}
		return count;
	}
}

public readonly record struct RunPlan(Chapter Chapter, int DailyNumber = 0)
{
	public static RunPlan Daily(DateOnly day) =>
		new(Habitat.Chapters[day.DayNumber % Habitat.Chapters.Length].Id, day.DayNumber);

	public bool IsDaily => DailyNumber > 0;
	public bool IsValid => Enum.IsDefined(Chapter) && (DailyNumber == 0 ||
		(DailyNumber > 0 && DailyNumber <= DateOnly.MaxValue.DayNumber &&
			Daily(DateOnly.FromDayNumber(DailyNumber)) == this));
	public Habitat Habitat => Chapter == Chapter.Classic ? null : Habitat.Chapters[(int)Chapter - 1];
	public string Title => IsDaily ? $"Tageswald · {Habitat.Title}" : Habitat?.Title ?? "Klassisch";
	public string DateLabel => IsDaily ? DateOnly.FromDayNumber(DailyNumber).ToString("dd.MM.yyyy") : "";
	public ulong Seed => 0xEC0CA4DUL + (ulong)DailyNumber * 1000003UL;
}

public enum DewGift { Water, Growth }
