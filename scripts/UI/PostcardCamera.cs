using Godot;
using System;
using static ForestUI;

// Compose a picture in the live viewport. Only the optional border and the
// title are part of the picture. The game never stores photos automatically.
public partial class PostcardCamera : CanvasLayer
{
	private static string Folder => ForestAlbum.Folder;
	private ForestVisitor _visitor;
	private MillView _mill;
	private GardenStudio _garden;
	private ForestPhoto _subject;
	private Control _picture;
	private Control _toolbar;
	private Panel _stamp;
	private Panel _status;
	private Label _message;
	private Button _border;
	private Button _include;
	private GardenPlan _layout;
	private bool _embed;
	private CameraRigController _rig;
	private ProcessModeEnum _previousMode;
	private bool _wasPaused, _panelWasVisible;
	private bool _taking;
	private bool _portrait;
	private Control _hiddenPanel;
	private CanvasLayer _hud;

	public static void Open(Node source, Control panel = null, bool portrait = false)
	{
		var scene = source.GetTree().CurrentScene;
		if (scene == null || scene.HasNode("PostcardCamera"))
			return;
		var camera = new PostcardCamera
		{
			Name = "PostcardCamera", Layer = 120, ProcessMode = ProcessModeEnum.Always,
			_hiddenPanel = panel, _panelWasVisible = panel?.Visible == true, _portrait = portrait, _visitor = source as ForestVisitor, _mill = source as MillView,
			_garden = source as GardenStudio
		};
		scene.AddChild(camera);
	}

