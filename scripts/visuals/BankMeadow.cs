using Godot;
using System.Collections.Generic;
using static Godot.Mathf;

// A broad view sees tens of thousands of clumps on the distant bank.
// Submit a spatially distributed prefix of each arc. The shader uses the
// actual distance at each root to grow the tips back across arc boundaries.
internal partial class BankMeadow : Node
{
	private static readonly StringName RangeMask="grass_outer_edges_45";
	private readonly List<Arc> _arcs=new(12);
	private bool _economy;
	private Vector3 _eye=Vector3.Inf;
	private Vector4 _range;
	private sealed class Arc(MultiMeshInstance3D node,MultiMesh grass,Aabb bounds,int total,Vector3 direction,float inner)
	{
		internal readonly MultiMeshInstance3D Node=node;
		internal readonly MultiMesh Grass=grass;
		internal readonly Aabb Bounds=bounds;
		internal readonly int Total=total;
		internal int Visible=total;

		internal float MinimumSquared(Vector3 eye)
		{
			// A corner of the axis-aligned box often lies in the river.
			// A plane tangent to the bank cuts off that empty corner.
			var point=eye.Clamp(Bounds.Position,Bounds.End);
			float edge=Max(0,inner-direction.Dot(eye));
			float height=point.Y-eye.Y;
			return Max(point.DistanceSquaredTo(eye),edge*edge+height*height);
		}
	}

	// Bit-reversed order samples each contiguous run of sixteen plants
	// before sampling the same run again. Skip the unused tail of the
	// power of two rather than reshuffling during a camera movement.
	internal static int[] Sequence(int count)
	{
		int[] order=new int[count];
		int top=1;
		while (top<count) top<<=1;
		int item=0, next=0;
		for (int i=0;i<top;i++)
		{
			if (item<count) order[next++]=item;
			for (int bit=top>>1;bit>0;bit>>=1)
			{
				item^=bit;
				if ((item&bit)!=0) break;
			}
		}
		return order;
	}

	internal void Add(MultiMeshInstance3D node,List<Transform3D> tufts,GraphicsDetail quality)
	{
		_economy=quality==GraphicsDetail.Economy;
		var mesh=node.Multimesh;
		int n=tufts.Count;
		var order=Sequence(n);
		var buffer=new float[n*MeadowBuffer.Stride];
		Aabb bounds=new(tufts[0].Origin,Vector3.Zero);
		for (int i=0;i<n;i++)
		{
			var tuft=tufts[order[i]];
			bounds=bounds.Expand(tuft.Origin);
			// Static bank clumps have no bed height tween. The target
			// channel instead carries their stable order along the fade.
			MeadowBuffer.Write(buffer,i,tuft,MeadowBuffer.Curve(tuft.Origin),1,(i+.5f)/n);
		}
		mesh.Buffer=buffer;
		var radial=(bounds.GetCenter() with { Y=0 }).Normalized();
		float inner=float.MaxValue;
		foreach (var tuft in tufts) inner=Min(inner,radial.Dot(tuft.Origin));
		_arcs.Add(new(node,mesh,bounds.Grow(.15f),n,radial,inner-.15f));
	}

	internal static Vector4 Range(float fov,float pixels,bool economy)
	{
		if (fov<=0) return default;
		float scale=Tan(DegToRad(fov*.5f))*2.06f*Sqrt(720f/Clamp(pixels,720f,1440f));
		float near=economy?9:11.5f, far=economy?22:26.5f;
		float slope=1f/(far*far-near*near);
		return new(scale*scale*slope,-near*near*slope,economy?.829f:.742f,0);
	}

	internal static int Prefix(int count,float distanceSquared,Vector4 range)
	{
		float loss=range.Z*SmoothStep(0,1,distanceSquared*range.X+range.Y);
		// 14% of the sequence crossfades at once. The last two clumps
		// cover rounding differences between the GPU and CPU at the edge.
		return Min(count,CeilToInt((1.14f-loss)*count)+2);
	}

	public override void _Process(double delta)
	{
		var view=GetViewport();
		if (view.Disable3D || view.GetCamera3D() is not { } camera) return;
		var board=GetParent<Node3D>();
		var eye=board.ToLocal(camera.GlobalPosition);
		var size=view.GetVisibleRect().Size;
		float pixels=camera.KeepAspect==Camera3D.KeepAspectEnum.Height?size.Y:size.X;
		float fov=camera.Projection==Camera3D.ProjectionType.Perspective?camera.Fov:0;
		var range=Range(fov,pixels,_economy);
		bool lens=range!=_range;
		if (!lens && eye.DistanceSquaredTo(_eye)<.0025f) return;
		_range=range;
		_eye=eye;
		foreach (var arc in _arcs)
		{
			if (lens) arc.Node.SetInstanceShaderParameter(RangeMask,range);
			int n=Prefix(arc.Total,arc.MinimumSquared(eye),range);
			if (n==arc.Visible) continue;
			arc.Visible=n;
			arc.Grass.VisibleInstanceCount=n;
		}
	}
}
