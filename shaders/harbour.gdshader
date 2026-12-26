shader_type spatial;
render_mode cull_disabled, diffuse_lambert_wrap, specular_schlick_ggx;
#include "atelier.gdshaderinc"
#include "delivery.gdshaderinc"

// Shared between stationary craft. An outing replaces exactly one
// moored hull by an independently culled mesh with moving oars.
uniform vec3 departure=vec3(0.);
uniform vec2 ferry=vec2(0.);
instance uniform vec4 rowing=vec4(0.);

void vertex() {
	finish=int(round(UV2.x));
	course=UV2.y;
	point=VERTEX;
	slope=NORMAL.y;
	bool trip=rowing.w>.5;
	phase=dot(trip?departure.xy:MODEL_MATRIX[3].xz,vec2(.781,1.494));
	int ink=preview_dye>0?preview_dye:int(round(INSTANCE_CUSTOM.z));
	pigment=stain(pow(max(COLOR.rgb,vec3(.001)),vec3(2.2)),finish,ink);
	float t=garden_clock;
	if (abs(course)>3. && departure.z>.5 && !gallery) {
		// Independent leaf meshes would multiply the number of draws.
		// The sign identifies the bank. Include all bolts, balusters and
		// exposed gears in the same rigid rotation around their axle.
		float hinge=abs(course);
		float side=sign(course);
		vec2 centre=MODEL_MATRIX[3].xz+MODEL_MATRIX[2].xz*(hinge+side*1.94);
		float open=1.-smoothstep(2.249,5.368,distance(ferry,centre));
		vec2 pivot=vec2(.456,hinge);
		mat2 lift=bend(-side*1.465*open);
		VERTEX.yz=pivot+lift*(point.yz-pivot);
		NORMAL.yz=lift*NORMAL.yz;
		slope=NORMAL.y;
	} else if (!gallery && (finish==29 || finish==30)) {
		// All four sails share one angular velocity, including the hub.
		// The phase offsets neighbouring mills without a separate timer.
		float angle=t*.763+phase+.219*sin(.671*t+phase)+.083*sin(1.37*t);
		mat2 spin=bend(-angle);
		vec2 pivot=vec2(0.,2.357);
		VERTEX.xy=pivot+spin*(point.xy-pivot);
		NORMAL.xy=spin*NORMAL.xy;
		if (finish==29) VERTEX.z+=.011*sin(t*3.71+point.y*7.)*(1.+SHOWER);
	} else if (finish==55) {
		// Narrow bow waves and white streaks separate towards the stern.
		float life=fract(abs(course)+rowing.x*.838);
		float power=rowing.y*rowing.z;
		float scale=power*smoothstep(0.,.16,life)*(1.-smoothstep(.59,1.,life));
		VERTEX.xz=point.xz*scale+vec2(sign(course)*(.411+.551*life),.514-life*3.86);
		VERTEX.y+=.015*sin(life*28.+phase);
	} else if (finish==56) {
		float beat=fract(rowing.x*.586);
		float seed=fract(abs(course));
		float life=fract(beat-.343-.103*seed);
		float size=clamp(1.-life*4.78,0.,1.)*rowing.y*rowing.z;
		VERTEX*=size;
		VERTEX.x+=sign(course)*(1.054+life*(1.112+seed));
		VERTEX.z+=-.158-1.89*life-.199*seed;
		VERTEX.y+=.083+life*(2.118+.183*seed)-10.348*life*life;
	} else if (!gallery && (finish==52 || finish==54 || (finish==48 && course>0.))) {
		// Rigid heave, pitch and roll around the centre of buoyancy.
		// Hull, seats, rowlocks and oars are a single boat.
		vec3 keel=trip?vec3(0.):vec3(.368,-.151,2.562);
		if (finish==54) {
			vec3 lock=vec3(course*.377,.261,0.);
			float stroke=rowing.x*.586*TAU;
			float working=rowing.z*rowing.y;
			float pull=.422*cos(stroke);
			float depth=.432*sin(stroke);
			mat2 sweep=bend(course*mix(1.742,pull*working,rowing.z));
			mat2 dip=bend(-course*working*depth);
			VERTEX-=lock;
			VERTEX.xy=dip*VERTEX.xy;
			VERTEX.xz=sweep*VERTEX.xz;
			NORMAL.xy=dip*NORMAL.xy;
			NORMAL.xz=sweep*NORMAL.xz;
			VERTEX+=lock;
		}
		float wave=t*1.871+phase;
		float cross_wave=t*2.675+phase*1.617;
		float storm=1.+SHOWER*.544;
		mat2 roll=bend(.056*sin(wave)*storm);
		mat2 pitch=bend(.026*cos(cross_wave)*storm);
		VERTEX-=keel;
		VERTEX.xy=roll*VERTEX.xy;
		VERTEX.yz=pitch*VERTEX.yz;
		NORMAL.xy=roll*NORMAL.xy;
		NORMAL.yz=pitch*NORMAL.yz;
		VERTEX+=keel;
		VERTEX.y+=(.023*cos(wave)+.011*sin(cross_wave))*storm;
		if (!trip && departure.z>.5 && distance(MODEL_MATRIX[3].xz,departure.xy)<.104)
			VERTEX=keel;
	} else if (finish==50 && !gallery) {
		VERTEX=mix(tray_centre(UV,course),point,delivered(0,INSTANCE_CUSTOM,t));
	} else if (finish==53) {
		mat2 spin=bend(gallery?.97:1.027*t+phase);
		vec2 pivot=vec2(0.,2.794);
		VERTEX.xz=pivot+spin*(VERTEX.xz-pivot);
		NORMAL.xz=spin*NORMAL.xz;
	} else if (finish==7 || finish==8) {
		VERTEX.xz+=vec2(.018,.012)*sin(t*1.84+phase+point.x*2.97);
	}
	if (!gallery && !trip) VERTEX.y*=placement(INSTANCE_CUSTOM.y);
}

