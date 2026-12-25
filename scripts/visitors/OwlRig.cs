using Godot;
using static Godot.Mathf;

internal sealed class OwlRig : WildlifeRig
{
	internal const int Breast = 0, Face = 1, IrisL = 2, ArmL = 4, WristL = 6, Feet = 8, Fan = 9;
	internal static Vector3 Eye(int s) => new(s*.158f,.012f,.312f);
	internal static Vector3 Wrist(int s) => new(s*.434f,.026f,.018f);

	public OwlRig(Node3D owner) : base(owner,"Waldkauz",10) { }

	public Vector3 Animate(float t, float flap, float flight, float effort, float bank,
		float landing, float attention, float look)
	{
		float breath = Sin(2.17f*t) * (1-flight);
		float blink = 1-SmoothStep(.014f,.139f,Abs((t+.61f)%4.7f-1.6f));
		float ruffle = (1-flight) * (1-SmoothStep(.08f,.69f,Abs(t%8.3f-4.9f)));
		float turn = (1-attention)*.698f*Tanh(1.7f*Sin(t*.764f))*(1-flight) + look*attention;
		var torso = Basis.FromEuler(new(.055f+.926f*flight-.089f*attention,0,bank));
		var body = new Vector3(0,.468f+.010f*breath-.135f*landing,0);
		Pose(Breast,body,torso);
		var face = body + torso * new Vector3(.041f*Sin(turn),.498f+.028f*attention-.029f*ruffle,.068f+.075f*attention);
		var tilt = Basis.FromEuler(new(-.05f+.022f*breath+.061f*flight-.101f*attention,
			turn,.08f*Sin(1.64f*t)+.328f*attention+bank*.35f));
		Pose(Face,face,tilt);
		var feet = new Vector3(0,.026f+.231f*flight,.032f-.273f*flight);
		Pose(Feet,feet,new Basis(Vector3.Right,-flight*.98f));
		Pose(Fan,body+torso*new Vector3(0,-.183f,-.176f),
			torso * new Basis(Vector3.Right,-.677f-.594f*flight-.23f*landing));
		for (int side=0;side<2;side++)
		{
			int s = side*2-1;
			Pose(IrisL+side,face+tilt*Eye(s),tilt*new Basis(Vector3.Up,s*.16f)*
				Basis.FromScale(new Vector3(1,1-.963f*blink,1-.963f*blink)));
			// The elbow closes before the tips. On the upstroke the long
			// primaries lag the coverts and fold towards the body.
			float flex = Sin(flap);
			float spread = Clamp(flight + landing*.92f + ruffle*.12f,0,1);
			float opening = Lerp(-1.43f,.175f+.89f*flex*effort,spread);
			float forearm = .038f+1.03f*Sin(flap-.79f)*effort;
			var upper = Basis.FromEuler(new(.034f,s*.18f*(1-spread),bank+s*opening));
			var folded = new Basis(Vector3.Back,-s*1.52f) * new Basis(Vector3.Up,s*1.33f);
			var tip = Basis.FromEuler(new(.096f,s*(.11f+.253f*Max(flex,0)*effort),bank+s*forearm));
			var outer = folded.Slerp(tip,spread)*Basis.FromScale(new Vector3(
				Lerp(.69f,1,spread),1,Lerp(.54f,1,spread)));
			var shoulder = body + torso * new Vector3(s*.298f,.176f,.019f);
			Pose(ArmL+side,shoulder,upper);
			Pose(WristL+side,shoulder+upper*Wrist(s),outer,Wrist(s));
		}
		return face;
	}
}

internal sealed class OwlJourney : VisitorJourney
{
	public override float Duration => 8.82f;
	public OwlJourney(Node3D owner, WildlifeTrail trail) : base(trail,new OwlRig(owner)) { }

	public override WildlifeView Sample(float t, float route, float attention, float cameraAngle)
	{
		float flight = 1-SmoothStep(6.91f,7.88f,route);
		float move = Travel(route/7.8f,.17f);
		float phase = route * 16.9f + 1.49f*Sin(route*2.35f);
		float flap = (.82f-.695f*Window(route,1.9f,2.7f,4.52f,5.21f)) * flight;
		float landing = Window(route,7.53f,7.97f,8.07f,8.64f);
		float bank = -.304f*Sin(move*Tau+.67f)*flight;
		Vector3 perch = Trail.Perch;
		Vector3 start = new(-1.31f,2.93f,Trail.Den-.14f);
		Vector3 place = start.BezierInterpolate(new(3.12f,1.6f,Trail.Glade),
			new(1.3f,2.23f,Trail.Landing-1.84f),perch,move);
		place.Y += -.087f*Sin(phase-.56f)*flap + .26f*Sin(move*Pi*3)*flight;
		Actor.Position = place;
		Actor.Rotation = new(0,.394f*Cos(move*Pi)*flight+.098f,0);
		float yaw = .341f+.387f*Sin(move*Pi);
		float look = Clamp(Wrap(yaw+cameraAngle,-Pi,Pi),-1.05f,1.05f);
		var head = ((OwlRig)Rig).Animate(t,phase,flight,flap,bank,landing,attention,look);
		var face = Actor.Transform * head;
		var target = place + new Vector3(.025f,.623f-.107f*flight,.313f*flight);
		var moment = route < 2.45f ? WildlifeMoment.Home
			: flight>.17f ? WildlifeMoment.Crossing : attention>.44f ? WildlifeMoment.Trust : WildlifeMoment.None;
		return new(target,face,yaw,.156f+.179f*flight,3.88f+1.82f*flight,moment,move);
	}
}
