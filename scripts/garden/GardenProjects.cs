using System;
using System.Collections.Generic;
using System.Linq;
using static GardenTool;

internal readonly record struct GardenStep(string Label, int Value, int Goal)
{
	internal bool Done => Value>=Goal;
	internal string Number => $"{Math.Min(Value,Goal)} / {Goal}";
}

internal sealed record GardenProject(string Title, GardenTool Icon, string Hint, params GardenStep[] Steps)
{
	internal int Progress => Steps.Count(s=>s.Done);
	internal bool Finished => Steps.All(s=>s.Done);
}

// Evaluate the visible design itself. No counters for clicks, no changes
// to matches, no daily clock. An undo, a moved hedge or an imported garden
// gives the same answer as placing the pieces in a different order.
internal static class GardenProjects
{
	internal const int Count=24;
	private static readonly HexCoord Landing=GardenShore.Landing;

	internal static GardenProject[] Survey(GardenPlan plan)
	{
		var paths=plan.PathsFrom(Landing);
		var water=new GardenWater(plan);
		var counts=new int[GardenPiece.Count];
		var kinds=new HashSet<GardenTool>();
		var crops=new HashSet<GardenTool>();
		var powered=new HashSet<GardenTool>();
		var flora=new HashSet<GardenRim>();
		int paved=0, arcades=0, flour=0, cafes=0, trays=0, displays=0, carts=0;
		ulong clocks=0, houses=0;
		var wateredFlowers=new HashSet<GardenTool>();
		int blossoms=0, avenue=0, hues=0, lemons=0, harvest=0;
		int orchard=0, kitchen=0, shore=0;
		int slips=0, boats=0, beacons=0, blooms=0, lakeside=0;
		bool Kitchen(HexCoord p,GardenPiece plant) =>
			plant.Rim is GardenRim.Wicker or GardenRim.Timber && water.Produce(plan,p)!=0;
		int crown=0, arbors=0, pavilions=0, crossings=0, seats=0, fireside=0;
		int watered=0, wheels=0, longest=0;
		int gates=0, pergolas=0, baskets=0, grapes=0, parasols=0, stalls=0;
		foreach (var p in GardenPlan.Fields)
		{
			var piece=plan.At(p);
			if (piece.Rim is >=GardenRim.Chickweed and <=GardenRim.Clover)
			{
				flora.Add(piece.Rim);
				if (piece.Tool is Cherry or Apple) orchard++;
			}
			if (piece.Tool==Erase) continue;
			if (Kitchen(p,piece)) kitchen++;
			if (piece.Tool is Lily or Reeds && water.Flows(p)) shore++;
			counts[(int)piece.Tool]++;
			if (piece.Mixed && piece.Second.Tool!=piece.Tool) counts[(int)piece.Second.Tool]++;
			if ((piece.CutFlower || piece.OtherHalf.CutFlower) && Distance(default,p)==1) crown++;
			for (int side=0;side<=(piece.Mixed?1:0);side++)
			{
				var bloom=side==0 ? piece : piece.OtherHalf;
				if (!bloom.CutFlower) continue;
				kinds.Add(bloom.Tool);
				if (water.Irrigates(p)) wateredFlowers.Add(bloom.Tool);
				if (bloom.Tool is >=Daffodil and <=Peony && paths.Any(q=>Distance(p,q)==1))
					blossoms|=1<<(bloom.Tool-Daffodil);
			}
			if (piece.Tool is Apple or >=Currant and <=Tomato)
			{
				crops.Add(piece.Tool);
				if (water.Irrigates(p)) watered++;
			}
			if (piece.Tool==Magnolia && paths.Any(q=>Distance(p,q)==1)) { avenue++; hues|=1<<piece.Tint; }
			if (piece.Tool==Lemon && water.Irrigates(p)) lemons++;
			if (piece.Tool==Vine && water.Irrigates(p)) grapes++;
			if (piece.Tool==Market)
			{
				int stock=System.Numerics.BitOperations.PopCount((uint)water.Stock(p));
				baskets=Math.Max(baskets,stock);
				if (stock==3) stalls++;
				if (stock>harvest)
				{
					int variety=0;
					foreach (var bed in GardenPlan.Fields)
						{
						var crop=plan.At(bed);
						if (crop.Tool==Lemon || crop.Has(Mint) || crop.Has(Carrot)) variety|=water.Supply(plan,p,bed);
					}
					harvest=Math.Max(harvest,System.Numerics.BitOperations.PopCount((uint)variety));
				}
			}
			if (piece.Orders)
			{
				int stock=water.Delivery(p).Contents;
				switch (piece.Tool)
				{
					case Windtower when stock!=0: flour++; break;
					case Cafe when stock==7: cafes++; break;
					case Bistro when stock==7: trays++; break;
					case Florist when stock==7: displays++; break;
					case FlowerCart when stock==7: carts++; break;
				}
			}
			if (piece.Tool is Townhouse or Clocktower && plan.Paving(p)!=0 &&
				paths.Contains(HexDirections.GetNeighbor(p,piece.Front)))
			{
				if (piece.Tool==Townhouse) houses|=GardenReach.At(p); else clocks|=GardenReach.At(p);
			}
			if (water.Flows(p))
			{
				longest=Math.Max(longest,water.Depth(p));
				if (piece.Aquatic) blooms|=1<<(piece.Tool-Iris);
				if (piece.Powered) powered.Add(piece.Tool);
				if (piece.Tool==Waterwheel) wheels++;
			}
			if (paths.Contains(p))
			{
				if (piece.Tool==Plaza) paved++;
				if (piece.Tool==Arcade && System.Numerics.BitOperations.PopCount((uint)plan.Exits(p))==2) arcades++;
				if (piece.Tool==Boathouse) slips++;
				if (piece.Tool==Skiff) boats++;
				if (piece.Tool==Beacon) beacons++;
				if (piece.Tool==Pavilion) pavilions++;
				if (piece.Tool==Arbor) arbors++;
				if (piece.Tool==Pergola) pergolas++;
				if (piece.Tool==Gate && Enclosed(plan,p,piece)) gates++;
				if (piece.Tool==Footbridge && water.Flows(p) &&
					System.Numerics.BitOperations.PopCount((uint)plan.Exits(p))==2) crossings++;
			}
			if (piece.Seat)
			{
				for (int edge=0;edge<6;edge++)
				{
					var neighbour=HexDirections.GetNeighbor(p,edge);
					if (plan.At(neighbour).Pool && water.Flows(neighbour)) { lakeside++; break; }
				}
			}
			if (piece.Seat && paths.Any(q=>Distance(p,q)==1))
			{
				seats++;
				if (piece.Tool==Parasol) parasols++;
			}
			if (piece.Tool==Firepit)
				fireside=Math.Max(fireside,GardenPlan.Fields.Count(q=>Distance(p,q)<=2 && plan.At(q).Seat));
		}
		int lights=Chain(plan,(_,a)=>a.Lamp,(a,b,_)=>a.Cord(b));
		int hedges=Chain(plan,(_,a)=>a.Tool==Hedge,(a,b,edge)=>a.Railing(b,edge));
		int beds=kitchen>0 ? Chain(plan,Kitchen,(a,b,_)=>a.Rim==b.Rim) : 0;
		int trail=Chain(plan,(p,a)=>a.Rim==GardenRim.Light && paths.Contains(p),(a,b,edge)=>a.Road(b,edge));
		int lake=blooms!=0 || shore>0 || counts[(int)Pond]>0 ?
			Chain(plan,(p,a)=>a.Pool && water.Flows(p),(_,_,_)=>true) : 0;
		int Of(GardenTool type) => counts[(int)type];
		int row=0;
		for (;clocks!=0;clocks&=clocks-1)
		{
			ulong near=GardenReach.Near[System.Numerics.BitOperations.TrailingZeroCount(clocks)];
			row=Math.Max(row,System.Numerics.BitOperations.PopCount(near&houses));
		}
		var field=Of(Wheat)>0?Cornfield(plan):default;
		return new GardenProject[]
		{
			new("Blütenkranz",Daisy,"Wähle eine Blüte und stelle X auf Kranz. Setze sie direkt neben die alte Eiche.",
				new("Blüten rund um die Eiche",crown,6),
				new("Verschiedene Blumensorten",kinds.Count,5),
				new("Windräder",Of(Windmill),3)),
			new("Kirschweg",Cherry,"Beginne am Steg. Der Wegeplan mit B und L zeigt, ob die Planken bis zum Pavillon reichen.",
				new("Wegfelder ab dem Steg",paths.Count,7),
				new("Pavillon am selben Weg",pavilions,1),
				new("Kirschbäume",Of(Cherry),3)),
			new("Wasserwerk",Waterwheel,"Leite Wasser aus einer Quelle zu Fontäne, Rad und Kippbrunnen. K zeigt alle Zuläufe.",
				new("Felder mit Strömung",water.Wet,7),
				new("Schritte bis zum fernsten Zulauf",longest,4),
				new("Verschiedene Anlagen in Betrieb",powered.Count,3)),
			new("Erntezeit",Pumpkin,"Pflanze Apfel, Johannisbeere, Kürbis, Erdbeere und Tomate. Die Felder direkt am Bach trinken mit.",
				new("Sorten Obst und Gemüse",crops.Count,5),
				new("Bewässerte Nutzpflanzen",watered,4),
				new("Glashaus",Of(Greenhouse),1)),
			new("Lichterfest",Garland,"Setze Lichtpfosten nebeneinander. Laternen verbinden sich mit den Pfosten der Lichterkette.",
				new("Leuchten in einer Kette",lights,6),
				new("Bänke oder Schaukeln",Of(Bench)+Of(Swing),2),
				new("Abendlicht mit F",plan.Evening?1:0,1)),
			new("Winterfeuer",Firepit,"Mit J kommt der Winter und mit T der Schnee. Stelle Sitzplätze bis zu zwei Felder um eine Feuerschale.",
				new("Tannen",Of(Fir),4),
				new("Sitze am selben Feuer",fireside,2),
				new("Schneefall",plan.Season==Season.Winter && plan.Weather==GardenWeather.Shower?1:0,1)),
			new("Nebelsteg",Lily,"Führe den Weg vom Steg über zwei Bäche. An beiden Enden einer Brücke muss der Weg weitergehen.",
				new("Brücken über fließendes Wasser",crossings,2),
				new("Schilf oder Seerosen",Of(Reeds)+Of(Lily),4),
				new("Nebel mit T",plan.Weather==GardenWeather.Mist?1:0,1)),
			new("Laubengang",Arbor,"Ziehe mit Umschalt eine Hecke. Dein Weg vom Steg soll durch Rosenbögen und an Sitzplätzen vorbeiführen.",
				new("Hecken am Stück",hedges,6),
				new("Rosenbögen am Weg",arbors,2),
				new("Sitze direkt neben dem Weg",seats,2)),
			new("Mühlendorf",Windmill,"Lass eine Quelle mehrere Räder antreiben und markiere den Dorfplatz mit einer Lichterkette.",
				new("Laufende Wasserräder",wheels,2),
				new("Windräder",Of(Windmill),3),
				new("Leuchten in einer Kette",lights,4)),
			new("Rosenhof",Cottage,"Drehe das Tor mit R. Verbinde beide Pfosten mit Mauern oder Zäunen. Ein Weg vom Steg führt hindurch.",
				new("Gartenhaus",Of(Cottage),1),
				new("Eingefasstes Tor am Weg",gates,1),
				new("Rosenbüsche",Of(Rose),5)),
			new("Markttag",Market,"Ein Stand sammelt Obst, Gemüse und Kräuter von bewässerten Beeten im Umkreis von drei Feldern. K zeigt die Ernte.",
				new("Körbe an einem Stand",baskets,3),
				new("Stände mit allen drei Körben",stalls,2),
				new("Hochbeete",Of(Raised),3)),
			new("Weinlaube",Vine,"Pflanze Reben direkt ans fließende Wasser. Führe den Weg vom Steg unter zwei Pergolen zu einem Sonnenschirm.",
				new("Bewässerte Weinreben",grapes,4),
				new("Pergolen am Weg",pergolas,2),
				new("Schirmplätze neben dem Weg",parasols,1)),
			new("Küchengarten",Raised,"Fasse bewässerte Nutzpflanzen mit Flechtzaun oder Holzrand ein. Vier Beete sollen sich denselben Rand teilen.",
				new("Hochbeete",Of(Raised),3),
				new("Eingefasste Beete mit Wasser",kitchen,5),
				new("Davon mit gemeinsamem Rand",beds,4)),
			new("Lichtersee",Lily,"U öffnet die Ränder. Setze Windlichter auf einen Weg vom Steg. Leite Wasser zu Schilf oder Seerosen.",
				new("Wege mit Windlicht am Stück",trail,6),
				new("Schilf oder Seerosen im Fluss",shore,5),
				new("Abendlicht mit F",plan.Evening?1:0,1)),
			new("Frühlingshain",Swing,"U öffnet die Ränder. Pflanze alle fünf Sorten unter Kirsch- oder Apfelbäumen. Mit J stellst du den Frühling ein.",
				new("Arten von Randpflanzen",flora.Count,5),
				new("Obstbäume mit Pflanzensaum",orchard,6),
				new("Schaukel im Frühling",plan.Season==Season.Spring?Of(Swing):0,1)),
			new("Windhafen",Windtower,"Baue am Ufer ein Bootshaus und einen eigenen Anleger für ein Ruderboot. Verbinde beide mit der Mühlenbrücke. L zeigt das Wegenetz.",
				new("Windmühlen",Of(Windtower),2),
				new("Bootshaus am Weg",slips,1),
				new("Ruderboot am Weg",boats,1)),
			new("Lotusgarten",Lotus,"Lass eine Quelle durch den Teich fließen. Setze Schwertlilie, Lotus und Dotterblume ans Wasser und schaffe Sitzplätze direkt daneben.",
				new("Teichfelder mit Zulauf am Stück",lake,7),
				new("Arten von Uferblumen mit Zulauf",System.Numerics.BitOperations.PopCount((uint)blooms),3),
				new("Sitzplätze am Teich mit Zulauf",lakeside,2)),
			new("Leuchtbucht",Beacon,"Verbinde beide Leuchttürme über Wege mit der Mühlenbrücke. Setze mit U Windlichter auf den Weg und schalte mit F zum Abend.",
				new("Leuchttürme am Weg",beacons,2),
				new("Wege mit Windlicht am Stück",trail,5),
				new("Abendlicht mit F",plan.Evening?1:0,1)),
			new("Magnolienweg",Magnolia,"Pflanze am Weg vom Mühlsteg Magnolien in drei Farben, Narzissen, Kornblumen, Fingerhut und Pfingstrosen. C färbt die Blüten.",
				new("Magnolien am Weg",avenue,4),
				new("Blütenfarben dieser Magnolien",System.Numerics.BitOperations.PopCount((uint)hues),3),
				new("Landblumen am Weg",System.Numerics.BitOperations.PopCount((uint)blossoms),4)),
			new("Zitronenhof",Lemon,"Bewässere Zitronen, Möhren und Minze im Umkreis von drei Feldern um einen Marktstand. Setze Schirme an den Weg vom Steg.",
				new("Bewässerte Zitronenbäume",lemons,4),
				new("Landernte am selben Stand",harvest,3),
				new("Sonnenschirme am Weg",parasols,2)),
			new("Ährenmeer",Wheat,"Lege ein großes Weizenfeld an. Pflanze Kornblumen und baue zwei Windmühlen direkt an den Rand desselben Feldes.",
				new("Weizenfelder am Stück",field.Size,9),
				new("Kornblumen am Feldrand",field.Flowers,4),
				new("Windmühlen am Feldrand",field.Mills,2)),
			new("Uhrplatz",Clocktower,"Führe den Weg vom Steg durch zwei Arkaden. Der Turm und drei Stadthäuser im Umkreis von drei Feldern brauchen eine Tür zum Weg.",
				new("Pflaster ab dem Steg",paved,9),
				new("Durchgänge unter Arkaden",arcades,2),
				new("Stadthäuser am Uhrturm",row,3)),
			new("Backgasse",Bakery,"Bewässere Weizen, Zitronen und Minze. Die Windmühle beliefert das Backhaus, das Café die Tische. K zeigt die Lieferanten.",
				new("Windmühlen mit Weizen",flour,1),
				new("Café mit Gebäck und Getränken",cafes,1),
				new("Reich gedeckte Bistrotische",trays,2)),
			new("Blütenmarkt",FlowerCart,"Bewässere verschiedene Blumen. Der Laden bindet Sträuße aus drei Sorten und liefert sie an Wagen bis zu drei Felder weit.",
				new("Bewässerte Blumensorten",wateredFlowers.Count,5),
				new("Blumenladen mit drei Sorten",displays,1),
				new("Wagen mit drei Sträußen",carts,2))
		};
	}

