using Godot;
using static Godot.Mathf;

internal static class VisitorModels
{
	private static readonly Color Ink = new("271e29");
	private static readonly Color Cream = new("ffedc9");
	private static readonly Color Rust = new("c85623");
	private static readonly Color Orange = new("f18b30");
	private static readonly Color Brown = new("6a392a");
	private static readonly Color Gold = new("ffc444");

	public static void Islet(Carving mesh, Chapter id)
	{
		// Granite below the waterline and a soft mound of moss above it.
		mesh.Oval(new(0, -.1f, 0), new(1.59f, .52f, 1.24f), new("6b7265"), 15, 7);
		mesh.Oval(new(0, .13f, 0), new(1.5f, .34f, 1.2f), new("507137"), 16, 8);
		var colors = new Color[] { new("4c7528"), new("779949"), new("759d3a"), new("345c2a") };
		using var random = new RandomNumberGenerator { Seed = 817 };
		for (int i = 0; i < 30; i++)
		{
			float a = Tau * i / 30;
			float x = Cos(a), z = Sin(a);
			float scale = random.RandfRange(.08f, .21f);
			var point = new Vector3(x * 1.39f, .14f, z * 1.1f);
			mesh.Oval(point, new Vector3(1.4f, 1, 1.23f) * scale, colors[i % 4], 7, 4);
			if (i % 3 == 0)
				mesh.Oval(point * 1.19f - Vector3.Up * .17f, new Vector3(1, .84f, 1) * scale,
					new("a4a28d"), 6, 5);
			for (int j = -2; j <= 2; j++)
			{
				var stem = point * .9f + Vector3.Up * .1f;
				var bend = new Vector3(x, 0, z).Rotated(Vector3.Up, j * .65f);
				float length = random.RandfRange(.14f, .31f) * (z > 0 ? .8f : 1.35f);
				var mid = stem + (Vector3.Up + bend * .55f) * length * .56f;
				var end = stem + (Vector3.Up * .75f + bend) * length;
				var width = bend.Cross(Vector3.Up) * length * .25f;
				mesh.Quad(stem, mid + width, end, mid - width, colors[(i + j + 4) % 4], Vector3.Up);
			}
		}

		// Low clover and stones break up the grass near the waterline.
		for (int i = 0; i < 21; i++)
		{
			float angle = i * 2.4f;
			float radius = random.RandfRange(.45f, .97f);
			Vector3 point = new(Cos(angle) * radius * 1.21f, .44f - .128f * radius * radius, Sin(angle) * radius);
			if (i % 7 == 0)
			{
				mesh.Oval(point, new(.16f, .086f, .141f), new("8d8463"), 8, 5);
				continue;
			}
			for (int j = 0; j < 3; j++)
			{
				float direction = angle + Tau * j / 3;
				var offset = new Vector3(Cos(direction), .84f, Sin(direction)) * .068f;
				mesh.Oval(point + offset, new(.069f, .028f, .058f), colors[i % 3], 6, 4, .45f * Cos(direction));
			}
		}

		if (id == Chapter.Fox)
		{
			Toadstool(mesh, new(-1.06f, .27f, .30f), .38f);
			Toadstool(mesh, new(-1.17f, .27f, .52f), .25f);
			Toadstool(mesh, new(.96f, .28f, -.34f), .31f);
		}
		else if (id == Chapter.Owl)
		{
			var birch = new Color("dfd6b7");
			mesh.Stem(new(-.64f, .23f, -.15f), new(-.46f, .91f, 0), .20f, .13f, birch);
			mesh.Stem(new(-.79f, .88f, 0), new(.87f, .99f, -.1f), .125f, .086f, birch, 9);
			mesh.Stem(new(.57f, .97f, -.07f), new(.84f, 1.48f, -.2f), .065f, .018f, Brown);
			for (int i = 0; i < 6; i++)
			{
				mesh.Oval(new(-.64f + i * .24f, .883f + i * .017f, .109f - i * .019f),
					new(.025f, .056f, .012f), Brown, 6, 4, -.26f);
				mesh.Oval(new(.62f + i * .05f, 1.15f + i * .056f, -.18f),
					new(.16f, .046f, .053f), colors[i % 4], 7, 4, i % 2 == 0 ? -.66f : .45f);
			}
		}
		else
		{
			for (int j = 0; j < 11; j++)
			{
				float a = j * 2.4f;
				var stem = new Vector3(.9f * Cos(a), .28f, .72f * Sin(a));
				var heart = stem + Vector3.Up * random.RandfRange(.28f, .68f);
				mesh.Stem(stem, heart, .025f, .017f, colors[0]);
				for (int i = 0; i < 6; i++)
				{
					float t = i * Tau / 6;
					var petal = new Vector3(Cos(t), .23f, Sin(t)) * .113f;
					mesh.Oval(heart + petal, new(.085f, .04f, .085f), j % 3 == 0 ? new("ea7f78") : Cream, 6, 4);
				}
				mesh.Oval(heart + Vector3.Up * .06f, new(.07f, .04f, .07f), Gold, 8, 4);
			}
		}
	}

