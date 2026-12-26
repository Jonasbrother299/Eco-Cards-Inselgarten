extends "res://tests/GardenAtelier.gd"

const Models=preload("res://tests/GardenAssets.gd")
func segments():
	var count=0
	var renderers=0
	for part in current_scene.get_node("BoardManager/Gartenmöbel").get_children():
		if not part is MultiMeshInstance3D or not part.visible or not part.name.begins_with("Rim"):continue
		renderers+=1
		var mm=part.multimesh
		check(mm.visible_instance_count>0,"Keine leere Randgruppe am Ufer")
		count+=mm.visible_instance_count
		if DisplayServer.get_name()=="headless":continue
		for i in mm.visible_instance_count:
			var at=mm.get_instance_transform(i)
			check(at.is_finite() and at.origin.y>.086 and at.origin.y<.136,"Einfassung auf dem Gras")
	check(renderers<=18,"Höchstens zwei Gruppen pro Randart")
	return count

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
	var old=design()
	check(control("Tray7")!=null,"Ränder im Werkzeugkasten")
	if control("Tray7")==null:return
	await key(KEY_B)
	await key(KEY_7)
	await key(KEY_C)
	press("Swatch5")
	await tap(-4,0)
	await key(KEY_R)
	var seat=design()
	check(seat.begins_with("Garten2-87f"),"Farbige gedrehte Bank als Mitte")
	await key(KEY_U)
	for i in 9:
		check(control("Tool"+Models.RIMS[i])!=null,"Rand "+Models.RIMS[i])
		await key(KEY_1+i)
		await tap(-4,0)
		check(design().length()==189 and design().begins_with("Garten3-87f"+str(i+1)),
			"Zweite Ebene, Bank bleibt erhalten "+str(i+1))
	check(control("Colours").disabled and control("Rotate").disabled,
		"Keine irreführenden Aktionen für eine umlaufende Einfassung")
	await key(KEY_0)
	await tap(-4,0)
	check(design()==seat,"Nur Rand entfernt, wieder derselbe kurze Code")
	await key(KEY_Z,true)
	await key(KEY_3)
	await tap(-4,0,true)
	await tap(-4,1)
	check(design().begins_with("Garten3-87f9..9"),"Pipette wählt nur das Windlicht aus der Randebene")
	await key(KEY_U)
	check(control("ToolBench")!=null and not control("Rotate").disabled,"Zurück zum letzten Werkzeug")
	await tap(-4,0)
	await key(KEY_DELETE)
	check(design().begins_with("Garten3-8..9..9"),"Nur Mitte entfernt, Windlicht bleibt")
	await key(KEY_Z,true)
	var merged=design()
	await key(KEY_B)
	check(segments()==10,"Zwei gleiche Beete teilen einen Außenring aus zehn Teilen")
	await key(KEY_B)
	press("Tray7")
	press("ToolRimStar")
	var plan=control("GardenMap")
	button(plan.FieldCenter(-4,0),true,true)
	move(plan.FieldCenter(-4,4))
	button(plan.FieldCenter(-4,4),false,true)
	await process_frame
	check(design().begins_with("Garten3-87f2"+"..2".repeat(4)),"Schneller Pinselstrich über fünf Felder")
	await key(KEY_Z,true)
	check(design()==merged,"Ganzer Rand in einem Schritt rückgängig")
	await key(KEY_B)
	await key(KEY_ESCAPE)
	var row="Garten3-C"+"..7".repeat(60)
	await enter_code(row)
	press("Apply")
	await process_frame
	check(design()==row and segments()==60,"Ein gemeinsamer Flechtzaun entlang des Flusses und um die Eiche")
	await key(KEY_ESCAPE)
	var mix="Garten3-C"
	for i in 60:
		mix+=".."+str(i%9+1)
	await enter_code(mix)
	press("Apply")
	await process_frame
	check(design()==mix and segments()>200,"Gemischte Umrandungen ohne überzählige Zeichenaufrufe")
	await home()
	await load_garden(1)
	check(design()==mix and segments()>200,"Beetränder sind nach dem Neustart da")
	await key(KEY_B)
	await key(KEY_U)
	await key(KEY_X)
	await key(KEY_1)
	await tap(0,0)
	check(design()==mix,"Die alte Eiche bleibt unberührt")
	await key(KEY_B)
	await home()
	check(not FileAccess.file_exists(YEAR) and not FileAccess.file_exists(SLOT),"Garten bleibt unabhängig")
	print("PASS ",checks," Prüfungen zu blühenden Beeträndern und Baukanten")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
