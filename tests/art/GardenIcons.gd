extends SceneTree
# Run with a graphics driver. Generate the five toolbar icons from the baked
# meshes under the same ortho camera and material used for all five props.
const PATH = "res://assets/garden/"

func _initialize():
    capture.call_deferred()

func capture():
    var viewport = SubViewport.new()
    viewport.size = Vector2i(256,256)
    viewport.transparent_bg = true
    viewport.own_world_3d = true
    viewport.msaa_3d = Viewport.MSAA_4X
    viewport.render_target_update_mode = SubViewport.UPDATE_ALWAYS
    root.add_child(viewport)
    var studio = WorldEnvironment.new()
    var env = Environment.new()
    env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
    env.ambient_light_color = Color(.96,.93,1.)
    env.ambient_light_energy = .66
    studio.environment = env
    viewport.add_child(studio)
    var sun = DirectionalLight3D.new()
    sun.light_color = Color(1.,.945,.84)
    sun.light_energy = 1.77
    sun.rotation_degrees = Vector3(-38.,-31.,0.)
    viewport.add_child(sun)
    var camera = Camera3D.new()
    camera.projection = Camera3D.PROJECTION_ORTHOGONAL
    viewport.add_child(camera)
    var colour = ShaderMaterial.new()
    colour.shader = load("res://shaders/garden.gdshader")
    colour.set_shader_parameter("brush",load("res://shaders/leaves/windnoise.tres"))
    colour.set_shader_parameter("dusk",.21)
    var prop = MeshInstance3D.new()
    prop.material_override = colour
    viewport.add_child(prop)
    var link = MeshInstance3D.new()
    link.material_override = colour
    link.mesh = load(PATH+"Link.res")
    viewport.add_child(link)

    for name in ["Stones","Lantern","Bench","Arbor","Well"]:
        link.visible = name=="Stones"
        prop.mesh = load(PATH+name+".res")
        var focus = prop.mesh.get_aabb().get_center()
        var eye = Vector3(3.2,2.77,6.4)
        match name:
            "Stones":
                eye = Vector3(-5.,6.,-5.)
                camera.size = 2.45
                focus = Vector3(0.,0.,.688)
            "Bench": camera.size = 2.31
            "Well": camera.size = 3.12
            "Arbor":
                camera.size = 3.12
                eye = Vector3(1.81,1.51,6.4)
            "Lantern":
                camera.size = 2.5
                eye = Vector3(-1.61,.38,6.4)
        camera.position = focus + eye
        camera.look_at(focus)
        for i in 6: await process_frame
        await RenderingServer.frame_post_draw
        var file = PATH+name+".png"
        var error = viewport.get_texture().get_image().save_png(file)
        if error!=OK:
            push_error("Could not save icon ",file)
            quit(2)
            return
        print("Saved ",file)
    viewport.queue_free()
    await process_frame
    quit()
