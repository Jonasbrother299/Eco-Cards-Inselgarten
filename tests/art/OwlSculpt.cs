using Godot;
using static Godot.Mathf;
using static OwlRig;
using Joint = CoatMesh.Joint;

internal static class OwlSculpt
{
	private static readonly Color Umber = new("5e3428");
	private static readonly Color Bark = new("80472d");
	private static readonly Color Cinnamon = new("af6838");
	private static readonly Color Straw = new("e4b676");
	private static readonly Color Ivory = new("fff1cb");
	private static readonly Color Ink = new("241625",.12f);
	private static readonly Color Gold = new("ec9b34",.58f);

	public static void Build(CoatMesh m)
	{
		m.Loft(44,17,(r,a) =>
		{
			float v = r/8f-1;
			float k = Sqrt(Max(0,1-v*v));
			Color back = Umber.Lerp(Cinnamon,.5f+.31f*Sin(13*a)+.14f*Sin(32*a));
			float belly = SmoothStep(.27f,.52f,Cos(a)-.19f*v);
			return new(new(.344f*k*Sin(a),v*.434f,.302f*k*Cos(a)),back.Lerp(
				Straw.Lerp(Ivory,.69f+.17f*Cos(a*13+r*.94f)),belly),Breast);
		});
		for (int r=0;r<4;r++)
			for (int i=-2;i<=2;i++)
			{
				float a = i*.307f+((r%2)-.5f)*.159f;
				float y = -.174f+.102f*r;
				float k = Sqrt(1-y*y/.189f);
				Vector3 center = new(.344f*k*Sin(a),y,.302f*k*Cos(a));
				var up = Vector3.Up;
				var outwards = new Vector3(Sin(a),y*1.7f,Cos(a));
				m.Lock(Breast,center+up*.062f-outwards*.028f,center+outwards*.008f,
					center-up*.078f-outwards*.017f,.045f,.021f,Straw,Ivory,9);
				m.Lock(Breast,center+up*.068f-outwards*.007f,center+outwards*.037f,
					center-up*.053f+outwards*.019f,.014f,.009f,Cinnamon,Bark,8);
			}
		m.Oval(Face,new(0,.016f,-.015f),new(.428f,.361f,.318f),Umber,36,22,null,Cinnamon);
		for (int i=-4;i<=4;i++)
		{
			float a = i*.156f;
			var frame = new Basis(Vector3.Up,a);
			m.Oval(Fan,frame*new Vector3(0,0,-.262f),new(.079f,.039f,.192f),Umber,9,7,frame,Cinnamon);
			m.Oval(Fan,frame*new Vector3(0,.011f,-.374f),new(.056f,.032f,.033f),Straw,9,7,frame);
		}

		for (int side=0;side<2;side++)
		{
			int s = side*2-1;
			Wing(m,s,side);
			var center = new Vector3(s*.163f,-.005f,.207f);
			var turn = Basis.FromEuler(new(0,s*.138f,-s*.104f));
			m.Oval(Face,center,new(.224f,.255f,.09f),Umber,27,17,turn,Cinnamon);
			m.Oval(Face,center+turn*new Vector3(0,0,.043f),new(.207f,.229f,.08f),Straw,28,18,turn,Ivory);
			// A sweep around the eye, tapering away from the beak.
			Vector3 P(float x,float y,float z) => new(s*x,y,z);
			m.Lock(Face,P(.016f,.038f,.308f),P(.129f,.228f,.371f),P(.361f,.163f,.195f),
				.036f,.029f,new("efd7b0"),Ivory,16);
			m.Lock(Face,P(.026f,.095f,.296f),P(.161f,.267f,.29f),P(.354f,.163f,.147f),
				.024f,.041f,Bark,Cinnamon,12);
			for (int i=0;i<3;i++)
			{
				float x = .044f+i*.052f;
				float y = .239f+.021f*i;
				float z = .301f*Sqrt(1-x*x/.182f-(y-.016f)*(y-.016f)/.124f)-.017f;
				m.Lock(Face,P(x-.018f,y+.051f,z-.083f),P(x,y,z+.035f),
					P(x+.006f,y-.046f,z+.036f),.016f,.015f,Cinnamon,Straw,9);
			}
			int iris = IrisL+side;
			var eye = Eye(s);
			m.Oval(iris,new(0,0,.014f),new(.118f,.126f,.043f),Ink,24,16);
			m.Oval(iris,new(0,0,.032f),new(.105f,.111f,.041f),new("feb349",.52f),24,16,null,new("5f2e21",.43f));
			m.Oval(iris,new(-s*.008f,.002f,.044f),new(.077f,.084f,.038f),Ink,22,17);
			m.Oval(iris,new(-.031f,.033f,.077f),new(.022f,.022f,.008f),new("fff8e9",.68f),12,8);
			m.Oval(iris,new(.016f,-.022f,.078f),new(.009f,.009f,.005f),new("ffecc7",.61f),10,7);
			m.Line(Face,new[] {eye+new Vector3(-s*.114f,0,.018f),eye+new Vector3(0,.024f,.025f),
				eye+new Vector3(s*.121f,.01f,-.002f)},new[] {0,.014f,0},Ink);
			m.Oval(Feet,new(s*.136f,.076f,-.038f),new(.081f,.121f,.079f),Straw,14,9,null,Cinnamon);
			for (int j=-1;j<2;j++)
			{
				var toe = new Vector3(s*.135f+j*.047f,0,0);
				m.Line(Feet,new[] {toe+new Vector3(0,.032f,-.064f),toe+new Vector3(0,.04f,.048f),
					toe+new Vector3(0,.013f,.094f),toe+new Vector3(0,-.036f,.127f)},new[] {.022f,.025f,.022f,.015f},Gold);
				m.Line(Feet,new[] {toe+new Vector3(0,-.028f,.12f),toe+new Vector3(0,-.06f,.132f),
					toe+new Vector3(0,-.082f,.112f)},new[] {.016f,.013f,0},Ink);
			}
		}

		m.Lock(Face,new(0,-.019f,.339f),new(0,-.071f,.435f),new(0,-.19f,.368f),.054f,.055f,Gold,new("bc5328"),16);
	}

