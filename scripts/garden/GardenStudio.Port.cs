using Godot;
using static ForestUI;

internal partial class GardenStudio
{
	private Panel _boatBar;
	private HSlider _boatTime;
	private Button _holdBoat, _follow, _aboard;
	private (GardenOuting, GardenOuting, bool, bool, bool, bool, bool)? _walkState;
	private string _walking;
	private bool _tipsOn;

	private static HSlider Timeline(Control parent,string id,string help,float x,float y,float width)
	{
		var bar=Add(parent,new HSlider
		{
			Name=id, MinValue=0, MaxValue=1, Step=.0001, FocusMode=Control.FocusModeEnum.None,
			MouseDefaultCursorShape=Control.CursorShape.Hsize, TooltipText=help, Scrollable=false
		},x,y,width,46);
		var track=Box(new Color("537c6c"),Colors.Transparent,5,0);
		track.ContentMarginTop=track.ContentMarginBottom=5;
		bar.AddThemeStyleboxOverride("slider",track);
		bar.AddThemeStyleboxOverride("grabber_area",Box(Gold,Colors.Transparent,5,0));
		bar.AddThemeStyleboxOverride("grabber_area_highlight",Box(Paper,Colors.Transparent,5,0));
		return bar;
	}

	private void BoatControls()
	{
		_boatBar=Panel(_stroll,0,0,1240,86,new Color("0b2928f4"),18,2);
		_boatBar.Hide();
		_holdBoat=Tool(_boatBar,"HoldBoat","",14,14,231,58,PauseBoat,20);
		_boatTime=Timeline(_boatBar,"BoatTime","Zum Anhalten eine Stelle der Fahrt wählen",266,20,325);
		_boatTime.ValueChanged+=p=>_walk.BoatTime((float)p);
		_follow=Tool(_boatBar,"WatchBoat","1   Am Ufer",610,14,176,58,()=>_walk.BoatCamera(GardenOuting.Boat));
		_aboard=Tool(_boatBar,"OnBoat","2   Im Boot",797,14,176,58,()=>_walk.BoatCamera(GardenOuting.Bow));
		Tool(_boatBar,"BoatHide","Ausblenden   ·   H",984,14,242,58,HideWalk);
	}

	private void PauseBoat()
	{
		if (!_walk.Pass.Sailing) return;
		if (_props.Still)
		{
			Motion();
			if (!_walk.HeldBoat) return;
		}
		_walk.HoldBoat();
	}

	private void HideWalk()
	{
		if (_walk.Outing) _stroll.Visible=!_stroll.Visible;
		else _walkingHint.Visible=_tipsOn=!_tipsOn;
	}

	private void Activity()
	{
		var pass=_walk.Pass;
		if (pass.Sailing) _boatTime.SetValueNoSignal(pass.Progress);
		var nearby=_walk.Outing ? GardenOuting.Walk : _walk.Nearby;
		bool mill=_tour==null && _walk.AtMill;
		bool seat=nearby==GardenOuting.Walk && !_walk.Outing && _walk.CanSit;
		bool paused=_walk.HeldBoat || _props.Still;
		var status=(pass.Mode,nearby,mill,seat,_walk.Seated,paused,pass.Progress>=1);
		if (_walkState==status) return;
		_walkState=status;
		_sit.Visible=mill || seat || _walk.Outing || nearby!=GardenOuting.Walk;
		_sit.Text=(_walk.Outing ? pass.Sailing ? "Anlegen" : "Abstieg" : nearby switch
		{
			GardenOuting.Boat=>"Ablegen",
			GardenOuting.Tower=>"Aussicht",
			_ when mill=>"Werkstatt",
			_ when _walk.Seated=>"Aufstehen",
			_=>"Hinsetzen"
		})+"   ·   E";
		_boatBar.Visible=pass.Sailing;
		_walkingHint.Visible=_tipsOn && !pass.Sailing;
		_walkHelp.Text=_walk.Outing?
			"Ziehen oder Pfeiltasten zum Umsehen    ·    Mausrad zoomt    ·    H blendet die Bedienung aus":_walking;
		if (pass.Sailing)
		{
			_holdBoat.Text=(pass.Progress>=1 ? "Neu" : paused ? "Weiter" : "Pause")+"  ·  Leertaste";
			Style(_follow,21,pass.Mode==GardenOuting.Boat);
			Style(_aboard,21,pass.Mode==GardenOuting.Bow);
		}
		else if (!_walk.Outing) _stroll.Show();
	}
}
