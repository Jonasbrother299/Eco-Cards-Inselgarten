using Godot;
using System.Collections.Generic;

// Mesh LOD swaps the index buffer, never the material or instance. Wind,
// neighbours, blockers and dry patches continue through a change in distance.
internal static class MeadowMesh
{
	private static ArrayMesh _folded;
	private static ArrayMesh _simple;

	public static Mesh Get(bool simple) =>
		simple ? _simple ??= MakeTuft(true) : _folded ??= MakeTuft(false);

	private static ArrayMesh MakeTuft(bool simple)
	{
		float[] heights = { .163f,.125f,.103f,.146f,.092f,.119f };
		var points = new List<Vector3>(48);
		var near = new List<int>(36);
		var far = new List<int>(12);
		for (int i = 0; i < heights.Length; i++)
		{
			float angle = i * 2.4f;
			Vector3 direction = new(Mathf.Cos(angle), 0, Mathf.Sin(angle));
			Vector3 side = direction.Cross(Vector3.Up);
			Vector3 top = Vector3.Up * heights[i] + direction * (.06f + i%3 * .014f);
			Vector3 basePoint = direction * .012f - Vector3.Up * .002f;
			int n = points.Count;
			if (simple)
			{
				points.Add(basePoint - side * .022f);
				points.Add(basePoint + side * .022f);
				points.Add(top);
				near.AddRange(new[] { n, n+1, n+2 });
			}
			else
			{
				Vector3 elbow = top * .47f - direction * .021f;
				points.Add(Vector3.Down * .003f);
				points.Add(elbow + side * .016f);
				points.Add(elbow - side * .016f);
				points.Add(top);
				near.AddRange(new[] { n, n+1, n+2, n+2, n+1, n+3 });
			}
			// Keep the taller silhouettes, compensating for the missing folds
			// with a broader base. The tips are shared by both index buffers.
			if (i is 2 or 4) continue;
			int point = points.Count;
			var width = side * (simple ? .030f : .024f);
			points.Add(basePoint-width);
			points.Add(basePoint+width);
			far.AddRange(new[] { point, point+1, point-1 });
		}
		Vector3[] normals = new Vector3[points.Count];
		System.Array.Fill(normals,Vector3.Up);
		using var arrays = new Godot.Collections.Array();
		arrays.Resize((int)Mesh.ArrayType.Max);
		arrays[(int)Mesh.ArrayType.Vertex] = points.ToArray();
		arrays[(int)Mesh.ArrayType.Normal] = normals;
		arrays[(int)Mesh.ArrayType.Index] = near.ToArray();
		using var lods = new Godot.Collections.Dictionary { [simple ? .012f : .014f] = far.ToArray() };
		var tuft = new ArrayMesh();
		tuft.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays,lods:lods);
		return tuft;
	}
}
