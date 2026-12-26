using Godot;
using static Godot.Mathf;

// A reversible journey in the board's XZ plane. Clear the boathouse
// stern first, then turn into the wide channel. Pick the long arc away
// from the bridge and leave a turning basin by the watermill.
internal sealed class GardenVoyage
{
	internal const float Offset=.368f;
	internal const float Radius=14.038f;
	private const float Turn=2.14f, Around=3.23f;
	private readonly Vector2 _start,_outside;
	private readonly float _azimuth,_first,_sign,_arc,_cast,_glide;

	internal readonly record struct Pose(Vector2 Position,float Yaw,float Speed,float Reach);

	internal GardenVoyage(GardenFootpath.Fixture berth,Vector2 fromMill)
	{
		var d=berth.Forward;
		var side=new Vector2(d.Y,-d.X);
		_azimuth=Atan2(d.X,d.Y);
		_start=berth.Center+d*2.562f+side*Offset;
		_outside=d*Sqrt(Radius*Radius-Offset*Offset)+side*Offset;
		_first=_azimuth+Asin(Offset/Radius);
		float gap=PosMod(_first-Atan2(-fromMill.X,-fromMill.Y),Tau);
		_sign=gap<Pi?1:-1;
		_arc=Max(gap,Tau-gap)-.405f;
		_cast=_start.DistanceTo(_outside)/1.07f+.78f;
		_glide=_arc*Radius/2.144f+1.23f;
	}

	internal float Duration => 2*(_cast+Turn+_glide)+Around;

	// The blade reaches the water at 0.14 of the shader's 0.586 Hz
	// stroke. Detect the crossing, independently of the rendering rate.
	internal static bool Dips(float before,float now) =>
		Floor(before*.586f-.14f)<Floor(now*.586f-.14f);

	// Integral of a cubic velocity ramp at the two ends of a leg. Even
	// when scrubbing time the oars arrive at a stop before changing course.
	private static float Leg(float seconds,float length,float ramp,out float speed)
	{
		float t=Min(seconds,length-seconds);
		float u=Clamp(t/ramp,0f,1f);
		speed=u*u*(3-2*u);
		float distance=t<ramp?ramp*u*u*u*(1-.5f*u):t-.5f*ramp;
		float part=distance/(length-ramp);
		return seconds<=length*.5f ? part : 1-part;
	}

	internal Pose At(float fraction)
	{
		float total=Duration;
		float t=Clamp(fraction,0f,1f)*total;
		bool home=t>total*.5f;
		float leg=Min(t,total-t);
		float heading=_sign*(home?-1:1);
		if (leg<_cast)
		{
			float p=Leg(leg,_cast,.78f,out float push);
			return new(_start.Lerp(_outside,p),_azimuth,push*.463f,0);
		}
		leg-=_cast;
		if (leg<Turn)
		{
			float yaw=Lerp(_azimuth,_first+heading*Pi*.5f,SmoothStep(0,Turn,leg));
			return new(_outside,yaw,0,SmoothStep(0,Turn,leg));
		}
		leg-=Turn;
		float at=Leg(Min(leg,_glide),_glide,1.23f,out float speed);
		// Transfer a little of each rowing stroke into the hull's speed.
		at+=.004f*speed*Sin(t*Tau*.586f)*2.144f/(_arc*Radius);
		float angle=_first+_sign*_arc*at;
		var position=new Vector2(Sin(angle),Cos(angle))*Radius;
		float turn=SmoothStep(_cast+Turn+_glide,_cast+Turn+_glide+Around,t);
		float direction=angle+_sign*(.5f+turn)*Pi;
		return new(position,direction,speed,1);
	}
}
