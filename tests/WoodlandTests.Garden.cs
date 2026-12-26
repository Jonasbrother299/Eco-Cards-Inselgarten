using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class WoodlandTests
{
	private void CheckGardenNavigation()
	{
		var map = new GardenMap();
		try
		{
			var arrows = new[] { Vector2.Up, Vector2.Down, Vector2.Left, Vector2.Right };
			foreach (var start in GardenPlan.Fields)
			{
				var reached = new HashSet<HexCoord> { start };
				var search = new Queue<HexCoord>();
				search.Enqueue(start);
				while (search.TryDequeue(out var field))
				{
					foreach (var direction in arrows)
					{
						var target = map.Navigate(field,direction);
						if (reached.Add(target)) search.Enqueue(target);
					}
				}
				Check(reached.SetEquals(GardenPlan.Fields),
					$"Von {start} aus alle Beete mit den Pfeiltasten erreichen");
			}
		}
		finally { map.Free(); }
	}

	private void CheckWalk()
	{
		var bridge = new Transform3D(new Basis(Vector3.Up,Mathf.DegToRad(-75)),new(12.55938f,0,-3.36528f));
		GardenFootpath Walk(GardenPlan design) => new(design,1.25f,Vector2.Zero,bridge,4.088f);
		// Every shared vertex of three wooden tiles needs a continuous deck.
		var hub=new HexCoord(-2,1);
		var floor=new GardenPiece(GardenTool.Boardwalk,0);
		for (int edge=0;edge<6;edge++)
		{
			var b=HexDirections.GetNeighbor(hub,edge);
			var c=HexDirections.GetNeighbor(hub,(edge+1)%6);
			var patio=new GardenPlan().Place(hub,floor).Place(b,floor).Place(c,floor);
			var wood=Walk(patio);
			var joint=(wood.Point(hub)+wood.Point(b)+wood.Point(c))/3;
			foreach (var cell in new[]{hub,b,c})
				Check(wood.Ground(joint.Lerp(wood.Point(cell),.042f))==Footing.Deck,
					"Holztritt an der gemeinsamen Ecke dreier Planken "+edge+" · "+cell);
			Check(Walk(patio.Place(c,default)).Ground(joint)==Footing.Grass &&
				Walk(patio.Place(c,new(GardenTool.Footbridge,0))).Ground(joint)==Footing.Grass,
				"Kein dreifacher Brettanschluss neben Gras oder offener Bachbrücke");
		}
		var trail = Walk(GardenIdeas.Make(0));
		Check(trail.Ground(trail.Start)==Footing.Deck && trail.Safe(trail.Start),"Am Mühlsteg losgehen");
		var view = new GardenView(trail.Start,-.25f,.2f,58,false);
		Check(view.Fits(trail) && !(view with { Seated=true }).Fits(trail),
			"Aufnahmepunkt auf dem Steg braucht festen Boden, Sitzen eine Bank");
		Check(!(view with { Ground=Vector2.Zero }).Fits(trail) &&
			!(view with { Ground=new Vector2(18,18) }).Fits(trail) &&
			!(view with { Ground=new Vector2(float.NaN,0) }).Fits(trail) &&
			!(view with { Yaw=float.NaN }).Fits(trail) && !(view with { Pitch=2 }).Fits(trail) &&
			!(view with { Fov=float.PositiveInfinity }).Fits(trail), "Unplausible Aussichtspunkte ignorieren");
		var center = trail.Move(trail.Start,trail.Forward*17);
		Check(center.Length()<2 && center.Length()>1,"Vom Steg bis zur Eiche gehen");
		var west = trail.Move(center,Vector2.Left*34);
		Check(trail.Safe(west) && west.Length()<=10.5f,"Am Ufer stehen bleiben");
		Vector2 bench = trail.Point(new(2,1));
		Check(trail.Approach(bench,out var ground) &&
			new GardenView(ground,-Mathf.Pi/3,0,45,true).Fits(trail), "Sitzplatz als Aufnahmeort");
		Check(!trail.Safe(bench) && trail.Bench(bench+Vector2.Down) is { } seat &&
			seat.Forward.X<0 && seat.Forward.Y>0, "Sitzplatz und Ausrichtung erhalten");
		Check(trail.Bench(trail.Start)==null && !trail.Safe(trail.Point(new(-2,3))),
			"Keine Fernbedienung der Bank, Brunnen ist fest");
		foreach (var turn in Enumerable.Range(0,6))
		{
			HexCoord spot = new(0,2);
			var lamp = Walk(new GardenPlan().Place(spot,new(GardenTool.Lantern,turn)));
			var bulb = lamp.Point(spot)+Vector2.Right.Rotated(-turn*Mathf.Pi/3)*.23f;
			Check(!lamp.Safe(bulb) && lamp.Approach(lamp.Point(spot),out var viewpoint) && lamp.Safe(viewpoint),
				"Freie Sicht auf die Laterne "+turn);
			var test = Walk(new GardenPlan().Place(spot,new(GardenTool.Arbor,turn)));
			Vector2 o = test.Point(spot);
			var side = Vector2.Right.Rotated(-turn*Mathf.Pi/3);
			var post = o+side*.766f;
			var far = test.Move(o,side*1.6f);
			Check(test.Safe(o) && test.Ground(o)==Footing.Rock && !test.Safe(post) &&
				far.DistanceTo(o)<1.17f, "Freier Durchgang und feste Pfosten "+turn);
		}
	}

	private void CheckGardenPostcard()
	{
		var board = new BoardData();
		board.Generate(4,default);
		int n = 0;
		foreach (var plant in new[] { PlantType.Oak,PlantType.Moss,PlantType.Flower,PlantType.Mushroom,PlantType.Birch })
			board.GetTile(new(0,n++)).PlacePlant(new PlantInstance(PlantDatabase.Get(plant),false));
		var replica = GardenPostcard.FromBoard(board,Season.Autumn,true,false);
		Check(replica.Count==4 && replica.Season==Season.Autumn && replica.Evening && !replica.Wheel &&
			replica.At(new(0,4)).Plant==PlantType.Birch && replica.At(new(0,1)).Plant==PlantType.Moss,
			"Waldpartie als Garten mit vier Pflanzen übernehmen");
		board.GetTile(new(0,1)).RemovePlantAndBlockTile(2);
		Check(GardenPostcard.FromBoard(board,Season.Winter,false,true).Count==3,
			"Nur lebende Pflanzen übernehmen");

		var folder = System.IO.Directory.CreateTempSubdirectory("gartenpost-");
		try
		{
			string path = folder.FullName.PathJoin("insel.png");
			string copy = folder.FullName.PathJoin("kopie.png");
			using var image = Image.CreateEmpty(160,96,false,Image.Format.Rgba8);
			image.Fill(new Color("2c7685"));
			image.SetPixel(79,35,Colors.Orange);
			var plan = GardenIdeas.Make(1);
			Check(GardenPostcard.Save(image,path,plan) && GardenPostcard.Read(path) == plan,
				"Postkarte mit vollständigem Inselgarten lesen");
			string viewPath = folder.FullName.PathJoin("aussicht.png");
			var view = new GardenView(new(2.84f,-1.23f),-1.304f,.033f,59,true);
			Check(GardenPostcard.Save(image,viewPath,plan,view) &&
				GardenPostcard.Read(viewPath,out var saved)==plan && saved==view,
				"Blickwinkel, Zoom und Bank in einer PNG");
			Check(GardenPostcard.Read(path,out var old)==plan && old==null, "Ältere PNG ohne Aufnahmeort");
			using var atSeat = Image.LoadFromFile(viewPath);
			Check(atSeat.GetData().SequenceEqual(image.GetData()),"Ansicht verändert keine Bildpixel");
			byte[] spot = System.IO.File.ReadAllBytes(viewPath);
			int offset = spot.AsSpan().IndexOf("ecVp"u8);
			if (offset>0) spot[offset+8] ^= 16;
			System.IO.File.WriteAllBytes(copy,spot);
			Check(offset>0 && GardenPostcard.Read(copy,out var fallback)==plan && fallback==null,
				"Bei beschädigtem Blickwinkel bleibt der Garten erhalten");
			using var photo = Image.LoadFromFile(path);
			Check(photo.GetData().SequenceEqual(image.GetData()),"Die Bildpixel bleiben unverändert");
			Check(image.SavePng(copy)==Error.Ok && GardenPostcard.Read(copy)==null,
				"Gewöhnliche Fotos enthalten keinen Entwurf");
			var bytes = System.IO.File.ReadAllBytes(path);
			bytes[104] ^= 2;
			System.IO.File.WriteAllBytes(copy,bytes);
			Check(GardenPostcard.Read(copy)==null,"Beschädigten Bauplan erkennen");
			bytes[104] ^= 2;
			System.IO.File.WriteAllBytes(copy,bytes[..^16]);
			Check(GardenPostcard.Read(copy)==null,"Unvollständige Postkarten zurückweisen");
			System.IO.File.WriteAllBytes(copy,bytes);
			Check(GardenPostcard.Read(copy)==plan,"Auch umbenannte Postkarten lassen sich importieren");
			Check(GardenPostcard.Read(path+".txt")==null && GardenPostcard.Read(null)==null,
				"Nur eine gewählte PNG lesen");
		}
		finally { folder.Delete(true); }
	}

	private void CheckGarden()
	{
		var board = new BoardData();
		board.Generate(4,default);
		var empty = new GardenPlan();
		var studio = new GardenHistory(empty);
		CheckGardenPostcard();
		CheckWalk();
		CheckGardenNavigation();
		Check(GardenPlan.Fields.Distinct().Count() == 60 &&
			GardenPlan.Fields.All(c => board.GetTile(c) != null && !c.Equals(default)),
			"Die Eiche ist von genau sechzig Gartenfeldern umgeben");
		Check(empty.Place(default,new(GardenTool.Birch,2)) == empty &&
			empty.Place(new(3,3),new(GardenTool.Birch,0)) == empty &&
			!studio.CanUndo && !studio.Change(null), "Weder Eiche noch Fluss sind bebaubar");

		foreach (var tool in Enum.GetValues<GardenTool>())
		for (int direction=0;direction<6;direction++)
		{
			var piece = new GardenPiece(tool,direction);
			var plan = new GardenPlan { Season = (Season)(direction%4), Evening = direction<3, Wheel = direction%2==1 };
			foreach (var field in GardenPlan.Fields) plan = plan.Place(field,piece);
			var copy = GardenPlan.Parse(plan.Code);
			Check(copy == plan && copy.Count == (tool == GardenTool.Erase ? 0 : piece.Quay ? 23 : 60) &&
				copy.At(new(4,-2)) == (piece.Rotates ? piece : piece with { Turn = 0 }),
				$"Garten mit {tool} in Richtung {direction} teilen");
		}
		var paving = new GardenPiece(GardenTool.Stones,0);
		var cross = empty.Stroke(new(0,-4),new(0,4),paving);
		Check(cross.Count==8 && cross.At(default).Tool==GardenTool.Erase &&
			cross.Exits(new(0,1))==32 && cross.Exits(new(0,2))==36,
			"Ein Pinselzug überspringt die Eiche und verbindet die Nachbarfelder");
		var arch = cross.Place(new(0,2),new(GardenTool.Arbor,1));
		var gap = arch.Place(new(0,2),new(GardenTool.Bench,1));
		Check(arch.Exits(new(0,2))==36 && gap.Exits(new(0,1))==0 && gap.Exits(new(0,3))==32,
			"Weg durch den Bogen, keine Platten unter der Bank");
		var landing = new HexCoord(4,-3);
		var line = empty.Stroke(landing,new(1,-3),paving)
			.Place(new(3,-3),new(GardenTool.Arbor,0))
			.Place(new(2,-2),paving).Place(new(-1,4),paving);
		Check(arch.PathsFrom(new(0,1)).Count==4 && gap.PathsFrom(new(0,1)).Count==1 &&
			gap.PathsFrom(new(0,2)).Count==0 && arch.PathsFrom(default).Count==0,
			"Auf dem Gartenplan trennen Bank und Eiche zwei Wege, der Rosenbogen verbindet sie");
		Check(line.PathsFrom(landing).SetEquals(new HexCoord[] { landing, new(3,-3), new(2,-3), new(1,-3), new(2,-2) })
			&& line.Place(new(3,-3),default).PathsFrom(landing).Count==1,
			"Nur mit dem Steg verbundene Felder zählen, auch bei Schleifen und Lücken");
		bool symmetric = true;
		foreach (var a in GardenPlan.Fields)
		foreach (var b in GardenPlan.Fields)
			if (empty.Stroke(a,b,paving)!=empty.Stroke(b,a,paving)) symmetric = false;
		Check(symmetric, "Alle 3600 Gartenstriche sind richtungsunabhängig");
		string code = empty.Code;
		Check(GardenPlan.Parse(code+"x") == null && GardenPlan.Parse(code[..^1]+"A") == null &&
			GardenPlan.Parse("Invalid-"+code[8..]) == null && GardenPlan.Parse(code[..8]+"x"+code[9..]) == null &&
			GardenPlan.Parse(null) == null && GardenPlan.Parse(" "+code+"\n") == empty,
			"Nur vollständige, gültige Gartencodes einlesen");
		var seat = empty.Place(new(0,1),new(GardenTool.Bench,-1));
		Check(studio.Change(seat) && !studio.Change(seat) && studio.CanUndo && !studio.CanRedo &&
			seat.At(new(0,1)).Turn == 5, "Bank vorwärts und rückwärts drehen");
		studio.Undo();
		Check(studio.Now == empty && studio.CanRedo, "Garten zurück");
		studio.Redo();
		Check(studio.Now == seat && !studio.CanRedo, "Garten wiederherstellen");
		studio.Undo();
		Check(studio.Change(empty with { Evening = true }) && !studio.CanRedo, "Neuer Entwurf nach Rücknahme");
		for (int i=0;i<110;i++) studio.Change(studio.Now with { Wheel = !studio.Now.Wheel });
		for (int i=0;i<100;i++) studio.Undo();
		Check(!studio.CanUndo && studio.CanRedo, "Begrenzte Gartenchronik");
	}
}
