extends "res://tests/GardenCrowded.gd"

var live=false
var props
var camera

func sample(near):
	var shadows=props.get_node_or_null("Schatten")
	var painted=[]
	var casts=[]
	var full=0
	var dark=0
	var full_count=0
	var cast_count=0
	var fine=0
	var coarse=0
	for layer in [props,shadows]:
		if not layer:continue
		for model in layer.get_children():
			if not model is MultiMeshInstance3D or not model.visible:continue
			var kind=str(model.name).trim_suffix("Insel")
			if kind.begins_with("Rim") or kind.begins_with("Box") or kind=="Lampenschein":continue
			var group=model.multimesh
			var n=group.visible_instance_count
			var target=painted
			var size=n*group.mesh.surface_get_array_index_len(0)/3
			if layer==props:
				full+=size
				full_count+=n
				if model.cast_shadow!=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF:
					dark+=size
					cast_count+=n
			else:
				check(model.cast_shadow==GeometryInstance3D.SHADOW_CASTING_SETTING_SHADOWS_ONLY,
					"Keine zusätzliche sichtbare Oberfläche für "+kind)
				target=casts
				cast_count+=n
				dark+=size
				if model.name.ends_with("Insel"):coarse+=n
				else:fine+=n
			if not live:continue
			for i in n:
				var entry=hash([kind,group.get_instance_transform(i),group.get_instance_custom_data(i)])
				target.append(entry)
				if layer==props and model.cast_shadow!=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF:
					casts.append(entry)
	painted.sort()
	casts.sort()
	print("TEST Sichtbar ",full," Schatten ",dark," fein ",fine," grob ",coarse)
	check(full_count>25 and full_count==cast_count and painted==casts,
		"Genau ein synchroner Schatten für jede Pflanze, jedes Gebäude und jede Lieferung")
	if near:
		check(full>95000 and dark<full*.61 and fine>1 and coarse>18,"Feine Schatten in der Nähe, schlanke Silhouetten dahinter")
	else:
		check(full==dark and fine==0,"Übersicht verwendet dieselben Fernmodelle")
	return painted

func at(eye,near=true):
	camera.global_position=eye
	for i in 2:await process_frame
	return sample(near)

func run():
	var temp := OS.get_environment("ECO_TEST_HOME")
	if temp.is_empty() or not OS.get_user_data_dir().begins_with(temp+"/") or \
			not DirAccess.get_files_at("user://").is_empty():
		push_error("Nur in leerem Testprofil starten")
		quit(2)
		return
	write(ONE,Designs.FULL.market)
	check(change_scene_to_file("res://scenes/UI/MainMenu.tscn")==OK,"Menü laden")
	await scene_ready("MainMenu")
	await load_garden(1)
	live=DisplayServer.get_name()!="headless"
	props=current_scene.get_node("BoardManager/Gartenmöbel")
	camera=root.get_camera_3d()
	camera.get_parent().set_process(false)
	await key(KEY_V)
	var sky=camera.global_position
	var initial=sample(false)
	var booth=Vector3(5.266,1.671,6.055)
	var current=await at(booth)
	check(current==initial,"Nur die Schattendetails dürfen sich ändern")
	if not props.has_node("Schatten"):return
	for p in [Vector3(2.699,1.206,4.066),Vector3(-3.2,2.4,1.78),Vector3(4.6,1.5,4.4)]:
		var list=await at(p)
		check(list==initial,"Gleicher Blütenmarkt von jeder Seite")
	await key(KEY_B)
	await key(KEY_8)
	var point_=control("GardenMap").FieldCenter(0,2)
	button(point_,true)
	button(point_,false)
	await key(KEY_B)
	await process_frame
	var changed=sample(true)
	if live:check(changed!=initial,"Der Wechsel vom Laden zur Laube aktualisiert auch die Schatten")
	await key(KEY_Z,true)
	var last=await at(sky,false)
	check(last==initial and design()==Designs.FULL.market,"Farb- und Pflanzenbestand nach Rücknahme")
	await home()
	print("PASS ",checks," Prüfungen zu abgestuften Gartenschatten")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
