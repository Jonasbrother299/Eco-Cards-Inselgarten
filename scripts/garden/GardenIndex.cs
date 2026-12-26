using Godot;
using System;
using System.Collections.Generic;
using static GardenTool;

internal enum GardenFilter { All, Plants, Buildings, Water, Paths, Lights, Rims, Paint, Used }

internal sealed class GardenIndex
{
	internal readonly record struct Entry(GardenPiece Piece,string Name,string Page,string Words,int Used)
	{
		internal bool Fits(GardenFilter filter)
		{
			var p=Piece;
			bool plant=p.Plant!=PlantType.None || p.Botanical || p.Aquatic ||
				p.Tool is Lily or Reeds or Hedge || p.Rim is >=GardenRim.Chickweed and <=GardenRim.Clover;
			return filter switch
			{
				GardenFilter.Plants=>plant,
				GardenFilter.Buildings=>p.Rim==0 && !plant && p.Tool is not (Channel or Pond or Spring),
				GardenFilter.Water=>p.Water || p.Quay,
				GardenFilter.Paths=>p.Path,
				GardenFilter.Lights=>p.Lights || p.Rim==GardenRim.Light,
				GardenFilter.Rims=>p.Rim!=0,
				GardenFilter.Paint=>p.Paintable,
				GardenFilter.Used=>Used>0,
				_=>true
			};
		}
	}

	private readonly List<Entry> _entries=new();
	internal static string Name(GardenPiece p) => p.Rim==0 ? p.Title : GardenEdging.Name(p.Rim);

	internal GardenIndex(GardenPlan design)
	{
		Span<int> plants=stackalloc int[GardenPiece.Count];
		Span<int> borders=stackalloc int[GardenEdging.Names.Length];
		int spans=0;
		plants.Clear();
		borders.Clear();
		foreach (var cell in GardenPlan.Fields)
		{
			var p=design.At(cell);
			if (p.Drawbridge) spans++;
			else plants[(int)p.Tool]++;
			if (p.Mixed && p.Second.Tool!=p.Tool) plants[(int)p.Second.Tool]++;
			borders[(int)p.Rim]++;
		}
		for (int i=1;i<plants.Length;i++)
		{
			var tool=(GardenTool)i;
			string page=GardenPiece.Pages[GardenPiece.Page(tool)];
			Add(new(tool,0),page,plants[i]);
			if (tool==Pier) Add(new(tool,0,Drawbridge:true),page,spans);
		}
		for (int i=1;i<borders.Length;i++) Add(new(Erase,0,0,(GardenRim)i),"Ränder",borders[i]);
	}

