using System.Numerics;

// Each of the sixty buildable cells occupies its stable save slot.
// Water, road seams and deliveries all share the same neighbourhoods.
internal static class GardenReach
{
	internal static readonly ulong[] Ring=new ulong[GardenPlan.Fields.Count];
	internal static readonly ulong[] Near=new ulong[GardenPlan.Fields.Count];

	static GardenReach()
	{
		for (int i=0;i<Ring.Length;i++)
		for (int j=0;j<Ring.Length;j++)
		{
			int range=GardenGroup.Distance(GardenPlan.Fields[i],GardenPlan.Fields[j]);
			if (range==1) Ring[i]|=1UL<<j;
			// A market can reach across the oak, even though no water
			// can flow through that centre cell.
			if (range<=3) Near[i]|=1UL<<j;
		}
	}

	internal static ulong Around(ulong cells)
	{
		ulong neighbours=0;
		for (;cells!=0;cells&=cells-1) neighbours|=Ring[BitOperations.TrailingZeroCount(cells)];
		return neighbours;
	}

	internal static ulong At(HexCoord p)
	{
		int i=GardenPlan.IndexOf(p);
		return i<0?0:1UL<<i;
	}
}
