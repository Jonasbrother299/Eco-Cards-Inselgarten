extends "res://tests/GardenPlaythrough.gd"

func test_bank(board):
	var crowns=board.find_children("Blattkrone","MeshInstance3D",true,false)
	check(crowns.size()>=24,"Laubbäume am anderen Ufer behalten ihre Kronen")
	if crowns.is_empty():return
	var shared=crowns[0].mesh
	var art=crowns[0].material_override
	for x in crowns:
		check(x.mesh==shared and x.material_override==art and x.mesh.get_surface_count()==1,
			"Das Laub auf der anderen Seite hat eine gemeinsame Zeichenfläche")
	var arrays=shared.surface_get_arrays(0)
	var centres=arrays[Mesh.ARRAY_CUSTOM0]
	check(centres!=null and centres.size()==arrays[Mesh.ARRAY_VERTEX].size()*3,"Farbe und Wind folgen den ursprünglichen Zweigen")
	check(shared.surface_get_array_index_len(0)==29*16*3*6,"Alle 29 Blattgruppen der mittleren Grafikstufe")
	check(shared.get_aabb().size.y>7. and shared.get_aabb().size.x>7.,"Das Laub sitzt auf dem ganzen Baum")
	var oak=board.get_node("HexTile_0_0").find_children("*","MultiMeshInstance3D",true,false)
	check(oak.size()>1,"Die bespielbare Eiche behält ihre eigene Darstellung")

func shadow_shape(board):
	var crowns=board.find_children("Blattkrone","MeshInstance3D",true,false)
	if crowns.is_empty():return
	var mesh=crowns[0].get_parent().mesh
	check(crowns.all(func(x):return x.get_parent().mesh==mesh and x.get_parent().cast_shadow==GeometryInstance3D.SHADOW_CASTING_SETTING_SHADOWS_ONLY),
		"Die acht Teile des Laubschattens werden am ganzen Ufer wiederverwendet")
	var original=load("res://assets/models/decoration/trees/tree_1.tscn").instantiate()
	var shape=original.get_node("Leaves_001").mesh
	var old=shape.surface_get_arrays(0)[Mesh.ARRAY_VERTEX]
	var points=mesh.surface_get_arrays(0)[Mesh.ARRAY_VERTEX]
	var maximum=0.
	var average=0.
	# Each source is scaled by at most .4 and the hull by .5.
	for i in 48:
		for j in 9:
			var dir=Vector3.RIGHT.rotated(Vector3.FORWARD,(j-4)*PI/12.).rotated(Vector3.UP,i*TAU/48.)
			var a=-INF
			var b=-INF
			for v in old:a=maxf(a,v.dot(dir))
			for v in points:b=maxf(b,v.dot(dir))
			var diff=absf(a-b)*.2
			maximum=maxf(diff,maximum)
			average+=diff/(48*9)
	var faces=mesh.surface_get_array_index_len(0)/3
	var indices=mesh.surface_get_arrays(0)[Mesh.ARRAY_INDEX]
	var sides={}
	for first in range(0,indices.size(),3):
		for step in 3:
			var edge=Vector2i(indices[first+step],indices[first+(step+1)%3])
			sides[edge]=sides.get(edge,0)+1
	check(sides.size()==indices.size() and sides.keys().all(func(e):return sides.get(Vector2i(e.y,e.x),0)==1),
		"Die vereinfachte Schattenform ist geschlossen und durchgängig orientiert")
	print("TEST Kronenschatten ",faces," statt ",shape.surface_get_array_index_len(0)/3," Dreiecke pro Baum. Abweichung ",average," max ",maximum)
	check(shape.surface_get_array_index_len(0)==440*3 and faces<=162 and faces>=90 and
		maximum<.23 and average<.054,
		"Die kleine Schattenform behält die äußeren Äste bei allen Sonnenständen")
	original.free()

