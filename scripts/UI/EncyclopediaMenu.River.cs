using Godot;
using static ForestUI;

public partial class EncyclopediaMenu
{
	private static readonly string[] RiverIndex = {
		"Mühlenjahr", "Vier Siegel", "Wasservorschau", "Inselgarten", "Mühlenwerkstatt", "Postkarten"
	};
	private Button _tryRill;

	private void RiverPage(string name)
	{
		switch (name)
		{
			case "Mühlenjahr":
				Describe(name,"Ein eigener Spielstand für 20 Tage",
					$"Sammle am Mühlbach {MillYear.Goal(false)} Kraft oder am Wildbach {MillYear.Goal(true)} Kraft. Halte den Wasservorrat bis zum letzten Abend über null. In den Speicher passen {MillYear.Capacity} Wasser.",
					"M öffnet die Mühle. Stelle das Wehr mit 1, 2 oder 3. Die letzte Wahl gilt auch an den folgenden Tagen.",cover:Chapter.Mill);
				break;
			case "Vier Siegel":
				Describe(name,"Ein Wimpel und 1 Kraft je Jahreszeit",
					"Frühling   ·   Pflanze Moos und eine Blume direkt neben einen Pilz.\n\nSommer   ·   Verbinde drei Blumen. Ein Dreieck zählt auch.",
					"Herbst   ·   Birke mit zwei Nachbarn.\nWinter   ·   Bepflanze den Weg zum Steg.\nEs zählen nur reife Pflanzen.", illustration:Seals);
				break;
			case "Wasservorschau":
				Describe(name,"B öffnet den Plan für fünf Tage",
					"Teste die ganze Hand. Wähle mit 1 bis 3 eine Karte und dann ein Feld. Wechsle zur nächsten Karte, um die erste am Platz zu lassen. Im Mühlenjahr testest du mit G auch das Wehr.",
					"Enter übernimmt den Plan. Esc verwirft ihn. In Waldpartien können Ausbreitung und Ereignisse die Werte noch ändern.", illustration:Weir);
				break;
			case "Inselgarten":
				Describe(name,"Drei Speicherplätze zum freien Bauen",
					"1 bis 4 wählen Pflanzen, 5 bis 9 die Einrichtung. Klicke zum Bauen. R dreht, der Spaten auf 0 entfernt. Umschalt und Ziehen bemalt mehrere Felder. Strg+Z nimmt einen Schritt zurück.",
					"Tab startet einen Spaziergang. Gehe mit WASD und drehe die Sicht mit den Pfeiltasten. E setzt dich auf eine Bank. F1 zeigt beim Bauen alle Tasten.",
					GD.Load<Texture2D>("res://assets/garden/Arbor.png"));
				break;
			case "Mühlenwerkstatt":
				Describe(name,"Im Gartenmenü oder am Steg",
					"Drehe die Rinnen mit Q und E, bis alle Platten Wasser führen und nichts ins Leere läuft. Zahnräder drehen sich paarweise in entgegengesetzte Richtungen. H gibt einen Tipp.",
					"Je zwei gelöste Rätsel bringen eine Vorlage. Hier im Lexikon kannst du eine Drehung ausprobieren. Dein Bestwert bleibt erhalten.",illustration:SampleRill);
				break;
			case "Postkarten":
				Describe(name,"Fotografieren, besichtigen, weiterbauen",
					"Öffne mit P die Kamera und wähle mit G „Mit Bauplan“. Enter speichert ein PNG. Auf einem Spaziergang merkt sich das Bild sogar deinen Aufnahmeort.",
					"Ziehe die PNG beim Bauen in den Garten. Besichtige die Insel in Ruhe. Erst „Entwurf übernehmen“ ändert deinen Garten.",illustration:Postcard);
				break;
		}
	}

	private void Seals()
	{
		for (int i=0;i<4;i++)
		{
			int y=34+i*119;
			var season = (Season)i;
			int end = MillYear.LastDay(season);
			var color = MillSymbol.Tone(season);
			MillSymbol.Put(_detail,(MillSymbol.Mark)i,color,36,y+11,76);
			Text(_detail,MillYear.Name(season),129,y,188,51,28,color,true);
			Text(_detail,$"Tag {end-MillYear.DaysPerSeason+1} bis {end}",129,y+47,185,42,22,Paper);
		}
	}

	private void Weir()
	{
		for (int i=0;i<3;i++)
		{
			int y=46+i*153;
			var gate = (Sluice)i;
			var color = i==0 ? Water : i==1 ? Mint : Gold;
			MillSymbol.Put(_detail,MillSymbol.Mark.Drop+i,color,32,y,66);
			Text(_detail,MillYear.Action(gate),112,y,197,57,28,color,true);
			string label = $"{MillYear.Water(gate):+0;−0} Wasser";
			if (i!=0) label+=i==1?"   ·   Wachstum":"   ·   +1 Kraft";
			Text(_detail,label,39,y+62,291,46,22,Paper);
		}
	}

	private void Postcard()
	{
		Add(_detail,new GardenChart { Plan = GardenIdeas.Make(1) },19,62,303,337);
		Text(_detail,"Abendrunde",19,412,303,56,28,Gold,true,center:true);
	}

	// A temporary puzzle exercises the same flow and animation as the real
	// workbench. There is deliberately no RillNotebook on this page.
	private void SampleRill()
	{
		var game = new RillPuzzle(0);
		var tiles = new RillTile[game.Size];
		var wood = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/rill_plate.gdshader") };
		const float radius = 43;
		var axis = new Control { Rotation = -Mathf.Pi/3, MouseFilter = MouseFilterEnum.Ignore };
		_detail.AddChild(axis);
		axis.Position = new(172,218);
		var center = RillTile.Point(game.Cells[^1])*.5f;
		for (int i=0;i<game.Size;i++)
		{
			var plate = tiles[i] = new RillTile { Size = Vector2.One*(radius*2.34f) };
			plate.Position = (RillTile.Point(game.Cells[i])-center)*radius-plate.Size*.5f;
			axis.AddChild(plate);
			plate.SetUp(game,i,radius,wood);
		}
		var (tile,step) = game.Hint();
		tiles[tile].Mark(1,0);
		void Try()
		{
			bool reset = game.Solved;
			if (reset) game.Reset();
			else game.Turn(tile,step);
			for (int i=0;i<game.Size;i++)
				tiles[i].Refresh(game,!reset && i==tile ? step : 0,game.Depth[tile],reset);
			tiles[tile].Mark(reset?1:0,0);
			_tryRill.Text = reset ? "Drehen   ·   E" : "Noch einmal   ·   E";
		}
		_tryRill = Action(_detail,"TryRill","Drehen   ·   E",44,427,254,64,22,Try,true);
	}
}
