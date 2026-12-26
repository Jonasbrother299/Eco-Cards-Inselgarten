extends "res://tests/GardenPlaythrough.gd"

# Compare the cached waterline against actual placement, scale and rotation
# of the rendered rocks. Read transforms and the map here, never in the game.
func distance_to_bank(xz,field,p):
	var uv=(xz-Vector2(p.x,p.y))*p.z+Vector2(.5,.5)
	if uv.x<0. or uv.y<0. or uv.x>=1. or uv.y>=1.:return p.w
	var at=Vector2i(uv*Vector2(field.get_size()))
	return field.get_pixelv(at).r*p.w

func contacts(board,level,field,projection):
	var near=0
	var far=0
	var worst=0.
	var at
	for node in board.find_children("StoneBorder_MultiMesh_*","MultiMeshInstance3D",true,false):
		var mm=node.multimesh
		var faces=mm.mesh.get_faces()
		for i in mm.instance_count:
			var pose=node.global_transform*mm.get_instance_transform(i)
			var inner=pose.origin.length_squared()<121
			for a in range(0,faces.size(),3):
				var u=pose*faces[a]
				var v=pose*faces[a+1]
				if (u.y<level)==(v.y<level):continue
				var hit=u.lerp(v,(level-u.y)/(v.y-u.y))
				var xz=Vector2(hit.x,hit.z)
				var d=distance_to_bank(xz,field,projection)
				if d>worst:
					at=xz
					worst=d
				if inner:near+=1
				else:far+=1
	print("TEST Uferlinien ",near," innen, ",far," außen, Abweichung ",worst," bei ",at)
	check(near>400 and far>400,"Beide Seiten des Flusses berühren die Wasseroberfläche")
	check(worst<.06,"Uferlinien verlaufen tatsächlich an den Steinen")

func rocks_under_water(river):
	var tiles=river.find_children("RiverRocks_*","MultiMeshInstance3D",true,false)
	var count=0
	var pigment=null
	var two_pass=0
	var shadows=0
	for batch in tiles:
		count+=batch.multimesh.instance_count
		if batch.material_overlay:two_pass+=1
		if batch.cast_shadow!=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF:shadows+=1
		var shader=batch.material_override
		if pigment==null:pigment=shader
		check(shader==pigment,"Alle Flusssteine teilen ein Material")
	print("TEST Flussbett ",count," Steine in ",tiles.size()," Gruppen, zusätzliche Durchgänge ",two_pass)
	check(tiles.size()==4 and count==420 and two_pass==0 and pigment is ShaderMaterial,
		"Die Steine bekommen ihre Lichtmuster vor der transparenten Wasserfläche in einem Durchgang")
	check(shadows==0,"Keine Schattenpässe auf dem unbeleuchteten Flussgrund")
	if not pigment:return
	var paint=river.material_override
	check(pigment.get_shader_parameter("mineral")!=null,"Steintextur vom Ufermodell")
	check(pigment.get_shader_parameter("cell_phases")==paint.get_shader_parameter("cell_phases") and
		pigment.get_shader_parameter("cell_seeds")==paint.get_shader_parameter("cell_seeds"),
		"Flussgrund und Oberfläche verwenden denselben Wellengang")
	if DisplayServer.get_name()!="headless":
		var wet=0.
		var dry=0.
		for tile in tiles:
			var mm=tile.multimesh
			for i in mm.instance_count:
				var p=tile.global_transform*mm.get_instance_transform(i)
				var high=(p*mm.mesh.get_aabb()).end.y
				if high<river.global_position.y-.035:wet+=1
				else:dry+=1
		check(wet>360 and dry==0,"Auch die höchsten Flusssteine liegen im Wasser")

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
	var board=current_scene.get_node("BoardManager")
	var water=current_scene.get_node("StylizedWater")
	var paint=water.material_override
	rocks_under_water(water)
	var field=paint.get_shader_parameter("bank_distance")
	var p=paint.get_shader_parameter("bank_space")
	check(field is ImageTexture and p is Vector4 and p.z>0 and p.w>.63,
		"Wellen nutzen die Lage beider Ufer in Weltkoordinaten")
	if not field:return
	check(field.get_width()==1024 and field.get_height()==1024 and field.get_format()==Image.FORMAT_R8,
		"Ein Grauwert pro Punkt, ein MiB für die Wasserlinien")
	if DisplayServer.get_name()!="headless":
		var data=field.get_image()
		check(data and data.get_data_size()<=1024*1024,"Nur die schmale Abstandsangabe")
		contacts(board,water.global_position.y,data,p)
		var empty=0
		for i in 48:
			var xz=Vector2.from_angle(i*TAU/48.)*12.69
			if distance_to_bank(xz,data,p)>.72:empty+=1
		check(empty>=44,"Die Flussmitte bleibt frei")
	await key(KEY_ESCAPE)
	press("PrevIdeas")
	press("Idea16")
	press("Apply")
	await process_frame
	await key(KEY_T)
	await key(KEY_F)
	await key(KEY_V)
	await key(KEY_TAB)
	await key(KEY_HOME)
	await key(KEY_TAB)
	check(paint.get_shader_parameter("bank_distance")==field and paint.get_shader_parameter("bank_space")==p,
		"Wege, Stege, Regen und Perspektivwechsel benötigen keine neue Uferkarte")
	await home()
	print("PASS ",checks," Prüfungen zu Wellen und Wasserlinien")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
