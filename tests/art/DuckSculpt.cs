using Godot;
using static Godot.Mathf;
using static DuckRig;
using Joint = CoatMesh.Joint;

// Female mallard and downy ducklings. The head and neck share their
// bind pose, with a second skin weight following the bend of the neck.
internal sealed class DuckSculpt
{
	private static readonly Color Soot = new("351e21", .18f);
	private static readonly Color Walnut = new("643527");
	private static readonly Color Warm = new("a6552c");
	private static readonly Color Hazel = new("ce793b");
	private static readonly Color Fawn = new("edaf58");
	private static readonly Color Milk = new("fff0bc");
	private static readonly Color Teal = new("117888");
	private static readonly Color Gold = new("ffc039");
	private static readonly Color Sun = new("ffe977");
	private readonly CoatMesh _m;
	private readonly bool _chick;
	private readonly Vector3 _head;
	private readonly Color _fluff, _cheek, _crown;

	public DuckSculpt(CoatMesh mesh, bool chick)
	{
		_m = mesh;
		_chick = chick;
		_head = Head(chick);
		_fluff = chick ? Gold : Fawn;
		_cheek = chick ? Sun : Milk;
		_crown = chick ? new("723325") : Walnut;
	}

	public void Build()
	{
		Trunk();
		Mask();
		Beak();
		for (int side=0;side<2;side++)
		{
			int s = 2*side-1;
			Gaze(s,EyeL+side);
			Speculum(s,WingL+side);
			Paddle(s,FootL+side);
		}
	}

	private void Trunk()
	{
		// x = height, y = half breadth, z/w = stern and breast. The
		// almost level back bends up into the throat without a seam.
		Vector4[] contour =
		{
			new(-.271f,0,-.045f,-.045f), new(-.247f,.131f,-.291f,.192f),
			new(-.206f,.219f,-.427f,.351f), new(-.129f,.293f,-.532f,.487f),
			new(-.031f,.342f,-.626f,.561f), new(.056f,.353f,-.681f,.598f),
			new(.117f,.349f,-.696f,.603f), new(.187f,.316f,-.663f,.587f),
			new(.238f,.282f,-.577f,.559f), new(.268f,.263f,-.463f,.542f),
			new(.288f,.248f,-.276f,.531f), new(.305f,.219f,-.049f,.524f),
			new(.325f,.196f,.102f,.515f), new(.346f,.163f,.185f,.508f),
			new(.389f,.139f,.219f,.501f), new(.441f,.132f,.224f,.497f),
			new(.501f,.14f,.211f,.502f), new(.551f,.151f,.201f,.507f),
			new(.58f,0,.357f,.357f)
		};
		_m.Loft(50,contour.Length,(i,a) =>
		{
			var section = contour[i];
			float front = Cos(a);
			float neck = SmoothStep(.213f,.521f,section.X);
			float z = Lerp(section.Z,section.W,.5f+.5f*front);
			float y = section.X;
			if (_chick)
			{
				z = z*.801f-.041f*neck;
				y -= .134f*SmoothStep(.167f,.586f,y);
			}
			var point = new Vector3(section.Y*Sin(a),y,z);
			float patch = Cos(a*21+Sin(i*1.72f))*.5f+.5f;
			float stroke = .28f*Cos(a*13)+.18f*Cos(a*8);
			var back = _crown.Lerp(_chick?Warm:Hazel,.5f+stroke);
			float flecks = SmoothStep(.47f,.96f,patch)*SmoothStep(-.037f,.086f,y)*(1-neck);
			var breast = _fluff.Lerp(_cheek,.54f+.16f*stroke+.26f*neck);
			breast = breast.Lerp(_chick?Fawn:Hazel,flecks*(_chick?.16f:.49f));
			float dark = SmoothStep(-.33f,.51f,-front+.56f*(y-.247f)+.087f*stroke);
			var ink = breast.Lerp(back,dark*SmoothStep(-.07f,.255f,y));
			return new(point,ink,new Joint(Body,Face,neck));
		},2.4f);
		for (int i=-3;i<=3;i++)
		{
			float angle = i*.169f;
			var direction = new Basis(Vector3.Up,angle);
			Vector3 Tip(float reach, float height) => Rump + direction*new Vector3(0,height,-reach);
			float length = (_chick ? .19f : .394f) - .032f*Abs(i);
			_m.Lock(Tail,Tip(.004f,.054f),Tip(length*.56f,.034f),Tip(length,.163f-.014f*Abs(i)),
				.063f,.059f,Walnut,i%2==0?_fluff:Hazel,10);
		}
	}

