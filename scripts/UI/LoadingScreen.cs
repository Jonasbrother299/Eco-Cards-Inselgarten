using Godot;

public partial class LoadingScreen : Control
{
	// Only retain the immutable scene template. Instantiating a fresh
	// board avoids recycling node state while keeping imported resources
	// alive across restarts, album visits and changes of garden.
	private static PackedScene _island;
	// The menu can be the last scene after any number of visits. Release
	// the retained template while the renderer can still retire its assets.
	internal static void ReleaseIsland()
	{
		_island?.Dispose();
		_island = null;
	}

	private bool _warm;
	private const string GameScenePath = "res://scenes/Main.tscn";
	private const string MainMenuScenePath = "res://scenes/UI/MainMenu.tscn";
	private const float MinimumDisplayTime = 0.65f;
	private const float ResourceLoadProgressShare = 0.9f;
	private const float ProgressCatchUpPerSecond = 3.0f;
	private const float SceneFadeDuration = 0.55f;
	private const int SceneRenderFramesBeforeReveal = 2;
	private const float TipDisplayDuration = 6.0f;
	private static readonly string[] LoadingTips =
	{
		"Wähle mit 1–3 eine Karte und mit den Pfeiltasten ein Feld. Enter pflanzt.",
		"Mit Strg+Z holst du die letzte Pflanze des Tages zurück auf die Hand.",
		"Mit Tab öffnest du das Waldtagebuch und siehst die Wasserbilanz.",
		"Teste mit B deine ganze Hand und sieh bis zu fünf Tage voraus.",
		"Mit R siehst du im Verlauf, was dir Wasser gebracht hat.",
		"Die Leertaste beendet den Tag. Drücke sie erneut, um die Nacht zu überspringen.",
		"Mit Pos1 kehrst du zur Übersicht über die Insel zurück.",
		"Mit Esc brichst du eine Auswahl ab oder öffnest die Pause.",
		"In der Chronik kannst du ab Tag 3 mit T eine Handkarte tauschen.",
		"Mit der Schaufel holst du falsch platzierte Pflanzen als Karte zurück.",
		"Im Lexikon findest du alle Pflanzen, Wetterereignisse und Tiere.",
		"Mit L wählst du auf der Lichtkarte auch Felder unter dem Blätterdach.",
		"Moos sammelt Wasser, sobald es ausgewachsen ist.",
		"Ausgewachsene Blumen fördern die Ausbreitung ihrer Nachbarn.",
		"Pilze können die Wasserproduktion benachbarter Pflanzen erhöhen."
	};

	private static readonly string[] MillTips =
	{
		"Ein Jahr dauert 20 Tage. Nach jeweils fünf Tagen beginnt die nächste Jahreszeit.",
		"Mit M besuchst du die Mühle. Die Pfeiltasten blättern im Jahreskalender.",
		"Mit G verstellst du das Wehr. Die Einstellung bleibt, bis du sie wieder änderst.",
		"Jedes Siegel bringt 1 Kraft extra und einen Wimpel an der Mühle.",
		"Mit B kannst du bis zu drei Pflanzen und das Wehr zusammen testen.",
		"Mahle bei Überschuss. Wenn das Wasser knapp wird, staue den Bach.",
		"Mit G in der Fotokamera kannst du deinen Wald als Bauplan für den Inselgarten mitnehmen."
	};

	private static readonly string[] GardenTips =
	{
		"Mit R drehst du Bank, Laterne, Brunnen und Rosenbogen.",
		"Mit F zündest du im Abendlicht die Laternen an.",
		"Halte Umschalt gedrückt und ziehe mit der Maus für ganze Beete.",
		"Strg und ein Mausklick übernehmen Werkzeug und Ausrichtung vom gewählten Feld.",
		"F1 zeigt dir alle Gartenwerkzeuge.",
		"Mit Tab gehst du im Garten spazieren. Neben einer Bank setzt du dich mit E.",
		"Speichere mit P eine Postkarte mit Bauplan. Das Foto lässt sich später wieder öffnen.",
		"Dein Garten wird nach jeder Änderung automatisch gespeichert.",
		"Mit Strg+Z nimmst du einen Schritt zurück, mit Strg+Y holst du ihn wieder.",
		"Wähle einen Steinweg und verbinde benachbarte Felder. Die Platten passen sich an."
	};
	private string[] _tips;

	private Label _statusLabel;
	private ProgressBar _progressBar;
	private Control _layout;
	private readonly Godot.Collections.Array _loadProgress = new();
	private float _elapsedTime;
	private float _tipElapsedTime;
	private int _tipIndex;
	private float _displayedProgress;
	private ulong _resourceLoadStartedUsec;
	private int _lastLoggedProgressBucket = -10;
	private bool _resourceLoadFinishedLogged;
	private bool _isChangingScene;

