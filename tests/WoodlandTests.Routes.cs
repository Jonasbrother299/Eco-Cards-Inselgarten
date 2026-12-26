using System;
using System.Linq;
using static GardenTool;

public partial class WoodlandTests
{
	private void CheckRoutes()
	{
		var free=new GardenPlan { Season=Season.Winter,Evening=true,Weather=GardenWeather.Shower };
		HexCoord west=new(-2,1), middle=new(0,1), east=new(2,1);
		GardenPiece wood=new(Boardwalk,0,3,GardenRim.Crocus);
		var route=GardenRoute.Join(free,wood,true,west,east);
		Check(route.CanBuild && route.Changes==5 && route.Cells.Count==5 &&
			route.Plan.PathsFrom(west).Contains(east),"Fünf Felder schnurgerade vom Start bis zum Ziel");
		Check(route.Cells.All(p=>route.Plan.At(p)==wood) && route.Plan.Season==free.Season &&
			route.Plan.Evening && route.Plan.Weather==free.Weather && free.Count==0,
			"Farbe und Rand reisen mit, der Ausgangsgarten bleibt erhalten");
		Check(GardenPlan.Parse(route.Plan.Code)==route.Plan,"Weg mit Rand und Farbe austauschbar");
		var repeat=GardenRoute.Join(route.Plan,wood,true,east,west);
		Check(repeat.Valid && !repeat.CanBuild && repeat.Plan==route.Plan && repeat.Changes==0,
			"Doppeltes Bauen braucht keinen Rückgängig-Schritt");
		var oak=GardenRoute.Join(free,new(Stones,0),true,new(-4,0),new(4,0));
		Check(oak.Valid && oak.Cells.Count==10 && !oak.Cells.Contains(default) &&
			oak.Plan.PathsFrom(new(-4,0)).Contains(new(4,0)),"Weg um die Eiche bis zur Gegenseite");
		Check(oak.Plan==GardenRoute.Join(free,new(Stones,0),true,new(-4,0),new(4,0)).Plan,
			"Die gleiche Planung führt stets zum gleichen Ergebnis");
		var decorated=free.Place(west,new(Erase,0,0,GardenRim.Light)).Place(middle,new(Apple,0,0,GardenRim.Wicker))
			.Place(east,new(Pavilion,2,6,GardenRim.Star));
		var detour=GardenRoute.Join(decorated,wood,true,west,east);
		Check(detour.Valid && detour.Cells.Count>5 && detour.Plan.At(west).Rim==GardenRim.Light &&
			detour.Plan.At(middle)==decorated.At(middle) && detour.Plan.At(east)==decorated.At(east),
			"Beet umgehen und vorhandene Ränder sowie Pavillon schützen");
		var houses=free.Place(west,new(Cottage,1,1)).Place(east,new(Market,4,3));
		var doors=GardenRoute.Join(houses,wood,true,west,east);
		Check(doors.Valid && doors.Changes==3 && doors.Plan.At(west)==houses.At(west) &&
			doors.Plan.At(east)==houses.At(east) && doors.Cells.First().Equals(new(-1,1)) &&
			doors.Cells.Last().Equals(new(1,1)),"Von Tür zu Tür, nicht durch die Wand");
		var stairs=free.Place(new(-4,1),new(Greenhouse,4));
		var blocked=GardenRoute.Join(stairs,wood,true,new(-4,1),east);
		Check(!blocked.Valid && blocked.Plan==stairs && blocked.Cells.Count==0,"Tür am Wasser braucht einen freien Vorplatz");

		HexCoord stream=new(1,1),spring=new(1,0),wheel=new(1,2);
		var brook=free.Place(spring,new(Spring,0)).Place(stream,new(Channel,0,0,GardenRim.Feather))
			.Place(wheel,new(Waterwheel,0));
		var deck=GardenRoute.Join(brook,wood,true,west,east);
		Check(deck.CanBuild && deck.Bridges==1 && deck.Gates==0 && deck.Plan.At(stream).Tool==Footbridge &&
			deck.Plan.At(stream).Rim==GardenRim.Feather && deck.Plan.Exits(stream)==9 &&
			deck.Plan.PathsFrom(west).Contains(east) && new GardenWater(deck.Plan).Flows(wheel),
			"Bachbrücke automatisch drehen, Zulauf und Ufer erhalten");
		var bank=GardenRoute.Join(brook,wood,false,west,east);
		Check(bank.Valid && bank.Bridges==0 && bank.Plan.At(stream)==brook.At(stream) &&
			bank.Plan.PathsFrom(west).Contains(east),"Auf Wunsch ohne Umbau am Bach entlang");
		var road=free.Stroke(west,east,wood).Stroke(west,east,wood,rimOnly:true).Place(spring,new(Well,0)).Place(wheel,new(Waterwheel,1));
		var water=GardenRoute.Join(road,new(Channel,0),true,spring,wheel);
		Check(water.CanBuild && water.Changes==1 && water.Bridges==1 && water.Plan.Exits(stream)==9 &&
			water.Plan.At(stream).Tint==3 && water.Plan.At(stream).Rim==GardenRim.Crocus &&
			water.Plan.PathsFrom(west).Contains(east) && new GardenWater(water.Plan).Running==1,
			"Der Bach quert einen fertigen Holzweg unter einer farblich passenden Brücke");
		var yard=free.Stroke(spring,wheel,new(Wall,0));
		var door=GardenRoute.Join(yard,wood,true,west,east);
		Check(door.Valid && door.Gates==1 && door.Plan.At(stream).Tool==Gate && door.Plan.Exits(stream)==9 &&
			door.Plan.At(stream).Railing(door.Plan.At(spring),2) && door.Plan.At(stream).Railing(door.Plan.At(wheel),5),
			"Tor verbindet die Mauer und öffnet in Wegrichtung");
		var fence=GardenRoute.Join(free.Stroke(west,east,wood),new(Fence,0,1),true,spring,wheel);
		Check(fence.CanBuild && fence.Gates==1 && fence.Plan.Exits(stream)==9 &&
			fence.Plan.PathsFrom(west).Contains(east) && fence.Plan.At(stream).Railing(fence.Plan.At(spring),2),
			"Zaun quert den Weg am passenden Scharnier");
		var junction=road.Place(new(2,0),new(Stones,0));
		var safe=GardenRoute.Join(junction,new(Channel,0),true,spring,wheel);
		Check(safe.Plan.At(stream)==junction.At(stream) && safe.Plan.Exits(stream)==junction.Exits(stream),
			"Keine Brücke darf eine Kreuzung kappen");
		var knots=GardenRoute.Join(free,new(Garland,0,2),true,west,new(-2,3),new(0,3),east);
		Check(knots.Valid && knots.Cells.Contains(new(-2,3)) && knots.Cells.Contains(new(0,3)) &&
			knots.Cells.All(p=>knots.Plan.At(p).Tool==Garland),"Eine Lichterkette über mehrere Wegpunkte ziehen");
		var partial=GardenRoute.Join(brook,wood,true,west,middle,wheel);
		Check(!partial.Valid && !partial.CanBuild && partial.Plan==brook && partial.Changes==0 && partial.Cells.Count==0,
			"Bei einem unzulässigen letzten Punkt auch keine halbe Strecke");
		Check(!GardenRoute.Join(free,wood,true,west,default).Valid &&
			!GardenRoute.Join(free,wood,true,new(int.MinValue,4),west).Valid &&
			!GardenRoute.Join(free,new(Lotus,0),true,west,east).Valid &&
			!GardenRoute.Join(free,wood,true,east).Valid,"Nur erlaubte Materialien und Punkte");
	}

