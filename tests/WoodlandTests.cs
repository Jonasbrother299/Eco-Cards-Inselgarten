using Godot;
using System;
using System.Linq;
using System.Text.Json;

public partial class WoodlandTests : Node
{
	private int _checks;

	private void Check(bool success, string reason)
	{
		if (!success)
			throw new InvalidOperationException(reason);
		_checks++;
	}

	public override void _Ready()
	{
		try
		{
			CheckBoard();
			CheckLightPath();
			CheckAlbum();
			CheckLilies();
			CheckPuzzles();
			CheckGuideAndWater();
			CheckShovelOrder();
			CheckDewAndObjective();
			CheckDeterminism();
			CheckSave();
			CheckRecovery();
			CheckLossAndContinue();
			CheckColorTables();
			CheckAwards();
			CheckTrade();
			CheckMill();
			CheckGarden();
			CheckGardenChanges();
			CheckHarbour();
			CheckBridges();
			CheckWharves();
			CheckVoyage();
			CheckCatalogue();
			CheckCountry();
			CheckVillage();
			CheckGardenTouch();
			CheckMixedCodes();
			CheckCompanionCrops();
			CheckGardenCodes();
			CheckGardenEdges();
			CheckGardenStructures();
			CheckGardenPatterns();
			CheckGardenStream();
			CheckWaterSupply();
			CheckGardenFlight();
			CheckCourtyard();
			CheckGardenGroups();
			CheckRoutes();
			CheckRouteNetworks();
			CheckDoorsteps();
			CheckRills();
			CheckMeadow();
			CheckGardenIdeas();
			CheckGardenProjects();
			CheckDailyGames(120);
			GD.Print($"PASS {_checks} Waldprüfungen");
			GetTree().Quit();
		}
		catch (Exception error)
		{
			GD.PushError(error.ToString());
			GetTree().Quit(1);
		}
	}

	private sealed class Match : IDisposable
	{
		public readonly BoardManager Board = new();
		public readonly TurnManager Turn = new();
		public GameState State => Turn.State;

		public Match(RunPlan plan = default, ForestSave save = null)
		{
			Turn._Ready();
			Board.BoardData.Generate(Turn.Config.BoardRadius, default);
			Turn.Setup(Board);
			Turn.Config.EventsUnlocked = true;
			Turn.Config.ForceRainAsFirstEvent = false;
			Turn.StartGame(plan, save);
			if (save == null)
				Place(default, PlantType.Oak);
		}

		public HexTileData Place(HexCoord coord, PlantType type, bool mature = false)
		{
			var tile = Board.GetTileData(coord);
			var plant = new PlantInstance(PlantDatabase.Get(type), false);
			if (mature)
				while (!plant.IsMature)
					plant.GrowOneRound();
			tile.PlacePlant(plant);
			Board.RecalculateLightLevels();
			return tile;
		}

		public bool Play(PlantType type, int q, int r)
		{
			var card = State.HandCards.First(c => c.PlantType == type);
			return Turn.TryPlayCardOnTile(card, Board.GetTileData(new(q, r)), out _);
		}

		public void Dispose()
		{
			Turn.Free();
			Board.Free();
		}
	}

	private void CheckLightPath()
	{
		using var game = new Match(new(Chapter.Fox));
		var data = game.Board.BoardData;
		var landing = data.GetTile(new(4, -3));
		var duck = new RunPlan(Chapter.Duck).Habitat;
		Check(landing == data.Landing && duck.Count(data) == 0 &&
			duck.WouldHelp(data,landing,PlantType.Flower), "Der Steg ist Ziel der Schilfbucht");
		LightPath Path() => LightPath.Find(data, landing);
		Check(Path() is { Ready: 0, Gaps: 4, Connected: false }, "Vier Schritte zum Ufer");
		Check(LightPath.Find(data, new(landing.Coord)) == null && LightPath.Find(data, null) == null,
			"Nur Felder der eigenen Insel zählen");
		game.Place(new(1, 0), PlantType.Moss, true);
		var middle = game.Place(new(2, -1), PlantType.Flower);
		game.Place(new(3, -2), PlantType.Flower, true);
		game.Place(landing.Coord, PlantType.Flower, true);
		Check(Path() is { Gaps: 0, Growing: 1, Ready: 3, Connected: false }, "Junge Blume unterbricht das Licht");
		game.Place(new(2, 0), PlantType.Flower, true);
		var detour = game.Place(new(3, -1), PlantType.Flower, true);
		Check(Path() is { Ready: 5, Connected: true } && !Path().Steps.Contains(middle),
			"Ein fertiger Umweg ist besser als der kürzere, unfertige Pfad");
		Check(duck.Count(data) == 1, "Ein reifer Umweg zählt in der Schilfbucht");
		while (!middle.Plant.IsMature) middle.Plant.GrowOneRound();
		Check(Path() is { Ready: 4, Connected: true } && Path().Steps.Contains(middle),
			"Kürzeste durchgehende Verbindung");
		middle.RemovePlantAndBlockTile(2);
		Check(Path() is { Ready: 5, Connected: true } && Path().Steps.Contains(detour),
			"Den Pfad nach dem Absterben einer Pflanze neu bestimmen");
		detour.RemovePlant();
		Check(!Path().Connected && Path().Gaps == 1 && !Path().Steps.Any(field => field.IsBlocked),
			"Freie Lücke vor gesperrtem Feld bevorzugen");
		data.GetTile(default).RemovePlant();
		Check(Path() == null, "Kein Lichterpfad ohne Eiche");
	}

