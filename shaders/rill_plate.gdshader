shader_type canvas_item;
render_mode unshaded;

// Layout is local to each plate. The fixed hex stays seated while the
// inlaid disk and its channels travel together through a sixth of a turn.
uniform sampler2D patina : repeat_enable, filter_linear_mipmap;
instance uniform int joined = 0;
instance uniform vec2 partner = vec2(0.);
instance uniform float bearing = 0.;
instance uniform vec4 channels = vec4(9., 3., 0., 0.); // open ports, inlet, kind, grain
instance uniform vec4 motion = vec4(0., 0., 0., 0.);   // twist, flood, cursor, hint

const vec3 espresso = vec3(.14,.071,.047);
const vec3 bark = vec3(.32,.155,.069);
const vec3 brass = vec3(.86,.526,.195);
const vec3 glint = vec3(1.,.876,.548);
const vec3 enamel = vec3(.096,.248,.232);
const vec3 bright = vec3(.63,.98,.916);

float hex(vec2 p) {
	p = abs(p);
	return max(p.x, dot(p,vec2(.5,.8660254)));
}

void fragment() {
	vec2 p = (UV-.5)*2.34;
	float aa = max(fwidth(p.x),.003)*.64;
	float h = hex(p);
	float face = 1.-smoothstep(.85-aa,.85+aa,h);
	float wall = 1.-smoothstep(.858-aa,.858+aa,hex(p-vec2(.0,.072)));
	float shadow = 1.-smoothstep(.818,1.005,hex(p-vec2(.0,.115)));
	float alpha = max(max(face,wall),shadow*.56);
	vec3 rgb = mix(vec3(.092,.044,.026),mix(espresso,bark,.46+.28*p.x),wall);

	if (h<.85+aa || (joined!=0 && h<.955)) {
		float angle = motion.x;
		float c = cos(angle);
		float s = sin(angle);
		vec2 local = vec2(c*p.x+s*p.y,-s*p.x+c*p.y);
		float r = length(p);
		float g = angle+bearing;
		vec2 board = vec2(cos(g)*p.x+sin(g)*p.y,-sin(g)*p.x+cos(g)*p.y);
		float grain = texture(patina,vec2(board.x*.4+channels.w,board.y*.85+.18*board.x*board.x)).r;
		float scratches = sin(board.y*77.+grain*9.+board.x*1.6);
		float shade = .5-dot(p,vec2(.22,.37));
		float worn = clamp(grain+scratches*.095,0.,1.);
		float sun = clamp(.15+shade*.67+.22*grain,0.,1.);
		vec3 gold = mix(brass*.79,glint,sun);
		bool fixed_tile = channels.z==1. || channels.z==2.;
		bool belt = channels.z==5.;
		bool gear = channels.z>=3. && !belt;
		vec3 jade = mix(vec3(.156,.424,.19),vec3(.633,.959,.407),sun);
		vec3 wood = mix(vec3(.58,.278,.112), vec3(.995,.728,.399),.29+.44*worn+.24*shade);
		vec3 rim = mix(enamel*.73,enamel*1.68,grain*.63+shade*.37);
		vec3 paint = mix(bark,gold,clamp(sun+.09,0.,1.));
		paint = mix(paint,rim,1.-smoothstep(.789-aa,.789+aa,h));
		paint = mix(paint,gold*.77,1.-smoothstep(.765-aa,.765+aa,h));
		paint = mix(paint,espresso,1.-smoothstep(.74-aa,.74+aa,h));
		paint = mix(paint,espresso,smoothstep(.832-aa,.832+aa,h));

		// Circular mortise, six screw heads and brass-toothed drive.
		float tooth = gear ? .129*smoothstep(-.26,.21,cos(18.*atan(local.y,local.x+.0001)+(channels.z>3. ? PI : .0))) : .0;
		float radius = gear ? .695+tooth : .712;
		if (gear && r<.825) paint = espresso;
		paint = mix(paint,gear ? gold : bark,1.-smoothstep(radius-aa,radius+aa,r));
		paint = mix(paint,gear ? bark : gold,1.-smoothstep(.683-aa,.683+aa,r));
		paint = mix(paint,fixed_tile ? rim*.86 : wood,1.-smoothstep(.642-aa,.642+aa,r));
		if (gear) {
			float groove = 1.-smoothstep(.012,.012+aa, abs(r-.665));
			paint = mix(paint,glint,groove);
		}
		if (belt) {
			// A smooth green wheel with a travelling stitched rim. The two
			// straps below always point at the coupled neighbour.
			float ring = 1.-smoothstep(.059-aa,.059+aa,abs(r-.714));
			float stitch = smoothstep(.16,.71,cos(18.*atan(board.y,board.x+.0001)));
			paint = mix(paint,jade*(.6+.5*stitch),ring);
			paint = mix(paint,glint,1.-smoothstep(.012,.012+aa,abs(r-.656)));
		}
		vec2 a = abs(p);
		float bolt = min(length(a-vec2(0.,.827)),length(a-vec2(.7162,.4135)));
		paint = mix(paint,espresso,1.-smoothstep(.057-aa,.057+aa,bolt));
		paint = mix(paint,gold,1.-smoothstep(.039-aa,.039+aa,bolt));
		paint = mix(paint,glint,1.-smoothstep(.016-aa,.016+aa,bolt));

		// Distance to the nearest open arm. Each arm shares one level at
		// the joint, but only the inlet carries water towards the centre.
		vec2 axis = vec2(1.,0.);
		float groove = r;
		float travel = .0;
		float side = .0;
		bool seam = false;
		int ports = int(channels.x+.5);
		for (int i=0; i<6; i++) {
			if ((ports & (1<<i)) != 0) {
				float along = max(dot(local,axis),.0);
				float dist = length(local-axis*along);
				if (dist<groove) {
					groove = dist;
					seam = (joined & (1<<i)) != 0;
					travel = along * (float(i)==channels.y ? -1. : 1.);
					side = dot(local,vec2(axis.y,-axis.x));
				}
			}
			axis = vec2(.5*axis.x+.8660254*axis.y,-.8660254*axis.x+.5*axis.y);
		}
		paint = mix(paint,espresso,1.-smoothstep(.194-aa,.194+aa,groove));
		paint = mix(paint,gold,1.-smoothstep(.165-aa,.165+aa,groove));
		paint = mix(paint,mix(espresso,vec3(.289,.14,.079),worn),1.-smoothstep(.131-aa,.131+aa,groove));
		if (motion.y>0. && groove<.15) {
			float ripples = .5+.5*sin(17.*travel-4.9*TIME+side*25.+grain*3.);
			float front = mix(-1.,1.,motion.y)-travel;
			float water = (1.-smoothstep(.129-aa,.129+aa,groove))*smoothstep(-.052,.052,front);
			vec3 pool = mix(vec3(.018,.511,.643),vec3(.11,.907,.93),.48+.38*ripples);
			float edge = smoothstep(.073,.126,groove)*(.33+.56*grain);
			float wave = (1.-smoothstep(.056,.116,front));
			float bubble = .68*smoothstep(.94,1.,ripples)*(1.-smoothstep(.0,.052,abs(side-.036)));
			paint = mix(paint,mix(pool,vec3(.87,1.,1.),max(edge,max(wave,bubble))),water);
		}

		float flash = .6+.4*sin(TIME*4.4);
		float cursor = max(motion.z, motion.w*(.68+.32*flash));
		float edge = smoothstep(.769-aa,.769+aa,h)*(1.-smoothstep(.828-aa,.828+aa,h));
		paint = mix(paint,motion.w>0. || motion.z<.9 ? bright : vec3(1.,.952,.674),cursor*edge);
		if (belt || gear) {
			vec2 joint = vec2(dot(p,partner),abs(dot(p,vec2(partner.y,-partner.x))));
			float tongue = max(.59-joint.x,abs(joint.y-.307)-.064);
			paint = mix(paint,espresso,1.-smoothstep(.028-aa,.028+aa,tongue));
			paint = mix(paint,belt ? jade : gold,1.-smoothstep(.0,aa,tongue));
			paint = mix(paint,glint,1.-smoothstep(.019,.019+aa,length(joint-vec2(.65,.307))));
		}
		// Hide the thickness of the raised plate where two grooves meet.
		if (seam && abs(motion.x)<.015) {
			float bridge = (1.-smoothstep(.187-aa,.187+aa,groove))*(1.-smoothstep(.919,.951,h));
			face = max(face,bridge);
			alpha = max(alpha,bridge);
		}
		rgb = mix(rgb,paint,face);
	}
	COLOR = vec4(rgb,alpha);
}
