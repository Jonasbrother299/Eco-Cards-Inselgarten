extends "res://tests/WorkshopPlaythrough.gd"

# A first garden visit can have pipelines still compiling when the player
# closes the window. Run on a real renderer and exercise the real shutdown
# callback. The Python runner also requires the process to finish cleanly.
func run():
	var temp := OS.get_environment("ECO_TEST_HOME")
	if temp.is_empty() or not OS.get_user_data_dir().begins_with(temp+"/") or \
			not DirAccess.get_files_at("user://").is_empty():
		push_error("Dieses Skript benötigt ein leeres Testprofil. Bitte tests/check.py --photos verwenden.")
		quit(2)
		return

	check(change_scene_to_file("res://scenes/UI/MainMenu.tscn")==OK,"Menü laden")
	await scene_ready("MainMenu")
	press("GardenButton")
	press("GiftShelf")
	press("Gift1")
	await solve(0)
	await key(KEY_ENTER)
	await solve(1)
	await key(KEY_T)
	check(control("Gifts").is_visible_in_tree() and root.get_camera_3d()==null,
			"Zwei Aufgaben und eine Vorlage ohne 3D-Szene")
	press("Garden1")
	await scene_ready("Main")
	var before = design()
	var backup = design(ONE+".bak")
	press("VisitPlan")
	for frame in 6: await process_frame
	check(not root.disable_3d and control("Spaziergang").is_visible_in_tree(),"Erster Gartenbesuch")
	await key(KEY_ESCAPE)
	await key(KEY_ESCAPE)
	check(design()==before and control("Palette").visible,"Besuch ohne Übernahme beenden")
	current_scene.tree_exited.connect(func():
		check(design()==before and design(ONE+".bak")==backup,"Garten beim Beenden erhalten")
		print("PASS ",checks," Prüfungen beim schnellen Beenden"))
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
