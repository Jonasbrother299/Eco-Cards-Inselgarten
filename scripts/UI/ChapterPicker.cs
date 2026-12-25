using Godot;
using System;
using static ForestUI;

public partial class ChapterPicker : Control
{
	public event Action<RunPlan> Selected;
	public event Action Closed;
	internal event Action<ForestVisit> Revisit;
	private Control _book;
	private Control _confirm;
	private Button _first;
	private Button _cancel;
	private Button _daily;
	private Button _puzzleButton;
	private PuzzleBook _puzzles;
	private AlbumBook _album;
	private Button _albumButton;
	private RunPlan _pending;
	private bool _fromBook;

	public override void _Ready()
	{
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		MouseFilter = MouseFilterEnum.Stop;
		var dim = new ColorRect { Color = new("061f20d9"), MouseFilter = MouseFilterEnum.Ignore };
		AddChild(dim);
		dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		_book = new Control { Name = "Book" };
		AddChild(_book);
		Text(_book, "Waldchronik", 0, 16, 1440, 82, 68, Paper, center: true)
			.AddThemeFontOverride("font", Display);
		Text(_book, "Schaffe einen Lebensraum aus ausgewachsenen Pflanzen und fülle den Wasservorrat der Eiche.",
			0, 100, 1440, 43, 24, Fog, center: true);
		for (int i = 0; i < Habitat.Chapters.Length; i++)
			AddChapter(Habitat.Chapters[i], 41 + 344 * i);

		Action(_book, "Back", "Zurück", 78, 764, 174, 72, 24, Close);
		_puzzleButton = Action(_book, "Puzzles", "Waldrätsel", 270, 764, 209, 72, 24, OpenPuzzles);
		_puzzleButton.TooltipText = "Neun kurze Rätsel. Deine laufende Partie bleibt erhalten.";
		_albumButton = Action(_book,"Album","Waldalbum",497,764,209,72,24,OpenAlbum);
		_albumButton.TooltipText = "Deine Tierfotos und Hinweise für alle zwölf Motive.";
		_daily = Action(_book, "Daily", "", 724, 764, 638, 72, 21, () => Choose(Today(), true));
		_daily.TooltipText = "Eine gemeinsame Herausforderung mit derselben Zufallsfolge bis 0 Uhr UTC.";

		_confirm = new Control { Name = "Confirm" };
		AddChild(_confirm);
		var box = Panel(_confirm, 330, 260, 780, 360, Ink, 30, 2);
		Text(box, "Neue Partie starten?", 20, 32, 740, 78, 44, Gold, true, center: true);
		Text(box, "Dein bisheriger Spielstand wird ersetzt. Erfolge und Bestzeiten bleiben erhalten.",
			60, 113, 660, 92, 26, Paper, wrap: true, center: true);
		_cancel = Action(box, "Cancel", "Abbrechen", 64, 238, 290, 70, 26, Cancel);
		Action(box, "Replace", "Neu beginnen", 426, 238, 290, 70, 26, Begin, true);
		Resized += Arrange;
		Arrange();
		Hide();
	}

	private void Arrange()
	{
		Fit(_book, Size, new(1440, 870));
		Fit(_confirm, Size, new(1440, 870));
	}

	private void AddChapter(Habitat habitat, int x)
	{
		RunPlan plan = new(habitat.Id);
		var cover = Panel(_book, x, 172, 326, 560, Ink, 18, 2);
		Animal(cover, habitat.Id, 12, 12, 302, 223);
		Text(cover, habitat.Title, 8, 244, 310, 57, 34, Paper, true, center: true);
		Text(cover, $"Start {habitat.StartingWater}   ·   Ziel {habitat.TargetWater} Wasser",
			10, 306, 306, 32, 21, Water, true, center: true);
		Text(cover, habitat.Goal, 20, 343, 286, 111, 23, Fog, wrap: true, center: true);
		int best = ForestRecords.Best(plan);
		var button = Action(cover, habitat.Id.ToString(), best == 0 ? "Spielen" : $"Bestzeit · {Days(best)}",
			19, 468, 288, 64, 24, () => Choose(plan, true), true);
		button.TooltipText = habitat.Story;
		_first ??= button;
	}

	internal void ShowAlbum(Chapter from)
	{
		Open();
		OpenAlbum();
		_album.FindChild($"Visit{from}",true,false)?.CallDeferred(Control.MethodName.GrabFocus);
	}

	private void OpenAlbum()
	{
		_book.Hide();
		_album = AlbumBook.Open(this,Chapter.Classic,() =>
		{
			_album = null;
			_book.Show();
			_albumButton.GrabFocus();
		},visit =>
		{
			Hide();
			Revisit?.Invoke(visit);
		});
	}

	private void OpenPuzzles()
	{
		if (_puzzles == null)
		{
			_puzzles = new PuzzleBook { Name = "PuzzleBook" };
			AddChild(_puzzles);
			_puzzles.Closed += () =>
			{
				_book.Show();
				_puzzleButton.GrabFocus();
			};
		}
		_book.Hide();
		_puzzles.Open();
	}

	private static RunPlan Today() => RunPlan.Daily(DateOnly.FromDateTime(DateTime.UtcNow));
	private static string Days(int days) => days == 1 ? "1 Tag" : $"{days} Tage";

	public void Open()
	{
		RunPlan today = Today();
		int best = ForestRecords.Best(today);
		_daily.Text = $"Tageswald   ·   {today.Habitat.Title}   ·   {today.DateLabel}" +
			(best > 0 ? $"   ·   Bestzeit {Days(best)}" : "");
		Show();
		_confirm.Hide();
		_book.Show();
		_first.GrabFocus();
	}

	public void Choose(RunPlan plan, bool fromBook)
	{
		_pending = plan;
		_fromBook = fromBook;
		if (ForestSave.Load() == null)
		{
			Begin();
			return;
		}
		Show();
		_book.Hide();
		_confirm.Show();
		_cancel.GrabFocus();
	}

	private void Begin()
	{
		Hide();
		Selected?.Invoke(_pending);
	}

	private void Cancel()
	{
		if (_fromBook)
			Open();
		else
			Close();
	}

	private void Close()
	{
		Hide();
		Closed?.Invoke();
	}

	public override void _Input(InputEvent inputEvent)
	{
		if (!Visible || _album != null || _puzzles?.Visible == true || !inputEvent.IsActionPressed("ui_cancel"))
			return;
		if (_confirm.Visible)
			Cancel();
		else
			Close();
		GetViewport().SetInputAsHandled();
	}
}
