using Godot;
using System;
using System.Linq;
using System.IO;

public partial class WoodlandTests
{
	private void CheckGardenCodes()
	{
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
			modern.Replace("A.",".1"),modern.Replace("g5","k."),modern.Replace("g5","g "),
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
