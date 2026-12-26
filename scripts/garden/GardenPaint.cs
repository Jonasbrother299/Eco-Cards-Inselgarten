using System;
using Godot;

// The same index controls the shelf, pipette, postcard and world preview.
// The real materials keep their own grain and light response. The pigment
// is applied to only one part of a model, such as a roof, blossom or sail.
internal sealed class GardenPaint
{
	internal static readonly string[] Names = { "Natur", "Mohn", "Honig", "Salbei", "Lagune", "Flieder", "Creme" };
	internal static readonly (GardenTool Tool,int Finish)[] Models =
	{
		(GardenTool.Bench,1),
		(GardenTool.Arbor,16),
		(GardenTool.Well,4),
		(GardenTool.Lavender,18),
		(GardenTool.Sunflower,18),
		(GardenTool.Poppy,18),
		(GardenTool.Bellflower,18),
		(GardenTool.Tulip,18),
		(GardenTool.Daisy,18),
		(GardenTool.Hydrangea,18),
		(GardenTool.Lupin,18),
		(GardenTool.Boardwalk,1),
		(GardenTool.Fence,1),
		(GardenTool.Pavilion,4),
		(GardenTool.Swing,31),
		(GardenTool.Greenhouse,4),
		(GardenTool.Windmill,29),
		(GardenTool.Garland,28),
		(GardenTool.Lily,46),
		(GardenTool.Footbridge,1),
		(GardenTool.Cottage,4),
		(GardenTool.Market,48),
		(GardenTool.Pergola,49),
		(GardenTool.Gate,47),
		(GardenTool.Rose,18),
		(GardenTool.Parasol,48),
		(GardenTool.Iris,46),
		(GardenTool.Lotus,46),
		(GardenTool.Marigold,46),
		(GardenTool.Windtower,29),
		(GardenTool.Pier,1),
		(GardenTool.Seabench,1),
		(GardenTool.Skiff,48),
		(GardenTool.Boathouse,4),
		(GardenTool.Beacon,48),
		(GardenTool.Daffodil,18),
		(GardenTool.Cornflower,18),
		(GardenTool.Foxglove,18),
		(GardenTool.Peony,18),
		(GardenTool.Magnolia,57),
		(GardenTool.Lemon,4),
		(GardenTool.Plaza,60),
		(GardenTool.Arcade,4),
		(GardenTool.Townhouse,4),
		(GardenTool.Bakery,4),
		(GardenTool.Cafe,48),
		(GardenTool.Bistro,48),
		(GardenTool.Florist,48),
		(GardenTool.FlowerCart,1),
		(GardenTool.Clocktower,4)
	};

	private static readonly int[] Rows = Index();
	private static int[] Index()
	{
		int[] lookup=new int[GardenPiece.Count];
		Array.Fill(lookup,-1);
		for (int i=0;i<Models.Length;i++) lookup[(int)Models[i].Tool]=i;
		return lookup;
	}

	internal static bool Allows(GardenTool tool) => (uint)tool<Rows.Length && Rows[(int)tool]>=0;
	internal static int Ink(GardenPiece piece) => piece.Tint==0 || !Allows(piece.Tool) ? 0 :
		Models[Rows[(int)piece.Tool]].Finish*8+piece.Tint;

	// Keep the sheet and its small regions alive only for the lifetime of
	// this studio. The map can draw straight from the same texture.
	private const int Columns=16, Cell=128;
	// The bridge has its own six images after the painted tools and a
	// plain icon after the borders. It uses the same oak stain as a pier.
	private static int FirstPlain => (Models.Length+1)*6;
	private static int Bridge => FirstPlain+GardenPiece.Count+GardenEdging.Names.Length-1;
	private readonly Texture2D[] _images = new Texture2D[Bridge+1];
	private readonly Texture2D _spade=GD.Load<Texture2D>("res://assets/garden/Spaten.svg");
	internal readonly Texture2D Sheet=LoadSheet();

	// Keep the GPU-native BC7 texture on real adapters. A software GPU
	// decodes each filtered block in the fragment loop. Pay that cost once
	// when the studio opens, and keep the original mip chain for the map.
	private static Texture2D LoadSheet()
	{
		const string path="res://assets/garden/Farben.png";
		if (DisplayServer.GetName()=="headless" ||
			RenderingServer.GetVideoAdapterType()!=RenderingDevice.DeviceType.Cpu)
			return GD.Load<Texture2D>(path);
		var source=ResourceLoader.Load<Texture2D>(path,cacheMode:ResourceLoader.CacheMode.Ignore);
		using var image=source.GetImage();
		if (image==null || !image.IsCompressed() || image.Decompress()!=Error.Ok) return source;
		var texture=ImageTexture.CreateFromImage(image);
		source.Dispose();
		return texture;
	}

	internal static int Index(GardenPiece piece) =>
		piece.Drawbridge ? (piece.Tint>0 ? Models.Length*6+piece.Tint-1 : Bridge) :
		piece.Tool==GardenTool.Erase && piece.Rim!=0 ? FirstPlain+GardenPiece.Count+(int)piece.Rim-1 :
		piece.Tint>0 && Allows(piece.Tool) ? Rows[(int)piece.Tool]*6+piece.Tint-1 : FirstPlain+(int)piece.Tool;
	internal static Rect2 Region(int index) => new(index%Columns*Cell,index/Columns*Cell,Cell,Cell);

	internal Texture2D Tool(GardenPiece piece) => piece.Empty ? _spade : Picture(piece);

	// The zero entry in the plan stands for the oak at its centre.
	internal Texture2D Picture(GardenPiece piece)
	{
		int i=Index(piece);
		return _images[i] ??= new AtlasTexture { Atlas=Sheet, Region=Region(i), FilterClip=true };
	}
}
