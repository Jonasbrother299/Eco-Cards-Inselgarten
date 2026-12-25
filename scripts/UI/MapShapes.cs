using Godot;
using System.Collections.Generic;
using System.Runtime.InteropServices;

// A complete light map contains hundreds of flat, overlapping shapes.
// Keep the order (rim, tile, light symbol, trail) and send a single
// indexed canvas command. Only rebuild when a selection or tile changes.
internal sealed class MapShapes
{
	private static readonly Vector2[] Hexagon = Ring(6);
	private static readonly Vector2[] Disc = Ring(20);
	private static readonly Vector2[] HalfDisc = Ring(10, true);
	private readonly List<int> _indices = new();
	private readonly List<Vector2> _vertices = new();
	private readonly List<Color> _colors = new();

	private static Vector2[] Ring(int sides, bool half = false)
	{
		var points = new Vector2[sides+1];
		for (int i=0; i<=sides; i++)
			points[i] = Vector2.FromAngle(half ? Mathf.Pi*(.5f+i/(float)sides) : Mathf.Tau*i/sides);
		return points;
	}

	public void Hex(Vector2 center, float radius, Color ink) => Fill(Hexagon, center, radius, ink);
	public void Dot(Vector2 center, float radius, Color ink, bool half = false) =>
		Fill(half ? HalfDisc : Disc, center, radius, ink);

	private void Fill(Vector2[] rim, Vector2 center, float radius, Color ink)
	{
		// Feather the outside edge without a separate antialiased arc.
		int first = _vertices.Count;
		_vertices.Add(center);
		_colors.Add(ink);
		foreach (var point in rim)
		{
			int k = _vertices.Count;
			_vertices.Add(center + point*(radius-.55f));
			_vertices.Add(center + point*(radius+.55f));
			_colors.Add(ink);
			_colors.Add(new Color(ink,0));
			if (k == first+1) continue;
			Triangle(first,k-2,k);
			Triangle(k-2,k-1,k);
			Triangle(k-1,k+1,k);
		}
	}

	public void Strip(Vector2 from, Vector2 to, float width, Color ink)
	{
		Vector2 offset = (to-from).Orthogonal().Normalized() * (width*.5f);
		int first = _vertices.Count;
		_vertices.Add(from-offset);
		_vertices.Add(from+offset);
		_vertices.Add(to+offset);
		_vertices.Add(to-offset);
		for (int i=0; i<4; i++) _colors.Add(ink);
		Triangle(first,first+1,first+2);
		Triangle(first,first+2,first+3);
	}

	public void Triangle(Vector2 a,Vector2 b,Vector2 c,Color ink)
	{
		int first=_vertices.Count;
		_vertices.Add(a);
		_vertices.Add(b);
		_vertices.Add(c);
		for (int i=0;i<3;i++) _colors.Add(ink);
		Triangle(first,first+1,first+2);
	}

	private void Triangle(int a,int b,int c)
	{
		_indices.Add(a);
		_indices.Add(b);
		_indices.Add(c);
	}

	public void Draw(Rid canvas)
	{
		if (_indices.Count == 0) return;
		RenderingServer.CanvasItemAddTriangleArray(canvas, CollectionsMarshal.AsSpan(_indices),
			CollectionsMarshal.AsSpan(_vertices), CollectionsMarshal.AsSpan(_colors),
			default, default, default, default, -1);
		_indices.Clear();
		_vertices.Clear();
		_colors.Clear();
	}
}
