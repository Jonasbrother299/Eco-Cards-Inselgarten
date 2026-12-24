using Godot;
using System.Linq;

// Lessons advance on real board actions. The practice run has its own game
// config and never replaces an existing save or records a competitive win.
public partial class TutorialManager : Node
{
	private enum Lesson { Moss = 1, FirstNight, Growth, Mushroom, Rain, Finished }

	private TutorialOverlay _overlay;
	private BoardManager _board;
	private CardHandUI _hand;
	private TurnManager _turn;
	private PlacementGuide _guide;
	private HexCoord _moss;
	private Lesson _lesson;
	private PlantType RequiredPlant => _lesson switch
	{
		Lesson.Moss => PlantType.Moss,
		Lesson.Mushroom => PlantType.Mushroom,
		_ => PlantType.None
	};

	public bool IsShowing { get; private set; }
	public bool AllowsCardInput => RequiredPlant != PlantType.None;
	public bool CanEndTurn() => _lesson is Lesson.FirstNight or Lesson.Growth or Lesson.Rain;
	public event System.Action LessonChanged;

	public void Start(TutorialOverlay overlay, BoardManager board, CardHandUI hand, TurnManager turn, PlacementGuide guide)
	{
		_overlay = overlay;
		_board = board;
		_hand = hand;
		_turn = turn;
		_guide = guide;
		_overlay.Begin();
		_overlay.PracticeRequested += Practice;
		_overlay.MenuRequested += Leave;
		_turn.PlantPlaced += OnPlantPlaced;
		_turn.TurnStarted += OnTurnStarted;
		IsShowing = true;
		Teach(Lesson.Moss);
	}

	public override void _ExitTree()
	{
		if (_turn != null)
		{
			_turn.PlantPlaced -= OnPlantPlaced;
			_turn.TurnStarted -= OnTurnStarted;
		}
		if (_overlay != null)
		{
			_overlay.PracticeRequested -= Practice;
			_overlay.MenuRequested -= Leave;
		}
	}

	public bool CanPlayCard(CardData card, HexTileData tile) =>
		AllowsCardInput && card?.PlantType == RequiredPlant && IsTarget(tile);

	private bool IsTarget(HexTileData tile)
	{
		if (tile == null || !AllowsCardInput || !tile.CanPlacePlant(PlantDatabase.Get(RequiredPlant)))
			return false;
		return _lesson == Lesson.Moss ||
			_board.GetNeighborData(_moss).Any(t => t.Coord.Equals(tile.Coord));
	}

	public void RefreshTutorialHighlights()
	{
		if (IsShowing && AllowsCardInput && _hand.ActiveCard == null && !_guide.Visible)
			_guide.Begin(_board, IsTarget);
	}

	private void OnPlantPlaced(PlantType plant, HexCoord coord)
	{
		if (!IsShowing)
			return;
		if (_lesson == Lesson.Moss && plant == PlantType.Moss)
		{
			_moss = coord;
			Teach(Lesson.FirstNight);
		}
		else if (_lesson == Lesson.Mushroom && plant == PlantType.Mushroom)
			Teach(Lesson.Rain);
	}

	private void OnTurnStarted(int round)
	{
		if (!IsShowing)
			return;
		if (_lesson == Lesson.FirstNight)
		{
			// The second night brings predictable rain for the weather lesson.
			_turn.Config.EventsUnlocked = true;
			Teach(Lesson.Growth);
		}
		else if (_lesson == Lesson.Growth)
			Teach(Lesson.Mushroom);
		else if (_lesson == Lesson.Rain)
			Teach(Lesson.Finished);
	}

	private void Teach(Lesson lesson)
	{
		_lesson = lesson;
		var state = _turn.State;
		var moss = PlantDatabase.Get(PlantType.Moss);
		int slot = state.HandCards.FindIndex(c => c.PlantType == RequiredPlant) + 1;
		if (AllowsCardInput && (slot == 0 || !_board.BoardData.Tiles.Values.Any(IsTarget)))
		{
			Practice();
			return;
		}
		_hand.SetCardInteractionFilter(c => AllowsCardInput && c.PlantType == RequiredPlant);
		_guide.Hide();
		RefreshTutorialHighlights();
		LessonChanged?.Invoke();

		switch (lesson)
		{
			case Lesson.Moss:
				Show("Im Schatten",
					$"Sammle {_turn.Config.WinWaterLimit} Wasser für die Eiche. Moos mag Schatten. Der Mond oben auf der Karte zeigt dir das.",
					$"Wähle Moos mit Klick oder {slot}. Klicke dann auf ein helles Feld.");
				break;
			case Lesson.FirstNight:
				Show("Der erste Abend",
					$"Der rote Tropfen zeigt den Verbrauch. Das Moos braucht täglich {moss.WaterConsumption} Wasser. Bei null verdorrt die Eiche.",
					"Beende den Tag mit „Nächster Tag“ oder der Leertaste.");
				break;
			case Lesson.Growth:
				Show("Ein Tag Geduld",
					$"Das Moos wächst noch einen Tag. Danach liefert es {moss.WaterProduction} Wasser und braucht {moss.WaterConsumption}. Du darfst Karten behalten.",
					"Lass die Karten auf der Hand und beende den Tag.");
				break;
			case Lesson.Mushroom:
				Show("Gute Nachbarn",
					"Ein reifer Pilz neben dem Moos erhöht dessen Ertrag. Auch der Pilz braucht Schatten.",
					$"Wähle den Pilz mit Klick oder {slot}. Pflanze ihn neben das Moos.");
				break;
			case Lesson.Rain:
				Show("Ein Regenschauer",
					"Regen bringt heute zusätzliches Wasser. Rechts oben siehst du schon den Vorrat für morgen.",
					"Beende den Tag. Mit einer zweiten Leertaste überspringst du die Nacht.");
				break;
			case Lesson.Finished:
				Show("Dein erster Wald",
					"Reife Pflanzen können sich ausbreiten. Klicke sie an, um ihre Wirkung zu sehen. Im Tagebuch findest du die Bilanz.",
					"Übe ohne Speichern weiter oder starte im Menü die Waldchronik.");
				break;
		}
	}

	private void Show(string title, string text, string action) =>
		_overlay.ShowLesson((int)_lesson, title, text, action);

	private void Practice()
	{
		IsShowing = false;
		_hand.CancelDrag();
		_hand.ClearCardInteractionFilter();
		_guide.Hide();
		_overlay.Hide();
		_turn.Config.EventsUnlocked = true;
		LessonChanged?.Invoke();
	}

	private void Leave()
	{
		_hand.CancelDrag();
		GameManager.ClearTutorialSkipRequest();
		const string menu = "res://scenes/UI/MainMenu.tscn";
		if (SceneTransition.Instance != null)
			SceneTransition.Instance.ChangeScene(menu);
		else
			GetTree().ChangeSceneToFile(menu);
	}
}
