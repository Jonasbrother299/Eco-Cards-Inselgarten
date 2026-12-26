using static GardenTool;

internal static partial class GardenIdeas
{
	private static GardenPlan Village(int index)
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
		if (index==21)
		{
			plan=plan with { Season=Season.Autumn, Evening=true };
			Set(Birch,0,0,(-1,-3));
			Set(Lantern,0,0,(4,-4));
			Set(Bench,1,0,(-4,2));
			Set(Lavender,0,0,(-4,1),(3,1));
			Set(Bellflower,0,5,(3,-4));
			Set(Cherry,0,0,(-2,-1));
			Set(Apple,0,0,(-3,0));
			Set(Maple,0,0,(1,-4),(-2,-2),(0,4));
			Set(Fir,0,0,(-3,-1));
			Set(Willow,1,0,(3,-3));
			Set(Greenhouse,1,0,(-1,-1));
			Set(Spring,1,0,(0,-3));
			Set(Channel,0,0,(1,-3));
			Set(Pond,0,0,(0,-2));
			Set(Lily,0,4,(2,-3));
			Set(Reeds,0,0,(-1,-2));
			Set(Rose,0,0,(4,-1),(2,2),(-2,4));
			Set(Iris,0,5,(1,-2));
			Set(Lotus,0,0,(2,-2),(1,-1));
			Set(Marigold,0,0,(0,-1));
			Set(Daffodil,1,0,(4,-2));
			Set(Cornflower,0,0,(-4,4));
			Set(Plaza,0,0,(4,-3),(2,-1),(-2,0),(-1,0),(1,0),(2,0),(-1,1),(-1,2),(0,2),(1,2),(-3,3),(-2,3),(-1,3));
			Set(Arcade,2,4,(3,-2),(0,1));
			Set(Arcade,1,6,(-2,1));
			Set(Townhouse,5,0,(3,-1),(1,1));
			Set(Townhouse,1,4,(-3,1));
			Set(Townhouse,0,0,(-3,2));
			Set(Townhouse,4,0,(0,3));
			Set(Townhouse,3,4,(-3,4));
			Set(Bistro,3,4,(3,0));
			Set(Bistro,4,4,(-1,4));
			Set(FlowerCart,4,0,(2,1));
			Set(Clocktower,0,4,(-2,2));
			Rim(GardenRim.Chickweed,(1,-4),(-2,-2),(0,4),(1,1),(-3,2),(2,2),(-2,4),(-3,0));
			Rim(GardenRim.Star,(3,-4));
			Rim(GardenRim.Crocus,(3,0),(-1,4));
			Rim(GardenRim.Pebble,(-2,0),(-1,0),(-1,1),(-2,1),(-3,1),(0,3),(-3,4));
			Rim(GardenRim.Light,(4,-3),(2,-1),(1,0),(2,0),(-1,2),(0,2),(1,2),(-3,3),(-2,3),(-1,3),(3,-2),(0,1),(-2,2));
		}
		else if (index==22)
		{
			plan=plan with { Season=Season.Summer };
			Set(Flower,0,0,(3,-3));
			Set(Well,0,0,(2,0));
			Set(Well,0,6,(-2,4));
			Set(Lavender,0,0,(4,-2),(1,3));
			Set(Sunflower,1,0,(0,-4));
			Set(Sunflower,5,0,(-4,1));
			Set(Spring,1,0,(2,-3));
			Set(Channel,0,0,(1,-3),(0,-2),(-1,-1));
			Set(Rose,0,0,(1,-1));
			Set(Windtower,1,0,(0,-3));
			Set(Windtower,5,1,(-2,1));
			Set(Daffodil,1,0,(4,-1));
			Set(Cornflower,0,0,(4,-4),(-2,-2),(-1,0),(-3,2));
			Set(Peony,0,0,(3,1));
			Set(Lemon,0,4,(2,1),(-4,4));
			Set(Wheat,0,0,(1,-4),(2,-4),(3,-4),(-1,-3),(-1,-2),(1,-2),(-3,-1),(-2,-1),(0,-1),(-3,0),(-2,0),(-3,1),(-4,2));
			Set(Mint,0,0,(3,0),(-3,4));
			Set(Plaza,0,0,(4,-3),(3,-2),(2,-1),(-1,1),(0,1),(-2,2),(0,2),(-2,3),(0,3));
			Set(Arcade,2,0,(1,0));
			Set(Townhouse,0,0,(2,-2));
			Set(Townhouse,1,0,(-3,3));
			Set(Townhouse,2,0,(-1,4));
			Set(Bakery,1,0,(-1,2));
			Set(Cafe,5,5,(1,1));
			Set(Bistro,0,4,(3,-1));
			Set(Bistro,1,4,(1,2));
			Set(Bistro,2,6,(2,2));
			Set(Bistro,1,1,(-1,3));
			Rim(GardenRim.Chickweed,(1,1));
			Rim(GardenRim.Star,(0,-3),(4,-2));
			Rim(GardenRim.Crocus,(2,0),(2,1));
			Rim(GardenRim.Pebble,(4,-3),(3,-2),(2,-1),(-3,3),(-1,4),(3,-1),(1,2),(-1,3));
			Rim(GardenRim.Wicker,(-2,1));
		}
		else
		{
			plan=plan with { Season=Season.Spring };
			Set(Birch,0,0,(-3,-1));
			Set(Lantern,0,0,(-4,4));
			Set(Bench,4,0,(2,2));
			Set(Lavender,0,0,(3,-4),(1,3));
			Set(Bellflower,0,0,(-1,-2));
			Set(Tulip,0,0,(2,-4));
			Set(Tulip,0,4,(-1,1));
			Set(Daisy,0,0,(3,0));
			Set(Hydrangea,0,0,(1,-3),(-4,0));
			Set(Lupin,0,0,(-4,1));
			Set(Cherry,0,0,(3,-3));
			Set(Apple,0,0,(-1,-3));
			Set(Greenhouse,1,0,(-3,2));
			Set(Spring,1,0,(2,-3),(-3,0));
			Set(Channel,0,0,(1,-2),(-2,1));
			Set(Pond,0,0,(-1,-1));
			Set(Rose,0,0,(-1,0),(-4,2));
			Set(Parasol,1,0,(-3,4));
			Set(Iris,0,6,(0,-2));
			Set(Lotus,0,5,(-2,0));
			Set(Daffodil,0,0,(4,-2));
			Set(Daffodil,1,0,(0,-1));
			Set(Cornflower,0,0,(1,-1),(3,1));
			Set(Foxglove,1,5,(0,-3));
			Set(Foxglove,1,0,(-2,-1));
			Set(Peony,0,0,(2,-2),(-3,1),(0,4));
			Set(Magnolia,0,0,(1,-4));
			Set(Magnolia,0,6,(3,-1));
			Set(Plaza,0,0,(4,-3),(3,-2),(1,0),(2,0),(0,1),(1,1),(-2,2),(-1,2),(-3,3),(-1,3),(0,3),(-2,4));
			Set(Arcade,2,6,(2,-1));
			Set(Townhouse,3,4,(-1,4));
			Set(Florist,0,5,(0,2));
			Set(FlowerCart,1,4,(2,1));
			Set(FlowerCart,1,0,(1,2));
			Set(FlowerCart,1,5,(-2,3));
			Rim(GardenRim.Chickweed,(-4,0),(4,-2),(3,0),(1,2),(-3,2));
			Rim(GardenRim.Star,(2,-4),(3,-4));
			Rim(GardenRim.Crocus,(1,-4),(3,-1),(3,-3));
			Rim(GardenRim.Feather,(-1,-3));
			Rim(GardenRim.Clover,(-1,1));
			Rim(GardenRim.Pebble,(0,-3),(4,-3),(3,-2),(1,0),(2,0),(1,1),(-3,1),(0,2),(-1,4));
		}
		return plan;
	}
}