	// Score each contiguous crop separately. A flower or mill touching
	// several wheat tiles still belongs to the margin only once.
	private static (int Size,int Flowers,int Mills) Cornfield(GardenPlan plan)
	{
		(int,int,int) best=default;
		int score=0;
		var seen=new HashSet<HexCoord>();
		var margin=new HashSet<HexCoord>();
		var queue=new Queue<HexCoord>();
		foreach (var start in GardenPlan.Fields)
		{
			if (!plan.At(start).Has(Wheat) || !seen.Add(start)) continue;
			int size=0, flowers=0, mills=0;
			margin.Clear();
			queue.Enqueue(start);
			while (queue.TryDequeue(out var cell))
			{
				size++;
				for (int edge=0;edge<6;edge++)
				{
					var next=HexDirections.GetNeighbor(cell,edge);
					var piece=plan.At(next);
					if (piece.Has(Wheat))
					{
						if (seen.Add(next)) queue.Enqueue(next);
					}
					else if (piece.Has(Cornflower) && margin.Add(next)) flowers++;
					else if (piece.Tool==Windtower && margin.Add(next)) mills++;
				}
			}
			// Compare fractions, capped so a long field cannot overshadow
			// another plot that already meets all three goals.
			int value=Math.Min(size,9)*4+Math.Min(flowers,4)*9+Math.Min(mills,2)*18;
			if (value<=score) continue;
			score=value;
			best=(size,flowers,mills);
		}
		return best;
	}

