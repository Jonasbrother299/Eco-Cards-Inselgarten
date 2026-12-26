using Godot;
using System;
using System.Diagnostics;
using static GardenTool;

// Only used by GardenCrowded in disposable profiles. Time scene updates
// with the existing camera. Exclude serialization, raycasts and display.
public partial class GardenEditProbe : RefCounted
{
	private float _stamp;
	public float Started() => _stamp;

	public long Measure(Node renderer, string code, bool profile)
	{
		var garden=(GardenProps)renderer;
		_stamp=garden.Clock;
		var island=GardenPlan.Parse(code);
		GardenPlan Replace(int q,int r,GardenTool tool,int dye=0) =>
			island.Stamp(new(q,r),new(tool,0,dye),GardenPattern.Single);
		var c=new HexCoord(3,1);
		var examples=new (string, GardenPlan)[] {
			("Farbe",Replace(3,1,Tulip,6)),
			("Pflanze",Replace(3,1,Poppy,1)),
			("Rand",island.Place(c,island.At(c) with {Rim=GardenRim.Star})),
			("Tor",Replace(-2,2,Wall)),
			("Bach",Replace(0,-3,Boardwalk)),
			("Weg",island.Stroke(new(1,-2),new(1,3),new(Boardwalk,0,1)))
		};
		long peak=0;
		foreach (var (kind,alternate) in examples)
		{
			if (island==alternate) throw new InvalidOperationException(kind+" fehlt");
			int n=profile?32:2;
			var times=new double[profile?17:1];
			long bytes=0;
			for (int k=-3;k<times.Length;k++)
			{
				long start=GC.GetAllocatedBytesForCurrentThread();
				long ticks=Stopwatch.GetTimestamp();
				for (int i=0;i<n;i++)
				{
					garden.Display(island,alternate,false);
					garden.Display(alternate,island,false);
				}
				double elapsed=Stopwatch.GetElapsedTime(ticks).TotalMicroseconds/(n*2);
				bytes=(GC.GetAllocatedBytesForCurrentThread()-start)/(n*2);
				if (k>=0) times[k]=elapsed;
			}
			if (kind is "Farbe" or "Pflanze" or "Rand") peak=Math.Max(peak,bytes);
			if (!profile) continue;
			Array.Sort(times);
			GD.Print($"TEST {kind} [µs] {times[8]:F1} median, {times[15]:F1} p90, {bytes} B je Wechsel");
		}
		return peak;
	}
}
