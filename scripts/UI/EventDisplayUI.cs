using Godot;
using static ForestUI;

// Keep duration and water values live, including mid-event saves.
public partial class EventDisplayUI : Panel
{
	private Label _name;
	private Label _effect;

	public override void _Ready()
	{
		AddThemeStyleboxOverride("panel", Box(new Color("102d2bf4"), Edge, 16, 1, 5));
		_name = Text(this, "", 18, 8, 336, 35, 23, Gold, true);
		_effect = Text(this, "", 18, 44, 336, 65, 20, Paper, wrap: true);
		_effect.VerticalAlignment = VerticalAlignment.Top;
		Hide();
	}

	public void Display(ActiveGameEvent weather)
	{
		if (weather == null)
		{
			Hide();
			return;
		}
		var definition = weather.Definition;
		string days = weather.RemainingRounds == 1 ? "1 Tag" : $"{weather.RemainingRounds} Tage";
		_name.Text = $"{definition.DisplayName}   ·   {days}";
		string water = $"{definition.WaterModifierPerRound:+0;−0;0} Wasser pro Tag";
		_effect.Text = definition.Type switch
		{
			GameEventType.HeavyRain => $"{water}. Pflanzen können absterben.",
			GameEventType.Pests => "Junge Pflanzen und Gruppen derselben Art sind gefährdet.",
			GameEventType.Wind => "Reife Pflanzen breiten sich leichter aus.",
			_ => water
		};
		Size = new Vector2(372, definition.Type is GameEventType.Wind or
			GameEventType.HeavyRain or GameEventType.Pests ? 116 : 87);
		Show();
	}
}
