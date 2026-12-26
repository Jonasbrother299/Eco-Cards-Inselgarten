shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, unshaded, fog_disabled;
#include "res://shaders/island_time.gdshaderinc"

global uniform vec4 mill_season;

uniform sampler2D depth_texture : hint_depth_texture, repeat_disable, filter_nearest;
uniform sampler2D screen_texture : hint_screen_texture, repeat_disable, filter_linear;

uniform vec4 surface_color : source_color = vec4(0.14, 0.46, 0.54, 1.0);
uniform vec4 line_color : source_color = vec4(0.32, 0.72, 0.76, 1.0);
uniform vec4 foam_color : source_color = vec4(1.0);
uniform vec4 rain_ripple_color : source_color = vec4(0.72, 0.92, 0.96, 1.0);

uniform float cell_scale : hint_range(0.2, 8.0, 0.01) = 2.30;
uniform float animation_speed : hint_range(0.0, 1.0, 0.01) = 0.07;
uniform float refraction_strength : hint_range(0.0, 0.05, 0.0005) = 0.008;
uniform float refraction_mix : hint_range(0.0, 1.0, 0.01) = 0.32;
uniform float refraction_edge_reach : hint_range(0.02, 1.5, 0.01) = 0.55;
uniform float refraction_edge_falloff : hint_range(0.1, 6.0, 0.05) = 1.35;
uniform float refraction_center_strength : hint_range(0.0, 1.0, 0.01) = 0.16;
uniform float refraction_scale : hint_range(0.1, 8.0, 0.05) = 1.30;
uniform float refraction_speed : hint_range(0.0, 3.0, 0.01) = 0.16;
uniform float line_width : hint_range(0.005, 0.2, 0.005) = 0.018;
uniform float line_softness : hint_range(0.005, 0.2, 0.005) = 0.026;
uniform float line_strength : hint_range(0.0, 1.0, 0.01) = 0.58;
uniform float line_wobble_strength : hint_range(0.0, 0.6, 0.01) = 0.26;
uniform float line_bulge_strength : hint_range(0.0, 1.0, 0.01) = 0.82;
uniform float line_bulge_size : hint_range(0.0, 3.0, 0.01) = 1.45;
uniform float line_bulge_scale : hint_range(0.1, 3.0, 0.01) = 1.8;
uniform float line_distortion_scale : hint_range(0.2, 4.0, 0.01) = 1.4;
uniform float wave_height : hint_range(0.0, 0.05, 0.001) = 0.002;
uniform float contact_width : hint_range(0.005, 1.0, 0.005) = 0.045;
uniform float contact_softness : hint_range(0.005, 1.0, 0.005) = 0.075;
uniform float contact_strength : hint_range(0.0, 1.0, 0.01) = 0.92;
uniform float shore_ripple_strength : hint_range(0.0, 0.6, 0.01) = 0.46;
uniform float shore_ripple_reach : hint_range(4.0, 96.0, 1.0) = 36.0;
uniform float shore_ripple_speed : hint_range(0.0, 1.0, 0.01) = 0.18;
uniform float surface_alpha : hint_range(0.1, 1.0, 0.01) = 0.76;
uniform float daylight = 1.;
uniform vec4 mist_tint=vec4(0.);
uniform float rain_intensity : hint_range(0.0, 2.0, 0.01) = 0.0;
uniform float rain_ripple_density : hint_range(0.1, 6.0, 0.01) = 1.35;
uniform float rain_ripple_size : hint_range(0.04, 1.6, 0.01) = 0.19;
uniform float rain_ripple_speed : hint_range(0.05, 6.0, 0.01) = 1.64;
uniform float rain_ripple_brightness : hint_range(0.0, 3.0, 0.01) = 0.31;

uniform sampler2D bank_distance : filter_linear, repeat_disable, hint_default_white;
uniform vec4 bank_space=vec4(0.);
uniform vec2 water_center = vec2(0.0);
uniform float water_radius : hint_range(4.0, 40.0, 0.1) = 16.0;
uniform float edge_fade : hint_range(0.1, 4.0, 0.1) = 1.2;

varying vec3 world_position;
varying float water_view_depth;
varying flat vec4 height_from_clip;
varying flat vec4 weight_from_clip;

#include "res://shaders/river_cells.gdshaderinc"