	private static void Toadstool(Carving mesh, Vector3 foot, float height)
	{
		var top = foot + Vector3.Up * height;
		mesh.Stem(foot, top, height * .21f, height * .13f, Cream);
		mesh.Oval(top, new Vector3(.57f, .34f, .56f) * height, new("e24428"), 11, 6);
		for (int i = 0; i < 5; i++)
		{
			var point = top + new Vector3(Cos(i * Tau / 5) * .35f, .24f, Sin(i * Tau / 5) * .35f) * height;
			mesh.Oval(point, new Vector3(.085f, .055f, .085f) * height, Cream, 6, 4);
		}
	}

	public static void Fox(Carving body, Carving head, Carving tail)
	{
		body.Oval(new(.14f, .43f, -.16f), new(.87f, .52f, .63f), Rust, 15, 9);
		body.Oval(new(.15f, .49f, -.14f), new(.85f, .48f, .60f), Orange, 15, 9);
		body.Oval(new(-.40f, .34f, .03f), new(.41f, .4f, .38f), Cream);
		body.Oval(new(.60f, .44f, .11f), new(.44f, .41f, .39f), Rust);
		for (int side = -1; side <= 1; side += 2)
		{
			float s = side;
			body.Oval(new(-.44f + s * .115f, .11f, .54f), new(.13f, .11f, .24f), Brown);
			// A triangular ear with a darker tip, a folded front rim and a pink inner ear.
			var a = new Vector3(s * .072f, .246f, .071f);
			var b = new Vector3(s * .401f, .138f, .042f);
			var tip = new Vector3(s * .405f, .602f, -.067f);
			var back = new Vector3(s * .284f, .208f, -.22f);
			head.Face(a, back, tip, Brown, new(-s, 0, -.5f));
			head.Face(b, tip, back, Rust, new(s, 0, -.5f));
			head.Face(a.Lerp(tip, .77f), b.Lerp(tip, .77f), tip, Ink, Vector3.Back);
			head.Quad(a, b, b.Lerp(tip, .77f), a.Lerp(tip, .77f), Orange, Vector3.Back);
			head.Face(new(s * .162f, .268f, .087f), new(s * .36f, .218f, .081f),
				new(s * .369f, .497f, -.018f), new("803c2f"), Vector3.Back);
			head.Face(new(s * .203f, .283f, .109f), new(s * .34f, .205f, .098f),
				new(s * .343f, .406f, .029f), new("ffc990"), Vector3.Back);

			head.Oval(new(s * .198f, -.072f, .201f), new(.26f, .132f, .141f), Cream, 10, 5, s * .19f);
			head.Face(new(s * .22f, -.186f, .221f), new(s * .52f, -.028f, .109f),
				new(s * .206f, .045f, .338f), Cream, Vector3.Back);
			head.Face(new(s * .291f, .002f, .247f), new(s * .504f, .118f, .076f),
				new(s * .227f, .181f, .23f), Orange, Vector3.Back);

			var e1 = new Vector3(s * .104f, .028f, .352f);
			var e2 = new Vector3(s * .181f, .056f, .337f);
			var e3 = new Vector3(s * .26f, .033f, .30f);
			head.Sweep(new[] { e1, e2, e3 }, new[] { .012f, .019f, .009f }, new[] { Ink, Ink }, 6);
			head.Oval(new(s * .161f, .14f, .299f), new(.043f, .015f, .019f), Gold, 7, 4, s * .18f);
		}
		head.Oval(new(0, .04f, 0), new(.413f, .346f, .334f), Orange, 14, 8);
		head.Sweep(new Vector3[] { new(0, -.033f, .20f), new(0, -.092f, .32f), new(0, -.147f, .48f) },
			new[] { .223f, .156f, .08f }, new[] { Cream, Cream }, 10);
		head.Face(new(-.11f, .127f, .332f), new(.11f, .127f, .332f),
			new(0, -.093f, .536f), Orange, new(0, .4f, 1));
		head.Oval(new(0, -.129f, .486f), new(.081f, .055f, .057f), Ink, 9, 5);
		head.Oval(new(-.026f, -.102f, .529f), new(.015f, .008f, .009f), Cream, 6, 4);

		// Curl the brush across the paws, tapering to a cream tip.
		tail.Sweep(new Vector3[] {
			new(.68f, .33f, -.24f), new(.925f, .35f, -.02f), new(.935f, .30f, .29f),
			new(.714f, .27f, .569f), new(.411f, .254f, .726f), new(.076f, .226f, .806f),
			new(-.24f, .188f, .823f), new(-.46f, .148f, .766f) },
			new[] { .118f, .17f, .22f, .265f, .298f, .238f, .135f, .01f },
			new[] { Rust, Rust, Orange, Orange, Orange, Cream, Cream }, 12);
	}

