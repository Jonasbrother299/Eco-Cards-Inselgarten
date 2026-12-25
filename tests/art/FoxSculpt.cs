using Godot;
using static Godot.Mathf;
using static FoxRig;
using Joint = CoatMesh.Joint;

// Red fox kit. Profiles are in metres, nose along +Z. The independent skull
// and ears use head space. Continuous sections blend across the moving joints.
internal static class FoxSculpt
{
	private static readonly Color Chestnut = new("812915");
	private static readonly Color Copper = new("c5451b");
	private static readonly Color Ember = new("df6627");
	private static readonly Color Honey = new("ffad54");
	private static readonly Color Cream = new("fff2d6");
	private static readonly Color Sand = new("d5ac89");
	private static readonly Color Boot = new("362029");
	private static readonly Color Ink = new("1c121b", 0);
	private static readonly Color Glint = new("fff6db", .6f);

	public static void Build(CoatMesh mesh)
	{
		HeadShape(mesh);
		for (int side = 0; side < 2; side++)
		{
			int s = side * 2 - 1;
			Ear(mesh, EarL + side, s);
			Eye(mesh, EyeL + side, s);
			Leg(mesh, side, s, false);
			Leg(mesh, side + 2, s, true);
		}
		Torso(mesh);
		Brush(mesh);
	}

	private static void HeadShape(CoatMesh m)
	{
		// The eyes sit in the hollow above the cheek. These are continuous
		// sections from nape to nose, including the bridge of the muzzle.
		(float Z, float Y, float W, float H)[] skull =
		{
			(-.30f,.02f,0,0), (-.259f,.022f,.171f,.168f), (-.194f,.021f,.259f,.23f),
			(-.091f,.016f,.326f,.278f), (.007f,.014f,.344f,.289f), (.089f,.012f,.323f,.264f),
			(.161f,.004f,.286f,.226f), (.208f,-.009f,.239f,.191f), (.237f,-.027f,.204f,.166f),
			(.254f,-.042f,.18f,.144f), (.282f,-.069f,.139f,.118f), (.312f,-.089f,.121f,.101f),
			(.362f,-.104f,.105f,.084f), (.407f,-.104f,.079f,.069f), (.438f,-.109f,.049f,.052f),
			(.454f,-.107f,0,0)
		};
		m.Loft(72, skull.Length, (i, a) =>
		{
			var (z, y, w, h) = skull[i];
			float v = Cos(a), u = Sin(a);
			float breadth = Exp(-Pow((v + .26f) * 3.1f, 2)) * (1 - SmoothStep(.07f, .26f, z));
			float x = u * w * (1 + breadth * .262f);
			y += h * v;
			float line = -.094f + SmoothStep(.075f, .33f, Abs(x)) * .102f + SmoothStep(.28f, .41f, z) * .038f;
			float tip = 1 - SmoothStep(.20f, .31f, z);
			if (v > 0 && z < .26f) line = Min(line, y - .04f);
			Color color = Copper.Lerp(Ember, SmoothStep(-.16f, .19f, y));
			color = color.Lerp(Honey, .28f * Exp(-Pow(x * 13, 2)) * SmoothStep(-.06f, .19f, z));
			color = color.Lerp(Chestnut, .29f * SmoothStep(.11f, .24f, Abs(x)) * SmoothStep(.1f, .23f, z));
			color = Sand.Lerp(Cream, SmoothStep(-.26f, -.06f, y)).Lerp(color,
				SmoothStep(line - .011f, line + .012f, y + .009f * Cos(13 * a) * tip));
			return new(new(x, y, z), color, Head);
		});

		for (int s = -1; s <= 1; s += 2)
		{
			Vector3 P(float x, float y, float z) => new(s * x, y, z);
			// A sweep of light fur lifts towards the ear and separates into locks.
			m.Lock(Head, P(.11f,-.086f,.156f), P(.32f,-.058f,.11f), P(.496f,.008f,-.072f),
				.063f,.071f,Cream,new("ffebc1"),16);
			m.Lock(Head, P(.156f,-.064f,.068f), P(.342f,-.079f,.04f), P(.461f,-.09f,-.11f),
				.085f,.094f,Cream,new("ffe2b7"),16);
			m.Lock(Head, P(.166f,-.096f,.088f), P(.306f,-.144f,.068f), P(.389f,-.176f,-.044f),
				.071f,.089f,Sand,Cream,14);
			m.Lock(Head, P(.146f,.031f,.13f), P(.321f,.026f,.079f), P(.441f,.052f,-.091f),
				.043f,.067f,Copper,Ember,16);
			m.Lock(Head, P(.153f,.061f,.124f), P(.286f,.064f,.054f), P(.375f,.124f,-.084f),
				.047f,.067f,Ember,new("ff903c"),12);
			m.Line(Head, new[] { P(.00f,-.138f,.446f),P(.008f,-.157f,.439f),P(.025f,-.165f,.425f),
				P(.047f,-.163f,.407f),P(.071f,-.153f,.389f),P(.096f,-.141f,.362f), P(.116f,-.123f,.323f) },
				new[] { .0034f,.0046f,.0052f,.0053f,.0052f,.0036f,0 }, new("4a1f22",0),10);
			if (m.Distant) continue;
			for (int j = 0; j < 3; j++)
			{
				m.Oval(Head, P(.099f - j * .008f,-.106f - j % 2 * .013f,.371f + .014f * j),
					new(.0042f,.0036f,.0043f),new("784838"),7,4);
				m.Line(Head, new[] { P(.082f,-.113f,.355f - .016f*j), P(.149f,-.103f-.012f*j,.377f-.028f*j),
					P(.253f,-.108f-.02f*j,.343f-.037f*j), P(.301f+j*.024f,-.126f-.023f*j,.285f-.042f*j) },
					new[] { .0031f,.0028f,.0021f,.0009f }, new("c09669"),5);
			}
		}

		// A soft triangular, dark nose with a warm reflected edge.
		m.Loft(22, 8, (i, a) =>
		{
			float t = i / 7f;
			float width = Sqrt(Max(0, 1 - Pow(2 * t - 1, 2)));
			return new(new(Sin(a) * width * (.045f + .041f * t), -.145f + .096f * t,
				.434f + Cos(a) * .048f * width - t * .007f), Ink.Lerp(new Color("3b2330",0), t), Head);
		});
		m.Oval(Head,new(-.018f,-.067f,.465f),new(.018f,.0063f,.005f),new("b8977e",.6f),10,6);
		for (int s = -1; s <= 1; s += 2)
			m.Oval(Head,new(s * .036f,-.103f,.47f),new(.012f,.008f,.009f),new("0f0b12",0),10,7);
		m.Lock(Head,new(-.043f,.222f,.132f),new(.016f,.302f,.037f),new(.107f,.314f,-.063f),
			.044f,.066f,Ember,new("ff933f"),13);
		m.Lock(Head,new(-.117f,.228f,.088f),new(-.065f,.29f,.04f),new(.0f,.334f,-.026f),
			.038f,.037f,Ember,new("f88837"),13);
	}

