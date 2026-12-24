using Godot;
using static ForestUI;

// Leave the island and the entire hand accessible throughout the exercise.
public partial class TutorialOverlay : Control
{
	public event System.Action PracticeRequested;
	public event System.Action MenuRequested;

	private Panel _page;
	private Label _progress;
	private Label _title;
	private Label _body;
	private Label _action;
	private Button _menu;
	private Button _practice;
	private readonly ColorRect[] _steps = new ColorRect[5];

	public void Begin()
	{
		ZIndex = 15;
		_page = Panel(this, 0, 0, 425, 446, Ink, 23, 2);
		_page.MouseFilter = MouseFilterEnum.Stop;
		_progress = Text(_page, "", 25, 16, 375, 34, 20, Mint, true);
		for (int i = 0; i < _steps.Length; i++)
			_steps[i] = Add(_page, new ColorRect { MouseFilter = MouseFilterEnum.Ignore },
				25 + i * 76, 62, 70, 5);
		_title = Text(_page, "", 25, 73, 375, 55, 32, Gold, true);
		_body = Text(_page, "", 25, 130, 375, 120, 22, Paper, wrap: true);
		_body.VerticalAlignment = VerticalAlignment.Top;
		_action = Text(_page, "", 25, 253, 375, 83, 22, Water, true, true);
		_practice = Action(_page, "Practice", "Frei üben", 25, 359, 169, 60, 21,
			() => PracticeRequested?.Invoke());
		_menu = Action(_page, "LeaveTutorial", "Hauptmenü", 208, 359, 192, 60, 21,
			() => MenuRequested?.Invoke());
		_practice.TooltipText = "Hinweise beenden und ohne Speichern weiterspielen.";
		_menu.TooltipText = "Zurück zur Spielauswahl. Deine gespeicherte Partie bleibt erhalten.";
		Resized += Arrange;
		Arrange();
		Show();
	}

	public void ShowLesson(int step, string title, string body, string action)
	{
		bool complete = step > _steps.Length;
		_progress.Text = complete ? "Übung abgeschlossen" : $"Übung     {step} / {_steps.Length}";
		_title.Text = title;
		_body.Text = body;
		_action.Text = action;
		for (int i = 0; i < _steps.Length; i++)
			_steps[i].Color = i < step ? Mint : new Color("41635b");
		if (complete)
			Style(_menu, 21, true);
	}

	private void Arrange()
	{
		float scale = GameScale(Size);
		_page.Scale = Vector2.One * scale;
		_page.Position = new Vector2(26, 176) * scale;
	}
}
