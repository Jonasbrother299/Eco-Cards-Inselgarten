shader_type spatial;
render_mode cull_disabled, diffuse_lambert_wrap, specular_schlick_ggx;
#include "atelier.gdshaderinc"
#include "delivery.gdshaderinc"

void vertex() {
	finish=int(round(UV2.x));
	course=UV2.y;
	phase=dot(MODEL_MATRIX[3].xz,vec2(.781,1.317));
	point=VERTEX;
	slope=NORMAL.y;
	pigment=pow(max(COLOR.rgb,vec3(.001)),vec3(2.2));
	int dye=preview_dye>0?preview_dye:int(round(INSTANCE_CUSTOM.z))&511;
	// Ornament and rim are baked into the same mesh at both distances.
	// Suppress the rim towards another slab, even under a rotated arch.
	if (finish==60 || (course==7. && (finish==3 || finish==4 || finish==9))) {
		int mask=gallery?0:int(round(INSTANCE_CUSTOM.w));
		bool border=course>0. && finish==60 && (mask&(1<<(int(course)-1)))==0;
		if (border) pigment=vec3(.895,.699,.424)*(.853+.237*pigment.r);
		else if (course!=7. || (mask&64)!=0) {
			if (course==7.) pigment=vec3(.661,.229,.098)*(.823+.205*pigment.r);
			pigment=stain(pigment,60,dye);
		}
	} else if (dye>0) pigment=stain(pigment,finish,dye);
	float t=garden_clock;
	if (finish==50 || finish==65 || finish==67 || finish==69) {
		int slot=int(round(course));
		vec3 anchor=tray_centre(UV,course);
		float weight=gallery?1.:delivered(slot,INSTANCE_CUSTOM,t);
		if (finish==67) {
			float height=max(0.,point.y-anchor.y-.112);
			float wave=t*3.15+height*22.+phase;
			VERTEX.xz+=height*vec2(.182*sin(wave),.142*cos(wave*.71));
			VERTEX.y+=height*.066*cos(t*2.35+phase);
		}
		if (finish==65 || finish==69) {
			float height=max(0.,point.y-anchor.y);
			float wave=t*2.04+phase+float(slot)*1.3;
			VERTEX.xz+=height*vec2(.042,.028)*sin(wave);
		}
		if (finish==65) {
			int hue=gallery?0:((int(round(INSTANCE_CUSTOM.z))>>(9+slot*4))&15);
			if (hue>0 && hue<7) pigment=stain(pigment,18,144+hue);
			if (hue>=7) {
				vec3 petals=hue==7?vec3(.997,.176,.369):hue==8?vec3(.054,.204,.957):
					hue==9?vec3(.552,.183,.872):vec3(1.,.823,.17);
				pigment=petals*(.22+.854*max(max(pigment.r,pigment.g),pigment.b));
			}
		}
		VERTEX=mix(anchor,VERTEX,weight);
	} else if (finish==51 && !gallery) {
		VERTEX=chimney_puff(point,vec3(-.48,2.84,-.17),course,t,phase,delivered(0,INSTANCE_CUSTOM,t));
	} else if (finish==68) {
		float power=gallery?1.:delivered(0,INSTANCE_CUSTOM,t);
		float spark=sin(t*12.01+phase+point.x*31.7)+.39*sin(t*18.77+point.z*33.);
		vec3 bed=vec3(-.391,.421,.719);
		vec3 flame=point-bed;
		flame.x+=.287*max(0.,flame.y)*spark;
		flame.y*=1.+.312*spark;
		VERTEX=bed+power*flame;
		pigment*=.995+.165*spark;
	} else if (finish==48 || finish==11) {
		float drop=course==1.?smoothstep(.59,.995,point.z):course==2.?smoothstep(.764,.982,1.529-point.y):0.;
		float wave=t*3.34+phase+dot(point.xz,vec2(4.231,3.737));
		VERTEX+=drop*(.914+.84*SHOWER)*vec3(.011,.013,.024)*(sin(wave)+.317*sin(wave*2.31));
	} else if (finish==61 || finish==62) {
		// 10:10 at opening. One real minute advances the village an
		// hour. Rotate each hand on its own dial, including the back.
		vec2 side=course<.5?vec2(1.,0.):course<1.5?vec2(0.,-1.):course<2.5?vec2(-1.,0.):vec2(0.,1.);
		float minute=610.+t;
		mat2 spin=bend(-6.283185307*fract(minute/(finish==61?60.:720.)));
		vec2 arm=vec2(dot(point.xz,side),point.y-2.593);
		vec2 delta=spin*arm-arm;
		VERTEX.xz+=delta.x*side;
		VERTEX.y+=delta.y;
		vec2 n=vec2(dot(NORMAL.xz,side),NORMAL.y);
		delta=spin*n-n;
		NORMAL.xz+=delta.x*side;
		NORMAL.y+=delta.y;
	} else if (finish==66) {
		// A short, damped swing as the minute hand reaches a quarter.
		float beat=mod(t+10.,15.);
		float envelope=smoothstep(0.,.32,beat)*(1.-smoothstep(.46,2.966,beat));
		mat2 swing=bend(.425*envelope*sin(beat*6.92));
		VERTEX.yz=swing*(point.yz-vec2(3.856,0.))+vec2(3.856,0.);
		NORMAL.yz=swing*NORMAL.yz;
	} else if (finish==63 || finish==64) {
		// All pieces of the light turn together about the brass pin.
		float sway=sin(phase+t*2.15)*(.096+SHOWER*.088)+cos(t*3.1+phase)*.047;
		mat2 swing=bend(sway);
		VERTEX.xy=swing*(point.xy-vec2(0.,2.128))+vec2(0.,2.128);
		NORMAL.xy=swing*NORMAL.xy;
	} else if (finish==7 || finish==8) {
		VERTEX.xz+=vec2(.012,.009)*sin(t*1.83+phase+dot(point,vec3(3.2,.6,1.9)));
	} else if (finish==60) {
		pigment*=.973+.053*cos(phase*.74);
	}
	if (!gallery) VERTEX.y*=placement(INSTANCE_CUSTOM.y);
}

