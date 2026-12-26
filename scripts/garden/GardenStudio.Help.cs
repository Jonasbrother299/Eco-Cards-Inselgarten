using Godot;
using static ForestUI;

internal partial class GardenStudio
{
	private Panel _help;
	private static readonly (string Name,string Topic,string Title)[] Chapters={
		("Shortcuts","Tasten","Gartenwerkzeuge"), ("WaterHelp","Wasser","Wasser im Garten"),
		("CourtHelp","Hof","Hof und Wochenmarkt"), ("EdgingHelp","Ränder","Beetränder und Gruppen"),
		("HarbourHelp","Ufer","Am Ufer"), ("VillageHelp","Dorf","Vom Garten ins Dorf")
	};
	private readonly Button[] _helpTabs=new Button[Chapters.Length];
	private readonly Control[] _helpSheets=new Control[Chapters.Length];
	private int _chapter;
	private Button _closeHelp, _helpNext;

	private void BuildHelp(Control frame)
	{
		_help=Panel(frame,40,36,1370,784,Ink,24,2);
		_help.Name="GardenHelp";
		_help.Hide();
	}

	private void HelpTabs()
	{
		for (int i=0;i<Chapters.Length;i++)
		{
			int id=i;
			var tab=Action(_help,"HelpTab"+id,Chapters[i].Topic,655+112*i,42,103,54,21,()=>HelpPage(id));
			tab.TooltipText=Chapters[i].Title+"   ·   "+(i+1);
			_helpTabs[i]=tab;
		}
		_helpNext=Action(_help,"HelpNext","",935,693,385,65,21,()=>HelpPage(_chapter+1));
		_closeHelp=Action(_help,"BackToMenu","Zurück   ·   Esc",52,693,267,65,23,ClosePage,true);
		Text(_help,"Klicke auf einen Tipp, um das Werkzeug zu wählen. Mit 1 bis 6 oder Bild auf und Bild ab blätterst du. I öffnet im Garten den Katalog.",345,678,562,92,19,Fog,wrap:true);
	}

	// Build just the requested topic. Keep its controls and focus
	// neighbours for subsequent visits to the same page.
	private Control Chapter(int id)
	{
		var (name,_,heading)=Chapters[id];
		var panel=Add(_help,new Control { Name=name, MouseFilter=Control.MouseFilterEnum.Ignore },0,0,1370,670);
		var display=Display;
		int size=51;
		while (size>34 && display.GetStringSize(heading,fontSize:size).X>584) size--;
		Text(panel,heading,51,24,590,93,size,Paper).AddThemeFontOverride("font",display);
		if (id==0) Keys(panel);
		else Tips(panel,id);
		return panel;
	}

