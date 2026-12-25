using Godot;
using static Godot.Mathf;

internal enum WildlifeMoment { None, Home, Crossing, Trust }

// Camera and animation share one clock. The same pose can be paused for
// a postcard, viewed from the island, or played again without simulating a turn.
internal readonly record struct WildlifeView(Vector3 Target, Vector3 Face, float Yaw,
	float Pitch, float Distance, WildlifeMoment Moment, float Openness = 1);

internal abstract class VisitorJourney
{
	protected readonly WildlifeTrail Trail;
	protected readonly WildlifeRig Rig;
	public Node3D Actor => Rig.Actor;
	public abstract float Duration { get; }

	protected VisitorJourney(WildlifeTrail trail, WildlifeRig rig)
	{
		Trail = trail;
		Rig = rig;
	}

	public virtual void Detail(bool portrait) => Rig.SetDetail(portrait);

	// Trapezoidal velocity. The middle of a passage has a constant stride.
	protected static float Travel(float t, float ramp = .18f)
	{
		t = Clamp(t, 0, 1);
		if (t < ramp)
			return t*t / (2*ramp*(1-ramp));
		if (t > 1-ramp)
			return 1-Travel(1-t,ramp);
		return (t-ramp*.5f)/(1-ramp);
	}

	protected static float Window(float t, float start, float up, float down, float end) =>
		SmoothStep(start,up,t) * (1-SmoothStep(down,end,t));

	public abstract WildlifeView Sample(float clock, float route, float attention, float cameraAngle);
}

internal sealed class FoxJourney : VisitorJourney
{
	public override float Duration => 11.6f;
	public FoxJourney(Node3D owner, WildlifeTrail trail) : base(trail,new FoxRig(owner,trail)) { }

	public override WildlifeView Sample(float t, float route, float attention, float cameraAngle)
	{
		float start = Trail.Den - 1.33f;
		float explore = Travel(route/2.57f,.24f);
		float cross = Travel((route-4.96f)/5.29f);
		float z = Lerp(Lerp(start,Trail.Glade,explore),Trail.Landing,cross);
		float x = -.116f*Sin((z-start)*1.147f) - .108f*cross;
		float y = Trail.Floor(z);
		float pitch = -Atan2(Trail.Floor(z+.395f)-Trail.Floor(z-.395f),.79f);
		float trot = Window(route,0,.49f,2.1f,2.6f) + Window(route,4.96f,5.64f,9.52f,10.29f);
		float sniff = Window(route,2.51f,3.16f,4.16f,4.84f);
		float sit = SmoothStep(10.21f,11.21f,route);
		float turn = -.18f*SmoothStep(9.54f,10.57f,route);
		float idle = t%13.8f;
		float listen = Max(Window(idle,5.2f,5.86f,6.83f,7.77f)*sit*.62f,attention);
		float facing = .31f+.163f*Sin(.94f*t)+.171f*Sin(.461f*t);
		float glance = Lerp(.063f*Sin(t*1.72f)+.241f*sniff,facing,sit);
		float yaw = Lerp(.28f,.47f,explore) + .294f*Sin(Pi*cross) + .06f*cross;
		glance = Lerp(glance,Clamp(Wrap(yaw+cameraAngle-turn,-Pi,Pi),-.85f,.85f),attention);
		Actor.Position = new(x,y-.009f,z);
		Actor.Rotation = new(pitch,turn,0);
		var fox = (FoxRig)Rig;
		fox.Shelter(1-SmoothStep(Trail.Den-1.42f,Trail.Den+.37f,z));
		fox.Animate(t,z-start,trot,sit,sniff,listen,glance);

		Vector3 face = Actor.Transform * fox.Focus;
		// Move on a longer curve than the feet. At the den the camera waits
		// outside the roots. It then eases around to show the full stride.
		float depart = 1-SmoothStep(.11f,2.77f,route);
		float follow = Window(route,4.35f,6.34f,8.52f,10.96f);
		float rise = .726f+.024f*sit-.126f*sniff+.071f*depart;
		Vector3 target = Actor.Position + new Vector3(.068f, rise, .135f-.292f*follow+.156f*sniff);
		float openness = SmoothStep(Trail.Glade+.2f,-1.7f,z);
		float height = .243f+.116f*follow+.047f*depart-.028f*sit;
		float radius = 4.505f+.68f*follow+1.23f*depart;
		var moment = route < 4.96f ? WildlifeMoment.Home
			: Abs(z) < Trail.Span ? WildlifeMoment.Crossing : WildlifeMoment.None;
		if (route > 10.25f)
			moment = attention > .44f ? WildlifeMoment.Trust : WildlifeMoment.None;
		return new(target,face,yaw,height,radius,moment,openness);
	}
}
