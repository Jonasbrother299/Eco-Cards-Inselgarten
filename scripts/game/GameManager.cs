using Godot;
using System;
using System.Collections.Generic;

public partial class GameManager : Node
{
	private enum TutorialStartMode
	{
		ProfileDefault,
		SkipOnce,
		ForceOnce
	}

	private const float PointerClickThreshold = 6.0f;
	private const int MassPlantDeathThreshold = 10;
	private static TutorialStartMode _tutorialStartMode;
	private static RunPlan _nextPlan;
	internal static bool MillRequested => _nextPlan.IsMill;
	private static ForestSave _resume;
	private bool _tutorialRun;
	private int _visitDay;
	private bool InAlbum => _visitDay > 0;
	internal int DisplayDay => InAlbum ? _visitDay : _turnManager.State.CurrentRound;
	private bool _saveFailed;
	private bool _rotateSave;
	private bool _loading;
	private bool _inBackground;
	private ulong? _playingSince;
	public List<AchievementDefinition> FinalAchievements { get; } = new();
	public bool StatisticsFailed { get; private set; }

	public static void PrepareRun(RunPlan plan, ForestSave resume = null)
	{
		_gardenRequest = null;
		_nextPlan = plan;
		_resume = resume;
		SkipTutorialOnNextStart();
	}

	public bool IsPractice => _tutorialRun;
	public bool SaveFailed => _saveFailed;
	public bool CanFinishDay => !TutorialVisible || _tutorialManager.CanEndTurn();

	public void PrepareRestart()
	{
		if (_tutorialRun)
			ReplayTutorialOnNextStart();
		else
			PrepareRun(_turnManager.Plan);
	}

	public override void _Notification(int what)
	{
		switch ((long)what)
		{
			case NotificationWMCloseRequest:
				SaveRun();
				break;
			case NotificationApplicationFocusIn:
			case NotificationApplicationFocusOut:
				_inBackground = what == NotificationApplicationFocusOut;
				UpdatePlayTime();
				break;
			case NotificationPaused:
			case NotificationUnpaused:
				UpdatePlayTime();
				break;
		}
	}

	internal void SetLoading(bool visible)
	{
		_loading = visible;
		if (InAlbum && _visitor != null) _visitor.WaitForReveal(visible);
		UpdatePlayTime();
	}

	// Frame delta is capped by the physics catch-up limit. Instead, account
	// for each active interval once, on a pause, save or completed turn.
	private void UpdatePlayTime()
	{
		if (InAlbum || !IsInsideTree() || _turnManager?.State is not { IsGameOver: false } state)
		{
			_playingSince = null;
			return;
		}
		ulong now = Time.GetTicksUsec();
		if (_playingSince is ulong start)
			state.PlayTimeSeconds += (now - start) / 1_000_000.0;
		_playingSince = _loading || _inBackground || GetTree().Paused ? null : now;
	}

	internal void SaveRun()
	{
		if (InAlbum || _tutorialRun || _turnManager?.State == null || _turnManager.State.IsGameOver)
			return;
		UpdatePlayTime();
		bool success = _turnManager.Capture().Write(_rotateSave);
		if (success)
			_rotateSave = true;
		if (!success && !_saveFailed)
			_gameHub?.Notice("Speichern fehlgeschlagen", ForestUI.Danger);
		_saveFailed = !success;
	}

	public event Action<HexTile> TileInformationRequested;

	private BoardManager _boardManager;
	private TurnManager _turnManager;
	private CameraRigController _cameraRig;
	private HexTile _mainTreeTile;
	private CardHandUI _cardHand;
	private GameHub _gameHub;
	private BaseButton _endTurnButton;
	private BaseButton _discardHandButton;
	private BaseButton _shovelButton;
	private TextureRect _shovelCursor;
	private HexTile _currentPreviewTile;
	private TutorialManager _tutorialManager;
	private readonly GlobalStatisticsManager _statisticsManager = new();
	private readonly DeveloperProfileSettings _profileSettings = new();
	private readonly HashSet<int> _recordedMassPlantDeathRounds = new();
	private string _lastDebugMessage = "";
	private bool _isCardDragActive;
	private bool _isShovelDragActive;
	private bool _isDayNightPresentationLocked;
	private bool _isPlantInspectionLocked;
	private bool _isTileClickCandidate;
	private Vector2 _tileClickPressPosition;
	private bool _hasRecordedCompletedGame;

	public override void _Ready()
	{
		CallDeferred(nameof(SetupGame));
	}