	private void Mask()
	{
		int rows = _m.Distant ? 21 : 37;
		_m.Loft(54,rows,(i,a) =>
		{
			float h = (i/(rows-1f)-.5f)*Pi;
			float w = i==0 || i==rows-1 ? 0 : Cos(h);
			float y = Sin(h);
			float front = Cos(a);
			float round = 1+.08f*Exp(-Pow((y+.34f)*3.54f,2));
			Vector3 point = new Vector3(.227f*w*Sin(a)*round,.222f*y,.222f*w*front-.016f);
			float band = y+.197f*front-.151f;
			float streak = .046f*Sin(17*a+4*y)+.027f*Sin(46*a-4*y);
			float cap = SmoothStep(.306f,.43f,band+.15f*front+streak);
			float mask = (1-SmoothStep(.089f,.179f,Abs(band+streak*.62f))) *
				SmoothStep(-1,-.66f,front)*(1-SmoothStep(.89f,.998f,front));
			var ink = _cheek.Lerp(_fluff,SmoothStep(-.93f,.03f,y+streak));
			ink = ink.Lerp(_cheek,.83f*SmoothStep(.052f,.277f,band)).Lerp(_crown,cap);
			ink = ink.Lerp(_chick?Walnut:Warm,(.1f+.1f*Sin(31*a+y*4))*(.33f+.67f*cap));
			return new(_head+point*(_chick?1.157f:1),ink.Lerp(Walnut,mask),Face);
		},2.4f);
		int tufts = _chick ? 5 : 3;
		for (int i=0;i<tufts;i++)
		{
			float x = (i-(tufts-1)*.5f)*.048f;
			float height = (_chick?.259f:.222f) - x*x*2;
			_m.Lock(Face,_head+new Vector3(x,height-.063f,.077f),_head+new Vector3(x,height+.016f,-.038f),
				_head+new Vector3(x+.021f,height-.026f+.024f*Sin(i*3.86f),-.152f),
				.043f,.029f,_crown,_chick?Warm:Walnut,12);
		}
	}

	private void Gaze(int s,int joint)
	{
		// One curved iris follows the cheek instead of a stack of spheres.
		// The upper rim is darker and the pupil faces slightly forward.
		float k = _chick ? 1.235f : 1f;
		float[] radii = { .081f,.078f,.069f,.064f,.052f,.047f,.029f,0 };
		float[] depth = { -.003f,.019f,.027f,.032f,.037f,.039f,.043f,.044f };
		_m.Loft(30,radii.Length,(i,a) =>
		{
			float h = Cos(a);
			float center = SmoothStep(3,5,i);
			var iris = new Color("ec9832",.51f).Lerp(new Color("572624",.51f),SmoothStep(-.83f,.43f,h));
			var ink = i switch { 0 => Walnut, 3 or 4 => iris, _ => Soot };
			var p = new Vector3(Sin(a)*radii[i]-.006f*s*center,h*radii[i]*1.066f+.003f*center,depth[i]);
			return new(p*k,ink,joint);
		});
		_m.Oval(joint,new Vector3(-.017f,.027f,.043f)*k,new Vector3(.014f,.014f,.005f)*k,
			new Color("fffaf1",.71f),12,8);
		if (!_m.Distant)
			_m.Oval(joint,new Vector3(.018f,-.012f,.044f)*k,new Vector3(.006f,.006f,.003f)*k,
				new Color("ffd879",.55f),10,6);
	}

