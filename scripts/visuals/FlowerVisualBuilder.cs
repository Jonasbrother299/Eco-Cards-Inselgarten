using Godot;

public static class FlowerVisualBuilder
{
	private static readonly Vector3[] ClusterOffsets =
	{
		Vector3.Zero,
		new Vector3(-0.15f, 0.0f, 0.10f),
		new Vector3(0.15f, 0.0f, 0.08f),
		new Vector3(0.03f, 0.0f, -0.15f),
		new Vector3(-0.20f, 0.0f, -0.10f),
		new Vector3(0.20f, 0.0f, -0.08f),
		new Vector3(-0.03f, 0.0f, 0.19f)
	};

	private static readonly float[] ClusterScaleMultipliers =
	{
		1.0f,
		0.82f,
		0.90f,
		0.76f,
		0.84f,
		0.72f,
		0.78f
	};

	private static readonly float[] ClusterRotations =
	{
		0.0f,
		42.0f,
		-35.0f,
		85.0f,
		-72.0f,
		128.0f,
		-118.0f
	};

	public static Node3D Create(
		PlantInstance plant,
		float modelScale,
		int matureFlowerCount,
		HexCoord coord = default)
	{
		Node3D root = new Node3D();
		root.Name = "Flower_Visual";

		if (TryAddModelCluster(
			root,
			plant,
			modelScale,
			matureFlowerCount, coord))
		{
			return root;
		}

		AddFallbackVisual(root, plant);
		return root;
	}

	private static bool TryAddModelCluster(
		Node3D root,
		PlantInstance plant,
		float modelScale,
		int matureFlowerCount, HexCoord coord)
	{
		int stage = Mathf.Clamp(plant?.VisualGrowthStage ?? 1, 1, 3);
		PackedScene flowerScene = plant?.Definition?.PlantScene;
		Godot.Collections.Array<PackedScene> growthScenes =
			plant?.Definition?.GrowthStageScenes;

		if (stage < 3 &&
			growthScenes != null &&
			growthScenes.Count >= 2)
		{
			flowerScene = growthScenes[stage - 1];
		}

		if (flowerScene == null)
			return false;

		int maximumCount = Mathf.Clamp(
			matureFlowerCount,
			1,
			ClusterOffsets.Length);
		int visibleCount = stage < 3 ? 1 : maximumCount;
		float stageVisibilityScale = stage switch
		{
			1 => 1.6f,
			2 => 1.15f,
			_ => 1.0f
		};
		float safeModelScale = Mathf.Max(0.01f, modelScale);

		for (int i = 0; i < visibleCount; i++)
		{
			Node instance = flowerScene.Instantiate();

			// A single instanced umbel mesh can cover all three growth stages.
			// Retain the per-stage model path for custom flower scenes.
			if (i == 0 && instance is MultiMeshInstance3D { Multimesh.Mesh: not null } cluster)
			{
				SetStems(cluster, coord, stage, safeModelScale, maximumCount);
				root.AddChild(cluster);
				return true;
			}

			if (instance is not Node3D flowerModel)
			{
				instance?.Free();
				ClearChildren(root);
				return false;
			}

			flowerModel.Name = $"FlowerModel_{i + 1}";
			flowerModel.Position = ClusterOffsets[i];
			flowerModel.RotationDegrees =
				new Vector3(0.0f, ClusterRotations[i], 0.0f);
			flowerModel.Scale *=
				safeModelScale *
				stageVisibilityScale *
				ClusterScaleMultipliers[i];

			root.AddChild(flowerModel);
		}

		return true;
	}

	private static readonly StringName Growth = "growth";

	private static void SetStems(MultiMeshInstance3D cluster, HexCoord coord, int stage, float scale, int count)
	{
		int visible = stage == 1 ? 1 : count;
		var group = new MultiMesh
		{
			TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
			UseCustomData = true,
			Mesh = cluster.Multimesh.Mesh,
			InstanceCount = visible
		};
		for (int i = 0; i < visible; i++)
		{
			var (pose, variation) = Stem(coord, scale, i, count);
			group.SetInstanceTransform(i, pose);
			group.SetInstanceCustomData(i, variation);
		}
		cluster.Multimesh = group;
		cluster.SetInstanceShaderParameter(Growth, (float)stage);
	}

