using Godot;

internal partial class GardenStudio
{
	private GardenPlan _stroke;
	private HexCoord? _lastCell;

	private bool Paint(InputEvent e)
	{
		if (_stroke==null)
		{
			if (e is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed:true } start ||
				!(start.ShiftPressed || start.CtrlPressed || start.MetaPressed) ||
				GetViewport().GuiGetHoveredControl()!=null) return false;
			var tile = Hit(start.Position);
			if (tile == null) return false;
			Select(tile);
			_pressing = false;
			if (start.CtrlPressed || start.MetaPressed)
			{
				if (!tile.Coord.Equals(default))
				{
					var sample = Plan.At(tile.Coord);
					if (Edging) { SelectRim(sample.Rim); return true; }
					_rotation = sample.Turn;
					if (sample.Tool==GardenTool.Pier) SelectPier(sample.Drawbridge);
					_tints[(int)sample.Tool]=sample.Tint;
					Choose(sample.Tool,sample.Second);
				}
				return true;
			}
			_stroke = Plan;
			_lastCell = null;
			BrushTo(tile);
			return true;
		}

		if (e is InputEventMouseMotion move)
		{
			var tile = GetViewport().GuiGetHoveredControl()==null ? Hit(move.Position) : null;
			if (!OnMap || tile!=null) Select(tile);
			if (tile!=null) BrushTo(tile);
			else _lastCell = null;
		}
		if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed:false } end)
		{
			if (GetViewport().GuiGetHoveredControl()==null && Hit(end.Position) is { } tile)
			{
				Select(tile);
				BrushTo(tile);
			}
			EndStroke(true);
		}
		if (e.IsActionPressed("ui_cancel")) EndStroke(false);
		return true;
	}

	private void BrushTo(HexTile tile)
	{
		if (_lastCell?.Equals(tile.Coord) == true) return;
		var before = Plan;
		_stroke = Plan.Stroke(_lastCell ?? tile.Coord,tile.Coord,Brush,_pattern,Edging);
		_lastCell = tile.Coord;
		if (Plan==before) return;
		_sounds.Place(BrushSound);
		_tip.Hide();
		Refresh();
		_saved.Text = $"{Plan.Count}/60   ·   Esc bricht ab";
	}

	private void EndStroke(bool keep)
	{
		var draft = _stroke;
		if (draft == null) return;
		_stroke = null;
		_lastCell = null;
		if (keep) _history.Change(draft);
		if (draft != Plan) Refresh();
		else UpdatePalette();
		Save();
	}

	public override void _Notification(int what)
	{
		if (what == NotificationApplicationFocusOut)
		{
			_pressing = false;
			CancelMove();
			_walk?.Release();
			EndStroke(true);
		}
	}
}
