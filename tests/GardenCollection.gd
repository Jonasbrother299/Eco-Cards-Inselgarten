extends "res://tests/GardenPlaythrough.gd"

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
	await key(KEY_ESCAPE)
	check(control("NextIdeas")!=null,"Vier Vorlagenseiten im Gartenmenü")
	if not control("NextIdeas"):return
	press("PrevIdeas")
	check(control("Idea12").is_visible_in_tree() and not control("Idea1").is_visible_in_tree(),"Vor der ersten Seite kommt die letzte")
	press("NextIdeas")
	press("NextIdeas")
	press("Idea4")
	var offer=control("Code").text
	check(offer.begins_with("Garten2-") and offer.length()==129,"Kirschquell verwendet die neuen Werkzeuge")
	press("VisitPlan")
	await process_frame
	check(control("Spaziergang").is_visible_in_tree() and design()==before,"Die Besichtigung schreibt nichts ins Gartenheft")
	await key(KEY_ESCAPE)
	check(control("Idea4").is_visible_in_tree() and control("Code").text==offer,"Entwurf und Seite nach dem Rundgang wiederfinden")
	press("Apply")
	await process_frame
	check(design()==offer,"Kirschquell übernehmen")
	await key(KEY_Z,true)
	check(design()==before,"Übernahme als ein Schritt rückgängig")
	await key(KEY_F1)
	press("HelpNext")
	check(control("WaterHelp").is_visible_in_tree(),"Zweite Hilfeseite für die neuen Systeme")
	press("HelpNext")
	check(control("CourtHelp").is_visible_in_tree(),"Dritte Hilfeseite zum Hof")
	press("HelpNext")
	check(control("EdgingHelp").is_visible_in_tree(),"Vierte Hilfeseite für Beetränder und Gruppen")
	press("HelpNext")
	check(control("Shortcuts").is_visible_in_tree(),"Zu den Tastenkürzeln zurück")
	await key(KEY_ESCAPE)
	await key(KEY_ESCAPE)
	await home()
	print("PASS ",checks," Prüfungen zu Gartenvorlagen und Hilfe")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
