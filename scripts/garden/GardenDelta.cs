// The sixty editable fields fit in one word. A brush can affect the
// neighbouring seams. Irrigation and harvests can reach beyond them.
internal readonly record struct GardenDelta(ulong Fields,GardenWater Water,bool Lamps,bool Shore)
{
	private static readonly ulong[] Rings=Neighbourhoods();
	private static ulong[] Neighbourhoods()
	{
		var masks=new ulong[GardenPlan.Fields.Count];
		for (int i=0;i<masks.Length;i++)
		{
			masks[i]=1UL<<i;
			for (int edge=0;edge<6;edge++)
			{
				int neighbor=GardenPlan.IndexOf(HexDirections.GetNeighbor(GardenPlan.Fields[i],edge));
				if (neighbor>=0) masks[i]|=1UL<<neighbor;
			}
		}
		return masks;
	}

	internal bool Touches(HexCoord p)
	{
		int i=GardenPlan.IndexOf(p);
		return i>=0 && (Fields&(1UL<<i))!=0;
	}

	internal static GardenDelta Compare(GardenPlan before,GardenPlan next,GardenWater supply)
	{
		if (before==null || supply==null) return new((1UL<<Rings.Length)-1,new(next),true,true);
		ulong affected=0;
		bool lamps=false, shore=false, flow=false;
		for (int i=0;i<Rings.Length;i++)
		{
			var a=before.AtIndex(i);
			var b=next.AtIndex(i);
			if (a==b) continue;
			bool moved=a.Tool!=b.Tool || a.Turn!=b.Turn || a.Drawbridge!=b.Drawbridge;
			bool linked=moved || a.Rim!=b.Rim || a.Path || a.Border || a.Lamp;
			affected|=linked ? Rings[i] : 1UL<<i;
			lamps|=moved && (a.Lights || b.Lights);
			shore|=moved && (a.Quay || b.Quay);
			if (a.Tool==b.Tool) continue;
			flow|=a.Water || b.Water || a.Botanical || b.Botanical ||
				a.Plant!=PlantType.None || b.Plant!=PlantType.None ||
				a.Tool==GardenTool.Market || b.Tool==GardenTool.Market;
		}
		if (!flow) return new(affected,supply,lamps,shore);

		var water=new GardenWater(next);
		for (int i=0;i<Rings.Length;i++)
		{
			var p=GardenPlan.Fields[i];
			if (supply.Depth(p)!=water.Depth(p)) affected|=Rings[i];
			else if (supply.Irrigates(p)!=water.Irrigates(p) || supply.Stock(p)!=water.Stock(p)) affected|=1UL<<i;
		}
		return new(affected,water,lamps,shore);
	}
}
