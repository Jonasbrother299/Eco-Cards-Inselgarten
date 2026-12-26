using Godot;
using System;
using System.IO;
using System.Linq;
using static GardenTool;

public partial class WoodlandTests
{
	private void CheckWharves()
	{
		var bridge=new Transform3D(new Basis(Vector3.Up,Mathf.DegToRad(-75)),new(12.55938f,0,-3.36528f));
		GardenFootpath Walk(GardenPlan design) => new(design,1.25f,Vector2.Zero,bridge,4.088f);
		var land=new HexCoord(4,-3);
		var middle=new HexCoord(2,0);
		foreach (var kind in new[]{Iris,Lotus,Marigold,Windtower})
		{
			var path=Walk(new GardenPlan().Place(middle,new(kind,0)));
			var at=path.Point(middle);
			Check(!path.Safe(at) && path.Approach(at,out var eye) && path.Safe(eye),
				"Umgehbares Beet und freie Sicht für "+kind);
		}
		foreach (var cell in GardenPlan.Fields)
		{
			if (!GardenShore.Free(cell)) continue;
			Vector2 forward=GardenShore.Forward(cell);
			Vector2 cross=new(forward.Y,-forward.X);
			foreach (var tool in new[]{Pier,Seabench,Skiff,Boathouse,Beacon})
			{
				var plan=new GardenPlan().Place(cell,new(tool,0));
				var path=Walk(plan);
				var o=path.Point(cell);
				Check(path.Approach(o,out var foot) && path.Safe(foot) && (foot-o).Dot(forward)>.37f &&
					path.Ground(foot)==Footing.Deck,"Tab auf dem Steg "+cell+" "+tool);
				var turn=path.Move(o,forward*1.16f);
				Check(turn.DistanceTo(o+forward*1.16f)<.001f && path.Ground(turn)==Footing.Deck,
					"Lückenlos vom Rasen zum Anleger "+cell+" "+tool);
				bool boat=tool is Skiff or Boathouse;
				var head=o+forward*2.355f;
				if (tool==Seabench)
				{
					var seat=path.Bench(foot);
					Check(seat.HasValue && seat.Value.Center.DistanceTo(head)<.001f &&
						seat.Value.Forward.Dot(forward)>.999f && !path.Safe(head) &&
						new GardenView(foot,Mathf.Atan2(forward.X,forward.Y),-.11f,62,true).Fits(path),
						"Sitzplatz mit Blick aufs Wasser und gültiger Postkarte "+cell);
				}
				if (tool==Beacon)
				{
					Check(!path.Safe(o+forward*2.794f) && path.Safe(o+forward*1.917f),
						"Bis zur Tür des Leuchtturms "+cell);
				}
				if (boat)
				{
					Check(!path.Safe(head+cross*.36f) && !path.Safe(head) && path.Safe(head-cross*.483f),
						"Die offene Bootsbucht liegt neben den Planken "+cell);
					turn=path.Move(turn,-cross*.433f);
				}
				if (boat || tool==Pier)
				{
					var stop=path.Move(turn,forward*6);
					Check((stop-o).Dot(forward)>3.05f && (stop-o).Dot(forward)<3.715f &&
						path.Safe(stop) && path.Ground(stop)==Footing.Deck &&
						!path.Safe(stop+forward*.25f), "Am Rand endet der Weg "+cell+" "+tool);
				}
				if (cell.Q==0 && cell.R==4)
				{
					var flight=new GardenFlight(plan,1.25f,land,cell);
					var focus=flight.Frame(GardenFlight.Focus,.23f);
					Check(new Vector2(focus.Target.X,focus.Target.Z).DistanceTo(head)<.612f,
						"Fokus im Rundflug über dem Stegende "+tool);
				}
			}
		}
	}

