using Godot;

public partial class GameManager
{
	private ForestVisitor _visitor;
	private WaterMill _mill;
	private MillView _millView;

	public void OpenMill() => ShowMill(null);

	internal bool ShowMill(System.Action closed)
	{
		if (_mill == null || _gameHub.IsPresenting || _millView?.Visible == true ||
			(closed == null && (IsGameplayInputLocked || GetTree().Paused || _turnManager.State.IsGameOver)))
			return false;
		CancelTools();
		if (_millView == null)
		{
			_millView = new MillView();
			_millView.Build(this,_turnManager,_mill,_trail);
		}
		_millView.Open(closed);
		return true;
	}

	internal void ChangeGate(Sluice gate)
	{
		if ((GetTree().Paused && _millView?.Visible != true) || IsGameplayInputLocked ||
			_gameHub.IsPresenting || !_turnManager.SetGate(gate)) return;
		CancelTools();
		_gameHub.RefreshSluice();
		SaveRun();
	}

	private WildlifeTrail _trail;
	private bool? _archivedLight;
	internal LightPath LanternPath { get; private set; }

	internal void RefreshLightPath()
	{
		if (_trail?.LandingTile == null) return;
		_mill?.SetYear(_turnManager.State.Mill);
		var previous = LanternPath;
		LanternPath = LightPath.ToBridge(_boardManager.BoardData);
		bool lit = LanternPath?.Connected == true;
		_trail.Light(lit);
		if (!InAlbum && _turnManager.HabitatFound && _archivedLight != true && _archivedLight != lit)
		{
			_archivedLight = lit;
			if (!ForestVisit.Remember(_turnManager,_boardManager.BoardData,lit) && _turnManager.State.Water > 0)
				_gameHub.Notice("Der Tierbesuch konnte nicht im Album gesichert werden.",ForestUI.Danger);
		}
		if (lit && previous is { Connected: false })
			_gameHub.Notice("Der Lichterpfad steht! Die Brücke leuchtet.",ForestUI.Gold,4);
	}

	// All siblings have entered the tree before the board generates its shore.
	// Keep classic and tutorial islands intact.
	public override void _EnterTree()
	{
		var bridge = GetNodeOrNull<StylizedBridgeController>("../Waldbruecke");
		if (bridge != null)
		{
			bridge.BridgeEnabled = _gardenSlot != null || _nextPlan.HasBridge;
			bridge.HasMill = _gardenSlot != null || _nextPlan.IsMill;
			bridge.HasDen = _nextPlan.Habitat?.Id == Chapter.Fox;
		}
	}

	private void WelcomeVisitor()
	{
		CreateVisitor(false);
		RefreshLightPath();
	}

	private void BackToAlbum()
	{
		GetTree().Paused = false;
		MainMenu.ReturnToAlbum(_turnManager.Plan.Chapter);
		const string menu = "res://scenes/UI/MainMenu.tscn";
		if (SceneTransition.Instance != null)
			SceneTransition.Instance.ChangeScene(menu);
		else
			GetTree().ChangeSceneToFile(menu);
	}

	private void CreateVisitor(bool resumed)
	{
		if (_visitor != null || _turnManager.Plan.Habitat == null)
			return;
		_visitor = new ForestVisitor { Name = "Visitor" };
		AddChild(_visitor);
		_visitor.Populate(_turnManager.Plan.Habitat, _trail, GetNode<CanvasLayer>("../UI/CanvasLayer"), resumed);
	}

	public void Visit()
	{
		if (_visitor == null || IsGameplayInputLocked || _gameHub.IsPresenting || _turnManager.State.IsGameOver)
			return;
		CancelTools();
		_visitor.Visit();
	}

	// Winning and welcoming the animal can happen on the same day. Let
	// the player see the crossing before choosing to continue or leave.
	internal bool VisitFromResult(System.Action closed) =>
		_turnManager.State is { IsGameOver: true, HasWon: true } && _visitor?.Visit(closed) == true;

	public void OpenPostcard()
	{
		if (GetTree().Paused || TutorialVisible || IsGameplayInputLocked || _gameHub.IsPresenting ||
			_turnManager.State.IsGameOver)
			return;
		CancelTools();
		PostcardCamera.Open(this);
	}

	public bool EndVisit()
	{
		if (_millView?.Visible == true)
		{
			_millView.Close();
			return true;
		}
		if (_visitor?.Visiting != true)
			return false;
		if (!_loading) _visitor.Back();
		return true;
	}

	private PlacementGuide _guide;
	private PlantType _guideType;
	private HexTile _keyboardTarget;
	private Vector2 _lastPointer;
	private Transform3D _lastView;
	private bool _hasPreview;

	public bool TutorialVisible => IsInstanceValid(_tutorialManager) && _tutorialManager.IsShowing;