	private void CheckLilies()
	{
		var plant = new PlantInstance(PlantDatabase.Get(PlantType.Flower), false);
		Mesh sprout = null;
		for (int stage = 1; stage <= 3; stage++)
		{
			var visual = FlowerVisualBuilder.Create(plant, .5f, 4, new(1, -2));
			try
			{
				var cluster = visual.GetChild<MultiMeshInstance3D>(0);
				var mesh = cluster.Multimesh;
				Check(visual.GetChildCount() == 1 && mesh.InstanceCount == (stage == 1 ? 1 : 4),
					$"Eine gebündelte Blütengruppe in Stufe {stage}");
				sprout ??= mesh.Mesh;
				Check((mesh.Mesh == sprout) == (stage < 3) && cluster.MaterialOverride is ShaderMaterial { Shader: not null },
					$"Nur die reife Pflanze benötigt Blütenblätter (Stufe {stage})");
				var field = new HexCoord(1, -2);
				Check(FlowerVisualBuilder.Stem(field, .5f, 0, 4).Item1.Origin == Vector3.Zero,
					"Stiel bleibt im Boden verankert");
				for (int i = 1; i < mesh.InstanceCount; i++)
					Check(FlowerVisualBuilder.Stem(field, .5f, i, 4).Item1.Origin.Length() > .35f,
						"Abstand zwischen den Blüten");
			}
			finally { visual.Free(); }
			plant.GrowOneRound();
		}
	}

	private void CheckAlbum()
	{
		var stamp = new DateTime(2026, 12, 24, 23, 59, 59, 123);
		foreach (var subject in ForestAlbum.Subjects)
		{
			string file = ForestAlbum.FileName(stamp, subject);
			Check(ForestAlbum.Identify(file) == subject &&
				ForestAlbum.Find(subject.Species, subject.Moment) == subject,
				"Datei und Motiv passen zusammen: " + subject.Code);
		}
		string first = ForestAlbum.FileName(stamp, ForestAlbum.Subjects[0]);
		Check(ForestAlbum.Identify(ForestAlbum.FileName(stamp, null)) == null &&
			ForestAlbum.Identify(first.Replace("12-24", "13-24")) == null &&
			ForestAlbum.Identify(first + ".tmp") == null && ForestAlbum.Identify("../" + first) == null,
			"Alte, fremde und unvollständige Postkarten zählen nicht");
		Check(ForestAlbum.Subjects.GroupBy(photo => photo.Species).Count(group => group.Count() == 3) == Habitat.Chapters.Length,
			"Drei Motive pro Tier");

		var folder = System.IO.Directory.CreateTempSubdirectory("waldalbum-");
		try
		{
			var album = new ForestAlbum();
			var photo = ForestAlbum.Subjects[0];
			var path = folder.FullName.PathJoin(first);
			var newer = folder.FullName.PathJoin(ForestAlbum.FileName(stamp.AddMinutes(1),photo));
			using var image = Image.CreateEmpty(1024,512,false,Image.Format.Rgb8);
			image.Fill(Colors.White);
			Check(image.SavePng(path) == Error.Ok,"Postkarte schreiben");
			ForestAlbum.Remember(photo,path,image);
			album.ReadFrom(folder.FullName);
			using var cached = album.Picture(photo,ForestAlbum.ThumbnailWidth);
			using var full = album.Picture(photo,2304);
			Check(cached?.GetWidth() == 512 && full?.GetWidth() == 1024 && album.Count == 1,
				"Vorschau verkleinert nur die Kopie");
			image.Resize(240,320);
			Check(image.SavePng(newer) == Error.Ok,"Zweite Aufnahme speichern");
			album.ReadFrom(folder.FullName);
			using var recent = album.Picture(photo,ForestAlbum.ThumbnailWidth);
			Check(album.Count == 1 && recent?.GetWidth() == 240,"Neueste Aufnahme ersetzt die Vorschau");
			System.IO.File.WriteAllBytes(newer,new byte[3]);
			album.ReadFrom(folder.FullName);
			using var restored = album.Picture(photo,ForestAlbum.ThumbnailWidth);
			Check(restored?.GetWidth() == 512,"Letztes lesbares Bild wiederfinden");
			System.IO.File.Delete(path);
			album.ReadFrom(folder.FullName);
			Check(album.Count == 0 && album.Picture(photo,ForestAlbum.ThumbnailWidth) == null,
				"Entfernte Bilder aus dem Album nehmen");
		}
		finally { folder.Delete(true); }
	}

