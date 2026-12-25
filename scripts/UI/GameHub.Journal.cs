using Godot;
using static ForestUI;

public partial class GameHub
{
	private ForestJournal _journal;
	private Button _notes;
	private Button _visit;
	private Label _goalTitle;
	private Label _goal;
	private Label _journalHint;
	private Label _placement;
	private Button _skip;
	private Button _undo;
	private ulong _discardUntil;
	private Panel _notice;
	private Label _message;
	private Tween _noticeTween;
	private WaterBalanceCalculation _balance;
	private ulong _confirmUntil;
	private bool _presenting;
	public bool JournalOpen => _journal?.Visible == true;
	public bool IsPresenting => _presenting;

	private void SetupJournal()
	{
		SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
		LayoutHud();
		GetViewport().SizeChanged += LayoutHud;
		Style((Button)_endTurnButton, 30, true);
		_endTurnButton.TooltipText = "Tag beenden  ·  Leertaste";
		_skip = Action(this, "SkipNight", "Zum Morgen", 0, 0, 283, 74, 28, SkipNight);
		_skip.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight, LayoutPresetMode.KeepSize);
		_skip.Position = Size - new Vector2(309, 103);
		_skip.ZIndex = 42;
		_skip.TooltipText = "Übergang überspringen  ·  Leertaste";
		_skip.Hide();
		_undo = new Button
		{
			Name = "Undo", Icon = GD.Load<Texture2D>("res://assets/ui/decor/undo.svg"),
			TooltipText = "Letzte Pflanzung rückgängig machen  ·  Strg+Z",
			Flat = true, ExpandIcon = true, Disabled = true, FocusMode = FocusModeEnum.None,
			MouseDefaultCursorShape = CursorShape.PointingHand, Size = new(80, 80)
		};
		_undo.AddThemeColorOverride("icon_disabled_color", new Color("8c8c8594"));
		_undo.Pressed += _gameManager.UndoLastPlacement;
		AddChild(_undo);
		_undo.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight, LayoutPresetMode.KeepSize);
		_undo.Position = Size - new Vector2(306, 203);

		var pause = Action(this, "Pause", "II", 0, 0, 66, 66, 27, OnExitButtonPressed);
		pause.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight, LayoutPresetMode.KeepSize);
		pause.Position = new Vector2(Size.X - 92, 26);
		pause.TooltipText = "Pause  ·  Esc";
		pause.FocusMode = FocusModeEnum.None;
		_notes = Action(this, "JournalButton", "", 0, 0, 385, 147, 23, OpenJournal);
		_notes.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomLeft, LayoutPresetMode.KeepSize);
		_notes.Position = new(26, Size.Y - 174);
		_notes.FocusMode = FocusModeEnum.None;
		_notes.TooltipText = "Bilanz und Lichtkarte  ·  Tab   /   Vorschau  ·  B";
		_goalTitle = Text(_notes, "", 19, 9, 350, 36, 24, Gold, true);
		_goal = Text(_notes, "", 19, 45, 349, 58, 20, Paper, wrap: true);
		_journalHint = Text(_notes, "", 19, 104, 347, 34, 18, Mint, true);
		_visit = Action(this, "Visit", "", 0, 0, 337, 57, 22, _gameManager.Visit);
		_visit.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomLeft, LayoutPresetMode.KeepSize);
		_visit.Position = new(26, Size.Y - 243);
		_visit.TooltipText = "Tier ansehen und fotografieren. Die Ankunft lässt sich mit A wiederholen.";
		_visit.Hide();
		_journal = new ForestJournal { Name = "Journal" };
		AddChild(_journal);

		_notice = Panel(this, 0, 0, 608, 72, new Color("102d2bf7"), 24, 2);
		_notice.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterTop, LayoutPresetMode.KeepSize);
		_notice.Position = new(Size.X * 0.5f - 304, 34);
		_notice.ZIndex = 22;
		_message = Text(_notice, "", 15, 2, 578, 68, 23, Paper, true, true, true);
		_message.Name = "TurnNotice";
		_notice.Hide();

		_placement = Text(this, "", 0, 0, 632, 94, 22, Paper, true, true, true);
		_placement.Name = "PlantHint";
		_placement.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterTop, LayoutPresetMode.KeepSize);
		_placement.Position = new(Size.X * 0.5f - 316, 27);
		var placementBox = Box(new Color("102d2bf5"), Edge, 20, 2, 6);
		placementBox.ContentMarginLeft = placementBox.ContentMarginRight = 12;
		_placement.AddThemeStyleboxOverride("normal", placementBox);
		_placement.ZIndex = 34;
		_placement.Hide();
		_turnManager.HabitatCompleted += OnHabitatCompleted;
	}

	private void LayoutHud()
	{
		var bounds = GetViewportRect().Size;
		float scale = GameScale(bounds);
		Scale = Vector2.One * scale;
		Size = bounds / scale;
	}

	private void UpdateJournal(WaterBalanceCalculation balance)
	{
		_balance = balance;
		_gameManager.RefreshLightPath();
		_confirmUntil = 0;
		_discardUntil = 0;
		var plan = _turnManager.Plan;
		var habitat = plan.Habitat;
		var state = _turnManager.State;
		_goalTitle.Text = _gameManager.IsPractice ? "Übung  ·  ohne Speichern" : habitat == null ? "Die alte Eiche" :
			_turnManager.HabitatFound ? $"{habitat.Title}   ·   Erfüllt" :
			$"{habitat.Title}   ·   {_turnManager.HabitatCount} / {habitat.Required}";
		_goal.Text = state.IsContinuingAfterVictory ? "Dein Wald lebt weiter. Halte den Vorrat über null." :
			habitat == null || _turnManager.HabitatFound
				? $"Sammle {_turnManager.Config.WinWaterLimit} Wasser, damit die Eiche weiterlebt."
				: habitat.Goal;
		if (plan.Chapter == Chapter.Duck && !_turnManager.HabitatFound &&
			_gameManager.LanternPath is { } route)
		{
			_goalTitle.Text = $"Schilfbucht   ·   {route.Ready}/{route.Steps.Count-1} reif";
			_goal.Text = route.Connected ? "Der Pfad steht. Beende den Tag." : "Verbinde Eiche und Steg.\nL zeigt dir den Weg.";
		}
		if (_gameManager.LanternPath is { } path && _turnManager.HabitatFound)
		{
			string first = state.IsContinuingAfterVictory ? "Halte den Vorrat über null." : $"Sammle {_turnManager.Config.WinWaterLimit} Wasser.";
			_goal.Text = first + "\n" + (path.Connected ? "Abendlicht im Besuch  ·  F" :
				$"Lichterpfad  {path.Ready}/{path.Steps.Count-1}  ·  L");
		}
		_journalHint.Text = _turnManager.CanTrade
			? "Tab  Buch    ·    L  Karte    ·    T  Tausch"
			: "Tab   Tagebuch     ·     L   Lichtkarte";
		DisplayWeather();
		_visit.Visible = habitat != null && _turnManager.HabitatFound;
		if (_visit.Visible)
		{
			_visit.Text = $"{habitat.Animal} besuchen  ·  V";
			_visit.Disabled = _presenting;
		}
		if (state.Mill != null) UpdateMill(state.Mill);
		((Button)_endTurnButton).Text = state.Water + balance.NetChange <= _turnManager.Config.LoseWaterLimit
			? "Eiche in Gefahr!" : state.Mill?.Today == MillYear.Days && !state.IsContinuingAfterVictory
				? "Jahr abschließen" : "Nächster Tag";
	}

	private void DisplayWeather()
	{
		var events = _turnManager.State.ActiveEvents;
		_eventDisplay?.Display(_gameManager.TutorialVisible || events.Count == 0 ? null : events[0]);
	}

	public void UpdatePracticeMode()
	{
		DisplayWeather();
		_notes.Visible = !_gameManager.TutorialVisible;
		_endTurnButton.Disabled = _presenting || !_gameManager.CanFinishDay;
		if (_gameManager.IsPractice)
			_goalTitle.Text = "Übung  ·  ohne Speichern";
	}

	public void SetUndoEnabled(bool enabled)
	{
		if (_undo != null)
			_undo.Disabled = !enabled;
	}

	public bool ConfirmDiscard()
	{
		ulong now = Time.GetTicksMsec();
		if (now < _discardUntil)
		{
			_discardUntil = 0;
			return true;
		}
		_discardUntil = now + 5000;
		Notice("Alle Handkarten abwerfen? Erneut drücken.", Gold, 4.7f);
		return false;
	}

	public bool ConfirmDay()
	{
		if (_balance == null)
			return true;
		int supply = _turnManager.State.Water;
		int missing = _turnManager.MissingWater(supply, _balance.NetChange);
		if (missing == 0 && _turnManager.State.Mill?.LastChance(_boardManager.BoardData) != true)
			return true;
		ulong now = Time.GetTicksMsec();
		if (now < _confirmUntil)
			return true;
		_confirmUntil = now + 5000;
		if (missing == 0)
		{
			Notice("So reicht die Kraft am Ende nicht.\nErneut drücken, um fortzufahren.", Danger, 4.7f);
			return false;
		}
		string help = _turnManager.State.Mill is { } year && MillYear.Water(Sluice.Store) -
			MillYear.Water(year.Gate) >= missing ? "Mit Stauen rettest du die Eiche." :
			_turnManager.DewWaterAt(supply) >= missing
			? "Morgentau kann die Eiche retten (Tab)."
			: _turnManager.CanUseShovel ? "Pflanzung zurücknehmen mit Strg+Z." :
				$"Die Eiche braucht noch {missing} Wasser.";
		Notice($"{help}\nErneut drücken beendet die Partie.", Danger, 4.7f);
		return false;
	}

	public void ClearNotice()
	{
		_noticeTween?.Kill();
		_notice?.Hide();
	}

	public void PreviewPlant(PlantDefinition card)
	{
		if (_balance == null)
			return;
		int cost = WaterBalanceCalculator.PlantingCost(card, _turnManager.WaterManagement);
		_waterDisplay.ShowPreview(_balance.NetChange - cost, _turnManager.Config.WinWaterLimit,
			_balance.DisplayedProduction, _balance.DisplayedConsumption + cost, card != null);
	}

	public void ShowPlacement(string text, bool invalid = false)
	{
		if (!string.IsNullOrEmpty(text))
			ClearNotice();
		_placement.Text = text;
		_placement.Visible = !string.IsNullOrEmpty(text);
		_placement.AddThemeColorOverride("font_color", invalid ? Danger : Paper);
	}

	public void OpenJournal() => OpenJournalAt(Key.Tab);

	public void OpenJournalAt(Key page)
	{
		if (_balance != null && !_presenting && !_gameManager.TutorialVisible)
			_journal.Open(_gameManager, _turnManager, _boardManager.BoardData, _balance, page);
	}

	public void CloseJournal() => _journal?.Close();

	public void SkipNight()
	{
		if (!_presenting || _turnManager.State.IsGameOver)
			return;
		_feedbackTimelineTween?.Kill();
		_feedbackSequenceEndDelay = 0;
		ResetDayNightPresentation();
		SetEndTurnLocked(false);
	}

	private void OnHabitatCompleted()
	{
		string arrival = _turnManager.Plan.Chapter switch
		{
			Chapter.Duck => "Die Entenfamilie schwimmt zum Steg.",
			Chapter.Butterfly => "Der Falter fliegt von der Wiese herüber.",
			Chapter.Owl => "Der Waldkauz fliegt zur Insel.",
			_ => "Der Fuchs kommt über die Brücke."
		};
		Notice($"{arrival}   ·   Besuch mit V", Gold, 4.0f);
	}

	public void Notice(string text, Color color, float hold = 2.2f)
	{
		if (_notice == null)
			return;
		_noticeTween?.Kill();
		_message.Text = text;
		_message.AddThemeColorOverride("font_color", color);
		_notice.Modulate = Colors.White;
		_notice.Show();
		_noticeTween = CreateTween();
		_noticeTween.TweenInterval(hold);
		_noticeTween.TweenProperty(_notice, "modulate:a", 0, 0.25f);
		_noticeTween.TweenCallback(Callable.From(_notice.Hide));
	}
}
