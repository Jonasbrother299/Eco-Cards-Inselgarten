using Godot;
using System;
using System.Collections.Generic;
using static Godot.Mathf;

// Build the plant and its distance mesh together. They share the same
// surface and shader. Godot selects the index buffer by screen coverage.
internal abstract class PlantMesh
{
	protected enum Part { Leaf, Stem, Bud, Petal, Filament, Pollen, Cap, Gills, Moss, Capsule }
	protected readonly record struct Point(Vector3 Position, Color Color);
	private readonly List<Vector3> _positions = new();
	private readonly List<Vector3> _normals = new();
	private readonly List<Vector2> _uv = new();
	private readonly List<Vector2> _flow = new();
	private readonly List<Color> _paint = new();
	private readonly List<int> _indices = new();
	protected bool Far { get; private set; }
	protected static Vector3 Axis(float a) => new(Cos(a), 0, Sin(a));

	protected ArrayMesh Bake(string name, float threshold, Action build)
	{
		build();
		int[] near = _indices.ToArray();
		_indices.Clear();
		Far = true;
		build();
		using var arrays = new Godot.Collections.Array();
		arrays.Resize((int)Mesh.ArrayType.Max);
		arrays[(int)Mesh.ArrayType.Vertex] = _positions.ToArray();
		arrays[(int)Mesh.ArrayType.Normal] = _normals.ToArray();
		arrays[(int)Mesh.ArrayType.Color] = _paint.ToArray();
		arrays[(int)Mesh.ArrayType.TexUV] = _uv.ToArray();
		arrays[(int)Mesh.ArrayType.TexUV2] = _flow.ToArray();
		arrays[(int)Mesh.ArrayType.Index] = near;
		using var lods = new Godot.Collections.Dictionary { [threshold] = _indices.ToArray() };
		var mesh = new ArrayMesh();
		mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays, lods: lods);
		GD.Print($"{name}: {near.Length/3} / {_indices.Count/3} triangles");
		return mesh;
	}

	protected void Tube(Part part, float delay, int sides, int steps, Func<float, (Vector3 P, float Radius, Color Ink)> sample)
	{
		var data = new Point[steps+1, sides];
		Vector3 across = Vector3.Right;
		for (int j = 0; j <= steps; j++)
		{
			float t = (float)j/steps;
			var (p,radius,color) = sample(t);
			var along = (sample(Min(t+.01f,1)).P-sample(Max(t-.01f,0)).P).Normalized();
			if (Abs(along.Dot(across)) > .99f) across = Vector3.Up;
			across = across.Slide(along).Normalized();
			for (int i = 0; i < sides; i++)
				data[j,i] = new(p+across.Rotated(along, Tau*i/sides)*radius, color);
		}
		Grid(data, part, delay, closed: true);
	}

	protected void Sheet(Part part, float delay, int width, int length, Func<float, float, Point> sample)
	{
		var data = new Point[length+1, width+1];
		for (int j = 0; j <= length; j++)
			for (int i = 0; i <= width; i++)
				data[j,i] = sample((float)j/length, 2f*i/width-1);
		Grid(data, part, delay, closed: false);
	}

	protected void Grid(Point[,] data, Part part, float delay, bool closed)
	{
		int columns = data.GetLength(1);
		int rows = data.GetLength(0);
		int start = _positions.Count;
		for (int j = 0; j < rows; j++)
		for (int i = 0; i < columns; i++)
		{
			int before = closed ? (i+columns-1)%columns : Max(0,i-1);
			int after = closed ? (i+1)%columns : Min(columns-1,i+1);
			var side = data[j,after].Position-data[j,before].Position;
			if (side.LengthSquared() < 1e-10f)
				side = data[Max(0,j-1),after].Position-data[Max(0,j-1),before].Position;
			var along = data[Min(rows-1,j+1),i].Position-data[Max(0,j-1),i].Position;
			var normal = side.Cross(along).Normalized();
			_positions.Add(data[j,i].Position);
			_normals.Add(normal.LengthSquared() > .5f ? normal : Vector3.Up);
			_paint.Add(data[j,i].Color);
			_uv.Add(new((int)part,(float)j/(rows-1)));
			_flow.Add(new(delay,(float)i/(columns-1)));
			if (j == rows-1 || (!closed && i == columns-1)) continue;
			int a = start + columns*j + i;
			int b = start + columns*j + after;
			_indices.AddRange(new[] { a,a+columns,b, b,a+columns,b+columns });
		}
	}
}
