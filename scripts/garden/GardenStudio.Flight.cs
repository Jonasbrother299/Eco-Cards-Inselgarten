using Godot;
using static ForestUI;
using static Godot.Mathf;

internal partial class GardenStudio
{
	private GardenFlight _flight;
	private GardenPlan _scene;
	private FlightView? _offeredFlight;
	private HexCoord _subject;
	private bool _fromPhoto;
	internal FlightView? FlightPhoto=>_flight==null ? null : new(_shot,_subject,_fraction,_zoom,_rate,Annual);
	private Camera3D _eye;
	private Control _cinema, _flightButtons, _playback;
	private HSlider _timeline;
	private Button _run, _speed, _filmSky, _filmLight, _filmWeather;
	private readonly Button[] _views=new Button[4];
	private bool _held, _scrub;
	private int _shot, _rate;
	private float _fraction, _zoom;
	private static readonly float[] Rates={ 1,.5f,.25f,1.5f };

	private void BuildFlight()
	{
		_cinema = new Control { Name="Rundflug", Visible=false, MouseFilter=Control.MouseFilterEnum.Ignore };
		AddChild(_cinema);
		_flightButtons=Add(_cinema,new Control { MouseFilter=Control.MouseFilterEnum.Ignore },0,23,1440,64);
		Tool(_flightButtons,"Land","Zurück   ·   Esc",0,0,202,64,Land);
		string[] ids={"FlyIsland","FlyPath","FlyWater","FlySubject"};
		string[] titles={"1   Insel","2   Am Weg","3   Am Bach","4   Nahaufnahme"};
		string[] tips={
			"In einer weiten Schleife über den Fluss fliegen.",
			"Baue einen zusammenhängenden Weg ab dem Steg.",
			"Verbinde mindestens ein weiteres Wasserfeld mit einer Quelle oder einem Brunnen.",
			"Im Garten ein Feld wählen und mit O zu diesem Motiv starten."
		};
		for (int i=0;i<4;i++)
		{
			int id=i;
			_views[i]=Tool(_flightButtons,ids[i],titles[i],217+208*i,0,194,64,()=>Cut(id),21);
			_views[i].TooltipText=tips[i];
		}
		Tool(_flightButtons,"FlightPhoto","Foto   ·   P",1049,0,161,64,Photograph);
		Tool(_flightButtons,"FlightHide","Ausblenden   ·   H",1224,0,216,64,HideFilm,20);
		_playback=Panel(_cinema,0,0,1440,151,new Color("0b2928f4"),18,2);
		_run=Tool(_playback,"FlightPause","",15,15,222,58,PauseFilm,20);
		_speed=Tool(_playback,"FlightSpeed","",249,15,116,58,Faster,20);
		_speed.TooltipText="Geschwindigkeit wechseln   ·   X";
		_timeline=Add(_playback,new HSlider
		{
			Name="FlightTime", MinValue=0, MaxValue=1, Step=.0001, FocusMode=Control.FocusModeEnum.None,
			MouseDefaultCursorShape=Control.CursorShape.Hsize,
			TooltipText="Position wählen   ·   Pfeiltasten zum Feineinstellen", Scrollable=false
		},389,21,380,46);
		var track=Box(new Color("537c6c"),Colors.Transparent,5,0);
		track.ContentMarginTop=track.ContentMarginBottom=5;
		_timeline.AddThemeStyleboxOverride("slider",track);
		_timeline.AddThemeStyleboxOverride("grabber_area",Box(Gold,Colors.Transparent,5,0));
		_timeline.AddThemeStyleboxOverride("grabber_area_highlight",Box(Paper,Colors.Transparent,5,0));
		_timeline.DragStarted+=()=>_scrub=true;
		_timeline.DragEnded+=_=>_scrub=false;
		_timeline.ValueChanged+=value=>{ _fraction=(float)value; Frame(); };
		_filmSky=Tool(_playback,"FlightSeason","",789,15,209,58,NextSeason,20);
		_filmLight=Tool(_playback,"FlightLight","",1011,15,191,58,Light,20);
		_filmWeather=Tool(_playback,"FlightWeather","",1215,15,210,58,NextWeather,20);
		YearControls();
		ArrangeFlight();
	}

	private void ArrangeFlight()
	{
		if (_cinema==null) return;
		_cinema.Scale=_palette.Scale;
		_cinema.Size=_palette.Size;
		float x=(_cinema.Size.X-1440)*.5f;
		_flightButtons.Position=new(x,23);
		_playback.Position=new(x,_cinema.Size.Y-171);
	}

	private void StartFlight() => LaunchFlight(null);

