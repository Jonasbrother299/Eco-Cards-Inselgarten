using Godot;
using System;

// Hand-shaped, flat-shaded meshes. Each independently moving part shares a
// single vertex-colored surface, including its smallest markings.
internal sealed class Carving : IDisposable
{
	private readonly SurfaceTool _mesh = new();

	public Carving() => _mesh.Begin(Mesh.PrimitiveType.Triangles);

	public MeshInstance3D Finish(Node3D parent, string name, Material material)
	{
		_mesh.SetMaterial(material);
		_mesh.Index();
		var part = new MeshInstance3D { Name = name, Mesh = _mesh.Commit() };
		parent.AddChild(part);
		return part;
	}

	public void Dispose() => _mesh.Dispose();

	public void SetTag(Vector2 tag, Vector2 span)
	{
		_mesh.SetUV2(tag);
		_mesh.SetUV(span);
	}

	public void Face(Vector3 a, Vector3 b, Vector3 c, Color color, Vector3 outward)
	{
		var normal = (b - a).Cross(c - a);
		if (normal.LengthSquared() < 1e-14f)
			return;
		// The engine uses clockwise front faces.
		if (normal.Dot(outward) < 0)
		{
			normal = -normal;
			(b, c) = (c, b);
		}
		_mesh.SetNormal(normal.Normalized());
		_mesh.SetColor(color);
		_mesh.AddVertex(a);
		_mesh.AddVertex(c);
		_mesh.AddVertex(b);
	}

	public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, Vector3 outward)
	{
		Face(a, b, c, color, outward);
		Face(c, d, a, color, outward);
	}

	public void Oval(Vector3 center, Vector3 radius, Color color, int sides = 10, int rings = 6, float tilt = 0)
	{
		Vector3 Point(int j, int i)
		{
			float longitude = Mathf.Tau * (i + (j % 2) * 0.3f) / sides;
			float latitude = (j / (float)rings - 0.5f) * Mathf.Pi;
			float r = j == 0 || j == rings ? 0 : Mathf.Cos(latitude);
			var point = new Vector3(Mathf.Cos(longitude) * r, Mathf.Sin(latitude), Mathf.Sin(longitude) * r);
			return center + (point * radius).Rotated(Vector3.Back, tilt);
		}

		for (int j = 0; j < rings; j++)
			for (int i = 0; i < sides; i++)
			{
				Vector3 a = Point(j, i);
				Vector3 b = Point(j, i + 1);
				Vector3 c = Point(j + 1, i + 1);
				Vector3 d = Point(j + 1, i);
				Quad(a, b, c, d, color, (a + b + c + d) * .25f - center);
			}
	}

	public void Stem(Vector3 a, Vector3 b, float width, float end, Color color, int sides = 6)
	{
		Sweep(new[] { a, b }, new[] { width, end }, new[] { color }, sides);
	}

	// Carry a local frame along the centerline to avoid twists on curved tails.
	public void Sweep(Vector3[] path, float[] radius, Color[] bands, int sides = 10)
	{
		Vector3 up = Mathf.Abs((path[1] - path[0]).Normalized().Y) > .85f ? Vector3.Back : Vector3.Up;
		var previous = new Vector3[sides];
		var current = new Vector3[sides];
		for (int i = 0; i < path.Length; i++)
		{
			Vector3 tangent = (path[Math.Min(i + 1, path.Length - 1)] - path[Math.Max(i - 1, 0)]).Normalized();
			Vector3 right = up.Cross(tangent).Normalized();
			up = tangent.Cross(right).Normalized();
			for (int j = 0; j < sides; j++)
			{
				float angle = Mathf.Tau * j / sides;
				current[j] = path[i] + radius[i] * (Mathf.Cos(angle) * up + Mathf.Sin(angle) * right);
			}
			for (int j = 0; j < sides; j++)
			{
				int k = (j + 1) % sides;
				if (i == 0)
					Face(path[i], current[j], current[k], bands[0], -tangent);
				else
					Quad(previous[j], previous[k], current[k], current[j], bands[i - 1], current[j] - path[i]);
			}
			(previous, current) = (current, previous);
		}
		var last = path[^1];
		for (int j = 0; j < sides; j++)
			Face(last, previous[j], previous[(j + 1) % sides], bands[^1], last - path[^2]);
	}
}
