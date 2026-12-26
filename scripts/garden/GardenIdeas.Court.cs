using static GardenTool;

internal static partial class GardenIdeas
{
	private static GardenPlan Courtyard(int index)
	{
		var plan=new GardenPlan();
		void Set(GardenTool tool,int turn,int tint,params (int Q,int R)[] places)
		{
			foreach (var (q,r) in places) plan=plan.Place(new(q,r),new(tool,turn,tint));
		}
		if (index==9)
		{
			plan=plan with { Season=Season.Spring };
			Set(Stones,0,0,(4,-3),(3,-2),(1,0),(0,1),(-2,3),(-1,3),(0,3),(0,2),(1,1),(-2,2));
			Set(Gate,2,3,(2,-1));
			Set(Wall,0,0,(2,-2),(2,0),(3,0),(3,1),(1,-2),(1,-3));
			Set(Pergola,5,5,(-1,2));
			Set(Cottage,1,1,(-3,3));
			Set(Rose,0,0,(1,-1),(3,-1),(1,2),(-1,1),(-4,3));
			Set(Rose,0,6,(2,1),(0,-1),(-1,4));
			Set(Rose,0,5,(-2,1));
			Set(Parasol,0,1,(0,4));
			Set(Well,1,3,(-1,0));
			Set(Channel,0,0,(-2,0),(-3,1));
			Set(Lily,0,0,(-4,2),(-3,2));
			Set(Reeds,0,0,(-4,1));
			Set(Hydrangea,0,0,(-3,0),(1,3),(-2,4),(-1,-1));
			Set(Cherry,0,0,(-3,-1),(-4,4),(3,-4));
			Set(Lantern,0,0,(0,-2),(2,-3),(4,-2),(-2,-1));
			Set(Lavender,0,0,(4,-4),(4,-1),(2,2),(-3,4));
			Set(Birch,0,0,(0,-3));
			Set(Fern,0,0,(-1,-2),(3,-3),(0,-4));
			Set(Lupin,0,0,(4,0),(1,-4));
		}
		else if (index==10)
		{
			plan=plan with { Season=Season.Summer };
			Set(Stones,0,0,(4,-3),(3,-2),(2,-1),(1,0),(1,1),(0,1),(-1,1),(-2,1),(-2,2),(-1,2),
				(0,2),(1,2),(2,1),(2,0),(3,-1),(-3,2),(-3,3));
			Set(Market,0,1,(1,-1));
			Set(Market,0,4,(-1,0));
			Set(Market,1,2,(-3,1));
			Set(Raised,1,0,(-2,0),(1,-3));
			Set(Raised,5,0,(3,-3));
			Set(Pumpkin,0,0,(0,-1),(-3,-1));
			Set(Tomato,0,0,(-2,-2),(3,-4));
			Set(Apple,0,0,(0,-3),(-4,1));
			Set(Spring,0,0,(-4,0));
			Set(Channel,0,0,(-3,0),(-2,-1),(-1,-1),(-1,-2),(0,-2),(1,-2),(2,-3),(2,-4));
			Set(Spout,0,0,(2,-2));
			Set(Windmill,1,4,(-1,-3));
			Set(Sunflower,0,0,(1,-4),(4,-4),(4,-2),(2,2));
			Set(Garland,0,4,(4,-1));
			Set(Garland,0,1,(4,0),(-4,3));
			Set(Garland,0,2,(3,1),(-4,4));
			Set(Garland,0,3,(-3,4));
			Set(Parasol,1,2,(0,3));
			Set(Parasol,1,4,(-2,3));
			Set(Lavender,0,0,(3,0),(-2,4));
			Set(Lantern,0,0,(1,3),(-1,3));
			Set(Poppy,0,0,(0,4));
		}
		else
		{
			plan=plan with { Season=Season.Autumn,Evening=true };
			Set(Boardwalk,0,2,(4,-3));
			Set(Boardwalk,0,0,(3,-2),(1,0),(0,1),(-1,2),(-2,2),(-3,3),(-2,3),(0,3),(1,2),(2,1));
			Set(Pergola,2,0,(2,-1));
			Set(Pergola,1,1,(-1,3));
			Set(Pergola,2,1,(1,1));
			Set(Parasol,1,2,(0,4));
			Set(Parasol,5,6,(-3,2));
			Set(Spring,1,0,(-3,-1));
			Set(Channel,0,0,(-2,-1),(-1,-1),(0,-2),(1,-2),(2,-3),(2,-2),(3,-3));
			Set(Jet,0,0,(3,-4));
			Set(Vine,1,0,(-3,0));
			Set(Vine,0,0,(-2,0),(-1,0),(0,-1),(1,-1),(-2,-2),(-1,-2));
			Set(Garland,0,0,(3,-1),(3,0),(2,0),(-1,1),(-2,1),(-3,1));
			Set(Pavilion,1,2,(-3,4));
			Set(Fence,0,0,(-4,2),(-4,3),(-4,4),(-2,4),(-1,4));
			Set(Cottage,5,4,(4,-2));
			Set(Maple,0,0,(-4,1),(0,-4),(4,-4));
			Set(Lantern,0,0,(4,-1),(2,2),(1,3));
			Set(Rose,0,2,(3,1),(4,0));
			Set(Rose,0,0,(1,-4));
		}
		return plan;
	}
}
