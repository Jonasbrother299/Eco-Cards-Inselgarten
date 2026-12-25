using Godot;
using static Godot.Mathf;

internal static class TrailProps
{
	private static readonly Color Bark = new("ded4b3");
	private static readonly Color Char = new("574439");
	private static readonly Color Sage = new("49814c");
	private static readonly Color Gold = new("ffd562");
	private static readonly Color Petal = new("fff1cb");
	private static readonly Color Rose = new("ea7273");

	public static void Build(WildlifeTrail trail, Chapter chapter)
	{
		if (chapter == Chapter.Duck)
		{
			RiverGarden.Marsh(trail);
			return;
		}
		using var mesh = new Carving();
		if (chapter == Chapter.Fox)
			Woodland(mesh,new(0,trail.Floor(trail.Den),trail.Den));
		else if (chapter == Chapter.Owl)
		{
			Birch(mesh,trail.Perch);
			Roost(mesh,trail.Roost);
		}
		else
		{
			Cluster(mesh,trail.ForestFlower,false);
			Cluster(mesh,trail.Flower,true);
		}
		string name = chapter switch { Chapter.Fox => "Farn", Chapter.Owl => "Birkenast", _ => "Uferblüten" };
		if (chapter == Chapter.Owl)
		{
			var birch = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/roost.gdshader") };
			birch.SetShaderParameter("brush",GD.Load<Texture2D>("res://shaders/leaves/windnoise.tres"));
			mesh.Finish(trail.Frame,name,birch);
			return;
		}
		mesh.Finish(trail.Frame,name,new StandardMaterial3D
		{
			VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, AlbedoColor = new("cab9b2"),
			Roughness = .88f, CullMode = BaseMaterial3D.CullModeEnum.Disabled
		});
	}

	private static void Woodland(Carving m, Vector3 origin)
	{
		// Sunlit hart's-tongue ferns by the entrance and a few fine runners
		// of ivy. Shorten the central runners to leave the ears clear.
		for (int i=0;i<14;i++)
		{
			float a = (i-6.5f)*.177f+.072f*Sin(i*13.4f);
			var root = origin + new Vector3(1.934f*Sin(a),.051f+2.48f*Pow(Cos(a),1.46f),.482f+.405f*Sin(a)*Sin(a));
			float length = (.48f+.291f*Sin(i*2.4f))*Lerp(.435f,1,SmoothStep(.15f,.7f,Abs(a)));
			var prev = root;
			for (int k=1; k<=7; k++)
			{
				float t = k/7f;
				var point = root+new Vector3(.058f*Sin(t*Tau+i)-t*.14f*Sin(a),-t*length,.15f*Sin(t*2.39f));
				m.Stem(prev,point,.009f,.006f,Char,4);
				float sign = k%2==0?1:-1;
				var tip = point+new Vector3(sign*(.139f-.058f*t),-.096f,.067f);
				Leaf(m,point,tip,.074f-.024f*t,i+k);
				prev = point;
			}
		}

		for (int j=0; j<6; j++)
		{
			int s = j%2==0?1:-1;
			var centre = origin+new Vector3(s*(1.07f+.225f*Cos(j*3.712f)),.009f,.689f+.574f*j);
			for (int k=0; k<6; k++)
			{
				var dir = new Vector3(Cos(2.4f*k+j),0,Sin(2.4f*k+j));
				float scale = .416f+.198f*Sin(k*7.7f+j*.457f);
				Vector3 Along(float t) => centre + scale*(dir*t*t + Vector3.Up*(1.86f*t-1.42f*t*t));
				for (int l=1; l<=6; l++)
				{
					float t = l/6f;
					var p = Along(t);
					m.Stem(Along(t-1/6f),p,.008f,.006f,Sage,3);
					var half = dir.Cross(Vector3.Up)*scale*(1.2f-t)*.34f;
					var ahead = (Along(t+.1f)-p)*.71f;
					m.Face(p+ahead,p+half+ahead,p-ahead,Sage.Lerp(new("b6ca43"),t*.68f),Vector3.Up);
					m.Face(p+ahead,p-half+ahead,p-ahead,Sage.Lerp(new("c8de58"),t*.53f),Vector3.Up);
				}
			}
		}
	}