	private void SetupGame()
	{
		ulong totalStartedUsec = LoadProfiler.BeginPhase(
			"GameManager.SetupGame gesamt");
		ulong phaseStartedUsec = LoadProfiler.BeginPhase(
			"Spielsysteme finden");
		_boardManager = GetNodeOrNull<BoardManager>("../BoardManager");
		_turnManager = GetNodeOrNull<TurnManager>("../TurnManager");
		LoadProfiler.EndPhase("Spielsysteme finden", phaseStartedUsec);

		if (_boardManager == null)
		{
			LoadProfiler.EndPhase(
				"GameManager.SetupGame gesamt",
				totalStartedUsec);
			GD.PrintErr("BoardManager not found. Make sure the node is named BoardManager.");
			return;
		}

		if (_turnManager == null)
		{
			LoadProfiler.EndPhase(
				"GameManager.SetupGame gesamt",
				totalStartedUsec);
			GD.PrintErr("TurnManager not found. Make sure the node is named TurnManager.");
			return;
		}

		if (_gardenSlot != null)
		{
			StartGarden();
			LoadProfiler.EndPhase("GameManager.SetupGame gesamt",totalStartedUsec);
			return;
		}

		phaseStartedUsec = LoadProfiler.BeginPhase(
			"Rundenmanager und UI verbinden");
		_turnManager.Setup(_boardManager);
		ConnectGameHub();
		// Set up the HUD before the first turn and the first tutorial prompt.
		_gameHub.SetupEventDisplay();
		ConnectRoundResolution();
		ConnectCardHand();
		_guide = new PlacementGuide { Name = "PlacementGuide" };
		_gameHub.AddChild(_guide);
		_gameHub.MoveChild(_guide, 0);
		ConnectEndTurnButton();
		ConnectDiscardHandButton();
		ConnectShovelTool();
		LoadProfiler.EndPhase(
			"Rundenmanager und UI verbinden",
			phaseStartedUsec);

		phaseStartedUsec = LoadProfiler.BeginPhase(
			"Neuen Spielstand vorbereiten");
		_recordedMassPlantDeathRounds.Clear();
		_hasRecordedCompletedGame = false;
		bool shouldStartTutorial = ShouldStartTutorial();
		_tutorialRun = shouldStartTutorial;
		var plan = _nextPlan;
		var resume = _resume;
		_visitDay = resume?.VisitDay ?? 0;
		_nextPlan = default;
		_resume = null;
		_turnManager.ResetProgressStateForNewGame();
		if (!shouldStartTutorial)
		{
			_turnManager.Config.EventsUnlocked = true;
			_turnManager.Config.ForceRainAsFirstEvent = false;
		}
		LoadProfiler.EndPhase(
			"Neuen Spielstand vorbereiten",
			phaseStartedUsec);

		phaseStartedUsec = LoadProfiler.BeginPhase("Spiel starten");
		if (plan.HasBridge)
			_trail = new WildlifeTrail(_boardManager, GetNodeOrNull<StylizedBridgeController>("../Waldbruecke"), plan.Chapter);
		if (plan.IsMill && _trail?.LandingTile != null)
		{
			_mill = new WaterMill();
			_mill.Build(_trail);
		}
		_turnManager.StartGame(plan, resume);
		if (_turnManager.HabitatFound)
			CreateVisitor(true);
		LoadProfiler.EndPhase("Spiel starten", phaseStartedUsec);

		phaseStartedUsec = LoadProfiler.BeginPhase("Startbaum platzieren");
		PlaceStarterOak();
		_rotateSave = resume is { Recovered: false };
		if (!_rotateSave)
			SaveRun();
		LoadProfiler.EndPhase("Startbaum platzieren", phaseStartedUsec);

		phaseStartedUsec = LoadProfiler.BeginPhase(
			"Kamera und Spielanzeigen aktualisieren");
		ConfigureCameraRig();
		RefreshGameInterfaces();
		if (InAlbum)
		{
			_visitor.Visit(BackToAlbum,"Waldalbum");
			_visitor.WaitForReveal(_loading);
		}
		LoadProfiler.EndPhase(
			"Kamera und Spielanzeigen aktualisieren",
			phaseStartedUsec);

		phaseStartedUsec = LoadProfiler.BeginPhase("Tutorial starten");
		if (shouldStartTutorial)
			StartTutorial();
		LoadProfiler.EndPhase("Tutorial starten", phaseStartedUsec);
		LoadProfiler.EndPhase(
			"GameManager.SetupGame gesamt",
			totalStartedUsec);
		UpdatePlayTime();
	}

	public static void SkipTutorialOnNextStart()
	{
		_tutorialStartMode = TutorialStartMode.SkipOnce;
	}

	public static void ReplayTutorialOnNextStart()
	{
		_gardenRequest = null;
		_nextPlan = default;
		_resume = null;
		_tutorialStartMode = TutorialStartMode.ForceOnce;
	}

	public static void ClearTutorialSkipRequest()
	{
		_gardenRequest = null;
		_nextPlan = default;
		_resume = null;
		_tutorialStartMode = TutorialStartMode.ProfileDefault;
	}

