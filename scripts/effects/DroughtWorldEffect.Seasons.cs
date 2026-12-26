using Godot;

public partial class DroughtWorldEffect
{
	private static readonly StringName MillSeason = "mill_season";
	private Season? _season;
	private Tween _changeSeason;
	private MultiMeshInstance3D _drift;
	private Decal _snow;
	private Vector4 _blend;

	private bool ChangeSeason(MillYear year) => year != null && SetSeason(year.Current);

	// Reading the calendar never touches the day, plant ages, gate or score.
	internal void BeginGarden(Season season)
	{
		EnterChapter(Chapter.Mill,true);
		PreviewSeason(season);
		(_drift.MaterialOverride as ShaderMaterial)?.SetShaderParameter("garden",true);
	}

	internal void GardenWaterLook(float rain,float mist,Color haze) =>
		_stylizedWater?.GardenWeather(rain,mist,haze);

	internal void PreviewSeason(Season season,bool smooth=false)
	{
		if (SetSeason(season,smooth))
			ApplyLook(WorldLook.Normal, immediate: true);
	}

	private bool SetSeason(Season season,bool smooth=false)
	{
		if (_season==season && !_filming) return false;
		_filming=false;
		if (_drift == null) PrepareDrift();
		bool first = !_season.HasValue;
		_season = season;
		SetDaylight(Colours[(int)season]);

		// Blend the whole stand, including new plants, with one shader global.
		// Skipping the night should also skip the colour transition.
		_changeSeason?.Kill();
		Vector4 target = new();
		target[(int)season] = 1;
		if (first || (!_isDayNightCycleActive && !smooth)) BlendSeason(target);
		else
		{
			Vector4 old = _blend;
			_changeSeason = CreateTween().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
			_changeSeason.TweenMethod(Callable.From<float>(t => BlendSeason(old.Lerp(target,t))),0f,1f,smooth?.946:1.58);
		}
		if (_stylizedWater != null) SetSkyNightAmount(_skyNightAmount);
		return true;
	}

	private readonly record struct Daylight(Color Ambient,Color Sun,Color River,Color Foam);
	private static readonly Daylight[] Colours={
		new(new("bdeade"),new("fff1d2"),new("268d8d"),new("79dbc3")),
		new(new("aaddfd"),new("ffe5a7"),new("116c87"),new("64d3e2")),
		new(new("d9cac4"),new("ffcb92"),new("226273"),new("75bbbc")),
		new(new("b6d2fb"),new("dcefff"),new("407eac"),new("b4eaf9"))
	};

	private void SetDaylight(Daylight day)
	{
		_baseAmbientColor=day.Ambient;
		_baseLightColor=day.Sun;
		if (_stylizedWater==null) return;
		_stylizedWater.SurfaceColor=day.River;
		_stylizedWater.LineColor=day.Foam;
	}

	// The playhead owns the blend while filming. Do not start a tween
	// at a month boundary or change the campaign's season or calendar.
	private bool _filming;
	internal void FilmSeason(Vector4 mix)
	{
		if (!_filming)
		{
			_changeSeason?.Kill();
			_changeSeason=null;
			_filming=true;
		}
		else if (_blend==mix) return;
		Color ambient=default, sun=default, river=default, foam=default;
		for (int i=0;i<4;i++)
		{
			if (mix[i]==0) continue;
			var day=Colours[i];
			ambient+=day.Ambient*mix[i];
			sun+=day.Sun*mix[i];
			river+=day.River*mix[i];
			foam+=day.Foam*mix[i];
		}
		SetDaylight(new(ambient,sun,river,foam));
		BlendSeason(mix);
	}

	private void FinishSeason()
	{
		if (_changeSeason?.IsRunning() != true || !_season.HasValue) return;
		_changeSeason.Kill();
		Vector4 finished = new();
		finished[(int)_season.Value] = 1;
		BlendSeason(finished);
	}

	private void BlendSeason(Vector4 season)
	{
		_blend = season;
		RenderingServer.GlobalShaderParameterSet(MillSeason,season);
		_snow.Visible = season.W > .01f;
		_snow.Modulate = new Color(.61f,.731f,.816f,season.W*.88f);
		float density = season.Dot(new(.49f,.31f,.55f,1));
		int amount = _drift.Multimesh.InstanceCount;
		_drift.Multimesh.VisibleInstanceCount = Mathf.Clamp(Mathf.RoundToInt(amount*density),0,amount);
	}

	private void PrepareDrift()
	{
		int count = (_boardManager?.Detail ?? GraphicsDetail.Balanced) switch
		{
			GraphicsDetail.Economy => 285,
			GraphicsDetail.Full => 957,
			_ => 644
		};
		var batch = new MultiMesh
		{
			TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
			Mesh = new QuadMesh(), UseCustomData = true, InstanceCount = count,
			CustomAabb = new(new(-31,-1,-31),new(62,12,62))
		};
		using var rng = new RandomNumberGenerator { Seed = 77152 };
		for (int i=0;i<count;i++)
		{
			var position = new Vector3(rng.RandfRange(-24,24),0,rng.RandfRange(-24,24));
			batch.SetInstanceTransform(i,new(Basis.Identity,position));
			batch.SetInstanceCustomData(i,new(rng.Randf(),rng.Randf(),rng.Randf(),rng.Randf()));
		}
		_drift = new MultiMeshInstance3D
		{
			Name = "Jahreswind", Multimesh = batch,
			CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
			MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/season_drift.gdshader") }
		};
		_boardManager.AddChild(_drift);

		// A shallow projection changes the exposed earth, not the playable
		// hexes or their collision. Grass has its own wind- and shade-aware snow.
		_snow = new Decal
		{
			Name = "Raureif", Position = new(0,.073f,0), Size = new(57,.624f,57),
			CullMask = HexTile.GroundLayer, AlbedoMix = 1f, NormalFade = .57f, UpperFade = 1.49f, LowerFade = .331f,
			TextureAlbedo = new GradientTexture2D
			{
				Width = 8, Height = 8, Gradient = new Gradient { Colors = new[] { Colors.White, Colors.White } }
			}
		};
		_boardManager.AddChild(_snow);
	}

	private void LeaveYear()
	{
		if (!_season.HasValue) return;
		_changeSeason?.Kill();
		RenderingServer.GlobalShaderParameterSet(MillSeason,Vector4.Zero);
		_season = null;
	}
}
