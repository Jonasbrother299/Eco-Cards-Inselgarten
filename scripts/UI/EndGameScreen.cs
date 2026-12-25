using Godot;
using static ForestUI;

// Keep a single result page. Continuing a won game may produce a second,
// final result, but never a second record.
public partial class EndGameScreen : Control
{
	private TurnManager _turn;
	private GameManager _game;
	private CameraRigController _camera;
	private ProcessModeEnum _cameraMode;
	private CanvasLayer _hud;
	private Control _sheet;
	private Control _result;
	private Button _primary;
	private Button _return;
	private Button _photo;
	private ColorRect _shade;
	private Tween _entrance;
	private bool _inspecting;
	private Button _arrival;
	private Control _historyPage;
	private WaterHistory _history;
	private bool _changingScene;

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;
		_turn = GetNode<TurnManager>("../../../TurnManager");
		_game = GetNode<GameManager>("../../../GameManager");
		_camera = GetNode<CameraRigController>("../../../CameraRig");
		_cameraMode = _camera.ProcessMode;
		_hud = GetNode<CanvasLayer>("../../CanvasLayer");
		_turn.GameEnded += ShowResult;
		if (SceneTransition.Instance != null)
			SceneTransition.Instance.SceneChangeFailed += OnTransitionFailed;
		Resized += Arrange;
		Hide();
	}

	public override void _ExitTree()
	{
		if (_turn != null)
			_turn.GameEnded -= ShowResult;
		if (SceneTransition.Instance != null)
			SceneTransition.Instance.SceneChangeFailed -= OnTransitionFailed;
		_entrance?.Kill();
	}

	private void Arrange()
	{
		if (_sheet != null)
			Fit(_sheet, Size, new(1300, 800));
	}

	private void ShowResult(GameState state)
	{
		if (Visible)
			return;
		_hud.Visible = false;
		GetTree().Paused = true;
		_camera.ProcessMode = ProcessModeEnum.Always;
		_shade = new ColorRect { Color = new("061b1cdb"), MouseFilter = MouseFilterEnum.Stop };
		AddChild(_shade);
		_shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		ForestBackdrop.Attach(_shade);
		_sheet = new Control { Name = "EndSheet", MouseFilter = MouseFilterEnum.Ignore };
		AddChild(_sheet);
		Arrange();
		_photo = Action(_sheet, "Postcard", "Foto   ·   P", 397, 29, 177, 66, 24, OpenPhoto);
		_return = Action(_sheet, "RestoreResultButton", "Zur Auswertung", 594, 29, 309, 66, 26, ShowPage, true);
		_result = Panel(_sheet, 30, 43, 1240, 714, Ink, 26, 2);
		_result.Name = "ResultPanel";

		var plan = _turn.Plan;
		var habitat = plan.Habitat;
		bool won = state.HasWon;
		Color accent = won ? Mint : Danger;
		Cover(_result, plan.Chapter, 18, 18, 395, 678);
		var mill = state.Mill;
		_arrival = mill != null
			? Action(_result, "MillAfterYear", "Zur Mühle   ·   M", 41, 41, 349, 64, 23, Visit)
			: won && habitat != null
			? Action(_result, "VisitAfterWin", "Ankunft ansehen   ·   V", 41, 41, 349, 64, 23, Visit)
			: null;

		string mode = _game.IsPractice ? "Übung" : mill != null ? MillYear.Stream(plan.Rapids) : plan.Title;
		string outcome = state.IsContinuingAfterVictory ? "Nach dem Sieg" : won ? "Sieg" : "Niederlage";
		Text(_result, $"{mode}   ·   {outcome}   {plan.DateLabel}", 464, 42, 732, 45, 25, accent, true);
		string title = mill != null && won ? "Das Rad läuft" : mill != null && state.Water > 0
			? "Der Winter endet" : won ? "Die Eiche lebt" : "Die Eiche verdorrt";
		Text(_result, title, 464, 98, 728, 92, 63, Paper)
			.AddThemeFontOverride("font", Display);
		var last = state.RoundHistory.Count > 0 ? state.RoundHistory[^1].Balance : null;
		Text(_result, ClosingLine(state, habitat, last), 464, 205, 710, 108, 26, Paper, wrap: true)
			.Name = "OutcomeText";

		var stats = Panel(_result, 464, 342, 722, 118, Spruce, 16, 1);
		Stat(stats, "Tag", state.CurrentRound.ToString(), 20);
		Stat(stats, "Wasser", $"{state.Water} / {_turn.Config.WinWaterLimit}", 172);
		if (mill != null)
		{
			Stat(stats, "Kraft", $"{mill.Score.Power} / {mill.Target}", 366);
			Stat(stats, "Siegel", $"{mill.Score.Seals} / 4", 544);
		}
		else
		{
			Stat(stats, "Karten", state.CardsPlayedTotal.ToString(), 366);
			Stat(stats, "Verluste", state.PlantsDiedTotal.ToString(), 544);
		}

		string hint;
		if (mill != null)
			hint = won ? "Ein freies Jahr beginnt im Frühling. Dein Wald und dein Wasser bleiben erhalten." :
				state.Water == 0 ? "Behalte die Bilanz im Blick. Mit B planst du bis zu fünf Tage voraus." :
				"Bei vier Siegeln brauchst du vier Mahltage weniger.";
		else if (won)
		{
			int record = ForestRecords.Best(plan);
			int best = record > 0 ? Mathf.Min(record, state.CurrentRound) : state.CurrentRound;
			hint = _game.IsPractice ? "Übung abgeschlossen. Dein Spielstand bleibt erhalten." :
				$"Bestzeit   ·   {best} {(best == 1 ? "Tag" : "Tage")}     •     Du kannst den Wald weiter pflegen.";
		}
		else if (last != null)
			hint = $"Vorrat {last.Supply}   ·   Ertrag {Amount(last.Production)}   ·   Verbrauch {Amount(-last.Consumption)}   ·   Wetter {last.Modifier:+0;−0;±0}";
		else
			hint = "Mit R siehst du den Wasserverlauf deiner Partie.";
		Text(_result, hint, 464, 473, 722, 49, 21, Fog, wrap: true);

		if (won)
			_primary = Action(_result, "ContinueButton", mill != null ? "Freies Jahr" : "Weiterspielen", 464, 543, 350, 68, 26, ContinueGame, true);
		else
			_primary = Action(_result, "RestartButton", "Erneut versuchen", 464, 543, 350, 68, 26, RestartGame, true);
		Action(_result, "ViewBoardButton", "Wald ansehen", 836, 543, 350, 68, 26, ShowBoard);
		Action(_result, "HistoryButton", "Verlauf  ·  R", 464, 628, won ? 219 : 350, 55, 23, ShowHistory);
		if (won)
			Action(_result, "RestartButton", "Neu beginnen", 697, 628, 239, 55, 23, RestartGame);
		Action(_result, "MainMenuButton", "Hauptmenü", won ? 950 : 836, 628, won ? 236 : 350, 55, 23, OpenMainMenu);

		Show();
		ShowPage();
		CallDeferred(nameof(ShowAchievements));
		_result.Modulate = new Color(1, 1, 1, 0);
		_entrance = CreateTween().SetPauseMode(Tween.TweenPauseMode.Process);
		_entrance.TweenProperty(_result, "modulate:a", 1, 0.22f);
	}

	private void ShowAchievements()
	{
		if (!Visible || _result == null)
			return;
		var unlocked = _game.FinalAchievements;
		if (unlocked.Count == 0 && !_game.StatisticsFailed)
			return;
		var panel = Panel(_result, 36, 555, 359, 120, new Color("102d2bf5"), 15, 1);
		string number = unlocked.Count == 1 ? "Neuer Erfolg" : $"{unlocked.Count} neue Erfolge";
		string label = _game.StatisticsFailed ? "Speicherfehler" : number;
		string line = _game.StatisticsFailed ? "Statistik nicht gespeichert." : unlocked[0].DisplayName;
		if (unlocked.Count > 1)
			line += $" und {unlocked.Count - 1} weitere";
		Text(panel, label, 17, 7, 325, 38, 21, Gold, true);
		Text(panel, line, 17, 40, 325, 71, 22, Paper, wrap: true);
	}

	private string ClosingLine(GameState state, Habitat habitat, DayBalance last)
	{
		if (state.IsContinuingAfterVictory)
			return $"Dein Wald hat {state.CurrentRound} Tage überstanden. Dein Sieg bleibt in der Chronik erhalten.";
		if (state.Mill is { } year)
		{
			var (power,seals) = year.Score;
			if (state.HasWon)
				return $"An {power-seals} Tagen hat das Rad Korn gemahlen. " +
					(seals == 4 ? "Du hast alle vier Jahressiegel gesammelt!" :
					$"Mit den Siegeln hast du {power} Kraft erreicht. Die Eiche übersteht den Winter.");
			if (state.Water > 0)
				return $"Der Speicher hat bis zum Frühjahr gereicht. Für die Mühle fehlten noch {year.Target-power} Kraft. " +
					"Stelle das Wehr an Tagen mit Überschuss auf Mahlen.";
			return year.Gate == Sluice.Store ?
				"Das Wasser ist aufgebraucht. Warte mit neuen Pflanzungen, bis Moos und Pilz den Speicher füllen." :
				"Der Speicher ist leer. Stelle das Wehr vor trockenen Tagen auf Stauen und prüfe den Kalender der Mühle.";
		}
		if (!state.HasWon)
		{
			if (last == null)
				return "Das Wasser ist aufgebraucht. Lass erst Moos reifen, bevor du weitere Pflanzen setzt.";
			int missing = _turn.MissingWater(last.Supply, last.Production + last.Modifier - last.Consumption);
			string need = missing == 1 ? "Der Eiche fehlte ein Tropfen." : $"Der Eiche fehlten {missing} Tropfen.";
			string tip = _turn.DewWaterAt(last.Supply) >= missing
				? "Der Morgentau im Tagebuch hätte für den nächsten Morgen gereicht."
				: last.Modifier < 0 ? "Spare bei trockenem Wetter Wasser und behalte Karten auf der Hand."
				: "Lass erst Moos reifen, bevor du weitere Pflanzen setzt.";
			return $"{need} {tip}";
		}
		return habitat?.Id switch
		{
			Chapter.Fox => "Im weichen Moos neben den Pilzen hat der Fuchs ein Zuhause gefunden. Die Eiche hat genug Wasser.",
			Chapter.Butterfly => "Über den Blüten tanzt der erste Falter. Die Eiche hat genug Wasser für einen neuen Sommer.",
			Chapter.Duck => "Am Steg sammeln sich beide Küken bei ihrer Mutter. Dein Pflanzenweg führt bis zur Eiche.",
			Chapter.Owl => "Zwischen den Birken ruft der Waldkauz. Auch die alte Eiche hat die Trockenzeit überstanden.",
			_ => "Der Vorrat ist gefüllt. Unter dem Blätterdach der alten Eiche kann sich dein Wald weiter ausbreiten."
		};
	}

	private static void Stat(Control parent, string name, string value, float x)
	{
		Text(parent, name, x, 12, 144, 38, 21, Fog);
		Text(parent, value, x, 52, 164, 52, 33, Gold, true);
	}

	private void ShowBoard()
	{
		_inspecting = true;
		_shade.Hide();
		_result.Hide();
		_return.Show();
		_photo.Show();
		_camera.SetInteractionEnabled(true);
		_return.GrabFocus();
	}

	private void ShowHistory()
	{
		if (_inspecting || _history != null)
			return;
		_result.Hide();
		_historyPage = Panel(_sheet, 20, 22, 1260, 756, Ink, 26, 2);
		Text(_historyPage, "Wasserverlauf", 47, 21, 850, 77, 56, Paper)
			.AddThemeFontOverride("font", Display);
		_history = WaterHistory.Open(_historyPage, _turn);
		Action(_historyPage, "BackToResult", "Zur Auswertung", 895, 661, 320, 66, 24, ShowPage, true).GrabFocus();
	}

	private void ShowPage()
	{
		if (_history != null)
		{
			_historyPage.QueueFree();
			_historyPage = null;
			_history = null;
		}
		_inspecting = false;
		_shade.Show();
		_result.Show();
		_return.Hide();
		_photo.Hide();
		_camera.SetInteractionEnabled(false);
		_primary.GrabFocus();
	}

	private void Visit()
	{
		if (_arrival == null || _history != null || _inspecting || !_sheet.Visible)
			return;
		void Return()
		{
			_sheet.Show();
			ShowPage();
			_arrival.GrabFocus();
		}
		if (!(_turn.Plan.IsMill ? _game.ShowMill(Return) : _game.VisitFromResult(Return))) return;
		_sheet.Hide();
		_shade.Hide();
	}

	private void OpenPhoto() => PostcardCamera.Open(this, _sheet);

	public override void _Input(InputEvent inputEvent)
	{
		if (!Visible || _changingScene || _sheet?.Visible != true)
			return;
		if (_inspecting && inputEvent is InputEventKey { Pressed: true, Echo: false, Keycode: Key.P })
		{
			OpenPhoto();
			GetViewport().SetInputAsHandled();
			return;
		}
		if (!_inspecting && inputEvent is InputEventKey { Pressed: true, Echo: false } key)
		{
			if (key.Keycode == (_turn.Plan.IsMill ? Key.M : Key.V) && _arrival != null && _history == null)
			{
				Visit();
				GetViewport().SetInputAsHandled();
				return;
			}
			if (key.Keycode == Key.R)
			{
				if (_history == null)
					ShowHistory();
				else
					ShowPage();
				GetViewport().SetInputAsHandled();
				return;
			}
			if (_history != null && _history.Navigate(key.Keycode))
			{
				GetViewport().SetInputAsHandled();
				return;
			}
		}
		if (!inputEvent.IsActionPressed("ui_cancel"))
			return;
		if (_inspecting || _history != null)
			ShowPage();
		else
			_primary.GrabFocus();
		GetViewport().SetInputAsHandled();
	}

	private void ContinueGame()
	{
		if (!Visible || !_game.ContinueAfterVictory())
			return;
		_entrance?.Kill();
		Hide();
		_sheet.QueueFree();
		_shade.QueueFree();
		_sheet = null;
		_hud.Visible = true;
		_camera.ProcessMode = _cameraMode;
		_camera.SetInteractionEnabled(true);
		GetTree().Paused = false;
	}

	private void RestartGame()
	{
		_game.PrepareRestart();
		ChangeScene("res://scenes/Main.tscn");
	}

	private void OpenMainMenu()
	{
		GameManager.ClearTutorialSkipRequest();
		ChangeScene("res://scenes/UI/MainMenu.tscn");
	}

	private void ChangeScene(string scene)
	{
		_changingScene = true;
		GetTree().Paused = false;
		if (SceneTransition.Instance != null)
			SceneTransition.Instance.ChangeScene(scene);
		else if (GetTree().ChangeSceneToFile(scene) != Error.Ok)
			OnTransitionFailed(scene, "Die Szene konnte nicht geladen werden.");
	}

	private void OnTransitionFailed(string path, string reason)
	{
		if (!_changingScene)
			return;
		GD.PushError($"EndGameScreen: {path} – {reason}");
		_changingScene = false;
		GameManager.ClearTutorialSkipRequest();
		GetTree().Paused = true;
		ShowPage();
	}
}
