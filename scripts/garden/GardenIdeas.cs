using static GardenTool;

internal static partial class GardenIdeas
{
	public static readonly string[] Titles = { "Rosengang", "Abendrunde", "Winterbrunnen",
		"Kirschquell", "Erntehof", "Lichterhain", "Nebelsteg", "Winterfeuer", "Blütenrad",
		"Rosenhof", "Markttag", "Weinlaube",
		"Küchengarten", "Lichtersee", "Frühlingshain",
		"Windhafen", "Lotusgarten", "Leuchtbucht",
		"Magnolienweg", "Zitronenhof", "Ährenmeer",
		"Uhrplatz", "Backgasse", "Blütenmarkt" };

	// The first album predates dedicated examples. Two of its projects
	// are small, playable variations on the original designs.
	internal static int ExamplePage(int project) => project switch
	{
		0=>8, 1 or 2 or 8=>3, 3=>4, 4=>5, 5=>7, 6=>6, 7=>0, _=>project
	};

	internal static GardenPlan Example(int project)
	{
		var plan=Make(ExamplePage(project));
		return project switch
		{
			7=>plan.Stroke(new(-2,1),new(-2,4),new(Hedge,0))
				.Place(new(-1,4),new(Hedge,0)).Place(new(-2,0),new(Hedge,0))
				.Place(new(2,-1),new(Arbor,2,6)).Place(new(1,1),new(Bench,4,3))
				.Place(new(-1,3),new(Bench,1,3)).Place(new(-1,2),new(Rose,0))
				.Place(new(-1,1),new(Rose,0,6)).Place(new(-1,0),new(Rose,0))
				.Place(new(1,2),new(Rose,0,6)).Place(new(2,2),new(Rose,0)),
			8=>plan.Place(new(2,-2),new(Waterwheel,0))
				.Place(new(-3,4),new(Windmill,1,2)).Place(new(-2,3),new(Windmill,4,4))
				.Place(new(1,3),new(Windmill,5,1))
				.Stroke(new(-1,3),new(-1,0),new(Garland,0,2))
				.Place(new(0,-2),new(Cottage,0,4)).Place(new(1,-1),new(Cottage,0,1))
				.Place(new(1,2),new(Cottage,4,2)) with { Evening=true },
			_=>plan
		};
	}

