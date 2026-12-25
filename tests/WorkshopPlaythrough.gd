extends "res://tests/GardenPlaythrough.gd"

const NOTEBOOK = "user://werkstatt.json"

func page():
	return JSON.parse_string(design(NOTEBOOK))

func piece(index):
	var tile = control("Rinne"+str(index))
	var point_on_tile = tile.get_global_rect().get_center()
	button(point_on_tile,true)
	button(point_on_tile,false)
	await process_frame

func solve(index):
	for step in 36:
		if control("Another").is_visible_in_tree(): break
		await key(KEY_H)
		var prompt = control("RillTip").text
		check("Drücke" in prompt,"Sichtbarer Hinweis bei Aufgabe "+str(index+1))
		await key(KEY_E if "Drücke E" in prompt else KEY_Q)
	check(control("Another").is_visible_in_tree() and page().Puzzles[index].Best>0,
			"Wasser in allen Rinnen "+str(index+1))
	check(control("Design").is_visible_in_tree()==(index%2==1),"Richtige Vorlage "+str(index+1))

func run():
	var temp := OS.get_environment("ECO_TEST_HOME")
	if temp.is_empty() or not OS.get_user_data_dir().begins_with(temp+"/") or \
			not DirAccess.get_files_at("user://").is_empty():
		push_error("Dieses Skript benötigt ein leeres Testprofil. Bitte tests/check.py verwenden.")
		quit(2)
		return

	check(change_scene_to_file("res://scenes/UI/MainMenu.tscn")==OK,"Menü laden")
	await scene_ready("MainMenu")
	await load_garden(1)
	var before = design()
	press("Walk")
	for frame in 3: await process_frame
	var walker = root.get_camera_3d()
	check("Werkstatt" in control("Sit").text and control("Sit").is_visible_in_tree(),"Mühlentür am Steg")
	await key(KEY_E)
	check(paused and root.disable_3d and control("Werkstatt")!=null, "Insel ruht während des Rätsels")
	await piece(0)
	check(not FileAccess.file_exists(NOTEBOOK),"Quelle fest")
	await piece(1)
	check(control("Another").is_visible_in_tree() and page().Puzzles[0].Best==1, "Anklicken dreht rechts")
	await key(KEY_Z,true)
	check(not control("Another").is_visible_in_tree() and page().Puzzles[0].Turns==0, "Rücknahme in Werkstatt")
	await key(KEY_E)
	await key(KEY_ENTER)
	check(page().Last==1,"Nächste Aufgabe")
	await key(KEY_LEFT)
	await key(KEY_RIGHT)
	await key(KEY_TAB)
	await key(KEY_Q)
	check(page().Puzzles[1].Turns==1,"Gegendrehung")
	var draft = design(NOTEBOOK)
	await key(KEY_ESCAPE)
	check(not paused and not root.disable_3d and root.get_camera_3d()==walker and before==design(),
		"Spaziergang unverändert fortsetzen")
	await key(KEY_TAB)
	await key(KEY_ESCAPE)
	check(root.disable_3d,"Spielwelt im Gartenmenü aus dem Bild nehmen")
	press("Workshop")
	await process_frame
	check(design(NOTEBOOK)==draft and control("Rinne7")!=null,"Stand im Menü wieder aufnehmen")
	await key(KEY_R)
	await solve(1)
	await key(KEY_T)
	check(not paused and design()==before and control("Apply").is_visible_in_tree() and
			not control("Apply").disabled,"Vorlage nur vorschlagen")
	press("Apply")
	var roses=design()
	check(not root.disable_3d and roses!=before and roses.begins_with("Garten1-8"),"Frühling als Garten übernehmen")
	await key(KEY_Z,true)
	check(design()==before,"Vorlage in einem Schritt rückgängig")
	await key(KEY_ESCAPE)
	await key(KEY_W)
	for i in range(2,8):
		await key((KEY_1+i) as Key)
		await solve(i)
	press("ResetRills")
	check(control("Design").is_visible_in_tree() and not control("Another").visible, "Stern bei Wiederholung behalten")
	await key(KEY_ESCAPE)
	await key(KEY_ESCAPE)
	await home()
	await load_garden(2)
	await key(KEY_ESCAPE)
	check(root.disable_3d,"Spielwelt im Gartenmenü aus dem Bild nehmen")
	press("Workshop")
	await process_frame
	check(control("Design").visible and control("Rinne23")!=null, "Belohnungen sind unabhängig vom Garten")
	press("Design")
	press("Apply")
	check(design(TWO).begins_with("Garten1-F") and design()==before,"Schneestern in zweiten Garten übernehmen")
	check(not FileAccess.file_exists(SLOT) and not FileAccess.file_exists(YEAR),"Keine neue Partie angelegt")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
	print("PASS ",checks," Werkstatt-Spielprüfungen")