	public override void _Ready()
	{
		var scene = GetParent();
		var turn = scene.GetNode<TurnManager>("TurnManager");
		_wasPaused = GetTree().Paused;
		if (_hiddenPanel != null)
			_hiddenPanel.Hide();
		else
		{
			_hud = scene.GetNode<CanvasLayer>("UI/CanvasLayer");
			_hud.Visible = false;
		}
		if (!_portrait)
		{
			_rig = scene.GetNode<CameraRigController>("CameraRig");
			_previousMode = _rig.ProcessMode;
			_rig.ProcessMode = ProcessModeEnum.Always;
		}
		GetTree().Paused = true;

		_picture = new Control { Name = "Frame", MouseFilter = Control.MouseFilterEnum.Ignore };
		_toolbar = new Control { Name = "CameraButtons", MouseFilter = Control.MouseFilterEnum.Ignore };
		AddChild(_picture);
		AddChild(_toolbar);
		var edge = new Panel { MouseFilter = Control.MouseFilterEnum.Ignore };
		_picture.AddChild(edge);
		edge.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		edge.AddThemeStyleboxOverride("panel", Box(Colors.Transparent, Paper, 0, 15));
		var line = new Panel { MouseFilter = Control.MouseFilterEnum.Ignore };
		_picture.AddChild(line);
		line.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect, Control.LayoutPresetMode.Minsize, 14);
		line.AddThemeStyleboxOverride("panel", Box(Colors.Transparent, Edge, 0, 3));
		_stamp = Panel(_picture, 46, 0, 393, 108, new Color("102d2bf6"), 15, 2);
		Add(_stamp, new TextureRect
		{
			Texture = Icon(PlantType.None), TextureFilter = Control.TextureFilterEnum.LinearWithMipmaps,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = Control.MouseFilterEnum.Ignore
		}, 12, 12, 84, 84);
		string title = _garden != null ? "Inselgarten" : turn.State.Mill is { } year ? MillYear.Stream(year.IsRapids) : _portrait ? turn.Plan.Habitat.Animal : turn.Plan.Habitat?.Title ?? "Die alte Eiche";
		Text(_stamp, title, 110, 9, 267, 48, 32, Gold, true);
		int day = _garden != null ? 0 : scene.GetNode<GameManager>("GameManager").DisplayDay;
		string caption = _garden != null ? MillYear.Name(_garden.Plan.Season) : turn.State.Mill is { } mill ? MillYear.Name(_mill?.Shown ?? mill.Current) : "Eco Cards";
		string when = _garden != null ? (_garden.Plan.Evening ? "Abend" : "Tag") :
			_mill != null && _mill.Shown != turn.State.Mill.Current ? "Kalender" : $"Tag {day}";
		Text(_stamp, $"{caption}   ·   {when}", 111, 58, 268, 38, 22, Paper);
		if (_visitor == null)
		{
			var yearView = turn.State?.Mill;
			_layout = _garden?.Plan ?? GardenPostcard.FromBoard(scene.GetNode<BoardManager>("BoardManager").BoardData,
				_mill?.Shown ?? yearView?.Current ?? Season.Summer, _mill?.IsEvening == true, yearView?.Gate != Sluice.Store);
			_embed = _garden != null;
		}
		var strip = Add(_toolbar, new Control { MouseFilter = Control.MouseFilterEnum.Ignore },
			0, 39, _layout == null ? 1070 : 1355, 64);
		Action(strip, "Take", "Aufnehmen   ·   Enter", 0, 0, 304, 64, 23, Capture, true);
		_border = Action(strip, "ToggleFrame", "Rahmen aus   ·   Tab", 320, 0, 275, 64, 22, ToggleFrame);
		float offset = _layout == null ? 0 : 285;
		if (_layout != null)
		{
			_include = Action(strip,"Embed","",611,0,269,64,22,ToggleLayout);
			_include.TooltipText = "Der Bauplan lässt sich im Inselgarten besichtigen. Beim Spaziergang enthält er auch deinen Aufnahmeort.";
			UpdateLayoutButton();
		}
		Action(strip, "OpenFolder", "Ordner öffnen", 611+offset, 0, 222, 64, 22, ShowFolder);
		Action(strip, "ClosePhoto", "Zurück   ·   Esc", 849+offset, 0, 221, 64, 22, Leave);
		_status = Panel(_toolbar, 0, 0, 618, 62, new Color("102d2bf1"), 16);
		_message = Text(_status, _portrait ? "Ziehen zum Drehen   ·   Mausrad zum Zoomen" :
			"Ziehen zum Verschieben   ·   Rechts ziehen zum Drehen", 11, 1, 596, 60, 20, Paper, center: true);
		_subject = _visitor?.Subject;
		if (_subject != null)
			_message.Text = $"Album   ·   {_subject.Title}   ·   Enter zum Aufnehmen";
		else if (_visitor != null)
			_message.Text = "Freies Foto   ·   Motive findest du mit B in der Tieransicht.";
		GetViewport().SizeChanged += Arrange;
		Arrange();
	}

	private void Arrange()
	{
		var bounds = GetViewport().GetVisibleRect().Size;
		float scale = GameScale(bounds);
		_picture.Scale = _toolbar.Scale = Vector2.One * scale;
		_picture.Size = _toolbar.Size = bounds / scale;
		_stamp.Position = new(46, _picture.Size.Y - 154);
		var strip = _toolbar.GetChild<Control>(0);
		strip.Position = new((_toolbar.Size.X - strip.Size.X) / 2, 39);
		_status.Position = _toolbar.Size - new Vector2(664, 108);
	}

	private void ToggleFrame()
	{
		_picture.Visible = !_picture.Visible;
		_border.Text = _picture.Visible ? "Rahmen aus   ·   Tab" : "Rahmen an   ·   Tab";
	}

	private void UpdateLayoutButton()
	{
		_include.Text = _embed ? "Mit Bauplan   ·   G" : "Ohne Bauplan   ·   G";
		Style(_include,22,_embed);
	}

	private void ToggleLayout()
	{
		if (_include == null) return;
		_embed = !_embed;
		UpdateLayoutButton();
		_message.Text = _embed ? "PNG mit Bauplan für den Inselgarten" : "Nur das Foto wird gespeichert.";
		_message.AddThemeColorOverride("font_color",Paper);
	}

	private string FileName(DateTime time)
	{
		string name = ForestAlbum.FileName(time,_subject);
		return _embed ? name[..^4]+GardenPostcard.Suffix : name;
	}

	private void ShowFolder()
	{
		if (DirAccess.MakeDirRecursiveAbsolute(Folder) != Error.Ok || OS.ShellOpen(Folder) != Error.Ok)
			_message.Text = "Der Postkartenordner konnte nicht geöffnet werden.";
	}

	private async void Capture()
	{
		if (_taking || DisplayServer.GetName() == "headless")
			return;
		_taking = true;
		_toolbar.Hide();
		await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
		if (!IsInsideTree())
			return;
		var now = DateTime.Now;
		string file = FileName(now);
		// Even two shots with the same clock reading keep both originals.
		while (FileAccess.FileExists(Folder.PathJoin(file)))
			file = FileName(now = now.AddMilliseconds(1));
		bool success = false;
		if (DirAccess.MakeDirRecursiveAbsolute(Folder) == Error.Ok)
		{
			using var image = GetViewport().GetTexture().GetImage();
			string path = Folder.PathJoin(file);
			success = _embed ? GardenPostcard.Save(image,path,_layout,_garden?.Walker?.View,_garden?.FlightPhoto) :
				image != null && !image.IsEmpty() && image.SavePng(path) == Error.Ok;
			if (success) ForestAlbum.Remember(_subject,path,image);
		}
		_message.Text = !success ? "Das Bild konnte nicht gespeichert werden." :
			_embed ? "Postkarte mit Bauplan gespeichert   ·   Inselgarten → Postkarten" :
			_subject == null ? $"Gespeichert   ·   {file}" : _visitor.PhotoSaved(_subject);
		_message.AddThemeColorOverride("font_color", success ? Mint : Danger);
		_toolbar.Show();
		_taking = false;
	}

	private void Leave()
	{
		if (_taking)
			return;
		if (_hiddenPanel != null)
			_hiddenPanel.Visible = _panelWasVisible;
		else
			_hud.Visible = true;
		if (_rig != null)
			_rig.ProcessMode = _previousMode;
		_mill?.Aim();
		GetTree().Paused = _wasPaused;
		QueueFree();
	}

	public override void _Input(InputEvent e)
	{
		if (!_taking && e is InputEventMouse) _garden?.Walker?.Mouse(e);
		if (e is not InputEventKey { Pressed: true } key)
			return;
		// In particular, keep Esc from reaching the pause menu or the portrait.
		GetViewport().SetInputAsHandled();
		if (_taking || _garden?.Walker?.Photograph(key.Keycode) == true || _visitor?.FrameKey(key.Keycode) == true ||
			_mill?.FrameKey(key.Keycode) == true || key.Echo)
			return;
		switch (key.Keycode)
		{
			case Key.P or Key.Escape: Leave(); break;
			case Key.Enter or Key.KpEnter: Capture(); break;
			case Key.Tab: ToggleFrame(); break;
			case Key.G: ToggleLayout(); break;
			case Key.Home: _rig?.ShowBoardOverview(); break;
		}
	}

	public override void _ExitTree()
	{
		GetViewport().SizeChanged -= Arrange;
	}
}
