using Godot;
using System.Collections.Generic;
using static ForestUI;

public partial class ForestJournal
{
	private int _trial;
	private readonly List<TrialPlant> _draft = new(3);
	private Label _advice, _legend;
	private Panel _marker;
	private List<Outlook> _days;
	private int _reading;
	private string _summary;
	private Color _summaryColor;
	private readonly Panel[] _breakdown = new Panel[WaterForecast.Days];
	private int _highlightedTrial;
	private ColorRect[] _pins;
	private readonly Dictionary<int,List<Outlook>> _comparison = new();
	private Sluice? _trialGate;
	private Button[] _trials;
	private Button _cycle;
	private Button _apply;
	private Label _trialNote;
	private readonly Label[,] _rows = new Label[WaterForecast.Days,6];
	private readonly ColorRect[] _levels = new ColorRect[WaterForecast.Days];

	private void ForecastPage()
	{
		bool mill = _turn.Plan.IsMill;
		_trial = _highlightedTrial = -1;
		_reading = -1;
		_days = null;
		_draft.Clear();
		_comparison.Clear();
		_trialGate = _turn.State.Mill?.Gate;
		var chart = Panel(_book,45,114,726,519,Spruce,16,1);
		var plan = Panel(_book,790,114,425,519,Spruce,16,1);
		var hand = _turn.State.HandCards;
		if (hand.Count == 0)
			Text(chart,"Keine Karte auf der Hand",20,15,456,58,22,Fog,true);
		_trials = new Button[hand.Count];
		_pins = new ColorRect[hand.Count];
		for (int i=0;i<hand.Count;i++)
		{
			int slot = i;
			var card = hand[i].PlantDefinition;
			int width = mill ? 155 : 221;
			_trials[i] = Action(chart,$"Trial{i+1}",$"{i+1}   {card.DisplayName}",18+i*(width+13),17,width,54,21,
				() => TryCard(slot));
			_trials[i].TooltipText = "Pflanzung testen. Erneut wählen zum Entfernen.";
			_pins[i] = Add(_trials[i],new ColorRect { Color = Mint, MouseFilter = MouseFilterEnum.Ignore },
				17,47,width-34,5);
		}
		_cycle = mill ? Action(chart,"TrialGate","",519,17,188,54,20,CycleGate) : null;
		var headings = new[] { "Tag", "Ertrag", "Bedarf", mill ? "Bach" : "Wetter", mill ? "Kraft" : "Neu reif", "Vorrat" };
		float[] x = { 17,97,195,299,409,523 };
		float[] widthOf = { 72,92,98,102,108,177 };
		for (int column=0;column<6;column++)
			Text(chart,headings[column],x[column],90,widthOf[column],39,20,Gold,true,center:true);
		for (int row=0;row<WaterForecast.Days;row++)
		{
			int y=139+row*56;
			_breakdown[row] = Panel(chart,16,y,692,48,new("0c302c"),10,0);
			_breakdown[row].Name = $"DayFlow{row+1}";
			_breakdown[row].MouseFilter = MouseFilterEnum.Pass;
			int index = row;
			_breakdown[row].MouseEntered += () => ReadDay(index);
			_breakdown[row].MouseExited += () => { if (_reading==index) ReadDay(-1); };
			_levels[row] = Add(chart,new ColorRect { Color = new("205a59"), MouseFilter = MouseFilterEnum.Ignore },
				x[5],y+3,0,42);
			for (int column=0;column<6;column++)
				_rows[row,column] = Text(chart,"",x[column],y,widthOf[column],48,21,Paper,true,center:true);
		}
		_marker = Add(chart,new Panel { MouseFilter = MouseFilterEnum.Ignore, Visible = false },16,139,692,48);
		_marker.AddThemeStyleboxOverride("panel",Box(Colors.Transparent,Gold,10,2));
		_advice = Text(chart,"",23,424,681,41,20,Mint,true);
		_legend = Text(chart,"",23,465,681,37,19,Fog);
		_legend.Name = "WaterNote";

		_trialNote = Text(plan,"",16,8,393,65,21,Paper,true,true,true);
		_apply = Action(plan,"ApplyTrial","",23,439,379,60,21,ApplyTrial,true);
		_map = Add(plan,new LightMap { Name = "Scenario", Draft = _draft, Path = _game.GuideToBridge ? _game.LanternPath : null },
			17,74,391,351);
		_map.Selected += field =>
		{
			_field = field;
			RefreshForecast();
		};
		_map.Populate(_board);
	}

