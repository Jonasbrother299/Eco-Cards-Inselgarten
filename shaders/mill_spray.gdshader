shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, fog_disabled;
#include "res://shaders/island_time.gdshaderinc"

uniform float flow = 0.;
varying float glint;
void vertex() {
	// One instanced draw. Each drop follows a ballistic arc from the rim.
	vec4 seed = INSTANCE_CUSTOM;
	float side = seed.x < .32 ? -1. : 1.;
	float lift = (1.87 + 2.21*seed.y) * flow;
	float period = max(.22, 2.*lift/9.81);
	float t = fract(ISLAND_TIME / period + seed.w) * period;
	vec3 velocity = vec3(side*(.3+seed.z*1.12),lift-9.81*t,(seed.x-.44)*.81);
	vec3 origin = vec3(side*(.51+.36*seed.w),.018,(seed.z-.5)*.81);
	vec3 offset = origin + velocity*t + vec3(0.,4.905*t*t,0.);
	vec3 streak = vec3(VERTEX.x,VERTEX.y*(1.1 + .68*abs(velocity.y)),VERTEX.z);
	float extent = (.012+.032*seed.w)*sqrt(flow);
	VERTEX = offset + streak*extent;
	glint = .48 + .56*seed.y;
}
void fragment() {
	ALBEDO = vec3(.69,.97,1.)*glint;
}
