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
		private readonly float _sky;
		private readonly ProcessModeEnum _swarmMode;

		public TwilightView(DroughtWorldEffect world)
		{
			_world = world;
			_ambient = world.Environment.AmbientLightColor;
			_energy = world.Environment.AmbientLightEnergy;
			_sun = world._directionalLight.LightColor;
			_sunEnergy = world._directionalLight.LightEnergy;
			_sky = world._skyNightAmount;
			_swarmMode = world._nightFireflies?.ProcessMode ?? ProcessModeEnum.Inherit;
		}

		public void Frame(float radius) => _world._nightFireflies?.FrameSubject(radius);

		public void Apply(float t) => Weather(t,0,0);

		internal void Weather(float t,float shower,float mist)
		{
			_world.Environment.AmbientLightColor = _ambient.Lerp(new("7799dc"),t)
				.Lerp(new Color("91b5cf").Lerp(new("698cc1"),t),shower*.47f+mist*.229f);
			_world.Environment.AmbientLightEnergy = Mathf.Lerp(_energy,.64f,t)*(1+mist*.09f);
			_world._directionalLight.LightColor = _sun.Lerp(new("879ede"),t).Lerp(new Color("d4edff").Lerp(new("6f95bf"),t),shower*.65f);
			_world._directionalLight.LightEnergy = Mathf.Lerp(_sunEnergy,.92f,t)*(1-.421f*shower-.217f*mist);
			if (_world._nightFireflies != null)
				_world._nightFireflies.ProcessMode = t>0 ? ProcessModeEnum.Always : _swarmMode;
			_world.SetSkyNightAmount(Mathf.Lerp(_sky,.987f,t));
		}
	}

	internal TwilightView PreviewTwilight() =>
		_directionalLight == null || Environment == null ? null : new(this);
}
