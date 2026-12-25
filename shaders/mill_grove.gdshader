shader_type spatial;
render_mode cull_disabled, specular_disabled;
#include "res://shaders/island_time.gdshaderinc"
global uniform vec4 mill_season;
uniform sampler2D leaf : source_color, filter_linear_mipmap;
uniform bool evergreen = false;
varying float canopy;
varying float light;

void vertex() {
	vec3 pos = (MODEL_MATRIX * vec4(VERTEX,1.)).xyz;
	light = (MODEL_MATRIX * vec4(NORMAL,0.)).y;
	// A slight follow-through at the tips. Trunks stay still.
	canopy = sin(dot(pos,vec3(1.47,.72,.74))) * .5 + .5;
	float tip = smoothstep(1.65,7.35,pos.y);
	VERTEX.x += .048*tip*sin(ISLAND_TIME*1.72+pos.y*.85+.38*pos.x);
	VERTEX.z += .021*tip*sin(ISLAND_TIME*2.35+pos.z*.86);
}

void fragment() {
	vec4 tex = texture(leaf,UV);
	float value = dot(tex.rgb,vec3(.21,.72,.07));
	vec3 autumn = mix(vec3(.28,.067,.017),vec3(.814,.406,.078),canopy);
	if (evergreen) autumn = vec3(.24,.481,.242);
	vec3 blue = evergreen ? vec3(.022,.082,.08) : vec3(.056,.123,.20);
	float snow = smoothstep(-.29,.92,light*.65 + canopy*.57 + value*.94);
	vec3 frost = mix(blue,vec3(.452,.586,.708),snow);
	vec3 paint = tex.rgb * (.79 + mill_season.x*vec3(.11,.18,.12));
	paint = mix(paint,autumn*(.17+1.53*value),mill_season.z);
	paint = mix(paint,frost*(.36+1.33*value),mill_season.w);
	ALBEDO = paint;
	ALPHA = tex.a;
	ALPHA_SCISSOR_THRESHOLD = .202;
}
