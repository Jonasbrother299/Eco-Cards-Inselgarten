using Godot;

public partial class GameManager
{
	private sealed record GardenRequest(GardenSlot Slot, GardenGift? Gift);
	private static GardenRequest _gardenRequest;
	private GardenGift? _gardenGift;
	private GardenSlot _gardenSlot;
	internal static bool GardenRequested => _gardenRequest != null;

	internal static void PrepareGarden(GardenSlot slot, GardenGift? gift)
	{
		ClearTutorialSkipRequest();
		_gardenRequest = new(slot,gift);
	}

	// Reuse the island scene, light, river and camera. Omit the match HUD,
	// encounter effects and hand before they can subscribe to input or events.
	internal void SelectGardenScene(Node world)
	{
		if (!GardenRequested) return;
		(_gardenSlot,_gardenGift) = _gardenRequest;
		_gardenRequest = null;
		foreach (string name in new[] { "UI","PlantInspection","FishController","PestPlantSwarmEffect","RainLensLayer" })
			world.GetNodeOrNull(name)?.Free();
	}

	private void StartGarden()
	{
		SetProcessInput(false);
		SetProcessUnhandledInput(false);
		PlaceStarterOak();
		_trail = new WildlifeTrail(_boardManager,GetNodeOrNull<StylizedBridgeController>("../Waldbruecke"),Chapter.Mill);
		if (_trail.LandingTile != null)
		{
			_mill = new WaterMill();
			_mill.Build(_trail);
		}
		ConfigureCameraRig();
		var studio = new GardenStudio { Name = "GardenStudio", Layer = 31 };
		GetParent().AddChild(studio);
		studio.Start(_gardenSlot,_boardManager,_trail,_mill,_cameraRig,GetNode<DroughtWorldEffect>("../WorldEnvironment"));
	}

	// The full-screen plan preview suspends 3D. Wait until the loading
	// curtain has covered the first two island frames before showing it.
	internal void ShowGardenOffer()
	{
		if (_gardenGift is not { } prize) return;
		_gardenGift = null;
		GetNode<GardenStudio>("../GardenStudio").OfferGift(prize);
	}
}
