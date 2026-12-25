using Godot;
using System;
using System.Collections.Generic;
using static Godot.Mathf;

// Offline lofting tools for the woodland animals. Only the indexed, bound
// ArrayMeshes are loaded in play. U wraps around the form, V follows the fur.
internal sealed class CoatMesh
{
	internal readonly record struct Joint(int Bone, int Other = 0, float Blend = 0)
	{
		public static implicit operator Joint(int bone) => new(bone);
	}

	internal readonly record struct Point(Vector3 P, Color Ink, Joint Joint);

	private readonly List<Vector3> _positions = new();
	private readonly List<Vector3> _normals = new();
	private readonly List<Vector2> _uv = new();
	private readonly List<Color> _paint = new();
	private readonly List<int> _bone = new();
	private readonly List<float> _weight = new();
	private readonly List<int> _indices = new();
	public readonly bool Distant;

	public CoatMesh(bool distant) => Distant = distant;
	public int Count(int sides) => Distant ? Max(5, (sides + 1) / 2) : sides;

	private void Add(Point p, Vector3 normal, Vector2 uv)
	{
		_positions.Add(p.P);
		_normals.Add(normal.Normalized());
		_uv.Add(uv);
		_paint.Add(p.Ink);
		_bone.Add(p.Joint.Bone);
		_bone.Add(p.Joint.Other);
		_bone.Add(0);
		_bone.Add(0);
		_weight.Add(1 - p.Joint.Blend);
		_weight.Add(p.Joint.Blend);
		_weight.Add(0);
		_weight.Add(0);
	}

	private void Triangle(int a, int b, int c)
	{
		var cross = (_positions[b] - _positions[a]).Cross(_positions[c] - _positions[a]);
		if (cross.LengthSquared() < 1e-17f)
			return;
		_indices.Add(a);
		if (cross.Dot(_normals[a] + _normals[b] + _normals[c]) > 0)
			(b, c) = (c, b);
		_indices.Add(b);
		_indices.Add(c);
	}

	public void Loft(int columns, int rows, Func<int, float, Point> sample, float repeats = 1)
	{
		int start = _positions.Count;
		int n = Count(columns);
		Point[,] pts = new Point[rows, n];
		var centers = new Vector3[rows];
		for (int r = 0; r < rows; r++)
		{
			for (int i = 0; i < n; i++)
			{
				pts[r, i] = sample(r, Tau * i / n);
				centers[r] += pts[r, i].P;
			}
			centers[r] /= n;
		}

		for (int r = 0; r < rows; r++)
			for (int i = 0; i <= n; i++)
			{
				int j = i % n;
				var point = pts[r, j];
				int before = Max(0, r - 1), after = Min(rows - 1, r + 1);
				var along = pts[after, j].P - pts[before, j].P;
				var around = pts[r, (i + 1) % n].P - pts[r, (i + n - 1) % n].P;
				var outward = point.P - centers[r];
				var normal = around.Cross(along).Normalized();
				if (outward.LengthSquared() < 1e-11f)
					normal = (centers[after] - centers[before]).Normalized() * (r == 0 ? -1 : 1);
				else if (normal.Dot(outward) < 0)
					normal = -normal;
				Add(point, normal, new Vector2((float)i / n, (float)r / (rows - 1)) * repeats);
			}
		for (int r = 1; r < rows; r++)
			for (int i = 0; i < n; i++)
			{
				int a = start + (r - 1) * (n + 1) + i;
				int b = a + n + 1;
				Triangle(a, a + 1, b);
				Triangle(b, a + 1, b + 1);
			}
	}

	public void Oval(Joint bone, Vector3 center, Vector3 radius, Color ink,
		int sides = 14, int rows = 9, Basis? orientation = null, Color? top = null)
	{
		int steps = Distant ? Max(4, rows / 2) : rows;
		var basis = orientation ?? Basis.Identity;
		Loft(sides, steps + 1, (i, a) =>
		{
			float t = i / (float)steps;
			float h = (t - .5f) * Pi;
			float width = i == 0 || i == steps ? 0 : Cos(h);
			Vector3 p = new(Sin(a) * width, Sin(h), Cos(a) * width);
			return new(center + basis * (radius * p), top.HasValue ? ink.Lerp(top.Value, t) : ink, bone);
		});
	}

