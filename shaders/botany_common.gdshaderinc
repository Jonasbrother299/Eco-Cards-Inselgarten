#include "atelier.gdshaderinc"
#ifndef CROWN
#include "footfall.gdshaderinc"

// Rotate a complete plant, including the moving petals and normals.
// 'tilt' is the horizontal component of a bent unit stalk. Its length
// is bounded at the source, so no inverse trig or singular axis is needed.
vec3 bend_stalk(vec3 p, vec2 tilt, float cosine) {
	float across=dot(tilt,p.xz);
	p.xz+=tilt*(p.y-across/(1.+cosine));
	p.y=p.y*cosine-across;
	return p;
}
#endif

#ifdef CROWN
uniform sampler2D sprays : filter_linear_mipmap, repeat_disable;
#endif

// Alternate geometry from AtelierBloom fits the two existing UV channels.
// A negative course distinguishes these facets from crown cutouts. Decode
// the second normal only when an opening flower actually needs it.
vec3 folded_normal(vec2 enc) {
	vec3 n=vec3(enc,1.-abs(enc.x)-abs(enc.y));
	n.xy+=clamp(-n.z,0.,1.)*mix(vec2(1.),vec2(-1.),step(vec2(0.),enc));
	return normalize(n);
}

float bud_weight(int kind) {
	if (kind<=2) {
		// Dusk closes flowers. A shower partially closes them, and
		// weighs down the broad heads of the sunflowers.
		float shade=max(max(DUSK,mill_season.w*.91),SHOWER*(kind==1?.643:.798));
		return smoothstep(.024,1.,shade);
	}
	if (kind==3) return mill_season.x+.873*mill_season.w;
	if (kind==4) return dot(mill_season,vec4(1.,.317,0.,.604));
	// Magnolia puts out its leaves after the first flush of flowers.
	if (kind==6) return .886*mill_season.x+mill_season.w;
	return 1.-mill_season.x;
}

void vertex() {
	finish = int(round(UV2.x));
	phase = dot(MODEL_MATRIX[3].xz, vec2(.7581,1.173));
	slope = NORMAL.y;
	point = VERTEX;
	pigment = pow(max(COLOR.rgb, vec3(.001)), vec3(2.2));
	if (finish==45) finish=18; // pollen moves with the flower but keeps its own colour
	else if (finish==18 || finish==57 || finish==4) {
		int ink=preview_dye>0?preview_dye:int(round(INSTANCE_CUSTOM.z));
		if (ink>0) pigment=stain(pigment,finish,ink);
	}
	wet = gallery ? 0. : INSTANCE_CUSTOM.x;
	course = UV2.y;
	if (UV2.y<-.5 && (!gallery || UV2.y<-5.5)) {
		int kind=int(round(-UV2.y));
		float amount=gallery?.886:bud_weight(kind);
		if (amount>0.) {
			VERTEX+=vec3(UV.x,UV2.y+float(kind),UV.y)*amount;
			if (kind<=2 && !distant) {
				vec2 normal_uv=vec2((UV2.x-round(UV2.x))*(2./.8125),2.*COLOR.a-1.);
				NORMAL=normalize(mix(NORMAL,folded_normal(normal_uv),amount));
				slope=NORMAL.y;
			}
		}
	}
	float h = max(0.,VERTEX.y);
	float t = garden_clock;
	float gust = sin(phase+t*1.71) + .41*sin(phase*.47-t*2.55);
	float local = sin(phase+t*3.48+dot(VERTEX,vec3(-2.39,1.65,1.8)));
	float spring = wet * .025;
	if (finish==58 || finish==59) {
		// The phase crosses bed boundaries in world space. Stems bow
		// into a single wave and recover their height between gusts.
		vec2 soil=(MODEL_MATRIX*vec4(VERTEX,1.)).xz;
		float wave=sin(dot(soil,vec2(1.919,.756))-t*1.892);
		float air=sin(dot(soil,vec2(-1.156,3.8))+t*1.664);
		float lean=(.12+.071*SHOWER)*(.285+wave+.396*air);
		VERTEX.xz+=h*h*vec2(lean,.412*lean+.032*air);
		VERTEX.y*=1.+spring-.452*lean*lean;
		if (!gallery) VERTEX.y*=1.-.41*mill_season.x-.569*mill_season.w;
		NORMAL.xy=bend(-lean)*NORMAL.xy;
	} else if (finish == 17 || finish == 18 || finish == 26) {
		// All vertices of a bloom follow the same smooth field as its
		// stem. Quadratic falloff keeps the root stationary.
		float sway = (.037+SHOWER*.019)*gust*h*h;
		VERTEX.xz += vec2(.88,.33)*(sway+.023*h*local);
		VERTEX.y += h*(spring-.017*gust*gust*h);
		NORMAL.xy = bend(-sway*.396)*NORMAL.xy;
	} else if ((finish>=19 && finish<=25) || finish==57) {
		bool branch = finish==19;
		float weight = smoothstep(.34,3.8,h);
		float sway = weight*gust*(.065+SHOWER*.02);
		float flutter = (branch?0.:.024)*local;
		if (finish==25) flutter *= 2.45;
		VERTEX.xz += vec2(.85,.44)*(sway+flutter);
		VERTEX.y += .315*flutter;
	}
	if (!gallery) {
		float sprout = placement(INSTANCE_CUSTOM.y);
		VERTEX.y *= sprout;
		VERTEX.xz *= .44+.56*sprout;
	}
#ifndef CROWN
	if (!gallery && garden_foot.z>0. && CUSTOM0.b>0. && CUSTOM0.a>.25 && CUSTOM0.a<.84) {
		vec2 bed=MODEL_MATRIX[3].xz-garden_foot.xy;
		if (dot(bed,bed)<9.735) {
			vec3 root=(CUSTOM0.rag-.5)*vec3(2.12,1.,2.12);
			vec2 world=bed+(mat3(MODEL_MATRIX)*root).xz;
			vec2 impulse=footfall(world).xy;
			vec2 tilt=vec2(dot(impulse,MODEL_MATRIX[0].xz),dot(impulse,MODEL_MATRIX[2].xz))*(.594*CUSTOM0.b);
			float cosine=sqrt(max(0.,1.-dot(tilt,tilt)));
			VERTEX=root+bend_stalk(VERTEX-root,tilt,cosine);
			NORMAL=bend_stalk(NORMAL,tilt,cosine);
		}
	}
#endif
	// The same species has slight colour variation between beds.
	pigment *= vec3(1.+.054*sin(phase),.98+.055*cos(phase),1.);
}

