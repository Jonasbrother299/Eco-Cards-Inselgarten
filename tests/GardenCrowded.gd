extends "res://tests/GardenPlaythrough.gd"

# A complete island with a different piece on each bed and all nine
# edgings. Exercise both levels of detail, then leave via the main menu.
const Designs=preload("res://tests/Benchmark.gd")

func run():
	var temp := OS.get_environment("ECO_TEST_HOME")
	if temp.is_empty() or not OS.get_user_data_dir().begins_with(temp+"/") or \
			not DirAccess.get_files_at("user://").is_empty():
		push_error("Nur in leerem Testprofil starten")
		quit(2)
		return
	write(ONE,Designs.FULL.edgings)
	check(change_scene_to_file("res://scenes/UI/MainMenu.tscn")==OK,"Menü laden")
	await scene_ready("MainMenu")
	await load_garden(1)
	var before=design()
	check(before==Designs.FULL.edgings,"Dichte Bepflanzung mit 60 Stücken und 60 Beeträndern")
	var props=current_scene.get_node("BoardManager/Gartenmöbel")
	var borders=0
	var segments=0
	for model in props.get_children():
		if model is MultiMeshInstance3D and model.visible and model.name.begins_with("Rim"):
			borders+=1
			segments+=model.multimesh.visible_instance_count
	check(borders==9 and segments>=280,"Alle neun Randarten im Garten, "+str(segments)+" Abschnitte")
	await key(KEY_B)
	var pick=InputEventMouseButton.new()
	pick.position=control("GardenMap").FieldCenter(-1,4)
	pick.button_index=MOUSE_BUTTON_RIGHT
	pick.pressed=true
	root.push_input(pick,true)
	pick.pressed=false
	root.push_input(pick,true)
	await key(KEY_TAB)
	for i in 3:await process_frame
	await key(KEY_E)
	for i in (121 if DisplayServer.get_name()=="headless" else 7):
		await process_frame
	check(control("BoatTime").value>0,"Die Fahrt beginnt im dichten Hafen")
	await key(KEY_TAB)
	await key(KEY_B)
	check(design()==before,"Kein Objekt oder Beetrand auf der Fahrt verloren")
	await home()
	print("PASS ",checks," Prüfungen zum voll bebauten Hafen")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