	private void CycleGate()
	{
		if (_trialGate is not { } gate) return;
		_trialGate = (Sluice)(((int)gate+1)%3);
		RefreshForecast();
	}

	private bool CanTry(HexTileData cell)
	{
		var card = _turn.State.HandCards[_trial];
		if (!cell.CanPlacePlant(card.PlantDefinition)) return false;
		foreach (var plan in _draft)
			if (plan.Field == cell && plan.Card != card) return false;
		return true;
	}

	private void TryCard(int index)
	{
		if (index<0 || index>=_trials.Length) return;
		var card = _turn.State.HandCards[index];
		int previous = _draft.FindIndex(p => p.Card == card);
		if (_trial == index)
		{
			if (previous>=0) _draft.RemoveAt(previous);
			_trial = -1;
		}
		else
		{
			_trial = index;
			if (previous>=0 && _field != _draft[previous].Field)
			{
				_map.Select(_draft[previous].Field);
				return;
			}
		}
		RefreshForecast();
	}

	private void UndoTrial()
	{
		if (_trial >= 0) TryCard(_trial);
		else if (_draft.Count > 0)
		{
			_draft.RemoveAt(_draft.Count-1);
			RefreshForecast();
		}
	}

	private void RefreshForecast()
	{
		var hand = _turn.State.HandCards;
		var card = _trial>=0 ? hand[_trial] : null;
		_map.Legal = card != null ? CanTry : null;
		bool legal = card != null && CanTry(_field);
		if (card != null)
		{
			_draft.RemoveAll(p => p.Card == card);
			if (legal) _draft.Add(new(card,_field));
		}
		_map.QueueRedraw();
		for (int i=0;i<hand.Count;i++)
		{
			_pins[i].Visible = i != _trial && _draft.Exists(p => p.Card == hand[i]);
			if (_trial != _highlightedTrial && (i == _highlightedTrial || i == _trial))
				Style(_trials[i],21,i == _trial);
		}
		_highlightedTrial = _trial;
		bool changed = _turn.State.Mill?.Gate != _trialGate;
		if (_trialGate is { } gate)
		{
			_cycle.Text = $"{MillYear.Action(gate)}  {MillYear.Water(gate):+0;−0}   ·   G";
			_cycle.TooltipText = "Wehr im Entwurf wechseln (G).\nEnter übernimmt die neue Stellung.";
		}
		int count = _draft.Count;
		_trialNote.Text = card != null && !legal ? "Wähle ein freies, hell umrandetes Feld." :
			legal ? $"{card.CardName} im Plan. Wähle die Karte erneut zum Entfernen." :
			_trials.Length == 0 ? "Dein heutiger Wald" : "Erst Karte, dann Feld wählen. Plane bis zu drei Pflanzungen.";
		bool canApply = (card == null || legal) && (changed || count>0);
		_apply.Text = !canApply ? "Nur Vorschau" : count == 0 ? "Wehr übernehmen   ·   Enter" :
			changed ? "Wehr und Plan übernehmen" : count == 1 ? "Hier pflanzen   ·   Enter" :
			$"{count} Karten pflanzen   ·   Enter";
		_apply.Disabled = !canApply;

		var days = WaterForecast.For(_turn,_board,_draft,_trialGate);
		var end = days[^1];
		bool dry = end.Reserve <= _turn.Config.LoseWaterLimit;
		bool shortfall = _turn.State.Mill is { } year && !end.Won &&
			!_turn.State.IsContinuingAfterVictory && end.Day == MillYear.Days && end.Power < year.Target;
		_advice.Text = dry ? $"Ohne weitere Änderungen ist der Speicher an Tag {end.Day} leer." :
			shortfall ? $"An Tag 20 fehlen noch {_turn.State.Mill.Target-end.Power} Kraft." :
			end.Won ? $"So ist der Sieg an Tag {end.Day} möglich." :
			count == 0 && changed && _trialGate is { } preview ? $"Im Entwurf gilt „{MillYear.Action(preview)}“. Enter übernimmt die Wahl." :
			count == 0 ? "Noch keine Karte eingeplant. Die Partie bleibt unverändert." :
			Compare(days,count);
		_advice.AddThemeColorOverride("font_color",dry || shortfall ? Danger : Mint);
		int overflow = 0, first = 0;
		for (int i=0;i<WaterForecast.Days;i++)
		{
			_breakdown[i].Visible = i<days.Count;
			for (int j=0;j<6;j++) _rows[i,j].Visible = i<days.Count;
			_levels[i].Visible = i<days.Count;
			if (i>=days.Count) continue;
			var day = days[i];
			_rows[i,0].Text = i==0 ? "Heute" : day.Day.ToString();
			_rows[i,1].Text = Amount(day.Produced);
			_rows[i,2].Text = Amount(-day.Spent);
			_rows[i,3].Text = $"{day.Weather:+0;−0;±0}";
			_rows[i,4].Text = _turn.Plan.IsMill ? $"{day.Power}{(day.Seal ? " *" : "")}" : day.Matured.ToString();
			bool low = day.Reserve<=_turn.Config.LoseWaterLimit;
			_rows[i,5].Text = day.Won ? $"{day.Reserve}   Sieg" : low ? "0   Leer" : $"{day.Reserve}  ({day.Change:+0;−0;±0})";
			_rows[i,5].AddThemeColorOverride("font_color",low?Danger:day.Won?Mint:Water);
			_levels[i].Size = new(177f*day.Reserve/_turn.Config.WinWaterLimit,42);
			_levels[i].Color = day.Spill>0 ? new("59451d") : new("205a59");
			if (day.Spill<=0) continue;
			if (overflow==0) first=day.Day;
			overflow+=day.Spill;
		}
		_summary = overflow>0 ?
			$"Überlauf ab Tag {first}   ·   {overflow} Wasser bis Tag {end.Day}" +
				(_trialGate.HasValue ? "   ·   G testet das Wehr" : "") :
			_trialGate.HasValue ? "Wehr bleibt gleich   ·   Stern = neues Siegel   ·   Strg+Z zurück" :
			"Ereignisse und Ausbreitung können die Werte noch ändern.";
		_summaryColor = overflow>0 ? Gold : Fog;
		_days = days;
		ReadDay(_reading);
	}

