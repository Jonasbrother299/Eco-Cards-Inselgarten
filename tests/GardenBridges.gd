extends "res://tests/GardenCatalogue.gd"

func batches():
	var counts={}
	for batch in current_scene.get_node("BoardManager/Gartenmöbel").get_children():
		if not batch is MultiMeshInstance3D or not batch.visible:continue
		var kind=str(batch.name).trim_suffix("Insel")
		if not kind.begins_with("Span") and kind!="Pier":continue
		var mm=batch.multimesh
		counts[kind]=counts.get(kind,0)+mm.visible_instance_count
		if DisplayServer.get_name()=="headless":continue
		for i in mm.visible_instance_count:
			var pose=mm.get_instance_transform(i)
			var radial=pose.origin
			radial.y=0
			check(pose.basis.z.dot(radial.normalized())>.999 and roundi(mm.get_instance_custom_data(i).b)==11,
				"Die Brücke übernimmt Ausrichtung und Anstrich")
			if kind.begins_with("Span"):
				var bounds=mm.mesh.get_aabb()
				check(absf(radial.length()*1.25+1.085-bounds.end.z)<.151,"Passender Abstand zum Gegenüber")
	check(counts=={"Pier":1,"SpanCorner":2,"SpanSide":1,"SpanFlat":1},"Drei Längen und ein Steg "+str(counts))

func mirror_lamps():
	var halo=control("Lampenschein")
	await key(KEY_V)
	await key(KEY_F)
	var mm=halo.multimesh
	check(halo.visible and mm.visible_instance_count==18,"Spiegelbild für acht Brückenlaternen und ein Steglicht im selben Puffer")
	if DisplayServer.get_name()!="headless":
		var level=current_scene.get_node("StylizedWater").global_position.y
		var lights=[]
		var reflections=[]
		for i in mm.visible_instance_count:
			var at=(halo.global_transform*mm.get_instance_transform(i)).origin
			if at.y>=level:lights.append(at)
			else:reflections.append(at)
		for p in lights:
			var expected=Vector3(p.x,2.*level-p.y,p.z)
			check(reflections.any(func(q):return q.is_equal_approx(expected)),"Licht genau am Fluss gespiegelt")
		check(absf(halo.material_override.get_shader_parameter("river")-level)<.0001,
			"Shader und Fluss teilen sich die Höhe")
	await key(KEY_F)
	check(not halo.visible,"Bei Tag keine Laternenreflexe")
	await key(KEY_V)

func walk_to_bank():
	var camera=root.get_camera_3d()
	camera.set_process(false)
	var spawn=camera.position
	var distance=Vector2(spawn.x,spawn.z).length()-.544
	var w=InputEventKey.new()
	w.keycode=KEY_W
	w.pressed=true
	root.push_input(w,true)
	for j in 136:camera.call("_Process",1./24)
	w.pressed=false
	root.push_input(w,true)
	for j in 14:camera.call("_Process",1./24)
	await process_frame
	var p=camera.position
	check(absf(Vector2(p.x,p.z).length()-distance*2.25)<.216 and p.y>1.993 and p.y<2.187,
		"Über die gesamte Klappbrücke bis zum Waldufer "+str(p))
	if p.length()<16:return
	check("Hinsetzen" in control("Sit").text and control("Sit").is_visible_in_tree(),"Bank am Ende der Brücke")
	await key(KEY_E)
	for j in 14:camera.call("_Process",1./24)
	await process_frame
	check(-camera.basis.z.dot(p.normalized())<-.945 and camera.position.y>1.8 and camera.position.y<1.959,
		"Ausblick auf die Insel vom anderen Ufer")
	await key(KEY_E)
	for j in 14:camera.call("_Process",1./24)
	check(camera.position.distance_to(p)<.001,"Aufstehen an derselben Stelle")
	camera.set_process(true)

