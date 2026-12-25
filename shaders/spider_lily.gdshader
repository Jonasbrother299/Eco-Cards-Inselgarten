shader_type spatial;
render_mode cull_disabled, specular_disabled, diffuse_lambert_wrap;
#include "res://shaders/island_time.gdshaderinc"

// Part IDs and length along each petal come from LilySculpt. The root
// remains planted as the stem lengthens, the bud splits and flowers open.
uniform vec4 foliage_colour1 : source_color = vec4(1.0);
instance uniform float growth : hint_range(0.0, 3.0) = 3.0;
varying vec3 pigment;

void vertex() {
	float age = max(0.0, growth - INSTANCE_CUSTOM.x * (1.0 - smoothstep(2.2, 3.0, growth)));
	float emerged = smoothstep(0.0, 0.73, age);
	float green = smoothstep(0.23, 1.8, age);
	float stem = mix(0.006, 0.492, emerged) + 0.204 * smoothstep(1.03, 1.91, age) + 0.304 * smoothstep(2.0, 2.67, age);
	float bud = smoothstep(0.88, 1.91, age);
	float opening = smoothstep(2.04 + UV2.x, 2.77 + UV2.x, age);
	float part = UV.x;
	float t = UV.y;
	vec3 ink = COLOR.rgb;
	if (part < 0.5) {
		VERTEX.xz *= emerged * mix(0.28, 1.0, green);
		VERTEX.y = emerged * (VERTEX.y * mix(0.48, 1.0, green) + t * (1.0 - green) * 0.32);
	} else if (part < 1.5) {
		VERTEX.y *= stem;
		VERTEX.xz *= emerged;
	} else {
		vec3 head = VERTEX - vec3(0.0, 1.48, 0.0);
		if (part < 2.5) {
			head.xz *= (0.56 + 0.44 * bud) * emerged;
			head.xz += normalize(vec2(0.00001) + head.xz) * t * opening * 0.162;
			head.y *= mix(0.45, 1.0, bud) * emerged * (1.0 - 1.16 * opening);
			vec3 shoot = mix(vec3(0.51, 0.67, 0.18), vec3(1.0, 0.79, 0.25), smoothstep(0.13, 0.8, t));
			ink = mix(mix(shoot, ink, bud), vec3(0.57, 0.72, 0.23), opening);
		} else {
			vec3 folded = vec3(head.x * 0.039, 0.22 * head.y + 0.17 * length(head.xz), head.z * 0.039);
			float spread = smoothstep(0.0, 0.92, opening);
			head = mix(folded * bud, head, spread);
			// A slight curl unfurls from the throat to the tip.
			head.y += (part < 3.5 ? t : 1.0) * (1.0 - spread) * spread * 0.18;
			float rose = INSTANCE_CUSTOM.z;
			ink.g *= 0.81 + 0.30 * rose;
			ink.b += rose * ink.r * 0.17 * (1.0 - smoothstep(3.0, 4.0, part));
		}
		VERTEX = vec3(0.0, 1.48 * stem, 0.0) + head;
	}
	// A coherent breeze across neighbouring plants, with a little delay
	// between stems. Each head keeps its shape while the stem bends.
	float phase = dot(MODEL_MATRIX[3].xz, vec2(0.392, 0.196)) + 0.691 * ISLAND_TIME;
	float sway = sin(phase) * 0.088 + 0.021 * sin(3.8 * ISLAND_TIME + INSTANCE_CUSTOM.y);
	vec3 breeze = vec3(0.894, 0.0, 0.447);
	vec2 local = normalize(vec2(dot(MODEL_MATRIX[0].xyz, breeze), dot(MODEL_MATRIX[2].xyz, breeze)));
	float h = clamp(VERTEX.y / 1.48, 0.0, 1.0);
	VERTEX.xz += local * (h * h * sway);
	pigment = pow(clamp(ink, vec3(0.0), vec3(1.0)), vec3(2.2)) * foliage_colour1.rgb;
}

void fragment() {
	float crown = smoothstep(2.1, 2.9, UV.x);
	float rim = 1.0 - abs(dot(VIEW, NORMAL));
	float stripe = 1.0 - smoothstep(0.0, 0.094, abs(UV2.y - 0.5));
	vec3 paint = pigment * (1.0 + 0.16 * stripe);
	if (UV.x > 2.5 && UV.x < 3.5) {
		// Subtle longitudinal veins and a warm throat on the curved petals.
		float line = 0.5 + 0.5 * cos(33.0 * UV2.y + 0.53 * sin(UV.y * 6.0));
		paint *= 0.89 + 0.11 * line;
		paint.g *= 0.79 + 0.39 * smoothstep(0.38, 0.92, UV.y);
	}
	ALBEDO = paint * mix(0.43, 0.39, crown);
	EMISSION = paint * (0.046 + crown * (0.083 + rim * rim * 0.089));
	ROUGHNESS = 0.94;
}