	private static void Ear(CoatMesh m, int bone, int s)
	{
		var pivot = EarBase(s);
		var frame = new Basis(Vector3.Up, s * .31f);
		// Rolled lip, cupped inside and charcoal back of each ear.
		(float Y, float W, float D, float X, float Z)[] shape =
		{
			(-.081f,0,0,0,0), (-.041f,.146f,.128f,-.018f,-.023f), (0,.163f,.12f,0,0),
			(.065f,.147f,.105f,.027f,.024f), (.14f,.119f,.085f,.059f,.035f),
			(.212f,.089f,.069f,.091f,.039f), (.254f,.072f,.055f,.109f,.035f),
			(.28f,.06f,.045f,.119f,.032f), (.319f,.041f,.031f,.134f,.024f),
			(.352f,.02f,.017f,.145f,.018f), (.368f,0,0,.148f,.014f)
		};
		m.Loft(36, shape.Length, (i, a) =>
		{
			var (y, w, d, x, z) = shape[i];
			float v = Cos(a), u = Sin(a);
			float cup = SmoothStep(.43f, .98f, v);
			float pink = (1 - SmoothStep(.19f, .3f, y)) * SmoothStep(.5f, .63f, v);
			Color outside = Boot.Lerp(Ember, SmoothStep(-.17f,.25f,v) * (1 - SmoothStep(.205f,.319f,y)));
			outside = outside.Lerp(Honey, .51f * (1 - cup) * SmoothStep(.06f,.4f,v) * (1 - SmoothStep(.14f,.29f,y)));
			Color inside = new Color("702738").Lerp(new("ed9070"), SmoothStep(.006f,.21f, y));
			return new(pivot + frame * new Vector3(s * x + u * w,y, z + d * (v - .62f * cup)),
				outside.Lerp(inside, pink),bone);
		});
		for (int i = 0; i < 3; i++)
		{
			Vector3 P(float x, float y, float z) => pivot + frame * new Vector3(s*x,y,z);
			m.Lock(bone, P(.055f*i-.06f,-.025f,.061f),P(.044f*i-.041f,.061f,.099f),
				P(.046f*i-.016f,.112f+.052f*(i%2),.088f),.032f,.029f,new("e29c6d"),Cream,9);
		}
	}

