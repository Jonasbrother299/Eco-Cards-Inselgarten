shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, unshaded, fog_disabled;
#include "res://shaders/island_time.gdshaderinc"

uniform vec4 caustic_color : source_color = vec4(0.32, 0.72, 0.76, 1.0);
uniform vec4 underwater_tint : source_color = vec4(0.02, 0.045, 0.05, 1.0);
uniform float underwater_darkening : hint_range(0.0, 1.0, 0.01) = 0.84;
uniform float cell_scale : hint_range(0.2, 8.0, 0.01) = 1.55;
uniform float animation_speed : hint_range(0.0, 1.0, 0.01) = 0.07;
uniform float line_width : hint_range(0.005, 0.2, 0.005) = 0.018;
uniform float line_softness : hint_range(0.005, 0.2, 0.005) = 0.026;
uniform float caustic_strength : hint_range(0.0, 2.0, 0.01) = 0.62;
uniform float line_wobble_strength : hint_range(0.0, 0.6, 0.01) = 0.26;
uniform float line_bulge_strength : hint_range(0.0, 1.0, 0.01) = 0.82;
uniform float line_bulge_size : hint_range(0.0, 3.0, 0.01) = 1.45;
uniform float line_bulge_scale : hint_range(0.1, 3.0, 0.01) = 1.8;
uniform float line_distortion_scale : hint_range(0.2, 4.0, 0.01) = 1.4;
uniform vec2 pattern_offset = vec2(0.48, -0.34);
uniform vec2 water_center = vec2(0.0);
uniform float water_radius : hint_range(4.0, 40.0, 0.1) = 19.0;

varying vec3 world_position;

#include "res://shaders/river_cells.gdshaderinc"

void vertex()
{
	world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment()
{
	vec2 relative_position = world_position.xz - water_center;

	if (length(relative_position) > water_radius)
		discard;

	float time_value = ISLAND_TIME * animation_speed;
	vec2 cell_position = relative_position * cell_scale + pattern_offset;
	cell_position += vec2(
		sin(relative_position.y * 0.16 + time_value),
		cos(relative_position.x * 0.14 - time_value)) * 0.12;
	cell_position = wobble_cell_position(
		cell_position,
		time_value,
		line_wobble_strength,
		line_distortion_scale);
	vec4 cell_data = cellular_metrics(cell_position, time_value);
	float caustic = 1.0 - smoothstep(
		line_width,
		line_width + line_softness,
		cell_data.x);
	float rounded_lobe = rounded_line_lobe(
		cell_data.x,
		cell_data.w,
		cell_data.z);
	caustic = max(caustic, rounded_lobe);

	float darkening = clamp(underwater_darkening, 0.0, 1.0);
	float caustic_alpha = clamp(caustic * caustic_strength, 0.0, 1.0);
	float overlay_alpha = darkening + caustic_alpha * (1.0 - darkening);
	vec3 overlay_color =
		underwater_tint.rgb * darkening * (1.0 - caustic_alpha) +
		caustic_color.rgb * caustic_alpha;

	ALBEDO = overlay_color / max(overlay_alpha, 0.001);
	ALPHA = overlay_alpha;
}