	private void CheckPuzzles()
	{
		int[] expected = { 1, 3, 2, 2, 3, 1, 1, 2, 1 };
		Check(expected.Length == GrovePuzzle.All.Length, "Alle Rätsel geprüft");
		for (int i = 0; i < GrovePuzzle.All.Length; i++)
		{
			var board = new PuzzleBoard(GrovePuzzle.All[i]);
			string id = board.Level.Id;
			Check(!board.Solved && !board.CanUndo && board.Undo() == -1, id + " beginnt ungelöst");
			Check(!board.Plant(0, board.Board.GetTile(default)) && !board.Plant(-1, null), "Eiche bleibt belegt");
			if (board.Level.Gateway is { } gateway)
				Check(board.Path is { Connected: false } && board.Path.Landing.Coord.Equals(gateway),
					id + " hat eine erreichbare Brücke");
			string initial = Layout(board);
			int water = board.NetWater;
			var layouts = new System.Collections.Generic.HashSet<string>();
			var solutions = new System.Collections.Generic.HashSet<string>();
			TryEveryCard();
			Check(Layout(board) == initial && !board.CanUndo && !board.AllPlanted && board.NetWater == water,
				"Rückgängig stellt " + id + " vollständig wieder her");
			GD.Print($"TEST {id} – {layouts.Count} mögliche Endstellungen, {solutions.Count} Lösungen");
			Check(solutions.Count == expected[i] && solutions.Count < layouts.Count, "Lösungen für " + id);

			void TryEveryCard()
			{
				if (board.AllPlanted)
				{
					string end = Layout(board);
					layouts.Add(end);
					if (board.Solved)
					{
						if (id == "bend" && board.Path.Ready <= board.Level.Radius)
							throw new InvalidOperationException("Das letzte Rätsel braucht einen Umweg");
						solutions.Add(end);
					}
					return;
				}
				for (int card = 0; card < board.Level.Hand.Length; card++)
				{
					foreach (var cell in board.Board.Tiles.Values)
					{
						if (!board.Plant(card, cell))
							continue;
						if (board.Available(card) || !cell.Plant.IsMature)
							throw new InvalidOperationException("Gespielte Karte noch frei oder unreif");
						TryEveryCard();
						if (board.Undo() != card || cell.IsOccupied || !board.Available(card))
							throw new InvalidOperationException("Falsche Karte nach Rücknahme");
					}
				}
			}
		}

		static string Layout(PuzzleBoard board) => string.Concat(board.Board.Tiles.Values
			.Select(tile => (int)(tile.Plant?.Definition.Type ?? PlantType.None)));
	}

	private void CheckBoard()
	{
		var board = new BoardData();
		board.Generate(4, default);
		Check(board.Tiles.Count == 61 && board.GetNeighbors(default).Count == 6, "Hexagon");
		var first = board.GetNeighbors(default);
		board.GenerateRectangle(3, 5);
		Check(!ReferenceEquals(first, board.GetNeighbors(default)), "Neue Nachbarschaften nach Kartenwechsel");
		using var match = new Match();
		Check(!match.Play(PlantType.Moss, 2, 0), "Moos in der Sonne abweisen");
		Check(!match.Play(PlantType.Flower, 0, 0), "Eiche schützen");
		Check(match.Play(PlantType.Moss, 1, 0), "Moos im Halbschatten");
		Check(!match.Play(PlantType.Mushroom, 1, 0), "Belegte Felder sperren");
		Check(match.Turn.UndoPlacement() && match.State.HandCards[0].PlantType == PlantType.Moss, "Rückgängig");
		Check(!match.Turn.UndoPlacement() && !match.Turn.CanUseDew, "Klassische Regeln");
	}

	private void CheckGuideAndWater()
	{
		using var match = new Match(new(Chapter.Fox));
		var habitat = match.Turn.Plan.Habitat;
		var board = match.Board.BoardData;
		var moss = board.GetTile(new(1, 0));
		var next = board.GetTile(new(0, 1));
		var other = board.GetTile(new(1, -1));
		Check(!habitat.WouldHelp(board, moss, PlantType.Moss), "Ohne Nachbar kein Stern");
		Check(match.Play(PlantType.Moss, 1, 0), "Moos für Platzierungshilfe");
		Check(habitat.WouldHelp(board, next, PlantType.Mushroom), "Fuchspaar schon vor der Reife erkennen");
		Check(!habitat.WouldHelp(board, board.GetTile(new(-1, 0)), PlantType.Mushroom), "Nur direkte Nachbarn");
		Check(!habitat.WouldHelp(board, moss, PlantType.Mushroom), "Belegt");
		Check(!habitat.WouldHelp(board, next, PlantType.Flower), "Falsche Art");
		Check(match.Play(PlantType.Mushroom, 0, 1) && match.Turn.HabitatCount == 0 &&
			!habitat.WouldHelp(board, other, PlantType.Mushroom), "Keine doppelten Partner empfehlen");
		Check(new RunPlan(Chapter.Butterfly).Habitat.WouldHelp(board, other, PlantType.Flower),
			"Blume findet die Eiche");
		Check(new RunPlan(Chapter.Owl).Habitat.WouldHelp(board, other, PlantType.Birch),
			"Birke findet Moos");
		foreach (var mode in Enum.GetValues<WaterManagementMode>())
		{
			using var test = new Match();
			test.Turn.WaterManagement = mode;
			test.Turn.AddEvent(GameEventType.Rain);
			var before = WaterBalanceCalculator.Calculate(test.Board, test.State.ActiveEvents, mode);
			int expected = test.State.Water + before.NetChange -
				WaterBalanceCalculator.PlantingCost(PlantDatabase.Get(PlantType.Moss), mode);
			test.Play(PlantType.Moss, 1, 0);
			test.Turn.EndTurn();
			Check(test.State.Water == expected, $"Prognose mit Regen und Karte ({mode})");
		}
	}

