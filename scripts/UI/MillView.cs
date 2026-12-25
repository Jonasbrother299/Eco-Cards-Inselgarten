using Godot;
using System;
using static ForestUI;
using static Godot.Mathf;

// A live view of the same shore as the board. Only the camera and local
// animation stay active while reading the calendar or turning the sluice.
internal partial class MillView : CanvasLayer
{
	private GameManager _game;
	private TurnManager _turn;
	private WaterMill _mill;
	private WildlifeTrail _trail;
	private CanvasLayer _hud;
	private Control _bar;
	private Panel _page;
	private Button _dusk, _back, _photo;
	private Camera3D _camera, _previous;
	private CameraAttributesPractical _lens;
	private PortraitPixels _pixels;
	private PortraitSightlines _sight;
	private DroughtWorldEffect _world;
	private DroughtWorldEffect.TwilightView _evening;
	private float _light, _angle, _pitch, _radius;
	private bool _drag;
	private Season _selected;
	internal Season Shown => _selected;
	internal bool IsEvening => _light>0;
	private Action _closed;
	private MillYear Year => _turn.State.Mill;

	internal static string Description(Sluice gate) => gate switch
	{
		Sluice.Store => "+2 Wasser für die Eiche",
		Sluice.Irrigate => "−2 Wasser, Wachstum +1 Tag",
		_ => "−4 Wasser, Kraft +1"
	};

	public void Build(GameManager game, TurnManager turn, WaterMill mill, WildlifeTrail trail)
	{
		_game = game;
		_turn = turn;
		_mill = mill;
		_trail = trail;
		_hud = game.GetNode<CanvasLayer>("../UI/CanvasLayer");
		Name = "MillView";
		Layer = 68;
		Visible = false;
		ProcessMode = ProcessModeEnum.Always;
		game.AddChild(this);
		_bar = new Control { Name = "Controls", MouseFilter = Control.MouseFilterEnum.Ignore };
		AddChild(_bar);
		_back = Action(_bar,"Return","Zur Insel   ·   M",0,0,222,64,23,Close,true);
		_photo = Action(_bar,"Photo","Foto   ·   P",0,0,155,64,23,Photo);
		_dusk = Action(_bar,"Dusk","",0,0,252,64,22,Twilight);
		_camera = new Camera3D { Name = "Mühlenblick", Fov = 41, Near = .076f, Far = 80 };
		_lens = new CameraAttributesPractical
		{
			DofBlurFarEnabled = SettingsMenu.LoadGraphicsDetail() != GraphicsDetail.Economy,
			DofBlurFarTransition = 7.24f, DofBlurAmount = .057f
		};
		_camera.Attributes = _lens;
		_pixels = PortraitPixels.Attach(_camera);
		_mill.AddChild(_camera);
		GetViewport().SizeChanged += Arrange;
		SetProcessInput(false);
	}

	public void Open(Action closed)
	{
		if (Visible) return;
		_closed = closed;
		_previous = GetViewport().GetCamera3D();
		_mill.Detail(true);
		_mill.ProcessMode = ProcessModeEnum.Always;
		_hud.Visible = false;
		_selected = Year.Current;
		_world = _game.GetNodeOrNull<DroughtWorldEffect>("../WorldEnvironment");
		_evening = _world?.PreviewTwilight();
		_dusk.Visible = _evening != null;
		_dusk.Text = "Abendlicht   ·   F";
		_back.Text = closed == null ? "Zur Insel   ·   M" : "Ergebnis   ·   M";
		_sight = new PortraitSightlines(_trail,_camera);
		ResetView();
		Show();
		Arrange();
		DrawCalendar();
		_camera.MakeCurrent();
		SetProcessInput(true);
		GetTree().Paused = true;
	}

	private void Arrange()
	{
		if (!Visible) return;
		var bounds = GetViewport().GetVisibleRect().Size;
		float scale = GameScale(bounds);
		_bar.Size = bounds / scale;
		_bar.Scale = Vector2.One * scale;
		float right = _bar.Size.X;
		_back.Position = new(right-248,26);
		_photo.Position = new(right-420,26);
		_dusk.Position = new(right-690,26);
		if (_page != null) _page.Position = new(25,(_bar.Size.Y-848)*.5f);
		Aim();
	}

