using Godot;
using System;
using System.Collections.Generic;
using static Godot.Mathf;

// A red spider lily has an umbel on a bare scape. Six narrow, recurved
// tepals surround each throat. Long filaments arc past their tips. Store
// plant anatomy in the UVs so the shader can unfold each part in order.
internal sealed class LilySculpt
{
	private enum Part { Leaf, Stem, Bud, Petal, Filament, Pollen }
	private readonly record struct Point(Vector3 Position, Color Color);
	private readonly List<Vector3> _positions = new();
	private readonly List<Vector3> _normals = new();
	private readonly List<Vector2> _uv = new();
	private readonly List<Vector2> _flow = new();
	private readonly List<Color> _paint = new();
	private readonly List<int> _indices = new();
	private bool _far;
	private static readonly Vector3 Neck = Vector3.Up * 1.48f;
	private static readonly Color Pine = new("205942");
	private static readonly Color Leaf = new("65aa49");
	private static readonly Color Lime = new("beda57");
	private static readonly Color Red = new("df2849");
	private static readonly Color Coral = new("fb5146");
	private static readonly Color Rose = new("ff927a");
	private static readonly Color Sun = new("ffcf55");
	private static readonly Color Cream = new("fff3af");
	private static Vector3 Axis(float a) => new(Cos(a), 0, Sin(a));

