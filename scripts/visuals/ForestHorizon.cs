using Godot;
using static Godot.Mathf;

// Layered, distant ridges close the gaps beyond the playable island. One
// vertex-coloured mesh, no extra textures, collision shapes or shadow passes.
internal static class ForestHorizon
{
	private const int Segments = 112;

	public static StandardMaterial3D Build(BoardManager board)
	{
		using var mesh = new Carving();
		using var rng = new RandomNumberGenerator { Seed = 37204 };
		Color[] palette = { new("41613f"), new("507e59"), new("668b70"), new("99af94"), new("c7c8a9") };
		float[] distances = { 21, 33, 41, 54, 75, 110 };
		float[] heights = { -.65f, -.44f, 2.4f, 5.2f, 9.3f, 14f };
		float[] heightsRange = { 0, 0, .9f, 2.1f, 3.9f, 7.5f };

		Vector3 Rim(int layer, int index)
		{
			float a = Tau * (index % Segments) / Segments;
			float h = .60f * Sin(5 * a + layer * 1.65f) + .42f * Sin(11 * a - layer * .7f) +
				.22f * Cos(19 * a + layer) + .10f * Sin(31 * a);
			float r = distances[layer] + Sin(a * 7 + layer) * 1.2f;
			return new(Cos(a) * r, heights[layer] + h * heightsRange[layer], Sin(a) * r);
		}

		for (int band = 0; band < palette.Length; band++)
		{
			Color tint = palette[band];
			for (int i = 0; i < Segments; i++)
			{
				Vector3 a = Rim(band, i);
				Vector3 b = Rim(band, i + 1);
				Vector3 c = Rim(band + 1, i + 1);
				Vector3 d = Rim(band + 1, i);
				mesh.Face(a, b, d, tint.Lerp(new("b7c97e"), rng.Randf() * .07f), Vector3.Up);
				mesh.Face(b, c, d, tint.Darkened(rng.Randf() * .055f), Vector3.Up);
				if (band == palette.Length - 1)
					continue;

				// Narrow spruce silhouettes follow each crest. Stagger bases so
				// consecutive trees overlap even at low camera angles.
				int trees = band == 0 ? 2 : 3;
				for (int j = 0; j < trees; j++)
				{
					float t = (j + rng.Randf() * .7f) / trees;
					var p = d.Lerp(c, t).Lerp(a.Lerp(b, t), rng.Randf() * .29f);
					float height = (band == 0 ? 3f : 3.8f) * rng.RandfRange(.36f, 1.4f);
					float width = rng.RandfRange(.18f, .29f) * height;
					Vector3 axis = new Vector3(p.Z, 0, -p.X).Normalized();
					Color pine = tint.Darkened(rng.RandfRange(.09f, .33f));
					float lean = .118f*Sin(i*3.16f+j*7.51f);
					int levels = band < 2 ? 5 : 3;
					for (int level = 0; level < levels; level++)
					{
						float u = level/(float)levels;
						Vector3 basePoint = p + Vector3.Up * (height*u*.87f-.189f) + axis*(u*lean);
						Vector3 span = axis * width * (1f-.76f*u);
						Vector3 top = basePoint + Vector3.Up * ((levels==5?.358f:.49f) * height) + axis*(.19f*lean);
						Vector3 middle = basePoint + Vector3.Up * (.052f * height);
						Color color = pine.Lightened(.078f*u);
						Vector3 drop = Vector3.Up*(.042f*height*Sin(i*1.56f+level*13+j));
						mesh.Face(basePoint - span + drop, top, middle, color, -p);
						mesh.Face(middle, top, basePoint + span - drop, color.Darkened(.098f), -p);
					}
				}
			}
		}

		var material = new StandardMaterial3D
		{
			VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true,
			ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
			CullMode = BaseMaterial3D.CullModeEnum.Disabled
		};
		var hills = mesh.Finish(board, "Hügelwald", material);
		hills.Scale = Vector3.One * (board.HexSize / 1.25f);
		hills.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
		return material;
	}
}
