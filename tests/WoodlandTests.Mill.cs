using Godot;
using System;
using System.Linq;
using System.Text.Json;

public partial class WoodlandTests
{
	private void CheckMill()
	{
		foreach (int slices in new[] { 48, 71, 360, 1200 })
		{
			int wet=0;
			for (int k=0;k<slices;k++)
			{
				float startAngle = Mathf.Wrap(2.813f+Mathf.Tau*k/slices,0,Mathf.Tau);
				int passed = WaterMill.WaterCrossing(startAngle+Mathf.Tau/slices)-WaterMill.WaterCrossing(startAngle);
				if (passed==1) wet++;
			}
			Check(wet==WaterMill.Paddles,$"Jede Schaufel taucht einmal ein, auch über dem Nullpunkt ({slices})");
		}
		using (var sound = WaterMill.ScoopSound())
		{
			byte[] wave = sound.Data;
			Check(wave.Length is > 0 and < 24000 && sound.MixRate==22050 && wave[0]==0 && wave[1]==0 &&
				wave[^1]==0 && wave[^2]==0 && wave.Any(v => v>0), "Schaufelschlag blendet an beiden Enden aus");
		}

		var display = new WaterDisplayUI();
		AddChild(display);
		var next = display.GetNode<Label>("NextWater");
		display.ShowCurrentState(29,30);
		display.ShowPreview(5,30,5,0);
		Check(next.Text=="Morgen  30  (+1)" && display.TooltipText.Contains("4 Wasser über") &&
			!display.TooltipText.Contains("−0"), "Regelmäßiger Zufluss und tatsächlicher Zuwachs unterscheiden sich am Rand");
		display.ShowCurrentState(4,30);
		display.ShowPreview(-6,30,0,6,true);
		Check(next.Text=="Mit Karte  0  (−4)" && display.TooltipText.Contains("verdorrt") &&
			!display.TooltipText.Contains("+0"), "Vorschau endet am leeren Speicher");
		display.Free();

		var plan = new RunPlan(Chapter.Mill);
		Check(plan.IsValid && plan.HasBridge && plan.Habitat == null &&
			!new RunPlan(Chapter.Fox, Rapids:true).IsValid && !new RunPlan(Chapter.Mill, 4444).IsValid,
			"Das Mühlenjahr bleibt von der Tierrotation getrennt");
		using var old = new Match(new(Chapter.Fox));
		using var game = new Match(plan);
		var turn = game.Turn;
		var year = game.State.Mill;
		var retained = WaterForecast.For(turn,game.Board.BoardData);
		Check(retained.Select(x=>x.Reserve).SequenceEqual(new[] {23,27,30,30,30}) &&
			retained.Select(x=>x.Spill).SequenceEqual(new[] {0,0,0,3,4}) &&
			WaterForecast.For(turn,game.Board.BoardData,previewGate:Sluice.Mill).All(x=>x.Spill==0),
			"Volles Becken und Überlauf unterscheiden, Wehr im Entwurf neu rechnen");
		Check(!turn.CanUseDew && !turn.UseDew(DewGift.Water) && !turn.AddEvent(GameEventType.Rain)
			&& !turn.SetGate((Sluice)42), "Kein Wetterwürfel, Morgentau oder ungültiges Wehr an der Mühle");
		Check(game.Play(PlantType.Moss,1,0) && game.Play(PlantType.Mushroom,1,-1) &&
			game.Play(PlantType.Flower,2,-2), "Das erste Siegel ist mit der Starthand möglich");
		var start = game.State.Water;
		Check(turn.CalculateBalance().NetChange == 0 && turn.SetGate(Sluice.Mill) &&
			turn.CalculateBalance().NetChange == -6 && turn.SetGate(Sluice.Irrigate) &&
			turn.CalculateBalance().NetChange == -4 && game.State.Water == start,
			"Wehr kann bis zum Tagesende beliebig umgestellt werden");
		turn.EndTurn();
		var board = game.Board.BoardData;
		Check(game.State.Water == start - 4 && year.Score == (0,0) &&
			!MillYear.MeetsGoal(board,Season.Spring) && MillYear.MeetsGoal(board,Season.Spring,1),
			"Gießen verkürzt die Reifezeit erst nach der Wasserabrechnung");
		turn.SetGate(Sluice.Mill);
		turn.EndTurn();
		Check(year.Score == (2,1) && year.SealDay(Season.Spring) == 2 &&
			game.State.RoundHistory[1].Mill == new MillEntry(Sluice.Mill,true),
			"Siegel und Rad zählen getrennt");
		Check(turn.CanTrade && turn.Trade(0, game.State.HandCards[0].PlantType == PlantType.Flower ?
			PlantType.Moss : PlantType.Flower), "Saatguttausch ist am dritten Tag verfügbar");
		turn.SetGate(Sluice.Store);
		turn.EndTurn();
		Check(year.Score == (2,1), "Keine doppelten Siegel");
		var save = turn.Capture();
		var copy = JsonSerializer.Deserialize<ForestSave>(JsonSerializer.Serialize(save));
		Check(copy.IsValid(GameConfig.LoadDefault()), "Das Mühlenjahr überlebt die Serialisierung");
		using var resumed = new Match(save:copy);
		Check(resumed.State.Mill.Score == (2,1) && resumed.State.Mill.Gate == Sluice.Store &&
			resumed.Turn.CalculateBalance().NetChange == turn.CalculateBalance().NetChange &&
			resumed.Turn.NextTradeDay == turn.NextTradeDay, "Wehr, Bonus und Tauschfrist werden fortgesetzt");

		save.Gate = null;
		Check(!save.IsValid(turn.Config), "Fehlendes Wehr erkannt");
		save.Gate = (Sluice)17;
		Check(!save.IsValid(turn.Config), "Unbekanntes Wehr erkannt");
		save.Gate = Sluice.Store;
		save.History[2].Mill = new(Sluice.Store,true);
		Check(!save.IsValid(turn.Config), "Doppeltes Siegel erkannt");
		save.History[2].Mill = new(Sluice.Irrigate,false);
		Check(!save.IsValid(turn.Config), "Wehr und Tagesabrechnung müssen zusammenpassen");
		save.History[2].Mill = null;
		Check(!save.IsValid(turn.Config), "Fehlender Wehreintrag erkannt");

		using var waiting = new Match(plan);
		for (int i = 0; i < MillYear.Days; i++)
			waiting.Turn.EndTurn();
		Check(waiting.State is { HasLost: true, HasWon: false, CurrentRound: 20, Water: > 0 } &&
			!waiting.Turn.ContinueAfterVictory(), "Ein volles Becken allein gewinnt kein Jahr");
		using var dry = new Match(plan);
		dry.Turn.SetGate(Sluice.Mill);
		for (int i = 0; i < MillYear.Days; i++) dry.Turn.EndTurn();
		Check(dry.State is { HasLost: true, HasWon: false, CurrentRound: < 20, Water: 0 },
			"Ein leerer Speicher verliert sofort");

		using var limit = new Match(new(Chapter.Mill,Rapids:true));
		var brook = limit.State.Mill;
		Check(brook.PowerCeiling == 24, "Zu Jahresbeginn sind alle 24 Punkte offen");
		for (int day = 0; day < 4; day++)
		{
			Check(!brook.LastChance(limit.Board.BoardData), "Frühes Stauen bleibt möglich");
			limit.Turn.EndTurn();
		}
		Check(brook.PowerCeiling == 20 && brook.LastChance(limit.Board.BoardData),
			"Tag fünf kann zugleich den Mahltag und das Siegel kosten");
		limit.Turn.SetGate(Sluice.Mill);
		Check(brook.LastChance(limit.Board.BoardData), "Nur Mahlen genügt am Stichtag nicht");
		limit.Turn.EndTurn();
		Check(brook.PowerCeiling == 19 && !brook.LastChance(limit.Board.BoardData),
			"Verpasstes Frühlingssiegel nicht zweimal anmahnen");

		CheckForecast();
		CheckMillSeeds(false,100);
		CheckMillSeeds(true,100);
	}

