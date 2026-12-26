using Godot;
using static Godot.Mathf;

internal partial class GardenWalk
{
	// Key down and key up may arrive within the same rendered frame.
	// Retain the shortest tap for the same time at every refresh rate.
	private const float Tap=.083f;
	private readonly float[] _until=new float[8];
	private int _down,_pulses;
	private static int Slot(Key key) => key switch
	{
		Key.W=>0, Key.A=>1, Key.S=>2, Key.D=>3,
		Key.Up=>4, Key.Left=>5, Key.Down=>6, Key.Right=>7, Key.Shift=>8,
		_=>-1
	};

	internal bool Held(InputEventKey key)
	{
		int i=Slot(key.Keycode);
		if (i<0) return false;
		if (key.Echo) return true;
		int bit=1<<i;
		if (!key.Pressed) _down&=~bit;
		else
		{
			if (i<_until.Length && (_down&bit)==0)
			{
				_until[i]=Tap;
				_pulses|=bit;
			}
			_down|=bit;
		}
		return true;
	}

	private bool Down(Key key) => ((_down|_pulses)&(1<<Slot(key)))!=0;
	private int Axis(Key a,Key b) => (Down(a)?1:0)-(Down(b)?1:0);

	private float Slice(float remaining)
	{
		// Split only at a real change of direction or speed. The rest of
		// the frame still contributes to braking, camera and boat motion.
		float step=remaining;
		for (int i=0;i<_until.Length;i++)
			if (_until[i]>0) step=Min(step,_until[i]);
		return step;
	}

	private void EndSlice(float step)
	{
		for (int i=0;i<_until.Length;i++)
		{
			if (_until[i]<=0) continue;
			_until[i]=Max(0,_until[i]-step);
			if (_until[i]==0) _pulses&=~(1<<i);
		}
	}

	// Integrate acceleration until reaching the desired speed, followed
	// by steady travel. A long frame must not move at top speed throughout.
	private Vector2 Travel(Vector2 target,float seconds)
	{
		const float acceleration=13.8f;
		var old=_speed;
		float ramp=Min(seconds,old.DistanceTo(target)/acceleration);
		_speed=old.MoveToward(target,seconds*acceleration);
		return seconds*_speed+(old-_speed)*(.5f*ramp);
	}

	private GardenFootpath.Fixture? _atBench,_atDock;
	private float _floor;
	private Footing _surface;

	// The walk has an immutable plan. Looking around, riding the swing and
	// waiting for a sunset do not require new collision or seating queries.
	private void Stand(Vector2 here)
	{
		_here=here;
		_atDock=_space.Dock(here);
		_atBench=_space.Bench(here);
		AtMill=_space.AtMill(here);
		_surface=_space.Ground(here,_atDock.HasValue);
		if (_space.OnDeck(here,out float z))
		{
			float y=_trail.Frame.Position.Y+_trail.Floor(z);
			_floor=Lerp(y,.103f,SmoothStep(_trail.Span,_trail.Span+.48f,z));
		}
		else if (_atDock is { Crossing:>0 } span)
			_floor=.146f+GardenSpan.Deck((here-span.Center).Dot(span.Forward));
		else _floor=_surface switch { Footing.Rock=>.172f, Footing.Deck=>.253f, _=>.103f };
	}

	private const float ZoomSeconds=.159f;
	private float _zoomFrom,_zoomTo,_zoomLeft;

	private void Wheel(float amount)
	{
		_zoomFrom=Fov;
		_zoomTo=Clamp((_zoomLeft>0?_zoomTo:Fov)+amount,34,86);
		_zoomLeft=ZoomSeconds;
		if (_props.Still) Zoom(ZoomSeconds);
	}

	private void Zoom(float seconds)
	{
		if (_zoomLeft<=0) return;
		_zoomLeft=_props.Still?0:Max(0,_zoomLeft-seconds);
		float u=_zoomLeft/ZoomSeconds;
		Fov=Lerp(_zoomTo,_zoomFrom,u*u);
	}

	internal void Release()
	{
		_down=_pulses=0;
		System.Array.Clear(_until);
		_drag=false;
		_speed=Vector2.Zero;
		Zoom(ZoomSeconds);
	}
}