	private void CheckShovelOrder()
	{
		using (var pair = new Match())
		{
			var one = CardData.CreatePlantCard(PlantType.Moss);
			var two = CardData.CreatePlantCard(PlantType.Moss);
			pair.State.HandCards.Clear();
			pair.State.HandCards.AddRange(new[] { one, two });
			Check(one != two && one.PlantDefinition == two.PlantDefinition && one.CardImage == two.CardImage,
				"Gleiche Karten teilen nur ihre Pflanzendaten");
			Check(pair.Turn.TryPlayCardOnTile(two, pair.Board.GetTileData(new(0, 1)), out _) &&
				pair.State.HandCards.Single() == one && pair.Turn.UndoPlacement() &&
				pair.State.HandCards.SequenceEqual(new[] { one, two }), "Die zweite gleiche Karte zurückgeben");
		}
		foreach (int first in new[] { 0, 1, 2 })
		foreach (int second in new[] { 0, 1, 2 })
		{
			if (first == second)
				continue;
			using var match = new Match();
			var cells = new HexCoord[] { new(1, 0), new(1, -1), new(0, 1) };
			var order = match.State.HandCards.Select(c => c.PlantType).ToArray();
			int last = 3 - first - second;
			foreach (int i in new[] { first, second, last })
				if (!match.Play(order[i], cells[i].Q, cells[i].R))
					throw new InvalidOperationException("Ungültige Testpflanzung");
			bool removed = match.Turn.TryRemoveYoungPlant(match.Board.GetTileData(cells[first]), out _);
			var save = match.Turn.Capture();
			using var loaded = new Match(save: save);
			Check(removed && save.IsValid(GameConfig.LoadDefault()) && loaded.Turn.UndoPlacement() &&
				loaded.Turn.UndoPlacement() && order.SequenceEqual(loaded.State.HandCards.Select(c => c.PlantType)),
				$"Kartenfolge nach Schaufel und Laden ({first}, {second}, {last})");
		}
	}

	private void CheckColorTables()
	{
		// Block compression can silently pad an odd-sized 33³ lookup table.
		const string folder = "res://assets/LUTs/";
		var files = DirAccess.GetFilesAt(folder).Where(name => name.EndsWith(".png")).ToArray();
		Check(files.Length > 0, "Farbtabellen vorhanden");
		foreach (string name in files)
		{
			using var cube = GD.Load<Texture3D>(folder + name);
			Check(cube != null && cube.GetWidth() == 33 && cube.GetHeight() == 33 && cube.GetDepth() == 33,
				$"Farbwürfel {name} ohne Größenänderung importieren");
		}
	}

