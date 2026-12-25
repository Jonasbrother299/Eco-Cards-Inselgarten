using Godot;

// Reuse the original branch transforms and close mesh of the starting oak
// and birches. Drop overlapping planes, never a whole spray, in the distance.
// These MultiMeshes are separate from the ones used by the opposite bank.
internal static class CanopyCards
{
	private static MultiMesh _oak, _birch;

	internal static void Configure(Node3D tree,bool oak)
	{
		var crown=tree.GetNodeOrNull<MultiMeshInstance3D>(
			oak?"Leaves/MultiMeshInstance3D":"BirchLeaves/MultiMeshInstance3D");
		if (crown?.Multimesh is not { InstanceCount:128, Mesh:ArrayMesh source } group ||
			source.GetSurfaceCount()!=1 || source.SurfaceGetArrayIndexLen(0)!=16*18) return;
		ref var shared=ref (oak?ref _oak:ref _birch);
		if (shared==null)
		{
			using var arrays=source.SurfaceGetArrays(0);
			var indices=arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
			using var levels=new Godot.Collections.Dictionary
			{
				[.034f]=Select(indices,2),
				[.061f]=Select(indices,1)
			};
			var sprays=new ArrayMesh();
			sprays.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays,lods:levels);
			sprays.SurfaceSetMaterial(0,source.SurfaceGetMaterial(0));
			shared=(MultiMesh)group.Duplicate();
			shared.Mesh=sprays;
		}
		crown.Multimesh=shared;
	}

	internal static int[] Select(int[] indices,int planes)
	{
		var result=new int[16*6*planes];
		for (int spray=0;spray<16;spray++)
		for (int i=0;i<planes;i++)
			System.Array.Copy(indices,18*spray+(spray+i)%3*6,result,6*(spray*planes+i),6);
		return result;
	}
}
