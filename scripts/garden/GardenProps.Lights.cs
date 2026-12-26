using Godot;

internal partial class GardenProps
{
	private OmniLight3D[] _lights;
	private MultiMeshInstance3D _glows;
	private float _night;
	private bool Lit => _night>.001f;

	// Use the very same twilight factor for the glass, pools of light and
	// additive haloes. Sorting and uploads are only needed at dusk or when
	// the active camera or the set of lanterns actually changes.
	private void LanternLight(float t)
	{
		float amount=Mathf.SmoothStep(0f,1f,t);
		if (Mathf.IsEqualApprox(_night,amount)) return;
		bool wasLit=Lit;
		_night=amount;
		if (wasLit!=Lit)
		{
			PlaceGlows();
			LightNearest(_eye);
		}
		if (!Lit) return;
		((ShaderMaterial)_glows.MaterialOverride).SetShaderParameter("brightness",amount);
		foreach (var lamp in _lights) lamp.LightEnergy=2.73f*amount;
	}

	private void AddLamp(Transform3D at,GardenPiece piece)
	{
		Vector3 p=piece.Tool switch
		{
			GardenTool.Lantern => new(.23f,1.22f,0),
			GardenTool.Garland => new(0,2.214f,0),
			GardenTool.Windtower => new(0,.962f,.934f),
			GardenTool.Pier => new(-.826f,.763f,3.273f),
			GardenTool.Skiff => new(-.826f,.763f,3.546f),
			GardenTool.Boathouse => new(.824f,1.552f,3.667f),
			GardenTool.Beacon => new(0,3.59f,2.794f),
			GardenTool.Greenhouse => new(0,1.076f,.928f),
			GardenTool.Pavilion => new(0,1.791f,0),
			GardenTool.Cottage => new(.345f,1.24f,.958f),
			_ => new(0,.691f,0)
		};
		_lanterns.Add(at*p);
		if (piece.Glows) _halos.Add(at*p);
	}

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
		_glows.Visible = Lit && _halos.Count>0;
		if (!_glows.Visible) return;
		var mesh = _glows.Multimesh;
		for (int i=0;i<_halos.Count;i++)
			mesh.SetInstanceTransform(i,new(Basis.Identity,_halos[i]));
		mesh.VisibleInstanceCount = _halos.Count;
	}

	private void LightNearest(Vector3 eye)
	{
		if (Lit && _lanterns.Count>_lights.Length)
			_lanterns.Sort((a,b) => eye.DistanceSquaredTo(a).CompareTo(eye.DistanceSquaredTo(b)));
		for (int i=0;i<_lights.Length;i++)
		{
			var lamp = _lights[i];
			lamp.Visible = Lit && i<_lanterns.Count;
			if (lamp.Visible) lamp.Position = _lanterns[i];
		}
	}
}
