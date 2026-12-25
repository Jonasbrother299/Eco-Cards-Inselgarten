// Share the moving reflections across the surface, bed and stones.
// Two small numeric lookup tables replace the repeated static part of
// each calculation. They wrap at cell boundaries, also for negative points.
uniform sampler2D cell_phases : repeat_enable, filter_nearest;
uniform sampler2D cell_seeds : repeat_enable, filter_linear;

vec2 hash_position(vec2 point)
{
	vec3 hash = fract(vec3(point.xyx) * vec3(0.1031, 0.1030, 0.0973));
	hash += dot(hash, hash.yzx + 33.33);
	return fract((hash.xx + hash.yz) * hash.zy);
}

float value_noise(vec2 point)
{
	vec2 cell = floor(point);
	vec2 local_position = fract(point);
	vec2 blend = local_position * local_position * (
		3.0 - 2.0 * local_position);
	return textureLod(cell_seeds, (cell + .5 + blend) * (1./128.), 0.).r;
}

float rounded_line_lobe(
	float edge_distance,
	float tangent_coordinate,
	float edge_seed)
{
	// Even the widest possible lobe ends at centre + radius. Do not
	// compute its shape, seed or tangent in the open heart of a cell.
	float lobe_extent = (line_width + line_softness * 0.65)
		* line_bulge_size * line_bulge_strength * 1.20;
	if (line_bulge_strength < 0.001 ||
		edge_distance > line_width + 1.18 * max(0.0001, lobe_extent * 1.18))
		return 0.0;
	float frequency = max(line_bulge_scale * 1.85, 0.1);
	float seeded_tangent = (
		tangent_coordinate * frequency + edge_seed * 17.3);
	float segment = floor(seeded_tangent);
	vec2 random_shape = hash_position(vec2(
		segment + edge_seed * 41.7,
		edge_seed * 73.1));
	float occurrence = hash_position(vec2(
		segment - edge_seed * 29.4,
		edge_seed * 103.7)).x;
	float center_phase = mix(0.24, 0.76, random_shape.x);
	float center_tangent = (
		segment + center_phase - edge_seed * 17.3) / frequency;
	float normal_radius = max(
		lobe_extent * mix(0.82, 1.18, random_shape.y),
		0.0001);
	float tangent_radius = max(normal_radius * 0.62, 0.0001);
	float normal_center = line_width + normal_radius * 0.18;
	vec2 lobe_position = vec2(
		(tangent_coordinate - center_tangent) / tangent_radius,
		(edge_distance - normal_center) / normal_radius);
	float round_lobe = 1.0 - smoothstep(
		0.72,
		1.0,
		length(lobe_position));
	return round_lobe * step(0.18, occurrence);
}

vec4 cellular_metrics(vec2 point, float time_value)
{
	vec2 cell = floor(point);
	vec2 local_position = fract(point);
	float nearest = 64.0;
	float second_nearest = 64.0;
	vec2 nearest_cell = vec2(0.0);
	vec2 nearest_position = vec2(0.0);
	vec2 second_nearest_position = vec2(0.0);

	float now_cos = cos(time_value);
	float now_sin = sin(time_value);
	for (int y = -1; y <= 1; y++)
	{
		for (int x = -1; x <= 1; x++)
		{
			vec2 neighbor = vec2(float(x), float(y));
			ivec2 slot = ivec2(cell + neighbor) & ivec2(127);
			vec4 phase = texelFetch(cell_phases, slot, 0);
			vec2 random_position = .5 + .32 * (phase.xy * now_cos + phase.zw * now_sin);
			vec2 candidate_position = cell + neighbor + random_position;
			vec2 delta = neighbor + random_position - local_position;
			float distance_to_point = dot(delta, delta);

			if (distance_to_point < nearest)
			{
				second_nearest = nearest;
				second_nearest_position = nearest_position;
				nearest = distance_to_point;
				nearest_cell = cell + neighbor;
				nearest_position = candidate_position;
			}
			else if (distance_to_point < second_nearest)
			{
				second_nearest = distance_to_point;
				second_nearest_position = candidate_position;
			}
		}
	}

	nearest = sqrt(nearest);
	second_nearest = sqrt(second_nearest);
	float nearest_seed = texelFetch(cell_seeds, ivec2(nearest_cell) & ivec2(127), 0).g;
	vec2 edge_direction = normalize(
		second_nearest_position - nearest_position);
	vec2 edge_tangent = vec2(-edge_direction.y, edge_direction.x);
	float tangent_coordinate = dot(point, edge_tangent);
	return vec4(
		second_nearest - nearest,
		nearest,
		nearest_seed,
		tangent_coordinate);
}

vec2 wobble_cell_position(
	vec2 point,
	float time_value,
	float wobble_strength,
	float distortion_scale)
{
	vec2 noise_position = point * distortion_scale * 0.55;
	vec2 noise_motion = vec2(time_value * 0.24, -time_value * 0.18);
	vec2 random_warp = vec2(
		value_noise(noise_position + noise_motion + vec2(13.7, 4.2)),
		value_noise(noise_position - noise_motion + vec2(3.1, 17.6))
	) * 2.0 - 1.0;
	vec2 detail_wave = vec2(
		sin(point.y * 4.20 - point.x * 1.15 + time_value * 0.70),
		cos(point.x * 3.90 + point.y * 1.25 - time_value * 0.62));
	return point + (
		random_warp * 1.35 +
		detail_wave * 0.22
	) * wobble_strength;
}