	private void CheckForecast()
	{
		foreach (var plan in new[] { new RunPlan(Chapter.Mill),new RunPlan(Chapter.Mill,Rapids:true),
			new RunPlan(Chapter.Fox),new RunPlan(Chapter.Classic) })
		foreach (var gate in Enum.GetValues<Sluice>())
		{
			using var run = new Match(plan);
			var turn = run.Turn;
			if (!plan.IsMill)
			{
				turn.Config.SpreadCheckInterval = 0;
				turn.Config.EventsUnlocked = false;
				turn.AddEvent(GameEventType.Rain);
			}
			var board = run.Board.BoardData;
			TrialPlant At(PlantType type,int q,int r) =>
				new(run.State.HandCards.Single(c => c.PlantType == type),board.GetTile(new(q,r)));
			var plants = new[] { At(PlantType.Mushroom,1,-1), At(PlantType.Flower,2,-2), At(PlantType.Moss,1,0) };
			var save = JsonSerializer.Serialize(turn.Capture());
			Check(!WaterForecast.CanApply(turn,board,new[] {plants[0], At(PlantType.Mushroom,1,0)}) &&
				!WaterForecast.CanApply(turn,board,new[] {plants[0], At(PlantType.Moss,1,-1)}),
				"Jede Handkarte und jedes Feld kann nur einmal verplant werden");
			var forecast = WaterForecast.For(turn,board,plants,plan.IsMill ? gate : null);
			Check(save == JsonSerializer.Serialize(turn.Capture()), "Vorschau verändert weder Hand, Felder noch Zufallsfolge");
			turn.SetGate(gate);
			Check(run.Play(PlantType.Mushroom,1,-1) && run.Play(PlantType.Flower,2,-2) &&
				run.Play(PlantType.Moss,1,0), "Alle Probekarten sind verfügbar");
			foreach (var step in forecast)
			{
				turn.EndTurn();
				var recorded = run.State.RoundHistory[^1];
				Check(recorded.RoundNumber == step.Day && recorded.WaterAtRoundEnd == step.Reserve &&
					recorded.Balance.Production == step.Produced && recorded.Balance.Consumption == step.Spent &&
					(recorded.Mill?.Seal ?? false) == step.Seal && (run.State.Mill?.Score.Power ?? 0) == step.Power &&
					run.State.HasWon == step.Won,
					$"Wasserprognose stimmt für {plan.Title}, Tag {step.Day} mit der Abrechnung überein");
			}
		}
	}

