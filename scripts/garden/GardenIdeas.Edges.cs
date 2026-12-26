using static GardenTool;

internal static partial class GardenIdeas
{
	private static GardenPlan Edged(int index)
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
		if (index==12)
		{
			plan=plan with { Season=Season.Summer };
			Set(Stones,0,0,(4,-3),(2,-1),(1,0),(0,1),(-1,1),(-2,1),(-2,0),(-2,-1),(-1,-1),(0,-1),(1,-1));
			Set(Gate,2,2,(3,-2));
			Set(Wall,0,0,(3,-3),(3,-4),(3,-1),(3,0),(2,1));
			Set(Greenhouse,1,3,(-3,-1));
			Set(Cottage,0,2,(1,-2));
			Set(Well,1,0,(-1,0));
			Set(Bench,1,3,(-3,0));
			Set(Channel,0,0,(-4,1),(-3,1),(0,-3),(0,-2),(2,-3),(2,-2),(-2,2),(0,2),(1,1),(-1,2));
			Set(Footbridge,2,3,(-3,2));
			Set(Boardwalk,0,0,(-4,3));
			Set(Spring,1,0,(-4,0),(2,-4));
			Set(Spout,1,0,(-1,-2));
			Set(Raised,2,0,(-3,3),(-2,3));
			Set(Raised,1,0,(-1,3),(0,3));
			Set(Tomato,0,0,(-2,-2),(2,0));
			Set(Pumpkin,0,0,(1,2),(-4,2));
			Set(Apple,0,0,(-1,-3),(0,-4),(1,-4));
			Set(Strawberry,0,0,(-2,4),(-1,4),(1,3));
			Set(Sunflower,0,0,(0,4),(-3,4),(4,-4),(4,-2));
			Set(Lily,0,6,(1,-3));
			Set(Windmill,5,2,(2,2));
			Set(Parasol,1,3,(-4,4));
			Set(Lavender,0,0,(3,1),(4,0),(4,-1));
			Rim(GardenRim.Chickweed,(4,0),(4,-1),(4,-2),(3,1),(2,2),(4,-4));
			Rim(GardenRim.Pebble,(4,-3),(2,-1),(1,0),(0,1),(-1,1),(-2,1),(-2,0),(-2,-1),(-1,-1),(0,-1),(1,-1),(-4,3),(-1,0));
			Rim(GardenRim.Wicker,(-3,3),(-2,3),(-1,3),(0,3),(1,2),(-4,2),(-2,4),(-1,4),(1,3),(-3,4),(0,4));
			Rim(GardenRim.Timber,(-1,-3),(0,-4),(1,-4),(-2,-2),(2,0),(1,-2),(-3,-1),(-3,0));
		}
		else if (index==13)
		{
			plan=plan with { Season=Season.Summer, Evening=true };
			Set(Boardwalk,0,0,(4,-3),(3,-2),(1,0),(0,1),(-1,1),(-2,1),(-3,2),(-2,2),(-1,2),(-3,4));
			Set(Footbridge,2,4,(2,-1));
			Set(Footbridge,0,4,(-3,3));
			Set(Pavilion,1,4,(-3,1));
			Set(Spring,1,0,(2,-4));
			Set(Channel,0,0,(2,-3),(2,-2),(-4,3));
			Set(Lily,0,4,(2,0),(1,1),(1,3),(0,3));
			Set(Lily,0,6,(0,2));
			Set(Lily,0,5,(-2,3),(3,0));
			Set(Pond,0,0,(2,1),(-1,3),(2,2));
			Set(Jet,0,0,(1,2));
			Set(Reeds,2,0,(-4,4),(3,1),(-2,4));
			Set(Reeds,1,0,(0,4),(3,-1));
			Set(Willow,1,0,(-4,2));
			Set(Willow,5,0,(4,-2));
			Set(Willow,0,0,(0,-2));
			Set(Birch,0,0,(-3,-1),(-2,-2),(0,-4));
			Set(Lantern,0,0,(1,-2),(4,-1),(0,-3),(4,-4));
			Set(Bench,3,4,(-1,4));
			Set(Bench,0,4,(-2,0));
			Set(Hydrangea,0,4,(-3,0),(-4,0),(1,-3));
			Set(Hydrangea,0,6,(-4,1));
			Set(Hydrangea,0,5,(1,-1),(-1,0));
			Set(Fern,0,0,(-1,-1),(-2,-1));
			Set(Cherry,0,0,(-1,-3),(3,-4));
			Set(Garland,0,4,(1,-4));
			Set(Garland,0,6,(3,-3),(4,0));
			Set(Bellflower,0,6,(-1,-2),(0,-1));
			Rim(GardenRim.Chickweed,(-1,-3),(3,-4),(-3,-1),(-2,-2),(0,-4),(-1,4),(-2,0),(1,-2),(4,-1),(0,-3),(4,-4));
			Rim(GardenRim.Star,(-3,0),(-4,0),(-4,1),(1,-1),(-1,0),(1,-3),(-4,2),(4,-2),(0,-2),(-1,-1),(-2,-1),(-1,-2),(0,-1));
			Rim(GardenRim.Light,(4,-3),(3,-2),(1,0),(0,1),(-1,1),(-2,1),(-3,2),(-2,2),(-1,2),(-3,4),(-3,1),(2,-1),(-3,3));
		}
		else
		{
			plan=plan with { Season=Season.Spring };
			Set(Stones,0,0,(4,-3),(3,-2),(2,-1),(1,0),(1,2),(0,2),(-1,2),(-2,2),(-2,0),(-2,-1),(-1,-2),(0,-2),(2,-2));
			Set(Arbor,0,6,(-2,1));
			Set(Arbor,1,5,(1,-2));
			Set(Arbor,3,6,(1,1));
			Set(Swing,0,2,(0,1));
			Set(Swing,5,3,(-1,-1));
			Set(Bench,1,3,(-3,2));
			Set(Bench,5,6,(2,0));
			Set(Well,0,5,(0,-1));
			Set(Lily,0,0,(-1,0),(1,-1));
			Set(Cherry,0,0,(-4,2),(-3,1),(-2,-2),(1,-4),(3,-4),(3,0));
			Set(Apple,0,0,(-3,-1),(-1,-3),(2,-3),(4,-1));
			Set(Windmill,1,6,(-3,4));
			Set(Windmill,0,1,(0,4));
			Set(Windmill,5,5,(4,-4));
			Set(Parasol,1,5,(-2,3));
			Set(Tulip,0,5,(0,3));
			Set(Tulip,0,6,(-4,3));
			Set(Tulip,0,1,(1,-3),(3,-3));
			Set(Tulip,0,2,(4,-2));
			Set(Daisy,0,0,(1,3),(4,0),(-4,4),(-3,3),(-1,1),(0,-4),(-4,1));
			Set(Bellflower,0,5,(-3,0),(-4,0),(0,-3));
			Set(Bellflower,0,6,(2,-4));
			Set(Poppy,0,0,(2,1),(2,2),(3,1),(-2,4),(-1,4),(-1,3),(3,-1));
			Rim(GardenRim.Chickweed,(0,1),(-1,-1),(-3,2),(2,0),(-2,1),(1,-2),(1,1),(-2,3));
			Rim(GardenRim.Star,(-3,4),(0,4),(4,-4),(-3,0),(-4,0),(0,-3),(2,-4));
			Rim(GardenRim.Crocus,(-4,2),(-3,1),(-2,-2),(1,-4),(3,-4),(3,0),(0,3),(-4,3),(1,-3),(3,-3),(4,-2));
			Rim(GardenRim.Feather,(-3,-1),(-1,-3),(2,-3),(4,-1),(1,3),(4,0),(-4,4),(-3,3),(-1,1),(0,-4),(-4,1));
			Rim(GardenRim.Clover,(2,1),(2,2),(3,1),(-2,4),(-1,4),(-1,3),(3,-1));
		}
		return plan;
	}
}