	private void CheckRouteNetworks()
	{
		var rng=new Random(8237);
		var brushTypes=GardenRoute.Materials;
		int success=0, encountered=0;
		GardenTool[] pool={Stones,Erase,Boardwalk,Wall,Fence,Gate,Channel,Erase,Boardwalk,Erase,
			Hedge,Garland,Footbridge,Channel,Erase,Channel,Lotus,Lantern,Rose,Market};
		for (int round=0;round<75;round++)
		{
			var board=new GardenPlan();
			var cells=GardenPlan.Fields;
			foreach (var cell in cells)
				if (rng.Next(4)!=0)
					board=board.Place(cell,new(pool[rng.Next(pool.Length)],rng.Next(6),rng.Next(7),(GardenRim)rng.Next(10)));
			var empty=cells.Where(c=>board.At(c).Tool==Erase).ToArray();
			for (int k=0;k<14;k++)
			{
				var brush=new GardenPiece(brushTypes[k%brushTypes.Length],0,2,GardenRim.Light);
				var stops=new HexCoord[2+(k%2)];
				for (int i=0;i<stops.Length;i++)
					stops[i]=empty[rng.Next(empty.Length)];
				var solution=GardenRoute.Join(board,brush,true,stops);
				if (!solution.CanBuild)
				{
					Check(board==solution.Plan,"Unvollständige Vorschau verwerfen");
					continue;
				}
				success++;
				encountered+=solution.Gates+solution.Bridges;
				bool legal=solution.Cells.First().Equals(stops[0]) && solution.Cells.Last().Equals(stops[^1]);
				for (int i=1;i<solution.Cells.Count;i++)
				{
					var from=solution.Cells[i-1];
					var to=solution.Cells[i];
					int edge=Array.FindIndex(HexDirections.Directions,d=>d.Q==to.Q-from.Q && d.R==to.R-from.R);
					var a=solution.Plan.At(from);
					var b=solution.Plan.At(to);
					legal &= edge>=0 && (brush.Water?GardenWater.Linked(a,b):brush.Path?a.Road(b,edge):
						brush.Lamp?a.Cord(b):a.Railing(b,edge));
				}
				Check(legal,$"Alle Glieder der Strecke verbinden sich ({k} in {round})");
				bool protectedBeds=true;
				foreach (var at in cells)
				{
					var old=board.At(at);
					var now=solution.Plan.At(at);
					if (old==now) continue;
					protectedBeds &= old.Rim==0 || old.Rim==now.Rim;
					if (old.Tool==Erase || old.Tool==now.Tool) continue;
					protectedBeds &= now.Tool switch
					{
						Footbridge=>old.Tool is Channel or Stones or Boardwalk,
						Gate=>old.Tool is Fence or Wall or Stones or Boardwalk,
						_=>false
					};
					protectedBeds &= (board.Exits(at)&~solution.Plan.Exits(at))==0;
					protectedBeds &= (board.Paving(at)&~solution.Plan.Paving(at))==0;
					protectedBeds &= (GardenWater.Outlets(board,at)&~GardenWater.Outlets(solution.Plan,at))==0;
					for (int edge=0;edge<6;edge++)
					{
						var p=HexDirections.GetNeighbor(at,edge);
						if (old.Railing(board.At(p),edge)) protectedBeds &= now.Railing(solution.Plan.At(p),edge);
					}
				}
				Check(protectedBeds,$"Bestehende Verbindungen und Ränder erhalten ({k} in {round})");
			}
		}
		Check(success>150 && encountered>5,"Fälle mit mehreren Wegpunkten und Kreuzungen wurden geprüft");
	}

