using Godot;
using static ForestUI;

// The workbench can run entirely in the title scene. A prize is an offer,
// never a write to a garden. The same confirmation is used inside the island.
internal partial class GardenBook
{
	private Control _cover, _plans;
	private Label _heading, _details, _solved;
	private Button _library, _workshop;
	private readonly Button[] _designs = new Button[4];
	private readonly Label[] _notes = new Label[4];
	private readonly GardenChart[] _charts = new GardenChart[4];
	private RillNotebook _progress;
	private Season? _chosen;

	private void BuildGifts(Panel book)
	{
		_workshop = Action(book,"OpenWorkshop","Mühlenwerkstatt   ·   W",45,691,424,66,24,() => Workshop());
		_workshop.TooltipText = "Drehe die Rinnen und bringe alle Beete zum Blühen. Auch ohne eigenen Garten spielbar.";
		_solved = Text(book,"",476,691,187,66,22,Mint,true,center:true);
		_library = Action(book,"GiftShelf","",900,691,411,66,23,ToggleLibrary);
		_plans = Add(book,new Control { Name = "Gifts", Visible = false },0,0,682,671);
		Text(_plans,"Aus der Werkstatt",44,24,620,71,44,Paper,true);
		for (int i=0;i<4;i++)
		{
			var season = (Season)i;
			var card = _designs[i] = Action(_plans,"Gift"+(i+1),"",46,111+i*142,611,128,24,() => Choose(season));
			MillSymbol.Put(card,(MillSymbol.Mark)i,MillSymbol.Tone(season),27,26,73);
			Text(card,GardenGifts.Title(season),123,10,325,58,29,Gold,true);
			_notes[i] = Text(card,"",123,64,449,48,21,Paper);
			_charts[i] = Add(card,new GardenChart { Plan = GardenGifts.Make(season) },459,5,138,118);
		}
	}

	private void DisplayShelf(bool browse, Season? picked = null)
	{
		_progress ??= new RillNotebook();
		_chosen = picked;
		int solved=0, earned=0;
		for (int i=0;i<4;i++)
		{
			var season = (Season)i;
			bool ready = _progress.Gift(season);
			int n = (_progress.Complete(i*2)?1:0) + (_progress.Complete(i*2+1)?1:0);
			solved += n;
			if (ready)
			{
				earned++;
				if (browse) _chosen ??= season;
			}
			_charts[i].Visible = ready;
			if (!ready)
				_notes[i].Text = $"Rätsel {i*2+1} und {i*2+2}   ·   {n}/2   ·   Spielen";
		}
		_solved.Text = $"{solved}/8 gelöst";
		_library.Text = browse ? "Frei gestalten   ·   V" : $"Vorlagen   ·   {earned}/4   ·   V";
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
		for (int i=0;i<4;i++)
		{
			bool current = _chosen==(Season)i;
			_designs[i].AddThemeStyleboxOverride("normal",current ?
				Box(new("345944"),Gold,14,3,5) : Box(Spruce,Edge,14,2,5));
			if (_charts[i].Visible)
				_notes[i].Text = MillYear.Name((Season)i)+(current?"   ·   Ausgewählt":"   ·   Freigespielt");
		}
	}

	private void Choose(Season season)
	{
		if (!_progress.Gift(season))
		{
			int first = (int)season*2;
			Workshop(_progress.Complete(first)?first+1:first);
			return;
		}
		_chosen = season;
		RefreshChoice();
		_first.GrabFocus();
	}

	private void ToggleLibrary()
	{
		DisplayShelf(!_plans.Visible);
		if (_plans.Visible) _designs[(int)(_chosen??Season.Spring)].GrabFocus();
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
