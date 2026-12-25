using Godot;

public partial class MainMenu : Control
{
	private const string LoadingScenePath = "res://scenes/UI/LoadingScreen.tscn";
	private const string GameScenePath = "res://scenes/Main.tscn";
	private static string _pendingStartError = "";

	private Button _playButton;
	private Button _resumeButton;
	private Button _chronicleButton;
	private Button _millButton;
	private Button _gardenButton;
	private ChapterPicker _picker;
	private ForestSave _save;
	private MenuMusicPlayer _player;
	private CpuParticles2D _fireflies;
	private Button _tutorialButton;
	private Button _achievementsButton;
	private Button _encyclopediaButton;
	private Button _settingsButton;
	private Button _quitButton;
	private Label _errorLabel;
	private EncyclopediaMenu _encyclopediaMenu;
	private AchievementMenu _achievementMenu;
	private SettingsMenu _settingsMenu;
	private MarginContainer _menuMargin;
	private TextureButton _musicToggle;
	private TextureButton _soundToggle;
	private bool _isChangingScene;
	private static Chapter _returningFrom;
	internal static void ReturnToAlbum(Chapter species) => _returningFrom = species;

	public override void _Ready()
	{
		_resumeButton = GetNode<Button>("%ResumeButton");
		_chronicleButton = GetNode<Button>("%ChronicleButton");
		_millButton = GetNode<Button>("%MillButton");
		_gardenButton = GetNode<Button>("%GardenButton");
		_player = GetNode<MenuMusicPlayer>("MenuMusicPlayer");
		_playButton = GetNodeOrNull<Button>("%PlayButton");
		_tutorialButton = GetNodeOrNull<Button>("%TutorialButton");
		_achievementsButton = GetNodeOrNull<Button>("%AchievementsButton");
		_encyclopediaButton = GetNodeOrNull<Button>("%EncyclopediaButton");
		_settingsButton = GetNodeOrNull<Button>("%SettingsButton");
		_quitButton = GetNodeOrNull<Button>("%QuitButton");
		_errorLabel = GetNodeOrNull<Label>("%MenuErrorLabel");
		_encyclopediaMenu = GetNodeOrNull<EncyclopediaMenu>("EncyclopediaMenu");
		_achievementMenu = GetNodeOrNull<AchievementMenu>("AchievementMenu");
		_settingsMenu = GetNodeOrNull<SettingsMenu>("SettingsMenu");
		_menuMargin = GetNode<MarginContainer>("MenuMargin");
		_musicToggle = GetNode<TextureButton>("%MusicToggle");
		_soundToggle = GetNode<TextureButton>("%SoundToggle");

		if (!AreRequiredNodesAvailable())
			return;

		_save = ForestSave.Load();
		_resumeButton.Visible = _save != null;
		if (_save != null)
		{
			_resumeButton.Text = _save.Recovered ? $"Sicherung  ·  Tag {_save.Round}" : $"Fortsetzen  ·  Tag {_save.Round}";
			_resumeButton.TooltipText = $"{_save.Plan.Title}   ·   {_save.Water} Wasser" +
				(_save.Recovered ? "\nSpielstand beschädigt. Die letzte Sicherung ist verfügbar." : "");
		}
		ForestUI.Style(_resumeButton, 32, true);
		ForestUI.Style(_chronicleButton, 33, _save == null);
		ForestUI.Style(_playButton, 29, quiet:true);
		foreach (Button button in new[] { _tutorialButton, _encyclopediaButton, _achievementsButton, _settingsButton, _quitButton })
			ForestUI.Style(button, 30, quiet: true);

		var millSave = ForestSave.Load(mill:true);
		if (millSave != null) _millButton.Text = $"Mühlenjahr   ·   Tag {millSave.Round}";
		ForestUI.Style(_millButton, 30);
		var wheel = MillSymbol.Put(_millButton, MillSymbol.Mark.Wheel, ForestUI.Gold, 18, 12, 49);
		_millButton.MouseEntered += wheel.Spin;
		_millButton.FocusEntered += wheel.Spin;
		_millButton.TooltipText = "Vier Jahreszeiten am Fluss. Eigener Speicherplatz.";
		var millBook = new MillBook { Name = "MillBook" };
		AddChild(millBook);
		millBook.Selected += Launch;
		millBook.Closed += () =>
		{
			SetMenuButtonsDisabled(false);
			_millButton.GrabFocus();
		};
		_millButton.Pressed += () =>
		{
			SetMenuButtonsDisabled(true);
			millBook.Open(millSave);
		};

		ForestUI.Style(_gardenButton,30);
		MillSymbol.Put(_gardenButton,MillSymbol.Mark.Sprout,ForestUI.Mint,19,10,49);
		_gardenButton.TooltipText = "Eine eigene Insel zum Gestalten und acht Wasserrätsel in der Mühlenwerkstatt.";
		var gardens = new GardenBook { Name = "Gardens" };
		AddChild(gardens);
		gardens.Selected += (slot,gift) =>
		{
			GameManager.PrepareGarden(slot,gift);
			StartNewGame();
		};
		gardens.Closed += () =>
		{
			SetMenuButtonsDisabled(false);
			_gardenButton.GrabFocus();
		};
		_gardenButton.Pressed += () =>
		{
			SetMenuButtonsDisabled(true);
			gardens.Open();
		};

		_picker = new ChapterPicker { Name = "ChapterPicker" };
		AddChild(_picker);
		_picker.Selected += plan => Launch(plan);
		_picker.Revisit += visit => Launch(new RunPlan(visit.Species),visit.Scene);
		_picker.Closed += () =>
		{
			SetMenuButtonsDisabled(false);
			_chronicleButton.GrabFocus();
		};
		_resumeButton.Pressed += () => Launch(_save.Plan, _save);
		_chronicleButton.Pressed += () =>
		{
			SetMenuButtonsDisabled(true);
			_picker.Open();
		};
		_fireflies = new CpuParticles2D
		{
			Name = "Glühwürmchen", Amount = 38, Lifetime = 9, Preprocess = 9,
			Randomness = 0.6f, Texture = GD.Load<Texture2D>("res://assets/ui/decor/mote.svg"),
			EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
			Direction = Vector2.Up, Spread = 55, Gravity = new(0, -0.5f),
			InitialVelocityMin = 6, InitialVelocityMax = 18, ScaleAmountMin = 0.18f,
			ScaleAmountMax = 0.62f, ColorRamp = new Gradient
			{
				Offsets = new[] { 0f, 0.2f, 0.75f, 1f },
				Colors = new[] { Colors.Transparent, Colors.White, Colors.White, Colors.Transparent }
			}
		};
		AddChild(_fireflies);
		MoveChild(_fireflies, 2);
		GetViewport().SizeChanged += UpdateMenuLayout;
		UpdateMenuLayout();
		_player.MuteRequested += OnMusicMuteToggled;
		_musicToggle.Toggled += OnMusicMuteToggled;
		_soundToggle.Toggled += OnSoundMuteToggled;
		UpdateAudioShortcuts();

		_playButton.Pressed += ChooseClassic;
		_tutorialButton.Pressed += StartTutorial;
		_achievementsButton.Pressed += OpenAchievements;
		_encyclopediaButton.Pressed += OpenEncyclopedia;
		_settingsButton.Pressed += OpenSettings;
		_quitButton.Pressed += QuitGame;
		_settingsMenu.Closed += OnSettingsClosed;
		_encyclopediaMenu.Closed += OnEncyclopediaClosed;
		_achievementMenu.Closed += OnAchievementsClosed;

		if (SceneTransition.Instance != null)
			SceneTransition.Instance.SceneChangeFailed += OnSceneChangeFailed;

		ShowPendingStartError();
		if (_returningFrom != Chapter.Classic)
		{
			SetMenuButtonsDisabled(true);
			_picker.ShowAlbum(_returningFrom);
			_returningFrom = Chapter.Classic;
		}
		else (_save != null ? _resumeButton : _chronicleButton).GrabFocus();
	}