	private void Add(GardenPiece p,string page,int used)
	{
		string tags=p.Tool switch
		{
			Birch or Maple or Fir or Willow or Cherry or Apple or Magnolia or Lemon=>"Baum Bäume Gehölz Wald",
			Carrot=>"Karotte Karotten Möhre Wurzelgemüse Ernte Gemüse Küchengarten",
			Mint=>"Pfefferminze Tee Ernte Kräuter Küchengarten",
			Wheat=>"Ernte Getreide Korn Ähren Feld Acker Mehl",
			Daffodil=>"Osterglocken Frühling",
			Peony=>"Päonie",
			Tomato or Pumpkin or Raised=>"Ernte Gemüse Küchengarten",
			Vine or Currant or Strawberry=>"Ernte Obst Beeren Küchengarten",
			Plaza=>"Dorfplatz Weg Steine Markt Terrakotta",
			Arcade=>"Dach Durchgang Säule Bogen Tor",
			Townhouse=>"Dach Gebäude Wohnen Fachwerk Balkon",
			Bakery=>"Dach Bäckerei Brot Ofen Mehl Gebäck Kuchen Ernte",
			Cafe=>"Dach Kaffeehaus Konditorei Gebäck Gebäcktheke Limonade Minztee",
			Bistro=>"Gartenmöbel Tisch Kaffee Tee Getränke",
			Florist=>"Dach Blumen Blüten Strauß Florist Gärtnerei",
			FlowerCart=>"Blumen Blüten Strauß Markt Händler",
			Clocktower=>"Dach Glocke Zeit Kirche Turm Uhr Zeiger",
			Market=>"Ernte Obst Gemüse Wochenmarkt Kisten",
			Greenhouse=>"Gewächshaus Dach Glas",
			Windtower=>"Segel Dach Flügel Wind Mehl Weizen",
			Cottage=>"Dach Hütte Gebäude",
			Pavilion or Pergola or Arbor=>"Dach Laube Durchgang",
			Iris=>"Iris Blüte",
			Marigold=>"Sumpfdotterblume Blüte",
			Footbridge=>"Holz Übergang Bach",
			Stones or Wall=>"Steine Mauer",
			Gate=>"Durchgang Mauer Zaun",
			Fence or Boardwalk=>"Holz",
			Skiff or Boathouse=>"Boot Hafen Rudern Bootsfahrt Anleger",
			Beacon=>"Aussicht Hafen Turm See",
			Waterwheel=>"Mühle Antrieb",
			Parasol=>"Schatten Gartenmöbel",
			_=>""
		};
		if (p.CutFlower || p.Aquatic ||
			p.Rim is GardenRim.Crocus or GardenRim.Chickweed or GardenRim.Star)
			tags+=" Blumen Blüten";
		if (p.Tool is Cherry or Apple or Lemon) tags+=" Obst Ernte Früchte";
		if (p.Tool==Lemon) tags+=" Zitrus Zitrone Topf Kübel";
		if (p.Tool==Magnolia) tags+=" Frühlingsblüte Blüte";
		if (p.Lights || p.Rim==GardenRim.Light) tags+=" Licht Abend leuchtet";
		if (p.Paintable) tags+=" Farbe färbbar bunt";
		if (p.Quay) tags+=" Anleger Steg Fluss";
		if (p.Drawbridge) tags+=" Zugbrücke Außenring Aussicht Ufer Wald sitzen";
		if (p.Seat) tags+=" sitzen Sitzbank";
		if (p.Path) tags+=" Weg Pfad";
		if (p.Water) tags+=" Wasser";
		if (p.Rim!=0) tags+=" Rand Beetrand";
		if (GardenBoxes.Fits(p.Tool)) tags+=" Blumenkasten Blumenkästen Fensterkasten";
		if (GardenBoxes.Bloom(p.Rim))
			tags+=" Blumenkasten Blumenkästen Fensterkasten Balkon "+GardenBoxes.Name(p.Rim);
		if (p.Rotates) tags+=" drehen drehbar";
		string name=Name(p);
		_entries.Add(new(p,name,page,Fold(name+" "+page+" "+tags),used));
	}

	private static string Fold(string text)=>text.ToLowerInvariant()
		.Replace("é","e").Replace("ä","a").Replace("ö","o").Replace("ü","u").Replace("ß","ss")
		.Replace("ae","a").Replace("oe","o").Replace("ue","u");

	internal List<Entry> Find(string query,GardenFilter filter=GardenFilter.All)
	{
		string phrase=Fold(query.Trim());
		var words=phrase.Split(' ',StringSplitOptions.RemoveEmptyEntries);
		var matches=new List<Entry>(_entries.Count);
		int named=0;
		foreach (var row in _entries)
		{
			if (!row.Fits(filter)) continue;
			bool fits=true;
			foreach (string word in words)
				if (!row.Words.Contains(word,StringComparison.Ordinal)) { fits=false; break; }
			if (!fits) continue;
			if (words.Length>0)
			{
				string name=Fold(row.Name);
				if (name.Contains(phrase,StringComparison.Ordinal))
				{
					matches.Insert(name==phrase ? 0 : named,row);
					named++;
					continue;
				}
			}
			matches.Add(row);
		}
		return matches;
	}
}

// Use the existing atomic garden format, with one brush per numbered
// position. A shortcut can be a quay even when stored off the shore.
internal sealed class GardenShortcuts(string path=null)
{
	internal const int Count=9;
	private readonly GardenSlot _file=new(path??ProjectSettings.GlobalizePath("user://gartenwerkzeuge.txt"),relative:true);

	internal GardenPiece this[int index] => (uint)index>=Count ? default :
		_file.Plan?.At(GardenPlan.Fields[index]) ?? default;

	internal bool Assign(int index,GardenPiece brush)
	{
		if ((uint)index>=Count || brush.Rim!=0 && brush.Tool!=Erase || brush!=brush.Normalized()) return false;
		if (this[index]==brush) return true;
		var next=(_file.Plan??new GardenPlan()).Place(GardenPlan.Fields[index],brush,relative:true);
		return _file.PreserveDamaged() && _file.Save(next);
	}
}
