shader_type canvas_item;
render_mode unshaded;
uniform vec2 border;
uniform vec2 field_size;
uniform sampler2D terrain : source_color, filter_nearest;
uniform sampler2D cliffs : source_color, filter_nearest, repeat_enable;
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

// The second texture contains heat, distance downstream and flow type.
// Distances follow each bend so a highlight travels along the stream.
vec3 current(vec2 p, vec3 map) {
	float heat = map.r;
	float travel = map.g * 255.0;
	float phase;
	float glint;
	if (map.b > .8) {
		phase = travel*.71-TIME*5.4;
		glint = .09*sin(phase)+.07*sin(phase*1.6+p.x*.15)+hash21(p)*.09;
	} else if (map.b > .4) {
		float strand = hash21(vec2(p.x,1.0));
		phase = travel*.34-TIME*(8.0+strand*4.0)+strand*8.0;
		glint = .17*sin(phase)+.10*cos(phase*.47)+.035;
	} else {
		phase = travel*.46-TIME*4.0;
		glint = .12*sin(phase+p.y*.34)+.08*sin(phase*.46+p.y*.87)+.06*hash21(p);
	}
	float h=floor(16.0*(heat+glint))/16.0;
	vec3 c=mix(vec3(.48,.12,.12),vec3(.86,.265,.145),smoothstep(.24,.74,h));
	c=mix(c,vec3(1.,.55,.22),smoothstep(.68,.95,h));
	return mix(c,vec3(1.,.91,.62),smoothstep(.94,1.12,h));
}

// Rock lip between the walkable plane and the cut faces of the cliff.
vec3 ledge(vec3 base, vec2 p, vec2 outside) {
	float d=floor(max(outside.x,outside.y));
	float across=outside.y>=outside.x?p.x:p.y;
	float terrace=hash21(vec2(floor(across/41.),5.0));
	float u=across+floor(hash21(vec2(floor(across/6.),3.))*2.);
	float id=floor(u/19.);
	float f=mod(u,19.);
	float seed=hash21(vec2(id,3.0));
	float bevel=floor(max(0.,abs(f-9.)-3.)*.57);
	float top=4.+floor(seed*6.+terrace*5.)-bevel;
	float end=top+6.+floor(seed*12.);
	float grain=hash21(p);
	float face=(f<6.?1.23:(f<15.?1.0:.67));
	vec3 rock=vec3(.17,.117,.19)*face*(.72+seed*.5);
	if (f<1.) rock*=.47;
	if (d<=top) rock=vec3(.27,.20,.27)*(.70+grain*.32+seed*.13);
	if (d<top-1.0-grain*2.0) {
		// Continue the biome to the jagged rim without covering the playfield.
		vec2 reflected=sign(p)*(border*.5-abs(outside)-1.0);
		vec2 field_uv=.5+reflected/field_size;
		vec3 ground=texture(terrain,field_uv).rgb;
		rock=ground*mix(1.0,.62,d/top);
	}
	if (d==top) rock+=vec3(.09,.07,.07);
	if (d>top) rock*=1.-.45*smoothstep(top,end,d);
	rock+=base*base*vec3(.46,.22,.11)*smoothstep(top,end,d);
	return mix(rock,base,smoothstep(end-3.,end+3.,d));
}

void fragment() {
	vec2 p=floor(world*.5);
	vec2 outside=abs(p)-border*.5;
	float d=max(outside.x,outside.y);
	vec2 uv=(p+.5)/vec2(textureSize(cliffs,0));
	vec3 rgb=texture(cliffs,uv).rgb;
	vec3 map=texture(channels,uv).rgb;
	float fire=map.g;
	if (map.b>.05) {
		rgb=current(p,map);
		fire=1.;
	} else {
		float flicker=sin(p.x*.081+p.y*.047-TIME*4.)+.47*sin(p.y*.174+TIME*6.);
		rgb+=vec3(.056,.026,.009)*fire*fire*flicker;
	}
	// Sparks travel up from hot ground, never from dark, unlit rock.
	vec2 cell=floor(p/24.);
	float seed=hash21(cell);
	float age=fract(TIME*(.6+seed*.83)+seed*7.);
	vec2 mote=mod(p,24.)-vec2(4.+seed*16.+sin(age*6.)*2.,22.-age*21.);
	float size=length(mote*vec2(1.,.65));
	if (size<2.8) {
		rgb+=vec3(1.,.48,.10)*fire*sin(age*PI)*(1.-smoothstep(.57,2.8,size));
	}
	if (d<38.) rgb=ledge(rgb,p,outside);
	COLOR=vec4(rgb*mix(1.,.44,smoothstep(140.,440.,d)),1.);
}
