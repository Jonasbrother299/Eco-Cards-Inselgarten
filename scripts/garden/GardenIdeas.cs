using static GardenTool;

internal static class GardenIdeas
{
	public static readonly string[] Titles = { "Rosengang", "Abendrunde", "Winterbrunnen" };

	// Positions are defined on the same axial board as the player brushes.
	public static GardenPlan Make(int index)
	{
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
		else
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
		return plan;
	}
}
