shader_type spatial;
render_mode cull_disabled, diffuse_lambert_wrap, specular_schlick_ggx;
#include "atelier.gdshaderinc"

varying flat float front;

// The first three quarters of a cycle fill the tube. It then tips, drains
// and returns against its stop. The short damped rebound is part of the arc.
float tip_angle(float cycle) {
	float tilt=smoothstep(.607,.737,cycle)-smoothstep(.793,.947,cycle);
	float rebound=cycle<.947?0.:sin((cycle-.947)*118.55)*(1.-smoothstep(.947,1.,cycle));
	return -.448+1.046*tilt-.057*rebound;
}

void vertex() {
	finish = int(round(UV2.x));
	float part=UV2.y;
	phase=dot(MODEL_MATRIX[3].xz,vec2(.787,1.161));
	slope=NORMAL.y;
	point=VERTEX;
	pigment=pow(max(COLOR.rgb,vec3(.001)),vec3(2.2));
	if (finish==46 || finish==1) {
		int shade=int(round(INSTANCE_CUSTOM.w))>>12;
		int ink=preview_dye>0?preview_dye:(finish<<3)+shade;
		pigment=stain(pigment,finish,ink);
		if (finish==46) finish=44;
	}
	// Signed time of the last supply change. Initial designs use ±1 so
	// entering a garden never restarts all its little streams at once.
	float t=garden_clock;
	wet=gallery?1.:step(.5,INSTANCE_CUSTOM.x);
	float start=max(abs(INSTANCE_CUSTOM.x)-1.,0.);
	float age=max(0.,t-start);
	front=gallery || start<=0.?100.:(t-start)/.158;
	// Integrate a smooth change of angular speed. GardenDrive.Sample
	// computes the same values only when the player edits the stream.
	const float ramp=.768;
	float u=min(age/ramp,1.);
	float speed=fract(INSTANCE_CUSTOM.w)*4.;
	float flow=gallery?1.:mix(speed,wet,u*u*(3.-2.*u));
	float takeup=ramp*u*u*u*(1.-.5*u);
	float travel=age<ramp ? speed*age+(wet-speed)*takeup :
		.5*ramp*speed+wet*(age-.5*ramp);
	float motor=gallery?3.77:INSTANCE_CUSTOM.z+travel;
	course=0.;
	if (finish==34 && part>=8.) {
		// Pond pieces extend to the same edge, even if one of them uses
		// the cheaper mesh. Slots are spaced by 15 degrees. Corner points
		// at ±30 degrees belong to the two neighbouring sides.
		int bank=gallery ? 0 : ((int(round(INSTANCE_CUSTOM.w))>>6)&63);
		int slot=int(round(part))-8;
		if (bank!=0 && slot<24) {
			int side=slot/4;
			int sub=slot%4;
			bool left=(bank & (1<<side))!=0;
			bool right=(bank & (1<<((side+1)%6)))!=0;
			if ((left && sub<=2) || (right && sub>=2)) {
				float reach=sub==2 ? 1.25 : sub==0 ? 1.082532 : 1.120719;
				VERTEX.xz*=reach/.838;
			}
		}
		// One wave field across the whole lake, independent of the rotation
		// of each group of reeds. No water link instances between ponds.
		point=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
		part=32.;
		phase=0.;
	} else if (finish==2 || finish==7) {
		if (!gallery && part>.1) {
			int mask=int(round(INSTANCE_CUSTOM.w));
			if (part>=8.) {
				int slot=int(round(part))-8;
				int side=slot/4;
				int sub=slot%4;
				int next=(side+1)%6;
				bool left=(mask & (64<<side))!=0;
				bool right=(mask & (64<<next))!=0;
				if (sub==2) {
					if (left && right) VERTEX.y=-.115;
					else if (left || right) {
						float a=float(slot)*.261799388;
						VERTEX.xz+=vec2(sin(a),cos(a))*.389;
					}
				} else if ((mask & (1<<(sub<2 ? side : next)))!=0) VERTEX.y=-.115;
			} else if ((mask & (1 << (int(round(part))-1))) != 0) VERTEX.y=-.115;
		}
		if (finish==7) VERTEX.xz+=vec2(.011,.013)*sin(t*2.15+phase+point.x*4.);
	} else if (part<-.5 && (finish==17 || finish==44 || finish==45)) {
		if (finish==44 && part>-3.5 && DUSK>.25) {
			// A lotus folds in towards the pod. Raising the tips by
			// their shortening preserves each ray's length in 3D.
			vec3 bud=part> -1.5 ? vec3(-.274,.587,-.176) :
				part> -2.5 ? vec3(.327,.721,-.083) : vec3(.052,.421,.377);
			vec3 ray=point-bud;
			float fold=smoothstep(.25,.97,DUSK)*.667;
			ray.xz*=1.-fold;
			ray.y=sqrt(max(0.,dot(point-bud,point-bud)-dot(ray.xz,ray.xz)));
			VERTEX=bud+ray;
			NORMAL=normalize(NORMAL*vec3(1.,1.-fold,1.));
		}
		float wind=t*1.63+phase+part*.73;
		vec2 gust=vec2(.064,.037)*(sin(wind)+.28*sin(wind*1.83+phase));
		float h=max(0.,VERTEX.y-.066);
		VERTEX.xz+=gust*h*h;
		NORMAL.y-=dot(gust,NORMAL.xz)*2.*h;
		NORMAL=normalize(NORMAL);
	} else if (finish==17) {
		VERTEX.xz+=vec2(.061,.035)*sin(t*1.65+phase+dot(point.xz,vec2(2.1,2.4)))*point.y*point.y;
	} else if (finish==30) {
		mat2 spin=bend(-motor*1.071);
		vec2 centre=vec2(0.,.773);
		VERTEX.xy=spin*(point.xy-centre)+centre;
		NORMAL.xy=spin*NORMAL.xy;
	} else if (finish==38 || finish==39 || (finish==42 && part>1.5)) {
		float cycle=fract(motor*.186);
		float angle=tip_angle(cycle);
		vec2 fulcrum=vec2(.72,0.);
		if (finish==38) {
			VERTEX.yz=bend(angle)*(point.yz-fulcrum)+fulcrum;
			NORMAL.yz=bend(angle)*NORMAL.yz;
		} else if (finish==42) {
			// The supply ends at the filling point, following the tube down.
			if (flow<.05) VERTEX=vec3(0.,-.102,0.);
			else if (point.y<1.) VERTEX.y-=.437*tan(angle);
		} else {
			float life=fract(part+motor*2.17);
			float release=tip_angle(fract(cycle-life*.0857));
			VERTEX.yz=bend(release)*(point.yz-fulcrum)+fulcrum;
			VERTEX.z+=.112*life;
			VERTEX.y-=.873*life*life;
			if (flow<.05 || release<.059 || .72-.614*sin(release)-.873*life*life<.072) VERTEX=vec3(0.,-.075,0.);
		}
	} else if (finish==35) {
		float life=fract(fract(part)+motor*1.188);
		float a=floor(part)*1.04719755;
		vec2 dir=vec2(cos(a),sin(a));
		VERTEX.xz+=dir*life*.49+dir.yx*vec2(-1.,1.)*.039*sin(life*6.28);
		VERTEX.y+=2.63*life-3.016*life*life;
	} else if (finish==37) {
		VERTEX.y+=.038*sin(motor*9.744+21.77*part);
		VERTEX.xz+=vec2(.018,.021)*sin(motor*6.882+12.417*part);
	} else if (finish==40) {
		float life=fract(motor*1.818+part);
		vec2 centre=vec2(0.,.773);
		float angle=part*6.3851;
		float launch=(motor-life/1.818)*-1.071;
		vec2 at=bend(launch)*vec2(cos(angle),sin(angle))*.641;
		VERTEX.xy=bend(launch)*(point.xy-centre)+centre;
		vec2 thrown=vec2(at.y,-at.x)*(.589*life)-vec2(0.,1.484*life*life);
		VERTEX.xy+=thrown;
		VERTEX.z+=.146*life;
		if (centre.y+at.y+thrown.y<.077) VERTEX=vec3(0.,.042,0.);
	} else if (finish==43) {
		VERTEX.x+=.014*sin(t*4.11+phase+point.y*8.);
	} else if (finish==44) {
		// A gentle swell passes under each pad, slightly tilting the
		// whole blossom in the same direction as its reflection.
		vec2 at=(MODEL_MATRIX*vec4(point,1.)).xz;
		float wave=1.77*t+dot(at,vec2(2.16,-2.53));
		VERTEX.y+=.009*sin(wave)+.004*sin(wave*1.37+point.z);
		VERTEX.xz+=vec2(.014,.009)*cos(wave)*min(1.6,.6+point.y*3.);
		NORMAL.xz-=vec2(.024,-.027)*cos(wave)*NORMAL.y;
	} else if (finish==36 && wet<.5) {
		VERTEX.y-=.041;
	}
	if (finish==35 || finish==37 || finish==40 || finish==42) {
		if (flow<.018) VERTEX=vec3(0.,-.103,0.);
		else if (finish!=40 && (finish!=42 || part<=1.5)) {
			// Thin jets settle toward the nozzle as pressure falls.
			VERTEX.y-=max(0.,VERTEX.y-.433)*(1.-flow);
		}
	}
	if (!gallery) VERTEX.y*=placement(INSTANCE_CUSTOM.y);
	course=part;
}

