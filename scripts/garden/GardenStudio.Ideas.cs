using Godot;
using static ForestUI;

internal partial class GardenStudio
{
	private readonly Button[] _ideas=new Button[GardenIdeas.Titles.Length];
	private readonly GardenPlan[] _designs=new GardenPlan[GardenIdeas.Titles.Length];
	private Button[] _choices;
	private Panel _ideaGrid;
	private Label _ideaNumber;
	private int _ideaPage, _lastIdea;

	private void BuildIdeas()
	{
		Text(_page,"Vorlagen",768,126,150,55,30,Gold,true);
		Action(_page,"AllIdeas","Alle · V",915,123,88,58,20,OpenGrid);
		Action(_page,"PrevIdeas","Zurück",1015,123,107,58,21,() => TurnIdeas(-1));
		_ideaNumber=Text(_page,"",1122,124,93,56,22,Mint,true,center:true);
		Action(_page,"NextIdeas","Weiter",1216,123,102,58,21,() => TurnIdeas(1));
	}

	private static string SkyLabel(GardenPlan idea) =>
		MillYear.Name(idea.Season)+(idea.Evening?"   ·   Abend":"   ·   Tag")+
		(idea.Weather==GardenWeather.Clear ? "" : "   ·   "+WeatherName(idea));

	// Keep the garden startup and editing path free of the sample plans
	// and the gallery's controls. The menu and grid share each design.
	private void EnsureIdeas()
	{
		if (_ideas[0]!=null) return;
		for (int i=0;i<_ideas.Length;i++)
		{
			int id=i;
			var idea=_designs[id]=GardenIdeas.Make(id);
			var card=_ideas[id]=Action(_page,"Idea"+(id+1),"",768,200+135*(i%3),550,121,22,() => ShowIdea(id));
			Text(card,GardenIdeas.Titles[id],26,10,360,61,28,Paper,true);
			Text(card,SkyLabel(idea),26,65,363,39,22,Mint);
			Add(card,new GardenChart { Plan=idea },409,9,119,103);
		}
		TurnIdeas(0);
	}

	private void TurnIdeas(int step)
	{
		int pages=(_ideas.Length+2)/3;
		_ideaPage=Mathf.PosMod(_ideaPage+step,pages);
		_ideaNumber.Text=$"{_ideaPage+1} / {pages}";
		for (int i=0;i<_ideas.Length;i++) _ideas[i].Visible=i/3==_ideaPage;
	}

	private void ShowIdea(int id,GardenPlan variation=null)
	{
		_lastIdea=id;
		TurnIdeas(id/3-_ideaPage);
		if (_ideaGrid?.Visible==true) CloseGrid();
		Pick(variation??_designs[id]);
	}

	private void OpenGrid()
	{
		if (_ideaGrid==null) BuildGrid();
		_page.Hide();
		_ideaGrid.Show();
		_choices[FocusIdea()].GrabFocus();
	}

	private int FocusIdea() => _lastIdea/3==_ideaPage?_lastIdea:_ideaPage*3;

	private void CloseGrid()
	{
		_ideaGrid.Hide();
		_page.Show();
		_ideas[FocusIdea()].GrabFocus();
	}

	private void BuildGrid()
	{
		_ideaGrid=Panel(_menuFrame,40,36,1370,784,Ink,24,2);
		_ideaGrid.Name="IdeaGrid";
		Text(_ideaGrid,"Vorlagen",47,13,485,84,54,Paper).AddThemeFontOverride("font",Display);
		Text(_ideaGrid,"Wähle einen Entwurf für die Vorschau. Dein Garten bleibt erhalten.",49,92,1205,46,23,Fog);
		Action(_ideaGrid,"GridBack","Zurück   ·   Esc",1023,37,296,62,23,CloseGrid);
		_choices=new Button[_ideas.Length];
		for (int i=0;i<_choices.Length;i++)
		{
			int id=i;
			var idea=_designs[id];
			var card=_choices[i]=Action(_ideaGrid,"Choice"+(id+1),"",48+i%4*321,154+i/4*101,307,88,22,() => ShowIdea(id));
			Add(card,new GardenChart { Plan=idea },4,7,82,74);
			Text(card,GardenIdeas.Titles[id],89,8,212,37,23,Paper,true);
			Text(card,SkyLabel(idea).Replace("   ·   "," · "),89,45,214,31,17,Mint);
		}
	}

	private bool IdeaNavigation(Key key)
	{
		if (_ideaGrid?.Visible==true && key==Key.V) { CloseGrid(); return true; }
		bool menu=_page.Visible && !_code.HasFocus();
		if (menu && key==Key.V) { OpenGrid(); return true; }
		if (key is not (Key.Pageup or Key.Pagedown)) return false;
		int step=key==Key.Pageup?-1:1;
		if (_album?.Visible==true) SelectVolume(_selectedProject/PerVolume+step);
		else if (menu)
		{
			TurnIdeas(step);
			_ideas[FocusIdea()].GrabFocus();
		}
		else return false;
		return true;
	}
}
