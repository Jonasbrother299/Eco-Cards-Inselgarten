shader_type spatial;
render_mode specular_disabled, cull_disabled;
#include "res://shaders/island_time.gdshaderinc"
#include "res://shaders/footfall.gdshaderinc"

global uniform vec4 mill_season;

uniform sampler2D wind_noise : repeat_enable, filter_linear_mipmap;

uniform vec4 grass_shadow_color : source_color = vec4(0.028, 0.075, 0.032, 1.0);
uniform vec4 grass_base_color : source_color = vec4(0.095, 0.205, 0.070, 1.0);
uniform vec4 grass_light_color : source_color = vec4(0.275, 0.360, 0.125, 1.0);
uniform vec4 grass_cool_color : source_color = vec4(0.045, 0.145, 0.105, 1.0);
uniform vec4 grass_warm_color : source_color = vec4(0.205, 0.255, 0.085, 1.0);
uniform vec4 grass_wind_light_color : source_color = vec4(0.380, 0.460, 0.180, 1.0);
uniform vec4 grass_dry_shadow_color : source_color = vec4(0.135, 0.090, 0.045, 1.0);
uniform vec4 grass_dry_color : source_color = vec4(0.260, 0.180, 0.075, 1.0);
uniform vec4 grass_dry_light_color : source_color = vec4(0.385, 0.310, 0.145, 1.0);
uniform vec4 grass_dry_green_color : source_color = vec4(0.105, 0.155, 0.070, 1.0);

uniform float patch_scale : hint_range(0.01, 1.0) = 0.085;
uniform float height_patch_scale : hint_range(0.01, 1.0) = 0.18;
uniform float height_patch_min : hint_range(0.1, 1.0) = 0.52;
uniform float toon_threshold : hint_range(-1.0, 1.0) = 0.28;
uniform float toon_softness : hint_range(0.001, 0.5) = 0.24;
uniform float toon_shadow_strength : hint_range(0.0, 1.0) = 0.68;

uniform vec2 wind_direction = vec2(0.894, 0.447);
uniform float wind_wave_scale : hint_range(0.01, 1.0) = 0.07;
uniform float wind_detail_scale : hint_range(0.01, 2.0) = 0.24;
uniform float wind_gust_strength : hint_range(0.0, 1.0) = 0.06;
uniform float wind_gust_threshold : hint_range(0.1, 0.9) = 0.70;
uniform float wind_gust_softness : hint_range(0.01, 0.5) = 0.08;
uniform float wind_gust_speed_multiplier : hint_range(0.5, 4.0, 0.5) = 0.5;
uniform float wind_gust_patch_scale : hint_range(0.1, 2.0, 0.05) = 0.48;
uniform float tile_color_blend_width : hint_range(0.05, 1.0) = 0.95;

instance uniform vec4 grass_state = vec4(1.0, 0.92, 0.0, 0.0);
instance uniform vec4 grass_wind = vec4(0.035, 0.075, 0.07, 0.012);
instance uniform vec4 grass_border = vec4(0.0);
instance uniform vec4 grass_border_directions_01 = vec4(0.0);
instance uniform vec4 grass_border_directions_23 = vec4(0.0);
instance uniform vec4 grass_border_directions_45 = vec4(0.0);
instance uniform vec4 grass_outer_edges_0123 = vec4(0.0);
// xy: last two bank edges, zw: uniform dryness and size across all neighbours.
instance uniform vec4 grass_outer_edges_45 = vec4(0.0);
instance uniform vec4 grass_neighbor_dry_01 = vec4(0.0);
instance uniform vec4 grass_neighbor_dry_23 = vec4(0.0);
instance uniform vec4 grass_neighbor_dry_45 = vec4(0.0);
instance uniform vec4 grass_neighbor_state_01 = vec4(0.0);
instance uniform vec4 grass_neighbor_state_23 = vec4(0.0);
instance uniform vec4 grass_neighbor_state_45 = vec4(0.0);
instance uniform vec4 canopy_shadow = vec4(1.0, 1.0, 1.0, 0.0);
// xyz: Wurzelschatten, w: Grashöhenfaktor; beide teilen sich einen Instance-Uniform-Slot.
instance uniform vec4 grass_appearance = vec4(0.58, 0.72, 0.16, 1.0);

varying float blade_tip;
varying float wind_shadow;
varying vec3 grass_world_position;
varying float blade_dry_amount;
varying flat vec2 grass_root_world_position;

vec2 safe_normalize(vec2 value, vec2 fallback) {
	float value_length = length(value);
	return value_length > 0.0001 ? value / value_length : fallback;
}

