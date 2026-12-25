using Godot;
using System.Collections.Generic;

// During a portrait the board is paused. Reserve one layer for trees between
// the lens and the animal. Other cameras still see the planted forest. Keep
// each original mask, including canopy shadow receivers and inspection bits.
internal sealed class PortraitSightlines
{
	private const int ScreenLayer = 18;
	private const uint ScreenMask = 1u << (ScreenLayer - 1);
	private readonly List<Tree> _trees = new();

	private sealed class Tree
	{
		public Vector2 Base;
		public float Radius;
		public bool Hidden;
		public readonly List<(VisualInstance3D Node, uint Layers)> Parts = new();

		public void Mask(bool hidden)
		{
			if (Hidden == hidden) return;
			Hidden = hidden;
			foreach (var (node, layers) in Parts)
				if (GodotObject.IsInstanceValid(node))
					node.Layers = hidden ? ScreenMask : layers;
		}
	}

	public PortraitSightlines(WildlifeTrail trail, Camera3D camera)
	{
		camera.SetCullMaskValue(ScreenLayer, false);
		var board = trail.Frame.GetParent<BoardManager>();
		foreach (var cell in board.BoardData.Tiles.Values)
		{
			var plant = cell.Plant ?? cell.DeadPlant;
			if (plant?.Definition.Type is not (PlantType.Birch or PlantType.Oak)) continue;
			var tile = board.GetTileView(cell.Coord);
			var center = trail.Frame.ToLocal(tile.GlobalPosition);
			float radius = plant.Definition.Type == PlantType.Oak ? 4.7f : 2.64f;
			var tree = new Tree { Base = new(center.X, center.Z), Radius = radius };
			var anchor = tile.GetNodeOrNull<Node3D>("PlantAnchor");
			if (anchor == null) continue;
			foreach (var part in anchor.FindChildren("*", "VisualInstance3D", true, false))
				if (part is VisualInstance3D view && view.Layers != 0)
					tree.Parts.Add((view, view.Layers));
			_trees.Add(tree);
		}
	}

	public void Frame(Vector3 camera, Vector3 target)
	{
		var eye = new Vector2(camera.X, camera.Z);
		var focus = new Vector2(target.X, target.Z);
		var ray = eye - focus;
		float length2 = Mathf.Max(.00001f, ray.LengthSquared());
		foreach (var tree in _trees)
		{
			var offset = tree.Base - focus;
			float projection = offset.Dot(ray);
			// A wider exit threshold keeps foliage from flickering on orbit.
			float radius = tree.Radius + (tree.Hidden ? .56f : 0);
			var closest = ray * Mathf.Clamp(projection / length2, 0, 1);
			tree.Mask(projection > (tree.Hidden ? -.6f : 0) &&
				offset.DistanceSquaredTo(closest) < radius * radius);
		}
	}

	public void Restore()
	{
		foreach (var tree in _trees) tree.Mask(false);
	}
}
