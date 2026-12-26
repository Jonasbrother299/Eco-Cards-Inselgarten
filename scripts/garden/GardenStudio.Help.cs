using Godot;
using static ForestUI;

internal partial class GardenStudio
{
	private Panel _help;
	private Control _keys, _waterHelp, _courtHelp, _edgingHelp, _harbourHelp;
	private Button _closeHelp, _helpNext;

	private void BuildHelp(Control frame)
	{
		_help = Panel(frame,40,36,1370,784,Ink,24,2);
		_help.Name = "GardenHelp";
		_help.Hide();
		_keys = Add(_help,new Control { Name="Shortcuts", MouseFilter=Control.MouseFilterEnum.Ignore },0,0,1370,670);
		Text(_keys,"Gartenwerkzeuge",51,24,1110,93,55,Paper).AddThemeFontOverride("font",Display);
		void Column(int x,string title,(string Keys,string Action)[] items)
		{
			Text(_keys,title,x,126,595,53,31,Gold,true);
			int y = 189;
			foreach (var (keys,description) in items)
			{
				Text(_keys,keys,x,y,244,48,21,Mint,true);
				Text(_keys,description,x+250,y,364,48,21,Paper,wrap:true);
				y+=53;
			}
		}
		Column(52,"Bauen",new[]
		{
			("Q / E   ·   1 bis 9", "Gruppe und Werkzeug wählen"),
			("Klick oder Enter", "Setzen oder ersetzen"),
			("Umschalt + Ziehen", "Malen, mit Esc abbrechen"),
			("Strg + Klick","Objekt, Farbe und Winkel holen"),
			("M  /  D","Versetzen / Gruppe kopieren"),
			("X","Einzeln, Spiegel, Dreier, Kranz"),
			("R  /  C","Drehen / Farbkasten öffnen"),
			("Entf  /  0","Entfernen  /  Spaten wählen"),
			("Strg + Z  /  Strg + Y","Rückgängig  /  Wiederholen")
		});
		Column(710,"Ansicht",new[]
		{
			("B  /  W  /  L  /  K","Plan, Bauplaner, Wege, Wasser"),
			("Pfeile, Rechtsklick","Im Plan ein Feld wählen"),
			("Ziehen links / rechts","Verschieben / drehen"),
			("Mausrad","Ein- und auszoomen"),
			("Leertaste  /  Pos1","Nahansicht / Übersicht"),
			("J  /  F  /  G","Jahreszeit, Licht, Mühlrad"),
			("T  /  V","Wetter / Bewegung anhalten"),
			("P  /  H  /  N","Postkarte, Tipps, Gartenalbum"),
			("Tab  /  E  /  O","Spazieren / benutzen / Rundflug")
		});
		_waterHelp = Add(_help,new Control { Name="WaterHelp", MouseFilter=Control.MouseFilterEnum.Ignore },0,0,1370,670);
		Text(_waterHelp,"Wasser und Verbindungen",51,24,1180,93,51,Paper).AddThemeFontOverride("font",Display);
		var page=_waterHelp;
		void Tip(int column,int row,GardenTool tool,string title,string hint,GardenRim rim=0)
		{
			var panel=Panel(page,51+646*column,136+178*row,621,162,Spruce,16);
			Add(panel,new TextureRect
			{
				Texture=rim==0 ? Art(tool) : _art.Tool(new(GardenTool.Erase,0,0,rim)), TextureFilter=CanvasItem.TextureFilterEnum.LinearWithMipmaps,
				StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,
				ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter=Control.MouseFilterEnum.Ignore
			},15,21,117,117);
			Text(panel,title,150,9,453,43,25,Gold,true);
			Text(panel,hint,150,53,446,95,21,Paper,wrap:true);
		}
		Tip(0,0,GardenTool.Spring,"Starte an der Quelle",
			"Ziehe einen Bach von der Quelle oder vom Brunnen aus. Die Pfeile im Wasserplan K zeigen die Strömung.");
		Tip(0,1,GardenTool.Waterwheel,"Bringe das Rad zum Laufen",
			"Verbinde Wasserrad, Fontäne oder Kippbrunnen mit dem Bach. Teiche und Seerosen leiten das Wasser weiter.");
		Tip(0,2,GardenTool.Strawberry,"Pflanze am Ufer",
			"Die sechs Nachbarfelder eines fließenden Gewässers sind bewässert. Auch auf trockener Erde bleibt dein Garten erhalten.");
		Tip(1,0,GardenTool.Footbridge,"Überquere den Bach",
			"Drehe die Brücke mit R, bis ihre Enden zum Weg zeigen. L markiert im Gartenplan alle Wege vom Steg aus.");
		Tip(1,1,GardenTool.Garland,"Spanne eine Lichterkette",
			"Setze zwei Pfosten oder einen Pfosten und eine Laterne nebeneinander. Mit F schaltest du das Abendlicht ein.");
		Tip(1,2,GardenTool.Hedge,"Fasse ein Beet ein",
			"Benachbarte Hecken wachsen zusammen. Das klappt auch mit Zaunpfählen. Lass eine Lücke für deinen Spaziergang.");
		page=_courtHelp=Add(_help,new Control { Name="CourtHelp", MouseFilter=Control.MouseFilterEnum.Ignore },0,0,1370,670);
		Text(page,"Hof und Wochenmarkt",51,24,1180,93,51,Paper).AddThemeFontOverride("font",Display);
		Tip(0,0,GardenTool.Gate,"Öffne den Hof",
			"Setze ein Tor in die Mauer. Drehe es mit R in Wegrichtung. Mit Tab spazierst du hindurch.");
		Tip(0,1,GardenTool.Pergola,"Folge dem Blütengang",
			"Verbinde eine Pergola mit dem Weg vom Steg. Der Rundflug O folgt mit 2 der längsten Route.");
		Tip(0,2,GardenTool.Parasol,"Mach eine Teepause",
			"Geh zum Tisch unter dem Schirm und setz dich mit E. Mit J, F und T wechselst du Jahreszeit, Licht und Wetter.");
		Tip(1,0,GardenTool.Market,"Fülle die drei Körbe",
			"Ein Marktstand zeigt die Ernte im Umkreis von drei Feldern. Die Pflanzen brauchen fließendes Wasser direkt neben sich.");
		Tip(1,1,GardenTool.Vine,"Liefere Obst und Gemüse",
			"Rebe, Apfelbaum oder Beeren füllen den Obstkorb. Für den Gemüsekorb pflanzt du Tomate oder Kürbis.");
		Tip(1,2,GardenTool.Raised,"Ziehe Kräuter im Hochbeet",
			"Ein bewässertes Hochbeet füllt den dritten Korb. Wähle im Wasserplan K den Stand mit rechts, um seine Lieferanten zu sehen.");
		page=_edgingHelp=Add(_help,new Control { Name="EdgingHelp", MouseFilter=Control.MouseFilterEnum.Ignore },0,0,1370,670);
		Text(page,"Beetränder und Gruppen",51,24,1180,93,51,Paper).AddThemeFontOverride("font",Display);
		Tip(0,0,default,"Pflanze bis ans Fenster",
			"U öffnet die Ränder. Wähle 1 bis 5 und klicke auf ein Gartenhaus. Am Boden wächst ein Saum, am Fenster blühen Kästen.",GardenRim.Crocus);
		Tip(0,1,default,"Ziehe einen Flechtzaun",
			"Halte Umschalt und ziehe über mehrere Felder. Gleiche Ränder verbinden sich. Wege und Wasserläufe bleiben offen.",GardenRim.Wicker);
		Tip(0,2,default,"Ändere nur den Rand",
			"Strg + Klick übernimmt den Rand. Mit Entf entfernst du ihn. Die Mitte bleibt dabei erhalten. Probiere am Abend Windlichter aus.",GardenRim.Light);
		Tip(1,0,GardenTool.Cottage,"Kopiere eine Gruppe",
			"D öffnet den Gruppenplan. Wähle mit Q einen Ring oder mit E zwei. C kopiert alle belegten Felder samt Rand.");
		Tip(1,1,GardenTool.Gate,"Drehe die Gruppe",
			"R dreht, X spiegelt. Die Leertaste erlaubt das Ersetzen belegter Felder. Wähle ein Ziel und setze die Gruppe mit Enter.");
		Tip(1,2,GardenTool.Rose,"Behalte deine Lieblingsbeete",
			"Umschalt + 1 bis 3 speichert deine Gruppe für alle drei Gärten. Hole sie im Gruppenplan mit 1 bis 3 wieder hervor.");
		page=_harbourHelp=Add(_help,new Control { Name="HarbourHelp", MouseFilter=Control.MouseFilterEnum.Ignore },0,0,1370,670);
		Text(page,"Am Ufer",51,24,1180,93,51,Paper).AddThemeFontOverride("font",Display);
		Tip(0,0,GardenTool.Lotus,"Lass den Teich wachsen",
			"Setze Schwertlilien, Lotus und Dotterblumen nebeneinander. Sie teilen sich das Wasser. Mit F schließt der Lotus seine Blüten.");
		Tip(0,1,GardenTool.Windtower,"Setze die Segel",
			"Die Windmühle passt auch mitten in den Garten. R dreht das Gebäude, mit C färbst du die Flügel.");
		Tip(0,2,GardenTool.Pier,"Baue eine Klappbrücke",
			"Wähle den Steg, drücke R und baue am türkis markierten Ufer. Geh mit Tab zur Brücke. Für Ruderboote klappt sie hoch.");
		Tip(1,0,GardenTool.Seabench,"Nimm am Wasser Platz",
			"Zeige auf die Seebank und drücke Tab. Geh mit W ein Stück vor und setz dich mit E. Mit P hältst du die Aussicht fest.");
		Tip(1,1,GardenTool.Skiff,"Lege einen Hafen an",
			"Gehe mit Tab zum Boot oder Bootshaus und lege mit E ab. 1 und 2 wechseln die Ansicht. Die Leertaste hält die Fahrt an.");
		Tip(1,2,GardenTool.Beacon,"Steig auf den Leuchtturm",
			"Gehe mit Tab zum Turm und drücke E für die Aussicht. F schaltet das Leuchtfeuer ein. P hält den Ausblick fest.");
		_helpNext = Action(_help,"HelpNext","",935,693,385,65,21,() => HelpPage(_keys.Visible?1:_waterHelp.Visible?2:_courtHelp.Visible?3:_edgingHelp.Visible?4:0));
		_closeHelp = Action(_help,"BackToMenu","Zurück   ·   Esc",52,693,267,65,23,ClosePage,true);
		Text(_help,"I öffnet den Katalog. Strg+1 bis 9 merkt dort ein Werkzeug und wählt es im Garten aus. Strg+V holt die letzte Gruppe.",345,678,562,92,19,Fog,wrap:true);
	}

	private void HelpPage(int page)
	{
		_waterHelp.Visible=page==1;
		_courtHelp.Visible=page==2;
		_edgingHelp.Visible=page==3;
		_harbourHelp.Visible=page==4;
		_keys.Visible=page==0;
		_helpNext.Text=page switch { 0=>"Wasser und Verbindungen", 1=>"Hof und Wochenmarkt", 2=>"Beetränder und Gruppen", 3=>"Am Ufer", _=>"Tasten und Steuerung" };
	}

	private void Help()
	{
		if (!_menu.Visible) Menu();
		_page.Hide();
		HelpPage(0);
		_help.Show();
		_closeHelp.GrabFocus();
	}
}
