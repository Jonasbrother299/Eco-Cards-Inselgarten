using Godot;

// The meadow only needs positions and upward normals. Its shader paints the color,
// wind and drought from world coordinates. Share one tuft per level across all tiles.
internal static class MeadowMesh
{
	private static ArrayMesh _folded;
	private static ArrayMesh _simple;

	public static Mesh Get(bool simple)
	{
		return simple ? _simple ??= MakeTuft(true) : _folded ??= MakeTuft(false);
	}

	private static ArrayMesh MakeTuft(bool simple)
	{
		using SurfaceTool surface = new();
		surface.Begin(Mesh.PrimitiveType.Triangles);
		surface.SetNormal(Vector3.Up);
		float[] heights = { 0.163f, 0.125f, 0.103f, 0.146f, 0.092f, 0.119f };
		for (int i = 0; i < heights.Length; i++)
		{
			float angle = i * 2.4f;
			Vector3 direction = new(Mathf.Cos(angle), 0, Mathf.Sin(angle));
			Vector3 width = direction.Cross(Vector3.Up) * (simple ? 0.022f : 0.016f);
			Vector3 top = Vector3.Up * heights[i] + direction * (0.06f + i % 3 * 0.014f);
			if (simple)
			{
				Vector3 basePoint = direction * 0.012f - Vector3.Up * 0.002f;
				surface.AddVertex(basePoint - width);
				surface.AddVertex(basePoint + width);
				surface.AddVertex(top);
				continue;
			}

			Vector3 elbow = top * 0.47f - direction * 0.021f;
			surface.AddVertex(Vector3.Down * 0.003f);
			surface.AddVertex(elbow + width);
			surface.AddVertex(elbow - width);
			surface.AddVertex(elbow - width);
			surface.AddVertex(elbow + width);
			surface.AddVertex(top);
		}
		surface.Index();
		return surface.Commit();
	}
}
