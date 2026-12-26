using Godot;
using System;
using System.IO;
using System.Linq;
using static GardenTool;

public partial class WoodlandTests
{
	private void CheckCountry()
	{
		string code="Garten4-8.rP18K2IG3.G4WG5OG6.G74G8.GoZ.xP."+new string('.',147);
		var sample=GardenPlan.Parse(code);
		Check(sample?.Count==11 && sample.Code==code,"Neun Pflanzen ab Nummer 64 mit Mauerpforte und Klappbrücke");
		if (sample==null) return;
		var a=sample.At(new(-4,0));
		Check((int)a.Tool==64 && a.Turn==5 && a.Tint==6 && a.Rim==GardenRim.Light &&
			sample.At(new(-3,4)).Drawbridge,"Höchster Anstrich, Winkel und Beetrand bei kleinster neuer Kennung");
		Check(GardenPlan.Parse(code.Replace("Garten4","Garten3"))==null &&
			GardenPlan.Parse(code.Replace("18K","1AK"))==null && GardenPlan.Parse(code.Replace("74G","76G"))==null &&
			GardenPlan.Parse(code.Replace("8.G","8. "))==null && GardenPlan.Parse(code.Replace("3.G","z.G"))==null,
			"Kennung, Drehung, Rand und Version unabhängig prüfen");
		var titles=new[] { "Narzisse","Kornblume","Fingerhut","Pfingstrose","Magnolie","Zitronenbaum","Weizen","Möhren","Minze" };
		var index=new GardenIndex(sample);
		var soil=new HexCoord(1,1);
		var well=new HexCoord(1,2);
		var stall=new HexCoord(2,0);
		var bridge=new Transform3D(new Basis(Vector3.Up,Mathf.DegToRad(-75)),new(12.55938f,0,-3.36528f));
		var shades=index.Find("",GardenFilter.Paint);
		for (int i=0;i<titles.Length;i++)
		{
			var piece=sample.AtIndex(i);
			var tool=piece.Tool;
			Check((int)tool==i+64 && piece.Botanical && !piece.Quay && !piece.Water &&
				piece.Title==titles[i] && GardenPiece.Slot(7,i+1)==tool && GardenChart.Fill(new(tool,0)).A==1,
				"Eigenes Saatgut, Farbe in der Miniatur und Taste "+titles[i]);
			Check(index.Find(titles[i],GardenFilter.Plants)[0].Used==1 && shades.Any(x=>x.Piece.Tool==tool)==(i<=5),
				"Mit Namen gesucht und richtig gezählt "+titles[i]);
			var design=new GardenPlan().Place(soil,piece).Place(well,new(Spring,0)).Place(stall,new(Market,0));
			var path=new GardenFootpath(design,1.25f,Vector2.Zero,bridge,4.088f);
			Check(path.Safe(path.Point(soil))==(i is not (4 or 5)),"Hindernisse nur für Bäume und Kübel "+titles[i]);
			var network=new GardenWater(design);
			Check(network.Irrigates(soil) && network.Stock(stall)==(i switch {5=>1,7=>2,8=>4,_=>0}),
				"Bewässertes Beet und passender Korb am Markt "+titles[i]);
			Check(GardenPlan.Parse(design.Code)==design && design.Code.Length==189 &&
				design.Place(soil,default).Code.StartsWith("Garten2-",StringComparison.Ordinal) &&
				new GardenPlan().Place(soil,piece).Place(soil,default).Code.StartsWith("Garten1-",StringComparison.Ordinal),
				"Der letzte neue Gegenstand entscheidet über das Format "+titles[i]);
		}
		var pivot=new HexCoord(-4,1);
		var group=GardenGroup.Capture(sample,pivot,1);
		Check(GardenGroup.Open(GardenPlan.Parse(group.Pack().Code,true))?.Pack()==group.Pack(),
			"Gemischte Pflanzgruppe in der Ablage");
		var dir=Directory.CreateTempSubdirectory("landbeet-");
		try
		{
			string path=Path.Combine(dir.FullName,"pflanzen.png");
			using var image=Image.CreateEmpty(68,30,false,Image.Format.Rgba8);
			image.Fill(new("66995a"));
			var view=new FlightView(3,pivot,.571f,2,1);
			Check(GardenPostcard.Save(image,path,sample,null,view) &&
				GardenPostcard.Read(path,out _,out var flight)==sample && view==flight,
				"Vorlagen und Flug bleiben in der PNG-Datei zusammen");
			string list=Path.Combine(dir.FullName,"pinsel.txt");
			var tools=new GardenShortcuts(list);
			for (int i=0;i<9;i++) Check(tools.Assign(i,sample.AtIndex(i) with { Rim=0 }),"Eigenes Werkzeug merken");
			var again=new GardenShortcuts(list);
			for (int i=0;i<9;i++) Check(again[i]==(sample.AtIndex(i) with { Rim=0 }),"Eigenes Werkzeug wiederherstellen");
		}
		finally { dir.Delete(true); }
	}
}
