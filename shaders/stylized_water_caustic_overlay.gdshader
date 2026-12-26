shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, unshaded, fog_disabled;
#include "river_light.gdshaderinc"

// User-supplied rock scenes retain their own materials under this pass.
varying vec3 world_position;

void vertex()
{
	world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment()
{
	vec2 relative_position = world_position.xz - water_center;

	if (length(relative_position) > water_radius)
		discard;

	float darkening = clamp(underwater_darkening, 0.0, 1.0);
	float caustic_alpha = river_caustic(relative_position);
	float overlay_alpha = darkening + caustic_alpha * (1.0 - darkening);
	vec3 overlay_color =
		underwater_tint.rgb * darkening * (1.0 - caustic_alpha) +
		caustic_color.rgb * caustic_alpha;

	ALBEDO = overlay_color / max(overlay_alpha, 0.001);
	ALPHA = overlay_alpha;
}