	private static void Roost(Carving m, Vector3 perch)
	{
		Vector3 P(float x,float y,float z) => perch + new Vector3(x,y,z);
		m.Sweep(new[] {P(-1.61f,-.574f,-1.23f), P(-1.414f,-.55f,-1.04f),
			P(-1.025f,-.346f,-.757f), P(-.815f,-.326f,-.534f), P(-.534f,-.167f,-.257f),
			P(-.352f,-.143f,-.02f), P(-.153f,-.132f,.005f), P(.183f,-.123f,0),
			P(.345f,-.142f,.018f), P(.644f,-.094f,.083f), P(.828f,.011f,.027f),
			P(1.12f,.075f,.096f), P(1.28f,.217f,.083f)},
			new[] {.192f,.17f,.169f,.141f,.144f,.137f,.13f,.117f,.114f,.092f,.062f,.035f,.017f},
			new[] {Char,Bark,Bark,Bark,Char,Bark,Bark,Bark,Bark,Bark,Char,Bark}, 12);
		m.Sweep(new[] {P(-.794f,-.335f,-.542f), P(-.854f,-.19f,-.391f),
			P(-1.03f,.056f,-.22f), P(-1.08f,.167f,-.171f), P(-1.23f,.351f,-.149f)},
			new[] {.075f,.061f,.047f,.035f,.01f}, new[] {Bark,Bark,Char,Bark},9);
		for (int i=0; i<5; i++)
		{
			bool left = i < 2;
			var stem = left ? P(-1.01f,.038f,-.226f) : P(.827f,.018f,.062f);
			Vector3 end = stem + new Vector3((left?-1:1)*(.13f+.083f*i),
				.4f*Cos(2.49f*i)+.1f, .29f*Sin(3.38f*i));
			Spray(m,stem,end, i);
		}
	}

	private static void Spray(Carving m, Vector3 stem, Vector3 end, int phase)
	{
		m.Stem(stem,end,.021f,.005f,Char);
		for (int k=0;k<8;k++)
		{
			int s = k%2==0?1:-1;
			Vector3 root = stem.Lerp(end,.19f+k*.113f);
			var tip = root + new Vector3(s*(.161f+.051f*Cos(k+phase)),
				.173f*Sin(k*.76f+phase)+.093f, .134f*Cos(2.6f*k+phase));
			Leaf(m,root,tip,.084f-.024f*Sin(k+phase),phase+k);
		}
	}

	private static void Birch(Carving m,Vector3 perch)
	{
		Vector3 P(float x,float y,float z) => perch + new Vector3(x,y,z);
		// Round the bend down to the bank. Alternate warm and pale bands
		// where thin sections of bark lift from the branch.
		var honey = Bark.Lerp(new("b28350"),.31f);
		m.Sweep(new[] { P(-.574f,-1.23f,.488f),P(-.435f,-.686f,.251f),P(-.526f,-.382f,.066f),
			P(-.502f,-.26f,.046f),P(-.431f,-.166f,.016f),P(-.294f,-.126f,.007f),
			P(-.208f,-.123f,0),P(-.05f,-.11f,0),P(.119f,-.116f,0),P(.246f,-.127f,-.009f),
			P(.438f,-.115f,-.028f),P(.556f,-.089f,-.06f),P(.655f,-.056f,-.119f),
			P(.686f,-.035f,-.164f),P(.713f,.017f,-.191f) },
			new[] {.156f,.138f,.131f,.146f,.136f,.12f,.117f,.111f,.12f,.109f,.104f,.084f,.059f,.044f,.017f},
			new[] {Char,Bark,Bark,honey,Bark,honey,Bark,Bark,honey,Bark,honey,Bark,Bark,Char},14);
		m.Sweep(new[] {P(-.495f,-.311f,0),P(-.733f,-.194f,-.039f),P(-.864f,.126f,-.123f),
			P(-.891f,.31f,-.136f)},new[] {.067f,.054f,.034f,.008f},new[] {Bark,Bark,Char},9);
		for (int i=0;i<28;i++)
		{
			float x = -.406f+.036f*i+.017f*Cos(2.34f*i);
			float span = .027f+.014f*Sin(i*3.436f);
			float w = .014f*(1+.62f*Sin(i*5.973f));
			float a = i*1.691f;
			var centre = P(x,-.12f,-.068f*Max(x,0));
			Vector3 B(float t) => centre + new Vector3(0,Sin(t),Cos(t))*(.122f-.044f*Max(x,0));
			Color tint = i%3==1?Char:Char.Lightened(.134f);
			m.Quad(B(a-span*16),B(a)+Vector3.Right*w,B(a+span*17),B(a)-Vector3.Right*w,tint,Vector3.Up);
			m.Face(B(a+.15f),B(a+.13f)+Vector3.Right*w*1.68f,B(a+.08f)+Vector3.Right*w,tint,Vector3.Up);
		}
		for (int j=0;j<2;j++)
		{
			var stem = j==0?P(-.859f,.09f,-.12f):P(.596f,-.085f,-.087f);
			var tip = stem+new Vector3(j==0?-.218f:.244f,.317f,-.002f);
			Spray(m,stem,tip,j);
			var shoot = stem.Lerp(tip,.56f);
			Spray(m,shoot,shoot + new Vector3(j==0?-.324f:.281f,-.156f,.029f),3-j);
		}
	}

