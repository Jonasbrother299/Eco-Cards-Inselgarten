using Godot;
using System.IO;
using System.Linq;
using static GardenTool;

public partial class WoodlandTests
{
	private void CheckCatalogue()
	{
		var example=new GardenPlan().Place(new(-1,0),new(Bench,4,2,GardenRim.Light))
			.Place(new(1,0),new(Bench,2,6)).Place(new(2,0),new(Cherry,0,0,GardenRim.Crocus));
		var book=new GardenIndex(example);
		var all=book.Find("");
		Check(all.Count==91 && all.All(x=>!x.Piece.Empty) &&
			all.Select(x=>x.Piece).Distinct().Count()==91,"Jede Pflanze, jeder Bau und jeder Rand steht einmal im Katalog");
		foreach (var row in all)
		{
			Check(book.Find("  "+row.Name.ToUpperInvariant()+" ").First().Piece==row.Piece,
				"Exakter Name vor Teiltreffern bei "+row.Name);
		}
		Check(book.Find("",GardenFilter.Used).Count==4 && book.Find("Bank")[0].Used==2 &&
			book.Find("KROKUS")[0].Used==1,"Pflanzen und Ränder getrennt zählen, alle Farben gemeinsam");
		Check(book.Find("muehle")[0].Piece.Tool==Windtower &&
			book.Find("mühle").Any(x=>x.Piece.Tool==Waterwheel),"Name kommt vor Stichwort");
		Check(book.Find("Baeume").Any(x=>x.Piece.Tool==Willow) && book.Find("MUEHLE  wind")[0].Piece.Tool==Windtower &&
			book.Find("BrUcke").Any(x=>x.Piece.Tool==Footbridge) && book.Find("iris").Single().Piece.Tool==Iris,
			"Mehrere Suchwörter, Umlautvarianten und gebräuchliche Namen");
		Check(book.Find("rosen",GardenFilter.Plants).Any(x=>x.Piece.Tool==Rose) &&
			book.Find("blume",GardenFilter.Plants).Any(x=>x.Piece.Tool==Sunflower) &&
			book.Find("gartenhaus",GardenFilter.Plants).Count==0 && book.Find("bAnK",GardenFilter.Water).Single().Piece.Tool==Seabench,
			"Filter kombinieren sich mit der Suche");
		Check(book.Find("Dach",GardenFilter.Buildings).Any(x=>x.Piece.Tool==Cottage) &&
			book.Find("licht",GardenFilter.Rims).Single().Piece.Rim==GardenRim.Light &&
			book.Find("birke",GardenFilter.Lights).Count==0 && book.Find("Holz",GardenFilter.Paths).Any(x=>x.Piece.Tool==Boardwalk),
			"Licht, Baumaterial, Ränder und Wege finden");
		Check(book.Find("",GardenFilter.Paint).Count==GardenPaint.Models.Length+1 &&
			book.Find("leerxyz").Count==0,"Farbige Varianten filtern und unbekannte Namen melden");

		string[] boxes={"Petunie","Lobelie","Hornveilchen","Goldmarie","Hängegeranie"};
		for (int i=0;i<boxes.Length;i++)
		{
			var hits=book.Find(boxes[i],GardenFilter.Plants);
			Check(hits.Count==1 && (int)hits[0].Piece.Rim==i+1,boxes[i]+" führt zum passenden Beetrand");
		}
		Check(book.Find("Blumenkasten",GardenFilter.Buildings).Select(x=>x.Piece.Tool).ToHashSet()
			.SetEquals(new[]{Cottage,Greenhouse,Market,Boathouse,Windtower,Beacon,
				Townhouse,Clocktower,Bakery,Cafe,Florist}),
			"Alle elf Gebäude mit Platz für einen Blumenkasten im Katalog finden");

		var dir=Directory.CreateTempSubdirectory("wald-katalog-");
		try
		{
			var path=Path.Combine(dir.FullName,"merkliste.txt");
			var set=new GardenShortcuts(path);
			Check(set[0].Empty && !File.Exists(path),"Ansehen schreibt nichts auf die Platte");
			var bench=new GardenPiece(Bench,4,5);
			var rim=new GardenPiece(Erase,0,0,GardenRim.Pebble);
			Check(set.Assign(0,bench) && set.Assign(5,new(Boathouse,0,1)) && set.Assign(8,rim),
				"Schnellplätze für eine bestimmte Ausrichtung, einen Anleger und einen Rand");
			Check(!set.Assign(-1,bench) && !set.Assign(9,bench),"Plätze bleiben im Bereich");
			var other=new GardenShortcuts(path);
			Check(other[0]==bench && other[5].Tool==Boathouse && other[8]==rim,
				"Beim nächsten Besuch bleiben Farbe, Winkel und Beetrand erhalten");
			Check(other.Assign(8,default) && new GardenShortcuts(path)[8].Empty && other[0]==bench,
				"Einen einzigen Platz entfernen");
			File.WriteAllText(path,"nicht lesbar");
			var saved=new GardenShortcuts(path);
			Check(saved[0]==bench && saved[8]==rim && File.ReadAllText(path)=="nicht lesbar",
				"Die vorherige Belegung lässt sich aus der Sicherung lesen");
			File.WriteAllText(path+".bak","defekt");
			var bad=new GardenShortcuts(path);
			Check(bad[0].Empty && bad.Assign(0,bench) && dir.GetFiles("*.defekt-*").Length==2,
				"Beschädigte Belegungen bei der nächsten manuellen Änderung erhalten");
		}
		finally { dir.Delete(true); }
	}
}
