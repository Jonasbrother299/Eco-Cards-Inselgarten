extends "res://tests/Playthrough.gd"

# Exercise the editor through input and button events. Verify actual files,
# including its recovery path. Never operate on a real player's saves.
const YEAR := "user://muehlenjahr.json"
const ONE := "user://inselgarten-1.txt"
const TWO := "user://inselgarten-2.txt"
const THREE := "user://inselgarten-3.txt"

func control(label):
	return current_scene.find_child(label, true, false)

func press(label):
	var button = control(label)
	check(button != null and button.is_visible_in_tree() and not button.disabled, "Knopf " + label)
	if button: button.pressed.emit()

func open_idea(number):
	var name_="Idea"+str(number)
	var button=control(name_)
	for i in 12:
		if button and button.is_visible_in_tree(): break
		press("NextIdeas")
	press(name_)

func write(file_name, contents):
	var file = FileAccess.open(file_name, FileAccess.WRITE)
	file.store_string(contents)
	file.close()

func design(slot = ONE):
	return FileAccess.get_file_as_string(slot)

func load_garden(id):
	press("GardenButton")
	press("Garden" + str(id))
	await scene_ready("Main")
	check(current_scene.has_node("GardenStudio") and not current_scene.has_node("UI")
		and not current_scene.has_node("FishController"), "Eigene Gartenoberfläche")
	check(control("Palette").visible, "Werkzeugleiste")

func point(q,r):
	var tile = current_scene.get_node("BoardManager/HexTile_"+str(q)+"_"+str(r))
	return root.get_camera_3d().unproject_position(tile.global_position+Vector3.UP*.1)

func button(where, down, shift=false, ctrl=false):
	var e = InputEventMouseButton.new()
	e.position=where
	e.pressed=down
	e.button_index=MOUSE_BUTTON_LEFT
	e.shift_pressed=shift
	e.ctrl_pressed=ctrl
	root.push_input(e,true)

func move(where):
	var e = InputEventMouseMotion.new()
	e.position=where
	e.shift_pressed=true
	e.button_mask=MOUSE_BUTTON_MASK_LEFT
	root.push_input(e,true)

func touch(q,r,ctrl=false):
	button(point(q,r),true,false,ctrl)
	button(point(q,r),false,false,ctrl)
	await process_frame

func home():
	await key(KEY_ESCAPE)
	press("Home")
	await scene_ready("MainMenu")

func enter_code(string):
	var box = control("Code")
	box.text=string
	box.text_changed.emit(string)
	await process_frame

func stroll():
	var overhead = root.get_camera_3d()
	var before = design()
	press("Walk")
	await process_frame
	var walker = root.get_camera_3d()
	check(walker!=overhead and control("Spaziergang").visible, "Spaziergang am Mühlsteg")
	var start = walker.position
	var down = InputEventKey.new()
	down.keycode=KEY_W
	down.pressed=true
	root.push_input(down,true)
	await create_timer(.33).timeout
	down.pressed=false
	root.push_input(down,true)
	check(walker.position.distance_to(start)>.29, "Vorwärtsgehen")
	await key(KEY_HOME)
	check(walker.position.distance_to(start)<.03, "Zurück zum Mühlsteg")
	await key(KEY_TAB)
	check(overhead==root.get_camera_3d() and control("Palette").visible, "Baukamera wiederherstellen")
	var motion = InputEventMouseMotion.new()
	motion.position=point(2,1)
	root.push_input(motion,true)
	await key(KEY_TAB)
	await process_frame
	check(control("Sit").is_visible_in_tree(),"Bank ist erreichbar")
	await key(KEY_E)
	await create_timer(.63).timeout
	check("Aufstehen" in control("Sit").text and root.get_camera_3d().position.y<1.35,"Hinsetzen")
	await key(KEY_P)
	var look = root.get_camera_3d().transform
	await key(KEY_LEFT)
	check(root.get_camera_3d().transform!=look and paused, "Bankperspektive für eine Postkarte ändern")
	await key(KEY_ESCAPE)
	await key(KEY_E)
	await create_timer(.64).timeout
	check(root.get_camera_3d().position.y>1.46, "Wieder aufstehen")
	await key(KEY_ESCAPE)
	check(before==design() and overhead==root.get_camera_3d(), "Spaziergang verändert keine Beete")