	public static void SetPendingStartError(string message)
	{
		_pendingStartError = message ?? "";
	}

	public override void _ExitTree()
	{
		GetViewport().SizeChanged -= UpdateMenuLayout;
		if (_player != null)
			_player.MuteRequested -= OnMusicMuteToggled;
		if (_musicToggle != null)
			_musicToggle.Toggled -= OnMusicMuteToggled;
		if (_soundToggle != null)
			_soundToggle.Toggled -= OnSoundMuteToggled;
		if (_playButton != null)
			_playButton.Pressed -= ChooseClassic;
		if (_tutorialButton != null)
			_tutorialButton.Pressed -= StartTutorial;
		if (_achievementsButton != null)
			_achievementsButton.Pressed -= OpenAchievements;
		if (_encyclopediaButton != null)
			_encyclopediaButton.Pressed -= OpenEncyclopedia;
		if (_settingsButton != null)
			_settingsButton.Pressed -= OpenSettings;
		if (_quitButton != null)
			_quitButton.Pressed -= QuitGame;
		if (_settingsMenu != null)
			_settingsMenu.Closed -= OnSettingsClosed;
		if (_encyclopediaMenu != null)
			_encyclopediaMenu.Closed -= OnEncyclopediaClosed;
		if (_achievementMenu != null)
			_achievementMenu.Closed -= OnAchievementsClosed;
		if (SceneTransition.Instance != null)
			SceneTransition.Instance.SceneChangeFailed -= OnSceneChangeFailed;
	}

