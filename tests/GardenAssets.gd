extends SceneTree

const ASSET := "res://assets/garden/"
const BOTANY := ["Lavender","Sunflower","Poppy","Bellflower","Tulip","Daisy","Hydrangea","Lupin","Fern",
	"Cherry","Apple","Maple","Fir","Willow","Currant","Pumpkin","Strawberry","Tomato"]
const FLEX={"Lavender":24,"Sunflower":3,"Poppy":16,"Bellflower":9,"Tulip":11,"Daisy":22,"Hydrangea":7,"Lupin":8,"Fern":4,
	"Daffodil":9,"Cornflower":15,"Foxglove":4,"Peony":7,"Wheat":57,"Carrot":13,"Mint":14}
const BUILD := ["Boardwalk","Fence","Hedge","Pavilion","Swing","Greenhouse","Firepit","Windmill","Garland"]
const WATER := ["Spring","Channel","Pond","Lily","Reeds","Footbridge","Jet","Waterwheel","Spout"]
const BASICS := ["Oak","Moss","Flower","Mushroom","Birch","Stones","Lantern","Bench","Arbor","Well"]
const COURT := ["Cottage","Market","Pergola","Wall","Gate","Vine","Raised","Rose","Parasol"]
const HARBOUR := ["Iris","Lotus","Marigold","Windtower","Pier","Seabench","Skiff","Boathouse","Beacon"]
const VILLAGE := ["Plaza","Arcade","Townhouse","Bakery","Cafe","Bistro","Florist","FlowerCart","Clocktower"]
const COUNTRY := ["Daffodil","Cornflower","Foxglove","Peony","Magnolia","Lemon","Wheat","Carrot","Mint"]
const RIMS := ["RimChickweed","RimStar","RimCrocus","RimFeather","RimClover","RimPebble","RimWicker","RimTimber","RimLight"]
const SPANS := ["SpanFlat","SpanSide","SpanCorner"]
const BOXES := ["BoxPetunia","BoxLobelia","BoxViola","BoxBidens","BoxGeranium"]
const LINKS := ["DeckLink","FenceLink","HedgeLink","GarlandLink","WaterLink","WallLink","DeckJoint"]
# Row order of the icon sheet. IDs select the petal, roof, canvas or
# other finish to tint, in the same shader that renders an edited garden.
const PAINT := {
	"Bench":1,"Arbor":16,"Well":4,
	"Lavender":18,"Sunflower":18,"Poppy":18,"Bellflower":18,"Tulip":18,"Daisy":18,"Hydrangea":18,"Lupin":18,
	"Boardwalk":1,"Fence":1,"Pavilion":4,"Swing":31,"Greenhouse":4,"Windmill":29,"Garland":28,
	"Lily":46,"Footbridge":1,
	"Cottage":4,"Market":48,"Pergola":49,"Gate":47,"Rose":18,"Parasol":48,
	"Iris":46,"Lotus":46,"Marigold":46,"Windtower":29,"Pier":1,
	"Seabench":1,"Skiff":48,"Boathouse":4,"Beacon":48,
	"Daffodil":18,"Cornflower":18,"Foxglove":18,"Peony":18,"Magnolia":57,"Lemon":4,
	"Plaza":60,"Arcade":4,"Townhouse":4,"Bakery":4,"Cafe":48,"Bistro":48,
	"Florist":48,"FlowerCart":1,"Clocktower":4,
	"SpanSide":1
}
static func symbols():
	return BASICS+BOTANY+BUILD+WATER+COURT+HARBOUR+COUNTRY+VILLAGE+RIMS+["SpanSide"]
const COLUMNS=16
static func dimensions():
	var count=PAINT.size()*6+symbols().size()
	return Vector2i(COLUMNS,(count+COLUMNS-1)/COLUMNS)*128

static func cell(index):
	return Vector2i(index%COLUMNS,index/COLUMNS)*128

var bad := 0
var checks := 0
var distant_faces := 0
var near_faces := 0

func check(ok,label):
	if ok: checks+=1
	else:
		bad+=1
		push_error(label)

