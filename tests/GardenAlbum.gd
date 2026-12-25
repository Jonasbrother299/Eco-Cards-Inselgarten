extends "res://tests/GardenPlaythrough.gd"

const PAGE="user://gartenalbum-3.txt"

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
	await key(KEY_N)
	var album=control("ProjectAlbum")
	check(album!=null and album.is_visible_in_tree() and root.disable_3d,"Das Gartenalbum pausiert die 3D-Ansicht")
	if not album:return
	press("Project3")
	check(control("StampProject").disabled and control("ReviewProject").disabled,"Kein Stempel bei leerem Garten")
	press("PinProject")
	await process_frame
	check(control("PinnedGoal").is_visible_in_tree() and not root.disable_3d,"Ziel in der Bauansicht merken")
	await key(KEY_ESCAPE)
	press("NextIdeas")
	press("Idea4")
	var offer=control("Code").text
	press("VisitPlan")
	await process_frame
	check(not control("PinnedGoal").is_visible_in_tree() and not FileAccess.file_exists(PAGE),"Besichtigungen bleiben ohne Eintrag")
	await key(KEY_ESCAPE)
	press("Apply")
	await process_frame
	check("Eintragen" in control("PinnedCount").text and not FileAccess.file_exists(PAGE),"Ziel erreicht, noch kein Eintrag ohne Wunsch")
	press("PinnedGoal")
	check(control("Project3").is_visible_in_tree() and not control("StampProject").disabled,"Gemerktes Projekt öffnen")
	press("StampProject")
	check(design(PAGE)==offer and design()==offer and control("StampProject").disabled,"Entwurf ins Album gelegt")
	await key(KEY_N)
	await key(KEY_F)
	var changed=design()
	await key(KEY_N)
	press("StampProject")
	check(design(PAGE)==offer and design()==changed,"Noch keine Änderung beim ersten Klick auf Ersetzen")
	await key(KEY_ESCAPE)
	press("Projects")
	press("StampProject")
	check(design(PAGE)==offer,"Abbruch hat die Bestätigung aufgehoben")
	press("StampProject")
	check(design(PAGE)==changed and design(PAGE+".bak")==offer,"Absichtlicher Austausch mit Rückfallkopie")
	press("PinProject")
	check(not control("PinnedGoal").is_visible_in_tree(),"Projekt ausblenden")
	await home()
	await load_garden(2)
	var blank=design(TWO)
	await key(KEY_B)
	await key(KEY_N)
	press("Project3")
	press("ReviewProject")
	check(control("Code").text==changed and design(TWO)==blank,"Gespeicherten Garten in einem zweiten Heft anbieten")
	press("Apply")
	await process_frame
	check(root.disable_3d and control("GardenMap").is_visible_in_tree() and design(TWO)==changed,"Direkt im Gartenplan übernehmen")
	await key(KEY_Z,true)
	check(design(TWO)==blank and design()==changed and design(PAGE)==changed,"Beide Gärten und Albumstand unabhängig")
	await key(KEY_B)
	await home()
	print("PASS ",checks," Prüfungen zum Gartenalbum")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
