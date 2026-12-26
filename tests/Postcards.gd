extends "res://tests/GardenPlaythrough.gd"

# Take actual pictures from the island, the air and the river. Reopen
# them both from the gallery and by dropping PNG files in the window.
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

func flight(original, annual=false):
	await key(KEY_B)
	var at=control("GardenMap").FieldCenter(2,1)
	var pick=InputEventMouseButton.new()
	pick.position=at
	pick.button_index=MOUSE_BUTTON_RIGHT
	pick.pressed=true
	root.push_input(pick,true)
	pick.pressed=false
	root.push_input(pick,true)
	await key(KEY_O)
	await key(KEY_SPACE)
	press("FlySubject")
	control("FlightTime").value=.3674
	await key(KEY_X)
	await key(KEY_T)
	await key(KEY_F)
	if annual:
		await key(KEY_Z)
		check(control("FlightMonth").text.contains("August"),"Flugaufnahme im August")
	var zoom=InputEventMouseButton.new()
	zoom.button_index=MOUSE_BUTTON_WHEEL_UP
	zoom.pressed=true
	zoom.position=root.size*.5
	root.push_input(zoom,true)
	await create_timer(1.3).timeout
	var frame=root.get_camera_3d().transform
	var fov=root.get_camera_3d().fov
	check(fov<48,"Zoom vor dem Flugfoto")
	await key(KEY_P)
	await key(KEY_ENTER)
	for i in 4:await process_frame
	var files=DirAccess.get_files_at(FOLDER)
	check(files.size()==(4 if annual else 3),"Aufnahme aus dem Rundflug")
	var path=ProjectSettings.globalize_path(FOLDER.path_join(files[-1]))
	await key(KEY_ESCAPE)
	await key(KEY_ESCAPE)
	await key(KEY_B)
	check(design()==original,"Licht und Wetter im eigenen Garten unverändert")
	root.files_dropped.emit(PackedStringArray([path]))
	await process_frame
	check(control("Code").text.begins_with("Garten3-" if annual else "Garten2-") and control("Code").text!=original,
			"Die Postkarte enthält die Stimmung des Flugs")
	press("VisitPlan")
	for i in 4:await process_frame
	var camera=root.get_camera_3d()
	check(camera.name=="Flugkamera" and camera.transform.is_equal_approx(frame) and
			is_equal_approx(camera.fov,fov),"Flugfoto wieder an der richtigen Stelle öffnen")
	if camera.name!="Flugkamera":return
	check(control("FlightMonth").is_visible_in_tree()==annual,"Betriebsart des Fluges wiederherstellen")
	if annual:
		check(control("FlightMonth").text.contains("August") and is_equal_approx(control("FlightTime").value,.3674),
				"Monat und Zeit auf der Postkarte wiederfinden")
		check(control("Code").text.substr(9)==original.substr(9),"Beetränder und Pflanzen exakt erhalten")
	check(control("FlightPause").text.begins_with("Start") and "0,5" in control("FlightSpeed").text,
			"Ein Flugfoto öffnet angehalten und behält sein Tempo")
	await key(KEY_SPACE)
	for i in 3:await process_frame
	check(not frame.is_equal_approx(camera.transform),"Den Rundflug vom Foto aus fortsetzen")
	await key(KEY_ESCAPE)
	check(control("GardenMenu").visible and design()==original,"Zurück zur Postkarte, ohne den Garten zu ersetzen")
	await key(KEY_ESCAPE)

func outing(original, tower=false, onboard=false):
	await key(KEY_B)
	var at=control("GardenMap").FieldCenter(2,2) if tower else control("GardenMap").FieldCenter(-1,4)
	var pick=InputEventMouseButton.new()
	pick.position=at
	pick.button_index=MOUSE_BUTTON_RIGHT
	pick.pressed=true
	root.push_input(pick,true)
	pick.pressed=false
	root.push_input(pick,true)
	await key(KEY_TAB)
	await key(KEY_E)
	for i in 3:await process_frame
	if tower:
		await create_timer(1.54).timeout
		check("Abstieg" in control("Sit").text,"Turm vor der Aufnahme")
	else:
		check(control("BoatTime").is_visible_in_tree(),"Boot vor der Aufnahme")
		if onboard:await key(KEY_2)
		control("BoatTime").value=.2391
	await key(KEY_P)
	await key(KEY_RIGHT)
	await key(KEY_UP)
	var frame=root.get_camera_3d().transform
	var fov=root.get_camera_3d().fov
	var num=DirAccess.get_files_at(FOLDER).size()
	await key(KEY_ENTER)
	for i in 4:await process_frame
	var files=DirAccess.get_files_at(FOLDER)
	check(files.size()==num+1,"Postkarte vom Ausflug")
	var path=ProjectSettings.globalize_path(FOLDER.path_join(files[-1]))
	await key(KEY_ESCAPE)
	await key(KEY_TAB)
	await key(KEY_B)
	root.files_dropped.emit(PackedStringArray([path]))
	await process_frame
	press("VisitPlan")
	for i in 3:await process_frame
	var camera=root.get_camera_3d()
	check(camera.name=="Gartenweg" and frame.is_equal_approx(camera.transform) and
			is_equal_approx(fov,camera.fov),"Leuchtturm oder Boot mit Ausrichtung wiedergefunden")
	if tower:
		check("Abstieg" in control("Sit").text,"Aufnahme auf der Galerie öffnen")
	else:
		check("Weiter" in control("HoldBoat").text and is_equal_approx(control("BoatTime").value,.2391),
			"Aufnahme am Boot lässt sich fortsetzen")
		await key(KEY_SPACE)
		for i in 3:await process_frame
		check(control("BoatTime").value>.2391,"Weiter auf dem Fluss")
	await key(KEY_ESCAPE)
	check(control("GardenMenu").visible and design()==original,"Besuch ohne Änderungen am eigenen Hafen")
	await key(KEY_ESCAPE)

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
	await key(KEY_V)
	check(control("IdeaGrid").is_visible_in_tree(),"Vorlagen vor dem Import")
	root.files_dropped.emit(PackedStringArray([well[0]]))
	await process_frame
	check(not control("IdeaGrid").is_visible_in_tree() and control("VisitPlan").is_visible_in_tree(),"Postkarte zur Besichtigung geöffnet")
	await visit(well,false,before,backup)
	press("Apply")
	check(design()==roses, "Besichtigten Garten übernehmen")
	await key(KEY_Z,true)
	check(design()==before, "Alten Garten zurückholen")
	await flight(before)
	await key(KEY_ESCAPE)
	open_idea(15)
	press("Apply")
	await process_frame
	var spring=design()
	check(spring.begins_with("Garten3-"),"Frühlingshain mit Rändern als Vorlage")
	await flight(spring,true)
	await key(KEY_ESCAPE)
	press("NextIdeas")
	press("Idea16")
	press("Apply")
	var port=design()
	await outing(port)
	await outing(port,false,true)
	await outing(port,true)
	await home()
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
	print("PASS ",checks," Postkartenprüfungen")
