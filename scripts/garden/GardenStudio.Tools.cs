using Godot;
using static ForestUI;

internal partial class GardenStudio
{
	// The old page indices double as save codes. The shelf can lay them out
	// independently, keeping Q for water and E for flowers at the start.
	private static readonly int[] Order={0,1,2,7,3,8,GardenEdging.Tab,6,5,4};
	private readonly GardenTool[] _lastTool =
		{ GardenTool.Flower,GardenTool.Lavender,GardenTool.Cherry,GardenTool.Boardwalk,GardenTool.Spring,GardenTool.Cottage,GardenTool.Iris,GardenTool.Daffodil,GardenTool.Plaza };
	private readonly Button[] _tabs = new Button[Order.Length];
	private readonly TextureRect[] _pictures = new TextureRect[10];
	private Button _patternButton, _weatherButton, _waterButton, _motionButton;
	private int _shownTab=-1;
	private Tween _lift;

	private void Tabs()
	{
		float x=9;
		Tool(_shelf,"PrevTray","Q",x,11,40,43,() => SwitchTab(-1),19).TooltipText="Vorige Gruppe";
		x+=43;
		int[] widths={59,70,121,94,76,55,78,54,47,73};
		for (int i=0;i<widths.Length;i++)
		{
			int id=Order[i];
			bool rim=id==GardenEdging.Tab;
			string label=rim ? "Ränder" : id==0 ? "Basis" : GardenPiece.Pages[id];
			// The separate rim layer predates the land and village tools.
			int tray=rim ? 7 : id>=7 ? id+1 : id;
			_tabs[id]=Tool(_shelf,"Tray"+tray,label,x,11,widths[i],43,() => PickTray(id),18);
			_tabs[id].TooltipText=rim ? "Um Häuser und Pflanzen einen Rand ziehen   ·   U" :
				label+"   ·   Q und E blättern";
			x+=widths[i]+3;
		}
		Tool(_shelf,"NextTray","E",x,11,40,43,() => SwitchTab(1),19).TooltipText="Nächste Gruppe";
		_patternButton=Tool(_shelf,"Pattern","Einzeln  ·  X",854,11,120,43,NextPattern,18);
		_patternButton.TooltipText="Mit einem Strich ein, zwei, drei oder sechs Felder gestalten.";
		_weatherButton=Tool(_shelf,"Weather","",980,11,104,43,NextWeather,18);
		_weatherButton.TooltipText="Zwischen klarem Himmel, Niederschlag und Nebel wechseln.";
		_waterButton=Tool(_shelf,"Flow","Wasser · K",1090,11,113,43,WaterMap,18);
		_waterButton.TooltipText="Zuläufe und Ernte ansehen. Rechtsklick auf ein Gebäude zeigt seine Lieferanten.";
		_motionButton=Tool(_shelf,"Motion","Ruhe  ·  V",1209,11,98,43,Motion,18);
		_motionButton.TooltipText="Garten, Mühle, Fluss und Schaukelkamera anhalten oder weiterbewegen.";
		Tool(_shelf,"Catalogue","Katalog · I",1313,11,115,43,Catalogue,18).TooltipText=
			"Alle Pflanzen und Bauten suchen und auf neun Schnellplätzen merken.";
	}

	private readonly System.Collections.Generic.Dictionary<ulong,float> _leafSpeeds=new();

	private void StillLeaves()
	{
		foreach (var node in _board.FindChildren("FallingLeaves","GPUParticles3D",true,false))
		{
			if (node is not GpuParticles3D leaves) continue;
			if (_props.Still)
			{
				_leafSpeeds.TryAdd(leaves.GetInstanceId(),(float)leaves.SpeedScale);
				leaves.SpeedScale=0;
			}
			else if (_leafSpeeds.TryGetValue(leaves.GetInstanceId(),out float speed)) leaves.SpeedScale=speed;
		}
		if (!_props.Still) _leafSpeeds.Clear();
	}

