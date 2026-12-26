extends "res://tests/GardenGroups.gd"

const HOUSE="Garten3-8..................Q.2kX2...K.7z........E.2...R.7............Z3.............f2................a..e..u...........E8.b..c.4i..d.....J..............p1.............re.lK9.........x....."

func triple(data,q,r):
	var i=0
	for x in range(-4,5):
		for z in range(-4,5):
			if abs(x+z)>4 or (x==0 and z==0):continue
			if x==q and z==r:return data.substr(9+3*i,3)
			i+=1
	return ""

func fly_to(q,r):
	var e=InputEventMouseMotion.new()
	e.position=control("GardenMap").FieldCenter(q,r)
	root.push_input(e,true)
	await process_frame

func planks():
	var n=0
	for model in current_scene.get_node("BoardManager/Gartenmöbel").get_children():
		if model is MultiMeshInstance3D and model.visible and model.name in ["DeckLink","DeckLinkInsel"]:
			n+=model.multimesh.visible_instance_count
	return n

func run():
	var temp := OS.get_environment("ECO_TEST_HOME")
	if temp.is_empty() or not OS.get_user_data_dir().begins_with(temp+"/") or \
			not DirAccess.get_files_at("user://").is_empty():
		push_error("Nur in leerem Testprofil starten")
		quit(2)
		return
	write(ONE,HOUSE)
	check(change_scene_to_file("res://scenes/UI/MainMenu.tscn")==OK,"Menü laden")
	await scene_ready("MainMenu")
	await load_garden(1)
	await key(KEY_B)
	check(control("RouteMode")!=null,"Wegeplaner im Plan")
	if not control("RouteMode"):return
	press("RouteMode")
	await process_frame
	var sheet=control("GardenRoutes")
	check(root.disable_3d and sheet.is_visible_in_tree() and not control("Motion").is_visible_in_tree(),
		"Planer legt das 3D-Bild schlafen und übernimmt die Eingaben")
	await key(KEY_2)
	await key(KEY_C)
	press("RouteRim3")
	await choose(-3,1)
	await fly_to(3,1)
	check("Brücke" in control("RouteInfo").text and control("RouteBuild").disabled,
		"Vorschau durch Zeigen baut nichts und wartet aufs Ziel")
	await choose(3,1)
	check(not control("RouteBuild").disabled and design()==HOUSE,"Zweiter Klick steckt die Strecke ab")
	press("RouteCrossings")
	check("Brücke" not in control("RouteInfo").text and design()==HOUSE,"Nur nach Wunsch über den Bach")
	await key(KEY_SPACE)
	await fly_to(-4,0)
	check("Brücke" in control("RouteInfo").text,"Beim Wechseln zum Knopf bleibt das Ziel fixiert")
	await key(KEY_ENTER)
	var after=design()
	check(triple(after,-2,1)=="S83" and triple(after,0,1)=="S83" and triple(after,2,1)=="S83",
		"Holzweg in Mohn mit Krokussen von Tür zu Tür")
	check(triple(after,1,1)=="g94" and triple(after,3,1)==triple(HOUSE,3,1),
		"Bachbrücke richtig ausgerichtet, altes Federgras und Marktstand bewahrt")
	check(control("RouteBuild").disabled,"Kein doppelter Bau")
	await key(KEY_Z,true)
	check(design()==HOUSE,"Die ganze Strecke auf einmal zurücknehmen")
	press("RouteRedo")
	check(design()==after,"Den gesamten Weg erneut bauen")
	await key(KEY_ESCAPE)
	check(not sheet.is_visible_in_tree() and control("Motion").is_visible_in_tree() and root.disable_3d,
		"Zurück auf dem Plan")
	await key(KEY_B)
	await key(KEY_W)
	check(root.disable_3d and sheet.is_visible_in_tree(),"Wegeplaner direkt aus dem Garten öffnen")
	press("RouteMaterial7")
	await choose(-4,0)
	await choose(-4,2)
	press("RouteExtend")
	await choose(-2,3)
	check("3 Punkte" in control("RouteCount").text,"Lichterkette über Eck")
	await key(KEY_BACKSPACE)
	check("2 Punkte" in control("RouteCount").text and design()==after,"Nur den letzten Punkt entfernen")
	await key(KEY_ESCAPE)
	check(design()==after,"Abbrechen bleibt ohne Auswirkungen")
	await key(KEY_W)
	await key(KEY_HOME)
	await key(KEY_ENTER)
	await key(KEY_LEFT)
	await key(KEY_ENTER)
	check(not control("RouteBuild").disabled,"Pfeile und Enter wählen Start und Ziel")
	press("RouteBuild")
	check(design()!=after,"Mit der Tastatur gewählte Strecke setzen")
	await key(KEY_Z,true)
	await choose(0,0)
	check("Eiche" in control("RouteInfo").text and control("RouteBuild").disabled,"Eiche als Start abweisen")
	press("RouteWorld")
	await process_frame
	check(not sheet.is_visible_in_tree() and not root.disable_3d and design()==after,"Nur Gebautes erscheint in 3D")
	check(planks()==6,"Sechs verbundene Abschnitte zwischen den beiden Haustüren")
	await home()
	await load_garden(1)
	check(design()==after and planks()==6,"Speicherstand enthält den fertigen Weg")
	await home()
	print("PASS ",checks," Prüfungen zum Wegeplaner")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
