using Godot;
using static ForestUI;

internal partial class GardenStudio
{
	private Control _menu;
	private Panel _page, _confirm;
	private Button _resume, _apply, _visit;
	private GardenView? _view;
	private Label _message, _warning;
	private LineEdit _code;
	private GardenPlan _offered;
	private GardenChart _diagram;
	private bool _leaving;

	private void BuildMenu()
	{
		_menu = new Control { Name = "GardenMenu", Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
		AddChild(_menu);
		_menu.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		var frame = Sheet(_menu,new(1450,856));
		ForestBackdrop.Attach(_menu,image:"res://assets/garden/Inselgarten.png");
		_page = Panel(frame,40,36,1370,784,Ink,24,2);
		Text(_page,"Mein Inselgarten",47,21,512,89,51,Paper).AddThemeFontOverride("font",Display);
		ProjectMenu(frame);
		Action(_page,"Workshop","Mühlenwerkstatt   ·   W",902,36,416,66,23,Workshop);
		Text(_page,"Gartencode",49,128,349,55,33,Gold,true);
		Action(_page,"Postcards","Postkarten",434,120,269,64,23,Postcards);
		BuildPostcards(frame);
		Text(_page,"Kopiere deinen Garten als Text oder füge einen anderen Entwurf in das Feld ein.",
			49,192,665,91,23,Paper,wrap:true);
		_code = Add(_page,new LineEdit
		{
			Name = "Code", MaxLength = GardenPlan.MaxInput, PlaceholderText = "Gartencode hier einfügen",
			SelectAllOnFocus = true, CaretBlink = true
		},49,298,654,63);
		_code.AddThemeFontOverride("font",Bold);
		_code.AddThemeFontSizeOverride("font_size",20);
		var paper=Box(Spruce,Edge,12,2);
		paper.ContentMarginLeft=paper.ContentMarginRight=12;
		_code.AddThemeStyleboxOverride("normal",paper);
		_code.TextChanged += Preview;
		Action(_page,"Copy","Code kopieren",49,379,188,68,21,Copy);
		_visit = Action(_page,"VisitPlan","Besichtigen",249,379,179,68,21,Visit);
		_visit.TooltipText = "Gehe durch den Entwurf, ohne deinen Garten zu verändern.";
		_apply = Action(_page,"Apply","Entwurf übernehmen",440,379,263,68,21,Accept,true);
		_message = Text(_page,"",218,481,476,124,22,Mint,true,wrap:true);
		_diagram = Add(_page,new GardenChart { Plan = Plan },40,463,157,150);
		BuildIdeas();
		Text(_page,"Besichtigen lässt deinen Garten unverändert.",52,616,649,52,22,Fog);
		Action(_page,"GardenKeys","Bedienung   ·   F1",768,605,550,60,22,Help);
		BuildHelp(frame);
		_resume = Action(_page,"ReturnGarden","Zum Garten   ·   Esc",48,686,317,67,23,ClosePage,true);
		Action(_page,"Empty","Insel leeren",381,686,207,67,21,Clear);
		Action(_page,"Flight","Rundflug  ·  O",603,686,203,67,21,() => { ClosePage(); StartFlight(); });
		Action(_page,"Photo","Foto aufnehmen",821,686,204,67,21,() => { ClosePage(); Photograph(); });
		Action(_page,"Home","Hauptmenü",1040,686,277,67,23,ReturnHome);
		_confirm = Panel(frame,332,216,786,415,Ink,25,2);
		_warning = Text(_confirm,"",53,43,680,200,30,Paper,true,wrap:true,center:true);
		Action(_confirm,"Cancel","Abbrechen",57,281,307,75,25,ClosePage);
		Action(_confirm,"Yes","Bestätigen",420,281,306,75,25,Confirm,true);
	}

	private readonly Button[] _ideas = new Button[GardenIdeas.Titles.Length];
	private Label _ideaNumber;
	private int _ideaPage;

	private void BuildIdeas()
	{
		Text(_page,"Vorlagen",768,128,240,55,33,Gold,true);
		Action(_page,"PrevIdeas","Zurück",1000,123,115,58,21,() => TurnIdeas(-1));
		_ideaNumber=Text(_page,"",1119,124,94,56,22,Mint,true,center:true);
		Action(_page,"NextIdeas","Weiter",1216,123,102,58,21,() => TurnIdeas(1));
		for (int i=0;i<_ideas.Length;i++)
		{
			var idea = GardenIdeas.Make(i);
			var button = _ideas[i] = Action(_page,"Idea"+(i+1),"",768,200+135*(i%3),550,121,22,() => Pick(idea));
			Text(button,GardenIdeas.Titles[i],26,10,360,61,28,Paper,true);
			string air = idea.Weather==GardenWeather.Clear ? "" : "   ·   "+WeatherName(idea);
			Text(button,MillYear.Name(idea.Season)+(idea.Evening?"   ·   Abend":"   ·   Tag")+air,
				26,65,363,39,22,Mint);
			Add(button,new GardenChart { Plan = idea },409,9,119,103);
		}
		TurnIdeas(0);
	}

	private void TurnIdeas(int step)
	{
		int pages = (_ideas.Length+2)/3;
		_ideaPage = Mathf.PosMod(_ideaPage+step,pages);
		_ideaNumber.Text = $"{_ideaPage+1} / {pages}";
		for (int i=0;i<_ideas.Length;i++) _ideas[i].Visible = i/3==_ideaPage;
	}

	private void Workshop()
	{
		_walk?.Release();
		var behind = _walk==null ? _menu : _stroll;
		behind.Hide();
		RillWorkshop.Enter(this,gift =>
		{
			behind.Show();
			if (gift is { } prize) OfferGift(prize);
			else if (_menu.Visible) _resume.GrabFocus();
		});
	}

	internal void OfferGift(GardenGift prize)
	{
		if (_walk!=null) FinishWalk();
		if (!_menu.Visible) Menu();
		Pick(GardenGifts.Make(prize));
		if (!_apply.Disabled) _message.Text = $"„{GardenGifts.Title(prize)}“ ist bereit. Übernehmen ersetzt den Garten. Strg+Z holt ihn zurück.";
	}

	private void Menu()
	{
		CloseColours();
		CancelMove();
		_pressing = false;
		if (!OnMap) Select(null);
		_rig.SetInteractionEnabled(false);
		_palette.Hide();
		_menu.Show();
		_confirm.Hide();
		_page.Show();
		_code.Text = Plan.Code;
		Preview(_code.Text);
		_resume.GrabFocus();
	}

	private void ClosePage()
	{
		if (_confirm.Visible || _help.Visible || _postcards.Visible || _album?.Visible==true)
		{
			_album?.Hide();
			_confirm.Hide();
			_help.Hide();
			_postcards.Hide();
			_page.Show();
			_resume.GrabFocus();
			return;
		}
		_menu.Hide();
		_palette.Show();
		_rig.SetInteractionEnabled(!OnMap);
	}

	private void Preview(string code)
	{
		_view = null;
		_offeredFlight=null;
		_offered = GardenPlan.Parse(code);
		_visit.Disabled = _offered == null;
		_apply.Disabled = _offered == null || _offered == Plan;
		_diagram.Visible = _offered != null;
		_diagram.Plan = _offered ?? Plan;
		_diagram.QueueRedraw();
		_message.Text = _offered == null ? "Dieser Gartencode ist ungültig." :
			_offered == Plan ? (_saveFailed ? "Speichern fehlgeschlagen. Sichere deinen Code." :
				$"Garten {_slot.Number} ist gespeichert.") : "Übernehmen ersetzt deinen Garten. Strg+Z holt ihn zurück.";
		_message.AddThemeColorOverride("font_color",_offered == null || _saveFailed ? Danger : Mint);
	}

	private void Copy()
	{
		_code.Text = Plan.Code;
		Preview(_code.Text);
		_code.GrabFocus();
		_code.SelectAll();
		DisplayServer.ClipboardSet(Plan.Code);
		_message.Text = "Dein Gartencode ist kopiert.";
	}

	private void Pick(GardenPlan idea)
	{
		_code.Text = idea.Code;
		Preview(idea.Code);
		if (!_visit.Disabled) _visit.GrabFocus();
	}

	private void Accept()
	{
		if (_apply.Disabled || _offered == null) return;
		Commit(_offered);
		ClosePage();
	}

	private void ReturnHome()
	{
		if (!_saveFailed) { LeaveGarden(); return; }
		Ask("Dein Garten konnte nicht gespeichert werden. Trotzdem zum Hauptmenü wechseln?",true);
	}

	private void Clear() => Ask("Alle Felder bis auf die Eiche leeren? Mit Strg+Z kannst du den Garten wiederherstellen.",false);

	private void Ask(string message,bool leaving)
	{
		_warning.Text = message;
		_leaving = leaving;
		_page.Hide();
		_confirm.Show();
		_confirm.GetNode<Button>("Cancel").GrabFocus();
	}

	private void Confirm()
	{
		if (_leaving) { LeaveGarden(); return; }
		Commit(new GardenPlan { Season = Plan.Season, Evening = Plan.Evening, Wheel = Plan.Wheel, Weather = Plan.Weather });
		_confirm.Hide();
		ClosePage();
	}

	private void LeaveGarden()
	{
		const string home = "res://scenes/UI/MainMenu.tscn";
		if (SceneTransition.Instance != null) SceneTransition.Instance.ChangeScene(home);
		else GetTree().ChangeSceneToFile(home);
	}
}
