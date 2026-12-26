using Godot;
using static ForestUI;

// This scene never starts a turn, creates a hand, resolves an event or
// updates the chronicle. The garden file is independent of both match slots.
internal partial class GardenStudio : CanvasLayer
{
	private GardenSlot _slot;
	private GardenHistory _history;
	private BoardManager _board;
	private CameraRigController _rig;
	private DroughtWorldEffect _world;
	private GardenClimate _climate;
	private WaterMill _mill;
	private WildlifeTrail _trail;
	private GardenProps _props;
	private GardenTool _tool = GardenTool.Flower;
	private int _rotation;
	private bool _longPier;
	private int _tab;
	private GardenPattern _pattern;
	private bool _saveFailed;
	// The preview is never written to the slot or the editor's undo stack.
	private GardenPlan _tour, _rendered;
	internal GardenPlan Plan => _stroke ?? _scene ?? _tour ?? _history.Now;
	private GardenPiece Brush => Edging ? new(GardenTool.Erase,0,0,_rim) : PresetFor(_tool) with { Second=_second };
	private GardenPiece PresetFor(GardenTool tool) =>
		new(tool,_rotation,_tints[(int)tool],Drawbridge:tool==GardenTool.Pier && _longPier);
	private void SelectPier(bool span)
	{
		if (_longPier==span) return;
		_longPier=span;
		_shownTab=-1;
	}

	internal void Start(GardenSlot slot, BoardManager board, WildlifeTrail trail, WaterMill mill,
		CameraRigController rig, DroughtWorldEffect world)
	{
		_slot = slot;
		_board = board;
		_rig = rig;
		_world = world;
		_trail = trail;
		_mill = mill;
		_history = new GardenHistory(slot.Plan ?? new GardenPlan());
		_props = new GardenProps { Name = "Gartenmöbel" };
		board.AddChild(_props);
		_props.Start(board,rig.Camera,_trail.LandingTile?.Coord);
		_sounds = new GardenSound(this);
		_trail.Light(true);
		_world.BeginGarden(Plan.Season);
		_climate=new GardenClimate(board,world,_sounds,_props,trail,mill);
		BuildPalette();
		Arrange();
		GetViewport().SizeChanged += Arrange;
		Refresh();
		Save();
	}

	private void Save()
	{
		if (_slot.Plan != Plan || _slot.Recovered)
			_saveFailed = !_slot.Save(Plan);
		else _saveFailed = false;
		ShowStatus();
	}

	private void ShowStatus()
	{
		_saved.Text = _saveFailed ? "Speichern fehlgeschlagen" : $"{Plan.Count}/60   ·   Gespeichert";
		_saved.AddThemeColorOverride("font_color",_saveFailed ? Danger : Mint);
	}

	private void Commit(GardenPlan plan)
	{
		CancelMove();
		if (_flight!=null)
		{
			// A temporary season for a flight never reaches the garden file
			// or the undo stack, even on a visit to an imported design.
			AdjustFlight(plan);
			return;
		}
		if (_tour != null)
		{
			_tour = plan;
			Refresh();
			return;
		}
		if (!_history.Change(plan)) return;
		Refresh();
		Save();
	}

	private void StepHistory(bool redo)
	{
		CancelMove();
		var before = Plan;
		if (redo) _history.Redo();
		else _history.Undo();
		if (before == Plan) return;
		Refresh();
		Save();
	}

	private void Refresh()
	{
		if (!OnMap || _walk!=null) RefreshWorld();
		UpdatePalette();
	}

