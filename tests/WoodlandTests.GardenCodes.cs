using Godot;
using System;
using System.Linq;
using System.IO;

public partial class WoodlandTests
{
	private void CheckGardenCodes()
	{
		// In the newest envelope the first 64 IDs and the entire style
		// alphabet retain their exact columns. Only slot 3 gets a page bit.
		string oldRow="Garten3-l7r8..9E85xP2"+new string('.',168);
		var oldTown=GardenPlan.Parse(oldRow);
		var newer=GardenPlan.Parse(oldRow.Replace("Garten3-","Garten4-"));
		Check(oldTown?.Count==4 && newer==oldTown && newer.Code==oldRow &&
			newer.At(new(-4,3)).Drawbridge,"Alle früheren Nummern bleiben in den neuen Umschlägen lesbar");
		foreach (string bad in new[]{"7r!","7rA","7rV","7rW","7r_","7s8","7u8","7r ","7rZ"})
			Check(GardenPlan.Parse(oldRow.Replace("Garten3-","Garten4-").Replace("7r8",bad))==null,
				"Kein Übertrag von Winkel, Farbe oder Rand in die Nachbarspalte "+bad);
		Check(GardenPlan.Parse("Garten1-8y"+new string('.',59))==null &&
			GardenPlan.Parse(oldRow.Replace("7r8","7rG"))==null,"Sechste Drehung und neue Kennung in alten Codes ablehnen");

		// Extended symbols retain three low bits for the six rotations.
		// The next three select a tint. No combination lengthens a card.
		string terrace = "Garten2-8E8VrgL"+new string('.',114);
		var terracePlan=GardenPlan.Parse(terrace);
		Check(terracePlan?.Count==3 && terracePlan.Code==terrace &&
			terracePlan.At(new(-4,0)).Tool==GardenTool.Tulip && terracePlan.At(new(-4,1)).Turn==5 &&
			terracePlan.At(new(-4,2)).Turn==5,"Farbige Tulpe, Pavillon und Bachbrücke unabhängig aus dem Code lesen");
		Check(GardenPlan.Parse(terrace.Replace("E8","E9"))==null &&
			GardenPlan.Parse(terrace.Replace("E8","18"))==null &&
			GardenPlan.Parse(terrace.Replace("Vr","Vu"))==null,
			"Keine Farbe für Moos, keine unbekannte Farbe und keine Drehung für Tulpen");

		Check(GardenPaint.Models.Length==50 && GardenPaint.Models.Select(x=>x.Tool).Distinct().Count()==50,
			"50 Werkzeuge mit eigenem Farbauftrag");
		foreach (var (tool,target) in GardenPaint.Models)
		for (int shade=1;shade<=6;shade++)
		{
			var piece=new GardenPiece(tool,5,shade).Normalized();
			var bed=piece.Quay ? new HexCoord(4,-2) : new HexCoord(1,1);
			var plan1=new GardenPlan().Stamp(bed,piece,GardenPattern.Wreath);
			var swapped=plan1.Swap(bed,new(0,4));
			Check(piece.Tint==shade && GardenPaint.Ink(piece)==target*8+shade &&
				swapped.At(new(0,4))==piece && GardenPlan.Parse(swapped.Code)==swapped &&
				swapped.Code.Length==((int)tool>=64?189:129) && GardenPlan.Fields.Count(p=>swapped.At(p).Tint==shade)==6,
				"Farbe in Drehung, Versetzen und Code "+tool+" "+shade);
		}
		var gap = GardenProps.SpanInk(new(GardenTool.Arbor,0,5),new(GardenTool.Pavilion,2,1),1);
		Check(gap==default,"Rosenfarbe und Dachglasur lassen den Weg unberührt");
		var mixed = GardenProps.SpanInk(new(GardenTool.Boardwalk,0,3),new(GardenTool.Footbridge,1,1),1);
		Check(mixed.B==11 && mixed.A==521,"Eine Verbindung kann an beiden Enden einen anderen Anstrich haben");
		Check(terracePlan.At(new(-4,1)).Tint==6 && terracePlan.At(new(-4,2)).Tint==2,
			"Farben und Winkel getrennt auslesen");

		// Literal positions in the public interchange format. The first
		// two beds on the west bank hold lavender and a turned footbridge.
		const string old = "Garten1-8.4324431622654355R42111212253158564721S254326529262S2122524.";
		Check(GardenPlan.Parse(old)?.Code==old, "Postkarte Rosensteg aus 1.2 unverändert öffnen");
		string modern = "Garten2-8A.g5"+new string('.',116);
		var plan = GardenPlan.Parse(modern);
		Check(plan?.Count==2 && (int)plan.At(new(-4,0)).Tool==10 &&
			(int)plan.At(new(-4,1)).Tool==42 && plan.At(new(-4,1)).Turn==5,
			"Lavendel und gedrehte Bachbrücke unabhängig aus dem Gartencode lesen");
		Check(plan.Code==modern && plan.Place(new(-4,1),default).Place(new(-4,0),default).Code==
			"Garten1-8"+new string('.',60),"Ohne neue Bauteile lässt sich der Garten wieder mit 1.2 teilen");
		foreach (string bad in new[] { modern+"z",modern[..^1],modern.Replace("g5","g6"),
			modern.Replace("A.",".1"),modern.Replace("g5","t7"),modern.Replace("g5","g "),
			modern.Replace("2-8","2-z"),modern.Replace("2-8","1-8"),modern.Replace("A.","Ä."),
			modern.Replace("A.","A1"),modern.Replace("g5","g/") })
			Check(GardenPlan.Parse(bad)==null,"Unzulässiges Feld oder Wetter im langen Gartencode");
		string rain = modern.Replace("2-8","2-O");
		string mist = modern.Replace("2-8","2-e");
		Check(GardenPlan.Parse(rain)?.Code==rain && GardenPlan.Parse(mist)?.Code==mist &&
			GardenPlan.Parse(mist)!=GardenPlan.Parse(rain),"Schauer und Nebel getrennt übertragen");

		// Exercise PNG I/O on the same long plan, including the chunk after it.
		var dir = Directory.CreateTempSubdirectory("wasserweg-");
		try
		{
			string path = Path.Combine(dir.FullName,"Brücke.png");
			using var image = Image.CreateEmpty(32,32,false,Image.Format.Rgba8);
			image.Fill(new Color("3babc1"));
			GardenView point = new(new(-3.1f,2),1.2f,.21f,48,false);
			Check(GardenPostcard.Save(image,path,plan,point) &&
				GardenPostcard.Read(path,out var eye)==plan && eye==point,
				"Neue Bauten und Kamerastand gemeinsam in einer Postkarte");
			var air=new FlightView(3,new(-4,1),.612f,-9,2);
			string movie=Path.Combine(dir.FullName,"Rundflug.png");
			Check(GardenPostcard.Save(image,movie,terracePlan,null,air) &&
				GardenPostcard.Read(movie,out var walk,out var trip)==terracePlan && walk==null && trip==air &&
				GardenPostcard.Read(movie)==terracePlan,"Flug durch den farbigen Garten versenden");
			Check(GardenPostcard.Read(path,out var portrait,out var flight)==plan && portrait==point && flight==null,
				"Spaziergang und Flug getrennt lesen");
			using var edited=Image.LoadFromFile(movie);
			Check(edited.GetData().SequenceEqual(image.GetData()),"Flugdaten erhalten alle Bildpunkte");
			var yearPath=Path.Combine(dir.FullName,"Jahresflug.png");
			var yearView=air with { Year=true };
			var grove=GardenIdeas.Make(14);
			Check(GardenPostcard.Save(image,yearPath,grove,null,yearView) &&
				GardenPostcard.Read(yearPath,out var visitor,out var moment)==grove &&
				visitor==null && moment==yearView,"Jahreslauf und Beetränder in derselben Postkarte");
			foreach (var mode in new[]{GardenOuting.Boat,GardenOuting.Bow,GardenOuting.Tower})
			{
				bool tower=mode==GardenOuting.Tower;
				var field=tower?new HexCoord(2,2):new HexCoord(-1,4);
				var boat=new GardenPass(mode,field,tower?0:.31325f);
				var view=new GardenView(Vector2.Zero,-1.9364f,-.2433f,57,false,boat);
				var harbor=GardenIdeas.Make(15);
				string card=Path.Combine(dir.FullName,mode+".png");
				var walkPath=new GardenFootpath(harbor,1.25f,Vector2.Zero,Transform3D.Identity,0);
				var other=new GardenFootpath(new GardenPlan(),1.25f,Vector2.Zero,Transform3D.Identity,0);
				Check(view.Fits(walkPath) && !view.Fits(other) && GardenPostcard.Save(image,card,harbor,view) &&
					GardenPostcard.Read(card,out var fromBoat,out var fromFlight)==harbor && fromBoat==view &&
					fromFlight==null,"Postkarte mit richtigem Anleger, Blick und Fahrtposition "+mode);
				foreach (var invalid in new[]{boat with { Berth=GardenShore.Landing },
					boat with { Berth=new(int.MaxValue,int.MinValue) }, boat with { Mode=(GardenOuting)26 },
					boat with { Progress=float.NaN }, boat with { Progress=-.1f }, boat with { Progress=1.5f }})
					Check(!(view with { Pass=invalid }).InRange,"Fehlerhafte Position an Bord "+mode);
				Check(!(view with { Seated=true }).InRange,"Kein doppelter Sitzplatz bei Ausflügen");
			}
			var art=File.ReadAllBytes(movie);
			int marker=art.AsSpan().IndexOf("ecVp"u8);
			Check(marker>0,"Flug hat einen eigenen Aufnahmeort");
			art[marker+6]^=1;
			File.WriteAllBytes(movie,art);
			Check(GardenPostcard.Read(movie,out var stand,out var off)==terracePlan && stand==null && off==null,
				"Bei beschädigtem Blickwinkel bleibt der Bauplan lesbar");
			foreach (var invalid in new[]{air with { Shot=4 },air with { Selection=new(4,4) },
				air with { Selection=new(int.MinValue,0) },air with { Progress=float.NaN },
				air with { Zoom=float.PositiveInfinity },air with { Progress=2 },air with { Rate=-1 }})
				Check(!invalid.InRange,"Keine unmöglichen Kameradaten übernehmen");
			using var copy = Image.LoadFromFile(path);
			Check(copy.GetData().SequenceEqual(image.GetData()), "Langer Code ändert die Pixel nicht");
			var bytes = File.ReadAllBytes(path);
			foreach (int n in new[]{ 33,36,37,44,106,178,187 })
			{
				bytes[n]^=1;
				File.WriteAllBytes(path,bytes);
				Check(GardenPostcard.Read(path)==null,"Beschädigten langen Plan nicht laden "+n);
				bytes[n]^=1;
			}
			File.WriteAllBytes(path,bytes[..120]);
			Check(GardenPostcard.Read(path)==null, "Abgeschnittene lange Postkarte");
		}
		finally { dir.Delete(true); }

		var pathPlan = new GardenPlan();
		for (int i=1;i<=4;i++)
			pathPlan=pathPlan.Place(new(0,i),new((GardenTool)new[]{5,28,42,31}[i-1],0));
		Check(pathPlan.PathsFrom(new(0,1)).Count==4 && pathPlan.Exits(new(0,3))==36,
			"Steinweg, Holzweg, Bachbrücke und Pavillon bilden durchgängige Wege");
	}
}
