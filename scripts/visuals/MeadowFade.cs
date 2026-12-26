using Godot;
using System;

internal enum MeadowUpdate { Unchanged, Steady, Animate }

// One fraction per tile, two heights per tuft. Keep the start heights only
// on tiles that actually change. A second brush stroke can reverse a fade
// before it ends, so sample the old curve before replacing its targets.
internal sealed class MeadowFade(int count)
{
	internal float[] Goal { get; }=new float[count];
	internal float[] Start { get; private set; }
	internal float Progress;
	internal bool Active { get; private set; }
	private bool _fresh=true, _different;

	internal void Set(int i,bool visible)
	{
		float height=visible ? 1f : 0f;
		if (Goal[i]==height) return;
		if (!_fresh && !_different)
		{
			Start??=new float[Goal.Length];
			if (Active)
				for (int k=0;k<Goal.Length;k++) Start[k]=Mathf.Lerp(Start[k],Goal[k],Progress);
			else Array.Copy(Goal,Start,Goal.Length);
		}
		Goal[i]=height;
		_different=true;
	}

	internal MeadowUpdate Flush(bool instant=false)
	{
		if (!_different && !_fresh && !(instant && Active)) return MeadowUpdate.Unchanged;
		Active=!_fresh && !instant && !Start.AsSpan().SequenceEqual(Goal);
		_different=false;
		_fresh=false;
		Progress=0;
		return Active ? MeadowUpdate.Animate : MeadowUpdate.Steady;
	}

	internal void Complete()
	{
		Active=false;
		Progress=0;
	}
}
