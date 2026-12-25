using Godot;

public partial class GameManager
{
	private static GardenSlot _gardenRequest;
	private GardenSlot _gardenSlot;
	internal static bool GardenRequested => _gardenRequest != null;

	internal static void PrepareGarden(GardenSlot slot)
	{
		ClearTutorialSkipRequest();
		_gardenRequest = slot;
	}

	// Reuse the island scene, light, river and camera. Omit the match HUD,
	// encounter effects and hand before they can subscribe to input or events.
	internal void SelectGardenScene(Node world)
	{
		if (!GardenRequested) return;
		_gardenSlot = _gardenRequest;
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
}
