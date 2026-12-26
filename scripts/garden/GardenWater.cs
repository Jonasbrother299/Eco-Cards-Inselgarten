using System.Collections.Generic;

// Beds are never removed from the creative garden when dry. A pond holds
// still water. A current, fountain, wheel or tipping spout needs a live path
// to one of the source stones or original wells, even around a loop.
internal sealed class GardenWater
{
	private readonly Dictionary<HexCoord,int> _distance = new();
	private readonly HashSet<HexCoord> _beds = new();
	private readonly Dictionary<HexCoord,int> _stock=new();
	// One bit per produce basket at each stall (fruit, vegetables, herbs).
	internal int Stock(HexCoord p) => _stock.GetValueOrDefault(p);
	public int Wet => _distance.Count;
	public int Total { get; }
	public int Watered => _beds.Count;
	public int Running { get; }
	public bool Flows(HexCoord p) => _distance.ContainsKey(p);
	public bool Irrigates(HexCoord p) => _beds.Contains(p);
	public int Depth(HexCoord p) => _distance.GetValueOrDefault(p,-1);

	internal GardenWater(GardenPlan plan)
	{
		var queue = new Queue<HexCoord>();
		foreach (var cell in GardenPlan.Fields)
		{
			var piece = plan.At(cell);
			if (!piece.Water) continue;
			Total++;
			if (!piece.Source) continue;
			_distance.Add(cell,0);
			queue.Enqueue(cell);
		}
		while (queue.TryDequeue(out var here))
		{
			if (plan.At(here).Powered) Running++;
			int step = _distance[here]+1;
			for (int edge=0;edge<6;edge++)
			{
				var next = HexDirections.GetNeighbor(here,edge);
				var piece = plan.At(next);
				if (piece.Water)
				{
					if (_distance.TryAdd(next,step)) queue.Enqueue(next);
				}
				else if (piece.Botanical || piece.Plant!=PlantType.None) _beds.Add(next);
			}
		}
		if (_beds.Count==0) return;
		foreach (var cell in GardenPlan.Fields)
		{
			if (plan.At(cell).Tool!=GardenTool.Market) continue;
			int mask=0;
			foreach (var bed in _beds)
			{
				mask|=Supply(plan,cell,bed);
				if (mask==7) break;
			}
			_stock[cell]=mask;
		}
	}

	internal int Supply(GardenPlan plan,HexCoord stall,HexCoord bed)
	{
		int q=bed.Q-stall.Q, r=bed.R-stall.R;
		if (q is <-3 or >3 || r is <-3 or >3 || q+r is <-3 or >3) return 0;
		return Produce(plan,bed);
	}

	internal int Produce(GardenPlan plan,HexCoord bed)
	{
		if (!Irrigates(bed)) return 0;
		return plan.At(bed).Tool switch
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
