using Godot;
using System.Collections.Generic;

public partial class GameHub : Control
{
	private const string EffectsBusName = "Effects";
	private const float DimmingDuration = 1.80f;
	private const float NightHoldDuration = 1.50f;
	private const float SunriseMoonPhaseDuration = 1.25f;
	private const float BrighteningDuration = 1.80f;
	private const float SunriseDuration =
		SunriseMoonPhaseDuration +
		BrighteningDuration;
	private const float DayNightTransitionDuration =
		DimmingDuration +
		NightHoldDuration +
		SunriseDuration;

	[Signal]
	public delegate void MenuRequestedEventHandler();

	[Export] public Button ExitButton;

	[ExportGroup("Water Feedback")]
	[Export(PropertyHint.Range, "0.0,3.0,0.05")]
	public float WaterFeedbackDelay = 0.0f;

	[Export(PropertyHint.Range, "0.2,3.0,0.05")]
	public float WaterLabelDuration = 1.15f;

	[Export] public Font WaterFeedbackFont;

	[Export(PropertyHint.Range, "32,96,1")]
	public int WaterFeedbackFontSize = 62;

	[Export(PropertyHint.Range, "0,20,1")]
	public int WaterFeedbackOutlineSize = 9;

	[Export] public Color PositiveWaterColor =
		new Color(0.32f, 0.76f, 0.66f);
	[Export] public Color NegativeWaterColor =
		new Color(0.86f, 0.55f, 0.40f);
	[Export] public Color WaterFeedbackOutlineColor =
		new Color(0.08f, 0.12f, 0.10f, 0.92f);

	private TurnManager _turnManager;
	private BoardManager _boardManager;
	private EventDisplayUI _eventDisplay;
	private WaterDisplayUI _waterDisplay;
	private BaseButton _endTurnButton;
	private ColorRect _dayNightOverlay;
	private DayCycleDisplayUI _dayCycleDisplay;
	private DroughtWorldEffect _droughtWorldEffect;
	private GameManager _gameManager;
	private AudioStreamPlayer _plantPlacementAudio;
	private AudioStreamPlayer _forestAmbienceAudio;
	private AudioStreamPlayer _waterAmbienceAudio;
	private AudioStreamPlayer _heatAmbienceAudio;
	private AudioStreamPlayer _rainAmbienceAudio;
	private AudioStreamPlayer _heavyRainAmbienceAudio;
	private bool _environmentalAudioEventsConnected;
	private CanvasLayer _rainLensLayer;
	private RainLensCyaniluxOverlay _rainLensOverlay;
	private StylizedWaterController _stylizedWater;
	private Tween _feedbackTimelineTween;
	private Tween _dayNightTransitionTween;
	private float _feedbackSequenceEndDelay;

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;

		WaterFeedbackFont ??= GD.Load<Font>(
			"res://assets/ui/fonts/lora/Lora-Bold.otf");

		if (ExitButton == null)
			ExitButton = GetNodeOrNull<Button>("ExitButton");

