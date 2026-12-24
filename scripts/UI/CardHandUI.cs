using Godot;
using System;
using System.Collections.Generic;

public partial class CardHandUI : Control
{
	public event Action<PlantType> PlantCardSelected;
	public event Action<PlantType, Vector2> PlantCardDragged;
	public event Action<PlantType, Vector2> PlantCardDragReleased;
	public event Action PlantCardDragCanceled;

	[Export] public Vector2 CardSize = new Vector2(95, 140);
	[Export] public float HoverLift = 90.0f;
	[Export] public float HoverScale = 1.25f;
	[Export] public float HoverDuration = 0.14f;

	[Export] public float CardSpacing = 65.0f;
	[Export] public float FanRotationDegrees = 7.0f;
	[Export] public float FanYOffset = 14.0f;

	[Export] public float HandHeight = 320.0f;
	[Export] public float HandBottomOffset = 20.0f;

	[Export] public float HoverHitboxGrow = 18.0f;

	[ExportGroup("Deal Animation")]
	[Export(PropertyHint.Range, "0.05,1.0,0.01")]
	public float DealDuration = 0.28f;

	[Export(PropertyHint.Range, "0.0,0.3,0.01")]
	public float DealStagger = 0.08f;

	[Export(PropertyHint.Range, "0.0,300.0,1.0")]
	public float DealStartYOffset = 90.0f;

	[Export(PropertyHint.Range, "0.5,1.0,0.01")]
	public float DealStartScale = 0.82f;

	private const float DragScale = 0.34f;

	private const int HoverZIndex = 100;
	private const int DragZIndex = 200;

	private readonly List<TextureRect> _cards = new();

	private readonly Dictionary<TextureRect, CardData> _cardDataByCard = new();
	private readonly Dictionary<TextureRect, Tween> _tweens = new();
	private readonly Dictionary<TextureRect, Vector2> _basePositions = new();
	private readonly Dictionary<TextureRect, float> _baseRotations = new();
	private readonly Dictionary<TextureRect, int> _baseZIndexes = new();

	private TextureRect _hoveredCard;

	private TextureRect _selectedCard;
	private PlantType? _selectedPlantType = null;

	private TextureRect _draggedCard;
	private PlantType? _draggedPlantType = null;
	private bool _interactionEnabled = true;
	private bool _isDragging = false;
	private bool _removeDraggedCardAfterRelease = false;
	private Func<CardData, bool> _cardInteractionFilter;


