using Godot;

// Numbers are stable across save files, keyboard pages and postcards.
// The original nine slots are also the compact 1.2 interchange alphabet.
internal enum GardenTool
{
	Erase, Moss, Flower, Mushroom, Birch, Stones, Lantern, Bench, Arbor, Well,
	Lavender, Sunflower, Poppy, Bellflower, Tulip, Daisy, Hydrangea, Lupin, Fern,
	Cherry, Apple, Maple, Fir, Willow, Currant, Pumpkin, Strawberry, Tomato,
	Boardwalk, Fence, Hedge, Pavilion, Swing, Greenhouse, Firepit, Windmill, Garland,
	Spring, Channel, Pond, Lily, Reeds, Footbridge, Jet, Waterwheel, Spout,
	Cottage, Market, Pergola, Wall, Gate, Vine, Raised, Rose, Parasol,
	Iris, Lotus, Marigold, Windtower, Pier, Seabench, Skiff, Boathouse, Beacon,
	Daffodil, Cornflower, Foxglove, Peony, Magnolia, Lemon, Wheat, Carrot, Mint,
	Plaza, Arcade, Townhouse, Bakery, Cafe, Bistro, Florist, FlowerCart, Clocktower
}

internal enum GardenPattern { Single, Mirror, Triple, Wreath }
internal enum GardenWeather { Clear, Shower, Mist }

