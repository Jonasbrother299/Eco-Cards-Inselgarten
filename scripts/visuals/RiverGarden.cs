using Godot;
using static Godot.Mathf;

// Non-interactive shoreline, built in a single mesh. Stay outside the stone
// rim and leave a gap in the east for the visitor and its portrait camera.
internal static class RiverGarden
{
	private static readonly Color Green = new("578c49");
	private static readonly Color Bud = new("92b458");
	private static readonly Color Stem = new("547338");

	public static void Plant(BoardManager board, Chapter chapter)
	{
		using var mesh = new Carving();
		using var random = new RandomNumberGenerator { Seed = 9961 };
		float scale = board.HexSize / 1.25f;
		float[] angles = { 2, 26, 63, 109, 136, 166, 198, 225, 251, 286, 333, 349 };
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
				Pad(mesh, point, radius, angle + j * 2.4f, i + j);
				bool bloom = chapter == Chapter.Butterfly && (j == 1 || (j == 2 && i % 2 == 0));
				if (bloom || (chapter == Chapter.Owl && j == 1 && i % 3 != 0))
					Lily(mesh, point + Vector3.Up * .07f, radius, chapter == Chapter.Owl ? new("bfb8ff") :
						i % 2 == 0 ? new Color("f37c9b") : new Color("f9dcac"));
			}
			if (chapter == Chapter.Fox && i % 3 != 1)
				Reeds(mesh, center - radial * .93f, tangent, random);
		}
		var garden = mesh.Finish(board, "Ufergarten", new StandardMaterial3D
		{
			VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true,
			AlbedoColor = new("bfbbb5"), Roughness = .83f, CullMode = BaseMaterial3D.CullModeEnum.Disabled
		});
		garden.Scale = Vector3.One * scale;
		garden.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
	}

	private static void Pad(Carving mesh, Vector3 center, float radius, float angle, int variation)
	{
		Color leaf = Green.Lerp(Bud, (variation % 4) * .23f);
		Vector3 Rim(int i)
		{
			float a = angle + (Tau - .47f) * i / 13;
			return center + new Vector3(Cos(a), .08f + .035f * Sin(3 * a), Sin(a) * .9f) * radius;
		}

		for (int i = 0; i < 13; i++)
			mesh.Face(center, Rim(i), Rim(i + 1), i % 3 == 0 ? leaf.Lightened(.11f) : leaf, Vector3.Up);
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
			mesh.Quad(center, mid + width, tip, mid - width, paint, Vector3.Up);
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
				Vector3 top = foot + Vector3.Up * (height + .55f) + bend * .12f;
				mesh.Stem(foot, top, .036f, .014f, Stem, 4);
				mesh.Stem(top - Vector3.Up * .33f, top, .087f, .061f, new("99572e"), 6);
			}
			else
			{
				Vector3 mid = foot + Vector3.Up * height * .63f;
				Vector3 width = bend.Cross(Vector3.Up) * .098f;
				mesh.Quad(foot, mid + width, foot + Vector3.Up * height + bend * .36f,
					mid - width, i % 2 == 0 ? Bud : Stem, Vector3.Up);
			}
		}
	}
}