func terrain():
	var board = current_scene.get_node("BoardManager")
	var grass = []
	var grounded = true
	var rocks = []
	for tile in board.find_children("HexTile_*", "Node3D", false, false):
		for floor_model in tile.find_children("TileNew*", "MeshInstance3D", true, false):
			if floor_model.is_visible_in_tree() and floor_model.layers!=0 and not floor_model.layers & (1<<17):
				grounded = false
		var field = tile.find_child("MultiMeshInstance3D", true, false)
		if field and field.is_visible_in_tree(): grass.append(field)
		var rock = tile.get_node_or_null("Rock_Med_002")
		if rock and rock.is_visible_in_tree(): rocks.append(rock)
	var floors=board.find_children("Inselboden_*","MultiMeshInstance3D",false,false).filter(func(part):return part.is_visible_in_tree())
	check(grounded and not floors.is_empty() and floors.all(func(part):return part.layers & (1<<17)), "Schnee liegt auf jeder Bodenvariante")
	board.SetRenderGroupVisibility(true, false, true, true, true)
	check(not grass.is_empty() and grass.all(func(field): return field.is_visible_in_tree()),
			"Gras unabhängig vom Bodenmodell sichtbar")
	board.SetRenderGroupVisibility(true, true, true, true, true)
	check(not rocks.is_empty(), "Wiese mit Felsen")
	for rock in rocks:
		var axial = rock.get_parent().name.split("_")
		var q = int(axial[1])
		var r = int(axial[2])
		if abs(q)+abs(r) == 0 or max(abs(q), abs(r), abs(q+r)) > 3: continue
		await key(KEY_5)
		await touch(q,r)
		if rock.visible: continue
		await key(KEY_Z,true)
		check(rock.visible, "Fels nach Entfernen eines Weges wiederhergestellt")
		return
	check(false, "Kein freier Fels für Rücknahme")