	public static void Owl(Carving body, Carving head, Carving eyes)
	{
		var bark = new Color("81452c");
		var tan = new Color("c5844a");
		var facialDisc = new Color("ffe6bb");
		body.Oval(new(0, .47f, 0), new(.459f, .57f, .36f), bark, 14, 8);
		body.Oval(new(0, .447f, .16f), new(.364f, .47f, .234f), Cream, 13, 7);
		for (int i = 0; i < 4; i++)
			for (int j = -1; j <= 1; j++)
			{
				float y = .25f + i * .119f;
				float z = .16f + .234f * Sqrt(1f - Pow((y - .447f) / .47f, 2) - Pow(j * .134f / .364f, 2));
				Vector3 center = new(j * .134f, y, z + .003f);
				body.Face(center + new Vector3(-.043f, .037f, 0), center + new Vector3(.041f, .037f, 0),
					center + new Vector3(0, -.053f, 0), tan, Vector3.Back);
			}
		head.Oval(new(0, 0, 0), new(.528f, .438f, .414f), bark, 16, 10);
		for (int s = -1; s <= 1; s += 2)
		{
			body.Oval(new(s * .382f, .445f, .024f), new(.167f, .47f, .264f), tan, 12, 6, s * .26f);
			for (int i = 0; i < 5; i++)
			{
				body.Oval(new(s * (.382f + .026f * i), .486f - .092f * i, .19f - .023f * i),
					new(.068f, .14f, .073f), i % 2 == 0 ? bark : tan, 7, 4, s * .33f);
				body.Oval(new(s * (.382f + .026f * i), .53f - .092f * i, .26f - .023f * i),
					new(.048f, .025f, .013f), Cream, 6, 4);
			}
			for (int i = -1; i < 2; i++)
				body.Oval(new(s * .185f + i * .052f, -.007f, .128f), new(.032f, .066f, .11f), Gold, 7, 5);

			head.Oval(new(s * .20f, -.023f, .273f), new(.271f, .306f, .139f), tan, 13, 7, -s * .28f);
			head.Oval(new(s * .192f, -.012f, .309f), new(.241f, .257f, .129f), facialDisc, 14, 7, -s * .28f);
			head.Oval(new(s * .19f, .003f, .411f), new(.155f, .167f, .053f), Brown, 12, 6);
			eyes.Oval(new(s * .19f, 0, .443f), new(.123f, .133f, .064f), Gold, 13, 7);
			eyes.Oval(new(s * .19f, 0, .48f), new(.086f, .093f, .044f), Ink, 12, 6);
			eyes.Oval(new(s * .19f - .032f, .052f, .52f), new(.026f, .025f, .014f), Colors.White, 7, 5);
			head.Face(new(s * .027f, .103f, .465f), new(s * .417f, .231f, .33f),
				new(s * .212f, .219f, .429f), Cream, Vector3.Back);
			head.Oval(new(s * .078f, .31f, .267f), new(.023f, .068f, .02f), tan, 6, 4, s * .25f);
		}
		var beak = new Vector3(0, -.219f, .478f);
		var crest = new Vector3(0, -.042f, .56f);
		head.Face(new(-.074f, -.056f, .415f), beak, crest, Gold, Vector3.Back);
		head.Face(new(.074f, -.056f, .415f), beak, crest, Orange, Vector3.Back);
	}

