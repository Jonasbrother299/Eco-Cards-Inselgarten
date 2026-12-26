extends SceneTree

# Reproducible 60-bed imports, in axial order. Keep the early 54-piece
# mix as a stable baseline. The layered island uses sixty distinct pieces,
# all nine borders, a connected pond and five landings on a rainy evening.
const FULL = {
	"market":"Garten4-8G.1H..r.....6..4..b1.3.MX119.Gs1....21Gue.c..9.GGfG9.GK.4D..d..r..EW59.G9.GBZM...2fMtm..1G9.GFeM9.G3.G4.JG..c..1.G9.M9.MG1HA..E.2b1.3.GAoG9.MGXG74.A.2J.39.M4mJF.11.G...9.M..H......",
	"village":"Garten4-9...B5.6.G...5WG6.G6.G6.G1.GB1M8.G1.G6.G6.GwD79.G9.G9m.6.G6.Gc..1.G9.GC1GE9MB2MB1.w12c..6.G9.G9.G9.G...6.Gc..6.Gr..A2GDjHEXMA..6.Gb1.B.G9.M9.35WJEoG6.G2..9.MEWM8.G3.G1.G9.MA.2.1G...",
	"plaza":"Garten4-E...A..71....1.GM..K.1BXMB.H9.PBZML.1J..9.MAnMHWP9.Pr.14..f..X1.9.M9.M9.P9.PEaJ...b1.d..v..AYP9.PB4ML.1L.1c..te.u..9.PB5H9.P......eW.u..9.P9.PG4Gr.1De2N1.AYPB5GEZJA..6..9.P.1Gr.....",
	"edgings":"Garten3-T_.2M.74.3J.8x.4w28Z14k19K.5q.1-.6L.5X11W.6T.2o.7n.3R.8O.2p17P.3Q.8l24s.9B25z.1N.8b.4v.9t.5V.6Y.26.7a.3f.1e.6u.2d.7g235.8A.4y.9j.3c.8h.4829i55751r.69.5G.1m26U.2H.7E.3I.7S.3F.8D.4C.9",
	"flowers":"Garten2-8A.F8CGHOEeBpG.D8AOFWCeHmE8BHGODWAmF.C8HGEWBjGmD.AGFOCWHeE.BBGGDOAeFmC.H8EOBXGeDmA8FGCOHWEmB5G8DGAWFeCmH.EGBRGWDeA.F8CGHO",
	"grove":"Garten2-8J.K.L.M.N4J.K.L.M.N5J.K.L.M.N.J.K.L.M.N1J.K.L.M.N2J.K.L.M.N3J.K.L.M.N4J.K.L.M.N5J.K.L.M.N.J.K.L.M.N1J.K.L.M.N2J.K.L.M.N3",
	"lake":"Garten2-Pb2c.d.eOf4emd.g9j.h.i4emb2c.d.eWf4e.d.gHj.h.i4e.b2c.d.eef4e8d.gPj.h.i4e8b2c.d.emf4eGd.gXj.h.i4eGb2c.d.e.f4eOd.gfj.h.i4eO",
	"gardenfull":"Garten2-T1.c.U.M.Ee63h.Z9R.J.Bi3.e8WHO.GW8qj3b2TGL.De5.g3Y.Q.I.Ae2.d.VIN1Fe7ri4a8SOK.Ce4.f4XJP.HW9mk8lHmXn.oOp3q2res9J.Bf3.e8WKO.",
}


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
	if FULL.has(scene) or scene=="planfull" or scene in ["mill", "calendar", "garden", "plan", "lanterns", "arches", "walk", "workshop"]:
		if not await river_scene(scene):
			push_error("Diese Version kann die Vergleichsszene nicht laden: " + scene)
			quit(1)
			return
	elif scene == "fox" or scene == "portrait":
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
	# Since 1.3 the taller shelf changes the opening view. Use the same
	# 1.2 camera for time and draw comparisons of the three overhead scenes.
	if scene in ["garden","lanterns","arches"]:
		var camera := root.get_camera_3d()
		camera.get_parent().set_process(false)
		camera.global_position = Vector3(17.36899, 14.8402, 13.52233)
		for i in 4: await process_frame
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
	if scene == "calendar":
		send_key(KEY_M)
	if scene == "workshop":
		send_key(KEY_ESCAPE)
	# Modern builds release the retained island and drain renderer jobs on
	# a normal window close. Skipping that hook can block engine shutdown
	# just after the first frame of a dense garden. Keep the legacy path for
	# the original revision, which has no custom close handler.
	if not auto_accept_quit:
		root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
		return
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

