// The stencil is the material ID from the baked model. Only dye that
// surface. Keep light and dark brush marks from the individual vertices.
instance uniform int preview_dye = 0;

// One weather change for all seven shader families, at either distance.
global uniform vec2 garden_sky;
#define DUSK garden_sky.x
#define SHOWER garden_sky.y

vec3 stain(vec3 source, int surface, int stamp) {
	int shade=stamp&7;
	if (shade==0 || (stamp>>3)!=surface) return source;
	vec3 ink=shade==1 ? vec3(.816,.047,.067) :
		shade==2 ? vec3(.982,.471,.054) :
		shade==3 ? vec3(.192,.564,.174) :
		shade==4 ? vec3(.05,.4,.727) :
		shade==5 ? vec3(.522,.162,.791) :
		vec3(.946,.863,.690);
	float light=max(source.r,max(source.g,source.b));
	float value=.237+.818*light;
	if (surface==1 || surface==4 || surface==31 || surface==47) {
		// Thin wood stain and ceramic glaze let the substrate show through.
		return mix(source,ink*(.124+1.092*light),.855);
	}
	float bleach=smoothstep(.86,1.,min(source.g,source.r))*.235;
	return mix(source,mix(ink,vec3(1.),bleach)*value,.945);
}
