using Godot;
using static Godot.Mathf;

internal partial class GardenProps
{
	// Tile variants can be rotated independently of the furniture. Express
	// the six possible outgoing paths in board space, then test in metres.
	private void Meadow(HexTile tile,GardenPiece prop,int exits)
	{
		if (prop.Tool<GardenTool.Stones)
		{
			tile.SetGroundClearance(null);
			return;
		}
		Basis board = tile.Basis;
		Basis turn = new(Vector3.Up,-prop.Turn*Pi/3);
		var paths = new Vector2[System.Numerics.BitOperations.PopCount((uint)exits)];
		int n = 0;
		for (int edge=0;edge<6;edge++)
		{
			if ((exits & (1<<edge))==0) continue;
			var next = _board.GetTileView(HexDirections.GetNeighbor(tile.Coord,edge));
			var ray = next.Position-tile.Position;
			paths[n++] = new Vector2(ray.X,ray.Z).Normalized();
		}
		bool Clear(Vector2 point)
		{
			var v = board*new Vector3(point.X,0,point.Y);
			var local = turn*v;
			float x = Abs(local.X), z = Abs(local.Z);
			if (prop.Tool == GardenTool.Well) return v.LengthSquared() < .67f;
			if (prop.Tool == GardenTool.Bench) return x < .812f && z < .413f;
			if (prop.Tool == GardenTool.Lantern) return Abs(local.X+.38f)<.24f && z < .258f;
			if (prop.Tool == GardenTool.Arbor && Abs(x-.766f)<.14f && z<.322f) return true;
			if (v.LengthSquared() < .22f) return true;
			var p = new Vector2(v.X,v.Z);
			foreach (var ray in paths)
				if (ray.Dot(p)>=0 && Abs(ray.Cross(p)) < .374f) return true;
			return false;
		}
		tile.SetGroundClearance(Clear);
	}
}
