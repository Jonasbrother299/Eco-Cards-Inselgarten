using Godot;
using System;
using System.Collections.Generic;

// Keep pools of light that belong to both views. A changing slot first
// dies away, then lights its new location without moving a bright patch
// across neighbouring beds. A camera cut snaps all slots into place.
internal sealed class GardenLights(int capacity)
{
	internal readonly record struct Lamp(Vector3 At,Vector3 Target,float Level)
	{
		internal float Amount=>Level*Level*(3f-2f*Level);
		internal bool Changing=>At!=Target || Level<1;
	}

	private readonly Lamp[] _lamps=new Lamp[capacity];
	internal int Count { get; private set; }
	internal bool Fading { get; private set; }
	internal Lamp this[int i]=>_lamps[i];

	internal void Focus(List<Vector3> lanterns,Vector3 eye,bool snap)
	{
		int n=Math.Min(_lamps.Length,lanterns.Count);
		if (n==0) { Count=0; Fading=false; return; }
		Span<Vector3> nearest=stackalloc Vector3[n];
		// Insertion into a two- or five-element shortlist avoids a sort,
		// a captured comparison delegate and two distances per comparison.
		Span<float> distance=stackalloc float[n];
		distance.Fill(float.PositiveInfinity);
		foreach (var p in lanterns)
		{
			float d=eye.DistanceSquaredTo(p);
			if (distance[n-1]<=d) continue;
			int at=n-1;
			while (at>0 && distance[at-1]>d)
			{
				distance[at]=distance[at-1];
				nearest[at]=nearest[at-1];
				at--;
			}
			distance[at]=d;
			nearest[at]=p;
		}

		snap|=n!=Count;
		Count=n;
		Fading=false;
		if (snap)
		{
			for (int i=0;i<n;i++) _lamps[i]=new(nearest[i],nearest[i],1);
			return;
		}
		for (int i=0;i<n;i++)
		for (int j=0;j<n;j++)
			if (_lamps[i].At==nearest[j])
			{
				(nearest[i],nearest[j])=(nearest[j],nearest[i]);
				break;
			}
		for (int i=0;i<n;i++)
		{
			_lamps[i]=_lamps[i] with { Target=nearest[i] };
			Fading|=_lamps[i].Changing;
		}
	}

	internal void Step(float seconds)
	{
		float step=seconds/.181f;
		Fading=false;
		for (int i=0;i<Count;i++)
		{
			var lamp=_lamps[i];
			if (!lamp.Changing) continue;
			float value=lamp.At==lamp.Target ? lamp.Level+step : lamp.Level-step;
			if (value<=0) lamp=lamp with { At=lamp.Target };
			_lamps[i]=lamp with { Level=Math.Min(Math.Abs(value),1f) };
			Fading|=_lamps[i].Changing;
		}
	}
}
