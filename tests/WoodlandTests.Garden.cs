using Godot;
using System;
using System.Linq;

public partial class WoodlandTests
{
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
			Check(copy == plan && copy.Count == (tool == GardenTool.Erase ? 0 : 60) &&
				copy.At(new(4,-3)) == (piece.Rotates ? piece : piece with { Turn = 0 }),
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