	private void Motion()
	{
		_props.Still=!_props.Still;
		foreach (var cell in GardenPlan.Fields) _board.GetTileView(cell).GardenMotion(_props.Still);
		var mode=_props.Still?ProcessModeEnum.Disabled:ProcessModeEnum.Inherit;
		if (_mill!=null) _mill.ProcessMode=mode;
		foreach (string name in new[]{"FloatingWaterLeaves","Fireflies"})
			if (_board.GetParent()?.GetNodeOrNull(name) is { } effect) effect.ProcessMode=mode;
		StillLeaves();
		Style(_motionButton,18,_props.Still);
		_motionButton.Text=_props.Still?"Weiter  ·  V":"Ruhe  ·  V";
		if (_flight!=null) { LabelFilm(); return; }
		if (_walk==null) Hint(_props.Still?"Garten und Fluss ruhen. Mit V bewegst du sie wieder.":"Der Garten ist wieder in Bewegung.");
	}

	private void SwitchTab(int delta) =>
		PickTray(Order[Mathf.PosMod(System.Array.IndexOf(Order,_tab)+delta,Order.Length)]);

	private void NextPattern()
	{
		CancelMove();
		_pattern=(GardenPattern)(((int)_pattern+1)%4);
		string label=_pattern switch
		{
			GardenPattern.Mirror=>"Spiegel", GardenPattern.Triple=>"Dreifach", GardenPattern.Wreath=>"Kranz", _=>"Einzeln"
		};
		_patternButton.Text=label+"  ·  X";
		Style(_patternButton,18,_pattern!=GardenPattern.Single);
		Hint(_pattern switch
		{
			GardenPattern.Mirror => "Der Pinsel spiegelt jedes Feld an der Mittelachse der Insel.",
			GardenPattern.Triple => "Der Pinsel setzt drei Kopien rund um die Eiche.",
			GardenPattern.Wreath => "Sechs Felder um die Eiche. Strg+Z nimmt den ganzen Kranz zurück.",
			_ => "Der Pinsel setzt wieder ein Feld auf einmal."
		});
		UpdatePreview();
	}

	private void ShowTab()
	{
		if (_shownTab==_tab) return;
		for (int i=0;i<_tabs.Length;i++)
			Style(_tabs[i],18,_tab==i,i!=_tab);
		_shownTab=_tab;
		for (int i=0;i<10;i++)
		{
			var rim=(GardenRim)i;
			var tool=Edging ? GardenTool.Erase : GardenPiece.Slot(_tab,i);
			_tools[i].Name="Tool"+(Edging ? GardenEdging.Model(rim) : tool.ToString());
			var preset=PresetFor(tool);
			var label=Edging ? GardenEdging.Name(rim) : preset.Title;
			_names[i].Text=label;
			int size=19;
			while (size>14 && Bold.GetStringSize(label,fontSize:size).X>106) size--;
			_names[i].AddThemeFontSizeOverride("font_size",size);
			_pictures[i].Texture=Edging ? _art.Tool(new(tool,0,0,rim)) : Painted(tool);
			string advice=Edging ? RimAdvice(rim) : Advice(preset);
			_tools[i].TooltipText=$"{label}   ·   {i}\n{advice}";
		}
	}

	private void Highlight()
	{
		int current=SelectedSlot;
		for (int i=0;i<_tools.Length;i++)
		{
			bool active=i==current;
			if (active || i==_highlighted) Style(_tools[i],20,active);
			_names[i].AddThemeColorOverride("font_color",active ? Ink : Paper);
			_numbers[i].AddThemeColorOverride("font_color",active ? Spruce : Gold);
		}
		_lift?.Kill();
		if (_highlighted>=0) _pictures[_highlighted].Scale=Vector2.One;
		_highlighted=current;
		if (_props.Still) return;
		var icon=_pictures[current];
		icon.PivotOffset=icon.Size*.5f;
		icon.Scale=Vector2.One*.772f;
		_lift=CreateTween();
		_lift.TweenProperty(icon,"scale",Vector2.One,.247).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
	}

