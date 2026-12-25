extends "res://tests/GardenPlaythrough.gd"

func water_label():
	for item in control("GardenMap").find_children("*","Label",true,false):
		if item.is_visible_in_tree() and "Wasser" in item.text and "/" in item.text:
			return item.text
	return ""

func mark(q,r):
	var p=control("GardenMap").FieldCenter(q,r)
	button(p,true)
	button(p,false)
	await process_frame

func run():
	var temp := OS.get_environment("ECO_TEST_HOME")
	if temp.is_empty() or not OS.get_user_data_dir().begins_with(temp+"/") or \
			not DirAccess.get_files_at("user://").is_empty():
		push_error("Nur in leerem Testprofil starten")
		quit(2)
		return
	check(change_scene_to_file("res://scenes/UI/MainMenu.tscn")==OK,"Menü laden")
	await scene_ready("MainMenu")
	await load_garden(1)
	await key(KEY_B)
	await key(KEY_K)
	check("0/0" in water_label(),"Die Wasserkarte zählt auch ohne Quelle keinen Zulauf")
	if not "0/0" in water_label(): return
	await key(KEY_Q)
	await key(KEY_1)
	await mark(0,1)
	await key(KEY_2)
	await mark(0,2)
	await key(KEY_6)
	await mark(0,3)
	await key(KEY_8)
	await mark(0,4)
	await key(KEY_7)
	await mark(-4,1)
	check("4/5" in water_label(),"Eine Quelle speist das Rad durch Bachlauf und Brücke, die entfernte Fontäne steht still")
	await key(KEY_0)
	await mark(0,2)
	check("1/4" in water_label(),"Nach einer Unterbrechung wird das Rad nicht mehr angetrieben")
	await key(KEY_Z,true)
	check("4/5" in water_label(),"Rückgängig stellt die Strömung wieder her")
	await key(KEY_E)
	await key(KEY_9)
	await mark(-4,0)
	check("6/6" in water_label(),"Der alte Brunnen läuft als zweite unabhängige Quelle")
	await key(KEY_B)
	var source = current_scene.get_node("BoardManager/Gartenmöbel")
	var flow = 0
	for batch in source.find_children("*","MultiMeshInstance3D",false,false):
		if batch.visible and batch.name.begins_with("Waterwheel"):
			flow+=batch.multimesh.visible_instance_count
			check(batch.multimesh.use_custom_data,"Antriebsdaten im 3D-Modell")
			# The dummy renderer does not store per-instance data. Verify the
			# uploaded state in the Vulkan run as part of --layouts.
			if DisplayServer.get_name()!="headless":
				check(batch.multimesh.get_instance_custom_data(0).r>0,"Das Rad erhält Wasser")
	check(flow==1,"Wasserrad nach dem Wechsel aus dem Plan zu sehen")
	await home()
	print("PASS ",checks," Prüfungen am Bachlauf")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
