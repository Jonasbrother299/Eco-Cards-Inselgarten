extends SceneTree

# Use the same initial camera on both revisions. Only read an image after timing
# the last frame. tests/benchmark.py creates a fresh profile for each run.
func _initialize():
	run.call_deferred()

func run():
	var temp := OS.get_environment("ECO_TEST_HOME")
	if temp.is_empty() or not OS.get_user_data_dir().begins_with(temp + "/") or \
			not DirAccess.get_files_at("user://").is_empty() or DisplayServer.get_name() == "headless":
		push_error("Der Grafiktest benötigt ein Fenster und ein leeres Profil. Bitte tests/benchmark.py verwenden.")
		quit(2)
		return

	var player := ConfigFile.new()
	player.set_value("profile", "has_seen_tutorial", true)
	player.save("user://developer_leaderboard.cfg")
	var detail := OS.get_environment("ECO_DETAIL")
	var settings := ConfigFile.new()
	settings.set_value("display", "vsync", false)
	if detail != "default":
		settings.set_value("display", "grass_detail", ["economy", "balanced", "full"].find(detail))
	settings.save("user://settings.cfg")
	node_added.connect(func(node):
		if node.name == "CameraRig":
			node.StartPitchDegrees = 37.0
			node.StartDistance = 23.5
			node.FocusOffset = Vector3(0, -0.2, 0)
	)
	var scene := OS.get_environment("ECO_SCENE")
	if scene == "fox" or scene == "portrait":
		if DirAccess.copy_absolute(OS.get_environment("ECO_FIXTURE"),
				ProjectSettings.globalize_path("user://waldpartie.json")) != OK:
			quit(1)
			return
		if change_scene_to_file("res://scenes/UI/MainMenu.tscn") != OK:
			quit(1)
			return
		await scene_changed
		for i in 6:
			await process_frame
		var resume := current_scene.get_node_or_null("%ResumeButton")
		if not resume or not resume.is_visible_in_tree():
			push_error("Diese Version kann die Moosgrund-Partie nicht laden.")
			quit(1)
			return
		resume.pressed.emit()
		while not current_scene or current_scene.name != "Main":
			await process_frame
		for i in 15:
			await process_frame
		if not current_scene.has_node("GameManager/Visitor"):
			push_error("Der Fuchs fehlt in der geladenen Partie.")
			quit(1)
			return
		if scene == "portrait":
			toggle_visit()
			for i in 12:
				await process_frame
			if not paused or root.disable_3d:
				push_error("Die Tieransicht konnte nicht geöffnet werden.")
				quit(1)
				return
	else:
		if change_scene_to_file("res://scenes/Main.tscn") != OK:
			quit(1)
			return
		await scene_changed
		for i in 12:
			await process_frame
	var start := Time.get_ticks_usec()
	var samples := PackedFloat64Array()
	for i in 27:
		await process_frame
		var now := Time.get_ticks_usec()
		samples.append((now - start) * 0.001)
		start = now
	samples.sort()
	print("BENCH ", JSON.stringify({
		"size": str(root.size), "camera": str(root.get_camera_3d().global_transform),
		"scale": root.scaling_3d_scale, "device": RenderingServer.get_video_adapter_name(),
		"scene": scene, "detail": detail, "median_ms": samples[13], "p90_ms": samples[24],
		"draw_calls": Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME),
		"primitives": Performance.get_monitor(Performance.RENDER_TOTAL_PRIMITIVES_IN_FRAME),
		"video_bytes": Performance.get_monitor(Performance.RENDER_VIDEO_MEM_USED),
		"frames_ms": samples
	}))
	var frame := OS.get_environment("ECO_FRAME")
	if not frame.is_empty():
		await RenderingServer.frame_post_draw
		if root.get_texture().get_image().save_png(frame) != OK:
			push_error("Das Vergleichsbild konnte nicht gespeichert werden.")
		await process_frame
	if scene == "portrait":
		toggle_visit()
	for audio_player in root.find_children("*", "AudioStreamPlayer", true, false):
		audio_player.stop()
	await create_timer(.5).timeout
	unload_current_scene()
	for i in 6:
		await process_frame
	quit()

func toggle_visit():
	for down in [true, false]:
		var event := InputEventKey.new()
		event.keycode = KEY_V
		event.pressed = down
		root.push_input(event, true)
