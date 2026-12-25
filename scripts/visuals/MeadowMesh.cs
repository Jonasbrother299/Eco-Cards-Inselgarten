using Godot;
using System.Collections.Generic;

// Mesh LOD swaps the index buffer, never the material or instance. Wind,
// neighbours, blockers and dry patches continue through a change in distance.
internal static class MeadowMesh
{
	private static readonly ArrayMesh[,] Tufts = new ArrayMesh[2, 2];

	public static Mesh Get(bool simple, bool outerBank = false) =>
		Tufts[simple ? 1 : 0, outerBank ? 1 : 0] ??= MakeTuft(simple, outerBank);

	private static ArrayMesh MakeTuft(bool simple, bool outerBank)
	{
		float[] heights = { .163f, .125f, .103f, .146f, .092f, .119f };
		var points = new List<Vector3>(32);
		var near = new List<int>(36);
		// All six blades use the same material and point skywards at the
		// base. Share the centre of folded blades, or six radial endpoints
		// between pairs of flat blades. Each vertex runs the full wind shader.
		if (!simple)
			points.Add(Vector3.Down * .003f);
		else
			BaseRing(6, .025f, 0);
		int[] sectors = { 0, 2, 4, 1, 3, 5 };
		var tips = new int[heights.Length];
		for (int i = 0; i < heights.Length; i++)
		{
			float angle = i * 2.4f;
			Vector3 direction = new(Mathf.Cos(angle), 0, Mathf.Sin(angle));
			Vector3 side = direction.Cross(Vector3.Up);
			Vector3 top = Vector3.Up * heights[i] + direction * (.06f + i % 3 * .014f);
			int n = points.Count;
			if (simple)
			{
				int sector = sectors[i];
				near.AddRange(new[] { (sector + 5) % 6, (sector + 1) % 6, n });
			}
			else
			{
				Vector3 elbow = top * .47f - direction * .021f;
				points.Add(elbow + side * .016f);
				points.Add(elbow - side * .016f);
				near.AddRange(new[] { 0, n, n + 1, n + 1, n, n + 2 });
			}
			tips[i] = points.Count;
			points.Add(top);
		}

		// At a distance keep the taller tips. Broaden the foot of the
		// remaining blades so the meadow still covers the painted ground.
		using var lods = new Godot.Collections.Dictionary();
		lods[outerBank ? .005f : .0125f] = Cluster(simple ? .041f : .034f, 0, 3, 1, 2);
		lods[outerBank ? .011f : .0185f] = Cluster(simple ? .045f : .041f, 0, 1, 2);
		if (outerBank)
			lods[.023f] = Cluster(simple ? .06f : .055f, 0, 1);

		Vector3[] normals = new Vector3[points.Count];
		System.Array.Fill(normals, Vector3.Up);
		using var arrays = new Godot.Collections.Array();
		arrays.Resize((int)Mesh.ArrayType.Max);
		arrays[(int)Mesh.ArrayType.Vertex] = points.ToArray();
		arrays[(int)Mesh.ArrayType.Normal] = normals;
		arrays[(int)Mesh.ArrayType.Index] = near.ToArray();
		var tuft = new ArrayMesh();
		tuft.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays, lods: lods);
		return tuft;

		void BaseRing(int count, float radius, float offset)
		{
			for (int i = 0; i < count; i++)
			{
				float a = (i + offset) * Mathf.Tau / count;
				points.Add(new Vector3(radius * Mathf.Cos(a), -.002f, radius * Mathf.Sin(a)));
			}
		}

		int[] Cluster(float radius, params int[] blades)
		{
			int first = points.Count;
			int count = blades.Length;
			// Two opposite edges of a line would collapse the last two blades
			// into a single plane. Use two sides of a triangle on the horizon.
			int sides = System.Math.Max(3, count);
			BaseRing(sides, radius, -.5f);
			int[] indices = new int[count * 3];
			for (int i = 0; i < count; i++)
			{
				indices[i * 3] = first + i;
				indices[i * 3 + 1] = first + (i + 1) % sides;
				indices[i * 3 + 2] = tips[blades[i]];
			}
			return indices;
		}
	}
}
