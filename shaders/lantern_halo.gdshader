shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, fog_disabled;
#include "res://shaders/island_time.gdshaderinc"
global uniform vec2 garden_sky;
uniform float brightness=1.;
uniform float river=-.04819;
varying flat float mirror;
varying flat float direction;
varying vec2 world;

void vertex() {
	vec3 light=MODEL_MATRIX[3].xyz;
	float source=river-light.y;
	if (source<=0.) {
		mirror=-1.;
		vec3 at=(VIEW_MATRIX*vec4(light,1.)).xyz;
		POSITION=PROJECTION_MATRIX*vec4(at+VERTEX+vec3(0.,0.,.27),1.);
	} else {
		// Project the virtual lamp onto the river along the line of sight.
		float eye=max(.01,CAMERA_POSITION_WORLD.y-river);
		vec2 delta=light.xz-CAMERA_POSITION_WORLD.xz;
		float dist=max(length(delta),.001);
		vec2 fore=delta/dist;
		direction=smoothstep(.3,.88,abs(dot(fore,vec2(.471,.882))));
		float t=eye/(eye+source);
		vec2 centre=light.xz-fore*(dist*(1.-t));
		// Fade as the straight path to the lamp disappears behind the
		// island. Opaque land and the lily pads also occlude the quad.
		float near=min(dist*(1.-t),max(0.,dot(light.xz,fore)));
		float clear=length(light.xz-fore*near);
		mirror=smoothstep(8.15,9.42,clear)*(1.-smoothstep(8.,16.,dist*(1.-t)));
		mirror*=smoothstep(.26,1.08,dist*t);
		float width=min(.565,.177+.023*dist*t);
		float depth=min(.864*t*dist,.462+min(3.12,dist*t*(1.-t)*1.29));
		vec2 q=UV*2.-1.;
		world=centre+vec2(fore.y,-fore.x)*q.x*width+fore*q.y*depth;
		POSITION=PROJECTION_MATRIX*VIEW_MATRIX*vec4(world.x,river+.002,world.y,1.);
	}
}

float wave(float phase) {
	float crest=smoothstep(.329,.974,sin(phase));
	return mix(crest,.21,smoothstep(1.36,5.62,fwidth(phase)));
}

void fragment() {
	vec2 q=UV*2.-1.;
	float amount;
	if (mirror<0.) {
		float glow=max(0.,1.-length(q));
		amount=glow*glow*.32;
	} else {
		float motion=ISLAND_TIME;
		float small=sin(dot(world,vec2(4.17,5.9))+motion*1.638);
		float crest=dot(world,vec2(15.47,28.96))+motion*2.18+small*3.23;
		float crosswind=dot(world,vec2(30.78,-16.46))+motion*2.52-small*2.142;
		float band=mix(wave(crosswind),wave(crest),direction);
		float gap=abs(q.x+.236*small+.104*band);
		float brush=1.-smoothstep(.021,.419+.18*band,gap);
		float fade=1.-smoothstep(.01,.979,abs(q.y));
		amount=mirror*fade*((.081+.547*band)*brush+.049*(1.-abs(q.x)))*(1.-.44*garden_sky.y);
	}
	ALBEDO=vec3(1.,.52,.087);
	ALPHA=amount*brightness;
}
