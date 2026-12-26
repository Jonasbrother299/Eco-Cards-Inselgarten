using Godot;

internal partial class GardenProps
{
	private OmniLight3D[] _lights;
	private GardenLights _pools;
	private MultiMeshInstance3D _glows;
	private float _night;
	private float _river;
	private bool _moved;
	private bool Lit => _night>.001f;

	// Use the very same twilight factor for the glass, pools of light and
	// additive haloes. Selection and uploads are needed at dusk or when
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
		for (int i=0;i<_pools.Count;i++) _lights[i].LightEnergy=2.73f*amount*_pools[i].Amount;
	}

	// Only lamps over the river get a virtual twin. Its position below
	// the water is independent of the camera. The two quads share the
	// existing halo draw call and the shader projects it at draw time.
	private void Halo(Vector3 position,bool river)
	{
		_halos.Add(position);
		if (river) _halos.Add(position with { Y=2*_river-position.Y });
	}

	private void AddLamp(Transform3D at,GardenPiece piece,HexCoord field)
	{
		if (piece.Drawbridge)
		{
			var span=GardenSpan.At(field);
			for (int direction=-1;direction<=1;direction+=2)
			{
				Vector3 lamp=at*span.Lamp(direction);
				_lanterns.Add(lamp);
				Halo(lamp,true);
			}
			return;
		}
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
			GardenTool.Arcade => new(0,1.98f,0),
			GardenTool.Townhouse => new(.371f,1.162f,.984f),
			GardenTool.Bakery => new(.398f,.927f,.979f),
			GardenTool.Cafe => new(0,1.409f,.924f),
			GardenTool.Florist => new(0,1.128f,.927f),
			GardenTool.Clocktower => new(0,1.397f,1.031f),
			GardenTool.Cottage => new(.345f,1.24f,.958f),
			_ => new(0,.691f,0)
		};
		_lanterns.Add(at*p);
		if (piece.Glows) Halo(at*p,piece.Quay);
	}

	private void BuildLights(GraphicsDetail detail)
	{
		// All lanterns have an emissive glass body and a small corona.
		// Only the nearest lanterns cast light. Even at sixty lamps the
		// number of lights passed to the renderer is bounded.
		_lights = new OmniLight3D[detail==GraphicsDetail.Economy ? 2 : 5];
		_pools=new(_lights.Length);
		for (int i=0;i<_lights.Length;i++)
		{
			_lights[i] = new OmniLight3D
			{
				Visible = false, LightColor = new("ffad4c"), OmniRange = 3.42f, LightEnergy = 2.73f,
				OmniAttenuation = 1.27f, ShadowEnabled = false, LightSpecular = .45f
			};
			AddChild(_lights[i]);
		}
		var water=_board.GetNodeOrNull<Node3D>("../StylizedWater");
		float level=water?.GlobalPosition.Y??-.048f;
		_river=level-GlobalPosition.Y;
		var light=new ShaderMaterial { Shader=GD.Load<Shader>("res://shaders/lantern_halo.gdshader"), RenderPriority=3 };
		light.SetShaderParameter("river",level);
		_glows = new MultiMeshInstance3D
		{
			Name = "Lampenschein",
			CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
			MaterialOverride = light, ExtraCullMargin=6.9f,
			Multimesh = new MultiMesh
			{
				TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
				Mesh = new QuadMesh { Size = new(1.68f,1.68f) },
				// One per bed plus three extra for each potential drawbridge.
				InstanceCount = GardenPlan.Fields.Count+3*GardenPlan.Radius*6
			}
		};
		AddChild(_glows);
	}

	private void PlaceGlows()
	{
		_glows.Visible = Lit && _halos.Count>0;
		if (!_glows.Visible || !_moved) return;
		_moved=false;
		var mesh = _glows.Multimesh;
		for (int i=0;i<_halos.Count;i++)
			mesh.SetInstanceTransform(i,new(Basis.Identity,_halos[i]));
		mesh.VisibleInstanceCount = _halos.Count;
	}

	private void LightNearest(Vector3 eye,bool snap=true)
	{
		if (!Lit)
		{
			foreach (var lamp in _lights) lamp.Hide();
			return;
		}
		bool immediate=snap || Still || _lanterns.Count<=_lights.Length;
		_pools.Focus(_lanterns,eye,immediate);
		if (immediate) ProjectLights();
	}

	private void ProjectLights()
	{
		for (int i=0;i<_lights.Length;i++)
		{
			var lamp=_lights[i];
			lamp.Visible=i<_pools.Count;
			if (i>=_pools.Count) continue;
			lamp.Position=_pools[i].At;
			lamp.LightEnergy=2.73f*_night*_pools[i].Amount;
		}
	}
}