	public bool CancelTools()
	{
		bool active = _isShovelDragActive || _isCardDragActive;
		if (_isShovelDragActive)
			CancelShovelDrag();
		_cardHand?.CancelDrag();
		return active;
	}

	private bool HandleKeys(InputEventKey key)
	{
		if (!key.Pressed || key.Echo || _turnManager?.State == null ||
			_turnManager.State.IsGameOver || _isPlantInspectionLocked || GetTree().Paused)
			return false;
		if (key.Keycode == Key.Space && _gameHub.IsPresenting)
		{
			_gameHub.SkipNight();
			return true;
		}
		if (IsGameplayInputLocked)
			return false;
		if (key.Keycode is Key.Key1 or Key.Key2 or Key.Key3)
		{
			if (_isShovelDragActive)
				CancelShovelDrag();
			if (!TutorialVisible || _tutorialManager.AllowsCardInput)
			{
				_cardHand.Pick((int)key.Keycode - (int)Key.Key1);
				if (_isCardDragActive)
					AimCard(Vector2.Zero);
			}
			return true;
		}
		if (_isCardDragActive)
		{
			if (key.Keycode is Key.Enter or Key.KpEnter)
			{
				if (_cardHand.UsingKeyboardAim)
					_cardHand.PlaceAimedCard();
				else
					AimCard(Vector2.Zero);
				return true;
			}
			Vector2 direction = key.Keycode switch
			{
				Key.Left => Vector2.Left,
				Key.Right => Vector2.Right,
				Key.Up => Vector2.Up,
				Key.Down => Vector2.Down,
				_ => Vector2.Zero
			};
			if (direction != Vector2.Zero)
			{
				AimCard(direction);
				return true;
			}
		}
		if (TutorialVisible)
		{
			if (key.Keycode == Key.Space && CanFinishDay)
			{
				OnEndTurnButtonPressed();
				return true;
			}
			return false;
		}
		if (key.Keycode == Key.Z && (key.CtrlPressed || key.MetaPressed))
		{
			UndoLastPlacement();
			return true;
		}
		if (key.Keycode is Key.Tab or Key.L or Key.R or Key.B || (key.Keycode == Key.T && _turnManager.Plan.HasBridge))
		{
			_gameHub.OpenJournalAt(key.Keycode);
			return true;
		}
		if (_turnManager.State.Mill is { } year && key.Keycode is Key.G or Key.M)
		{
			if (key.Keycode == Key.G) ChangeGate((Sluice)(((int)year.Gate+1)%3));
			else OpenMill();
			return true;
		}
		if (key.Keycode == Key.V && _visitor != null)
		{
			Visit();
			return true;
		}
		if (key.Keycode == Key.P)
		{
			OpenPostcard();
			return true;
		}
		if (key.Keycode == Key.Home)
		{
			_cameraRig?.ShowBoardOverview();
			return true;
		}
		if (key.Keycode == Key.Space && !_isCardDragActive && !_isShovelDragActive)
		{
			OnEndTurnButtonPressed();
			return true;
		}
		return false;
	}

	public void UndoLastPlacement()
	{
		if (IsGameplayInputLocked || TutorialVisible || GetTree().Paused)
			return;
		CancelTools();
		if (!_turnManager.UndoPlacement())
		{
			_gameHub.Notice("Heute wurde noch keine Karte gelegt.", ForestUI.Paper);
			return;
		}
		RefreshGameInterfaces();
		SaveRun();
		_gameHub.Notice("Karte zurück auf der Hand", ForestUI.Mint);
	}

	public void PlantFromMap(CardData card, HexTileData field)
	{
		if (card == null || field == null || GetTree().Paused || TutorialVisible || IsGameplayInputLocked ||
			!_turnManager.State.HandCards.Contains(card) || _turnManager.State.IsGameOver)
			return;
		var tile = _boardManager.GetTileView(field.Coord);
		if (!TryPlacePlantOnReleasedTile(card.PlantType, tile, card))
			return;
		RefreshGameInterfaces();
		_gameHub.Notice($"{card.PlantDefinition.DisplayName} gepflanzt   ·   Strg+Z zurück", ForestUI.Mint);
	}

	internal void ApplyPlan(TrialPlant[] plants, Sluice? gate)
	{
		if (GetTree().Paused || TutorialVisible || IsGameplayInputLocked || _gameHub.IsPresenting ||
			!WaterForecast.CanApply(_turnManager,_boardManager.BoardData,plants))
			return;
		CancelTools();
		if (gate is { } choice) _turnManager.SetGate(choice);
		foreach (var (card,field) in plants)
			if (!_turnManager.TryPlayCardOnTile(card,field,out var reason))
			{
				GD.PrintErr($"Pflanzplan konnte nicht übernommen werden: {reason}");
				RefreshGameInterfaces();
				SaveRun();
				_gameHub.Notice("Prüfe deinen Wald. Der Plan war nicht mehr vollständig möglich.",ForestUI.Danger);
				return;
			}
		RefreshGameInterfaces();
		SaveRun();
		string summary = plants.Length switch
		{
			0 => "Wehr umgestellt",
			1 => $"{plants[0].Card.CardName} gepflanzt   ·   Strg+Z zurück",
			_ => $"{plants.Length} Karten gepflanzt   ·   Strg+Z einzeln zurück"
		};
		_gameHub.Notice(summary,ForestUI.Mint);
	}

