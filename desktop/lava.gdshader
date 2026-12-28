shader_type canvas_item;
render_mode unshaded;
uniform vec2 border;
uniform vec2 camera;
uniform float amplitude;
uniform vec2 fog_size;
uniform vec2 fog_origin;
uniform sampler2D mist : source_color, filter_linear, repeat_disable;
uniform sampler2D coast : filter_linear, repeat_disable;
uniform vec2 field_size;
uniform sampler2D terrain : source_color, filter_nearest;
uniform sampler2D cliffs : source_color, filter_nearest;
uniform sampler2D channels : filter_nearest, repeat_enable;
varying vec2 world;

void vertex() {
	world = VERTEX;
}

float hash21(vec2 p) {
	vec3 v = fract(p.xyx * vec3(0.1031, 0.1030, 0.0973));
	v += dot(v, v.yzx + 33.33);
	return fract((v.x + v.y) * v.z);
}

// Pixel-aligned patches break up the grass, bare soil and mineral seams.
float noise2(vec2 v) {
	vec2 cell=floor(v);
	vec2 t=smoothstep(vec2(0.),vec2(1.),fract(v));
	return mix(mix(hash21(cell),hash21(cell+vec2(1,0)),t.x),
	           mix(hash21(cell+vec2(0,1)),hash21(cell+vec2(1,1)),t.x),t.y);
}

float inset(float row, float t) {
	float width = float(textureSize(coast,0).x);
	vec2 uv = vec2((.5 + t*(width-1.))/width, (row+.5)*.25);
	return texture(coast,uv).r*255.*amplitude;
}

vec2 clearance() {
	vec2 t = .5+.5*world/border;
	return border-abs(world)-vec2(inset(step(0.,world.x),t.y),inset(2.+step(0.,world.y),t.x));
}

// Forest, marsh, quarry and ruins, with interleaved margins at the biome joins.
vec4 habitats(vec2 p,float patch) {
	if (border.x!=border.y) return vec4(1.,0.,0.,0.);
	vec2 s=smoothstep(vec2(-180.),vec2(180.),p+vec2(patch-.5)*230.);
	return vec4((1.-s.x)*(1.-s.y),s.x*(1.-s.y),(1.-s.x)*s.y,s.x*s.y);
}

// A camera-relative distant plane and a faster bank of low drifting cloud.
// The horizon stays upright even where the player turns a corner.
vec3 valley(vec2 p) {
	vec2 tile=vec2(textureSize(channels,0));
	vec2 uv=mod(floor((p-camera*.76)*.93+vec2(655.,390.)),tile);
	vec3 flow=texture(channels,(uv+.5)/tile).rgb;
	float bits=round(flow.b*3.);
	uv+=vec2(mod(bits,2.),floor(bits*.5))*tile;
	vec3 rgb=texture(cliffs,(uv+.5)/vec2(textureSize(cliffs,0))).rgb;
	vec2 wind=floor((p-camera*.48)*.5)+vec2(-TIME*5.,TIME*.85);
	float billow=noise2(wind*.008)*.53+noise2(wind*.022)*.31+noise2(wind*.051)*.13+noise2(wind*.13)*.03;
	float veil=smoothstep(.48,.79,billow)*.63;
	vec3 cloud=mix(vec3(.39,.34,.58),vec3(.99,.835,.92),floor(billow*12.)*.0833);
	float pulse=.61*sin(uv.y*.27-uv.x*.082-TIME*3.1)+.39*sin(uv.x*.43+uv.y*.16-TIME*4.7);
	rgb+=vec3(.18,.16,.065)*(pulse*flow.r+flow.g*(pulse*.23+.33));
	return mix(rgb*vec3(.94,.94,1.),cloud,veil*(1.-.7*flow.r));
}

// The summit occludes the drop on its far (north) side. Flanks show
// narrow buttresses, widening into the full south-facing cliff.
vec3 precipice(vec2 pixel,vec2 margin,float depth,float patch,vec4 bio){
	vec3 distance_color=valley(pixel*2.);
	float side=smoothstep(-48.,48.,margin.y-margin.x);
	float front=step(0.,world.y);
	float span=mix(mix(4.,158.,front),45.,side);
	float u=world.x;
	// Side buttresses cast down-screen too. Vary their exposed width
	// with the height of the coast a short distance above this ledge.
	float upper=border.x-abs(world.x)-inset(step(0.,world.x),.5+.5*(world.y-68.)/border.y);
	span+=side*clamp(upper-margin.x,-29.,46.);
	vec2 rock=floor(world*.5);
	float tier=noise2(vec2(floor(u/12.)*.16,3.8));
	float limit=span*(.69+.67*tier)+floor(noise2(rock*.19)*7.);
	if(depth>limit) return distance_color;
	float x=u*.5+floor(noise2(rock*vec2(.055,.016))*3.)+floor(side*sign(world.x)*world.y*.022);
	float cut=mod(x,14.);
	float seed=hash21(vec2(floor(x/14.),3.));
	float light=.58+.42*seed+.22*patch+.15*noise2(pixel*.27);
	if(cut<2.)light*=.42;
	else if(cut<4.)light*=1.28;
	else if(cut>10.)light*=.71;
	float crack=mod(rock.y+floor(x/14.)*13.+floor(cut*.2),19.+floor(seed*16.));
	if(crack<1.)light*=.6;
	vec3 rock_color=mix(vec3(.291,.212,.314),vec3(.084,.066,.148),smoothstep(.0,.91,depth/limit))*light;
	if(depth<6.+patch*8.)rock_color=mix(vec3(.225,.157,.15),vec3(.319,.34,.132),patch)*light;
	if(depth<3.)rock_color*=.57;
	float haze=smoothstep(.27,1.,depth/limit)*.49;
	return mix(rock_color,distance_color,haze);
}

vec3 landscape() {
	vec2 margin=clearance();
	float edge=min(margin.x,margin.y);
	vec2 pixel=floor(world*.5);
	float patch=noise2(pixel*.041);
	float tuft=noise2(pixel*.185);
	float grain=hash21(pixel);
	float lip=edge+floor((patch-.5)*16.+(tuft-.5)*9.+(grain-.5)*3.);
	vec4 bio=habitats(world,patch);
	if(lip<0.)return precipice(pixel,margin,-lip,patch,bio);
	vec3 ground=texture(terrain,.5+world/(2.*field_size)).rgb;
	float sun=1.-smoothstep(3.,68.,lip);
	vec3 moss=vec3(.48,.536,.183)*bio.x+vec3(.2,.412,.31)*bio.y+vec3(.54,.32,.151)*bio.z+vec3(.38,.287,.38)*bio.w;
	float crest=lip+29.*(patch-.5)+20.*(tuft-.5);
	if(crest<17.) {
		vec3 rock=mix(vec3(.153,.126,.205),vec3(.47,.389,.41),floor(tuft*5.)*.25);
		ground=mix(ground,mix(rock,moss,smoothstep(.27,.65,patch+.17*grain)),.78);
	}
	ground*=1.+sun*.22;
	if(lip<3. && tuft>.35)ground+=vec3(.29,.194,.073)*patch;
	return ground;
}

void fragment() {
	vec4 fog=texture(mist,(world-fog_origin)/fog_size);
	// Skip cliff textures, lighting and animated lava in unexplored areas.
	vec3 result=fog.rgb;
	if(fog.a<1.) result=mix(landscape(),fog.rgb,fog.a);
	COLOR=vec4(result,1.);
}
