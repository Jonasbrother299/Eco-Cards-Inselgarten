extends "res://tests/GardenPlaythrough.gd"

const SYMBOLS=".123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz"
const Models=preload("res://tests/GardenAssets.gd")

func batch_count(kind):
	var total=0
	for model in current_scene.get_node("BoardManager/Gartenmöbel").get_children():
		if model is MultiMeshInstance3D and model.visible and model.name in [kind,kind+"Insel"]:
			total+=model.multimesh.visible_instance_count
	return total

func run():
	var temp := OS.get_environment("ECO_TEST_HOME")
	if temp.is_empty() or not OS.get_user_data_dir().begins_with(temp+"/") or \
			not DirAccess.get_files_at("user://").is_empty():
		push_error("Nur in leerem Testprofil starten")
		quit(2)
		return
	var code="Garten2-C"
	for i in 60:
		code+=(SYMBOLS[i+1] if i<45 else ".")+"."
	write(ONE,code)
	write(THREE,"Garten2-8..............b.............d...............d...............e.f2............S.............S...........S.........S.......")
	write(TWO,"Garten2-C"+"T.T...U.U."+"a.63..S.5..."+"b.c.i.....f.e."+".".repeat(84))
	check(change_scene_to_file("res://scenes/UI/MainMenu.tscn")==OK,"Menü laden")
	await scene_ready("MainMenu")
	await load_garden(1)
	check(code==design(),"45 Werkzeuge aus dem Gartenregal laden")
	var camera=root.get_camera_3d()
	var tool=control("ToolFlower")
	var edge=(tool.get_parent().get_global_transform_with_canvas()*Vector2.ZERO).y
	var base=0.
	for tile in current_scene.get_node("BoardManager").get_children():
		if not tile.name.begins_with("HexTile_"):continue
		for i in 6:
			var corner=tile.get_parent().global_basis*Vector3.RIGHT.rotated(Vector3.UP,i*TAU/6.)*1.25
			base=maxf(base,camera.unproject_position(tile.global_position+corner+Vector3.UP*.1).y)
	print("TEST Leinwand ",root.size," · Ufer ",base," · Leiste ",edge)
	check(base<edge-.05*root.size.y,"Die Werkzeugleiste lässt das vordere Ufer frei "+str(base)+" / "+str(edge))
	for kind in Models.BOTANY+Models.BUILD+Models.WATER:
		check(batch_count(kind)==1,kind+" genau einmal in der 3D-Ansicht")
	var models=current_scene.get_node("BoardManager/Gartenmöbel")
	var lights=0
	for lamp in models.get_children():
		if lamp is OmniLight3D and lamp.visible: lights+=1
	check(lights>1 and lights<=5,"Abends teilen sich Laternen, Lichter und Feuer höchstens fünf Lichtquellen")
	await home()
	await load_garden(2)
	for kind in ["FenceLink","HedgeLink","GarlandLink","DeckLink"]:
		check(batch_count(kind)==1,kind+" zwischen zwei passenden Nachbarn")
	check(batch_count("WaterLink")==2,"Zwei schmale Abschnitte vor dem Rad, Schilf und Seerose teilen eine Fläche")
	await home()
	await load_garden(3)
	check(batch_count("WaterLink")==1 and batch_count("DeckLink")==3,
		"Vier Teiche gehen ineinander über, nur vor der Quelle bleibt ein Bachstück")
	var masks=[]
	if DisplayServer.get_name()!="headless":
		for model in current_scene.get_node("BoardManager/Gartenmöbel").get_children():
			if not model is MultiMeshInstance3D or not model.visible: continue
			var group=model.multimesh
			var kind=str(model.name).trim_suffix("Insel")
			for i in group.visible_instance_count:
				if kind=="Boardwalk":
					var pose=group.get_instance_transform(i)
					check(absf(pose.basis.z.dot(Vector3(.8660254,0,-.5)))>.999,"Planken folgen dem Weg zum Steg")
				if kind in ["Pond","Lily","Reeds"]:
					var data=group.get_instance_custom_data(i)
					var code_word=roundi(data.a)
					check(((code_word>>6) & (code_word&63)) == (code_word>>6) and data.r>0,
						"Breites Ufer setzt eine Wasserverbindung voraus")
					masks.append(code_word>>6)
		masks.sort()
		check(masks==[2,2,17,18],"Gemeinsame Ränder auch beim gedrehten Schilf "+str(masks))
	await key(KEY_ESCAPE)
	await enter_code("Garten2-C"+"S.S.S......."+"S.S."+"..".repeat(52))
	press("Apply")
	await process_frame
	check(batch_count("DeckJoint")==3,"Genau ein Einsatz je Dreieck in der Terrasse")
	await key(KEY_ESCAPE)
	await enter_code("Garten2-C"+"S.S.S......."+"..S."+"..".repeat(52))
	press("Apply")
	await process_frame
	check(batch_count("DeckJoint")==1,"Beim Öffnen der Terrasse lösen sich beide Anschlüsse am entfernten Feld")
	await key(KEY_Z,true)
	check(batch_count("DeckJoint")==3,"Nach Rücknahme wieder genau drei Ecken")
	await home()
	print("PASS ",checks," Prüfungen zu Bauten und Verbindungen")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
