using Godot;
using static ForestUI;

public partial class GameHub
{
	private Button _millButton;
	private Label _season, _power;
	private readonly Button[] _gates = new Button[3];
	private readonly MillSymbol[] _seasons = new MillSymbol[4];
	private Sluice? _shownGate;

	internal void RefreshSluice()
	{
		ClearNotice();
		UpdateWaterPreview();
	}

	private void CreateMillControls()
	{
		_millButton = Action(this,"MillView","",0,0,553,76,23,_gameManager.OpenMill);
		_millButton.FocusMode = FocusModeEnum.None;
		_millButton.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterTop,LayoutPresetMode.KeepSize);
		_millButton.Position = new(Size.X*.5f-276,26);
		// In the other chapters this row is free. Keep the weir, power
		// and calendar readable while placing a card or showing a notice.
		float below = _millButton.GetRect().End.Y+14;
		_notice.Position = new(_notice.Position.X,below);
		_placement.Position = new(_placement.Position.X,below);
		_millButton.TooltipText = "Zur Mühle und zum Jahreskalender   ·   M";
		for (int i=0;i<4;i++)
			_seasons[i] = MillSymbol.Put(_millButton,(MillSymbol.Mark)i,MillSymbol.Tone((Season)i),16,14,48);
		_season = Text(_millButton,"",74,4,236,36,23,Paper,true);
		_power = Text(_millButton,"",74,39,262,29,19,Water,true);
		Text(_millButton,"Zur Mühle  ·  M",319,13,214,50,24,Gold,true,center:true);
		_notes.TooltipText = "Wasserbilanz, Lichtkarte und Jahresplan   ·   Tab";
		for (int i=0;i<3;i++)
		{
			var gate = (Sluice)i;
			int cost = MillYear.Water(gate);
			var b = _gates[i] = Action(this,gate.ToString(),$"{MillYear.Action(gate)}\n{cost:+0;−0}",
				0,0,123,72,20,() => _gameManager.ChangeGate(gate));
			b.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomLeft,LayoutPresetMode.KeepSize);
			b.Position = new(26+i*131,Size.Y-257);
			b.FocusMode = FocusModeEnum.None;
			b.TooltipText = MillView.Description(gate)+"   ·   G wechselt das Wehr";
		}
	}

	private void UpdateMill(MillYear year)
	{
		if (_millButton == null) CreateMillControls();
		if (_shownGate != year.Gate)
		{
			for (int i=0;i<3;i++) Style(_gates[i],20,i==(int)year.Gate);
			_shownGate = year.Gate;
		}
		int day = year.Today;
		int flow = MillYear.Flow(day,year.IsRapids);
		var score = year.Score;
		foreach (var mark in _seasons) mark.Hide();
		_seasons[(int)year.Current].Show();
		_season.Text = $"{MillYear.Name(year.Current)}    ·    {day}/{MillYear.Days}";
		_power.Text = $"Kraft  {score.Power}/{year.Target}    ·    Bach  {flow:+0;−0;±0}";
		int ceiling = year.PowerCeiling;
		bool free = _turnManager.State.IsContinuingAfterVictory;
		_power.AddThemeColorOverride("font_color",free || ceiling >= year.Target ? Water : Danger);
		_millButton.TooltipText = $"Zur Mühle und zum Jahreskalender   ·   M\n" +
			$"Mit allen übrigen Siegeln sind höchstens {ceiling} Kraft möglich.";
		int stamp = year.SealDay(year.Current);
		string name = year.Current switch
		{
			Season.Spring => "Frühlingssiegel", Season.Summer => "Sommersiegel",
			Season.Autumn => "Herbstsiegel", _ => "Wintersiegel"
		};
		_goalTitle.Text = stamp > 0 ? $"Siegel erhalten   ·   {score.Seals}/4" :
			$"{name}   ·   bis Tag {MillYear.LastDay(year.Current)}";
		bool ready = stamp == 0 && MillYear.MeetsGoal(_boardManager.BoardData,year.Current,
			year.Gate == Sluice.Irrigate ? 2 : 1);
		_goal.Text = stamp > 0 ? year.Current == Season.Winter ?
			(score.Power >= year.Target ? "Ziel erreicht. Halte den Vorrat bis Tag 20 über null." :
				$"Bis Tag 20 fehlen noch {year.Target-score.Power} Kraft. Mahle bei Überschuss.") :
			$"Als Nächstes\n{MillYear.Task((Season)(((int)year.Current+1)%4))}" :
			ready ? "Am Abend erhältst du 1 Kraft extra." :
			year.Current == Season.Winter ? "Reifer Pfad zur Brücke\nL zeigt dir die Lücken." :
			MillYear.Task(year.Current) + "\nAlle drei müssen reif sein.";
		_journalHint.Text = "Tab  Buch    ·    L  Karte    ·    G  Wehr";
		_millButton.Disabled = _presenting;
		foreach (var button in _gates) button.Disabled = _presenting;
	}

	private void NewSeason(int round)
	{
		var state = _turnManager.State;
		if (state.Mill is not { } year || round == 1 || state.RoundHistory.Count == 0) return;
		bool seal = state.RoundHistory[^1].Mill?.Seal == true;
		if (MillYear.InSeason(round) == 1)
		{
			string intro = year.Today == 1 ? "Freies Jahr" : MillYear.Name(year.Current);
			Notice((seal ? "Siegel gesichert!   ·   " : "")+$"{intro}\n{MillYear.Task(year.Current)}",
				MillSymbol.Tone(year.Current),4.6f);
		}
		else if (seal)
			Notice($"Siegel für den {MillYear.Name(year.Current)}!   ·   +1 Kraft",Gold,3.8f);
	}
}
