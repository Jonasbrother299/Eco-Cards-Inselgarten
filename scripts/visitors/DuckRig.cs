using Godot;
using static Godot.Mathf;

internal sealed class DuckRig : WildlifeRig
{
	internal const int Body = 0, Face = 1, Jaw = 2, EyeL = 3, WingL = 5, FootL = 7, Tail = 9;
	internal static Vector3 Head(bool chick) => chick ? new(0,.416f,.245f) : new(0,.529f,.357f);
	internal static Vector3 Eye(int s, bool chick) => chick ? new(s*.188f,.006f,.128f) : new(s*.162f,.014f,.112f);
	internal static Vector3 Wing(int s) => new(s*.21f,.134f,.176f);
	internal static Vector3 Bill(bool chick) => chick ? new(0,-.101f,.195f) : new(0,-.096f,.146f);
	internal static readonly Vector3 Rump = new(0,.106f,-.421f);

	private readonly bool _chick;
	private readonly MeshInstance3D _wake;
	private static readonly StringName Stream = "current";

	public DuckRig(Node3D owner, bool chick, PlaneMesh foam, ShaderMaterial finish) :
		base(owner, chick ? "Entenkueken" : "Stockente",10)
	{
		_chick = chick;
		_wake = new MeshInstance3D
		{
			Name = "Kielwasser", Position = new(0,.012f,-.51f), Mesh = foam,
			MaterialOverride = finish, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
		};
		Actor.AddChild(_wake);
	}

	public Vector3 Swim(Vector3 position, float heading, float t, float stride, float effort,
		float glance, float dip, float gather)
	{
		float size = _chick ? .541f : 1f;
		float rate = _chick ? 1.34f : 1f;
		float swell = .018f * Sin(2.83f*t) + .008f*Sin(5.43f*t);
		float blink = 1-SmoothStep(.016f,.123f,Abs((t*rate+.26f)%4.13f - 2.47f));
		float paddle = Sin(stride);
		float tremor = Sin(15f*t)*gather;
		var lean = Basis.FromEuler(new(.033f*Sin(t*2.236f)+.21f*dip,0,.033f*paddle*effort+.021f*Sin(t*3)));
		Actor.Transform = new(new Basis(Vector3.Up,heading).Scaled(Vector3.One*size),position);
		var center = new Vector3(0,.065f+swell+.009f*Cos(2*stride)*effort,0);
		Pose(Body,center,lean);
		var head = center + lean * (Head(_chick) + new Vector3(.034f*Sin(glance),
			.020f*Sin(t*rate*3.54f)-.169f*dip+.021f*gather, .113f*dip+.022f*Cos(stride)*effort));
		var gaze = Basis.FromEuler(new(.031f*Sin(t*2.78f) + .856f*dip - .084f*gather,
			glance*(1-.82f*dip), .064f*Sin(t*rate*2.18f) + gather*.17f));
		Pose(Face,head,gaze,Head(_chick));
		var lower = Bill(_chick);
		Pose(Jaw,head+gaze*lower,gaze*new Basis(Vector3.Right,gather*(.135f+.121f*Sin(t*10.67f))),lower);
		var wag = .135f*Sin(stride+.71f)+.288f*tremor;
		Pose(Tail,center+lean*Rump,lean*Basis.FromEuler(new(.086f+.246f*dip,wag,0)),Rump);
		for (int side=0;side<2;side++)
		{
			int s = side*2-1;
			Pose(EyeL+side,head+gaze*Eye(s,_chick),gaze*new Basis(Vector3.Up,.902f*s)*
				Basis.FromScale(new Vector3(1,1-.917f*blink,1-.44f*blink)));
			var hinge = Wing(s);
			float lift = .051f*Sin(t*3.46f) + gather*(.111f+.17f*tremor);
			Pose(WingL+side,center+lean*hinge,lean * Basis.FromEuler(new(lift,-s*Max(lift,0),0)),hinge);
			// Push backwards with a spread foot, turn the web edge-on on
			// the return stroke. The body rocks gently to the opposite side.
			float kick = s*paddle;
			var ankle = new Vector3(s*.14f,-.208f-.043f*s*Cos(stride),-.11f+.164f*kick);
			Pose(FootL+side,center+lean*ankle,lean*Basis.FromEuler(new(.25f-.78f*kick,s*.13f,
				s*1.1f*SmoothStep(-.2f,.74f,s*Cos(stride)))));
		}
		_wake.SetInstanceShaderParameter(Stream,new Vector3(t,effort,dip));
		return head;
	}
}

