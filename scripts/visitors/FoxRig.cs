using Godot;
using static Godot.Mathf;

internal sealed class FoxRig : WildlifeRig
{
	// Bind points shared with the offline sculpture. The leg chains run from
	// the shoulder or hip via the elbow/stifle and wrist/hock to the paw.
	internal const int Hip = 0, Shoulders = 1, Neck = 2, Head = 3;
	internal const int EarL = 4, EyeL = 6, LegStart = 8, LegCount = 4;
	internal const int BrushStart = LegStart + 4 * LegCount, BrushCount = 12;
	internal const int Bib = BrushStart + BrushCount;
	internal const float BrushLength = 1.56f;
	internal static Vector3 EarBase(int s) => new(s * .195f, .18f, -.062f);
	internal static Vector3 EyeCenter(int s) => new(s * .165f, .022f, .248f);
	private static readonly Vector3 Rump = new(0, .712f, -.41f);
	private static readonly Vector3 Chest = new(0, .72f, .36f);
	private static readonly Vector3 Skull = new(0, 1.04f, .71f);
	private readonly Vector3[] _brush = new Vector3[BrushCount];
	internal Vector3 Focus { get; private set; }

	private readonly WildlifeTrail _trail;
	private readonly Vector2[] _feet = new Vector2[4];
	private Transform3D _step, _world;
	private bool _resting;

	public FoxRig(Node3D parent, WildlifeTrail trail = null) : base(parent, "Rotfuchs", Bib + 1)
	{
		_trail = trail;
	}

	public void Animate(float t, float distance, float trot, float sit, float sniff, float listen, float glance)
	{
		_step = Actor.Transform;
		_world = Actor.GlobalTransform;
		float cycle = distance / 1.28f;
		float bounce = -Cos(cycle*Tau*2) * trot;
		float sway = Sin(cycle*Tau) * trot;
		float breath = Sin(2.62f*t + .43f*Sin(.9f*t)) * (1-trot);
		var hip = Rump + new Vector3(-.027f*sway,.034f*bounce,.025f*sway) + new Vector3(0,-.43f,.133f)*sit;
		var shoulder = Chest + new Vector3(.026f*sway,.041f*bounce+.012f*breath,.01f*sway)
			+ new Vector3(0,.026f,-.161f)*sit + new Vector3(0,-.147f,.034f)*sniff;
		var spine = Basis.LookingAt(hip - shoulder);
		Pose(Hip, hip, spine, Rump);
		Pose(Shoulders, shoulder, spine, Chest);

		float nose = Sin(13.4f*t)*sniff;
		var head = shoulder + new Vector3(.052f*glance, .334f+.015f*breath-.074f*trot, .349f)
			+ new Vector3(-.047f,.041f,-.191f)*sit
			+ new Vector3(.023f*Sin(6*t),-.442f+.017f*nose,.207f)*sniff
			+ new Vector3(.027f,.051f,.033f)*listen;
		var face = Basis.FromEuler(new Vector3(
			-.038f-.137f*sit+.033f*breath+.047f*bounce-.087f*listen+.77f*sniff+.032f*nose,
			glance + .028f*Sin(t*2.35f),-.043f*Sin(1.71f*t)-.294f*listen));
		var collar = new Basis(Vector3.Right,.74f - Atan2(head.Y - shoulder.Y, head.Z - shoulder.Z));
		Pose(Bib,shoulder,spine.Slerp(collar,.77f),Chest);
		Pose(Neck,head,collar.Slerp(face,.21f),Skull);
		Pose(Head,head,face);
		Focus = head;
		float blink = Max(Pulse(t, 4.9f, 1.56f, .132f), Pulse(t, 8.3f, 4.73f, .116f));
		for (int side = 0; side < 2; side++)
		{
			int s = side*2-1;
			Vector3 ear = EarBase(s), eye = EyeCenter(s);
			float flick = Pulse(t, 4.3f + side * .94f, .64f + side*2.3f, .26f);
			var turn = Basis.FromEuler(new Vector3(.073f*Sin(t*3+s)-.134f*trot-.18f*flick,
				s*(.082f+.33f*flick-.16f*listen)-glance*.32f,
				s*(.076f*listen-.337f*flick-.094f*trot)));
			Pose(EarL+side, head+face*ear, face*turn, ear);
			var plane = Basis.FromEuler(new Vector3(-.165f, s*.46f,s*.111f));
			var squash = Basis.FromScale(new Vector3(1,Max(.036f,1-blink),1-.91f*blink));
			Pose(EyeL+side,head+face*(eye+plane*new Vector3(0,.007f,-.006f)*blink),
				face * plane * squash);
			Leg(side, shoulder, cycle, trot, sit, sniff);
			Leg(side + 2, hip, cycle, trot, sit, sniff);
		}
		if (!_resting || sit < 1)
			_trail?.ShadeDeck(_world,_feet);
		_resting = sit == 1;
		Tail(t, hip, trot, sit, sway, listen);
	}