	public void ExchangeCard(int slot, PlantType plant)
	{
		if (GetTree().Paused || IsGameplayInputLocked || !_turnManager.Trade(slot, plant))
			return;
		RefreshGameInterfaces();
		SaveRun();
		_gameHub.Notice($"{PlantDatabase.Get(plant).DisplayName} auf der Hand   ·   −{TurnManager.TradeCost} Wasser", ForestUI.Gold);
	}

	public void SpendDew(DewGift gift)
	{
		if (GetTree().Paused || IsGameplayInputLocked || !_turnManager.UseDew(gift))
			return;
		RefreshGameInterfaces();
		SaveRun();
		_gameHub.Notice(gift == DewGift.Water ? "Morgentau füllt den Vorrat auf." :
			"Deine Jungpflanzen wachsen einen Tag.", ForestUI.Water);
	}

	private void AimCard(Vector2 direction)
	{
		var target = _guide.Navigate(_currentPreviewTile, direction);
		if (target == null)
			return;
		_keyboardTarget = target;
		_hasPreview = false;
		_cardHand.AimAt(target.GlobalPosition + Vector3.Up * 0.11f);
	}

	internal bool GuideToBridge => LanternPath != null &&
		(_turnManager.HabitatFound || _turnManager.Plan.Chapter == Chapter.Duck ||
			_turnManager.State.Mill?.Current == Season.Winter);

	internal bool HelpsGoal(HexTileData tile, PlantType plantType) =>
		GuideToBridge ? LanternPath.Steps.Contains(tile) :
		_turnManager.State.Mill?.Helps(_boardManager.BoardData,tile,plantType) == true ||
		_turnManager.Plan.Habitat?.WouldHelp(_boardManager.BoardData,tile,plantType,LanternPath) == true;

	private void StartGuide(PlantType plantType)
	{
		_guideType = plantType;
		var card = _cardHand.ActiveCard;
		_guide.Begin(_boardManager, tile => tile.CanPlacePlant(card.PlantDefinition) &&
			(!TutorialVisible || _tutorialManager.CanPlayCard(card, tile)),
			tile => HelpsGoal(tile,plantType));
		if (_guide.HasTargets)
			_gameHub.PreviewPlant(card.PlantDefinition);
		_gameHub.ShowPlacement(PlacementHint(plantType), !_guide.HasTargets);
	}

	private void FinishGuide()
	{
		_guideType = PlantType.None;
		_keyboardTarget = null;
		_gameHub?.PreviewPlant(null);
		_hasPreview = false;
		_guide?.Hide();
		_gameHub?.ShowPlacement("");
	}

	private string PlacementHint(PlantType type)
	{
		var plant = PlantDatabase.Get(type);
		bool shade = type is PlantType.Moss or PlantType.Mushroom;
		if (!_guide.HasTargets)
			return shade ? "Kein freier Schattenplatz. Eine reife Birke spendet Schatten." :
				"Kein heller Platz frei. Mit Esc zurück zur Hand.";
		string light = shade ? "Halbschatten oder Schatten" : "Sonne oder Halbschatten";
		string hint = !_guide.HasPartners ? light : GuideToBridge
			? "Stern für eine Lücke im Lichterpfad" : "Goldener Stern für ein passendes Paar";
		string control = _cardHand.UsingKeyboardAim ? "Pfeiltasten wählen   ·   Enter pflanzt   ·   Esc zurück" :
			$"{plant.GrowthRounds} Tage bis zur Reife   ·   Esc zurück";
		return $"{plant.DisplayName}   ·   {hint}\n{control}";
	}

	private static string PlacementError(PlantType type, HexTileData tile)
	{
		if (tile == null)
			return "Wähle ein markiertes Feld.";
		if (tile.IsBlocked)
			return tile.BlockedRounds == 1 ? "Dieses Feld ist noch einen Tag gesperrt." :
				$"Dieses Feld ist noch {tile.BlockedRounds} Tage gesperrt.";
		if (tile.IsOccupied)
			return $"Hier wächst bereits {tile.Plant.Definition.DisplayName}.";
		if (!tile.CanPlacePlant(PlantDatabase.Get(type)))
			return tile.LightLevel == LightLevel.Sun ? "Zu sonnig. Wähle ein Feld im Schatten." :
				"Zu dunkel. Wähle Sonne oder Halbschatten.";
		return "Wähle das markierte Feld im Tutorial.";
	}
}