func flat_plan():
	var before = design()
	press("PlanToggle")
	await process_frame
	var chart = control("GardenMap")
	check(chart.is_visible_in_tree() and root.disable_3d,"Gartenplan pausiert die 3D-Ansicht")
	await key(KEY_HOME)
	await key(KEY_5)
	press("UseTool")
	check(design().substr(9)==".".repeat(56)+"5...","Pos1 wählt das Feld am Steg")
	await key(KEY_UP)
	await key(KEY_ENTER)
	check(design().substr(9).ends_with("55..."),"Pfeiltasten folgen den Nachbarn im Plan")
	await key(KEY_L)
	await key(KEY_Z,true)
	await key(KEY_Z,true)
	var end = chart.FieldCenter(0,0)
	button(end,true)
	button(end,false)
	check(control("UseTool").disabled and design()==before, "Die Eiche ist auch im Plan geschützt")
	# Paint all beds in one stroke. Check that the canvas transform and the
	# axial hit test agree at every position, including the edges.
	var first = true
	for q in range(-4,5):
		for r in range(-4,5):
			if abs(q+r)>4 or (q==0 and r==0): continue
			end = chart.FieldCenter(q,r)
			if first:
				button(end,true,true)
				first=false
			else:
				move(end)
	check(design()==before,"Strich im Gartenplan bleibt bis zum Loslassen ein Entwurf")
	button(end,false,true)
	await process_frame
	check(design().substr(9)=="5".repeat(60),"Alle 60 Felder im Plan mit der Maus erreichbar")
	var camera = root.get_camera_3d()
	await key(KEY_TAB)
	check(not root.disable_3d and root.get_camera_3d()!=camera,"Vom Plan aus im neuen Garten spazieren")
	await key(KEY_TAB)
	check(root.disable_3d and chart.is_visible_in_tree(), "Rückkehr in den Gartenplan")
	await key(KEY_Z,true)
	check(design()==before, "Strich mit allen 60 Feldern auf einmal zurücknehmen")
	var click = InputEventMouseButton.new()
	click.button_index = MOUSE_BUTTON_RIGHT
	click.position = chart.FieldCenter(1,2)
	click.pressed = true
	root.push_input(click,true)
	click.pressed = false
	root.push_input(click,true)
	var hover = InputEventMouseMotion.new()
	hover.position = chart.FieldCenter(3,-1)
	root.push_input(hover,true)
	await key(KEY_7)
	press("UseTool")
	await key(KEY_R)
	check(design().count("H")==1,"Im Plan platzierte Bank drehen")
	await key(KEY_TAB)
	await process_frame
	check(control("Sit").is_visible_in_tree(),"Bank ist direkt erreichbar")
	await key(KEY_TAB)
	await key(KEY_0)
	button(chart.FieldCenter(1,2),true)
	button(chart.FieldCenter(1,2),false)
	check(design()==before,"Rechtsklick hält das gewählte Feld beim Wechsel zum Werkzeug fest")
	await key(KEY_Z,true)
	press("Menu")
	check(root.disable_3d and control("GardenMenu").visible, "Gartenmenü vom Plan aus öffnen")
	press("Idea1")
	press("VisitPlan")
	await process_frame
	check(not root.disable_3d and control("Spaziergang").visible, "Planbesuch aktiviert die Kamera")
	await key(KEY_ESCAPE)
	await key(KEY_ESCAPE)
	check(root.disable_3d and design().count("H")==1, "Besuch schließt wieder mit der eigenen Karte")
	press("FocusBed")
	await process_frame
	check(not root.disable_3d and not chart.is_visible_in_tree() and root.get_camera_3d()==camera,
			"Nahansicht holt das gewählte Feld in die Welt")
	await key(KEY_Z,true)
	await key(KEY_Z,true)
	check(design()==before, "Plan und Insel teilen den Verlauf")
	await key(KEY_HOME)
	await key(KEY_B)
	await key(KEY_ESCAPE)
	check(not root.disable_3d and not control("GardenMenu").visible, "Esc schließt zuerst den Plan")
	await create_timer(.61).timeout
	# Sample the cleared plot to reset the brush rotation for subsequent tests.
	await touch(1,2,true)
	await key(KEY_2)