	public void Lock(Joint bone, Vector3 root, Vector3 bend, Vector3 tip, float width, float depth,
		Color dark, Color light, int sides = 8)
	{
		Vector3 axis = (tip - root).Normalized();
		Vector3 normal = Abs(axis.Z) > .84f ? Vector3.Up : Vector3.Back;
		var x = normal.Cross(axis).Normalized() * width;
		var z = axis.Cross(x).Normalized() * depth;
		Loft(sides, 5, (r, a) =>
		{
			float t = r * .25f;
			var p = root.Lerp(bend, t).Lerp(bend.Lerp(tip, t), t);
			float k = r switch { 1 => .97f, 2 => .87f, 3 => .48f, _ => 0 };
			return new(p + (x * Sin(a) + z * Cos(a)) * k, dark.Lerp(light, t), bone);
		});
	}

	public void Line(Joint bone, Vector3[] spine, float[] radius, Color ink, int sides = 8)
	{
		var x = new Vector3[spine.Length];
		var y = new Vector3[spine.Length];
		var up = Abs((spine[1] - spine[0]).Normalized().Y) > .9f ? Vector3.Back : Vector3.Up;
		for (int i = 0; i < spine.Length; i++)
		{
			var axis = (spine[Min(i + 1, spine.Length - 1)] - spine[Max(0, i - 1)]).Normalized();
			x[i] = up.Cross(axis).Normalized();
			y[i] = up = axis.Cross(x[i]).Normalized();
		}
		Loft(sides, spine.Length, (i, a) =>
			new(spine[i] + (x[i] * Sin(a) + y[i] * Cos(a)) * radius[i], ink, bone));
	}

	// An open sheet with a continuous normal field, e.g. the inside of a burrow.
	public void Sheet(int cols, int rows, Func<int,int,Point> sample)
	{
		int start = _positions.Count;
		var points = new Point[rows,cols];
		for (int r = 0; r < rows; r++)
			for (int c = 0; c < cols; c++)
				points[r,c] = sample(r,c);
		for (int r = 0; r < rows; r++)
			for (int c = 0; c < cols; c++)
			{
				Vector3 across = points[r,Min(c+1,cols-1)].P - points[r,Max(0,c-1)].P;
				Vector3 along = points[Min(r+1,rows-1),c].P - points[Max(r-1,0),c].P;
				Add(points[r,c], across.Cross(along), new Vector2(c/(float)(cols-1),r/(float)(rows-1)));
				if (c == 0 || r == 0)
					continue;
				int i = start + r*cols+c;
				Triangle(i,i-1,i-cols);
				Triangle(i-cols,i-1,i-cols-1);
			}
	}

	public ArrayMesh Bake(bool skinned = true)
	{
		using var arrays = new Godot.Collections.Array();
		arrays.Resize((int)Mesh.ArrayType.Max);
		arrays[(int)Mesh.ArrayType.Vertex] = _positions.ToArray();
		arrays[(int)Mesh.ArrayType.Normal] = _normals.ToArray();
		arrays[(int)Mesh.ArrayType.TexUV] = _uv.ToArray();
		arrays[(int)Mesh.ArrayType.Color] = _paint.ToArray();
		if (skinned)
		{
			arrays[(int)Mesh.ArrayType.Bones] = _bone.ToArray();
			arrays[(int)Mesh.ArrayType.Weights] = _weight.ToArray();
		}
		arrays[(int)Mesh.ArrayType.Index] = _indices.ToArray();
		var mesh = new ArrayMesh();
		mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
		GD.Print($"  {_positions.Count:N0} vertices · {_indices.Count / 3:N0} triangles");
		return mesh;
	}
}
