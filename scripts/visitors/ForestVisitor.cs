using Godot;
using static Godot.Mathf;

// Presentation only. The visitor never acquires a tile, collider, card or
// turn. The board may pause while the animal and the observation camera run.
public partial class ForestVisitor : Node3D
{
	private Habitat _habitat;
	private WildlifeTrail _trail;
	private Button _duskButton;
	private DroughtWorldEffect.TwilightView _evening;
	private float _dusk;
	private bool _lanterns;
	private VisitorJourney _journey;
	private WildlifeView _view;
	private Camera3D _portrait;
	private PortraitPixels _pixels;
	private PortraitSightlines _sightlines;
	private CameraAttributesPractical _lens;
	private Camera3D _boardCamera;
	private DirectionalLight3D _sun;
	private float _boardBlur;
	private CanvasLayer _hud;
	private CanvasLayer _caption;
	private Control _bar;
	private Button _action;
	private Button _pause;
	private ArrivalTimeline _timeline;
	private const float ReactionLength = 3.21f;
	private bool InReaction => _arrived && _lookTime <= ReactionLength;
	private Label _location;
	private Button _collection;
	private Button _back;
	private System.Action _returnToPage;
	private AlbumBook _book;
	private readonly ForestAlbum _album = new();
	internal ForestPhoto Subject => ForestAlbum.Find(_habitat.Id,_view.Moment);
	public string CurrentPhoto => Subject?.Code ?? "";
	private float _clock;
	private float _route;
	private float _lookTime = 8;
	private float _lastPose;
	private float _angle;
	private float _pitch;
	private float _zoom;
	private bool _drag;
	private bool _held;
	private bool _arrived;

	public bool Visiting => _caption?.Visible == true;

	internal void Populate(Habitat habitat, WildlifeTrail trail, CanvasLayer hud, bool resumed)
	{
		_habitat = habitat;
		_trail = trail;
		_hud = hud;
		GlobalTransform = trail.Frame.GlobalTransform;
		_journey = habitat.Id switch
		{
			Chapter.Fox => new FoxJourney(this,trail),
			Chapter.Owl => new OwlJourney(this,trail),
			Chapter.Duck => new DuckJourney(this,trail),
			_ => new ButterflyJourney(this,trail)
		};
		_clock = _route = resumed || trail.Span <= 0 ? _journey.Duration : 0;
		Sample();
		SetProcessInput(false);
	}

	public override void _Process(double delta)
	{
		if (Visiting && !_bar.Visible) return;
		if (_evening != null && _dusk != (_lanterns ? 1f : 0f))
		{
			_dusk = MoveToward(_dusk,_lanterns ? 1f : 0f,(float)delta*1.35f);
			ApplyDusk(SmoothStep(0,1,_dusk));
		}
		if (_held) return;
		_clock += (float)delta;
		_route = Min(_route+(float)delta,_journey.Duration);
		_lookTime += (float)delta;
		// In the overview the animal only spans a few dozen pixels.
		if (!Visiting && _clock-_lastPose < (_arrived ? .056f : .03f))
			return;
		Sample();
	}

	private void Sample()
	{
		_lastPose = _clock;
		float reaction = SmoothStep(0,.39f,_lookTime)*(1-SmoothStep(2.2f,ReactionLength,_lookTime));
		var previousMoment = _view.Moment;
		_view = _journey.Sample(_clock,_route,reaction,_angle);
		bool previous = _arrived;
		_arrived = _route >= _journey.Duration;
		if (Visiting)
		{
			if (previous != _arrived || previousMoment != _view.Moment)
				UpdateButtons();
			UpdateCamera();
		}
	}

	internal void WaitForReveal(bool loading)
	{
		SetProcess(!loading);
		SetProcessInput(!loading);
	}

	internal bool Visit(System.Action returnToPage = null, string pageName = "Auswertung")
	{
		if (Visiting || (GetTree().Paused && returnToPage == null))
			return false;
		_returnToPage = returnToPage;
		_boardCamera = GetViewport().GetCamera3D();
		if (_portrait == null)
			SetupPortrait();
		_sun = GetNodeOrNull<DirectionalLight3D>("../../DirectionalLight3D");
		if (_sun != null)
		{
			_boardBlur = _sun.ShadowBlur;
			_sun.ShadowBlur = 0;
		}
		_hud.Visible = false;
		_caption.Show();
		_evening = _trail.Lit ? GetNodeOrNull<DroughtWorldEffect>("../../WorldEnvironment")?.PreviewTwilight() : null;
		_duskButton.Visible = _evening != null;
		_duskButton.Text = "Abendlicht   ·   F";
		_album.Read();
		_sightlines = new PortraitSightlines(_trail, _portrait);
		_journey.Detail(true);
		_back.Text = returnToPage == null ? "Zur Insel   ·   V" : $"{pageName}   ·   V";
		if (returnToPage != null) Replay();
		else ResetView();
		UpdateButtons();
		_portrait.MakeCurrent();
		ProcessMode = ProcessModeEnum.Always;
		SetProcessInput(true);
		GetTree().Paused = true;
		return true;
	}