func workshop():
	var empty = design()
	# Drop an ordinary, unrelated local PNG before ever opening the menu.
	var photo = ProjectSettings.globalize_path("res://assets/garden/Arbor.png")
	root.files_dropped.emit(PackedStringArray([photo]))
	await process_frame
	check(control("GardenPostcards").is_visible_in_tree() and design()==empty,
			"Externe PNG auch vor erstem Menübesuch prüfen und ablehnen")
	await key(KEY_ESCAPE)
	await key(KEY_ESCAPE)
	check(empty=="Garten1-8"+".".repeat(60),"Neuer Garten")
	await terrain()
	await flat_plan()
	for tool in range(1,10):
		await key(KEY_0+tool)
		await key(KEY_ENTER)
		check(design().substr(9).count(str(tool))==1,"Werkzeug "+str(tool))
	await key(KEY_0)
	await key(KEY_ENTER)
	check(design()==empty, "Spaten")
	await key(KEY_Z,true)
	check("9" in design(),"Letztes Objekt zurück")
	await key(KEY_Y,true)
	check(design()==empty, "Entfernen wiederholen")
	await key(KEY_2)
	await touch(0,0)
	check(design()==empty, "Eiche bleibt erhalten")
	await touch(0,3)
	check("2" in design(), "Feld per Kameraprojektion wählen")
	await key(KEY_DELETE)
	check(design()==empty, "Entf")
	await key(KEY_7)
	await touch(1,2)
	await key(KEY_R)
	check("H" in design(),"Bank am richtigen Ort drehen")
	await key(KEY_5)
	await touch(1,2,true)
	await touch(0,2)
	check(design().count("H")==2, "Pipette übernimmt die Drehung")
	await key(KEY_Z,true)
	await key(KEY_Z,true)
	await key(KEY_Z,true)
	check(design()==empty, "Einzelne Platzierungen zurück")
	await key(KEY_5)
	button(point(-2,2), true, true)
	move(point(-2,4))
	check(design()==empty, "Unfertiger Zug wird nicht gespeichert")
	await key(KEY_ESCAPE)
	button(point(-2,4), false, true)
	check(design()==empty and not control("GardenMenu").visible, "Strich abbrechen")
	button(point(-2,1),true,true)
	move(point(-2,3))
	button(point(-2,4),false,true)
	await process_frame
	var road = design()
	check(road.count("5")==4, "Durchgehender Weg trotz schneller Bewegung")
	var links = control("LinkInsel")
	var near = control("Link")
	var total = (links.multimesh.visible_instance_count if links else 0) + (near.multimesh.visible_instance_count if near else 0)
	check(total==3, "Jede Verbindung nur einmal zeichnen")
	await key(KEY_Z,true)
	check(design()==empty,"Pinselstrich ist ein Schritt")
	await key(KEY_Y,true)
	check(design()==road,"Pinselstrich wiederholen")
	await key(KEY_G)
	await key(KEY_F)
	await key(KEY_J)
	check(design().begins_with("Garten1-5"),"Sommerabend ohne Rad")
	await key(KEY_L)
	await key(KEY_P)
	check(paused and control("PostcardCamera") and not control("Palette").visible, "Freie Gartenaufnahme")
	check("Mit Bauplan" in control("Embed").text, "Gartenfoto enthält standardmäßig einen Entwurf")
	await key(KEY_G)
	check("Ohne Bauplan" in control("Embed").text, "Auf Wunsch nur die Pixel speichern")
	var view = design()
	await key(KEY_3)
	await key(KEY_ENTER)
	await key(KEY_TAB)
	check(design()==view and not control("Frame").visible,"Foto ohne Rahmen und ohne Gartenaktion")
	await key(KEY_ESCAPE)
	check(not paused and control("Palette").visible,"Kamera verlassen")
	await key(KEY_F1)
	check(control("GardenHelp").visible, "Hilfe")
	await key(KEY_ESCAPE)
	check(control("GardenMenu").visible, "Zurück zu Vorlagen")
	await enter_code("falscher Code")
	check(control("Apply").disabled and control("VisitPlan").disabled and design()==view,
			"Ungültiger Code ändert nichts")
	press("Postcards")
	check(control("GardenPostcards").visible and control("Earlier").disabled, "Leere Postkartenauswahl")
	press("BackToCodes")
	press("Idea1")
	check(design()==view, "Vorlage zunächst nur als Vorschau")
	var original_code = control("Code").text
	var backup = design(ONE+".bak")
	var previous_season = control("Season").text
	var overhead = root.get_camera_3d()
	press("VisitPlan")
	await process_frame
	check(root.get_camera_3d()!=overhead and "Zurück" in control("StopWalk").text, "Probespaziergang")
	check(not control("Sit").is_visible_in_tree() and not control("Palette").visible, "Besuch ohne Werkstatt oder Editor")
	await key(KEY_J)
	await key(KEY_F)
	await key(KEY_G)
	await key(KEY_E)
	check(not paused and design()==view and design(ONE+".bak")==backup, "Besuch bleibt unabhängig vom Speicherplatz")
	await key(KEY_P)
	check(paused and control("CameraButtons").visible,"Vorschau fotografieren")
	await key(KEY_ESCAPE)
	await key(KEY_ESCAPE)
	check(root.get_camera_3d()==overhead and control("GardenMenu").visible and control("Code").text==original_code,
			"Zurück zum unveränderten Vorschlag")
	check(control("Season").text==previous_season and design()==view, "Ursprünglichen Garten wiederherstellen")
	press("Apply")
	var roses = design()
	check(roses==original_code and roses!=view and "8" in roses.substr(9), "Ursprüngliche Vorlage mit Rosenbogen übernehmen")
	await key(KEY_Z,true)
	check(design()==view, "Besichtigung belegt keinen Schritt im Verlauf")
	await key(KEY_Y,true)
	check(design()==roses, "Nach Besichtigung wiederholen")
	await key(KEY_ESCAPE)
	press("Empty")
	press("Cancel")
	check(design()==roses,"Leeren abbrechen")
	press("Empty")
	press("Yes")
	check(design()==empty, "Leeren bestätigen")
	await key(KEY_Z,true)
	check(design()==roses,"Leeren rückgängig machen")
	return roses