void fragment() {
	vec3 base=pigment;
	float grain=finish_wash(point);
	vec3 glow=vec3(0.);
	float shine=.814;
	if (finish==1) {
		float lines=distant?.5:texture(brush,UV*vec2(.46,5.1)+grain*.12).r;
		base=mix(base,base*vec3(1.09,.957,.826),lines)*(.781+.47*lines);
	} else if (finish==2) {
		float moss=smoothstep(.367,.898,grain)*(1.-smoothstep(.064,.63,point.y));
		base=mix(base*.763,base*vec3(.398,.603,.329),moss);
	} else if (finish==60) {
		float dust=distant?.5:texture(brush,point.xz*1.69).r;
		base*=.866+.245*dust;
		shine=.61;
	} else if (finish==48 || finish==11) {
		float weave=distant?1.:1.+.037*cos(point.x*29.31+point.z*24.6);
		base*=weave;
		if (finish==48 && course==2.) {
			// A gingham pattern follows the folds, anchored to the rest mesh.
			vec2 cloth=point.xz*(1.+max(0.,.765-point.y)*1.557);
			vec2 check=distant?vec2(.5):smoothstep(vec2(-.136),vec2(.136),cos(cloth*34.8));
			base=mix(base,vec3(.997,.867,.674),.422*(check.x+check.y));
		}
		glow=base*.073;
	} else if (finish==50 || finish==65 || finish==67 || finish==69) {
		shine=.39;
		glow=base*(finish==67?.288:.111);
	} else if (finish==51 || finish==68) {
		glow=base*(finish==68?2.36:.275);
	} else if (finish==43) {
		float stripe=cos(point.x*17.+point.z*11.+point.y*13.);
		base=mix(base,vec3(.967,.672,.275),.53*DUSK);
		glow=base*(.094+.432*DUSK+.102*smoothstep(.932,.964,stripe));
		shine=.199;
	} else if (finish==7) {
		base=mix(base*vec3(.84,.9,1.),vec3(.982,.411,.077),mill_season.z);
	} else if (finish==4 || finish==9 || finish==5 || finish==63 || finish==66) {
		shine=.352;
	} else if (finish==6 || finish==64) {
		base=mix(base*vec3(.859,.894,1.),vec3(1.,.452,.081),DUSK);
		float power=course<-.5?.586:1.;
		glow=base*(.173+1.452*DUSK+.06*sin(garden_clock*2.51+phase))*power;
		shine=.239;
	}
	if (finish!=6 && finish!=64 && finish!=61 && finish!=62 && finish!=67 && finish!=68 && finish!=51) base=weathered(base,grain,slope);
	ALBEDO=base;
	EMISSION=glow+base*.076;
	ROUGHNESS=shine-SHOWER*.125;
}
