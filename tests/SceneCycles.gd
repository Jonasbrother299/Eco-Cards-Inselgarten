extends "res://tests/GardenPlaythrough.gd"

# A one-off camera visit cannot exercise resource lifetimes across scenes.
# Keep the same process, viewport and autoloads through several round trips.
var menu_nodes := 0

func menu_ready():
	await scene_ready("MainMenu")
	for frame in 6: await process_frame
	check(not paused and root.get_camera_3d()==null, "Hauptmenü ohne fremde Kamera")
	var count = get_node_count()
	if menu_nodes==0: menu_nodes = count
	check(count==menu_nodes, "Keine zusätzlichen Knoten nach dem Szenenwechsel")
	check(Performance.get_monitor(Performance.OBJECT_ORPHAN_NODE_COUNT)==0, "Keine verwaisten Knoten")

func garden_trip(index):
	await load_garden(1)
	await key(KEY_ESCAPE)
	press("Idea"+str(index%3+1))
	press("VisitPlan")
	for frame in 3: await process_frame
	check(not root.disable_3d and control("Spaziergang").is_visible_in_tree(),"Entwurf besuchen")
	await key(KEY_ESCAPE)
	press("Apply")
	await key(KEY_B)
	await key(KEY_HOME)
	await key(KEY_7)
	await key(KEY_ENTER)
	await key(KEY_R)
	await key(KEY_J)
	await key(KEY_TAB)
	await key(KEY_HOME)
	for frame in 5: await process_frame
	await key(KEY_E)
	await key(KEY_8)
	check(paused and root.disable_3d and control("Werkstatt").visible, "Werkstatt am Steg")
	await key(KEY_ESCAPE)
	await key(KEY_TAB)
	check(root.disable_3d and control("GardenMap").is_visible_in_tree(), "Rückkehr zum Plan")
	await key(KEY_B)
	for frame in 6: await process_frame
	check(not root.disable_3d and root.get_camera_3d()!=null, "Gartenkamera aktiv")
	await key(KEY_ESCAPE)
	press("Home")
	await menu_ready()

func mill_trip(index):
	press("MillButton")
	press("Brook" if index==0 else "ResumeYear")
	await scene_ready("Main")
	for frame in 5: await process_frame
	await key(KEY_M)
	await key(KEY_RIGHT)
	await key(KEY_F)
	await key(KEY_3)
	check(paused and current_scene.get_node("GameManager/MillView").visible,"Mühlenkalender")
	await key(KEY_ESCAPE)
	await key(KEY_B)
	await key(KEY_G)
	await key(KEY_ESCAPE)
	for frame in 6: await process_frame
	check(not paused and not root.disable_3d, "Vorschau beendet")
	await key(KEY_ESCAPE)
	var menu = current_scene.get_node("UI/PauseMenuLayer/PauseMenu")
	menu.find_child("PausePanel",true,false).get_node("MainMenuButton").pressed.emit()
	menu.find_child("ConfirmButton",true,false).pressed.emit()
	await menu_ready()

func run():
	var temp := OS.get_environment("ECO_TEST_HOME")
	if temp.is_empty() or not OS.get_user_data_dir().begins_with(temp+"/") or \
			not DirAccess.get_files_at("user://").is_empty():
		push_error("Dieses Skript benötigt ein leeres Profil. Bitte tests/check.py --cycles verwenden.")
		quit(2)
		return
	check(change_scene_to_file("res://scenes/UI/MainMenu.tscn")==OK,"Menü laden")
	await menu_ready()
	for i in 4:
		await garden_trip(i)
		await mill_trip(i)
		print("TEST Wechsel ",i+1," · Hauptmenü mit ",menu_nodes," Knoten")
	print("PASS ",checks," Prüfungen über acht Szenenwechsel mit Rückkehr")
	root.propagate_notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
