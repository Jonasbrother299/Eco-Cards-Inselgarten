using Godot;
using System.Collections.Generic;
using static Godot.Mathf;

internal partial class GardenWalk : Camera3D
{
	private GardenFootpath _space;
	private WildlifeTrail _trail;
	private GardenSound _sounds;
	private Vector2 _here;
	private float _yaw, _pitch, _travel, _pace, _tilt, _elevation, _river;
	private bool _drag;
	private readonly HashSet<Key> _keys = new();
	private GardenFootpath.Fixture? _seat;
	private float _sit, _standAngle, _standPitch, _fromAngle, _fromPitch, _blend;
	private Vector2 _benchPoint;
	private Vector2 _speed;
	internal bool Seated => _seat.HasValue;
	internal bool CanSit => Seated || _space.Bench(_here).HasValue;
	internal float River => _river;

	internal void Start(GardenFootpath space, WildlifeTrail trail,GardenSound sounds,Vector2? chosen)
	{
		_space = space;
		_trail = trail;
		_sounds = sounds;
		Fov = 63f;
		Near = .049f;
		Far = 142f;
		ResetView();
		if (chosen is { } p)
		{
			// Start close enough to appreciate the chosen object, leaving
			// room for its fabric, branches or roof in front of the lens.
			var bench = _space.Bench(p);
			bool atBench = bench is { } seat && seat.Center.DistanceSquaredTo(p)<.01f;
			for (int j=0;j<12;j++)
			{
				var approach = atBench ? bench.Value.Forward : Vector2.Down;
				Vector2 v = approach.Rotated(Pi/6*(j%2==0?1:-1)*((j+1)/2));
				Vector2 position = p+v*(atBench ? 1.777f : 2.519f);
				if (!_space.Safe(position)) continue;
				_here = position;
				_yaw = Atan2(-v.X,-v.Y);
				_pitch = -.214f;
				break;
			}
			_elevation = Floor();
			Pose();
		}
		MakeCurrent();
	}

	internal void ResetView()
	{
		Release();
		_blend=1;
		Fov = 63f;
		_here = _space.Start;
		_yaw = Atan2(_space.Forward.X,_space.Forward.Y);
		_pitch = -.112f;
		_seat = null;
		_sit = _travel = _pace = _tilt = 0;
		_elevation = Floor();
		Pose();
	}

	internal void Release()
	{
		_keys.Clear();
		_drag = false;
		_speed = Vector2.Zero;
	}

	private float Floor()
	{
		if (_space.OnDeck(_here,out float z))
		{
			float y = _trail.Frame.Position.Y + _trail.Floor(z);
			return Lerp(y,.103f,SmoothStep(_trail.Span,_trail.Span+.48f,z));
		}
		return _space.Ground(_here)==Footing.Rock ? .172f : .103f;
	}

	internal void Sit()
	{
		if (!CanSit || _blend<1) return;
		_fromAngle = _yaw;
		_fromPitch = _pitch;
		_blend = 0;
		if (Seated)
		{
			_seat = null;
			_yaw = _standAngle;
			_pitch = _standPitch;
		}
		else if (_space.Bench(_here) is { } seat)
		{
			_seat = seat;
			_standAngle = _yaw;
			_standPitch = _pitch;
			_yaw = Atan2(seat.Forward.X,seat.Forward.Y);
			_pitch = -.036f;
		}
		Release();
	}

	internal bool Held(InputEventKey key)
	{
		if (key.Keycode is not (Key.W or Key.A or Key.S or Key.D or Key.Right or Key.Left or Key.Up or
			Key.Down or Key.Shift)) return false;
		if (key.Pressed) _keys.Add(key.Keycode);
		else _keys.Remove(key.Keycode);
		return true;
	}