	private static float Pulse(float time, float period, float peak, float half)
	{
		return 1-SmoothStep(.06f,1,Abs(time % period - peak)/half);
	}

	private void Leg(int index, Vector3 socket, float cycle, float trot, float sit, float sniff)
	{
		int s = index%2*2-1;
		bool hind = index >= 2;
		float phase = PosMod(cycle + (s==1 ? .5f : 0) + (hind ? .465f : 0), 1);
		// During the planted half of a stride the paw travels exactly the
		// opposite distance to the body. The returning foot follows an arc.
		float u = Max(0,(phase-.5f)*2);
		float lift = Pow(Sin(Pi*u),2)*trot;
		float advance = phase < .5f ? (.25f-phase)*1.28f :
			.32f*(2*SmoothStep(0,1,u)-1)-.073f*Sin(Tau*u);
		var paw = new Vector3(s*(hind?.174f:.166f),.068f+.156f*lift,
			(hind?-.427f:.385f)+advance*trot);
		paw += hind ? new Vector3(.081f*s,0,.49f)*sit
			: new Vector3(-.033f*s,0,-.023f*s)*sit + new Vector3(.018f*s,0,.088f)*sniff;
		if (_trail != null)
		{
			var sole = new Vector3(paw.X,0,paw.Z+.061f);
			Vector3 p = _step * sole;
			paw.Y += (_trail.StepHeight(p)-p.Y-.003f)*(1-lift);
			Vector3 world = _world * sole;
			_feet[index] = lift < .27f ? new(world.X,world.Z) : new(-999,-999);
		}
		var root = socket + new Vector3(s*(hind?.172f:.151f),0,0);
		var wrist = paw + new Vector3(0,.09f,-.012f-.044f*lift);
		Vector3 joint;
		if (hind)
		{
			wrist += new Vector3(.011f*s,.073f-.103f*sit,-.122f-.128f*sit);
			joint = root.Lerp(wrist,.49f)+ new Vector3(.023f*s,0,.169f+.055f*lift);
			joint = joint.Lerp(new(.257f*s,.31f,.031f),sit);
		}
		else
		{
			float bend = Sqrt(Max(.002f,.307f*.307f - .25f*root.DistanceSquaredTo(wrist)));
			joint = root.Lerp(wrist,.52f) + new Vector3(0,.039f,-bend*.79f);
		}
		int bone = LegStart + index * LegCount;
		float upper = Atan2(root.Z-joint.Z,root.Y-joint.Y);
		float lower = Atan2(joint.Z-wrist.Z,joint.Y-wrist.Y);
		Pose(bone,root,new Basis(Vector3.Right,upper*.49f),Vector3.Up*.72f);
		Pose(bone+1,joint,new Basis(Vector3.Right,(upper+lower)*.35f),Vector3.Up*.427f);
		Pose(bone+2,wrist,new Basis(Vector3.Right,lower*.41f),Vector3.Up*.153f);
		Pose(bone+3,paw,new Basis(Vector3.Right,.27f*lift),Vector3.Up*.068f);
	}

	private void Tail(float t, Vector3 hip, float trot, float sit, float sway, float listen)
	{
		var root = hip + new Vector3(0,.015f,-.196f);
		float wag = listen * Sin(7.5f*t);
		for (int i = 0; i < BrushCount; i++)
		{
			float v = i/(float)(BrushCount-1);
			float wave = Sin(t*2.18f-v*3.1f)*.136f + .137f*sway;
			var trailing = root + new Vector3(
				((1-Cos(v*2.1f))*.755f + wave*v)*(1-.68f*trot),
				-(.4f-.136f*trot)*Sin(2.15f*v)+v*(.068f*Sin(2.53f*t-v*3)+listen*.174f),
				-Sin(v*1.75f)*.975f*(1-trot)-v*1.464f*trot);
			var curled = root.BezierInterpolate(new(.652f,.243f,-.851f),
				new(.839f,.246f,.126f),new(.391f+.051f*Sin(t*2.15f)+.072f*wag,.131f+.089f*listen+.044f*wag,.608f+.052f*wag),v);
			_brush[i] = trailing.Lerp(curled,sit);
		}
		for (int i = 0; i < BrushCount; i++)
		{
			var axis = _brush[Min(BrushCount-1,i+1)] - _brush[Max(0,i-1)];
			Pose(BrushStart+i,_brush[i],Basis.LookingAt(axis),Vector3.Forward*(BrushLength*i/(BrushCount-1)));
		}
	}
}
