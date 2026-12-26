using Godot;
using System;
using System.Linq;

public partial class WoodlandTests
{
	private void CheckGardenFlight()
	{
		var home=new HexCoord(4,-3);
		var centre=new HexCoord(0,0);
		var blank=new GardenFlight(new GardenPlan(),1.25f,home,centre);
		Check(blank.Has(0) && !blank.Has(1) && !blank.Has(2) && blank.Has(3),
			"Zwei Blickwinkel auch auf der leeren Insel");
		var shut=new GardenPlan().Place(home,new(GardenTool.Boardwalk,0))
			.Place(new(3,-2),new(GardenTool.Footbridge,1)).Place(new(2,-1),new(GardenTool.Pavilion,2))
			.Place(new(1,1),new(GardenTool.Pond,0)).Place(new(2,1),new(GardenTool.Jet,0));
		var route=new GardenFlight(shut,1.25f,home,new(2,-1));
		Check(!route.Has(1) && !route.Has(2),"Keine Strecke über eine gedrehte Brücke oder ein trockenes Wasserspiel");
		var open=shut.Place(new(3,-2),new(GardenTool.Footbridge,2)).Place(new(0,1),new(GardenTool.Spring,0));
		route=new GardenFlight(open,1.25f,home,new(2,-1));
		Check(route.Has(1) && route.Has(2),"Brücke ausrichten und Quelle anschließen schaltet beide Strecken frei");
		Check(route.Track(1).SequenceEqual(new HexCoord[] {home,new(3,-2),new(2,-1)}) &&
			route.Track(2).SequenceEqual(new HexCoord[] {new(0,1),new(1,1),new(2,1)}),
			"Wege und Bäche folgen genau den verbundenen Feldern");

		var examples=Enumerable.Range(0,GardenIdeas.Titles.Length).Select(i=>GardenIdeas.Make(i))
			.Concat(Enumerable.Range(4,4).Select(i=>GardenGifts.Make(new(i))));
		foreach (var plan in examples.Append(open).Append(new GardenPlan()))
		{
			var eye=new GardenFlight(plan,1.25f,home,new(-4,1));
			for (int camera=0;camera<4;camera++)
			{
				if (!eye.Has(camera)) continue;
				bool smooth=true;
				float duration=eye.Duration(camera);
				var start=eye.Frame(camera,0);
				var prev=start;
				int count=(int)Math.Ceiling(duration*40);
				for (int i=1;i<=count;i++)
				{
					var now=eye.Frame(camera,(float)i/count);
					smooth &= now.Eye.IsFinite() && now.Target.IsFinite() && now.Eye.Y>2 && now.Fov is >=35 and <=76 &&
						now.Eye.DistanceTo(prev.Eye)<.134f &&
						(now.Eye-now.Target).AngleTo(prev.Eye-prev.Target)<.028f;
					prev=now;
				}
				Check(smooth && prev.Eye.DistanceTo(start.Eye)<.001f && prev.Target.DistanceTo(start.Target)<.001f,
					$"Sichere, nahtlose Fahrt {camera} für {plan.Code}");
			}
			var wet=new GardenWater(plan);
			if (eye.Has(2)) Check(eye.Track(2).Select((p,i)=>wet.Depth(p)==i).All(x=>x),"Flussaufwärts keine Sprünge");
		}
	}
}