	public override void _EnterTree()
	{
		Resized += UpdateLayout;
	}

	public override void _Ready()
	{
		LoadProfiler.StartSession();
		_statusLabel = GetNode<Label>("%StatusLabel");
		_progressBar = GetNode<ProgressBar>("%ProgressBar");
		_layout = GetNode<Control>("Layout");
		UpdateLayout();
		_tips = GameManager.GardenRequested ? GardenTips : GameManager.MillRequested ? MillTips : LoadingTips;
		_tipIndex = GD.RandRange(0, _tips.Length - 1);
		_statusLabel.Text = _tips[_tipIndex];

		_resourceLoadStartedUsec = LoadProfiler.BeginPhase(
			"Main.tscn einschließlich Abhängigkeiten laden");
		_warm = GodotObject.IsInstanceValid(_island);
		if (_warm) return;

		ulong requestStartedUsec = LoadProfiler.BeginPhase(
			"Asynchrone Ladeanfrage starten");
		Error error = ResourceLoader.LoadThreadedRequest(
			GameScenePath,
			"PackedScene");
		LoadProfiler.EndPhase(
			"Asynchrone Ladeanfrage starten",
			requestStartedUsec);
		if (error != Error.Ok)
		{
			ReturnToMainMenu(
				$"Spielwelt konnte nicht geladen werden: {error}");
			return;
		}
	}

	public override void _ExitTree()
	{
		Resized -= UpdateLayout;
	}

	private void UpdateLayout()
	{
		if (_layout == null || Size.X <= 0.0f || Size.Y <= 0.0f)
			return;

		float scale = Mathf.Min(Size.X / 1920.0f, Size.Y / 1080.0f);
		_layout.Size = Size / scale;
		_layout.Scale = Vector2.One * scale;
	}

	public override void _Process(double delta)
	{
		if (_isChangingScene)
			return;

		_elapsedTime += (float)delta;
		UpdateTip((float)delta);
		_loadProgress.Clear();
		ResourceLoader.ThreadLoadStatus loadStatus = _warm
			? ResourceLoader.ThreadLoadStatus.Loaded
			: ResourceLoader.LoadThreadedGetStatus(
				GameScenePath,
				_loadProgress);

		switch (loadStatus)
		{
			case ResourceLoader.ThreadLoadStatus.InProgress:
				float progress = _loadProgress.Count > 0
					? Mathf.Clamp(_loadProgress[0].AsSingle(), 0.0f, 1.0f)
					: 0.0f;
				LogResourceProgress(progress);
				UpdateDisplayedProgress(progress, (float)delta);
				break;
			case ResourceLoader.ThreadLoadStatus.Loaded:
				if (!_resourceLoadFinishedLogged)
				{
					_resourceLoadFinishedLogged = true;
					LoadProfiler.EndPhase(
						"Main.tscn einschließlich Abhängigkeiten laden",
						_resourceLoadStartedUsec);
				}

				CompleteDisplayedProgress();
				if (_elapsedTime >= (_warm ? 0.18f : MinimumDisplayTime))
					OpenGameScene();
				break;
			case ResourceLoader.ThreadLoadStatus.Failed:
			case ResourceLoader.ThreadLoadStatus.InvalidResource:
				ReturnToMainMenu(
					$"Spielwelt konnte nicht geladen werden: {loadStatus}");
				break;
		}
	}

	private void LogResourceProgress(float progress)
	{
		int progressBucket = Mathf.Clamp(
			Mathf.FloorToInt(progress * 10.0f) * 10,
			0,
			100);
		if (progressBucket <= _lastLoggedProgressBucket)
			return;

		_lastLoggedProgressBucket = progressBucket;
		LoadProfiler.Mark($"Ressourcenladen: {progressBucket} %");
	}

	private void CompleteDisplayedProgress()
	{
		_displayedProgress = 1.0f;
		_progressBar.Value = 100.0f;
	}

	private void UpdateDisplayedProgress(float resourceProgress, float delta)
	{
		float timeProgress = Mathf.Clamp(
			_elapsedTime / MinimumDisplayTime,
			0.0f,
			1.0f);
		float targetProgress = Mathf.Min(resourceProgress, timeProgress) *
			ResourceLoadProgressShare;
		_displayedProgress = Mathf.MoveToward(
			_displayedProgress,
			targetProgress,
			ProgressCatchUpPerSecond * delta);

		_progressBar.Value = _displayedProgress * 100.0f;
	}