	private bool ShouldStartTutorial()
	{
		TutorialStartMode startMode = ConsumeTutorialStartMode();
		if (startMode == TutorialStartMode.ForceOnce)
			return true;

		if (startMode == TutorialStartMode.SkipOnce)
			return false;

		try
		{
			return !_profileSettings.Load().HasSeenTutorial;
		}
		catch (Exception exception)
		{
			GD.PushWarning(
				$"GameManager: Tutorialstatus konnte nicht geladen werden: {exception.Message}");
			return true;
		}
	}

	private static TutorialStartMode ConsumeTutorialStartMode()
	{
		TutorialStartMode startMode = _tutorialStartMode;
		_tutorialStartMode = TutorialStartMode.ProfileDefault;
		return startMode;
	}

	private void ConnectCardHand()
	{
		CardHandUI cardHand = GetTree().CurrentScene.GetNodeOrNull<CardHandUI>(
			"UI/CanvasLayer/CardHand");

		if (cardHand == null)
		{
			GD.PrintErr("CardHandUI not found. Expected path: UI/CanvasLayer/CardHand");
			return;
		}

		if (_cardHand != cardHand)
		{
			if (_cardHand != null)
			{
				_cardHand.PlantCardDragged -= OnPlantCardDragged;
				_cardHand.PlantCardDragReleased -= OnPlantCardDragReleased;
				_cardHand.PlantCardDragCanceled -= OnPlantCardDragCanceled;
			}

			_cardHand = cardHand;
			_cardHand.PlantCardDragged += OnPlantCardDragged;
			_cardHand.PlantCardDragReleased += OnPlantCardDragReleased;
			_cardHand.PlantCardDragCanceled += OnPlantCardDragCanceled;
		}

		if (_turnManager?.State != null)
			_cardHand.SetCards(_turnManager.State.HandCards);

		GD.Print("GameManager connected to CardHandUI.");
	}

	public override void _Input(InputEvent inputEvent)
	{
		if (inputEvent is InputEventKey key && HandleKeys(key))
		{
			GetViewport().SetInputAsHandled();
			return;
		}
		if (_isPlantInspectionLocked)
			return;

		if (!_isShovelDragActive)
			return;

		if (inputEvent is InputEventMouseMotion mouseMotion)
		{
			UpdateShovelDrag(mouseMotion.Position);
			GetViewport().SetInputAsHandled();
			return;
		}

		if (inputEvent is InputEventMouseButton mouseButton)
		{
			if (mouseButton.ButtonIndex == MouseButton.Left && !mouseButton.Pressed)
			{
				FinishShovelDrag(mouseButton.Position);
				return;
			}

			if (mouseButton.ButtonIndex == MouseButton.Right && mouseButton.Pressed)
			{
				CancelShovelDrag();
				GetViewport().SetInputAsHandled();
			}

			return;
		}

		if (inputEvent is InputEventKey keyEvent &&
			keyEvent.Keycode == Key.Escape &&
			keyEvent.Pressed &&
			!keyEvent.Echo)
		{
			CancelShovelDrag();
			GetViewport().SetInputAsHandled();
		}
	}

	public override void _UnhandledInput(InputEvent inputEvent)
	{
		if (IsGameplayInputLocked || _isShovelDragActive)
			return;

		if (inputEvent is InputEventMouseMotion mouseMotion)
		{
			if (_isTileClickCandidate &&
				mouseMotion.Position.DistanceTo(_tileClickPressPosition) >
				GetPointerClickThreshold())
			{
				_isTileClickCandidate = false;
			}

			return;
		}

		if (inputEvent is not InputEventMouseButton mouseButton ||
			mouseButton.ButtonIndex != MouseButton.Left)
			return;

		if (mouseButton.Pressed)
		{
			_isTileClickCandidate = CanFocusTileFromMouse();
			_tileClickPressPosition = mouseButton.Position;

			if (!mouseButton.DoubleClick || !_isTileClickCandidate)
				return;

			_isTileClickCandidate = false;
			HandleTileDoubleClick(mouseButton.Position);
			return;
		}

		bool shouldRequestInformation =
			_isTileClickCandidate &&
			mouseButton.Position.DistanceTo(_tileClickPressPosition) <=
			GetPointerClickThreshold() &&
			CanFocusTileFromMouse();
		_isTileClickCandidate = false;

		if (!shouldRequestInformation)
			return;

		HexTile clickedTile = GetHexTileUnderMouse(mouseButton.Position);
		if (clickedTile == null ||
			clickedTile == _mainTreeTile ||
			clickedTile.Data?.Plant?.Definition?.Type == PlantType.Oak)
			return;

		TileInformationRequested?.Invoke(clickedTile);
	}

