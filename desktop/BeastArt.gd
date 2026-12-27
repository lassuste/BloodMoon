extends "res://Canvas.gd"

var light=radial_texture()

# Cached radial textures keep lighting independent of the sprite atlas.
func radial_texture():
	var gradient=Gradient.new()
	gradient.offsets=PackedFloat32Array([0.0,0.42,0.68,0.88,1.0])
	gradient.colors=PackedColorArray([Color.WHITE,Color(1,1,1,0.44),Color(1,1,1,0.15),Color(1,1,1,0.04),Color(1,1,1,0)])
	var texture=GradientTexture2D.new()
	texture.gradient=gradient
	texture.width=96
	texture.height=texture.width
	texture.fill=GradientTexture2D.FILL_RADIAL
	texture.fill_from=Vector2(0.5,0.5)
	texture.fill_to=Vector2(1,0.5)
	return texture

func glow(pos,radius,color,opacity):
	draw_texture_rect(light,Rect2(pos-Vector2.ONE*radius,Vector2.ONE*radius*2),false,Color(color,opacity))

# Server charge is the wind-up fraction. Swing starts on the damage / launch tick.
# Motion is local to the pose. Shadows, health bars and hit zones stay in world space.
const LUNGE=[13,21,10,19,-7,7,-4,19,6,-3,16,11,-8]
const TILT=[.32,.42,.16,.28,.16,.4,.06,.02,.1,.09,.38,.1,.26]

func draw_beast(u,body,frame,age,tint):
	var species=int(u.sprite)-6
	var charge=clampf(u.get("charge",0),0,1)
	var firing=age>=0 and age<.34
	var release=clampf(age/.34,0,1)
	var snap=sin(pow(release,.5)*PI) if firing else 0.
	var swing=smoothstep(.64,1.,charge) if charge>0 else (1. if firing else 0.)
	var power=charge if charge>0 else (1.-release if firing else 0.)
	var angle=u.get("angle",0.)
	var turn=-1 if cos(angle)<0 else 1
	var offset=Vector2.from_angle(angle)*(snap*LUNGE[species]-charge*4)
	var lean=TILT[species]*turn*(snap-charge)
	var stretch=Vector2.ONE
	var cycle=clock+int(u.id)%23*.23
	match species:
		1,12:
			lean+=.095*sin(cycle*9.)
			offset.y+=4*sin(cycle*10.)+7*snap
		3:
			lean+=.17*sin(cycle*4)
			stretch.y+=.08*sin(cycle*5)+.2*snap
		6,7:
			var squish=.27*charge-.24*snap+.06*sin(cycle*7)
			stretch=Vector2(1+squish,1-squish)
			offset.y-=snap*(16 if species==7 else 5)
		8: offset.y-=charge*10
		9: offset.y-=sin(cycle*4)*3+charge*9
		10: lean+=sin(cycle*9)*.26
		11: offset.x+=sin(cycle*13)*2 if u.moving else 0.
	var pivot=body+offset+Vector2.UP*17
	var zoom=camera_zoom()
	draw_set_transform(view_offset()+pivot*zoom,lean,stretch*zoom)
	var step=frame
	if species in [1,3,10,12]: step=int(cycle*(22 if species==1 else 14))%8
	if species==11: step=7 if firing else (6 if charge else (int(cycle*12)%6 if u.moving else 0))
	if species==4 and power>0: step=7
	var src=Rect2(step*64,species*64,64,64)
	draw_texture_rect_region(CREATURES,Rect2(Vector2(-32,-32),src.size),src,tint)
	if species==3:
		for i in 3:
			var tail=Vector2((i-1)*8,8)
			for j in 6:
				var p=tail+Vector2(4*sin(cycle*6+j*.52+i),j*3)
				draw_rect(Rect2(p,Vector2(4,4)),Color(MINT,.65-j*.1))
	if species==12 or species==9:
		for i in 4:
			var mote=Vector2.from_angle(cycle*2.4+i*PI*.5)*(21+power*7)
			draw_rect(Rect2(mote,Vector2.ONE*3),Color("#be93ff") if species==9 else MINT)
	if power>0 or species in [2,5]:
		draw_set_transform(view_offset()+pivot*zoom,angle,Vector2.ONE*zoom)
		beast_attack(species,power,charge,swing,snap,release,angle,turn)
	draw_set_transform(view_offset(),0,Vector2.ONE*zoom)

