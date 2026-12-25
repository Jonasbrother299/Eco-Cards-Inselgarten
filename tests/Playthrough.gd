extends SceneTree

# The harness works exclusively in a disposable profile. It drives the actual
# menus and keyboard bindings and reads back the save that the game wrote.
const SLOT := "user://waldpartie.json"
var checks := 0

func _initialize():
	run.call_deferred()

func check(ok: bool, label: String) -> void:
	if not ok:
		push_error("Spieltest fehlgeschlagen: " + label)
		quit(1)
	else:
		checks += 1

func key(code: Key, ctrl := false):
	for down in [true, false]:
		var event := InputEventKey.new()
		event.keycode = code
		event.ctrl_pressed = ctrl
		event.pressed = down
		root.push_input(event, true)
	await process_frame

func scene_ready(expected: String, wait_for_fade := true):
	var start := Time.get_ticks_msec()
	while not current_scene or current_scene.name != expected:
		if Time.get_ticks_msec() - start > 45000:
			check(false, "Zeitüberschreitung beim Laden von " + expected)
			return
		await process_frame
	if wait_for_fade:
		await create_timer(0.9).timeout
	else:
		await process_frame

func save() -> Dictionary:
	return JSON.parse_string(FileAccess.get_file_as_string(SLOT))

# Use the same on-screen point a player would click. Include different map
# sizes and both sides of the island, not just the first small puzzle.
func puzzle_field(map: Control, radius: int, q: int, r: int):
	var scale := map.size.y / (sqrt(3.0) * 2.0 * radius + 2.2)
	var point := map.size * 0.5 + Vector2(1.5 * q, sqrt(3.0) * (r + 0.5 * q)) * scale
	for down in [true, false]:
		var mouse := InputEventMouseButton.new()
		mouse.position = map.get_global_transform() * point
		mouse.global_position = mouse.position
		mouse.button_index = MOUSE_BUTTON_LEFT
		mouse.pressed = down
		root.push_input(mouse, true)
	await process_frame

