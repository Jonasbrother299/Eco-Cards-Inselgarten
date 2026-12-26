using System;
using System.IO;
using Godot;

public partial class WoodlandTests
{
	private void CheckGardenEdges()
	{
		// Adjacent fields can have just a rim, a centre, or both. The
		// additional symbol is only needed when the second layer is used.
		var a=new HexCoord(-4,0);
		var b=new HexCoord(-4,1);
		var c=new HexCoord(-4,2);
		string code="Garten3-T7r8..9E85"+new string('.',171);
		var garden=GardenPlan.Parse(code);
		Check(garden?.Count==3 && garden.Code==code && garden.At(a).Tint==6 && garden.At(a).Turn==5 &&
			garden.At(b).Tool==GardenTool.Erase && garden.At(c).Tool==GardenTool.Tulip &&
			garden.Evening && garden.Weather==GardenWeather.Shower,"Beet mit und ohne Mitte, Bank und farbige Tulpe im Gartencode");
		Check(GardenPlan.Parse(code.Replace("..9","..A"))==null && GardenPlan.Parse(code.Replace("7r8","7!8"))==null &&
			GardenPlan.Parse(code.Replace("..9",".19"))==null && GardenPlan.Parse(code[..^1])==null &&
			GardenPlan.Parse(code+".")==null,"Falscher Rand, ungültige Ausrichtung und abgeschnittene Entwürfe");
		if (garden==null) return;
		Check(GardenChart.Fill(garden.At(b))!=GardenChart.Fill(default) &&
			GardenChart.Fill(garden.At(b))!=GardenChart.Fill(garden.At(b) with { Rim=GardenRim.Clover }) &&
			GardenChart.Fill(garden.At(a))==GardenChart.Fill(garden.At(a) with { Rim=0 }),
			"Die Miniatur zeigt auch reine Randfelder und behält die Farbe des Hauptstücks");
		var at=new HexCoord(1,1);
		var before=new GardenPlan().Place(at,garden.At(b));
		Check(garden.Stamp(b,new(GardenTool.Bench,2,1),0).At(b)==
			new GardenPiece(GardenTool.Bench,2,1,GardenRim.Light),"Der normale Pinsel erhält den Windlichtrand");
		Check(garden.At(a).Rim==GardenRim.Timber && garden.At(b).Rim==GardenRim.Light &&
			garden.At(c).Rim==GardenRim.Clover,"Alle drei Arten von Einfassung getreu gelesen");
		var plain=garden.Place(b,new(GardenTool.Bench,2,1));
		var stroke=plain.Stroke(a,c,new(GardenTool.Erase,0,0,GardenRim.Star),rimOnly:true);
		Check(stroke.At(a)==(plain.At(a) with { Rim=GardenRim.Star }) &&
			stroke.At(b)==(plain.At(b) with { Rim=GardenRim.Star }) &&
			stroke.At(c)==(plain.At(c) with { Rim=GardenRim.Star }),
			"Ein durchgehender Rand über schon besetzten Feldern erhält Farbe, Ausrichtung und Inhalt");
		Check(GardenEdging.Mask(stroke,a)==31 && GardenEdging.Mask(stroke,b)==27 &&
			GardenEdging.Mask(stroke,c)==59,"Zusammenhängende Beete haben nur einen Außenrand");
		var split=stroke.Stamp(b,default,0,rimOnly:true);
		Check(GardenEdging.Mask(split,b)==0 && GardenEdging.Mask(split,a)==63 && GardenEdging.Mask(split,c)==63 &&
			split.At(b)==plain.At(b),"Das geteilte Beet schließt beide Enden, der Inhalt bleibt");
		var beside=stroke.Stamp(b,new(GardenTool.Cottage,0,3),0);
		Check(beside.At(b).Rim==GardenRim.Star && beside.At(b).Tool==GardenTool.Cottage && beside.At(b).Tint==3 &&
			beside.Stamp(b,default,0).At(b)==new GardenPiece(GardenTool.Erase,0,0,GardenRim.Star),
			"Gebäude setzen und entfernen, ohne die Einfassung anzutasten");
		var noTrim=stroke.Stroke(a,c,default,rimOnly:true);
		Check(noTrim==plain.Place(a,plain.At(a) with { Rim=0 }).Place(c,plain.At(c) with { Rim=0 }) &&
			noTrim.Code.StartsWith("Garten2-",StringComparison.Ordinal) &&
			before.Stamp(at,default,0,true).Code==new GardenPlan().Code,
			"Nach dem letzten Rand wieder das kürzeste kompatible Format schreiben");
		var around=new GardenPlan().Stamp(at,garden.At(b),GardenPattern.Wreath,rimOnly:true);
		Check(around.Count==6 && around.At(default).Empty,"Mit einem Pinselzug sechs Windlichtinseln um die Eiche");
		foreach (var rim in Enum.GetValues<GardenRim>())
		foreach (var tool in Enum.GetValues<GardenTool>())
		{
			var value=new GardenPiece(tool,-1,6,rim).Normalized();
			var spot=value.Quay ? a : at;
			var candidate=new GardenPlan().Place(spot,value);
			Check(GardenPlan.Parse(candidate.Code)==candidate && candidate.At(spot)==value &&
				candidate.Code.Length==(rim!=GardenRim.None || (int)tool>=64 ? 189 : (int)tool<=9 && value.Tint==0 ? 69:129),
				$"Zwei Ebenen zur Post und zurück · {tool}, {rim}");
		}
		foreach (var pair in new[]{
			(GardenTool.Boardwalk,GardenTool.Stones),(GardenTool.Fence,GardenTool.Fence),
			(GardenTool.Spring,GardenTool.Channel),(GardenTool.Lily,GardenTool.Reeds)})
		{
			var path=new GardenPlan()
				.Place(a,new(pair.Item1,0,0,GardenRim.Timber))
				.Place(b,new(pair.Item2,0,0,GardenRim.Light));
			Check((GardenEdging.Mask(path,a)&32)==0 && (GardenEdging.Mask(path,b)&4)==0,
				$"Einfassungen lassen {pair.Item1} und {pair.Item2} verbunden");
		}
		var ring=new GardenPlan();
		foreach (var cell in GardenPlan.Fields) ring=ring.Place(cell,garden.At(b));
		int segments=0;
		foreach (var cell in GardenPlan.Fields)
			segments+=System.Numerics.BitOperations.PopCount((uint)GardenEdging.Mask(ring,cell));
		Check(segments==60 && ring.Count==60 && GardenPlan.Parse(ring.Code)==ring,
			"Der vollständige Inselsaum braucht nur 54 Außenteile und 6 um die Eiche");
		var folder=Directory.CreateTempSubdirectory("saeume-");
		try
		{
			string path=folder.FullName.PathJoin("beet.png");
			string save=folder.FullName.PathJoin("platz.txt");
			using var image=Image.CreateEmpty(160,96,false,Image.Format.Rgba8);
			image.Fill(new Color("2c7685"));
			Check(GardenPostcard.Save(image,path,garden) && GardenPostcard.Read(path)==garden,
				"Der zweite Gartenpinsel reist auf der Postkarte mit");
			var slot=new GardenSlot(save);
			Check(slot.Save(garden) && new GardenSlot(save).Plan==garden,"Ein Beet mit Rand überlebt den Neustart");
		}
		finally { folder.Delete(true); }
		var moved=garden.Swap(b,c);
		Check(moved.At(b)==garden.At(c) && moved.At(c)==garden.At(b),"Auch ein reiner Beetrand kann versetzt werden");
		var group=GardenGroup.Capture(garden,b,1);
		var opened=GardenGroup.Open(group.Pack());
		Check(group.Count==3 && opened?.Count==3 && opened.At(default)==garden.At(b),
			"Eine Gruppe trägt den Rahmen der Mitte mit");
		var pasted=opened?.AtTarget(new GardenPlan(),at,false);
		Check(pasted?.Changes==3 && pasted.Value.Preview.At(at)==garden.At(b),
			"Die Baugruppe setzt einen Rand ohne Figur");
		var taken=GardenGroup.Capture(new GardenPlan().Place(at,garden.At(c)),at,1);
		Check(taken.AtTarget(before,at,false).Occupied==1 && !taken.AtTarget(before,at,false).CanSet &&
			taken.AtTarget(before,at,true).CanSet,"Leere Mitte mit Einfassung bleibt beim Einfügen geschützt");
	}
}