	private float GetPointerClickThreshold()
	{
		return _cameraRig != null
			? Mathf.Max(_cameraRig.DragThreshold, 0.0f)
			: PointerClickThreshold;
	}

	private void HandleTileDoubleClick(Vector2 mousePosition)
	{
		HexTile clickedTile = GetHexTileUnderMouse(mousePosition);
		if (clickedTile == null ||
			clickedTile == _mainTreeTile ||
			clickedTile.Data?.Plant == null ||
			clickedTile.Data.Plant.Definition.Type == PlantType.Oak)
			return;

		bool cameraChanged = _cameraRig.FocusTile(clickedTile);

		if (!cameraChanged)
			return;

		GetViewport().SetInputAsHandled();
	}

	public void SetDayNightPresentationInputLocked(bool isLocked)
	{
		if (_isDayNightPresentationLocked == isLocked)
			return;

		_isDayNightPresentationLocked = isLocked;
		ApplyGameplayInputLock();
	}

	public void SetPlantInspectionInputLocked(bool isLocked)
	{
		if (_isPlantInspectionLocked == isLocked)
			return;

		_isPlantInspectionLocked = isLocked;
		ApplyGameplayInputLock();
	}

	private bool IsGameplayInputLocked =>
		InAlbum || _isDayNightPresentationLocked || _isPlantInspectionLocked;

	private void ApplyGameplayInputLock()
	{
		bool isLocked = IsGameplayInputLocked;
		_cardHand?.SetInteractionEnabled(!isLocked);
		_cameraRig?.SetInteractionEnabled(!isLocked);

		if (isLocked)
		{
			_isTileClickCandidate = false;
			CancelShovelDrag();
			ClearCurrentPreview();
		}

		UpdateDiscardHandButtonState();
		UpdateShovelButtonState();
	}

	private void ConfigureCameraRig()
	{
		_cameraRig = GetTree().CurrentScene?.GetNodeOrNull<CameraRigController>(
			"CameraRig");

		if (_cameraRig == null)
		{
			GD.PrintErr("CameraRigController not found. Expected path: CameraRig");
			return;
		}

		HexCoord mainTreeCoord = new HexCoord(0, 0);
		if (_turnManager != null)
			_turnManager.TryGetMainTreeCoord(out mainTreeCoord);

		_mainTreeTile = _boardManager.GetTileView(mainTreeCoord);
		_cameraRig.ConfigureBoardContext(_boardManager, _mainTreeTile);
		if (_mill != null) _cameraRig.FrameMill(_gardenSlot!=null,
			_gardenSlot?.Plan is { } design && GardenShore.Occupied(design).Decks!=0);
	}

	public bool ContinueAfterVictory()
	{
		if (_turnManager?.ContinueAfterVictory() != true)
			return false;
		FinalAchievements.Clear();

		RefreshGameInterfaces();
		SaveRun();
		return true;
	}

	private void RefreshGameInterfaces()
	{
		_cardHand?.SetCards(_turnManager?.State?.HandCards);
		UpdateDiscardHandButtonState();
		UpdateShovelButtonState();

		Node currentScene = GetTree().CurrentScene;
		_gameHub?.RefreshFromRestoredState();

		DroughtWorldEffect droughtWorldEffect = currentScene?.GetNodeOrNull<
			DroughtWorldEffect>("WorldEnvironment");
		droughtWorldEffect?.RefreshFromRestoredState();
	}

	private void ConnectGameHub()
	{
		_gameHub = GetTree().CurrentScene?.GetNodeOrNull<GameHub>(
			"UI/CanvasLayer/GameHub");
	}

	private void ConnectRoundResolution()
	{
		if (_turnManager == null)
			return;

		_turnManager.RoundFullyResolved -= OnRoundFullyResolved;
		_turnManager.RoundFullyResolved += OnRoundFullyResolved;
		_turnManager.HabitatCompleted += WelcomeVisitor;
		_turnManager.GameEnded -= OnGameEnded;
		_turnManager.GameEnded += OnGameEnded;
	}

	private void OnRoundFullyResolved(RoundStatisticsEntry statisticsEntry)
	{
		if (_tutorialRun || statisticsEntry == null ||
			statisticsEntry.PlantsDiedThisRound < MassPlantDeathThreshold ||
			_recordedMassPlantDeathRounds.Contains(statisticsEntry.RoundNumber))
		{
			return;
		}

		if (TryRecordStatistics(
			() => _statisticsManager.RecordMassPlantDeath(statisticsEntry)))
		{
			_recordedMassPlantDeathRounds.Add(statisticsEntry.RoundNumber);
		}
	}