func run():
	var temp := OS.get_environment("ECO_TEST_HOME")
	if temp.is_empty() or not OS.get_user_data_dir().begins_with(temp + "/") or \
			not DirAccess.get_files_at("user://").is_empty():
		push_error("Dieses Skript benötigt ein leeres Testprofil. Bitte tests/check.py verwenden.")
		quit(2)
		return

	check(change_scene_to_file("res://scenes/UI/MainMenu.tscn") == OK, "Hauptmenü laden")
	await scene_ready("MainMenu")
	check(not current_scene.get_node("%ResumeButton").visible, "Neuer Spieler")
	var music = AudioServer.get_bus_index("Music")
	current_scene.get_node("MenuMusicPlayer/%MuteButton").pressed.emit()
	check(AudioServer.is_bus_mute(music) and current_scene.get_node("%MusicToggle").button_pressed,
			"Musikschalter im Hauptmenü synchronisieren")
	var audio = ConfigFile.new()
	check(audio.load("user://settings.cfg") == OK and audio.get_value("audio", "music_muted", false),
			"Musikstummschaltung speichern")
	current_scene.get_node("%ChronicleButton").pressed.emit()
	await process_frame
	current_scene.find_child("Fox", true, false).pressed.emit()
	await scene_ready("Main")
	# The rule tests cover random weather and full matches. Here we want a stable
	# two-day sequence and a surviving pair for the portrait camera.
	current_scene.get_node("TurnManager").Config.EventChanceDenominator = 0
	var hud = current_scene.get_node("UI/CanvasLayer/GameHub")
	var journal = hud.get_node("Journal")
	check(AudioServer.is_bus_mute(music), "Musik bleibt auf der Insel aus")
	check(save().Plan.Chapter == 1 and save().Hand.size() == 3, "Moosgrund starten")
	# Force one frame to exceed Godot's physics catch-up limit. Play time is
	# elapsed active time, independent of render speed and pause duration.
	var started := Time.get_ticks_msec()
	await key(KEY_ESCAPE)
	var initial_time: float = save().Seconds
	OS.delay_msec(400)
	await key(KEY_ESCAPE)
	var manager := current_scene.get_node("GameManager")
	manager.notification(MainLoop.NOTIFICATION_APPLICATION_FOCUS_OUT)
	OS.delay_msec(300)
	manager.notification(MainLoop.NOTIFICATION_APPLICATION_FOCUS_IN)
	OS.delay_msec(380)
	await process_frame
	await key(KEY_ESCAPE)
	var active: float = save().Seconds - initial_time
	check(active >= .36, "Spielzeit bei niedriger Bildrate")
	check((Time.get_ticks_msec() - started) * .001 - active >= .66, "Pause und Zeit im Hintergrund abziehen")
	await key(KEY_ESCAPE)
	await key(KEY_P)
	var photo = current_scene.get_node("PostcardCamera")
	check(paused and photo.visible and not hud.is_visible_in_tree(), "Insel ohne HUD")
	await key(KEY_TAB)
	check(not photo.get_node("Frame").visible, "Postkartenrahmen ausblenden")
	await key(KEY_ESCAPE)
	check(not paused and hud.is_visible_in_tree(), "Fotomodus schließen")
	await key(KEY_R)
	check(paused and journal.find_child("PreviousDay", true, false).disabled and
			journal.find_child("NextDay", true, false).disabled, "Startmarke im Wasserverlauf")
	await key(KEY_L)
	check(paused and journal.visible and root.disable_3d, "Lichtkarte öffnen, 3D pausieren")
	await key(KEY_RIGHT)
	await key(KEY_1)
	check(not paused and not root.disable_3d and save().CardsPlayed == 1, "Aus der Karte pflanzen")
	var first_seed := FileAccess.get_file_as_string(SLOT)
	await key(KEY_Z, true)
	check(save().CardsPlayed == 0 and save().Hand.size() == 3, "Moos zurücknehmen")
	for button in [KEY_1, KEY_ENTER, KEY_2, KEY_ENTER]:
		await key(button)
	check(save().Plots.size() == 3 and save().Hand.size() == 1, "Per Tastatur ein Paar setzen")
	var board = current_scene.get_node("BoardManager")
	var moss = board.find_child("MossModel", true, false)
	var mushrooms = board.find_child("MushroomCluster", true, false)
	check(moss.get_node("Footprints").get_child_count() == 1, "Junges Moos beginnt mit einem Polster")
	var moss_path = moss.get_path()
	var cap_path = mushrooms.get_path()
	var location = moss.get_child(0).transform
	var cap_location = mushrooms.get_child(0).transform
	var before_count = mushrooms.get_node("Footprints").get_child_count()
	await key(KEY_TAB)
	check(paused and journal.visible, "Bilanz")
	journal.find_child("GrowthGift", true, false).pressed.emit()
	await process_frame
	check(not paused and save().DewUsed, "Morgentau")
	for i in 2:
		await key(KEY_SPACE)
		check(hud.get_node("SkipNight").visible, "Nacht beginnt")
		await key(KEY_SPACE)
		check(not hud.get_node("SkipNight").visible, "Nacht überspringen")
	check(save().Round == 3 and save().Found, "Fuchs angekommen")
	moss = root.get_node(moss_path)
	mushrooms = root.get_node(cap_path)
	check(moss.get_node("Footprints").get_child_count() == 3 and moss.get_child(0).transform.is_equal_approx(location),
			"Drei Moospolster, das erste bleibt am selben Ort")
	check(mushrooms.get_node("Footprints").get_child_count() > before_count and
			mushrooms.get_child(0).transform.is_equal_approx(cap_location), "Pilze wachsen an festen Plätzen")
	for field in [moss, mushrooms]:
		var shapes = field.get_node("Footprints")
		check(shapes.get_child_count() == field.get_child_count()-1, "Kollisionsform für jedes Exemplar")
		for i in shapes.get_child_count():
			var shape = shapes.get_child(i)
			var model = field.get_child(i)
			check(shape.owner == null and shape.shape.get_faces().size() == 30 and
					shape.transform.is_equal_approx(model.transform),
					"Zehn Kollisionsdreiecke am Platz des Modells")
			check(model.mesh == field.get_child(0).mesh and model.material_override == field.get_child(0).material_override,
					"Geteiltes Pflanzenmodell und Material")
	await key(KEY_R)
	await key(KEY_LEFT)
	check(not journal.find_child("NextDay", true, false).disabled, "Im Verlauf zurückblättern")
	await key(KEY_HOME)
	check(journal.find_child("PreviousDay", true, false).disabled, "Zum Anfang des Verlaufs")
	await key(KEY_R)
	await key(KEY_V)
	check(paused and not root.disable_3d and not hud.is_visible_in_tree(), "Tier aus der Nähe ansehen")
	var visitor = manager.get_node("Visitor")
	check(current_scene.get_node("Waldbruecke").visible and manager.get_node("Visitor/Rotfuchs") is Skeleton3D,
			"Echter Steg und beweglicher Fuchs")
	check(not visitor.find_child("Dusk", true, false).visible, "Ohne Pflanzenpfad kein Abendlicht")
	await key(KEY_A)
	await key(KEY_SPACE)
	var scrub = visitor.find_child("ArrivalTime", true, false)
	check(scrub.is_visible_in_tree() and is_equal_approx(scrub.max_value, 11.6), "Zeitregler im Standbild")
	scrub.value = 7.5
	var midstream = visitor.get_node("Rotfuchs").transform
	check(visitor.CurrentPhoto == "Fuchs-Steg", "Zeitregler springt zum Steg")
	await key(KEY_COMMA)
	check(is_equal_approx(scrub.value, 7.5 - 1.0 / 30.0), "Ein Bild zurück")
	await key(KEY_PERIOD)
	check(visitor.get_node("Rotfuchs").transform.is_equal_approx(midstream), "Dasselbe Bild wiederfinden")
	scrub.value = 0.0
	var paw = visitor.get_node("Rotfuchs").transform
	check(visitor.CurrentPhoto == "Fuchs-Bau", "Ankunft am Wurzelbau")
	await key(KEY_B)
	check(paused and root.disable_3d and visitor.has_node("Beobachtung/Waldalbum"), "Waldalbum im Besuch")
	await key(KEY_ESCAPE)
	check(paused and visitor.Visiting and not root.disable_3d and not hud.is_visible_in_tree(),
			"Vom Album zurück zum Tier")
	check(visitor.get_node("Rotfuchs").transform == paw, "Halt beim Blättern behalten")
	await key(KEY_SPACE)
	visitor.call("_process",7.5)
	check(visitor.CurrentPhoto == "Fuchs-Steg", "Querung über den Steg")
	await key(KEY_E)
	check(visitor.CurrentPhoto == "", "Am Ufer frei fotografieren")
	await key(KEY_E)
	visitor.call("_process",.68)
	check(visitor.CurrentPhoto == "Fuchs-Ohren", "Reaktion für das Album")
	await key(KEY_P)
	check(paused and current_scene.has_node("PostcardCamera"), "Tierfoto")
	var camera = root.get_camera_3d()
	var before_photo = camera.transform
	await key(KEY_LEFT)
	check(not camera.transform.is_equal_approx(before_photo), "Tastatur im Fotomodus")
	await key(KEY_HOME)
	check(camera.transform.is_equal_approx(before_photo), "Bild im Fotomodus zurücksetzen")
	await key(KEY_ESCAPE)
	check(paused and not hud.is_visible_in_tree(), "Nach Tierfoto in Nahansicht bleiben")
	await key(KEY_SPACE)
	check(is_equal_approx(scrub.max_value, 3.21), "Eigene Zeitleiste beim Anlocken")
	scrub.value = 0.01
	check(visitor.CurrentPhoto == "", "Vor der Reaktion fehlt das Motiv")
	scrub.value = 1.0
	check(visitor.CurrentPhoto == "Fuchs-Ohren", "Reaktion scrubben")
	await key(KEY_ESCAPE)
	check(not paused and hud.is_visible_in_tree(), "Insel wiederherstellen")
	await key(KEY_T)
	var before = save()
	var take = journal.find_child("TakeBirch", true, false)
	if take.disabled:
		take = journal.find_child("TakeMoss", true, false)
	take.pressed.emit()
	var confirm = journal.find_child("ConfirmTrade", true, false)
	check(not confirm.disabled, "Tausch bestätigen")
	confirm.pressed.emit()
	await process_frame
	var after = save()
	check(not paused and after.Water == before.Water - 2 and after.NextTradeDay == 6, "Tausch verbuchen")
	await key(KEY_ESCAPE)
	var pause_menu = current_scene.get_node("UI/PauseMenuLayer/PauseMenu")
	check(paused and pause_menu.visible and root.disable_3d, "Pausieren")
	var panel = pause_menu.find_child("PausePanel", true, false)
	var music_toggle = panel.get_node("MusicToggle")
	check(music_toggle.button_pressed, "Pausenmenü kennt Musikzustand")
	music_toggle.set_pressed_no_signal(false)
	music_toggle.pressed.emit()
	check(not AudioServer.is_bus_mute(music), "Musik aus Pause wieder einschalten")
	panel.get_node("PhotoButton").pressed.emit()
	await process_frame
	check(paused and not pause_menu.visible and not root.disable_3d and
			current_scene.has_node("PostcardCamera"), "Fotomodus aus Pause")
	await key(KEY_P)
	check(not paused and not pause_menu.visible and not root.disable_3d, "Nach Foto weiterspielen")
	await key(KEY_ESCAPE)
	for item in ["Encyclopedia", "Settings", "Restart", "Tutorial", "Quit", "MainMenu"]:
		panel.get_node(item + "Button").pressed.emit()
		await process_frame
		check(not panel.visible and paused, "Untermenü öffnen " + item)
		if item == "Encyclopedia":
			var book = pause_menu.get_node("EncyclopediaMenu")
			var river = book.find_child("RiverButton",true,false)
			check(river and river.is_visible_in_tree(),"Lexikon am Fluss")
			river.pressed.emit()
			for i in 4: await key(KEY_DOWN)
			var sample = book.find_child("TryRill",true,false)
			check(sample and "Drehen" in sample.text, "Proberinne im Lexikon")
			await key(KEY_E)
			check("Noch einmal" in sample.text and not FileAccess.file_exists("user://werkstatt.json"),
					"Übung ohne gespeicherten Werkstattzug")
			await key(KEY_E)
			check("Drehen" in sample.text,"Übung zurücksetzen")
			await key(KEY_DOWN)
			await key(KEY_RIGHT)
		if item == "Settings":
			pause_menu.get_node("SettingsMenu/%MasterVolumeSlider").value = 0
			for i in 3:
				await key(KEY_TAB, true)
			check(not root.disable_3d, "Renderdiagnose zählt echte Insel")
			await key(KEY_TAB, true)
			check(root.disable_3d, "3D nach Verlassen der Diagnose pausieren")
		await key(KEY_ESCAPE)
		check(panel.is_visible_in_tree() and paused, "Zurück zu Pause " + item)
	panel.get_node("MainMenuButton").pressed.emit()
	pause_menu.find_child("ConfirmButton", true, false).pressed.emit()
	await scene_ready("MainMenu")
	check(AudioServer.is_bus_mute(AudioServer.get_bus_index("Master")) and
			not AudioServer.is_bus_mute(music), "Gesamtlautstärke null bleibt stumm, Musikschalter bleibt an")
	check(current_scene.get_node("%ResumeButton").visible and not root.disable_3d, "Fortsetzen anbieten")
	# A puzzle must never replace a saved match, even after earning a reward.
	var saved_bytes = FileAccess.get_file_as_string(SLOT)
	current_scene.get_node("%ChronicleButton").pressed.emit()
	var puzzles = current_scene.find_child("Puzzles", true, false)
	puzzles.pressed.emit()
	await process_frame
	var book = current_scene.find_child("PuzzleBook", true, false)
	check(book.is_visible_in_tree() and book.find_child("PuzzleUndo", true, false).disabled, "Erstes Rätsel")
	await key(KEY_H)
	check(book.find_child("PuzzleHint", true, false).text == "Bedienung", "Hinweis einblenden")
	await key(KEY_H)
	await key(KEY_DOWN)
	await key(KEY_LEFT)
	await key(KEY_ENTER)
	check(book.find_child("PuzzleNext", true, false).text == "Nächstes Rätsel", "Rätsel per Tastatur lösen")
	var badges = ConfigFile.new()
	check(badges.load("user://waldraetsel.cfg") == OK and
			badges.get_value("solved", "nest", false), "Goldene Eichel speichern")
	await key(KEY_Z, true)
	check(book.find_child("PuzzleUndo", true, false).disabled, "Rätselzug zurücknehmen")
	await key(KEY_ESCAPE)
	check(puzzles.is_visible_in_tree(), "Zur Chronik zurückkehren")
	puzzles.pressed.emit()
	await process_frame
	check(book.find_child("Seed2", true, false).is_visible_in_tree(), "Mit dem nächsten Rätsel beginnen")
	book.find_child("Puzzle7", true, false).pressed.emit()
	var puzzle_map = book.find_child("PuzzleMap", true, false)
	await puzzle_field(puzzle_map, 3, 2, -1)
	await puzzle_field(puzzle_map, 3, 3, -2)
	check(book.find_child("PuzzleNext", true, false).text == "Nächstes Rätsel", "Blüte am Steg")
	await key(KEY_ENTER)
	await key(KEY_3)
	await puzzle_field(puzzle_map, 3, -3, 1)
	await puzzle_field(puzzle_map, 3, -2, 1)
	await puzzle_field(puzzle_map, 3, -2, 0)
	check(book.find_child("PuzzleNext", true, false).text == "Nächstes Rätsel", "Die Westbrücke")
	await key(KEY_ENTER)
	await puzzle_field(puzzle_map, 4, 1, -2)
	await puzzle_field(puzzle_map, 4, 3, -3)
	await puzzle_field(puzzle_map, 4, 4, -3)
	check(badges.load("user://waldraetsel.cfg") == OK and
			badges.get_value("solved", "bend", false), "Den langen Weg abschließen")
	await key(KEY_ESCAPE)
	await key(KEY_ESCAPE)
	check(FileAccess.get_file_as_string(SLOT) == saved_bytes and
			current_scene.get_node("%ResumeButton").is_visible_in_tree(), "Waldpartie bleibt unangetastet")
	current_scene.get_node("%ResumeButton").pressed.emit()
	await scene_ready("Main")
	var loaded = save()
	check(loaded.Hand == after.Hand and loaded.Plots == after.Plots and loaded.Water == after.Water,
			"Hand, Insel und Wasser nach Neustart")
	await key(KEY_T)
	var restored = current_scene.get_node("UI/CanvasLayer/GameHub/Journal")
	var request = restored.find_child("TakeBirch", true, false)
	if request.disabled:
		request = restored.find_child("TakeMoss", true, false)
	request.pressed.emit()
	check(restored.visible and restored.find_child("ConfirmTrade", true, false).disabled, "Wartezeit nach Laden")
	await key(KEY_ESCAPE)
	check(not paused, "Wieder im Spiel")
	await key(KEY_V)
	check(paused, "Tierbesuch nach Laden")
	await key(KEY_V)
	check(not paused, "Besuch beendet")
	current_scene.get_node("TurnManager").Config.EventChanceDenominator = 0
	var result = current_scene.get_node("UI/EndGameLayer/EndGameScreen")
	for day in 18:
		await key(KEY_SPACE)
		if result.visible:
			break
		await key(KEY_SPACE)
	check(paused and root.disable_3d and result.visible and not FileAccess.file_exists(SLOT) and
			not FileAccess.file_exists(SLOT + ".bak"), "Am Ende beide Spielstanddateien entfernen")
	await key(KEY_R)
	check(result.find_child("WaterPlot", true, false).is_visible_in_tree(), "Verlauf nach Sieg")
	await key(KEY_LEFT)
	check(not result.find_child("NextDay", true, false).disabled, "Letzte Tage vergleichen")
	await key(KEY_ESCAPE)
	result.find_child("ViewBoardButton", true, false).pressed.emit()
	await process_frame
	check(not root.disable_3d and result.find_child("RestoreResultButton", true, false).is_visible_in_tree(), "Abschlussbild")
	await key(KEY_P)
	check(paused and current_scene.has_node("PostcardCamera"), "Sieg als Postkarte")
	await key(KEY_P)
	check(paused and result.find_child("RestoreResultButton", true, false).is_visible_in_tree(), "Nach Foto zur Waldansicht")
	await key(KEY_ESCAPE)
	var resume = result.find_child("ContinueButton", true, false)
	check(resume.is_visible_in_tree(), "Sieg und Auswertung")
	resume.pressed.emit()
	await process_frame
	check(not paused and not root.disable_3d and save().Continuing and save().Found, "Nach dem Sieg weiterspielen")
	await process_frame
	# A complete path to the eastern bank. Replace the whole plot array so
	# a randomly spread moss cannot occupy a test coordinate twice. Keep
	# the surrounding text to preserve the unsigned 64-bit random state.
	var trail_save := FileAccess.open(SLOT, FileAccess.WRITE)
	var route := [
		{"Q": 0, "R": 0, "Type": 1}, {"Q": 1, "R": 0, "Type": 2}, {"Q": 0, "R": 1, "Type": 4}
	]
	for q in range(2, 5):
		route.append({"Q": q, "R": 1-q, "Type": 5 if q == 4 else 3})
	for plot in route:
		plot.merge({"Remaining": 0, "Blocked": 0, "Spread": false, "HandIndex": null})
	var start := saved_bytes.find('"Plots":[') + '"Plots":'.length()
	var end := saved_bytes.find(']', start)
	var connected := saved_bytes.left(start) + JSON.stringify(route) + saved_bytes.substr(end + 1)
	trail_save.store_string(connected.replace('"CardsPlayed":2', '"CardsPlayed":5'))
	trail_save.close()
	check(change_scene_to_file("res://scenes/UI/MainMenu.tscn") == OK, "Partie mit Lichterpfad laden")
	await scene_ready("MainMenu")
	current_scene.get_node("%ResumeButton").pressed.emit()
	await scene_ready("Main")
	var daylight := current_scene.get_node("DirectionalLight3D") as DirectionalLight3D
	var color_before := daylight.light_color
	var energy_before := daylight.light_energy
	var trail_before := FileAccess.get_file_as_string(SLOT)
	var birch := current_scene.get_node("BoardManager/HexTile_4_-3/PlantAnchor")
	var masks := {}
	for part in birch.find_children("*", "VisualInstance3D", true, false):
		masks[part] = part.layers
	await key(KEY_V)
	check(not masks.is_empty() and masks.keys().any(func(n): return n.layers != masks[n]),
			"Birke am Steg verdeckt die Nahansicht nicht")
	var visit = current_scene.get_node("GameManager/Visitor")
	check(visit.find_child("Dusk", true, false).is_visible_in_tree() and
			current_scene.find_child("Brückenlichter", true, false).is_visible_in_tree(),
			"Lichterpfad auch nach dem Laden aus den Pflanzen ermitteln")
	await key(KEY_SPACE)
	await key(KEY_F)
	visit.call("_process",1.0)
	check(daylight.light_energy < energy_before and daylight.light_color != color_before,
			"Auch im Standbild zum Abendlicht wechseln")
	var glow := current_scene.get_node("Fireflies/GlowPoints") as MultiMeshInstance3D
	var motes := glow.multimesh.mesh.material as ShaderMaterial
	var depth: float = motes.get_shader_parameter("subject_depth")
	check(glow.multimesh.mesh is QuadMesh and depth > 1, "Glühwürmchen erst hinter dem Tier einblenden")
	await key(KEY_UP)
	check(motes.get_shader_parameter("subject_depth") < depth, "Abstand folgt dem Zoom im Standbild")
	await key(KEY_ESCAPE)
	check(motes.get_shader_parameter("subject_depth") == 0.0, "Glühwürmchen auf der Insel zurücksetzen")
	check(not paused and daylight.light_color == color_before and daylight.light_energy == energy_before and
			FileAccess.get_file_as_string(SLOT) == trail_before, "Wetter und Spielstand nach dem Abendlicht")
	check(masks.keys().all(func(n): return n.layers == masks[n]), "Birke nach dem Besuch vollständig sichtbar")
	# Finish the same route in the fourth chapter. No animal
	# should be present until the path has actually passed settlement.
	var shore := FileAccess.open(SLOT, FileAccess.WRITE)
	var cove := trail_before.replace('"Chapter":1', '"Chapter":4').replace('"Found":true', '"Found":false')
	# Use a flower at the landing instead of the birch from the sightline
	# check above. The birch consumes more than this small grove produces.
	cove = cove.replace('"Type":5', '"Type":3')
	shore.store_string(cove.replace('"Water":%d' % int(after.Water), '"Water":40'))
	shore.close()
	check(change_scene_to_file("res://scenes/UI/MainMenu.tscn") == OK, "Schilfbucht laden")
	await scene_ready("MainMenu")
	current_scene.get_node("%ResumeButton").pressed.emit()
	await scene_ready("Main")
	check(save().Plan.Chapter == 4 and not current_scene.has_node("GameManager/Visitor"),
			"Schilfbucht vor der ersten Ankunft")
	current_scene.get_node("TurnManager").Config.EventChanceDenominator = 0
	result = current_scene.get_node("UI/EndGameLayer/EndGameScreen")
	for i in 4:
		await key(KEY_SPACE)
		if result.visible:
			break
	check(result.visible and result.find_child("ContinueButton",true,false).is_visible_in_tree() and
			"reed_bed" in FileAccess.get_file_as_string("user://statistics/global_statistics.json"),
			"Schilfbucht abschließen und Abzeichen erhalten")
	var arrival = result.find_child("VisitAfterWin", true, false)
	check(arrival != null and arrival.is_visible_in_tree(), "Tierbesuch direkt im Ergebnis")
	await key(KEY_V)
	visit = current_scene.get_node("GameManager/Visitor")
	check(visit.Visiting and paused and not root.disable_3d and not arrival.is_visible_in_tree() and
			visit.CurrentPhoto == "Enten-Schilf", "Ankunft am Tag des Sieges")
	await key(KEY_P)
	check(current_scene.has_node("PostcardCamera"), "Tierfoto nach dem Sieg")
	await key(KEY_ESCAPE)
	await key(KEY_B)
	await key(KEY_ESCAPE)
	check(visit.Visiting and not root.disable_3d, "Nach Album und Foto noch im Besuch")
	await key(KEY_ESCAPE)
	check(paused and root.disable_3d and arrival.is_visible_in_tree() and not FileAccess.file_exists(SLOT),
			"Besuch verändert weder Auswertung noch Spielstand")
	arrival.pressed.emit()
	await key(KEY_V)
	check(not visit.Visiting and arrival.has_focus(), "Mit V zurück zur Auswertung")
	result.find_child("ContinueButton",true,false).pressed.emit()
	await process_frame
	check(save().Continuing and save().Found and save().Water == 40, "Schilfbucht nach dem Sieg")
	visit = current_scene.get_node("GameManager/Visitor")
	await key(KEY_V)
	await key(KEY_A)
	await key(KEY_SPACE)
	scrub = visit.find_child("ArrivalTime", true, false)
	var hen := visit.get_node("Stockente") as Skeleton3D
	var left := visit.get_node("Küken1") as Skeleton3D
	var right := visit.get_node("Küken2") as Skeleton3D
	check(visit.Visiting and visit.CurrentPhoto == "Enten-Schilf" and
			left.get_node("Fell").mesh == right.get_node("Fell").mesh and
			hen.get_node("Kielwasser").mesh == left.get_node("Kielwasser").mesh,
			"Unabhängige Bewegungen mit gemeinsamen Modellen")
	var apart := INF
	var behind := INF
	var bridge_clearance := INF
	for i in 120:
		scrub.value = i * .1
		apart = minf(apart, left.position.distance_to(right.position))
		for young in [left,right]:
			behind = minf(behind, hen.position.distance_to(young.position))
			bridge_clearance = minf(bridge_clearance, young.position.x)
	print("TEST Entenabstand ", apart, " / ", behind, " / ", bridge_clearance)
	check(apart > .54 and behind > .685 and bridge_clearance > 1.53, "Platz für beide Küken am Steg")
	scrub.value = 6.0
	var middle := left.transform
	check(visit.CurrentPhoto == "Enten-Spur", "Foto im Kielwasser")
	scrub.value = 0.0
	scrub.value = 6.0
	check(middle.is_equal_approx(left.transform), "Küken schwimmen beim Zurückspulen dieselbe Bahn")
	await key(KEY_SPACE)
	await key(KEY_E)
	await key(KEY_E)
	visit.call("_process",.75)
	check(visit.CurrentPhoto == "Enten-Ruf", "Entenfamilie lässt sich sammeln")
	await key(KEY_F)
	await key(KEY_B)
	check(root.disable_3d and visit.has_node("Beobachtung/Waldalbum"), "Entenalbum öffnen")
	await key(KEY_ESCAPE)
	await key(KEY_ESCAPE)
	check(not paused and not root.disable_3d, "Von den Enten zur Insel")
	# Open the recorded fox encounter while the real autosave belongs
	# to the duck chapter. Include a simulated window close while viewing.
	var actual := FileAccess.get_file_as_string(SLOT)
	var backup := FileAccess.get_file_as_string(SLOT + ".bak")
	var record_path := "user://statistics/global_statistics.json"
	var games_before := FileAccess.get_file_as_string(record_path)
	check(change_scene_to_file("res://scenes/UI/MainMenu.tscn") == OK, "Zum Album im Hauptmenü")
	await scene_ready("MainMenu")
	current_scene.get_node("%ChronicleButton").pressed.emit()
	current_scene.find_child("Album",true,false).pressed.emit()
	var memory = current_scene.find_child("VisitFox",true,false)
	check(memory != null and current_scene.find_child("VisitDuck",true,false) != null,
			"Beide Begegnungen sind unabhängig vom Spielstand im Album")
	memory.pressed.emit()
	await scene_ready("Main")
	visit = current_scene.get_node("GameManager/Visitor")
	check(paused and visit.Visiting and visit.has_node("Rotfuchs") and not root.disable_3d and
			visit.find_child("Dusk",true,false).visible, "Lichterpfad im wiederbesuchten Moosgrund")
	await key(KEY_F)
	await key(KEY_P)
	check(current_scene.has_node("PostcardCamera"), "Postkarten beim späteren Besuch")
	await key(KEY_ESCAPE)
	current_scene.get_node("GameManager").notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
	await key(KEY_ESCAPE)
	await scene_ready("MainMenu", false)
	var again = current_scene.find_child("VisitFox",true,false)
	check(not paused and again.is_visible_in_tree() and again.has_focus() and root.disable_3d,
			"Aus der Begegnung zur richtigen Albumseite")
	# Keyboard focus is already active under the fading cover. Select the
	# next visit immediately, before the previous transition has finished.
	var next_visit = current_scene.find_child("VisitDuck",true,false)
	check(root.get_node("SceneTransition/%Cover").visible and next_visit.is_visible_in_tree(),
			"Zweite Begegnung ist während der Blende wählbar")
	next_visit.grab_focus()
	await key(KEY_ENTER)
	await create_timer(0.9).timeout
	if current_scene and current_scene.name == "MainMenu":
		check(false, "Schnelle Auswahl im Album darf das Hauptmenü nicht sperren")
		return
	await scene_ready("Main")
	visit = current_scene.get_node("GameManager/Visitor")
	check(paused and visit.Visiting and visit.has_node("Stockente") and not root.disable_3d,
			"Direkt vom Fuchs zur Schilfbucht wechseln")
	await key(KEY_V)
	await scene_ready("MainMenu")
	check(current_scene.find_child("VisitDuck",true,false).has_focus() and root.disable_3d,
			"Nach schnellem Wechsel ist die zweite Begegnung ausgewählt")
	check(FileAccess.get_file_as_string(SLOT) == actual and
			FileAccess.get_file_as_string(SLOT + ".bak") == backup and
			FileAccess.get_file_as_string(record_path) == games_before,
			"Tierausflug lässt Partie, Sicherung und abgeschlossene Spiele unverändert")
	await key(KEY_ESCAPE)
	await key(KEY_ESCAPE)
	check(not root.disable_3d and current_scene.get_node("%ResumeButton").visible,
			"Schilfbucht kann nach dem Tierbesuch fortgesetzt werden")
	# Reuse the first legal placement with a nearly empty reserve. Keep the
	# original JSON text so that the unsigned 64-bit random state stays intact.
	var file := FileAccess.open(SLOT, FileAccess.WRITE)
	file.store_string(first_seed.replace('"Water":16', '"Water":2'))
	file.close()
	check(change_scene_to_file("res://scenes/UI/MainMenu.tscn") == OK, "Neue Partie laden")
	await scene_ready("MainMenu")
	current_scene.get_node("%ResumeButton").pressed.emit()
	await scene_ready("Main")
	var danger = current_scene.get_node("UI/CanvasLayer/GameHub")
	result = current_scene.get_node("UI/EndGameLayer/EndGameScreen")
	await key(KEY_SPACE)
	check(not result.visible and save().Round == 1, "Niederlage braucht Bestätigung")
	var warning = danger.find_child("TurnNotice", true, false)
	check(warning and warning.is_visible_in_tree() and "Morgentau" in warning.text, "Verfügbare Rettung benennen")
	await key(KEY_SPACE)
	await process_frame
	var summary = result.find_child("OutcomeText", true, false)
	check(result.visible and summary and "ein Tropfen" in summary.text, "Einen fehlenden Tropfen erklären")
	await key(KEY_R)
	check(result.find_child("WaterPlot", true, false).is_visible_in_tree(), "Verlauf nach Niederlage")
	await key(KEY_ESCAPE)
	result.find_child("RestartButton", true, false).pressed.emit()
	await scene_ready("Main")
	check(save().Round == 1 and save().Water == 16 and save().CardsPlayed == 0, "Neuer Versuch im selben Kapitel")
	var saved_time: float = save().Seconds
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
	check(paused and save().Seconds > saved_time, "Fenster schließen pausiert und sichert die Spielzeit")
	print("PASS ", checks, " Spielablaufprüfungen")
