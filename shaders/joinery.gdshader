shader_type spatial;
render_mode cull_disabled, diffuse_lambert_wrap, specular_schlick_ggx;
#include "atelier.gdshaderinc"

void vertex() {
	finish = int(round(UV2.x));
	phase = dot(MODEL_MATRIX[3].xz, vec2(.78,1.317));
	slope = NORMAL.y;
	point = VERTEX;
	pigment = pow(max(COLOR.rgb, vec3(.001)), vec3(2.2));
	int ink=preview_dye>0?preview_dye:int(round(INSTANCE_CUSTOM.z));
	if (preview_dye<=0 && INSTANCE_CUSTOM.w>=512.) {
		// Two neighbouring painted fence panels or strings of lights
		// share a gradient. Place the transition between their posts.
		int next=int(round(INSTANCE_CUSTOM.w))-512;
		pigment=mix(stain(pigment,finish,ink),stain(pigment,finish,next),
			smoothstep(.306,1.859,point.z));
	} else if (ink>0 && (finish!=31 || point.y<.815)) {
		pigment=stain(pigment,finish,ink);
	}
	wet = 0.;
	course = UV2.y;
	float t = garden_clock;
	if (finish == 31) {
		// 1.525 metre pendulum. Keep the ropes taut, rotating the normals
		// about the same pivot as the seat (and the seated player's eye).
		float swing = .113*sin(2.53*t);
		mat2 motion = bend(swing);
		vec2 hook = vec2(2.085,0.);
		VERTEX.yz = motion * (point.yz-hook) + hook;
		NORMAL.yz = motion * NORMAL.yz;
	} else if (finish == 29 || finish == 30) {
		float wind = t*1.49+.167*sin(t*1.873+phase)+.373*sin(.81*t+phase);
		mat2 spin = bend(gallery ? .126 : (phase-wind));
		vec2 axle = vec2(0.,1.661);
		if (finish==29) VERTEX.z += .021*sin(VERTEX.z*17.28+t*6.37+phase);
		VERTEX.xy = spin * (point.xy-axle)+axle;
		NORMAL.xy = spin * NORMAL.xy;
	} else if (finish == 27 || (finish == 28 && point.z>.133 && point.y<2.1)) {
		float weight=sin(point.z*1.451);
		VERTEX.x += weight*(.063+.022*shower)*sin(2.47*t+phase+.4*point.z);
		VERTEX.y += weight*.016*sin(4.09*t+phase);
	} else if (finish == 32) {
		float h = max(0.,point.y-.419);
		float dance = .797+.174*sin(t*6.57+phase+course)+.139*cos(t*8.15+course);
		VERTEX.xz += vec2(.108*sin(5.1*t+course),.067*cos(6.6*t+course)) * h;
		VERTEX.y = .419+h*dance;
	} else if (finish == 33) {
		float life=fract(t*(.51+.421*course)+course);
		if (gallery) life*=.497;
		VERTEX.y += life*(1.042+.421*course);
		VERTEX.x += life*.138*sin(t*4.76+course*16.75);
		wet=1.-life;
		if (wet<.076) VERTEX=vec3(0.,.39,0.);
	} else if (finish==7 || finish==16) {
		VERTEX.xz+=vec2(.021,.017)*sin(t*1.8+phase+dot(point,vec3(3.2,.6,1.9)));
	}
	if (!gallery) {
		float sprout=placement(INSTANCE_CUSTOM.y);
		VERTEX.y *= sprout;
	}
}

void fragment() {
	vec3 base=pigment;
	float grain=finish_wash(point);
	vec3 glow=vec3(0.);
	float shine=.834;
	if (finish==1 || finish==31) {
		float lines=distant?.5:texture(brush,UV*vec2(.41,5.1)+grain*.12).r;
		base=mix(base,base*vec3(1.16,.981,.818),lines)*(.781+.47*lines);
	} else if (finish==2) {
		base=mix(base,base*vec3(.54,.739,.417),smoothstep(.42,.71,grain));
	} else if (finish==7 || finish==16) {
		base=mix(base,vec3(.74,.218,.048)*(.437+base.g),mill_season.z);
	} else if (finish==4 || finish==9 || finish==5 || finish==30) {
		shine=.39;
	} else if (finish==29) {
		glow=base*.105;
	} else if (finish==28) {
		glow=base*(.79+3.307*dusk)*(.94+.146*sin(garden_clock*1.87+phase+point.z*3.1));
		shine=.266;
	} else if (finish==32) {
		float heat=smoothstep(.334,.933,point.y);
		base=mix(vec3(1.,.624,.112),pigment*vec3(1.,.092,.028),heat);
		glow=base*(1.19+1.471*dusk);
	} else if (finish==33) {
		base*=wet*wet;
		glow=base*5.;
	} else if (finish==41) {
		// Sky reflections in the small panes. Opaque so a row of glasshouses
		// costs one pass, without sorting problems around the tree canopy.
		float edge=pow(1.-clamp(abs(dot(VIEW,NORMAL)),0.,1.),2.);
		float stripe=sin(dot(point,vec3(8.7,6.54,8.85))+VIEW.x*1.86+phase);
		float glint=smoothstep(.844,1.,stripe)*.279;
		base=mix(base*vec3(.36,.743,.899),vec3(.76,.961,.91),edge*.481+glint);
		vec3 inside=vec3(1.,.456,.093)*(.722+.349*grain);
		base=mix(base,inside,dusk*.891);
		glow=base*(.116+.875*dusk);
		shine=.149;
	}
	if (finish!=32 && finish!=33 && finish!=28 && finish!=41)
		base=weathered(base,grain,slope);
	ALBEDO=base;
	EMISSION=glow+base*.086;
	ROUGHNESS=shine-shower*.12;
}
