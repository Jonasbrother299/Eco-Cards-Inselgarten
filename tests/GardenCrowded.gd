extends "res://tests/GardenPlaythrough.gd"

# A complete island with a different piece on each bed and all nine
# edgings. Exercise both levels of detail, then leave via the main menu.
const Designs=preload("res://tests/Benchmark.gd")

# Read back the live buffers here only. The render loop never needs a GPU read.
func inventory(models,restarted_at=0.):
	var batches=[]
	for m in models.get_children():
		if m is not MultiMeshInstance3D or not m.visible or m.name=="Lampenschein":continue
		var kind=str(m.name).trim_suffix("Insel")
		var group=m.multimesh
		for i in group.visible_instance_count:
			var data=group.get_instance_custom_data(i)
			# When replanted, a running bath starts its water clock at the
			# exact time of the edit. The design was loaded at time 1.
			if restarted_at>0 and kind in ["Spring","Lotus","Pond","Footbridge"]:
				check(data.r==1. and is_equal_approx(data.b,-restarted_at),"Neuer Wasserantrieb • "+kind)
				data.b=-1.
			batches.append(hash([kind,group.get_instance_transform(i),data]))
	batches.sort()
	return batches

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
	var live=DisplayServer.get_name()!="headless"
	var first=inventory(props) if live else []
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
	if live:
		for time in [.15,.3,.5,.518,.628,.881,.944,.995]:
			control("BoatTime").value=time
			for i in 2:await process_frame
			check(first==inventory(props),"Genau dieselben Bauteile, Farben und Anschlüsse auf der Fahrt "+str(time))
	await key(KEY_TAB)
	await key(KEY_B)
	if live:check(first==inventory(props),"Keine verwaisten Stücke nach der Rückkehr zur Übersicht")
	check(design()==before,"Kein Objekt oder Beetrand auf der Fahrt verloren")
	var editor=preload("res://tests/GardenEditProbe.cs").new()
	var peak=editor.Measure(props,before,"profile" in OS.get_cmdline_user_args())
	check(peak<16384,"Einzelne Pinselstriche ohne vollständige Neuanlage • "+str(peak)+" B")
	if live:check(first==inventory(props,editor.Started()),"Gleiche Geometrie, Farben und Wasserversorgung nach dem Zurücksetzen")
	await home()
	print("PASS ",checks," Prüfungen zum voll bebauten Hafen")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