	private static void Eye(CoatMesh m, int bone, int s)
	{
		var anchor = EyeCenter(s);
		var frame = Basis.FromEuler(new Vector3(-.165f, s * .46f, s * .111f));
		Vector3 P(float x, float y, float z) => anchor + frame * new Vector3(s*x,y,z);
		Vector3 Local(float x,float y,float z) => new(s*x,y,z);
		m.Oval(bone,Vector3.Zero,new(.077f,.071f,.023f),Ink,24,16);
		m.Oval(bone,Local(-.003f,-.004f,.005f),new(.068f,.061f,.021f),
			new("f18d32",.6f),24,16,null,new("4c1c19",.6f));
		m.Oval(bone,Local(-.006f,.002f,.0115f),new(.048f,.052f,.020f),new("21121b",0),22,14);
		m.Oval(bone,Local(-s*.024f,.026f,.028f),new(.0145f,.0155f,.0038f),Glint,14,9);
		m.Oval(bone,Local(s*.016f,-.018f,.027f),new(.0056f,.0053f,.002f),Glint,9,6);
		m.Line(Head, new[] { P(-.078f,-.007f,-.005f),P(-.027f,.009f,.008f),P(.044f,.009f,.007f),
			P(.077f,.004f,-.007f), P(.112f,.023f,-.024f) }, new[] { 0,.008f,.009f,.006f,0 }, Ink);
		m.Lock(Head,P(-.077f,.086f,-.008f),P(-.024f,.112f,-.016f),P(.064f,.098f,-.029f),
			.014f,.016f,new("ffb965"),new("ffdc9b"),12);
	}

	private static void Torso(CoatMesh m)
	{
		(float Z, float Y, float W, float H)[] body =
		{
			(-.752f,.689f,0,0), (-.711f,.699f,.131f,.158f), (-.631f,.70f,.20f,.22f),
			(-.513f,.704f,.242f,.265f), (-.411f,.709f,.251f,.28f), (-.304f,.71f,.221f,.273f),
			(-.126f,.713f,.203f,.265f), (.048f,.699f,.222f,.283f), (.192f,.687f,.242f,.313f),
			(.30f,.686f,.253f,.324f), (.40f,.69f,.253f,.326f), (.49f,.692f,.23f,.298f),
			(.58f,.712f,.18f,.249f), (.658f,.735f,.093f,.19f), (.689f,.753f,0,0)
		};
		m.Loft(32, body.Length, (i, a) =>
		{
			var (z,y,w,h) = body[i];
			float v = Cos(a), u = Sin(a);
			float bib = SmoothStep(.4f,.68f,z);
			float cream = 1 - SmoothStep(-.83f + bib * .93f,-.68f + bib * .93f,v);
			Color color = Chestnut.Lerp(Ember, SmoothStep(-.65f,.31f,v));
			color = color.Lerp(Copper,.42f * SmoothStep(.7f,.99f,v));
			return new(new(u*w, y+v*h, z), color.Lerp(Sand,cream),
				new(Hip, Shoulders, SmoothStep(-.41f,.366f,z)));
		}, 1.5f);

		// Breast and neck bend as a second continuous loft into the skull.
		(float Y, float Z, float W, float D)[] ruff =
		{
			(.363f,.48f,0,0),(.408f,.489f,.131f,.115f),(.47f,.49f,.205f,.171f),
			(.57f,.487f,.249f,.225f),(.671f,.476f,.261f,.265f),(.75f,.489f,.263f,.278f),
			(.837f,.514f,.268f,.278f),(.919f,.537f,.254f,.273f),(.982f,.572f,.224f,.255f),
			(1.074f,.617f,.191f,.213f),(1.144f,.627f,.142f,.149f),(1.174f,.68f,0,0)
		};
		m.Loft(38, ruff.Length, (i, a) =>
		{
			var (y,z,w,d) = ruff[i];
			float u = Sin(a), v = Cos(a);
			float bib = SmoothStep(.21f,.32f,v + (y-.64f)*.65f + .043f*Cos(a*13));
			Color back = Copper.Lerp(Ember,SmoothStep(.51f,.98f,y));
			Color front = Sand.Lerp(Cream,SmoothStep(.33f,.71f,y)).Lerp(new("ebc8a9"),SmoothStep(.75f,.924f,y));
			return new(new(w*u, y, z + d*v),back.Lerp(front,bib), new(Bib,Neck,SmoothStep(.643f,1.08f,y)));
		});
		for (int i = -3; i <= 3; i++)
		{
			float s = i*.061f;
			float z = .711f - s*s*2.15f;
			m.Lock(Bib,new(s*.69f,.782f,z-.124f),new(s,.625f,z+.099f),
				new(s*1.17f,.411f+.047f*Abs(i),z-.058f),.064f,.063f,new("ecd1af"),Cream,12);
			if (Abs(i) != 2) continue;
			s = Sign(i);
			m.Lock(new Joint(Bib,Neck,.31f),new(.133f*s,.842f,.51f),new(.237f*s,.738f,.514f),
				new(.283f*s,.631f,.391f),.051f,.059f,Ember,Copper,12);
		}
	}

