extends "res://tests/GardenCatalogue.gd"

const Models=preload("res://tests/GardenAssets.gd")
const Titles=["Pflaster","Arkade","Stadthaus","Backhaus","Café","Bistrotisch","Blumenladen","Blumenwagen","Uhrturm"]

func select_plot(q,r):
	var p=control("GardenMap").FieldCenter(q,r)
	for down in [true,false]:
		var click=InputEventMouseButton.new()
		click.position=p
		click.button_index=MOUSE_BUTTON_RIGHT
		click.pressed=down
		root.push_input(click,true)
	await process_frame

func report(q,r,heading,hint):
	await select_plot(q,r)
	var value=control("MapInfo").text.replace(" ","")
	check(heading in value,"Lieferung "+heading+" am Feld "+str(Vector2i(q,r))+" (angezeigt "+value+")")
	var label=control("MapTip")
	check(label!=null and hint in label.text,"Hinweis zu "+hint)
	if label:
		check(label.get_line_count()<=2 and label.size.y<=64,"Hinweis passt in zwei Zeilen "+label.text)

func shop_models(title,mask):
	var count=0
	var tones=-1
	for model in current_scene.get_node("BoardManager/Gartenmöbel").get_children():
		if not model is MultiMeshInstance3D or not model.visible: continue
		if str(model.name).trim_suffix("Insel")!=title: continue
		var group=model.multimesh
		count+=group.visible_instance_count
		if DisplayServer.get_name()=="headless":continue
		for i in group.visible_instance_count:
			var data=group.get_instance_custom_data(i)
			check((roundi(data.a)&7)==mask,"Drei unabhängige Bestellungen bei "+title+" "+str(data))
			tones=roundi(data.b)>>9
	check(count>0,"Sichtbare Instanzen für "+title)
	return tones

func tools():
	var before=design()
	await key(KEY_B)
	press("Tray9")
	for i in 9:
		var button_=control("Tool"+Models.VILLAGE[i])
		check(button_!=null and button_.visible and button_.tooltip_text.begins_with(Titles[i]),"Bauwerk "+Titles[i])
		await key(KEY_1+i)
		check(not control("Colours").disabled,"Farbkasten für "+Titles[i])
		await tap(-4,0)
		check(design().substr(9,3)=="9ABCDEFGH"[i]+".G","Dorfwerkzeug "+str(i+1))
	await key(KEY_C)
	press("Swatch4")
	await tap(-4,0)
	await key(KEY_R)
	check(design().substr(9,3)=="HXG","Blaues Uhrturmdach um 60 Grad gedreht")
	for i in 11:await key(KEY_Z,true)
	check(design()==before,"Alle neuen Werkzeuge zurückgenommen")
	await key(KEY_W)
	await key(KEY_8)
	await tap(-3,1)
	await tap(3,1)
	press("RouteBuild")
	check(design().count("9.G")==7,"Durchgehendes Pflaster im Wegeplaner")
	await key(KEY_Z,true)
	check(design()==before,"Eine Rücknahme für sieben Platten")
	await key(KEY_B)

func example(number):
	await key(KEY_ESCAPE)
	open_idea(number)
	var copy=control("Code").text
	press("Apply")
	await process_frame
	check(design()==copy,"Beispiel "+str(number)+" geladen")
	await key(KEY_N)
	if not control("Project"+str(number)).is_visible_in_tree():await key(KEY_PAGEDOWN)
	press("Project"+str(number))
	check(not control("StampProject").disabled,"Alle Aufgaben in Dorfprojekt "+str(number))
	await key(KEY_N)
	return copy

func meals():
	var copy=await example(23)
	await key(KEY_K)
	await report(-2,1,"Mehl·1/1","Weizen")
	await report(-1,2,"Brot·1/1","Windmühle")
	await report(1,1,"Café·3/3","Minztee")
	await report(1,2,"Tisch·3/3","Kuchen")
	check(design()==copy,"Lieferkette lesen ohne im Garten zu bauen")
	await key(KEY_B)
	shop_models("Bakery",1)
	shop_models("Cafe",7)
	shop_models("Bistro",7)
	await key(KEY_K)
	await select_plot(2,1)
	await key(KEY_DELETE)
	await report(1,1,"Café·2/3","Zitrone")
	await report(1,2,"Tisch·2/3","Limo")
	await key(KEY_B)
	shop_models("Cafe",5)
	shop_models("Bistro",5)
	await key(KEY_Z,true)
	check(design()==copy,"Limonade zurück bis zu jedem Tisch")

func bouquets():
	var copy=await example(24)
	await key(KEY_K)
	await report(0,2,"Sträuße·3/3","Sorten")
	await report(1,2,"Wagen·3/3","Blumenladen")
	await key(KEY_B)
	var original=shop_models("Florist",7)
	check(original==shop_models("FlowerCart",7),"Blütenfarben vom Laden bis zum Wagen")
	await key(KEY_K)
	await tap(-1,1,true)
	await key(KEY_C)
	press("Swatch3")
	await tap(-1,1)
	await key(KEY_B)
	var new_tone=shop_models("Florist",7)
	if DisplayServer.get_name()!="headless":
		check(new_tone!=original and new_tone==shop_models("FlowerCart",7),"Neuer Tulpenfarbton in jeder Auslage")
	await key(KEY_Z,true)
	check(design()==copy,"Farbe zurücknehmen, Entwurf erhalten")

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
	await tools()
	await example(22)
	await meals()
	await bouquets()
	await home()
	print("PASS ",checks," Prüfungen zu Dorf, Backgasse und Blütenmarkt")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
