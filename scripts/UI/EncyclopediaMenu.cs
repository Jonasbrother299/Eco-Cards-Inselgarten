using Godot;
using System.Collections.Generic;
using System.Linq;
using static ForestUI;

// Shared by the title screen and pause menu. Pull numbers from the same
// resources the turn resolver uses, including after balancing changes.
public partial class EncyclopediaMenu : Control
{
	[Signal] public delegate void ClosedEventHandler();

	private enum Section { Plants, Events, Animals, Rules, River }
	private readonly List<Button> _tabs = new();
	private readonly List<Button> _entries = new();
	private Control _book;
	private Control _detail;
	private int _selected = -1;
	private Button _close;
	private Section _section;

	public override void _Ready()
	{
		var sheet = Sheet(this, new(1440, 880));
		_book = Panel(sheet, 28, 27, 1384, 826, Ink, 26, 2);
		Text(_book, "Waldlexikon", 47, 29, 465, 80, 57, Paper).AddThemeFontOverride("font", Display);
		string[] titles = { "Pflanzen", "Wetter", "Tiere", "Regeln", "Am Fluss" };
		for (int i = 0; i < titles.Length; i++)
		{
			var section = (Section)i;
			_tabs.Add(Action(_book, section + "Button", titles[i], 503 + 169 * i, 42,
				158, 62, 24, () => Browse(section)));
		}
		Text(_book, "Links/rechts   Kategorie      Auf/ab   Eintrag      Esc   Schließen",
			49, 737, 917, 52, 22, Fog);
		_close = Action(_book, "BackButton", "Zurück", 1087, 726, 250, 67, 25, Close);
		Hide();
	}

	public void Open()
	{
		Show();
		Browse(_section);
	}

	public void Close()
	{
		Hide();
		EmitSignal(SignalName.Closed);
	}

	public override void _Input(InputEvent inputEvent)
	{
		if (!IsVisibleInTree() || inputEvent is not InputEventKey { Pressed: true, Echo: false } key)
			return;
		if (key.Keycode == Key.Escape)
			Close();
		else if (key.Keycode == Key.E && _tryRill != null)
			_tryRill.EmitSignal(BaseButton.SignalName.Pressed);
		else if (key.Keycode is Key.Left or Key.Right)
		{
			int jump = key.Keycode == Key.Right ? 1 : -1;
			Browse((Section)(((int)_section + jump + _tabs.Count) % _tabs.Count));
		}
		else if (key.Keycode is Key.Down or Key.Up && _entries.Count > 0)
		{
			int jump = key.Keycode == Key.Down ? 1 : -1;
			_entries[(_selected + jump + _entries.Count) % _entries.Count].GrabFocus();
		}
		else
			return;
		GetViewport().SetInputAsHandled();
	}

	private void Browse(Section section)
	{
		_section = section;
		_selected = -1;
		foreach (var entry in _entries)
		{
			_book.RemoveChild(entry);
			entry.QueueFree();
		}
		_entries.Clear();
		for (int i = 0; i < _tabs.Count; i++)
			Style(_tabs[i], 24, i == (int)section);
		switch (section)
		{
			case Section.Plants:
				foreach (var plant in PlantDatabase.GetAll().OrderBy(p => p.Type))
					Entry(plant.DisplayName, () => Plant(plant));
				break;
			case Section.Events:
				foreach (var weather in EventDatabase.GetAll().OrderBy(e => e.Type))
					Entry(weather.DisplayName, () => Weather(weather));
				break;
			case Section.Animals:
				foreach (var habitat in Habitat.Chapters)
					Entry(habitat.Animal, () => AnimalPage(habitat));
				break;
			case Section.River:
				foreach (string name in RiverIndex)
					Entry(name, () => RiverPage(name));
				break;
			case Section.Rules:
				foreach (var title in new[] { "Die erste Partie", "Tageswechsel", "Waldchronik", "Saatguttausch", "Bedienung", "Spielstand" })
					Entry(title, () => Rules(title));
				break;
		}
		(_entries.FirstOrDefault() ?? _close).GrabFocus();
	}

	private void Entry(string name, System.Action show)
	{
		int i = _entries.Count;
		void Select()
		{
			if (_selected == i)
				return;
			if (_selected >= 0)
				Style(_entries[_selected], 26);
			_selected = i;
			Style(_entries[i], 26, true);
			_tryRill = null;
			_detail?.QueueFree();
			_detail = Panel(_book, 399, 147, 939, 538, Spruce, 20, 1);
			show();
		}
		Button button = Action(_book, $"Entry{i}", name, 47, 147 + i * 92, 317, 76, 26, Select);
		button.FocusEntered += Select;
		_entries.Add(button);
	}

