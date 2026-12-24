using Godot;
using System.Linq;
using static ForestUI;

// A modal field guide. Build on demand from the live turn instead of polling
// the whole board while it is closed.
public partial class ForestJournal : ColorRect
{
	private Control _sheet;
	private GameManager _game;
	private TurnManager _turn;
	private BoardData _board;
	private WaterBalanceCalculation _balance;
	private Key _page;
	private Control _book;
	private LightMap _map;
	private WaterHistory _history;
	private HexTileData _field;
	private Button[] _handButtons;

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;
		Color = new Color("041b1be3");
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		ZIndex = 240;
		Resized += Arrange;
		Hide();
		ForestBackdrop.Attach(this);
	}

	public void Open(GameManager game, TurnManager turn, BoardData board, WaterBalanceCalculation balance, Key page)
	{
		if (Visible || GetTree().Paused || turn.State.IsGameOver)
			return;
		_game = game;
		_turn = turn;
		_board = board;
		_balance = balance;
		_game.CancelTools();
		GetTree().Paused = true;
		Show();
		_sheet = new Control { Name = "Pages" };
		AddChild(_sheet);
		Arrange();
		ShowPage(page);
	}

	private void ShowPage(Key page)
	{
		if (page == Key.T && _turn.Plan.Habitat == null)
			return;
		_page = page;
		_map = null;
		_history = null;
		_handButtons = null;
		_field = null;
		if (_book != null)
		{
			_sheet.RemoveChild(_book);
			_book.QueueFree();
		}
		_book = Panel(_sheet, 30, 24, 1260, 756, Ink, 30, 2);
		var plan = _turn.Plan;
		string title = page switch
		{
			Key.L => "Lichtkarte", Key.T => "Saatguttausch", Key.R => "Wasserverlauf", _ => "Waldtagebuch"
		};
		Text(_book, title, 50, 23, 720, 74, 56, Paper).AddThemeFontOverride("font", Display);
		Text(_book, $"Tag {_turn.State.CurrentRound}   ·   {plan.Title}  {plan.DateLabel}", 600, 28, 610, 60,
			25, Gold, true).HorizontalAlignment = HorizontalAlignment.Right;
		if (page == Key.L)
			MapPage();
		else if (page == Key.T)
			TradePage();
		else if (page == Key.R)
			_history = WaterHistory.Open(_book, _turn);
		else
			BalancePage(_book, _turn, _balance);

		Action(_book, "Balance", "Bilanz  ·  Tab", 45, 661, 183, 66, 22, () => ShowPage(Key.Tab), page == Key.Tab);
		Action(_book, "Map", "Lichtkarte  ·  L", 246, 661, 210, 66, 22, () => ShowPage(Key.L), page == Key.L);
		if (plan.Habitat != null)
			Action(_book, "Trade", "Saatguttausch  ·  T", 474, 661, 264, 66, 22, () => ShowPage(Key.T), page == Key.T);
		Action(_book, "History", "Verlauf  ·  R", plan.Habitat == null ? 474 : 756, 661, 199, 66, 22,
			() => ShowPage(Key.R), page == Key.R);
		Action(_book, "Close", "Zurück", 996, 661, 219, 66, 25, Close).GrabFocus();
	}

	private void BalancePage(Control paper, TurnManager turn, WaterBalanceCalculation balance)
	{
		var state = turn.State;
		var plan = turn.Plan;
		var habitat = plan.Habitat;
		var habitatPanel = Panel(paper, 45, 114, 546, 388, Spruce, 15, 1);
		float offset = habitat == null ? 24 : 188;
		if (habitat != null)
			Animal(habitatPanel, plan.Chapter, 12, 14, 158, 228);
		Text(habitatPanel, habitat?.Animal ?? "Die alte Eiche", offset, 14, 325, 50, 32, Gold, true);
		Text(habitatPanel, habitat?.Story ?? "Sammle Wasser, bevor der Vorrat der alten Eiche auf null fällt.",
			offset, 68, 521 - offset, 74, 21, Paper, wrap: true);
		string progress = habitat == null ? $"Wasserziel   {state.Water} / {turn.Config.WinWaterLimit}" :
			turn.HabitatFound ? "Lebensraum gesichert" : $"Lebensraum   {turn.HabitatCount} / {habitat.Required}";
		Text(habitatPanel, progress, offset, 144, 521 - offset, 38, 22, Mint, true);
		Text(habitatPanel, habitat?.Goal ?? "Moos gewinnt Wasser. Ein reifer Pilz neben dem Moos erhöht den Ertrag.",
			offset, 184, 521 - offset, 70, 21, Paper, wrap: true);
		Text(habitatPanel, habitat?.Tip + (habitat == null
			? "Behalte Karten auf der Hand, wenn junge Pflanzen zu viel Wasser verbrauchen würden."
			: " Nur reife Pflanzen zählen am Tagesende."), 24, 260, 498, 115, 20, Fog, wrap: true);

		var stats = Panel(paper, 618, 114, 597, 388, Spruce, 15, 1);
		Text(stats, "Wasserbilanz", 24, 10, 543, 56, 32, Water, true);
		Stat(stats, "Vorrat", $"{state.Water} / {turn.Config.WinWaterLimit}", 73, Paper);
		int bonus = balance.Plants.Sum(p => p.AdjacentProductionBonus);
		Stat(stats, bonus > 0 ? $"Ertrag  (davon +{bonus} durch Pilze)" : "Ertrag",
			$"+{balance.PlantWaterProduction}", 120, Mint);
		Stat(stats, "Verbrauch", $"−{balance.PlantWaterConsumption}", 167, Gold);
		var weather = state.ActiveEvents.FirstOrDefault();
		Stat(stats, weather == null ? "Kein Wetterereignis" :
			$"{weather.Definition.DisplayName}  ·  {weather.RemainingRounds} {(weather.RemainingRounds == 1 ? "Tag" : "Tage")}",
			$"{balance.EventWaterModifier:+0;-0;0}", 214, Fog);
		int tomorrow = Mathf.Clamp(state.Water + balance.NetChange, 0, turn.Config.WinWaterLimit);
		Stat(stats, "Morgen", $"{tomorrow} / {turn.Config.WinWaterLimit}", 270, tomorrow == 0 ? Danger : Water);
		string plants = balance.Plants.Count == 1 ? "1 Pflanze" : $"{balance.Plants.Count} Pflanzen";
		string cards = state.CardsPlayedTotal == 1 ? "1 Karte" : $"{state.CardsPlayedTotal} Karten";
		Text(stats, $"{plants}   ·   {cards}   ·   {state.PlantsDiedTotal} verloren",
			24, 330, 549, 38, 20, Fog);

		if (turn.CanUseDew)
		{
			Text(paper, "Ein Tropfen Morgentau", 47, 521, 525, 46, 26, Gold, true);
			Text(paper, "Wähle einmal pro Partie Wasser oder einen zusätzlichen Wachstumstag für alle Jungpflanzen außer der Eiche.",
				47, 570, 600, 79, 20, Paper, wrap: true);
			int gain = turn.DewWaterAt(state.Water);
			Action(paper, "WaterGift", gain > 0 ? $"+{gain} Wasser" : "Vorrat voll", 679, 547, 215, 72, 23,
				() => Give(DewGift.Water)).Disabled = gain == 0;
			Action(paper, "GrowthGift", "Wachstum +1", 921, 547, 294, 72, 23,
				() => Give(DewGift.Growth)).Disabled = !turn.CanGrow;
		}
		else
		{
			Text(paper, turn.DewUsed ? "Morgentau verbraucht" : "Wachstum und Wetter", 47, 519, 820, 44, 26, Gold, true);
			Text(paper, weather?.Definition.Description ??
				"Blumen helfen ihren Nachbarn, sich auszubreiten. Ausgewachsene Birken spenden Schatten für Moos und Pilze.",
				47, 565, 1168, 80, 21, Fog, wrap: true);
		}
	}

	private static void Stat(Control parent, string label, string value, float y, Color color)
	{
		Text(parent, label, 24, y, 412, 40, 23, Paper);
		Text(parent, value, 427, y, 142, 40, 25, color, true).HorizontalAlignment = HorizontalAlignment.Right;
	}

	private void Give(DewGift gift)
	{
		Close();
		_game.SpendDew(gift);
	}

	private void Arrange()
	{
		if (_sheet != null)
			Fit(_sheet, Size, new(1320, 804));
	}

	public void Close()
	{
		if (!Visible)
			return;
		Hide();
		_sheet.QueueFree();
		_sheet = null;
		_book = null;
		_map = null;
		_history = null;
		_field = null;
		_handButtons = null;
		GetTree().Paused = false;
	}

	public override void _Input(InputEvent inputEvent)
	{
		if (!Visible || inputEvent is not InputEventKey { Pressed: true, Echo: false } key)
			return;
		if (key.Keycode == _page)
			Close();
		else if (key.Keycode is Key.Tab or Key.L or Key.T or Key.R)
			ShowPage(key.Keycode);
		else if (_history != null && _history.Navigate(key.Keycode))
		{
			GetViewport().SetInputAsHandled();
			return;
		}
		else if (_map != null && key.Keycode is Key.Key1 or Key.Key2 or Key.Key3)
			Plant((int)key.Keycode - (int)Key.Key1);
		else if (_map != null && key.Keycode is Key.Left or Key.Right or Key.Up or Key.Down)
			_map.Step(key.Keycode switch
			{
				Key.Left => Vector2.Left, Key.Right => Vector2.Right, Key.Up => Vector2.Up, _ => Vector2.Down
			});
		else
			return;
		GetViewport().SetInputAsHandled();
	}
}
