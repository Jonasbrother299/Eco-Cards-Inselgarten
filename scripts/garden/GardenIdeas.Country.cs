using static GardenTool;

internal static partial class GardenIdeas
{
	private static GardenPlan Country(int index)
	{
		var plan=new GardenPlan();
		void Set(GardenTool tool,int turn,int tint,params (int Q,int R)[] places)
		{
			foreach (var (q,r) in places) plan=plan.Place(new(q,r),new(tool,turn,tint));
		}
		void Rim(GardenRim rim,params (int Q,int R)[] places)
		{
			foreach (var (q,r) in places)
			{
				var p=new HexCoord(q,r);
				plan=plan.Place(p,plan.At(p) with { Rim=rim });
			}
		}
		if (index==18)
		{
			plan=plan with { Season=Season.Spring };
			Set(Birch,0,0,(2,-4));
			Set(Stones,0,0,(4,-3),(0,-2),(1,-2),(2,-2),(3,-2),(-1,-1),(2,-1),(-2,0),(1,0),(-2,1),(0,1),(-2,2),(-1,2),(0,2));
			Set(Lantern,0,0,(-4,4));
			Set(Bench,1,0,(-1,0));
			Set(Arbor,0,5,(-1,3));
			Set(Well,1,0,(1,-3));
			Set(Bellflower,0,5,(1,-4));
			Set(Fern,0,0,(3,-4));
			Set(Pavilion,0,5,(-1,4));
			Set(Swing,1,6,(-3,2));
			Set(Daffodil,0,0,(3,-3),(4,-1));
			Set(Daffodil,1,0,(-4,1));
			Set(Daffodil,4,0,(1,1));
			Set(Daffodil,0,6,(-3,4));
			Set(Cornflower,0,0,(-3,-1),(2,0),(-4,2));
			Set(Cornflower,0,5,(2,2));
			Set(Foxglove,1,5,(-1,-3));
			Set(Foxglove,1,0,(-3,0),(1,2));
			Set(Foxglove,5,0,(4,0));
			Set(Peony,0,1,(-1,-2),(-1,1));
			Set(Peony,0,0,(0,-1),(-3,3),(-2,4));
			Set(Peony,0,6,(3,0));
			Set(Magnolia,0,0,(0,-3),(1,-1),(-2,3));
			Set(Magnolia,0,6,(2,-3),(-3,1),(2,1));
			Set(Magnolia,0,5,(-2,-1),(3,-1),(0,3));
			Rim(GardenRim.Chickweed,(2,-4),(1,1),(-3,4),(3,0),(-3,3),(-2,4));
			Rim(GardenRim.Star,(1,-4),(-1,-3),(-3,-1),(2,0),(-4,2),(2,2));
			Rim(GardenRim.Crocus,(0,-3),(2,-3),(-2,-1),(1,-1),(3,-1),(-3,1),(2,1),(-2,3),(0,3),(-1,4));
			Rim(GardenRim.Pebble,(4,-3),(0,-2),(1,-2),(2,-2),(3,-2),(-1,-1),(2,-1),(-2,0),(1,0),(-2,1),(0,1),(-2,2),(-1,2),(0,2),(-1,-2),(-1,1),(-1,3));
		}
		else if (index==19)
		{
			plan=plan with { Season=Season.Summer };
			Set(Stones,0,0,(4,-3),(3,-2),(2,-1),(1,0),(2,0),(-1,1),(0,1),(2,1),(-2,2),(0,2),(1,2));
			Set(Lantern,0,0,(4,0));
			Set(Bench,0,0,(-1,0));
			Set(Bench,1,6,(-1,3));
			Set(Well,1,0,(-3,-1));
			Set(Well,1,6,(-3,3));
			Set(Lavender,0,0,(1,-4),(-1,-2),(4,-2),(-2,1),(0,3));
			Set(Sunflower,0,0,(-1,4));
			Set(Apple,0,0,(-2,-2));
			Set(Garland,0,4,(3,0));
			Set(Spring,1,0,(2,-4));
			Set(Channel,0,0,(1,-3),(0,-2),(-1,-1),(-3,0));
			Set(Spout,2,0,(-2,0));
			Set(Market,0,3,(2,-2));
			Set(Market,1,2,(1,-1));
			Set(Market,1,0,(-3,2));
			Set(Market,3,4,(1,3));
			Set(Pergola,1,4,(-1,2));
			Set(Parasol,4,4,(3,-1));
			Set(Parasol,4,2,(1,1));
			Set(Foxglove,0,0,(3,-3));
			Set(Lemon,0,2,(3,-4),(-2,-1));
			Set(Lemon,0,4,(0,-3),(1,-2),(-3,1),(2,2),(-3,4));
			Set(Carrot,1,0,(2,-3),(-4,0),(-4,3));
			Set(Carrot,3,0,(-4,2));
			Set(Mint,0,0,(0,-1),(-4,1),(-2,3));
			Rim(GardenRim.Star,(1,-4));
			Rim(GardenRim.Feather,(-2,-2));
			Rim(GardenRim.Pebble,(3,-4),(0,-3),(1,-2),(-2,-1),(-3,1),(2,2),(-3,4),(4,-3),(3,-2),(2,-1),(1,0),(2,0),(-1,1),(0,1),(2,1),(-2,2),(0,2),(1,2),(2,-2),(1,-1),(-3,2),(1,3),(-1,2));
			Rim(GardenRim.Wicker,(-4,2),(-4,3));
		}
		else
		{
			plan=plan with { Season=Season.Summer };
			Set(Flower,0,0,(4,-2));
			Set(Stones,0,0,(4,-3),(3,-2),(2,-1),(1,0),(2,0),(0,1),(-1,2),(-2,3));
			Set(Lantern,0,0,(-1,3));
			Set(Bench,4,0,(3,0));
			Set(Lavender,0,0,(4,0));
			Set(Sunflower,0,0,(0,-4),(-4,2));
			Set(Sunflower,5,0,(3,-1));
			Set(Poppy,0,0,(-3,3),(-2,4));
			Set(Boardwalk,0,0,(1,1),(2,1),(2,2),(0,4));
			Set(Garland,0,2,(0,2));
			Set(Spring,1,0,(3,-3));
			Set(Spring,0,0,(-1,4));
			Set(Channel,0,0,(2,-2),(1,-1));
			Set(Lily,0,0,(1,2));
			Set(Reeds,0,0,(0,3));
			Set(Footbridge,2,0,(1,3));
			Set(Cottage,2,0,(-3,4));
			Set(Windtower,4,0,(2,-3),(0,-2));
			Set(Windtower,5,0,(-2,2));
			Set(Cornflower,0,0,(3,-4),(-2,-2),(1,-2),(-4,0),(-1,0),(-1,1),(3,1));
			Set(Wheat,0,0,(1,-4),(2,-4),(-1,-3),(0,-3),(1,-3),(-1,-2),(-3,-1),(-2,-1),(-1,-1),(0,-1),(-3,0),(-2,0),(-3,1),(-2,1),(-3,2));
			Rim(GardenRim.Pebble,(4,-3),(-3,4));
			Rim(GardenRim.Wicker,(2,-3),(0,-2),(-2,2));
			Rim(GardenRim.Light,(3,-2),(2,-1),(1,0),(2,0),(0,1),(-1,2),(-2,3),(1,1),(2,1),(2,2),(0,4),(1,3));
		}
		return plan;
	}
}