	private void ChooseClassic()
	{
		SetMenuButtonsDisabled(true);
		_picker.Choose(default, false);
	}

	private void Launch(RunPlan plan, ForestSave save = null)
	{
		GameManager.PrepareRun(plan, save);
		StartNewGame();
	}

	private void UpdateMenuLayout()
	{
		Vector2 viewportSize = GetViewportRect().Size;
		if (viewportSize.X <= 0.0f || viewportSize.Y <= 0.0f)
			return;

		float scale = Mathf.Min(viewportSize.X / 1500f, viewportSize.Y / 1080f);
		_fireflies.Position = viewportSize * new Vector2(0.61f, 0.64f);
		_fireflies.EmissionRectExtents = viewportSize * new Vector2(0.42f, 0.33f);
		_menuMargin.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
		_menuMargin.Size = new Vector2(600, viewportSize.Y / scale);
		_menuMargin.Scale = Vector2.One * scale;
		_menuMargin.Position = new Vector2(Mathf.Max(18, viewportSize.X * 0.195f - 300f * scale), 0);
	}

	private void OnMusicMuteToggled(bool muted)
	{
		_settingsMenu.SetMusicMuted(muted);
		UpdateAudioShortcuts();
	}

	private void OnSoundMuteToggled(bool muted)
	{
		_settingsMenu.SetMasterMuted(muted);
		UpdateAudioShortcuts();
	}

	private void UpdateAudioShortcuts()
	{
		if (_musicToggle == null || _soundToggle == null)
			return;

		int musicBus = AudioServer.GetBusIndex("Music");
		int masterBus = AudioServer.GetBusIndex("Master");
		_musicToggle.SetPressedNoSignal(musicBus >= 0 && AudioServer.IsBusMute(musicBus));
		_soundToggle.SetPressedNoSignal(masterBus >= 0 && AudioServer.IsBusMute(masterBus));
		_musicToggle.TooltipText = _musicToggle.ButtonPressed
			? "Musik einschalten" : "Musik stummschalten";
		_soundToggle.TooltipText = _soundToggle.ButtonPressed
			? "Stummschaltung aufheben" : "Gesamten Ton stummschalten";
	}

	private bool AreRequiredNodesAvailable()
	{
		if (_playButton != null && _tutorialButton != null &&
			_achievementsButton != null && _encyclopediaButton != null &&
			_settingsButton != null && _quitButton != null &&
			_errorLabel != null && _achievementMenu != null && _settingsMenu != null &&
			_encyclopediaMenu != null)
		{
			return true;
		}

		GD.PushError("MainMenu: Mindestens ein benötigter Menü-Node fehlt.");
		return false;
	}

