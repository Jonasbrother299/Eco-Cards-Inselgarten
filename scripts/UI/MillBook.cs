using Godot;
using System;
using System.IO;
using System.Linq;
using static ForestUI;

// The mill has a separate slot. Entering this page never replaces a game.
internal partial class MillBook : ColorRect
{
	private Panel _page;
	private Control _book;
	private Panel _confirm;
	private Button _first, _cancel;
	private Label _warning;
	private ForestSave _save;
	private RunPlan _pending;
	internal event Action Closed;
	internal event Action<RunPlan,ForestSave> Selected;

	public override void _Ready()
	{
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		Color = new("061f20d9");
		MouseFilter = MouseFilterEnum.Stop;
		Resized += Arrange;
		Hide();
	}

	internal void Open(ForestSave save)
	{
		if (_book == null) Build(save);
		Show();
		_page.Show();
		_confirm.Hide();
		Arrange();
		_first.GrabFocus();
	}

	private void Arrange()
	{
		if (_book != null) Fit(_book,Size,new(1440,870));
	}

	private void Build(ForestSave save)
	{
		_save = save;
		_book = new Control { Name = "Book" };
		AddChild(_book);
		_page = Panel(_book,40,36,1360,798,Ink,24,2);
		Cover(_page,Chapter.Mill,16,16,646,475);
		var banner = Panel(_page,38,372,602,97,new Color("0d302efa"),16,2);
		var wheel = MillSymbol.Put(banner,MillSymbol.Mark.Wheel,Gold,20,16,64);
		Text(banner,"Das Mühlenjahr",101,5,490,82,52,Paper).AddThemeFontOverride("font",Display);
		Text(_page,"Dein Wehr",42,508,579,48,31,Gold,true);
		Instruction(0,"Stauen","+2 Wasser für die Eiche",Water);
		Instruction(1,"Gießen","−2 Wasser für einen Wachstumstag extra",Mint);
		Instruction(2,"Mahlen","−4 Wasser für 1 Kraft",Gold);
		Text(_page,"Mit M steuerst du das Wehr. Du kannst bis zum Abend umstellen.",
			42,724,604,54,19,Fog,wrap:true);

		Text(_page,"20 Tage am Fluss",701,29,610,69,44,Paper,true);
		Text(_page,"Halte Wasser im Speicher und treibe das Rad an. Am Ende des Winters zählt die gesammelte Kraft.",
			702,100,605,91,24,Fog,wrap:true);
		for (int i=0;i<4;i++)
		{
			var season = (Season)i;
			var tone = MillSymbol.Tone(season);
			int x = 702 + 156*i;
			MillSymbol.Put(_page,(MillSymbol.Mark)i,tone,x+42,207,54);
			Text(_page,MillYear.Name(season),x-3,264,144,36,22,tone,true,center:true);
		}
		Text(_page,"Jede Jahreszeit dauert fünf Tage. Erfülle die Pflanzaufgabe rechtzeitig für ein Siegel und 1 Kraft extra.",
			702,307,605,93,22,Paper,wrap:true);
		GlobalStatisticsData results = null;
		try { results = new GlobalStatisticsManager().GetStatistics(); }
		catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException)
		{
			GD.PushWarning($"Mühlenrekorde konnten nicht gelesen werden. {error.Message}");
		}
		_first = Choice(false,420,results);
		Choice(true,521,results);
		Action(_page,"Back","Zurück",702,692,173,68,24,Close);
		if (save == null)
		{
			Text(_page,"Eigener Spielstand",899,674,412,45,24,Mint,true,center:true);
			Text(_page,"Deine Waldpartie bleibt erhalten.",884,722,442,41,21,Fog,center:true);
		}
		else
		{
			string resume = save.Recovered ? "Sicherung laden" : "Fortsetzen";
			Text(_page,$"{MillYear.Stream(save.Plan.Rapids)}   ·   {MillYear.Name(MillYear.SeasonAt(save.Round))}   ·   {save.Water} Wasser",
				878,636,451,40,21,Water,true,center:true);
			_first = Action(_page,"ResumeYear",$"{resume}    ·    Tag {save.Round}",898,692,418,68,25,
				() => Launch(save.Plan,save),true);
		}
		_first.FocusEntered += wheel.Spin;
		_confirm = Panel(_book,312,246,816,378,Ink,25,2);
		Text(_confirm,"Neues Jahr beginnen?",26,30,764,66,42,Gold,true,center:true);
		_warning = Text(_confirm,"",66,117,684,105,24,Paper,wrap:true,center:true);
		_cancel = Action(_confirm,"Cancel","Abbrechen",57,257,314,72,26,Cancel);
		Action(_confirm,"ReplaceYear","Neu beginnen",425,257,332,72,26,() => Launch(_pending,null),true);
	}

	private void Instruction(int row, string label, string description, Color tone)
	{
		int y = 566+50*row;
		MillSymbol.Put(_page,(MillSymbol.Mark)((int)MillSymbol.Mark.Drop+row),tone,39,y+1,36);
		Text(_page,label,86,y,105,40,22,tone,true);
		Text(_page,description,193,y,464,40,21,Paper);
	}

	private Button Choice(bool rapids, int y, GlobalStatisticsData results)
	{
		RunPlan plan = new(Chapter.Mill,Rapids:rapids);
		var best = results?.CompletedGames.Where(g => g.HasWon && g.Chapter == Chapter.Mill && g.Rapids == rapids)
			.OrderByDescending(g => g.MillPower).ThenByDescending(g => g.Seals).FirstOrDefault();
		bool accent = !rapids && _save == null;
		var start = Action(_page,rapids ? "Rapids" : "Brook","",701,y,616,86,24,() => Choose(plan),accent);
		var title = MillYear.Stream(rapids);
		Color heading = accent ? Ink : Gold;
		Color text = accent ? Spruce : Paper;
		Text(start,title,23,4,238,40,26,heading,true);
		Text(start,$"{MillYear.Start(rapids)} Wasser   ·   Ziel {MillYear.Goal(rapids)} Kraft",23,44,364,31,20,text);
		string level = rapids ? "Anspruchsvoll" : "Einstieg";
		Text(start,level,369,best == null ? 21 : 4,221,41,22,text,true).HorizontalAlignment = HorizontalAlignment.Right;
		if (best != null)
			Text(start,$"Rekord  {best.MillPower} Kraft",338,44,252,31,20,accent ? Ink : Mint,true).HorizontalAlignment = HorizontalAlignment.Right;
		return start;
	}

	private void Choose(RunPlan plan)
	{
		if (_save == null)
		{
			Launch(plan,null);
			return;
		}
		_pending = plan;
		_warning.Text = $"Ein neues Jahr am {MillYear.Stream(plan.Rapids)} ersetzt dein Mühlenjahr von Tag {_save.Round}. Deine andere Waldpartie und alle Rekorde bleiben erhalten.";
		_page.Hide();
		_confirm.Show();
		_cancel.GrabFocus();
	}

	private void Launch(RunPlan plan, ForestSave save)
	{
		Hide();
		Selected?.Invoke(plan,save);
	}

	private void Cancel()
	{
		if (_confirm.Visible) Open(_save);
		else Close();
	}

	private void Close()
	{
		Hide();
		Closed?.Invoke();
	}

	public override void _Input(InputEvent input)
	{
		if (!Visible || !input.IsActionPressed("ui_cancel")) return;
		Cancel();
		GetViewport().SetInputAsHandled();
	}
}
