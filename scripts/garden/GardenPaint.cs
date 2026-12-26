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
		(GardenTool.Parasol,48)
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
	private const int Columns=12, Cell=128;
	private static int FirstPlain => Models.Length*6;
	private readonly Texture2D[] _images = new Texture2D[FirstPlain+GardenPiece.Count];
	private readonly Texture2D _spade=GD.Load<Texture2D>("res://assets/garden/Spaten.svg");
	internal readonly Texture2D Sheet=GD.Load<Texture2D>("res://assets/garden/Farben.png");

	internal static int Index(GardenPiece piece) =>
		piece.Tint>0 && Allows(piece.Tool) ? Rows[(int)piece.Tool]*6+piece.Tint-1 : FirstPlain+(int)piece.Tool;
	internal static Rect2 Region(int index) => new(index%Columns*Cell,index/Columns*Cell,Cell,Cell);

	internal Texture2D Tool(GardenPiece piece) => piece.Tool==GardenTool.Erase ? _spade : Picture(piece);

	// The zero entry in the plan stands for the oak at its centre.
	internal Texture2D Picture(GardenPiece piece)
	{
		int i=Index(piece);
		return _images[i] ??= new AtlasTexture { Atlas=Sheet, Region=Region(i), FilterClip=true };
	}
}