	private void Describe(string name, string subtitle, string facts, string tip, Texture2D image = null,
		Chapter cover = Chapter.Classic, System.Action illustration = null)
	{
		if (illustration != null)
			illustration();
		else if (image == null)
			Cover(_detail, cover, 19, 19, 304, 500);
		else
			Add(_detail, new TextureRect
			{
				Texture = image, MouseFilter = MouseFilterEnum.Ignore,
				TextureFilter = TextureFilterEnum.LinearWithMipmaps,
				ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
				StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered
			}, 19, 19, 304, 500);
		Text(_detail, name, 361, 25, 551, 67, 41, Gold, true);
		Text(_detail, subtitle, 361, 98, 551, 53, 23, Mint, true, true);
		Text(_detail, facts, 361, 160, 543, 193, 23, Paper, wrap: true).VerticalAlignment = VerticalAlignment.Top;
		Add(_detail, new ColorRect { Color = new("7c9f82"), MouseFilter = MouseFilterEnum.Ignore },
			361, 364, 532, 2);
		Text(_detail, tip, 361, 380, 542, 132, 22, Fog, wrap: true);
	}

	private void Plant(PlantDefinition plant)
	{
		if (plant.Type == PlantType.Oak)
		{
			var rules = GameConfig.LoadDefault();
			Describe("Die alte Eiche", "Mittelpunkt der Insel",
				$"Im klassischen Spiel startest du mit {rules.StartingWater} Wasser. Bei {rules.WinWaterLimit} gewinnst du. Fällt der Vorrat auf {rules.LoseWaterLimit}, verdorrt die Eiche. Die Waldchronik hat eigene Ziele.",
				"Die Eiche braucht selbst kein Wasser. Ihr Schatten schafft von Anfang an Platz für Moos und Pilze.");
			return;
		}

		string light = string.Join(" oder ", plant.AllowedLightLevels.Select(level => level switch
		{
			LightLevel.Sun => "Sonne",
			LightLevel.PartialShade => "Halbschatten",
			_ => "Schatten"
		}));
		string extra = plant.EventDeathResistancePerGrowthStage > 0
			? $"\nWiderstand je Stufe    +{plant.EventDeathResistancePerGrowthStage}" : "";
		string effect = plant.Type switch
		{
			PlantType.Moss => "Moos gewinnt mehr Wasser, als es verbraucht. Ein reifer Pilz daneben erhöht den Ertrag zusätzlich.",
			PlantType.Birch => "Reife Birken spenden Schatten. Ihre Samen überspringen ein Feld und brauchen Abstand zu anderen Bäumen.",
			PlantType.Mushroom => $"Ein reifer Pilz erhöht den Ertrag reifer Nachbarn um {plant.AdjacentWaterProductionBonus} Wasser. Bäume sind ausgenommen. Der Bonus gilt nur einmal pro Pflanze.",
			_ => "Eine reife Blume macht die Ausbreitung ihrer Nachbarn wahrscheinlicher. Andere Blumen profitieren davon nicht."
		};
		Describe(plant.DisplayName, light,
			$"Reife nach    {plant.GrowthRounds} Tagen\nVerbrauch pro Tag    −{plant.WaterConsumption} Wasser\nErtrag ab Reife    +{plant.WaterProduction} Wasser\n" +
			$"Bilanz ab Reife    {plant.WaterProduction - plant.WaterConsumption:+0;−0;±0} Wasser\nAusbreitung    {Chance(plant.SpreadChanceDenominator)}{extra}",
			effect, plant.CardImage);
	}

	private static string Chance(int n) => n > 0 ? $"1 zu {n}" : "Keine";