	// Editing on paper can change many beds in one stroke. Materialize
	// only the net changes on returning to a live camera or visiting a plan.
	private void RefreshWorld()
	{
		var before = _rendered;
		if (before==Plan) return;
		_rendered = Plan;
		_climate.Set(before,Plan,before==null || _props.Still || (_flight==null && (OnMap || _tour!=null)));
		_sounds.Ambience(Plan.Evening,Plan.Season,_walk?.River??0);
		if (before?.Wheel != Plan.Wheel) _mill?.GardenWheel(Plan.Wheel);

		bool plants = false;
		foreach (var cell in GardenPlan.Fields)
		{
			var old = before?.At(cell) ?? default;
			var next = Plan.At(cell);
			if (old.Plant == next.Plant) continue;
			var tile = _board.GetTileData(cell);
			if (tile.Plant != null) tile.RemovePlant();
			if (next.Plant != PlantType.None)
			{
				var plant = new PlantInstance(PlantDatabase.Get(next.Plant),false);
				while (!plant.IsMature) plant.GrowOneRound();
				tile.PlacePlant(plant);
			}
			_board.GetTileView(cell).UpdateVisualState();
			plants = true;
		}
		if (plants)
		{
			_board.RecalculateLightLevels();
			if (_props.Still) StillLeaves();
		}
		_props.Display(before,Plan,!OnMap && _tour==null);
	}

	private void Choose(GardenTool tool,GardenSeed companion=default)
	{
		CancelMove();
		_tool=tool;
		_second=companion;
		if (Edging) _tab=_centreTab;
		if (tool!=GardenTool.Erase)
		{
			_tab=GardenPiece.Page(tool);
			_lastTool[_tab]=tool;
		}
		UpdatePalette();
	}

	private void Put(HexCoord coord)
	{
		if (_origin!=null) { DropAt(coord); return; }
		if (coord.Equals(default))
		{
			Hint("Die alte Eiche bleibt stehen. Wähle eine andere Stelle.");
			return;
		}
		if (!Brush.Fits(coord))
		{
			Hint(Brush.Drawbridge ? "Die Brücke braucht zwei freie Ufer. Wähle eine türkis markierte Stelle." :
				coord.Equals(GardenShore.Landing) ? "Lass die Mühlenbrücke frei. Wähle eine andere Stelle am Ufer." :
				"Hier ist es zu weit zum Wasser. Wähle eines der türkis markierten Uferfelder.");
			return;
		}
		var plan = Plan.Stamp(coord,Brush,_pattern,Edging);
		if (plan != Plan) _sounds.Place(BrushSound);
		Commit(plan);
	}

	private void Turn()
	{
		if (Brush.Tool==GardenTool.Pier)
		{
			SelectPier(!_longPier);
			if (_field?.Coord is { } p && Plan.At(p) is { Tool:GardenTool.Pier } pier &&
				pier.Drawbridge!=_longPier && Brush.Fits(p))
			{
				_tints[(int)_tool]=pier.Tint;
				Put(p);
			}
			UpdatePalette();
			if (_longPier && _field!=null && !Brush.Fits(_field.Coord))
				Hint("Die Brücke braucht zwei freie Ufer. Wähle eine türkis markierte Stelle.");
			return;
		}
		if (!Brush.Rotates) return;
		if (_field?.Data.Coord is { } coord && Plan.At(coord).Tool == _tool &&
			Plan.At(coord).Second.Tool==Brush.Second.Tool)
		{
			_tints[(int)_tool]=Plan.At(coord).Tint;
			_second=Plan.At(coord).Second;
			_rotation = (Plan.At(coord).Turn+1)%6;
			Commit(Plan.Stamp(coord,Brush,_pattern));
		}
		else _rotation = (_rotation+1)%6;
		UpdatePalette();
	}

	private void NextSeason() => Commit(Plan with { Season = (Season)(((int)Plan.Season+1)%4) });
	private void NextWeather() => Commit(Plan with { Weather=(GardenWeather)(((int)Plan.Weather+1)%3) });
	private void Light() => Commit(Plan with { Evening = !Plan.Evening });
	private void Wheel() => Commit(Plan with { Wheel = !Plan.Wheel });

	private void Photograph()
	{
		if (_flight!=null)
		{
			PostcardCamera.Open(this,_cinema,portrait:true);
			return;
		}
		CancelMove();
		Select(null);
		if (_walk==null && OnMap) ToggleMap();
		_walk?.FramePhoto();
		PostcardCamera.Open(this,_walk==null ? _palette : _stroll,portrait:_walk!=null);
	}

	public override void _ExitTree()
	{
		GetViewport().SizeChanged -= Arrange;
		GetWindow().FilesDropped -= Drop;
	}
}