	private void Beak()
	{
		var hinge = Bill(_chick);
		float length = _chick?.188f:.283f;
		float width = _chick?.094f:.103f;
		float[] sizes = { 0,.82f,.86f,.807f,.88f,.983f,1,.92f,.713f,.362f,0 };
		for (int layer=0;layer<=1;layer++)
		{
			bool upper = layer == 0;
			_m.Loft(22,sizes.Length,(i,a) =>
			{
				float t = (float)i/(sizes.Length-1);
				float r = sizes[i];
				float height = upper ? .083f-.044f*SmoothStep(.11f,.66f,t) : .023f;
				float y = upper ? .014f-.039f*t : -.026f-.022f*t;
				var point = hinge + new Vector3(Sin(a)*width*r, y+height*Cos(a)*r, t*length*(upper?1:.964f));
				Color bill = new Color("bd5019").Lerp(new Color("ff9724"),SmoothStep(-1,.58f,Cos(a)));
				if (!upper) bill = bill.Lerp(Soot,.14f+.126f*Cos(a));
				bill = bill.Lerp(Soot,.88f*SmoothStep(.846f,.96f,t-.035f*Cos(a)));
				return new(upper?_head+point:point,bill,upper?Face:Jaw);
			});
		}
		for (int s=-1;s<=1;s+=2)
		{
			var dot = _head+hinge+new Vector3(.045f*s,.044f,length*.365f);
			_m.Oval(Face,dot,new(.012f,.009f,.023f),Soot,12,7,Basis.FromEuler(new(.166f,0,-s*.54f)));
		}
	}

	private void Speculum(int s,int joint)
	{
		float span = _chick?.624f:.942f;
		float[] bands = { 0,.046f,.11f,.19f,.29f,.38f,.46f,.48f,.513f,.54f,.684f,.713f,.749f,.78f,.891f,.96f,1 };
		_m.Loft(22,bands.Length,(i,a) =>
		{
			float u = bands[i];
			float f = Sqrt(Max(0,4*u*(1-u)));
			float x = .248f+.052f*Sin(u*Pi)-.129f*u*u;
			float top = Cos(a);
			float ridge = .145f+.058f*Pow(2*u-1,2);
			Vector3 point = new(s*(x+.094f*f*Sin(a)),ridge+(.202f-.116f*u)*f*top,.275f-span*u);
			float streak = .52f+.28f*Cos(a*13)+.18f*Cos(a*8);
			var colour = Walnut.Lerp(_chick?Hazel:Warm,streak);
			if (!_chick)
			{
				Color patch = (i switch
				{
					7 or 8 or 11 or 12 => Milk,
					9 or 10 => Teal.Lerp(new Color("3bd2be"),.44f*streak),
					_ => Walnut
				});
				float ribbon = SmoothStep(.41f,.475f,u)*(1-SmoothStep(.776f,.89f,u));
				colour = colour.Lerp(patch,ribbon*(1-SmoothStep(.47f,.947f,top)));
				colour = colour.Lerp(Milk,SmoothStep(.869f,.987f,u));
			}
			else
				colour = colour.Lerp(Gold,.65f*(1-SmoothStep(-.2f,.15f,top))+.25f*u);
			return new(point,colour,joint);
		});
		int feathers = _chick ? 3 : 6;
		for (int i=0;i<feathers;i++)
		{
			float u = i/(float)feathers;
			float y = .115f+.147f*u;
			float x = .34f+.017f*Sin(Pi*u)-.062f*u*u;
			float z = .245f-.359f*u;
			var frame = Basis.FromEuler(new(.186f-.5f*u,-s*.116f,-s*.34f));
			Vector3 center = new(s*x,y,z-.084f);
			_m.Oval(joint,center,new(.042f,.047f,.121f),Warm,12,8,frame,_fluff);
			_m.Oval(joint,center+new Vector3(s*.018f,.006f,.029f),new(.038f,.04f,.107f),_crown,11,7,frame,Hazel);
		}
	}

	private void Paddle(int s,int bone)
	{
		var web = new Color("dc591c");
		_m.Line(bone,new[] { new Vector3(0,.141f,-.044f), Vector3.Zero, new Vector3(0,-.045f,.059f) },
			new[] { .041f,.029f,.017f },web,7);
		_m.Oval(bone,new(0,-.049f,.117f),new(.077f,.021f,.103f),web,10,5,null,Fawn);
		for (int i=-1;i<=1;i++)
			_m.Lock(bone,new(0,-.032f,.016f),new(s*i*.036f,-.058f,.112f),new(s*i*.095f,-.058f,.232f-.031f*Abs(i)),
				.011f,.013f,web,Gold,6);
	}
}
