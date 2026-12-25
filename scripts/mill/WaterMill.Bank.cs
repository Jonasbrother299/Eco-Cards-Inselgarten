using Godot;
using static Godot.Mathf;

internal partial class WaterMill
{
	private ShaderMaterial _spray, _foam, _smoke;
	private MultiMeshInstance3D _drops;
	private Node3D _grove;

	private void Riverbank()
	{
		// All instances share the meshes and textures the island already uses.
		// Leave room beside the bridge and around both bearings.
		WildlifeTrail.Cluster(this,"scenes/board/plants/bush_common_2.tscn",
			(-2.87f,.01f,.26f,1.12f,.73f),(-3.77f,.04f,-.41f,1.47f,.92f),
			(-1.921f,.01f,.682f,.72f,.42f),(1.54f,.05f,.663f,.66f,.42f),
			(4.642f,.002f,.805f,.93f,.54f),(5.1f,0,-1.23f,1.34f,.88f),
			(-4.81f,0,-3.76f,1.34f,.63f));
		WildlifeTrail.Cluster(this,"assets/models/stylized_nature/Flower_3_Group.gltf",
			(-3.163f,.09f,.69f,.37f,.34f),(-1.362f,.112f,.95f,.209f,.195f),
			(-2.622f,.078f,.89f,.401f,.34f),(4.533f,.091f,1.524f,.289f,.3f),
			(5.18f,.091f,.982f,.396f,.41f),(1.242f,.145f,.747f,.177f,.239f));
		WildlifeTrail.Cluster(this,"scenes/board/tiles/rocks/rock_1.tscn",
			(-2.375f,-.063f,1.15f,1.14f,.481f),(-1.64f,-.059f,1.28f,.61f,.248f),
			(-3.631f,-.096f,.723f,.736f,.386f),(1.289f,-.036f,1.321f,.381f,.247f),
			(4.641f,-.12f,1.704f,.967f,.469f),(5.392f,-.01f,1.8f,.49f,.31f));

		_grove = new Node3D { Name = "Mühlengrund", Visible = false };
		AddChild(_grove);
		WildlifeTrail.Cluster(_grove,"assets/models/stylized_nature/CommonTree_1.gltf",
			(-4.534f,-.11f,-2.253f,1.183f,1.16f),(-8.02f,-.14f,.79f,1.165f,1.07f),
			(5.72f,-.17f,-3.145f,1.416f,1.49f),(1.227f,-.15f,-6.838f,1.5f,1.413f),
			(-8.02f,-.14f,-4.73f,1.18f,1.24f),(-2.924f,-.13f,-6.766f,1.254f,1.2f));
		WildlifeTrail.Cluster(_grove,"assets/models/stylized_nature/Pine_2.gltf",
			(-6.191f,-.39f,-3.73f,1.326f,1.483f),(-9.102f,-.51f,-5.514f,1.274f,1.39f),
			(-11.39f,-1.13f,-3.65f,1.16f,1.31f),(3.04f,-.29f,-7.42f,1.43f,1.15f),
			(9.318f,-.583f,-2.58f,1.347f,1.241f),(8.061f,-.413f,-5.137f,1.25f,1.533f));

		// The grove shares two imported assets with the other chapters.
		// Keep their bark and only animate the local copies of the leaf surface.
		foreach (MultiMeshInstance3D trees in _grove.GetChildren())
		{
			var source = trees.Multimesh.Mesh;
			if (source.GetSurfaceCount() < 2 || source.SurfaceGetMaterial(1) is not StandardMaterial3D leaves)
				continue;
			var local = (Mesh)source.Duplicate();
			var paint = Surface("grove");
			paint.SetShaderParameter("leaf",leaves.AlbedoTexture);
			paint.SetShaderParameter("evergreen",trees.Name.ToString().Contains("Pine"));
			local.SurfaceSetMaterial(1,paint);
			trees.Multimesh.Mesh = local;
		}
	}

	private void Turbulence()
	{
		_foam = Surface("foam");
		_spray = Surface("spray");
		_smoke = Surface("smoke");
		Vector3 origin = Hub*new Vector3(1,0,1);
		AddChild(new MeshInstance3D
		{
			Name = "Strudel", Position = origin + Vector3.Up*.042f, MaterialOverride = _foam,
			Mesh = new PlaneMesh { Size = new(3.91f,2.77f) },
			CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
		});
		_drops = Mist("Gischt",_spray,new SphereMesh { RadialSegments = 5, Rings = 2 },94,origin,
			new Aabb(new(-2,0,-1),new(4.5f,1.56f,2)));
		_drops.Visible = false;
		Mist("Kamin",_smoke,new QuadMesh(),11,new(1.314f,5.889f,-2.94f),
			new Aabb(new(-3.83f,-1,-1.25f),new(5.1f,6,2.5f)));
	}

	private static ShaderMaterial Surface(string effect) =>
		new() { Shader = GD.Load<Shader>($"res://shaders/mill_{effect}.gdshader"), RenderPriority = 4 };

	private MultiMeshInstance3D Mist(string name, ShaderMaterial mat, Mesh shape, int count,
		Vector3 origin, Aabb bounds)
	{
		var batch = new MultiMesh
		{
			TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = shape,
			UseCustomData = true, InstanceCount = count, CustomAabb = bounds
		};
		using var random = new RandomNumberGenerator { Seed = 60343 };
		for (int i=0;i<count;i++)
		{
			batch.SetInstanceTransform(i,Transform3D.Identity);
			batch.SetInstanceCustomData(i,new(i/(float)count,random.Randf(),random.Randf(),random.Randf()));
		}
		var drawing = new MultiMeshInstance3D
		{
			Position = origin, Name = name, MaterialOverride = mat, Multimesh = batch,
			CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
		};
		AddChild(drawing);
		return drawing;
	}
}
