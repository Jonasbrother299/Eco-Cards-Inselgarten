using Godot;
using System;
using System.Linq;

public partial class WoodlandTests
{
	private void CheckGardenPatterns()
	{
		var empty = new GardenPlan();
		var model = new GardenPiece(GardenTool.Footbridge,1);
		var reflected = empty.Stamp(new(-3,1),model,GardenPattern.Mirror);
		Check(reflected.Count==2 && reflected.At(new(3,-2))==new GardenPiece(GardenTool.Footbridge,5),
			"Spiegelung richtet auch das Geländer aus");
		var wreath = empty.Stamp(new(0,1),model,GardenPattern.Wreath);
		var circle = new HexCoord[]{ new(0,1),new(1,0),new(1,-1),new(0,-1),new(-1,0),new(-1,1) };
		Check(wreath.Count==6 && circle.Select((p,i) => wreath.At(p).Turn==(i+1)%6).All(yes=>yes),
			"Die sechs Himmelsrichtungen um die Eiche stimmen");
		Check(empty.Stamp(default,model,GardenPattern.Triple)==empty &&
			empty.Stamp(new(0,-3),model,GardenPattern.Mirror).At(new(0,-3))==model,
			"Eiche aussparen und auf der Spiegelachse nur einmal setzen");
		Check(empty.Stroke(new(0,-4),new(0,4),new(GardenTool.Lavender,0),GardenPattern.Triple).Count==24,
			"Ein langer Strich über die Mitte ergibt sechs Arme");
		foreach (var cell in GardenPlan.Fields)
		{
			var line = empty.Stamp(cell,new(GardenTool.Hedge,0),GardenPattern.Wreath);
			Check(line.Count==6 && GardenPlan.Parse(line.Code)==line,"Sechserkranz bleibt auf der Insel "+cell);
		}
	}

	private void CheckGardenStream()
	{
		var start=default(GardenDrive).Supply(true,4f,3,true);
		Check(start.Began>4.35f && start.Sample(4.09f).Speed==0,"Strömung erreicht das dritte Feld erst nach der Quelle");
		var halfway=start.Sample(start.Began+GardenDrive.Ramp*.5f);
		Check(Mathf.IsEqualApprox(halfway.Speed,.5f) && halfway.Time>0,"Sanfter Anlauf");
		var fast=start.Sample(6f);
		var brake=start.Supply(false,6f,0,true);
		Check(fast.Speed==1 && brake.Sample(6f)==fast && brake.Sample(6.1f).Time>fast.Time,
			"Kein Winkelsprung beim Start des Ausrollens");
		var rest=brake.Sample(7.5f);
		Check(rest.Speed==0 && rest==brake.Sample(15f) &&
			Mathf.IsEqualApprox(rest.Time-fast.Time,GardenDrive.Ramp*.5f),"Ruhe nach dem Ausrollen");
		var restart=brake.Supply(true,6.17f,5,true);
		Check(restart.Sample(6.17f)==brake.Sample(6.17f) && restart.Sample(6.27f).Speed>brake.Sample(6.17f).Speed,
			"Schnelles Umstecken übernimmt Drehzahl und Stellung");
		var loaded=default(GardenDrive).Supply(true,1f,4,false);
		Check(loaded.Began==0 && loaded.Sample(1f).Speed==1 && loaded.Supply(true,3,6,true)==loaded,
			"Geladene Anlagen starten direkt und laufen beim Pflanzen weiter");
		Check(GardenDrive.LinkStamp(start,loaded)>1 && GardenDrive.LinkStamp(start,brake)==0,
			"Die Wellenfront folgt nur neu verbundenem Wasser");
		var plan = new GardenPlan()
			.Place(new(0,1),new(GardenTool.Spring,1))
			.Place(new(0,2),new(GardenTool.Channel,0))
			.Place(new(-1,2),new(GardenTool.Lily,0))
			.Place(new(-1,3),new(GardenTool.Pond,0))
			.Place(new(0,3),new(GardenTool.Footbridge,5))
			.Place(new(0,4),new(GardenTool.Jet,0))
			.Place(new(-4,1),new(GardenTool.Spout,2))
			.Place(new(1,1),new(GardenTool.Apple,0))
			.Place(new(2,1),new(GardenTool.Tomato,0));
		var canal = new GardenWater(plan);
		Check(canal.Wet==6 && canal.Total==7 && canal.Depth(new(0,4))==3 && canal.Running==1 &&
			canal.Depth(new(-4,1))==-1,"Bei Schleifen gilt der kürzeste Wasserweg, kein Sprung über Land");
		Check(canal.Irrigates(new(1,1)) && !canal.Irrigates(new(2,1)) && canal.Watered==1,
			"Nur direkte Nachbarn profitieren vom Wasser, keine Doppelzählung");
		Check(GardenWater.Outlets(plan,new(0,2))==60 && GardenWater.Outlets(plan,new(0,3))==44,
			"Alle Ein- und Ausgänge an Kanal und Brücke");
		var dry = plan.Place(new(0,1),default);
		var without = new GardenWater(dry);
		Check(without.Wet==0 && without.Total==6 && without.Running==0 && without.Watered==0,
			"Wasser in stillen Teichen treibt keine Geräte an");
		var spare = new GardenWater(dry.Place(new(0,1),new(GardenTool.Well,0)).Place(new(-4,0),new(GardenTool.Spring,4)));
		Check(spare.Wet==8 && spare.Running==2 && spare.Depth(new(-4,1))==1,
			"Zwei voneinander unabhängige Wasserkreisläufe");
		Check(!GardenWater.Linked(new(GardenTool.Well,3),new(GardenTool.Well,2)),
			"Zwei alte Brunnen bleiben frei von Verbindungsrinnen");
	}
}