	private void OnGameEnded(GameState state)
	{
		if (InAlbum) return;
		// Stop the night tween before the player inspects the final board.
		_gameHub.RefreshFromRestoredState();
		CancelShovelDrag();
		UpdateShovelButtonState();
		if (!_tutorialRun)
		{
			ForestSave.Clear(_turnManager.Plan.IsMill);
			_rotateSave = false;
			if (state?.HasWon == true && !_turnManager.Plan.IsMill)
				ForestRecords.Record(_turnManager.Plan, state.CurrentRound);
		}

		if (_tutorialRun || state == null || _hasRecordedCompletedGame ||
			state.IsContinuingAfterVictory)
			return;

		if (TryRecordStatistics(
			() => _statisticsManager.RecordCompletedGame(
				_turnManager.CaptureCompletedGameStatistics())))
		{
			_hasRecordedCompletedGame = true;
		}
	}

	private bool TryRecordStatistics(
		Func<IReadOnlyList<AchievementDefinition>> recordStatistics)
	{
		try
		{
			IReadOnlyList<AchievementDefinition> newlyUnlocked = recordStatistics();
			if (_turnManager.State.IsGameOver)
				FinalAchievements.AddRange(newlyUnlocked);
			else if (newlyUnlocked.Count > 0)
				_gameHub.Notice($"Erfolg freigeschaltet · {newlyUnlocked[0].DisplayName}", ForestUI.Gold, 4);
			return true;
		}
		catch (Exception exception)
		{
			GD.PushError(
				$"GameManager: Die Statistik konnte nicht gespeichert werden: " +
				$"{exception.Message}");
			StatisticsFailed = true;
			_gameHub?.Notice("Statistik konnte nicht gespeichert werden.", ForestUI.Danger);
			return false;
		}
	}

	private bool CanFocusTileFromMouse()
	{
		if (IsGameplayInputLocked ||
			_cameraRig == null ||
			!_cameraRig.InteractionEnabled ||
			_isCardDragActive ||
			_isShovelDragActive ||
			_currentPreviewTile != null ||
			GetTree().Paused)
		{
			return false;
		}

		Control hoveredControl = GetViewport().GuiGetHoveredControl();
		return hoveredControl == null ||
			hoveredControl.MouseFilter != Control.MouseFilterEnum.Stop;
	}

	private void OnLessonChanged()
	{
		UpdateDiscardHandButtonState();
		UpdateShovelButtonState();
		_gameHub.UpdatePracticeMode();
	}

	private void StartTutorial()
	{
		Node currentScene = GetTree().CurrentScene;

		if (currentScene == null)
			return;

		TutorialOverlay overlay = currentScene.GetNodeOrNull<TutorialOverlay>(
			"UI/CanvasLayer/TutorialOverlay");

		if (overlay == null)
		{
			GD.PrintErr("TutorialOverlay not found. Expected path: UI/CanvasLayer/TutorialOverlay");
			return;
		}

		_tutorialManager = new TutorialManager();
		_tutorialManager.Name = "TutorialManager";
		currentScene.AddChild(_tutorialManager);
		_tutorialManager.LessonChanged += OnLessonChanged;
		_tutorialManager.Start(overlay, _boardManager, _cardHand, _turnManager, _guide);

		try
		{
			_profileSettings.MarkTutorialSeen();
		}
		catch (Exception exception)
		{
			GD.PushWarning(
				$"GameManager: Tutorialstatus konnte nicht gespeichert werden: {exception.Message}");
		}
	}

	public override void _ExitTree()
	{
		if (_turnManager != null)
		{
			_turnManager.RoundFullyResolved -= OnRoundFullyResolved;
			_turnManager.HabitatCompleted -= WelcomeVisitor;
			_turnManager.GameEnded -= OnGameEnded;
		}

		if (_cardHand != null)
		{
			_cardHand.PlantCardDragged -= OnPlantCardDragged;
			_cardHand.PlantCardDragReleased -= OnPlantCardDragReleased;
			_cardHand.PlantCardDragCanceled -= OnPlantCardDragCanceled;
		}
		if (_endTurnButton != null)
		{
			_endTurnButton.Pressed -= OnEndTurnButtonPressed;
		}

		if (_discardHandButton != null)
		{
			_discardHandButton.Pressed -= OnDiscardHandButtonPressed;
		}

		if (_shovelButton != null)
		{
			_shovelButton.ButtonDown -= OnShovelButtonDown;
		}
	}

	private void ConnectEndTurnButton()
	{
		BaseButton endTurnButton = _gameHub.GetNodeOrNull<BaseButton>("EndTurnButton");

		if (endTurnButton == null)
		{
			GD.PrintErr("EndTurnButton not found. Make sure the button node is named EndTurnButton.");
			return;
		}

		if (_endTurnButton != endTurnButton)
		{
			if (_endTurnButton != null)
				_endTurnButton.Pressed -= OnEndTurnButtonPressed;

			_endTurnButton = endTurnButton;
			_endTurnButton.Pressed += OnEndTurnButtonPressed;
		}

		GD.Print("EndTurnButton connected.");
	}

