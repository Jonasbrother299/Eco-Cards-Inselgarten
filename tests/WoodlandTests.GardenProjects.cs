using Godot;
using System;
using System.IO;
using System.Linq;
using static GardenTool;

public partial class WoodlandTests
{
	private void CheckGardenProjects()
	{
		var empty=new GardenPlan();
		var blank=GardenProjects.Survey(empty);
		Check(blank.Length==24 && blank.All(p=>p.Progress==0 && p.Steps.Length==3),"24 freie Vorhaben, ein leeres Blatt");
		Check(blank.Select(p=>p.Title).Distinct().Count()==24,"Eigene Ziele und Titel");
		int[] examples={8,3,3,4,5,7,6};
		for (int i=0;i<examples.Length;i++)
		{
			var idea=GardenIdeas.Make(examples[i]);
			var project=GardenProjects.Survey(idea)[i];
			Check(project.Finished && project.Progress==3,"Erreichbar in "+GardenIdeas.Titles[examples[i]]+" · "+
				project.Title+" · "+string.Join(" | ",project.Steps.Select(t=>t.Label+" "+t.Value)));
		}
		var river=GardenIdeas.Make(3);
		var dry=river.Place(new(3,-4),default);
		Check(GardenProjects.Survey(dry)[2].Progress==0,"Stillstehende Räder, Fontänen und Brunnen zählen nicht");
		Check(!GardenProjects.Survey(river.Place(new(2,-1),new(Footbridge,1)))[1].Finished,
			"Ein falsch gedrehter Übergang trennt den Pavillon ab");
		var wreath=empty.Stamp(new(0,1),new(Tulip,0),GardenPattern.Wreath);
		Check(GardenProjects.Survey(wreath)[0].Progress==1,"Der Kranz allein erfüllt nur das erste Ziel");
		var night=GardenIdeas.Make(5) with { Evening=false };
		Check(!GardenProjects.Survey(night)[4].Finished,"Lichterfest erst am Abend");
		var fog=GardenIdeas.Make(6);
		Check(!GardenProjects.Survey(fog with { Weather=GardenWeather.Clear })[6].Finished,
			"Kein Nebel ohne Wetterwechsel");

		var alley=empty.Stroke(new(4,-3),new(1,0),new(Stones,0))
			.Place(new(0,1),new(Arbor,0)).Place(new(2,-1),new(Arbor,2))
			.Stroke(new(3,-3),new(0,0),new(Hedge,0)).Place(new(-1,0),new(Hedge,0))
			.Place(new(-1,1),new(Hedge,0)).Place(new(0,-1),new(Hedge,0))
			.Place(new(2,0),new(Bench,2)).Place(new(1,1),new(Swing,2));
		Check(GardenProjects.Survey(alley)[7].Finished,"Zwei Rosenbögen, zusammenhängende Hecke und Sitzplätze am Weg");
		Check(!GardenProjects.Survey(alley.Place(new(1,-1),default).Place(new(-4,1),new(Hedge,0)))[7].Finished,
			"Verstreute Hecken füllen keine Lücke");
		var village=empty.Stamp(new(0,3),new(Windmill,0),GardenPattern.Triple)
			.Place(new(0,1),new(Spring,0)).Place(new(1,1),new(Waterwheel,0))
			.Place(new(-1,1),new(Waterwheel,0))
			.Stroke(new(1,-2),new(-2,1),new(Garland,0));
		Check(GardenProjects.Survey(village)[8].Finished,"Das Mühlendorf ist aus eigener Hand erreichbar");
		Check(!GardenProjects.Survey(village.Place(new(0,1),default))[8].Finished,
			"Ein Rad ohne Wasser reicht für das Mühlendorf nicht");

		if (blank.Length==24 && GardenIdeas.Titles.Length==24)
		{
			for (int id=12;id<15;id++)
			{
				var idea=GardenIdeas.Make(id);
				var project=GardenProjects.Survey(idea)[id];
				Check(idea.Code.StartsWith("Garten3-") && project.Finished && idea.Count>=46,
					"Zweite Ebene und alle Ziele in "+project.Title+" · "+
					string.Join(" | ",project.Steps.Select(t=>t.Label+" "+t.Value)));
				var old=idea;
				foreach (var cell in GardenPlan.Fields)
					old=old.Stamp(cell,default,0,rimOnly:true);
				Check(!GardenProjects.Survey(old)[id].Finished,"Das Projekt braucht passende Ränder in "+project.Title);
			}
			for (int id=15;id<18;id++)
			{
				var idea=GardenIdeas.Make(id);
				var project=GardenProjects.Survey(idea)[id];
				Check(project.Title==GardenIdeas.Titles[id] && project.Finished && idea.Count>=46 &&
					idea.Code.StartsWith("Garten3-"),"Beispiel mit Ufer und drei erreichten Zielen in "+project.Title+
					" · "+string.Join(" | ",project.Steps.Select(t=>t.Label+" "+t.Value)));
			}
			for (int id=18;id<24;id++)
			{
				var idea=GardenIdeas.Make(id);
				var project=GardenProjects.Survey(idea)[id];
				Check(project.Title==GardenIdeas.Titles[id] && project.Finished && idea.Count>=46 &&
					idea.Code.StartsWith("Garten4-"),"Beispiel mit Landbeet oder Dorf und allen drei Zielen in "+project.Title+
					" · "+string.Join(" | ",project.Steps.Select(t=>t.Label+" "+t.Value)));
			}
			var spring=GardenIdeas.Make(18);
			Check(GardenProjects.Survey(spring.Place(GardenShore.Landing,default))[18].Progress==0,
				"Die Blüten der Allee brauchen einen durchgehenden Zugang vom Steg");
			var grove=GardenIdeas.Make(19);
			var field=GardenIdeas.Make(20);
			var wheat=empty;
			foreach (var cell in GardenPlan.Fields)
			{
				if (spring.At(cell).Tool==Magnolia) spring=spring.Place(cell,new(Magnolia,0));
				if (grove.At(cell).Tool==Mint) grove=grove.Place(cell,new(Raised,0));
				if (field.At(cell).Tool==Cornflower) field=field.Place(cell,new(Poppy,0));
				if (cell.Q!=0 && cell.R==0) wheat=wheat.Place(cell,new(Wheat,0));
			}
			Check(GardenProjects.Survey(spring)[18].Progress==2,"Eine Blütenfarbe reicht nicht für den Magnolienweg");
			Check(GardenProjects.Survey(grove)[19].Progress==2,"Die Lieferung braucht echte Minze");
			Check(GardenProjects.Survey(field)[20].Progress==2,"Am Feldrand sollen blaue Kornblumen stehen");
			wheat=wheat.Place(new(-4,1),new(Wheat,0)).Place(new(4,-1),new(Wheat,0))
				.Place(new(-3,1),new(Cornflower,0)).Place(new(3,-1),new(Cornflower,0))
				.Place(new(1,-1),new(Windtower,0)).Place(new(-1,1),new(Windtower,0));
			var split=GardenProjects.Survey(wheat)[20].Steps;
			Check(split[0].Value==5 && split[1].Value==1 && split[2].Value==1,
				"Getrennte Felder teilen sich weder Ähren noch Kornblumen oder Windmühlen");
			Check(GardenProjects.Survey(wheat.Stamp(new(0,1),new(Daffodil,0),GardenPattern.Wreath))[0].Steps[0].Done,
				"Auch die neuen Blüten passen in den Kranz um die Eiche");
			for (int id=0;id<blank.Length;id++)
			{
				var sample=GardenIdeas.Example(id);
				Check(GardenProjects.Survey(sample)[id].Finished && GardenPlan.Parse(sample.Code)==sample,
					"Vom Album zu einem passenden Rundgang für "+blank[id].Title);
			}
			var square=GardenIdeas.Make(21).Place(new(-2,2),default);
			Check(GardenProjects.Survey(square)[21].Progress==2,"Häuser ohne Turm bilden keinen Uhrplatz");
			var cafe=GardenIdeas.Make(22);
			foreach (var cell in GardenPlan.Fields)
				if (cafe.At(cell).Tool==Bakery) cafe=cafe.Place(cell,default);
			Check(GardenProjects.Survey(cafe)[22].Progress==1,"Ohne Backhaus fehlen Gebäck im Café und Kuchen am Tisch");
			var flowers=GardenIdeas.Make(23);
			foreach (var cell in GardenPlan.Fields)
				if (flowers.At(cell).Tool==Florist) flowers=flowers.Place(cell,default);
			Check(GardenProjects.Survey(flowers)[23].Progress==1,"Kein Strauß ohne Blumenladen");
			var port=GardenIdeas.Make(15);
			Check(!GardenProjects.Survey(port.Place(new(4,-3),default))[15].Finished &&
				!GardenProjects.Survey(port.Place(new(-3,0),default))[15].Finished,
				"Die beiden Mühlen und der begehbare Zugang gehören zum Hafen");
			var lake=GardenIdeas.Make(16);
			foreach (var cell in GardenPlan.Fields)
				if (lake.At(cell).Tool==Lotus) lake=lake.Place(cell,new(Pond,0));
			Check(!GardenProjects.Survey(lake)[16].Finished,"Der Lotusgarten braucht alle drei Uferblumen");
			var bay=GardenIdeas.Make(17);
			Check(!GardenProjects.Survey(bay with { Evening=false })[17].Finished &&
				!GardenProjects.Survey(bay.Place(new(4,-3),default))[17].Finished,
				"Flusslichter brauchen die Abenddämmerung und den Zugang zu den Türmen");
			var wet=empty.Place(new(0,-3),new(Spring,0)).Place(new(0,-2),new(Channel,0))
				.Place(new(0,-1),new(Channel,0)).Place(new(0,1),new(Well,0));
			foreach (var p in new[] { new HexCoord(1,-4),new(1,-3),new(1,-2),new(1,-1),new(-1,1) })
				wet=wet.Place(p,new(Raised,0,0,GardenRim.Wicker));
			Check(GardenProjects.Survey(wet)[12].Finished,"Vier Hochbeete an einer Einfassung und ein weiteres bewässertes Beet");
			Check(!GardenProjects.Survey(wet.Place(new(0,-3),default))[12].Finished,
				"Ein stehender Bach versorgt den Küchengarten nicht");
			Check(!GardenProjects.Survey(wet.Place(new(1,-3),new(Raised,0,0,GardenRim.Timber)))[12].Finished,
				"Ein anderer Rand trennt eine Flechtzaunreihe");
			var light=GardenIdeas.Make(13);
			Check(!GardenProjects.Survey(light.Place(new(4,-3),default))[13].Finished &&
				!GardenProjects.Survey(light with { Evening=false })[13].Finished,
				"Die Lichter am See führen vom Steg aus durch den Abend");
			var orchard=GardenIdeas.Make(14);
			Check(!GardenProjects.Survey(orchard with { Season=Season.Winter })[14].Finished,
				"Im Winter blüht der Frühlingshain noch nicht");
			var noTrees=orchard;
			foreach (var cell in GardenPlan.Fields)
				if (noTrees.At(cell).Tool is Cherry or Apple)
					noTrees=noTrees.Stamp(cell,default,0,rimOnly:true);
			Check(!GardenProjects.Survey(noTrees)[14].Finished,
				"Für den Frühlingshain braucht es blühende Obstbäume mit grünen Säumen");
		}

		// Avoid relying on or writing to the player's own album.
		var directory=Directory.CreateTempSubdirectory("gartenalbum-");
		try
		{
			var path=Path.Combine(directory.FullName,"seite.txt");
			var album=new GardenArchive(2,path);
			Check(album.Stored==null && !album.Record(dry),"Nur fertige Gärten eintragen");
			Check(album.Record(river) && new GardenArchive(2,path).Stored==river,"Wiederfinden nach dem Schließen");
			var autumn=river with { Season=Season.Autumn };
			Check(!album.Record(autumn) && album.Stored==river,"Kein unbeabsichtigtes Überschreiben");
			Check(album.Record(autumn,true) && new GardenArchive(2,path).Stored==autumn,"Bewusste zweite Fassung");
			System.IO.File.WriteAllText(path,"kaputt");
			Check(new GardenArchive(2,path).Stored==river,"Nach einer Beschädigung vorherigen Albumstand lesen");
			System.IO.File.WriteAllText(path+".bak","kaputt");
			var lost=new GardenArchive(2,path);
			Check(lost.Stored==null && !lost.Record(autumn) && System.IO.File.ReadAllText(path)=="kaputt",
				"Zwei beschädigte Fassungen nicht ungefragt ersetzen");
		}
		finally { directory.Delete(true); }
	}
}
