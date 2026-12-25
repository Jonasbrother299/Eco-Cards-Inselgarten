extends SceneTree

const ASSET := "res://assets/garden/"
const BOTANY := ["Lavender","Sunflower","Poppy","Bellflower","Tulip","Daisy","Hydrangea","Lupin","Fern",
	"Cherry","Apple","Maple","Fir","Willow","Currant","Pumpkin","Strawberry","Tomato"]
const BUILD := ["Boardwalk","Fence","Hedge","Pavilion","Swing","Greenhouse","Firepit","Windmill","Garland"]
const WATER := ["Spring","Channel","Pond","Lily","Reeds","Footbridge","Jet","Waterwheel","Spout"]
const LINKS := ["DeckLink","FenceLink","HedgeLink","GarlandLink","WaterLink"]
var bad := 0
var checks := 0
var distant_faces := 0
var near_faces := 0

func check(ok,label):
	if ok: checks+=1
	else:
		bad+=1
		push_error(label)

func _initialize():
	verify.call_deferred()

func verify():
	var flags := OS.get_cmdline_user_args()
	var tests=BOTANY+BUILD+WATER+LINKS
	if "flora" in flags: tests=BOTANY
	if "flowers" in flags: tests=BOTANY.slice(0,9)
	if "trees" in flags: tests=BOTANY.slice(9)
	if "build" in flags: tests=BUILD+LINKS.slice(0,4)
	if "water" in flags: tests=WATER+["WaterLink"]
	for kind in tests:
		var whole := 0
		var shape := Vector3.ZERO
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
			check(bounds.size.y<5.3 and bounds.size.x<3.8 and bounds.size.z<3.9,file+" zu groß")
			check(arrays[Mesh.ARRAY_NORMAL].size()==arrays[Mesh.ARRAY_VERTEX].size() and
				arrays[Mesh.ARRAY_COLOR].size()==arrays[Mesh.ARRAY_VERTEX].size(),file+" mit Licht und Farben")
			var invalid=0
			for i in arrays[Mesh.ARRAY_NORMAL].size():
				var n=arrays[Mesh.ARRAY_NORMAL][i]
				var v=arrays[Mesh.ARRAY_VERTEX][i]
				if not v.is_finite() or not n.is_finite() or n.length_squared()<.9: invalid+=1
			check(invalid==0,file+" mit "+str(invalid)+" ungültigen Normalen oder Positionen")
			if kind=="Footbridge":
				var clear=true
				for i in arrays[Mesh.ARRAY_VERTEX].size():
					var at=arrays[Mesh.ARRAY_VERTEX][i]
					var finish=arrays[Mesh.ARRAY_TEX_UV2][i]
					if int(finish.x) in [2,7] and absf(at.x)<.526 and absf(at.z)<.854 and at.y>.17-.088*at.z*at.z:
						clear=false
				check(clear,file+" Boden ohne Ufersteine oder Klee auf den Brettern")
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
			if kind in ["Pond","Lily","Reeds"]:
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
		if kind not in LINKS and "mesh" not in flags:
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