internal readonly record struct GardenPiece(GardenTool Tool, int Turn, int Tint=0, GardenRim Rim=GardenRim.None, bool Drawbridge=false, GardenSeed Second=default)
{
	internal const int PerPage = 9;
	internal const int Count = (int)GardenTool.Clocktower+1;
	internal static readonly string[] Pages = { "Grundset","Blüten","Baum & Beet","Bauten","Wasser","Hof","Ufer","Landbeet","Dorf" };
	internal static int Page(GardenTool tool) => ((int)tool-1)/PerPage;
	internal static GardenTool Slot(int page,int number) =>
		number==0 ? GardenTool.Erase : (GardenTool)(page*PerPage+number);

	internal bool Empty => Tool==GardenTool.Erase && Rim==GardenRim.None;
	public PlantType Plant => Tool switch
	{
		GardenTool.Moss => PlantType.Moss,
		GardenTool.Flower => PlantType.Flower,
		GardenTool.Mushroom => PlantType.Mushroom,
		GardenTool.Birch => PlantType.Birch,
		_ => PlantType.None
	};

	private static readonly string[] Names =
	{
		"Entfernen", "Moos", "Blume", "Pilz", "Birke", "Steinweg", "Laterne", "Bank", "Rosenbogen", "Brunnen",
		"Lavendel", "Sonnenblume", "Mohn", "Glockenblume", "Tulpe", "Margerite", "Hortensie", "Lupine", "Farn",
		"Kirsche", "Apfelbaum", "Ahorn", "Tanne", "Weide", "Johannisbeere", "Kürbis", "Erdbeere", "Tomate",
		"Holzweg", "Zaun", "Hecke", "Pavillon", "Schaukel", "Glashaus", "Feuerschale", "Windrad", "Lichterkette",
		"Quelle", "Bachlauf", "Teich", "Seerose", "Schilf", "Bachbrücke", "Fontäne", "Wasserrad", "Kippbrunnen",
		"Gartenhaus", "Marktstand", "Pergola", "Steinmauer", "Gartentor", "Weinrebe", "Hochbeet", "Rosenbusch", "Sonnenschirm",
		"Schwertlilie", "Lotus", "Dotterblume", "Windmühle", "Steg", "Seebank", "Ruderboot", "Bootshaus", "Leuchtturm",
		"Narzisse", "Kornblume", "Fingerhut", "Pfingstrose", "Magnolie", "Zitronenbaum", "Weizen", "Möhren", "Minze",
		"Pflaster", "Arkade", "Stadthaus", "Backhaus", "Café", "Bistrotisch", "Blumenladen", "Blumenwagen", "Uhrturm"
	};

	public static string Name(GardenTool tool) => Names[(int)tool];

	internal bool Mixed => Second!=default;
	internal bool Has(GardenTool crop) => Tool==crop || Mixed && Second.Tool==crop;
	internal GardenPiece OtherHalf => Mixed ? new(Second.Tool,(Turn+3)%6,Second.Tint) : default;
	internal bool Quay => Tool is >=GardenTool.Pier and <=GardenTool.Beacon;
	internal string Title => Mixed ? Name(Tool)+" + "+Name(Second.Tool) : Drawbridge ? "Klappbrücke" : Name(Tool);
	internal string Model(HexCoord p) => Mixed ? GardenSeed.Model(Tool) : Drawbridge ? GardenSpan.At(p).Model : Tool.ToString();
	internal bool Fits(HexCoord p) => !Quay || (Drawbridge ? GardenShore.Crossing(p) : GardenShore.Free(p));
	public bool Path => Quay || Tool is GardenTool.Stones or GardenTool.Arbor or GardenTool.Boardwalk or GardenTool.Gate
		or GardenTool.Pavilion or GardenTool.Footbridge or GardenTool.Pergola or GardenTool.Plaza or GardenTool.Arcade;
	// Edge 5 faces +Z. Walkers can only leave a bridge along its deck.
	internal bool Open(int edge) => Path && (Tool is not (GardenTool.Footbridge or GardenTool.Gate or GardenTool.Arcade) || (Turn+2)%3==edge%3);
	internal bool Road(GardenPiece other,int edge) => Open(edge) && other.Open((edge+3)%6);
	internal bool HasDoor => Tool is GardenTool.Cottage or GardenTool.Market or GardenTool.Greenhouse or GardenTool.Windtower
		or GardenTool.Townhouse or GardenTool.Bakery or GardenTool.Cafe or GardenTool.Florist or GardenTool.Clocktower;
	internal bool Orders => Tool is GardenTool.Windtower or GardenTool.Bakery or GardenTool.Cafe or GardenTool.Bistro
		or GardenTool.Florist or GardenTool.FlowerCart;
	internal bool CutFlower => Tool is GardenTool.Flower or >=GardenTool.Lavender and <=GardenTool.Lupin
		or GardenTool.Rose or >=GardenTool.Daffodil and <=GardenTool.Peony;
	internal int Front => (Turn+5)%6;
	private bool Threshold(int edge) => HasDoor && edge==Front;
	// Continue the surface up to the door without turning the house
	// into a through road. Two houses facing one another make no path.
	internal bool Paved(GardenPiece other,int edge) =>
		Open(edge) ? other.Open((edge+3)%6) || other.Threshold((edge+3)%6) :
		Threshold(edge) && other.Open((edge+3)%6);
	internal bool Square => Tool is GardenTool.Plaza or GardenTool.Arcade;
	internal bool Terrace => Quay || Tool is GardenTool.Boardwalk or GardenTool.Pavilion or GardenTool.Pergola;
	public bool Timber => Terrace || Tool==GardenTool.Footbridge;
	public bool Seat => Tool is GardenTool.Seabench or GardenTool.Bench or GardenTool.Swing or GardenTool.Parasol or GardenTool.Bistro;
	public bool Rotates => Mixed || Turns;
	private bool Turns => Tool is GardenTool.Bench or GardenTool.Lantern or GardenTool.Arbor or GardenTool.Well
		or GardenTool.Sunflower or GardenTool.Willow or GardenTool.Pavilion or GardenTool.Swing
		or GardenTool.Greenhouse or GardenTool.Windmill or GardenTool.Spring or GardenTool.Reeds
		or GardenTool.Footbridge or GardenTool.Waterwheel or GardenTool.Spout
		or GardenTool.Cottage or GardenTool.Market or GardenTool.Pergola or GardenTool.Gate
		or GardenTool.Vine or GardenTool.Raised or GardenTool.Parasol or GardenTool.Windtower
		or GardenTool.Daffodil or GardenTool.Foxglove or GardenTool.Carrot
		or >=GardenTool.Arcade and <=GardenTool.Clocktower;
	public bool Botanical => Tool is >=GardenTool.Lavender and <=GardenTool.Tomato
		or GardenTool.Vine or GardenTool.Raised or GardenTool.Rose or >=GardenTool.Daffodil and <=GardenTool.Mint;
	internal bool Aquatic => Tool is >=GardenTool.Iris and <=GardenTool.Marigold;
	public bool Water => Aquatic || Tool is GardenTool.Well or >=GardenTool.Spring and <=GardenTool.Spout;
	internal bool Pool => Aquatic || Tool is GardenTool.Pond or GardenTool.Lily or GardenTool.Reeds;
	public bool Source => Tool is GardenTool.Well or GardenTool.Spring;
	public bool Border => Tool is GardenTool.Hedge or GardenTool.Fence or GardenTool.Wall or GardenTool.Gate;
	public bool Lamp => Tool is GardenTool.Lantern or GardenTool.Garland;
	public bool Lights => Lamp || Tool is GardenTool.Firepit or GardenTool.Greenhouse or GardenTool.Pavilion or GardenTool.Cottage
		or GardenTool.Windtower or GardenTool.Pier or GardenTool.Skiff or GardenTool.Boathouse or GardenTool.Beacon
		or GardenTool.Townhouse or GardenTool.Bakery or GardenTool.Cafe or GardenTool.Florist or GardenTool.Clocktower or GardenTool.Arcade;
	public bool Glows => Lamp || Tool is GardenTool.Arcade or GardenTool.Firepit or GardenTool.Pier or GardenTool.Skiff
		or GardenTool.Boathouse or GardenTool.Beacon;
	public bool Powered => Tool is GardenTool.Jet or GardenTool.Waterwheel or GardenTool.Spout;

	public bool Railing(GardenPiece other,int edge)
	{
		if (!Border || !other.Border) return false;
		if (Tool==GardenTool.Gate) return other.Tool is GardenTool.Fence or GardenTool.Wall && !Open(edge);
		if (other.Tool==GardenTool.Gate) return other.Railing(this,(edge+3)%6);
		return Tool==other.Tool;
	}

	// Connect fences to the two hinges, not across the path through the gate.
	// The walkable collision segments use these very same anchor points.
	internal Vector2 Socket(int edge)
	{
		if (Tool!=GardenTool.Gate) return Vector2.Zero;
		float side=Mathf.PosMod(edge-Turn,6)<2 ? .775f : -.775f;
		return Vector2.FromAngle(-Turn*Mathf.Pi/3)*side;
	}
	public bool Cord(GardenPiece other) => Lamp && other.Lamp &&
		(Tool==GardenTool.Garland || other.Tool==GardenTool.Garland);

	// Radii match the stone rings of the baked basins. Keep a little
	// overlap at the mouths so joins survive the two levels of detail.
	public float Mouth => Tool switch
	{
		GardenTool.Well => .646f,
		GardenTool.Channel => .247f,
		GardenTool.Footbridge => .385f,
		_ when Pool => .68f,
		GardenTool.Jet => .611f,
		_ => .542f
	};

	internal bool Paintable => GardenPaint.Allows(Tool);
	public GardenPiece Normalized()
	{
		var partner=Mixed && GardenSeed.Allows(Tool) ? Second.Normalized() : default;
		return new(Tool,Turns || partner!=default ? Mathf.PosMod(Turn,6) : 0,
			Paintable && (uint)Tint<GardenPaint.Names.Length ? Tint : 0,
			(uint)Rim<GardenEdging.Names.Length ? Rim : GardenRim.None,Drawbridge && Tool==GardenTool.Pier,partner);
	}
}
