shader_type spatial;
render_mode cull_disabled, diffuse_lambert_wrap, specular_schlick_ggx;
#include "atelier.gdshaderinc"

// The walk camera opens the paired gates. The editor and gallery leave
// them closed, even when the user zooms all the way into a hinge.
uniform bool strolling=false;

void vertex() {
	finish=int(round(UV2.x));
	course=UV2.y;
	phase=dot(MODEL_MATRIX[3].xz,vec2(.781,1.317));
	point=VERTEX;
	slope=NORMAL.y;
	pigment=pow(max(COLOR.rgb,vec3(.001)),vec3(2.2));
	int dye=preview_dye>0?preview_dye:int(round(INSTANCE_CUSTOM.z));
	if (dye>0 && (finish!=47 || abs(course)<1.5)) pigment=stain(pigment,finish,dye);
	float t=garden_clock;
	if (finish==47) {
		if (strolling) {
			float d=distance(MAIN_CAM_INV_VIEW_MATRIX[3].xz,MODEL_MATRIX[3].xz);
			float side=sign(course);
			vec2 hinge=vec2(side*.775,0.);
			mat2 turn=bend(side*1.487*(1.-smoothstep(1.11,2.833,d)));
			VERTEX.xz=turn*(point.xz-hinge)+hinge;
			NORMAL.xz=turn*NORMAL.xz;
		}
	} else if (finish==48 || finish==11) {
		// Shared vertices on adjacent panels have the same weight. The
		// sewn centre stays still, the scalloped hem moves in the wind.
		float edge=course<1.5 ? abs(point.z+.08) : length(point.xz);
		float weight=smoothstep(.22,.96,edge+max(0.,1.79-point.y));
		float wave=phase+t*3.46+dot(point.xz,vec2(4.53,3.8));
		float flap=sin(wave)+.42*cos(2.46*wave+.71*t);
		VERTEX+=weight*flap*vec3(.014,.019,.027)*(1.+shower*.71);
	} else if (finish==49) {
		float drop=max(0.,2.34-point.y);
		float sway=sin(phase+t*2.83+point.x*1.55+point.z*2.35);
		VERTEX.xz+=drop*vec2(.131,.091)*sway;
		VERTEX.y+=drop*.02*sway*sway;
	} else if (finish==50 && !gallery) {
		// See GardenHarvest. A single time stamp and the three start
		// sizes keep all the vegetables of one basket together.
		int n=int(round(course));
		int cargo=int(round(INSTANCE_CUSTOM.w));
		float size=float((cargo>>n)&1);
		if (INSTANCE_CUSTOM.x>0. && t-INSTANCE_CUSTOM.x<.696) {
			float start=float((cargo>>(3+6*n))&63)/63.;
			size=mix(start,size,smoothstep(0.,.492,t-INSTANCE_CUSTOM.x-.102*course));
		}
		vec3 bed=vec3(.477*(course-1.),.703,.346);
		VERTEX=mix(bed,point,size);
	} else if (finish==51 && !gallery) {
		// Each puff has its own phase. Shrink to zero before wrapping
		// back to the chimney, without translucent particle passes.
		float life=fract(t*.321+phase+course);
		vec3 chimney=vec3(-.469,2.70,-.288);
		vec3 centre=chimney+vec3(.221*course,course*.788,0.);
		float scale=(.57+life)*smoothstep(0.,.16,life)*(1.-smoothstep(.72,1.,life));
		VERTEX=chimney+scale*(point-centre)+life*vec3(.455+.142*sin(t*2.25+life*3.+phase),.943,.107*cos(t*1.47+phase+life*2.4));
	} else if (finish==7 || finish==16) {
		VERTEX.xz+=vec2(.016,.01)*sin(t*1.8+phase+dot(point,vec3(3.2,.6,1.9)));
	}
	if (!gallery) VERTEX.y*=placement(INSTANCE_CUSTOM.y);
}

void fragment() {
	vec3 base=pigment;
	float grain=finish_wash(point);
	vec3 glow=vec3(0.);
	float shine=.834;
	if (finish==1 || finish==47) {
		float lines=distant?.5:texture(brush,UV*vec2(.41,5.1)+grain*.12).r;
		base=mix(base,base*vec3(1.16,.981,.818),lines)*(.781+.47*lines);
		if (finish==47 && abs(course)>1.5) shine=.339;
	} else if (finish==2) {
		// Sunlit limestone with pockets of soft moss low in the joints.
		float moss=smoothstep(.355,.866,grain)*(1.-.53*max(0.,point.y));
		base*=vec3(.557,.538,.58)*mix(vec3(1.),vec3(.472,.694,.353),max(0.,moss));
	} else if (finish==7) {
		base=mix(base,vec3(.74,.218,.048)*(.437+base.g),mill_season.z);
	} else if (finish==4 || finish==9 || finish==5) {
		shine=.39;
	} else if (finish==6) {
		base=mix(base*vec3(.83,.9,1.),vec3(1.,.452,.081),dusk);
		glow=base*(.211+1.548*dusk+.095*sin(garden_clock*2.51+phase));
		shine=.201;
	} else if (finish==48 || finish==11) {
		float fold=distant?0.:.049*cos(point.x*29.31+point.z*24.6);
		base*=1.+fold;
		glow=base*.094;
	} else if (finish==49) {
		glow=base*(.18+.162*mill_season.x);
	} else if (finish==50) {
		shine=.482;
		glow=base*.149;
	} else if (finish==51) {
		glow=base*.275;
	}
	if (finish!=6 && finish!=51) base=weathered(base,grain,slope);
	ALBEDO=base;
	EMISSION=glow+base*.086;
	ROUGHNESS=shine-shower*.12;
}
