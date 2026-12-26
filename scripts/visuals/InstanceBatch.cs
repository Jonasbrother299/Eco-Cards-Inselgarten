using System;
using System.Collections.Generic;
using Godot;

// Only upload the changed parts of one group. In particular, as the camera
// crosses a distance threshold, the other kinds of plants stay untouched.
// Slots past the current visible count never affect the next comparison.
internal sealed class InstanceBatch(MultiMeshInstance3D renderer)
{
	private readonly record struct Entry(Transform3D Pose,Color Data);
	private readonly MultiMesh _mesh=renderer.Multimesh;
	private readonly List<int> _dirty=new();
	private Entry[] _slots=Array.Empty<Entry>();
	private float[] _buffer=Array.Empty<float>();
	private int _shown=-1, _count;

	internal void Begin()
	{
		_count=0;
		_dirty.Clear();
	}

	internal void Include(Transform3D pose,Color data)
	{
		int i=_count++;
		if (i>=_slots.Length) Array.Resize(ref _slots,Math.Max(4,i*2));
		var entry=new Entry(pose,data);
		if (i<_shown && _slots[i]==entry) return;
		_slots[i]=entry;
		_dirty.Add(i);
	}

	internal int Submit()
	{
		if (_count==_shown && _dirty.Count==0) return 0;
		bool grow=_slots.Length*InstanceBuffer.Stride>_buffer.Length;
		if (grow)
		{
			_buffer=new float[_slots.Length*InstanceBuffer.Stride];
			_mesh.VisibleInstanceCount=-1;
			_mesh.InstanceCount=_slots.Length;
		}
		int updates=grow?_count:_dirty.Count;
		if (updates>=8 && updates*3>=_count)
		{
			// A whole new design is cheaper in one contiguous upload.
			for (int i=0;i<_count;i++) InstanceBuffer.Write(_buffer,i,_slots[i].Pose,_slots[i].Data);
			_mesh.Buffer=_buffer;
			updates=_count;
		}
		else for (int n=0;n<updates;n++)
		{
			int i=grow?n:_dirty[n];
			_mesh.SetInstanceTransform(i,_slots[i].Pose);
			_mesh.SetInstanceCustomData(i,_slots[i].Data);
		}
		if (_count!=_shown || grow) _mesh.VisibleInstanceCount=_count;
		if (_shown<0 || (_shown==0)!=(_count==0)) renderer.Visible=_count>0;
		_shown=_count;
		return updates;
	}
}
