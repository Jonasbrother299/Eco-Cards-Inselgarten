using Godot;
using System.Collections.Generic;

// Only two of the six imported ground meshes have peaks above the level
// of the lily pads. Keep their outlines, texture coordinates and all the
// low vertices. A single shared copy per source is enough for the island.
internal sealed class GardenGround
{
	private readonly Dictionary<Mesh,Mesh> _beds = new();
	private readonly Dictionary<MeshInstance3D,Mesh> _original = new();

	internal void Adjust(MeshInstance3D node,bool level)
	{
		if (!level)
		{
			if (_original.Remove(node,out var old)) node.Mesh=old;
			return;
		}
		if (_original.ContainsKey(node) || node.Mesh is not ArrayMesh mesh ||
			mesh.GetSurfaceCount()!=1 || mesh.GetAabb().End.Y<=.159f) return;
		if (!_beds.TryGetValue(mesh,out var bed)) _beds[mesh]=bed=Level(mesh);
		_original[node]=mesh;
		node.Mesh=bed;
	}

	private static Mesh Level(ArrayMesh source)
	{
		using var arrays=source.SurfaceGetArrays(0);
		var points=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
		var normals=arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
		var tangents=arrays[(int)Mesh.ArrayType.Tangent].AsFloat32Array();
		const float line=.109f, grade=.314f;
		for (int i=0;i<points.Length;i++)
		{
			if (points[i].Y<=line) continue;
			points[i].Y=line+grade*(points[i].Y-line);
			normals[i]=(normals[i] with { Y=normals[i].Y/grade }).Normalized();
			int k=i*4;
			Vector3 t=new(tangents[k],tangents[k+1]*grade,tangents[k+2]);
			t=t.Normalized();
			tangents[k]=t.X;
			tangents[k+1]=t.Y;
			tangents[k+2]=t.Z;
		}
		arrays[(int)Mesh.ArrayType.Vertex]=points;
		arrays[(int)Mesh.ArrayType.Normal]=normals;
		arrays[(int)Mesh.ArrayType.Tangent]=tangents;
		var bed=new ArrayMesh();
		bed.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
		bed.SurfaceSetMaterial(0,source.SurfaceGetMaterial(0));
		return bed;
	}
}
