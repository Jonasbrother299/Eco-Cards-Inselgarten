extends SceneTree
# Render directly from baked meshes. With no arguments preserve the original
# five camera positions. -- flowers, trees, build, court, water, harbour, country or rims renders one shelf.
# -- swatches lays out sixteen 128px previews to a row in one atlas.
const Pieces = preload("res://tests/GardenAssets.gd")
const PATH = "res://assets/garden/"

func _initialize():
    capture.call_deferred()

# Pack the full-resolution renders (including the existing four plants)
# into the same sheet as the dyed pieces. All map markers use one texture.
func source_png(path):
    var image=Image.new()
    if image.load_png_from_buffer(FileAccess.get_file_as_bytes(path))!=OK:return null
    return image

func tray(atlas):
    var field=source_png("res://assets/images/Waldzeichen.png")
    var basic=[0,3,2,4,1] # oak, moss, flower, mushroom, birch
    var names=Pieces.symbols()
    for i in names.size():
        var icon:Image
        if i<basic.size():
            var k=basic[i]
            icon=field.get_region(Rect2i(k%3*512,k/3*512,512,512))
        else:
            icon=source_png(PATH+names[i]+".png")
        if not icon or icon.is_empty():return false
        icon.convert(Image.FORMAT_RGBA8)
        icon.resize(128,128,Image.INTERPOLATE_LANCZOS)
        var idx=Pieces.PAINT.size()*6+i
        atlas.blit_rect(icon,Rect2i(0,0,128,128),Pieces.cell(idx))
    return true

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
    RenderingServer.global_shader_parameter_set("garden_sky",Vector2(.21,0))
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
    if "court" in args: pieces+=Pieces.COURT
    if "water" in args: pieces+=Pieces.WATER
    if "harbour" in args: pieces+=Pieces.HARBOUR
    if "marsh" in args: pieces+=Pieces.HARBOUR.slice(0,3)
    if "wharf" in args: pieces+=Pieces.HARBOUR.slice(3)
    if "village" in args: pieces+=Pieces.VILLAGE
    if "square" in args: pieces+=Pieces.VILLAGE.slice(0,2)
    if "row" in args: pieces+=["Townhouse","Clocktower"]
    if "bread" in args: pieces+=Pieces.VILLAGE.slice(3,6)
    if "flowercart" in args: pieces+=Pieces.VILLAGE.slice(6,8)
    if "country" in args: pieces+=Pieces.COUNTRY
    if "fresh" in args: pieces+=Pieces.COUNTRY.slice(0,4)
    if "orchard" in args: pieces+=Pieces.COUNTRY.slice(4,6)
    if "harvest" in args: pieces+=Pieces.COUNTRY.slice(6)
    if "spans" in args: pieces+=["SpanSide"]
    if "rims" in args: pieces+=Pieces.RIMS
    var swatches="swatches" in args
    var index=0
    var atlas:Image
    if swatches:
        pieces=Pieces.PAINT.keys()
        atlas=Image.create(Pieces.dimensions().x,Pieces.dimensions().y,false,Image.FORMAT_RGBA8)
    RenderingServer.global_shader_parameter_set("mill_season",Vector4(1,0,0,0))
    for name in pieces:
        if "only" in args and name not in args: continue
        if name in Pieces.BOTANY or name in Pieces.BUILD or name in Pieces.WATER or name in Pieces.COURT or name in Pieces.HARBOUR or name in Pieces.SPANS or name in Pieces.RIMS or name in Pieces.COUNTRY or name in Pieces.VILLAGE:
            var shader="botany" if name in Pieces.BOTANY or name in Pieces.COUNTRY else ("joinery" if name in Pieces.BUILD else "waterworks")
            if name in Pieces.VILLAGE: shader="village"
            if name in Pieces.SPANS: shader="harbour"
            if name in Pieces.HARBOUR: shader="waterworks" if Pieces.HARBOUR.find(name)<3 else "harbour"
            if name in Pieces.RIMS: shader="edging"
            if name in Pieces.COURT: shader="botany" if name in ["Rose","Raised","Vine"] else "courtyard"
            if name in ["Cherry","Apple","Maple","Willow"]: shader="canopy"
            colour.shader=load("res://shaders/"+shader+".gdshader")
            if shader=="canopy": colour.set_shader_parameter("sprays",load("res://assets/models/plants/birch/textures/leaves.png"))
            colour.set_shader_parameter("brush",load("res://shaders/leaves/windnoise.tres"))
            colour.set_shader_parameter("gallery",true)
            if name in ["Apple","Strawberry","Tomato","Pumpkin","Currant","Vine","Raised","Lemon","Wheat","Carrot"]:
                RenderingServer.global_shader_parameter_set("mill_season",Vector4(0,1,0,0))
            else:
                RenderingServer.global_shader_parameter_set("mill_season",Vector4(1,0,0,0))
        link.visible = name=="Stones"
        prop.mesh = load(PATH+name+".res")
        partner.visible=false
        if name in ["Fence","Hedge","Garland","Wall"]:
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
        if name in Pieces.BOTANY or name in Pieces.BUILD or name in Pieces.WATER or name in Pieces.COURT or name in Pieces.HARBOUR or name in Pieces.SPANS or name in Pieces.RIMS or name in Pieces.COUNTRY or name in Pieces.VILLAGE:
            if name in ["Daisy","Fern","Poppy","Pumpkin","Strawberry","Pond","Lily","Reeds","Firepit","Footbridge","Boardwalk","Channel","Raised","Lotus","Marigold"]:
                eye=Vector3(3.,5.25,4.2)
            elif name in ["Tulip","Lupin","Lavender","Sunflower","Waterwheel","Jet","Swing","Bellflower","Windmill","Fence","Garland","Gate","Market","Vine","Pergola","Parasol"]:
                eye=Vector3(1.7,1.891,6.8)
            if name=="Plaza":eye=Vector3(0.,6.78,4.2)
            if name in ["Arcade","Cafe","Florist","Clocktower","Bakery","Townhouse"]:eye=Vector3(2.48,1.881,6.8)
            if name=="Bistro":eye=Vector3(6.,5.,4.61)
            if name=="Peony" or name=="Carrot": eye=Vector3(3.83,6.422,5.25)
            if name=="Lemon" or name=="Magnolia": eye=Vector3(1.724,1.226,6.27)
            if name in ["Daffodil","Foxglove","Wheat","Mint"]:eye=Vector3(1.7,1.9,6.8)
            if name in Pieces.SPANS: eye=Vector3(4.691,5.067,-9.41)
            if name=="Windtower": eye=Vector3(1.43,1.757,6.6)
            if name in ["Pier","Seabench","Skiff","Boathouse","Beacon"]: eye=Vector3(-5.,3.92,5.75)
            if name in Pieces.RIMS: eye=Vector3(4.,4.,5.8)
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
        if swatches:
            for tint in range(1,7):
                for part in [prop,partner,link]:
                    part.set_instance_shader_parameter("preview_dye",Pieces.PAINT[name]*8+tint)
                for frame in (6 if tint==1 else 2): await process_frame
                await RenderingServer.frame_post_draw
                var icon=viewport.get_texture().get_image()
                icon.convert(Image.FORMAT_RGBA8)
                icon.resize(128,128,Image.INTERPOLATE_LANCZOS)
                atlas.blit_rect(icon,Rect2i(0,0,128,128),Pieces.cell(index))
                index+=1
            print("Farbvarianten ",name)
            continue
        for i in 6: await process_frame
        await RenderingServer.frame_post_draw
        var file = PATH+name+".png"
        var error = viewport.get_texture().get_image().save_png(file)
        if error!=OK:
            push_error("Could not save icon ",file)
            quit(2)
            return
        print("Saved ",file)
    if swatches:
        if index!=Pieces.PAINT.size()*6 or not tray(atlas) or atlas.save_png(PATH+"Farben.png")!=OK:
            push_error("Unvollständige Farbpalette")
            quit(2)
            return
        print("Saved ",PATH+"Farben.png")
    viewport.queue_free()
    await process_frame
    quit()