		if (ExitButton != null)
			ExitButton.Pressed += OnExitButtonPressed;
	}

	public override void _ExitTree()
	{
		if (ExitButton != null)
			ExitButton.Pressed -= OnExitButtonPressed;

		if (_turnManager != null)
		{
			GetViewport().SizeChanged -= LayoutHud;
			_turnManager.HabitatCompleted -= OnHabitatCompleted;
			_turnManager.TurnStarted -= OnTurnStarted;
			_turnManager.PlantPlaced -= OnPlantPlaced;
			_turnManager.EventActivated -= OnEventActivated;
			_turnManager.WaterPhaseResolved -= OnWaterPhaseResolved;
			_turnManager.EventPhaseResolved -= OnEventPhaseResolved;
			_turnManager.EndTurnRequested -= OnEndTurnRequested;
		}

		DisconnectEnvironmentalAudioEvents();
		StopEnvironmentalAudio();

		if (_feedbackTimelineTween != null &&
			_feedbackTimelineTween.IsValid())
		{
			_feedbackTimelineTween.Kill();
		}

		if (_dayNightTransitionTween != null &&
			_dayNightTransitionTween.IsValid())
		{
			_dayNightTransitionTween.Kill();
		}
	}

	private void OnExitButtonPressed()
	{
		EmitSignal(SignalName.MenuRequested);
	}

	public void SetupEventDisplay()
	{
		Node currentScene = GetTree().CurrentScene;
		if (currentScene == null)
			return;

		_turnManager = currentScene.GetNodeOrNull<TurnManager>("TurnManager");
		if (_turnManager == null)
		{
			GD.PushError("GameHub: TurnManager fehlt.");
			return;
		}

		_boardManager = currentScene.GetNodeOrNull<BoardManager>("BoardManager");
		if (_boardManager == null)
		{
			GD.PushError("GameHub: BoardManager fehlt.");
			return;
		}

		_eventDisplay = GetNodeOrNull<EventDisplayUI>("EventDisplay");
		if (_eventDisplay == null)
		{
			PackedScene displayScene = GD.Load<PackedScene>(
				"res://scenes/UI/EventDisplay.tscn");
			_eventDisplay = displayScene?.Instantiate<EventDisplayUI>();

			if (_eventDisplay != null)
			{
				AddChild(_eventDisplay);
			}
		}

		_waterDisplay = GetNodeOrNull<WaterDisplayUI>("WaterLabel");
		if (_waterDisplay == null)
		{
			GD.PushError("GameHub: Wasseranzeige fehlt.");
		}

		_endTurnButton = GetNodeOrNull<BaseButton>("EndTurnButton");
		_dayNightOverlay = GetNodeOrNull<ColorRect>("DayNightOverlay");
		_dayCycleDisplay = GetNodeOrNull<DayCycleDisplayUI>("DayCycleDisplay");
		_droughtWorldEffect =
			currentScene.GetNodeOrNull<DroughtWorldEffect>("WorldEnvironment");
		_gameManager = currentScene.GetNodeOrNull<GameManager>("GameManager");
		_stylizedWater =
			currentScene.GetNodeOrNull<StylizedWaterController>("StylizedWater");
		SetupEnvironmentalAudio();

		_rainLensOverlay =
			currentScene.GetNodeOrNull<RainLensCyaniluxOverlay>(
				"RainLensLayer/RainLensRoot/RainLensOverlay");
		_rainLensLayer = _rainLensOverlay?.GetParent()?.GetParent() as CanvasLayer;

		SetupJournal();
		_turnManager.TurnStarted += OnTurnStarted;
		_turnManager.PlantPlaced += OnPlantPlaced;
		_turnManager.EventActivated += OnEventActivated;
		_turnManager.WaterPhaseResolved += OnWaterPhaseResolved;
		_turnManager.EventPhaseResolved += OnEventPhaseResolved;
		_turnManager.EndTurnRequested += OnEndTurnRequested;
		RefreshFromRestoredState();
	}

	public void RefreshFromRestoredState()
	{
		if (_turnManager?.State == null || _boardManager == null)
			return;

		if (_feedbackTimelineTween != null &&
			_feedbackTimelineTween.IsValid())
		{
			_feedbackTimelineTween.Kill();
		}

		_feedbackSequenceEndDelay = 0.0f;
		ResetDayNightPresentation();
		_waterDisplay?.ShowCurrentState(
			_turnManager.State.Water,
			_turnManager.Config.WinWaterLimit);
		SetEndTurnLocked(_turnManager.State.IsGameOver);
		UpdateWaterPreview();
		RefreshActiveEventDisplay();
	}

	private void OnEventActivated(GameEventType eventType)
	{
		_dayCycleDisplay?.SetEvent(eventType);
		UpdateWaterPreview();

		if (eventType == GameEventType.Rain ||
			eventType == GameEventType.HeavyRain)
		{
			if (_rainLensLayer != null)
				_rainLensLayer.Visible = true;

			float intensity = eventType == GameEventType.HeavyRain ? 0.90f : 0.62f;
			_rainLensOverlay?.StartRain(intensity);
			UpdateWaterRainFromState();
		}

		UpdateEnvironmentalAudio();
	}

	private void RefreshActiveEventDisplay()
	{
		ActiveGameEvent activeEvent = _turnManager.State.ActiveEvents.Count > 0
			? _turnManager.State.ActiveEvents[0]
			: null;
		_dayCycleDisplay?.SetEvent(
			activeEvent?.Definition?.Type ?? GameEventType.None);

		bool hasRain = false;
		bool hasHeavyRain = false;
		foreach (ActiveGameEvent gameEvent in _turnManager.State.ActiveEvents)
		{
			if (gameEvent?.Definition?.Type == GameEventType.HeavyRain)
			{
				hasRain = true;
				hasHeavyRain = true;
			}
			else if (gameEvent?.Definition?.Type == GameEventType.Rain)
			{
				hasRain = true;
			}
		}

		_stylizedWater?.SetRainState(
			hasRain,
			hasHeavyRain,
			immediate: true);
		UpdateEnvironmentalAudio();

		if (!hasRain)
		{
			_rainLensOverlay?.StopRain();
			return;
		}

		if (_rainLensLayer != null)
			_rainLensLayer.Visible = true;

		_rainLensOverlay?.StartRain(hasHeavyRain ? 0.90f : 0.62f);
	}

	private void OnWaterPhaseResolved(WaterPhaseResult result)
	{
		if (_feedbackTimelineTween != null &&
			_feedbackTimelineTween.IsValid())
		{
			_feedbackTimelineTween.Kill();
		}

		_feedbackSequenceEndDelay = Mathf.Max(
			_feedbackSequenceEndDelay,
			WaterFeedbackDelay + WaterLabelDuration);
		SetEndTurnLocked(true);

		_waterDisplay?.ShowWaterResult(
			result,
			_turnManager.Config.WinWaterLimit);

		foreach (PlantWaterResult plantResult in result.Plants)
		{
			if (plantResult.NetChange == 0)
				continue;

			HexTile tile = _boardManager?.GetTileView(plantResult.Coord);
			Color color = plantResult.NetChange > 0
				? PositiveWaterColor
				: NegativeWaterColor;

			tile?.ShowFloatingWaterChange(
				plantResult.NetChange,
				color,
				WaterFeedbackOutlineColor,
				WaterFeedbackFont,
				WaterFeedbackFontSize,
				WaterFeedbackOutlineSize,
				WaterFeedbackDelay,
				WaterLabelDuration);
		}
	}

	private void OnTurnStarted(int round)
	{
		ScheduleRoundStartFeedback(round);
		UpdateWaterPreview();
		NewSeason(round);
	}

	private void OnEndTurnRequested(int _)
	{
		ClearNotice();
		float calendarFlipDuration =
			(_endTurnButton as EndTurnButtonUI)?.CalendarFlipDuration ?? 0.0f;
		_feedbackSequenceEndDelay = Mathf.Max(
			_feedbackSequenceEndDelay,
			calendarFlipDuration);
		SetEndTurnLocked(true);

		if (!SettingsMenu.IsDayNightCycleEnabled())
		{
			ResetDayNightPresentation();
			_gameManager?.SetDayNightPresentationInputLocked(true);
			return;
		}

		_gameManager?.SetDayNightPresentationInputLocked(true);
		float userInterfaceDuration = StartDayNightTransition();
		float worldDuration = _droughtWorldEffect?.PlayDayNightCycle() ?? 0.0f;
		_feedbackSequenceEndDelay = Mathf.Max(
			_feedbackSequenceEndDelay,
			Mathf.Max(userInterfaceDuration, worldDuration));
	}

	private float StartDayNightTransition()
	{
		if (_dayNightOverlay == null)
			return 0.0f;

		if (_dayNightTransitionTween != null &&
			_dayNightTransitionTween.IsValid())
		{
			_dayNightTransitionTween.Kill();
		}

		_dayCycleDisplay?.ShowDay();
		_dayCycleDisplay?.PlaySunset(DimmingDuration);
		_dayNightOverlay.Color = new Color(0.08f, 0.10f, 0.12f, 0.0f);
		_dayNightOverlay.Show();

		_dayNightTransitionTween = CreateTween()
			.SetPauseMode(Tween.TweenPauseMode.Process)
			.SetTrans(Tween.TransitionType.Sine)
			.SetEase(Tween.EaseType.InOut);
		_dayNightTransitionTween.TweenProperty(
			_dayNightOverlay,
			"color",
			new Color(0.10f, 0.12f, 0.14f, 0.018f),
			DimmingDuration);
		_dayNightTransitionTween.TweenCallback(
			Callable.From(() => _dayCycleDisplay?.ShowNight()));
		_dayNightTransitionTween.TweenInterval(NightHoldDuration);
		_dayNightTransitionTween.TweenCallback(
			Callable.From(() => _dayCycleDisplay?.PlaySunrise(
				SunriseDuration)));
		_dayNightTransitionTween.TweenInterval(SunriseMoonPhaseDuration);
		_dayNightTransitionTween.TweenProperty(
			_dayNightOverlay,
			"color",
			new Color(0.08f, 0.10f, 0.12f, 0.0f),
			BrighteningDuration);
		_dayNightTransitionTween.TweenCallback(
			Callable.From(() => _dayCycleDisplay?.ShowDay()));
		_dayNightTransitionTween.TweenCallback(
			Callable.From(() => _dayNightOverlay.Hide()));

		return DayNightTransitionDuration;
	}

	private void ResetDayNightPresentation()
	{
		if (_dayNightTransitionTween != null &&
			_dayNightTransitionTween.IsValid())
		{
			_dayNightTransitionTween.Kill();
		}

		if (_dayNightOverlay != null)
		{
			_dayNightOverlay.Color = new Color(0.0f, 0.0f, 0.0f, 0.0f);
			_dayNightOverlay.Hide();
		}

		_dayCycleDisplay?.ShowDay();
		_droughtWorldEffect?.CancelDayNightCycle();
		_gameManager?.SetDayNightPresentationInputLocked(false);
	}

	private void ScheduleRoundStartFeedback(int round)
	{
		ScheduleRoundPresentationCompletion(round);
	}

	private void ScheduleRoundPresentationCompletion(int _)
	{
		float delay = Mathf.Max(_feedbackSequenceEndDelay, 0.0f);

		if (delay <= 0.01f)
		{
			SetEndTurnLocked(false);
			_gameManager?.SetDayNightPresentationInputLocked(false);
			_feedbackSequenceEndDelay = 0.0f;
			return;
		}

		_feedbackTimelineTween = CreateTween()
			.SetPauseMode(Tween.TweenPauseMode.Process);
		_feedbackTimelineTween.TweenInterval(delay);
		_feedbackTimelineTween.TweenCallback(Callable.From(() =>
		{
			SetEndTurnLocked(false);
			_gameManager?.SetDayNightPresentationInputLocked(false);
			_feedbackSequenceEndDelay = 0.0f;
		}));
	}

	private void SetEndTurnLocked(bool isLocked)
	{
		_presenting = isLocked && _turnManager.State?.IsGameOver == false;
		if (_millButton != null)
		{
			_millButton.Disabled = isLocked;
			foreach (var gate in _gates) gate.Disabled = isLocked;
		}
		if (_skip != null)
			_skip.Visible = _presenting;
		if (_visit != null)
			_visit.Disabled = isLocked;
		if (_endTurnButton != null)
		{
			_endTurnButton.Disabled = isLocked || !_gameManager.CanFinishDay;
			_endTurnButton.Visible = !_presenting;
		}
	}

	private void OnPlantPlaced(PlantType plantType, HexCoord coord)
	{
		ClearNotice();
		PlayPlantPlacementAudio();
		UpdateWaterPreview();
	}

	private void UpdateWaterPreview()
	{
		if (_waterDisplay == null ||
			_turnManager?.State == null ||
			_boardManager == null)
		{
			return;
		}

		WaterBalanceCalculation balance = _turnManager.CalculateBalance();

		UpdateJournal(balance);
		_waterDisplay.ShowPreview(
			balance.NetChange,
			_turnManager.Config.WinWaterLimit,
			balance.DisplayedProduction,
			balance.DisplayedConsumption);
	}

	private void OnEventPhaseResolved(EventPhaseResult result)
	{
		_dayCycleDisplay?.SetEvent(
			result.ActiveEvents.Count > 0
				? result.ActiveEvents[0]
				: GameEventType.None);

		bool hasHeavyRain = false;
		foreach (GameEventType eventType in result.ActiveEvents)
		{
			if (eventType == GameEventType.HeavyRain)
			{
				hasHeavyRain = true;
				break;
			}
		}
		bool hasRain = ContainsRainEvent(result.ActiveEvents);
		_stylizedWater?.SetRainState(hasRain, hasHeavyRain);
		UpdateEnvironmentalAudio();

		if (!hasRain)
		{
			_rainLensOverlay?.StopRain();
		}
	}

	private void UpdateWaterRainFromState()
	{
		bool hasRain = false;
		bool hasHeavyRain = false;

		if (_turnManager?.State != null)
		{
			foreach (ActiveGameEvent gameEvent in
				_turnManager.State.ActiveEvents)
			{
				if (gameEvent?.Definition?.Type == GameEventType.HeavyRain)
				{
					hasRain = true;
					hasHeavyRain = true;
				}
				else if (gameEvent?.Definition?.Type == GameEventType.Rain)
				{
					hasRain = true;
				}
			}
		}

		_stylizedWater?.SetRainState(hasRain, hasHeavyRain);
	}

	private static bool ContainsRainEvent(
		System.Collections.Generic.IReadOnlyList<GameEventType> activeEvents)
	{
		foreach (GameEventType eventType in activeEvents)
		{
			if (eventType == GameEventType.Rain ||
				eventType == GameEventType.HeavyRain)
			{
				return true;
			}
		}

		return false;
	}

	private void SetupEnvironmentalAudio()
	{
		EnsureEffectsBus();
		_plantPlacementAudio = GetNodeOrNull<AudioStreamPlayer>(
			"PlantPlacementAudio");
		_forestAmbienceAudio = GetNodeOrNull<AudioStreamPlayer>(
			"ForestAmbienceAudio");
		_waterAmbienceAudio = GetNodeOrNull<AudioStreamPlayer>(
			"WaterAmbienceAudio");
		_heatAmbienceAudio = GetNodeOrNull<AudioStreamPlayer>(
			"HeatAmbienceAudio");
		_rainAmbienceAudio = GetNodeOrNull<AudioStreamPlayer>(
			"RainAmbienceAudio");
		_heavyRainAmbienceAudio = GetNodeOrNull<AudioStreamPlayer>(
			"HeavyRainAmbienceAudio");

		if (_environmentalAudioEventsConnected)
			return;

		SubscribeEnvironmentalAudio(_forestAmbienceAudio);
		SubscribeEnvironmentalAudio(_waterAmbienceAudio);
		SubscribeEnvironmentalAudio(_heatAmbienceAudio);
		SubscribeEnvironmentalAudio(_rainAmbienceAudio);
		SubscribeEnvironmentalAudio(_heavyRainAmbienceAudio);
		_environmentalAudioEventsConnected = true;
	}

	private void SubscribeEnvironmentalAudio(AudioStreamPlayer audioPlayer)
	{
		if (audioPlayer != null)
			audioPlayer.Finished += OnEnvironmentalAudioFinished;
	}

	private void DisconnectEnvironmentalAudioEvents()
	{
		if (!_environmentalAudioEventsConnected)
			return;

		UnsubscribeEnvironmentalAudio(_forestAmbienceAudio);
		UnsubscribeEnvironmentalAudio(_waterAmbienceAudio);
		UnsubscribeEnvironmentalAudio(_heatAmbienceAudio);
		UnsubscribeEnvironmentalAudio(_rainAmbienceAudio);
		UnsubscribeEnvironmentalAudio(_heavyRainAmbienceAudio);
		_environmentalAudioEventsConnected = false;
	}

	private void UnsubscribeEnvironmentalAudio(AudioStreamPlayer audioPlayer)
	{
		if (audioPlayer != null)
			audioPlayer.Finished -= OnEnvironmentalAudioFinished;
	}

	private void OnEnvironmentalAudioFinished()
	{
		UpdateEnvironmentalAudio();
	}

	private void UpdateEnvironmentalAudio()
	{
		if (_turnManager?.State == null)
			return;

		bool hasRain = false;
		bool hasHeavyRain = false;
		bool hasHeat = false;
		foreach (ActiveGameEvent gameEvent in _turnManager.State.ActiveEvents)
		{
			GameEventType? eventType = gameEvent?.Definition?.Type;
			if (eventType == GameEventType.HeavyRain)
			{
				hasRain = true;
				hasHeavyRain = true;
			}
			else if (eventType == GameEventType.Rain)
			{
				hasRain = true;
			}
			else if (eventType == GameEventType.HeatDay)
			{
				hasHeat = true;
			}
		}

		SetAmbientPlayback(_forestAmbienceAudio, !hasRain);
		SetAmbientPlayback(_waterAmbienceAudio, true);
		SetAmbientPlayback(_heatAmbienceAudio, !hasRain && hasHeat);
		SetAmbientPlayback(_rainAmbienceAudio, hasRain && !hasHeavyRain);
		SetAmbientPlayback(_heavyRainAmbienceAudio, hasHeavyRain);
	}

	private void StopEnvironmentalAudio()
	{
		SetAmbientPlayback(_forestAmbienceAudio, false);
		SetAmbientPlayback(_waterAmbienceAudio, false);
		SetAmbientPlayback(_heatAmbienceAudio, false);
		SetAmbientPlayback(_rainAmbienceAudio, false);
		SetAmbientPlayback(_heavyRainAmbienceAudio, false);
		_plantPlacementAudio?.Stop();
	}

	private static void SetAmbientPlayback(
		AudioStreamPlayer audioPlayer,
		bool shouldPlay)
	{
		if (audioPlayer == null)
			return;

		if (!shouldPlay)
		{
			audioPlayer.Stop();
			return;
		}

		if (DisplayServer.GetName() != "headless" && audioPlayer.Stream != null && !audioPlayer.Playing)
			audioPlayer.Play();
	}

	private void PlayPlantPlacementAudio()
	{
		if (DisplayServer.GetName() == "headless" || _plantPlacementAudio?.Stream == null)
			return;

		_plantPlacementAudio.PitchScale = 0.88f + GD.Randf() * 0.20f;
		_plantPlacementAudio.Play();
	}

	private static void EnsureEffectsBus()
	{
		if (AudioServer.GetBusIndex(EffectsBusName) >= 0)
			return;

		AudioServer.AddBus();
		int effectsBusIndex = AudioServer.BusCount - 1;
		AudioServer.SetBusName(effectsBusIndex, EffectsBusName);
		AudioServer.SetBusSend(effectsBusIndex, "Master");
	}
}
