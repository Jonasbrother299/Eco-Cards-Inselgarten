using Godot;
using static Godot.Mathf;
using static ButterflyRig;

// Both sides of the wings are painted. Separate hindwings slide under the
// forewings and carry the tails, sapphire crescents and red eyespots.
internal static class ButterflySculpt
{
	private static readonly Color Ink = new("201827",.17f);
	private static readonly Color Black = new("332435",.25f);
	private static readonly Color Lemon = new("ffde74",.52f);
	private static readonly Color Ochre = new("f18d23",.52f);
	private static readonly Color Blue = new("46b2cc",.64f);

	public static void Build(CoatMesh m)
	{
		m.Loft(16,23,(r,a) =>
		{
			float t = r/22f;
			float w = Sqrt(Max(0,1-Pow(2*t-1,2))) * (.025f+.022f*SmoothStep(.21f,.92f,t));
			Color ink = Abs(Cos(a))<.43f || (r%2==0 && t<.58f) ? Ochre : Ink;
			return new(new(w*Sin(a),w*Cos(a),t*.456f-.26f),ink,Body);
		});
		m.Oval(Body,new(0,.014f,.197f),new(.052f,.051f,.059f),Ink,14,9);
		for (int side=0;side<2;side++)
		{
			int s = side*2-1;
			Fore(m,side);
			Hind(m,side);
			m.Oval(Body,new(s*.035f,.023f,.225f),new(.024f,.03f,.031f),Black,11,8);
			m.Oval(Body,new(s*.041f,.043f,.246f),Vector3.One*.0084f,new("fff7de",.58f),8,5);
			Vector3 tip = new(s*.114f,.123f,.467f);
			m.Line(Antenna+side,new[] {new Vector3(s*.014f,.053f,.206f),new Vector3(s*.034f,.133f,.307f),
				new Vector3(s*.076f,.153f,.406f),tip},new[] {.0065f,.0057f,.005f,.008f},Ink,6);
			m.Oval(Antenna+side,tip,new(.011f,.011f,.023f),Ink,9,7);
			for (int i=0;i<3;i++)
				m.Line(Body,new Vector3[] {new(.019f*s,-.013f,.064f-i*.043f),
					new(.068f*s,-.055f,.117f-.085f*i),new(.092f*s,-.099f,.148f-.139f*i)},
					new[] {.006f,.005f,.003f},Ink,5);
		}
	}

	private static void Fore(CoatMesh m,int side)
	{
		Vector2[] edge = {new(.033f,.121f),new(.205f,.277f),new(.407f,.446f),new(.641f,.544f),
			new(.738f,.519f),new(.711f,.376f),new(.633f,.213f),new(.526f,.083f),
			new(.389f,-.024f),new(.236f,-.067f),new(.044f,-.058f)};
		Wing(m,side,edge,false);
	}

	private static void Hind(CoatMesh m,int side)
	{
		Vector2[] edge = {new(.039f,.026f),new(.314f,.117f),new(.479f,.054f),new(.54f,-.074f),
			new(.508f,-.158f),new(.465f,-.235f),new(.412f,-.289f),new(.353f,-.311f),
			new(.268f,-.369f),new(.185f,-.361f),new(.086f,-.283f),new(.039f,-.125f)};
		Wing(m,side,edge,true);
	}

	private static void Wing(CoatMesh m,int side,Vector2[] edge,bool back)
	{
		int s = side*2-1;
		int slices = m.Distant?4:8, cols=(edge.Length-1)*slices+1;
		int rows = m.Distant ? 13 : 25;
		CoatMesh.Point Sample(int i,int j)
		{
			int n = Min(edge.Length-2,j/slices);
			float f = j/(float)slices-n;
			float r = i/(float)(rows-1);
			Vector2 border = edge[n].CubicInterpolate(edge[n+1],edge[Max(0,n-1)],edge[Min(n+2,edge.Length-1)],f);
			Vector2 p = new Vector2(.022f,.036f).Lerp(border,r);
			if (back)
			{
				float tail = Pow(Max(0,1-Abs(n+f-6)*1.75f),2)*SmoothStep(.81f,1,r);
				p += new Vector2(.087f,-.221f)*tail;
			}
			float vein = Min(f,1-f);
			float flank = SmoothStep(.09f,.48f,vein);
			float scallop = .016f*flank*SmoothStep(.74f,1,r);
			float h = (back?-.023f:.012f)+.041f*Sin(r*Pi)+scallop-.072f*r*r*(back?.86f:1);
			float band = r+.067f*(1-flank);
			Color color = (back?Ochre:Lemon).Lerp(back?Lemon:Ochre,r);
			if (r<.084f || vein<.065f || band>.715f || n==0)
				color = Ink;
			if (band>.753f && band<.916f && vein>.149f)
				color = back?Blue:Lemon;
			if (back && n>=7 && n<=8 && band>.60f && band<.804f && vein>.172f)
				color = new("ed5426",.63f);
			if (!back && (n==3 || n==5 || n==7) && (r>.47f && r<.563f) && vein>.105f)
				color = Black;
			if (r==1 && vein>.126f)
				color = back && n==6?Ink:Lemon;
			var joint = back ? new CoatMesh.Joint(Hindwing+side) :
				new CoatMesh.Joint(Forewing+side,Tip+side,SmoothStep(.244f,.538f,p.X));
			return new(new(s*p.X,h,p.Y),color,joint);
		}

		// Single membrane with a two-sided material. Both sides use one
		// skin and exactly the same markings, down to the trailing edge.
		m.Sheet(cols,rows,Sample);
	}
}