	private static bool Enclosed(GardenPlan plan,HexCoord p,GardenPiece gate)
	{
		if (System.Numerics.BitOperations.PopCount((uint)plan.Exits(p))!=2) return false;
		bool left=false, right=false;
		for (int edge=0;edge<6;edge++)
		{
			if (!gate.Railing(plan.At(HexDirections.GetNeighbor(p,edge)),edge)) continue;
			if ((edge-gate.Turn+6)%6<2) right=true; else left=true;
		}
		return left && right;
	}

	private static int Distance(HexCoord a,HexCoord b)
	{
		int q=a.Q-b.Q,r=a.R-b.R;
		return Math.Max(Math.Max(Math.Abs(q),Math.Abs(r)),Math.Abs(q+r));
	}

	private static int Chain(GardenPlan plan,Func<HexCoord,GardenPiece,bool> matches,
		Func<GardenPiece,GardenPiece,int,bool> connected)
	{
		int longest=0;
		var seen=new HashSet<HexCoord>();
		var queue=new Queue<HexCoord>();
		foreach (var start in GardenPlan.Fields)
		{
			var first=plan.At(start);
			if (!matches(start,first) || !seen.Add(start)) continue;
			int n=0;
			queue.Enqueue(start);
			while (queue.TryDequeue(out var here))
			{
				n++;
				var piece=plan.At(here);
				for (int edge=0;edge<6;edge++)
				{
					var next=HexDirections.GetNeighbor(here,edge);
					var other=plan.At(next);
					if (matches(next,other) && connected(piece,other,edge) && seen.Add(next))
						queue.Enqueue(next);
				}
			}
			longest=Math.Max(longest,n);
		}
		return longest;
	}
}
