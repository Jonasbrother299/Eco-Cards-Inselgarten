using Godot;
using static ForestUI;

internal partial class GardenStudio
{
	private GardenWalk _walk;
	internal GardenWalk Walker => _flight==null ? _walk : null;
	private Control _stroll;
	private Panel _walkingHint;
	private Label _walkHelp;
	private Button _sit, _time, _sky;
	private GardenSound _sounds;
	private bool _sitting, _atMill;

	private void BuildWalk()
	{
		_stroll = new Control { Name = "Spaziergang", Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
		AddChild(_stroll);
		Tool(_stroll,"StopWalk","Bauen   ·   Tab",0,23,194,65,FinishWalk);
		Tool(_stroll,"ReturnBridge","Zum Steg   ·   Pos1",205,23,212,65,() => _walk.ResetView(),19);
		_sit = Tool(_stroll,"Sit","Hinsetzen   ·   E",428,23,205,65,UseNearby,20);
		Tool(_stroll,"StartFlight","Rundflug  ·  O",644,23,185,65,StartFlight,20);
		_sky = Tool(_stroll,"WalkSeason","",0,23,213,65,NextSeason);
		_time = Tool(_stroll,"WalkLight","",0,23,192,65,Light);
		Tool(_stroll,"WalkPhoto","Foto   ·   P",0,23,165,65,Photograph);
		_walkingHint = Panel(_stroll,0,0,1170,59,new("102d2bee"),14,1);
		_walkHelp = Text(_walkingHint,"",
			14,3,1142,53,21,Paper,true,center:true);
		SetProcess(false);
	}

	private void ArrangeWalk()
	{
		_stroll.Scale = _palette.Scale;
		_stroll.Size = _palette.Size;
		float x = (_stroll.Size.X-1440)*.5f;
		_stroll.GetNode<Button>("StopWalk").Position = new(x,23);
		_stroll.GetNode<Button>("ReturnBridge").Position = new(x+205,23);
		_sit.Position = new(x+428,23);
		_stroll.GetNode<Button>("StartFlight").Position=new(x+644,23);
		_sky.Position = new(x+840,23);
		_time.Position = new(x+1068,23);
		_stroll.GetNode<Button>("WalkPhoto").Position = new(x+1275,23);
		_walkingHint.Position = new((_stroll.Size.X-1170)*.5f,_stroll.Size.Y-82);
	}

	private void Visit()
	{
		if (_offered == null || _walk!=null) return;
		_tour = _offered;
		_menu.Hide();
		UpdatePalette();
		Stroll();
		if (_offeredFlight is { } flight) LaunchFlight(flight);
		else if (_view is { } view) _walk.Restore(view);
	}

	private void Stroll()
	{
		RefreshWorld();
		_stroll.GetNode<Button>("StopWalk").Text = _tour!=null ? "Zurück   ·   Esc" : "Bauen   ·   Tab";
		_pressing = false;
		var space = new GardenFootpath(Plan,_board.HexSize,Vector2.Zero,_trail.Frame.Transform,_trail.Span);
		Vector2? focus = _field==null || _tour!=null ? null : space.Point(_field.Coord);
		if (!OnMap) Select(null);
		_palette.Hide();
		CancelMove();
		_stroll.Show();
		_sit.Hide();
		_sitting = _atMill = false;
		_sit.Text = "Hinsetzen   ·   E";
		_walkHelp.Text = _tour!=null ?
			"Besichtigung    ·    WASD gehen    ·    Ziehen zum Umsehen    ·    Esc zurück zum Entwurf" :
			"WASD gehen    ·    Ziehen oder Pfeiltasten zum Umsehen    ·    Mausrad zoomt    ·    H blendet Tipps aus";
		_walkingHint.Visible = _hints;
		_rig.SetInteractionEnabled(false);
		_walk = new GardenWalk { Name = "Gartenweg" };
		_board.AddChild(_walk);
		_walk.Start(space,_trail,_sounds,focus,_props);
		_mill?.Detail(true);
		_props.View(_walk);
		SetProcess(true);
	}

	private void UseNearby()
	{
		if (_walk.AtMill && _tour==null) Workshop();
		else _walk.Sit();
	}

	public override void _Process(double delta)
	{
		if (_flight!=null) { Fly(delta); return; }
		if (_walk==null) return;
		bool atMill = _walk.AtMill && _tour==null;
		bool seat = _walk.CanSit || atMill;
		if (seat!=_sit.Visible) _sit.Visible=seat;
		if (_sitting!=_walk.Seated || _atMill!=atMill)
		{
			_sitting = _walk.Seated;
			_atMill = atMill;
			_sit.Text = _atMill ? "Werkstatt   ·   E" : _sitting ? "Aufstehen   ·   E" : "Hinsetzen   ·   E";
		}
		_sounds.Ambience(Plan.Evening,Plan.Season,_walk.River);
	}

	private void FinishWalk()
	{
		SetProcess(false);
		_walk.Release();
		_walk.QueueFree();
		_walk = null;
		_rig.SetInteractionEnabled(_tour==null && !OnMap);
		_rig.Camera.MakeCurrent();
		_props.View(_rig.Camera);
		_mill?.Detail(false);
		_stroll.Hide();
		if (_tour != null)
		{
			_tour = null;
			Refresh();
			_menu.Show();
			_visit.GrabFocus();
		}
		else _palette.Show();
		_sounds.Ambience(Plan.Evening,Plan.Season);
	}

	private void WalkInput(InputEvent e)
	{
		if (e is InputEventKey key)
		{
			if (!_walk.Held(key) && key.Pressed && !key.Echo)
			{
				switch (key.Keycode)
				{
					case Key.Tab or Key.Escape: FinishWalk(); break;
					case Key.Home: _walk.ResetView(); break;
					case Key.E: UseNearby(); break;
					case Key.P: Photograph(); break;
					case Key.O: StartFlight(); break;
					case Key.J: NextSeason(); break;
					case Key.T: NextWeather(); break;
					case Key.V: Motion(); break;
					case Key.F: Light(); break;
					case Key.G: Wheel(); break;
					case Key.H: _walkingHint.Visible = !_walkingHint.Visible; break;
				}
			}
			GetViewport().SetInputAsHandled();
		}
		else _walk.Mouse(e);
	}
}