	private static void Leg(CoatMesh m, int leg, int s, bool hind)
	{
		int root = LegStart + leg * LegCount;
		// The fox's slim dark stockings widen into a broad haunch at the back.
		(float Y, float W, float D)[] profile =
		{
			(.063f,0,0),(.083f,.054f,.053f),(.139f,.062f,.065f),
			(.19f,.056f,.062f),(.267f,.054f,.056f),(.322f,.058f,.064f),
			(.379f,.071f,.077f),(.429f,.081f,.094f),(.506f,.098f,.117f),
			(.57f,.108f,.136f),(.658f,.114f,.145f),(.755f,.103f,.14f),
			(.837f,.078f,.094f),(.89f,0,0)
		};
		m.Loft(16,profile.Length,(i,a) =>
		{
			var (y,w,d) = profile[i];
			float thigh = hind ? SmoothStep(.175f,.56f,y) : 0;
			float sock = SmoothStep(.257f,.464f,y+Cos(a)*.026f+.009f*Sin(7*a));
			Color legColor = Chestnut.Lerp(Ember,SmoothStep(.40f,.73f,y));
			Color foot = Boot.Lerp(new("562630"),SmoothStep(.12f,.33f,y));
			Joint joint = y > .427f ? new(root+1,root,SmoothStep(.427f,.72f,y))
				: y > .153f ? new(root+2,root+1,(y-.153f)/.274f)
				: new(root+3,root+2,SmoothStep(.069f,.153f,y));
			return new(new(Sin(a)*w*(1+thigh*.285f),y,Cos(a)*d*(1+thigh*.36f)),
				foot.Lerp(legColor,sock),joint);
		});
		m.Oval(root+3,new(0,.068f,.047f),new(.076f,.068f,.105f),Ink,14,9,null,Boot);
		for (int j = -1; j <= 1; j++)
			m.Oval(root+3,new(j*.043f,.049f,.117f-.016f*Abs(j)),new(.037f,.047f,.059f),
				new("281923"),10,7,null,new("4c3032"));
	}

	private static void Brush(CoatMesh m)
	{
		// The white blaze has an irregular edge across the guard hairs.
		const int rows = BrushCount * 3 - 2;
		m.Loft(34,rows,(r,a) =>
		{
			float t = (float)r / (rows-1);
			float width = .107f + .148f * Sin(Pi*t) - .08f * t * t;
			width *= 1 - SmoothStep(.78f,1,t);
			width *= (1 - .034f * Cos(a*9 + 1.1f*Sin(t*12)) - .019f * Sin(11*a - t*7));
			float v = Cos(a);
			float w = t + .048f*Cos(5*a) + .032f*Sin(9*a);
			Color ink = Chestnut.Lerp(Ember,SmoothStep(.06f,.47f,t) * SmoothStep(-1.28f,.61f,v));
			ink = ink.Lerp(Copper, .52f*SmoothStep(.51f,.77f,t));
			ink = ink.Lerp(Sand.Lerp(Cream,SmoothStep(-.84f,.47f,v)), SmoothStep(.624f,.661f,w));
			int k = Min(r / 3, BrushCount-2);
			return new(new(Sin(a)*width,v*width*1.06f,-t*BrushLength), ink,
				new(BrushStart+k, BrushStart+k+1, r/3f-k));
		}, 1.75f);
	}
}
