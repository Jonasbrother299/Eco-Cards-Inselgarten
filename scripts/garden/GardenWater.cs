using System.Numerics;

// Beds are never removed from the creative garden when dry. A pond holds
// still water. A current, fountain, wheel or tipping spout needs a live path
// to one of the source stones or original wells, even around a loop.
internal sealed class GardenWater
{
	// The shortest distance plus one, with zero reserved for dry cells.
	private readonly byte[] _depth=new byte[GardenPlan.Fields.Count];
	private readonly byte[] _stock;
	private readonly ulong _wet, _beds;
	private readonly GardenDeliveries _village;
	internal bool HasFlorist => _village?.HasFlorist==true;
	internal GardenDelivery Delivery(HexCoord p) => _village?.At(p)??default;

	internal int Stock(HexCoord p)
	{
		int i=GardenPlan.IndexOf(p);
		return i>=0?_stock?[i]??0:0;
	}
	public int Wet => BitOperations.PopCount(_wet);
	public int Total { get; }
	public int Watered => BitOperations.PopCount(_beds);
	public int Running { get; }
	public bool Flows(HexCoord p) => (_wet&GardenReach.At(p))!=0;
	public bool Irrigates(HexCoord p) => (_beds&GardenReach.At(p))!=0;
	public int Depth(HexCoord p)
	{
		int i=GardenPlan.IndexOf(p);
		return i>=0?_depth[i]-1:-1;
	}

	internal GardenWater(GardenPlan plan)
	{
		ulong conduits=0, frontier=0, devices=0, plants=0, markets=0, orders=0;
		for (int i=0;i<_depth.Length;i++)
		{
			var piece=plan.AtIndex(i);
			ulong field=1UL<<i;
			if (piece.Water)
			{
				conduits|=field;
				if (piece.Source) frontier|=field;
				if (piece.Powered) devices|=field;
			}
			else if (piece.Botanical || piece.Plant!=PlantType.None) plants|=field;
			else if (piece.Tool==GardenTool.Market) markets|=field;
			else if (piece.Orders) orders|=field;
		}
		Total=BitOperations.PopCount(conduits);
		// Traverse whole breadth-first layers at once. A tile is visited
		// once, even when several sources feed the same basin.
		for (byte step=1;frontier!=0;step++)
		{
			_wet|=frontier;
			for (ulong todo=frontier;todo!=0;todo&=todo-1)
				_depth[BitOperations.TrailingZeroCount(todo)]=step;
			ulong next=GardenReach.Around(frontier);
			_beds|=next&plants;
			frontier=next&conduits&~_wet;
		}
		Running=BitOperations.PopCount(devices&_wet);
		if (orders!=0) _village=new GardenDeliveries(plan,_beds,orders);
		if (_beds==0 || markets==0) return;
		_stock=new byte[_depth.Length];
		for (;markets!=0;markets&=markets-1)
		{
			int i=BitOperations.TrailingZeroCount(markets);
			int stock=0;
			for (ulong beds=GardenReach.Near[i]&_beds;beds!=0 && stock!=7;beds&=beds-1)
				stock|=Basket(plan.AtIndex(BitOperations.TrailingZeroCount(beds)));
			_stock[i]=(byte)stock;
		}
	}

	internal ulong ChangedSince(GardenWater previous)
	{
		ulong changed=_beds^previous._beds, flow=0;
		for (ulong cells=_wet|previous._wet;cells!=0;cells&=cells-1)
		{
			int i=BitOperations.TrailingZeroCount(cells);
			if (_depth[i]!=previous._depth[i]) flow|=1UL<<i;
		}
		if (_stock!=null || previous._stock!=null)
			for (int i=0;i<_depth.Length;i++)
				if ((_stock?[i]??0)!=(previous._stock?[i]??0)) changed|=1UL<<i;
		if (_village!=null || previous._village!=null) changed|=GardenDeliveries.Changed(_village,previous._village);
		return changed|flow|GardenReach.Around(flow);
	}

	internal int Supply(GardenPlan plan,HexCoord stall,HexCoord bed)
	{
		int i=GardenPlan.IndexOf(stall);
		if (i<0 || (GardenReach.Near[i]&GardenReach.At(bed))==0) return 0;
		return Produce(plan,bed);
	}

	internal int Produce(GardenPlan plan,HexCoord bed)
	{
		return Irrigates(bed)?Basket(plan.At(bed)):0;
	}

	private static int Basket(GardenPiece bed) => Basket(bed.Tool) | (bed.Mixed ? Basket(bed.Second.Tool) : 0);

	private static int Basket(GardenTool tool)
	{
		return tool switch
		{
			GardenTool.Apple or GardenTool.Currant or GardenTool.Strawberry or GardenTool.Vine or GardenTool.Lemon=>1,
			GardenTool.Pumpkin or GardenTool.Tomato or GardenTool.Carrot=>2,
			GardenTool.Raised or GardenTool.Mint=>4,
			_=>0
		};
	}

	internal static bool Linked(GardenPiece a,GardenPiece b) => a.Water && b.Water && !(a.Source && b.Source);

	// Teich, Seerose und Schilf können sich eine ganze Kante teilen.
	// Keep the narrow stream under a footbridge and at the machinery.
	internal static int Banks(GardenPlan plan,HexCoord p)
	{
		if (!plan.At(p).Pool) return 0;
		int banks=0;
		for (int edge=0;edge<6;edge++)
			if (plan.At(HexDirections.GetNeighbor(p,edge)).Pool) banks |= 1<<edge;
		return banks;
	}

	internal static int Outlets(GardenPlan plan,HexCoord p)
	{
		var here=plan.At(p);
		if (!here.Water) return 0;
		int exits=0;
		for (int edge=0;edge<6;edge++)
			if (Linked(here,plan.At(HexDirections.GetNeighbor(p,edge)))) exits |= 1<<edge;
		return exits;
	}
}
