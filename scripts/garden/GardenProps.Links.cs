using Godot;
using static Godot.Mathf;

internal partial class GardenProps
{
	// Grid edge 5 points along local +Z at turn zero. The rock groups of a
	// basin are numbered around that axis, including on a rotated bridge.
	internal static int LocalMask(GardenPiece piece,int outlets)
	{
		int shift=PosMod(piece.Turn-1,6);
		return ((outlets | outlets<<6)>>shift)&63;
	}

	private void Connect(HexCoord field,Transform3D pose,GardenPiece piece,GardenPlan plan,int path,int water)
	{
		if (path==0 && water==0 && !piece.Border && !piece.Lamp) return;
		// Opposite directions share a link. A bridge may have both a deck
		// and a channel below, so they are considered separately.
		for (int edge=0;edge<3;edge++)
		{
			var coord=HexDirections.GetNeighbor(field,edge);
			var other=plan.At(coord);
			if (other.Tool==GardenTool.Erase) continue;
			var next=Pose(_board.GetTileView(coord),other);
			var a=pose.Origin;
			var b=next.Origin;
			if ((path & (1<<edge))!=0)
			{
				bool wood=piece.Timber || other.Timber;
				Linear(wood?"DeckLink":Link,a,b,wood?Coat.Wood:Coat.Old);
			}
			else if (piece.Railing(other))
				Linear(piece.Tool==GardenTool.Fence?"FenceLink":"HedgeLink",a,b);
			else if (piece.Cord(other))
			{
				// Attach to the timber, never to the moving shade.
				if (piece.Tool==GardenTool.Lantern) a=pose*new Vector3(-.38f,0,0);
				if (other.Tool==GardenTool.Lantern) b=next*new Vector3(-.38f,0,0);
				Linear("GarlandLink",a,b);
			}
			if ((water & (1<<edge))==0 || piece.Pool && other.Pool) continue;
			var axis=(b-a).Normalized();
			a+=axis*piece.Mouth;
			b-=axis*other.Mouth;
			if (Water.Depth(field)>Water.Depth(coord)) (a,b)=(b,a);
			float stamp=GardenDrive.LinkStamp(_motion[field].Drive,_motion[coord].Drive);
			Linear("WaterLink",a,b,Coat.Water,1,new(stamp,0,0,0));
		}
	}

	private void Linear(string name,Vector3 start,Vector3 end,Coat material=Coat.Wood,
		float length=2.165064f,Color pigment=default)
	{
		Vector3 direction=end-start;
		var basis=new Basis(Vector3.Up,Atan2(direction.X,direction.Z));
		// Scale in the model's longitudinal direction before the rotation.
		// Scaling the board axes would pull diagonal links off their posts.
		basis.Z*=direction.Length()/length;
		_items.Add(new(name,new(basis,start),material,pigment));
	}
}
