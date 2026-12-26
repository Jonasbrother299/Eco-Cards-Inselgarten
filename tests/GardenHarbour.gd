extends "res://tests/GardenAtelier.gd"

const Models=preload("res://tests/GardenAssets.gd")

func boats():
	var items={}
	for batch in current_scene.get_node("BoardManager/Gartenmöbel").get_children():
		if not batch is MultiMeshInstance3D or not batch.visible:continue
		var kind=str(batch.name).trim_suffix("Insel")
		if not kind in Models.HARBOUR:continue
		var code=Models.HARBOUR.find(kind)
		var family="waterworks" if code<3 else "harbour"
		check(batch.material_override.shader.resource_path.ends_with(family+".gdshader"),kind+" hat den passenden Shader")
		var mm=batch.multimesh
		check(mm.visible_instance_count==1 and not items.has(kind),kind+" genau einmal")
		items[kind]=true
		if DisplayServer.get_name()=="headless":continue
		var pose=mm.get_instance_transform(0)
		var extra=mm.get_instance_custom_data(0)
		if code>=4:
			var dir=pose.origin
			dir.y=0
			check(dir.normalized().dot(pose.basis.z)>.999,kind+" steht senkrecht zur Uferlinie")
			if code==8:check(roundi(extra.b)==48*8+4,"Blauer Anstrich am Turm")
		elif code<3:
			check(extra.r>0 and (roundi(extra.a)>>6)&63!=0,kind+" mit Zulauf und Nachbarn")
			if code==1:check(roundi(extra.a)>>12==5,"Flieder als Blütenfarbe am Lotus")
	check(items.size()==9,"Vollständiges Ufer im Spiel")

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
	var old=design()
	check(control("Tray7")!=null,"Ränder bleiben neben Ufer zugänglich")
	if not control("Tray7"):return
	await key(KEY_B)
	await key(KEY_Q)
	await key(KEY_Q)
	await key(KEY_Q)
	for name in Models.HARBOUR:
		check(control("Tool"+name)!=null,"Uferwerkzeug "+name)
	await key(KEY_9)
	await tap(4,-3)
	check(old==design() and control("UseTool").disabled and "Brücke" in control("UseTool").text,
		"Die Mühlenbrücke bleibt frei")
	await tap(-1,1)
	check(old==design() and control("UseTool").disabled and "Ufer" in control("MapInfo").text,
		"Klarer Hinweis hinter dem Inselrand")
	await key(KEY_C)
	press("Swatch4")
	await tap(-4,4)
	check(design().substr(17,2)=="_W","Blauer Leuchtturm außen")
	await key(KEY_M)
	await tap(1,-2)
	check(design().substr(17,2)=="_W","Unpassendes Ziel erhält das Original")
	for i in 4:
		await key(KEY_5+i)
		await tap(-4,i)
		check(design().substr(9+2*i,2)=="xyz-"[i]+".","Anleger "+str(i+1))
	for i in 4:
		await key(KEY_1+i)
		if i==1:
			await key(KEY_C)
			press("Swatch5")
		await tap(-3,i)
		if i==3:await key(KEY_R)
	check(design().begins_with("Garten2-8x.y.z.-._W..t.uev.w1"),"Farbige Blüte neben Mühle mit Drehung")
	await key(KEY_U)
	await key(KEY_U)
	check(control("ToolWindtower")!=null,"Vom Beetrand zurück zum Ufer")
	press("Tray4")
	await key(KEY_1)
	await tap(-2,0)
	await key(KEY_K)
	check("4/4" in control("MapInfo").text,"Teich über drei Arten verbunden")
	var design1=design()
	await key(KEY_B)
	await process_frame
	boats()
	await home()
	await load_garden(1)
	check(design1==design(),"Überall dieselbe Färbung nach Wiederanlauf")
	boats()
	await home()
	print("PASS ",checks," Prüfungen zu Anlegestellen und Uferpflanzen")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
