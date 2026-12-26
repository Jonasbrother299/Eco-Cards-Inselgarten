using Godot;
using static Godot.Mathf;

// Non-interactive shoreline, built in a single mesh. Stay outside the stone
// rim and leave the stream below the footbridge open.
internal static class RiverGarden
{
	private static readonly Color Green = new("578c49");
	private static readonly Color Bud = new("92b458");
	private static readonly Color Stem = new("547338");

	public static void Plant(BoardManager board, Chapter chapter,bool gardening=false)
	{
		using var mesh = new Carving();
		using var random = new RandomNumberGenerator { Seed = 9961 };
		float scale = board.HexSize / 1.25f;
		float[] angles = { 1, 26, 63, 109, 136, 166, 198, 225, 251, 286, 314, 329 };
		if (chapter == Chapter.Duck) angles[0] = 12; // Keep a lane beside the bridge.
		for (int i = 0; i < angles.Length; i++)
		{
			float angle = DegToRad(angles[i]);
			float distance = (i % 3 == 0 ? 10.65f : 11.84f) + random.RandfRange(-.21f, .52f);
			Vector3 radial = new(Cos(angle), 0, Sin(angle));
			Vector3 center = radial * distance;
			Vector3 tangent = radial.Cross(Vector3.Up);
			int count = random.RandiRange(3, 5);
			for (int j = 0; j < count; j++)
			{
				Vector3 point = center + tangent * ((j - 1) * .81f) + radial * (j % 2 == 0 ? -.44f : .52f);
				point += Vector3.Up * (.009f * j);
				float radius = j == 1 ? .64f : random.RandfRange(.31f, .56f);
				if (gardening)
				{
					// All vertices of the same leaf carry the same mask.
					// The finished mesh is scaled with the island at the end.
					int mask=GardenShore.Under(point,1.25f,radius);
					int spans=GardenShore.Under(point,1.25f,radius,true);
					mesh.SetTag(new(mask&4095,mask>>12),new(spans&4095,spans>>12));
				}
				Pad(mesh, point, radius, angle + j * 2.4f, i + j);
				bool bloom = chapter == Chapter.Butterfly && (j == 1 || (j == 2 && i % 2 == 0));
				if (bloom || (chapter == Chapter.Duck && j == 1 && i % 2 == 0) || (chapter == Chapter.Owl && j == 1 && i % 3 != 0) ||
					(chapter == Chapter.Fox && j == 1 && i % 4 == 0))
					Lily(mesh, point + Vector3.Up * .07f, radius, chapter == Chapter.Owl ? new("bfb8ff") :
						chapter is Chapter.Fox or Chapter.Duck ? new Color("fff3d4") : i % 2 == 0 ? new Color("f37c9b") : new Color("f9dcac"));
			}
			if ((chapter == Chapter.Fox || (chapter == Chapter.Duck && i != 0)) && i % 3 != 1)
				Reeds(mesh, center - radial * .93f, tangent, random);
		}
		var garden = mesh.Finish(board, "Ufergarten", RiverMaterial());
		garden.Scale = Vector3.One * scale;
		garden.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
	}

	private static ShaderMaterial RiverMaterial()
	{
		var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/river_garden.gdshader") };
		material.SetShaderParameter("brush",GD.Load<Texture2D>("res://shaders/leaves/windnoise.tres"));
		return material;
	}

	public static void Marsh(WildlifeTrail trail)
	{
		using var mesh = new Carving();
		using var random = new RandomNumberGenerator { Seed = 13018 };
		Reeds(mesh, new(1.83f,0,-2.935f),Vector3.Right,random);
		Reeds(mesh, new(3.18f,0,-2.57f),Vector3.Right,random);
		Reeds(mesh, new(4.31f,0,-2.16f),Vector3.Right,random);
		Reeds(mesh, new(1.27f,0,trail.Span+.247f),Vector3.Right,random);
		for (int i=0;i<5;i++)
		{
			var point = new Vector3(4.39f+.548f*Sin(i*2.45f),.009f*i,-1.92f+.513f*i);
			Pad(mesh,point,.375f+i*.025f,i*1.824f,i);
			if (i%2==0) Lily(mesh,point+Vector3.Up*.058f,.467f,new Color("fff7d9"));
		}
		var marsh = mesh.Finish(trail.Frame,"Schilfgürtel",RiverMaterial());
		marsh.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
	}

