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
	var clear_fog=root.get_camera_3d().get_world_3d().environment.fog_density
	await key(KEY_6)
	await touch(2,1)
	var halo=control("Lampenschein")
	var sun=current_scene.get_node("BoardManager/Gartenmöbel").find_children("*","OmniLight3D",false,false)[0]
	check(not sun.visible and not halo.visible,"Bei Tag keine zusätzlichen Lichtquellen")
	await key(KEY_F)
	await create_timer(.274).timeout
	if DisplayServer.get_name()=="headless":
		check(sun.visible and sun.light_energy>.01 and sun.light_energy<2.66,"Das Laternenlicht blendet beim Abendwechsel ein")
	await create_timer(1.).timeout
	check(halo.visible and sun.visible and sun.light_energy>2.6,"Laterne und Schein bei Nacht")
	await key(KEY_F)
	await create_timer(1.122).timeout
	check(not halo.visible and not sun.visible,"Lichtquellen nach der Dämmerung abschalten")
	await key(KEY_B)
	press("Tray3")
	press("ToolSwing")
	var where=control("GardenMap").FieldCenter(0,2)
	button(where,true)
	button(where,false)
	await process_frame
	await key(KEY_TAB)
	var walker=root.get_camera_3d()
	await process_frame
	check(control("Sit").is_visible_in_tree(),"Schaukel im Spaziergang erreichbar")
	await key(KEY_E)
	await create_timer(.76).timeout
	var here=walker.position
	await create_timer(.354).timeout
	var mid=walker.position
	await create_timer(.373).timeout
	var swing=walker.position.distance_to(mid)+here.distance_to(mid)
	check(here.y<1.38 and swing>.044 and swing<.81,"Die Kamera folgt der Schaukel")
	await key(KEY_V)
	await process_frame
	here=walker.position
	var mill=control("Wassermühle").get_node("Wasserrad")
	var angle=mill.rotation.z
	await create_timer(.58).timeout
	check(is_equal_approx(mill.rotation.z,angle),"Ruhe hält auch das große Mühlrad an")
	check(not current_scene.get_node("FloatingWaterLeaves").can_process(),"Schwimmendes Laub ruht mit dem Fluss")
	for leaves in current_scene.find_children("FallingLeaves","GPUParticles3D",true,false):
		check(is_zero_approx(leaves.speed_scale),"Fallende Blätter anhalten")
	check(walker.position.distance_to(here)<.001,"Ruhe hält auch die Schaukelkamera an")
	await key(KEY_V)
	await key(KEY_T)
	await create_timer(1.13).timeout
	check(not is_equal_approx(mill.rotation.z,angle) and current_scene.get_node("FloatingWaterLeaves").can_process(),
		"Rad und Fluss bewegen sich nach V weiter")
	var fall=control("Niederschlag")
	check(fall is MultiMeshInstance3D and fall.is_visible_in_tree(),"Regen setzt beim Spielen ein")
	if not fall:return
	var river=current_scene.get_node("StylizedWater").material_override
	var bed=current_scene.get_node("StylizedWater/CausticUnderlay").material_override
	for channel in ["cell_phases","cell_seeds"]:
		var data=river.get_shader_parameter(channel)
		check(data is Texture2D and data==bed.get_shader_parameter(channel) and data.get_width()==128,
			"Reflexe und Oberfläche teilen sich die Wellenberechnung")
	check(float(river.get_shader_parameter("rain_intensity"))>.1,"Der Regen zeichnet Ringe auf das Flusswasser")
	check(fall.multimesh.visible_instance_count>0 and fall.multimesh.instance_count<=2800,
		"Ein begrenzter Partikelpool für den ganzen Garten")
	await key(KEY_J)
	await key(KEY_J)
	await key(KEY_J)
	await create_timer(1.23).timeout
	check(float(river.get_shader_parameter("rain_intensity"))<.004,"Schnee schlägt keine Regenringe")
	check("Schnee" in control("Weather").text,"Beim Wechsel in den Winter wird aus Regen Schnee")
	await key(KEY_T)
	await create_timer(1.36).timeout
	var env=walker.get_world_3d().environment
	check(typeof(river.get_shader_parameter("mist_tint"))==TYPE_VECTOR4 and river.get_shader_parameter("mist_tint").w>.005,
		"Der Nebel bedeckt auch den Fluss")
	check(not fall.visible and env.fog_enabled and env.fog_density>clear_fog+.005 and env.fog_density<clear_fog+.0071,"Nebel und Niederschlag wechseln sich ab")
	await key(KEY_T)
	await create_timer(1.36).timeout
	check(not fall.visible and is_equal_approx(env.fog_density,clear_fog),"Bei klarem Wetter keine Niederschlagsfläche")
	await key(KEY_E)
	await key(KEY_TAB)
	await key(KEY_B)
	await key(KEY_T)
	await key(KEY_ESCAPE)
	press("Empty")
	press("Yes")
	await process_frame
	check("Schnee" in control("Weather").text,"Beim Leeren bleiben Wetter, Licht und Jahreszeit bestehen")
	river=null
	bed=null
	env=null
	await home()
	print("PASS ",checks," Prüfungen zu Wetter und Bewegung")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
