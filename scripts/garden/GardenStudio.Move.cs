using Godot;

internal partial class GardenStudio
{
	private HexCoord? _origin;
	private bool _dragging;

	// Keep the plan and the selected paintbrush unchanged until the drop.
	// Moving a single plant never repeats with the mirror or wreath brush.
	private void Pickup()
	{
		if (_origin!=null) { CancelMove(); return; }
		if (_field==null || Plan.At(_field.Coord).Empty)
		{
			Hint("Wähle zum Versetzen zuerst ein bepflanztes oder bebautes Feld.");
			return;
		}
		_origin=_field.Coord;
		_pressing=false;
		_saved.Text="Ziel wählen   ·   Esc";
		_rotate.Disabled=true;
		_colours.Disabled=true;
		Hint("Ziel anklicken oder mit Enter bestätigen. Belegte Felder tauschen die Plätze.");
		UpdatePreview();
	}

	private void CancelMove()
	{
		if (_origin==null) return;
		_origin=null;
		_dragging=false;
		_pressing=false;
		_tip.Hide();
		ShowStatus();
		_rotate.Disabled=!Brush.Rotates && Brush.Tool!=GardenTool.Pier;
		ShowColour();
		UpdatePreview();
	}

	private void DropAt(HexCoord to)
	{
		if (_origin is not { } from) return;
		var next=Plan.Swap(from,to);
		CancelMove();
		if (!Plan.At(from).Fits(to) || !Plan.At(to).Fits(from))
		{
			Hint(Plan.At(from).Drawbridge || Plan.At(to).Drawbridge ?
				"Die Brücke braucht zwei freie Ufer. Wähle eine passende Stelle am Wasser." :
				"Die Uferbauten brauchen ein Feld am Wasser. Die Mühlenbrücke bleibt frei.");
			return;
		}
		if (next==Plan) return;
		_sounds.Place(next.At(to).Tool);
		Commit(next);
	}

	private bool Carry(InputEvent e)
	{
		if (_stroke!=null) return false;
		if (_origin==null)
		{
			if (e is not InputEventMouseButton { ButtonIndex:MouseButton.Left, AltPressed:true, Pressed:true } start ||
				GetViewport().GuiGetHoveredControl()!=null) return false;
			Select(Hit(start.Position));
			Pickup();
			_dragging=_origin!=null;
			return true;
		}
		if (e.IsActionPressed("ui_cancel"))
		{
			CancelMove();
			return true;
		}
		if (e is InputEventKey { Pressed:true } key)
		{
			if (_dragging) return true;
			if (key.Keycode==Key.M)
			{
				if (!key.Echo && _field!=null) DropAt(_field.Coord);
				return true;
			}
			if (key.Keycode is not (Key.Up or Key.Down or Key.Left or Key.Right or Key.Enter or Key.KpEnter))
				CancelMove();
			return false;
		}
		if (e is InputEventMouseButton { ButtonIndex:MouseButton.Left } click)
		{
			if (click.Pressed)
			{
				if (GetViewport().GuiGetHoveredControl()!=null) return false;
				_dragging=true;
			}
			else if (_dragging)
			{
				if (GetViewport().GuiGetHoveredControl()==null && Hit(click.Position) is { } tile)
				{
					Select(tile);
					DropAt(tile.Coord);
				}
				else CancelMove();
			}
			else return false;
			return true;
		}
		if (_dragging && e is InputEventMouseMotion motion)
		{
			var target=GetViewport().GuiGetHoveredControl()==null ? Hit(motion.Position) : null;
			if (!OnMap || target!=null) Select(target);
			return true;
		}
		return false;
	}
}