func beast_attack(id,power,charge,swing,snap,release,angle,turn):
	var tip=Vector2.RIGHT*(20+snap*14)
	match id:
		0: # bone cleaver
			var blade=turn*lerpf(-1.35,.76,swing)
			var hand=Vector2.from_angle(blade)*12
			var end=hand*3
			draw_line(hand,end,INK,7)
			draw_line(hand,end,PAPER,4)
			draw_circle(hand,4,GOLD)
			if swing: draw_arc(Vector2.ZERO,36,blade,blade-turn*swing*1.6,14,Color(GOLD,power),3)
		1: # paired fangs
			for side in [-1,1]:
				var fang=tip+Vector2(0,side*(11-8*snap))
				draw_line(fang-Vector2(9,side*3),fang,Color(PAPER,power),3)
				draw_line(fang,fang+Vector2(0,-side*6),Color(RED,power),2)
		2: # aimed thrust
			var shaft=Vector2.from_angle(lerp_angle(-PI/2-angle,0.,power))
			var grip=Vector2(13,-3).rotated(-angle).lerp(Vector2(8+snap*23,0),power)
			var end=grip+shaft*30
			draw_line(grip-shaft*22,end,INK,6)
			draw_line(grip-shaft*22,end,Color("#c78753"),3)
			draw_colored_polygon(PackedVector2Array([end+shaft*7,end+shaft.orthogonal()*5-shaft*6,end-shaft.orthogonal()*5-shaft*6]),GOLD)
			draw_circle(grip,4,PAPER)
		3: # sweeping spectral fingers
			for i in range(-1,2):
				draw_arc(Vector2(5,i*6),12+22*snap,-.8,.72,12,Color(MINT,power),2)
		4: # drawn bowstring
			var grip=Vector2(22,0)
			var nock=Vector2(-9*charge+17*snap,0)
			for side in [-1,1]:
				var end=grip+Vector2(-8,side*18)
				draw_line(grip,end,GOLD,3)
				draw_line(end,nock,PAPER,1)
			if charge: draw_line(nock,nock+Vector2(32,0),GOLD,2)
		5: # overhead axe
			var axis=Vector2.from_angle(lerp_angle(-1.28-angle,turn*(-1.45+2.25*swing),power))
			var grip=Vector2(17,0).rotated(-angle).lerp(axis*16,power)
			var end=grip+axis*24
			draw_line(grip-axis*12,end,Color("#994635"),6)
			for sign_x in [-1,1]:
				var side=axis.orthogonal()*sign_x
				draw_colored_polygon(PackedVector2Array([end-axis*2,end+axis*3,end+side*10+axis*8,end+side*13,end+side*10-axis*8]),Color("#a897a9"))
				draw_line(end+side*10+axis*8,end+side*13,PAPER,2)
				draw_line(end+side*13,end+side*10-axis*8,PAPER,2)
			draw_circle(end,3,GOLD)
			if swing: draw_arc(Vector2.ZERO,43,-turn*1.2,turn*.7,15,Color(RED,power),5)
		6: # acid bubble
			draw_circle(tip,3+9*charge,Color("#bfe551"))
			draw_circle(tip-Vector2(2,2),2,PAPER)
		7: # slime impact
			if snap: draw_arc(Vector2.ZERO,18+release*35,0,TAU,22,Color(MINT,power),3)
			for i in 5: draw_circle(Vector2.from_angle(i*1.26)*(9+25*release),3,Color(MINT,power))
		8: # radial stone shock
			for i in 8:
				var ray=Vector2.from_angle(i*TAU/8)
				draw_line(ray*17,ray*(29+release*43),Color(GOLD,power),4)
			draw_arc(Vector2.ZERO,28+release*48,0,TAU,32,Color(MINT,power),3)
		9: # rotating triple cast
			for i in 3:
				var orb=Vector2.from_angle(i*TAU/3+charge*TAU)*(29-charge*12)
				orb=orb.lerp(Vector2(33,(i-1)*14),swing)
				draw_circle(orb,6,Color("#bc63eb"))
				draw_circle(orb,3,PAPER)
		10: # tendril lash
			for side in [-1,1]:
				var last=Vector2(5,side*10)
				for i in range(1,10):
					var p=Vector2(5+i*(2+3*snap),side*(10+sin(i*.7+charge*5)*5)*(1-i*.09))
					draw_line(last,p,Color("#a7d358"),3)
					last=p
		11: # claw closure
			for side in [-1,1]:
				var p=Vector2(19,side*(13-snap*10))
				draw_arc(p,10,-1,1,7,Color(GOLD,power),3)
		12: # pollen coalesces at launch
			for i in 6:
				var grain=tip+Vector2.from_angle(i*PI/3+charge*4)*(19-15*charge)
				draw_circle(grain,2,Color(MINT,power))
			draw_circle(tip,2+5*charge,Color(PAPER,power))