	private void StartNewGame()
	{
		string targetScene = ResourceLoader.Exists(LoadingScenePath)
			? LoadingScenePath
			: GameScenePath;
		if (!ResourceLoader.Exists(targetScene))
		{
			ShowError($"Die Zielszene fehlt: {targetScene}");
			return;
		}

		ChangeToGameScene(targetScene);
	}

	private void StartTutorial()
	{
		string targetScene = ResourceLoader.Exists(LoadingScenePath)
			? LoadingScenePath
			: GameScenePath;
		if (!ResourceLoader.Exists(targetScene))
		{
			ShowError($"Die Zielszene fehlt: {targetScene}");
			return;
		}

		GameManager.ReplayTutorialOnNextStart();
		ChangeToGameScene(targetScene);
	}

	private void ChangeToGameScene(string targetScene)
	{
		if (_isChangingScene)
			return;

		_isChangingScene = true;
		SetMenuButtonsDisabled(true);

		if (SceneTransition.Instance != null)
		{
			SceneTransition.Instance.ChangeScene(targetScene);
			return;
		}

		Error error = GetTree().ChangeSceneToFile(targetScene);
		if (error == Error.Ok)
			return;

		_isChangingScene = false;
		GameManager.ClearTutorialSkipRequest();
		SetMenuButtonsDisabled(false);
		ShowError($"Szenenwechsel fehlgeschlagen: {error}");
	}

	private void OnSceneChangeFailed(string scenePath, string reason)
	{
		if (!_isChangingScene ||
			(scenePath != LoadingScenePath && scenePath != GameScenePath))
		{
			return;
		}

		_isChangingScene = false;
		GameManager.ClearTutorialSkipRequest();
		SetMenuButtonsDisabled(false);
		ShowError($"Szenenwechsel fehlgeschlagen: {reason}");
	}

	private void OpenSettings()
	{
		SetMenuButtonsDisabled(true);
		_settingsMenu.Open();
	}

	private void OpenAchievements()
	{
		SetMenuButtonsDisabled(true);
		_achievementMenu.Open();
	}

	private void OpenEncyclopedia()
	{
		SetMenuButtonsDisabled(true);
		_encyclopediaMenu.Open();
	}

	private void OnSettingsClosed()
	{
		SetMenuButtonsDisabled(false);
		_settingsButton.GrabFocus();
		UpdateAudioShortcuts();
	}

	private void OnEncyclopediaClosed()
	{
		SetMenuButtonsDisabled(false);
		_encyclopediaButton.GrabFocus();
	}

	private void OnAchievementsClosed()
	{
		SetMenuButtonsDisabled(false);
		_achievementsButton.GrabFocus();
	}

	private void QuitGame()
	{
		SceneTransition.Instance.RequestQuit();
	}

	private void ShowError(string message)
	{
		_errorLabel.Text = message;
		_errorLabel.Show();
		GD.PushError($"MainMenu: {message}");
	}

	private void ClearError()
	{
		_errorLabel.Text = "";
		_errorLabel.Hide();
	}

	private void ShowPendingStartError()
	{
		if (string.IsNullOrWhiteSpace(_pendingStartError))
		{
			ClearError();
			return;
		}

		string message = _pendingStartError;
		_pendingStartError = "";
		ShowError(message);
	}

	private void SetMenuButtonsDisabled(bool disabled)
	{
		_resumeButton.Disabled = disabled;
		_chronicleButton.Disabled = disabled;
		_millButton.Disabled = disabled;
		_gardenButton.Disabled = disabled;
		_menuMargin.Visible = !disabled;
		_player.Visible = !disabled;
		_playButton.Disabled = disabled;
		_tutorialButton.Disabled = disabled;
		_achievementsButton.Disabled = disabled;
		_encyclopediaButton.Disabled = disabled;
		_settingsButton.Disabled = disabled;
		_quitButton.Disabled = disabled;
		_musicToggle.Disabled = disabled;
		_soundToggle.Disabled = disabled;
	}
}