func test_projection(board):
	# Affects the imported automatically generated levels only. Keep the
	# custom blade and leaf transitions independent of the distant rocks.
	var coast=board.find_children("StoneBorder_MultiMesh_*","MultiMeshInstance3D",true,false)
	var trunks=board.find_children("tree","MeshInstance3D",true,false)
	var ground=board.find_children("TileNew*","MeshInstance3D",true,false)
	check(coast.size()>=4 and coast.all(func(x):return x.lod_bias>=.34 and x.lod_bias<=.5),
		"Die kleinen Ufersteine wechseln früher zum groben Modell")
	check(trunks.size()>=24 and trunks.all(func(x):return x.lod_bias>=.256 and x.lod_bias<=.35),
		"Angepasste Stammauflösung am gegenüberliegenden Ufer")
	check(ground.size()>=60 and ground.all(func(x):return x.lod_bias>=.4 and x.lod_bias<=.57),
		"Der eigene Inselboden verwendet eine feinere Abstufung als das Ufer")
	check(board.find_children("Blattkrone","MeshInstance3D",true,false).all(func(x):return x.lod_bias==1),
		"Der eigene Maßstab der Laubwolken bleibt erhalten")

func test_distant_shores(board):
	var shapes=board.find_children("DecorativeTile_GroundMultiMesh_*","MultiMeshInstance3D",true,false)
	var islands=0
	var budget=0
	var high=-1.
	for node in shapes:
		var group=node.multimesh
		var m=group.mesh
		var arr=m.surface_get_arrays(0)
		var count=arr[Mesh.ARRAY_VERTEX].size()
		check(m.get_surface_count()==1 and arr[Mesh.ARRAY_TEX_UV].size()==count and arr[Mesh.ARRAY_TANGENT].size()==4*count,
			"Textur und Normalen bleiben an der Außenböschung")
		check(m.get_aabb().size.x>1.72 and m.get_aabb().size.z>1.97 and m.get_aabb().size.y>.22,
			"Voller Umriss und gewelltes Gelände am Ufer")
		high=maxf(high,m.get_aabb().end.y)
		islands+=group.instance_count
		budget+=group.instance_count*m.surface_get_array_index_len(0)/3
	print("TEST Ufer ",islands," Stücke mit ",budget," Dreiecken")
	check(islands==489 and shapes.size()==3 and high>.179,"Uferform und Erhebungen der drei Landschaftsvarianten")
	check(budget<49000,"Weniger als hundert Dreiecke pro Uferstück im Mittel")

func test_grass(board):
	var outside=board.find_children("DecorativeTile_GrassMultiMesh_*","MultiMeshInstance3D",true,false)
	var inside=board.get_node("HexTile_0_0").find_children("MultiMeshInstance3D","MultiMeshInstance3D",true,false)
	var tested=[false,false]
	for field in inside+outside:
		var outer=field in outside
		if not outer and "PlantAnchor" in str(field.get_path()):continue
		if tested[int(outer)]:continue
		tested[int(outer)]=true
		var m=field.multimesh.mesh
		var arrays=m.surface_get_arrays(0)
		var points=arrays[Mesh.ARRAY_VERTEX]
		var count=2 if outer else 3
		# Godot 4.6 serialises each LOD as screen error and packed u16 indices.
		var lods=m.get("_surfaces")[0]["lods"]
		var far:PackedByteArray=lods[-1]
		check(far.size()==count*6 and m.surface_get_array_index_len(0)==(18 if outer else 36),
			"Wiese behält ihre Nahaufnahme und dünnt in der Ferne aus")
		var tips={}
		var area=0.
		for i in range(0,far.size(),6):
			var a=points[far.decode_u16(i)]
			var b=points[far.decode_u16(i+2)]
			var c=points[far.decode_u16(i+4)]
			tips[c]=true
			area+=(b-a).cross(c-a).length()*.5
			check(a.y<=0 and b.y<=0 and c.y>=.1 and a.distance_to(b)>.067,
				"Breite Grashalme wachsen vom Boden zu den ursprünglichen Spitzen")
		check(tips.size()==count and area>.014,"Die Wiese deckt den Boden aus der Ferne")
	check(tested.all(func(x):return x),"Nahes und entferntes Gras geprüft")

