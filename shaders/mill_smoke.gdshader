shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
#include "res://shaders/island_time.gdshaderinc"

uniform float cold = 0.;
varying float age;
void vertex() {
	vec4 seed = INSTANCE_CUSTOM;
	age = fract(ISLAND_TIME*.26 + seed.x);
	float x = age * age;
	vec3 drift = vec3(-2.2*x + .18*sin(9.*age+seed.w*6.),age*3.46,
		.19*sin(age*7.+seed.z*4.));
	vec3 centre = (MODELVIEW_MATRIX * vec4(drift,1.)).xyz;
	MODELVIEW_MATRIX = mat4(vec4(1.,0.,0.,0.),vec4(0.,1.,0.,0.),vec4(0.,0.,1.,0.),vec4(centre,1.));
	VERTEX *= (.29+.36*seed.y+age*1.35);
}
void fragment() {
	float curl = length(UV-.5)+.023*sin(10.*UV.x+ISLAND_TIME)*sin(12.*UV.y-ISLAND_TIME);
	float cloud = (1.-smoothstep(.13,.493,curl)) * smoothstep(0.,.13,age)*(1.-age);
	ALBEDO = mix(vec3(.63,.62,.56),vec3(.91,.96,1.),cold);
	ALPHA = (.21+.12*cold)*cloud;
}