void fragment() {
	vec3 base=pigment;
	vec3 glow=vec3(0.);
	float shine=.826;
	float grain=finish==34 && course>31. ? .5 : finish_wash(point);
	if (finish==34 || finish==36) {
		bool pond=course>31.;
		float crest=front-(pond?.17:course<-.5?point.z:length(point.xz)*.34);
		if (finish==36 && (wet<.5 || crest<0.)) {
			// An empty rill is visibly distinct from a still pond.
			base=mix(vec3(.132,.076,.044),vec3(.397,.296,.149),grain);
			base=weathered(base,grain,slope);
		} else if (pond) {
			// Shallow jade at the bank and darker green under the canopy.
			// Two skewed fields of ripples pass through one another instead
			// of breaking into a fresh set of rings at each hex centre.
			float tide=garden_clock*(.38+.45*wet);
			vec2 world=point.xz;
			vec2 wind=vec2(.011,-.008)*tide;
			float swell=texture(brush,world*vec2(.095,.116)+wind).r;
			float ripple=texture(brush,world.yx*vec2(.264,.164)-wind*1.41).r;
			float caustic=abs(swell+.401*ripple-.713);
			float line=1.-smoothstep(.003,.028+fwidth(caustic)*.46,caustic);
			float gleam=smoothstep(.609,.935,ripple)*smoothstep(.31,.597,swell);
			float edge=pow(1.-clamp(abs(dot(VIEW,NORMAL)),0.,1.),2.);
			float crest_glow=wet*(1.-smoothstep(.0,.79,abs(crest)));
			base=mix(vec3(.01,.058,.081),vec3(.029,.231,.267),swell*.8+.185*ripple);
			base=mix(base,vec3(.198,.567,.553),line*.287+edge*.274);
			base=mix(base,vec3(.258,.609,.707),mill_season.w*.699);
			base=mix(base,vec3(.661,.919,.94),.196*gleam+.51*crest_glow);
			glow=base*(.175+.201*DUSK)+vec3(.215,.506,.46)*(.4*gleam+crest_glow);
			shine=.316;
		} else {
			float dist=length(point.xz);
			bool stream=course<-.5;
			float u=stream?point.z:dist;
			float time=garden_clock*(.72+wet*2.97);
			float bands=sin(u*18.436-time+point.x*5.31+grain+phase);
			float ripple=sin(u*38.56-time*1.341+point.x*12.23-3.1*grain);
			float sheen=smoothstep(1.184,1.951,bands+ripple+.156*grain);
			base=mix(pigment*.713,vec3(.089,.512,.501),.318*grain+.118*bands+.153);
			float edge=pow(1.-clamp(abs(dot(VIEW,NORMAL)),0.,1.),2.);
			base=mix(base,vec3(.656,.977,.986),sheen*.314+edge*.194);
			base=mix(base,vec3(.307,.696,.759),mill_season.w*.632);
			float surge=wet*(1.-smoothstep(.0,.75,abs(crest)));
			base=mix(base,vec3(.85,.984,1.),surge*.726);
			glow=base*(.158+.104*DUSK+.36*surge);
			shine=.236;
		}
	} else if ((finish>=35 && finish<=43) && finish!=38 && finish!=41) {
		float glitter=sin(point.y*49.76+point.x*45.+garden_clock*9.072+phase);
		base=mix(base,vec3(1.),smoothstep(.71,.95,glitter)*.671);
		if (finish==43) base*=vec3(.328,.736,.914)+glitter*.167;
		glow=base*.371;
		shine=.186;
	} else {
		if (finish==2) base*=.637+.721*grain;
		if (finish==1 || finish==30) {
			float lines=distant?.5:texture(brush,UV*vec2(.58,4.76)+grain*.146).r;
			base*=.749+.45*lines;
		}
		if (finish==5 || finish==9 || finish==38) shine=.446;
		if (finish==44 || finish==45) glow=base*.118;
		if (finish==7 || finish==17) base=mix(base,vec3(.68,.279,.041)*(.459+base.g),mill_season.z*.78);
		base=weathered(base,grain,slope);
	}
	ALBEDO=base;
	EMISSION=glow+base*.116;
	ROUGHNESS=shine-SHOWER*.083;
}
