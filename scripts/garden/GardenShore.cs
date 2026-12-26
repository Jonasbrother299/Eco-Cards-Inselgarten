using Godot;
using System.Linq;
using static Godot.Mathf;

// All wharves are built outwards from a real bed. The landing of the
// permanent mill bridge is already occupied. World scale and rotation
// belong to the board, just as on the walking and flight routes.
internal static class GardenShore
{
	internal static readonly HexCoord Landing=new(4,-3);

	internal static bool Free(HexCoord p) => GardenGroup.Range(p)==GardenPlan.Radius && !p.Equals(Landing);

	// The island narrows into the open inlet in the north-west.
	// The opposite approach and the wheel occupy three bank positions.
	internal static bool Crossing(HexCoord p) => Free(p) && !(p.Q==4 && p.R<=-2) && !(p.Q==-2 && p.R==-2);

	internal static Vector2 Forward(HexCoord p) =>
		new Vector2(1.5f*p.Q,Sqrt(3f)*(p.R+.5f*p.Q)).Normalized();

	internal static float Angle(HexCoord p)
	{
		var v=Forward(p);
		return Atan2(v.X,v.Y);
	}

	// Twenty-three bits suffice for all open berths. Reuse this order for
	// the deck stones and the independent clearance under the boat hulls.
	private static readonly HexCoord[] Berths=GardenPlan.Fields.Where(Free).ToArray();

	internal static (int Decks,int Boats,int Spans) Occupied(GardenPlan plan)
	{
		int decks=0,boats=0,spans=0;
		for (int i=0;i<Berths.Length;i++)
		{
			var piece=plan.At(Berths[i]);
			if (piece.Quay) decks|=1<<i;
			if (piece.Drawbridge) spans|=1<<i;
			if (piece.Tool is GardenTool.Skiff or GardenTool.Boathouse) boats|=1<<i;
		}
		return (decks,boats,spans);
	}

	internal static int Under(Vector3 point,float size,float pad=0,bool crossings=false)
	{
		var p=new Vector2(point.X,point.Z);
		int mask=0;
		for (int i=0;i<Berths.Length;i++)
		{
			var at=Berths[i];
			var origin=new Vector2(1.5f*at.Q,Sqrt(3f)*(at.R+.5f*at.Q))*size;
			var d=p-origin;
			var axis=origin.Normalized();
			float x=d.Cross(axis), z=d.Dot(axis);
			// Include the entire straight approach to open water, even
			// for a boat leaving the shorter sides of the hexagon.
			bool covered=crossings ? Abs(x)<.983f+pad && z>.984f-pad :
				pad>0 ? Abs(x-GardenVoyage.Offset)<.49f+pad && z>1.349f-pad && p.LengthSquared()<=15.34f*15.34f :
				Abs(x)<.817f && z>.316f && z<1.947f;
			if (covered) mask|=1<<i;
		}
		return mask;
	}

	internal static float Distance(GardenTool tool) => tool switch
	{
		GardenTool.Beacon => 2.794f,
		GardenTool.Seabench => 2.355f,
		GardenTool.Skiff or GardenTool.Boathouse => 2.562f,
		_ => 2.287f
	};

	internal static int Facing(HexCoord p)=>PosMod(RoundToInt(Angle(p)*3/Pi)-1,6);
}
