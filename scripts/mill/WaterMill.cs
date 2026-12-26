using Godot;
using static Godot.Mathf;

internal partial class WaterMill : Node3D
{
	public static readonly Vector3 Hub = new(2.943f,1.159f,2.793f);
	internal static string MeshPath(bool wheel,bool far) =>
		$"res://assets/mill/{(wheel ? "Wasserrad" : "Fachwerk")}{(far ? "-Insel" : "")}.res";

	private MeshInstance3D _house, _wheel;
	private ShaderMaterial _paint, _timber;
	private float _speed, _target;
	private bool _close;
	private readonly ArrayMesh[] _meshes = new ArrayMesh[4];

	public void Build(WildlifeTrail trail)
	{
		Name = "Wassermühle";
		Position = new(0,trail.Waterline,-trail.Span-.88f);
		trail.Frame.AddChild(this);
		_paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/mill.gdshader") };
		_paint.SetShaderParameter("brush",GD.Load<Texture2D>("res://shaders/leaves/windnoise.tres"));
		_timber = (ShaderMaterial)_paint.Duplicate();
		_timber.SetShaderParameter("paddles",true);
		_house = new MeshInstance3D { Name = "Fachwerk", MaterialOverride = _paint };
		_wheel = new MeshInstance3D { Name = "Wasserrad", MaterialOverride = _timber, Position = Hub };
		AddChild(_house);
		AddChild(_wheel);
		Turbulence();
		Riverbank();
		Detail(false);
	}

	public void Detail(bool close)
	{
		if (_house.Mesh != null && close == _close) return;
		_close = close;
		if (!close) _scoop?.Stop();
		_grove.Visible = close;
		UpdateFlow();
		int i = close ? 0 : 2;
		_house.Mesh = _meshes[i] ??= GD.Load<ArrayMesh>(MeshPath(false,!close));
		_wheel.Mesh = _meshes[i+1] ??= GD.Load<ArrayMesh>(MeshPath(true,!close));
		_paint.SetShaderParameter("distant",!close);
		_timber.SetShaderParameter("distant",!close);
	}

	public void SetYear(MillYear year)
	{
		DisplaySeals(year);
		if (!_close) ShowSeason(year.Current);
		_paint.SetShaderParameter("warmth",Clamp(.18f+.82f*year.Score.Power/year.Target,0f,1f));
		Drive(year.Gate);
	}

	internal void GardenWheel(bool moving)
	{
		_paint.SetShaderParameter("warmth",.78f);
		Drive(moving ? Sluice.Mill : Sluice.Store);
	}

	private void Drive(Sluice gate)
	{
		_target = gate switch { Sluice.Mill => .94f, Sluice.Irrigate => .39f, _ => 0 };
		SetProcess(!IsZeroApprox(_target) || !IsZeroApprox(_speed));
	}

	internal void ShowSeason(Season season) => Frost(season==Season.Winter?1f:0f);

	internal void Frost(float amount) => _smoke.SetShaderParameter("cold",amount);

	private OmniLight3D _lamp;
	public void Evening(float amount)
	{
		if (_lamp == null)
		{
			_lamp = new OmniLight3D
			{
				Name = "Ofenschein", Position = new(-.46f,1.842f,1.576f),
				LightColor = new("ffb454"), OmniRange = 4.141f, OmniAttenuation = 1.03f
			};
			AddChild(_lamp);
		}
		_lamp.LightEnergy = amount*1.41f;
		_lamp.Visible = amount>0;
	}

	private void UpdateFlow()
	{
		float strength = Clamp(_speed/.94f,0f,1f);
		_spray.SetShaderParameter("flow",strength);
		_foam.SetShaderParameter("flow",strength);
		_drops.Visible = strength > .045f && _close;
	}

	public override void _Process(double delta)
	{
		float dt = Min((float)delta,.15f);
		if (_speed != _target)
		{
			_speed = MoveToward(_speed,_target,dt*(_target > _speed ? .86f : .45f));
			UpdateFlow();
		}
		float angle = _wheel.Rotation.Z;
		float next = angle+_speed*dt;
		if (_close) Dip(angle,next);
		_wheel.Rotation = new(0,0,Wrap(next,0f,Tau));
		if (IsZeroApprox(_speed) && _target == 0) SetProcess(false);
	}
}
