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

	internal static Color SpanInk(GardenPiece a,GardenPiece b,int surface)
	{
		int left=(GardenPaint.Ink(a)>>3)==surface ? a.Tint : 0;
		int right=(GardenPaint.Ink(b)>>3)==surface ? b.Tint : 0;
		if (left==0 && right==0) return default;
		if (left==0) left=right;
		if (right==0) right=left;
		return new(0,0,surface*8+left,512+surface*8+right);
	}

	// Only one of the three tiles owns a given vertex (corner 0 or 1).
	// Match a common plank finish and keep mixed-colour junctions in oak.
	private void JoinDeck(GardenPlan plan,HexTile tile,GardenPiece here,int joints)
	{
		for (int i=0;i<2;i++)
		{
			if ((joints & (1<<i))==0) continue;
			var a=plan.At(HexDirections.GetNeighbor(tile.Coord,i));
			var b=plan.At(HexDirections.GetNeighbor(tile.Coord,i+1));
			int ink=GardenPaint.Ink(here);
			if (ink!=GardenPaint.Ink(a) || ink!=GardenPaint.Ink(b)) ink=0;
			var offset=GardenFootpath.Corner(i,_board.HexSize);
			_writing.Include("DeckJoint",new(Basis.Identity,tile.Position+new Vector3(offset.X,Surface,offset.Y)),
				Coat.Wood,new(0,0,ink,0));
		}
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
				// The terracotta slabs meet edge to edge. Avoid drawing a
				// buried trail of extra stepping stones across every plaza.
				if (piece.Square && other.Square) continue;
				bool wood=piece.Timber || other.Timber;
				Linear(wood?"DeckLink":Link,a,b,wood?Coat.Wood:Coat.Old,
					pigment:wood ? SpanInk(piece,other,1) : default);
			}
			else if (piece.Railing(other,edge))
			{
				string material=piece.Tool==GardenTool.Wall || other.Tool==GardenTool.Wall ? "WallLink" :
					piece.Tool==GardenTool.Hedge ? "HedgeLink" : "FenceLink";
				var from=piece.Socket(edge);
				var to=other.Socket(edge+3);
				Linear(material,a+new Vector3(from.X,0,from.Y),b+new Vector3(to.X,0,to.Y),
					material=="WallLink" ? Coat.Court : Coat.Wood,pigment:SpanInk(piece,other,1));
			}
			else if (piece.Cord(other))
			{
				// Attach to the timber, never to the moving shade.
				if (piece.Tool==GardenTool.Lantern) a=pose*new Vector3(-.38f,0,0);
				if (other.Tool==GardenTool.Lantern) b=next*new Vector3(-.38f,0,0);
				Linear("GarlandLink",a,b,pigment:SpanInk(piece,other,28));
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
		_writing.Include(name,new(basis,start),material,pigment);
	}
}