func colour_sheet():
	if not ResourceLoader.exists(ASSET+"Farben.png"):
		check(false,"Keine Farbvarianten im Werkzeugkasten")
		return
	var sheet=load(ASSET+"Farben.png").get_image()
	# One BC7 byte per pixel plus the mip levels and final partial blocks.
	check(sheet.get_data_size()<=dimensions().x*dimensions().y*4/3+512 and sheet.get_data_size()<9*1024*1024,
		"Die vorberechnete Werkzeugpalette bleibt mit Verkleinerungsstufen unter neun MiB")
	if sheet.is_compressed():sheet.decompress()
	check(sheet.get_size()==dimensions(),"Eine Palette für Farben und alle normalen Werkzeuge")
	check(sheet.has_mipmaps(),"Eigene Verkleinerungsstufen für den Plan")
	if sheet.get_size()!=dimensions():return
	# Verify silhouettes against the bake. A fully transparent BC7
	# block can decode with one 8-bit step of alpha in its padding.
	var source=Image.new()
	check(source.load_png_from_buffer(FileAccess.get_file_as_bytes(ASSET+"Farben.png"))==OK and
		source.get_size()==sheet.get_size(),"Verlustfreier Entwurf mit unveränderten Maßen")
	var tray=symbols()
	var icons={}
	for i in tray.size():
		var idx=PAINT.size()*6+i
		var at=cell(idx)
		var card=sheet.get_region(Rect2i(at,Vector2i(128,128)))
		var area=card.get_used_rect()
		check(maxi(area.size.x,area.size.y)>=61,"Bild im Plan für "+tray[i])
		icons[hash(card.get_data())]=true
	check(tray.size()==92 and icons.size()==tray.size(),"Eigene Symbole für alle Pflanzen, Gebäude, Einfassungen und die Eiche")
	var row=0
	for kind in PAINT:
		var swatches={}
		for i in 6:
			var at=cell(row*6+i)
			var card=sheet.get_region(Rect2i(at,Vector2i(128,128)))
			var area=source.get_region(Rect2i(at,Vector2i(128,128))).get_used_rect()
			var padding=0.
			for n in 128:
				padding=maxf(padding,maxf(card.get_pixel(n,0).a,card.get_pixel(n,127).a))
				padding=maxf(padding,maxf(card.get_pixel(0,n).a,card.get_pixel(127,n).a))
			check(padding<=1.01/255.,"Durchsichtige Kanten nach dem Packen von "+kind+" "+str(i+1))
			check(area.position.x>=1 and area.position.y>=1 and area.end.x<128 and area.end.y<128 and
				maxi(area.size.x,area.size.y)>=66,"Farbvorschau von "+kind+" "+str(i+1))
			swatches[hash(card.get_data())]=true
		check(swatches.size()==6,"Sechs unterschiedliche Farbvorschauen von "+kind)
		row+=1

# New leaves move around their own stem. A negative secondary UV stores
# a second pose in the same mesh, including the low-detail island pieces.
const MOTION = {"Sunflower":2,"Poppy":1,"Bellflower":1,"Tulip":1,"Daisy":1,
	"Daffodil":2,"Cornflower":1,"Foxglove":2,"Peony":1,"Magnolia":5,"Lemon":3,"Carrot":3,
	"Cherry":5,"Apple":3,"Currant":3,"Pumpkin":4,"Strawberry":3,"Tomato":3}

# A single compact pivot per plant keeps the pollen, the bud and the stem
# together when the player passes. It must survive the change in detail.
func pivots(kind,arrays,half=false):
	var anchors={}
	var data=arrays[Mesh.ARRAY_CUSTOM0]
	var points=arrays[Mesh.ARRAY_VERTEX]
	if not data is PackedByteArray or data.size()!=4*points.size():
		check(false,kind+" braucht eine Wurzel und Biegsamkeit in vier Bytes pro Punkt")
		return anchors
	var bad_tip=0
	for i in points.size():
		var packed=data.decode_u32(4*i)
		var flex=(packed>>16)&255
		var material=roundi(arrays[Mesh.ARRAY_TEX_UV2][i].x)
		if flex==0:
			if kind!="Carrot" or material not in [2,26]:bad_tip+=1
			continue
		var foot=Vector3((data[4*i]/255.-.5)*2.12,data[4*i+3]/255.-.5,(data[4*i+1]/255.-.5)*2.12)
		var p=points[i]
		if Vector2(foot.x,foot.z).length()>1.037 or absf(foot.y)>.295 or flex<52 or \
				(half and foot.z<.041) or (kind=="Carrot" and material in [2,26]):
			bad_tip+=1
		anchors[packed]=minf(anchors.get(packed,2.),p.distance_to(foot))
	var count=FLEX[kind]
	if half:count=5 if kind=="Carrot" else ceili(count*.5)
	check(bad_tip==0 and anchors.size()==count,kind+" mit "+str(anchors.size())+" eigenen Drehpunkten, Fehler "+str(bad_tip))
	for distance in anchors.values():
		if distance>.127:
			check(false,kind+" Stängel setzt neben der Wurzel an "+str(distance))
			break
	return anchors

