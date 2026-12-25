using Godot;
using System;
using static ForestUI;

public partial class AchievementMenu : Control
{
	[Signal] public delegate void ClosedEventHandler();

	private readonly GlobalStatisticsManager _statistics = new();
	private Control _book;
	private Control _content;
	private Button _close;

	public override void _Ready()
	{
		var sheet = Sheet(this, new(1440, 880));
		_book = Panel(sheet, 28, 27, 1384, 826, Ink, 26, 2);
		Text(_book, "Erfolge", 47, 22, 370, 86, 62, Paper).AddThemeFontOverride("font", Display);
		_close = Action(_book, "BackButton", "Zurück", 1087, 726, 250, 67, 25, Close);
		Hide();
	}

	public void Open()
	{
		_content?.QueueFree();
		_content = Add(_book, new Control { MouseFilter = MouseFilterEnum.Ignore }, 0, 0, 1384, 826);
		try
		{
			Refresh(_statistics.GetStatistics());
		}
		catch (Exception error)
		{
			GD.PushWarning($"Statistik konnte nicht gelesen werden: {error.Message}");
			Text(_content, "Die Erfolge konnten nicht geladen werden.", 48, 177, 1080, 72, 30, Danger);
		}
		Show();
		_close.GrabFocus();
	}

	public void Close()
	{
		Hide();
		EmitSignal(SignalName.Closed);
	}

	public override void _UnhandledInput(InputEvent inputEvent)
	{
		if (!Visible || !inputEvent.IsActionPressed("ui_cancel"))
			return;
		Close();
		GetViewport().SetInputAsHandled();
	}

	private void Refresh(GlobalStatisticsData data)
	{
		var progress = AchievementCatalog.GetProgress(data);
		var all = AchievementCatalog.All;
		Text(_content, $"Stufe {progress.CurrentLevel}", 382, 30, 259, 52, 33, Gold, true);
		Text(_content, $"{progress.ExperienceInCurrentLevel} / {progress.ExperienceForNextLevel} EP bis zur nächsten Stufe",
			572, 34, 753, 48, 23, Mint, true).HorizontalAlignment = HorizontalAlignment.Right;
		float fill = progress.ExperienceInCurrentLevel / (float)progress.ExperienceForNextLevel;
		Add(_content, new ColorRect { Color = new("365d4e") }, 383, 94, 942, 12);
		Add(_content, new ColorRect { Color = Gold }, 383, 94, 942 * fill, 12);

		for (int i = 0; i < all.Count; i++)
			Badge(all[i], progress.IsUnlocked(all[i].Id), data.CompletedGames.Count, 46 + 655 * (i / 6), 132 + 97 * (i % 6));

		int games = data.CompletedGames.Count;
		int victories = data.CompletedGames.FindAll(g => g.HasWon).Count;
		Text(_content, $"{progress.UnlockedAchievementCount} von {all.Count} Abzeichen   ·   {progress.TotalExperience} EP insgesamt",
			49, 720, 949, 41, 25, Gold, true);
		Text(_content, $"{games} {(games == 1 ? "Partie" : "Partien")} gespielt    ·    {victories} {(victories == 1 ? "Sieg" : "Siege")}",
			49, 762, 949, 40, 22, Fog);
	}

	private void Badge(AchievementDefinition badge, bool earned, int games, int x, int y)
	{
		var card = Panel(_content, x, y, 637, 86, earned ? new Color("285445") : Spruce, 16, earned ? 2 : 0);
		string illustration = badge.Id switch
		{
			"first_forest_path" => "ui/inspection/growth_active.png",
			"grove_guardian" => "ui/decor/Emblem.svg",
			"springkeeper" => "ui/decor/drop.svg",
			"storm_chronicler" => "wetter_Icons/Unwetter2-Vektor.svg",
			"daily" => "wetter_Icons/Sonne 1.svg",
			"no_dew" => "ui/inspection/water_production.png",
			_ => null
		};
		var icon = illustration != null
			? Add(card, new TextureRect
			{
				Texture = GD.Load<Texture2D>($"res://assets/{illustration}"),
				ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
				StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered
			}, 18, 10, 66, 66)
			: Cover(card, badge.Chapter, 12, 8, 77, 70);
		if (!earned)
			icon.Modulate = new Color("b8d2bfaa");

		string tier = badge.BadgeTier switch
		{
			AchievementBadgeTier.Bronze => "Bronze",
			AchievementBadgeTier.Silver => "Silber",
			AchievementBadgeTier.Gold => "Gold",
			AchievementBadgeTier.Copper => "Kupfer",
			_ => "Wald"
		};
		string status = earned ? "Erreicht" : badge.TargetGames > 0 ? $"{games} / {badge.TargetGames}" : "Offen";
		Text(card, badge.DisplayName, 104, 5, 379, 38, 23, earned ? Gold : Paper, true);
		Text(card, badge.Description, 104, 43, 451, 34, 20, Fog);
		Text(card, $"{tier}   ·   {badge.ExperienceReward} EP", 435, 7, 182, 33, 18, earned ? Gold : Fog)
			.HorizontalAlignment = HorizontalAlignment.Right;
		Text(card, status, 514, 43, 103, 35, 19, earned ? Mint : Fog, true)
			.HorizontalAlignment = HorizontalAlignment.Right;
	}
}