	private void CheckDewAndObjective()
	{
		using var fox = new Match(new(Chapter.Fox));
		Check(fox.State.Water == 16 && GameConfig.LoadDefault().StartingWater == 10, "Getrenntes Balancing");
		Check(!fox.Turn.UseDew(DewGift.Growth), "Keine Gabe verschwenden");
		fox.Turn.Config.EventsUnlocked = false;
		fox.Turn.Config.SpreadCheckInterval = 0;
		Check(fox.Play(PlantType.Moss, 1, 0) && fox.Play(PlantType.Mushroom, 0, 1), "Fuchsbau");
		Check(fox.Turn.UseDew(DewGift.Growth) && !fox.Turn.UseDew(DewGift.Water), "Genau eine Gabe");
		fox.State.Water = 100;
		fox.Turn.EndTurn();
		Check(!fox.State.HasWon && !fox.Turn.HabitatFound, "Wasser allein reicht nicht");
		fox.State.Water = 12;
		fox.Turn.EndTurn();
		Check(fox.Turn.HabitatFound && !fox.State.HasWon, "Lebensraum ohne vollen Vorrat");
		fox.Board.GetTileData(new(0, 1)).RemovePlant();
		fox.State.Water = fox.Turn.Config.WinWaterLimit;
		fox.Turn.EndTurn();
		Check(fox.State.HasWon, "Einmal erreichter Lebensraum bleibt erhalten");
		using var meadow = new Match(new(Chapter.Butterfly));
		foreach (var cell in new HexCoord[] { new(1, 0), new(0, 1), new(-1, 1) })
			meadow.Place(cell, PlantType.Flower, true);
		Check(meadow.Turn.HabitatCount == 0, "Nur ausgewachsene Nachbarn");
		meadow.Place(default, PlantType.Oak, true);
		Check(meadow.Turn.HabitatCount == 3, "Geteilte Nachbarn");
		using var owl = new Match(new(Chapter.Owl));
		owl.Place(new(1, 0), PlantType.Moss, true);
		owl.Place(new(0, 1), PlantType.Birch, true);
		owl.Place(new(1, -1), PlantType.Birch, true);
		Check(owl.Turn.HabitatCount == 2, "Mondhain");
		Check(owl.Turn.UseDew(DewGift.Water) && owl.State.Water == 27, "Wassergabe");
		Check(owl.Turn.DewWaterAt(2) == 0, "Verbrauchter Morgentau ist keine Rettung");
		using var dry = new Match(new(Chapter.Fox));
		Check(dry.Turn.MissingWater(2, -2) == 1 && dry.Turn.MissingWater(2, -4) == 3 &&
			dry.Turn.MissingWater(2, -1) == 0, "Fehlende Tropfen vor der Begrenzung auf null");
		dry.State.Water = 25;
		Check(dry.Turn.DewWaterAt(25) == 0 && !dry.Turn.UseDew(DewGift.Water), "Kein Tau bei vollem Vorrat");
		dry.State.Water = 23;
		Check(dry.Turn.DewWaterAt(23) == 2 && dry.Turn.UseDew(DewGift.Water) && dry.State.Water == 25,
			"Wasserangebot und Platz im Vorrat stimmen überein");
		using var classic = new Match();
		Check(classic.Turn.DewWaterAt(1) == 0, "Keine Taugabe im klassischen Spiel");
	}

	private void CheckDeterminism()
	{
		var day = new DateOnly(2026, 12, 24);
		var plan = RunPlan.Daily(day);
		Check(plan.IsValid && plan != RunPlan.Daily(day.AddDays(1)), "Tageswechsel");
		for (int i = 0; i < 12; i++)
		{
			var date = day.AddDays(i);
			var old = new RunPlan(Habitat.Chapters[date.DayNumber%3].Id, date.DayNumber);
			var current = RunPlan.Daily(date);
			Check(old.IsValid && current.IsValid && !(old with { DailyPool = 2 }).IsValid,
				"Alte und neue Kalenderfolge erkennen");
			if (old.Chapter != current.Chapter)
			{
				Check(ForestRecords.Key(old) != ForestRecords.Key(current),
					"Keine Bestzeit aus einem anderen Tageswald übernehmen");
			}
		}
		using var a = new Match(plan);
		using var b = new Match(plan);
		for (int i = 0; i < 10; i++)
		{
			a.Turn.DiscardHand();
			b.Turn.DiscardHand();
			a.Turn.EndTurn();
			b.Turn.EndTurn();
			Check(a.State.Water == b.State.Water && a.State.HandCards.Select(c => c.PlantType)
				.SequenceEqual(b.State.HandCards.Select(c => c.PlantType)), "Gleicher Tageswald");
		}
	}

