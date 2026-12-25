using Godot;
using static ForestUI;

public partial class ForestJournal
{
	private int _trial;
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
		_trial = -1;
		_trialGate = _turn.State.Mill?.Gate;
		var chart = Panel(_book,45,114,726,519,Spruce,16,1);
		var plan = Panel(_book,790,114,425,519,Spruce,16,1);
		var hand = _turn.State.HandCards;
		if (hand.Count == 0)
			Text(chart,"Keine Karte auf der Hand",20,15,456,58,22,Fog,true);
		_trials = new Button[hand.Count];
		for (int i=0;i<hand.Count;i++)
		{
			int slot = i;
			var card = hand[i].PlantDefinition;
			int width = mill ? 155 : 221;
			_trials[i] = Action(chart,$"Trial{i+1}",$"{i+1}   {card.DisplayName}",18+i*(width+13),17,width,54,21,
				() => TryCard(slot));
			_trials[i].TooltipText = "Pflanzung testen. Erneut wählen zum Entfernen.";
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
			Panel(chart,16,y,692,48,new("0c302c"),10,0);
			_levels[row] = Add(chart,new ColorRect { Color = new("205a59"), MouseFilter = MouseFilterEnum.Ignore },
				x[5],y+3,0,42);
			for (int column=0;column<6;column++)
				_rows[row,column] = Text(chart,"",x[column],y,widthOf[column],48,21,Paper,true,center:true);
		}
		Text(chart,mill ? "Das gewählte Wehr bleibt in der Vorschau gleich. Ein Stern bei der Kraft markiert ein neues Siegel." :
			"Die Vorschau zählt Wachstum und laufendes Wetter. Neue Ereignisse, Verluste und Ausbreitung können die Werte ändern.",
			23,418,678,87,19,Fog,wrap:true);

		_trialNote = Text(plan,"",16,8,393,65,21,Paper,true,true,true);
		_apply = Action(plan,"ApplyTrial","",23,439,379,60,21,ApplyTrial,true);
		_map = Add(plan,new LightMap { Name = "Scenario", Path = _game.GuideToBridge ? _game.LanternPath : null },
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

	private void TryCard(int index)
	{
		if (index<0 || index>=_trials.Length) return;
		if (_trial>=0) Style(_trials[_trial],21);
		_trial = index==_trial ? -1 : index;
		if (_trial>=0)
		{
			Style(_trials[_trial],21,true);
			_map.Legal = cell => cell.CanPlacePlant(_turn.State.HandCards[_trial].PlantDefinition);
		}
		else _map.Legal=null;
		_map.QueueRedraw();
		RefreshForecast();
	}

	private void RefreshForecast()
	{
		var card = _trial>=0 ? _turn.State.HandCards[_trial] : null;
		bool legal = card != null && _field.CanPlacePlant(card.PlantDefinition);
		bool changed = _turn.State.Mill?.Gate != _trialGate;
		if (_trialGate is { } gate)
		{
			_cycle.Text = $"{MillYear.Action(gate)}  {MillYear.Water(gate):+0;−0}   ·   G";
			_cycle.TooltipText = "Wehr für die Vorschau wechseln. Die echte Stellung bleibt bis zur Übernahme erhalten.";
		}
		_trialNote.Text = legal ? $"Mit {card.PlantDefinition.DisplayName} auf dem markierten Feld" :
			card != null ? "Wähle ein hell umrandetes Feld. Noch ohne diese Karte." :
			_trials.Length == 0 ? "Dein heutiger Wald" : "Teste eine Karte und ein Feld. Du entscheidest, ob du pflanzt.";
		_apply.Text = legal ? (changed ? "Wehr stellen und pflanzen" : "Hier pflanzen   ·   Enter") :
			changed && card == null ? "Wehr übernehmen   ·   Enter" : "Nur Vorschau";
		_apply.Disabled = !legal && !(changed && card == null);

		var days = WaterForecast.For(_turn,_board,_field,legal ? card : null,_trialGate);
		for (int i=0;i<WaterForecast.Days;i++)
		{
			for (int j=0;j<6;j++) _rows[i,j].Visible = i<days.Count;
			_levels[i].Visible = i<days.Count;
			if (i>=days.Count) continue;
			var day = days[i];
			_rows[i,0].Text = i==0 ? "Heute" : day.Day.ToString();
			_rows[i,1].Text = $"+{day.Produced}";
			_rows[i,2].Text = $"−{day.Spent}";
			_rows[i,3].Text = $"{day.Weather:+0;−0;±0}";
			_rows[i,4].Text = _turn.Plan.IsMill ? $"{day.Power}{(day.Seal ? " *" : "")}" : day.Matured.ToString();
			bool low = day.Reserve<=_turn.Config.LoseWaterLimit;
			_rows[i,5].Text = day.Won ? $"{day.Reserve}   Sieg" : low ? "0   Leer" : $"{day.Reserve}  ({day.Change:+0;−0;±0})";
			_rows[i,5].AddThemeColorOverride("font_color",low?Danger:day.Won?Mint:Water);
			_levels[i].Size = new(177f*day.Reserve/_turn.Config.WinWaterLimit,42);
		}
	}

	private void ApplyTrial()
	{
		if (_apply.Disabled) return;
		var gate = _trialGate;
		var card = _trial>=0 ? _turn.State.HandCards[_trial] : null;
		var field = _field;
		Close();
		if (gate is { } choice) _game.ChangeGate(choice);
		if (card != null) _game.PlantFromMap(card,field);
	}
}
