extends SceneTree

# The installed engine knows which third-party licenses it ships with.
func _initialize():
	var args := OS.get_cmdline_user_args()
	if args.size() != 1 or FileAccess.file_exists(args[0]):
		push_error("Ein neuer Dateipfad für die Lizenztexte wird benötigt.")
		quit(1)
		return
	var output := FileAccess.open(args[0], FileAccess.WRITE)
	if not output:
		push_error("Die Godot-Lizenzdatei konnte nicht angelegt werden.")
		quit(1)
		return
	output.store_line(Engine.get_license_text())
	output.store_line("\n--- Additional copyright notices ---\n")
	for item in Engine.get_copyright_info():
		output.store_line(item.name)
		for part in item.parts:
			for info in part.copyright:
				output.store_line("  " + info)
			output.store_line("  " + part.license)
			for file in part.files:
				output.store_line("    " + file)
		output.store_line("")
	output.store_line("\n--- License texts ---\n")
	var licenses := Engine.get_license_info()
	for title in licenses:
		output.store_line(title + "\n" + licenses[title] + "\n")
	output.close()
	quit()
