extends "res://tests/GardenPlaythrough.gd"

const Shapes=preload("res://tests/GardenBloom.gd")
var screen=SubViewport.new()

# A stationary lens looking at the same real meadow as the main camera.
# The shared clock is fixed after each physics update to isolate the step.
func meadow():
	RenderingServer.global_shader_parameter_set("garden_clock",2.3)
	screen.render_target_update_mode=SubViewport.UPDATE_ONCE
	await RenderingServer.frame_post_draw
	return screen.get_texture().get_image()

func run():
	var temp := OS.get_environment("ECO_TEST_HOME")
	if temp.is_empty() or not OS.get_user_data_dir().begins_with(temp+"/") or \
			not DirAccess.get_files_at("user://").is_empty() or DisplayServer.get_name()=="headless":
		push_error("Nur im leeren Testprofil mit Grafik starten")
		quit(2)
		return
	check(change_scene_to_file("res://scenes/UI/MainMenu.tscn")==OK,"Menü laden")
	await scene_ready("MainMenu")
	await load_garden(1)
	var props=control("Gartenmöbel")
	var field=control("HexTile_0_2")
	var grass=field.find_child("MultiMeshInstance3D",true,false)
	var centre=field.global_position+Vector3.UP*.13
	screen.size=Vector2i(336,280)
	screen.own_world_3d=true
	screen.transparent_bg=true
	root.add_child(screen)
	var copy=MultiMeshInstance3D.new()
	copy.multimesh=grass.multimesh
	copy.material_override=grass.material_override
	screen.add_child(copy)
	copy.global_transform=grass.global_transform
	var lens=Camera3D.new()
	lens.projection=Camera3D.PROJECTION_ORTHOGONAL
	lens.size=2.4
	screen.add_child(lens)
	lens.position=centre+Vector3(1.,3.,5.)
	lens.look_at(centre)
	lens.make_current()
	props.set_process(false)
	var initial=await meadow()
	check(initial.get_used_rect().get_area()>8192,"Die Vorschau zeigt eine Grasfläche")
	await key(KEY_TAB)
	var walker=root.get_camera_3d()
	walker.set_process(false)
	var here=centre+Vector3.UP*1.52
	walker.global_position=here
	props.call("_Process",.22)
	var pressed=await meadow()
	var delta=Shapes.mask_delta(initial,pressed)
	check(delta>120,"Die Grashalme weichen zurück • "+str(delta))
	await key(KEY_V)
	walker.global_position=here+Vector3.RIGHT*3.1
	props.call("_Process",1.)
	var still=await meadow()
	check(Shapes.mask_delta(pressed,still)==0,"Ruhe hält auch den letzten Schritt fest")
	await key(KEY_V)
	props.call("_Process",.04)
	var away=await meadow()
	check(Shapes.mask_delta(initial,away)==0,"Nach dem Rücksprung zum Steg gibt es keine Spur quer durch die Insel")
	walker.global_position=here
	props.call("_Process",.22)
	walker.global_position+=Vector3.RIGHT*.48
	props.call("_Process",.15)
	var moving=await meadow()
	for i in 12:props.call("_Process",.15)
	var stopped=await meadow()
	check(Shapes.mask_delta(stopped,moving)>75,"Die Halme federn hinter den Füßen wieder hoch")
	await key(KEY_TAB)
	var reset=await meadow()
	check(Shapes.mask_delta(initial,reset)==0,"Nach dem Spaziergang bleibt die Wiese unberührt")
	screen.queue_free()
	await home()
	print("PASS ",checks," Prüfungen zu den Schritten im Gras")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
