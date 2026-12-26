extends "res://tests/GardenAtelier.gd"

func find(what):
	var box=control("IndexSearch")
	box.text=what
	box.text_changed.emit(what)
	await process_frame

func pointer(id,which=MOUSE_BUTTON_LEFT,double=false):
	var target=control(id)
	var pos=target.get_global_transform()*(target.size*.5)
	for state in [true,false]:
		var click=InputEventMouseButton.new()
		click.position=pos
		click.global_position=pos
		click.pressed=state
		click.button_index=which
		click.double_click=double and state
		root.push_input(click,true)
	await process_frame

func preview():
	var camera=control("Drehteller").get_camera_3d()
	var pos=control("Exhibit").get_global_rect().get_center()
	var before=camera.size
	await pointer("Exhibit",MOUSE_BUTTON_WHEEL_UP)
	check(camera.size<before*.96,"Ansicht vergrößern")
	var start=camera.transform.basis
	button(pos,true)
	var drag=InputEventMouseMotion.new()
	drag.relative=Vector2(70,-24)
	drag.position=pos+drag.relative
	drag.button_mask=MOUSE_BUTTON_MASK_LEFT
	root.push_input(drag,true)
	button(drag.position,false)
	check(camera.transform.basis.z.distance_to(start.z)>.3,"Objekt drehen ohne den Bauwinkel zu ändern")
	await pointer("Exhibit",MOUSE_BUTTON_LEFT,true)
	await key(KEY_F,true)
	check(control("IndexSearch").has_focus(),"Mit Strg+F wieder tippen")

