using Godot;
using static Godot.Mathf;

internal partial class GardenStudio
{
	private PlacementGuide _guide;
	private HexTile _field;
	private bool _pressing;
	private Vector2 _press;

	private void Select(HexTile tile)
	{
		if (_field == tile) return;
		_field = tile;
		_guide.Select(tile);
		if (tile != null && _tip.Visible && _tip.GetGlobalRect().Grow(32).HasPoint(
			_rig.Camera.UnprojectPosition(tile.GlobalPosition))) _tip.Hide();
		UpdatePreview();
	}

	private void UpdatePreview()
	{
		if (Grouping) { ShowGroup(); return; }
		if (Routing) { ShowRoute(); return; }
		var piece=_origin is { } coord ? Plan.At(coord) : Brush;
		var pattern=_origin==null ? _pattern : GardenPattern.Single;
		var project=ShowProject();
		if (OnMap)
		{
			_props.Preview(null,Brush);
			_map.Present(Plan,_field?.Coord ?? default,piece,_tab,pattern,_paths,_water,_origin,project);
			return;
		}
		_guide.Pattern(_field?.Coord ?? default,pattern,_origin,piece);
		bool swap=_origin is not { } from || _field==null || Plan.At(_field.Coord).Fits(from);
		_props.Preview(swap?_field:null,piece,pattern,Plan,_origin!=null);
	}

	// Select the horizontal hex, not the first branch or lantern struck by a
	// physics ray. Axial cube rounding also works under a rotated camera.
	private HexTile Hit(Vector2 pointer)
	{
		if (OnMap)
			return _map.Hit(pointer) is { } coord ? _board.GetTileView(coord) : null;
		var camera = _rig.Camera;
		var ray = camera.ProjectRayNormal(pointer);
		if (ray.Y>=-.001f) return null;
		var eye = camera.ProjectRayOrigin(pointer);
		var ground = _board.ToLocal(eye+ray*((_board.GlobalPosition.Y+.11f-eye.Y)/ray.Y));
		float q = ground.X/(1.5f*_board.HexSize);
		float r = ground.Z/(Sqrt(3f)*_board.HexSize) - q*.5f;
		return _board.GetTileView(GardenPlan.Nearest(q,r));
	}

