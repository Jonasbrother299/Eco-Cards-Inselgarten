extends "res://tests/Playthrough.gd"

# A complete year through the real keyboard, menus, light map and forecast.
# Any legal draw works. Leave the normal save in place throughout.
const YEAR := "user://muehlenjahr.json"
const MOSS := 2
const FLOWER := 3
const MUSHROOM := 4
const BIRCH := 5

func year() -> Dictionary:
	return JSON.parse_string(FileAccess.get_file_as_string(YEAR))

func control(label):
	return current_scene.find_child(label, true, false)

func press(label):
	var button = control(label)
	check(button != null and button.is_visible_in_tree() and not button.disabled, "Knopf " + label)
	if button: button.pressed.emit()

func main_menu():
	await key(KEY_ESCAPE)
	var pause_menu = current_scene.get_node("UI/PauseMenuLayer/PauseMenu")
	var panel = pause_menu.find_child("PausePanel", true, false)
	panel.get_node("MainMenuButton").pressed.emit()
	pause_menu.find_child("ConfirmButton", true, false).pressed.emit()
	await scene_ready("MainMenu")

func slot(kind: int) -> int:
	# JSON stores every number as a float.
	return year().Hand.find(float(kind))

func plant(q, r, kind):
	if slot(kind) == -1:
		await key(KEY_T)
		press("Take" + ["Moss", "Flower", "Mushroom", "Birch"][kind-MOSS])
		press("ConfirmTrade")
		await process_frame
	var index = slot(kind)
	check(index >= 0, "Passende Karte für " + str(kind))
	var cards = year().CardsPlayed
	await key(KEY_L)
	await puzzle_field(control("Plan"), 4, q, r)
	await key((KEY_1+index) as Key)
	check(not paused and year().CardsPlayed == cards+1, "Pflanzen in der Karte " + str([q,r]))

func plan_spring():
	var hud = current_scene.get_node("UI/CanvasLayer/GameHub")
	var journal = hud.get_node("Journal")
	var calendar = hud.get_node("MillView")
	await key(KEY_3)
	var placement = hud.get_node("PlantHint")
	check(placement.is_visible_in_tree() and calendar.is_visible_in_tree() and
			not placement.get_global_rect().intersects(calendar.get_global_rect()),
			"Pflanzhinweis lässt Mühle und Kraft lesbar")
	await key(KEY_ESCAPE)
	await key(KEY_B)
	check(paused and journal.visible and control("ApplyTrial").disabled, "Vorschau öffnen")
	var note = control("WaterNote")
	check("Überlauf ab Tag 4" in note.text and "7 Wasser" in note.text, "Gesamter Überlauf der Vorschau")
	control("DayFlow3").mouse_entered.emit()
	check("Abends 30" in note.text and not "Überlauf" in note.text, "Grenze genau erreicht")
	await key(KEY_PAGEDOWN)
	check("Tag 4" in note.text and "Überlauf 3" in note.text, "Aufschlüsselung pro Tag")
	await key(KEY_G)
	check("Tag 4" in note.text and not "Überlauf" in note.text and "Abends 17" in note.text,
			"Die Tagesrechnung reagiert sofort auf das Wehr")
	await key(KEY_PAGEUP)
	check("Tag 3" in note.text and "Abends 18" in note.text,"Einen Tag zurücklesen")
	control("DayFlow3").mouse_exited.emit()
	check(not "Überlauf" in note.text, "Gießen hält den Speicher unter der Grenze")
	await key(KEY_G)
	await key(KEY_G)
	await key(KEY_3)
	await puzzle_field(control("Scenario"), 4, 1, -1)
	await key(KEY_G)
	check(not control("ApplyTrial").disabled and year().Gate == 0 and year().CardsPlayed == 0,
			"Probepflanzung und Wehr bleiben im Entwurf")
	await key(KEY_1)
	check(control("ApplyTrial").disabled, "Keine doppelte Belegung")
	await puzzle_field(control("Scenario"), 4, 1, 0)
	await key(KEY_2)
	await puzzle_field(control("Scenario"), 4, 2, -2)
	check(not control("ApplyTrial").disabled and year().Hand.size() == 3, "Ganze Hand testen")
	await key(KEY_Z,true)
	await key(KEY_2)
	check(not control("ApplyTrial").disabled, "Letzte Karte zurück und erneut testen")
	await key(KEY_1)
	await key(KEY_1)
	check("Wehr" in control("ApplyTrial").text, "Einzelne geplante Karte entfernen")
	await key(KEY_ESCAPE)
	check(not paused and year().Gate == 0 and year().CardsPlayed == 0, "Entwurf verwerfen")
	await key(KEY_B)
	await key(KEY_G)
	await puzzle_field(control("Scenario"), 4, 1, -1)
	await key(KEY_3)
	await key(KEY_1)
	await puzzle_field(control("Scenario"), 4, 1, 0)
	await key(KEY_2)
	await puzzle_field(control("Scenario"), 4, 2, -2)
	await key(KEY_ENTER)
	check(not paused and year().Gate == 1 and year().CardsPlayed == 3 and year().Hand.is_empty()
			and year().Plots[1].Type == MUSHROOM, "Ganzen Entwurf übernehmen")
	var notice = hud.find_child("TurnNotice",true,false).get_parent()
	check(notice.is_visible_in_tree() and not notice.get_global_rect().intersects(calendar.get_global_rect()),
			"Rückmeldung lässt Mühle und Kraft lesbar")
	await key(KEY_Z,true)
	check(year().CardsPlayed == 2 and year().Gate == 1 and slot(FLOWER) == 0,
			"Letzte Pflanzung einzeln zurücknehmen")
	await plant(2, -2, FLOWER)