func river_scene(scene):
	var year = scene in ["mill", "calendar"]
	if year:
		if DirAccess.copy_absolute(OS.get_environment("ECO_MILL"),
				ProjectSettings.globalize_path("user://muehlenjahr.json")) != OK:
			return false
	elif FULL.has(scene) or scene=="planfull":
		var file=FileAccess.open("user://inselgarten-1.txt", FileAccess.WRITE)
		file.store_string(FULL["gardenfull" if scene=="planfull" else scene])
		file.close()
	elif scene in ["lanterns","arches"]:
		var file=FileAccess.open("user://inselgarten-1.txt", FileAccess.WRITE)
		file.store_string("Garten1-C"+"6".repeat(60) if scene=="lanterns" else "Garten1-8"+"8".repeat(60))
		file.close()
	if change_scene_to_file("res://scenes/UI/MainMenu.tscn") != OK:
		return false
	await scene_changed
	for i in 6: await process_frame
	var tab = current_scene.get_node_or_null("%MillButton" if year else "%GardenButton")
	if tab==null: return false
	tab.pressed.emit()
	var entry = current_scene.find_child("ResumeYear" if year else "Garden1",true,false)
	if not entry or not entry.is_visible_in_tree() or entry.disabled: return false
	entry.pressed.emit()
	while not current_scene or current_scene.name != "Main":
		await process_frame
	for i in 15: await process_frame
	if year and not current_scene.has_node("UI/CanvasLayer/GameHub/MillView"): return false
	if not year and not current_scene.has_node("GardenStudio"): return false
	if FULL.has(scene) or scene=="planfull":
		var editor=current_scene.get_node("GardenStudio")
		send_key(KEY_ESCAPE)
		await process_frame
		var code=editor.find_child("Code",true,false).text
		if code!=FULL["gardenfull" if scene=="planfull" else scene]:return false
		send_key(KEY_ESCAPE)
		if scene=="planfull":
			send_key(KEY_K)
			await process_frame
			if not root.disable_3d:return false
		for i in 9:await process_frame
	if scene=="calendar":
		send_key(KEY_M)
		for i in 9: await process_frame
		if not paused: return false
	if scene in ["garden","plan","walk","workshop"]:
		send_key(KEY_ESCAPE)
		await process_frame
		var editor=current_scene.get_node("GardenStudio")
		editor.find_child("Idea2",true,false).pressed.emit()
		editor.find_child("Apply",true,false).pressed.emit()
		for i in 15: await process_frame
		if scene=="plan":
			send_key(KEY_B)
			for i in 9: await process_frame
			if not root.disable_3d or not editor.find_child("GardenMap",true,false).is_visible_in_tree():
				return false
		if scene in ["walk","workshop"]:
			send_key(KEY_TAB)
			for i in 7: await process_frame
			if root.get_camera_3d().name!="Gartenweg": return false
		if scene=="workshop":
			send_key(KEY_E)
			await process_frame
			send_key(KEY_8)
			for i in 9: await process_frame
			if not paused or not root.disable_3d or not editor.has_node("Werkstatt"): return false
	return true

func send_key(code):
	for down in [true,false]:
		var event=InputEventKey.new()
		event.keycode=code
		event.pressed=down
		root.push_input(event,true)
