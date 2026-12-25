using Godot;
using System;
using System.Linq;
using static ForestUI;

// Short, independent challenges accessible even if a normal game is in progress.
// Only solved puzzle IDs are saved. The main save slot is never touched here.
public partial class PuzzleBook : Control
{
	private const string Records = "user://waldraetsel.cfg";
	private readonly Button[] _tabs = new Button[GrovePuzzle.All.Length];
	private readonly Button[] _hand = new Button[3];
	private readonly Label[] _goals = new Label[4];
	private readonly Label[] _values = new Label[4];
	private readonly bool[] _solved = new bool[GrovePuzzle.All.Length];
	private Label _progress;
	private Label _explanation;
	private Panel _reward;
	private Label _lesson;
	private Tween _arrival;
	private Label _title;
	private Label _instruction;
	private Label _message;
	private Label _field;
	private Button _undo;
	private Button _hint;
	private Button _next;
	private LightMap _map;
	private PuzzleBoard _puzzle;
	private int _level;
	private int _slot;
	private bool _showHint;
	private bool _failed;
	public event Action Closed;

	public override void _Ready()
	{
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		MouseFilter = MouseFilterEnum.Stop;
		var sheet = Sheet(this, new(1440, 870));
		var book = Panel(sheet, 28, 26, 1384, 818, Ink, 30, 2);
		Text(book, "Waldrätsel", 39, 21, 324, 88, 51, Paper).AddThemeFontOverride("font", Display);
		for (int i = 0; i < _tabs.Length; i++)
		{
			int level = i;
			var tab = Action(book, $"Puzzle{i + 1}", (i + 1).ToString(), 373 + 82 * i, 37,
				72, 58, 24, () => Start(level));
			tab.TooltipText = GrovePuzzle.All[i].Title;
			tab.TextureFilter = TextureFilterEnum.LinearWithMipmaps;
			tab.ExpandIcon = true;
			_tabs[i] = tab;
		}
		_progress = Text(book, "", 1110, 32, 232, 64, 23, Mint, true);
		_progress.HorizontalAlignment = HorizontalAlignment.Right;

		var clearing = Panel(book, 38, 124, 649, 568, Spruce, 18);
		_map = Add(clearing, new LightMap { Name = "PuzzleMap" }, 18, 8, 613, 494);
		_map.Selected += Describe;
		_map.Activated += Plant;
		_map.Legal = field => _puzzle.CanPlant(_slot, field);
		_field = Text(clearing, "", 15, 501, 619, 53, 22, Paper, true, center: true);

		var page = Panel(book, 709, 124, 637, 568, Spruce, 18);
		_title = Text(page, "", 28, 10, 585, 63, 37, Gold, true);
		_instruction = Text(page, "", 28, 77, 585, 40, 21, Paper);
		for (int i = 0; i < _goals.Length; i++)
		{
			_goals[i] = Text(page, "", 28, 136 + 39 * i, 395, 36, 22, Paper);
			_values[i] = Text(page, "", 423, 136 + 39 * i, 182, 36, 23, Water, true);
			_values[i].HorizontalAlignment = HorizontalAlignment.Right;
		}
		_explanation = Text(page, "", 28, 217, 582, 78, 20, Fog, wrap: true);
		_reward = Panel(page, 29, 310, 579, 130, Ink, 16, 1);
		Add(_reward, new TextureRect
		{
			Texture = Icon(PlantType.None), TextureFilter = TextureFilterEnum.LinearWithMipmaps,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = MouseFilterEnum.Ignore
		}, 12, 9, 112, 112);
		Text(_reward, "Goldene Eichel", 138, 5, 429, 43, 26, Gold, true);
		_lesson = Text(_reward, "", 138, 45, 416, 74, 20, Paper, wrap: true);
		_reward.Hide();
		for (int i = 0; i < _hand.Length; i++)
		{
			int slot = i;
			var card = Action(page, $"Seed{i + 1}", "", 29 + i * 198, 310, 181, 130, 21, () => Pick(slot));
			card.TextureFilter = TextureFilterEnum.LinearWithMipmaps;
			card.VerticalIconAlignment = VerticalAlignment.Top;
			card.IconAlignment = HorizontalAlignment.Center;
			card.ExpandIcon = true;
			card.AddThemeConstantOverride("icon_max_width", 76);
			card.AddThemeConstantOverride("v_separation", 5);
			_hand[i] = card;
		}
		_message = Text(page, "", 28, 448, 583, 110, 21, Fog, wrap: true);

		Action(book, "BackToBook", "Zurück", 38, 719, 189, 67, 25, Close);
		_undo = Action(book, "PuzzleUndo", "Rückgängig   ·   Strg+Z", 249, 719, 309, 67, 22, Undo);
		Action(book, "PuzzleReset", "Neustart   ·   R", 580, 719, 232, 67, 22, () => Start(_level));
		_hint = Action(book, "PuzzleHint", "Tipp   ·   H", 834, 719, 192, 67, 22, ToggleHint);
		_next = Action(book, "PuzzleNext", "Weiter", 1048, 719, 298, 67, 24, Next);
		Hide();
	}

