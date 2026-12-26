using Godot;
using System.Collections.Generic;
using static Godot.Mathf;

// All coordinates are relative to the island. Derive camera height and
// collision from the live path instead of trusting a transform from a file.
internal enum GardenOuting { Walk, Boat, Bow, Tower }

internal readonly record struct GardenPass(GardenOuting Mode,HexCoord Berth,float Progress)
{
	internal bool Sailing => Mode is GardenOuting.Boat or GardenOuting.Bow;
	internal bool InRange => Mode is >=GardenOuting.Boat and <=GardenOuting.Tower &&
		Berth.Q is >=-4 and <=4 && Berth.R is >=-4 and <=4 && GardenShore.Free(Berth) &&
		Progress is >=0 and <=1 && (Sailing || Progress==0);

	internal bool Accepts(GardenTool tool) => Mode==GardenOuting.Tower ?
		tool==GardenTool.Beacon : Sailing && tool is GardenTool.Skiff or GardenTool.Boathouse;
}

internal readonly record struct GardenView(Vector2 Ground,float Yaw,float Pitch,float Fov,bool Seated,
	GardenPass Pass=default)
{
	public bool InRange => Ground.IsFinite() && Ground.LengthSquared() <= 24*24 &&
		Yaw is >= -Pi and <= Pi && Pitch is >= -1.23f and <= 1.30f && Fov is >= 34 and <= 86 &&
		(Pass==default || !Seated && Pass.InRange && Ground==Vector2.Zero &&
			(Pass.Mode!=GardenOuting.Boat || Pitch<=-.09f));

	public bool Fits(GardenFootpath walk)
	{
		if (!InRange) return false;
		if (Pass!=default) return walk.Wharf(Pass.Berth) is { } dock && Pass.Accepts(dock.Tool);
		if (!walk.Safe(Ground)) return false;
		if (!Seated) return true;
		return walk.Bench(Ground) is { } seat &&
			Abs(AngleDifference(Atan2(seat.Forward.X,seat.Forward.Y),Yaw)) <= 2.201f;
	}
}

internal partial class GardenWalk : Camera3D
{
	private GardenFootpath _space;
	private GardenProps _props;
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
	internal bool AtMill => _space.AtMill(_here);
	internal bool CanSit => Seated || _space.Bench(_here).HasValue;
	internal float River => _river;

	internal void Start(GardenFootpath space, WildlifeTrail trail,GardenSound sounds,Vector2? chosen,GardenProps props)
	{
		_space = space;
		_trail = trail;
		_sounds = sounds;
		_props = props;
		Fov = 63f;
		Near = .049f;
		Far = 142f;
		ResetView();
		if (chosen is { } p && _space.Approach(p,out var position))
		{
			_here = position;
			var dock=_space.Dock(p);
			Vector2 view=dock?.Forward ?? p-position;
			_yaw = Atan2(view.X,view.Y);
			_pitch = dock?.Tool==GardenTool.Beacon?.19f:dock.HasValue?-.361f:-.214f;
			_elevation = Floor();
			Pose();
		}
		MakeCurrent();
	}

	internal void ResetView()
	{
		if (Outing) Disembark();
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

	internal GardenView View => new(Outing?Vector2.Zero:_here,Wrap(_yaw,-Pi,Pi),_pitch,Fov,Seated,Pass);

	// A chair stores the walker's previous standing place. Getting up after
	// entering a postcard should return to a legal spot facing the bench.
	internal bool Restore(GardenView view)
	{
		if (!view.Fits(_space)) return false;
		ResetView();
		if (view.Pass!=default)
		{
			if (_space.Wharf(view.Pass.Berth) is not { } dock || !_space.Approach(dock.Center,out var p)) return false;
			_here=p;
			_elevation=Floor();
			_yaw=Atan2(dock.Forward.X,dock.Forward.Y);
			_pitch=view.Pass.Sailing ? -.361f : .19f;
			Embark(view.Pass,dock,true);
		}
		else _here = view.Ground;
		_elevation = Floor();
		if (view.Seated && _space.Bench(_here) is { } seat)
		{
			_seat = seat;
			_sit = 1;
			Vector2 direction = seat.Center-_here;
			_standAngle = Atan2(direction.X,direction.Y);
			_standPitch = -.214f;
		}
		Fov = view.Fov;
		_yaw = view.Yaw;
		_pitch = view.Pitch;
		Pose();
		return true;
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
		return _space.Ground(_here) switch { Footing.Rock=>.172f, Footing.Deck=>.253f, _=>.103f };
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

	// A postcard describes a visitable spot. A half-finished climb or
	// a step between two surfaces is not a reproducible camera position.
	internal void FramePhoto()
	{
		Release();
		if (Pass.Sailing) return;
		if (Outing)
		{
			if (_descending) Disembark();
			else { _climb=1; TowerView(); }
			return;
		}
		_pace=0;
		_blend=1;
		_sit=Seated?1:0;
		_elevation=Floor();
		Pose();
	}

	internal bool Photograph(Key key)
	{
		switch (key)
		{
			case Key.Home when Outing:
				Lens=Pass.Mode switch
				{
					GardenOuting.Boat=>new(.385f,-.41f,55),
					GardenOuting.Bow=>new(0,-.183f,69),
					_=>new(Wrap(GardenShore.Angle(Pass.Berth)+Pi,-Pi,Pi),-.279f,65)
				};
				Pose();
				return true;
			case Key.Home: ResetView(); return true;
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
		_pitch = Clamp(_pitch+pitch,-1.23f,Pass.Mode==GardenOuting.Boat?-.09f:1.30f);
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
		if (Outing) { ProcessOuting(Min((float)delta,.28f)); return; }
		float dt = Min((float)delta,.14f);
		float turn = Axis(Key.Left,Key.Right);
		float pitch = Axis(Key.Up,Key.Down);
		if (turn!=0 || pitch!=0) Aim(turn*1.944f*dt,pitch*1.329f*dt);
		float amount = MoveToward(_sit,Seated ? 1f : 0f,dt*1.89f);
		bool animate = _sit!=amount || _blend<1 || (_seat?.Tool==GardenTool.Swing && !_props.Still);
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
		if (Pass.Sailing) { BoatView(); return; }
		if (Outing) { TowerView(); return; }
		Vector2 position = _here;
		// Blend the eye down and towards the seat. The reverse transition
		// ends at the original, safe standing position.
		float rise=0;
		if (_seat is { } seat)
		{
			float offset=seat.Tool==GardenTool.Parasol ? -.618f : .061f;
			if (seat.Tool==GardenTool.Seabench) rise=.172f;
			if (seat.Tool==GardenTool.Swing)
			{
				// Upright gaze, with the same pivot as the suspended seat.
				float swing=.113f*Sin(_props.Clock*2.53f);
				offset-=1.525f*Sin(swing);
				rise=.013f+1.525f*(1-Cos(swing));
			}
			_benchPoint = seat.Center+seat.Forward*offset;
		}
		float sitting = SmoothStep(0,1,_sit);
		position = position.Lerp(_benchPoint,sitting);
		float height = Lerp(_elevation+1.452f,1.294f+rise,sitting);
		height += (_tilt*_tilt-.5f)*.037f*_pace;
		Position = new(position.X,height,position.Y);
		float u = SmoothStep(0,1,_blend);
		float angle = LerpAngle(_fromAngle,_yaw,u);
		float pitch = Lerp(_fromPitch,_pitch,u);
		Basis = Basis.LookingAt(Look(angle,pitch),Vector3.Up);
		_river = _space.OnDeck(position,out _) ? 1f : SmoothStep(3.55f,9f,position.Length());
	}
}
