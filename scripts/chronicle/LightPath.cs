using System.Collections.Generic;

// A continuous chain of mature plants from the oak to a specific bank.
// Search on changes to the board, never during rendering. Prefer a route
// with fewer gaps, then less waiting for growth, then fewer steps.
internal sealed class LightPath
{
	public readonly List<HexTileData> Steps = new();
	public int Gaps { get; private set; }
	public int Growing { get; private set; }
	public int Ready => Steps.Count - 1 - Gaps - Growing;
	public bool Connected => Steps.Count > 1 && Gaps == 0 && Growing == 0;
	public HexTileData Landing => Steps[^1];

	public static LightPath ToBridge(BoardData board, int growth = 0) => Find(board, board.Landing, growth);

	public static LightPath Find(BoardData board, HexTileData landing, int growth = 0)
	{
		var oak = board.GetTile(default);
		if (oak?.Plant?.Definition.Type != PlantType.Oak || landing == null ||
			landing == oak || board.GetTile(landing.Coord) != landing)
			return null;

		// In a simple path the smaller terms together cannot outweigh a
		// single missing field. The serial number resolves ties in axial order.
		int n = board.Tiles.Count+1;
		var queue = new PriorityQueue<HexTileData,(long Cost,int Order)>();
		var cost = new Dictionary<HexTileData,long> { [oak] = 0 };
		var previous = new Dictionary<HexTileData,HexTileData>();
		int order = 0;
		queue.Enqueue(oak,(0,order));
		while (queue.TryDequeue(out var field,out var priority))
		{
			if (cost[field] != priority.Cost) continue;
			if (field == landing)
			{
				var route = new LightPath();
				for (var step=landing;step!=oak;step=previous[step])
				{
					route.Steps.Add(step);
					if (step.Plant == null) route.Gaps++;
					else if (step.Plant.RemainingGrowthRounds > growth) route.Growing++;
				}
				route.Steps.Add(oak);
				route.Steps.Reverse();
				return route;
			}
			foreach (var next in board.GetNeighbors(field.Coord))
			{
				long add = next.Plant == null ? (long)n*n : next.Plant.RemainingGrowthRounds <= growth ? 0 : n;
				if (next.IsBlocked) add *= n;
				long total = priority.Cost+add+1;
				if (cost.TryGetValue(next,out var best) && best <= total) continue;
				cost[next] = total;
				previous[next] = field;
				queue.Enqueue(next,(total,++order));
			}
		}
		return null;
	}
}