func test_materials(board):
	# A stable shadow should not give every tile a different material.
	# During a light transition, changing one tile must never tint another.
	var same={}
	var total=0
	var colour_set={}
	for field in board.get_children():
		if not field.name.begins_with("HexTile_"):continue
		for model in field.find_children("TileNew*","MeshInstance3D",true,false):
			if not model.mesh:continue
			var mat=model.get_active_material(0)
			if not mat is BaseMaterial3D:continue
			total+=1
			var tag=str(model.mesh.get_rid())+str(mat.albedo_color.to_html())
			if not same.has(tag):same[tag]=mat
			if not colour_set.has(tag):colour_set[tag]={}
			colour_set[tag][mat.get_rid()]=1
	var distinct=0
	for tag in colour_set:distinct+=colour_set[tag].size()
	print("TEST Boden ",total," Flächen, ",distinct," Materialien, ",same.size()," Kombinationen")
	check(total>=60 and distinct<=same.size()+2,"Gleiche Bodenfarben werden nach dem Schattenwechsel wieder zusammengefasst")

func ground(board):
	var result={}
	for field in board.get_children():
		if not field.name.begins_with("HexTile_") or field.name=="HexTile_0_0":continue
		for model in field.find_children("*","MeshInstance3D",true,false):
			if not model.mesh or not model.name.begins_with("Tile"):continue
			result[model]=model.mesh
	return result

func batches(board):
	var patches=board.find_children("Inselboden_*","MultiMeshInstance3D",false,false)
	var live=patches.filter(func(x):return x.is_visible_in_tree() and x.multimesh.visible_instance_count>0)
	var grass=[]
	for field in board.get_children():
		if field.name.begins_with("HexTile_"):grass.append(field.find_child("MultiMeshInstance3D",true,false))
	check(grass.size()==61 and grass.all(func(x):return x and x.is_visible_in_tree()),"Das Gras bleibt vom Boden unabhängig")
	var inputs=0
	var total=0
	var source={}
	for field in board.get_children():
		if not field.name.begins_with("HexTile_"):continue
		for model in field.find_children("Tile*","MeshInstance3D",true,false):
			if not model.mesh:continue
			if not model.get_active_material(0) is StandardMaterial3D:continue
			inputs+=1
			var key=str(model.mesh.get_rid(),"/",model.get_active_material(0).get_rid())
			if not source.has(key):source[key]=[]
			source[key].append(board.global_transform.affine_inverse()*model.global_transform)
			check(not model.is_visible_in_tree() and model.layers & (1<<17),"Die Originale sind ausgeblendet und behalten ihre Schneeebene")
	for part in live:
		var mm=part.multimesh
		total+=mm.visible_instance_count
		var token=str(mm.mesh.get_rid(),"/",part.material_override.get_rid())
		check(part.layers & (1<<17),"Schnee liegt auch auf den Stapeln")
		check(source.has(token),"Form, Bodenfarbe und Schattenebene im Stapel")
		if not source.has(token):return
		check(mm.visible_instance_count==source[token].size(),"Genau eine Instanz pro Bodenfläche")
		if DisplayServer.get_name()!="headless":
			for i in mm.visible_instance_count:
				var p=mm.get_instance_transform(i)
				var j=source[token].find_custom(func(t):return t.is_equal_approx(p))
				check(j>=0,"Stapel bildet dieselbe Insel")
				if j>=0:source[token].remove_at(j)
	print("TEST Inselboden ",inputs," Flächen in ",live.size()," Gruppen")
	check(inputs==122 and total==inputs and live.size()<=24,"Zwei Flächen je Hexfeld mit geteilten Instanzen")
	board.SetRenderGroupVisibility(true,false,true,true,true)
	await process_frame
	check(grass.all(func(x):return x.is_visible_in_tree()),"Gras bleibt auf allen Inselstücken sichtbar")
	check(live.all(func(x):return not x.is_visible_in_tree() or x.multimesh.visible_instance_count==0),
		"Die Bodenansicht blendet auch die Stapel aus")
	board.SetRenderGroupVisibility(true,true,true,true,true)
	await process_frame
	await process_frame

