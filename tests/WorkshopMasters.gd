extends "res://tests/WorkshopPlaythrough.gd"

func run():
	var temp := OS.get_environment("ECO_TEST_HOME")
	if temp.is_empty() or not OS.get_user_data_dir().begins_with(temp+"/") or \
			not DirAccess.get_files_at("user://").is_empty():
		push_error("Nur in leerem Testprofil starten")
		quit(2)
		return
	check(change_scene_to_file("res://scenes/UI/MainMenu.tscn")==OK,"Menü laden")
	await scene_ready("MainMenu")
	press("GardenButton")
	await key(KEY_W)
	await key(KEY_PAGEDOWN)
	check(control("Level16")!=null and control("Level16").is_visible_in_tree() and
			not control("Level1").is_visible_in_tree(),"Meisterstücke per Bild ab")
	if not control("Level16") or not control("Level16").is_visible_in_tree():return
	check(page().Last==8 and page().Version==2 and page().Puzzles.size()==16,"Seite mit acht neuen Aufgaben")
	check("Riemen" in control("RillTip").text,"Gleichlauf kennenlernen")
	var start=page().Puzzles[8].State
	await piece(2)
	var state=page().Puzzles[8].State
	check(state[2]==state[3] and state[2]!=start[2],"Der Riemen bewegt beide Scheiben gleich herum")
	await key(KEY_Z,true)
	check(page().Puzzles[8].State==start,"Riemen zusammen zurückdrehen")
	await key(KEY_PAGEUP)
	check(control("Level1").is_visible_in_tree() and not control("Level16").visible,"Zurück zum Grundkurs")
	press("RillPage2")
	for index in range(8,16):
		if index>8 and index%2==1: await key(KEY_ENTER)
		else: await key((KEY_1+index-8) as Key)
		check(page().Last==index,"Aufgabe wählen "+str(index+1))
		await solve(index)
		if index==9:
			await key(KEY_T)
			check(not paused and control("Gift5").is_visible_in_tree() and not control("Gift1").visible,
				"Zur passenden Vorlage im Gartenbuch")
			check(not FileAccess.file_exists(ONE),"Freischalten lässt Gartenplätze frei")
			await key(KEY_PAGEUP)
			check(control("Gift1").is_visible_in_tree(),"Gartenbuch zum ersten Band")
			press("GiftPage2")
			press("Gift6")
			check(page().Last==10 and paused,"Nächstes offenes Meisterstück wählen")
	await key(KEY_ENTER)
	check(page().Last==0 and control("Level1").is_visible_in_tree(),"Nach der Mitternachtsmühle beginnt der Grundkurs")
	press("RillPage2")
	press("Level16")
	await key(KEY_T)
	check(control("Gift8").is_visible_in_tree() and control("GiftShelf").is_visible_in_tree(),
		"Letzte Vorlage im zweiten Band")
	check(not FileAccess.file_exists(ONE) and not FileAccess.file_exists(TWO),"Keine automatischen Vorlagen")
	press("Garden1")
	await scene_ready("Main")
	var before=design()
	var gift=control("Code").text
	check(gift.begins_with("Garten2-") and before!=gift,"Meisterstück als Vorschau auf einem freien Platz")
	press("Apply")
	await process_frame
	check(design()==gift,"Meisterstück als eigener Garten")
	await key(KEY_Z,true)
	check(design()==before,"Vorherigen Garten mit einem Schritt wiederherstellen")
	await key(KEY_ESCAPE)
	press("Workshop")
	await process_frame
	check(control("Level16").is_visible_in_tree() and control("Design").visible,"Rätsel im laufenden Garten wiederfinden")
	await key(KEY_T)
	check(control("Code").text==gift and design()==before,"Derselbe Entwurf in beiden Büchern")
	await key(KEY_ESCAPE)
	await home()
	print("PASS ",checks," Prüfungen zu Riemen, Meisterstücken und Werkstattvorlagen")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
