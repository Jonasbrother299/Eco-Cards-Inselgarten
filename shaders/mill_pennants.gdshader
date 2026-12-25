shader_type spatial;
render_mode cull_disabled, specular_disabled;
#include "res://shaders/island_time.gdshaderinc"
uniform sampler2D silk : source_color, filter_linear_mipmap, repeat_disable;
uniform vec4 seals;
varying float pleat;

void vertex() {
	// UV2 holds the stamp and how far the thread can move from the rope.
	float loose = UV2.y;
	float reach = seals[int(UV2.x)];
	float wind = VERTEX.x * 2.8 + ISLAND_TIME * 2.31;
	float swell = .5 + .5*sin(wind-loose*2.7);
	float ripple = sin(VERTEX.x * 15. + loose * 3.2 + ISLAND_TIME * 2.1);
	pleat = .88 + ripple*.066 + .12*swell;
	VERTEX.z += loose * (.05 + .116*swell + .036*ripple);
	VERTEX.x += loose * (.02*ripple + .065*swell*swell);
	VERTEX.y += loose * (.043*swell + .013*ripple);
	// A missing seal folds to a point on the rope (no discarded pixels).
	VERTEX = mix(vec3(0.,3.45,.49), VERTEX, reach);
}

void fragment() {
	vec3 colour = texture(silk,UV).rgb * pleat;
	ALBEDO = colour;
	EMISSION = colour * vec3(.24,.205,.174);
	ROUGHNESS = .91;
}
