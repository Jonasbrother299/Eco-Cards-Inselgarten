using Godot;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using static GardenTool;

public partial class WoodlandTests
{
	// An independent breadth-first search on coordinates exercises the
	// same boundaries as the player. Every slot appears across many
	// source placements, islands with loops and mixed harvests.
	private void CheckWaterSupply()
	{
		var rng=new Random(14581);
		GardenTool[] pool={Spring,Well,Pond,Channel,Channel,Channel,Lotus,Footbridge,
			Iris,Waterwheel,Spout,Jet,Lily,Reeds,Moss,Apple,Tomato,Mint,Flower,Market,
			Market,Lemon,Raised,Currant,Wheat,Carrot,Willow,Bench,Pier,Fence};
		for (int k=0;k<64;k++)
		{
			var plan=new GardenPlan();
			var distance=new Dictionary<HexCoord,int>();
			var queue=new Queue<HexCoord>();
			int total=0,running=0;
			foreach (var cell in GardenPlan.Fields)
			{
				int id=rng.Next(k%4==0?14:pool.Length);
				plan=plan.Place(cell,new(pool[id],rng.Next(6)));
				if (plan.At(cell).Water) total++;
				if (!plan.At(cell).Source) continue;
				distance.Add(cell,0);
				queue.Enqueue(cell);
			}
			var wet=new HashSet<HexCoord>();
			while (queue.TryDequeue(out var here))
			{
				if (plan.At(here).Powered) running++;
				foreach (var direction in HexDirections.Directions)
				{
					var p=new HexCoord(here.Q+direction.Q,here.R+direction.R);
					var piece=plan.At(p);
					if (piece.Water && distance.TryAdd(p,distance[here]+1)) queue.Enqueue(p);
					if (piece.Botanical || piece.Plant!=PlantType.None) wet.Add(p);
				}
			}
			var result=new GardenWater(plan);
			Check(result.Total==total && result.Wet==distance.Count && result.Watered==wet.Count &&
				result.Running==running,"Wasserbilanz auf Garten "+k);
			foreach (var cell in GardenPlan.Fields)
			{
				int stock=0;
				if (plan.At(cell).Tool==Market)
					foreach (var p in wet)
						if (GardenGroup.Range(new(p.Q-cell.Q,p.R-cell.R))<=3) stock|=result.Produce(plan,p);
				Check(result.Depth(cell)==distance.GetValueOrDefault(cell,-1) &&
					result.Flows(cell)==distance.ContainsKey(cell) && result.Irrigates(cell)==wet.Contains(cell) &&
					result.Stock(cell)==stock,"Versorgung auf Garten "+k+" bei "+cell);
			}
			Check(!result.Flows(default) && !result.Irrigates(new(0,5)) && result.Stock(new(5,-3))==0 &&
				result.Depth(new(int.MaxValue,int.MinValue))==-1,"Die Eiche und das andere Ufer bleiben frei");
		}

		// Isolate the calculation from the editor, shader updates and I/O.
		var orchard=GardenIdeas.Make(19);
		for (int i=0;i<80;i++) _=new GardenWater(orchard);
		long before=GC.GetAllocatedBytesForCurrentThread();
		int check=0;
		const int passes=512;
		for (int i=0;i<passes;i++) check+=new GardenWater(orchard).Watered;
		long bytes=(GC.GetAllocatedBytesForCurrentThread()-before)/passes;
		if (OS.GetEnvironment("ECO_PROFILE_WATER")=="1")
		{
			var times=new double[15];
			for (int k=0;k<times.Length;k++)
			{
				long start=Stopwatch.GetTimestamp();
				for (int i=0;i<passes;i++) check+=new GardenWater(orchard).Watered;
				times[k]=Stopwatch.GetElapsedTime(start).TotalMicroseconds/passes;
			}
			Array.Sort(times);
			GD.Print($"TEST Zitronenhof mit vier Märkten [µs] {times[7]:F2} median, {times[13]:F2} p90, {bytes} B je Neuberechnung");
		}
		Check(check>0 && bytes<=384,"Kleine Zuteilung für Bewässerung und Marktstände, gemessen "+bytes+" B");
	}
}
