using Godot;
using System.Collections.Generic;

public partial class BoardManager
{
	private readonly record struct ShoreStone(MultiMesh Mesh,int Id,Transform3D Original,float Drop,int Under);
	private List<ShoreStone> _shoreStones;
	private int _landings;

	// Leave stone meshes and the rest of the river untouched. Cache just
	// those stones which could pierce a deck, using the original CPU poses.
	// Reading individual transforms back from the driver can stall a frame.
	private List<ShoreStone> FindShoreStones()
	{
		var result=new List<ShoreStone>();
		foreach (var batch in _stoneSceneBatches.Values)
		foreach (var part in batch.Meshes)
		{
			if (part.Draw==null) continue;
			Aabb shape=part.Mesh.GetAabb();
			for (int i=0;i<batch.Instances.Count;i++)
			{
				var pose=batch.Instances[i]*part.LocalTransform;
				if (pose.Origin.LengthSquared()>121f) continue;
				Aabb extent=pose*shape;
				float drop=extent.End.Y-.122f;
				if (drop<=0) continue;
				int mask=GardenShore.Under(extent.GetCenter(),HexSize);
				if (mask!=0) result.Add(new(part.Draw,i,pose,drop,mask));
			}
		}
		return result;
	}

	// Trace the permanent banks once, before the editor may lower a few
	// rocks under a jetty. A texture follows all viewpoints and seasons.
	internal void TraceBanks(Waterline line)
	{
		var board=GlobalTransform;
		foreach (var batch in _stoneSceneBatches.Values)
		foreach (var part in batch.Meshes)
		{
			if (part.Draw==null) continue;
			var triangles=part.Mesh.GetFaces();
			foreach (var placement in batch.Instances)
				line.Trace(triangles,board*(placement*part.LocalTransform));
		}
	}

	internal void OpenShore(int occupied)
	{
		if (_landings==occupied) return;
		_shoreStones??=FindShoreStones();
		foreach (var rock in _shoreStones)
		{
			bool lower=(rock.Under&occupied)!=0;
			if (lower==((rock.Under&_landings)!=0)) continue;
			var pose=rock.Original;
			if (lower) pose.Origin.Y-=rock.Drop;
			rock.Mesh.SetInstanceTransform(rock.Id,pose);
		}
		_landings=occupied;
	}
}