	private Vector2 _pressPosition;
	private bool _clickToPlace;
	private Vector3? _keyboardAim;
	private bool? _wasAiming;
	public bool UsingKeyboardAim => _keyboardAim.HasValue;
	private bool _resolvingDrop;
	public CardData ActiveCard => _draggedCard == null ? null : _cardDataByCard.GetValueOrDefault(_draggedCard);

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		ClipContents = false;
		SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
		GetViewport().SizeChanged += SetupPosition;
		SetupPosition();
	}

	public override void _ExitTree()
	{
		GetViewport().SizeChanged -= SetupPosition;
	}

	public override void _Process(double delta)
	{
		if (!_interactionEnabled)
			return;
		if (_isDragging)
			UpdateDraggedCard();
		else
			UpdateHoveredCard();
	}

	public override void _Input(InputEvent inputEvent)
	{
		if (!_interactionEnabled)
			return;
		if (inputEvent is InputEventMouseMotion motion && motion.Relative.LengthSquared() > 0)
			_keyboardAim = null;
		if (inputEvent is not InputEventMouseButton mouseButton)
			return;
		if (mouseButton.Pressed && mouseButton.ButtonIndex == MouseButton.Left)
			_keyboardAim = null;

		if (mouseButton.ButtonIndex == MouseButton.Right && mouseButton.Pressed && _isDragging)
		{
			CancelDrag();
			GetViewport().SetInputAsHandled();
			return;
		}

		if (mouseButton.ButtonIndex != MouseButton.Left)
			return;

		if (mouseButton.Pressed)
		{
			if (_isDragging && !_clickToPlace)
				return;
			if (GetViewport().GuiGetHoveredControl() is BaseButton)
			{
				CancelDrag();
				return;
			}
			TextureRect hit = GetCardUnderMouse();
			if (_isDragging && hit == null)
			{
				EndDrag();
				GetViewport().SetInputAsHandled();
				return;
			}
			if (hit == null)
				return;
			CancelDrag();
			BeginPick(hit, false);
		}
		else
		{
			if (!_isDragging || _clickToPlace)
				return;
			if (mouseButton.Position.DistanceTo(_pressPosition) <= 8)
				_clickToPlace = true;
			else
				EndDrag();
		}
		GetViewport().SetInputAsHandled();
	}

	public void Pick(int index)
	{
		if (!_interactionEnabled || index < 0 || index >= _cards.Count)
			return;
		TextureRect card = _cards[index];
		bool same = card == _draggedCard;
		CancelDrag();
		if (!same)
			BeginPick(card, true);
	}

	public void AimAt(Vector3 point)
	{
		_keyboardAim = point;
		UpdateDraggedCard();
	}

	public void PlaceAimedCard()
	{
		if (_isDragging && UsingKeyboardAim)
			EndDrag();
	}

	private Vector2 DragPosition() => _keyboardAim is Vector3 point && GetViewport().GetCamera3D() is { } camera
		? camera.UnprojectPosition(point) : GetViewport().GetMousePosition();

	private void BeginPick(TextureRect card, bool clickToPlace)
	{
		if (!_cardDataByCard.TryGetValue(card, out var data) || !CanInteractWithCard(data))
			return;
		_pressPosition = GetViewport().GetMousePosition();
		_clickToPlace = clickToPlace;
		if (_hoveredCard != null && _hoveredCard != card)
			AnimateCard(_hoveredCard, false);
		SelectCard(card, data);
		StartDrag(card, data);
	}

	private void SetupPosition()
	{
		Vector2 bounds = GetViewportRect().Size;
		float scale = ForestUI.GameScale(bounds);
		Scale = Vector2.One * scale;
		Size = new Vector2(bounds.X / scale, HandHeight);
		Position = new Vector2(0, bounds.Y - scale * (HandHeight + HandBottomOffset));
		CancelDrag();
		_hoveredCard = null;
		LayoutRefreshedHand();
	}

	public void SetCards(IReadOnlyList<CardData> cards)
	{
		if (MatchesCurrentCards(cards))
			return;

		ResetInteractionState();

		List<TextureRect> previousCards = new List<TextureRect>(_cards);
		List<TextureRect> orderedCards = new List<TextureRect>();
		List<TextureRect> addedCards = new List<TextureRect>();
		HashSet<TextureRect> reusedCards = new HashSet<TextureRect>();

		if (cards != null)
		{
			for (int i = 0; i < cards.Count; i++)
			{
				CardData cardData = cards[i];

				if (cardData?.CardImage == null)
				{
					GD.PrintErr(
						$"Card image not found for hand card at index {i}.");
					continue;
				}

				TextureRect card = FindExistingCard(
					previousCards,
					reusedCards,
					cardData);

				if (card == null)
				{
					card = CreateCard(cardData);
					addedCards.Add(card);
				}
				else
				{
					reusedCards.Add(card);
				}

				orderedCards.Add(card);
			}
		}

		foreach (TextureRect previousCard in previousCards)
		{
			if (!reusedCards.Contains(previousCard))
				RemoveCardVisual(previousCard);
		}

		_cards.Clear();
		_cards.AddRange(orderedCards);

		LayoutRefreshedHand(addedCards);
		UpdateCardAvailabilityVisuals();
	}

	private bool MatchesCurrentCards(IReadOnlyList<CardData> cards)
	{
		int requestedCount = cards?.Count ?? 0;
		if (_cards.Count != requestedCount)
			return false;

		for (int i = 0; i < requestedCount; i++)
		{
			if (!_cardDataByCard.TryGetValue(
					_cards[i],
					out CardData currentCardData))
			{
				return false;
			}

			if (!ReferenceEquals(currentCardData, cards[i]))
				return false;
		}

		return true;
	}

	private void ResetInteractionState()
	{
		_hoveredCard = null;
		_selectedCard = null;
		_selectedPlantType = null;
		_keyboardAim = null;
		_draggedCard = null;
		_draggedPlantType = null;
		_isDragging = false;
		_removeDraggedCardAfterRelease = false;
	}

	public void SetInteractionEnabled(bool isEnabled)
	{
		if (_interactionEnabled == isEnabled)
			return;

		_interactionEnabled = isEnabled;
		SetProcessInput(isEnabled);

		if (!isEnabled)
			CancelDrag();
	}

	public void SetCardInteractionFilter(Func<CardData, bool> filter)
	{
		_cardInteractionFilter = filter;

		if (_isDragging && !_resolvingDrop &&
			_draggedCard != null &&
			_cardDataByCard.TryGetValue(_draggedCard, out CardData draggedData) &&
			!CanInteractWithCard(draggedData))
		{
			CancelDrag();
		}

		UpdateCardAvailabilityVisuals();
	}

	public void ClearCardInteractionFilter()
	{
		_cardInteractionFilter = null;
		UpdateCardAvailabilityVisuals();
	}

	private bool CanInteractWithCard(CardData cardData)
	{
		return cardData != null &&
			(_cardInteractionFilter == null || _cardInteractionFilter(cardData));
	}

	private void UpdateCardAvailabilityVisuals()
	{
		if (_hoveredCard != null &&
			_cardDataByCard.TryGetValue(_hoveredCard, out CardData hoveredData) &&
			!CanInteractWithCard(hoveredData))
		{
			AnimateCard(_hoveredCard, false);
			_hoveredCard = null;
		}

		foreach (TextureRect card in _cards)
		{
			if (card == null || !IsInstanceValid(card))
				continue;

			if (!_cardDataByCard.TryGetValue(card, out CardData cardData))
				continue;

			card.Modulate = CanInteractWithCard(cardData)
				? Colors.White
				: new Color(0.45f, 0.45f, 0.45f, 0.55f);
		}
	}

	private TextureRect FindExistingCard(
		IReadOnlyList<TextureRect> previousCards,
		HashSet<TextureRect> reusedCards,
		CardData cardData)
	{
		foreach (TextureRect card in previousCards)
		{
			if (reusedCards.Contains(card))
				continue;

			if (_cardDataByCard.TryGetValue(
					card,
					out CardData existingCardData) &&
				ReferenceEquals(existingCardData, cardData))
			{
				return card;
			}
		}

		return null;
	}

	private TextureRect CreateCard(CardData cardData)
	{
		TextureRect card = new TextureRect();

		card.Texture = cardData.CardImage;
		card.TextureFilter = TextureFilterEnum.LinearWithMipmaps;
		card.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
		card.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;

		card.CustomMinimumSize = CardSize;
		card.Size = CardSize;
		card.PivotOffset = CardSize / 2.0f;

		card.MouseFilter = MouseFilterEnum.Ignore;
		card.ZAsRelative = false;

		_cardDataByCard[card] = cardData;

		var shortcut = ForestUI.Text(card, "", CardSize.X / 2 - 17, -24, 34, 34, 20, ForestUI.Gold, true, center: true);
		shortcut.Name = "Shortcut";
		shortcut.AddThemeStyleboxOverride("normal", ForestUI.Box(ForestUI.Ink, ForestUI.Edge, 16, 2));
		AddChild(card);
		return card;
	}

	private void LayoutRefreshedHand(IReadOnlyList<TextureRect> addedCards = null)
	{
		var addedCardSet = addedCards == null ? null : new HashSet<TextureRect>(addedCards);
		int totalCards = _cards.Count;
		int addedCardIndex = 0;

		if (totalCards == 0)
			return;

		Vector2 viewportSize = Size;
		float centerIndex = (totalCards - 1) / 2.0f;
		float availableSpan = Mathf.Max(viewportSize.X - CardSize.X * 2.0f, 0.0f);
		float spacing = totalCards > 1
			? Mathf.Min(CardSpacing, availableSpan / (totalCards - 1))
			: 0.0f;

		for (int i = 0; i < totalCards; i++)
		{
			TextureRect card = _cards[i];
			float relativeIndex = i - centerIndex;
			float fanIndex = relativeIndex / Mathf.Max(centerIndex, 1.0f);
			float centerX = viewportSize.X / 2.0f - CardSize.X / 2.0f;
			float baseX = centerX + relativeIndex * spacing;
			float baseY = 80.0f + Mathf.Abs(fanIndex) * FanYOffset;
			Vector2 basePosition = new Vector2(baseX, baseY);
			float baseRotation = fanIndex * FanRotationDegrees;

			_basePositions[card] = basePosition;
			_baseRotations[card] = baseRotation;
			_baseZIndexes[card] = i;
			card.ZIndex = i;
			card.GetNode<Label>("Shortcut").Text = (i + 1).ToString();

			if (addedCardSet == null)
				AnimateCard(card, false);
			else if (addedCardSet.Contains(card))
			{
				AnimateCardIntoHand(card, addedCardIndex);
				addedCardIndex++;
			}
			else
			{
				SetCardToBaseState(card);
			}
		}

		RestoreDefaultChildOrder();
	}

	private void SetCardToBaseState(TextureRect card)
	{
		if (_tweens.TryGetValue(card, out Tween oldTween))
		{
			oldTween.Kill();
			_tweens.Remove(card);
		}

		card.Position = _basePositions[card];
		card.RotationDegrees = _baseRotations[card];
		card.Scale = Vector2.One;
		card.Modulate = Colors.White;
		card.ZIndex = _baseZIndexes[card];
	}

	private void RemoveCardVisual(TextureRect card)
	{
		if (_tweens.TryGetValue(card, out Tween oldTween))
		{
			oldTween.Kill();
			_tweens.Remove(card);
		}

		_cardDataByCard.Remove(card);
		_basePositions.Remove(card);
		_baseRotations.Remove(card);
		_baseZIndexes.Remove(card);
		card.QueueFree();
	}

	private void AnimateCardIntoHand(TextureRect card, int index)
	{
		Vector2 targetPosition = _basePositions[card];
		float targetRotation = _baseRotations[card];

		card.Position = targetPosition + new Vector2(0.0f, DealStartYOffset);
		card.Scale = new Vector2(DealStartScale, DealStartScale);
		card.RotationDegrees = targetRotation;
		card.Modulate = Colors.White;

		Tween tween = CreateTween();
		tween.SetParallel(true);

		float delay = Mathf.Max(index, 0) * DealStagger;

		tween.TweenProperty(card, "position", targetPosition, DealDuration)
			.SetDelay(delay)
			.SetTrans(Tween.TransitionType.Cubic)
			.SetEase(Tween.EaseType.Out);
		tween.TweenProperty(card, "scale", Vector2.One, DealDuration)
			.SetDelay(delay)
			.SetTrans(Tween.TransitionType.Back)
			.SetEase(Tween.EaseType.Out);
		_tweens[card] = tween;
	}

	public void CommitDraggedCardPlacement()
	{
		if (!_isDragging || _draggedCard == null)
			return;

		_removeDraggedCardAfterRelease = true;
	}

	private void UpdateHoveredCard()
	{
		TextureRect nextHoveredCard = GetCardUnderMouse();

		if (_hoveredCard == nextHoveredCard)
			return;

		if (_hoveredCard != null && _hoveredCard != _selectedCard)
		{
			AnimateCard(_hoveredCard, false);
		}

		_hoveredCard = nextHoveredCard;

		if (_hoveredCard != null)
		{
			AnimateCard(_hoveredCard, true);
		}
	}

	private TextureRect GetCardUnderMouse()
	{
		Vector2 localMousePosition = GetLocalMousePosition();

		TextureRect bestCard = null;
		float bestScore = float.MaxValue;

		foreach (TextureRect card in _cards)
		{
			if (card == null || !IsInstanceValid(card))
				continue;

			if (!_cardDataByCard.TryGetValue(card, out CardData cardData) ||
				!CanInteractWithCard(cardData))
			{
				continue;
			}

			if (card == _draggedCard)
				continue;

			if (!_basePositions.ContainsKey(card))
				continue;

			Rect2 baseRect = new Rect2(_basePositions[card], CardSize).Grow(HoverHitboxGrow);
			Vector2 cardPoint = card.GetTransform().AffineInverse() * localMousePosition;

			bool mouseInsideBaseRect = baseRect.HasPoint(localMousePosition);
			bool mouseInsideCurrentRect = new Rect2(Vector2.Zero, CardSize).HasPoint(cardPoint);

			if (!mouseInsideBaseRect && !mouseInsideCurrentRect)
				continue;

			Vector2 baseCenter = baseRect.Position + baseRect.Size / 2.0f;

			float horizontalDistance = Mathf.Abs(localMousePosition.X - baseCenter.X);
			float verticalDistance = Mathf.Abs(localMousePosition.Y - baseCenter.Y);

			float score = horizontalDistance + verticalDistance * 0.35f;

			if (score < bestScore)
			{
				bestScore = score;
				bestCard = card;
			}
		}

		return bestCard;
	}

	private void UpdateDraggedCard()
	{
		if (_draggedCard == null)
			return;

		Vector2 viewportMousePosition = DragPosition();
		// In keyboard mode keep the card away from the destination and adjacent markers.
		Vector2 localMousePosition = GetGlobalTransformWithCanvas().AffineInverse() * viewportMousePosition;
		if (_wasAiming != UsingKeyboardAim)
		{
			_wasAiming = UsingKeyboardAim;
			_draggedCard.Scale = Vector2.One * (UsingKeyboardAim ? 1.06f : DragScale);
			_draggedCard.GetNode<Label>("Shortcut").Hide();
		}
		_draggedCard.Position = UsingKeyboardAim ? _basePositions[_draggedCard] + new Vector2(0, -20) :
			localMousePosition - _draggedCard.PivotOffset + new Vector2(63, -51);

		if (!_draggedPlantType.HasValue)
			return;

		PlantCardDragged?.Invoke(_draggedPlantType.Value, viewportMousePosition);

	}

	private void SelectCard(TextureRect card, CardData cardData)
	{
		if (_selectedCard != null && _selectedCard != card)
		{
			AnimateCard(_selectedCard, false);
		}

		_selectedCard = card;
		_selectedPlantType = cardData.PlantType;

		AnimateCard(card, true);

		if (_selectedPlantType.HasValue)
		{
			PlantCardSelected?.Invoke(_selectedPlantType.Value);
		}
	}

	private void StartDrag(TextureRect card, CardData cardData)
	{
		_wasAiming = null;
		_draggedCard = card;
		_draggedPlantType = cardData.PlantType;
		_isDragging = true;
		_removeDraggedCardAfterRelease = false;

		_hoveredCard = null;

		if (_tweens.TryGetValue(card, out Tween oldTween))
		{
			oldTween.Kill();
			_tweens.Remove(card);
		}

		BringCardToFront(card, DragZIndex);

		card.RotationDegrees = 0.0f;

		UpdateDraggedCard();
	}

	private void EndDrag()
	{
		if (_draggedCard == null)
			return;

		Vector2 mousePosition = DragPosition();

		if (_draggedPlantType.HasValue)
		{
			// Tutorial steps change the filter synchronously during placement.
			_resolvingDrop = true;
			try
			{
				PlantCardDragReleased?.Invoke(_draggedPlantType.Value, mousePosition);
			}
			finally
			{
				_resolvingDrop = false;
			}
		}

		TextureRect releasedCard = _draggedCard;
		bool shouldRemoveReleasedCard = _removeDraggedCardAfterRelease;

		_keyboardAim = null;
		_draggedCard = null;
		_draggedPlantType = null;
		_isDragging = false;
		_removeDraggedCardAfterRelease = false;

		_selectedCard = null;
		_selectedPlantType = null;
		_hoveredCard = null;

		if (shouldRemoveReleasedCard && releasedCard != null)
		{
			RemoveCardFromHand(releasedCard);
		}
		else
		{
			AnimateCard(releasedCard, false);
		}
	}

	public void CancelDrag()
	{
		if (!_isDragging || _draggedCard == null)
			return;

		TextureRect canceledCard = _draggedCard;

		_keyboardAim = null;
		_draggedCard = null;
		_draggedPlantType = null;
		_isDragging = false;
		_removeDraggedCardAfterRelease = false;

		_selectedCard = null;
		_selectedPlantType = null;
		_hoveredCard = null;

		AnimateCard(canceledCard, false);
		PlantCardDragCanceled?.Invoke();
	}

	private void RemoveCardFromHand(TextureRect card)
	{
		if (card == null)
			return;

		if (_tweens.TryGetValue(card, out Tween oldTween))
		{
			oldTween.Kill();
			_tweens.Remove(card);
		}

		_cards.Remove(card);
		_cardDataByCard.Remove(card);
		_basePositions.Remove(card);
		_baseRotations.Remove(card);
		_baseZIndexes.Remove(card);

		if (_hoveredCard == card)
			_hoveredCard = null;

		if (_selectedCard == card)
			_selectedCard = null;

		if (_draggedCard == card)
			_draggedCard = null;

		card.QueueFree();

		LayoutRefreshedHand();
	}

	public void ClearSelection()
	{
		if (_selectedCard != null)
		{
			AnimateCard(_selectedCard, false);
		}

		_selectedCard = null;
		_selectedPlantType = null;
		_hoveredCard = null;
	}

	private void AnimateCard(TextureRect card, bool isHovering)
	{
		if (card == null)
			return;

		if (!_basePositions.ContainsKey(card))
			return;

		if (_tweens.TryGetValue(card, out Tween oldTween))
		{
			oldTween.Kill();
			_tweens.Remove(card);
		}

		card.GetNode<Label>("Shortcut").Show();
		Vector2 basePosition = _basePositions[card];
		float baseRotation = _baseRotations[card];

		Vector2 targetPosition = isHovering
			? basePosition + new Vector2(0.0f, -HoverLift)
			: basePosition;

		Vector2 targetScale = isHovering
			? new Vector2(HoverScale, HoverScale)
			: Vector2.One;

		float targetRotation = isHovering ? 0.0f : baseRotation;

		if (isHovering)
		{
			BringCardToFront(card, HoverZIndex);
		}
		else
		{
			RestoreCardLayer(card);
		}

		Tween tween = CreateTween();
		tween.SetParallel(true);

		tween.TweenProperty(card, "position", targetPosition, HoverDuration)
			.SetTrans(Tween.TransitionType.Cubic)
			.SetEase(Tween.EaseType.Out);

		tween.TweenProperty(card, "scale", targetScale, HoverDuration)
			.SetTrans(Tween.TransitionType.Cubic)
			.SetEase(Tween.EaseType.Out);

		tween.TweenProperty(card, "rotation_degrees", targetRotation, HoverDuration)
			.SetTrans(Tween.TransitionType.Cubic)
			.SetEase(Tween.EaseType.Out);

		_tweens[card] = tween;
	}

	private void BringCardToFront(TextureRect card, int zIndex)
	{
		if (card == null)
			return;

		card.ZAsRelative = false;
		card.ZIndex = zIndex;

		int lastIndex = GetChildCount() - 1;

		if (lastIndex >= 0)
		{
			MoveChild(card, lastIndex);
		}
	}

	private void RestoreCardLayer(TextureRect card)
	{
		if (card == null)
			return;

		if (!_baseZIndexes.ContainsKey(card))
			return;

		card.ZAsRelative = false;
		card.ZIndex = _baseZIndexes[card];

		RestoreDefaultChildOrder();
	}

	private void RestoreDefaultChildOrder()
	{
		List<TextureRect> cards = new();

		foreach (Node child in GetChildren())
		{
			if (child is TextureRect card && _baseZIndexes.ContainsKey(card))
			{
				cards.Add(card);
			}
		}

		cards.Sort((a, b) => _baseZIndexes[a].CompareTo(_baseZIndexes[b]));

		for (int i = 0; i < cards.Count; i++)
		{
			MoveChild(cards[i], i);
		}
	}

}