	private void UpdateTip(float delta)
	{
		_tipElapsedTime += delta;
		if (_tipElapsedTime < TipDisplayDuration)
			return;

		_tipElapsedTime %= TipDisplayDuration;
		_tipIndex = (_tipIndex + 1) % _tips.Length;
		_statusLabel.Text = _tips[_tipIndex];
	}

	private async void OpenGameScene()
	{
		_isChangingScene = true;
		ulong phaseStartedUsec = LoadProfiler.BeginPhase(
			"Geladene PackedScene übernehmen");
		if (!_warm)
			_island = ResourceLoader.LoadThreadedGet(GameScenePath) as PackedScene;
		PackedScene gameScene = _island;
		LoadProfiler.EndPhase(
			"Geladene PackedScene übernehmen",
			phaseStartedUsec);
		if (gameScene == null)
		{
			ReturnToMainMenu("Die geladene Spielwelt ist ungültig.");
			return;
		}

		phaseStartedUsec = LoadProfiler.BeginPhase(
			"Main.tscn instanziieren");
		Node gameRoot = gameScene.Instantiate();
		LoadProfiler.EndPhase(
			"Main.tscn instanziieren",
			phaseStartedUsec);
		if (gameRoot == null)
		{
			ReturnToMainMenu("Die Spielwelt konnte nicht aufgebaut werden.");
			return;
		}

		SceneTree tree = GetTree();
		Window root = tree.Root;
		phaseStartedUsec = LoadProfiler.BeginPhase(
			"Spielwelt in SceneTree einhängen und _Ready ausführen");
		var game = gameRoot.GetNodeOrNull<GameManager>("GameManager");
		game?.SelectGardenScene(gameRoot);
		game?.SetLoading(true);
		root.AddChild(gameRoot);
		tree.CurrentScene = gameRoot;
		LoadProfiler.EndPhase(
			"Spielwelt in SceneTree einhängen und _Ready ausführen",
			phaseStartedUsec);

		phaseStartedUsec = LoadProfiler.BeginPhase(
			"Ladebildschirm für Übergang vorbereiten");
		CanvasLayer fadeLayer = new CanvasLayer
		{
			Layer = 1000
		};
		root.AddChild(fadeLayer);
		Reparent(fadeLayer, false);

		_progressBar.Value = 100.0f;
		LoadProfiler.EndPhase(
			"Ladebildschirm für Übergang vorbereiten",
			phaseStartedUsec);

		phaseStartedUsec = LoadProfiler.BeginPhase(
			"Erste gerenderte Bilder der Spielwelt");
		for (int frame = 0; frame < SceneRenderFramesBeforeReveal; frame++)
		{
			await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
			if (DisplayServer.GetName() != "headless")
				await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
		}
		LoadProfiler.EndPhase(
			"Erste gerenderte Bilder der Spielwelt",
			phaseStartedUsec);

		if (GodotObject.IsInstanceValid(game)) game.ShowGardenOffer();

		phaseStartedUsec = LoadProfiler.BeginPhase(
			"Ladebildschirm ausblenden");
		// An album visit starts paused at the first pose.
		Tween fadeTween = CreateTween().SetPauseMode(Tween.TweenPauseMode.Process);
		fadeTween.SetTrans(Tween.TransitionType.Cubic);
		fadeTween.SetEase(Tween.EaseType.InOut);
		fadeTween.TweenProperty(
			this,
			"modulate:a",
			0.0f,
			_warm ? 0.34f : SceneFadeDuration);
		await ToSignal(fadeTween, Tween.SignalName.Finished);
		LoadProfiler.EndPhase(
			"Ladebildschirm ausblenden",
			phaseStartedUsec);
		fadeLayer.QueueFree();
		if (GodotObject.IsInstanceValid(game))
			game.SetLoading(false);
		LoadProfiler.FinishSession("Ladevorgang abgeschlossen");
	}

	private void ReturnToMainMenu(string message)
	{
		_isChangingScene = true;
		LoadProfiler.FinishSession($"Ladevorgang abgebrochen: {message}");
		MainMenu.SetPendingStartError(message);
		GD.PushError($"LoadingScreen: {message}");

		Error error = GetTree().ChangeSceneToFile(MainMenuScenePath);
		if (error == Error.Ok)
			return;

		_isChangingScene = false;
		_statusLabel.Text = message;
		_statusLabel.AddThemeColorOverride(
			"font_color",
			new Color(1.0f, 0.58f, 0.48f));
		GD.PushError($"LoadingScreen: Rückkehr zum Hauptmenü fehlgeschlagen: {error}");
	}
}
