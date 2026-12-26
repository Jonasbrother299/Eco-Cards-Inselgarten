using Godot;

public partial class DroughtWorldEffect
{
	// Capture the weather as it actually looks when entering the portrait.
	// Previewing twilight does not advance the day or resolve any weather.
	internal sealed class TwilightView
	{
		private readonly DroughtWorldEffect _world;
		private readonly Color _ambient;
		private readonly Color _sun;
		private readonly float _energy;
		private readonly float _sunEnergy;
		private readonly Basis _sunPose;
		private bool _turned;
		private readonly float _sky;
		private readonly ProcessModeEnum _swarmMode;

		public TwilightView(DroughtWorldEffect world)
		{
			_world = world;
			_ambient = world.Environment.AmbientLightColor;
			_energy = world.Environment.AmbientLightEnergy;
			_sun = world._directionalLight.LightColor;
			_sunPose=world._directionalLight.Basis;
			_sunEnergy = world._directionalLight.LightEnergy;
			_sky = world._skyNightAmount;
			_swarmMode = world._nightFireflies?.ProcessMode ?? ProcessModeEnum.Inherit;
		}

		public void Frame(float radius) => _world._nightFireflies?.FrameSubject(radius);

		public void Apply(float t) => Weather(t,0,0);

		internal void Weather(float t,float shower,float mist,float? azimuth=null)
		{
			var ambient=_ambient;
			var light=_sun;
			if (azimuth is float angle)
			{
				_turned=true;
				_world._directionalLight.Basis=new Basis(Vector3.Up,angle)*_sunPose;
				// Retain the autumn water and winter palette at twilight.
				float golden=Mathf.Sin(t*Mathf.Pi);
				ambient=_world._baseAmbientColor.Lerp(new("ffccad"),golden*.21f);
				light=_world._baseLightColor.Lerp(new("ff9952"),golden*.685f);
			}
			else if (_turned)
			{
				_world._directionalLight.Basis=_sunPose;
				_turned=false;
			}
			_world.Environment.AmbientLightColor = ambient.Lerp(new("7799dc"),t)
				.Lerp(new Color("91b5cf").Lerp(new("698cc1"),t),shower*.47f+mist*.229f);
			_world.Environment.AmbientLightEnergy = Mathf.Lerp(_energy,.64f,t)*(1+mist*.09f);
			_world._directionalLight.LightColor = light.Lerp(new("879ede"),t).Lerp(new Color("d4edff").Lerp(new("6f95bf"),t),shower*.65f);
			_world._directionalLight.LightEnergy = Mathf.Lerp(_sunEnergy,.92f,t)*(1-.421f*shower-.217f*mist);
			if (_world._nightFireflies is { ProcessMode:not ProcessModeEnum.Disabled } fireflies)
				fireflies.ProcessMode=t>0 ? ProcessModeEnum.Always :
					_swarmMode==ProcessModeEnum.Disabled ? ProcessModeEnum.Inherit : _swarmMode;
			_world.SetSkyNightAmount(Mathf.Lerp(_sky,.987f,t));
		}
	}

	internal TwilightView PreviewTwilight() =>
		_directionalLight == null || Environment == null ? null : new(this);
}
