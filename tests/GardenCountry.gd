extends "res://tests/GardenCatalogue.gd"

const Models=preload("res://tests/GardenAssets.gd")
const Plants=["Narzisse","Kornblume","Fingerhut","Pfingstrose","Magnolie","Zitronenbaum","Weizen","Möhren","Minze"]

func shelf():
	var others=[control("PrevTray"),control("NextTray"),control("Pattern"),control("Catalogue"),
		control("Weather"),control("Flow"),control("Motion")]
	for id in 10:others.append(control("Tray"+str(id)))
	others.sort_custom(func(a,b):return a.position.x<b.position.x)
	var edge=0.
	for label in others:
		var font=label.get_theme_font("font")
		var width=font.get_string_size(label.text,HORIZONTAL_ALIGNMENT_LEFT,-1,label.get_theme_font_size("font_size")).x
		check(label.position.x>=edge and label.size.x>=width+5 and label.size.y>=39,
			"Werkzeugleiste "+label.text+" in "+str(label.size)+" für "+str(width)+" ab "+str(edge))
		edge=label.position.x+label.size.x
	check(edge<=1430,"Letzter Knopf innerhalb der Leiste")

func all_nine():
	for i in Models.COUNTRY.size():
		var title=Models.COUNTRY[i]
		var item=control("Tool"+title)
		check(item!=null and item.visible and item.tooltip_text.begins_with(Plants[i]),"Eigenes Werkzeug für "+title)
		await key(KEY_1+i)
		check(control("Colours").disabled==(i>=6),"Pinsel für "+title)
		if i<6:
			await key(KEY_C)
			press("Swatch"+str(6-i))
		if i in [0,2,7]:await key(KEY_R)
		await tap(-4+(i/5),i if i<5 else i-6)
	check(design().begins_with("Garten4-8.nG1eG2YG3OG4GG58G6.G73G8.G"),"Alle neun Pflanzen mit eigenen Farben und Winkeln")
	await key(KEY_U)
	await key(KEY_9)
	await tap(-4,0)
	check(design().begins_with("Garten4-8.nP"),"Windlicht und bunte Narzisse")
	await key(KEY_U)
	check(control("ToolMint")!=null,"Ränder merken sich das Landbeet")
	var before=design()
	await key(KEY_I)
	await find("moehren")
	check(control("IndexName").text=="Möhren","Umlaut über Tastatur gefunden")
	await key(KEY_4,true)
	await key(KEY_ESCAPE)
	press("Tray6")
	await key(KEY_4,true)
	check(control("ToolCarrot")!=null and design()==before,"Schnellplatz wechselt die Seite")
	await key(KEY_B)
	await process_frame
	await home()
	await load_garden(1)
	check(design()==before,"Landbeet mit Rand bleibt nach erneutem Laden erhalten")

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
	check(control("Tray8")!=null,"Eigene Gruppe für das Landbeet")
	if not control("Tray8"):return
	check(control("Tray9")!=null,"Dorf als zehnte Seite")
	if not control("Tray9"):return
	press("Tray8")
	shelf()
	await key(KEY_B)
	await all_nine()
	await home()
	print("PASS ",checks," Prüfungen zu Landbeet und Werkzeugleiste")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
