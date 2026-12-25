using System;
using System.Collections.Generic;

internal readonly record struct TrialPlant(CardData Card, HexTileData Field);

internal readonly record struct Outlook(int Day, int Produced, int Spent, int Weather, int Reserve,
	int Change, int Spill, int Matured, int Power, bool Seal, bool Won);

// Preview only known facts. Clone mutable plant ages, reuse definitions and
// the actual water/goal rules. No events are drawn and the RNG is untouched.
internal static class WaterForecast
{
	public const int Days = 5;

	// All cards in the hand are young, so they cannot cast new shadows
	// until the next growth phase. Validate the entire hand before planting.
	public static bool CanApply(TurnManager turn, BoardData board, IReadOnlyList<TrialPlant> plants)
	{
		var state = turn.State;
		if (state.IsGameOver || plants.Count + state.CardsPlayedThisTurn > turn.Config.CardsPerTurnLimit)
			return false;
		for (int i=0;i<plants.Count;i++)
		{
			var (card,field) = plants[i];
			if (field == null || card == null || board.GetTile(field.Coord) != field ||
				!state.HandCards.Contains(card) || !field.CanPlacePlant(card.PlantDefinition))
				return false;
			for (int j=0;j<i;j++)
				if (plants[j].Card == card || plants[j].Field == field) return false;
		}
		return true;
	}

	public static List<Outlook> For(TurnManager turn, BoardData board,
		IReadOnlyList<TrialPlant> plants = null, Sluice? previewGate = null)
	{
		var state = turn.State;
		if (state.IsGameOver) return new();
		var plan = turn.Plan;
		var copy = board.Projection();
		if (plants != null)
		{
			if (!CanApply(turn,board,plants)) throw new ArgumentException("Pflanzplan ungültig",nameof(plants));
			foreach (var (card,field) in plants)
				copy.GetTile(field.Coord).PlacePlant(new PlantInstance(card.PlantDefinition,false));
		}

		var year = state.Mill;
		var gate = previewGate ?? year?.Gate;
		int power = year?.Score.Power ?? 0;
		int reserve = state.Water;
		bool found = turn.HabitatFound;
		bool collected = year != null && year.SealDay(year.Current) > 0;
		List<Outlook> outlook = new(Days);
		for (int step=0;step<Days;step++)
		{
			int day = state.CurrentRound + step;
			int weather = 0, sluice = 0;
			if (year != null)
			{
				if (MillYear.InSeason(day)==1) collected = false;
				if (MillYear.Day(day)==1) power = 0;
				weather = MillYear.Flow(day,plan.Rapids);
				sluice = MillYear.Water(gate.Value);
			}
			else
				foreach (var active in state.ActiveEvents)
					if (active.RemainingRounds > step) weather += active.ApplyWaterModifier();

			var balance = WaterBalanceCalculator.CalculateBoard(copy,null,turn.WaterManagement,weather+sluice);
			int supply = reserve;
			reserve = Math.Clamp(supply+balance.NetChange,turn.Config.LoseWaterLimit,turn.Config.WinWaterLimit);
			int matured = 0;
			foreach (var tile in copy.Tiles.Values)
			{
				if (tile.Plant is not { IsMature:false } plant) continue;
				plant.GrowOneRound();
				if (year != null && gate == Sluice.Irrigate) plant.GrowOneRound();
				if (plant.IsMature) matured++;
			}
			bool seal = false, finish;
			if (year != null)
			{
				seal = !collected && MillYear.MeetsGoal(copy,MillYear.SeasonAt(day));
				collected |= seal;
				power += (gate==Sluice.Mill ? 1 : 0)+(seal ? 1 : 0);
				finish = MillYear.Day(day) == MillYear.Days;
			}
			else
			{
				found |= plan.Habitat == null || plan.Habitat.Count(copy) >= plan.Habitat.Required;
				finish = reserve == turn.Config.WinWaterLimit && found;
			}
			finish &= !state.IsContinuingAfterVictory;
			bool won = finish && reserve>turn.Config.LoseWaterLimit && (year == null || power >= year.Target);
			outlook.Add(new(day,balance.PlantWaterProduction,balance.PlantWaterConsumption,
				weather,reserve,reserve-supply,Math.Max(0,supply+balance.NetChange-reserve),matured,power,seal,won));
			if (finish || reserve <= turn.Config.LoseWaterLimit) break;
		}
		return outlook;
	}
}
