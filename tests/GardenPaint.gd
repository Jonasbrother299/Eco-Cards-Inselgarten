extends "res://tests/GardenAtelier.gd"

func check_controls(button):
	var panel=button.get_theme_stylebox("normal")
	check(panel is StyleBoxFlat and panel.corner_detail<=5 and panel.anti_aliasing and
		panel.corner_radius_top_left==14,"Runde Schalter mit wenigen Segmenten und Kantenglättung")
	var quiet=control("Tray1")
	check(quiet.get_theme_stylebox("normal") is StyleBoxEmpty and
		quiet.get_theme_stylebox("hover") is StyleBoxFlat,"Inaktive Beschriftungen zeichnen erst bei Berührung einen Rahmen")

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
	check_controls(control("ToolBench"))
	var old=design()
	check(control("Colours")!=null,"Farbkasten in der Werkzeugleiste")
	if control("Colours")==null:return
	await key(KEY_7)
	var tray=control("ToolBench").find_children("*","TextureRect",true,false)[0].texture
	await key(KEY_C)
	var card_art=control("Swatch6").find_children("*","TextureRect",true,false)[0].texture
	check(tray is AtlasTexture and card_art is AtlasTexture and card_art.atlas==tray.atlas,
			"Werkzeuge und Farben teilen sich eine Textur")
	if DisplayServer.get_name()!="headless":
		var cpu=RenderingServer.get_video_adapter_type()==RenderingDevice.DEVICE_TYPE_CPU
		var art=tray.atlas.get_image()
		print("TEST Vorschaubilder CPU=",cpu," Format ",art.get_format()," Bytes ",art.get_data_size())
		check(art.has_mipmaps() and (not cpu or not art.is_compressed()),
			"Die Softwaredarstellung muss die Farbkarten nicht bei jedem Bild entpacken")
	check(control("Swatch6").is_visible_in_tree() and design()==old,"Sieben Vorschauen ändern den Garten noch nicht")
	await key(KEY_ESCAPE)
	check(not control("Swatch6").is_visible_in_tree() and control("Palette").visible,"Esc schließt nur den Farbkasten")
	await key(KEY_B)
	press("Colours")
	check(not control("ToolBench").is_visible_in_tree() and control("MoveBed").is_visible_in_tree(),
			"Farbkasten belegt nur den Platz der Werkzeuge")
	var box=control("Farbkasten")
	var bounds=box.get_global_transform_with_canvas()*Rect2(Vector2.ZERO,box.size)
	var map=control("GardenMap")
	for pos in [[0,4],[-4,4],[4,0]]:
		check(not bounds.has_point(map.FieldCenter(pos[0],pos[1])),"Ufer vor dem Farbkasten sichtbar")
	await tap(-4,1)
	check(design()==old and not box.visible,"Klick neben den Farbkasten setzt nichts")
	await key(KEY_C)
	var card=control("Swatch1")
	var pos=card.get_global_transform_with_canvas()*(card.size*.5)
	button(pos,true)
	button(pos,false)
	await process_frame
	check(not box.visible and control("ToolBench").is_visible_in_tree(),"Ein Mausklick übernimmt die Farbe")

	await tap(-4,0)
	var seat="Garten2-878"+".".repeat(118)
	check(design()==seat,"Bank mit rotem Anstrich")
	await key(KEY_R)
	check(design().begins_with("Garten2-879"),"Drehung behält den Anstrich")
	await key(KEY_C)
	await key(KEY_6)
	check(design().begins_with("Garten2-879"),"Farbauswahl ist nur für den Pinsel")
	check(control("UseTool").text.begins_with("Färben"),"Farbwechsel auf derselben Bank anbieten")
	await key(KEY_R)
	check(design().begins_with("Garten2-87A"),"Nur drehen, ohne dabei den Anstrich zu wechseln")
	await key(KEY_Z,true)
	await tap(-4,0,true)
	await key(KEY_C)
	await key(KEY_LEFT)
	await key(KEY_LEFT)
	await key(KEY_ENTER)
	check(control("Colours").text.begins_with("Creme"),"Farben mit den Pfeiltasten auswählen")
	await key(KEY_C)
	await key(KEY_6)

	await tap(-4,1)
	check(design().begins_with("Garten2-8797f"),"Zweite Bank in Flieder")
	await key(KEY_E)
	await key(KEY_5)
	await key(KEY_C)
	await key(KEY_3)
	await tap(-4,2)
	check(design().begins_with("Garten2-8797fEG"),"Blütenfarbe über die Tastatur")
	await tap(-4,0,true)
	await tap(-4,3)
	check(design().begins_with("Garten2-8797fEG79"),"Pipette übernimmt die Farbe und den Winkel")
	await key(KEY_1)
	check(control("Colours").disabled,"Moos behält das eigene Grün")
	await key(KEY_C)
	check(not control("Swatch0").is_visible_in_tree(),"Nicht färbbare Pflanzen behalten das Werkzeug")
	await key(KEY_E)
	await key(KEY_5)
	await tap(-4,4)
	check(design().begins_with("Garten2-8797fEG79EG"),"Die Tulpe merkt sich ihre Farbe")
	await key(KEY_Z,true)
	await key(KEY_B)
	var final=design()
	await home()
	await load_garden(1)
	check_controls(control("ToolBench"))
	check(design()==final,"Farbige Variante unverändert laden")
	var seats=0
	var colors=[]
	for node in current_scene.get_node("BoardManager/Gartenmöbel").get_children():
		if not node is MultiMeshInstance3D or not node.visible:continue
		if node.name not in ["Bench","BenchInsel"]:continue
		var m=node.multimesh
		seats+=m.visible_instance_count
		if DisplayServer.get_name()!="headless":
			for i in m.visible_instance_count:colors.append(roundi(m.get_instance_custom_data(i).b))
	check(seats==3,"Drei Bänke teilen ihre Modelle")
	colors.sort()
	if DisplayServer.get_name()!="headless":check(colors==[9,9,13],"Anstriche in den Instanzdaten "+str(colors))
	await home()
	print("PASS ",checks," Prüfungen zu Blütenfarben und Anstrichen")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
