using Godot;
using static Godot.Mathf;

// A cluster is made of reusable individuals. The tile supplies the
// spacing, maturity and colour variation after it has avoided the rocks.
internal sealed class UnderstorySculpt : PlantMesh
{
	private static readonly Color Fern = new("639836");
	private static readonly Color Shade = new("194435");
	private static readonly Color Spring = new("beda5d");
	private static readonly Color Gold = new("ffbd51");
	private static readonly Color Cream = new("ffe7b0");

	public ArrayMesh BakeMoss() => Bake("Waldmoos", .009f, Cushion);
	public ArrayMesh BakeMushroom() => Bake("Violettling", .007f, Mushroom);

	private void Mushroom()
	{
		// Club-shaped, slightly leaning stalk. The darker band lies just
		// under the cap rather than tinting the whole stem in tree shade.
		Tube(Part.Stem, 0, Far ? 7 : 12, Far ? 4 : 7, t =>
		{
			float radius = .061f + .055f*Exp(-Pow((t-.34f)*3.69f,2)) + .019f*t*t*t;
			var ink = new Color("945759").Lerp(Cream,SmoothStep(.06f,.46f,t))
				.Lerp(new Color("e6ad89"),SmoothStep(.67f,.98f,t));
			return (new Vector3(.031f*Sin(t*Pi*1.61f),t*.407f-.06f,.017f*Sin(Pi*t)),radius,ink);
		});
		Cap(Part.Gills, Far
			? new[] { (.052f,.318f,"b36674"), (.21f,.31f,"ffcb91") }
			: new[] { (.052f,.318f,"b36674"), (.12f,.325f,"eba76f"), (.182f,.304f,"ffd895"), (.21f,.31f,"ffcb91") });
		Cap(Part.Cap, Far
			? new[] { (.21f,.31f,"a85887"), (.197f,.361f,"ae488e"), (.115f,.435f,"d06596"), (0f,.461f,"ffa786") }
			: new[] { (.21f,.31f,"f0ac9b"), (.216f,.321f,"903364"), (.197f,.363f,"9b3b87"),
				(.156f,.414f,"bb4b94"), (.106f,.44f,"df6594"), (.053f,.454f,"f28f83"), (0f,.462f,"ffb67e") });
	}

	private void Cap(Part part, (float Radius, float Height, string Ink)[] profile)
	{
		int sides = Far ? 8 : 16;
		var data = new Point[profile.Length,sides];
		for (int ring = 0; ring < profile.Length; ring++)
		for (int i = 0; i < sides; i++)
		{
			float a = -Tau*i/sides;
			var (radius, height, ink) = profile[ring];
			float ripple = .022f*Sin(3*a) + .035f*Sin(2*a+.21f) + .016f*Sin(7*a+.7f);
			Vector3 p = Axis(a)*(radius*(1+ripple)) + new Vector3(-.03f, height+radius*(.07f*Cos(a)+ripple),0);
			data[ring,i] = new(p,new Color(ink));
		}
		Grid(data,part,0,true);
	}

	// All stems use the same height field as the cushion beneath them.
	private static Vector3 Bank(float r,float angle)
	{
		float bulge = 1+.115f*Sin(3*angle+.3f)+.065f*Cos(5*angle);
		float y = .173f*Sqrt(Max(0,1-r*r)) + .026f*r*Sin(4.0f*angle) + .021f*Cos(5*r);
		return new(.377f*r*Cos(angle)*bulge,y,.253f*r*Sin(angle)*bulge);
	}

	private void Cushion()
	{
		int sides = Far ? 9 : 16;
		float[] radii = Far ? new[] { .91f,1f,.725f,0f } : new[] { .91f,1f,.939f,.75f,.43f,0f };
		var bank = new Point[radii.Length,sides];
		for (int j = 0; j < radii.Length; j++)
		for (int i = 0; i < sides; i++)
		{
			float a = -Tau*i/sides;
			Vector3 p = Bank(radii[j],a);
			if (j == 0) p.Y = -.172f;
			Color ink = Shade.Lerp(Fern, SmoothStep(-.047f,.155f,p.Y))
				.Lerp(Spring, .6f*SmoothStep(.047f,.22f,p.Y));
			bank[j,i] = new(p,ink);
		}
		Grid(bank,Part.Moss,0,true);

		// Tiny star-shaped gametophytes. The pinched roots can share the
		// same space while the curved blades catch the light independently.
		for (int i = 0; i < (Far ? 4 : 17); i++)
		{
			float a = i*2.39996f;
			var root = Bank(.859f*Sqrt((i+.5f)/17f),a) - Vector3.Up*.022f;
			int n = Far ? 3 : 5;
			for (int l = 0; l < n; l++)
			{
				Vector3 axis = Axis(a+Tau*l/n);
				Vector3 side = axis.Cross(Vector3.Up);
				float h = .073f+.037f*Sin(a*3.54f+11*l);
				var ink = Fern.Lerp(Spring,.61f+.37f*Cos(i*7+l*5.31f));
				Sheet(Part.Leaf, a, 1, Far ? 1 : 2, (t,w) =>
				{
					float width = (Far ? .032f : .012f+.017f*Sin(Pi*t))*(1-t*t*t);
					var p = root + Vector3.Up*(h*t) + axis*(.054f*t*t) + side*width*w;
					return new(p, Shade.Lerp(ink,Sqrt(t)));
				});
			}
		}

		// Rust-coloured sporophytes with a pale beak on each curved capsule.
		for (int i = 0; i < (Far ? 2 : 5); i++)
		{
			float a = 1.15f+2.408f*i;
			Vector3 basePoint = Bank(.362f+.22f*Cos(i*7.7f),a) - Vector3.Up*.035f;
			Vector3 outward = Axis(a);
			float height = .197f+.052f*Sin(i*1.303f);
			Vector3 Shoot(float t) => basePoint + Vector3.Up*height*t + outward*(.095f*t*t*t);
			Tube(Part.Capsule,a, Far ? 3 : 4, Far ? 1 : 3, t =>
				(Shoot(t),.0072f-.002f*t,new Color("a54427").Lerp(Gold,t)));
			Vector3 point = Shoot(1);
			Tube(Part.Capsule,a,Far ? 3 : 6, Far ? 2 : 4, t =>
				(point+outward*(.069f*t)+Vector3.Up*(.016f*Sin(Pi*t)),.003f+.017f*Sin(Pi*t),
					Gold.Lerp(Cream,t*t)));
		}
	}
}