	public void Open()
	{
		using var file = new ConfigFile();
		if (file.Load(Records) == Error.Ok)
			for (int i = 0; i < _solved.Length; i++)
				_solved[i] = file.GetValue("solved", GrovePuzzle.All[i].Id, false).AsBool();
		Show();
		Start(Math.Max(0, Array.IndexOf(_solved, false)));
	}

	private void Start(int level)
	{
		_level = level;
		_puzzle = new PuzzleBoard(GrovePuzzle.All[level]);
		_slot = 0;
		_showHint = false;
		_failed = false;
		_map.Populate(_puzzle.Board);
		_title.Text = _puzzle.Level.Title;
		for (int i = 0; i < _hand.Length; i++)
		{
			_hand[i].Visible = i < _puzzle.Level.Hand.Length;
			if (!_hand[i].Visible)
				continue;
			var plant = _puzzle.Level.Hand[i];
			_hand[i].Icon = Icon(plant);
			_hand[i].Text = $"{i + 1}   {PlantDatabase.Get(plant).DisplayName}";
		}
		UpdateTabs();
		Refresh();
	}

	private void UpdateTabs()
	{
		for (int i = 0; i < _tabs.Length; i++)
		{
			_tabs[i].Icon = _solved[i] ? Icon(PlantType.None) : null;
			Style(_tabs[i], 24, i == _level);
			_tabs[i].IconAlignment = HorizontalAlignment.Right;
			_tabs[i].AddThemeConstantOverride("icon_max_width", 29);
		}
		_progress.Text = $"{_solved.Count(x => x)} von {_solved.Length} gelöst";
	}

	private void Record()
	{
		if (_solved[_level])
			return;
		using var file = new ConfigFile();
		var status = file.Load(Records);
		if (status is Error.Ok or Error.FileNotFound)
		{
			file.SetValue("solved", _puzzle.Level.Id, true);
			status = file.Save(Records);
		}
		_failed = status != Error.Ok;
		_solved[_level] = !_failed;
		UpdateTabs();
	}

	private void Refresh()
	{
		var level = _puzzle.Level;
		bool won = _puzzle.Solved;
		_map.Path = _puzzle.Path;
		_instruction.Text = won ? "Gelöst! Alle Ziele sind erreicht." :
			_puzzle.Path != null ? "Pflanze alle Karten und verbinde Eiche und Brücke." :
			"Pflanze alle Karten. Sie sind sofort ausgewachsen.";
		_instruction.AddThemeColorOverride("font_color", won ? Mint : Paper);

		int row = 0;
		Goal("Wasser pro Tag", _puzzle.NetWater, level.Water, true);
		Goal("Moos neben Pilz", _puzzle.Fox, level.Fox);
		Goal("Blume neben anderer Art", _puzzle.Butterfly, level.Butterfly);
		Goal("Birke neben Moos", _puzzle.Owl, level.Owl);
		if (_puzzle.Path is { } path)
			Goal("Lichterpfad zur Brücke", path.Ready, path.Steps.Count - 1);
		_explanation.Text = row == 2 ? level.Id switch
		{
			"nest" => "Ein reifes Moos gewinnt netto ein Wasser pro Tag. Ein Pilz neben dem Moos verdoppelt diesen Gewinn.",
			"nectar" => "Eine Blume verbraucht so viel Wasser, wie sie erzeugt. Ein Pilz neben ihr erhöht den Ertrag um eins.",
			_ => "Eine Birke braucht täglich drei Wasser. Für beide Birken muss genug Moos im Halbschatten wachsen."
		} : "";
		for (; row < _goals.Length; row++)
			_goals[row].Text = _values[row].Text = "";

		void Goal(string text, int count, int target, bool water = false)
		{
			if (target == 0)
				return;
			_goals[row].Text = text;
			_values[row].Text = water ? $"{count:+0;−0;±0}  /  +{target}" : $"{count}  /  {target}";
			_values[row].AddThemeColorOverride("font_color", count >= target ? Mint : _puzzle.AllPlanted ? Danger : Gold);
			row++;
		}

		if (won && !_reward.Visible)
		{
			_lesson.Text = level.Id switch
			{
				"nest" => "Ein einziger Pilz versorgt beide Moospolster.",
				"nectar" => "Der Pilz macht alle drei Blumen zu Wasserquellen.",
				"bridge" => "Ein gemeinsamer Nachbar versorgt beide Birken.",
				"shade" => "Der Schatten einer Birke öffnet neue Plätze für Pilze.",
				"pair" => "Benachbarte Pilze stärken sich gegenseitig.",
				"bank" => "Reife Blumen können auch in der Sonne einen Lichterpfad schließen.",
				"lanterns" => "Der Schatten einer Birke reicht bis auf die Nachbarfelder am Ufer.",
				"bend" => "Der Umweg verbindet die beiden Birken. So erreicht der Lichterpfad den Steg.",
				_ => "Dein kleiner Wald bietet allen drei Tieren ein Zuhause."
			};
			_arrival?.Kill();
			_reward.Modulate = new Color(1, 1, 1, 0);
			_arrival = CreateTween();
			_arrival.TweenProperty(_reward, "modulate:a", 1, .18f);
		}
		_reward.Visible = won;
		for (int i = 0; i < _hand.Length; i++)
		{
			_hand[i].Visible = !won && i < level.Hand.Length;
			_hand[i].Disabled = !_puzzle.Available(i);
			Style(_hand[i], 21, i == _slot);
			_hand[i].Modulate = _hand[i].Disabled ? new Color(1, 1, 1, .78f) : Colors.White;
		}
		_undo.Disabled = !_puzzle.CanUndo;
		_hint.Disabled = won;
		_hint.Text = _showHint ? "Bedienung" : "Tipp   ·   H";
		_next.Text = _level == _tabs.Length - 1 ? "Zur Chronik" : won ? "Nächstes Rätsel" : "Überspringen";
		Style(_next, 24, won);
		_message.Text = won
			? _failed ? "Fortschritt konnte nicht gespeichert werden." :
			_solved.All(x => x) ? "Neun goldene Eicheln! Du hast alle Waldrätsel gelöst." :
				_level == _tabs.Length - 1 ? "Die Zahlen oben führen dich zu den übrigen Aufgaben." :
				"Mit Enter geht es weiter. Über die Zahlen oben kannst du jedes Rätsel erneut spielen."
			: _showHint ? level.Hint : _puzzle.AllPlanted
				? "Noch fehlt etwas. Nimm die letzte Karte zurück und versuche einen anderen Platz."
				: _puzzle.Path != null
				? $"Die Punkte zeigen einen möglichen Weg. Auch Umwege zählen. Wähle mit 1–{level.Hand.Length} eine Karte und pflanze per Klick oder Enter."
				: "Klicke auf ein hell umrandetes Feld. Die Zifferntasten wählen die Karte, die Pfeile den Platz. Enter pflanzt.";
		_message.AddThemeColorOverride("font_color", _failed ? Danger : won || _showHint ? Gold : Fog);
		_map.QueueRedraw();
		Describe(_map.Current);
	}