	private void DrawCalendar()
	{
		if (_page != null)
		{
			_bar.RemoveChild(_page);
			_page.QueueFree();
		}
		_page = Panel(_bar,25,(_bar.Size.Y-848)*.5f,463,848,new("0b2b2af7"),23,2);
		_page.Name = "Calendar";
		_page.MouseFilter = Control.MouseFilterEnum.Stop;
		var year = Year;
		var score = year.Score;
		int today = year.Today;
		Text(_page,MillYear.Stream(year.IsRapids),24,14,408,62,43,Paper).AddThemeFontOverride("font",Display);
		Text(_page,$"Tag {today}/20   ·   Kraft {score.Power}/{year.Target}   ·   Siegel {score.Seals}/4",
			24,78,418,34,21,Gold,true);
		for (int i=0;i<4;i++)
		{
			var season = (Season)i;
			bool focus = season==_selected;
			Color tone = focus ? Ink : MillSymbol.Tone(season);
			var choice = Action(_page,season.ToString(),"",23+106*i,130,97,77,18,
				() => Browse(season),focus);
			choice.TooltipText = MillYear.Name(season) + (year.SealDay(season)>0 ? "   ·   Siegel erhalten" : "");
			MillSymbol.Put(choice,(MillSymbol.Mark)i,tone,29,5,39);
			Text(choice,MillYear.Name(season),1,44,95,27,17,tone,true,center:true);
			if (year.SealDay(season)>0) MillSymbol.Put(choice,MillSymbol.Mark.Star,tone,72,5,20);
			choice.FocusMode = Control.FocusModeEnum.None;
		}
		int last = MillYear.LastDay(_selected);
		int stamp = year.SealDay(_selected);
		string status = stamp>0 ? $"Siegel an Tag {stamp}   ·   +1 Kraft" :
			last<today || _turn.State.IsGameOver ? "Kein Siegel" : $"Bis Tag {last}   ·   alle Pflanzen reif";
		Text(_page,status,25,219,415,37,21,stamp>0?Mint:Gold,true);
		Text(_page,MillYear.Hint(_selected),25,256,413,90,20,Paper,wrap:true);
		Text(_page,"Wasser aus dem Bach",25,354,410,39,22,Water,true);
		for (int i=0;i<MillYear.DaysPerSeason;i++)
		{
			int d=last-4+i, flow = MillYear.Flow(d,year.IsRapids);
			bool current = today==d;
			var card = Panel(_page,23+84*i,402,76,77,current?Gold:Spruce,11,current?2:0);
			Text(card,current ? "Heute" : $"Tag {d}",0,4,76,30,17,current?Ink:Fog,center:true);
			Text(card,$"{flow:+0;−0;±0}",0,34,76,38,24,current?Ink:flow<0?Danger:Water,true,center:true);
		}
		if (_turn.State.IsGameOver)
		{
			Text(_page,"Dein Ergebnis",25,506,410,58,32,Paper,true);
			Text(_page,$"{score.Power-score.Seals} Mahltage   ·   {score.Seals} Siegel\n{score.Power} Kraft   ·   {_turn.State.Water} Wasser",
				25,573,410,94,23,Mint,true);
			Text(_page,"Mit den vier Symbolen oben kannst du auf die Jahreszeiten zurückblicken.",
				25,691,409,120,21,Fog,wrap:true);
			return;
		}

		var state = _turn.State;
		var balance = _turn.CalculateBalance();
		int total = state.Water+balance.NetChange;
		int end = Clamp(total,0,MillYear.Capacity);
		string forecast = end == 0 ? "Speicher wird leer!" : $"Abends {end}";
		Text(_page,$"Heute {state.Water} Wasser  ·  {forecast}",25,495,415,44,21,end == 0 ? Danger : Paper,true);
		for (int i=0;i<3;i++)
		{
			var gate = (Sluice)i;
			bool selected = year.Gate == gate;
			int result = Clamp(total - MillYear.Water(year.Gate) + MillYear.Water(gate),0,MillYear.Capacity);
			var button = Action(_page,"Choose"+gate,"",23,552+i*81,417,69,21,() => Select(gate),selected);
			Color color = selected ? Ink : Paper;
			MillSymbol.Put(button,(MillSymbol.Mark)((int)MillSymbol.Mark.Drop+i),selected?Ink:Gold,12,11,45);
			Text(button,$"{i+1}   {MillYear.Action(gate)}",69,3,242,32,21,color,true);
			Text(button,Description(gate),69,34,294,29,18,selected?Spruce:Fog);
			Text(button,$"{result}",346,10,53,48,25,selected?Ink:result==0?Danger:Water,true)
				.HorizontalAlignment = HorizontalAlignment.Right;
			button.TooltipText = $"Mit dieser Wahl bleiben abends {result} Wasser.";
		}
		Text(_page,_game.SaveFailed ? "Speichern fehlgeschlagen" : "Die Wahl gilt bis zur nächsten Umstellung.",
			21,794,421,36,18,_game.SaveFailed ? Danger : Fog,center:true);
	}

	private void Browse(Season season)
	{
		if (_selected == season) return;
		_selected = season;
		if (_light > 0) _evening?.Apply(0);
		_world?.PreviewSeason(season);
		_mill.ShowSeason(season);
		_evening = _world?.PreviewTwilight();
		if (_light > 0) _evening?.Apply(_light);
		DrawCalendar();
	}

	private void Select(Sluice gate)
	{
		_game.ChangeGate(gate);
		DrawCalendar();
	}

