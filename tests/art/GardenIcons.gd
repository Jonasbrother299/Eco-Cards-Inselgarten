extends SceneTree
# Render directly from baked meshes. With no arguments preserve the original
# five camera positions. -- flowers, trees, build or water renders one shelf.
const Pieces = preload("res://tests/GardenAssets.gd")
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

    var partner=MeshInstance3D.new()
    partner.material_override=colour
    viewport.add_child(partner)
    var args=OS.get_cmdline_user_args()
    var pieces=["Stones","Lantern","Bench","Arbor","Well"] if args.is_empty() else []
    if "flowers" in args: pieces+=Pieces.BOTANY.slice(0,9)
    if "trees" in args: pieces+=Pieces.BOTANY.slice(9)
    if "build" in args: pieces+=Pieces.BUILD
    if "water" in args: pieces+=Pieces.WATER
    RenderingServer.global_shader_parameter_set("mill_season",Vector4(1,0,0,0))
    for name in pieces:
        if "only" in args and name not in args: continue
        if not args.is_empty():
            var shader="botany" if name in Pieces.BOTANY else ("joinery" if name in Pieces.BUILD else "waterworks")
            if name in ["Cherry","Apple","Maple","Willow"]: shader="canopy"
            colour.shader=load("res://shaders/"+shader+".gdshader")
            if shader=="canopy": colour.set_shader_parameter("sprays",load("res://assets/models/plants/birch/textures/leaves.png"))
            colour.set_shader_parameter("brush",load("res://shaders/leaves/windnoise.tres"))
            colour.set_shader_parameter("dusk",.21)
            colour.set_shader_parameter("gallery",true)
            if name in ["Apple","Strawberry","Tomato","Pumpkin","Currant"]:
                RenderingServer.global_shader_parameter_set("mill_season",Vector4(0,1,0,0))
            else:
                RenderingServer.global_shader_parameter_set("mill_season",Vector4(1,0,0,0))
        link.visible = name=="Stones"
        prop.mesh = load(PATH+name+".res")
        partner.visible=false
        if name in ["Fence","Hedge","Garland"]:
            partner.visible=true
            partner.mesh=prop.mesh
            partner.position=Vector3(2.165,0.,0.)
            link.mesh=load(PATH+name+"Link.res")
            link.rotation.y=PI/2.
            link.visible=true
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
        if not args.is_empty():
            if name in ["Daisy","Fern","Poppy","Pumpkin","Strawberry","Pond","Lily","Reeds","Firepit","Footbridge","Boardwalk","Channel"]:
                eye=Vector3(3.,5.25,4.2)
            elif name in ["Tulip","Lupin","Lavender","Sunflower","Waterwheel","Jet","Swing","Bellflower","Windmill","Fence","Garland"]:
                eye=Vector3(1.7,1.891,6.8)
            # Fit the projected silhouette, with a transparent margin even
            # around a single leaf. This also centres asymmetric models.
            var basis=Basis.looking_at(-eye)
            var lo=Vector3(99,99,99)
            var hi=-lo
            for part in [prop,partner,link]:
                if not part.visible: continue
                for v in part.mesh.surface_get_arrays(0)[Mesh.ARRAY_VERTEX]:
                    var q=basis.transposed()*(part.transform*v)
                    lo=lo.min(q)
                    hi=hi.max(q)
            focus=basis*((hi+lo)*.5)
            camera.size=maxf(hi.x-lo.x,hi.y-lo.y)*1.138
            if name=="Firepit":
                focus+=Vector3.UP*.094
                camera.size*=1.091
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