	// Positions are defined on the same axial board as the player brushes.
	public static GardenPlan Make(int index)
	{
		if (index>=21) return Village(index);
		if (index>=18) return Country(index);
		if (index>=12) return Edged(index);
		if (index>=9) return Courtyard(index);
		var plan = new GardenPlan();
		void At(GardenTool what, params (int Q,int R)[] places)
		{
			foreach (var (q,r) in places)
				plan = plan.Place(new(q,r),new(what,0));
		}
		void Face(GardenTool what,int q,int r,int turn) =>
			plan = plan.Place(new(q,r),new(what,turn));
		if (index == 0)
		{
			At(Stones,(0,4),(0,3),(0,1),(1,0),(2,-1),(3,-2),(4,-3));
			At(Arbor,(0,2));
			At(Well,(-2,3));
			Face(Bench,2,1,-1);
			At(Flower,(-3,4),(-2,4),(-1,3),(-1,2),(1,2),(2,2),(3,0),(3,-1),(3,-3),(4,-2));
			At(Mushroom,(-1,0),(-2,0),(-2,2));
			At(Moss,(0,-1),(-1,1),(1,-1));
			At(Lantern,(1,1),(-1,4),(2,0));
			At(Birch,(-3,2),(-2,-1),(2,-3));
		}
		else if (index == 1)
		{
			plan = plan with { Evening = true, Season = Season.Autumn };
			At(Stones,(-2,0),(-2,1),(-2,2),(-1,2),(1,1),(2,0),(2,-1),(2,-2),
				(1,-2),(0,-2),(-1,-1),(3,-2),(4,-3));
			Face(Arbor,0,2,1);
			At(Lantern,(-1,0),(0,1),(1,-1),(0,-1),(1,0),(-1,1),(-3,3),(0,3),(3,-1));
			At(Mushroom,(-3,1),(-2,-1),(-3,2),(1,-3));
			At(Birch,(-4,1),(-1,-2),(1,-4),(3,-4));
			At(Flower,(-3,4),(-2,4),(-1,3),(2,1),(3,0));
			Face(Bench,-2,3,2);
			Face(Bench,1,2,-2);
		}
		else if (index == 2)
		{
			plan = plan with { Evening = true, Season = Season.Winter, Wheel = false };
			At(Well,(0,2));
			At(Stones,(0,4),(0,3),(-1,3),(-1,2),(0,1),(1,1),(1,2),(2,0),(2,-1),(3,-2),(4,-3));
			At(Birch,(-3,1),(-3,3),(-2,1),(-2,-1),(1,-3),(1,-1),(3,-4),(3,0));
			At(Moss,(-1,0),(-1,1),(-2,2),(-1,-1),(1,0));
			At(Mushroom,(-3,2),(-2,3),(2,-2));
			At(Lantern,(-1,4),(1,3),(3,-1),(-2,4),(2,2),(-1,-2));
			Face(Bench,2,1,-1);
		}
		else if (index == 3)
		{
			plan = plan with { Season = Season.Spring };
			At(Boardwalk,(4,-3),(3,-2),(1,0),(1,1),(0,2),(0,3));
			Face(Footbridge,2,-1,5);
			At(Pavilion,(0,4));
			Face(Spring,3,-4,5);
			At(Channel,(2,-3),(2,-2),(2,0),(2,1));
			At(Lily,(3,-1),(3,0));
			At(Reeds,(4,-1));
			Face(Waterwheel,2,2,1);
			At(Jet,(3,1));
			Face(Spout,4,0,1);
			At(Cherry,(-2,3),(0,-3),(1,-3));
			At(Maple,(-3,1),(-1,-1));
			Face(Willow,-2,1,1);
			At(Hydrangea,(1,2),(-1,4),(-1,1),(4,-4));
			At(Lantern,(3,-3),(0,1));
			Face(Lantern,1,-2,1);
			At(Lavender,(1,3),(-1,3),(1,-1));
			Face(Swing,-1,2,1);
			At(Fern,(-2,4),(-1,0));
			At(Bellflower,(0,-1),(-2,2));
			At(Tulip,(-3,2),(-3,3),(-1,-2));
			At(Daisy,(-3,4),(-1,-3));
			At(Lupin,(0,-2),(2,-4));
		}
		else if (index == 4)
		{
			plan = plan with { Season = Season.Summer };
			At(Stones,(4,-3),(3,-2),(2,-1),(1,0),(0,1),(0,2),(0,3));
			Face(Greenhouse,1,2,1);
			At(Stones,(0,4),(-1,4));
			At(Fence,(-4,3),(-4,4),(-3,4),(-2,4),(1,3),(2,2));
			Face(Windmill,-3,3,1);
			At(Sunflower,(2,1));
			Face(Sunflower,-4,2,1);
			Face(Sunflower,-3,2,1);
			Face(Sunflower,-2,3,1);
			Face(Sunflower,4,-4,1);
			At(Pumpkin,(1,1),(2,0),(3,0));
			At(Tomato,(-2,2),(-1,2),(-1,3));
			At(Currant,(-3,1),(-2,1),(2,-4));
			At(Strawberry,(-1,0),(-1,1),(0,-1),(1,-1));
			At(Apple,(-3,0),(-1,-2),(1,-4));
			Face(Well,3,-4,1);
			At(Channel,(2,-3),(1,-2),(1,-3),(2,-2),(-1,-1),(0,-2));
			At(Pond,(0,-3));
			Face(Spout,-2,0,1);
			At(Hedge,(4,-2),(4,-1),(4,0),(3,1));
			At(Poppy,(-4,1),(0,-4),(-1,-3));
			At(Daisy,(-4,0),(-2,-1),(3,-3));
		}
		else if (index == 5)
		{
			plan = plan with { Season = Season.Summer, Evening = true };
			At(Boardwalk,(4,-3),(3,-2),(2,-1),(2,0),(1,1),(0,2),(-1,2),(-2,2));
			Face(Pavilion,-3,3,1);
			At(Firepit,(1,2));
			Face(Bench,0,3,2);
			Face(Bench,2,1,5);
			Face(Swing,-2,3,2);
			At(Garland,(4,-2),(4,-1),(3,0),(2,2),(0,4),(-1,4),(-3,4),(-4,3),(-4,2),(-3,1),(-1,1),(0,1),(1,0),(1,-1),
				(3,-3));
			At(Lantern,(4,-4),(4,0),(3,1),(1,3),(-2,4),(-4,4),(-2,1),(2,-2),(3,-4));
			At(Lavender,(1,-2),(3,-1),(-1,3),(-1,0),(-4,1));
			Face(Willow,-3,0,1);
			At(Bellflower,(-2,0),(-3,2),(0,-1),(1,-3));
			At(Well,(0,-3));
			At(Channel,(-1,-2),(-2,-1));
			At(Lily,(0,-2));
			At(Jet,(-1,-1));
			At(Cherry,(-1,-3),(2,-4));
			At(Lupin,(0,-4),(1,-4));
		}
		else if (index == 6)
		{
			plan = plan with { Season = Season.Autumn, Weather = GardenWeather.Mist };
			At(Boardwalk,(4,-3),(3,-2),(1,0),(0,1),(-1,1),(-2,1),(-2,3));
			At(Footbridge,(-2,2));
			Face(Footbridge,2,-1,2);
			Face(Pavilion,-3,3,1);
			Face(Spring,2,-4,1);
			At(Channel,(2,-3),(2,-2),(2,0),(1,1),(-1,2),(-3,2),(3,0));
			At(Pond,(0,2),(1,2),(-4,2));
			At(Reeds,(3,-1),(-1,3),(3,1));
			Face(Reeds,0,3,1);
			Face(Reeds,4,-1,1);
			Face(Reeds,-4,3,1);
			At(Lily,(2,1),(1,3),(-4,4));
			Face(Waterwheel,2,2,1);
			Face(Swing,0,4,1);
			Face(Bench,-2,4,1);
			Face(Bench,4,0,5);
			At(Fern,(4,-2),(-1,-1),(-2,0),(-3,4));
			Face(Willow,-3,1,1);
			Face(Willow,0,-1,1);
			Face(Willow,4,-4,5);
			At(Maple,(-1,-2),(1,-3),(-4,1),(-2,-1));
			At(Hydrangea,(1,-1),(-3,0),(-1,0),(3,-4));
			At(Lantern,(3,-3),(1,-2),(-1,4));
			At(Bellflower,(-1,-3),(0,-4));
		}
		else if (index == 7)
		{
			plan = plan with { Season = Season.Winter, Evening = true, Weather = GardenWeather.Shower };
			At(Stones,(4,-3),(3,-2),(2,-1),(1,0),(0,1),(-1,2),(-2,2),(-2,3),(-1,3),(0,3),(1,2),(2,1),(2,0));
			At(Firepit,(0,2));
			Face(Bench,1,1,5);
			Face(Bench,-1,1,1);
			At(Garland,(3,-1),(4,-1),(4,-4),(0,4),(-1,4),(-3,4));
			At(Lantern,(4,-2),(3,-3),(1,3),(2,2),(-2,4),(-3,3),(-3,2));
			Face(Pavilion,-2,1,1);
			At(Fir,(-4,1),(-4,3),(-2,-1),(1,-2),(3,-4),(-1,-3));
			At(Maple,(-3,1),(1,-4),(4,0));
			At(Hedge,(-3,0),(-2,0),(-1,-1),(0,-1),(1,-1),(2,-2),(2,-3));
			Face(Windmill,3,1,1);
			At(Fern,(-1,0),(-4,2));
			At(Spring,(0,-4));
			At(Channel,(0,-3));
			Face(Waterwheel,0,-2,1);
			At(Hydrangea,(-4,4),(3,0),(-1,-2),(2,-4));
		}
		else if (index == 8)
		{
			plan = plan with { Season = Season.Spring, Weather = GardenWeather.Shower };
			At(Daisy,(0,1),(1,0),(1,-1),(0,-1),(-1,0),(-1,1));
			At(Tulip,(0,2),(2,2),(2,-4),(0,-2),(-4,2));
			At(Bellflower,(1,1),(-1,-1));
			At(Stones,(0,3),(1,2),(2,1),(3,-1),(3,-2),(3,-3),(2,-3),(1,-3),(-1,-2),(-2,-1),(-3,0),(-3,1),(-3,2),
				(-2,3),(-1,3));
			At(Windmill,(0,4));
			Face(Windmill,4,0,1);
			Face(Windmill,4,-4,2);
			Face(Windmill,0,-4,3);
			Face(Windmill,-4,0,4);
			Face(Windmill,-4,4,5);
			At(Boardwalk,(3,1),(4,-3),(1,-4),(-3,-1),(-4,3),(-1,4));
			At(Lavender,(1,-2),(-1,2),(1,3),(4,-1),(3,-4),(-1,-3),(-4,1),(-3,4));
			At(Poppy,(2,0),(-2,0));
			At(Hydrangea,(2,-1),(-2,1));
			Face(Arbor,3,0,1);
			Face(Arbor,0,-3,3);
			Face(Arbor,-3,3,5);
			Face(Sunflower,4,-2,1);
			Face(Sunflower,-2,-2,3);
			Face(Sunflower,-2,4,5);
			At(Lupin,(2,-2),(-2,2));
		}
		return plan;
	}
}
