using Godot;

// The broadleaf tree on the far bank contains 80 transforms of the same
// 16 sprays. A single indexed mesh shared by these trees lets Forward+
// instance them while keeping range and frustum culling per tree.
internal static class BankCanopy
{
	internal static ArrayMesh Build(MultiMesh groups,GraphicsDetail quality)
	{
		if (groups.Mesh is not ArrayMesh mesh || mesh.GetSurfaceCount()!=1 ||
			mesh.SurfaceGetArrayIndexLen(0)!=16*3*6 ||
			groups.UseColors || groups.UseCustomData || groups.TransformFormat!=MultiMesh.TransformFormatEnum.Transform3D)
			return null;
		int count=quality switch { GraphicsDetail.Economy=>16,GraphicsDetail.Full=>80,_=>29 };
		float[] buffer=groups.Buffer;
		if (groups.InstanceCount<count || buffer.Length!=groups.InstanceCount*12) return null;
		using var source=mesh.SurfaceGetArrays(0);
		var points=source[(int)Mesh.ArrayType.Vertex].AsVector3Array();
		var normals=source[(int)Mesh.ArrayType.Normal].AsVector3Array();
		var mapping=source[(int)Mesh.ArrayType.TexUV].AsVector2Array();
		var indices=source[(int)Mesh.ArrayType.Index].AsInt32Array();
		if (normals.Length!=points.Length || mapping.Length!=points.Length) return null;
		var vertices=new Vector3[points.Length*count];
		var axes=new Vector3[vertices.Length];
		var uv=new Vector2[vertices.Length];
		var origins=new float[vertices.Length*3];
		var near=new int[count*indices.Length];
		var middle=new int[count*16*2*6];
		var far=new int[count*16*6];
		var horizon=new int[count*8*6];
		for (int i=0;i<count;i++)
		{
			// A stored MultiMesh buffer is three rows of four floats, also
			// available in the headless renderer used for the asset tests.
			int k=(i*groups.InstanceCount/count)*12;
			Vector3 Read(int slot) => new(buffer[k+slot],buffer[k+4+slot],buffer[k+8+slot]);
			Basis frame=new(Read(0),Read(1),Read(2));
			Vector3 origin=Read(3);
			int start=i*points.Length;
			for (int j=0;j<points.Length;j++)
			{
				int vertex=start+j;
				vertices[vertex]=frame*points[j]+origin;
				axes[vertex]=(frame*normals[j]).Normalized();
				uv[vertex]=mapping[j];
				origins[vertex*3]=origin.X;
				origins[vertex*3+1]=origin.Y;
				origins[vertex*3+2]=origin.Z;
			}
			for (int j=0;j<indices.Length;j++) near[i*indices.Length+j]=start+indices[j];
			// At a distance, drop one of the three overlapping leaf cards at
			// a time. Vary the retained direction across neighbouring sprays.
			for (int j=0;j<16;j++)
			{
				int spray=i*16+j;
				for (int card=0;card<2;card++)
				{
					int first=i*indices.Length+j*18+(spray+card)%3*6;
					System.Array.Copy(near,first,middle,spray*12+card*6,6);
					if (card!=0) continue;
					System.Array.Copy(near,first,far,spray*6,6);
					if (j%2==i%2) System.Array.Copy(near,first,horizon,spray/2*6,6);
				}
			}
		}

		using var arrays=new Godot.Collections.Array();
		arrays.Resize((int)Mesh.ArrayType.Max);
		arrays[(int)Mesh.ArrayType.Vertex]=vertices;
		arrays[(int)Mesh.ArrayType.Normal]=axes;
		arrays[(int)Mesh.ArrayType.TexUV]=uv;
		arrays[(int)Mesh.ArrayType.Custom0]=origins;
		arrays[(int)Mesh.ArrayType.Index]=near;
		using var lods=new Godot.Collections.Dictionary();
		float detail=quality==GraphicsDetail.Full?1.38f:quality==GraphicsDetail.Economy?.821f:1f;
		lods[.085f*detail]=middle;
		lods[.145f*detail]=far;
		lods[.297f*detail]=horizon;
		var flags=(Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift);
		var result=new ArrayMesh();
		result.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays,lods:lods,flags:flags);
		return result;
	}
}