	private void ConnectDiscardHandButton()
	{
		BaseButton discardHandButton = _gameHub.GetNodeOrNull<BaseButton>("DiscardHandButton");

		if (discardHandButton == null)
		{
			GD.PrintErr(
				"DiscardHandButton not found. " +
				"Make sure the button node is named DiscardHandButton.");
			return;
		}

		if (_discardHandButton != discardHandButton)
		{
			if (_discardHandButton != null)
				_discardHandButton.Pressed -= OnDiscardHandButtonPressed;

			_discardHandButton = discardHandButton;
			_discardHandButton.Pressed += OnDiscardHandButtonPressed;
		}
		UpdateDiscardHandButtonState();
	}

	private void ConnectShovelTool()
	{
		BaseButton shovelButton = _gameHub.GetNodeOrNull<BaseButton>("ShovelButton");
		TextureRect shovelCursor = GetNodeOrNull<TextureRect>("../UI/CanvasLayer/ShovelCursor");

		if (shovelButton == null || shovelCursor == null)
		{
			GD.PrintErr(
				"Schaufelwerkzeug nicht gefunden. Erwartet werden ShovelButton und ShovelCursor.");
			return;
		}

		if (_shovelButton != shovelButton)
		{
			if (_shovelButton != null)
				_shovelButton.ButtonDown -= OnShovelButtonDown;

			_shovelButton = shovelButton;
			_shovelButton.ButtonDown += OnShovelButtonDown;
		}

		_shovelCursor = shovelCursor;
		_shovelCursor.Visible = false;
		UpdateShovelButtonState();
	}

	private void OnShovelButtonDown()
	{
		if (IsGameplayInputLocked || TutorialVisible ||
			_isCardDragActive ||
			GetTree().Paused ||
			_turnManager == null ||
			!_turnManager.CanUseShovel)
		{
			return;
		}

		_isShovelDragActive = true;
		_isTileClickCandidate = false;
		ClearCurrentPreview();
		_shovelCursor.Visible = true;
		UpdateShovelDrag(GetViewport().GetMousePosition());
	}

	private void UpdateShovelDrag(Vector2 mousePosition)
	{
		if (!_isShovelDragActive || _shovelCursor == null)
			return;

		_shovelCursor.GlobalPosition = mousePosition - (_shovelCursor.Size * 0.5f);
		HexTile hoveredTile = GetHexTileUnderMouse(mousePosition);

		if (hoveredTile != _currentPreviewTile)
		{
			ClearCurrentPreview();
			_currentPreviewTile = hoveredTile;
		}

		if (_currentPreviewTile != null)
		{
			bool canRemove = _turnManager?.CanRemoveYoungPlant(
				_currentPreviewTile.Data) == true;
			_currentPreviewTile.SetPlacementPreview(canRemove);
		}
	}

	private void FinishShovelDrag(Vector2 mousePosition)
	{
		if (!_isShovelDragActive)
			return;

		if (_shovelButton != null &&
			_shovelButton.GetGlobalRect().HasPoint(mousePosition))
		{
			CancelShovelDrag();
			return;
		}

		HexTile releasedTile = GetHexTileUnderMouse(mousePosition);
		string errorMessage = "";
		bool wasRemoved =
			releasedTile != null &&
			_turnManager != null &&
			_turnManager.TryRemoveYoungPlant(releasedTile.Data, out errorMessage);

		if (wasRemoved)
		{
			RefreshGameInterfaces();
			SaveRun();
		}
		else if (!string.IsNullOrEmpty(errorMessage))
		{
			_gameHub.Notice(errorMessage, ForestUI.Gold);
		}

		CancelShovelDrag();
	}

	private void CancelShovelDrag()
	{
		_isShovelDragActive = false;
		ClearCurrentPreview();

		if (_shovelCursor != null)
			_shovelCursor.Visible = false;

		_tutorialManager?.RefreshTutorialHighlights();
	}

	private void UpdateShovelButtonState()
	{
		if (_shovelButton == null)
			return;

		_shovelButton.Disabled =
			IsGameplayInputLocked || TutorialVisible ||
			_turnManager == null ||
			!_turnManager.CanUseShovel;
		_gameHub.SetUndoEnabled(!_shovelButton.Disabled);
	}

	private void OnEndTurnButtonPressed()
	{
		if (IsGameplayInputLocked)
			return;

		if (_turnManager == null)
			return;

		if (_turnManager.State == null)
			return;

		if (_turnManager.State.IsGameOver || GetTree().Paused || _gameHub.IsPresenting)
			return;

		if (!CanFinishDay)
		{
			GD.Print("Tutorial: Runde beenden ist gerade noch nicht erlaubt.");
			return;
		}

		CancelTools();
		if (!_gameHub.ConfirmDay())
			return;
		UpdatePlayTime();
		_turnManager.EndTurn();
		SaveRun();
		_cardHand?.SetCards(_turnManager.State.HandCards);
		UpdateDiscardHandButtonState();
		UpdateShovelButtonState();
	}