void fragment() {
	vec3 base=pigment;
	float grain=finish_wash(point);
	vec3 glow=vec3(0.);
	float shine=.825;
	if (finish==55 || finish==56) {
		shine=.219;
		glow=base*(.301+.14*DUSK);
	} else if (finish==1 || finish==19 || finish==30 || finish==52 || finish==54) {
		float lines=distant?.5:texture(brush,UV*vec2(.445,5.1)+grain*.116).r;
		base=mix(base,base*vec3(1.141,.982,.812),lines)*(.798+.435*lines);
		float wet_line=1.-smoothstep(-.216,-.04,point.y+grain*.021);
		base=mix(base,base*vec3(.52,.693,.72),wet_line);
		shine-=.354*wet_line;
	} else if (finish==2) {
		base*=.492+.314*grain;
	} else if (finish==4 || finish==5 || finish==9 || finish==48) {
		shine=.371;
	} else if (finish==7) {
		base=mix(base,vec3(.694,.248,.041)*(.51+base.g),mill_season.z);
	} else if (finish==29) {
		if (!distant) base*=.968+.064*sin(35.*UV.y+17.*UV.x);
		glow=base*.061;
	} else if (finish==6 || finish==14) {
		float power=finish==14?1.54:1.;
		base=mix(base,vec3(1.,.452,.081),.869*DUSK);
		glow=base*power*(.153+1.647*DUSK+.078*sin(garden_clock*3.74+phase));
		shine=.196;
	} else if (finish==53) {
		// Glints on the rotating Fresnel lens brighten as its face
		// crosses the camera. No extra light, transparent cone or pass.
		float incidence=pow(max(0.,dot(VIEW,NORMAL)),4.);
		float light=course>.5 ? incidence*3.29+.17 : .143;
		glow=base*light*(.081+DUSK*2.795);
		shine=.126;
	}
	if (finish!=6 && finish!=14 && finish!=53) base=weathered(base,grain,slope);
	ALBEDO=base;
	EMISSION=glow+base*.097;
	ROUGHNESS=shine-SHOWER*.101;
}
