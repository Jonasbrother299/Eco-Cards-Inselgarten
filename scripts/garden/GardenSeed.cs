using static GardenTool;

// Each half is planted facing out from the centre of its bed. The order
// below is part of the interchange format. Zero is an undivided bed.
internal readonly record struct GardenSeed(GardenTool Tool,int Tint=0)
{
	internal static readonly GardenTool[] Plants={
		Lavender,Sunflower,Poppy,Bellflower,Tulip,Daisy,Hydrangea,Lupin,Fern,
		Daffodil,Cornflower,Foxglove,Peony,Wheat,Carrot,Mint
	};
	private static readonly string[] Halves=System.Array.ConvertAll(Plants,p=>"Half"+p);
	internal static string Model(GardenTool plant) => Halves[System.Array.IndexOf(Plants,plant)];
	private const int Colours=7;
	internal const int MaxCode=16*Colours;
	internal static bool Allows(GardenTool tool) => tool is >=Lavender and <=Fern or
		>=Daffodil and <=Peony or >=Wheat and <=Mint;

	internal GardenSeed Normalized() => !Allows(Tool) ? default :
		GardenPaint.Allows(Tool) && (uint)Tint<Colours ? this : new(Tool);

	internal char Code => Tool==Erase ? '\0' :
		(char)(1+System.Array.IndexOf(Plants,Tool)*Colours+Tint);

	internal static GardenSeed Read(int value) => value==0 ? default :
		new(Plants[(value-1)/Colours],(value-1)%Colours);
}