func walk_to_mill():
	var rig = root.get_camera_3d()
	var old = year().Gate
	await key(KEY_M)
	var mill = root.get_camera_3d()
	check(paused and mill != rig and control("Calendar").is_visible_in_tree(), "Mühle am Ufer")
	await key(KEY_RIGHT)
	await key(KEY_F)
	await key(KEY_P)
	check(paused and current_scene.has_node("PostcardCamera") and
			not control("Calendar").is_visible_in_tree(), "Kamera an der Mühle")
	var start = mill.transform
	await key(KEY_RIGHT)
	await key(KEY_UP)
	check(not mill.transform.is_equal_approx(start), "Kamera an der Mühle drehen und zoomen")
	await key(KEY_HOME)
	check(mill.transform.is_equal_approx(start), "Kamera zurücksetzen")
	await key(KEY_ESCAPE)
	check(paused and root.get_camera_3d() == mill and control("Calendar").is_visible_in_tree(),
			"Kalender nach Foto")
	await key(KEY_3)
	check(year().Gate == 2, "Wehr an der Mühle")
	await key((KEY_1 + int(old)) as Key)
	await key(KEY_M)
	check(not paused and root.get_camera_3d() == rig and year().Gate == old, "Zurück zur Insel")

func resume():
	var before = year()
	await main_menu()
	check(current_scene.get_node("%ResumeButton").visible, "Älterer Waldspielstand im Menü")
	press("MillButton")
	press("Rapids")
	press("Cancel")
	check(not year().Plan.Rapids and year().Round == before.Round, "Überschreiben abbrechen")
	press("ResumeYear")
	await scene_ready("Main")
	var after = year()
	check(after.Round == before.Round and after.Gate == before.Gate and after.History == before.History
			and after.Hand == before.Hand and after.Plots == before.Plots, "Mühle fortsetzen")

