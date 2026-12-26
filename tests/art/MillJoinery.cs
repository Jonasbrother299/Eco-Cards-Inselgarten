using Godot;
using System;
using static Godot.Mathf;

// Offline only. Author directly in metres, with Y up, the river on +Z.
// UV.x follows the grain of each individual timber, including curved pieces.
// Colour alpha is a small material ID decoded by mill.gdshader.
internal sealed partial class MillJoinery(bool far) : IDisposable
{
	private enum Finish
	{
		Oak, Stone, Plaster, Tile, Iron, Glass, Leaf, Bloom, Brass, Dark, Cloth, Basin, Twine, Lamp, Flame, Petal,
		// 17–26 · wind, crown type and seasonal pigments
		Blade, Flower, Trunk, Leaves, Cherry, Fruit, Maple, Fir, Frond, Crop,
		// 27–33 · garden furniture
		Cable, Bulb, Sail, Rotor, Swing, Fire, Spark,
		// 34–44 · pools, droplets, rills, tipping tube and panes
		Pool, Drop, Current, Froth, Bamboo, Pour, Splash, Pane, SpringWater, Spill, Float,
		// 45–46 · separate pollen from dyeable petals on land and water
		Pollen, WaterPetal,
		// 47–51 · gate hinges, cloth, wisteria, produce and the chimney
		Hinge, Awning, Raceme, Goods, Smoke,
		// 52–53 · rocking hull and lighthouse optics
		Hull, Lens,
		// 54–56 · port and starboard oars, wake streaks, droplets
		Oar, Wake, Spindrift,
		// 57–59 · large petals on wood, wind in fields, ripening ears
		Saucer, Culm, Grain,
		// 60–66 · village paving, hands, swinging lamp, bouquets and bell
		Paver, Minute, Hour, LanternFrame, LanternGlass, Bouquet, Bell,
		// 67–69 · tea steam, oven coals and stems bound in a bouquet
		Steam, Embers, Binding
	}
	private bool _atelier;
	private float _part;
	private Vector2? _displayAnchor;

	// All vertices of an order grow around the same point on the tray.
	// Store its horizontal coordinates in UV, height in the fractional
	// part of the shelf index. Leave regular wood and tiles untouched.
	private void DisplayItem(int shelf,Vector3 centre)
	{
		_displayAnchor=new(centre.X,centre.Z);
		_part=shelf+centre.Y*.25f;
	}
	private void EndItem()
	{
		_displayAnchor=null;
		_part=0;
	}
	private readonly SurfaceTool _surface = new();
	private readonly System.Random _random = new(14405);
	private static readonly Vector3 X = Vector3.Right, Y = Vector3.Up, Z = Vector3.Back;
	private static readonly Color Beam = new("815039"), Deep = new("512e21"), Honey = new("ba7744"),
		Wood = new("985736"), Tile = new("cd5d36"), Trim = new("efb060"), Cream = new("ffe4ac"),
		Cool = new("92958a"), Dark = new("4a4741"), Iron = new("4b4945"), Brass = new("e3ac5b"),
		Shade = new("311d22"), Window = new("ffc655"), Green = new("588039");

	public void Dispose() => _surface.Dispose();

	private float Range(float a, float b) => Lerp(a,b,_random.NextSingle());
	private Color Tint(Color c,float spread=.087f)
	{
		float t = Range(-spread,spread);
		return t < 0 ? c.Darkened(-t) : c.Lightened(t);
	}

	public ArrayMesh Bake(bool wheel)
	{
		_surface.Begin(Mesh.PrimitiveType.Triangles);
		if (wheel) Wheel();
		else House();
		_surface.Index();
		return _surface.Commit();
	}

	private void Polygon(Vector3[] v, Vector3 outward, Color color, Finish kind = Finish.Oak)
	{
		Vector3 right = (v[1]-v[0]).Normalized();
		Vector3 normal = right.Cross(v[2]-v[0]).Normalized();
		bool flip = normal.Dot(outward) < 0;
		if (flip) normal = -normal;
		if (_pose.Kind!=Change.None)
		{
			FlowerFace(v,normal,flip,color,kind);
			return;
		}
		var side = normal.Cross(right);
		void Add(int n)
		{
			_surface.SetUV(_displayAnchor??new Vector2(v[n].Dot(right),v[n].Dot(side)));
			_surface.AddVertex(v[n]);
		}
		if (_atelier)
		{
			// Second UV stores an exact material index. Older models still
			// use their compact 16-entry palette in the alpha channel.
			_surface.SetUV2(new((int)kind+1,_part));
			_surface.SetColor(color);
		}
		else _surface.SetColor(new Color(color, ((int)kind+1)/16f));
		_surface.SetNormal(normal);
		for (int k=2;k<v.Length;k++)
		{
			Add(0);
			Add(flip ? k-1 : k);
			Add(flip ? k : k-1);
		}
	}

