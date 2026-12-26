shader_type spatial;
render_mode depth_draw_opaque, unshaded, fog_disabled;
#include "river_light.gdshaderinc"

// The riverbed is opaque. Shade the imported albedo and moving caustic
// together so the surface refracts the final colour, also at eye level.
uniform sampler2D mineral : source_color, filter_linear_mipmap;
uniform vec4 riverbed : source_color = vec4(.12,.27,.24,1.);
varying vec2 ground;
varying float facet;

void vertex() {
	ground=(MODEL_MATRIX*vec4(VERTEX,1.)).xz-water_center;
	vec3 normal=normalize(MODEL_NORMAL_MATRIX*NORMAL);
	facet=.19+.81*clamp(dot(normal,vec3(.269,.927,.262)),0.,1.);
}

void fragment() {
	vec3 stone=texture(mineral,UV).rgb;
	float light=river_caustic(ground);
	vec3 ambient=riverbed.rgb*vec3(.83,.94,1.31);
	vec3 rock=(stone*.79+ambient)*(.54+facet*.57);
	vec3 shade=mix(rock,ambient*facet,underwater_darkening);
	ALBEDO=mix(shade,caustic_color.rgb,light*(.461+.539*facet));
}
