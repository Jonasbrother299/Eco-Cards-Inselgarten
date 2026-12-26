using Godot;
using static ForestUI;

internal partial class GardenStudio
{
	private GardenPlan _fixedSky;
	private bool Annual => _fixedSky!=null;
	private Button _yearButton, _filmMotion;
	private Label _filmMonth, _flightInfo;
	private int _month=-1;

	private void YearControls()
	{
		_yearButton=Tool(_playback,"FlightYear","Jahreslauf   ·   Z",15,83,222,54,ToggleYear,20);
		_yearButton.TooltipText="In einem Rundflug durch alle Jahreszeiten. Ziehe am Regler, um einen Monat zu wählen.";
		_filmMonth=Text(_playback,"",252,84,191,52,24,Gold,true,center:true);
		_filmMonth.Name="FlightMonth";
		_flightInfo=Text(_playback,"",438,85,761,50,20,Mint,true,center:true);
		_filmMotion=Tool(_playback,"FlightMotion","",1215,83,210,54,Motion,20);
		_filmMotion.TooltipText="Wind, Wasser und Pflanzen unabhängig von der Kamera anhalten.";
	}

	private void LabelYear()
	{
		_filmMonth.Visible=Annual;
		Style(_yearButton,20,Annual);
		Style(_filmMotion,20,_props.Still);
		_filmMotion.Text=_props.Still?"Bewegen   ·   V":"Ruhe   ·   V";
		_flightInfo.Position=new(Annual?438:248,85);
		_flightInfo.Size=new(Annual?761:954,50);
		_flightInfo.Text=Annual
			?"Pfeile spulen    ·    Mausrad zoomt    ·    J, F oder T für freies Wetter"
			:"Die Vorschau ändert deinen Garten nicht.    ·    Mausrad zoomt    ·    Pfeile spulen";
	}

	private void ToggleYear()
	{
		if (Annual) { EndYear(_fixedSky); return; }
		_fixedSky=_scene;
		_month=-1;
		YearFrame();
		LabelFilm();
	}

	private void YearFrame()
	{
		var date=GardenYear.At(_fraction);
		_climate.Sample(date);
		if (date.Index!=_month)
		{
			_month=date.Index;
			_filmMonth.Text=date.Month;
		}
		if (_scene.Season==date.Season && _scene.Weather==date.Weather && _scene.Evening==date.Evening) return;
		// Codes keep the nearest ordinary setting. Only a flight postcard
		// needs the playhead for the exact intermediate weather and light.
		_scene=_rendered=_scene with { Season=date.Season, Weather=date.Weather, Evening=date.Evening };
		_sounds.Ambience(_scene.Evening,_scene.Season,_walk?.River??0);
		LabelFilm();
	}

	private void EndYear(GardenPlan restore)
	{
		_fixedSky=null;
		_scene=_rendered=restore;
		_climate.Set(null,_scene,true);
		_sounds.Ambience(_scene.Evening,_scene.Season,_walk?.River??0);
		LabelFilm();
	}

	private void AdjustFlight(GardenPlan plan)
	{
		if (Annual)
		{
			// The mill is independent of the clock. Changing the light,
			// season or weather deliberately resumes manual control.
			if (plan.Wheel!=_scene.Wheel)
			{
				_fixedSky=_fixedSky with { Wheel=plan.Wheel };
				_scene=_rendered=plan;
				_mill?.GardenWheel(plan.Wheel);
				return;
			}
			EndYear(_scene);
		}
		_scene=plan;
		RefreshWorld();
		LabelFilm();
	}
}