	private void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Color col, Finish kind=Finish.Oak) =>
		Polygon(new[] { a,b,c,d },n,col,kind);

	private void Block(Vector3 center, Vector3 size, Color c, Finish kind=Finish.Oak)
	{
		var half = size*.5f;
		if (size.Y > size.X && size.Y > size.Z)
			Box(center, Y*half.Y, Z*half.Z, X*half.X,c,kind);
		else if (size.Z > size.X)
			Box(center, Z*half.Z, X*half.X, Y*half.Y,c,kind);
		else Box(center, X*half.X, Y*half.Y, Z*half.Z,c,kind);
	}

	private void Box(Vector3 o, Vector3 a, Vector3 b, Vector3 c, Color color, Finish kind=Finish.Oak)
	{
		foreach (int s in new[] { -1,1 })
		{
			var outer = o+s*c;
			Face(outer-a-b,outer+a-b,outer+a+b,outer-a+b,s*c,color,kind);
			outer = o+s*b;
			Face(outer-a-c,outer+a-c,outer+a+c,outer-a+c,s*b,color,kind);
			outer = o+s*a;
			Face(outer-b-c,outer+b-c,outer+b+c,outer-b+c,s*a,color.Darkened(.08f),kind);
		}
	}

	// Planks with slightly planed corners and a sun-catching edge.
	private void Rail(Vector3 a, Vector3 b, float width, float depth, Color color, Vector3? face=null,
		Finish kind=Finish.Oak, bool soft=true)
	{
		var axis = (b-a).Normalized();
		var side = (face ?? Z).Cross(axis).Normalized();
		var front = axis.Cross(side);
		if (side.LengthSquared() < .01f) throw new InvalidOperationException("Rail parallel to face");
		if (far || !soft)
		{
			Box((a+b)*.5f,(b-a)*.5f,side*width*.5f,front*depth*.5f,color,kind);
			return;
		}
		var ring = new[] { new Vector2(.76f,1),new(-.76f,1),new(-1,.74f),new(-1,-.74f),
			new(-.76f,-1),new(.76f,-1),new(1,-.74f),new(1,.74f) };
		var left = new Vector3[8];
		var right = new Vector3[8];
		for (int i=0;i<8;i++)
		{
			Vector3 d = side*ring[i].X*width*.5f + front*ring[i].Y*depth*.5f;
			left[i] = a+d;
			right[i] = b+d;
		}
		for (int i=0;i<8;i++)
		{
			int j=(i+1)%8;
			Face(left[i],right[i],right[j],left[j],left[i]-a,i%2==1 ? color.Lightened(.056f) : color,kind);
		}
		Polygon(left,-axis,color.Darkened(.12f),kind);
		Polygon(right,axis,color.Darkened(.12f),kind);
	}

	private void Rod(Vector3 a, Vector3 b, float r, Color color, Finish kind=Finish.Oak, int sides=10)
	{
		var axis = (b-a).Normalized();
		var right = axis.Cross(Abs(axis.Y)<.95f ? Y : Z).Normalized()*r;
		var left = new Vector3[sides];
		var end = new Vector3[sides];
		for (int j=0;j<sides;j++)
		{
			var v = right.Rotated(axis,Tau*j/sides);
			left[j]=a+v;
			end[j]=b+v;
		}
		for (int i=0;i<sides;i++)
		{
			int j = (i+1)%sides;
			Face(left[i],end[i],end[j],left[j],left[i]-a,color,kind);
		}
		Polygon(left,-axis,color,kind);
		Polygon(end,axis,color,kind);
	}

	// A slice of a wooden or metal hoop facing down the river.
	private void Hoop(Vector3 o,float radius,float thickness,float depth,Color c,
		Finish kind=Finish.Oak, int steps=24, float from=0, float to=Tau)
	{
		Vector3 Dir(float angle) => new(Cos(angle),Sin(angle),0);
		var z = Z*depth*.5f;
		for (int i=0;i<steps;i++)
		{
			var a = Dir(Lerp(from,to,i/(float)steps));
			var b = Dir(Lerp(from,to,(i+1f)/steps));
			var aa = o+a*(radius-thickness);
			var bb = o+b*(radius-thickness);
			var p = o+a*radius;
			var q = o+b*radius;
			var tone = kind == Finish.Oak ? Tint(c,.058f) : c;
			Face(p+z,q+z,bb+z,aa+z,Z,tone,kind);
			Face(p-z,q-z,bb-z,aa-z,-Z,tone,kind);
			Face(p-z,q-z,q+z,p+z,a,tone.Lightened(.035f),kind);
			Face(aa-z,bb-z,bb+z,aa+z,-a,tone.Darkened(.24f),kind);
		}
	}

	private void Rock(Vector3 center, Vector3 size, Color c)
	{
		if (far)
		{
			Block(center,size,c,Finish.Stone);
			return;
		}
		var plan = new[] { new Vector2(.68f,1),new(-.76f,1),new(-1,.69f),new(-1,-.57f),
			new(-.61f,-1),new(.81f,-1),new(1,-.76f),new(1,.73f) };
		var rings = new Vector3[4][];
		for (int i=0;i<4;i++)
		{
			rings[i]=new Vector3[8];
			float y = i switch { 0=>-.5f,1=>-.35f,2=>.31f,_=>.5f };
			float taper = i is 1 or 2 ? .51f : .413f;
			for (int j=0;j<8;j++)
			{
				Vector2 v = plan[j]*taper*Range(.94f,1.05f);
				rings[i][j]=center+new Vector3(v.X,y,v.Y)*size;
			}
			if (i==0) continue;
			for (int j=0;j<8;j++)
			{
				int k = (j+1)%8;
				Face(rings[i-1][j],rings[i-1][k],rings[i][k],rings[i][j],
					rings[i][j]-center,i==1 ? c.Darkened(.19f) : i==3 ? c.Lightened(.11f) : c,Finish.Stone);
			}
		}
		Polygon(rings[3],Y,c.Lightened(.125f),Finish.Stone);
	}
}
