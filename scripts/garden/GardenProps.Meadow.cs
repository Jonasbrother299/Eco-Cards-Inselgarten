using Godot;
using static Godot.Mathf;

internal partial class GardenProps
{
	private readonly GardenGround _ground=new();

	// Tile variants can be rotated independently of the furniture. Express
	// the six possible outgoing paths in board space, then test in metres.
	private void Meadow(HexTile tile,GardenPiece prop,int exits,int water,int banks,int rim,int joints)
	{
		if (prop.Tool<GardenTool.Stones && rim==0)
		{
			tile.SetGroundClearance(null,_ground,false);
			return;
		}
		Basis board = tile.Basis;
		Basis turn = new(Vector3.Up,prop.Quay ? -GardenShore.Angle(tile.Coord) : -prop.Turn*Pi/3);
		var paths = new (Vector2 Ray,float Width)[System.Numerics.BitOperations.PopCount((uint)(exits|water))];
		int n=0;
		for (int edge=0;edge<6;edge++)
		{
			if (((exits|water)&(1<<edge))==0) continue;
			var next=_board.GetTileView(HexDirections.GetNeighbor(tile.Coord,edge));
			var ray=next.Position-tile.Position;
			float width=(banks&(1<<edge))!=0 ? .706f : (exits&(1<<edge))==0 ? .27f : prop.Timber ? .48f : .396f;
			paths[n++]=(new Vector2(ray.X,ray.Z).Normalized(),width);
		}
		bool Clear(Vector2 point)
		{
			var v = board*new Vector3(point.X,0,point.Y);
			// Only clear the narrow footprint of a solid edging. A row of
			// flowers grows among the existing blades and shares their wind.
			if (rim!=0 && prop.Rim>=GardenRim.Pebble)
			{
				for (int edge=0;edge<6;edge++)
				{
					if ((rim & 1<<edge)==0) continue;
					var axis=Outwards[edge];
					if (v.Dot(axis)>.902f && Abs(v.Cross(axis).Y)<.658f) return true;
				}
			}
			if (prop.Tool<GardenTool.Stones) return false;
			if (prop.Square) return true;
			var local = turn*v;
			float x = Abs(local.X), z = Abs(local.Z);
			float rr=v.LengthSquared();
			// The single furrow belongs only to the carrot side. Leave
			// the original grass among the stems on the opposite side.
			if (prop.Mixed) return (local.Z>=0 ? prop.Tool : prop.Second.Tool)==GardenTool.Carrot &&
				x<.862f && z is >.104f and <.679f && x+Abs(z-.387f)<.997f;
			if (prop.Botanical) return prop.Tool switch
			{
				GardenTool.Vine => x<.852f && z<.263f,
				GardenTool.Raised => x<.847f && z<.672f,
				GardenTool.Rose => rr<.226f,
				GardenTool.Pumpkin => rr<.588f,
				GardenTool.Strawberry => rr<.412f,
				GardenTool.Lemon => rr<.192f,
				GardenTool.Carrot => x<.762f && z<.724f && x+z<1.375f,
				>=GardenTool.Cherry and <=GardenTool.Willow or GardenTool.Magnolia => rr<.074f,
				_ => false
			};
			bool footprint=prop.Tool switch
			{
				GardenTool.Well => rr<.695f,
				GardenTool.Bench => x<.812f && z<.413f,
				GardenTool.Lantern => Abs(local.X+.38f)<.24f && z<.258f,
				GardenTool.Arbor => Abs(x-.766f)<.14f && z<.322f || rr<.22f,
				GardenTool.Hedge => rr<.211f,
				GardenTool.Garland or GardenTool.Fence or GardenTool.Windmill => rr<.055f,
				GardenTool.Clocktower => x<.755f && z<.755f,
				GardenTool.FlowerCart => x<.917f && z<.651f,
				GardenTool.Bistro => rr<.413f || x<.368f && z<.943f,
				GardenTool.Cottage or GardenTool.Market or GardenTool.Townhouse or
					GardenTool.Cafe or GardenTool.Bakery or GardenTool.Florist => x<.94f && z<.81f,
				GardenTool.Parasol => rr<.482f,
				GardenTool.Wall => rr<.098f,
				GardenTool.Gate => x<.928f && z<.33f,
				GardenTool.Pergola or GardenTool.Pavilion or GardenTool.Greenhouse => x<.914f && z<.883f,
				GardenTool.Swing => Abs(x-.797f)<.173f && z<.606f,
				GardenTool.Firepit => rr<.462f,
				GardenTool.Boardwalk => rr<.484f,
				GardenTool.Footbridge => x<.631f && z<.89f,
				GardenTool.Channel => rr<.171f,
				GardenTool.Windtower => rr<.702f || local.X>.674f && local.X<1.017f && Abs(local.Z-.16f)<.317f,
				_ when prop.Quay => rr<.484f || local.Z>.314f && x<.591f,
				_ when prop.Pool => rr<.874f,
				_ when prop.Water => rr<.594f,
				_ => rr<.22f
			};
			if (footprint) return true;
			var p = new Vector2(v.X,v.Z);
			if (joints!=0 && GardenFootpath.OnJoint(p,_board.HexSize,joints,.525f)) return true;
			foreach (var (ray,width) in paths)
				if (ray.Dot(p)>=0 && Abs(ray.Cross(p)) < width) return true;
			return false;
		}
		tile.SetGroundClearance(Clear,_ground,prop.Water || prop.Path);
	}
}