	public static void Butterfly(Carving body, Carving left, Carving right)
	{
		body.Oval(new(0, 0, 0), new(.036f, .041f, .23f), Ink, 10, 7);
		body.Oval(new(0, .006f, -.183f), Vector3.One * .057f, Ink, 9, 5);
		Wing(left, -1);
		Wing(right, 1);
		void Wing(Carving wing, int s)
		{
			var eye = new Vector3(.117f * s, .106f, -.37f);
			body.Stem(new(0, .02f, -.169f), eye, .009f, .004f, Ink);
			body.Oval(eye, Vector3.One * .013f, Ink, 6, 4);
			var outline = new Vector2[] {
				new(.026f, -.18f), new(.32f, -.369f), new(.59f, -.476f), new(.742f, -.435f),
				new(.731f, -.271f), new(.664f, -.144f), new(.528f, .004f), new(.571f, .062f),
				new(.516f, .196f), new(.418f, .265f), new(.473f, .456f), new(.34f, .307f),
				new(.223f, .321f), new(.137f, .281f), new(.023f, .16f) };
			var hub = new Vector3(.026f * s, 0, 0);
			for (int i = 1; i < outline.Length; i++)
			{
				var a = new Vector3(outline[i - 1].X * s, 0, outline[i - 1].Y);
				var b = new Vector3(outline[i].X * s, 0, outline[i].Y);
				wing.Face(hub, a, b, Ink, Vector3.Up);
				if (i is 10 or 11)
					continue;
				var start = a.Lerp(b, .058f);
				var end = b.Lerp(a, .058f);
				foreach (var normal in new[] { Vector3.Up, Vector3.Down })
				{
					Vector3 gap = normal * .0025f;
					wing.Quad(hub.Lerp(start, .115f) + gap, hub.Lerp(start, .77f) + gap,
						hub.Lerp(end, .77f) + gap, hub.Lerp(end, .115f) + gap,
						i % 3 == 0 ? Orange : Gold, normal);
				}
				var center = hub.Lerp(a.Lerp(b, .5f), .89f);
				wing.Oval(center, new(.024f, .006f, .022f), i > 7 ? new("4fa1bf") : Cream, 7, 4);
			}
			wing.Oval(new(s * .278f, 0, .228f), new(.046f, .009f, .045f), new("e14a34"), 8, 4);
		}
	}
}
