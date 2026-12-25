using Godot;

// Godot stores 3D transforms as three rows of four floats, followed by
// the four uncompressed custom floats. Shared by the meadow and garden.
internal static class InstanceBuffer
{
	internal const int Stride = 16;

	internal static void Write(float[] buffer,int index,Transform3D t,Color data)
	{
		int i = index * Stride;
		buffer[i++] = t.Basis.X.X;
		buffer[i++] = t.Basis.Y.X;
		buffer[i++] = t.Basis.Z.X;
		buffer[i++] = t.Origin.X;
		buffer[i++] = t.Basis.X.Y;
		buffer[i++] = t.Basis.Y.Y;
		buffer[i++] = t.Basis.Z.Y;
		buffer[i++] = t.Origin.Y;
		buffer[i++] = t.Basis.X.Z;
		buffer[i++] = t.Basis.Y.Z;
		buffer[i++] = t.Basis.Z.Z;
		buffer[i++] = t.Origin.Z;
		buffer[i++] = data.R;
		buffer[i++] = data.G;
		buffer[i++] = data.B;
		buffer[i] = data.A;
	}
}
