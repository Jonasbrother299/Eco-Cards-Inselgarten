using static GardenTool;

internal static partial class GardenGifts
{
	private static GardenPlan Master(Season season)
	{
		var plan = new GardenPlan { Season=season };
		void Place(GardenTool tool,int face,params (int Q,int R)[] places)
		{
			foreach (var (q,r) in places) plan = plan.Place(new(q,r),new(tool,face));
		}

		void Dye(int tint,params (int Q,int R)[] places)
		{
			foreach (var (q,r) in places)
			{
				var at=new HexCoord(q,r);
				plan=plan.Place(at,plan.At(at) with { Tint=tint });
			}
		}

		if (season==Season.Spring)
		{
			// Tulpenkai
			Place(Boardwalk,0,(4,-3),(3,-2),(2,-1),(0,1),(-1,2),(-2,3),(-3,4));
			Place(Footbridge,2,(1,0));
			Place(Pavilion,2,(-3,3));
			Place(Spring,1,(1,-4));
			Place(Channel,0,(1,-3),(1,-2),(1,-1),(1,1),(1,2));
			Place(Waterwheel,1,(1,3));
			Place(Windmill,1,(-3,1));
			Place(Tulip,0,(4,-4),(3,-3),(2,-2),(0,-1),(-1,0),(-2,1),(-3,2),(-4,3),(3,-1),(2,0),(0,2),(-1,3),(-2,4));
			Place(Lavender,0,(4,-2),(3,0),(2,1),(0,3),(-1,4),(0,-2),(-1,-1),(-2,0));
			Place(Daisy,0,(3,-4),(-2,2),(3,1),(2,2));
			Place(Hedge,0,(4,-1),(4,0),(0,-4),(0,-3),(-1,-3));
			Place(Cherry,0,(-2,-2),(-3,-1));
			Place(Bench,0,(2,-4));
			Place(Bench,1,(-4,4));
			Place(Lantern,0,(2,-3),(-4,2),(0,4),(-1,1));
			Place(Poppy,0,(-3,0),(-4,1),(-1,-2));
			Dye(2,(4,-4),(2,-2),(-1,0),(-3,2),(3,-1),(0,2),(-2,4));
			Dye(6,(3,-3),(0,-1),(-4,3),(-1,3),(-3,1));
			Dye(1,(-3,3));
		}
		else if (season==Season.Summer)
		{
			// Seerosensee
			plan = plan with { Evening=true };
			Place(Boardwalk,0,(4,-3),(3,-2),(2,-1),(2,0),(2,1),(1,2),(-1,3),(-2,3),(-3,3),(1,3));
			Place(Footbridge,1,(0,3));
			Place(Pavilion,1,(-3,2));
			Place(Spring,1,(-2,0));
			Place(Reeds,0,(-1,0),(1,-1),(-3,4),(0,-1),(-4,3));
			Place(Lily,0,(1,0),(1,1),(-1,1),(-2,1),(-2,2),(0,4),(1,-2));
			Place(Jet,0,(0,1));
			Place(Pond,0,(-1,2),(0,2),(0,-2),(-1,4),(-2,4),(-4,4));
			Place(Spout,0,(0,-3));
			Place(Willow,1,(-1,-2));
			Place(Willow,5,(-3,1),(3,-4));
			Place(Lantern,0,(1,-3),(3,-3),(2,2));
			Place(Garland,0,(3,1),(3,0),(3,-1));
			Place(Swing,1,(4,0));
			Place(Hydrangea,0,(-3,0),(-1,-1),(2,-2),(4,-1));
			Place(Fern,0,(-4,2),(4,-2),(2,-4),(-1,-3));
			Place(Bellflower,0,(-4,1),(4,-4),(0,-4));
			Place(Lupin,0,(-2,-1),(-3,-1),(2,-3));
			Dye(6,(1,1),(-1,1),(-2,2),(1,-2));
			Dye(5,(-2,1),(3,1),(3,-1));
			Dye(4,(-3,2),(3,0),(2,-2));
		}
		else if (season==Season.Autumn)
		{
			// Mostgarten
			plan = plan with { Weather=GardenWeather.Mist };
			Place(Stones,0,(4,-3),(3,-2),(2,-1),(1,0),(1,1),(1,2),(0,3),(-1,3),(-2,3),(-2,2),(-2,1),(-2,0),(-1,-1),(0,-2),(1,-2));
			Place(Arbor,2,(2,-2));
			Place(Greenhouse,1,(-3,3));
			Place(Well,0,(-4,2));
			Place(Channel,0,(-3,1),(-3,0),(-4,1),(-4,0));
			Place(Spout,0,(-3,-1));
			Place(Apple,0,(-2,-2),(0,-4),(2,-4),(-1,0),(0,2),(2,0));
			Place(Hedge,0,(4,-4),(3,-4),(3,-3),(4,-2),(4,-1));
			Place(Bench,2,(-1,2));
			Place(Bench,3,(0,4));
			Place(Firepit,0,(-1,1));
			Place(Pumpkin,0,(1,-1),(0,-1),(0,1),(3,-1),(-1,4));
			Place(Sunflower,1,(1,3),(2,2),(3,1),(-2,4));
			Place(Currant,0,(-2,-1),(-1,-2),(0,-3),(1,-3));
			Place(Fence,0,(-3,4),(-4,4));
			Place(Lantern,0,(1,-4),(-1,-3));
			Place(Garland,0,(3,0),(4,0));
			Place(Daisy,0,(2,1),(2,-3));
			Place(Strawberry,0,(-3,2),(-4,3));
			Dye(3,(-3,3),(-3,4),(-4,4));
			Dye(1,(2,-2),(2,2));
			Dye(2,(-1,2),(0,4));
		}
		else
		{
			// Sternenmühle
			plan = plan with { Evening=true, Weather=GardenWeather.Shower };
			Place(Boardwalk,0,(4,-3),(3,-2),(2,-1),(1,0),(1,1),(0,2),(-1,2),(-2,3),(-3,3));
			Place(Pavilion,1,(-3,4));
			Place(Firepit,0,(0,1),(-2,2));
			Place(Swing,1,(1,2));
			Place(Bench,3,(-1,3));
			Place(Bench,4,(2,0));
			Place(Garland,0,(-4,4),(-4,3),(-4,2),(-3,1),(-2,0),(2,2),(3,1),(3,0),(3,-1),(4,-2));
			Place(Fir,0,(-4,1),(-3,2),(-2,-1),(-1,-2),(0,-3),(2,-4),(4,-4));
			Place(Birch,0,(-3,0),(-1,-3),(1,-4));
			Place(Maple,0,(-2,-2));
			Place(Windmill,1,(-2,1),(1,-3));
			Place(Spring,5,(3,-4));
			Place(Channel,0,(2,-3),(1,-2),(0,-1),(-1,0));
			Place(Lily,0,(2,-2));
			Place(Waterwheel,1,(-1,1));
			Place(Jet,0,(-1,-1));
			Place(Lantern,0,(2,1),(1,-1),(3,-3),(-4,0),(0,3));
			Place(Fence,0,(-2,4),(-1,4),(0,4),(1,3));
			Place(Hedge,0,(4,0),(4,-1));
			Dye(6,(-2,1),(1,-3),(2,-2),(-2,4),(-1,4),(0,4),(1,3));
			Dye(4,(-3,4),(-1,3),(2,0));
			Dye(2,(-4,4),(-4,3),(-4,2),(-3,1),(-2,0));
		}
		return plan;
	}
}