func pass_through():
	var board=current_scene.get_node("BoardManager")
	var plants=board.get_node_or_null("Ufergarten")
	if plants!=null:
		var tags=plants.mesh.surface_get_arrays(0)
		var channels=plants.mesh.surface_get_material(0).get_shader_parameter("crossings")
		check(tags[Mesh.ARRAY_TEX_UV]!=null and channels!=null and int(channels)!=0,
			"Zweite Maske für die breiteren Brückenpfeiler")
	await key(KEY_B)
	press("Tray6")
	await key(KEY_7)
	await tap(-3,4)
	var code=design()
	await key(KEY_TAB)
	await key(KEY_E)
	var boat=board.get_node_or_null("Gartenmöbel/Ausfahrt")
	check(boat!=null and boat.visible,"Ablegen zwischen den Brücken")
	if not boat:return
	var time=control("BoatTime")
	var camera=root.get_camera_3d()
	var target=board.get_node("HexTile_-4_1").position
	target.y=0
	target=target.normalized()*14.038
	var best=100.
	var passage=.0
	var high=.0
	var previous=camera.global_position
	var gap=0.
	var shader=boat.material_override
	for i in 241:
		time.value=i/480.
		var p=boat.position
		var point=Vector2(p.x,p.z)
		var dist=point.distance_to(Vector2(target.x,target.z))
		if dist<best:
			passage=time.value
			best=dist
			high=camera.position.y
		if i>1:gap=maxf(gap,previous.distance_to(camera.global_position))
		previous=camera.global_position
	print("TEST Durchfahrt bei ",passage," Abstand ",best," Blickhöhe ",high," größte Bewegung ",gap)
	check(best<.31 and high>3.64 and gap<1.713,"Kamera gleitet über die offenen Klappen")
	time.value=passage
	var sight=camera.transform
	var p=boat.global_position
	check(shader.get_shader_parameter("ferry")==Vector2(p.x,p.z),"Klappen und Kamera an derselben Stelle der Fahrt")
	await key(KEY_2)
	check(camera.position.y<.81 and camera.position.distance_to(target)<1.041,"Freie Sicht vom Boot aus")
	await key(KEY_1)
	time.value=.1
	time.value=passage
	check(camera.transform.is_equal_approx(sight),"Zeitregler findet die Durchfahrt wieder")
	await key(KEY_O)
	check(shader.get_shader_parameter("ferry")==Vector2.ZERO,"Im Flug sind alle Brücken geschlossen")
	await key(KEY_ESCAPE)
	await process_frame
	check(boat.visible and camera.transform.is_equal_approx(sight) and shader.get_shader_parameter("ferry")==Vector2(p.x,p.z),
		"Weiter auf dem Wasser mit hochgeklappten Flügeln")
	await key(KEY_E)
	check(shader.get_shader_parameter("ferry")==Vector2.ZERO and design()==code,"Schließen beim Anlegen ohne neue Speicherung")
	await key(KEY_TAB)
	await key(KEY_B)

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
	press("Tray6")
	await key(KEY_5)
	await key(KEY_C)
	press("Swatch3")
	await tap(-4,0)
	var pier=design()
	check(pier.begins_with("Garten2-8xO"),"Steg mit Anstrich")
	await key(KEY_R)
	var bridge=design()
	check(bridge.begins_with("Garten2-8xP"),"R verlängert den Steg zur Klappbrücke in Salbeigrün")
	if bridge==pier:return
	check("Steg" in control("Rotate").text,"R kann die Brücke wieder verkürzen")
	press("Rotate")
	check(design()==pier and "Brücke" in control("Rotate").text,"Gleicher Steg nach dem Zurückbauen")
	await key(KEY_Z,true)
	check(design()==bridge,"Abbau zurücknehmen")
	await tap(-4,0,true)
	for cell in [Vector2i(-2,-2), Vector2i(4,-2), Vector2i(4,-3), Vector2i(4,-4),Vector2i(0,1)]:
		await tap(cell.x,cell.y)
		check(design()==bridge and control("UseTool").disabled,"Freier Fluss oder kein Land bei "+str(cell))
	await tap(-4,1)
	await tap(-4,2)
	check(design().begins_with("Garten2-8xPxPxP"),"Pipette übernimmt die Brücke für alle drei Uferlängen")
	await key(KEY_I)
	check(control("IndexName").text=="Klappbrücke","Auswahl im Katalog")
	await find("klappbruecke")
	check(control("IndexName").text=="Klappbrücke","Klappbrücke einzeln im Katalog")
	await key(KEY_7,true)
	await find("Steg")
	check(control("IndexName").text=="Steg","Normaler Steg kann separat gewählt werden")
	await key(KEY_ENTER)
	await tap(-4,3)
	check(design().substr(15,2)=="xO","Steg ohne Durchgang")
	await key(KEY_7,true)
	await tap(-4,4)
	check(design().substr(17,2)=="xP","Schnellplatz mit der Brückenvariante")
	var design1=design()
	await key(KEY_B)
	await home()
	await load_garden(1)
	check(design()==design1,"Brücken mit normalem Steg nach dem Laden")
	batches()
	await mirror_lamps()
	await key(KEY_B)
	for r in 3:
		await tap(-4,r,true)
		await key(KEY_TAB)
		await walk_to_bank()
		await key(KEY_TAB)
	await key(KEY_B)
	check(design()==design1,"Hinsetzen und Aufstehen ändern den Entwurf nicht")
	await pass_through()
	await home()
	print("PASS ",checks," Prüfungen zu Klappbrücken")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