	// The global pause menu receives Escape before the game subtree.
	// Keep its back action on the innermost open page.
	public void Back()
	{
		if (_book != null) _book.Back();
		else ReturnToBoard();
	}

	private void ReturnToBoard()
	{
		if (!Visiting)
			return;
		_drag = false;
		_held = false;
		SetProcessInput(false);
		_caption.Hide();
		if (_dusk > 0) ApplyDusk(0);
		_evening = null;
		_lanterns = false;
		_dusk = 0;
		if (_sun != null) _sun.ShadowBlur = _boardBlur;
		var result = _returnToPage;
		_returnToPage = null;
		_hud.Visible = result == null;
		_sightlines?.Restore();
		_sightlines = null;
		_boardCamera.MakeCurrent();
		_journey.Detail(false);
		ProcessMode = ProcessModeEnum.Inherit;
		GetTree().Paused = result != null;
		result?.Invoke();
	}

	private void SetupPortrait()
	{
		var detail = SettingsMenu.LoadGraphicsDetail();
		RenderingServer.CameraAttributesSetDofBlurQuality(
			detail == GraphicsDetail.Full ? RenderingServer.DofBlurQuality.Medium : RenderingServer.DofBlurQuality.VeryLow,
			false);
		_lens = new CameraAttributesPractical
		{
			DofBlurFarEnabled = detail != GraphicsDetail.Economy, DofBlurFarTransition = 7.7f,
			DofBlurAmount = detail == GraphicsDetail.Full ? .067f : .053f
		};
		_portrait = new Camera3D { Name = "Nahansicht", Fov = 32, Near = .06f, Far = 68, Attributes = _lens };
		_pixels = PortraitPixels.Attach(_portrait);
		AddChild(_portrait);
		_caption = new CanvasLayer { Layer = 68, Name = "Beobachtung", Visible = false };
		AddChild(_caption);
		_bar = new Control { Name = "Leiste", MouseFilter = Control.MouseFilterEnum.Ignore };
		_caption.AddChild(_bar);
		GetViewport().SizeChanged += Arrange;
		Arrange();
		var ribbon = ForestUI.Panel(_bar, 31, 26, 355, 102, new Color("102d2bf4"), 16, 2);
		ForestUI.Text(ribbon, _habitat.Animal, 21, 4, 313, 52, 34, ForestUI.Gold, true);
		_location = ForestUI.Text(ribbon, _habitat.Title, 21, 53, 321, 39, 20, ForestUI.Mint);
		_back = ForestUI.Action(_bar,"BackToIsland","",0,0,227,66,23,ReturnToBoard,true);
		_back.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight, Control.LayoutPresetMode.KeepSize);
		_back.Position = new(_bar.Size.X - 258,26);
		var photo = ForestUI.Action(_bar,"Photo","Foto   ·   P",0,0,161,66,23,OpenPostcard);
		photo.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight, Control.LayoutPresetMode.KeepSize);
		photo.Position = new(_bar.Size.X - 438,26);
		_duskButton = ForestUI.Action(_bar,"Dusk","",0,0,269,66,23,ToggleDusk);
		_duskButton.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop,Control.LayoutPresetMode.KeepSize);
		_duskButton.Position = new(_bar.Size.X*.5f-134.5f,26);
		var strip = ForestUI.Add(_bar, new Control { MouseFilter = Control.MouseFilterEnum.Ignore },0,0,877,62);
		strip.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom,Control.LayoutPresetMode.KeepSize);
		strip.Position = new(_bar.Size.X*.5f-438.5f,_bar.Size.Y-89);
		var play = ForestUI.Action(strip,"Replay","Ankunft   ·   A",0,0,259,62,21,Replay);
		play.TooltipText = "Den Weg vom Wald zur Insel noch einmal ansehen.";
		_pause = ForestUI.Action(strip,"Still","",274,0,300,62,21,Hold);
		_pause.TooltipText = "Halte die Bewegung an, um eine Pose mit dem Zeitregler auszuwählen.";
		_timeline = new ArrivalTimeline(_bar, Seek, Step);
		_action = ForestUI.Action(strip,"Call","",589,0,288,62,21,Interact);
		var reset = ForestUI.Action(_bar,"ResetView","Kamera   ·   Pos1",0,0,240,62,20,ResetView);
		reset.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomLeft,Control.LayoutPresetMode.KeepSize);
		reset.Position = new(31,_bar.Size.Y-89);
		_collection = ForestUI.Action(_bar,"Album","",0,0,240,62,20,OpenAlbum);
		_collection.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomRight,Control.LayoutPresetMode.KeepSize);
		_collection.Position = new(_bar.Size.X-271,_bar.Size.Y-89);
		_collection.TooltipText = "Sammle drei Fotomotive pro Tier. Hier findest du die Hinweise und deine Aufnahmen.";
		reset.TooltipText = "Ziehen zum Drehen, Mausrad zum Zoomen. Pos1 setzt die Kamera zurück.";
	}

	private void ApplyDusk(float amount)
	{
		_evening?.Apply(amount);
		_evening?.Frame(amount > 0 ? _view.Distance * _zoom : 0);
		_trail.Twilight(amount);
	}

	private void ToggleDusk()
	{
		if (_evening == null) return;
		_lanterns = !_lanterns;
		_duskButton.Text = _lanterns ? "Tageslicht   ·   F" : "Abendlicht   ·   F";
	}

	private void UpdateButtons()
	{
		_timeline.Update(_held, InReaction, InReaction ? _lookTime : _route,
			InReaction ? ReactionLength : _journey.Duration);
		_pause.Text = _held ? "Weiter   ·   Leertaste" : "Halt   ·   Leertaste";
		_action.Text = !_arrived ? "Zum Ufer   ·   E" : _habitat.Id switch
		{
			Chapter.Butterfly => "Flügel öffnen   ·   E",
			Chapter.Duck => "Sammeln   ·   E",
			_ => "Anlocken   ·   E"
		};
		var subject = Subject;
		_collection.Text = $"Album  {_album.CountFor(_habitat.Id)}/3   ·   B";
		_location.Text = subject == null ? _habitat.Title + (_arrived ? "   ·   Am Ufer" : "   ·   Unterwegs")
			: subject.Title + (_album.Has(subject) ? "   ·   Im Album" : "   ·   Foto mit P");
		_location.AddThemeColorOverride("font_color",subject == null || _album.Has(subject) ? ForestUI.Mint : ForestUI.Paper);
	}

	internal string PhotoSaved(ForestPhoto shot)
	{
		bool known = _album.Has(shot);
		_album.Read();
		UpdateButtons();
		if (!_album.Has(shot)) return "Gespeichert   ·   Vorschau im Ordner";
		if (_album.Count == ForestAlbum.Subjects.Length)
		{
			try
			{
				if (new GlobalStatisticsManager().RecordFullAlbum())
					return "Waldalbum komplett   ·   Mit offenen Augen   +500 EP";
			}
			catch (System.Exception error)
			{
				GD.PushWarning($"Abzeichen konnte nicht gespeichert werden. {error.Message}");
				return "Waldalbum komplett   ·   Abzeichen nicht gespeichert";
			}
		}
		return $"{(known ? "Aktualisiert" : "Neu im Album")}   ·   {shot.Title}   ·   {_album.Count}/{ForestAlbum.Subjects.Length}";
	}

	private void OpenAlbum()
	{
		_drag = false;
		_bar.Hide();
		_book = AlbumBook.Open(_caption,_habitat.Id,() =>
		{
			_book = null;
			_album.Read();
			UpdateButtons();
			_bar.Show();
			_collection.GrabFocus();
		});
	}

	private void Replay()
	{
		_held = false;
		_clock = _route = 0;
		_lookTime = 8;
		ResetView();
		UpdateButtons();
	}

	private void Hold()
	{
		_held = !_held;
		UpdateButtons();
	}

	private void Step(int direction)
	{
		Seek((InReaction ? _lookTime : _route) + direction / 30f);
	}

	private void Seek(float position)
	{
		_held = true;
		if (InReaction)
		{
			float time = Clamp(position, 0, ReactionLength);
			_clock += time - _lookTime;
			_lookTime = time;
		}
		else
		{
			_clock = _route = Clamp(position, 0, _journey.Duration);
			_lookTime = 8;
		}
		Sample();
		UpdateButtons();
	}

	private void Interact()
	{
		_held = false;
		if (!_arrived)
		{
			_clock = _route = _journey.Duration;
			ResetView();
		}
		else
			_lookTime = 0;
		UpdateButtons();
	}

	public override void _ExitTree()
	{
		_sightlines?.Restore();
		_pixels?.Detach(_portrait);
		if (_portrait != null)
			GetViewport().SizeChanged -= Arrange;
	}

	private void Arrange()
	{
		Vector2 size = GetViewport().GetVisibleRect().Size;
		float scale = ForestUI.GameScale(size);
		_bar.Scale = Vector2.One * scale;
		_bar.Size = size / scale;
	}

	private void ResetView()
	{
		_angle = _pitch = 0;
		_zoom = 1;
		Sample();
	}

	private void UpdateCamera()
	{
		float range = Lerp(.89f,Pi,_view.Openness);
		_angle = range >= Pi ? Wrap(_angle,-Pi,Pi) : Clamp(_angle,-range-_view.Yaw,range-_view.Yaw);
		float azimuth = _view.Yaw+_angle;
		float elevation = Clamp(_view.Pitch+_pitch,.093f,1.43f);
		float radius = _view.Distance*_zoom;
		Vector3 target = _view.Target.Lerp(_view.Face,1-SmoothStep(.53f,.968f,_zoom));
		var offset = new Vector3(Sin(azimuth)*Cos(elevation),Sin(elevation),Cos(azimuth)*Cos(elevation));
		_portrait.Position = target+offset*radius;
		_portrait.LookAt(ToGlobal(target));
		_sightlines?.Frame(_portrait.Position, target);
		if (_dusk > 0) _evening?.Frame(radius);
		_lens.DofBlurFarDistance = radius + (_habitat.Id == Chapter.Butterfly ? .44f : 1.12f);
	}

	private void OpenPostcard()
	{
		_drag = false;
		PostcardCamera.Open(this,_bar,portrait:true);
	}

	internal bool FrameKey(Key key)
	{
		switch (key)
		{
			case Key.Home: ResetView(); break;
			case Key.Left or Key.Right:
				_angle += key == Key.Left ? -.087f : .087f;
				UpdateCamera();
				break;
			case Key.W or Key.S:
				_pitch = Clamp(_pitch + (key == Key.W ? .073f : -.073f), -.89f, 1.16f);
				UpdateCamera();
				break;
			case Key.Up or Key.Down:
				Zoom(key == Key.Up ? -.085f : .085f);
				break;
			default: return false;
		}
		return true;
	}

	public override void _Input(InputEvent e)
	{
		if (!Visiting || _book != null)
			return;
		switch (e)
		{
			case InputEventKey { Pressed: true } key when _bar.Visible:
				if (FrameKey(key.Keycode)) break;
				if (key.Echo && key.Keycode is not (Key.Comma or Key.Period))
					return;
				switch (key.Keycode)
				{
					case Key.P: OpenPostcard(); break;
					case Key.B: OpenAlbum(); break;
					case Key.F: ToggleDusk(); break;
					case Key.V or Key.Escape: ReturnToBoard(); break;
					case Key.A: Replay(); break;
					case Key.Space: Hold(); break;
					case Key.E: Interact(); break;
					case Key.Comma: Step(-1); break;
					case Key.Period: Step(1); break;
					default: return;
				}
				break;
			case InputEventMouseButton { ButtonIndex: MouseButton.Left } mouse:
				var hover = GetViewport().GuiGetHoveredControl();
				_drag = mouse.Pressed && hover is not BaseButton && !_timeline.Contains(hover);
				return;
			case InputEventMouseMotion motion when _drag:
				_angle -= motion.Relative.X*.007f;
				_pitch = Clamp(_pitch+motion.Relative.Y*.006f,-.89f,1.16f);
				UpdateCamera();
				break;
			case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel:
				Zoom(wheel.ButtonIndex==MouseButton.WheelUp ? -.083f : .083f);
				break;
			default:
				return;
		}
		GetViewport().SetInputAsHandled();
	}

	private void Zoom(float step)
	{
		_zoom = Clamp(_zoom+step,.52f,1.66f);
		UpdateCamera();
	}
}
