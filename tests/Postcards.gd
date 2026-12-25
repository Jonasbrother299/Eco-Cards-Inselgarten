extends "res://tests/GardenPlaythrough.gd"

# Unlike the other playthroughs this needs a real renderer. Take two actual
# pictures, then load one from the gallery and one by dropping the PNG file.
const FOLDER := "user://Postkarten"

func take(bench):
	var motion = InputEventMouseMotion.new()
	motion.position = point(2,1) if bench else point(-2,3)
	root.push_input(motion,true)
	await key(KEY_TAB)
	await process_frame
	if bench:
		await key(KEY_E)
		await create_timer(.76).timeout
		await process_frame
		check("Aufstehen" in control("Sit").text, "Foto von der Bank")
	var camera = root.get_camera_3d()
	var zoom = InputEventMouseButton.new()
	zoom.button_index = MOUSE_BUTTON_WHEEL_UP
	zoom.pressed = true
	zoom.position = root.size * .5
	root.push_input(zoom,true)
	await key(KEY_P)
	await key(KEY_LEFT)
	await key(KEY_UP)
	var frame = camera.transform
	var fov = camera.fov
	check(paused and fov<63, "Gezoomte Aufnahme")
	await key(KEY_ENTER)
	for i in 3:
		await process_frame
	var files = DirAccess.get_files_at(FOLDER)
	check(files.size()==(1 if bench else 2), "Aufnahme aus dem Spiel gespeichert")
	var path = ProjectSettings.globalize_path(FOLDER.path_join(files[-1]))
	check(path.ends_with("-Garten.png"),"Bauplan enthalten")
	await key(KEY_ESCAPE)
	await key(KEY_ESCAPE)
	return [path, frame, fov]

func visit(photo, bench, original, backup):
	press("VisitPlan")
	for i in 3:
		await process_frame
	var camera = root.get_camera_3d()
	check(camera.name=="Gartenweg" and camera.transform.is_equal_approx(photo[1]) and camera.fov==photo[2],
			"Aufnahmeort, Winkel und Zoom wiederhergestellt")
	if bench:
		check("Aufstehen" in control("Sit").text, "Auf der richtigen Bank Platz genommen")
		await key(KEY_E)
		await create_timer(.72).timeout
		check(camera.position.y>1.46, "Wieder auf sicherem Boden")
	await key(KEY_J)
	await key(KEY_F)
	await key(KEY_ESCAPE)
	check(control("GardenMenu").visible and design()==original and design(ONE+".bak")==backup,
			"Besuch lässt den eigenen Garten und die Sicherung unverändert")

func run():
	var temp := OS.get_environment("ECO_TEST_HOME")
	if temp.is_empty() or not OS.get_user_data_dir().begins_with(temp + "/") or \
			not DirAccess.get_files_at("user://").is_empty() or DirAccess.dir_exists_absolute(FOLDER):
		push_error("Dieses Skript benötigt ein leeres Testprofil. Bitte tests/check.py --photos verwenden.")
		quit(2)
		return
	check(change_scene_to_file("res://scenes/UI/MainMenu.tscn")==OK,"Hauptmenü")
	await scene_ready("MainMenu")
	await load_garden(1)
	await key(KEY_ESCAPE)
	press("Idea1")
	press("Apply")
	var roses = design()
	for i in 5: await process_frame
	var bench = await take(true)
	var well = await take(false)
	await key(KEY_ESCAPE)
	press("Idea2")
	press("Apply")
	var before = design()
	var backup = design(ONE+".bak")
	check(before!=roses and backup==roses, "Garten gewechselt")
	await key(KEY_ESCAPE)
	press("Postcards")
	await process_frame
	press("Picture2")
	await visit(bench,true,before,backup)
	await key(KEY_ESCAPE)
	root.files_dropped.emit(PackedStringArray([well[0]]))
	await process_frame
	await visit(well,false,before,backup)
	press("Apply")
	check(design()==roses, "Besichtigten Garten übernehmen")
	await key(KEY_Z,true)
	check(design()==before, "Alten Garten zurückholen")
	await home()
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
	print("PASS ",checks," Postkartenprüfungen")