	private static string WeatherName(GardenPlan plan) => plan.Weather switch
	{
		GardenWeather.Mist=>"Nebel",
		GardenWeather.Shower => plan.Season==Season.Winter?"Schnee":"Regen",
		_=>"Klar"
	};

	private static string Advice(GardenPiece p) => p.Tool switch
	{
		GardenTool.Plaza => "Die Steine bilden einen Platz. W und 8 pflastern ganze Wege bis zur Haustür.",
		GardenTool.Arcade => "Mit R den Durchgang zum Weg drehen. Abends leuchtet eine Laterne im Bogen.",
		GardenTool.Townhouse => "R richtet den Eingang zum Platz aus. C färbt die Dachziegel.",
		GardenTool.Bakery => "Eine Windmühle in der Nähe liefert Mehl. Sie braucht bewässerten Weizen.",
		GardenTool.Cafe => "Ein Backhaus, bewässerte Zitronen und Minze beliefern das Café. K zeigt den Weg.",
		GardenTool.Bistro => "Ein Café in höchstens drei Feldern Entfernung deckt den Tisch. Mit E Platz nehmen.",
		GardenTool.Florist => "Sträuße übernehmen die Farben bewässerter Blumen im Umkreis von drei Feldern.",
		GardenTool.FlowerCart => "Ein Blumenladen in höchstens drei Feldern Entfernung liefert seine Sträuße hierher.",
		GardenTool.Clocktower => "R dreht den Eingang. Die vier Zifferblätter zeigen dieselbe Zeit.",
		GardenTool.Flower => "Die Spinnenlilie wächst in Büscheln. Mit X legst du einen Kranz um die Eiche an.",
		GardenTool.Birch => "Birken wiegen sich im Wind. Pflanze eine Allee zu beiden Seiten eines Weges.",
		GardenTool.Moss or GardenTool.Mushroom => "Passt an den Fuß der Eiche. U öffnet die Ränder für eine zweite Pflanzschicht.",
		GardenTool.Tulip or GardenTool.Poppy or GardenTool.Daisy or GardenTool.Bellflower =>
			"Abends und bei Regen schließen sich die Blüten. Sieh mit F oder T zu.",
		GardenTool.Sunflower => "R richtet die Blüten aus. Am Abend und im Regen neigen sich die Köpfe.",
		GardenTool.Cherry => "Im Frühjahr öffnet sich die Kirschblüte. J wechselt die Jahreszeit.",
		GardenTool.Daffodil or GardenTool.Foxglove => "R richtet die Blüten aus. Bei Regen und abends neigen sie sich.",
		GardenTool.Cornflower or GardenTool.Peony => "Mit C eine Blütenfarbe wählen. Am Abend schließen sich die Blüten.",
		GardenTool.Magnolia => "Vor den Blättern erscheinen die Blüten. J zeigt die Krone im Sommer.",
		GardenTool.Lemon => "C färbt den Kübel. Am Wasser liefert der Baum Zitronen an den Markt.",
		GardenTool.Wheat => "Weizen am Bach liefert Korn an Windmühlen im Umkreis von drei Feldern.",
		GardenTool.Carrot => "R dreht die Pflanzreihen. Bewässerte Möhren füllen den Gemüsekorb am Markt.",
		GardenTool.Mint => "Pflanze Minze an einem Bach. Sie füllt den Kräuterkorb am Markt.",
		GardenTool.Apple or GardenTool.Currant or GardenTool.Strawberry or GardenTool.Tomato or GardenTool.Pumpkin =>
			"Mit J siehst du die Früchte reifen. Am Wasser versorgen sie einen Marktstand.",
		GardenTool.Erase => "Feld wählen zum Entfernen   ·   Strg+Z holt es zurück",
		GardenTool.Stones or GardenTool.Boardwalk => "Umschalt + Ziehen legt einen Weg an   ·   Esc bricht den Pinselzug ab",
		GardenTool.Spring or GardenTool.Well => "Speist benachbarte Wasserfelder. K zeigt die Verbindungen im Plan.",
		GardenTool.Garland => "Verbinde weitere Pfosten oder Laternen für eine Lichterkette. F bringt den Abend.",
		GardenTool.Pergola or GardenTool.Pavilion or GardenTool.Arbor => "Durchgang für Wege. Mit R ausrichten und mit Tab hindurchgehen.",
		GardenTool.Footbridge => "Führt den Weg über Wasser. R richtet die Geländer aus.",
		GardenTool.Channel => "Ziehe mit Umschalt einen Bach von der Quelle bis zum Rad oder Brunnen.",
		GardenTool.Pond or GardenTool.Lily or GardenTool.Reeds => "Hält stilles Wasser und leitet einen angeschlossenen Bach weiter.",
		GardenTool.Cottage or GardenTool.Greenhouse => "Setze mit U einen Rand von 1 bis 5 ans Haus. Am Fenster blüht ein Kasten.",
		GardenTool.Firepit => "Mit F zum Abend wechseln und den warmen Lichtschein ansehen.",
		GardenTool.Iris or GardenTool.Marigold => "Pflanze sie neben einem Teich. Die Ufer gehen im Wasser ineinander über.",
		GardenTool.Lotus => "Wächst im Teich und schließt bei Einbruch der Nacht die Blüten. F wechselt zum Abend.",
		GardenTool.Windtower => "R dreht die Mühle. Bewässerter Weizen liefert Korn, die Mühle Mehl ans Backhaus.",
		GardenTool.Skiff or GardenTool.Boathouse => "Am Ufer bauen und mit Tab zum Steg gehen. E startet die Bootsfahrt.",
		GardenTool.Beacon => "Am Ufer setzen und mit Tab zum Turm gehen. E bringt dich zur Aussicht.",
		GardenTool.Seabench => "Am äußeren Ufer setzen. Mit Tab zur Bank gehen und mit E den Blick genießen.",
		GardenTool.Pier when p.Drawbridge => "Geh mit Tab zur Brücke und weiter zur Waldbank. Für Boote klappt die Brücke hoch.",
		GardenTool.Pier => "Am türkis markierten Ufer bauen. Mit R wird der Steg zur Klappbrücke.",
		GardenTool.Windmill => "R richtet das Windrad aus. Es dreht sich auch ohne Wasser.",
		GardenTool.Gate => "Mit R zum Weg drehen. Das Tor öffnet sich, wenn du hindurchgehst.",
		GardenTool.Wall or GardenTool.Fence => "Ziehe mit Umschalt eine Reihe. Ein Gartentor verbindet die Enden.",
		GardenTool.Market => "Bewässere Obst, Gemüse und Kräuter im Umkreis von drei Feldern. K zeigt die Ernte.",
		GardenTool.Vine or GardenTool.Raised => "Pflanze am Bach, um einen nahen Marktstand zu beliefern.",
		GardenTool.Parasol => "Mit C eine Farbe wählen. Mit Tab unter den Schirm gehen und mit E hinsetzen.",
		GardenTool.Rose => "C öffnet sechs weitere Blütenfarben. Mit X legst du einen Kranz an.",
		_ when p.Border => "Gleiche Nachbarfelder verbinden sich. Lass eine Lücke zum Durchgehen.",
		_ when p.Powered => "Braucht Wasser. Verbinde die Anlage mit einer Quelle oder einem Brunnen.",
		_ when p.Seat => "R richtet den Sitz aus. Mit Tab hingehen und mit E hinsetzen.",
		_ when p.Rotates => "R dreht das Werkzeug   ·   Klick oder Enter setzt es auf die Insel",
		_ when p.Botanical => "In der Nähe von fließendem Wasser gedeihen die Pflanzen besonders gut.",
		_ => "Klick oder Enter pflanzt   ·   Ziehen bewegt die Kamera   ·   H für Tipps"
	};
}
