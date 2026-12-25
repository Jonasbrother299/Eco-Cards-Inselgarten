using Godot;
using static Godot.Mathf;

// An actual tunnel in the slope, under exposed oak roots. Local +Z points
// along the path. The apex and both banks are part of the same sheet.
internal static class HollowSculpt
{
	private static readonly Color Bark = new("522d20");
	private static readonly Color Lichen = new("718833");
	private static readonly Color Shade = new("30221c");

	public static void Build(CoatMesh m)
	{
		(float Z,float W,float H,string Color)[] arch =
		{
			(-3.04f,.005f,.018f,"100f14"),(-2.87f,.82f,1.29f,"160f13"),(-2f,1.055f,1.93f,"1d151a"),
			(-1.4f,1.14f,2.0f,"2d1d19"),(-.66f,1.14f,2.04f,"3a211c"),(-.22f,1.12f,2.06f,"422821"),
			(.004f,1.13f,2.08f,"5c3827"),(.14f,1.23f,2.26f,"85512c"),(.24f,1.58f,2.42f,"925235"),
			(.189f,1.82f,2.58f,"776330"),(.06f,2.24f,2.72f,"628229"),(-.43f,2.65f,2.75f,"516c26"),
			(-.94f,2.84f,2.67f,"486027"),(-1.45f,2.83f,2.53f,"51672d"),(-2.33f,2.56f,2.19f,"52622b"),
			(-3.02f,2.15f,1.94f,"395023"),(-3.56f,1.29f,.92f,"343d1c"),(-3.85f,.1f,.01f,"2d391b")
		};
		const int cols = 57;
		m.Sheet(cols,arch.Length,(r,i) =>
		{
			var (z,w,h,c) = arch[r];
			float a = Pi*(i/(float)(cols-1)-.5f);
			float flat = SmoothStep(5,12,r);
			float noise = .09f*Sin(4*a+.24f*r)+.051f*Sin(9*a-.42f*r)+.034f*Cos(15*a+.284f*r);
			float x = Sin(a)*w + noise*flat + .138f*Cos(a)*Sin(.4f*r);
			float y = -.155f + (h + noise)*Pow(Max(Cos(a),0),.78f + flat*.53f);
			z += noise + flat*(1-SmoothStep(13,17,r))*.68f*Sin(a)*Sin(a);
			Color color = new Color(c).Darkened(.107f+.091f*Sin(7*a+.22f*r));
			return new(new(x,y,z),color,0);
		});
		// Darken the threshold on the way in, with a gently scalloped edge.
		m.Sheet(17,9,(r,i) =>
		{
			float t = i/8f-1;
			float z = .17f-r*.44f+.15f*Sin(t*8);
			var color = new Color("1d1416").Lerp(new("70502b"),SmoothStep(-1,.22f,z));
			return new(new(t*1.164f,.055f+.013f*Sin(5*t)+.29f*(1-SmoothStep(-2.36f,-1.72f,z))-.19f*SmoothStep(.04f,.44f,z),z),color,0);
		});

		// A root grows across the lintel and forks on both sides.
		m.Line(0,new Vector3[] {new(-2.02f,-.2f,1.79f),new(-1.51f,.147f,1f),
			new(-1.29f,.49f,.676f),new(-1.25f,1.04f,.36f),new(-.91f,1.58f,.21f),
			new(-.38f,2.105f,.217f),new(.25f,2.13f,.209f),new(.894f,1.73f,.16f),
			new(1.233f,.991f,.319f),new(1.296f,.52f,.647f),new(1.66f,.11f,.923f),
			new(2.42f,-.18f,.76f)},new[] {.024f,.115f,.192f,.184f,.214f,.166f,.184f,.209f,.181f,.172f,.123f,.03f},
			new("713c25"),15);
		for (int s=-1; s<=1; s+=2)
		{
			Vector3 P(float x,float y,float z) => new(s*x,y,z);
			Vector3[] root = { P(.09f,2.49f,-.48f),P(.76f,2.31f,-.097f),P(1.29f,1.78f,.21f),
				P(1.54f,1.11f,.57f),P(1.93f,.73f,.93f),P(2.16f,.193f,1.18f),P(2.89f,-.09f,1.83f) };
			if (s == 1) root[2] += new Vector3(.052f,-.24f,.08f);
			m.Line(0,root,new[] {.467f,.322f,.29f,.211f,.19f,.104f,.019f},Bark,14);
			m.Line(0,new[] {root[3],P(1.47f,.88f,.7f),P(1.49f,.518f,1.13f),P(1.22f,.13f,1.56f),
				P(1.427f,.056f,2.02f), P(1.31f,-.07f,2.39f)},new[] {.096f,.128f,.102f,.063f,.045f,.004f},new("673824"),10);
			m.Line(0,new[] {root[2],P(1.728f,1.361f,.42f),P(2.03f,.973f,.28f),P(2.47f,.418f,.168f),
				P(3.13f,-.07f,.19f)},new[] {.14f,.131f,.118f,.093f,.028f},Shade,10);
		}

		// Trunk of the fallen oak. Uneven ridges follow the grain all the way
		// round the broken rim, including its darker hollow interior.
		(float Y, float Rad, float X, float Z, Color Ink)[] stump =
		{
			(2.066f,1.21f,-.37f,-1.08f,Shade),(2.249f,1.21f,-.53f,-.94f,Bark),
			(2.64f,.842f,-.61f,-.91f,Bark),(3.36f,.725f,-.67f,-.98f,new("6b452a")),
			(3.899f,.673f,-.74f,-1.03f,new("62361f")),(4.14f,.682f,-.76f,-1.02f,new("7b512b")),
			(4.167f,.593f,-.76f,-1.02f,new("ac7746")),(4.115f,.443f,-.76f,-1.02f,new("76452d")),
			(3.497f,.436f,-.689f,-1f,Shade),(3.021f,0,-.653f,-.98f,Shade)
		};
		m.Loft(50,stump.Length,(i,a) =>
		{
			var (y,r,x,z,c) = stump[i];
			float ridge = .058f*Sin(a*11+.45f*i)+.055f*Sin(6*a-.286f*i)+.037f*Sin(23*a);
			r *= 1 + ridge;
			y += SmoothStep(3,5,i)*(.23f*Cos(2*a)+.17f*Sin(5*a)+.25f*Sin(13*a));
			return new(new(x+r*Sin(a),y,z+r*Cos(a)),c.Darkened(Clamp(.12f-2*ridge,0,.4f)),0);
		});
		for (int i=0;i<39;i++)
		{
			float a = (i*.387f)%2.94f-1.47f;
			float r = .157f+.127f*Cos(i*2.7f);
			m.Oval(0,new(Sin(a)*1.99f,.09f+2.35f*Pow(Cos(a),1.57f),.32f+.4f*Sin(a)*Sin(a)),
				new Vector3(.336f+r,.178f+r,.253f+r*.22f), new("3b4522"),11,7,new Basis(Vector3.Back,-a),Lichen);
		}
	}
}