	private static void Pad(Carving mesh, Vector3 center, float radius, float angle, int variation)
	{
		Color leaf = Green.Lerp(Bud, (variation % 4) * .23f);
		Vector3 Rim(int i)
		{
			float a = angle + (Tau - .47f) * i / 22;
			return center + new Vector3(Cos(a), .08f + .035f * Sin(3 * a), Sin(a) * .9f) *
				(radius * (1+.025f*Sin(7*a+variation)));
		}
		Vector3 hub = center + Vector3.Up*(radius*.036f);
		for (int i = 0; i < 22; i++)
		{
			Vector3 a = Rim(i), b = Rim(i+1);
			Vector3 c = hub.Lerp(a,.81f), d = hub.Lerp(b,.81f);
			Color paint = leaf.Lightened(.031f+.027f*Sin(i+variation));
			mesh.Face(hub, c, d, paint, Vector3.Up);
			mesh.Quad(c,a,b,d,paint.Lerp(Bud,.33f).Lightened(.048f),Vector3.Up);
			if (i%2 == 0)
			{
				Vector3 ridge = (a-center).Cross(Vector3.Up)*.021f;
				mesh.Face(hub+Vector3.Up*.005f+ridge,hub+Vector3.Up*.005f-ridge,
					c+Vector3.Up*.004f,paint.Lightened(.155f),Vector3.Up);
			}
		}
	}

	private static void Lily(Carving mesh, Vector3 center, float radius, Color petals)
	{
		for (int i = 0; i < 14; i++)
		{
			float angle = i * Pi / 7;
			bool inner = i % 2 == 1;
			Vector3 direction = new(Cos(angle), 0, Sin(angle));
			Vector3 width = direction.Cross(Vector3.Up) * radius * (inner ? .13f : .2f);
			Vector3 tip = center + (direction * (inner ? .37f : .67f) + Vector3.Up * (inner ? .52f : .35f)) * radius;
			Vector3 mid = center.Lerp(tip, .54f) - Vector3.Up * .04f;
			Color paint = inner ? petals.Lerp(new Color("fff3dc"), .6f) : petals;
			var hollow = mid-Vector3.Up*(radius*.052f);
			var edge = mid.Lerp(tip,.54f)+Vector3.Up*(radius*.023f);
			for (int s=-1; s<=1; s+=2)
			{
				var side = width*s;
				mesh.Face(center,mid+side,hollow,paint.Lerp(new Color("ec9343"),.19f),Vector3.Up);
				mesh.Quad(hollow,mid+side,edge+side*.65f,tip,paint.Lightened(s==-1?.12f:0),Vector3.Up);
			}
		}
		mesh.Oval(center + Vector3.Up * .13f, new Vector3(.21f, .17f, .21f) * radius, new("ffbc39"), 8, 4);
	}

	private static void Reeds(Carving mesh, Vector3 center, Vector3 tangent, RandomNumberGenerator random)
	{
		for (int i = 0; i < 13; i++)
		{
			Vector3 foot = center + tangent * random.RandfRange(-.5f, .5f) - Vector3.Up * .15f;
			Vector3 bend = tangent.Rotated(Vector3.Up, i * 2.4f);
			float height = random.RandfRange(.41f, .85f);
			if (i % 5 == 0)
			{
				var axis = (Vector3.Up + bend * .127f).Normalized();
				Vector3 top = foot + axis * (height + .523f);
				var head = top - axis*.309f;
				mesh.Stem(foot, head, .021f,.014f,Stem,6);
				var brown = new Color("915331");
				mesh.Sweep(new[] { head-axis*.029f, head, head+axis*.05f, top-axis*.054f, top, top+axis*.028f },
					new[] {.013f,.047f,.06f,.056f,.044f,.009f},
					new[] { new Color("674430"),brown,brown,new("aa6640"),new("b97b48") },9);
				mesh.Stem(top,top+axis*.141f,.012f,.004f,new("cea35b"),5);
			}
			else
			{
				var width = bend.Cross(Vector3.Up);
				Vector3 Point(float t) => foot + Vector3.Up*(height*(1.73f*t-.83f*t*t)) + bend*(.49f*t*t);
				var green = Stem.Lerp(Bud,(i%4)*.26f);
				for (int j=0;j<4;j++)
				{
					float t = j*.25f;
					var a = Point(t);
					var b = Point(t+.25f);
					float radius = .058f*(1-t*t), end = .058f*(1-(t+.25f)*(t+.25f));
					for (int s=-1;s<=1;s+=2)
					{
						var folded = width*s-bend*.38f;
						mesh.Quad(a,a+folded*radius,b+folded*end,b,
							green.Lightened(.04f*j+(s>0?.06f:0)),Vector3.Up);
					}
				}
			}
		}
	}
}