	private static void Wing(CoatMesh m,int s,int side)
	{
		int arm = ArmL+side, wrist = WristL+side;
		m.Oval(arm,new(s*.202f,0,-.006f),new(.312f,.096f,.218f),Umber,18,12,null,Cinnamon);
		for (int k=0;k<2;k++)
			for (int j=-1;j<2;j++)
			{
				float z = .102f*(j-k*.32f);
				var center = new Vector3(s*(.19f+.119f*k),.079f*(1-.46f*Abs(j)),z);
				m.Oval(arm,center,new(.11f,.039f,.069f),Umber,12,8,null,k==0?Cinnamon:Bark);
				m.Oval(arm,center+new Vector3(s*.056f,.032f,0),new(.015f,.009f,.038f),Straw,9,5);
			}
		for (int i=0;i<11;i++)
		{
			float t = i*.1f;
			var center = new Vector3(s*(.087f+.571f*t),-.023f,.029f+.057f*Sin(t*Pi));
			var end = new Vector3(s*(.335f+.951f*t),-.108f*Pow(t,3),-.428f+.599f*Pow(t,3));
			var axis = end-center;
			float yaw = Atan2(axis.X,axis.Z);
			var frame = new Basis(Vector3.Up,yaw);
			Joint bone = new(arm,wrist,SmoothStep(.215f,.516f,t));
			m.Loft(10,11,(i,a) =>
			{
				float u = i/10f;
				float width = Sqrt(Max(0,1-Pow(2*u-1,2)));
				var pt = center+axis*u + frame*new Vector3(Sin(a)*.078f*width,Cos(a)*.025f*width-i*.0005f,0);
				pt.Y += .045f*Sin(Pi*u)-.007f*t;
				Color color = i switch { 3 or 6 => Cinnamon, 4 or 7 => Straw, 9 => Bark, _ => Umber };
				return new(pt,color,bone);
			});
			m.Oval(bone,center+new Vector3(s*.056f,.033f,-.087f),new(.061f,.061f,.178f),
				Bark,10,7,new Basis(Vector3.Up,-s*.65f),i%2==0?Straw:Cinnamon);
		}
	}
}
