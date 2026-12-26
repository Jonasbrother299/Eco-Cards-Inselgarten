internal partial class GardenStudio
{
	private int _centreTab;
	private GardenRim _rim=GardenRim.Star;
	private bool Edging => _tab==GardenEdging.Tab;
	private int SelectedSlot => Edging ? (int)_rim :
		_tool==GardenTool.Erase ? 0 : (int)_tool-_tab*GardenPiece.PerPage;

	private GardenTool BrushSound => !Edging ? _tool : _rim switch
	{
		GardenRim.Light or GardenRim.Pebble => GardenTool.Stones,
		GardenRim.Timber or GardenRim.Wicker => GardenTool.Fence,
		_ => GardenTool.Flower
	};

	private void PickSlot(int index)
	{
		if (Edging) SelectRim((GardenRim)index);
		else Choose(GardenPiece.Slot(_tab,index));
	}

	private void PickTray(int tab)
	{
		if (tab==GardenEdging.Tab) SelectRim(_rim);
		else Choose(_lastTool[tab]);
	}

	private void ToggleEdging()
	{
		if (!Edging) { SelectRim(_rim); return; }
		CancelMove();
		_tab=_centreTab;
		UpdatePalette();
	}

	private void SelectRim(GardenRim rim)
	{
		CancelMove();
		if (!Edging) _centreTab=_tab;
		_tab=GardenEdging.Tab;
		_rim=rim;
		UpdatePalette();
	}

	private static string RimAdvice(GardenRim rim) => rim switch
	{
		GardenRim.None => "Entfernt nur den Rand. Pflanzen und Gebäude bleiben stehen.",
		GardenRim.Light => "Am Abend leuchten die Windlichter auf. Mit F schaltest du das Licht um.",
		GardenRim.Pebble or GardenRim.Wicker or GardenRim.Timber =>
			"Zieht einen gemeinsamen Rand. Wege, Türen und Bäche bleiben offen.",
		_ => $"An passenden Gebäuden blüht auch eine {GardenBoxes.Name(rim)} im Fensterkasten."
	};
}