func village_shape(kind,file,arrays,bounds,faces,detail):
	var styles={}
	var racks={}
	var centres={}
	var clocks={}
	var pads={}
	var sides={}
	for i in arrays[Mesh.ARRAY_VERTEX].size():
		var vertex=arrays[Mesh.ARRAY_VERTEX][i]
		var uv=arrays[Mesh.ARRAY_TEX_UV2][i]
		var paint=roundi(uv.x)
		styles[paint]=true
		if paint in [50,65,67,69]:
			var id=roundi(uv.y)
			var origin=arrays[Mesh.ARRAY_TEX_UV][i]
			var anchor=Vector3(origin.x,(uv.y-id)*4,origin.y)
			racks[id]=true
			if not centres.has(id):centres[id]=anchor
			if anchor.distance_to(centres[id])>.0035 or anchor.y<.31 or anchor.y>1.512 or absf(anchor.x)>1. or absf(anchor.z)>1.11:
				check(false,file+" unterbrochene Lieferanimation "+str(id)+" ab "+str(anchor))
				return
		if paint==61 or paint==62:clocks[Vector2i(paint,roundi(uv.y))]=true
		if kind=="Plaza" or kind=="Arcade":
			if paint==60 and uv.y>=1. and uv.y<=6.:sides[roundi(uv.y)]=true
			if vertex.y<.14:
				for side in 6:
					if Vector2(vertex.x,vertex.z).dot(Vector2.from_angle(PI/6+PI*side/3))>1.063:pads[side]=true
			if kind=="Arcade" and vertex.y>.15 and vertex.y<1.78 and absf(vertex.x)<.49:
				check(false,file+" Pfeiler versperrt den Weg "+str(vertex))
				return
	if kind=="Plaza" or kind=="Arcade":
		check(styles.has(60) and pads.size()==6 and sides.size()==6,file+" bis an alle sechs Kanten gepflastert")
	if kind=="Plaza":
		check(bounds.end.y>.101 and bounds.end.y<.15 and faces<=(1350 if detail else 270),file+" über den Steinen ohne zusätzliche Wegverbindungen")
	elif kind=="Arcade":
		check(styles.has(63) and styles.has(64) and bounds.end.y>2.66 and bounds.size.x>1.92,file+" mit Laterne unter dem Bogen")
	elif kind=="Clocktower":
		check(clocks.size()==8 and styles.has(6) and styles.has(66) and bounds.end.y>4.06,file+" vier Zifferblätter mit Zeigern und Glocke")
	elif kind in ["Bakery","Cafe","Townhouse","Florist"]:
		check(styles.has(1) and styles.has(3) and styles.has(6) and bounds.end.y>2.28,file+" mit Gebälk, Putz und Abendlicht")
	if kind=="Bakery": check(racks.has(0) and styles.has(51) and styles.has(68),file+" mit Broten, Feuer und rauchendem Kamin")
	if kind in ["Cafe","Bistro","Florist","FlowerCart"]:
		check(racks.has(0) and racks.has(1) and racks.has(2),file+" mit drei Lieferungen")
	if kind in ["Florist","FlowerCart"]: check(styles.has(65) and styles.has(69),file+" mit Blütenfarben aus dem Garten")
	if kind=="Bistro": check(bounds.size.y>1.04 and bounds.size.z>1.53,file+" mit zwei Stühlen")

func seasonal_shape(kind,file,arrays):
	var points=arrays[Mesh.ARRAY_VERTEX]
	var tags=arrays[Mesh.ARRAY_TEX_UV2]
	var tangent=arrays[Mesh.ARRAY_TEX_UV]
	var expected=MOTION[kind]
	var count=0
	var anchored=0
	var tilt=0
	var farthest=0.
	var valid=true
	var foliage=0
	for i in points.size():
		if tags[i].y>-.5:continue
		var stage=-roundi(tags[i].y)
		var d=Vector3(tangent[i].x,tags[i].y+stage,tangent[i].y)
		var folded=points[i]+d
		if kind=="Magnolia" and stage==6:foliage+=1
		elif stage!=expected:valid=false
		if not folded.is_finite() or folded.y<-.073 or d.length()>.61:
			valid=false
		farthest=maxf(farthest,d.length())
		if d.length()<.001:anchored+=1
		if absf(tags[i].x-roundf(tags[i].x))>.001:tilt+=1
		count+=1
	check(valid and count>=48 and farthest>.027,file+" mit zweiter Pose im selben Modell "+str([count,farthest]))
	if kind=="Magnolia":check(foliage>64 and count>foliage+97,file+" Blätter und Blüten mit eigenem Jahreslauf")
	if expected==1:check(anchored>=9,file+" Blüten bleiben im Stängel verankert")
	if expected<=2:check(tilt>21,file+" Licht folgt den Blütenblättern")