	private void Twilight()
	{
		if (_evening == null) return;
		_light = 1-_light;
		_evening.Apply(_light);
		_trail.Twilight(_light);
		_mill.Evening(_light);
		_dusk.Text = _light>0 ? "Tageslicht   ·   F" : "Abendlicht   ·   F";
	}

	private void Photo()
	{
		_drag = false;
		PostcardCamera.Open(this,_bar,portrait:true);
		Aim();
	}

	public void Close()
	{
		if (!Visible || !_bar.Visible) return;
		if (_light > 0) Twilight();
		if (_selected != Year.Current)
		{
			_world?.PreviewSeason(Year.Current);
			_mill.ShowSeason(Year.Current);
		}
		_evening = null;
		_drag = false;
		SetProcessInput(false);
		_sight.Restore();
		_sight = null;
		_mill.ProcessMode = ProcessModeEnum.Inherit;
		_mill.Detail(false);
		_previous.MakeCurrent();
		Hide();
		_hud.Visible = _closed == null;
		GetTree().Paused = _closed != null;
		var done = _closed;
		_closed = null;
		done?.Invoke();
	}

	private void ResetView()
	{
		_angle = .319f;
		_pitch = .159f;
		_radius = 12.73f;
		Aim();
	}

	internal void Aim()
	{
		bool photo = !_bar.Visible;
		var focus = new Vector3(.69f,2.489f,1.037f);
		var offset = new Vector3(Sin(_angle)*Cos(_pitch),Sin(_pitch),Cos(_angle)*Cos(_pitch));
		float aspect = GetViewport().GetVisibleRect().Size.Aspect();
		float distance = _radius * (photo ? .921f : Max(1,1.642f/aspect));
		float frame = photo ? 0f : Min(.178f,234f/Max(1,_bar.Size.X));
		var right = new Vector3(Cos(_angle),0,-Sin(_angle));
		var shift = right * (Tan(DegToRad(_camera.Fov*.5f))*distance*2*aspect*frame);
		_camera.Position = focus+offset*distance;
		_camera.LookAt(_mill.ToGlobal(focus-shift));
		_lens.DofBlurFarDistance = distance+3.46f;
		_sight?.Frame(_mill.Position+_camera.Position,_mill.Position+focus);
	}

	internal bool FrameKey(Key key)
	{
		switch (key)
		{
			case Key.Home: ResetView(); return true;
			case Key.Left or Key.Right:
				_angle = Clamp(_angle+(key==Key.Left ? -.087f : .087f),-.41f,.913f);
				break;
			case Key.W or Key.S:
				_pitch = Clamp(_pitch+(key==Key.W ? .073f : -.073f),-.024f,.81f);
				break;
			case Key.Up or Key.Down:
				_radius = Clamp(_radius+(key==Key.Up ? -.8f : .8f),6.2f,17.2f);
				break;
			default: return false;
		}
		Aim();
		return true;
	}

	public override void _Input(InputEvent e)
	{
		if (!Visible) return;
		if (e is InputEventKey { Pressed: true } key && _bar.Visible)
		{
			if (key.Echo) return;
			switch (key.Keycode)
			{
				case Key.Escape or Key.M: Close(); break;
				case Key.P: Photo(); break;
				case Key.F: Twilight(); break;
				case Key.Home: ResetView(); break;
				case Key.Key1 or Key.Key2 or Key.Key3 when !_turn.State.IsGameOver:
					Select((Sluice)((int)key.Keycode-(int)Key.Key1)); break;
				case Key.Left or Key.Right:
					Browse((Season)(((int)_selected + (key.Keycode==Key.Left ? 3 : 1))%4));
					break;
				default:
					if (!FrameKey(key.Keycode)) return;
					break;
			}
			GetViewport().SetInputAsHandled();
		}
		else if (e is InputEventMouseButton click)
		{
			if (!click.Pressed) _drag=false;
			if (_bar.Visible && _page.GetGlobalRect().HasPoint(click.Position)) return;
			if (click.ButtonIndex is MouseButton.Left or MouseButton.Right)
				_drag = click.Pressed;
			else if (click.Pressed && click.ButtonIndex is MouseButton.WheelDown or MouseButton.WheelUp)
			{
				_radius = Clamp(_radius+(click.ButtonIndex==MouseButton.WheelDown ? 1f : -1f),6.2f,17.2f);
				Aim();
			}
		}
		else if (e is InputEventMouseMotion motion && _drag)
		{
			_angle = Clamp(_angle-motion.Relative.X*.005f,-.41f,.913f);
			_pitch = Clamp(_pitch+motion.Relative.Y*.004f,-.024f,.81f);
			Aim();
		}
	}

	public override void _ExitTree()
	{
		GetViewport().SizeChanged -= Arrange;
		if (IsInstanceValid(_camera)) _pixels?.Detach(_camera);
	}
}