float hash_position(vec2 position) {
	return fract(sin(dot(position, vec2(12.9898, 78.233))) * 43758.5453);
}

vec4 projections(vec2 p) {
	return vec4(dot(p,grass_border_directions_01.xy), dot(p,grass_border_directions_01.zw),
	            dot(p,grass_border_directions_23.xy), dot(p,grass_border_directions_23.zw));
}

vec2 last_edges(vec2 p) {
	return vec2(dot(p,grass_border_directions_45.xy), dot(p,grass_border_directions_45.zw));
}

// Only plots next to a different neighbour need to blend. The boundary
// still clips the bank, even when the meadow itself has a uniform colour.
vec2 plot_state(vec3 root, vec3 point, out float outside_border, out float dryness) {
	outside_border = 0.0;
	dryness = grass_state.z;
	if (grass_border.z <= 0.) return grass_state.xy;
	vec2 p = root.xz - grass_border.xy;
	vec4 proj = projections(p);
	vec2 last = last_edges(p);
	float edge = max(grass_border.z - grass_border.w, 0.);
	outside_border = min(1., dot(grass_outer_edges_0123, step(vec4(edge), proj)) +
		dot(grass_outer_edges_45.xy, step(vec2(edge), last)));
	if (grass_outer_edges_45.z > 0. && grass_outer_edges_45.w > 0.) return grass_state.xy;

	float inner = grass_border.z - tile_color_blend_width;
	vec4 mask = vec4(grass_neighbor_dry_01.yw, grass_neighbor_dry_23.yw);
	vec2 end = grass_neighbor_dry_45.yw;
	if (grass_outer_edges_45.z == 0.) {
		vec2 q = point.xz - grass_border.xy;
		vec4 w = mask * smoothstep(inner, grass_border.z, projections(q));
		vec2 tail = end * smoothstep(inner, grass_border.z, last_edges(q));
		float dry = grass_state.z + dot(w, vec4(grass_neighbor_dry_01.xz, grass_neighbor_dry_23.xz))
			+ dot(tail, grass_neighbor_dry_45.xz);
		dryness = clamp(dry / (1. + dot(w, vec4(1.)) + tail.x + tail.y), 0., 1.);
	}
	if (grass_outer_edges_45.w > 0.) return grass_state.xy;
	vec4 weights = mask * smoothstep(inner, grass_border.z, proj);
	vec2 rest = end * smoothstep(inner, grass_border.z, last);
	vec2 size = grass_state.xy + grass_neighbor_state_01.xy * weights.x +
		grass_neighbor_state_01.zw * weights.y + grass_neighbor_state_23.xy * weights.z +
		grass_neighbor_state_23.zw * weights.w + grass_neighbor_state_45.xy * rest.x +
		grass_neighbor_state_45.zw * rest.y;
	return size / (1. + dot(weights,vec4(1.)) + rest.x + rest.y);
}

