using Godot;
using System.Collections.Generic;
using static Godot.Mathf;

// Only the far shore uses these meshes. Retain the painted UVs, tangents,
// high and low points of each of the three original terrain shapes. Trace
// the six shared edges exactly, omitting hidden bevels and the underside.
internal static class BankGround
{
	internal static Mesh Build(Mesh original,GraphicsDetail quality)
	{
		if (quality==GraphicsDetail.Full || original is not ArrayMesh terrain ||
			terrain.GetSurfaceCount()!=1 || terrain.SurfaceGetArrayIndexLen(0)!=458*3)
			return original;
		using var arrays=terrain.SurfaceGetArrays(0);
		var source=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
		var normals=arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
		var tangent=arrays[(int)Mesh.ArrayType.Tangent].AsFloat32Array();
		var uv=arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array();
		if (source.Length!=uv.Length || source.Length!=normals.Length || tangent.Length!=source.Length*4)
			return original;

		var vertices=new List<Vector3>(60);
		var axes=new List<Vector3>(60);
		var map=new List<Vector2>(60);
		var frames=new List<float>(240);
		var indices=new List<int>(240);
		var points=new List<Vector2>(36);
		var samples=new HashSet<int>();
		int Add(int slot,Vector3 position)
		{
			vertices.Add(position);
			axes.Add(normals[slot]);
			map.Add(uv[slot]);
			for (int k=0;k<4;k++) frames.Add(tangent[slot*4+k]);
			return vertices.Count-1;
		}

		// Different vertices coincide on the seams of this atlas. Match
		// the normal as well as the position to stay on the correct island.
		int Nearest(Vector3 point,Vector3 normal)
		{
			int found=-1;
			float distance=float.MaxValue;
			for (int i=0;i<source.Length;i++)
			{
				if (normal.Dot(normals[i])<.811f) continue;
				float d=source[i].DistanceSquaredTo(point);
				if (d>=distance) continue;
				found=i;
				distance=d;
			}
			return found;
		}

		void Top(int slot)
		{
			if (slot<0 || !samples.Add(slot)) return;
			Vector3 p=source[slot];
			var flat=new Vector2(p.X,p.Z);
			if (points.Contains(flat)) return;
			points.Add(flat);
			Add(slot,p);
		}

		for (int i=0;i<6;i++)
		{
			var corner=Vector2.FromAngle(Pi/6+i*Pi/3);
			var point=new Vector3(corner.X,.0913f,corner.Y);
			int k=Nearest(point,Vector3.Up);
			if (k<0 || source[k].DistanceTo(point)>.025f) return original;
			points.Add(corner);
			samples.Add(k);
			Add(k,point);
		}
		int peak=0,dip=-1;
		for (int i=0;i<source.Length;i++)
		{
			if (source[i].Y>source[peak].Y) peak=i;
			if (normals[i].Y>.85f && (dip<0 || source[i].Y<source[dip].Y)) dip=i;
		}
		Top(peak);
		Top(dip);
		Top(Nearest(Vector3.Up*.1f,Vector3.Up));
		for (int ring=1;ring<=2;ring++)
		{
			int count=(quality==GraphicsDetail.Economy?4:7)*ring;
			for (int i=0;i<count;i++)
			{
				var dir=Vector2.FromAngle(i*Tau/count)*(.381f*ring);
				Top(Nearest(new(dir.X,.1f,dir.Y),Vector3.Up));
			}
		}
		int[] faces=Geometry2D.TriangulateDelaunay(points.ToArray());
		if (faces.Length<18) return original;
		for (int i=0;i<faces.Length;i+=3)
		{
			int a=faces[i], b=faces[i+1], c=faces[i+2];
			if ((points[b]-points[a]).Cross(points[c]-points[a])<0) (b,c)=(c,b);
			indices.Add(a);
			indices.Add(b);
			indices.Add(c);
		}

		for (int i=0;i<6;i++)
		{
			Vector3 left=vertices[i],right=vertices[(i+1)%6];
			Vector3 axis=new Vector3(left.X+right.X,0,left.Z+right.Z).Normalized();
			int first=vertices.Count;
			foreach (Vector3 point in new[]{left,right,left with {Y=-.1f},right with {Y=-.1f}})
			{
				int corner=Nearest(point,axis);
				if (corner<0) return original;
				Add(corner,point);
			}
			indices.AddRange(new[]{first,first+2,first+1,first+1,first+2,first+3});
		}

		arrays[(int)Mesh.ArrayType.Vertex]=vertices.ToArray();
		arrays[(int)Mesh.ArrayType.Normal]=axes.ToArray();
		arrays[(int)Mesh.ArrayType.Tangent]=frames.ToArray();
		arrays[(int)Mesh.ArrayType.TexUV]=map.ToArray();
		arrays[(int)Mesh.ArrayType.Index]=indices.ToArray();
		var shore=new ArrayMesh();
		shore.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
		shore.SurfaceSetMaterial(0,terrain.SurfaceGetMaterial(0));
		return shore;
	}
}