func run():
	var temp := OS.get_environment("ECO_TEST_HOME")
	if temp.is_empty() or not OS.get_user_data_dir().begins_with(temp + "/") or \
			not DirAccess.get_files_at("user://").is_empty():
		push_error("Dieses Skript benötigt ein leeres Testprofil. Bitte tests/check.py verwenden.")
		quit(2)
		return

	check(DirAccess.copy_absolute(ProjectSettings.globalize_path("res://tests/moosgrund.json"),
			ProjectSettings.globalize_path(SLOT)) == OK, "Vorhandene Waldpartie")
	var original = FileAccess.get_sha256(SLOT)
	check(change_scene_to_file("res://scenes/UI/MainMenu.tscn") == OK, "Hauptmenü laden")
	await scene_ready("MainMenu")
	press("MillButton")
	press("Brook")
	await scene_ready("Main")
	check(year().Round == 1 and year().Water == 18 and year().Plan.Chapter == 5, "Mühlbach starten")
	await plan_spring()
	for day in range(1,21):
		check(year().Round == day, "Tag " + str(day))
		match day:
			3: await plant(0, -1, MOSS)
			6: await plant(3, -2, FLOWER)
			9: await plant(4, -3, FLOWER)
			11: await resume()
			12: await plant(2, -1, BIRCH)
			16: await walk_to_mill()
		if day > 1: press("Store" if day in [2,8,17,19,20] else "Mill")
		await key(KEY_SPACE)
		if control("SkipNight").is_visible_in_tree(): await key(KEY_SPACE)
		if day < 20:
			var state = year()
			check(state.History.size() == day and state.Water > 0, "Abrechnung " + str(day))
			if day % 5 == 0:
				check(state.History.filter(func(entry):return entry.Mill.Seal).size() == day/5,
						"Siegel am Ende der Jahreszeit " + str(day))

	var result = current_scene.get_node("UI/EndGameLayer/EndGameScreen")
	check(result.visible and not FileAccess.file_exists(YEAR), "Sieg nach 20 Tagen")
	press("MillAfterYear")
	await process_frame
	check(paused and not control("MillAfterYear").is_visible_in_tree() and control("Calendar").is_visible_in_tree(), "Mühle nach Sieg")
	await key(KEY_M)
	check(control("MillAfterYear").is_visible_in_tree(), "Zurück zum Ergebnis")
	press("ContinueButton")
	await process_frame
	check(year().Round == 21 and year().Continuing and year().History.filter(
			func(entry):return entry.Mill.Seal).size() == 4, "Vier Siegel und weiter ins freie Jahr")
	await main_menu()
	press("MillButton")
	press("Rapids")
	press("ReplaceYear")
	await scene_ready("Main")
	check(year().Round == 1 and year().Water == 15 and year().Plan.Rapids, "Wildbach statt Freispiel")
	# Five days of uninterrupted storage forfeit the spring seal and
	# make the Wildbach target unattainable. Warn at the actual boundary.
	for day in range(1,21):
		await key(KEY_SPACE)
		if day == 5:
			check(year().Round == 5 and not control("SkipNight").is_visible_in_tree(),
					"Vor dem letzten möglichen Kraftpunkt warnen")
			await key(KEY_SPACE)
		if control("SkipNight").is_visible_in_tree(): await key(KEY_SPACE)
		if day < 20: check(year().Round == day+1, "Warnung nur einmal")
	check("Kraft" in control("OutcomeText").text and "Speicher hat" in control("OutcomeText").text,
			"Volles Becken und zu wenig Kraft unterscheiden")
	await key(KEY_R)
	check(control("WaterPlot").is_visible_in_tree(), "Mühlentage in der Bilanz")
	await key(KEY_ESCAPE)
	current_scene.get_node("UI/EndGameLayer/EndGameScreen").find_child("RestartButton", true, false).pressed.emit()
	await scene_ready("Main")
	press("Mill")
	var warned := false
	for i in 12:
		var day = year().Round
		await key(KEY_SPACE)
		if control("SkipNight").is_visible_in_tree(): await key(KEY_SPACE)
		elif FileAccess.file_exists(YEAR) and year().Round == day:
			warned = true
			await key(KEY_SPACE)
			break
	check(warned and not FileAccess.file_exists(YEAR) and "Speicher ist leer" in control("OutcomeText").text,
			"Trockenheit ankündigen und bestätigen")
	check(FileAccess.get_sha256(SLOT) == original, "Waldpartie unverändert")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
	print("PASS ", checks, " Mühlenjahr-Spielprüfungen")
