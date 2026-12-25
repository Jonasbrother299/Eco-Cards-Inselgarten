shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, fog_disabled;
#include "res://shaders/island_time.gdshaderinc"

uniform float flow = 0.0;
varying vec2 p;
void vertex() {
	p = VERTEX.xz;
}

float line(float d, float width) {
	return 1.0 - smoothstep(.3*width, width + max(.002,fwidth(d)), abs(d));
}

void fragment() {
	float t = ISLAND_TIME;
	float drift = sin(21.3*p.x - t*3.1) * sin(18.*p.y - t*2.7 + 4.*p.x);
	float bubbles = .5+.5*sin(p.x*42.-t*8.+p.y*31.) * sin(54.*p.y + p.x*7.+t*7.);
	vec2 uv = vec2(p.x-.11*flow,p.y);
	float d = length(uv*vec2(.78,1.31)) + .014*drift;
	float shade = 1.-smoothstep(.41,1.18,d);
	float weight = smoothstep(-1.06,1.18,p.x);
	float shimmer = smoothstep(-.02,.68,sin(7.*p.x+11.*p.y+t*1.73)+.5*drift);
	float contact = line(d-.76-.045*drift,.032)*(.22+.46*shimmer);
	float outer = line(d-.972+.032*sin(4.*uv.x+2.42*t),.013) * shimmer * .51;
	float pier = length(p-vec2(0.,.66)) + drift*.016;
	float rings = line(pier-.36,.019) * .5 + line(pier-.52,.013) * shimmer * .34;
	float wake = line(d-.97-.28*fract(.89*t),.018)*shimmer*weight*flow;
	float crest = line(d-.79+.14*drift,.265) * (.41+.92*bubbles) * (.4+weight) * flow;
	float foam = contact+outer+crest+rings+wake;
	ALBEDO = mix(vec3(.002,.047,.049),vec3(.69,1.,.96),smoothstep(.035,.57,foam));
	ALPHA = clamp(shade*.61+foam,0.,.92);
}
