using Godot;
using System;
using System.Linq;
using static GardenTool;

public partial class WoodlandTests
{
	private void CheckGardenGroups()
	{
		var empty=new GardenPlan();
		var from=new HexCoord(1,1);
		var source=empty.Place(from,new(Cottage,4,3))
			.Place(new(1,2),new(Gate,2,4))
			.Place(new(2,1),new(Rose,0,6))
			.Place(new(1,-1),new(Market,1,1))
			.Place(new(4,-3),new(Maple,0)) with
				{ Season=Season.Winter,Evening=true,Weather=GardenWeather.Shower };
		var small=GardenGroup.Capture(source,from,1);
		var large=GardenGroup.Capture(source,from,2);
		Check(small.Count==3 && large.Count==4,"Ein oder zwei Ringe um den gewählten Mittelpunkt");
		Check(GardenGroup.Capture(empty,from,2).Count==0,"Eine leere Wiese ist keine Gruppe");
		Check(small.At(default)==source.At(from) && large.At(new(0,-2)).Tool==Market &&
			large.Pack().Count==4 && !large.Pack().Evening && large.Pack().Season==Season.Spring,
			"Nur Werkstücke und Farben merken, ohne Wetter oder Rest des Gartens");
		Check(GardenGroup.Open(null)==null && GardenGroup.Open(empty)==null &&
			GardenGroup.Open(empty.Place(new(0,4),new(Rose,0)))==null,"Keine leeren oder fremden Pläne in der Ablage");
		Check(GardenGroup.Open(GardenPlan.Parse(small.Pack().Code)).Pack()==small.Pack(),
			"Rundreise mit einem Haus in der Mitte");
		var turned=small;
		for (int i=0;i<6;i++)
		{
			Check(turned.At(default)==new GardenPiece(Cottage,(4+i)%6,3),"Haus um den eigenen Mittelpunkt drehen "+i);
			Check(turned.Mirror().Mirror().Pack()==turned.Pack(),"Zweimal spiegeln ergibt dieselbe Gruppe "+i);
			turned=turned.Rotate();
		}
		Check(turned.Pack()==small.Pack(),"Sechs Drehungen erhalten Felder und Ausrichtung");
		var moved=small.Rotate();
		Check(moved.At(new(1,0))==new GardenPiece(Gate,3,4) && moved.At(new(1,-1))==new GardenPiece(Rose,0,6),
			"Drehen verschiebt und richtet die Objekte korrekt aus");
		Check(moved.Mirror().At(new(-1,1))==new GardenPiece(Gate,3,4) &&
			small.Mirror().At(new(0,1))==new GardenPiece(Gate,4,4),
			"Spiegeln nimmt auch Torachsen auf der Mittellinie mit");

		var target=new HexCoord(-2,0);
		var basePlan=empty.Place(new(-2,1),new(Cherry,0)).Place(new(-3,1),new(Fern,0)) with
			{ Season=Season.Autumn,Weather=GardenWeather.Mist,Wheel=false };
		var safe=small.AtTarget(basePlan,target,false);
		var overwrite=small.AtTarget(basePlan,target,true);
		Check(safe.CanSet && safe.Changes==2 && safe.Occupied==1 && safe.Preview.At(new(-2,1)).Tool==Cherry,
			"Belegtes standardmäßig bewahren");
		Check(overwrite.Changes==3 && overwrite.Occupied==1 && overwrite.Preview.At(new(-2,1)).Tool==Gate,
			"Ersetzen nur auf Wunsch");
		Check(overwrite.Preview.At(new(-3,1)).Tool==Fern && overwrite.Preview.Count==4 &&
			overwrite.Preview.Season==Season.Autumn && overwrite.Preview.Weather==GardenWeather.Mist &&
			!overwrite.Preview.Wheel,"Leere Felder und Licht bleiben unverändert");
		var oak=small.AtTarget(basePlan,new(-1,0),true);
		var coast=small.AtTarget(basePlan,new(4,-1),false);
		Check(oak.Oak && !oak.CanSet && oak.Preview==basePlan,"Eiche verhindert eine unvollständige Kopie");
		Check(coast.Outside==1 && !coast.CanSet && coast.Preview==basePlan,"Am Rand keine halben Gruppen");
		Check(!small.AtTarget(overwrite.Preview,target,true).CanSet,"Eine identische Gruppe setzt keinen Verlaufspunkt");
		var history=new GardenHistory(basePlan);
		Check(history.Change(overwrite.Preview),"Die Gruppe als ein Schritt");
		history.Undo();
		Check(history.Now==basePlan,"Komplette Gruppe rückgängig");
		history.Redo();
		Check(history.Now==overwrite.Preview,"Komplette Gruppe wiederholen");

		var packed=GardenPlan.Fields.Aggregate(empty,(p,c)=>p.Place(c,new(Rose,0,4)));
		Check(GardenGroup.Capture(packed,default,1).Count==6,"Die Eiche selbst bleibt frei");
		var all=GardenGroup.Capture(packed,new(2,0),2);
		Check(all.Count==18,"Auch im dichten Beet die Eiche überspringen");
		var grown=GardenGroup.Capture(packed,new(2,-1),1);
		Check(grown.Count==7,"Ein vollständiges Beet mit allen Nachbarn");
		var blankCentre=GardenGroup.Capture(packed,default,2);
		Check(blankCentre.AtTarget(empty,default,false) is { CanSet:true,Changes:18 },
			"Ein Kranz mit leerer Mitte passt um die Eiche");
	}
}