	// The row stays readable while a player cycles the gate or moves a
	// planned card. A popup would keep the old values until the pointer moves.
	private void ReadDay(int index)
	{
		if (_page!=Key.B || _days==null) return;
		_reading = index>=0 && index<_days.Count ? index : -1;
		_marker.Visible = _reading>=0;
		if (_reading<0)
		{
			_legend.Text = _summary;
			_legend.AddThemeColorOverride("font_color",_summaryColor);
			return;
		}

		_marker.Position = _breakdown[index].Position;
		var day = _days[index];
		int supply = day.Reserve-day.Change;
		int net = day.Produced-day.Spent+day.Weather+(_trialGate is { } gate ? MillYear.Water(gate) : 0);
		string bound = day.Spill>0 ? $"Überlauf {day.Spill}   ·   " :
			supply+net<0 ? $"Es fehlen {-(supply+net)}   ·   " : "";
		_legend.Text = $"Tag {day.Day}   ·   Morgens {supply}   ·   Bilanz {Amount(net)}   ·   {bound}Abends {day.Reserve}";
		_legend.AddThemeColorOverride("font_color",day.Reserve==0 ? Danger : day.Spill>0 ? Gold : Paper);
	}

	private string Compare(List<Outlook> days,int count)
	{
		// Use the last day that both plans actually have in common.
		int key = _trialGate.HasValue ? (int)_trialGate.Value : -1;
		if (!_comparison.TryGetValue(key,out var baseline))
			_comparison[key] = baseline = WaterForecast.For(_turn,_board,previewGate:_trialGate);
		int i = Mathf.Min(baseline.Count,days.Count)-1;
		int delta = days[i].Reserve - baseline[i].Reserve;
		string cards = count == 1 ? "1 Karte" : $"{count} Karten";
		return $"{cards}   ·   Tag {days[i].Day}   ·   {delta:+0;−0;±0} Wasser gegenüber dem Stand ohne Pflanzung";
	}

	private void ApplyTrial()
	{
		if (_apply.Disabled) return;
		var plants = _draft.ToArray();
		var gate = _trialGate;
		Close();
		_game.ApplyPlan(plants,gate);
	}
}
