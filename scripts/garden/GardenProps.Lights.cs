using Godot;

internal partial class GardenProps
{
	private OmniLight3D[] _lights;
	private MultiMeshInstance3D _glows;

	private void BuildLights(GraphicsDetail detail)
	{
		// All lanterns have an emissive glass body and a small corona.
		// Only the nearest lanterns cast light. Even at sixty lamps the
		// number of lights passed to the renderer is bounded.
		_lights = new OmniLight3D[detail==GraphicsDetail.Economy ? 2 : 5];
		for (int i=0;i<_lights.Length;i++)
		{
			_lights[i] = new OmniLight3D
			{
				Visible = false, LightColor = new("ffad4c"), OmniRange = 3.42f, LightEnergy = 2.73f,
				OmniAttenuation = 1.27f, ShadowEnabled = false, LightSpecular = .45f
			};
			AddChild(_lights[i]);
		}
		_glows = new MultiMeshInstance3D
		{
			Name = "Lampenschein",
			CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
			MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/lantern_halo.gdshader") },
			Multimesh = new MultiMesh
			{
				TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
				Mesh = new QuadMesh { Size = new(1.68f,1.68f) }, InstanceCount = GardenPlan.Fields.Count
			}
		};
		AddChild(_glows);
	}

	private void PlaceGlows()
	{
		_glows.Visible = _evening && _lanterns.Count>0;
		if (!_glows.Visible) return;
		var mesh = _glows.Multimesh;
		for (int i=0;i<_lanterns.Count;i++)
			mesh.SetInstanceTransform(i,new(Basis.Identity,_lanterns[i]));
		mesh.VisibleInstanceCount = _lanterns.Count;
	}

	private void LightNearest(Vector3 eye)
	{
		if (_evening && _lanterns.Count>_lights.Length)
			_lanterns.Sort((a,b) => eye.DistanceSquaredTo(a).CompareTo(eye.DistanceSquaredTo(b)));
		for (int i=0;i<_lights.Length;i++)
		{
			var lamp = _lights[i];
			lamp.Visible = _evening && i<_lanterns.Count;
			if (lamp.Visible) lamp.Position = _lanterns[i];
		}
	}
}
