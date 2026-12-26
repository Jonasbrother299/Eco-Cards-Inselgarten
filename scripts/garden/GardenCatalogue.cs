using Godot;
using System.Collections.Generic;
using static ForestUI;

internal partial class GardenCatalogue : Control
{
	private const int Columns=5, PageSize=15;
	private GardenIndex _index;
	private GardenFilter _mode;
	private List<GardenIndex.Entry> _results;
	private GardenShortcuts _slots;
	private GardenPaint _art;
	private System.Action<GardenPiece?> _finish;
	private System.Func<GardenPiece,string> _help;
	private System.Func<GardenPiece,GardenPiece> _brush;
	private int _cursor, _hot=-1;
	private GardenPiece _picked;
	private int Page=>_cursor/PageSize;

	internal void SetUp(GardenProps garden,GardenShortcuts slots,GardenPaint art,System.Action<GardenPiece?> close,
		System.Func<GardenPiece,string> advice,System.Func<GardenPiece,GardenPiece> brush)
	{
		_slots=slots;
		_art=art;
		_finish=close;
		_help=advice;
		_brush=brush;
		Build(garden);
	}

	internal void Open(GardenPlan design,GardenPiece current)
	{
		_index=new(design);
		_search.Text="";
		_mode=GardenFilter.All;
		Show();
		Pins();
		Filter(_mode,current);
		_search.GrabFocus();
	}

	private void Filter(GardenFilter filter,GardenPiece? current=null)
	{
		_mode=filter;
		for (int i=0;i<_filters.Length;i++) Style(_filters[i],22,(int)filter==i);
		Search(current);
	}

	private void Search(GardenPiece? preferred=null)
	{
		_results=_index.Find(_search.Text,_mode);
		_cursor=preferred is { } p ? Mathf.Max(0,_results.FindIndex(x=>x.Piece.Tool==p.Tool && x.Piece.Rim==p.Rim && x.Piece.Drawbridge==p.Drawbridge)) : 0;
		PageCards();
	}

	private void PageCards()
	{
		int n=_results.Count;
		_found.Text=$"{n} Treffer";
		_previous.Disabled=Page==0;
		_next.Disabled=(Page+1)*PageSize>=n;
		_number.Text=n==0 ? "" : $"Seite {Page+1} von {(n+PageSize-1)/PageSize}";
		_blank.Visible=n==0;
		for (int i=0;i<PageSize;i++)
		{
			int slot=Page*PageSize+i;
			var card=_tiles[i];
			card.Visible=slot<n;
			if (slot>=n) continue;
			var row=_results[slot];
			_names[i].Text=row.Name;
			int size=21;
			while (size>16 && Bold.GetStringSize(row.Name,fontSize:size).X>151) size--;
			_names[i].AddThemeFontSizeOverride("font_size",size);
			_pictures[i].Texture=_art.Tool(_brush(row.Piece));
			card.TooltipText=row.Page+"   ·   "+row.Name+"\nDoppelklick zum Wählen";
		}
		SelectSlot(_cursor%PageSize);
	}

	private void MovePage(int delta)
	{
		int next=Page+delta;
		if (next<0 || next*PageSize>=_results.Count) return;
		_cursor=next*PageSize;
		PageCards();
	}

	private void Highlight(int index)
	{
		if (_hot==index) return;
		if (_hot>=0)
		{
			Style(_tiles[_hot],20);
			_names[_hot].AddThemeColorOverride("font_color",Paper);
		}
		_hot=index;
		if (_hot<0) return;
		Style(_tiles[index],20,true);
		_names[index].AddThemeColorOverride("font_color",Ink);
	}

	private void PickCard(int slot)
	{
		// A second click confirms the current paint and rotation.
		if (slot!=_hot) SelectSlot(slot);
	}

	private void SelectSlot(int slot)
	{
		_pinTip.AddThemeColorOverride("font_color",Fog);
		_pinTip.Text="Strg+1 bis 9 merkt die Auswahl. Rechtsklick leert den Platz.";
		bool empty=_results.Count==0;
		_choose.Disabled=empty;
		_exhibit.Visible=!empty;
		_windowBox=false;
		_box.Hide();
		_turn.Visible=!empty;
		if (_hot>=0 && _hot!=slot && _tiles[_hot].Visible)
			_pictures[_hot].Texture=_art.Tool(_brush(_results[Page*PageSize+_hot].Piece));
		Highlight(empty?-1:slot);
		if (empty)
		{
			_choose.Position=new(20,546);
			_choose.Size=new(431,59);
			_picked=default;
			_name.Text="Kein Treffer";
			_category.Text=_swatch.Text="";
			_hint.Text="Versuche „Blumen“, „Dach“ oder „Holz“.";
			foreach (var button in _dyes) button.Hide();
			_exhibit.Clear();
			return;
		}
		_cursor=Page*PageSize+slot;
		var row=_results[_cursor];
		_picked=_brush(row.Piece);
		_name.Text=row.Name;
		_category.Text=$"{row.Page}    ·    {row.Used} im Garten";
		for (int i=0;i<_dyes.Length;i++)
		{
			_dyes[i].Visible=row.Piece.Paintable;
			if (row.Piece.Paintable) _inks[i].Texture=_art.Tool(row.Piece with { Tint=i });
		}
		ShowPiece();
	}

