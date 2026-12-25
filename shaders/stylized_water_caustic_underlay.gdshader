shader_type spatial;
render_mode depth_draw_opaque, cull_disabled, unshaded, fog_disabled;
#include "res://shaders/island_time.gdshaderinc"

uniform vec4 underlay_color : source_color = vec4(0.16, 0.50, 0.57, 1.0);
uniform vec4 caustic_color : source_color = vec4(0.32, 0.72, 0.76, 1.0);
uniform float cell_scale : hint_range(0.2, 8.0, 0.01) = 1.55;
uniform float animation_speed : hint_range(0.0, 1.0, 0.01) = 0.07;
uniform float line_width : hint_range(0.005, 0.2, 0.005) = 0.018;
uniform float line_softness : hint_range(0.005, 0.2, 0.005) = 0.026;
uniform float caustic_strength : hint_range(0.0, 1.0, 0.01) = 0.58;
uniform float line_wobble_strength : hint_range(0.0, 0.6, 0.01) = 0.26;
uniform float line_bulge_strength : hint_range(0.0, 1.0, 0.01) = 0.82;
uniform float line_bulge_size : hint_range(0.0, 3.0, 0.01) = 1.45;
uniform float line_bulge_scale : hint_range(0.1, 3.0, 0.01) = 1.8;
uniform float line_distortion_scale : hint_range(0.2, 4.0, 0.01) = 1.4;
uniform vec2 pattern_offset = vec2(0.48, -0.34);
uniform vec2 water_center = vec2(0.0);
uniform float underlay_radius : hint_range(4.0, 40.0, 0.1) = 19.0;
uniform float basin_center_depth : hint_range(0.0, 2.5, 0.05) = 0.72;
uniform float basin_edge_depth : hint_range(0.0, 2.5, 0.05) = 0.18;
uniform float ground_variation : hint_range(0.0, 0.5, 0.01) = 0.14;
uniform float ground_variation_scale : hint_range(0.05, 2.0, 0.01) = 0.28;

varying vec3 world_position;

#include "res://shaders/river_cells.gdshaderinc"

void vertex()
{
	vec3 base_world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	vec2 relative_position = base_world_position.xz - water_center;
	float radial_distance = clamp(
		length(relative_position) / max(underlay_radius, 0.001),
		0.0,
		1.0);
	float edge_blend = smoothstep(0.12, 1.0, radial_distance);
	float basin_depth = mix(
		basin_center_depth,
		basin_edge_depth,
		edge_blend);
	float broad_variation = value_noise(
		relative_position * ground_variation_scale + vec2(12.7, 4.3));
	float detail_variation = value_noise(
		relative_position * ground_variation_scale * 2.35 + vec2(3.1, 19.6));
	float natural_variation = (
		broad_variation * 0.72 + detail_variation * 0.28) * 2.0 - 1.0;
	VERTEX.y -= max(
		0.0,
		basin_depth + natural_variation * ground_variation);
	world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment()
{
	vec2 relative_position = world_position.xz - water_center;

	if (length(relative_position) > underlay_radius)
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
	float cell_tone = smoothstep(0.18, 0.85, cell_data.y);
	vec3 base_water_color = underlay_color.rgb * vec3(
		0.625,
		0.68,
		0.736842);
	vec3 water_color = mix(
		base_water_color,
		underlay_color.rgb,
		cell_tone * 0.38);
	water_color = mix(
		water_color,
		caustic_color.rgb,
		caustic * caustic_strength);

	ALBEDO = water_color;
	EMISSION = caustic_color.rgb * caustic * 0.035;
}
