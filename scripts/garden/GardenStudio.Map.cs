using Godot;
using static ForestUI;

// Both representations edit the same GardenHistory. Suspending the 3-D
// viewport while this sheet is opaque also makes dense gardens cheap to edit.
internal partial class GardenStudio
{
	private Control _mapLayer;
	private GardenMap _map;
	private Label _viewHint;
	private Button _menuButton;
	private bool _paths, _water;

	private void WaterMap()
	{
		bool enabled=!(OnMap && _water);
		if (!OnMap) ToggleMap();
		_water=enabled;
		_paths=false;
		Style(_grid,21);
		Style(_waterButton,19,_water);
		UpdatePreview();
	}
	private bool OnMap => _mapLayer?.Visible==true;

	private void ToggleMap()
	{
		CancelMove();
		_pressing = false;
		_tip.Hide();
		if (_mapLayer==null)
		{
			_mapLayer = new Control { Name = "PlanSheet", Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
			_palette.AddChild(_mapLayer);
			_palette.MoveChild(_mapLayer,1);
			_mapLayer.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
			ForestBackdrop.Attach(_mapLayer,image:"res://assets/garden/Inselgarten.png");
			_map = new GardenMap { Name = "GardenMap" };
			_mapLayer.AddChild(_map);
			_map.Build(_trail.LandingTile?.Coord ?? default,Art,
				() => { if (_field!=null) Put(_field.Coord); },Focus,Pickup);
		}
		_mapLayer.Visible = !OnMap;
		_guide.Visible = !OnMap;
		Style(_waterButton,19,OnMap && _water);
		if (!OnMap) RefreshWorld();
		_rig.SetInteractionEnabled(!OnMap);
		_viewHint.Text = OnMap ? "3D  ·  B" : "Plan  ·  B";
		_menuButton.Text = OnMap ? "Menü" : "Menü  ·  Esc";
		_grid.Text = OnMap ? "Wege  ·  L" : "Raster  ·  L";
		_grid.TooltipText = OnMap ? "Alle Wege, Brücken und Durchgänge zeigen, die mit dem Steg verbunden sind." :
			"Umrisse der bebaubaren Felder anzeigen.";
		Style(_grid,21,OnMap ? _paths : !_guide.OnlySelection);
		if (OnMap && _field==null) Select(_board.GetTileView(_trail.LandingTile?.Coord ?? default));
		UpdatePreview();
	}

	private static Texture2D Art(GardenTool tool)
	{
		var plant = new GardenPiece(tool,0).Plant;
		return plant!=PlantType.None ? Icon(plant) : PropIcon(tool);
	}

	private void Focus()
	{
		if (OnMap) ToggleMap();
		if (_field==null || _field.Coord.Equals(default)) _rig.ShowBoardOverview();
		else _rig.FocusTile(_field);
	}

	private HexTile NextField(Vector2 direction)
	{
		if (!OnMap) return _guide.Navigate(_field,direction);
		var at = _field?.Coord ?? _trail.LandingTile?.Coord ?? default;
		return _board.GetTileView(_map.Navigate(at,direction));
	}
}