func lake_floor(board):
	var before=ground(board)
	await key(KEY_ESCAPE)
	control("Code").text="Garten2-8"+"d.".repeat(60)
	control("Code").text_changed.emit(control("Code").text)
	press("Apply")
	await process_frame
	await batches(board)
	var high=0.
	var seams=0
	var meshes={}
	for model in ground(board):
		meshes[model.mesh]=true
		var field=model
		while field.get_parent()!=board:field=field.get_parent()
		var transform=field.global_transform.affine_inverse()*model.global_transform
		var points=model.mesh.surface_get_arrays(0)[Mesh.ARRAY_VERTEX]
		var old=before[model].surface_get_arrays(0)[Mesh.ARRAY_VERTEX]
		for i in points.size():
			high=maxf(high,(transform*points[i]).y)
			if old[i].y<.1 and points[i]!=old[i]:seams+=1
	print("TEST Höchster Punkt unter Wasser ",high," mit ",meshes.size()," Flächen")
	check(high<.161 and high>.127 and seams==0 and meshes.size()<=6,
		"Kein Erdhügel ragt aus dem See. Die Ränder und Böschungen bleiben an ihrem Platz")
	await key(KEY_Z,true)
	var after=ground(board)
	check(after.size()==before.size() and before.keys().all(func(m):return after[m]==before[m]),
		"Originaler Boden nach dem Entfernen eines Sees")

func applied_count(node):
	var mm=node.multimesh
	return mm.instance_count if mm.visible_instance_count<0 else mm.visible_instance_count

func test_bank_distance(board):
	var outside=board.find_children("DecorativeTile_GrassMultiMesh_*","MultiMeshInstance3D",true,false)
	var inside=board.get_node("HexTile_0_2").find_child("MultiMeshInstance3D",true,false)
	var before=applied_count(inside)
	var total=0
	var far=0
	var close=0
	var restored=0
	var cam=root.get_camera_3d()
	var pose=cam.global_transform
	var fov=cam.fov
	var rig=cam.get_parent()
	rig.set_process(false)
	var sets=[]
	for field in outside:
		total+=field.multimesh.instance_count
		if DisplayServer.get_name()!="headless":
			sets.append(field.multimesh.buffer)
	cam.fov=65.
	cam.global_position=Vector3(0,51,3)
	for i in 3: await process_frame
	for field in outside:
		far+=applied_count(field)
	print("TEST Blick von oben ",far," / ",total)
	check(far<total*.56 and far>total*.25,"Aus der Ferne nur die sichtbaren Gräser übertragen")
	if far==total:return
	var spot=outside[0]
	var point=spot.multimesh.get_instance_transform(0).origin if DisplayServer.get_name()!="headless" else Vector3(-19,0,-13)
	cam.global_position=spot.to_global(point)+Vector3.UP*1.5
	for i in 3: await process_frame
	check(applied_count(spot)==spot.multimesh.instance_count,"Am Ufer stehen wieder alle Halme")
	for field in outside:
		close+=applied_count(field)
	check(close>far and applied_count(inside)==before,"Die Wiese auf der Insel bleibt unabhängig")
	cam.global_position=Vector3(4.5,1.58,4.5)
	for i in 3: await process_frame
	var walk=0
	for field in outside:
		walk+=applied_count(field)
	print("TEST Ufer beim Spazieren ",walk," / ",total)
	check(walk<total*.78 and walk>far,"Nahe Ufer bleiben dicht, die Gegenseite wird günstiger")
	cam.global_position=Vector3(0,51,3)
	cam.fov=9.
	for i in 3: await process_frame
	for i in outside.size():
		var field=outside[i]
		restored+=applied_count(field)
		if sets:
			check(field.multimesh.buffer==sets[i],"Beim Zoomen nur die Anzahl ändern")
	print("TEST Teleobjektiv ",restored," / ",total)
	check(restored==total,"Beim Heranzoomen werden auch ferne Halme erhalten")
	cam.global_transform=pose
	cam.fov=fov
	rig.set_process(true)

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
	await key(KEY_ESCAPE)
	press("Idea2")
	press("Apply")
	await create_timer(2.3).timeout
	var board=current_scene.get_node("BoardManager")
	test_bank(board)
	shadow_shape(board)
	test_projection(board)
	test_distant_shores(board)
	test_grass(board)
	await test_bank_distance(board)
	test_materials(board)
	await batches(board)
	await key(KEY_Z,true)
	await create_timer(2.3).timeout
	test_materials(board)
	await lake_floor(board)
	await create_timer(.84).timeout
	await batches(board)
	await home()
	print("PASS ",checks," Prüfungen zu Wiese und Außenring")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