	private void CheckMillSeeds(bool rapids, int count)
	{
		int wins = 0, dry = 0, complete = 0, best = 0;
		using var initial = new Match(new(Chapter.Mill, Rapids:rapids));
		var save = initial.Turn.Capture();
		using var random = new RandomNumberGenerator();
		for (int i = 1; i <= count; i++)
		{
			random.Seed = 9021UL + (ulong)i * 163;
			save.RandomState = random.State;
			using var run = new Match(save:save);
			var turn = run.Turn;
			var state = run.State;
			while (!state.IsGameOver && state.CurrentRound <= MillYear.Days)
			{
				TendMill(run);
				int expected = Math.Clamp(state.Water + turn.CalculateBalance().NetChange, 0, MillYear.Capacity);
				var first = WaterForecast.For(turn, run.Board.BoardData)[0];
				turn.EndTurn();
				if (state.Water != expected || state.Water != first.Reserve || first.Won != state.HasWon ||
					first.Power != state.Mill.Score.Power || state.ActiveEvents.Count != 0 ||
					(!state.IsGameOver && !turn.Capture().IsValid(GameConfig.LoadDefault())))
					throw new InvalidOperationException($"Abrechnung oder Sicherung an Tag {state.CurrentRound}, Saat {i}");
			}
			if (state.Water == 0) dry++;
			if (!state.HasWon) continue;
			var score = state.Mill.Score;
			if (score.Seals == 4) complete++;
			best = Math.Max(best,score.Power);
			if (++wins != 1) continue;
			Check(state.CurrentRound == MillYear.Days && !state.HasLost && score.Power >= state.Mill.Target &&
				turn.ContinueAfterVictory() && state.Mill.Current == Season.Spring && state.Mill.Score == (0,0) &&
				turn.Capture().IsValid(GameConfig.LoadDefault()), "Nach dem ersten Winter folgt das freie Jahr");
			using var second = new Match(save:turn.Capture());
			second.Turn.SetGate(Sluice.Store);
			for (int k = 0; k < MillYear.Days; k++) second.Turn.EndTurn();
			Check(!second.State.IsGameOver && second.State.CurrentRound == 41 && second.State.IsContinuingAfterVictory,
				"Freiwillige Folgejahre werten den Sieg nur einmal");
		}
		GD.Print($"TEST {MillYear.Stream(rapids)} {wins}/{count} Siege, {dry} trocken, {complete} mit vier Siegeln, bis {best} Kraft");
		Check(wins > 0 && complete > 0, "Sieg und alle vier Siegel sind erreichbar");
	}

	// A fixed policy using only legal hand cards and visible information.
	private static void TendMill(Match run)
	{
		var turn = run.Turn;
		var state = run.State;
		int day = state.CurrentRound;
		var board = run.Board.BoardData;
		bool At(PlantType type, int q, int r)
		{
			if (board.GetTile(new(q,r)).IsOccupied) return false;
			int slot = state.HandCards.FindIndex(c => c.PlantType == type);
			if (slot == -1 && (state.Water < 9 || !turn.Trade(0,type))) return false;
			return run.Play(type,q,r);
		}

		if (day == 1)
		{
			At(PlantType.Mushroom,1,-1);
			At(PlantType.Moss,1,0);
			At(PlantType.Flower,2,-2);
		}
		else
		{
			At(PlantType.Moss,0,-1);
			if (day >= 3 && state.Water > 7)
			{
				At(PlantType.Moss,-1,0);
				At(PlantType.Moss,0,1);
			}
			if (day >= 4 && state.Water > 8)
			{
				At(PlantType.Flower,3,-2);
				At(PlantType.Flower,4,-3);
			}
			if (day >= 9 && state.Water > 8) At(PlantType.Birch,2,-1);
			if (state.CardsPlayedThisTurn == 0) turn.DiscardHand();
		}
		turn.SetGate(Sluice.Mill);
		if (day == 1)
			turn.SetGate(Sluice.Irrigate);
		else if (state.Water + turn.CalculateBalance().NetChange < (day >= 15 ? 1 : 6))
			turn.SetGate(Sluice.Store);
	}
}
