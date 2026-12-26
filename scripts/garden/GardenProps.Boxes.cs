using Godot;
using System;

internal partial class GardenProps
{
	// A bracket follows the height animation of the wall even while the
	// plants unfurl independently. All four values are per instance.
	private void Boxes(GardenPiece piece,Transform3D pose,Animation state,bool wet)
	{
		string model=GardenBoxes.Model(piece.Rim);
		foreach (var mount in GardenBoxes.Mounts(piece.Tool))
		{
			float lift=mount.Origin.Y/mount.Basis.Y.Y;
			var data=new Color(wet?1:0,state.Bloom,lift,state.Born);
			_writing.Include(model,pose*mount,Coat.Edge,data);
		}
	}

	// A wreath may preview six different buildings, each above a different
	// bed. Keep one lazy ghost per flower, with at most four boxes per host.
	private readonly MultiMeshInstance3D[] _boxGhosts=new MultiMeshInstance3D[GardenBoxes.Varieties+1];

	private void BoxPreview(HexTile tile,GardenPiece piece,GardenPattern pattern,GardenPlan plan,bool carry)
	{
		foreach (var ghost in _boxGhosts) ghost?.Hide();
		if (tile==null || tile.Coord.Equals(default) || plan==null ||
			!GardenBoxes.Bloom(piece.Rim) && !GardenBoxes.Fits(piece.Tool)) return;
		Span<(HexCoord At,GardenPiece Brush)> points=stackalloc (HexCoord,GardenPiece)[6];
		Span<int> used=stackalloc int[_boxGhosts.Length];
		used.Clear();
		int n=GardenPlan.Copies(tile.Coord,piece,pattern,points);
		for (int i=0;i<n;i++)
		{
			var (at,look)=points[i];
			var old=plan.At(at);
			var next=carry ? look : look.Rim!=0 ? old with { Rim=look.Rim } : look with { Rim=old.Rim };
			if (!GardenBoxes.Grows(next) || next.Tool==old.Tool && next.Rim==old.Rim && next.Turn==old.Turn) continue;
			int k=(int)next.Rim;
			var group=_boxGhosts[k];
			if (group==null)
			{
				group=_boxGhosts[k]=new MultiMeshInstance3D
				{
					Name="Kastenvorschau"+k,Transparency=.412f, Visible=false,
					CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
					Multimesh=new MultiMesh
					{
						TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,InstanceCount=24
					}
				};
				AddChild(group);
			}
			var meshes=group.Multimesh;
			if (used[k]==0)
			{
				meshes.Mesh=GD.Load<Mesh>(Asset(GardenBoxes.Model(next.Rim),n>2));
				group.MaterialOverride=_paint[(int)Coat.Edge,n>2?1:0];
			}
			var pose=Pose(_board.GetTileView(at),next);
			foreach (var mount in GardenBoxes.Mounts(next.Tool))
				meshes.SetInstanceTransform(used[k]++,pose*mount);
		}
		for (int i=1;i<used.Length;i++)
		{
			if (used[i]==0) continue;
			_boxGhosts[i].Multimesh.VisibleInstanceCount=used[i];
			_boxGhosts[i].Show();
		}
	}
}
