extends "res://tests/GardenPlaythrough.gd"

const DESIGN="Garten5-9........................................................74mgH5.a........................G.WE61G8............................C8WB........................A2.M.QmQ........................I1.Z...................................................."
const Plants=preload("res://tests/GardenAssets.gd")
var live=false

func stock():
	var inventory={}
	var painted={}
	for item in control("Gartenmöbel").get_children():
		if not item is MultiMeshInstance3D or not item.visible:continue
		var kind=str(item.name).trim_suffix("Insel")
		if not kind.begins_with("Half"):continue
		var mesh=item.multimesh
		kind=kind.trim_prefix("Half")
		inventory[kind]=inventory.get(kind,0)+mesh.visible_instance_count
		if live:
			for i in mesh.visible_instance_count:
				var pose=mesh.get_instance_transform(i)
				painted[kind]=[pose,roundi(mesh.get_instance_custom_data(i).b)]
	var total=0
	for count in inventory.values():total+=count
	if total==16:
		for plant in Plants.FLEX:check(inventory.get(plant,0)==1,"Eine halbe Fläche mit "+plant)
		if live:
			var a=painted.Poppy
			var b=painted.Cornflower
			check(a[0].origin==b[0].origin and a[0].basis.z.dot(b[0].basis.z)<-.997,
				"Die beiden Beethälften stehen Rücken an Rücken")
			check(a[1]==145 and b[1]==148 and painted.Tulip[1]==150,"Beide Farben in den echten Zeichenlisten")
	return total

func run():
	var temp := OS.get_environment("ECO_TEST_HOME")
	if temp.is_empty() or not OS.get_user_data_dir().begins_with(temp+"/") or \
			not DirAccess.get_files_at("user://").is_empty():
		push_error("Nur in leerem Testprofil starten")
		quit(2)
		return
	live=DisplayServer.get_name()!="headless"
	write(ONE,DESIGN)
	check(change_scene_to_file("res://scenes/UI/MainMenu.tscn")==OK,"Menü laden")
	await scene_ready("MainMenu")
	await load_garden(1)
	await key(KEY_V)
	check(stock()==16,"Alle 16 Arten als je eine Hälfte im Mischbeet")
	await key(KEY_B)
	await key(KEY_0)
	var point_=control("GardenMap").FieldCenter(0,2)
	button(point_,true)
	button(point_,false)
	await process_frame
	check(design()!=DESIGN,"Das gewählte Feld ist im Plan frei")
	await key(KEY_B)
	check(stock()==14,"Der Spaten entfernt beide Sorten")
	await key(KEY_Z,true)
	check(stock()==16 and design()==DESIGN,"Strg+Z holt beide Sorten wieder")
	await key(KEY_V)
	await home()
	print("PASS ",checks," Prüfungen zu den Mischbeeten")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