void fragment() {
	vec3 base=pigment;
	float grain=finish_wash(point);
#ifdef CROWN
	if (course>.5) {
		vec4 leaf=texture(sprays,UV);
		if (leaf.a<.479) discard;
		base*=.38+.693*leaf.r;
		grain=leaf.r;
	}
#endif
	vec3 glow=vec3(0.);
	float autumn=mill_season.z;
	if (finish==58 || finish==59) {
		if (!gallery) {
			base=mix(base,vec3(.12,.352,.057)*(.406+.731*base.r),mill_season.x);
			base*=mix(vec3(1.),vec3(.877,.636,.52),autumn);
		}
		if (finish==59) glow=base*.065;
	} else if (finish==17 || finish==20 || finish==25 || finish==7) {
		vec3 amber=mix(vec3(.69,.149,.032),vec3(.99,.559,.093),clamp(grain+.28*sin(phase+point.y*1.45),0.,1.));
		base=mix(base,amber*(.53+base.g),autumn*(finish==17?.38:.93));
		base*=vec3(1.,1.+.13*wet,1.);
	} else if (finish==18 || finish==16 || finish==57) {
		glow=base*(.125+.11*wet);
		base=mix(base,base*vec3(1.,.79,.596),autumn);
	} else if (finish==21) {
		float blush=clamp(base.g*.811+base.r*.41+.119*slope+.09*grain,0.,1.);
		vec3 pink=mix(vec3(.64,.082,.182),vec3(1.,.693,.766),blush);
		base=mix(base,pink,mill_season.x);
		base=mix(base,vec3(.74,.129,.061)*(.397+base.g),autumn);
		glow=base*(.103*mill_season.x);
	} else if (finish==23) {
		base=mix(base,vec3(.65,.081,.013)*(.975+grain*.418),autumn);
	} else if (finish==22 || finish==26) {
		base=mix(base,vec3(.442,.724,.089)*(.6+base.r*.48),mill_season.x*.682);
		glow=base*.073;
	} else if (finish==19 || finish==1) {
		base*=.69+.61*grain;
	}
	base=weathered(base,grain,slope);
	ALBEDO=base;
	EMISSION=base*.121+glow*(1.-.77*mill_season.w);
	ROUGHNESS=.83;
}