float rain_ripple_layer(
	vec2 position,
	float layer_time,
	float cell_size,
	float ripple_size,
	float seed,
	float activation)
{
	float safe_cell_size = max(cell_size, 0.01);
	vec2 cell = floor(position / safe_cell_size);
	vec2 base_random = hash_position(
		cell + vec2(seed, seed * 1.73));
	float speed_variation = mix(
		0.82,
		1.18,
		fract(base_random.x * 0.73 + base_random.y * 1.37));
	float local_time = layer_time * speed_variation + base_random.y;
	float cycle = floor(local_time);
	float age = fract(local_time);
	vec2 cycle_seed = vec2(
		seed + cycle * 7.13,
		seed * 1.91 - cycle * 5.37);
	vec2 position_random = hash_position(
		cell + cycle_seed + vec2(13.7, 29.1));
	float gate_random = fract(
		position_random.x + position_random.y * 0.754877666);
	float activation_limit = clamp(activation, 0.0, 0.92);
	float drop_gate = 1.0 - smoothstep(
		activation_limit,
		activation_limit + 0.04,
		gate_random);
	if (drop_gate<=0.) return 0.;
	vec2 impact_random = vec2(
		position_random.y,
		fract(
			position_random.x * 0.618033989 +
			position_random.y * 1.324717957));
	vec2 impact_position = (
		cell + mix(vec2(0.34), vec2(0.66), impact_random)
	) * safe_cell_size;
	vec2 impact_delta = position - impact_position;
	float impact_distance = length(impact_delta);
	float size_random = fract(
		position_random.x * 1.37 + position_random.y * 2.11);
	float varied_size = ripple_size * mix(0.74, 1.22, size_random);
	// Even the widest expanding ring, contour and soft edge together
	// stay within 1.19 times the varied radius.
	if (impact_distance>1.2*varied_size) return 0.;
	vec2 normalized_delta = impact_delta / max(varied_size, 0.001);
	float shape_phase = position_random.x * 6.283185;
	float contour_wave = sin(
		normalized_delta.x * 6.7 +
		normalized_delta.y * 2.3 +
		shape_phase + age * 2.4);
	contour_wave += sin(
		normalized_delta.y * 7.9 -
		normalized_delta.x * 1.8 -
		shape_phase * 1.37 - age * 1.7) * 0.45;
	float shaped_distance = impact_distance + contour_wave * (
		varied_size * 0.028 * smoothstep(0.04, 0.24, age));
	float expansion = 1.0 - pow(1.0 - age, 2.0);
	float radius = expansion * varied_size;
	float thickness = mix(
		varied_size * 0.095,
		varied_size * 0.032,
		age) * mix(0.82, 1.12, size_random);
	float primary_ring = 1.0 - smoothstep(
		thickness,
		thickness + varied_size * 0.038,
		abs(shaped_distance - radius));
	float primary_life = smoothstep(0.015, 0.09, age) * (
		1.0 - smoothstep(0.62, 0.98, age));
	float arc_variation = mix(
		0.76,
		1.0,
		smoothstep(-1.1, 1.1, contour_wave));
	primary_ring *= primary_life * arc_variation;

	float secondary_age = clamp((age - 0.14) / 0.86, 0.0, 1.0);
	float secondary_expansion = 1.0 - pow(
		1.0 - secondary_age,
		2.0);
	float secondary_radius = secondary_expansion * varied_size * 0.64;
	float secondary_thickness = thickness * 0.68;
	float secondary_ring = 1.0 - smoothstep(
		secondary_thickness,
		secondary_thickness + varied_size * 0.030,
		abs(shaped_distance - secondary_radius));
	float secondary_life = smoothstep(
		0.02,
		0.11,
		secondary_age) * (
		1.0 - smoothstep(0.52, 0.94, secondary_age));
	secondary_ring *= secondary_life * arc_variation * 0.38;

	float impact_core = 1.0 - smoothstep(
		varied_size * 0.015,
		varied_size * 0.085,
		impact_distance);
	float impact_halo = 1.0 - smoothstep(
		varied_size * 0.08,
		varied_size * 0.21,
		impact_distance);
	float impact = max(impact_core, impact_halo * 0.28);
	impact *= 1.0 - smoothstep(0.015, 0.14, age);
	float drop_strength = mix(
		0.72,
		1.0,
		fract(position_random.x * 2.47 + position_random.y));
	return max(
		max(primary_ring, secondary_ring),
		impact * 0.68) * drop_gate * drop_strength;
}

