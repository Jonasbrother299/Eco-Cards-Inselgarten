extends "res://tests/GardenAtelier.gd"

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
	var overhead=root.get_camera_3d()
	var old=design()
	await key(KEY_O)
	var tour=control("Rundflug")
	check(tour!=null and tour.is_visible_in_tree() and root.get_camera_3d().name=="Flugkamera",
			"Rundflug mit eigener Kamera starten")
	if tour==null:return
	check(control("FlightTime").get_theme_stylebox("slider").get_minimum_size().y>=8,"Sichtbare Spur für den Zeitregler")
	check(control("FlyPath").disabled and control("FlyWater").disabled,"Keine erfundenen Wege oder Bäche")
	await key(KEY_ESCAPE)
	check(root.get_camera_3d()==overhead and design()==old,"Garten bleibt unverändert")
	await key(KEY_ESCAPE)
	press("NextIdeas")
	press("Idea4")
	press("Apply")
	await process_frame
	var initial=design()
	await key(KEY_B)
	await key(KEY_O)
	var eye=root.get_camera_3d()
	check(eye!=overhead and not root.disable_3d and tour.visible,"Rundflug vom Plan aus")
	check(not control("FlyPath").disabled and not control("FlyWater").disabled,"Beide Strecken im Kirschquell")
	var start=eye.global_transform
	for i in 6:await process_frame
	check(not eye.global_transform.is_equal_approx(start),"Kamera gleitet über die Insel")
	await key(KEY_SPACE)
	var year=control("FlightYear")
	check(year!=null and year.is_visible_in_tree(),"Jahreslauf im Rundflug starten")
	if year==null:return
	var time=control("FlightTime")
	var sun=current_scene.find_children("*","DirectionalLight3D",true,false)[0]
	var west=sun.basis
	var season=control("FlightSeason")
	var night=control("FlightLight")
	var weather=control("FlightWeather")
	var fog=eye.get_world_3d().environment.fog_density
	var original_sky=[season.text,night.text,weather.text]
	await key(KEY_Z)
	for f in [0.,.25,.5,.75,1.]:
		time.value=f
		await process_frame
		var stage=roundi(f*4.)%4
		check(season.text.begins_with(["Frühling","Sommer","Herbst","Winter"][stage]),
			"Jahreszeit direkt am Regler "+str(f))
		check(control("FlightMonth").text.contains(["April","Juli","Oktober","Januar"][stage]),
			"Monat der Aufnahme "+str(f))
		if stage==1:check(not sun.basis.is_equal_approx(west),"Der Sonnenstand verändert sich")
		if stage==3:
			var snow=control("Niederschlag")
			check(snow!=null and snow.visible and is_equal_approx(snow.material_override.get_shader_parameter("snow"),1.),
					"Schneefall im Januar")
			check(control("Raureif").visible and control("Lampenschein").visible,"Winterabend mit Licht und Reif")
		if stage==0:check(not control("Raureif").visible,"Kein Schnee im April")
	time.value=7./12.
	await process_frame
	check(eye.get_world_3d().environment.fog_density>fog and weather.text.contains("Nebel"),
		"Nebel am Novembermorgen")
	time.value=.3721
	await process_frame
	var after=sun.basis
	var tone=sun.light_color
	var at=eye.global_transform
	time.value=.742
	time.value=.3721
	for i in 4:await process_frame
	check(eye.global_transform.is_equal_approx(at) and sun.basis.is_equal_approx(after) and sun.light_color.is_equal_approx(tone),
			"Zurückspulen ohne Drift oder nachlaufenden Lichtwechsel")
	press("FlightYear")
	check(sun.basis.is_equal_approx(west) and [season.text,night.text,weather.text]==original_sky and
		not control("Raureif").visible and not control("Niederschlag").visible,"Manuelle Stimmung wiederhergestellt")
	await key(KEY_Z)
	time.value=.75
	await key(KEY_J)
	check(not control("FlightMonth").visible and season.text.contains("Frühling") and sun.basis.is_equal_approx(west),
		"J kehrt zum freien Jahreszeitenwechsel zurück")
	await key(KEY_Z)
	time.value=.25
	await key(KEY_V)
	time.value=.35
	await process_frame
	check(not current_scene.get_node("Fireflies").can_process(),"Ruhe auch bei Dämmerung im Jahreslauf")
	await key(KEY_V)
	await key(KEY_Z)
	check(design()==initial,"Ausprobieren im ganzen Jahr ohne Überschreiben des Entwurfs")
	var pause=eye.global_transform
	for i in 5:await process_frame
	check(eye.global_transform.is_equal_approx(pause),"Flug anhalten")
	await key(KEY_RIGHT)
	check(not eye.global_transform.is_equal_approx(pause),"Feiner Schritt für eine Aufnahme")
	for i in [3,2,4,1]:
		var before=eye.global_transform
		await key(KEY_0+i)
		check(eye.global_position.is_finite() and eye.global_position.y>2 and
				not eye.global_transform.is_equal_approx(before),"Sicherer Blick für Flug "+str(i))
	await key(KEY_H)
	check(not control("FlyPath").is_visible_in_tree(),"Ohne Anzeige filmen")
	await key(KEY_P)
	check(paused and control("CameraButtons").visible,"Foto ohne Flugleiste")
	await key(KEY_ESCAPE)
	check(not paused and root.get_camera_3d()==eye,"Zurück zur Flugstrecke")
	await key(KEY_H)
	await key(KEY_J)
	await key(KEY_T)
	await key(KEY_F)
	check(design()==initial,"Stimmung ausprobieren ohne Speichern")
	await key(KEY_O)
	check(root.get_camera_3d()==overhead and root.disable_3d and control("GardenMap").is_visible_in_tree(),"Zum selben Gartenplan zurück")
	await key(KEY_B)
	await key(KEY_TAB)
	var walk=root.get_camera_3d()
	for i in 12:await process_frame
	var where=walk.position
	press("StartFlight")
	await process_frame
	check(root.get_camera_3d().name=="Flugkamera" and not control("Spaziergang").visible,"Vom Steg abheben")
	await key(KEY_ESCAPE)
	check(root.get_camera_3d()==walk and walk.position.distance_to(where)<.043,"Genau dort weitergehen")
	await key(KEY_TAB)
	await key(KEY_Z,true)
	check(design()==old,"Kein zusätzlicher Eintrag im Verlauf")
	await key(KEY_ESCAPE)
	press("Idea4")
	press("VisitPlan")
	await process_frame
	await key(KEY_O)
	check(root.get_camera_3d().name=="Flugkamera" and not control("FlyPath").disabled,"Besichtigung mit Rundflug")
	await key(KEY_F)
	await key(KEY_Z)
	time.value=.79
	await key(KEY_ESCAPE)
	check(sun.basis.is_equal_approx(west),"Sonnenstand auch nach Flug über einen Gastgarten restauriert")
	await key(KEY_ESCAPE)
	check(design()==old and control("GardenMenu").visible,"Gastgarten unverändert verlassen")
	await key(KEY_ESCAPE)
	await home()
	print("PASS ",checks," Prüfungen zu Flug, Aufnahme und Rückkehr")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