	private void CheckSave()
	{
		using var match = new Match(RunPlan.Daily(new DateOnly(2026, 12, 25)));
		match.Turn.AddEvent(GameEventType.HeavyRain);
		match.Turn.EndTurn();
		match.Place(new(3, 0), PlantType.Flower).RemovePlantAndBlockTile(2);
		match.Play(PlantType.Mushroom, 1, 0);
		match.Play(PlantType.Moss, 0, 1);
		var save = match.Turn.Capture();
		string json = JsonSerializer.Serialize(save, new JsonSerializerOptions { IgnoreReadOnlyProperties = true });
		save = JsonSerializer.Deserialize<ForestSave>(json);
		Check(save.IsValid(GameConfig.LoadDefault()), "Spielstand verifizieren");
		var day = save.History.Single();
		var balance = day.Balance;
		Check(balance.Weather == GameEventType.HeavyRain &&
			balance.Modifier == EventDatabase.Get(GameEventType.HeavyRain).WaterModifierPerRound &&
			balance.Production + balance.Supply + balance.Modifier - balance.Consumption == day.WaterAtRoundEnd,
			"Wasser und Wetter des abgerechneten Tages");
		day.Balance = null;
		Check(save.IsValid(GameConfig.LoadDefault()), "Älteren Stand ohne Detailbilanz laden");
		day.Balance = balance with { Consumption = balance.Consumption + 1 };
		Check(!save.IsValid(GameConfig.LoadDefault()), "Ungültige Wasserbilanz verwerfen");
		day.Balance = balance;
		using var loaded = new Match(save: save);
		Check(loaded.Turn.Plan == match.Turn.Plan && loaded.State.ActiveEvents.Single().RemainingRounds == 1, "Wetter");
		Check(loaded.Board.GetTileData(new(3, 0)).BlockedRounds == 2, "Gesperrtes Feld");
		Check(loaded.Turn.UndoPlacement() && loaded.State.HandCards[0].PlantType == PlantType.Moss, "Rückgängig nach Laden");
		match.Turn.UndoPlacement();
		for (int i = 0; i < 5; i++)
		{
			match.Turn.EndTurn();
			loaded.Turn.EndTurn();
			Check(loaded.Turn.Capture().RandomState == match.Turn.Capture().RandomState &&
				match.State.Water == loaded.State.Water, "Zufall nach Laden");
		}
		var rules = GameConfig.LoadDefault();
		var weather = save.Event;
		save.Event = new((GameEventType)999, 1);
		Check(!save.IsValid(rules), "Fremde Wetterart verwerfen");
		save.Event = new(weather.Type, 0);
		Check(!save.IsValid(rules), "Abgelaufenes Wetter verwerfen");
		save.Event = weather;
		save.Hand.Add((PlantType)999);
		Check(!save.IsValid(rules), "Fremde Pflanzenart verwerfen");
		save.Hand.RemoveAt(save.Hand.Count - 1);
		int previous = save.Missed[PlantType.Flower];
		save.Missed[PlantType.Flower] = int.MaxValue;
		Check(!save.IsValid(rules), "Überlauf beim Ziehbonus verhindern");
		save.Missed[PlantType.Flower] = previous;
		save.Plots.Add(null);
		Check(!save.IsValid(rules), "Leere Einträge verwerfen");
		save.Plots.RemoveAt(save.Plots.Count - 1);
		Check(save.IsValid(rules), "Unveränderte Daten weiterhin gültig");
		save.Plots.Add(save.Plots[0]);
		Check(!save.IsValid(GameConfig.LoadDefault()), "Doppelte Felder abweisen");
		save.Plots.Clear();
		Check(!save.IsValid(GameConfig.LoadDefault()), "Eiche muss existieren");
	}

	private void CheckRecovery()
	{
		// Exercise the real filesystem without touching a player's save or records.
		string path = ProjectSettings.GlobalizePath($"user://test-{Guid.NewGuid():N}.json");
		try
		{
			using var match = new Match(new(Chapter.Fox));
			var first = match.Turn.Capture();
			Check(first.WriteTo(path, false) && ForestSave.LoadFrom(path) is { Recovered: false, Round: 1 },
				"Ersten Stand sichern");
			match.Turn.EndTurn();
			Check(match.Turn.Capture().WriteTo(path, true) && ForestSave.LoadFrom(path) is { Recovered: false, Round: 2 },
				"Neuen Stand laden");
			System.IO.File.WriteAllText(path, "{");
			var prior = ForestSave.LoadFrom(path);
			Check(prior is { Recovered: true, Round: 1 } && prior.RandomState == first.RandomState,
				"Vorigen Stand nach Abbruch laden");
			Check(prior.WriteTo(path, false) && ForestSave.LoadFrom(path) is { Recovered: false, Round: 1 },
				"Beschädigte Datei ersetzen");
			using var next = new Match(new(Chapter.Butterfly));
			Check(next.Turn.Capture().WriteTo(path, false), "Neue Partie sichern");
			System.IO.File.WriteAllText(path, "{\"Version\":1}");
			Check(ForestSave.LoadFrom(path) is { Recovered: true, Plan.Chapter: Chapter.Butterfly },
				"Beim Ersetzen nie zur vorigen Partie zurückkehren");
			System.IO.File.WriteAllText(path + ".tmp", "unvollständig");
			ForestSave.ClearAt(path);
			Check(ForestSave.LoadFrom(path) == null && !System.IO.File.Exists(path + ".tmp"),
				"Abgeschlossene Partien nicht wiederherstellen");
		}
		finally
		{
			ForestSave.ClearAt(path);
		}
	}

