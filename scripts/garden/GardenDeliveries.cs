using System.Numerics;
using static GardenTool;

// The table, the flower cart and the plan all show the same suppliers.
// Every stage reaches three hexes. Only an irrigated field can start a
// chain. Production is part of the design, independent of play time.
internal readonly record struct GardenDelivery(int Contents,int Hues,ulong Direct,ulong Sources)
{
	internal int Amount => BitOperations.PopCount((uint)Contents);
}

internal sealed class GardenDeliveries
{
	private readonly ulong _slots;
	private readonly GardenDelivery[] _goods;
	internal bool HasFlorist { get; }

	// The usual garden has zero to five customers. Keep the results
	// densely packed in board order, including empty display cases.
	private int Row(int slot) => BitOperations.PopCount(_slots&((1UL<<slot)-1));
	private GardenDelivery Read(int slot) => (_slots&(1UL<<slot))==0 ? default : _goods[Row(slot)];
	internal GardenDelivery At(HexCoord cell)
	{
		int slot=GardenPlan.IndexOf(cell);
		return slot<0?default:Read(slot);
	}

	internal GardenDeliveries(GardenPlan plan,ulong wet,ulong orders)
	{
		_slots=orders;
		_goods=new GardenDelivery[BitOperations.PopCount(orders)];
		ulong mills=0, bakeries=0, cafes=0, tables=0, florists=0, carts=0;
		for (ulong todo=orders;todo!=0;todo&=todo-1)
		{
			int slot=BitOperations.TrailingZeroCount(todo);
			ulong field=1UL<<slot;
			switch (plan.AtIndex(slot).Tool)
			{
				case Windtower: mills|=field; break;
				case Bakery: bakeries|=field; break;
				case Cafe: cafes|=field; break;
				case Bistro: tables|=field; break;
				case Florist: florists|=field; break;
				case FlowerCart: carts|=field; break;
			}
		}
		HasFlorist=florists!=0;
		if (wet==0) return;

		ulong grain=0, citrus=0, herbs=0, blooms=0;
		for (;wet!=0;wet&=wet-1)
		{
			int slot=BitOperations.TrailingZeroCount(wet);
			var plant=plan.AtIndex(slot);
			if (plant.Has(Wheat)) grain|=1UL<<slot;
			if (plant.Tool==Lemon) citrus|=1UL<<slot;
			if (plant.Has(Mint)) herbs|=1UL<<slot;
			if (plant.CutFlower || plant.OtherHalf.CutFlower) blooms|=1UL<<slot;
		}

		for (ulong todo=mills;todo!=0;todo&=todo-1)
		{
			int slot=BitOperations.TrailingZeroCount(todo);
			ulong wheat=grain&GardenReach.Near[slot];
			if (wheat!=0) _goods[Row(slot)]=new(1,0,wheat,wheat);
		}
		Serve(bakeries,mills);
		Serve(cafes,bakeries);
		for (ulong todo=cafes;todo!=0;todo&=todo-1)
		{
			int slot=BitOperations.TrailingZeroCount(todo);
			ulong lemons=citrus&GardenReach.Near[slot], mint=herbs&GardenReach.Near[slot];
			ulong drinks=lemons|mint;
			int n=Row(slot);
			var bread=_goods[n];
			_goods[n]=new(bread.Contents|(lemons!=0?2:0)|(mint!=0?4:0),0,bread.Direct|drinks,bread.Sources|drinks);
		}
		Serve(tables,cafes);
		for (ulong todo=florists;todo!=0;todo&=todo-1)
		{
			int slot=BitOperations.TrailingZeroCount(todo);
			_goods[Row(slot)]=Bind(plan,slot,blooms&GardenReach.Near[slot]);
		}
		Serve(carts,florists);
	}

	// Choose one complete order over two partial ones. Break ties by
	// distance, then by stable field order, never by placement order.
	private void Serve(ulong customers,ulong shops)
	{
		for (;customers!=0;customers&=customers-1)
		{
			int slot=BitOperations.TrailingZeroCount(customers);
			int best=0;
			for (ulong choices=shops&GardenReach.Near[slot];choices!=0;choices&=choices-1)
			{
				int shop=BitOperations.TrailingZeroCount(choices);
				var goods=Read(shop);
				int score=goods.Amount*4-GardenGroup.Distance(GardenPlan.Fields[slot],GardenPlan.Fields[shop]);
				if (score<=best) continue;
				best=score;
				ulong supplier=1UL<<shop;
				_goods[Row(slot)]=new(goods.Contents,goods.Hues,supplier,supplier|goods.Sources);
			}
		}
	}

	private static GardenDelivery Bind(GardenPlan plan,int shop,ulong flowers)
	{
		// The species and the source are distinct. One tile may
		// contribute two different flowers, never two of the same kind.
		System.Span<GardenTool> species=stackalloc GardenTool[3];
		int count=0, hues=0;
		ulong chosen=0;
		for (int distance=1;distance<=3;distance++)
		for (ulong todo=flowers;todo!=0;todo&=todo-1)
		{
			int i=BitOperations.TrailingZeroCount(todo);
			if (GardenGroup.Distance(GardenPlan.Fields[shop],GardenPlan.Fields[i])!=distance) continue;
			var bed=plan.AtIndex(i);
			for (int side=0;side<=(bed.Mixed?1:0);side++)
			{
				var bloom=side==0 ? bed : bed.OtherHalf;
				if (!bloom.CutFlower || count>0 && species[0]==bloom.Tool || count>1 && species[1]==bloom.Tool) continue;
				chosen|=1UL<<i;
				species[count]=bloom.Tool;
				hues|=Hue(bloom)<<(4*count++);
				if (count==3) return new(7,hues,chosen,chosen);
			}
		}
		return new((1<<count)-1,hues,chosen,chosen);
	}

	// 1–6 are the artist's swatches, 7–10 natural flower colours.
	private static int Hue(GardenPiece bloom) => bloom.Tint!=0?bloom.Tint:bloom.Tool switch
	{
		Poppy or Rose=>1, Sunflower=>2, Daisy=>6, Cornflower or Bellflower=>8,
		Lavender or Lupin or Hydrangea=>9, Daffodil=>10, _=>7
	};

	internal static ulong Changed(GardenDeliveries a,GardenDeliveries b)
	{
		ulong changed=0;
		for (ulong cells=(a?._slots??0)|(b?._slots??0);cells!=0;cells&=cells-1)
		{
			int slot=BitOperations.TrailingZeroCount(cells);
			var first=a?.Read(slot)??default;
			var second=b?.Read(slot)??default;
			if (first.Contents!=second.Contents || first.Hues!=second.Hues) changed|=1UL<<slot;
		}
		return changed;
	}
}
