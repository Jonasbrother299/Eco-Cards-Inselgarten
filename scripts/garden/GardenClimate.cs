using Godot;
using static Godot.Mathf;

// Only the garden uses this atmosphere. The challenge weather, day counter
// and actual water supply stay independent of these photographic choices.
internal sealed class GardenClimate
{
	private readonly DroughtWorldEffect _world;
	private readonly Environment _sky;
	private readonly BoardManager _board;
	private readonly GardenProps _props;
	private readonly GardenSound _sounds;
	private readonly WildlifeTrail _trail;
	private readonly WaterMill _mill;
	private readonly Color _baseColour;
	private readonly float _density, _skyAmount, _energy;
	private readonly bool _hasFog;
	private ShaderMaterial _shower;
	private MultiMeshInstance3D _rain;
	private DroughtWorldEffect.TwilightView _evening;
	private Vector4 _blend;
	private Tween _change;

	internal GardenClimate(BoardManager board,DroughtWorldEffect world,GardenSound sounds,
		GardenProps props,WildlifeTrail trail,WaterMill mill)
	{
		_world=world;
		_board=board;
		_sounds=sounds;
		_props=props;
		_trail=trail;
		_mill=mill;
		_sky=world.Environment;
		_baseColour=_sky.FogLightColor;
		_density=_sky.FogDensity;
		_skyAmount=_sky.FogSkyAffect;
		_energy=_sky.FogLightEnergy;
		_hasFog=_sky.FogEnabled;
	}

	internal void Set(GardenPlan before,GardenPlan plan,bool instant)
	{
		bool season=before?.Season!=plan.Season;
		if (!season && before?.Evening==plan.Evening && before?.Weather==plan.Weather) return;
		if (season)
		{
			_evening?.Apply(0);
			_world.PreviewSeason(plan.Season,!instant);
			_mill?.ShowSeason(plan.Season);
			_evening=_world.PreviewTwilight();
		}
		bool shower=plan.Weather==GardenWeather.Shower;
		if (shower && _rain==null) PrepareShower();
		var target=new Vector4(plan.Evening?1:0,shower?1:0,plan.Weather==GardenWeather.Mist?1:0,
			plan.Season==Season.Winter?1:0);
		_change?.Kill();
		if (instant || target==_blend)
		{
			SetSky(target);
			return;
		}
		Vector4 from=_blend;
		_change=_world.CreateTween().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
		_change.TweenMethod(Callable.From<float>(u=>SetSky(from.Lerp(target,u))),0f,1f,.946);
	}

	internal void Sample(GardenYear date)
	{
		if (_change!=null)
		{
			_change.Kill();
			_change=null;
		}
		if (date.Sky.Y>0 && _rain==null) PrepareShower();
		_world.FilmSeason(date.Leaves);
		if (_blend.W!=date.Sky.W) _mill?.Frost(date.Sky.W);
		SetSky(date.Sky,date.Azimuth);
	}

	private void SetSky(Vector4 state,float? azimuth=null)
	{
		_blend=state;
		float night=state.X, rain=state.Y, mist=state.Z, snow=state.W;
		float cloud=rain+mist;
		_evening?.Weather(night,rain,mist,azimuth);
		_mill?.Evening(night);
		_trail.Twilight(night);
		_props.Sky(night,rain);
		_sky.FogEnabled=_hasFog || cloud>.001f;
		_sky.FogDensity=_density+mist*.0063f+rain*.0041f;
		var haze=new Color("7ea9ac").Lerp(new("344b6a"),night);
		_sky.FogLightColor=_baseColour.Lerp(haze,mist+rain*.579f);
		_sky.FogLightEnergy=Lerp(_energy,.715f,mist);
		_world.GardenWaterLook(rain*(1-snow),mist,haze);
		_sky.FogSkyAffect=Lerp(_skyAmount,.662f,cloud);
		if (_rain!=null)
		{
			_rain.Visible=rain>.003f;
			_shower.SetShaderParameter("density",rain);
			_shower.SetShaderParameter("night",night);
			_shower.SetShaderParameter("snow",snow);
			_sounds.Shower(rain*(1-snow));
		}
	}

	private void PrepareShower()
	{
		int count=_board.Detail switch
		{
			GraphicsDetail.Economy=>648, GraphicsDetail.Full=>2436, _=>1472
		};
		_shower=new ShaderMaterial { Shader=GD.Load<Shader>("res://shaders/drizzle.gdshader") };
		var drops=new MultiMesh
		{
			TransformFormat=MultiMesh.TransformFormatEnum.Transform3D, Mesh=new QuadMesh(),
			UseCustomData=true, InstanceCount=count, VisibleInstanceCount=count,
			CustomAabb=new(new(-24,-.5f,-24),new(48,13,48))
		};
		// Stratify over the camera's entire walking region. Motion, falling
		// direction and the splash at the end of each cycle all stay on GPU.
		using var rng=new RandomNumberGenerator { Seed=71193 };
		for (int i=0;i<count;i++)
		{
			var p=new Vector3(rng.RandfRange(-18,18),0,rng.RandfRange(-18,18));
			drops.SetInstanceTransform(i,new(Basis.Identity,p));
			drops.SetInstanceCustomData(i,new(rng.Randf(),rng.Randf(),rng.Randf(),rng.Randf()));
		}
		_rain=new MultiMeshInstance3D
		{
			Name="Niederschlag", Multimesh=drops, MaterialOverride=_shower, Visible=false,
			CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
		};
		_board.AddChild(_rain);
	}
}