func models():
	var view=control("Drehteller")
	check(view!=null and view.own_world_3d,"Die Vorschau benötigt keine zweite Insel")
	var seen={}
	await find("")
	for i in 91:
		if i>0 and i%15==0:press("IndexNext")
		press("IndexTile"+str(i%15))
		var title=control("IndexName").text
		check(not seen.has(title),"Jedes Modell einmal • "+title)
		seen[title]=true
		check(control("IndexSelect").size.x>0,"Wählbar • "+title)
		if i==1:
			var lilies=view.find_children("*","MultiMeshInstance3D",true,false)
			check(lilies.size()==1 and lilies[0].multimesh.instance_count>1,"Ein ganzer Strauß für die Spinnenlilie")
		if DisplayServer.get_name()!="headless":
			await process_frame
			await RenderingServer.frame_post_draw
			var rect=view.get_texture().get_image().get_used_rect()
			check(rect.size.x>80 and rect.size.y>80 and Rect2i(Vector2i.ONE,view.size-Vector2i(2,2)).encloses(rect),
				"Modell groß und vollständig im Bild • "+title+" "+str(rect))
	check(seen.size()==91,"Jede Seite besucht")
	for page in 6:await key(KEY_PAGEUP)
	await key(KEY_RIGHT)
	check(control("IndexName").text=="Blume","Pfeiltasten nach dem Blättern")
	await key(KEY_DOWN)
	check(control("IndexName").text=="Bank","Eine Zeile weiter")
	await key(KEY_PAGEDOWN)
	check(control("IndexName").text=="Hortensie","Seitenwechsel in der Suche")
	await key(KEY_PAGEUP)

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
	var before=design()
	check(control("Catalogue")!=null,"Das Regal öffnet den Katalog")
	if not control("Catalogue"):return
	press("Catalogue")
	await process_frame
	check(control("IndexSearch").has_focus() and root.disable_3d and "91" in control("IndexFound").text,
		"Suche bereit, die große Insel ruht")
	await models()
	await key(KEY_J)
	await key(KEY_F)
	await key(KEY_B)
	check(design()==before and control("IndexSearch").is_visible_in_tree(),"Suchbegriffe lösen keine Gartenaktionen aus")
	await find("muehle")
	check(control("IndexName").text=="Windmühle","Suche versteht auch ue")
	await find("xyzzy")
	check(control("IndexSelect").disabled and not control("IndexTile0").is_visible_in_tree(),"Leere Trefferliste")
	await key(KEY_ENTER)
	check(control("IndexSearch").is_visible_in_tree(),"Keinen alten Treffer übernehmen")
	await find("")
	press("IndexRims")
	check("9" in control("IndexFound").text and "Sternmiere"==control("IndexName").text,"Nur Beetränder")
	press("IndexAll")
	press("IndexNext")
	check(not control("IndexPrevious").disabled,"Im Katalog blättern")
	press("IndexPrevious")
	await pointer("IndexTile0",MOUSE_BUTTON_WHEEL_DOWN)
	check(control("IndexName").text=="Hortensie","Mit Mausrad durch die Treffer blättern")
	await pointer("IndexTile0",MOUSE_BUTTON_WHEEL_UP)
	check(control("IndexName").text=="Moos","Zum Anfang zurück")
	await find("bank")
	check(control("IndexName").text=="Bank","Ein exakter Treffer steht oben")
	press("IndexDye4")
	press("IndexTurn")
	check("60" in control("IndexTurn").text,"Winkel vor dem Bauen wählen")
	press("IndexTile0")
	check("60" in control("IndexTurn").text,"Noch ein Klick erhält Farbe und Winkel")
	await preview()
	press("IndexPin4")
	check("Bank" in control("IndexPin4").tooltip_text and "Lagune" in control("IndexPin4").tooltip_text,
		"Den vierten Platz mit der eingefärbten Bank belegen")
	await find("apfel")
	var help=control("Gartenkatalog").find_children("*","Label",true,false)
	check(help.any(func(item):return "Strg+1" in item.text and "Rechtsklick" in item.text),
		"Bei einem anderen Treffer die Schnellwahl erklären")
	await key(KEY_ESCAPE)
	check(not root.disable_3d and design()==before and control("Palette").visible,"Zurück ohne Werkzeugwechsel")
	await key(KEY_B)
	await key(KEY_4,true)
	await tap(-4,0)
	check(design().begins_with("Garten2-87X"),"Schnellwahl übernimmt Farbe und Winkel")
	await key(KEY_I)
	press("IndexUsed")
	check("1" in control("IndexFound").text and control("IndexName").text=="Bank","Alle tatsächlich verbauten Arten zeigen")
	press("IndexAll")
	await find("krokus")
	await key(KEY_2,true)
	check("Krokus" in control("IndexPin2").tooltip_text,"Rand mit Tastatur merken")
	await key(KEY_ENTER)
	check(control("GardenMap").is_visible_in_tree() and root.disable_3d and control("ToolRimCrocus")!=null,
		"Mit Enter aus dem Katalog zurück in den Plan")
	await tap(-4,0)
	before=design()
	check(before.begins_with("Garten3-87X3"),"Beide Ebenen am selben Ort")
	await key(KEY_B)
	await home()
	await load_garden(2)
	await key(KEY_B)
	await key(KEY_4,true)
	await tap(-4,0)
	await key(KEY_2,true)
	await tap(-4,0)
	check(design(TWO)==before,"Schnellplätze auch im zweiten Entwurf verfügbar")
	await key(KEY_I)
	await find("Schwertlilie")
	press("IndexSelect")
	await tap(-4,1)
	check(design(TWO).substr(12,3)=="t..","Mit der Schwertlilie direkt weiterbauen")
	await key(KEY_I)
	await pointer("IndexPin2",MOUSE_BUTTON_RIGHT)
	check("Krokus" not in control("IndexPin2").tooltip_text,"Rechtsklick gibt einen Platz frei")
	await key(KEY_F,true)
	await find("Bank")
	await pointer("IndexDye2")
	await pointer("IndexTurn")
	await pointer("IndexTile0",MOUSE_BUTTON_LEFT,true)
	check(not control("Gartenkatalog").visible and control("ToolBench")!=null,"Doppelklick übernimmt die Bank")
	await tap(-4,1)
	check(design(TWO).substr(12,2)=="7I","Auch der Doppelklick erhält Farbe und Winkel")
	await key(KEY_B)
	check(not root.disable_3d and design()==before,"Die erste Insel blieb unangetastet")
	await home()
	print("PASS ",checks," Prüfungen zu Katalog und Schnellplätzen")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
