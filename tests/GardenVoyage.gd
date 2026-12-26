extends "res://tests/GardenAtelier.gd"

func settle(seconds=.85):
	await create_timer(seconds).timeout
	for i in 2:await process_frame

func ship():
	return current_scene.get_node_or_null("BoardManager/Gartenmöbel/Ausfahrt")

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
	press("Tray6")
	await key(KEY_7)
	await key(KEY_C)
	press("Swatch3")
	await tap(-4,1)
	var before=design()
	await key(KEY_TAB)
	await process_frame
	var walk=root.get_camera_3d()
	var pier=walk.transform
	check(control("Sit").is_visible_in_tree() and "Ablegen" in control("Sit").text,
		"Das Ruderboot am Anleger kann ablegen")
	if not control("Sit").is_visible_in_tree():return
	await key(KEY_E)
	await settle(1.05)
	check(control("BoatTime")!=null and control("BoatTime").is_visible_in_tree() and ship()!=null and ship().visible,
		"Ein Boot mit Zeitregler")
	if ship()==null:return
	check(ship().mesh.resource_path.ends_with("/Voyage.res") and ship().cast_shadow!=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF,
		"Ruderboot mit Schatten und Kielwasser")
	var slider=control("BoatTime")
	var first=slider.value
	await settle(.364)
	check(slider.value>first,"Das Boot legt von selbst ab")
	await key(KEY_SPACE)
	var hold=slider.value
	var stationary=ship().transform
	await settle(.171)
	check(is_equal_approx(hold,slider.value) and stationary.is_equal_approx(ship().transform),"Pause hält die Überfahrt an")
	slider.value=.318
	await process_frame
	var sight=walk.transform
	check(ship().position.length()>13.75 and ship().position.length()<14.2,"Auf dem Fluss zwischen beiden Ufern")
	await key(KEY_2)
	await settle()
	check(walk.position.y<1.2 and walk.position.distance_to(ship().position)<1.76,"Blick über den Bug")
	await key(KEY_1)
	await settle()
	check(walk.transform.is_equal_approx(sight),"Zur selben Kamera über dem Fluss zurück")
	await key(KEY_H)
	check(not slider.is_visible_in_tree() and not control("Sit").is_visible_in_tree(),"Freies Bild beim Rudern")
	await key(KEY_P)
	check(paused,"Foto während der Überfahrt")
	await key(KEY_ESCAPE)
	check(not slider.is_visible_in_tree() and not paused,"Auch nach dem Foto bleibt die Bedienung ausgeblendet")
	await key(KEY_H)
	await key(KEY_O)
	check(root.get_camera_3d().name=="Flugkamera" and not ship().visible,"Im Rundflug ruht der Anleger")
	await key(KEY_ESCAPE)
	await process_frame
	check(root.get_camera_3d()==walk and ship().visible and walk.transform.is_equal_approx(sight),
		"Flug kehrt zur Überfahrt zurück")
	await key(KEY_SPACE)
	await key(KEY_V)
	hold=slider.value
	await settle(.11)
	check(is_equal_approx(slider.value,hold),"Ruhe hält auch Ruder und Fahrt an")
	await key(KEY_V)
	slider.value=1
	await process_frame
	await key(KEY_SPACE)
	await settle(.26)
	check(slider.value>0 and slider.value<.08,"Eine neue Fahrt am Anleger")
	await key(KEY_E)
	await settle(1.13)
	check(not slider.is_visible_in_tree() and not ship().visible and walk.transform.is_equal_approx(pier) and design()==before,
		"Wieder am selben Steg und der Entwurf bleibt identisch")
	await key(KEY_TAB)
	await key(KEY_8)
	await tap(0,4)
	await key(KEY_TAB)
	await key(KEY_E)
	await settle(.85)
	check(ship().visible and slider.is_visible_in_tree(),"Auch im Bootshaus kann man einsteigen")
	await key(KEY_HOME)
	await settle(.7)
	check(not ship().visible and not slider.is_visible_in_tree() and "Werkstatt" in control("Sit").text,
		"Pos1 beendet die Fahrt und öffnet den Zugang zur Werkstatt")
	await key(KEY_TAB)
	await key(KEY_9)
	await tap(2,2)
	before=design()
	await key(KEY_TAB)
	walk=root.get_camera_3d()
	await process_frame
	pier=walk.transform
	check("Aussicht" in control("Sit").text,"Aufgang zum Leuchtturm")
	await key(KEY_E)
	await settle(1.94)
	check(walk.position.y>3.64 and walk.position.y<4.21 and "Abstieg" in control("Sit").text,
		"Über dem Balkongeländer mit dem Blick zur Insel")
	check((-walk.basis.z).dot(-walk.position.normalized())>.87,"Leuchtturm schaut zur Eiche")
	await key(KEY_E)
	await settle(1.94)
	check(walk.transform.is_equal_approx(pier) and design()==before,"Abstieg bis zur Tür")
	await key(KEY_E)
	await key(KEY_P)
	check(paused and walk.position.y>3.64,"Auch ein schnelles Foto während des Aufstiegs zeigt den gespeicherten Blick")
	await key(KEY_ESCAPE)
	await key(KEY_E)
	await key(KEY_P)
	check(paused and walk.transform.is_equal_approx(pier),"Bild vom Ausgangspunkt während des Abstiegs")
	await key(KEY_ESCAPE)
	await key(KEY_TAB)
	await key(KEY_B)
	await home()
	print("PASS ",checks," Prüfungen zu Bootsfahrt und Turm")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
