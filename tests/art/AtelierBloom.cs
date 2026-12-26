using Godot;
using static Godot.Mathf;

internal sealed partial class MillJoinery
{
	// Offline only. Author one closed or unripe pose around each flower's
	// own receptacle or fruit stalk. The shader blends it into the open one.
	private enum Change { None, Fold, Nod, Ripen, Squash, Blossom, Foliage }
	private Pose _pose;
	private bool _pivots;

	// One local stem base (R, A, G) and flexibility (B), independent of
	// the seasonal blend. The four-byte attribute is only present on beds
	// that can be brushed aside in a walk. Both distances share the roots.
	private void Pivot(Vector3 foot,float flexibility)
	{
		if (!_pivots)
		{
			_surface.SetCustomFormat(0,SurfaceTool.CustomFormat.Rgba8Unorm);
			_pivots=true;
		}
		_surface.SetCustom(0,new Color(.5f+foot.X/2.12f,.5f+foot.Z/2.12f,flexibility,.5f+foot.Y));
	}

	private readonly record struct Pose(Change Kind,Vector3 Base,Vector3 Axis,float Amount,float Lift=0,float Pinch=0)
	{
		internal Vector3 Offset(Vector3 at)
		{
			var v=at-Base;
			if (Kind==Change.Nod) return v.Rotated(Axis,Amount)-v;
			if (Kind!=Change.Fold) return -v*Amount;
			float h=v.Dot(Axis);
			var radius=v-Axis*h;
			// A tulip closes at the lip first. Daisies fold up from a
			// flatter disc. A point on the floral axis never moves.
			float squeeze=Amount+Min(.802f,Max(0,h)*Pinch);
			return Axis*(radius.Length()*Lift)-radius*squeeze;
		}
	}

	// Non-textured petals have room for the second local position and
	// compressed normal. Keep the integer finish, so pigments and pollen
	// still use exactly the same material. Positive UV2.y marks cutout leaves.
	private void FlowerFace(Vector3[] vertices,Vector3 normal,bool flip,Color color,Finish finish)
	{
		var a=vertices[0]+_pose.Offset(vertices[0]);
		var b=vertices[1]+_pose.Offset(vertices[1]);
		var c=vertices[2]+_pose.Offset(vertices[2]);
		var closed=(b-a).Cross(c-a).Normalized();
		if (flip) closed=-closed;
		if (closed.LengthSquared()<.99f) closed=normal;
		var octant=closed.OctahedronEncode();
		float id=(int)finish+1+(octant.X-.5f)*.8125f;
		_surface.SetColor(new Color(color,octant.Y));
		_surface.SetNormal(normal);
		void Add(Vector3 p)
		{
			Vector3 d=_pose.Offset(p);
			if (Abs(d.Y)>.49f) throw new System.InvalidOperationException("Blütenhub zu groß");
			_surface.SetUV(new(d.X,d.Z));
			_surface.SetUV2(new(id,d.Y-(int)_pose.Kind));
			_surface.AddVertex(p);
		}
		for (int k=2;k<vertices.Length;k++)
		{
			Add(vertices[0]);
			Add(vertices[flip ? k-1 : k]);
			Add(vertices[flip ? k : k-1]);
		}
	}
}