func freed_boat():
	if not ResourceLoader.exists(ASSET+"Voyage.res"):
		check(false,"Kein Boot für die Ausfahrt")
		return
	var river=load(ASSET+"Voyage.res")
	check(river is ArrayMesh and river.get_surface_count()==1 and river.surface_get_array_index_len(0)/3<=3100,
		"Ein Modell mit Riemen und Kielwasser")
	var tags=river.surface_get_arrays(0)[Mesh.ARRAY_TEX_UV2]
	var points=river.surface_get_arrays(0)[Mesh.ARRAY_VERTEX]
	var oars={}
	var glow=0
	var foam=0
	var walls=0
	var beam=0.
	var grip=0.
	var deep=0.
	for i in points.size():
		var p=points[i]
		var tag=roundi(tags[i].x)
		if tag==54:
			oars[roundi(tags[i].y)]=true
			grip=maxf(grip,absf(p.x))
		if tag==55:foam+=1
		if tag==48 or tag==52:
			walls+=1
			beam=maxf(beam,absf(p.x))
			deep=minf(deep,p.y)
		if tag==48:glow+=1
	# Cast through the actual floor strips, including the stern and bow.
	# Even when the hull rolls, the sole must sit above the waterline.
	var indexes=river.surface_get_arrays(0)[Mesh.ARRAY_INDEX]
	var lowest=INF
	for j in range(-9,10):
		for x in [-.44,0.,.44]:
			var z=j*.09
			var w=.387*(1.-.547*z*z-.43*pow(maxf(0.,z),3))
			var origin=Vector3(x*w,.38,z)
			var floor_y=-1.
			for i in range(0,indexes.size(),3):
				if roundi(tags[indexes[i]].x)!=52:continue
				var hit=Geometry3D.ray_intersects_triangle(origin,Vector3.DOWN,
						points[indexes[i]],points[indexes[i+1]],points[indexes[i+2]])
				if hit!=null:floor_y=maxf(hit.y,floor_y)
			lowest=minf(lowest,floor_y)
	check(lowest>.081,"Ein durchgehender, trockener Boden im Ruderboot "+str(lowest))
	check(oars.size()==2 and oars.has(-1) and oars.has(1) and grip>1.113,"Zwei schwenkbare Ruder um die Dollen")
	check(foam>72 and walls>450 and glow>250 and beam<.453 and deep<-.103,
		"Offener Rumpf am Wasser mit Anstrich, schmal genug für die Pfosten "+str(beam))

# Hinges are signed local distances. Sweep the leaves around their
# physical pins and verify the clear channel against the moving oars.
func span_mesh(kind,file,arrays,bounds):
	var pts=arrays[Mesh.ARRAY_VERTEX]
	var tags=arrays[Mesh.ARRAY_TEX_UV2]
	var base=[7.5,sqrt(39.)*1.25,sqrt(48.)*1.25][SPANS.find(kind)]
	var mid=14.038-base
	var left=0
	var right=0
	var fixtures=0
	var seats=0
	var low=10.
	var high=0.
	var clearance=100.
	var valid=true
	for i in pts.size():
		var a=pts[i]
		var hinge=tags[i].y
		if absf(hinge)<.001:
			if roundi(tags[i].x)==14:fixtures+=1
			if a.z>1.25*base+.3 and a.y>1.19:seats+=1
			if a.y<2.1:clearance=minf(clearance,absf(a.z-mid))
			continue
		if absf(absf(hinge)+signf(hinge)*1.94-mid)>.003:valid=false
		if hinge>0:left+=1
		else:right+=1
		var pivot=Vector3(0,.456,absf(hinge))
		var p=pivot+(a-pivot).rotated(Vector3.RIGHT,-signf(hinge)*1.465)
		if p.y<2.1:clearance=minf(clearance,absf(p.z-mid))
		low=minf(low,p.y)
		high=maxf(high,p.y)
	check(valid and left>170 and right>170,file+" mit zwei Klappen um eigene Achsen")
	check(high>2.32 and low>-.015 and clearance>1.423,file+" freier Fluss bei geöffneten Klappen "+str([high,low,clearance]))
	check(fixtures>=38 and seats>14,file+" Laternen und Bank")
	check(bounds.position.z<-.42 and absf(bounds.end.z-1.25*base-1.085)<.16 and
		bounds.position.y<-.34 and bounds.size.x<2.37,file+" reicht genau zum Gegenüber "+str(bounds))
	# Probe the centre line from the garden to the foot of the seat.
	var faces=arrays[Mesh.ARRAY_INDEX]
	var holes=0
	for k in range(5,roundi((base*1.25-.09)*10)):
		var h=-5.
		var z=k*.1
		for dz in [-.028,0.,.028]:
			var p=Vector3(.108,1.35,z+dz)
			for i in range(0,faces.size(),3):
				var a=pts[faces[i]]
				if absf(a.z-z)>1.8:continue
				var hit=Geometry3D.ray_intersects_triangle(p,Vector3.DOWN,a,pts[faces[i+1]],pts[faces[i+2]])
				if hit!=null:h=maxf(h,hit.y)
		var deck=.107+.399*clampf((z-.58)/2.05,0.,1.)
		if absf(h-deck)>.067:holes+=1
	check(holes==0,file+" durchgehende Lauffläche, Lücken "+str(holes))

func _initialize():
	verify.call_deferred()

