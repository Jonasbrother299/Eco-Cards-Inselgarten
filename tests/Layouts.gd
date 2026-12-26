extends "res://tests/GardenPlaythrough.gd"

# Exercise the window and the actual canvas transforms, including the scale
# applied to fixed design sizes. A headless window never really changes size.
const SIZES = [Vector2i(960,540),Vector2i(1024,768),Vector2i(1680,720),Vector2i(1280,800)]
var seen := 0
var pages := 0

func probe_map():
	var chart = control("GardenMap")
	var original = design(TWO)
	# Replace and undo beds at both tips and both shores. Use the actual slot
	# as the oracle, independently of the coordinates displayed on the map.
	for probe in [[0,-4,26], [0,4,33], [-4,0,0], [4,0,59]]:
		var index = 9+probe[2]
		var tool = "4" if original[index]=="3" else "3"
		await key(KEY_4 if tool=="4" else KEY_3)
		var pos = chart.FieldCenter(probe[0],probe[1])
		button(pos,true)
		button(pos,false)
		check(design(TWO)==original.left(index)+tool+original.substr(index+1),
				"Feld am Rand treffen "+str(root.size)+" "+str(probe))
		await key(KEY_Z,true)
		check(design(TWO)==original,"Gartenplan am Rand zurücksetzen")

func review(title: String, panel: Node, extra: Control = null):
	check(panel!=null, title)
	pages+=1
	for shape in SIZES:
		root.size=shape
		for i in 4: await process_frame
		# Resizing cancels an active drag and its keyboard equivalent.
		# Make a fresh selection at the actual target resolution.
		if extra!=null and not extra.is_visible_in_tree():
			await key(KEY_1)
			await process_frame
		if title=="Gartenplan": await probe_map()
		await RenderingServer.frame_post_draw
		var place = title+" "+str(shape)
		check(root.size==shape, "Fenstergröße "+place)
		var bounds = Rect2(Vector2(-1,-1),Vector2(root.size)+Vector2(2,2))
		var boxes = {}
		var controls = panel.find_children("*","Button",true,false)
		if extra!=null:
			check(extra.is_visible_in_tree(),"Hinweis sichtbar "+place)
			controls.append(extra)
		for item in controls:
			if not item.is_visible_in_tree() or item.modulate.a<=.01: continue
			var rect = item.get_global_transform_with_canvas()*Rect2(Vector2.ZERO,item.size)
			var label = place+" "+str(item.name)
			check(bounds.encloses(rect),"Bedienelement im Bild "+label+" "+str(rect))
			for other in boxes:
				if item.is_ancestor_of(other) or other.is_ancestor_of(item): continue
				check(not boxes[other].intersects(rect.grow(-1)),"Keine Überdeckung "+label+" "+str(other.name))
			boxes[item] = rect
		seen+=boxes.size()
		check(boxes.size()>0,"Aktive Bedienelemente "+place)
		await process_frame