	private void Turn()
	{
		if (!_picked.Rotates) return;
		_picked=_picked with { Turn=(_picked.Turn+1)%6 };
		ShowPiece();
	}

	private void ChangeDye(int colour)
	{
		_picked=_picked with { Tint=colour };
		ShowPiece();
	}

	private void ShowBox()
	{
		_windowBox=!_windowBox;
		ShowPiece();
	}

	private void ShowPiece()
	{
		_turn.Visible=_picked.Rotates;
		_turn.Text="Drehen  "+(_picked.Turn*60)+"°";
		_choose.Position=new(_picked.Rotates?175:20,546);
		_choose.Size=new(_picked.Rotates?276:431,59);
		_pictures[_cursor%PageSize].Texture=_art.Tool(_picked);
		bool colour=_picked.Paintable;
		_swatch.Text=colour ? "Farbe   ·   "+GardenPaint.Names[_picked.Tint] : "Ziehen zum Drehen   ·   Mausrad zoomt";
		_swatch.Position=new(16,colour?414:370);
		_hint.Position=new(25,colour?451:415);
		if (colour)
			for (int i=0;i<_dyes.Length;i++) Style(_dyes[i],19,_picked.Tint==i);
		bool flowers=GardenBoxes.Bloom(_picked.Rim);
		_swatch.Visible=!flowers;
		_box.Visible=flowers;
		if (flowers) _box.Text=_windowBox ? "Zurück zum Rand   ·   "+GardenEdging.Name(_picked.Rim) :
			"Kasten ansehen   ·   "+GardenBoxes.Name(_picked.Rim);
		_hint.Text=_windowBox ?
			"Setze den Rand an Gartenhaus, Glashaus, Marktstand, Windmühle, Bootshaus oder Leuchtturm." : _help(_picked);
		_exhibit.Present(_picked,_windowBox);
	}

	private void Pins()
	{
		for (int i=0;i<_pins.Length;i++)
		{
			var pin=_pins[i];
			var item=_slots[i];
			pin.Text=item.Empty?"+":"";
			_quick[i].Texture=item.Empty?null:_art.Tool(item);
			pin.TooltipText=item.Empty?$"Hier merken   ·   Strg+{i+1}" :
				GardenIndex.Name(item)+(item.Paintable?"   ·   "+GardenPaint.Names[item.Tint]:"")+
				(item.Rotates?$"   ·   {item.Turn*60}°":"")+$"\nWählen mit Strg+{i+1} im Garten. Rechtsklick zum Entfernen.";
		}
	}

	private void PinClick(int place)
	{
		if (!_slots[place].Empty) Finish(_slots[place]);
		else if (!_picked.Empty) Pin(place,_picked);
	}

	private void Pin(int place,GardenPiece piece)
	{
		bool saved=_slots.Assign(place,piece);
		_pinTip.Text=!saved ? "Speichern fehlgeschlagen." : piece.Empty ? $"Platz {place+1} ist wieder frei." :
			$"{GardenIndex.Name(piece)} im Garten mit Strg+{place+1} wählen.";
		_pinTip.AddThemeColorOverride("font_color",saved?Mint:Danger);
		Pins();
	}

	private void Accept()
	{
		if (!_picked.Empty) Finish(_picked);
	}

	private void Finish(GardenPiece? piece)
	{
		_search.ReleaseFocus();
		_exhibit.Clear();
		Hide();
		_finish(piece);
	}

	internal bool Handle(InputEvent input)
	{
		if (input is InputEventMouseButton { Pressed:true, ButtonIndex:MouseButton.WheelDown or MouseButton.WheelUp } wheel)
		{
			var pages=_tiles[0].GetGlobalRect().Merge(_next.GetGlobalRect());
			if (!pages.HasPoint(wheel.Position)) return false;
			MovePage(wheel.ButtonIndex==MouseButton.WheelDown?1:-1);
			return true;
		}
		if (input is not InputEventKey { Pressed:true } key) return false;
		if (key.CtrlPressed || key.MetaPressed)
		{
			if (key.Keycode==Key.F)
			{
				_search.GrabFocus();
				_search.SelectAll();
				return true;
			}
			if (key.Keycode is <Key.Key1 or >Key.Key9 || key.Echo) return false;
			if (!_picked.Empty) Pin((int)key.Keycode-(int)Key.Key1,_picked);
			return true;
		}
		switch (key.Keycode)
		{
			case Key.Escape: Finish(null); return true;
			case Key.Enter or Key.KpEnter: Accept(); return true;
			case Key.Pageup: MovePage(-1); return true;
			case Key.Pagedown: MovePage(1); return true;
			case Key.Left or Key.Right when _search.HasFocus() && _search.Text.Length>0: return false;
			case Key.Left or Key.Right or Key.Up or Key.Down:
				if (_results.Count==0) return true;
				int shift=key.Keycode switch { Key.Left=>-1,Key.Right=>1,Key.Up=>-Columns,_=>Columns };
				int page=Page;
				_cursor=Mathf.Clamp(_cursor+shift,0,_results.Count-1);
				if (Page==page) PickCard(_cursor%PageSize);
				else PageCards();
				return true;
			default: return false;
		}
	}
}