	internal void Mouse(InputEvent e)
	{
		if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left or MouseButton.Right } mouse)
		{
			_drag = mouse.Pressed && GetViewport().GuiGetHoveredControl()==null;
		}
		else if (e is InputEventMouseMotion motion && _drag)
			Aim(-motion.Relative.X*.004f,-motion.Relative.Y*.004f);
		else if (e is InputEventMouseButton { Pressed:true } wheel)
		{
			if (wheel.ButtonIndex==MouseButton.WheelUp) Fov=Max(34,Fov-4);
			if (wheel.ButtonIndex==MouseButton.WheelDown) Fov=Min(86,Fov+4);
		}
	}

	internal bool Photograph(Key key)
	{
		switch (key)
		{
			case Key.Home: Fov = 63; ResetView(); return true;
			case Key.Left: Aim(.075f,0); break;
			case Key.Right: Aim(-.075f,0); break;
			case Key.Up: Aim(0,.062f); break;
			case Key.Down: Aim(0,-.062f); break;
			default: return false;
		}
		return true;
	}

	private void Aim(float yaw,float pitch)
	{
		_yaw = Wrap(_yaw+yaw,-Pi,Pi);
		_pitch = Clamp(_pitch+pitch,-1.23f,1.30f);
		if (_seat is { } seat)
		{
			float start = Atan2(seat.Forward.X,seat.Forward.Y);
			_yaw = start+Clamp(AngleDifference(start,_yaw),-2.20f,2.20f);
		}
		Pose();
	}

	private int Axis(Key a,Key b) => (_keys.Contains(a)?1:0)-(_keys.Contains(b)?1:0);

	public override void _Process(double delta)
	{
		if (_space==null) return;
		float dt = Min((float)delta,.14f);
		float turn = Axis(Key.Left,Key.Right);
		float pitch = Axis(Key.Up,Key.Down);
		if (turn!=0 || pitch!=0) Aim(turn*1.944f*dt,pitch*1.329f*dt);
		float amount = MoveToward(_sit,Seated ? 1f : 0f,dt*1.89f);
		bool animate = _sit!=amount || _blend<1;
		_blend = MoveToward(_blend,1f,dt*1.89f);
		_sit = amount;
		Vector2 input = _sit>0 ? Vector2.Zero : new(Axis(Key.D,Key.A),Axis(Key.W,Key.S));
		Vector2 forward = new(Sin(_yaw),Cos(_yaw));
		Vector2 target = (forward*input.Y+new Vector2(-forward.Y,forward.X)*input.X).Normalized() *
			(_keys.Contains(Key.Shift)?4.2f:2.302f);
		_speed = _speed.MoveToward(target,dt*13.8f);
		if (!animate && _speed==Vector2.Zero && _pace<=0 && IsEqualApprox(_elevation,Floor())) return;
		Vector2 next = _space.Move(_here,_speed*dt);
		float d = next.DistanceTo(_here);
		float previous = _travel;
		_travel+=d;
		_here = next;
		_pace = MoveToward(_pace, d>dt*.29f ? 1f : 0f,dt*6.7f);
		_tilt = Sin(_travel*Pi/.87f);
		if (FloorToInt(previous/.87f)!=FloorToInt(_travel/.87f)) _sounds.Step(_space.Ground(_here));
		_elevation = MoveToward(_elevation,Floor(),dt*1.4f);
		Pose();
	}

	private void Pose()
	{
		Vector2 position = _here;
		// Blend the eye down and towards the seat. The reverse transition
		// ends at the original, safe standing position.
		if (_seat is { } seat) _benchPoint = seat.Center+seat.Forward*.061f;
		float sitting = SmoothStep(0,1,_sit);
		position = position.Lerp(_benchPoint,sitting);
		float height = Lerp(_elevation+1.452f,1.294f,sitting);
		height += (_tilt*_tilt-.5f)*.037f*_pace;
		Position = new(position.X,height,position.Y);
		float u = SmoothStep(0,1,_blend);
		float angle = LerpAngle(_fromAngle,_yaw,u);
		float pitch = Lerp(_fromPitch,_pitch,u);
		Vector3 look = new(Sin(angle)*Cos(pitch),Sin(pitch),Cos(angle)*Cos(pitch));
		Basis = Basis.LookingAt(look,Vector3.Up);
		_river = _space.OnDeck(position,out _) ? 1f : SmoothStep(3.55f,9f,position.Length());
	}
}