	private void CheckTrade()
	{
		using var classic = new Match();
		classic.State.CurrentRound = 7;
		Check(!classic.Turn.CanTrade, "Keine Tauschbörse im klassischen Spiel");
		using var match = new Match(new(Chapter.Owl));
		var turn = match.Turn;
		turn.Config.EventsUnlocked = false;
		Check(!turn.Trade(0, PlantType.Birch), "Erster Tausch ab Tag 3");
		turn.EndTurn();
		turn.EndTurn();
		int water = match.State.Water;
		match.State.Water = TurnManager.TradeCost;
		Check(!turn.Trade(0, PlantType.Birch), "Keine letzten Tropfen ausgeben");
		match.State.Water = water;
		Check(!turn.Trade(-1, PlantType.Birch) && !turn.Trade(3, PlantType.Birch) &&
			!turn.Trade(0, PlantType.Oak) && !turn.Trade(0, PlantType.Moss) &&
			!turn.Trade(0, (PlantType)999), "Ungültiger Tausch");
		var before = turn.Capture();
		Check(turn.Trade(1, PlantType.Birch) && match.State.Water == water - TurnManager.TradeCost &&
			match.State.HandCards[1].PlantType == PlantType.Birch && match.State.CardsPlayedThisTurn == 0 &&
			turn.Capture().RandomState == before.RandomState, "Kosten und Zufallsfolge");
		Check(turn.Capture().Pile.SequenceEqual(before.Pile) &&
			before.Missed.All(pair => match.State.CardDrawMissedRounds[pair.Key] == pair.Value),
			"Tausch verbraucht weder den Stapel noch den Bonus für lange nicht gezogene Karten");
		Check(match.Play(PlantType.Birch, 2, 0), "Getauschte Karte pflanzen");
		var save = turn.Capture();
		using var loaded = new Match(save: save);
		Check(save.IsValid(GameConfig.LoadDefault()) && loaded.Turn.UndoPlacement() &&
			loaded.State.HandCards[1].PlantType == PlantType.Birch && !loaded.Turn.CanTrade &&
			loaded.State.Water == water - TurnManager.TradeCost, "Rückgängig erstattet keine Tauschkosten");
		loaded.Turn.Config.EventsUnlocked = false;
		for (int i = 0; i < TurnManager.TradeInterval; i++)
			loaded.Turn.EndTurn();
		Check(loaded.Turn.CanTrade, "Tausch nach drei Tagen wieder verfügbar");
		var history = loaded.State.RoundHistory;
		Check(history[2].Balance.Supply == history[1].WaterAtRoundEnd - TurnManager.TradeCost,
			"Tauschkosten genau am richtigen Tag erfassen");
		save.NextTradeDay += 1;
		Check(!save.IsValid(GameConfig.LoadDefault()), "Manipulierten Tauschzeitpunkt verwerfen");
	}

	private void CheckAwards()
	{
		var data = new GlobalStatisticsData();
		Check(AchievementCatalog.UnlockNewAchievements(data).Count == 0, "Keine Vorschussbelohnung");
		data.CompletedGames.Add(new() { Chapter = Chapter.Fox, HasWon = false });
		Check(AchievementCatalog.UnlockNewAchievements(data).Single().Id == "first_forest_path",
			"Niederlage zählt nur als Abschluss");
		data.CompletedGames.Add(new() { Chapter = Chapter.Butterfly, HasWon = true, DewUsed = true });
		Check(AchievementCatalog.UnlockNewAchievements(data).Count == 2 &&
			AchievementCatalog.GetProgress(data).IsUnlocked("nectar"), "Erster Sieg und Blütenpfad");
		data.CompletedGames.Add(new() { Chapter = Chapter.Owl, HasWon = true, DailyNumber = 741234 });
		Check(AchievementCatalog.UnlockNewAchievements(data).Count == 3 &&
			data.UnlockedAchievementIds.Contains("no_dew"), "Mondhain, Tageswald und unberührter Tau");
		Check(AchievementCatalog.UnlockNewAchievements(data).Count == 0, "Keine doppelten EP");
		data.CompletedGames.Add(new() { Chapter = Chapter.Duck, HasWon = true });
		Check(AchievementCatalog.UnlockNewAchievements(data).Single().Id == "reed_bed",
			"Schilfbucht bekommt einen eigenen Erfolg");
		data.CompletedAlbum = true;
		Check(AchievementCatalog.UnlockNewAchievements(data).Single().Id == "album" &&
			AchievementCatalog.UnlockNewAchievements(data).Count == 0, "Nur einmal EP für das vollständige Album");
		data.CompletedGames.Add(new() { Chapter = Chapter.Fox, HasWon = true });
		Check(AchievementCatalog.UnlockNewAchievements(data).Single().Id == "fox_den", "Erfolg im Moosgrund");
		data.CompletedGames.Add(new() { Chapter = Chapter.Mill, HasWon = true, Seals = 3 });
		Check(AchievementCatalog.UnlockNewAchievements(data).Single().Id == "mill",
			"Ein Mühlenjahr benötigt für den ersten Erfolg keine Siegel");
		data.CompletedGames.Add(new() { Chapter = Chapter.Mill, HasWon = true, Seals = 4, Rapids = true });
		Check(AchievementCatalog.UnlockNewAchievements(data).Count == 2, "Wildbach und vier Siegel");
		while (data.CompletedGames.Count < 50)
			data.CompletedGames.Add(new());
		data.SpecialEvents.Add(new() { EventTypeId = "mass_plant_death", Value = 10 });
		AchievementCatalog.UnlockNewAchievements(data);
		var progress = AchievementCatalog.GetProgress(data);
		Check(progress.UnlockedAchievementCount == AchievementCatalog.All.Count &&
			progress.TotalExperience == AchievementCatalog.All.Sum(a => a.ExperienceReward), "Alle Abzeichen erreichbar");
	}

