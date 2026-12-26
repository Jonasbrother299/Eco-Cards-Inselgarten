extends "res://tests/GardenPlaythrough.gd"

var feet

func send_key(code,pressed):
	var e=InputEventKey.new()
	e.keycode=code
	e.pressed=pressed
	root.push_input(e,true)

func tap(code):
	send_key(code,true)
	send_key(code,false)

func zoom(direction):
	var e=InputEventMouseButton.new()
	e.position=Vector2(root.size)*.5
	e.button_index=direction
	e.pressed=true
	root.push_input(e,true)
	e.pressed=false
	root.push_input(e,true)

func wherever():
	var p=feet.global_position
	return Vector2(p.x,p.z)

func tick(hz,duration=1.):
	for k in roundi(hz*duration):feet.call("_Process",1./hz)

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
	await key(KEY_TAB)
	feet=root.get_camera_3d()
	feet.set_process(false)
	tap(KEY_HOME)
	var start=wherever()
	var home_angle=feet.global_basis.z
	var steps=[]
	var turns=[]
	for hz in [5,15,30,60,144]:
		tap(KEY_HOME)
		tap(KEY_W)
		tick(hz)
		var d=start.distance_to(wherever())
		steps.append(d)
		tap(KEY_RIGHT)
		tick(hz)
		turns.append(home_angle.angle_to(feet.global_basis.z))
		var stopped=wherever()
		tick(hz)
		check(stopped==wherever(),"Kein Nachlaufen nach einem einzelnen Tipp")
	print("TEST Schrittweiten ",steps," Drehung ",turns)
	check(steps.min()>.042 and steps.max()<.19 and steps.max()-steps.min()<.005,
		"Ein Tastentipp bewegt die Kamera unabhängig von der Bildrate ein kleines Stück")
	check(turns.min()>.05 and turns.max()<.22 and turns.max()-turns.min()<.003,
		"Auch kurzes Antippen der Pfeile dreht die Kamera")
	for fast in [false,true]:
		for hz in [5,15,30,60,144]:
			tap(KEY_HOME)
			if fast:send_key(KEY_SHIFT,true)
			send_key(KEY_W,true)
			tick(hz)
			send_key(KEY_W,false)
			if fast:send_key(KEY_SHIFT,false)
			tick(hz)
			var d=start.distance_to(wherever())
			var length=4.2 if fast else 2.302
			check(absf(d-length)<.007,"Konstante Schrittlänge am Steg bei "+str(hz)+" Hz, schnell "+str(fast)+" · "+str(d))
	tap(KEY_HOME)
	tap(KEY_W)
	tap(KEY_HOME)
	tick(60)
	check(wherever()==start,"Zurücksetzen löscht auch noch ausstehende Bewegung")
	zoom(MOUSE_BUTTON_WHEEL_UP)
	tick(60,1./60)
	check(feet.fov<63 and feet.fov>59,"Der Zoom gleitet zum neuen Bildausschnitt")
	zoom(MOUSE_BUTTON_WHEEL_UP)
	zoom(MOUSE_BUTTON_WHEEL_UP)
	tick(60,.4)
	check(is_equal_approx(feet.fov,51.),"Mehrere Mausradschritte behalten ihr gemeinsames Ziel")
	zoom(MOUSE_BUTTON_WHEEL_DOWN)
	tick(60,1./60)
	tap(KEY_HOME)
	tick(60)
	check(is_equal_approx(feet.fov,63.),"Zurück zum Steg beendet den Zoom")
	tap(KEY_V)
	zoom(MOUSE_BUTTON_WHEEL_UP)
	check(is_equal_approx(feet.fov,59.),"Mit V direkt zum gewählten Ausschnitt")
	tap(KEY_V)
	feet.set_process(true)
	await key(KEY_TAB)
	check(design()==before,"Spazieren verändert das Beet nicht")
	await home()
	print("PASS ",checks," Prüfungen zu Schritten und Kameraführung")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
