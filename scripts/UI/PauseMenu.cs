using Godot;
using static ForestUI;

public partial class PauseMenu : Control
{
	private enum PendingAction
	{
		None,
		Restart,
		ReplayTutorial,
		MainMenu,
		Quit
	}

	private const string MainScenePath = "res://scenes/Main.tscn";
	private const string MainMenuScenePath = "res://scenes/UI/MainMenu.tscn";

	private Panel _pausePanel;
	private Control _confirmOverlay;
	private Button _resumeButton;
	private Button _photoButton;
	private Button _settingsButton;
	private Button _encyclopediaButton;
	private Button _cancelButton;
	private Button _confirmButton;
	private Label _confirmTitle;
	private Label _confirmMessage;
	private Label _state;
	private Label _saved;
	private SettingsMenu _settingsMenu;
	private EncyclopediaMenu _encyclopediaMenu;
	private Button _musicToggle;
	private Button _soundToggle;
	private GameHub _gameHub;
	private GameManager _game;
	private TurnManager _turn;
	private PendingAction _pendingAction;

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;
		_gameHub = GetNode<GameHub>("../../CanvasLayer/GameHub");
		_game = GetNode<GameManager>("../../../GameManager");
		_turn = GetNode<TurnManager>("../../../TurnManager");
		_settingsMenu = GetNode<SettingsMenu>("SettingsMenu");
		_encyclopediaMenu = GetNode<EncyclopediaMenu>("EncyclopediaMenu");
		var sheet = Sheet(this, new(1300, 800));
		_pausePanel = Panel(sheet, 111, 44, 1078, 712, Ink, 26, 2);
		_pausePanel.Name = "PausePanel";
		Text(_pausePanel, "Spielpause", 494, 34, 353, 85, 55, Paper)
			.AddThemeFontOverride("font", Display);
		_photoButton = Action(_pausePanel, "PhotoButton", "Foto   ·   P", 865, 45, 155, 61, 23, OpenPhoto);
		_state = Text(_pausePanel, "", 494, 124, 548, 40, 23, Mint, true);
		_resumeButton = Action(_pausePanel, "ResumeButton", "Fortsetzen", 494, 195, 526, 73, 28, ClosePauseMenu, true);
		_encyclopediaButton = Action(_pausePanel, "EncyclopediaButton", "Lexikon", 494, 289, 253, 62, 24, OpenEncyclopedia);
		_settingsButton = Action(_pausePanel, "SettingsButton", "Einstellungen", 767, 289, 253, 62, 24, OpenSettings);
		_musicToggle = Action(_pausePanel, "MusicToggle", "", 494, 366, 253, 56, 22,
			() => OnMusicMuteToggled(_musicToggle.ButtonPressed));
		_soundToggle = Action(_pausePanel, "SoundToggle", "", 767, 366, 253, 56, 22,
			() => OnSoundMuteToggled(_soundToggle.ButtonPressed));
		_musicToggle.ToggleMode = _soundToggle.ToggleMode = true;
		Action(_pausePanel, "RestartButton", "Neu starten", 494, 461, 253, 62, 24, RequestRestart);
		Action(_pausePanel, "TutorialButton", "Tutorial", 767, 461, 253, 62, 24, RequestTutorialReplay);
		Action(_pausePanel, "MainMenuButton", "Zum Hauptmenü", 494, 540, 526, 62, 24, RequestMainMenu);
		Style(Action(_pausePanel, "QuitButton", "Spiel beenden", 494, 619, 526, 58, 24, RequestQuit), 24, quiet: true);

		_confirmOverlay = Panel(sheet, 222, 207, 856, 386, Ink, 26, 2);
		_confirmTitle = Text(_confirmOverlay, "", 28, 38, 800, 77, 43, Gold, true, center: true);
		_confirmMessage = Text(_confirmOverlay, "", 72, 131, 712, 98, 26, Paper, wrap: true, center: true);
		_cancelButton = Action(_confirmOverlay, "CancelButton", "Abbrechen", 64, 261, 345, 72, 26, CancelConfirmation);
		_confirmButton = Action(_confirmOverlay, "ConfirmButton", "", 447, 261, 345, 72, 26, ConfirmPendingAction, true);
		_confirmOverlay.Hide();

