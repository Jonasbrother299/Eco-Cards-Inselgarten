using Godot;

// Preview the same clamped result the turn resolver will apply. The lighter or
// orange section is the change, never a second independent water supply.
public partial class WaterDisplayUI : Control
{
	private int _current;
	private int _next;
	private int _target;
	private StyleBoxFlat _frame;
	private Label _amount;
	private Label _forecast;

	public override void _Ready()
	{
		_frame = ForestUI.Box(new Color("102d2bf5"), ForestUI.Edge, 20, 2, 8);
		_amount = ForestUI.Text(this, "", 82, 6, 212, 40, 30, ForestUI.Paper, true);
		_forecast = ForestUI.Text(this, "", 82, 67, 216, 32, 21, ForestUI.Water, true);
		_forecast.Name = "NextWater";
		ShowCurrentState(0, 50);
	}

	public void ShowCurrentState(int currentWater, int targetWater)
	{
		_current = currentWater;
		ShowPreview(0, targetWater, 0, 0);
	}

	public void ShowPreview(int transfer, int targetWater, int production, int consumption, bool preview = false)
	{
		_target = Mathf.Max(targetWater, 1);
		_current = Mathf.Clamp(_current, 0, _target);
		_next = Mathf.Clamp(_current + transfer, 0, _target);
		_amount.Text = $"{_current} / {_target}";
		string label = preview ? "Mit Karte" : "Morgen";
		// Net supply and stored water differ at both ends of the gauge.
		int change = _next - _current;
		int spill = transfer - change;
		_forecast.Text = $"{label}  {_next}  ({change:+0;−0;±0})";
		_forecast.AddThemeColorOverride("font_color", _next == 0 ? ForestUI.Danger :
			change < 0 ? ForestUI.Gold : ForestUI.Water);
		TooltipText = $"Wasservorrat der Eiche\nZufluss  {ForestUI.Amount(production)}     Abfluss  {ForestUI.Amount(-consumption)}\n" +
			(_next == 0 ? "Die Eiche verdorrt beim Tageswechsel!" :
				spill > 0 ? $"Überlauf   ·   {spill} Wasser über der Speichergrenze" : "Details im Tagebuch (Tab)");
		QueueRedraw();
	}

	public void ShowWaterResult(WaterPhaseResult result, int targetWater)
	{
		ShowCurrentState(result.EndingWater, targetWater);
	}

	public override void _Draw()
	{
		if (_frame == null || _target == 0)
			return;
		DrawStyleBox(_frame, new Rect2(Vector2.Zero, Size));
		const float width = 202;
		float fill = width * _current / _target;
		float next = width * _next / _target;
		DrawRect(new Rect2(82, 50, width, 11), new Color("41635b"));
		DrawRect(new Rect2(82, 50, fill, 11), new Color("56b9cf"));
		if (_next != _current)
			DrawRect(new Rect2(82 + Mathf.Min(fill, next), 50, Mathf.Abs(fill - next), 11),
				_next < _current ? ForestUI.Danger : ForestUI.Water);
	}
}
