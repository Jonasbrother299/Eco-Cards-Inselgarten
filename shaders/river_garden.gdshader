shader_type spatial;
render_mode cull_disabled, specular_disabled, diffuse_lambert_wrap;
#include "res://shaders/island_time.gdshaderinc"

global uniform vec4 mill_season;

uniform int moorings=0;
uniform int crossings=0;
uniform sampler2D brush : repeat_enable, filter_linear_mipmap;
varying vec3 paint;
varying vec2 grain;

void vertex() {
	// A slight heave on the water. Higher up the bend of a reed increases
	// towards the tip while the root stays under the surface.
	vec2 p = VERTEX.xz;
	float wind = sin(dot(p, vec2(0.39, 0.21)) + ISLAND_TIME * 1.64);
	float swell = sin(dot(p, vec2(1.38, 0.78)) - ISLAND_TIME * 1.21) + 0.4 * wind;
	float height = max(0.0, VERTEX.y);
	float blade = smoothstep(0.08, 0.48, height);
	VERTEX.y += (1.0 - blade) * 0.012 * swell;
	VERTEX.xz += height * height * vec2(0.042, 0.025) * wind;
	if ((moorings!=0 && (moorings & (int(UV2.x) | (int(UV2.y)<<12)))!=0) ||
			(crossings!=0 && (crossings & (int(UV.x) | (int(UV.y)<<12)))!=0))
		VERTEX=vec3(0.,-.31,0.);
	paint = pow(COLOR.rgb, vec3(2.2));
	grain = (p + VERTEX.y * vec2(0.14, 0.22)) * 0.91;
}

void fragment() {
	float stroke = texture(brush, grain).r;
	vec3 pad = paint * (0.425 + 0.16 * stroke);
	pad = mix(pad,pad * vec3(2.61,.71,.42),mill_season.z);
	pad = mix(pad,vec3(.37,.566,.66)*(.66+stroke*.5),mill_season.w);
	ALBEDO = pad;
	EMISSION = paint * 0.062;
	ROUGHNESS = 0.93;
}
