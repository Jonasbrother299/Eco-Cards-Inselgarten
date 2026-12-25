shader_type spatial;
render_mode cull_disabled, diffuse_lambert_wrap, specular_schlick_ggx;

#include "pigments.gdshaderinc"
global uniform vec4 mill_season;
global uniform float garden_clock;
uniform float shower=0.;

uniform sampler2D brush : repeat_enable, filter_linear_mipmap;
uniform bool distant = false;
uniform float dusk : hint_range(0.,1.) = 0.;

varying flat int finish;
varying vec3 pigment;
varying vec3 point;
varying float slope;
varying flat float phase;

void vertex() {
	finish = int(round(16.0 * COLOR.a));
	phase = dot(MODEL_MATRIX[3].xz, vec2(.93,.65));
	slope = NORMAL.y;
	point = VERTEX;
	pigment = pow(max(COLOR.rgb, vec3(.001)), vec3(2.2));
	int ink=preview_dye>0?preview_dye:int(round(INSTANCE_CUSTOM.z));
	if (ink>0) pigment=stain(pigment,finish,ink);
	if (finish == 14 || finish == 15) {
		float angle = .047*sin(garden_clock*1.73+phase) + .027*cos(garden_clock*2.9+phase*.6);
		float c = cos(angle);
		float s = sin(angle);
		mat2 swing = mat2(vec2(c,s),vec2(-s,c));
		vec2 hook = vec2(.23,1.77);
		VERTEX.xy = swing * (point.xy - hook) + hook;
		NORMAL.xy = swing * NORMAL.xy;
	} else if (finish == 7 || finish == 16) {
		VERTEX.xz += vec2(.017,.013) * sin(garden_clock * 1.8 + phase + dot(point,vec3(3.2,0.6,1.9)));
	}
	if (INSTANCE_CUSTOM.y>0.) {
		float u=clamp((garden_clock-INSTANCE_CUSTOM.y)*2.65,0.,1.)-1.;
		VERTEX.y*=1.+.994*u*u*(2.25*u+1.25);
	}
}

void fragment() {
	vec3 base = pigment;
	vec2 bark = point.xy + vec2(.73,.41)*point.z;
	float wash = texture(brush, bark * .47).r;
	float bristle = wash;
	if (!distant) {
		vec2 grain = finish == 1 ? UV * vec2(.4,4.8) : bark * 2.45;
		bristle = texture(brush, grain + wash * .09).r;
	}
	float grain = smoothstep(.26,.72,bristle);
	float rough = .91;
	vec3 light = vec3(0.);
	base *= distant ? .9 + .2 * wash : .78 + .27*wash + .16*grain;
	if (finish == 1) {
		base = mix(base, base * vec3(1.13,.97,.86), grain);
	} else if (finish == 2) {
		base = mix(base,base * vec3(.65,.83,.5),
			(1. - smoothstep(.0,.32,point.y)) * smoothstep(.38,.62,wash));
	} else if (finish == 4) {
		base *= vec3(.87,.75,.73);
	} else if (finish == 5 || finish == 9 || finish == 14) {
		rough = .39;
	} else if (finish == 15) {
		float flame = 1. - smoothstep(.085,.264,abs(point.y-1.21));
		float flicker = .93 + .053 * sin(garden_clock*5.7+phase) + .026 * cos(garden_clock*9.95 + phase);
		light = mix(pigment * vec3(1.,.51,.13),vec3(1.,.77,.27),flame)
				* (.55 + dusk*3.82) * flicker;
		base *= .52;
	} else if (finish == 7) {
		base = mix(base,vec3(.67,.185,.049)*(.57+wash),mill_season.z);
	} else if (finish == 16) {
		base = mix(base,base*vec3(1.,.76,.46),mill_season.z);
		light += pigment*.13;
	} else if (finish == 12) {
		float ripple = sin(length(point.xz-vec2(.1,.081))*46. - 4.7*garden_clock + phase);
		float foam = smoothstep(.71,.945,ripple+bristle*.09);
		base = mix(base,vec3(.61,.96,.96),.78*foam);
		rough = .24;
		light = base * .29;
	}
	if (mill_season.w > 0.) {
		float frost = smoothstep(.28,.92,slope + bristle*.28) * mill_season.w;
		base = mix(base,vec3(.78,.89,1.)*(.81+.22*wash),frost);
	}
	float wet = 1.0-smoothstep(-.075,.115,point.y);
	base *= 1.0-.33*wet;
	ALBEDO = base*(1.-shower*.089);
	EMISSION = light + base * .093;
	ROUGHNESS = rough-.19*wet-.094*shower;
}
