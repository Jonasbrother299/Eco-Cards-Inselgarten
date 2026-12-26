using Godot;
using System.Collections.Generic;

// Static curvature and the current clearance share an instance colour.
// The Vulkan renderer keeps the four signed floats. Use the same layout
// for all tufts. The final channel stores the destination height.
internal static class MeadowBuffer
{
	internal const int Stride = InstanceBuffer.Stride;

	internal static Vector2 Curve(Vector3 position)
	{
		float seed = Mathf.Sin((position.Z + 19.17f)*12.9898f + (position.X + 47.73f)*78.233f)*43758.5453f;
		float shape = seed - Mathf.Floor(seed);
		return Vector2.FromAngle(shape * Mathf.Tau) * (.004f + .010f * shape);
	}

	internal static Color Ink(Vector2 bend, float visibility,float target=1) =>
		new(visibility, bend.X, bend.Y, target);

	internal static void Write(float[] buffer, int index, Transform3D t, Vector2 bend, float visibility,float target=1)
	{
		InstanceBuffer.Write(buffer,index,t,Ink(bend,visibility,target));
	}

	internal static void Upload(MultiMesh grass, IReadOnlyList<Transform3D> tufts)
	{
		var buffer = new float[tufts.Count * Stride];
		for (int i = 0; i < tufts.Count; i++)
		{
			var tuft = tufts[i];
			Write(buffer, i, tuft, Curve(tuft.Origin), 1);
		}
		grass.Buffer = buffer;
	}
}

// A dry patch, changing shade or a growing plant can alter just one of the
// two blends. Re-evaluate the mask against the rendered state on each tween.
internal struct MeadowNeighbours
{
	private bool _any, _differentDry, _differentSize;
	private float _dry;
	private Vector2 _size;

	internal void AddPair(Vector4 dry, Vector4 size)
	{
		if (dry.Y > 0) Add(dry.X, new(size.X, size.Y));
		if (dry.W > 0) Add(dry.Z, new(size.Z, size.W));
	}

	private void Add(float dry, Vector2 size)
	{
		if (!_any)
		{
			_any = true;
			_dry = dry;
			_size = size;
			return;
		}
		_differentDry |= _dry != dry;
		_differentSize |= _size != size;
	}

	// The grass shader already uses all 16 instance uniforms. The sign of
	// W keeps the size shortcut. Its magnitude also carries the fade.
	internal readonly Vector4 Mask(Vector4 state, Vector2 coast,float progress=0) =>
		new(coast.X, coast.Y,
			!_any || (!_differentDry && _dry == state.Z) ? 1 : 0,
			!_any || (!_differentSize && _size.X == state.X && _size.Y == state.Y) ? 1+progress : -progress);
}
