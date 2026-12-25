shader_type spatial;
render_mode cull_disabled, specular_disabled, diffuse_lambert_wrap;
#include "res://shaders/island_time.gdshaderinc"

uniform sampler2D brush : repeat_enable, filter_linear_mipmap;
uniform vec4 foliage_colour1 : source_color = vec4(1.0);
instance uniform vec3 canopy_filter = vec3(1.0);
instance uniform float variation = 0.5;
instance uniform float opening = 1.0;

varying vec3 pigment;
varying vec3 surface;
varying flat float phase;

void vertex() {
	float part = UV.x;
	phase = variation;
	float progress = opening;
	float raise = smoothstep(0.0, 0.77, progress);
	float spread = smoothstep(0.25, 0.95, progress);
	surface = VERTEX;
	vec3 ink = COLOR.rgb;
	if (part < 0.5 || part > 7.5) {
		// The tuft fills out before the tips and seed capsules unfurl.
		float tip = part > 8.5 ? smoothstep(0.12, 0.38, VERTEX.y) : part < 0.5 ? 0.25 * UV.y : 0.0;
		VERTEX.xz *= mix(0.53, 1.0, raise);
		VERTEX.y -= (1.0 - spread) * tip * 0.19;
		VERTEX.y = (VERTEX.y + 0.10) * mix(0.05, 1.0, raise) - 0.10;
		float sway = sin(ISLAND_TIME * 2.45 + UV2.x * 0.37 + phase * 6.28);
		VERTEX.xz += vec2(0.026,0.011) * tip * sway;
		ink.g *= 0.92 + 0.17 * phase;
	} else {
		// The stalk pushes through first. Its pliant cap straightens a
		// little later and settles without moving the base of the stalk.
		float cap = part > 5.5 ? 1.0 : 0.0;
		float bounce = sin(clamp((progress-0.42)*1.724,0.0,1.0)*6.283);
		float width = mix(0.58, 1.0, raise) + cap * (0.32 * (spread - raise) + 0.074 * bounce);
		VERTEX.xz *= width;
		VERTEX.y -= cap * (1.0 - spread) * length(surface.xz) * 0.54;
		VERTEX.y += (phase - 0.5) * 0.17 * VERTEX.y;
		VERTEX.x += cap * 0.036 * bounce + (phase - 0.5) * 0.068 * smoothstep(0.0, 0.32, surface.y);
		VERTEX.y = (VERTEX.y+0.07) * mix(0.015, 1.0, raise + 0.04*bounce) - 0.07;
		ink.rb *= mix(vec2(0.84,1.10),vec2(1.055,0.81),phase);
	}
	pigment = pow(clamp(ink,vec3(0.0),vec3(1.0)),vec3(2.2));
}

void fragment() {
	vec3 base = pigment;
	float part = UV.x;
	float glow = 0.145;
	if (part > 0.5 && part < 1.5) {
		// Darken where the base meets the earth and under the overhang.
		float fiber = texture(brush,surface.xz*4.9+surface.y*0.28).r;
		float light = smoothstep(0.004,0.154,surface.y) * (1.0-smoothstep(0.205,0.298,surface.y));
		base *= mix(vec3(0.43,0.24,0.20), vec3(1.0),0.08+0.92*light);
		base *= 0.72+0.50*fiber;
		glow = 0.11;
	} else if (part > 5.5 && part < 6.5) {
		// Irregular, antialiased flecks lie on the curved top only.
		vec2 uv = (surface.xz+vec2(0.03,0.0))*10.0+phase;
		vec2 cell = floor(uv);
		vec2 offset = vec2(textureLod(brush,cell*0.17,0.0).r, textureLod(brush,cell*0.24+0.32,0.0).r);
		vec2 point = fract(uv) - vec2(0.28) - offset*0.44;
		float r = 0.095 + 0.135 * offset.g;
		float d = length(point);
		float aa = max(fwidth(d),0.025);
		float flake = (1.0-smoothstep(r-aa,r+aa,d)) * smoothstep(0.28,0.46,UV.y);
		float grain = texture(brush,surface.xz*1.32+surface.y*0.84).r;
		base = mix(base,vec3(1.0,0.81,0.54),flake);
		base *= (0.73+0.47*grain) * (0.63+0.38*smoothstep(0.12,0.62,UV.y));
		glow = 0.191;
	} else if (part > 6.5 && part < 7.5) {
		vec2 origin = surface.xz+vec2(0.03,0.0);
		float gill = cos(32.0 * atan(origin.y,origin.x));
		base *= 0.87+0.13*gill;
		glow = 0.30;
	} else if (part > 7.5 && part < 8.5) {
		float tuft = texture(brush,surface.xz*1.63+phase).r;
		float thread = texture(brush,surface.xz*6.37+tuft*0.04).r;
		base *= 0.55 + 0.53 * tuft + 0.37 * thread;
	}
	vec3 tint = foliage_colour1.rgb * pow(canopy_filter, vec3(2.2));
	ALBEDO = base * tint * 0.46;
	EMISSION = base * mix(vec3(1.0),tint,0.31) * glow;
	ROUGHNESS = 0.97;
}