// Sample the same wake at three different points, then fan out at the
// landing. The ducklings never depend on the previous frame or a physics
// timestep, including when a photo is composed by moving backwards in time.
internal sealed class DuckJourney : VisitorJourney
{
	private readonly DuckRig[] _young;
	private readonly float _surface;
	public override float Duration => 11.9f;

	public DuckJourney(Node3D owner, WildlifeTrail trail) : this(owner,trail,
		new PlaneMesh { Size = new(2.78f,3.55f) },
		new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/duck_wake.gdshader"), RenderPriority = 4 }) { }

	private DuckJourney(Node3D owner, WildlifeTrail trail, PlaneMesh wake, ShaderMaterial water) :
		base(trail,new DuckRig(owner,false,wake,water))
	{
		_surface = trail.Waterline;
		_young = new[] { new DuckRig(owner,true,wake,water), new DuckRig(owner,true,wake,water) };
		_young[0].Actor.Name = "Küken1";
		_young[1].Actor.Name = "Küken2";
	}

	public override void Detail(bool portrait)
	{
		base.Detail(portrait);
		foreach (var chick in _young) chick.SetDetail(portrait);
	}

	// The outer rim bends into the river to the right of the bridge.
	// Start on open water and leave room for both ducklings aft.
	private const float ChannelLength = 3.86f;
	private Vector3 Channel(float u) => new(2.48f+.421f*Sin(Tau*u-.32f)+.25f*u,
		_surface, -1.22f+u*ChannelLength);

	private static float Heading(float u) => Atan2(.421f*Tau*Cos(Tau*u-.32f)+.25f,ChannelLength);

	public override WildlifeView Sample(float t, float route, float attention, float cameraAngle)
	{
		float move = Travel((route-.76f)/9.84f);
		float effort = Window(route,.43f,2.59f,8.93f,10.87f);
		float together = SmoothStep(8.43f,11.86f,route);
		float dip = Window(route,3.25f,3.94f,4.24f,4.93f);
		float y = 1.37f+.142f*Sin(Pi*move)-.63f*together;
		float heading = Heading(move)+.09f*Sin(t*.672f)*(1-effort);
		var location = Channel(move);
		location.X += .046f*Sin(t*.87f)*(1-effort);
		float check = Window(route,.08f,.71f,1.18f,2.29f) + Window(route,6.43f,7.29f,7.56f,8.53f);
		float look = .224f*Sin(t*1.26f) + check*1.69f;
		look = Lerp(look,Clamp(Wrap(y+cameraAngle-heading,-Pi,Pi),-1.6f,1.6f),attention);
		float stride = t*2.2f + 36f*move;
		var head = ((DuckRig)Rig).Swim(location,heading,t,stride,effort,look,dip,attention);
		var center = location;
		for (int i=0;i<2;i++)
		{
			int s = i*2-1;
			float lag = i==0 ? .256f : .504f;
			float follower = Max(0,move-lag);
			float line = SmoothStep(.015f,lag+.087f,move);
			var point = Channel(follower);
			point.Z = location.Z - Lerp(1.05f-.306f*i,ChannelLength*lag,line);
			point.X += Lerp(.512f,.235f,line)*s + .052f*Sin(2.97f*t+i);
			float yaw = Lerp(.11f-.32f*s,Heading(follower),line)+.176f*Cos(t*2.1f+i);
			var axis = new Basis(Vector3.Up,heading);
			float close = .905f-.207f*attention;
			var rest = location+axis*new Vector3(s*(close+.071f*Cos(t*1.6f+3*i)),0,.077f+.108f*Sin(t*1.38f+i));
			point.X += s*(i==0?.632f:.35f)*Sin(Pi*together);
			point = point.Lerp(rest,together);
			yaw = Lerp(yaw,heading-s*(.52f+.51f*attention)+.19f*Sin(1.7f*t+i),together);
			float glance = -.48f*s+.32f*Cos(2.03f*t+i);
			_young[i].Swim(point,yaw,t+i*.46f+.47f,stride*1.22f+i*2.8f,
				Max(effort,together*.5f),glance,i==0?0:Window(route,6.1f,6.6f,6.79f,7.18f),attention);
			center += point;
		}
		var moment = route < 2.8f ? WildlifeMoment.Home
			: route < 10.36f ? WildlifeMoment.Crossing : attention>.44f ? WildlifeMoment.Trust : WildlifeMoment.None;
		var target = center/3 + new Vector3(.067f,.366f,.176f-.09f*together);
		// Rise over the trailing chick as it crosses behind the mother.
		float swing = Window(route,7.27f,9.43f,9.93f,11.74f);
		float angle = .491f-.145f*Sin(Pi*move)-.079f*together+.338f*swing;
		return new(target,location+head,y,angle,
			4.46f+.47f*effort-.216f*together-.394f*attention,moment);
	}
}
