#include "pigments.gdshaderinc"

// Second UV channel is part of the baked model. The tint of an individual
// leaf/stave and its finish never require separate materials or draw calls.
global uniform vec4 mill_season;
global uniform float garden_clock;
uniform sampler2D brush : repeat_enable, filter_linear_mipmap;
uniform bool distant = false;
uniform bool gallery = false;
uniform float dusk : hint_range(0.,1.) = 0.;
uniform float shower : hint_range(0.,1.) = 0.;

varying flat int finish;
varying vec3 pigment;
varying vec3 point;
varying float slope;
varying flat float phase;
varying flat float wet;
varying flat float course;

mat2 bend(float angle) {
	float c = cos(angle);
	float s = sin(angle);
	return mat2(vec2(c,s),vec2(-s,c));
}

float placement(float birth) {
	// Source models are rooted in the soil. Overshoot once and settle.
	if (birth <= 0.) return 1.;
	float u = clamp((garden_clock-birth)*2.65,0.,1.)-1.;
	return .994 + .994*u*u*(2.25*u+1.25) + .006;
}

float finish_wash(vec3 p) {
	if (distant) return .5;
	vec2 uv = p.xy + vec2(.615,.372)*p.z;
	return texture(brush,uv*2.71).r;
}

vec3 weathered(vec3 tint,float grain,float incline) {
	float frost = smoothstep(.3,.9,incline+grain*.19)*mill_season.w;
	tint *= .88+.222*grain;
	tint *= 1.-shower*.123*(1.-mill_season.w);
	tint = mix(tint,vec3(.766,.892,1.)*(.86+.25*grain),frost);
	return tint*(.75+.25*smoothstep(-.05,.17,point.y));
}
