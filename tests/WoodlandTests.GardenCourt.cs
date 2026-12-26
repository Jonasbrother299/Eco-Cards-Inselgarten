using Godot;
using System;
using System.Linq;
using static GardenTool;

public partial class WoodlandTests
{
	private void CheckCourtyard()
	{
		var empty=new GardenPlan();
		Check((int)Spout==45 && (int)Cottage==46 && (int)Parasol==54 &&
			GardenPiece.Pages[5]=="Hof" && GardenPiece.Count>=55,"Eigene Gruppe für neun Hofstücke");
		var plain=GardenPlan.Parse("Garten2-8k.l.m.n.o.p.q.r.s."+new string('.',102));
		Check(plain!=null && plain.Count==9,"Jedes Stück passt im bisherigen Format auf eine Postkarte");
		for (int i=1;i<=9;i++)
		{
			var obj=plain.At(GardenPlan.Fields[i-1]);
			Check((int)obj.Tool==45+i && !obj.Water && !obj.Powered && GardenPiece.Page(obj.Tool)==5 &&
				GardenPiece.Slot(5,i)==obj.Tool,"Hof und Wasser bleiben getrennt "+i);
		}
		var at=new HexCoord(1,0);
		var wall=new GardenPiece(Wall,0);
		for (int turn=0;turn<6;turn++)
		{
			var gate=new GardenPiece(Gate,turn);
			for (int edge=0;edge<6;edge++)
			{
				bool open=(turn+2)%3==edge%3;
				Check(gate.Road(new(Stones,0),edge)==open && gate.Railing(wall,edge)!=open &&
					wall.Railing(gate,(edge+3)%6)!=open,"Mauern lassen den Torbogen frei");
				if (open) continue;
				var socket=gate.Socket(edge);
				Check(socket.Length()>.66f && socket.Length()<.86f &&
					Mathf.Abs(socket.Dot(new Vector2(Mathf.Sin(turn*Mathf.Pi/3),Mathf.Cos(turn*Mathf.Pi/3))))<.001f,
					"Anschluss sitzt am Pfosten des Tores");
			}
			var span=new GardenFootpath.Fixture(Vector2.Zero,Gate,Vector2.Down);
			Check(!span.Blocks(Vector2.Zero) && span.Blocks(new(.765f,0)),"Zwischen den Torpfosten spazieren");
			var umbrella=new GardenFootpath(empty.Place(at,new(Parasol,turn)),1.25f,Vector2.Zero,Transform3D.Identity,0);
			Check(umbrella.Approach(umbrella.Point(at),out var here) && umbrella.Bench(here)?.Tool==Parasol,
				"Sitzplatz unter dem Sonnenschirm "+turn);
		}

		// Every advertised exit must actually be passable, even on a
		// 60-degree diagonal between the posts of an open structure.
		var mid=new HexCoord(1,1);
		foreach (var kind in new[]{Gate,Pergola,Pavilion,Arbor,Footbridge})
		for (int turn=0;turn<6;turn++)
		{
			var arch=new GardenPiece(kind,turn);
			var plan=empty.Place(mid,arch);
			for (int e=0;e<6;e++)
				if (arch.Road(new(Stones,0),e)) plan=plan.Place(HexDirections.GetNeighbor(mid,e),new(Stones,0));
				else if (kind==Gate) plan=plan.Place(HexDirections.GetNeighbor(mid,e),wall);
			var walk=new GardenFootpath(plan,1.25f,Vector2.Zero,Transform3D.Identity,0);
			var center=walk.Point(mid);
			for (int e=0;e<6;e++)
			{
				if ((plan.Exits(mid)&1<<e)==0) continue;
				var there=walk.Point(HexDirections.GetNeighbor(mid,e));
				var moved=walk.Move(center,there-center);
				Check(moved.DistanceTo(there)<.002f && walk.Move(there,center-there).DistanceTo(center)<.002f,
					$"Freie Wegachse {kind} {turn} am Ausgang {e}");
			}
		}

		var food=empty.Place(at,new(Market,0)).Place(new(2,0),new(Spring,0))
			.Place(new(2,-1),new(Vine,1)).Place(new(1,1),new(Pumpkin,0)).Place(new(3,-1),new(Raised,2));
		int Stock(GardenPlan p) => new GardenWater(p).Stock(at);
		Check(Stock(food)==7,"Drei verschiedene Auslagen auf dem Wochenmarkt");
		Check(Stock(food.Place(new(2,0),default))==0,"Kein Ertrag ohne Bewässerung");
		Check(Stock(food.Place(new(2,-1),new(Tomato,2)))==6,"Zweimal Gemüse füllt keinen Obstkorb");
		Check(Stock(food.Swap(at,new(-3,1)))==0,"Keine Fernlieferungen quer durch den Garten");
		Check(new GardenWater(food).Supply(food,at,new(3,-1))==4,"Das Hochbeet bringt Kräuter");
		// Baskets rise separately. A cut channel, an undo or changing
		// one bed during the wave must start from the exact current size.
		var full=new GardenHarvest().Supply(7,4,true);
		Check(full.Scale(4)==Vector3.Zero && full.Scale(6)==Vector3.One,"Die Kisten füllen sich erst nach der Lieferung");
		var middle=full.Scale(4.29f);
		Check(middle.X>middle.Y && middle.Y>middle.Z && middle.Z>0,"Die Ernte füllt die Kisten nacheinander");
		var half=full.Supply(2,4.29f,true);
		Check(half.Scale(4.29f).DistanceTo(middle)<.016f && half.Scale(6)==Vector3.Up,
			"Eine unterbrochene Lieferung bleibt weich");
		Check(half.Supply(2,4.63f,true)==half,"Andere Beete lassen die Bewegung weiterlaufen");
		Check(half.Supply(5,5,false).Scale(5)==new Vector3(1,0,1),"Im Plan und im Ruhemodus ist die Auslage sofort fertig");
		Check((half.Packed & 7)==2 && half.Packed<=0x1fffff && (int)(float)half.Packed==half.Packed,
			"Drei Stände der Körbe verlustfrei in einem Kanal");
		var house=GardenIdeas.Make(9);
		var passage=new HexCoord(2,-1);
		Check(house.At(passage).Tool==Gate && !GardenProjects.Survey(house.Place(passage,new(Gate,1)))[9].Finished,
			"Abgewandtes Tor schließt den Weg");
		Check(!GardenProjects.Survey(house.Place(new(2,0),default).Place(new(3,-1),default))[9].Finished,
			"Zwei Mauern am gleichen Pfosten reichen nicht");
		for (int i=9;i<12;i++)
		{
			var sample=GardenIdeas.Make(i);
			var target=GardenProjects.Survey(sample)[i];
			Check(target.Finished,"Abschluss von "+target.Title+" · "+
				string.Join(" | ",target.Steps.Select(s=>s.Label+" "+s.Number)));
		}
	}
}