	private static void Leaf(Carving mesh,Vector3 a,Vector3 b,float width,int variation=0)
	{
		var normal = new Vector3(0,.71f,.71f);
		var side = (b-a).Cross(normal).Normalized()*width;
		Color ink = Sage.Lerp(new("89b23b"),.38f+.33f*Sin(variation*1.9f+12*a.X));
		var centre = a.Lerp(b,.34f)+normal*width*.46f;
		var tip = a.Lerp(b,.76f)+normal*width*.17f;
		for (int s=-1; s<=1; s+=2)
		{
			var one = a.Lerp(b,.29f)+s*side;
			var two = a.Lerp(b,.64f)+s*side*.69f;
			Color leaf = s<0?ink.Darkened(.13f):ink;
			mesh.Face(a,one,centre,leaf,normal);
			mesh.Quad(centre,one,two,tip,leaf.Lightened(.042f),normal);
			mesh.Face(tip,two,b,leaf.Lightened(.136f),normal);
		}
		mesh.Face(a,centre+side*.067f,b,new("a4bf50"),normal);
	}

	private static void Cluster(Carving m,Vector3 perch,bool rail)
	{
		var flower = perch-Vector3.Up*.144f;
		var basePoint = perch+(rail?new Vector3(.29f,-1.14f,.37f):new Vector3(.11f,-.78f,-.27f));
		for (int i=0;i<7;i++)
		{
			float a = i*Tau/6+.19f;
			var lean = new Vector3(Cos(a),0,Sin(a));
			Vector3 heart = i==0?flower:flower + lean*(.41f+.093f*Sin(6.1f*i))-Vector3.Up*(.11f+i*.052f);
			Vector3 bend = basePoint.Lerp(heart,.65f)+lean*.119f;
			m.Sweep(new[] {basePoint,bend,heart},new[] {.023f,.019f,.012f},new[] {Sage,Sage},7);
			Leaf(m,bend,bend+lean*.284f+Vector3.Up*.066f,.077f);
			var right = lean.Cross(Vector3.Up);
			Leaf(m,bend+Vector3.Up*.072f,bend+right*.221f+Vector3.Up*.26f,.059f);
			float scale = i==0?1:.62f+i%3*.079f;
			for (int p=0;p<14;p++)
			{
				float angle = p*Tau/14;
				var axis = new Vector3(Cos(angle),0,Sin(angle));
				var size = new Vector3(.069f,.027f,.152f)*scale;
				var width = axis.Cross(Vector3.Up)*size.X;
				var tip = heart+axis*(size.Z*1.94f)+Vector3.Up*(p%2==0?.068f:.048f)*scale;
				var mid = heart.Lerp(tip,.62f)-Vector3.Up*.041f*scale;
				var rim = heart.Lerp(tip,.875f);
				var ink = i%3==0?Petal:Rose;
				m.Quad(heart,mid+width,mid,mid-width,ink,Vector3.Up);
				m.Quad(mid,mid+width,rim+width*.59f,tip,ink,Vector3.Up);
				m.Quad(mid,tip,rim-width*.59f,mid-width,ink.Lightened(.082f),Vector3.Up);
			}
			m.Oval(heart+Vector3.Up*.025f,new Vector3(.109f,.066f,.109f)*scale,Gold,12,8);
			if (i!=0) continue;
			for (int k=0;k<24;k++)
			{
				float angle = k*2.39f, r = Sqrt(k/24f)*.117f;
				m.Oval(heart+new Vector3(r*Cos(angle),.091f-r*r*3.1f,r*Sin(angle)),
					Vector3.One*.012f, k%2==0?Petal:new("ff8b23"),6,4);
			}
		}
	}
}
