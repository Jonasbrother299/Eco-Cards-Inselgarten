using Godot;
using System.Collections.Generic;

// Two imported floor surfaces under every playable tile. Keep the scene
// meshes as sources for grass, height sampling, decals and wet beds. Only
// the batches are visible once transient canopy shading has settled.
internal sealed class IslandFloor(BoardManager board)
{
	private readonly record struct Surface(Mesh Shape,Material Colour,uint Layers,
		GeometryInstance3D.ShadowCastingSetting Shadows,float Detail);
	private readonly record struct Patch(HexTile Tile,MeshInstance3D Model,Transform3D Pose,uint Layers);
	private readonly Dictionary<Surface,InstanceBatch> _groups=new();
	private readonly List<Patch> _patches=new();
	private readonly HashSet<GeometryInstance3D> _sources=new();
	internal bool Tracks(GeometryInstance3D model) => _sources.Contains(model);
	private readonly HashSet<Material> _permanent=new();
	private bool _queued,_retired;

	internal void Collect(HexTile tile,MeshInstance3D model)
	{
		if (model.Mesh?.GetSurfaceCount()!=1 || model.GetActiveMaterial(0) is not StandardMaterial3D standard ||
			!model.Name.ToString().StartsWith("Tile",System.StringComparison.Ordinal)) return;
		_permanent.Add(standard);
		_sources.Add(model);
		_patches.Add(new(tile,model,board.GlobalTransform.AffineInverse()*model.GlobalTransform,model.Layers));
		Invalidate();
	}

	internal void Share(Material tint) => _permanent.Add(tint);
	internal void Retire() => _retired=true;

	// Collapse all changes from a full garden import into a single upload.
	// An unchanged island does not poll the scene or rebuild its transforms.
	internal void Invalidate()
	{
		if (_queued || _retired) return;
		_queued=true;
		Callable.From(Update).CallDeferred();
	}

	private void Update()
	{
		_queued=false;
		if (_retired || !GodotObject.IsInstanceValid(board) || !board.IsInsideTree()) return;
		foreach (var group in _groups.Values) group.Begin();
		foreach (var (tile,source,pose,layers) in _patches)
		{
			if (!GodotObject.IsInstanceValid(source) || !source.IsInsideTree()) continue;
			var mask=tile.TerrainLayers(layers);
			var material=source.GetActiveMaterial(0);
			var shape=source.Mesh;
			if (!_permanent.Contains(material))
			{
				// A temporary, continuously changing albedo belongs to just
				// this tile. Never retain one batch per frame of a shadow fade.
				if (mask!=0 && source.Layers!=mask) source.Layers=mask;
				source.Visible=mask!=0;
				continue;
			}
			// Visibility unpairs this surface from nearby lanterns. Simply
			// clearing its render layers can leave light references behind
			// in the Forward+ renderer when the scene is removed.
			if (source.Visible) source.Visible=false;
			if (mask==0) continue;
			var key=new Surface(shape,material,mask,source.CastShadow,source.LodBias);
			if (!_groups.TryGetValue(key,out var batch))
			{
				var model=new MultiMeshInstance3D
				{
					Name="Inselboden_"+_groups.Count,
					Layers=key.Layers, LodBias=key.Detail, CastShadow=key.Shadows,
					MaterialOverride=material,
					Multimesh=new MultiMesh
					{
						Mesh=shape, TransformFormat=MultiMesh.TransformFormatEnum.Transform3D, UseCustomData=true
					}
				};
				board.AddChild(model);
				_groups.Add(key,batch=new InstanceBatch(model));
			}
			batch.Include(pose,default);
		}
		foreach (var group in _groups.Values) group.Submit();
	}
}
