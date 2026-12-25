using Godot;
using System.Collections.Generic;
using static ForestUI;

// Shared by the journal and the final report. Only completed days are plotted,
// including the last day of a win or loss. Index zero is the untouched reserve.
public partial class WaterHistory : Control
{
	private int _start;
	private int _capacity;
	private int _day = -1;
	private IReadOnlyList<RoundStatisticsEntry> _days;
	private Label _dayLabel;
	private Label _amount;
	private Label _details;
	private Label _figures;
	private Label _counts;
	private Label _summary;
	private Button _previous;
	private Button _next;
	private const float Left = 61;
	private const float Right = 647;
	private const float Top = 33;
	private const float Bottom = 299;

	public static WaterHistory Open(Control parent, TurnManager turn)
	{
		var chart = Panel(parent, 45, 114, 690, 515, Spruce, 16, 1);
		var info = Panel(parent, 756, 114, 459, 515, Spruce, 16, 1);
		var plot = Add(chart, new WaterHistory { Name = "WaterPlot" }, 0, 76, 690, 364);
		plot.Prepare(chart, info, turn);
		return plot;
	}

	private void Prepare(Control chart, Control info, TurnManager turn)
	{
		_days = turn.State.RoundHistory;
		_start = turn.Config.StartingWater;
		_capacity = turn.Config.WinWaterLimit;
		MouseFilter = MouseFilterEnum.Stop;
		MouseDefaultCursorShape = CursorShape.PointingHand;

		Text(chart, "Vorrat am Tagesende", 32, 14, 555, 49, 29, Paper, true);
		Text(chart, turn.Plan.IsMill ? $"Max.   {_capacity}" : $"Ziel   {_capacity}", 501, 15, 151, 48, 23, Gold, true).HorizontalAlignment = HorizontalAlignment.Right;
		_summary = Text(chart, "", 28, 437, 640, 61, 20, Fog, wrap: true, center: true);

		_dayLabel = Text(info, "", 15, 21, 429, 56, 30, Gold, true, center: true);
		_previous = Action(info, "PreviousDay", "‹", 25, 21, 55, 55, 34, () => Select(_day - 1));
		_next = Action(info, "NextDay", "›", 379, 21, 55, 55, 34, () => Select(_day + 1));
		_amount = Text(info, "", 20, 92, 420, 61, 32, Water, true, center: true);
		_details = Text(info, "", 38, 166, 383, 218, 23, Paper, wrap: true);
		_details.AddThemeConstantOverride("line_spacing", 9);
		_figures = Text(info, "", 300, 166, 121, 218, 23, Mint);
		_figures.HorizontalAlignment = HorizontalAlignment.Right;
		_figures.AddThemeConstantOverride("line_spacing", 9);
		_counts = Text(info, "", 38, 402, 383, 89, 21, Mint, true, true);
		Select(_days.Count);
	}

	public bool Navigate(Key key)
	{
		switch (key)
		{
			case Key.Left: Select(_day - 1); break;
			case Key.Right: Select(_day + 1); break;
			case Key.Home: Select(0); break;
			case Key.End: Select(_days.Count); break;
			default: return false;
		}
		return true;
	}

	private int WaterAt(int day) => day == 0 ? _start : _days[day - 1].WaterAtRoundEnd;

