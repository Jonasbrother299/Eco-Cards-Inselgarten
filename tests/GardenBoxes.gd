extends "res://tests/GardenCatalogue.gd"

const CODE="Garten3-8k.1....................................w13...........................k25..._.4..............................l32...7.1...X41.....................-.2................................."
const FLOWERS=["BoxPetunia","BoxLobelia","BoxViola","BoxBidens","BoxGeranium"]

func boxes():
	var result=[0,0,0,0,0]
	var renderers=0
	for model in current_scene.get_node("BoardManager/Gartenmöbel").get_children():
		if not model is MultiMeshInstance3D or not model.visible: continue
		var kind=str(model.name).trim_suffix("Insel")
		if not kind in FLOWERS: continue
		renderers+=1
		var group=model.multimesh
		result[FLOWERS.find(kind)]+=group.visible_instance_count
		if DisplayServer.get_name()=="headless":continue
		for i in group.visible_instance_count:
			var pose=group.get_instance_transform(i)
			var data=group.get_instance_custom_data(i)
			check(pose.is_finite() and pose.basis.y.normalized().is_equal_approx(Vector3.UP)
				and pose.basis.determinant()>.29 and pose.basis.determinant()<1.46,
				"Aufrechtes, nach außen gerichtetes Gefäß")
			check(is_equal_approx(pose.origin.y,.103+data.b*pose.basis.y.length()) and
				data.b>.39 and data.b<4.62 and is_finite(data.a),"Verankerung bleibt beim Aufbau auf Wandhöhe")
	check(renderers<=10,"Höchstens eine Zeichengruppe pro Kastenart und Detailstufe")
	return result

# Changes on the opaque map are deliberately batched until it closes.
func displayed():
	await key(KEY_B)
	var drawn=boxes()
	await key(KEY_B)
	return drawn

func sight(q,r):
	var evt=InputEventMouseMotion.new()
	evt.position=point(q,r)
	root.push_input(evt,true)
	await process_frame
	var count=0
	for model in current_scene.get_node("BoardManager/Gartenmöbel").get_children():
		if model is MultiMeshInstance3D and model.visible and model.name.begins_with("Kastenvorschau"):
			count+=model.multimesh.visible_instance_count
	return count

func run():
	var temp := OS.get_environment("ECO_TEST_HOME")
	if temp.is_empty() or not OS.get_user_data_dir().begins_with(temp+"/") or \
			not DirAccess.get_files_at("user://").is_empty():
		push_error("Nur in leerem Testprofil starten")
		quit(2)
		return
	write(ONE,CODE)
	check(change_scene_to_file("res://scenes/UI/MainMenu.tscn")==OK,"Menü laden")
	await scene_ready("MainMenu")
	await load_garden(1)
	check(design()==CODE,"Der Garten braucht kein neues Speicherformat")
	var start=boxes()
	check(start==[4,4,3,4,2],"Zwei Häuser, Markt, Glashaus, Windmühle, Bootshaus und Turm "+str(start))
	if start[0]==0:return
	await key(KEY_U)
	await key(KEY_3)
	check(await sight(-1,2)==2,"Dreidimensionale Vorschau am Gartenhaus")
	check(await sight(1,0)==0,"Keine frei hängenden Kästen an der Bank")
	await key(KEY_B)
	await tap(-4,0)
	var swapped=design()
	check(swapped.begins_with("Garten3-8k.3") and (await displayed())==[2,4,5,4,2],"Am Gartenhaus nur die Bepflanzung tauschen")
	check("Hornveilchen" in control("MapInfo").text,"Die zweite Ebene erklärt, was am Fenster blüht")
	await key(KEY_9)
	await tap(-4,0)
	check((await displayed())==[2,4,3,4,2],"Windlichter lassen den Sims frei")
	await key(KEY_Z,true)
	check(design()==swapped and (await displayed())==[2,4,5,4,2],"Pflanzen in einem Schritt zurückholen")
	await key(KEY_M)
	await tap(-3,0)
	check(design().begins_with("Garten3-8"+"...".repeat(6)+"k.3") and (await displayed())==[2,4,5,4,2],
		"Haus und Kästen bleiben beim Versetzen zusammen")
	press("Tray5")
	press("ToolCottage")
	await key(KEY_R)
	check((await displayed())==[2,4,5,4,2],"Drehung verdoppelt keine Kästen")
	await key(KEY_DELETE)
	check((await displayed())==[2,4,3,4,2],"Beim Entfernen des Hauses bleibt nur der Bodenrand")
	await key(KEY_B)
	press("Tray5")
	press("ToolCottage")
	check(await sight(1,0)==2,"Ein Haus auf einem bepflanzten Feld bringt seine Kästen schon in der Vorschau mit")
	await key(KEY_I)
	await find("haengegeranie")
	check(control("IndexName").text=="Rotklee","Pflanzenname auch ohne Umlaute im Katalog")
	var tag=control("IndexBox")
	check(tag and tag.is_visible_in_tree() and "Hängegeranie" in tag.text,"Die Blume im Kasten ansehen")
	press("IndexBox")
	var view=control("Drehteller").find_children("*","MeshInstance3D",true,false)
	check(view.size()==1 and view[0].mesh.resource_path.ends_with("BoxGeranium.res"),"Für die Nahansicht den Kasten drehen")
	await find("windlicht")
	check(not tag.visible,"Ein Windlicht kommt ohne Kasten aus")
	await key(KEY_ESCAPE)
	await key(KEY_Z,true)
	check(boxes()==[2,4,5,4,2],"Haus mit Rändern nach dem Katalog wiederherstellen")
	var final=design()
	await home()
	await load_garden(1)
	check(design()==final and boxes()==[2,4,5,4,2],"Ränder und Kästen beim erneuten Besuch")
	await home()
	print("PASS ",checks," Prüfungen zu Blumenkästen an sechs Gebäuden")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
