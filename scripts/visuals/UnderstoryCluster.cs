using Godot;
using System.Collections.Generic;

// Group the footprints but let Forward+ instance identical meshes across
// the whole board. Per-instance uniforms retain each shoot's colours,
// canopy tint and animation without a material copy per plant.
internal static class UnderstoryCluster
{
	private static readonly StringName Opening = "opening";
	private static readonly StringName Variation = "variation";
	internal static readonly StringName Shade = "canopy_filter";

	internal static void Pack(Node3D cluster, IReadOnlyList<Node3D> order, HexCoord coord, bool moss)
	{
		if (order.Count == 0) return;
		foreach (var part in order)
		{
			if (part is not MeshInstance3D || !part.IsInGroup("understory") ||
				part.GetNodeOrNull<CollisionShape3D>("StaticBody3D/CollisionShape3D")?.Shape == null)
				return;
		}

		var body = new StaticBody3D { Name = "Footprints" };
		body.AddToGroup(moss ? "grass_blocker" : "grass_base_blocker");
		if (!moss) body.AddToGroup("grass_tight_blocker");
		for (int i = 0; i < order.Count; i++)
		{
			var part = (MeshInstance3D)order[i];
			var shape = part.GetNode<CollisionShape3D>("StaticBody3D/CollisionShape3D");
			var oldBody = shape.GetParent<Node3D>();
			var placement = part.Transform * oldBody.Transform * shape.Transform;
			// This collider leaves the authored scene for a runtime-only body.
			shape.Owner = null;
			oldBody.RemoveChild(shape);
			oldBody.Free();
			shape.Transform = placement;
			body.AddChild(shape);
			// Child order now corresponds to the day each shoot first appears.
			cluster.MoveChild(part,i);
			float variation = Mathf.PosMod(.77f + coord.Q * .319f + coord.R * .765f + i * .618f, 1);
			part.SetInstanceShaderParameter(Variation, variation);
			part.ExtraCullMargin = .08f;
		}
		cluster.AddChild(body);
	}

	internal static bool Animate(Node3D cluster, int first, float duration)
	{
		var body = cluster.GetNodeOrNull<StaticBody3D>("Footprints");
		if (body == null) return false;
		if (first >= body.GetChildCount()) return true;
		var tween = cluster.CreateTween().SetParallel();
		for (int i = first; i < body.GetChildCount(); i++)
		{
			var shoot = cluster.GetChild<MeshInstance3D>(i);
			float delay = .041f * (i - first);
			shoot.SetInstanceShaderParameter(Opening, 0f);
			tween.TweenMethod(Callable.From<float>(value => shoot.SetInstanceShaderParameter(Opening,value)),
				0f,1f,duration * (1-delay)).SetDelay(duration * delay);
		}
		return true;
	}
}