	private void Describe(HexTileData cell)
	{
		string light = cell.LightLevel switch
		{
			LightLevel.Sun => "Sonne",
			LightLevel.PartialShade => "Halbschatten",
			_ => "Schatten"
		};
		_field.Text = cell.IsOccupied ? $"{cell.Plant.Definition.DisplayName}   ·   {light}" :
			_puzzle.AllPlanted ? light : _puzzle.CanPlant(_slot, cell)
				? $"{PlantDatabase.Get(_puzzle.Level.Hand[_slot]).DisplayName} pflanzen   ·   {light}"
				: $"{light}   ·   Ungeeigneter Platz";
	}

	private void Pick(int slot)
	{
		if (!_puzzle.Available(slot))
			return;
		_slot = slot;
		Refresh();
	}

	private void Plant(HexTileData field)
	{
		if (!_puzzle.Plant(_slot, field))
		{
			if (!_puzzle.AllPlanted)
				_field.Text = field.IsOccupied ? "Hier wächst schon eine Pflanze." : "Moos und Pilze brauchen Schatten.";
			return;
		}
		_slot = Enumerable.Range(0, _hand.Length).FirstOrDefault(_puzzle.Available, -1);
		if (_puzzle.Solved)
		{
			Record();
			_showHint = false;
		}
		Refresh();
	}

	private void Undo()
	{
		if (!_puzzle.CanUndo)
			return;
		_slot = _puzzle.Undo();
		_failed = false;
		Refresh();
	}

	private void ToggleHint()
	{
		if (_puzzle.Solved)
			return;
		_showHint = !_showHint;
		Refresh();
	}

	private void Next()
	{
		if (_level == _tabs.Length - 1)
			Close();
		else
			Start(_level + 1);
	}

	private void Close()
	{
		Hide();
		Closed?.Invoke();
	}

	public override void _Input(InputEvent e)
	{
		if (!IsVisibleInTree() || e is not InputEventKey { Pressed: true, Echo: false } key)
			return;
		switch (key.Keycode)
		{
			case Key.Escape: Close(); break;
			case Key.R: Start(_level); break;
			case Key.H: ToggleHint(); break;
			case Key.Z when key.CtrlPressed || key.MetaPressed: Undo(); break;
			case Key.Key1 or Key.Key2 or Key.Key3: Pick((int)key.Keycode - (int)Key.Key1); break;
			case Key.Left: _map.Step(Vector2.Left); break;
			case Key.Right: _map.Step(Vector2.Right); break;
			case Key.Up: _map.Step(Vector2.Up); break;
			case Key.Down: _map.Step(Vector2.Down); break;
			case Key.Pageup: Start(Math.Max(0, _level - 1)); break;
			case Key.Pagedown: Next(); break;
			case Key.Enter or Key.KpEnter:
				if (_puzzle.Solved)
					Next();
				else
					Plant(_map.Current);
				break;
			default: return;
		}
		GetViewport().SetInputAsHandled();
	}
}