	public ArrayMesh Bake(bool mature)
	{
		Plant(mature);
		int[] near = _indices.ToArray();
		_indices.Clear();
		_far = true;
		Plant(mature);
		using var arrays = new Godot.Collections.Array();
		arrays.Resize((int)Mesh.ArrayType.Max);
		arrays[(int)Mesh.ArrayType.Vertex] = _positions.ToArray();
		arrays[(int)Mesh.ArrayType.Normal] = _normals.ToArray();
		arrays[(int)Mesh.ArrayType.Color] = _paint.ToArray();
		arrays[(int)Mesh.ArrayType.TexUV] = _uv.ToArray();
		arrays[(int)Mesh.ArrayType.TexUV2] = _flow.ToArray();
		arrays[(int)Mesh.ArrayType.Index] = near;
		using var lods = new Godot.Collections.Dictionary { [.019f] = _indices.ToArray() };
		var mesh = new ArrayMesh();
		mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays, lods: lods);
		GD.Print($"Spinnenlilie (mature={mature}): {near.Length/3} / {_indices.Count/3} triangles per scape");
		return mesh;
	}

	private void Plant(bool mature)
	{
		Tube(Part.Stem, 0, _far ? 5 : 10, _far ? 3 : 7, t =>
			(new Vector3(.048f * Sin(Pi*t), 1.53f*t - .05f, .039f * Sin(Tau*t)),
				.047f - .023f*t + .021f*Pow(t,8), Pine.Lerp(Leaf,t).Lerp(Lime,.53f*t*t)));
		for (int i = 0; i < 6; i++)
		{
			Vector3 axis = Axis(2.4f*i);
			Vector3 side = axis.Cross(Vector3.Up);
			float length = .53f + .18f*Cos(15.7f*i) + .07f*Sin(3*i);
			float height = .84f + .20f*Cos(2.17f*i);
			Sheet(Part.Leaf, i*.02f, _far ? 1 : 2, _far ? 3 : 7, (t,w) =>
			{
				Vector3 center = axis * (.048f + length*t*t) +
					Vector3.Up * (height*Sin(t*2.88f) - .04f) + side * (.087f * t*Sin(4*t+i));
				float breadth = (.039f+.042f*Sin(Pi*t))*(1-Pow(t,4));
				var edge = side.Rotated(axis, .84f*Sin(i+2.2f*t));
				var point = center + edge*breadth*w + axis * (Abs(w)*.031f*Sin(Pi*t));
				var green = Pine.Lerp(Leaf, Sin(Pi*t*.75f)).Lerp(Lime, .34f*t*t + .18f*(1-Abs(w)));
				return new(point, green);
			});
		}
		for (int i = 0; i < 4; i++)
		{
			Vector3 axis = Axis(Tau*i/4);
			Sheet(Part.Bud, i*.03f, _far ? 2 : 4, _far ? 4 : 7, (t,w) =>
			{
				float radius = .033f*(1-t) + .128f*Pow(Max(0,Sin(t*Pi)),.72f);
				var p = Neck + Vector3.Up*(.412f*t-.027f) + axis.Rotated(Vector3.Up, .86f*w-.34f*t)*radius;
				return new(p, Leaf.Lerp(Lime,t).Lerp(Coral, SmoothStep(.38f,.9f,t)));
			});
		}
		if (mature)
			for (int i = 0; i < 5; i++)
				Floret(i);
	}

	private void Floret(int i)
	{
		var axis = Axis(i*Tau/5+.095f*Sin(2.1f*i));
		float size = 1+.08f*Sin(4.14f*i);
		float delay = .041f*((i*3)%5);
		var center = Neck + axis*(.207f*size) + Vector3.Up*(.227f+.074f*Sin(7.46f*i));
		var outward = (axis * (.819f - .202f*Cos(i*2.1f)) + Vector3.Up*.715f).Normalized();
		var side = axis.Cross(Vector3.Up);
		Tube(Part.Petal, delay, _far ? 3 : 6, _far ? 1 : 3, t =>
			(Neck.Lerp(center, t) + Vector3.Up*.035f*Sin(t*Pi), .019f+.034f*t*t,
				Lime.Lerp(Sun,t).Lerp(Coral,t*t)));
		for (int j = 0; j < 6; j++)
		{
			float angle = j*Tau/6+i*.63f;
			var radial = side.Rotated(outward,angle);
			var across = radial.Cross(outward);
			float reach = (.342f + .033f*Cos(angle*3)) * size;
			var tone = Coral.Lerp(Red, .37f+.32f*Cos(8*j+i));
			Sheet(Part.Petal, delay, _far ? 2 : 4, _far ? 4 : 10, (t,w) =>
			{
				var mid = center + outward * (reach*Sin(2.87f*t)) +
					radial * (reach*.48f*(1-Cos(Pi*t))) + across * (.023f*t*Sin(8*t+i));
				float breadth = (.033f+.043f*Sin(t*Pi))*(1-Pow(t,6));
				float ripple = Sin(Pi*8*t+j)*Pow(w,2)*.012f;
				var point = mid + across.Rotated(radial,.41f*t)*w*breadth +
					radial * (.026f*Abs(w)*Sin(t*Pi) + ripple);
				var paint = Sun.Lerp(tone, SmoothStep(0,.35f,t)).Lerp(Rose, .54f*t*t+.28f*Abs(w));
				return new(point, paint);
			});
			if (_far && j%2 != 0) continue;
			Vector3 Filament(float t) => center + outward*(.51f*size*t) +
				radial*(.211f*t*t) + Vector3.Up*(.157f*t*t) + side*(.03f*Sin(3*t));
			Tube(Part.Filament, delay, _far ? 3 : 4, _far ? 2 : 6,
				t => (Filament(t), _far ? .011f : .0065f, Red.Lerp(Sun,t)));
			var tip = Filament(1);
			Tube(Part.Pollen, delay, _far ? 3 : 5, _far ? 2 : 4, t =>
				(tip+across*((t-.5f)*.065f), .003f+.012f*Sin(t*Pi), Sun.Lerp(Cream,t)));
		}
	}

	private void Tube(Part part, float delay, int sides, int steps, Func<float, (Vector3 P, float Radius, Color Ink)> sample)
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

	private void Sheet(Part part, float delay, int width, int length, Func<float, float, Point> sample)
	{
		var data = new Point[length+1, width+1];
		for (int j = 0; j <= length; j++)
			for (int i = 0; i <= width; i++)
				data[j,i] = sample((float)j/length, 2f*i/width-1);
		Grid(data, part, delay, closed: false);
	}

	private void Grid(Point[,] data, Part part, float delay, bool closed)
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