	private static void Keys(Control shortcuts)
	{
		void Column(int x,string title,(string Keys,string Action)[] items)
		{
			Text(shortcuts,title,x,126,595,53,31,Gold,true);
			int y = 189;
			foreach (var (keys,description) in items)
			{
				Text(shortcuts,keys,x,y,244,48,21,Mint,true);
				Text(shortcuts,description,x+250,y,364,48,21,Paper,wrap:true);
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
			("R  /  C  /  A","Drehen / Farben / Mischbeet"),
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
	}

	private void Tips(Control page,int id)
	{
		void Tip(int column,int row,GardenTool tool,string title,string hint,GardenRim rim=0)
		{
			var name=rim==0?tool.ToString():"Rim"+rim;
			var panel=Action(page,"Example"+name,"",51+646*column,136+178*row,621,162,20,()=>FromTip(tool,rim));
			panel.TooltipText=(rim==0?GardenPiece.Name(tool):GardenEdging.Name(rim))+" als Werkzeug wählen";
			Add(panel,new TextureRect
			{
				Texture=rim==0 ? Art(tool) : _art.Tool(new(GardenTool.Erase,0,0,rim)), TextureFilter=CanvasItem.TextureFilterEnum.LinearWithMipmaps,
				StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,
				ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter=Control.MouseFilterEnum.Ignore
			},15,21,117,117);
			Text(panel,title,150,9,453,43,25,Gold,true);
			Text(panel,hint,150,53,446,95,21,Paper,wrap:true);
		}
		switch (id)
		{
			case 1:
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
				break;
			case 2:
				Tip(0,0,GardenTool.Gate,"Öffne den Hof",
					"Setze ein Tor in die Mauer. Drehe es mit R in Wegrichtung. Mit Tab spazierst du hindurch.");
				Tip(0,1,GardenTool.Pergola,"Folge dem Blütengang",
					"Verbinde eine Pergola mit dem Weg vom Steg. Der Rundflug O folgt mit 2 der längsten Route.");
				Tip(0,2,GardenTool.Parasol,"Mach eine Teepause",
					"Geh zum Tisch unter dem Schirm und setz dich mit E. Mit J, F und T wechselst du Jahreszeit, Licht und Wetter.");
				Tip(1,0,GardenTool.Market,"Fülle die drei Körbe",
					"Ein Marktstand zeigt die Ernte im Umkreis von drei Feldern. Die Pflanzen brauchen fließendes Wasser direkt neben sich.");
				Tip(1,1,GardenTool.Vine,"Liefere Obst und Gemüse",
					"Rebe, Apfel, Zitrone oder Beeren füllen den Obstkorb. Möhren, Tomate oder Kürbis liefern Gemüse.");
				Tip(1,2,GardenTool.Mint,"Pflanze frische Kräuter",
					"Minze oder ein Hochbeet am Wasser füllen den dritten Korb. K und ein Rechtsklick auf den Stand zeigen alle Lieferanten.");
				break;
			case 3:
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
				break;
			case 4:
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
				break;
			case 5:
				Tip(0,0,GardenTool.Plaza,"Pflastere den Dorfplatz",
					"Ziehe mit W und 8 eine Gasse. Das Pflaster verbindet sich mit den Eingängen. Drehe Häuser und Arkaden mit R.");
				Tip(0,1,GardenTool.Wheat,"Mahle das Korn",
					"Pflanze Weizen am Wasser. Setze eine Windmühle höchstens drei Felder weiter. Jede Lieferung reicht drei Felder weit.");
				Tip(0,2,GardenTool.Bakery,"Heize den Backofen an",
					"Die Windmühle liefert dem Backhaus Mehl. Stell ein Café in die Nähe der Bäckerei, dann gibt es dort Kuchen.");
				Tip(1,0,GardenTool.Bistro,"Bestelle am Bistrotisch",
					"Zitronen und Minze am Wasser liefern Limo und Tee. Das Café deckt Tische in der Nähe. Setz dich mit Tab und E.");
				Tip(1,1,GardenTool.FlowerCart,"Bringe Blüten auf den Markt",
					"Der Laden bindet bis zu drei bewässerte Blumensorten und beliefert die Wagen. Färbe die Beete, um die Sträuße zu ändern.");
				Tip(1,2,GardenTool.Cafe,"Verfolge die Lieferungen",
					"Drücke K und klicke mit rechts auf ein Geschäft. Gold zeigt seine Lieferanten, hellblau die Stationen davor.");
				break;
		}
	}

	private void FromTip(GardenTool tool,GardenRim rim)
	{
		_help.Hide();
		_page.Show();
		ClosePage();
		if (rim!=0) SelectRim(rim);
		else
		{
			if (tool==GardenTool.Pier) SelectPier(true);
			Choose(tool);
		}
		if (_field==null) Select(NextField(Vector2.Zero));
	}

	private bool HelpNavigation(Key key)
	{
		if (!_help.Visible) return false;
		if (key is Key.Pageup or Key.Pagedown) HelpPage(_chapter+(key==Key.Pageup?-1:1));
		else if (key is >=Key.Key1 and <=Key.Key6) HelpPage((int)key-(int)Key.Key1);
		else return false;
		_helpTabs[_chapter].GrabFocus();
		return true;
	}

	private void HelpPage(int page)
	{
		if (_helpNext==null) HelpTabs();
		_chapter=Mathf.PosMod(page,_helpTabs.Length);
		_helpSheets[_chapter]??=Chapter(_chapter);
		for(int i=0;i<_helpTabs.Length;i++)
		{
			if (_helpSheets[i]!=null) _helpSheets[i].Visible=i==_chapter;
			Style(_helpTabs[i],21,i==_chapter,true);
		}
		_helpNext.Text=Chapters[(_chapter+1)%Chapters.Length].Title;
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