	public override void _Input(InputEvent e)
	{
		if (Mixing)
		{
			if (SeedInput(e)) GetViewport().SetInputAsHandled();
			return;
		}
		if (InCatalogue)
		{
			if (_catalogue.Handle(e)) GetViewport().SetInputAsHandled();
			return;
		}
		if (_menu.Visible)
		{
			if (e is InputEventKey { Pressed:true, Echo:false, CtrlPressed:false, MetaPressed:false } pageKey &&
				(HelpNavigation(pageKey.Keycode) || IdeaNavigation(pageKey.Keycode)))
			{
				GetViewport().SetInputAsHandled();
				return;
			}
			if ((_album?.Visible==true || (_page.Visible && !_code.HasFocus())) &&
				e is InputEventKey { Pressed:true, Keycode:Key.N, Echo:false, CtrlPressed:false, MetaPressed:false })
			{
				Projects();
				GetViewport().SetInputAsHandled();
				return;
			}
			if (_page.Visible && !_code.HasFocus() &&
				e is InputEventKey { Pressed:true, Keycode:Key.W, Echo:false, CtrlPressed:false, MetaPressed:false })
			{
				Workshop();
				GetViewport().SetInputAsHandled();
				return;
			}
			if (e.IsActionPressed("ui_cancel") || e is InputEventKey { Pressed:true, Keycode:Key.F1, Echo:false })
			{
				if (!_help.Visible && _page.Visible && e is InputEventKey { Keycode:Key.F1 }) Help();
				else ClosePage();
				GetViewport().SetInputAsHandled();
			}
			return;
		}
		if (_flight!=null) { FlightInput(e); return; }
		if (_walk != null) { WalkInput(e); return; }
		if (Grouping)
		{
			if (GroupInput(e)) GetViewport().SetInputAsHandled();
			return;
		}
		if (Routing)
		{
			if (RouteInput(e)) GetViewport().SetInputAsHandled();
			return;
		}
		if (_stroke==null && !_swatches.Visible && e is InputEventKey { Pressed:true,Echo:false } shortcut &&
			(shortcut.CtrlPressed || shortcut.MetaPressed) && shortcut.Keycode is Key.C or Key.V)
		{
			StartGroup();
			if (shortcut.Keycode==Key.C) TakeGroup();
			else UseLastGroup();
			GetViewport().SetInputAsHandled();
			return;
		}
		if (OnMap && e is not InputEventMouseMotion) _map.Hover(null);
		if (ChooseColour(e) || !_swatches.Visible && (Carry(e) || Paint(e)))
		{
			GetViewport().SetInputAsHandled();
			return;
		}
		if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed:false } click && _pressing)
		{
			_pressing = false;
			if (_press.DistanceTo(click.Position)<6 && GetViewport().GuiGetHoveredControl() == null)
			{
				Select(Hit(click.Position));
				if (_field != null) Put(_field.Data.Coord);
			}
			return;
		}
		if (e is InputEventMouseMotion motion)
		{
			if (_pressing && motion.Position.DistanceTo(_press)>=6) _pressing=false;
			if (OnMap && (motion.ButtonMask!=0 || GetViewport().GuiGetHoveredControl()!=null))
				_map.Hover(null);
			if (!OnMap && (GetViewport().GuiGetHoveredControl()!=null || motion.ButtonMask!=0)) Select(null);
			return;
		}
		if (e is not InputEventKey { Pressed:true } key) return;
		if (key.Echo && key.Keycode is not (Key.Up or Key.Down or Key.Left or Key.Right)) return;
		if (key.CtrlPressed || key.MetaPressed)
		{
			if (key.Keycode is >=Key.Key1 and <=Key.Key9 && _stroke==null && !_swatches.Visible)
				QuickSlot((int)key.Keycode-(int)Key.Key1);
			else if (key.Keycode==Key.F) Catalogue();
			else if (key.Keycode is Key.Z or Key.Y) StepHistory(key.Keycode==Key.Y || key.ShiftPressed);
			else return;
		}
		else if (key.Keycode is >=Key.Key0 and <=Key.Key9)
		{
			PickSlot((int)key.Keycode-(int)Key.Key0);
			if (_field==null) Select(NextField(Vector2.Zero));
		}
		else switch (key.Keycode)
		{
			case Key.A: MixSeeds(); break;
			case Key.I: Catalogue(); break;
			case Key.U: ToggleEdging(); break;
			case Key.D: StartGroup(); break;
			case Key.W: StartRoute(); break;
			case Key.C: ToggleColours(); break;
			case Key.N: Projects(); break;
			case Key.M: Pickup(); break;
			case Key.B: ToggleMap(); break;
			case Key.Q: SwitchTab(-1); break;
			case Key.E: SwitchTab(1); break;
			case Key.X: NextPattern(); break;
			case Key.T: NextWeather(); break;
			case Key.V: Motion(); break;
			case Key.K: WaterMap(); break;
			case Key.Escape: if (OnMap) ToggleMap(); else Menu(); break;
			case Key.O: StartFlight(); break;
			case Key.P: Photograph(); break;
			case Key.Tab: Stroll(); break;
			case Key.F1: Help(); break;
			case Key.Home:
				if (OnMap) Select(_board.GetTileView(_trail.LandingTile?.Coord ?? default));
				else _rig.ShowBoardOverview();
				break;
			case Key.Space: Focus(); break;
			case Key.R: Turn(); break;
			case Key.F: Light(); break;
			case Key.J: NextSeason(); break;
			case Key.G: Wheel(); break;
			case Key.H: Hints(); break;
			case Key.L: Grid(); break;
			case Key.Up or Key.Down or Key.Left or Key.Right:
				var direction = key.Keycode switch
				{
					Key.Up => Vector2.Up, Key.Left => Vector2.Left, Key.Right => Vector2.Right, _ => Vector2.Down
				};
				Select(NextField(direction) ?? _field);
				break;
			case Key.Enter or Key.KpEnter:
				if (_field!=null) Put(_field.Data.Coord);
				else Select(NextField(Vector2.Zero));
				break;
			case Key.Delete or Key.Backspace:
				if (_field!=null) Commit(Plan.Stamp(_field.Data.Coord,default,_pattern,Edging));
				break;
			default: return;
		}
		GetViewport().SetInputAsHandled();
	}

	public override void _UnhandledInput(InputEvent e)
	{
		if (Mixing || InCatalogue || _menu.Visible || _walk!=null || _flight!=null || _swatches.Visible) return;
		if (Routing)
		{
			RoutePointer(e);
			return;
		}
		if (Grouping)
		{
			if (e is InputEventMouseMotion cursor) _map.Hover(Hit(cursor.Position)?.Coord);
			else if (e is InputEventMouseButton { Pressed:true,ButtonIndex:MouseButton.Left or MouseButton.Right } pickGroup && Hit(pickGroup.Position) is { } pivot)
			{
				Select(pivot);
				GetViewport().SetInputAsHandled();
			}
			return;
		}
		if (e is InputEventMouseMotion motion && motion.ButtonMask==0)
		{
			var hit = Hit(motion.Position);
			// Keep the selection when crossing other beds on the way to a button.
			if (OnMap) _map.Hover(hit?.Coord);
			else Select(hit);
		}
		else if (OnMap && e is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed:true } pick)
		{
			if (Hit(pick.Position) is { } tile) Select(tile);
		}
		else if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed:true } click)
		{
			var tile = Hit(click.Position);
			if (OnMap && tile==null) return;
			_pressing = true;
			_press = click.Position;
			Select(tile);
		}
	}
}
