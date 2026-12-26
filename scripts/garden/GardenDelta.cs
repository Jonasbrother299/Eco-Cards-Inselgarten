// The sixty editable fields fit in one word. A brush can affect the
// neighbouring seams. Irrigation and harvests can reach beyond them.
internal readonly record struct GardenDelta(ulong Fields,GardenWater Water,bool Lamps,bool Shore)
{
	internal bool Touches(HexCoord p) => (Fields&GardenReach.At(p))!=0;

	internal static GardenDelta Compare(GardenPlan before,GardenPlan next,GardenWater supply)
	{
		if (before==null || supply==null) return new((1UL<<GardenPlan.Fields.Count)-1,new(next),true,true);
		ulong affected=0;
		bool lamps=false, shore=false, flow=false;
		for (int i=0;i<GardenPlan.Fields.Count;i++)
		{
			var a=before.AtIndex(i);
			var b=next.AtIndex(i);
			if (a==b) continue;
			bool moved=a.Tool!=b.Tool || a.Turn!=b.Turn || a.Drawbridge!=b.Drawbridge;
			bool linked=moved || a.Rim!=b.Rim || a.Path || a.Border || a.Lamp;
			affected|=1UL<<i;
			if (linked) affected|=GardenReach.Ring[i];
			lamps|=moved && (a.Lights || b.Lights);
			shore|=moved && (a.Quay || b.Quay);
			if (a.Tool==b.Tool)
			{
				flow|=a.Second.Tool!=b.Second.Tool || supply.HasFlorist &&
					(a.CutFlower && a.Tint!=b.Tint || a.Second.Tint!=b.Second.Tint);
				continue;
			}
			flow|=a.Water || b.Water || a.Botanical || b.Botanical ||
				a.Plant!=PlantType.None || b.Plant!=PlantType.None ||
				a.Tool==GardenTool.Market || b.Tool==GardenTool.Market || a.Orders || b.Orders;
		}
		if (!flow) return new(affected,supply,lamps,shore);

		var water=new GardenWater(next);
		affected|=water.ChangedSince(supply);
		return new(affected,water,lamps,shore);
	}
}