	private void CheckDoorsteps()
	{
		var at=new HexCoord(1,1);
		foreach (var building in new[]{Cottage,Market,Greenhouse,Windtower})
		foreach (var walk in new[]{Stones,Boardwalk})
		for (int edge=0;edge<6;edge++)
		{
			var next=HexDirections.GetNeighbor(at,edge);
			var plan=new GardenPlan().Place(at,new(building,(edge+1)%6)).Place(next,new(walk,0));
			var path=new GardenFootpath(plan,1.25f,Godot.Vector2.Zero,Godot.Transform3D.Identity,0);
			var front=path.Point(at);
			var end=path.Point(next);
			var ground=walk==Boardwalk?Footing.Deck:Footing.Rock;
			Check(path.Ground(front.Lerp(end,.47f))==ground && path.Ground(front.Lerp(end,.57f))==ground,
				$"{walk} ohne Unterbrechung bis vor die Tür ({building} {edge})");
			Check(plan.Exits(next)==0 && plan.PathsFrom(next).Count==1,"Haus bleibt außerhalb des begehbaren Netzes");
			var side=new GardenFootpath(plan.Place(at,new(building,(edge+2)%6)),1.25f,Godot.Vector2.Zero,
				Godot.Transform3D.Identity,0);
			Check(side.Ground(front.Lerp(end,.47f))==Footing.Grass && side.Ground(front.Lerp(end,.57f))==Footing.Grass,
				"Wege enden vor der Tür, nie an der Seitenwand");
		}
	}
}