	private void OnDiscardHandButtonPressed()
	{
		if (IsGameplayInputLocked)
			return;

		if (TutorialVisible || !_turnManager.CanDiscardHand || !_gameHub.ConfirmDiscard() ||
			!_turnManager.DiscardHand())
			return;

		SaveRun();
		_gameHub.Notice("Morgen ziehst du neue Karten.", ForestUI.Mint);
		ClearCurrentPreview();
		_cardHand?.SetCards(_turnManager.State.HandCards);
		UpdateDiscardHandButtonState();
	}

	private void UpdateDiscardHandButtonState()
	{
		if (_discardHandButton == null)
			return;

		_discardHandButton.Disabled =
			IsGameplayInputLocked || TutorialVisible ||
			_turnManager == null ||
			!_turnManager.CanDiscardHand;
	}

	private void OnPlantCardDragged(PlantType plantType, Vector2 mousePosition)
	{
		if (IsGameplayInputLocked)
			return;

		if (_isShovelDragActive)
			CancelShovelDrag();

		if (_guideType != plantType)
			StartGuide(plantType);
		var camera = GetViewport().GetCamera3D();
		if (camera == null)
			return;
		bool aimChanged = _keyboardTarget != null && !_cardHand.UsingKeyboardAim;
		if (aimChanged)
			_keyboardTarget = null;
		if (_hasPreview && !aimChanged && _lastPointer == mousePosition && _lastView == camera.GlobalTransform)
			return;
		_lastPointer = mousePosition;
		_lastView = camera.GlobalTransform;
		_hasPreview = true;
		_isCardDragActive = true;
		_isTileClickCandidate = false;
		HexTile hoveredTile = _cardHand.UsingKeyboardAim ? _keyboardTarget : GetHexTileUnderMouse(mousePosition);
		_guide.Select(hoveredTile);

		if (!_guide.HasTargets || hoveredTile == null)
		{
			if (_currentPreviewTile != null)
				_gameHub.ShowPlacement(PlacementHint(plantType));
			ClearCurrentPreview();
			_tutorialManager?.RefreshTutorialHighlights();
			return;
		}

		if (hoveredTile != _currentPreviewTile || aimChanged || _cardHand.UsingKeyboardAim)
		{
			ClearCurrentPreview();
			_currentPreviewTile = hoveredTile;
			_tutorialManager?.RefreshTutorialHighlights();
			UpdateCurrentPreview(plantType);
		}
	}

	private void OnPlantCardDragCanceled()
	{
		_isCardDragActive = false;
		FinishGuide();
		ClearCurrentPreview();
		_tutorialManager?.RefreshTutorialHighlights();
	}

	private void OnPlantCardDragReleased(PlantType plantType, Vector2 mousePosition)
	{
		_isCardDragActive = false;
		HexTile releasedTile = _cardHand.UsingKeyboardAim ? _keyboardTarget :
			GetViewport().GuiGetHoveredControl() is BaseButton ? null : GetHexTileUnderMouse(mousePosition);
		FinishGuide();

		bool wasPlaced = TryPlacePlantOnReleasedTile(plantType, releasedTile);

		if (wasPlaced)
		{
			_cardHand?.CommitDraggedCardPlacement();
			UpdateDiscardHandButtonState();
			UpdateShovelButtonState();
		}
		else
			_gameHub.Notice(PlacementError(plantType, releasedTile?.Data), ForestUI.Gold);

		ClearCurrentPreview();
		_tutorialManager?.RefreshTutorialHighlights();

		GD.Print($"Released plant card: {plantType} at {mousePosition}");
		GD.Print("GameManager: drag released, preview cleared.");
	}

	private bool TryPlacePlantOnReleasedTile(PlantType plantType, HexTile releasedTile, CardData card = null)
	{
		if (releasedTile == null)
		{
			GD.Print("GameManager: Card released, but no HexTile was hit.");
			return false;
		}

		PlantDefinition definition = PlantDatabase.Get(plantType);

		if (definition == null)
		{
			GD.PrintErr($"GameManager: No PlantDefinition found for {plantType}.");
			return false;
		}

		if (!releasedTile.CanPlacePlant(definition))
		{
			GD.Print($"GameManager: Cannot place {plantType} on {releasedTile.Name}.");
			return false;
		}

		card ??= GetCardFromHand(plantType);

		if (card == null)
		{
			GD.PrintErr($"GameManager: No {plantType} card found in the current hand.");
			return false;
		}

		if (TutorialVisible && !_tutorialManager.CanPlayCard(card, releasedTile.Data))
		{
			GD.Print("Tutorial: Diese Karte darf gerade nicht auf dieses Feld gespielt werden.");
			return false;
		}

		bool played = _turnManager.TryPlayCardOnTile(
			card,
			releasedTile.Data,
			out string error
		);

		if (!played)
		{
			GD.PrintErr($"GameManager: Failed to place {plantType} on {releasedTile.Name}. {error}");
			return false;
		}

		SaveRun();
		GD.Print($"GameManager: Placed {plantType} on {releasedTile.Name}.");

		return true;
	}