func run():
	var temp := OS.get_environment("ECO_TEST_HOME")
	if temp.is_empty() or not OS.get_user_data_dir().begins_with(temp+"/") or \
			not DirAccess.get_files_at("user://").is_empty():
		push_error("Dieses Skript benötigt ein leeres Testprofil. Bitte tests/check.py --layouts verwenden.")
		quit(2)
		return

	for pair in [["moosgrund",SLOT],["muehlenjahr",YEAR]]:
		check(DirAccess.copy_absolute(ProjectSettings.globalize_path("res://tests/"+pair[0]+".json"),
				ProjectSettings.globalize_path(pair[1]))==OK,"Teststand kopieren")
	check(change_scene_to_file("res://scenes/UI/MainMenu.tscn")==OK,"Menü laden")
	await scene_ready("MainMenu")
	await review("Start",current_scene)
	press("EncyclopediaButton")
	press("RiverButton")
	for i in 4: await key(KEY_DOWN)
	await key(KEY_E)
	await review("Proberinne",current_scene.get_node("EncyclopediaMenu"))
	await key(KEY_ESCAPE)
	press("MillButton")
	await review("Mühlenjahr",control("Book"))
	press("Rapids")
	await review("Wechsel",control("Book"))
	press("Cancel")
	await key(KEY_ESCAPE)

	press("GardenButton")
	var shelf = control("Gardens")
	await review("Auswahl",shelf)
	await key(KEY_V)
	await review("Vorlagen",shelf)
	await key(KEY_V)
	press("Garden2")
	await scene_ready("Main")
	var studio = current_scene.get_node("GardenStudio")
	await key(KEY_ESCAPE)
	press("Idea1")
	press("Apply")
	await key(KEY_7)
	await key(KEY_L)
	await review("Garten",studio)
	await key(KEY_C)
	await review("Farbkasten",studio)
	await key(KEY_6)
	await key(KEY_E)
	await key(KEY_4)
	await review("Blüten",studio)
	await key(KEY_E)
	await review("Bäume",studio)
	await key(KEY_E)
	await review("Landbeet",studio)
	await key(KEY_E)
	await review("Bauten",studio)
	await key(KEY_E)
	await review("Dorf",studio)
	await key(KEY_E)
	await review("Beetränder",studio)
	await key(KEY_E)
	await review("Ufer",studio)
	await key(KEY_E)
	await review("Hof",studio)
	await key(KEY_E)
	await key(KEY_4)
	await review("Wasser",studio)
	await key(KEY_E)
	await key(KEY_I)
	await review("Gartenkatalog",studio)
	await key(KEY_ESCAPE)
	await key(KEY_N)
	await review("Gartenalbum I",studio)
	press("Volume2")
	press("Project19")
	await review("Gartenalbum II",studio)
	press("ProjectIdea")
	press("AllIdeas")
	await review("Vorlagengalerie",studio)
	await key(KEY_ESCAPE)
	await key(KEY_ESCAPE)
	await key(KEY_B)
	await key(KEY_L)
	await review("Gartenplan",studio)
	await key(KEY_D)
	await review("Baugruppen",studio)
	await key(KEY_ESCAPE)
	await key(KEY_W)
	await key(KEY_7)
	await key(KEY_E)
	await review("Wegeplaner",studio)
	await key(KEY_ESCAPE)
	await key(KEY_K)
	await key(KEY_7)
	await key(KEY_C)
	await review("Wasserplan und Farben",studio)
	await key(KEY_ESCAPE)
	await key(KEY_B)
	await key(KEY_TAB)
	await review("Spaziergang",studio)
	await key(KEY_O)
	await key(KEY_Z)
	await review("Rundflug",studio)
	await key(KEY_ESCAPE)
	await key(KEY_HOME)
	for i in 3: await process_frame
	await key(KEY_E)
	await review("Werkstatt",control("Werkstatt"))
	await key(KEY_E)
	await review("Gelöst",control("Werkstatt"))
	await key(KEY_8)
	await review("Zahnräder",control("Werkstatt"))
	await key(KEY_PAGEDOWN)
	await key(KEY_8)
	await review("Meisterstücke",control("Werkstatt"))
	await key(KEY_ESCAPE)
	await key(KEY_P)
	await review("Kamera",current_scene.get_node("PostcardCamera"))
	await key(KEY_ESCAPE)
	await key(KEY_ESCAPE)
	await key(KEY_F1)
	await review("Hilfe",studio)
	press("HelpNext")
	await review("Wasser und Verbindungen",studio)
	press("HelpNext")
	await review("Hof und Markt",studio)
	press("HelpNext")
	await review("Beetränder und Gruppen",studio)
	press("HelpNext")
	await review("Am Ufer",studio)
	press("HelpNext")
	await review("Vom Garten ins Dorf",studio)
	await key(KEY_ESCAPE)
	await review("Gartenmenü",studio)
	press("Idea2")
	press("VisitPlan")
	await review("Besuch",studio)
	await key(KEY_ESCAPE)
	await review("Rückkehr",studio)
	press("Postcards")
	await review("Galerie",studio)
	await key(KEY_ESCAPE)
	press("Empty")
	await review("Spaten",studio)
	press("Cancel")
	press("Home")
	await scene_ready("MainMenu")

	press("MillButton")
	press("ResumeYear")
	await scene_ready("Main")
	var hud = current_scene.get_node("UI/CanvasLayer/GameHub")
	await review("Insel",hud)
	await key(KEY_Z,true)
	await key(KEY_1)
	await review("Pflanzen",hud,hud.get_node("PlantHint"))
	await key(KEY_ESCAPE)
	await key(KEY_M)
	await review("Mühlenblick",current_scene.get_node("GameManager/MillView"))
	await key(KEY_ESCAPE)
	await key(KEY_B)
	await review("Vorschau",hud.get_node("Journal"))
	print("PASS ",seen," Bedienelemente auf ",pages," Seiten in ",SIZES.size()," Fenstergrößen")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
