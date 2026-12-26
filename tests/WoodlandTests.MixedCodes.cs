using Godot;
using System.IO;
using System.Linq;
using static GardenTool;

public partial class WoodlandTests
{
	private void CheckMixedCodes()
	{
		// West bank. The first bed has a turned lilac tulip with wooden
		// edging and honey cornflowers. The second has a second tint
		// below the carry, the last two are the clock and the drawbridge.
		string code="Garten5-lEhe91HPLHHG.xP2."+new string('.',224);
		var island=GardenPlan.Parse(code);
		Check(island!=null && island.Code==code && island.Count==4 && island.At(new(-4,0)).Turn==3 &&
			island.At(new(-4,3)).Drawbridge,"Zweifarbige Mischbeete neben Turm und Klappbrücke");
		var site=new HexCoord(-4,0);
		var first=new GardenPiece(Tulip,3,5,GardenRim.Timber,Second:new(Cornflower,2));
		var second=new GardenPiece(Cornflower,1,2,GardenRim.Light,Second:new(Poppy,6));
		Check(island.At(site)==first && island.At(new(-4,1))==second && island.At(new(-4,2)).Tool==Clocktower &&
			first.Rotates && first.Mixed && first.OtherHalf==new GardenPiece(Cornflower,0,2),
			"Beide Beethälften mit eigener Farbe und gemeinsamer Pflanzrichtung");
		foreach (var invalid in new[]{"Ehe!","Ehe_","Eke9","Egea","1he9","Ehe ","Eh..","Ehe-","Ehz9"})
			Check(GardenPlan.Parse(code.Replace("Ehe9",invalid))==null,"Keine unbekannte Kombination "+invalid);

		var empty=new GardenPlan();
		var centre=new HexCoord(1,0);
		var old=empty.Place(centre,new(Tulip,0,3));
		var twice=old.Place(centre,new(Tulip,0,3,Second:new(Tulip,2)));
		Check(!old.SameBeds(twice) && old!=twice && twice.Place(centre,old.At(centre))==old &&
			twice.Place(centre,default).Code==empty.Code && twice.Place(centre,old.At(centre)).Code==old.Code,
			"Nur die zweite Blüte ändert sich. Nach dem Entfernen passt das Beet wieder in den kurzen Code");
		Check(new GardenPiece(Bench,2,1,Second:new(Tulip,4)).Normalized().Second==default &&
			new GardenPiece(Tulip,4,1,Second:new(Bench,4)).Normalized()==new GardenPiece(Tulip,0,1) &&
			new GardenPiece(Poppy,3,1,Second:new(Wheat,3)).Normalized().Second==new GardenSeed(Wheat),
			"Nur ausgesuchte Pflanzen lassen sich teilen und färben");
		var wreath=empty.Stamp(centre,first,GardenPattern.Wreath).Stamp(centre,new(Erase,0,0,GardenRim.Star),GardenPattern.Wreath,true);
		var bouquet=GardenGroup.Capture(wreath,centre,2);
		var recovered=GardenGroup.Open(GardenPlan.Parse(bouquet.Pack().Code));
		var reverse=first with { Rim=GardenRim.Star };
		Check(wreath.Count==6 && GardenPlan.Fields.Select(wreath.At).Where(p=>p.Mixed).Select(p=>p.Turn).Distinct().Count()==6 &&
			recovered.At(default)==reverse && recovered.Mirror().Rotate().At(default)==(reverse with {Turn=4}),
			"Kranz, Beetrand, gespeicherte Gruppe, Spiegelung und Drehung übernehmen beide Hälften");
		var alternatives=GardenSeed.Plants.SelectMany(t=>Enumerable.Range(0,GardenPaint.Allows(t)?7:1)
			.Select(c=>new GardenSeed(t,c))).ToArray();
		Check(alternatives.Length==88 && alternatives.Select(a=>a.Code).Distinct().Count()==alternatives.Length,
			"16 Pflanzen und sechs weitere Farben für jede der zwölf Blüten");
		int i=0;
		foreach(var a in alternatives)
		foreach(var b in alternatives)
		{
			var piece=new GardenPiece(a.Tool,i%6,a.Tint,(GardenRim)(i%10),Second:b);
			var plan=empty.Place(GardenPlan.Fields[i++%60],piece);
			Check(plan.Code.Length==249 && GardenPlan.Parse(plan.Code)==plan && plan.AtIndex((i-1)%60)==piece,
				"Jede erlaubte Kombination lässt sich drehen und teilen • "+i);
		}
		var dir=Directory.CreateTempSubdirectory("mischbeet-");
		try
		{
			string path=Path.Combine(dir.FullName,"Saat.png");
			using var image=Image.CreateEmpty(16,16,false,Image.Format.Rgba8);
			var eye=new GardenView(new(0,1),.3f,-.2f,60,false);
			Check(GardenPostcard.Save(image,path,island,eye) && GardenPostcard.Read(path,out var restored)==island &&
				restored==eye,"Auch das längere Beet mit Blickrichtung bleibt in einer Postkarte");
		}
		finally { dir.Delete(true); }
	}
}
