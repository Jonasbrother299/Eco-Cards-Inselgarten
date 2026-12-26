extends SceneTree

# The alpha channel isolates changes of shape from the seasonal colours,
# lights and paint. Pause the wind and use the exact same camera throughout.
const GARDEN=preload("res://tests/GardenAssets.gd")
const SUMMER=Vector4(0,1,0,0)
const SPRING=Vector4(1,0,0,0)
const AUTUMN=Vector4(0,0,1,0)
var screen=SubViewport.new()
var checks=0
var bad=0

func _initialize():
	run.call_deferred()

func check(ok,msg):
	checks+=1
	if not ok:
		bad+=1
		push_error(msg)

func capture(daylight,season):
	RenderingServer.global_shader_parameter_set("garden_sky",daylight)
	RenderingServer.global_shader_parameter_set("mill_season",season)
	screen.render_target_update_mode=SubViewport.UPDATE_ONCE
	await RenderingServer.frame_post_draw
	return screen.get_texture().get_image()

static func mask_delta(a,b):
	var changed=0
	var bounds=a.get_used_rect().merge(b.get_used_rect())
	for y in range(bounds.position.y,bounds.end.y):
		for x in range(bounds.position.x,bounds.end.x):
			if (a.get_pixel(x,y).a>.5)!=(b.get_pixel(x,y).a>.5):changed+=1
	return changed

func run():
	screen.size=Vector2i(336,304)
	screen.transparent_bg=true
	screen.own_world_3d=true
	root.add_child(screen)
	var lens=Camera3D.new()
	lens.projection=Camera3D.PROJECTION_ORTHOGONAL
	screen.add_child(lens)
	lens.make_current()
	var lamp=DirectionalLight3D.new()
	lamp.rotation_degrees=Vector3(-43,-31,0)
	screen.add_child(lamp)
	var plant=MeshInstance3D.new()
	screen.add_child(plant)
	var paint=ShaderMaterial.new()
	paint.shader=load("res://shaders/botany.gdshader")
	var crown=ShaderMaterial.new()
	crown.shader=load("res://shaders/canopy.gdshader")
	crown.set_shader_parameter("sprays",load("res://assets/models/plants/birch/textures/leaves.png"))
	RenderingServer.global_shader_parameter_set("garden_clock",0.)
	for model in GARDEN.MOTION:
		var posture=GARDEN.MOTION[model]
		var material=crown if model in ["Apple","Cherry"] else paint
		plant.material_override=material
		for lod in ["","-Insel"]:
			var title=model+lod
			plant.mesh=load(GARDEN.ASSET+title+".res")
			material.set_shader_parameter("distant",not lod.is_empty())
			var box=plant.mesh.get_aabb()
			lens.position=box.get_center()+Vector3(1.,2.8,4.).normalized()*8.
			lens.look_at(box.get_center())
			lens.size=box.size.length()
			var peak=SUMMER if posture!=4 else AUTUMN
			if posture==5:peak=SPRING
			var initial=await capture(Vector2.ZERO,peak)
			var folded=await capture(Vector2(1,0),peak) if posture<=2 else await capture(
					Vector2.ZERO,AUTUMN if posture==5 else SPRING)
			var delta=mask_delta(initial,folded)
			check(delta>12,"Die Kontur ändert sich • "+title+" "+str(delta))
			var reset=await capture(Vector2.ZERO,peak)
			check(mask_delta(initial,reset)==0,"Nach dem Rücksprung dieselbe Form • "+title)
			if posture<=2:
				var wet=await capture(Vector2(0,1),peak)
				check(mask_delta(initial,wet)>12,"Auch bei Regen • "+title)
				check(mask_delta(folded,wet)>9,"Unterschied zwischen Regen und Abend • "+title)
			if "verbose" in OS.get_cmdline_user_args():print("TEST ",title," • ",delta," Pixel")
			if model=="Tulip":
				material.set_shader_parameter("gallery",true)
				var pinned=await capture(Vector2(1,1),SUMMER)
				check(mask_delta(initial,pinned)==0,"Der Katalog zeigt die offene Blüte")
				material.set_shader_parameter("gallery",false)
	# The same world-space step reaches every rooted model and both
	# detail levels. A distant walker and the gallery never touch it.
	plant.material_override=paint
	plant.rotation.y=TAU/6.
	plant.position=Vector3(3.21,0.,-2.)
	for model in GARDEN.FLEX:
		for lod in ["","-Insel"]:
			var title=model+lod
			plant.mesh=load(GARDEN.ASSET+title+".res")
			paint.set_shader_parameter("distant",not lod.is_empty())
			var box=plant.mesh.get_aabb()
			var centre=plant.to_global(box.get_center())
			lens.position=centre+Vector3(1.,2.8,4.).normalized()*8.
			lens.look_at(centre)
			lens.size=box.size.length()
			var initial=await capture(Vector2.ZERO,SUMMER)
			RenderingServer.global_shader_parameter_set("garden_foot",Vector4(3.36,-1.935,1,1))
			RenderingServer.global_shader_parameter_set("garden_wake",Vector4(-.44,0,-1/.44,0))
			var step=await capture(Vector2.ZERO,SUMMER)
			var delta=mask_delta(initial,step)
			if "verbose" in OS.get_cmdline_user_args():print("STEP ",title," • ",delta," Pixel")
			check(delta>14,"Die Pflanze weicht aus • "+title+" "+str(delta))
			RenderingServer.global_shader_parameter_set("garden_foot",Vector4(0,0,1,1))
			var distant=await capture(Vector2.ZERO,SUMMER)
			check(mask_delta(initial,distant)==0,"Außer Reichweite • "+title)
			RenderingServer.global_shader_parameter_set("garden_foot",Vector4.ZERO)
			RenderingServer.global_shader_parameter_set("garden_wake",Vector4.ZERO)
	screen.queue_free()
	await process_frame
	if bad==0:print("PASS ",checks," Prüfungen zu Blüte und Ernte")
	quit(1 if bad>0 else 0)
