using Godot;

public static class ForestRecords
{
	private const string Path = "user://waldchronik.cfg";

	public static int Best(RunPlan plan)
	{
		using ConfigFile file = new();
		if (file.Load(Path) != Error.Ok)
			return 0;
		return Read(file, plan);
	}

	public static void Record(RunPlan plan, int days)
	{
		using ConfigFile file = new();
		Error result = file.Load(Path);
		if (result != Error.Ok && result != Error.FileNotFound)
		{
			GD.PushWarning("Die Waldchronik konnte nicht gelesen werden.");
			return;
		}
		int best = Read(file, plan);
		if (best > 0 && best <= days)
			return;
		file.SetValue("days", Key(plan), days);
		if (file.Save(Path) != Error.Ok)
			GD.PushWarning("Die Bestzeit konnte nicht gespeichert werden.");
	}

	internal static string Key(RunPlan plan)
	{
		if (!plan.IsDaily) return plan.Chapter.ToString();
		string key = $"daily_{plan.DailyNumber}";
		return Habitat.Chapters[plan.DailyNumber % RunPlan.OriginalPool].Id == plan.Chapter
			? key : $"{key}_{plan.Chapter}";
	}

	private static int Read(ConfigFile file, RunPlan plan) =>
		file.GetValue("days", Key(plan), 0).AsInt32();
}
