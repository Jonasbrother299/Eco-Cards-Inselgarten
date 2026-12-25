using Godot;
using System;
using System.Linq;

public partial class WoodlandTests
{
	private void CheckGarden()
	{
		var board = new BoardData();
		board.Generate(4,default);
		var empty = new GardenPlan();
		var studio = new GardenHistory(empty);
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
