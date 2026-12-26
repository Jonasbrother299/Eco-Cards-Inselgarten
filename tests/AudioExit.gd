extends SceneTree

# At low frame rates an entire fade can finish in a single process tick.
# Run with --fixed-fps 2 to cover that case on a fast test machine too.
var sounds=[]
var stopped=false

func _initialize():
	run.call_deferred()

func run():
	var temp := OS.get_environment("ECO_TEST_HOME")
	if temp.is_empty() or not OS.get_user_data_dir().begins_with(temp+"/") or \
			not DirAccess.get_files_at("user://").is_empty():
		push_error("Nur im leeren Testprofil starten")
		quit(2)
		return
	var scene=Node.new()
	root.add_child(scene)
	current_scene=scene
	for entry in [["ForestAmbience","Waldambiente.mp3"],["WaterAmbience","Wasser/Wasser1.mp3"],
			["RainAmbience","Rain/liecio-calming-rain-257596.mp3"]]:
		var sound=AudioStreamPlayer.new()
		sound.bus=entry[0]
		sound.stream=load("res://assets/audio/ambiente/"+entry[1])
		scene.add_child(sound)
		sound.play()
		sounds.append(weakref(sound.get_stream_playback()))
	# The mill's paddle hitting the water plays on a spatial bus.
	var paddle=AudioStreamPlayer3D.new()
	paddle.bus="WaterAmbience"
	var audio=AudioStreamWAV.new()
	var pcm=PackedByteArray()
	pcm.resize(22050)
	audio.data=pcm
	audio.mix_rate=22050
	audio.loop_end=pcm.size()
	audio.loop_mode=AudioStreamWAV.LOOP_FORWARD
	paddle.stream=audio
	scene.add_child(paddle)
	paddle.play()
	for i in 12:await process_frame
	sounds.append(weakref(paddle.get_stream_playback()))
	if sounds.any(func(sound):return sound.get_ref()==null):
		push_error("Vor dem Beenden müssen alle vier Geräusche laufen")
		quit(1)
		return
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
	stopped=not paddle.has_stream_playback()
	if not stopped:
		push_error("Das Wasserrad spielt während der Abschaltung weiter")

func _finalize():
	if stopped and sounds.size()==4 and sounds.all(func(sound):return sound.get_ref()==null):
		print("PASS 4 freigegebene Klangspuren inklusive Wasserrad")
	else:
		push_error("Aktive Klangspur nach dem Beenden")