	private void Select(int day)
	{
		day = Mathf.Clamp(day, 0, _days.Count);
		if (_day == day)
			return;
		_day = day;
		QueueRedraw();
		_previous.Disabled = day == 0;
		_next.Disabled = day == _days.Count;
		_dayLabel.Text = day == 0 ? "Start" : $"Tag {day}";
		int water = WaterAt(day);
		int delta = day == 0 ? 0 : water - WaterAt(day - 1);
		_amount.Text = day == 0 ? $"{water} Wasser" : $"{water} Wasser   ({delta:+0;−0;±0})";
		_amount.AddThemeColorOverride("font_color", water == 0 ? Danger : Water);
		_summary.Text = _days.Count == 0 ? "Die erste Bilanz erscheint hier nach dem ersten Tag." :
			"Wähle einen Tag im Diagramm oder mit den Pfeiltasten.";
		_figures.Hide();
		if (day == 0)
		{
			_details.Text = $"Die Eiche startet mit {_start} Wasser. Bei {_capacity} ist der Vorrat voll. Fällt er auf null, verdorrt die Eiche.";
			_counts.Text = "Tipp   ·   Junge Pflanzen brauchen schon vor der ersten Ernte Wasser.";
			return;
		}

		var entry = _days[day - 1];
		int cards = entry.CardsPlayedTotal - (day < 2 ? 0 : _days[day - 2].CardsPlayedTotal);
		_counts.Text = $"{(cards == 1 ? "1 Karte" : $"{cards} Karten")} gespielt\n" +
			$"{(entry.LivingPlantCount == 1 ? "1 Pflanze" : $"{entry.LivingPlantCount} Pflanzen")}   ·   {entry.PlantsDiedThisRound} verloren";
		if (entry.Balance is not { } b)
		{
			_details.Text = "Für diesen Tag wurde nur der Wasserstand festgehalten.";
			return;
		}
		int immediate = b.Supply - WaterAt(day - 1);
		string weather = EventDatabase.Get(b.Weather)?.DisplayName ?? "Wetter";
		if (entry.Mill is { } mill)
		{
			int gate = MillYear.Water(mill.Sluice);
			weather = $"Bach {b.Modifier-gate:+0;−0;±0}  ·  {MillYear.Action(mill.Sluice)} {gate:+0;−0}";
			_counts.Text = $"{MillYear.Name(MillYear.SeasonAt(day))}   ·   {cards} Karten\n" +
				(mill.Seal ? "Siegel +1   ·   " : "") + (mill.Sluice == Sluice.Mill ? "Mahlen +1 Kraft" : MillYear.Action(mill.Sluice));
		}
		string spent = entry.Mill == null ? "Tau und Tausch" : "Saatguttausch";
		_details.Text = $"Am Morgen\n{spent}\nErtrag\nVerbrauch\n{weather}";
		_figures.Text = $"{WaterAt(day - 1)}\n{immediate:+0;−0;±0}\n{Amount(b.Production)}\n{Amount(-b.Consumption)}\n{b.Modifier:+0;−0;±0}";
		_figures.Show();
		int overflow = b.Supply + b.Production - b.Consumption + b.Modifier - _capacity;
		if (overflow > 0)
			_summary.Text = overflow == 1
				? "Der Vorrat war voll. Ein Tropfen floss zurück in den Bach."
				: $"Der Vorrat war voll. {overflow} Tropfen flossen zurück in den Bach.";
	}

	public override void _GuiInput(InputEvent e)
	{
		if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click)
			Pick(click.Position.X);
		else if (e is InputEventMouseMotion move && (move.ButtonMask & MouseButtonMask.Left) != 0)
			Pick(move.Position.X);
		else
			return;
		AcceptEvent();
	}

	private void Pick(float x) => Select(Mathf.RoundToInt((x - Left) / (Right - Left) * _days.Count));

	public override void _Draw()
	{
		var font = Bold;
		float Y(int amount) => Mathf.Lerp(Bottom, Top, (float)amount / _capacity);
		foreach (int value in new[] { 0, _capacity / 2, _capacity })
		{
			var y = Y(value);
			Color color = value == _capacity ? Gold : Fog;
			DrawDashedLine(new(Left, y), new(Right, y), new Color(color, .52f), 1.8f, 9);
			DrawString(font, new(5, y + 7), value.ToString(), HorizontalAlignment.Right, 42, 19, color);
		}

		var points = new Vector2[_days.Count + 1];
		float step = (Right - Left) / Mathf.Max(1, _days.Count);
		for (int i = 0; i < points.Length; i++)
			points[i] = new(Left + step * i, Y(WaterAt(i)));
		if (points.Length > 1)
		{
			DrawPolyline(points, Water, 4, true);
			if (step > 13)
				foreach (var point in points)
					DrawCircle(point, 4.5f, Water, true, -1, true);
			DrawString(font, new(Right - 140, Bottom + 35), $"Tag {_days.Count}",
				HorizontalAlignment.Right, 140, 19, Fog);
		}

		DrawString(font, new(Left, Bottom + 35), "Start", HorizontalAlignment.Left, 125, 19, Fog);
		var current = points[_day];
		DrawLine(new(current.X, Top), new(current.X, Bottom), new Color(Gold, .78f), 2);
		DrawCircle(current, 12, Ink, true, -1, true);
		DrawCircle(current, 8, Gold, true, -1, true);
	}
}