// Every contact sample only needs the world-space height, not XYZ. Two
// clip-space rows are constant over the plane, including perspective divide.
float scene_height(vec2 screen_uv) {
	vec2 uv = clamp(screen_uv, vec2(0.001), vec2(0.999));
	float depth = textureLod(depth_texture, uv, 0.0).r;
	#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
	depth = depth * 2.0 - 1.0;
	#endif
	vec4 ndc = vec4(uv * 2.0 - 1.0, depth, 1.0);
	return dot(height_from_clip, ndc) / dot(weight_from_clip, ndc);
}

float shoreline_contact_at_uv(vec2 uv, float height) {
	float gap = height - scene_height(uv);
	float start = contact_width * 0.18;
	return (1.0 - smoothstep(start, start + contact_softness * 0.12, gap)) * step(0.0, gap);
}

float shoreline_ring(vec2 uv, float radius_pixels, float height, vec2 viewport_size, float phase) {
	// All pixels share the same phases. Never fetch eight depth samples
	// for a ring that is between waves and contributes zero everywhere.
	if (phase <= 0.02 || phase >= 0.68 || shore_ripple_strength <= 0.0)
		return 0.0;
	vec2 radius = vec2(radius_pixels) / viewport_size;
	vec2 diag = radius * 0.707107;
	vec2 dx = vec2(radius.x, 0.0);
	vec2 dy = vec2(0.0, radius.y);
	vec2 cross_diag = vec2(diag.x, -diag.y);
	float ring = max(shoreline_contact_at_uv(uv + dx, height), shoreline_contact_at_uv(uv - dx, height));
	ring = max(ring, shoreline_contact_at_uv(uv + dy, height));
	ring = max(ring, shoreline_contact_at_uv(uv - dy, height));
	ring = max(ring, shoreline_contact_at_uv(uv + diag, height));
	ring = max(ring, shoreline_contact_at_uv(uv - diag, height));
	ring = max(ring, shoreline_contact_at_uv(uv + cross_diag, height));
	ring = max(ring, shoreline_contact_at_uv(uv - cross_diag, height));
	return ring * smoothstep(0.02, 0.12, phase) * (1.0 - smoothstep(0.54, 0.68, phase));
}

// Editor previews and scenes without a permanent stone bank can still
// show reflections off arbitrary geometry.
float screen_waves(vec2 uv,vec2 pixels) {
	float ripple_time = ISLAND_TIME * shore_ripple_speed;
	float ripple_phase_a = fract(ripple_time);
	float ripple_phase_b = fract(ripple_time + 0.333333);
	float ripple_phase_c = fract(ripple_time + 0.666667);
	float ripple_travel_a = min(ripple_phase_a / 0.68, 1.0);
	float ripple_travel_b = min(ripple_phase_b / 0.68, 1.0);
	float ripple_travel_c = min(ripple_phase_c / 0.68, 1.0);
	float ripple_radius_wobble = (
		sin(
			world_position.x * 2.35 +
			world_position.z * 1.90 +
			ripple_time * 1.20) +
		sin(
			world_position.x * 4.10 -
			world_position.z * 2.70 -
			ripple_time * 0.70) * 0.45
	) * 0.75;
	float ripple_radius_a = mix(
		2.0,
		shore_ripple_reach,
		ripple_travel_a) + ripple_radius_wobble;
	float ripple_radius_b = mix(
		2.0,
		shore_ripple_reach,
		ripple_travel_b) - ripple_radius_wobble * 0.65;
	float ripple_radius_c = mix(
		2.0,
		shore_ripple_reach,
		ripple_travel_c) + ripple_radius_wobble * 0.40;
	float ripple_a = shoreline_ring(uv, ripple_radius_a, world_position.y, pixels, ripple_phase_a);
	float ripple_b = shoreline_ring(uv, ripple_radius_b, world_position.y, pixels, ripple_phase_b);
	float ripple_c = shoreline_ring(uv, ripple_radius_c, world_position.y, pixels, ripple_phase_c);
	float broad_breakup = sin(
		world_position.x * 1.70 +
		world_position.z * 1.30 +
		ripple_time * 0.80) * 0.5 + 0.5;
	float fine_breakup = sin(
		world_position.x * 5.10 -
		world_position.z * 4.30 -
		ripple_time * 1.10) * 0.5 + 0.5;
	float ripple_breakup = smoothstep(
		0.20,
		0.68,
		broad_breakup * 0.68 + fine_breakup * 0.32);
	ripple_breakup = mix(0.45, 1.0, ripple_breakup);
	float shore_ripple = max(max(ripple_a, ripple_b), ripple_c);
	shore_ripple *= shore_ripple_strength * ripple_breakup;
	return shore_ripple;
}