	internal static (Transform3D, Color) Stem(HexCoord coord, float scale, int i, int count)
	{
		float seed = Mathf.PosMod(coord.Q * 1.3357f + coord.R * 2.4661f, Mathf.Tau);
		float a = seed + Mathf.Tau * (i - 1) / Mathf.Max(1, count - 1);
		float spread = i == 0 ? 0 : (.87f + .06f * Mathf.Cos(a*3.41f)) * scale;
		Vector3 point = new(spread * Mathf.Cos(a), 0, spread * Mathf.Sin(a));
		float height = scale * ClusterScaleMultipliers[i] * (1 + .055f * Mathf.Sin(seed + 2.14f*i));
		var pose = new Basis(Vector3.Up, seed + i * 2.4f).Scaled(Vector3.One * height);
		float lag = i == 0 ? 0 : 1 + .17f * i / count;
		var variation = new Color(lag, a, .51f + .46f * Mathf.Cos(a + seed), 1);
		return (new Transform3D(pose, point), variation);
	}

	internal static void Animate(Node3D root, int before, int stage)
	{
		// Resumed boards already have their flowers. Only sprout new plants
		// and unfurl heads when changing stage in a live match.
		if (before >= stage || (before == 0 && stage > 1) ||
			root.GetChildCount() != 1 || root.GetChild(0) is not MultiMeshInstance3D cluster)
			return;
		cluster.SetInstanceShaderParameter(Growth, (float)before);
		var animation = cluster.CreateTween();
		animation.TweenMethod(Callable.From<float>(value => cluster.SetInstanceShaderParameter(Growth, value)),
			(float)before, (float)stage, stage == 3 ? 2.4 : 1.25);
	}

	private static void ClearChildren(Node root)
	{
		foreach (Node child in root.GetChildren())
		{
			root.RemoveChild(child);
			child.Free();
		}
	}

	private static void AddFallbackVisual(Node3D root, PlantInstance plant)
	{
		int stage = Mathf.Clamp(plant?.VisualGrowthStage ?? 1, 1, 3);

		AddFlower(
			root,
			Vector3.Zero,
			stage == 1 ? 0.55f : 0.85f,
			hasBloom: stage >= 2,
			new Color(0.82f, 0.42f, 0.68f));

		if (stage >= 2)
		{
			AddFlower(
				root,
				new Vector3(-0.18f, 0.0f, 0.12f),
				0.68f,
				hasBloom: true,
				new Color(0.92f, 0.62f, 0.34f));
		}

		if (stage >= 3)
		{
			AddFlower(
				root,
				new Vector3(0.20f, 0.0f, 0.08f),
				0.72f,
				hasBloom: true,
				new Color(0.66f, 0.50f, 0.88f));

			AddFlower(
				root,
				new Vector3(0.05f, 0.0f, -0.18f),
				0.58f,
				hasBloom: true,
				new Color(0.90f, 0.78f, 0.38f));
		}
	}

	private static void AddFlower(
		Node3D root,
		Vector3 offset,
		float scale,
		bool hasBloom,
		Color petalColor)
	{
		float stemHeight = 0.48f * scale;

		root.AddChild(VisualPrimitiveFactory.CreateCylinder(
			offset + new Vector3(0.0f, stemHeight * 0.5f, 0.0f),
			0.018f * scale,
			0.025f * scale,
			stemHeight,
			new Color(0.24f, 0.48f, 0.20f)));

		root.AddChild(VisualPrimitiveFactory.CreateSphere(
			offset + new Vector3(0.06f * scale, stemHeight * 0.55f, 0.0f),
			0.055f * scale,
			new Color(0.32f, 0.58f, 0.24f),
			new Vector3(1.5f, 0.45f, 0.8f)));

		if (!hasBloom)
		{
			root.AddChild(VisualPrimitiveFactory.CreateSphere(
				offset + new Vector3(0.0f, stemHeight + 0.035f, 0.0f),
				0.055f * scale,
				new Color(0.30f, 0.56f, 0.24f),
				new Vector3(0.85f, 1.2f, 0.85f)));
			return;
		}

		Vector3 bloomCenter = offset + new Vector3(0.0f, stemHeight + 0.04f, 0.0f);

		root.AddChild(VisualPrimitiveFactory.CreateSphere(
			bloomCenter,
			0.052f * scale,
			new Color(0.82f, 0.68f, 0.18f)));

		Vector3[] petalOffsets =
		{
			new Vector3(0.0f, 0.0f, 0.075f),
			new Vector3(0.0f, 0.0f, -0.075f),
			new Vector3(0.075f, 0.0f, 0.0f),
			new Vector3(-0.075f, 0.0f, 0.0f)
		};

		foreach (Vector3 petalOffset in petalOffsets)
		{
			root.AddChild(VisualPrimitiveFactory.CreateSphere(
				bloomCenter + petalOffset * scale,
				0.052f * scale,
				petalColor,
				new Vector3(1.2f, 0.48f, 1.2f)));
		}
	}
}
