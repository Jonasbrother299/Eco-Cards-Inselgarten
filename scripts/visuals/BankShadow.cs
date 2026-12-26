using Godot;
using System.Collections.Generic;

// Only the eight closed, invisible clusters on a distant bank tree cast
// shadows. Fit a hull to each cluster separately. A single hull across
// the whole crown would also shadow the gaps between branches.
internal static class BankShadow
{
	internal static Mesh Build(Mesh source,GraphicsDetail quality)
	{
		if (quality==GraphicsDetail.Full || source is not ArrayMesh mesh ||
			mesh.GetSurfaceCount()!=1 || mesh.SurfaceGetArrayIndexLen(0)!=440*3) return source;
		var faces=mesh.GetFaces();
		var clusters=new List<HashSet<Vector3>>(8);
		for (int i=0;i<faces.Length;i+=3)
		{
			// The importer splits vertices at flat shading boundaries.
			// Recover the connected shells by shared position instead.
			Vector3 a=faces[i], b=faces[i+1], c=faces[i+2];
			HashSet<Vector3> joined=null;
			for (int j=clusters.Count-1;j>=0;j--)
			{
				var part=clusters[j];
				if (!part.Contains(a) && !part.Contains(b) && !part.Contains(c)) continue;
				if (joined==null) joined=part;
				else
				{
					joined.UnionWith(part);
					clusters.RemoveAt(j);
				}
			}
			if (joined==null) clusters.Add(joined=new());
			joined.Add(a);
			joined.Add(b);
			joined.Add(c);
		}
		if (clusters.Count!=8) return source;
		int slices=quality==GraphicsDetail.Economy?6:8;
		var points=new List<Vector3>(96);
		var indices=new List<int>(480);
		foreach (var cloud in clusters)
		{
			Vector3 low=Vector3.Inf, high=-Vector3.Inf;
			foreach (Vector3 v in cloud)
			{
				low=low.Min(v);
				high=high.Max(v);
			}
			var centre=(low+high)*.5f;
			int start=points.Count;
			points.Add(centre with { Y=high.Y });
			points.Add(centre with { Y=low.Y });
			var ring=new HashSet<Vector3>();
			// The three larger boughs also protrude underneath the main
			// canopy. Sample their lower contour as well as the horizon.
			int elevations=cloud.Count>30 ? 2 : 1;
			for (int k=0;k<elevations;k++)
			for (int i=0;i<slices;i++)
			{
				var dir=Vector2.FromAngle(i*Mathf.Tau/slices);
				var direction=new Vector3(dir.X,-1.35f*k,dir.Y);
				var extreme=centre;
				float best=0;
				foreach (Vector3 v in cloud)
				{
					float dot=(v-centre).Dot(direction);
					if (dot<=best) continue;
					best=dot;
					extreme=v;
				}
				if (ring.Add(extreme)) points.Add(extreme);
			}
			if (ring.Count<3) return source;
			var surface=new Dictionary<Vector3I,Vector3I>();
			void Face(int a,int b,int c)
			{
				int min=Mathf.Min(a,Mathf.Min(b,c));
				int max=Mathf.Max(a,Mathf.Max(b,c));
				var key=new Vector3I(min,a+b+c-min-max,max);
				if (surface.Remove(key)) return; // interior face, shared by two tetrahedra
				if ((points[b]-points[a]).Cross(points[c]-points[a]).Dot(points[a]-centre)>0)
					(b,c)=(c,b);
				surface.Add(key,new(a,b,c));
			}
			int[] volume=Geometry3D.TetrahedralizeDelaunay(points.GetRange(start,points.Count-start).ToArray());
			if (volume.Length<4) return source;
			for (int j=0;j<volume.Length;j+=4)
			{
				int a=start+volume[j], b=start+volume[j+1], c=start+volume[j+2], d=start+volume[j+3];
				Face(a,b,c);
				Face(a,b,d);
				Face(a,c,d);
				Face(b,c,d);
			}
			foreach (var face in surface.Values)
			{
				indices.Add(face.X);
				indices.Add(face.Y);
				indices.Add(face.Z);
			}
		}

		using var arrays=new Godot.Collections.Array();
		arrays.Resize((int)Mesh.ArrayType.Max);
		arrays[(int)Mesh.ArrayType.Vertex]=points.ToArray();
		arrays[(int)Mesh.ArrayType.Index]=indices.ToArray();
		var result=new ArrayMesh();
		result.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
		return result;
	}
}