void vertex()
{
	mat4 rows = transpose(INV_VIEW_MATRIX * INV_PROJECTION_MATRIX);
	height_from_clip = rows[1];
	weight_from_clip = rows[3];
	vec3 base_world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	float wave = sin(
		(base_world_position.x + base_world_position.z) * 0.62 +
		ISLAND_TIME * animation_speed * 5.0);
	wave += sin(
		base_world_position.x * 0.37 -
		base_world_position.z * 0.51 -
		ISLAND_TIME * animation_speed * 3.4) * 0.55;
	VERTEX.y += wave * wave_height;
	world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	water_view_depth = -(MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).z;
}

void fragment()
{
	vec2 relative_position = world_position.xz - water_center;
	float radial_distance = length(relative_position);
	float outer_alpha = 1.0 - smoothstep(
		water_radius - edge_fade,
		water_radius,
		radial_distance);

	if (outer_alpha <= 0.01)
		discard;

	float time_value = ISLAND_TIME * animation_speed;
	vec2 cell_position = relative_position * cell_scale;
	cell_position += vec2(
		sin(relative_position.y * 0.16 + time_value),
		cos(relative_position.x * 0.14 - time_value)) * 0.12;
	cell_position = wobble_cell_position(
		cell_position,
		time_value,
		line_wobble_strength,
		line_distortion_scale);
	vec4 cell_data = cellular_metrics(cell_position, time_value);
	float line = 1.0 - smoothstep(
		line_width,
		line_width + line_softness,
		cell_data.x);
	float rounded_lobe = rounded_line_lobe(
		cell_data.x,
		cell_data.w,
		cell_data.z);
	line = max(line, rounded_lobe);
	float cell_tone = smoothstep(0.18, 0.85, cell_data.y);
	float color_motion = sin(
		world_position.x * 0.18 +
		world_position.z * 0.13 +
		time_value) * 0.5 + 0.5;
	vec3 deep_water_color = surface_color.rgb * vec3(
		0.535714,
		0.652174,
		0.703704);
	vec3 shallow_water_color = min(
		surface_color.rgb * vec3(1.571429, 1.304348, 1.222222),
		vec3(1.0));
	vec3 water_color = mix(
		deep_water_color,
		surface_color.rgb,
		cell_tone * 0.48);
	water_color = mix(
		water_color,
		shallow_water_color,
		color_motion * 0.12);

	float refraction_edge = 1.0 - smoothstep(
		0.0,
		max(refraction_edge_reach, 0.001),
		cell_data.x);
	refraction_edge = max(refraction_edge, rounded_lobe);
	refraction_edge = pow(
		max(refraction_edge, 0.0),
		max(refraction_edge_falloff, 0.01));
	float refraction_mask = mix(
		clamp(refraction_center_strength, 0.0, 1.0),
		1.0,
		refraction_edge);
	vec2 refraction_position = relative_position * refraction_scale;
	float refraction_time = ISLAND_TIME * refraction_speed;
	float refraction_seed = cell_data.z * 6.283185;
	vec2 refraction_wave = vec2(
		sin(
			refraction_position.y * 1.41 +
			refraction_position.x * 0.37 +
			refraction_time + refraction_seed),
		cos(
			refraction_position.x * 1.33 -
			refraction_position.y * 0.42 -
			refraction_time * 0.87 - refraction_seed * 0.73));
	float refraction_detail = sin(
		dot(refraction_position, vec2(2.17, -1.83)) +
		refraction_time * 1.31 + refraction_seed * 1.37);
	vec2 refraction_direction = refraction_wave * 0.82 + vec2(
		refraction_detail,
		-refraction_detail) * 0.18;
	vec2 refracted_uv = clamp(
		SCREEN_UV +
		refraction_direction * refraction_strength * refraction_mask,
		vec2(0.002),
		vec2(0.998));
	float scene_depth_sample = textureLod(
		depth_texture,
		SCREEN_UV,
		0.0).r;
	#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
	vec3 ndc = vec3(SCREEN_UV, scene_depth_sample) * 2.0 - 1.0;
	#else
	vec3 ndc = vec3(SCREEN_UV * 2.0 - 1.0, scene_depth_sample);
	#endif
	vec4 scene_view_position = INV_PROJECTION_MATRIX * vec4(ndc, 1.0);
	scene_view_position.xyz /= scene_view_position.w;
	float scene_view_depth = -scene_view_position.z;
	vec4 scene_world_position = INV_VIEW_MATRIX * vec4(
		scene_view_position.xyz,
		1.0);
	float refraction_height_jump = max(scene_height(refracted_uv) - scene_world_position.y, 0.0);
	float refraction_occlusion_guard = 1.0 - smoothstep(
		0.015,
		0.060,
		refraction_height_jump);
	refracted_uv = mix(
		SCREEN_UV,
		refracted_uv,
		refraction_occlusion_guard);
	vec3 refracted_scene_color = textureLod(
		screen_texture,
		refracted_uv,
		0.0).rgb;
	water_color = mix(
		water_color,
		refracted_scene_color,
		clamp(
			refraction_mix * refraction_mask,
			0.0,
			1.0));

	float vertical_gap = world_position.y - scene_world_position.y;
	float geometry_is_behind_water = step(
		water_view_depth,
		scene_view_depth);
	float geometry_is_below_surface = step(0.0, vertical_gap);
	float contact_wobble = (
		sin(world_position.x * 3.70 + time_value * 2.30) +
		cos(world_position.z * 4.10 - time_value * 1.90)
	) * contact_width * 0.03;
	float contact_gap = vertical_gap + contact_wobble;
	float thin_contact_width = contact_width * 0.18;
	float thin_contact_softness = contact_softness * 0.12;
	float contact = 1.0 - smoothstep(
		thin_contact_width,
		thin_contact_width + thin_contact_softness,
		contact_gap);
	float contact_geometry = (
		geometry_is_behind_water * geometry_is_below_surface);
	contact *= contact_geometry;
	float foam_edge = 1.0 - smoothstep(
		contact_width * 0.01,
		contact_width * 0.07,
		max(contact_gap, 0.0));
	foam_edge *= contact_geometry;

	float reach=bank_space.w*min(1.0,shore_ripple_reach*.026);
	float shallows=0.;
	float shore_ripple=0.;
	if (bank_space.z>0.) {
		vec2 chart=(world_position.xz-bank_space.xy)*bank_space.z+vec2(.5);
		float edge=textureLod(bank_distance,chart,0.).r*bank_space.w;
		// In the world, not in screen pixels. Derivatives keep the wave
		// fronts continuous at oblique angles and from the lighthouse.
		float dd=clamp(fwidth(edge),.002,.087);
		if (edge<reach) {
			shallows=1.-smoothstep(.0,reach,edge);
			float beat=ISLAND_TIME*shore_ripple_speed;
			float swell=sin(dot(world_position.xz,vec2(2.35,1.9))+beat*1.2);
			float wind=sin(dot(world_position.xz,vec2(4.1,-2.7))-beat*.7);
			float gap=abs(fract(edge/max(reach*.49,.04)-beat*3.+swell*.088+wind*.056+.5)-.5);
			float crest=1.-smoothstep(.032,.118+dd*2.,gap);
			float foam=1.-smoothstep(.029,.086+dd,edge);
			float breakup=smoothstep(-.891,.65,swell*.71+wind*.56);
			float peaks=crest*mix(.64,1.63,breakup)*smoothstep(.027,.134,edge)*(1.-dd*3.1);
			shore_ripple=max(peaks,foam*1.04)*shore_ripple_strength*sqrt(shallows);
		}
		water_color=mix(water_color,shallow_water_color,shallows*.349);
	} else {
		shore_ripple=screen_waves(SCREEN_UV,VIEWPORT_SIZE);
	}

	// At grazing angles a faint Fresnel rim and flecks of the painted
	// horizon. Break up the sun's path with the same ripples as refraction.
	vec3 eye=mat3(INV_VIEW_MATRIX)*VIEW;
	float cosine=abs(eye.y);
	float shine=1.-cosine;
	shine=shine*shine*shine;

	// The sun sits nine degrees east of +Z, about 22° above the trees.
	vec2 sun_axis=vec2(.165,.986);
	float sun=dot(-eye.xz,sun_axis);
	float along=sun+cosine*.326;
	float yaw=dot(eye.xz,vec2(sun_axis.y,-sun_axis.x));
	float warm=smoothstep(.932,1.055,along)*(1.-smoothstep(.06,.89,rain_intensity));
	warm*=1.-smoothstep(.004,.019,mist_tint.a);
	float wind=dot(world_position.xz,vec2(4.172,25.349))+ISLAND_TIME*2.138;
	float surface=wind+cell_tone*5.7+refraction_detail*1.221;
	float ridge=sin(surface);
	float glint=1.-smoothstep(1.7,5.9,fwidth(wind));
	float swash=abs(yaw+.105*refraction_wave.x+.043*ridge);
	float band=(1.-smoothstep(.009,.094,swash))*smoothstep(.56,.906,ridge)*glint;
	vec3 sky=mix(vec3(.069,.233,.405),vec3(.801,.461,.186),warm);
	sky=mix(vec3(.041,.094,.185),sky,daylight);
	float ambient=shine*(.223+.148*refraction_wave.x)+.042*warm;
	water_color=mix(water_color,sky,ambient);
	water_color+=mix(vec3(.07,.153,.245),vec3(1.,.839,.482),daylight)*band*warm*(.67+.33*shine);

	float combined_line = max(
		max(line * line_strength, contact * contact_strength),
		shore_ripple);
	water_color = mix(water_color, line_color.rgb, combined_line);
	float ripple_foam = smoothstep(0.34, 0.45, shore_ripple) * 0.20;
	float foam_highlight = max(foam_edge * 0.96, ripple_foam);
	water_color = mix(
		water_color,
		foam_color.rgb,
		clamp(foam_highlight, 0.0, 1.0));

	float rain_amount = clamp(rain_intensity, 0.0, 2.0);
	float rain_level = min(rain_amount, 1.0);
	float rain_highlight = 0.0;
	if (rain_level > 0.001)
	{
		float rain_density = max(
			rain_ripple_density,
			0.1);
		float rain_time = ISLAND_TIME * rain_ripple_speed;
		float rain_layer_a = rain_ripple_layer(
			relative_position,
			rain_time,
			1.90 / sqrt(rain_density),
			rain_ripple_size,
			3.17,
			(0.025 + rain_level * 0.085) * rain_density);
		float heavy_rain_mix = smoothstep(0.52, 0.88, rain_level);
		float rain_layer_b = 0.0;
		if (heavy_rain_mix > 0.0) {
			rain_layer_b = rain_ripple_layer(
				relative_position,
				rain_time * 1.31 + 17.0,
				1.45 / sqrt(rain_density),
				rain_ripple_size * 0.82,
				8.43,
				(0.02 + rain_level * 0.08) * rain_density);
		}
		float rain_ripple = max(
			rain_layer_a,
			rain_layer_b * heavy_rain_mix);
		rain_ripple *= rain_level;
		rain_highlight = clamp(
			rain_ripple * rain_ripple_brightness,
			0.0,
			1.0);
		water_color = mix(
			water_color,
			rain_ripple_color.rgb,
			rain_highlight);
	}

	if (mill_season.w > 0.) {
		// Thin patches gather near the banks, leaving dark, fast water in the middle.
		float rime = smoothstep(.29,.72,cell_tone*.46 + .37*line + max(.0,.63-vertical_gap));
		vec3 ice = line_color.rgb * vec3(.85,.94,1.) * (.89+.14*cell_tone);
		water_color = mix(water_color, ice, rime*mill_season.w*.62);
	}
	ALBEDO = water_color;
	ROUGHNESS = 0.78;
	SPECULAR = 0.12;
	float line_emission = max(line * 0.035, contact * 0.08);
	EMISSION = line_color.rgb * line_emission;
	EMISSION += foam_color.rgb * (
		foam_edge * 0.055 +
		ripple_foam * 0.025);
	EMISSION += rain_ripple_color.rgb * rain_highlight * 0.08;
	float mist=0.;
	if (mist_tint.a>0.) {
		mist=1.-exp(-length(VERTEX)*mist_tint.a);
		ALBEDO=mix(water_color,mist_tint.rgb,mist);
		EMISSION*=1.-mist;
	}
	ALPHA = outer_alpha * mix(surface_alpha,1.,max(mist,.169*shine));
}