		MoveChild(_settingsMenu, -1);
		MoveChild(_encyclopediaMenu, -1);
		_settingsMenu.Closed += OnSettingsClosed;
		_encyclopediaMenu.Closed += OnEncyclopediaClosed;
		_gameHub.MenuRequested += OpenPauseMenu;
		if (SceneTransition.Instance != null)
			SceneTransition.Instance.SceneChangeFailed += OnTransitionFailed;
		Hide();
		ForestBackdrop.Attach(this, _settingsMenu.RenderDiagnosticsPage);
	}

	private void UpdateRun()
	{
		var plan = _turn.Plan;
		var state = _turn.State;
		if (_saved == null)
		{
			Cover(_pausePanel, plan.Chapter, 18, 18, 420, 676);
			var caption = Panel(_pausePanel, 42, 560, 372, 107, new Color("102d2bf6"), 16);
			Text(caption, _game.IsPractice ? "Tutorial" : plan.Title, 20, 10, 332, 45, 26, Gold, true);
			_saved = Text(caption, "", 20, 57, 332, 36, 21, Mint);
		}
		_photoButton.Visible = !_game.TutorialVisible && !_gameHub.IsPresenting;
		_state.Text = $"Tag {state.CurrentRound}   ·   {state.Water} / {_turn.Config.WinWaterLimit} Wasser   {plan.DateLabel}";
		_saved.Text = _game.IsPractice ? "Übung ohne Speichern" :
			_game.SaveFailed ? "Speichern fehlgeschlagen" : "Automatisch gespeichert";
		_saved.AddThemeColorOverride("font_color", _game.SaveFailed ? Danger : Mint);
	}

	private void OnMusicMuteToggled(bool muted)
	{
		int busIndex = AudioServer.GetBusIndex("Music");
		if (busIndex >= 0)
			AudioServer.SetBusMute(busIndex, muted);
		UpdateAudioShortcuts();
	}

	private void OnSoundMuteToggled(bool muted)
	{
		_settingsMenu.SetMasterMuted(muted);
		UpdateAudioShortcuts();
	}

	private void UpdateAudioShortcuts()
	{
		int musicBus = AudioServer.GetBusIndex("Music");
		int masterBus = AudioServer.GetBusIndex("Master");
		_musicToggle.SetPressedNoSignal(musicBus >= 0 && AudioServer.IsBusMute(musicBus));
		_soundToggle.SetPressedNoSignal(masterBus >= 0 && AudioServer.IsBusMute(masterBus));
		_musicToggle.Text = _musicToggle.ButtonPressed ? "Musik aus" : "Musik an";
		_soundToggle.Text = _soundToggle.ButtonPressed ? "Ton aus" : "Ton an";
		_musicToggle.TooltipText = _musicToggle.ButtonPressed
			? "Musik einschalten" : "Musik stummschalten";
		_soundToggle.TooltipText = _soundToggle.ButtonPressed
			? "Stummschaltung aufheben" : "Gesamten Ton stummschalten";
	}

	public override void _Input(InputEvent inputEvent)
	{
		if (Visible && _pausePanel.Visible && _photoButton.Visible &&
			inputEvent is InputEventKey { Pressed: true, Echo: false, Keycode: Key.P })
		{
			OpenPhoto();
			GetViewport().SetInputAsHandled();
			return;
		}
		if (!inputEvent.IsActionPressed("ui_cancel"))
			return;

		if (_game?.EndVisit() == true)
		{
			GetViewport().SetInputAsHandled();
			return;
		}
		if (_gameHub?.JournalOpen == true)
			_gameHub.CloseJournal();
		else if (!Visible && _game?.CancelTools() == true)
		{
			GetViewport().SetInputAsHandled();
			return;
		}
		else if (_confirmOverlay.Visible)
			CancelConfirmation();
		else if (_encyclopediaMenu.Visible)
			_encyclopediaMenu.Close();
		else if (_settingsMenu.Visible)
			_settingsMenu.Close();
		else if (Visible)
			ClosePauseMenu();
		else
			OpenPauseMenu();

		GetViewport().SetInputAsHandled();
	}

	public override void _ExitTree()
	{
		if (SceneTransition.Instance != null)
			SceneTransition.Instance.SceneChangeFailed -= OnTransitionFailed;
		if (_gameHub != null)
			_gameHub.MenuRequested -= OpenPauseMenu;

		GetTree().Paused = false;
	}

	public void OpenPauseMenu()
	{
		if (Visible || GetTree().Paused || _turn.State == null || _turn.State.IsGameOver)
			return;

		_game?.CancelTools();
		_game?.SaveRun();
		Show();
		ShowPausePanel();
		UpdateRun();
		UpdateAudioShortcuts();
		GetTree().Paused = true;
		_resumeButton.GrabFocus();
	}

	private void ClosePauseMenu()
	{
		_settingsMenu.Hide();
		_encyclopediaMenu.Hide();
		_confirmOverlay.Hide();
		Hide();
		GetTree().Paused = false;
	}

	private void OpenPhoto()
	{
		ClosePauseMenu();
		_game.OpenPostcard();
	}

	private void OpenSettings()
	{
		_pausePanel.Hide();
		_settingsMenu.Open();
	}

	private void OnSettingsClosed()
	{
		UpdateAudioShortcuts();
		ShowPausePanel();
		_settingsButton.GrabFocus();
	}

	private void OpenEncyclopedia()
	{
		_pausePanel.Hide();
		_encyclopediaMenu.Open();
	}

	private void OnEncyclopediaClosed()
	{
		ShowPausePanel();
		_encyclopediaButton.GrabFocus();
	}

	private string SaveMessage()
	{
		if (_game.IsPractice)
			return "Deine Übung wird nicht gespeichert. Eine frühere Partie bleibt erhalten.";
		return _game.SaveFailed ? "Speichern fehlgeschlagen. Der letzte Zug kann verloren gehen." :
			"Deine Partie ist gespeichert. Im Hauptmenü kannst du sie fortsetzen.";
	}

	private void RequestRestart()
	{
		ShowConfirmation(
			PendingAction.Restart,
			"Partie neu starten?",
			"Der aktuelle Fortschritt geht verloren.",
			"Neu starten");
	}

	private void RequestMainMenu()
	{
		ShowConfirmation(
			PendingAction.MainMenu,
			"Zum Hauptmenü?",
			SaveMessage(),
			"Hauptmenü");
	}

	private void RequestTutorialReplay()
	{
		ShowConfirmation(
			PendingAction.ReplayTutorial,
			"Tutorial wiederholen?",
			"Du startest eine Übung. Deine gespeicherte Partie bleibt erhalten.",
			"Tutorial starten");
	}

	private void RequestQuit()
	{
		ShowConfirmation(
			PendingAction.Quit,
			"Spiel beenden?",
			SaveMessage(),
			"Beenden");
	}

	private void ShowConfirmation(
		PendingAction pendingAction,
		string title,
		string message,
		string confirmText)
	{
		_pendingAction = pendingAction;
		_confirmTitle.Text = title;
		_confirmMessage.Text = message;
		_confirmButton.Text = confirmText;

		_pausePanel.Hide();
		_confirmOverlay.Show();
		_cancelButton.GrabFocus();
	}

	private void CancelConfirmation()
	{
		_pendingAction = PendingAction.None;
		_confirmOverlay.Hide();
		ShowPausePanel();
		_resumeButton.GrabFocus();
	}

	private void ConfirmPendingAction()
	{
		PendingAction action = _pendingAction;
		_pendingAction = PendingAction.None;

		switch (action)
		{
			case PendingAction.Restart:
				_game.PrepareRestart();
				ChangeScene(MainScenePath, "Partie");
				break;
			case PendingAction.ReplayTutorial:
				GameManager.ReplayTutorialOnNextStart();
				ChangeScene(MainScenePath, "Tutorial");
				break;
			case PendingAction.MainMenu:
				GameManager.ClearTutorialSkipRequest();
				ChangeScene(MainMenuScenePath, "Hauptmenü");
				break;
			case PendingAction.Quit:
				GetTree().Paused = false;
				GetTree().Quit();
				break;
		}
	}

	private void ChangeScene(string scenePath, string sceneName)
	{
		GetTree().Paused = false;

		if (SceneTransition.Instance != null)
		{
			SceneTransition.Instance.ChangeScene(scenePath);
			return;
		}

		Error error = GetTree().ChangeSceneToFile(scenePath);
		if (error == Error.Ok)
			return;

		OnTransitionFailed(scenePath, $"{sceneName} konnte nicht geöffnet werden ({error}).");
	}

	private void OnTransitionFailed(string path, string reason)
	{
		if (!Visible || !_confirmOverlay.Visible)
			return;
		GameManager.ClearTutorialSkipRequest();
		GetTree().Paused = true;
		_confirmMessage.Text = reason;
		_cancelButton.GrabFocus();
	}

	private void ShowPausePanel()
	{
		_encyclopediaMenu.Hide();
		_confirmOverlay.Hide();
		_pausePanel.Show();
	}
}