func verify():
	for parameter in ["garden_foot","garden_wake"]:
		var state=ProjectSettings.get_setting("shader_globals/"+parameter,{})
		check(state.get("type","")=="vec4" and state.get("value",null)==Vector4.ZERO,
			"Ein gemeinsamer Schritt, in Waldpartien ohne Druck auf das Gras")
	var sky=ProjectSettings.get_setting("shader_globals/garden_sky",{})
	check(sky.get("type","")=="vec2" and sky.get("value",null)==Vector2.ZERO,
		"Eine gemeinsame Dämmerung und Niederschlagsstärke für alle Gartengruppen")
	for name in ["garden","botany","canopy","joinery","waterworks","courtyard","harbour","village","edging"]:
		var shader=load("res://shaders/"+name+".gdshader")
		var separate=shader.get_shader_uniform_list().filter(func(x):return x.name in ["dusk","shower"])
		check(separate.is_empty(),name+" braucht beim Wetterwechsel keine eigenen Aktualisierungen")
	var flags := OS.get_cmdline_user_args()
	if flags.is_empty() or "swatches" in flags:colour_sheet()
	if flags.is_empty() or "voyage" in flags:freed_boat()
	var halves=FLEX.keys().map(func(kind):return "Half"+kind)
	var tests=BOTANY+BUILD+WATER+COURT+HARBOUR+COUNTRY+VILLAGE+LINKS+RIMS+BOXES+SPANS+halves
	if "boxes" in flags: tests=BOXES
	if "spans" in flags: tests=SPANS
	if "voyage" in flags: tests=[]
	if "harbour" in flags: tests=HARBOUR
	if "marsh" in flags: tests=HARBOUR.slice(0,3)
	if "wharf" in flags: tests=HARBOUR.slice(3)
	if "village" in flags: tests=VILLAGE
	if "square" in flags: tests=VILLAGE.slice(0,2)
	if "row" in flags: tests=["Townhouse","Clocktower"]
	if "bread" in flags: tests=VILLAGE.slice(3,6)
	if "bistro" in flags: tests=["Bistro"]
	if "oven" in flags: tests=["Bakery"]
	if "cafe" in flags: tests=["Cafe"]
	if "flowercart" in flags: tests=VILLAGE.slice(6,8)
	if "country" in flags: tests=COUNTRY
	if "fresh" in flags: tests=COUNTRY.slice(0,4)
	if "orchard" in flags: tests=COUNTRY.slice(4,6)
	if "harvest" in flags: tests=COUNTRY.slice(6)
	if "rims" in flags: tests=RIMS
	if "court" in flags: tests=COURT+["WallLink"]
	if "flora" in flags: tests=BOTANY
	if "flowers" in flags: tests=BOTANY.slice(0,9)
	if "bend" in flags: tests=FLEX.keys()
	if "halves" in flags: tests=halves
	if "trees" in flags: tests=BOTANY.slice(9)
	if "build" in flags: tests=BUILD+LINKS.slice(0,4)+["DeckJoint"]
	if "water" in flags: tests=WATER+["WaterLink"]
	for kind in tests:
		var whole := 0
		var shape := Vector3.ZERO
		var roots={}
		for lod in ["","-Insel"]:
			var file=ASSET+kind+lod+".res"
			if not ResourceLoader.exists(file):
				check(false,"Kein platzierbares Modell für "+kind+lod)
				continue
			var mesh=load(file)
			check(mesh is ArrayMesh and mesh.get_surface_count()==1,file+" mit einer zusammenhängenden Zeichenfläche")
			var faces=mesh.surface_get_array_index_len(0)/3
			var arrays=mesh.surface_get_arrays(0)
			var bounds=mesh.get_aabb()
			check(bounds.position.is_finite() and bounds.size.is_finite() and bounds.size.y>.015 and bounds.size.x>.12 and bounds.size.z>.11,file+" ohne Ausdehnung")
			check(bounds.position.y<.30 or kind=="GarlandLink",file+" schwebt")
			check(bounds.size.y<5.3 and bounds.size.x<3.8 and bounds.size.z<(12.68 if kind in SPANS else 4.94 if kind in HARBOUR else 3.9),file+" zu groß")
			check(arrays[Mesh.ARRAY_NORMAL].size()==arrays[Mesh.ARRAY_VERTEX].size() and
				arrays[Mesh.ARRAY_COLOR].size()==arrays[Mesh.ARRAY_VERTEX].size(),file+" mit Licht und Farben")
			var invalid=0
			for i in arrays[Mesh.ARRAY_NORMAL].size():
				var n=arrays[Mesh.ARRAY_NORMAL][i]
				var v=arrays[Mesh.ARRAY_VERTEX][i]
				if not v.is_finite() or not n.is_finite() or n.length_squared()<.9: invalid+=1
			check(invalid==0,file+" mit "+str(invalid)+" ungültigen Normalen oder Positionen")
			if kind in SPANS:span_mesh(kind,file,arrays,bounds)
			if kind in MOTION:seasonal_shape(kind,file,arrays)
			if kind in VILLAGE: village_shape(kind,file,arrays,bounds,faces,lod=="")
			if kind in FLEX or kind in halves:
				var crop=kind.trim_prefix("Half")
				var found=pivots(crop,arrays,kind in halves)
				if kind in halves:
					var complete=load(ASSET+crop+lod+".res")
					var ratio=faces*3./complete.surface_get_array_index_len(0)
					check(ratio>=.25 and ratio<=.78,"Eine Beetseite • "+kind+lod+" "+str(ratio))
				if lod=="":roots=found
				else:check(roots.keys().all(func(k):return found.has(k)),kind+" unveränderte Wurzeln auf der ganzen Insel")
			if kind in COUNTRY:
				var styles={}
				var mobile={}
				for i in arrays[Mesh.ARRAY_VERTEX].size():
					var detail=arrays[Mesh.ARRAY_TEX_UV2][i]
					styles[roundi(detail.x)]=true
					if detail.y<-.5:mobile[arrays[Mesh.ARRAY_VERTEX][i]]=true
				if kind in COUNTRY.slice(0,4):
					check(styles.has(18) and styles.has(17) and styles.has(45),
						file+" mit drei getrennten Farben für Blütenblätter, Mitte und Grün")
					check(bounds.end.y>.64 and bounds.end.y<1.998 and bounds.size.x>1. and bounds.size.z>1.,
						file+" als Beet mit eigenem Umriss "+str(bounds))
					check(mobile.size()>=(92 if lod!="" else 711),file+" ausgearbeitete Blumen "+str(mobile.size()))
					check(faces<=(820 if lod!="" else 7800),file+" im Budget für dicht bepflanzte Gärten")
				if kind=="Magnolia":
					check(styles.has(19) and styles.has(57) and styles.has(20) and bounds.end.y>2.65,
						file+" Astwerk mit Blüten und grüner Sommerkrone")
				if kind=="Lemon":
					check(styles.has(19) and styles.has(22) and styles.has(24) and bounds.end.y>1.79,
						file+" Zitrusfrüchte in immergrünem Laub")
				if kind=="Wheat":
					check(styles.has(58) and styles.has(59) and bounds.end.y>1.02 and bounds.size.x>1.33 and bounds.size.z>1.33,
						file+" Halme und volle Ähren im Wind")
				if kind=="Carrot":
					# Every root must extend into a furrow even in its
					# smallest pose, with the tops still visible in summer.
					var seeds={}
					for i in arrays[Mesh.ARRAY_VERTEX].size():
						var uv=arrays[Mesh.ARRAY_TEX_UV2][i]
						if roundi(uv.x)!=26:continue
						var tip=arrays[Mesh.ARRAY_VERTEX][i]
						var offset=arrays[Mesh.ARRAY_TEX_UV][i]
						var bud=tip+Vector3(offset.x,uv.y+3.,offset.y)
						var row=roundi(tip.z/.487)
						var key=Vector2i(roundi((tip.x+.1715*absi(row))/.343),row)
						var x=bud.x/(.91 if key.y==0 else .736)
						var z=(bud.z-.487*key.y)/.298
						var ground=.154*sqrt(maxf(0,1.-x*x-z*z))
						var h=bud.y-ground
						seeds[key]=minf(seeds.get(key,1.),h)
					var rooted=0
					for i in seeds.values():
						if i<-.01:rooted+=1
					check(rooted==13 and seeds.size()==13,file+" dreizehn Wurzeln bleiben in den Reihen "+str(rooted))
					check(styles.has(26) and styles.has(17) and bounds.end.y>.443 and bounds.position.y<.021,
						file+" Möhrengrün über Wurzeln und Pflanzreihen")
				if kind=="Mint":
					check(styles.has(17) and styles.has(18) and bounds.end.y>.599 and bounds.size.x>1.21,
						file+" mehrere blühende Triebe mit Laub")
			if kind in HARBOUR:
				var styles={}
				for uv in arrays[Mesh.ARRAY_TEX_UV2]:styles[roundi(uv.x)]=true
				if kind in ["Iris","Lotus","Marigold"]:
					check(styles.has(46) and styles.has(17) and styles.has(45),file+" mit Blüten, Stängeln und Blütenstaub")
					check(bounds.end.y>.5 and bounds.end.y<1.91,file+" über der Wasserfläche")
				elif kind=="Windtower":
					check(styles.has(50),file+" mit Mehl aus bewässerten Weizenfeldern")
					check(styles.has(29) and styles.has(30) and styles.has(4) and bounds.end.y>=3.55,
						file+" vier Tuchflügel, ein Drehkreuz und ein eigenes Dach")
				else:
					check(bounds.position.z<-.42 and bounds.end.z>2.65 and bounds.position.y<-.42 and
						bounds.size.x<=2.05 and styles.has(1),file+" trägt über die Steinkante und steht im Wasser")
					if kind=="Seabench":check(bounds.end.y>1.1,file+" mit Rückenlehne")
					if kind in ["Skiff","Boathouse"]:check(styles.has(52) and styles.has(48),file+" mit schaukelndem Rumpf")
					if kind=="Beacon":check(styles.has(14) and styles.has(48) and styles.has(53) and bounds.end.y>3.9,
						file+" mit drehender Leuchte und farbigem Ring")
			if kind in BOXES:
				var styles={}
				var shoots={}
				var trails=0
				for i in arrays[Mesh.ARRAY_VERTEX].size():
					var at=arrays[Mesh.ARRAY_VERTEX][i]
					var finish=arrays[Mesh.ARRAY_TEX_UV2][i]
					styles[roundi(finish.x)]=true
					if roundi(finish.x) in [17,18,45]:
						shoots[roundi(finish.y*10)]=true
						if at.z>.09 and at.y<-.062:trails+=1
				check(styles.has(1) and styles.has(17) and styles.has(18) and styles.has(45),
					file+" Holz, Blattgrün, Blüten und Staubgefäße")
				check(shoots.size()>=4 and trails>4,file+" mit zeitversetzten und hängenden Trieben")
				check(faces<=(238 if lod!="" else 2550),file+" als kleine Ergänzung am Gebäude")
				check(bounds.position.x<-.309 and bounds.end.x>.309 and bounds.position.z<-.072 and
					bounds.end.z<.305 and bounds.size.x<.939 and bounds.end.y<=.41 and bounds.end.y>.14 and
					bounds.position.y>=-.394 and bounds.position.y<-.118,file+" passt ans Fenster "+str(bounds))
			if kind in RIMS:
				var styles={}
				for uv in arrays[Mesh.ARRAY_TEX_UV2]:styles[roundi(uv.x)]=true
				check(faces<=(148 if lod!="" else 1080),file+" mit wenigen Dreiecken je Beetseite")
				check(bounds.position.x<-.486 and bounds.end.x>.486 and bounds.size.x<1.375 and
					bounds.size.z<=.41 and bounds.end.y<=.57 and bounds.end.y>.125 and bounds.position.y<=.022,
					file+" niedrig am Feldrand und im Gras verwurzelt")
				if kind in RIMS.slice(0,5):
					check(styles.has(17) and styles.has(18),file+" getrennte Blätter und Blüten für den Wind")
				if kind=="RimLight":
					check(styles.has(14) and styles.has(15) and styles.has(5),file+" beleuchtetes Glas, Kerze und Halter")
			if kind=="Tulip":
				var cup={}
				var stamens=0
				for i in arrays[Mesh.ARRAY_VERTEX].size():
					var tag=arrays[Mesh.ARRAY_TEX_UV2][i]
					if tag.y<-.5:cup[arrays[Mesh.ARRAY_VERTEX][i]]=true
					if roundi(tag.x)==45:stamens+=1
				if lod=="":
					check(stamens>110,file+" mit eigenen Staubgefäßen im Kelch")
					check(cup.size()>=770,file+" gebogene und überlappende Blütenblätter")
				else:check(cup.size()>=141 and faces<=600,file+" Kelche in der Übersicht")
			if kind=="Bellflower":
				if lod=="":
					var lips={}
					for i in arrays[Mesh.ARRAY_VERTEX].size():
						if arrays[Mesh.ARRAY_TEX_UV2][i].y<-.5:lips[arrays[Mesh.ARRAY_VERTEX][i]]=true
					check(lips.size()>=860,file+" gerundete Röhren mit fünf nach außen gebogenen Spitzen")
				else:check(faces<=790,file+" vereinfachte Stempel und Staubgefäße")
			if kind in PAINT:
				var present=false
				for attr in arrays[Mesh.ARRAY_TEX_UV2]:
					if roundi(attr.x)==PAINT[kind]:
						present=true
						break
				check(present,file+" mit passender Oberfläche zum Färben")
			if kind in ["Daisy","Poppy","Sunflower","Bellflower"]:
				var pollen=false
				for attr in arrays[Mesh.ARRAY_TEX_UV2]:
					if roundi(attr.x)==45:pollen=true
				check(pollen,file+" Zentrum der Blüte bleibt beim Färben erhalten")
			if kind in ["Market","Gate","Vine","Rose","Cottage","Parasol","Pergola","Raised"]:
				var parts={}
				var stocks={}
				for uv in arrays[Mesh.ARRAY_TEX_UV2]:
					parts[roundi(uv.x)]=true
					if roundi(uv.x)==50:stocks[roundi(uv.y)]=true
				if kind=="Market":check(stocks.size()==3,file+" mit drei Körben zum Füllen")
				if kind=="Cottage":check(parts.has(51) and parts.has(6),file+" mit Rauch und Fenstern")
				if kind=="Vine":check(parts.has(22),file+" mit Trauben")
				if kind=="Raised":check(parts.has(26),file+" mit Gemüse")
				if kind=="Gate":
					var left=false
					var right=false
					for j in arrays[Mesh.ARRAY_VERTEX].size():
						var uv=arrays[Mesh.ARRAY_TEX_UV2][j]
						if roundi(uv.x)!=47:continue
						if uv.y<-.5:left=true
						if uv.y>.5:right=true
					check(left and right,file+" mit zwei Scharnieren")
			if kind=="Footbridge":
				var clear=true
				for i in arrays[Mesh.ARRAY_VERTEX].size():
					var at=arrays[Mesh.ARRAY_VERTEX][i]
					var finish=arrays[Mesh.ARRAY_TEX_UV2][i]
					if int(finish.x) in [2,7] and absf(at.x)<.526 and absf(at.z)<.854 and at.y>.17-.088*at.z*at.z:
						clear=false
				check(clear,file+" Boden ohne Ufersteine oder Klee auf den Brettern")
			if kind=="DeckJoint":
				check(faces<=(155 if lod=="" else 30) and bounds.size.x>.72 and bounds.size.z>.68 and
					bounds.end.y>=.105 and bounds.end.y<=.134 and bounds.position.y<=.032,
					file+" schließt nur die Fugen der drei Wege und liegt über den Nägeln")
			if kind in ["Boardwalk","DeckLink"]:
				var tones={}
				var brightness=0.
				var number=0
				for i in arrays[Mesh.ARRAY_VERTEX].size():
					var at=arrays[Mesh.ARRAY_VERTEX][i]
					if at.y<.071 or arrays[Mesh.ARRAY_TEX_UV2][i].x!=1.:continue
					var color=arrays[Mesh.ARRAY_COLOR][i]
					tones[color]=true
					brightness+=color.g
					number+=1
				check(tones.size()>=4 and number>0 and brightness/number<.515 and brightness/number>.31,
					file+" mit verschiedenfarbigen, geölten Bohlen "+str(brightness/maxi(number,1)))
			if kind in ["Pond","Lily","Reeds","Iris","Lotus","Marigold"]:
				var top=0
				var bank={}
				for i in arrays[Mesh.ARRAY_VERTEX].size():
					var at=arrays[Mesh.ARRAY_VERTEX][i]
					var finish=arrays[Mesh.ARRAY_TEX_UV2][i]
					if is_equal_approx(finish.x,34) and absf(at.x)+absf(at.z)<.001 and at.y>.06:
						top+=1
					if is_equal_approx(finish.x,2) and finish.y>=8:bank[int(finish.y)-8]=true
				check(top>=1 and bank.size()==24,file+" mit radialer Oberfläche und 24 einzeln anpassbaren Ufersteinen")
			if kind in ["Cherry","Apple","Maple","Willow"]:
				var leaves:=0
				var valid:=true
				for i in arrays[Mesh.ARRAY_TEX_UV2].size():
					if arrays[Mesh.ARRAY_TEX_UV2][i].y<=.5:continue
					var uv=arrays[Mesh.ARRAY_TEX_UV][i]
					leaves+=1
					if uv.x<0 or uv.y<0 or uv.x>1 or uv.y>1: valid=false
				check(leaves>=96 and valid,file+" mit Blattgruppen auch in der Übersicht")
			if lod.is_empty():
				whole=faces
				shape=bounds.size
				near_faces+=faces
				check(whole>=8 and whole<=9900,file+" im Budget bis 9.900 Dreiecke")
			else:
				distant_faces+=faces
				check(faces<=1450 and faces<=whole,file+" bleibt unter 1.450 Dreiecken")
				check(abs(shape.y-bounds.size.y)<maxf(.27,shape.y*.25),file+" wechselt die Höhe zu stark")
			if "verbose" in flags: print("TEST ",kind,lod," ",faces," · ",bounds.size)
		if kind not in halves and kind not in LINKS and (kind not in SPANS or kind=="SpanSide") and kind not in BOXES and "mesh" not in flags:
			var icon=ASSET+kind+".png"
			if not ResourceLoader.exists(icon):
				check(false,"Werkzeug ohne Vorschau "+kind)
				continue
			var image=load(icon).get_image()
			if image.is_compressed():image.decompress()
			var used=image.get_used_rect()
			check(used.position.x>=1 and used.position.y>=1 and used.end.x<image.get_width() and used.end.y<image.get_height(),
				kind+" im Vorschaubild abgeschnitten "+str(used))
			check(maxi(used.size.x,used.size.y)>=image.get_width()*.61,kind+" im Vorschaubild zu klein "+str(used))
	print("TEST Flächen ",near_faces," nah, ",distant_faces," fern")
	if bad==0:print("PASS ",checks," Modellprüfungen")
	else: print("FAIL ",bad," Modellprüfungen")
	quit(0 if bad==0 else 1)
