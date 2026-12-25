using Godot;
using static ForestUI;

// The workbench can run entirely in the title scene. A prize is an offer,
// never a write to a garden. The same confirmation is used inside the island.
internal partial class GardenBook
{
	private Control _cover, _plans;
	private Label _heading, _details, _solved;
	private Button _library, _workshop, _firstBook, _secondBook;
	private int _libraryPage;
	private readonly Button[] _designs = new Button[GardenGifts.Count];
	private readonly Label[] _notes = new Label[GardenGifts.Count];
	private readonly GardenChart[] _charts = new GardenChart[GardenGifts.Count];
	private RillNotebook _progress;
	private GardenGift? _chosen;

	private void BuildGifts(Panel book)
	{
		_workshop = Action(book,"OpenWorkshop","Mühlenwerkstatt   ·   W",45,691,424,66,24,() => Workshop());
		_workshop.TooltipText = "Drehe die Rinnen und bringe alle Beete zum Blühen. Auch ohne eigenen Garten spielbar.";
		_solved = Text(book,"",476,691,187,66,22,Mint,true,center:true);
		_library = Action(book,"GiftShelf","",900,691,411,66,23,ToggleLibrary);
		_plans = Add(book,new Control { Name = "Gifts", Visible = false },0,0,682,671);
		Text(_plans,"Vorlagen",44,24,264,71,42,Paper,true);
		_firstBook = Action(_plans,"GiftPage1","Rätsel 1–8",320,33,158,58,21,() => GiftPage(0));
		_secondBook = Action(_plans,"GiftPage2","Rätsel 9–16",490,33,167,58,21,() => GiftPage(1));
		_firstBook.TooltipText = "Grundkurs   ·   Bild auf";
		_secondBook.TooltipText = "Meisterstücke   ·   Bild ab";
		for (int i=0;i<_designs.Length;i++)
		{
			var prize = new GardenGift(i);
			var season = prize.Season;
			var card = _designs[i] = Action(_plans,"Gift"+(i+1),"",46,111+i%4*142,611,128,24,() => Choose(prize));
			MillSymbol.Put(card,(MillSymbol.Mark)season,MillSymbol.Tone(season),27,26,73);
			Text(card,GardenGifts.Title(prize),123,10,325,58,29,Gold,true);
			_notes[i] = Text(card,"",123,64,449,48,21,Paper);
			_charts[i] = Add(card,new GardenChart { Plan = GardenGifts.Make(prize) },459,5,138,118);
		}
	}

	private void DisplayShelf(bool browse, GardenGift? picked = null)
	{
		_progress ??= new RillNotebook();
		_chosen = picked;
		if (picked.HasValue) _libraryPage = picked.Value.Page;
		Style(_firstBook,21,_libraryPage==0);
		Style(_secondBook,21,_libraryPage==1);
		int solved=0, earned=0;
		for (int i=0;i<_designs.Length;i++)
		{
			var prize = new GardenGift(i);
			_designs[i].Visible = _libraryPage==prize.Page;
			bool ready = _progress.Gift(prize);
			int n = (_progress.Complete(i*2)?1:0) + (_progress.Complete(i*2+1)?1:0);
			solved += n;
			if (ready)
			{
				earned++;
				if (browse && _designs[i].Visible) _chosen ??= prize;
			}
			_charts[i].Visible = ready;
			if (!ready)
				_notes[i].Text = $"Rätsel {i*2+1} und {i*2+2}   ·   {n}/2   ·   Spielen";
		}
		_solved.Text = $"{solved}/{RillPuzzle.Count} gelöst";
		_library.Text = browse ? "Frei gestalten   ·   V" : $"Vorlagen   ·   {earned}/{_designs.Length}   ·   V";
		_plans.Visible = browse;
		_cover.Visible = !browse;
		RefreshChoice();
	}

	private void RefreshChoice()
	{
		_heading.Text = _chosen.HasValue ? "Garten wählen" : "Deine Gärten";
		_details.Text = !_plans.Visible ? "Alle Änderungen werden im gewählten Garten gespeichert. Deine Partien bleiben erhalten." :
			_chosen is { } gift ? $"„{GardenGifts.Title(gift)}“ im gewählten Garten ansehen. Erst mit „Entwurf übernehmen“ ersetzt du ihn." :
			"Spiele links Vorlagen frei oder öffne rechts einen eigenen Garten. Je zwei Rätsel ergeben eine Vorlage.";
		for (int i=0;i<_designs.Length;i++)
		{
			var prize = new GardenGift(i);
			bool current = _chosen==prize;
			_designs[i].AddThemeStyleboxOverride("normal",current ?
				Box(new("345944"),Gold,14,3,5) : Box(Spruce,Edge,14,2,5));
			if (_charts[i].Visible)
				_notes[i].Text = MillYear.Name(prize.Season)+(current?"   ·   Ausgewählt":"   ·   Freigespielt");
		}
	}

	private void GiftPage(int page)
	{
		if (_libraryPage==page) return;
		_libraryPage = page;
		DisplayShelf(true);
		FocusDesign();
	}

	private void FocusDesign() => _designs[_chosen?.Index ?? _libraryPage*4].GrabFocus();

	private void Choose(GardenGift prize)
	{
		if (!_progress.Gift(prize))
		{
			int first = prize.First;
			Workshop(_progress.Complete(first)?first+1:first);
			return;
		}
		_chosen = prize;
		RefreshChoice();
		_first.GrabFocus();
	}

	private void ToggleLibrary()
	{
		DisplayShelf(!_plans.Visible);
		if (_plans.Visible) FocusDesign();
		else _first.GrabFocus();
	}

	private void Workshop(int? level = null)
	{
		_shelf.Hide();
		RillWorkshop.Enter(this,prize =>
		{
			_shelf.Show();
			_progress = null;
			DisplayShelf(_plans.Visible || prize.HasValue,prize ?? _chosen);
			if (prize.HasValue) _first.GrabFocus();
			else if (level is int task) _designs[task/2].GrabFocus();
			else _workshop.GrabFocus();
		},level);
	}
}
