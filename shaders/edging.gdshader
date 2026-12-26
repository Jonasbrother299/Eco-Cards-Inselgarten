shader_type spatial;
render_mode cull_disabled, diffuse_lambert_wrap, specular_schlick_ggx;
#include "atelier.gdshaderinc"

// The row grows on the GPU. UV2.y marks successive
// tufts, stakes or stones along this strip of a bed.
void vertex() {
	finish=int(round(UV2.x));
	point=VERTEX;
	slope=NORMAL.y;
	pigment=pow(max(COLOR.rgb,vec3(.001)),vec3(2.2));
	phase=dot(MODEL_MATRIX[3].xz,vec2(2.781,.914));
	course=UV2.y;
	wet=gallery?0.:INSTANCE_CUSTOM.x;
	float t=gallery?0.:garden_clock;
	// Ground strips and hanging flowers share one material. A positive
	// bracket height is only supplied by the wall-mounted boxes.
	float bracket=gallery?0.:INSTANCE_CUSTOM.z;
	float h=bracket>0.?abs(point.y):max(0.,point.y);
	if (finish==17 || finish==18 || finish==45) {
		float local=phase+course*1.48;
		float breeze=sin(1.817*t+local)+.38*sin(local*1.511-3.78*t);
		float sway=breeze*h*h*(.264+.173*SHOWER);
		VERTEX.xz+=vec2(.929,.518)*sway;
		VERTEX.y+=sign(point.y)*h*(.048*wet+.103*sin(local*4.711)-.049*breeze*breeze*h);
		NORMAL.xy=bend(-sway*.758)*NORMAL.xy;
	} else if (finish==15) {
		float flame=sin(phase+t*8.53)*.011+sin(t*13.4+phase)*.006;
		float tip=smoothstep(.316,.383,h);
		VERTEX.x+=flame*tip;
		VERTEX.y+=flame*tip;
	}
	if (!gallery && INSTANCE_CUSTOM.y>0.) {
		float birth=INSTANCE_CUSTOM.y+course*.122;
		VERTEX.y*=placement(birth);
	}
	if (bracket>0. && INSTANCE_CUSTOM.w>0.) {
		// In local units the origin of the entire building is -bracket.
		VERTEX.y=(VERTEX.y+bracket)*placement(INSTANCE_CUSTOM.w)-bracket;
	}
}

void fragment() {
	vec3 base=pigment;
	vec3 glow=vec3(0.);
	float shine=.826;
	float grain=finish_wash(point);
	if (finish==17) {
		base=mix(base,vec3(.819,.317,.033)*(.446+base.g),mill_season.z*.621);
		base.g*=1.+wet*.121;
	} else if (finish==18 || finish==45) {
		base=mix(base,base*vec3(1.,.794,.62),mill_season.z);
		glow=base*(.147+.114*wet)*(1.-.783*mill_season.w);
	} else if (finish==14 || finish==15) {
		float flicker=.076*sin(phase+garden_clock*7.31)+.032*sin(phase*6.79-garden_clock*12.);
		base=mix(base,vec3(1.,.437,.076),DUSK*.82);
		glow=base*(.15+(1.84+flicker)*DUSK)*(finish==15?1.54:.88);
		shine=.236;
	} else if (finish==1) {
		float lines=distant?.5:texture(brush,UV*vec2(.697,7.17)).r;
		base*=.69+.584*lines;
	} else if (finish==2) {
		base*=mix(vec3(.611,.772,.51),vec3(.937),smoothstep(.01,.159,point.y+grain*.071));
	} else if (finish==5) {
		shine=.361;
	}
	if (finish!=14 && finish!=15) base=weathered(base,grain,slope);
	ALBEDO=base;
	EMISSION=glow+base*.117;
	ROUGHNESS=shine-SHOWER*.12;
}