	private void CheckLossAndContinue()
	{
		using var match = new Match();
		match.State.Water = 50;
		match.Turn.EndTurn();
		Check(match.State.HasWon && match.Turn.ContinueAfterVictory() && !match.State.HasWon, "Weiterspielen");
		match.Turn.EndTurn();
		Check(!match.State.IsGameOver, "Kein doppelter Sieg");
		match.State.Water = -10;
		match.Turn.EndTurn();
		Check(match.State.HasLost && !match.Turn.ContinueAfterVictory(), "Niederlage");
	}

	// Exercise complete matches using only legal hand and turn actions.
	// This deliberately simple player never reads future cards or weather.
	private void CheckDailyGames(int count)
	{
		int n = Habitat.Chapters.Length+1;
		int[] wins = new int[n], losses = new int[n], lengths = new int[n], stalls = new int[n];
		var first = new DateOnly(2026, 12, 1);
		for (int i = 0; i < count; i++)
		{
			var plan = RunPlan.Daily(first.AddDays(i));
			using var match = new Match(plan);
			var turn = match.Turn;
			var state = match.State;
			int chapter = (int)plan.Chapter;
			while (!state.IsGameOver && state.CurrentRound <= 55)
			{
				PlayDay(match);
				int before = state.CurrentRound;
				turn.EndTurn();
				if (!state.IsGameOver && state.CurrentRound != before + 1)
					throw new InvalidOperationException("Ein Morgen fehlt");
			}

			if (state.HasWon)
			{
				wins[chapter]++;
				lengths[chapter] += state.CurrentRound;
				Check(turn.HabitatFound && state.Water == turn.Config.WinWaterLimit,
					"Ein Kapitel braucht beide Ziele");
			}
			else if (state.HasLost)
				losses[chapter]++;
			else
				stalls[chapter]++;
		}

		foreach (var level in Habitat.Chapters)
		{
			int k = (int)level.Id;
			GD.Print($"TEST {level.Title} Siege {wins[k]}, Niederlagen {losses[k]}, nach 55 Tagen offen {stalls[k]}, Ø Siege {lengths[k] / (double)Math.Max(1, wins[k]):0.0} Tage");
			Check(wins[k] > 0, $"Kein erreichbarer Sieg in {level.Title}");
		}
	}

	private static void PlayDay(Match match)
	{
		var turn = match.Turn;
		var board = match.Board.BoardData;
		var state = match.State;
		PlantType Type(HexTileData tile) => tile.Plant?.Definition.Type ?? PlantType.None;
		int Count(PlantType plant) => board.Tiles.Values.Count(t => Type(t) == plant);

		bool TryPlay(PlantType type, PlantType neighbor, bool requireNeighbor = false)
		{
			if (!state.HandCards.Any(c => c.PlantType == type))
				return false;
			var choice = board.Tiles.Values.Where(t => t.CanPlacePlant(PlantDatabase.Get(type)))
				.Select(t => (t.Coord, Score: board.GetNeighbors(t.Coord).Count(n => Type(n) == neighbor)))
				.Where(t => !requireNeighbor || t.Score > 0)
				.OrderByDescending(t => t.Score).ThenBy(t => Math.Abs(t.Coord.Q) + Math.Abs(t.Coord.R))
				.FirstOrDefault();
			return !choice.Coord.Equals(default) && match.Play(type, choice.Coord.Q, choice.Coord.R);
		}

		if (Count(PlantType.Moss) < 3 && state.Water >= 7)
			TryPlay(PlantType.Moss, PlantType.Mushroom);
		if (Count(PlantType.Mushroom) < 1 && state.Water >= 8)
			TryPlay(PlantType.Mushroom, PlantType.Moss, true);
		if (state.CurrentRound == 1)
			turn.UseDew(DewGift.Growth);
		if (turn.Plan.Chapter == Chapter.Butterfly && Count(PlantType.Flower) < 3 && state.Water > 14)
			TryPlay(PlantType.Flower, PlantType.Moss, true);
		if (turn.Plan.Chapter == Chapter.Owl && Count(PlantType.Birch) < 2 && state.Water > 30)
			TryPlay(PlantType.Birch, PlantType.Moss, true);
		if (turn.Plan.Chapter == Chapter.Duck && !turn.HabitatFound && state.Water > 13)
		{
			var path = LightPath.ToBridge(board);
			foreach (var card in state.HandCards.OrderBy(c => c.PlantDefinition.WaterConsumption))
			{
				if (card.PlantType == PlantType.Birch && state.Water < 25) continue;
				var cell = path.Steps.FirstOrDefault(t => t.CanPlacePlant(card.PlantDefinition));
				if (cell == null) continue;
				match.Play(card.PlantType, cell.Coord.Q, cell.Coord.R);
				break;
			}
		}
		if (state.CardsPlayedThisTurn == 0)
			turn.DiscardHand();
	}
}