func run():
	var temp := OS.get_environment("ECO_TEST_HOME")
	if temp.is_empty() or not OS.get_user_data_dir().begins_with(temp + "/") or \
			not DirAccess.get_files_at("user://").is_empty():
		push_error("Dieses Skript benötigt ein leeres Testprofil. Bitte tests/check.py verwenden.")
		quit(2)
		return

	check(DirAccess.copy_absolute(ProjectSettings.globalize_path("res://tests/moosgrund.json"),
			ProjectSettings.globalize_path(SLOT)) == OK, "Vorhandene Waldpartie")
	check(DirAccess.copy_absolute(ProjectSettings.globalize_path("res://tests/muehlenjahr.json"),
			ProjectSettings.globalize_path(YEAR)) == OK, "Vorhandenes Mühlenjahr")
	var original = FileAccess.get_sha256(SLOT)
	var mill = FileAccess.get_sha256(YEAR)
	check(change_scene_to_file("res://scenes/UI/MainMenu.tscn") == OK, "Hauptmenü laden")
	await scene_ready("MainMenu")
	await load_garden(1)
	var roses = await workshop()
	await stroll()
	await home()

	await load_garden(2)
	check(design(TWO)!=roses, "Neuer Platz unabhängig")
	await key(KEY_ESCAPE)
	await enter_code(roses)
	press("Apply")
	check(design(TWO)==roses and design()==roses, "Transfer per Code")
	await key(KEY_J)
	await home()
	write(TWO,"kaputt")
	await load_garden(2)
	check(design(TWO)==roses and design(TWO+".bak")==roses, "Sicherung laden und beschädigte Datei reparieren")
	await home()

	write(THREE,"kaputt")
	write(THREE+".bak","beschädigt")
	press("GardenButton")
	press("Garden3")
	press("CancelRepair")
	check(design(THREE)=="kaputt","Reparatur abbrechen")
	press("Garden3")
	press("Preserve")
	await scene_ready("Main")
	var found = []
	for file in DirAccess.get_files_at("user://"):
		if ".defekt-" in file: found.append(design("user://"+file))
	check("kaputt" in found and "beschädigt" in found and design(THREE).begins_with("Garten1-"),
			"Beide beschädigten Dateien unverändert sichern")
	await key(KEY_ESCAPE)
	await enter_code("Garten1-B"+"8".repeat(60))
	press("Apply")
	check(design(THREE).count("8")==60, "Dichter Wintergarten")
	await key(KEY_ESCAPE)
	await enter_code("Garten1-C"+"6".repeat(60))
	press("Apply")
	var lamps = current_scene.get_node("BoardManager/Gartenmöbel").find_children("*","OmniLight3D",false,false)
	check(lamps.size()<=5 and lamps.size()>0, "Auch mit 60 Laternen höchstens fünf Lichtquellen")
	await home()
	await load_garden(1)
	check(design()==roses and design(TWO)==roses, "Ersten Garten wieder aufnehmen")
	check(FileAccess.get_sha256(SLOT)==original and FileAccess.get_sha256(YEAR)==mill, "Partien bleiben erhalten")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
	print("PASS ",checks," Inselgarten-Spielprüfungen")
