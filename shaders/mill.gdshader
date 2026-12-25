shader_type spatial;
render_mode diffuse_lambert_wrap, specular_schlick_ggx;
#include "res://shaders/island_time.gdshaderinc"

global uniform vec4 mill_season;

uniform sampler2D brush : repeat_enable, filter_linear_mipmap;
uniform bool distant = false;
uniform bool paddles = false;
uniform float warmth = 0.25;
varying vec3 pigment;
varying vec3 point;
varying float height;
varying float slope;
varying flat int finish;

void vertex() {
	finish = int(round(16.0 * COLOR.a));
	point = VERTEX;
	if (finish == 7 || finish == 8) {
		VERTEX.xz += vec2(.014,.019) * sin(ISLAND_TIME * 1.8 + dot(point,vec3(3.2,0.6,1.9)));
	}
	height = (MODEL_MATRIX * vec4(VERTEX,1.)).y;
	slope = NORMAL.y;
	pigment = pow(max(COLOR.rgb, vec3(.001)), vec3(2.2));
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
		base = mix(base,base * vec3(.55,.73,.36),
			(1. - smoothstep(.0,.71,height)) * smoothstep(.38,.62,wash));
	} else if (finish == 3) {
		base = mix(base,pigment,.48)*vec3(1.,.836,.71);
	} else if (finish == 4) {
		base *= vec3(.78,.608,.62);
	} else if (finish == 5 || finish == 9) {
		rough = .48;
	} else if (finish == 6) {
		base *= .35;
		light = pigment * vec3(1.14,1.0,.62) * (.39 + warmth*1.57)
			* (.91 + .093 * wash + .023 * sin(ISLAND_TIME*3.+point.x*4.));
	} else if (finish == 7) {
		base = mix(base,vec3(.66,.16,.03)*(.6+wash),mill_season.z);
	}
	if (!paddles && mill_season.w > 0.) {
		float frost = smoothstep(.31,.67,slope + bristle*.28) * mill_season.w;
		base = mix(base,vec3(.83,.91,1.)*(.81+.22*wash),frost);
	}
	float wet = 1.0-smoothstep(-.05,paddles ? .47 : .28,height);
	base *= 1.0-.52*wet;
	ALBEDO = base;
	EMISSION = light + base * .071;
	ROUGHNESS = rough-.24*wet;
}