	private void UpdateCurrentPreview(PlantType plantType)
	{
		if (_currentPreviewTile == null)
			return;

		PlantDefinition definition = PlantDatabase.Get(plantType);

		if (definition == null)
		{
			_currentPreviewTile.SetPlacementPreview(false);
			return;
		}

		bool canPlaceByRules = _currentPreviewTile.CanPlacePlant(definition);

		CardData card = GetCardFromHand(plantType);

		bool valid = canPlaceByRules && (!TutorialVisible ||
			_tutorialManager.CanPlayCard(card, _currentPreviewTile.Data));
		if (!valid)
			_currentPreviewTile.SetPlacementPreview(false);
		_gameHub.ShowPlacement(valid ? PlacementHint(plantType) :
			PlacementError(plantType, _currentPreviewTile.Data), !valid);
	}

	private void ClearCurrentPreview()
	{
		if (_currentPreviewTile == null)
			return;

		_currentPreviewTile.ClearPlacementPreview();
		_currentPreviewTile = null;
	}
	
	private void PrintDebugOnce(string message)
	{
		if (_lastDebugMessage == message)
			return;

		_lastDebugMessage = message;
		GD.Print(message);
	}
	
	private HexTile GetHexTileUnderMouse(Vector2 mousePosition)
	{
		Camera3D camera = GetViewport().GetCamera3D();

		if (camera == null)
		{
			GD.PrintErr("No active Camera3D found.");
			return null;
		}

		Vector3 rayOrigin = camera.ProjectRayOrigin(mousePosition);
		Vector3 rayEnd = rayOrigin + camera.ProjectRayNormal(mousePosition) * 1000.0f;

		PhysicsRayQueryParameters3D query = PhysicsRayQueryParameters3D.Create(rayOrigin, rayEnd);
		query.CollideWithBodies = true;
		query.CollideWithAreas = false;

		PhysicsDirectSpaceState3D spaceState = GetViewport().World3D.DirectSpaceState;
		Godot.Collections.Dictionary result = spaceState.IntersectRay(query);

		if (result.Count == 0)
		{
			PrintDebugOnce("Raycast hit nothing. Probably no collision under mouse.");
			return null;
		}

		GodotObject colliderObject = result["collider"].AsGodotObject();
		Node collider = colliderObject as Node;

		if (collider == null)
		{
			PrintDebugOnce("Raycast hit something, but collider is not a Node.");
			return null;
		}

		HexTile hexTile = FindParentHexTile(collider);

		if (hexTile == null)
		{
			PrintDebugOnce($"Raycast hit object, but not HexTile: {collider.Name}");
			return null;
		}

		return hexTile;
	}

	private HexTile FindParentHexTile(Node node)
	{
		while (node != null)
		{
			if (node is HexTile hexTile)
				return hexTile;

			node = node.GetParent();
		}

		return null;
	}

	private void PlaceStarterOak()
	{
		HexCoord startCoord = new HexCoord(0, 0);
		HexTileData centerTile = _boardManager.GetTileData(startCoord);

		if (centerTile == null)
		{
			GD.PrintErr("Starting oak could not be placed. Center tile is missing.");
			return;
		}

		if (centerTile.Plant != null)
			return;

		PlantDefinition oakDefinition = PlantDatabase.Get(PlantType.Oak);

		if (oakDefinition == null)
		{
			GD.PrintErr("Starting oak could not be placed. Oak definition is missing.");
			return;
		}

		PlantInstance startingOak = new PlantInstance(oakDefinition, wasCreatedBySpread: false);

		centerTile.PlacePlant(startingOak);

		HexTile tileView = _boardManager.GetTileView(startCoord);
		tileView?.UpdateVisualState();

		_boardManager.RecalculateLightLevels();
	}

	private CardData GetCardFromHand(PlantType plantType)
	{
		if (_cardHand.ActiveCard is { } selected && selected.PlantType == plantType)
			return selected;
		foreach (CardData card in _turnManager.State.HandCards)
		{
			if (card.CardType == CardType.Plant && card.PlantType == plantType)
			{
				return card;
			}
		}

		return null;
	}
}
