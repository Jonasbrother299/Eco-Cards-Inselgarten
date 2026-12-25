using System;

// Captured before active events tick down. Supply already includes immediate
// player choices (dew and trading), but not the end-of-day settlement.
public sealed record DayBalance(int Supply, int Production, int Consumption, int Modifier, GameEventType Weather);

public sealed class RoundStatisticsEntry
{
	public int RoundNumber { get; set; }
	public DateTimeOffset CompletedAt { get; set; }
	public int WaterAtRoundEnd { get; set; }
	public DayBalance Balance { get; set; }
	public MillEntry Mill { get; set; }
	public int LivingPlantCount { get; set; }
	public int PlantsDiedThisRound { get; set; }
	public int DeadPlantCountTotal { get; set; }
	public int CardsPlayedTotal { get; set; }
	public int MainTreeProgress { get; set; }
	public double PlayTimeSeconds { get; set; }
}
