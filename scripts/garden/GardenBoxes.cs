using Godot;
using System;
using static Godot.Mathf;

// Flower boxes are a consequence of two existing layers. The original
// postcard, move, stamp, undo and group operations all know both layers.
internal static class GardenBoxes
{
	private static readonly string[] Flowers={"","Petunie","Lobelie","Hornveilchen","Goldmarie","Hängegeranie"};
	private static readonly string[] Models={"","BoxPetunia","BoxLobelia","BoxViola","BoxBidens","BoxGeranium"};
	internal const int Varieties=(int)GardenRim.Clover;
	internal static bool Bloom(GardenRim rim) => rim is >=GardenRim.Chickweed and <=GardenRim.Clover;
	internal static string Name(GardenRim rim) => Flowers[(int)rim];
	internal static string Model(GardenRim rim) => Models[(int)rim];

	// Coordinates in the local frame of each building. The soil surface is
	// at the origin of the pot, its back faces the wall and +Z faces out.
	private static Transform3D Bracket(float x,float y,float z,float angle,float size=1) =>
		new(new Basis(Vector3.Up,angle).Scaled(Vector3.One*size),new(x,y,z));
	private static readonly Transform3D[] Cottage={
		Bracket(.904f,.558f,0,Pi/2),Bracket(-.904f,.558f,0,-Pi/2)
	};
	private static readonly Transform3D[] Glass={
		Bracket(.304f,.899f,-.842f,Pi,.807f),Bracket(-.304f,.899f,-.842f,Pi,.807f)
	};
	private static readonly Transform3D[] Market={
		Bracket(.873f,.804f,.128f,Pi/2,.936f),Bracket(-.873f,.804f,.128f,-Pi/2,.936f)
	};
	private static readonly Transform3D[] Balcony={
		Bracket(.365f,1.701f,.988f,0,.752f),Bracket(-.365f,1.701f,.988f,0,.752f)
	};
	private static readonly Transform3D[] Belfry={
		Bracket(.714f,1.086f,0,Pi/2,.872f),Bracket(-.714f,1.086f,0,-Pi/2,.872f)
	};
	private static readonly Transform3D[] Shop={
		Bracket(.365f,1.96f,.837f,0,.757f),Bracket(-.365f,1.96f,.837f,0,.757f)
	};
	private static readonly Transform3D[] Oven={
		Bracket(.928f,.625f,-.069f,Pi/2,.887f),Bracket(-.928f,.625f,-.069f,-Pi/2,.887f)
	};
	private static readonly Transform3D[] Nursery={
		Bracket(.898f,.776f,-.062f,Pi/2,.899f),Bracket(-.898f,.776f,-.062f,-Pi/2,.899f)
	};
	private static readonly Transform3D[] Mill={
		Bracket(.689f,1.544f,0,Pi/2,.819f),Bracket(-.689f,1.544f,0,-Pi/2,.819f),
		Bracket(0,1.537f,-.69f,Pi,.845f)
	};
	private static readonly Transform3D[] Shed={
		Bracket(1.026f,1.147f,2.139f,Pi/2),Bracket(1.026f,1.147f,2.965f,Pi/2)
	};
	private static readonly Transform3D[] Gallery={
		Bracket(.652f,3.192f,2.794f,Pi/2,.82f),Bracket(-.652f,3.192f,2.794f,-Pi/2,.82f),
		Bracket(0,3.192f,3.446f,0,.82f),Bracket(0,3.192f,2.142f,Pi,.82f)
	};
	internal static ReadOnlySpan<Transform3D> Mounts(GardenTool host) => host switch
	{
		GardenTool.Cottage=>Cottage, GardenTool.Market=>Market, GardenTool.Greenhouse=>Glass,
		GardenTool.Townhouse=>Balcony, GardenTool.Clocktower=>Belfry, GardenTool.Cafe=>Shop,
		GardenTool.Bakery=>Oven, GardenTool.Florist=>Nursery,
		GardenTool.Windtower=>Mill, GardenTool.Boathouse=>Shed, GardenTool.Beacon=>Gallery,
		_=>default
	};
	internal static bool Fits(GardenTool host) => !Mounts(host).IsEmpty;
	internal static bool Grows(GardenPiece piece) => Bloom(piece.Rim) && Fits(piece.Tool);
}
