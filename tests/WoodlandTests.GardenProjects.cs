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
		Check(blank.Length==12 && blank.All(p=>p.Progress==0 && p.Steps.Length==3),"Zwölf freie Vorhaben, ein leeres Blatt");
		Check(blank.Select(p=>p.Title).Distinct().Count()==12,"Eigene Ziele und Titel");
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
