using static GardenTool;

internal readonly record struct GardenGift(int Index)
{
	internal int First => Index*2;
	internal int Page => First/RillPuzzle.PerPage;
	internal Season Season => (Season)(Index%4);
}

// Two mill puzzles earn one seasonal plan. Copies use the regular editable
// garden format; neither progress nor medals are transferred with a plan.
internal static partial class GardenGifts
{
	internal static int Count => RillPuzzle.Count/2;

	internal static string Title(GardenGift prize) => prize.Index switch
	{
		4 => "Tulpenkai",
		5 => "Seerosensee",
		6 => "Mostgarten",
		7 => "Sternenmühle",
		_ => Title(prize.Season)
	};

	private static string Title(Season season) => season switch
	{
		Season.Spring => "Rosenlaube",
		Season.Summer => "Quellterrasse",
		Season.Autumn => "Kupferhain",
		_ => "Schneestern"
	};

	internal static GardenPlan Make(GardenGift prize)
	{
		var season = prize.Season;
		if (prize.Page>0) return Master(season);

		var plan = new GardenPlan { Season=season, Evening=season is Season.Autumn or Season.Winter };
		void Row(GardenTool what, params (int Q,int R)[] places)
		{
			foreach (var (q,r) in places)
				plan = plan.Place(new(q,r),new(what,0));
		}
		void Face(GardenTool what,int q,int r,int turn) => plan=plan.Place(new(q,r),new(what,turn));
		if (season==Season.Spring)
		{
			Row(Stones,(4,-3),(2,-1),(0,1),(-1,2),(-2,2),(-2,1),(-2,0));
			Face(Arbor,3,-2,2);
			Face(Arbor,1,0,2);
			Face(Bench,-2,3,2);
			Row(Birch,(-3,4),(-4,2),(-2,-2),(0,-3),(2,-4),(3,0),(0,4));
			Row(Lantern,(3,-3),(2,0),(0,2),(-3,2),(-1,-1));
			Row(Flower,(4,-2),(4,-4),(2,-2),(3,-1),(1,-1),(1,1),(1,2),(0,3),
				(-1,4),(-1,3),(-3,1),(-3,3),(-2,-1),(-1,-2),(-3,0),(1,-3));
			Row(Moss,(0,-1),(-1,0),(-1,1),(-3,-1),(1,-4));
			Row(Mushroom,(-4,4),(1,-2),(-4,3));
			Row(Well,(-2,4));
		}
		else if (season==Season.Summer)
		{
			Row(Stones, (4,-3),(3,-2),(2,-1),(2,0),(1,1),(0,1),(-1,1),(-2,1),
				(-2,0),(-1,-1),(0,-2),(1,-2),(1,-1),(0,3));
			Row(Well,(2,-2),(-1,2));
			Row(Arbor,(0,2));
			Face(Bench,-2,2,2);
			Face(Bench,2,1,3);
			Face(Bench,0,4,3);
			Row(Birch,(-3,3),(-3,1),(-1,-3),(2,-4),(4,-1),(-1,4));
			Row(Moss,(-2,-1),(0,-1),(-1,0),(1,0),(0,-3),(-3,2));
			Row(Mushroom,(2,-3),(-1,-2),(-3,4));
			Row(Flower,(-2,3),(-2,4),(-4,1),(1,2),(1,3),(3,-1),(4,-2),(1,-3),(3,-3),(3,-4),(-2,-2));
			Row(Lantern,(-1,3),(0,-4),(-3,0),(3,1));
		}
		else if (season==Season.Autumn)
		{
			Row(Stones,(4,-3),(3,-2),(2,-1),(1,0),(0,1),(-1,2),(-1,3),
				(0,3),(1,2),(2,1),(3,0),(3,-1),(-1,-1),(-2,0),(-2,1),(-2,2));
			Face(Arbor,3,-2,2);
			Face(Bench,2,2,4);
			Face(Bench,-2,4,2);
			Row(Well,(0,2));
			Row(Lantern,(-1,1),(-1,4),(-3,2),(-2,-1),(1,1),(3,-3),(3,1),(2,-2),(0,-2));
			Row(Mushroom,(-3,3),(-2,3),(-4,1),(1,-2),(0,-4),(-3,0),(3,-4));
			Row(Birch,(-4,3),(-4,2),(-3,-1),(-3,4),(-1,-2),(2,-3),(1,-3),(2,0),(4,-2),(0,4));
			Row(Moss,(0,-1),(1,-1),(-1,0),(2,-4),(-3,1));
			Row(Flower,(1,3),(0,-3),(4,-1),(-4,4));
		}
		else
		{
			// A sixfold garden of ice and warm lights around the old oak.
			void Star(int q,int r,GardenTool tool)
			{
				for (int k=0;k<6;k++)
				{
					Face(tool,q,r,3-k);
					(q,r) = (-r,q+r);
				}
			}
			Star(0,4,Birch);
			Star(0,3,Lantern);
			Star(0,2,Stones);
			Star(1,1,Stones);
			Star(1,2,Bench);
			Star(2,1,Flower);
			Star(0,1,Moss);
			Star(1,3,Stones);
			Star(2,2,Lantern);
			Star(3,1,Mushroom);
			Row(Stones,(4,-3),(3,-2));
		}
		return plan;
	}
}