void vertex() {
	vec3 instance_world_position = MODEL_MATRIX[3].xyz;
	vec3 undeformed_world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	float instance_random = hash_position(
		instance_world_position.xz + vec2(grass_state.w * 7.31, grass_state.w * 3.17)
	);
	float painted_normal_x = texture(
		wind_noise,
		instance_world_position.xz * patch_scale * 1.8 + vec2(0.23, 0.61)
	).r * 2.0 - 1.0;
	float painted_normal_z = texture(
		wind_noise,
		instance_world_position.xz * patch_scale * 1.8 + vec2(0.79, 0.17)
	).r * 2.0 - 1.0;
	vec3 painted_world_normal = vec3(painted_normal_x * 0.34, 1.0, painted_normal_z * 0.34);
	vec3 painted_local_normal = normalize(
		transpose(mat3(MODEL_MATRIX)) * painted_world_normal
	);
	float height_patch_noise = texture(
		wind_noise,
		instance_world_position.xz * height_patch_scale + vec2(0.17, 0.83)
	).r;
	float height_patch = mix(
		height_patch_min,
		1.0,
		smoothstep(0.30, 0.72, height_patch_noise)
	);
	grass_root_world_position = instance_world_position.xz;

	float outside_border;
	float dryness;
	vec2 blended_grass_state = plot_state(
		instance_world_position, undeformed_world_position, outside_border, dryness
	);
	blade_dry_amount = dryness;
	float blade_visibility =
		step(instance_random, clamp(blended_grass_state.x, 0.0, 1.0)) *
		(1.0 - outside_border);
	// A positive value also skips the neighbouring size blend. Use the
	// same eased fraction for every tuft, with individual start and end.
	float gate = grass_outer_edges_45.w;
	float growth = gate > 0. ? gate - 1. : -gate;
	float blocker_visibility = smoothstep(0., 1., mix(INSTANCE_CUSTOM.r, INSTANCE_CUSTOM.a, growth));
	// On the outer shore there are no neighbours or construction
	// fades. Fade only the tips whose rank has passed the visible range.
	if (grass_border.z <= 0. && grass_outer_edges_45.z > 0.) {
		vec3 eye = CAMERA_POSITION_WORLD - instance_world_position;
		float lost = grass_outer_edges_45.z * smoothstep(0., 1.,
			dot(eye,eye) * grass_outer_edges_45.x + grass_outer_edges_45.y);
		blocker_visibility *= smoothstep(0., .14, 1.14 - lost - INSTANCE_CUSTOM.a);
		VERTEX.xz *= 1. + lost * .83;
	}
	blade_visibility *= step(instance_random * 0.22, blocker_visibility);
	blade_tip = smoothstep(0.0, 0.16, VERTEX.y);

	vec2 cross_direction = vec2(-wind_direction.y, wind_direction.x);
	float wave_phase = TAU * (
		dot(instance_world_position.xz, wind_direction) * wind_wave_scale +
		ISLAND_TIME * grass_wind.x
	);
	float detail_phase = TAU * (
		dot(instance_world_position.xz, cross_direction) * wind_detail_scale -
		ISLAND_TIME * grass_wind.z
	);
	float wave = sin(wave_phase);
	float detail = sin(detail_phase + wave * 0.35);
	float bend =
		wave * grass_wind.y +
		detail * grass_wind.w;
	float curve_profile = blade_tip * blade_tip;
	// Tufts have equal X and Z scales. Projection onto the two ground
	// axes gives the same direction as a normalized inverse transform.
	vec2 local_wind = safe_normalize(vec2(
		dot(MODEL_MATRIX[0].xz, wind_direction),
		dot(MODEL_MATRIX[2].xz, wind_direction)
	), vec2(1.0, 0.0));

	VERTEX.y *= max(blended_grass_state.y * height_patch, 0.0);
	VERTEX.xz += INSTANCE_CUSTOM.gb * curve_profile;
	VERTEX.xz += local_wind * bend * blade_tip;
	VERTEX.y -= abs(bend) * blade_tip * 0.10;
	if (garden_foot.z>0.) {
		vec2 offset=instance_world_position.xz-garden_foot.xy;
		if (dot(offset,offset)<4.12) {
			vec3 push=footfall(offset);
			vec2 local=vec2(dot(push.xy,MODEL_MATRIX[0].xz),dot(push.xy,MODEL_MATRIX[2].xz));
			// Project into the individual tuft's frame, retaining its
			// natural lean. Flatten the tips just under the moving foot.
			float inv_scale=inversesqrt(max(.002,dot(MODEL_MATRIX[0].xz,MODEL_MATRIX[0].xz)));
			VERTEX.xz+=local*(inv_scale*.137*curve_profile);
			VERTEX.y*=1.-push.z*.63*blade_tip;
		}
	}
	VERTEX.xz *= mix(0.18, 1.0, blocker_visibility);
	VERTEX.y *= blocker_visibility * max(grass_appearance.w, 0.0);
	NORMAL = normalize(mix(NORMAL, painted_local_normal, 0.68));

	if (blade_visibility < 0.5) {
		VERTEX *= 0.0;
	}

	wind_shadow = smoothstep(0.2, 0.8, abs(wave * 0.75 + detail * 0.25));
	grass_world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	float painted_value = mix(0.56, 0.92, blade_tip);
	float large_patch = texture(
		wind_noise,
		grass_world_position.xz * patch_scale + vec2(0.31, 0.73)
	).r;
	float secondary_patch = texture(
		wind_noise,
		grass_world_position.xz * patch_scale * 0.47 + vec2(0.67, 0.19)
	).r;
	float cool_patch = 1.0 - smoothstep(0.22, 0.78, large_patch);
	float warm_patch = smoothstep(0.25, 0.82, secondary_patch);
	vec2 gust_direction = safe_normalize(
		wind_direction,
		vec2(1.0, 0.0)
	);
	vec2 gust_cross_direction = vec2(
		-gust_direction.y,
		gust_direction.x
	);
	float gust_time =
		ISLAND_TIME * grass_wind.x * wind_gust_speed_multiplier;
	vec2 gust_primary_space = vec2(
		dot(grass_root_world_position, gust_direction) * 0.72,
		dot(grass_root_world_position, gust_cross_direction) * 1.45
	);
	float gust_primary = texture(
		wind_noise,
		gust_primary_space * wind_gust_patch_scale - vec2(gust_time, 0.0)
	).r;
	float gust_primary_mask = smoothstep(
		wind_gust_threshold - wind_gust_softness,
		wind_gust_threshold + wind_gust_softness,
		gust_primary
	);
	float gust_patch_mask = smoothstep(0.30, 0.78, secondary_patch);
	float wind_gust = gust_primary_mask * mix(0.58, 1.0, gust_patch_mask);

	vec3 grass_color = mix(
		grass_shadow_color.rgb,
		grass_base_color.rgb,
		painted_value * 0.82);
	grass_color = mix(grass_color, grass_light_color.rgb, blade_tip * 0.27);
	grass_color = mix(grass_color, grass_cool_color.rgb, cool_patch * 0.32);
	grass_color = mix(grass_color, grass_warm_color.rgb, warm_patch * 0.25);
	grass_color = mix(grass_color, grass_shadow_color.rgb, wind_shadow * 0.08);
	float dry_mix_amount =
		smoothstep(0.0, 1.0, blade_dry_amount) * 0.88;
	if (dry_mix_amount > 0.001) {
		float dry_patch = secondary_patch;
		float dry_light_patch = large_patch;
		float green_patch = mix(large_patch, secondary_patch, 0.42);
		vec3 varied_dry_color = mix(
			grass_dry_shadow_color.rgb,
			grass_dry_color.rgb,
			smoothstep(0.0, 1.0, dry_patch));
		varied_dry_color = mix(
			varied_dry_color,
			grass_dry_light_color.rgb,
			smoothstep(0.18, 0.98, dry_light_patch) * 0.30);
		varied_dry_color = mix(
			varied_dry_color,
			grass_dry_green_color.rgb,
			0.05);
		varied_dry_color = mix(
			varied_dry_color,
			grass_dry_green_color.rgb,
			smoothstep(0.25, 0.95, green_patch) * 0.16);
		float natural_green_patch = smoothstep(0.48, 0.92, green_patch);
		dry_mix_amount *= 1.0 - natural_green_patch * 0.24;
		grass_color = mix(grass_color, varied_dry_color, dry_mix_amount);
	}
	float wind_light_amount =
		wind_gust * wind_gust_strength * mix(0.72, 1.0, blade_tip);
	grass_color = mix(
		grass_color,
		grass_wind_light_color.rgb,
		wind_light_amount
	);
	float root_shadow_mask = 1.0 - smoothstep(
		0.0,
		max(grass_appearance.y, 0.001),
		blade_tip
	);
	float root_shadow_variation = mix(
		1.0 - grass_appearance.z,
		1.0,
		mix(large_patch, secondary_patch, 0.45)
	);
	grass_color *= 1.0 -
		root_shadow_mask *
		root_shadow_variation *
		grass_appearance.x;
	grass_color *= mix(
		vec3(1.0),
		canopy_shadow.rgb,
		clamp(canopy_shadow.a, 0.0, 1.0)
	);

	// Preserve the existing wind, canopy shade, blockers and grass density.
	// Use the very same painted variation to break up straw and patches of snow.
	if (dot(mill_season,vec4(1.)) > 0.) {
		grass_color *= vec3(1.)+mill_season.x*vec3(.07,.38,.24)+mill_season.y*vec3(-.07,.08,-.15);
		float value = dot(grass_color,vec3(.23,.66,.11));
		vec3 straw = mix(vec3(.592,.144,.038),vec3(.785,.537,.131),large_patch);
		grass_color = mix(grass_color,straw*(.096+1.637*value),mill_season.z*.75);
		float frost = smoothstep(.274,.618,large_patch*.62+secondary_patch*.38+blade_tip*.2);
		vec3 winter = mix(vec3(.109,.164,.174),vec3(.524,.678,.807),frost);
		grass_color = mix(grass_color,winter*(.325+1.125*value+.082*blade_tip),mill_season.w);
	}
	ALBEDO = grass_color;
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
}

void light() {
	float light_facing = dot(NORMAL, LIGHT);
	float light_band = smoothstep(
		toon_threshold - toon_softness,
		toon_threshold + toon_softness,
		light_facing
	);
	vec3 toon_value = mix(vec3(toon_shadow_strength), vec3(1.0), light_band);
	DIFFUSE_LIGHT += toon_value * ATTENUATION * LIGHT_COLOR;
}
