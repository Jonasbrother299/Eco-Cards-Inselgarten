using Godot;
using System;
using static ForestUI;

// Read the garden slots and workshop progress only when this shelf is visited.
internal partial class GardenBook : Control
{
	private Button _first, _cancel;
	private Panel _shelf, _recovery;
	private GardenSlot _broken;
	private Label _message;
	internal event Action Closed;
	internal event Action<GardenSlot,GardenGift?> Selected;

	public override void _Ready()
	{
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		MouseFilter = MouseFilterEnum.Stop;
		Hide();
	}

	internal void Open()
	{
		Show();
		if (_first == null) Build();
		DisplayShelf(false);
		_first.GrabFocus();
	}

	private void Build()
	{
		var frame = Sheet(this,new(1440,870));
		var book = _shelf = Panel(frame,40,36,1360,798,Ink,24,2);
		_cover = Add(book,new Control { MouseFilter = MouseFilterEnum.Ignore },0,0,682,671);
		Add(_cover,new TextureRect
		{
			Texture = GD.Load<Texture2D>("res://assets/garden/Inselgarten.png"),
			TextureFilter = TextureFilterEnum.LinearWithMipmaps,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
			MouseFilter = MouseFilterEnum.Ignore
		},16,16,648,497);
		var banner = Panel(_cover,40,393,600,94,new("0b2b2af4"),18,2);
		MillSymbol.Put(banner,MillSymbol.Mark.Sprout,Mint,19,15,62);
		Text(banner,"Inselgarten",102,2,468,84,55,Paper).AddThemeFontOverride("font",Display);
		Text(_cover,"Freies Gestalten",45,521,579,51,32,Gold,true);
		Text(_cover,$"Ziehe Beete, baue Brücken und lass Wasser fließen. Mit N sammelst du {GardenProjects.Count} eigene Entwürfe im Gartenalbum.",
			45,571,598,99,23,Paper,wrap:true);
		_heading = Text(book,"",706,24,604,71,44,Paper,true);
		_details = Text(book,"",706,102,590,83,22,Fog,wrap:true);

		for (int i=1;i<=GardenSlot.Count;i++)
		{
			var slot = new GardenSlot(i);
			var plan = slot.Plan;
			var button = Action(book,"Garden"+i,"",705,205+(i-1)*154,606,138,26,() =>
			{
				if (slot.Damaged) Confirm(slot);
				else Enter(slot);
			});
			if (!slot.Damaged) _first ??= button;
			Text(button,$"Garten {i}",24,13,276,53,30,Gold,true);
			string title = slot.Damaged ? "Beschädigt" : slot.Recovered ? "Sicherung laden" :
				plan == null ? "Anlegen" : "Öffnen";
			Text(button,title,223,15,178,53,23,slot.Damaged?Danger:Mint,true).HorizontalAlignment =
				HorizontalAlignment.Right;
			string details = plan == null ? (slot.Damaged ? "Originale sichern und neu beginnen" :
				"Eine Lichtung mit der alten Eiche") : $"{MillYear.Name(plan.Season)}   ·   " +
				(plan.Evening ? "Abend" : "Tag")+$"   ·   {plan.Count}/60";
			Text(button,details,24,65,400,58,21,Paper,wrap:true);
			if (plan == null)
				MillSymbol.Put(button,MillSymbol.Mark.Sprout,new("7bb697"),468,28,82);
			else Add(button,new GardenChart { Plan = plan },436,5,148,128);
		}
		var back = Action(book,"Back","Zurück",705,691,172,66,23,Close);
		_first ??= back;
		BuildGifts(book);

		_recovery = Panel(frame,298,213,844,437,Ink,24,2);
		_recovery.Hide();
		_message = Text(_recovery,"",54,44,728,232,28,Paper,true,wrap:true,center:true);
		_cancel = Action(_recovery,"CancelRepair","Zurück",53,308,216,76,25,Close);
		Action(_recovery,"Preserve","Sichern und neu beginnen",292,308,500,76,25,() =>
		{
			if (_broken.PreserveDamaged()) Enter(_broken);
			else _message.Text = "Die Dateien konnten nicht gesichert werden. Der Platz bleibt unverändert.";
		},true);
	}

	private void Confirm(GardenSlot slot)
	{
		_broken = slot;
		_message.Text = $"Garten {slot.Number} und seine Sicherung sind nicht lesbar. Die alten Dateien " +
			"werden separat aufbewahrt. Auf diesem Platz neu beginnen?";
		_shelf.Hide();
		_recovery.Show();
		_cancel.GrabFocus();
	}

	private void Enter(GardenSlot slot)
	{
		Hide();
		Selected?.Invoke(slot,_chosen);
	}

	private void Close()
	{
		if (_recovery.Visible)
		{
			_recovery.Hide();
			_shelf.Show();
			_first.GrabFocus();
			return;
		}
		if (_plans.Visible)
		{
			DisplayShelf(false);
			_library.GrabFocus();
			return;
		}
		Hide();
		Closed?.Invoke();
	}

	public override void _Input(InputEvent input)
	{
		if (!Visible || (!_shelf.Visible && !_recovery.Visible)) return;
		if (input.IsActionPressed("ui_cancel")) Close();
		else if (_shelf.Visible && input is InputEventKey { Pressed:true, Echo:false } key)
		{
			if (key.Keycode==Key.W) Workshop();
			else if (key.Keycode==Key.V) ToggleLibrary();
			else if (_plans.Visible && key.Keycode is Key.Pageup or Key.Pagedown)
				GiftPage(key.Keycode==Key.Pageup ? 0 : 1);
			else return;
		}
		else return;
		GetViewport().SetInputAsHandled();
	}
}