	private void Weather(EventDefinition weather)
	{
		string icon = weather.Type switch
		{
			GameEventType.Rain => "Regen-Original",
			GameEventType.HeavyRain => "Unwetter2-Vektor",
			GameEventType.Drought => "Dürre-Vektor",
			GameEventType.HeatDay => "Hitzetag-Vektor",
			GameEventType.Wind => "Wind-Vektor",
			_ => "Schädlinge-Vektor"
		};
		string length = weather.DurationRounds == 1 ? "1 Tag" : $"{weather.DurationRounds} Tage";
		string tip = weather.Type switch
		{
			GameEventType.Rain => "Jetzt ist ein guter Zeitpunkt für eine durstige Jungpflanze. Prüfe, wie viel Wasser dir nach dem Regen bleibt.",
			GameEventType.Drought or GameEventType.HeatDay => "Halte Karten zurück, wenn das Wasser knapp ist. Mit Tab siehst du die Rechnung für morgen.",
			GameEventType.Wind => "Lass passende Nachbarfelder frei. Neue Pflanzen aus Samen kosten dich keine Handkarte.",
			_ => $"Grundrisiko für Jungpflanzen    {Chance(weather.SeedlingDeathChanceDenominator)}\nFür gefährdete reife Pflanzen    {Chance(weather.MatureDeathChanceDenominator)}\nDie alte Eiche bleibt verschont."
		};
		Describe(weather.DisplayName, $"{length}   ·   {weather.WaterModifierPerRound:+0;−0;±0} Wasser pro Tag",
			weather.Description, tip, GD.Load<Texture2D>($"res://assets/wetter_Icons/{icon}.svg"));
	}

	private void AnimalPage(Habitat habitat)
	{
		int best = ForestRecords.Best(new(habitat.Id));
		string record = best > 0 ? $"Dein Rekord im Kapitel liegt bei {best} Tagen." :
			"Beide Ziele müssen am Ende eines Tages erfüllt sein.";
		Describe(habitat.Animal, $"{habitat.Title}   ·   Ziel {habitat.TargetWater} Wasser",
			$"{habitat.Story}\n\n{habitat.Goal}. Nur ausgewachsene Pflanzen zählen.",
			$"{habitat.Tip} {record}", cover: habitat.Id);
	}

	private void Rules(string name)
	{
		var (heading, text, tip) = name switch
		{
			"Die erste Partie" => ("Den Vorrat der Eiche füllen",
				"Pflanze Moos im Halbschatten der Eiche. Setze einen Pilz auf ein Nachbarfeld. Warte, bis beide reif sind. Zusammen liefern sie mehr Wasser.",
				"Du musst keine Karte spielen. Ab dem zweiten Tag kannst du deine übrige Hand abwerfen. Neue Karten kommen am nächsten Morgen."),
			"Tageswechsel" => ("Wasser vor Wachstum",
				"Zuerst werden Ertrag, Verbrauch und Wetter verrechnet. Dann breiten sich reife Pflanzen aus, Jungpflanzen wachsen und Ereignisse wirken auf den Wald.",
				"Erst am Tagesende zählt der Lebensraum. Ist ein Tier eingezogen, bleibt es auch dann, wenn später Pflanzen absterben."),
			"Waldchronik" => ("Zwei Ziele pro Kapitel",
				"Schaffe einen Lebensraum und fülle den Vorrat. Goldene Sterne markieren passende Nachbarn. Mit V besuchst du dein Tier. Im Tagebuch wartet einmal pro Partie Morgentau.",
				"Beim Tageswald bestimmen das UTC-Datum und deine Züge die Zufallsfolge. Du kannst dieselbe Aufgabe mehrfach versuchen."),
			"Saatguttausch" => ("Den richtigen Samen finden",
				$"In der Waldchronik und im Tageswald kannst du ab Tag {TurnManager.TradeInterval} mit T eine Handkarte tauschen. Wähle die Karte, die du abgeben willst, und dann die gewünschte Pflanze.",
				$"Der Tausch kostet sofort {TurnManager.TradeCost} Wasser. Ein Tropfen muss übrig bleiben. Danach wartest du {TurnManager.TradeInterval} Tage. Strg+Z nimmt nur Pflanzungen zurück."),
			"Bedienung" => ("Per Maus oder Tastatur",
				"Eine Karte ziehen oder nacheinander Karte und Feld anklicken. Mit 1–3, Pfeiltasten und Enter spielst du per Tastatur. Esc oder Rechtsklick bricht ab. Strg+Z holt die letzte Karte zurück.",
				"Tab öffnet das Tagebuch, L die Lichtkarte. Die Leertaste beendet den Tag oder kürzt die Nacht ab. Rechts ziehen dreht die Kamera. Pos1 zeigt die Insel."),
			_ => ("Automatisch sichern",
				"Nach einem Zug speichert das Spiel deine laufende Partie. Im Hauptmenü setzt du sie fort. Beginnst du ein neues Spiel, kannst du den bisherigen Stand ersetzen.",
				"Das Tutorial ist eine eigene Übung. Deine Partie bleibt dabei gespeichert. Erfolge und Bestzeiten bleiben beim Neustart erhalten.")
		};
		Describe(name, heading, text, tip);
	}
}