	private void CheckHarbour()
	{
		var empty=new GardenPlan();
		var pier=new GardenPiece(Pier,0);
		var land=new HexCoord(4,-3);
		var dock=new HexCoord(-4,1);
		Check((int)Iris==55 && (int)Beacon==63 && GardenPiece.Count==64 && GardenPiece.Pages[6]=="Ufer",
			"Neun Uferwerkzeuge belegen die letzten sechs Bit des Werkzeugcodes");
		var harbour=GardenPlan.Parse("Garten2-8x.y.z.-._.t.u.v.w."+new string('.',102));
		Check(harbour!=null && harbour.Count==9,"Ruderboot, Bootshaus, Turm und Pflanzen auf derselben Karte");
		for (int i=1;i<=9;i++)
		{
			var obj=new GardenPiece(GardenPiece.Slot(6,i),0);
			Check((int)obj.Tool==54+i && GardenPiece.Page(obj.Tool)==6 && obj.Pool==(i<=3) &&
				obj.Water==(i<=3) && obj.Quay==(i>=5) && !obj.Powered,"Eigene Regalfächer für die neuen Bauten "+i);
		}
		var garden=new GardenPlan();
		foreach (var cell in GardenPlan.Fields)
		{
			var trial=empty.Place(cell,pier);
			bool bank=GardenGroup.Range(cell)==4 && !cell.Equals(land);
			Check((trial.Count==1)==bank && GardenPlan.Parse(trial.Code)==trial,
				"Stege nur am offenen Ufer "+cell);
			if (bank)
			{
				garden=garden.Place(cell,new(Skiff,0,2,GardenRim.Light));
				Check((GardenEdging.Mask(garden,cell)&(1<<GardenShore.Facing(cell)))==0,
					"Windlichter lassen den Weg zum Ruderboot frei "+cell);
			}
		}
		Check(garden.Count==23 && GardenPlan.Parse(garden.Code)==garden,"Dichtes Hafenufer mit freier Mühlenbrücke");
		var source=new HexCoord(-3,1);
		var stem=empty.Place(dock,pier).Place(source,new(Stones,0));
		Check(stem.PathsFrom(source).Contains(dock) && stem.Swap(dock,source)==stem && stem.Swap(source,dock)==stem,
			"Seesteg mit Anschluss, beim ungültigen Tausch gehen weder Weg noch Steg verloren");
		var moved=stem.Swap(dock,new(0,4));
		Check(moved.At(dock).Empty && moved.At(new(0,4))==pier && moved.Count==2,"Steg am neuen Ufer drehen");
		string inland="Garten2-8"+new string('.',12)+"z."+new string('.',106);
		string bridge="Garten2-8"+new string('.',112)+"_."+new string('.',6);
		Check(GardenPlan.Parse(inland)==null && GardenPlan.Parse(bridge)==null,"Gartencode hält die Landefläche und das Innere frei");

		Span<(HexCoord At,GardenPiece Brush)> ghosts=stackalloc (HexCoord,GardenPiece)[6];
		Check(GardenPlan.Copies(land,pier,GardenPattern.Mirror,ghosts)==0 &&
			GardenPlan.Copies(dock,pier,GardenPattern.Mirror,ghosts)==1 &&
			GardenPlan.Copies(new(-4,3),pier,GardenPattern.Wreath,ghosts)==5 &&
			empty.Stamp(land,pier,GardenPattern.Wreath)==empty &&
			empty.Stamp(new(-4,3),pier,GardenPattern.Wreath).Count==5,
			"Vorschau und Stempel schützen den Brückenkopf auch bei einem Sechserkranz");

		var capture=GardenGroup.Capture(stem,dock,1);
		var blocked=capture.AtTarget(empty,new(-2,1),true);
		Check(!blocked.Fits && blocked.Preview==empty && blocked.Shore && !blocked.CanSet,
			"Ein Ufer außerhalb der Küste verhindert das Setzen der ganzen Gruppe");
		var dir=Directory.CreateTempSubdirectory("ufergruppe-");
		try
		{
			string id=Path.Combine(dir.FullName,"anleger.txt");
			var file=new GardenSlot(id,relative:true);
			Check(file.Save(capture.Pack()),"Kaimauer relativ zum Mittelpunkt ablegen");
			var group=GardenGroup.Open(new GardenSlot(id,relative:true).Plan);
			Check(group!=null && group.AtTarget(empty,dock,false).Preview==stem &&
				group.Rotate().Rotate().Rotate().AtTarget(empty,new(4,-1),false).CanSet,"Eine gedrehte Hafengruppe am anderen Ufer");
		}
		finally { dir.Delete(true); }

		var stream=empty.Place(new(1,0),new(Spring,0)).Place(new(2,0),new(Iris,0))
			.Place(new(2,1),new(Lotus,0)).Place(new(1,2),new(Marigold,0)).Place(new(1,3),new(Waterwheel,0));
		var water=new GardenWater(stream);
		Check(water.Total==5 && water.Wet==5 && water.Running==1 && GardenWater.Banks(stream,new(2,1))==20 &&
			!new GardenWater(stream.Place(new(2,1),default)).Flows(new(1,3)),
			"Wasserpflanzen bilden gemeinsame Ufer und versorgen das Rad");
	}
}
