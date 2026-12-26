using Godot;
using System.Collections.Generic;

// One model and detail level. A crossing only changes the destination
// and, at most, the slot vacated by the departing part. Order within an
// opaque batch is immaterial. Animation phases depend on world position.
internal sealed class DetailBatch(InstanceBatch draw)
{
	internal class Part(Transform3D pose,Color data)
	{
		internal readonly Transform3D Pose=pose;
		internal readonly Color Data=data;
		internal DetailBatch Owner;
		internal int Slot;
		internal void Detach()
		{
			Owner?.Drop(Slot);
			Owner=null;
		}
	}

	private readonly List<Part> _members=new();
	private bool _dirty;

	internal void Clear()
	{
		if (_members.Count==0) return;
		foreach (var member in _members) member.Owner=null;
		_members.Clear();
		_dirty=true;
	}

	private void Drop(int slot)
	{
		var last=_members[^1];
		_members[slot]=last;
		last.Slot=slot;
		_members.RemoveAt(_members.Count-1);
		_dirty=true;
	}

	internal void Add(Part part)
	{
		if (part.Owner==this) return;
		part.Detach();
		part.Owner=this;
		part.Slot=_members.Count;
		_members.Add(part);
		_dirty=true;
	}

	internal int Submit()
	{
		if (!_dirty) return 0;
		_dirty=false;
		draw.Begin();
		foreach (var member in _members) draw.Include(member.Pose,member.Data);
		return draw.Submit();
	}
}