	private void LaunchFlight(FlightView? resume)
	{
		if (_flight!=null) return;
		if (_cinema==null) BuildFlight();
		_flightButtons.Visible=_playback.Visible=true;
		CancelMove();
		_pressing=false;
		_tip.Hide();
		_scene=Plan;
		var landing=_trail.LandingTile?.Coord ?? default;
		var focus=_field?.Coord ?? default;
		if (_walk!=null)
		{
			_walk.Release();
			_walk.SetProcess(false);
			_stroll.Hide();
			float q=_walk.Position.X/(1.5f*_board.HexSize);
			var under=GardenPlan.Nearest(q,_walk.Position.Z/(Sqrt(3f)*_board.HexSize)-.5f*q);
			focus=Max(Abs(under.Q),Max(Abs(under.R),Abs(under.Q+under.R)))<=GardenPlan.Radius ? under : landing;
		}
		_palette.Hide();
		_props.Preview(null,Brush);
		_rig.SetInteractionEnabled(false);
		_subject=resume?.Selection ?? focus;
		_flight=new GardenFlight(Plan,_board.HexSize,landing,_subject);
		RefreshWorld();
		_eye=new Camera3D { Name="Flugkamera", Near=.065f, Far=175 };
		_board.AddChild(_eye);
		_fromPhoto=resume.HasValue;
		_held=_fromPhoto || _props.Still;
		_scrub=false;
		_rate=resume?.Rate ?? 0;
		if (resume is { } view && _flight.Has(view.Shot))
		{
			Cut(view.Shot);
			_fraction=view.Progress;
			_zoom=view.Zoom;
			Frame();
		}
		else Cut(GardenFlight.Island);
		if (resume is { Year:true }) ToggleYear();
		_eye.MakeCurrent();
		_props.View(_eye);
		_mill?.Detail(true);
		_cinema.Show();
		LabelFilm();
		SetProcess(true);
	}

	private void LabelFilm()
	{
		LabelYear();
		_filmSky.Text=MillYear.Name(_scene.Season)+"   ·   J";
		_filmLight.Text=_scene.Evening?"Tageslicht  ·  F":"Abendlicht  ·  F";
		_filmWeather.Text=WeatherName(_scene)+"   ·   T";
		_run.Text=_held?"Start  ·  Leertaste":"Pause  ·  Leertaste";
		_speed.Text=Rates[_rate].ToString("0.##",System.Globalization.CultureInfo.InvariantCulture).Replace('.',',')+"×  ·  X";
	}

	private void Cut(int shot)
	{
		if (!_flight.Has(shot)) return;
		_shot=shot;
		_zoom=0;
		_fraction=0;
		for (int i=0;i<_views.Length;i++)
		{
			_views[i].Disabled=!_flight.Has(i);
			Style(_views[i],21,i==shot);
		}
		Frame();
	}

	private void PauseFilm()
	{
		_held=!_held;
		LabelFilm();
	}

	private void Faster()
	{
		_rate=(_rate+1)%Rates.Length;
		LabelFilm();
	}

	private void HideFilm() => _flightButtons.Visible=_playback.Visible=!_flightButtons.Visible;

	private void Frame()
	{
		var pose=_flight.Frame(_shot,_fraction);
		_eye.Position=pose.Eye;
		_eye.Basis=Basis.LookingAt(pose.Target-pose.Eye,Vector3.Up);
		_eye.Fov=Clamp(pose.Fov+_zoom,32f,75f);
		_timeline.SetValueNoSignal(_fraction);
		if (Annual) YearFrame();
	}

	private void Fly(double delta)
	{
		if (_held || _scrub) return;
		_fraction=PosMod(_fraction+(float)delta*Rates[_rate]/_flight.Duration(_shot),1);
		Frame();
	}

	private void Land()
	{
		if (Annual) EndYear(_fixedSky);
		_cinema.Hide();
		_eye.QueueFree();
		_eye=null;
		_scene=null;
		_flight=null;
		if (_fromPhoto && _tour!=null)
		{
			FinishWalk();
			return;
		}
		RefreshWorld();
		if (_walk==null)
		{
			_rig.Camera.MakeCurrent();
			_props.View(_rig.Camera);
			_rig.SetInteractionEnabled(!OnMap);
			_mill?.Detail(false);
			_palette.Show();
			SetProcess(false);
		}
		else
		{
			_walk.SetProcess(true);
			_walk.MakeCurrent();
			_props.View(_walk);
			_stroll.Show();
		}
		UpdatePalette();
	}

	private void FlightInput(InputEvent e)
	{
		if (e is InputEventMouseButton { Pressed:true } mouse)
		{
			if (mouse.ButtonIndex==MouseButton.WheelUp) _zoom=Max(_zoom-3,-19);
			else if (mouse.ButtonIndex==MouseButton.WheelDown) _zoom=Min(_zoom+3,17);
			else if (!_flightButtons.Visible) HideFilm();
			else return;
			Frame();
			GetViewport().SetInputAsHandled();
		}
		if (e is not InputEventKey key) return;
		GetViewport().SetInputAsHandled();
		if (!key.Pressed || key.CtrlPressed || key.MetaPressed) return;
		if (key.Echo && key.Keycode is not (Key.Left or Key.Right)) return;
		switch (key.Keycode)
		{
			case Key.Escape or Key.O: Land(); break;
			case Key.Space: PauseFilm(); break;
			case Key.X: Faster(); break;
			case Key.Z: ToggleYear(); break;
			case Key.H: HideFilm(); break;
			case Key.P: Photograph(); break;
			case Key.J: NextSeason(); break;
			case Key.T: NextWeather(); break;
			case Key.F: Light(); break;
			case Key.G: Wheel(); break;
			case Key.V: Motion(); break;
			case Key.Home: Cut(_shot); break;
			case >=Key.Key1 and <=Key.Key4: Cut((int)key.Keycode-(int)Key.Key1); break;
			case Key.Left or Key.Right:
				if (!_held) PauseFilm();
				_fraction=PosMod(_fraction+(key.Keycode==Key.Left ? -.125f:.125f)/_flight.Duration(_shot),1);
				Frame();
				break;
		}
	}
}
