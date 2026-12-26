extends "res://tests/GardenPlaythrough.gd"

func blend(tile):
	var phase=tile.get_instance_shader_parameter("grass_outer_edges_45").w
	return phase-1. if phase>0 else -phase

func roots(tile):
	var data={}
	var grass=tile.multimesh
	for i in grass.visible_instance_count:
		var pos=grass.get_instance_transform(i).origin
		data[pos]=grass.get_instance_custom_data(i)
	return data

func run():
	var temp := OS.get_environment("ECO_TEST_HOME")
	if temp.is_empty() or not OS.get_user_data_dir().begins_with(temp+"/") or \
			not DirAccess.get_files_at("user://").is_empty() or DisplayServer.get_name()=="headless":
		push_error("Nur im leeren Testprofil mit Grafik starten")
		quit(2)
		return
	check(change_scene_to_file("res://scenes/UI/MainMenu.tscn")==OK,"Menü laden")
	await scene_ready("MainMenu")
	await load_garden(1)
	var tile=control("HexTile_0_2").find_child("MultiMeshInstance3D",true,false)
	var clear=roots(tile)
	check(clear.size()>48,"Gemischte Grasfläche")
	await key(KEY_Q)
	await key(KEY_3)
	var before=design()
	Engine.time_scale=.18
	await touch(0,2)
	check(design()!=before,"Den Teich setzen")
	var first=roots(tile)
	var cuts=first.values().filter(func(x):return x.r>.999 and x.a<.001)
	check(cuts.size()>clear.size()/5,"Zielhöhe einmal im Halm speichern")
	if cuts.is_empty():
		Engine.time_scale=1.
		return
	await create_timer(.218).timeout
	var t=blend(tile)
	check(t>.001 and t<.96 and roots(tile)==first,"Der Übergang ändert nur den Wert des Feldes")
	await key(KEY_V)
	var stopped=blend(tile)
	await create_timer(.19).timeout
	check(is_equal_approx(blend(tile),stopped),"Ruhe hält auch das nachwachsende Gras an")
	await key(KEY_V)
	var at_undo=blend(tile)
	await key(KEY_Z,true)
	var reversed=roots(tile)
	var continued=0
	for pos in first:
		var a=first[pos]
		if a.r<.999 or a.a>.001:continue
		if pos in reversed:
			var b=reversed[pos]
			if is_equal_approx(b.r,lerpf(a.r,a.a,at_undo)) and b.a==1. and b.g==a.g and b.b==a.b:
				continued+=1
	check(continued==cuts.size(),"Unveränderte Krümmung und aktueller Stand bei der Rücknahme")
	Engine.time_scale=1.
	await create_timer(1.09).timeout
	check(roots(tile)==clear and design()==before,"Nach dem Freilegen bleiben keine Lücken")
	await key(KEY_V)
	await touch(0,2)
	var basin=roots(tile)
	check(basin.size()<clear.size() and blend(tile)==0,"Ohne Bewegung sofort bis zur Wasserkante schneiden")
	await key(KEY_Z,true)
	check(roots(tile)==clear and blend(tile)==0,"Sofort zurück zum ursprünglichen Gras")
	await key(KEY_V)
	await home()
	print("PASS ",checks," Prüfungen zum Freischneiden und Wiederaufwachsen")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
