extends "res://tests/GardenPlaythrough.gd"

func positions():
	var a=[]
	for q in range(-4,5):
		for r in range(-4,5):
			if maxi(absi(q+r),maxi(absi(q),absi(r)))==4 and Vector2i(q,r)!=Vector2i(4,-3):
				a.append(Vector2i(q,r))
	return a

func survey(board,free=false):
	var shelf=control("ToolFlower").get_parent().get_global_transform_with_canvas().origin.y
	var camera=root.get_camera_3d()
	var foot=0.
	var count=0
	var high=-INF
	var all_rocks=[]
	for node in board.find_children("StoneBorder_MultiMesh_*","MultiMeshInstance3D",true,false):
		var mm=node.multimesh
		for i in mm.instance_count:
			var pose=mm.get_instance_transform(i)
			if pose.origin.length_squared()<121:
				all_rocks.append(pose*mm.mesh.get_aabb())
	for field in positions():
		var tile=board.get_node("HexTile_"+str(field.x)+"_"+str(field.y))
		var ray=tile.position.normalized()
		ray.y=0
		var axis=Basis(Vector3.UP,atan2(ray.x,ray.z))
		for p in [Vector3(-.94,0,3.8),Vector3(.94,0,3.8)]:
			var point=board.global_transform*(tile.position+axis*p)
			foot=maxf(foot,camera.unproject_position(point).y)
		for a in all_rocks:
			var p=axis.inverse()*(a.get_center()-tile.position)
			if p.z<.572 or p.z>1.695 or absf(p.x)>.53:continue
			count+=1
			high=maxf(high,a.end.y)
	var river=board.get_node("Ufergarten")
	var shader=river.mesh.surface_get_material(0)
	var mask=shader.get_shader_parameter("moorings")
	var flags=river.mesh.surface_get_arrays(0)[Mesh.ARRAY_TEX_UV2]
	print("TEST Ufer ",count," Steine · Oberkante ",high," · Einstieg ",foot," / ",shelf," · Buchten ",mask)
	if free:
		check(count>=56 and high>.267 and int(mask)==0,"Nach dem Rückbau steht die ursprüngliche Steinkante wieder")
		return mask
	check(count>=56 and high<.178,"Alle Stegzugänge liegen über der Steinkante")
	check(foot<shelf-root.size.y*.021,"Auch der Bug bleibt im Startbild über der Leiste")
	check(mask!=null and int(mask)>0 and flags!=null,"Seerosen werden an den Booten ausgespart")
	return mask

func run():
	var temp := OS.get_environment("ECO_TEST_HOME")
	if temp.is_empty() or not OS.get_user_data_dir().begins_with(temp+"/") or \
			not DirAccess.get_files_at("user://").is_empty():
		push_error("Nur in leerem Testprofil starten")
		quit(2)
		return
	check(change_scene_to_file("res://scenes/UI/MainMenu.tscn")==OK,"Menü laden")
	await scene_ready("MainMenu")
	var code="Garten2-8"
	var coast=positions()
	for q in range(-4,5):
		for r in range(-4,5):
			if abs(q+r)>4 or q==0 and r==0:continue
			code+=("z." if Vector2i(q,r) in coast else "..")
	write(ONE,code)
	await load_garden(1)
	var old=design()
	var board=current_scene.get_node("BoardManager")
	check(old.count("z")==23,"Alle Anlegestellen gebaut")
	if DisplayServer.get_name()!="headless":
		var mask=survey(board)
		if mask==null:return
		await key(KEY_ESCAPE)
		press("Empty")
		press("Yes")
		var river=board.get_node("Ufergarten")
		var after=river.mesh.surface_get_material(0).get_shader_parameter("moorings")
		check(after==0 and survey(board,true)==0,"Die Pflanzen wachsen nach dem Abbauen an derselben Stelle")
		await key(KEY_Z,true)
		check(design()==old and survey(board)==mask,"Rückgängig gibt den ganzen Liegeplatz zurück")
	await home()
	print("PASS ",checks," Prüfungen zu Fernsicht und Ufersteinen")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
