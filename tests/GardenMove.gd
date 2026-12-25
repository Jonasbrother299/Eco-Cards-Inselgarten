extends "res://tests/GardenPlaythrough.gd"

func pair(data,q,r):
	var i=0
	for x in range(-4,5):
		for z in range(-4,5):
			if abs(x+z)>4 or (x==0 and z==0):continue
			if x==q and z==r:return data.substr(9+2*i,2)
			i+=1
	return ""

func drag(where,down):
	var e=InputEventMouseButton.new()
	e.alt_pressed=true
	e.pressed=down
	e.position=where
	e.button_index=MOUSE_BUTTON_LEFT
	root.push_input(e,true)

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
	var sheet=control("GardenMap")
	var first=sheet.FieldCenter(1,1)
	var next=sheet.FieldCenter(1,2)
	press("Tray3")
	press("ToolSwing")
	button(first,true)
	button(first,false)
	await key(KEY_R)
	var single=design()
	check(pair(single,1,1).ends_with("1"),"Ausrichtung der Schaukel")
	await key(KEY_M)
	check(control("MoveBed") and "Esc" in control("MoveBed").text,"Versetzen beginnt mit M")
	if not control("MoveBed"):return
	await key(KEY_DOWN)
	check("Versetzen" in control("UseTool").text and design()==single,"Auswahl ist keine Änderung")
	await key(KEY_ENTER)
	var shifted=design()
	check(pair(shifted,1,1)==".." and pair(shifted,1,2)==pair(single,1,1),"Im Plan per Tastatur umpflanzen")
	await key(KEY_Z,true)
	check(design()==single,"Versetzen in einem Schritt rückgängig")
	press("Tray4")
	press("ToolJet")
	button(next,true)
	button(next,false)
	await process_frame
	var both=design()
	press("MoveBed")
	await key(KEY_UP)
	check("Tauschen" in control("UseTool").text,"Besetztes Zielfeld vorher erkennen")
	press("UseTool")
	await process_frame
	var swapped=design()
	check(pair(swapped,1,1)==pair(both,1,2) and pair(swapped,1,2)==pair(both,1,1),"Beide Winkel und beide Objekte behalten")
	await key(KEY_Z,true)
	check(design()==both,"Tausch gemeinsam rückgängig")
	await key(KEY_M)
	await key(KEY_ESCAPE)
	check(design()==both and sheet.is_visible_in_tree() and root.disable_3d,"Abbrechen bleibt im Plan")
	drag(first,true)
	move(next)
	drag(sheet.FieldCenter(0,0),false)
	await process_frame
	check(design()==both,"Kein Versetzen auf die Eiche")
	await key(KEY_B)
	await process_frame
	await key(KEY_X)
	drag(point(1,1),true)
	move(point(1,2))
	check(design()==both,"Keine Zwischenspeicherung beim Ziehen")
	drag(point(1,2),false)
	await process_frame
	check(design()==swapped,"In 3D mit Alt ziehen, auch mit aktivem Spiegelpinsel ein einzelnes Paar tauschen")
	drag(point(1,1),true)
	root.propagate_notification(Node.NOTIFICATION_APPLICATION_FOCUS_OUT)
	drag(point(2,1),false)
	await process_frame
	check(design()==swapped,"Fokusverlust bricht den Tausch ab")
	await home()
	print("PASS ",checks," Prüfungen zum Versetzen")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
