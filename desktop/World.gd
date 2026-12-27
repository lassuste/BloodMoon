extends "res://BeastArt.gd"

const EVENTS=preload("res://assets/events.png")
const FX_COLORS=["ffd982","ff793f","b9f272","ff6257","72cbff","bb89ff","63d6ff","fff5bc","b4fa52","ff5146"]
const HERO_COLORS=["6ef1d4","ff8349","ffe798","c480fa","7edafa","b0a8ff"]
const NIGHT=Color("#090612")
const Scenery=preload("res://Scenery.gd")
var scenery=[]
var layout_key=[]
var chart_bits=PackedByteArray()
var map_props=[]
var key_anchor=Vector2.INF
var fog_key := ""
var kick_time := 0.0
var fog_texture: ImageTexture
var previous_positions := {}
var received_at = 0.0
var aim_mouse := false
var panel_mouse := false
var tower_lids = {}
var lava=preload("res://Lava.gd").new()
var map_zoom := 1
const PROP_NAMES=["fir","willow","ore","ruin","rock","dummy"]

func bounds():
	return Vector2(state.farm[0],state.farm[1]) if player.room>0 else Vector2.ONE*state.edge

func update_lava():
	if player and state.phase==2 and player.room>=0:
		lava.follow(view_offset(),Rect2(-position,get_viewport_rect().size),bounds())
	else:
		lava.hide()


func torch(pos):
	var pulse=sin(clock*7+pos.x)+0.4*sin(clock*12+pos.y)
	glow(pos,86+pulse*7,Color("#ff7128"),0.36+pulse*0.07)
	for j in 3:
		var step=fmod(clock*0.65+j*0.32+abs(pos.x),1.0)
		var ember=pos+Vector2(sin(j+clock*3)*6*step,-34*step)
		draw_rect(Rect2(ember,Vector2(2,3)),Color(GOLD,1-step))
	draw_rect(Rect2(pos-Vector2(3,5+pulse*2),Vector2(6,13+pulse*2)),Color("#fff6a6"))

func animate_lids(delta):
	chest_frame=move_toward(chest_frame,4 if player.vault else 0,delta*14)
	for t in state.towers:
		tower_lids[t.number]=move_toward(tower_lids.get(t.number,0),4 if t.opening else 0,delta*14)

func camera_position():
	if previous_positions.has(player.id):
		return previous_positions[player.id].lerp(here(),clampf((clock-received_at)/0.05,0,1))
	return here()

func manual():
	return panel_mouse if sheet!="" else aim_mouse

func charted(pos):
	var farm=player.room>0
	var offset=Vector2(1360,930) if farm else Vector2.ONE*state.edge
	var cell=((pos+offset)/(40 if farm else 82)).floor()
	var width=68 if farm else 100
	if not Rect2(0,0,width,47 if farm else 100).has_point(cell): return false
	var index=int(cell.y*width+cell.x)
	return index/8<chart_bits.size() and (chart_bits[index/8] & (1<<(index%8)))!=0

func update_fog():
	if player.room<0: return
	var farm=player.room>0
	var key=player.explored if farm else player.get("worldFog","")
	var current=[state.get("scenerySeed",0),player.room]
	if layout_key!=current:
		layout_key=current
		scenery=Scenery.generate(int(current[0])+int(player.room),farm,bounds())
	elif key==fog_key: return
	fog_key=key
	chart_bits=Marshalls.base64_to_raw(key)
	var width=68 if farm else 100
	var height=47 if farm else 100
	var mask=Image.create(width,height,false,Image.FORMAT_RGBA8)
	mask.fill(NIGHT)
	for n in mini(width*height,chart_bits.size()*8):
		if chart_bits[n/8] & (1<<(n%8)):
			mask.set_pixel(n%width,n/width,Color(NIGHT,0))
	mask.resize(width*4,height*4,Image.INTERPOLATE_BILINEAR)
	if fog_texture and fog_texture.get_size()==Vector2(mask.get_size()):
		fog_texture.update(mask)
	else:
		fog_texture=ImageTexture.create_from_image(mask)
	map_props.clear()
	var obstacles=[]
	if not farm:
		for at in state.landmarks: obstacles.append(xy(at))
		for at in state.entrances: obstacles.append(xy(at))
	for prop in scenery:
		if not charted(prop[0]): continue
		# Reserve the full arch, stairs and a prop's crown on the field and map.
		if farm and absf(prop[0].x)<155 and absf(prop[0].y-state.farm[2])<158: continue
		var clear=true
		for center in obstacles:
			if prop[0].distance_squared_to(center)<136*136:
				clear=false
				break
		if clear: map_props.append(prop)

func fog(area):
	if fog_texture:
		draw_texture_rect(fog_texture,area,false)

func region(pos):
	return int(pos.x>0)+2*int(pos.y>0)

func draw_flag(pos,owner):
	draw_line(pos,pos+Vector2.UP*58,GOLD,3)
	draw_circle(pos+Vector2.UP*60,3,GOLD)
	var cloth=flag_color(owner)
	for i in 12:
		var u=i/12.0
		var wave=sin(clock*4.2-u*5.0)
		var offset=Vector2(1+i*3,-56+wave*3*u)
		var strip=Rect2(pos+offset,Vector2(3.2,22))
		draw_rect(strip,cloth.lightened(0.12*wave))
		draw_rect(Rect2(strip.position,Vector2(3.2,2)),Color(PAPER,0.45))
	caption(SIGNS[int(owner)] if owner>=0 else "◇",pos+Vector2(17,-40+sin(clock*4.2-2)*1.2),PAPER,14)

func chest(pos,frame):
	draw_texture_rect_region(CHESTS,Rect2(pos-Vector2(36,60),Vector2(72,96)),Rect2(96*int(frame),0,96,96))

# Both maps sample the same continuous terrain as the camera.
func draw_land(area: Rect2, origin: Vector2, factor: float):
	var extent=Vector2.ONE*state.edge
	var ratio=LAND.get_size()/(2*extent)
	var src=Rect2(((area.position-origin)/factor+extent)*ratio,area.size*ratio/factor)
	draw_texture_rect_region(LAND,area,src)

func draw_scenery(pos,name,variant):
	var col=Scenery.NAMES.find(name)
	if col<0: return
	var scale_prop=(2.18 if player.room>0 else 2.0)+.10*variant
	var dest=Rect2(pos-Vector2(22,37)*scale_prop,Vector2(44,44)*scale_prop)
	var tint=Color.WHITE.lerp(Color("#ddc6cc"),variant*.08)
	if variant%2: dest.size.x*=-1
	glow(pos+Vector2(7,-2),29*scale_prop,Color("#100c1e"),.54)
	draw_texture_rect_region(WILDS,dest,Rect2(col%8*88,col/8*88,88,88),tint)
	if name in ["lamp","glowcap","altar","shrine","kiln","amethyst","fountain","amber"]:
		var light_color=Color("#ffa661") if name in ["altar","kiln","amber"] else (Color("#da98ff") if name=="amethyst" else MINT)
		var pulse=.28+.09*sin(clock*2.7+pos.x)
		glow(pos+Vector2.UP*scale_prop*(7 if name=="kiln" else 15),45,light_color,pulse)
		for j in 3:
			var age=fmod(clock*.35+absf(pos.x*.023)+j*.34,1.)
			var offset=Vector2(sin(j*2.4+age*3)*21,-23-age*38)
			draw_rect(Rect2(pos+offset,Vector2(2,2)),Color(light_color,sin(age*PI)))

func draw_props(area: Rect2):
	for prop in map_props:
		var pos=prop[0]
		if not area.has_point(pos): continue
		var col=PROP_NAMES.find(prop[1])
		var variant=posmod(hash(Vector2i(pos)),6)
		if col<0:
			draw_scenery(pos,prop[1],variant)
			continue
		var scale_prop=0.85 if player.room>0 else 0.68
		var tint=Color.WHITE
		if col<2:
			scale_prop*=0.96+variant*0.07
			tint=Color(1.0,1.12,1.06).lerp(Color(1.28,1.19,0.93),variant/5.0)
			glow(pos+Vector2(12,4),51*scale_prop,Color("#080913"),.56)
			var phase=clock*1.6+pos.x
			if variant%2==0:
				var mote=pos+Vector2(33*cos(phase*.4),-25+13*sin(phase*.73))
				var pulse=.55+.4*sin(phase)
				glow(mote,17,GOLD,pulse*.48)
				draw_rect(Rect2(mote,Vector2(2,2)),Color(GOLD,pulse))
		var dest=Rect2(pos-Vector2(64,104)*scale_prop,Vector2(128,128)*scale_prop)
		draw_texture_rect_region(PROPS,dest,Rect2(col*128,variant*128,128,128),tint)

const MERCHANT=preload("res://assets/merchant.png")

func shopkeeper(pos,ratio):
	var pose=2 if fmod(clock,4.7)<.14 else int(clock*1.6)%2
	draw_texture_rect_region(MERCHANT,Rect2(pos-Vector2(40,68)*ratio,Vector2(80,68)*ratio),Rect2(pose*80,0,80,68))

func terrain():
	if player.room<0:
		# Extend the surrounding cave walls into the visible margins on wide displays.
		var bounds=Rect2((-position-view_offset())/camera_zoom(),get_viewport_rect().size/camera_zoom())
		draw_rect(bounds,Color("#241d2c"))
		for y in range(floori(bounds.position.y/52),ceili(bounds.end.y/52)+1):
			for x in range(floori(bounds.position.x/70)-1,ceili(bounds.end.x/70)+1):
				var rock=Vector2(x*70+posmod(y,2)*35,y*52)
				if abs(rock.x)<390 and abs(rock.y)<252: continue
				var variation=posmod(hash(Vector2i(x,y)),6)
				draw_texture_rect_region(PROPS,Rect2(rock-Vector2(64,78),Vector2(128,128)),Rect2(512,variation*128,128,128),Color("#887386"))
		draw_texture(CAVE,Vector2(-450,-350))
		shopkeeper(Vector2(0,-125),1.0)
		for side in [-1,1]:
			for y in [-169,145]: torch(Vector2(side*132,y))
			var open=side<0 or player.level>=3
			var door=Vector2(side*255,0)
			var color=MINT if open else GOLD
			if not open:
				for i in range(-3,4): draw_rect(Rect2(door+Vector2(i*10-2,-42),Vector2(5,61)),Color("#65516a"))
			glow(door,43+sin(clock*2)*4,color,0.22)
			caption("◇" if open else "×",door+Vector2(0,5),color,22)
		draw_flag(Vector2(-45,167),player.flag)
		chest(Vector2(16,150),chest_frame)
		caption("Полигон",Vector2(-255,72),GOLD,20)
		caption("Общий мир",Vector2(255,72),GOLD,20)
		if player.level<3: caption("Уровень %d / 3"%player.level,Vector2(255,94),GOLD,15)
		var merchant_label=Vector2(0,-199)
		if view_offset().y+merchant_label.y*camera_zoom()<86-position.y:
			merchant_label=Vector2(0,-84)
		caption("Торговец",merchant_label,GOLD)
		caption("Личный сундук",Vector2(0,193),GOLD)
		return
	var visible_area=Rect2(-position-view_offset(),get_viewport_rect().size)
	var field=Rect2(-bounds(),bounds()*2)
	if player.room>0:
		draw_texture_rect_region(FARM,field,Rect2(field.position+Vector2(1440,1040),field.size))
		# The final exploration row extends 20 units past the south boundary.
		if fog_texture:
			var size=fog_texture.get_size()
			draw_texture_rect_region(fog_texture,field,Rect2(Vector2.ZERO,size*Vector2(1,1860.0/1880)))
		draw_props(visible_area.grow(110))
		caption("На базу",Vector2(0,910),GOLD)
		return
	var ground=visible_area.intersection(field)
	draw_land(ground,Vector2.ZERO,1.0)
	var danger=clampf(1.0-here().length()/2600,0,1)
	draw_rect(ground,Color(0.65,0.06,0.10,danger*0.22))
	fog(field)
	draw_props(visible_area.grow(110))
	for rock in state.rocks:
		var pos = xy(rock)
		var col = [0,4,2,3][region(pos)]
		draw_texture_rect_region(PROPS,Rect2(pos-Vector2(64,104),Vector2(128,128)),Rect2(col*128,(abs(int(pos.x))%6)*128,128,128))
	for base in state.bases:
		var pos = xy(base.at)
		draw_texture(GATE,pos-Vector2(120,120))
		draw_flag(pos+Vector2(0,-65),base.flag)
		var label_y=-132 if abs(here().x-pos.x)<115 and here().y-pos.y>50 and here().y-pos.y<170 else 68
		caption("Убежище" if base.flag==player.flag else "Чужая база",pos+Vector2(0,label_y))
	var live={}
	for t in state.towers:
		live[xy(t.at)]=true
		draw_tower(t)
	for at in state.get("landmarks",[]):
		if not live.has(xy(at)) and visible_area.grow(160).has_point(xy(at)):
			draw_tower({"at":at},false)
	if state.encounter and state.encounter.at:
		var pos = xy(state.encounter.at)
		draw_circle(pos,70,Color("#ce7cff33"))
		draw_circle(pos,70,Color("#edbbff"),false,2)
		glow(pos,100+sin(clock*3)*8,Color("#ce7cff"),0.32)
		draw_texture_rect_region(EVENTS,Rect2(pos-Vector2(64,64),Vector2(128,128)),Rect2(state.encounter.kind*128,0,128,128))
		caption(state.encounter.name,pos+Vector2(0,48),GOLD)

func tower_stone(at,size,tone):
	draw_rect(Rect2(at,size),tone)
	draw_rect(Rect2(at,Vector2(size.x,3)),tone.lightened(.23))
	draw_rect(Rect2(at+Vector2(0,size.y-4),Vector2(size.x,4)),tone.darkened(.32))
	draw_rect(Rect2(at+Vector2(size.x-4,3),Vector2(4,size.y-7)),tone.darkened(.2))
	draw_rect(Rect2(at+Vector2(1,2),Vector2(2,size.y-5)),tone.lightened(.13))
	if size.y>12:
		var chip=at+Vector2(5+posmod(hash(at),int(size.x)-12),3)
		draw_line(chip,chip+Vector2(2,4),tone.darkened(.41),1)
		draw_line(chip+Vector2(2,4),chip+Vector2(0,6),tone.darkened(.32),1)
		draw_rect(Rect2(at+Vector2(4,size.y-7),Vector2(4,2)),tone.darkened(.16))

func draw_tower(t,visible_now=true):
	var pos = xy(t.at)
	var color = flag_color(t.owner) if visible_now else MUTED
	draw_circle(pos,144,Color(color,0.12))
	draw_circle(pos,144,color,false,2)
	glow(pos+Vector2(0,28),111,Color("#080611"),.86)
	draw_rect(Rect2(pos-Vector2(69,89),Vector2(138,134)),INK)
	for step in 3:
		tower_stone(pos+Vector2(-45-step*5,24+step*8),Vector2(90+step*10,8),Color("#604d5c").darkened(step*.12))
	for y in range(6):
		for x in range(5):
			if y<2 or x==0 or x==4:
				var stone=Color("#584359").lightened(posmod(x*3+y*7,5)*.032)
				tower_stone(pos+Vector2(26*x-64,21*y-86),Vector2(24,19),stone)
	tower_stone(pos-Vector2(71,86),Vector2(142,12),Color("#816574"))
	for x in range(-2,3):
		var corner=pos+Vector2(x*28-10,-102)
		tower_stone(corner,Vector2(20,19),Color("#785969"))
		draw_rect(Rect2(corner-Vector2(2,0),Vector2(24,4)),color)
		if x%2:
			draw_rect(Rect2(corner+Vector2(5,30),Vector2(10,16)),INK)
			draw_rect(Rect2(corner+Vector2(8,32),Vector2(4,12)),GOLD)
			glow(corner+Vector2(10,38),29,GOLD,.42+.14*sin(clock*4+x))
	for side in [-1,1]:
		var anchor=pos+Vector2(side*51,-12)
		draw_colored_polygon(PackedVector2Array([anchor+Vector2(-9,-25),anchor+Vector2(9,-25),anchor+Vector2(9,19),anchor+Vector2(0,28),anchor+Vector2(-9,19)]),color.darkened(.18))
		draw_rect(Rect2(anchor-Vector2(12,28),Vector2(24,4)),GOLD)
		draw_line(anchor-Vector2(0,17),anchor+Vector2(0,14),PAPER,4)
		draw_line(anchor-Vector2(6,8),anchor+Vector2(6,-8),PAPER,4)
		tower_stone(pos+Vector2(side*52-18,33),Vector2(36,12),Color("#665265"))
	if visible_now:
		draw_flag(pos+Vector2(0,-98),t.owner)
		if t.stock: glow(pos,60,GOLD,.38+.1*sin(clock*3))
		chest(pos,tower_lids.get(t.number,0))
	else:
		chest(pos,0)
		draw_rect(Rect2(pos-Vector2(68,102),Vector2(136,146)),Color("#170f2250"))

func tower_labels(t):
	var pos=xy(t.at)
	var color=flag_color(t.owner)
	caption("№%d · %s · %d" % [t.number,t.name,t.building],pos+Vector2(0,-164),color)
	caption("%d монет · %d с" % [t.stock,t.left],pos+Vector2(0,-45),GOLD)
	var label="Захват %d%% · %d с" % [t.progress,t.need]
	if t.guards: label="Стража %d · %d" % [t.guardLevel,t.guards]
	elif t.contested: label="Захват оспорен"
	elif t.owner==player.flag: label="Ваша башня"
	caption(label,pos+Vector2(0,73),color)
	bar(Rect2(pos+Vector2(-62,80),Vector2(124,5)),t.progress/100.0,color)

func draw_slash(origin,tip,sweep,accent,pulse):
	if pulse<=0.001 or absf(sweep)<=0.001: return
	# Work backwards from the same world-space tip used to draw the weapon.
	var offset=tip-origin
	var last=tip
	for i in range(1,17):
		var fraction=i/16.0
		var next=origin+offset.rotated(-sweep*fraction)
		var fade=(1.0-fraction)*pulse
		draw_line(last,next,Color(accent,fade*.68),2+5*fade,true)
		draw_line(last,next,Color(PAPER,fade),1.6,true)
		last=next

const HANDS=preload("res://assets/hands.png")

func hand_sprite(kind,kit,heavy):
	var src=Rect2(56 if heavy else 0,(kind*5+kit)*48,56,48)
	draw_texture_rect_region(HANDS,Rect2(-16,-24,56,48),src)
	draw_rect(Rect2(-3,-3,7,7),INK)
	draw_rect(Rect2(-2,-2,5,5),Color("#ae6855"))
	draw_rect(Rect2(-2,-2,5,3),Color("#efbc8e"))

func paired_daggers(origin,face,aim,progress,attacking,accent,kit):
	var forward=Vector2.from_angle(aim)
	var length=18
	for hand in [-1,1]:
		var grip=origin+Vector2(hand*20,4)
		var angle=-PI/2+hand*0.52
		if face in [1,3]:
			var side=1 if face==1 else -1
			grip=origin+Vector2(hand*side*15,4+hand*3)
			angle=-PI/2+hand*side*0.8
		if attacking:
			var phase=clampf((progress-(0.22 if hand==1 else 0.0))/.78,0,1)
			var reach=sin(phase*PI)
			var swing=hand*lerpf(1.05,-0.5,smoothstep(0,.84,phase))
			grip=origin+forward.orthogonal()*hand*(17-8*reach)+forward*(4+17*reach)
			angle=aim+swing
			var tip=grip+Vector2.from_angle(angle)*length
			draw_slash(origin,tip,-hand*.86,accent,reach)
		draw_set_transform(view_offset()+grip*camera_zoom(),angle,Vector2.ONE*camera_zoom())
		hand_sprite(3,kit,false)
		draw_set_transform(view_offset(),0,Vector2.ONE*camera_zoom())

# Hold the open book by the spine in the free hand. The casting hand
# follows the staff independently, including while walking sideways.
func draw_grimoire(hero,kit,body,face,age,frame,tint):
	var pulse=sin(PI*age/.30) if age>=0 and age<.30 else 0.
	var side_view=face==1 or face==3
	var forward=1 if face==1 else -1
	var hand_x=forward*(6+3*pulse) if side_view else (19 if face==0 else -18)
	var grip=(body+Vector2(hand_x,-18+[0,-2,2][frame]-pulse*4)).round()
	var spine=grip+Vector2(0,-4)
	var accent=Color(kits[hero][kit][2])*tint
	var cover=Color(kits[hero][kit][1])*tint
	glow(spine,18,accent,.13+pulse*.45)
	if side_view:
		book_profile(spine,forward,cover,accent,tint)
	else:
		book_spread(spine,cover,accent,tint)
	draw_rect(Rect2(grip-Vector2(4,1),Vector2(9,6)),INK)
	draw_rect(Rect2(grip+Vector2(-3,0),Vector2(7,4)),Color("#a96243")*tint)
	draw_rect(Rect2(grip+Vector2(-3,0),Vector2(6,2)),Color("#ffd6a4")*tint)

# The bindings and the near page form a single mirrored silhouette.
# Work in local book coordinates, with the fore edge pointing at the staff.
func book_profile(spine,forward,cover,accent,tint):
	var parchment=Color("#fff0bf")*tint
	var page_edge=Color("#bd8866")*tint
	for i in range(-10,10):
		var fold=abs(i+4)
		var rise=mini(4,ceili(fold*.32))
		var p=spine+Vector2(forward*i,-5-rise)
		var depth=9 if i< -4 else 11
		draw_rect(Rect2(p-Vector2.DOWN,Vector2(1,depth+4)),INK)
		if i==-10 or i==9 or i==-4: continue
		draw_rect(Rect2(p,Vector2(1,depth-3)),page_edge if fold<=2 else parchment)
		if i in [-8,-7,-2,-1,0,1,2,3,4,5,6]:
			for row in [2,4,6]:
				if row<depth-3 and (row<6 or i<4):
					draw_rect(Rect2(p+Vector2(0,row),Vector2.ONE),cover)
		draw_rect(Rect2(p+Vector2(0,depth-3),Vector2(1,1)),page_edge)
		draw_rect(Rect2(p+Vector2(0,depth-2),Vector2(1,3)),cover)
		draw_rect(Rect2(p+Vector2(0,depth),Vector2.ONE),GOLD)
	var clasp=spine+Vector2(6*forward,-1)
	draw_rect(Rect2(clasp-Vector2(1,1),Vector2(3,5)),INK)
	draw_rect(Rect2(clasp,Vector2(1,3)),accent)
	draw_rect(Rect2(spine+Vector2(-4*forward,1),Vector2(1,6)),accent)

func book_spread(spine,cover,accent,tint):
	draw_rect(Rect2(spine+Vector2(-12,-7),Vector2(25,15)),INK)
	for side in [-1,1]:
		var x=spine.x+(-11 if side<0 else 1)
		var y=spine.y-7
		draw_rect(Rect2(x,y,11,14),cover)
		draw_rect(Rect2(x,y+11,11,2),GOLD)
		for j in 10:
			var rise=mini(2,j/3)
			var page=Vector2(spine.x+side*(1+j),y+1-rise)
			draw_rect(Rect2(page-Vector2.DOWN,Vector2(1,11)),INK)
			draw_rect(Rect2(page,Vector2(1,9)),Color("#c39268").lerp(Color("#fff0bf"),minf(1,j*.22))*tint)
			if j in [2,3,4,5,6,7]:
				for row in [2,4,6]:
					if row!=6 or j<6: draw_rect(Rect2(page+Vector2(0,row),Vector2.ONE),cover)
	draw_rect(Rect2(spine+Vector2(-1,1),Vector2(2,7)),accent)

# A quiver sits behind the near shoulder. Shields lead with the
# free arm. Draw the far arm first so the body occludes the correct edge.
func offhand_at(u,body,face,age,frame,behind,tint):
	var kit=int(u.get("offhandKit",-1))
	if kit<0 or u.get("weapon",0)==2: return
	var hero=int(u.sprite)
	if hero in [1,4]:
		if behind==(face==2): draw_grimoire(hero,kit,body,face,age,frame,tint)
		return
	var quiver=hero==0
	var far=face in [1,2]
	if quiver: far=face!=2
	if behind!=far: return
	var step=[0,-2,2][frame]
	var attack=sin(PI*age/.30) if age>=0 and age<.30 else 0.
	var center=body+Vector2(0,-23+step)
	var size=32
	if quiver:
		center=body+Vector2([19,-18,-9,18][face],-39+step*.5)
		size=37
	else:
		center.x+=[20,18,-22,-5][face]
		center+=Vector2.from_angle(u.get("angle",0))*attack*5.
		if hero==2: size=35
		elif hero==3:
			draw_set_transform(view_offset()+center*camera_zoom(),-1.1 if face==3 else -.28,Vector2.ONE*camera_zoom())
			hand_sprite(3,kit,false)
			draw_set_transform(view_offset(),0,Vector2.ONE*camera_zoom())
			return
	icon({"hero":hero,"slot":1,"kit":kit,"heavy":false},center,size,tint)

func weapon_at(u,body,face,age):
	var kind=int(u.sprite)
	var weapon=int(u.get("weapon",1))
	var heavy=weapon==2
	var length=32 if heavy else 25
	var melee=kind in [2,3,5]
	var facing=[PI/2,0.0,-PI/2,PI][face]
	var attacking=age>=0 and age<0.30
	var progress=clampf(age/0.30,0,1)
	var pulse=sin(progress*PI) if attacking else 0.0
	var aim=u.angle if attacking else facing
	var side=-1 if face==3 or face==0 else 1
	var angle=aim
	var origin=body+Vector2(0,-24)
	var palm=origin+Vector2.from_angle(aim)*(14+4*pulse)+Vector2.from_angle(aim+PI/2)*side*7
	var kit=int(u.get("weaponKit",0))
	var palette=kits[kind][kit]
	var accent=Color(palette[2])
	if not weapon:
		if attacking:
			var fist=palm+Vector2.from_angle(aim)*pulse*24
			draw_line(palm,fist,Color("#543837"),8)
			draw_rect(Rect2(fist-Vector2(5,5),Vector2(10,10)),Color("#ffd19e"))
			draw_arc(origin,24+pulse*19,aim-.45,aim+.45,12,Color(PAPER,pulse),2)
		return
	if kind==3 and not heavy:
		paired_daggers(origin,face,aim,progress,attacking,accent,kit)
		return
	if melee:
		if attacking:
			var sweep=smoothstep(0.0,0.81,progress)
			angle=aim+side*lerpf(-1.3,1.3,sweep)
			palm=origin+Vector2.from_angle(angle)*17
			var tip=palm+Vector2.from_angle(angle)*length
			draw_slash(origin,tip,side*minf(1.25,sweep*2.6),accent,pulse)
		else:
			angle=-1.05 if side>0 else -2.09
	elif kind!=0:
		angle=aim if attacking else (-1.35 if side>0 else -1.79)
		palm-=Vector2.from_angle(aim)*pulse*5
	if not attacking and face in [0,2]:
		palm=origin+Vector2(21*side,5)
		if kind==0: angle=0 if side>0 else PI
	elif not attacking:
		palm=origin+Vector2(19*side,3)
	draw_set_transform(view_offset()+palm*camera_zoom(),angle,Vector2.ONE*camera_zoom())
	if kind==0:
		var half=19 if heavy else 15
		var pull=-5-pulse*7
		draw_polyline(PackedVector2Array([Vector2(-5,-half),Vector2(pull,0),Vector2(-5,half)]),PAPER,1)
		if attacking:
			draw_line(Vector2(pull,0),Vector2(12,0),GOLD,2)
			draw_colored_polygon(PackedVector2Array([Vector2(14,0),Vector2(9,-3),Vector2(9,3)]),accent)
	elif kind in [1,4]:
		glow(Vector2(length-6,0),13+10*pulse,accent,.54)
	hand_sprite(kind,kit,heavy)
	draw_set_transform(view_offset(),0,Vector2.ONE*camera_zoom())

func projectile(shot):
	var direction=Vector2.from_angle(shot.get("angle",0))
	var pos=xy(shot.at)+direction*12+Vector2.UP*14
	var normal=direction.orthogonal()
	if shot.color==0:
		draw_line(pos-direction*24,pos,GOLD,2.5)
		draw_colored_polygon(PackedVector2Array([pos+direction*6,pos-direction*3+normal*4,pos-direction*3-normal*4]),PAPER)
		for side in [-1,1]:
			draw_line(pos-direction*17,pos-direction*25+normal*side*4,MINT,2)
		return
	var color=Color(HERO_COLORS[shot.color]) if shot.color<6 else (Color("#de94ff") if shot.color==8 else RED)
	if shot.color==9: color=Color("#73ebd9")
	for j in 5:
		var tail=pos-direction*j*4+normal*sin(clock*27+j)*j*.7
		draw_circle(tail,6-j,Color(color,1-j*.18))
	glow(pos,32,color,.74)
	draw_circle(pos,3,Color.WHITE)

func draw_unit(u):
	var pos = xy(u.at)
	if previous_positions.has(u.id):
		pos = previous_positions[u.id].lerp(pos,clampf((clock-received_at)/0.05,0,1))
	var friendly = u.sprite<6 or u.flag>=0
	var color = flag_color(u.flag) if friendly else RED
	var flying = int(u.sprite) in [7,9,16,18]
	var phase = int(clock*9+u.id)%4
	var frame = [0,1,0,2][phase] if u.moving and not flying else 0
	var lift = 9+sin(clock*6+u.id)*4 if flying else (2 if frame else 0)
	draw_circle(pos,18,Color("#100b1888"))
	if u.id==player.id or u.id==player.target or u.shield:
		draw_circle(pos,31 if u.shield else 22,MINT if u.shield else color,false,2)
	var kind = int(u.sprite)
	var factor = 3 if kind<6 or kind==14 else 2.45
	var tint = Color(2,1.3,1.2) if u.hit else (Color("#89dafa") if u.cold else Color.WHITE)
	var body = pos+Vector2(0,8-lift)
	if u.cold: draw_circle(pos,25,Color("#92e1ff"),false,2)
	if u.hit or u.dash:
		glow(pos+Vector2.UP*17,68,GOLD,preferences.flash/100.0)
		if u.dash and previous_positions.has(u.id):
			draw_line(previous_positions[u.id],pos,MINT,4)
	var face=int(u.facing)
	var age=u.get("swing",-1000)/1000.0+clock-received_at
	if kind<6 and age>=0 and age<.30:
		var direction=Vector2.from_angle(u.angle)
		face=(1 if direction.x>0 else 3) if abs(direction.x)>abs(direction.y) else (0 if direction.y>0 else 2)
		body+=direction*sin(age*PI/.30)*4
	if kind<6: offhand_at(u,body,face,age,frame,true,tint)
	if kind<6 and face==2: weapon_at(u,body,face,age)
	if kind>=6:
		draw_beast(u,body,frame,age,tint)
	else:
		dressed_actor(u,face,frame,body,factor,tint)
		offhand_at(u,body,face,age,frame,false,tint)
	if kind<6 and face!=2: weapon_at(u,body,face,age)
	var hovered = (pos+Vector2.UP*17).distance_to((point-view_offset())/camera_zoom())<27
	var tag=pos+Vector2.UP*(6 if kind<6 else 0)
	if u.id==player.id and absf(pos.x-key_anchor.x)<86:
		var clearance=18/camera_zoom()
		if key_anchor.y+clearance>pos.y-86 and key_anchor.y-clearance<pos.y-53:
			tag.y=key_anchor.y-clearance+52
	if friendly or hovered or u.hp<u.max:
		bar(Rect2(tag+Vector2(-24,-62),Vector2(48,5)),u.hp/u.max,color)
	if kind<6 or hovered:
		caption(SIGNS[int(u.flag)]+" "+u.name if kind<6 else db.moonSpecies[kind-6]+" · "+str(int(u.hp)),tag+Vector2(0,-69),color,14)
	if u.wind:
		caption("!",pos+Vector2(0,-84),RED,22)
	if u.id==player.id and clock-upgraded_at<1.3:
		for i in range(-1,2):
			var top=pos+Vector2(i*29,-42-(clock-upgraded_at)*68-(16 if i==0 else 0))
			glow(top,25,Color("#ffc23a"),0.55)
			draw_line(top,top+Vector2.DOWN*18,GOLD,4)
			draw_polyline(PackedVector2Array([top+Vector2(-8,8),top,top+Vector2(8,8)]),Color("#fff078"),4)

func draw_world():
	draw_set_transform(view_offset(),0,Vector2.ONE*camera_zoom())
	terrain()
	var loot_label=""
	var label_at=Vector2.ZERO
	for d in state.loot:
		if d.room!=player.room: continue
		var pos=xy(d.at)
		var color=Color(db.tierColors[d.gear.rarity]) if d.gear else (MINT if d.xp else GOLD)
		if d.xp: pos+=Vector2(12,-7+sin(clock*5+d.id)*3)
		glow(pos,22 if d.xp else 33,color,0.55)
		if d.gear:
			draw_circle(pos,20,INK)
			draw_circle(pos,18,color,false,2,true)
			icon(d.gear,pos,30)
			if d.gear.get("count",1)>1: quantity(d.gear,pos+Vector2(21,19))
		elif d.xp:
			draw_colored_polygon(PackedVector2Array([pos+Vector2.UP*8,pos+Vector2.RIGHT*5,pos+Vector2.DOWN*8,pos+Vector2.LEFT*5]),MINT)
			draw_line(pos+Vector2(-1,-4),pos+Vector2(-1,2),PAPER,2)
		else: draw_circle(pos,7,GOLD)
		if d.left<=5: caption("%d"%d.left,pos+Vector2.DOWN*34,RED)
		if ((point-view_offset())/camera_zoom()).distance_to(pos)<19:
			loot_label=item_name(d.gear) if d.gear else ("Опыт +%d"%d.xp if d.xp else "%d зол. · %d руды"%[d.gold,d.ore])
			label_at=pos+Vector2.UP*66
	for fx in state.fx:
		if fx.room!=player.room: continue
		var color=Color(FX_COLORS[fx.type] if fx.type<10 else HERO_COLORS[int(fx.type-10)%6])
		var pos=xy(fx.at)
		draw_circle(pos,fx.size,Color(color,0.17))
		draw_circle(pos,fx.size,color,false,2)
		for j in 10:
			var angle=clock*2.7+j*TAU/10+fx.id
			var spark=pos+Vector2.from_angle(angle)*fx.size*(0.8+0.12*sin(j+clock*5))
			glow(spark,12,color,preferences.flash*0.006)
			draw_rect(Rect2(spark-Vector2(2,2),Vector2(4,4)),color)
	for u in state.units:
		if u.room!=player.room or not u.wind: continue
		var target = xy(u.wind)
		if int(u.sprite) in [10,15,18]:
			draw_line(xy(u.at),target,RED,3)
		else:
			var radius = {12:86,11:100,14:115,8:68,17:62}.get(int(u.sprite),50)
			draw_circle(target,radius,Color("#f5443844"))
			draw_circle(target,radius,RED,false,2)
	for u in state.units:
		if u.room==player.room: draw_unit(u)
	for shot in state.shots:
		if shot.room!=player.room: continue
		projectile(shot)
	if loot_label: caption(loot_label,label_at,GOLD)
	if player.room==0:
		for t in state.towers: tower_labels(t)
	if manual() and player.room>=0:
		draw_circle(camera_position()+ground_aim(),12,GOLD,false,2)
	draw_set_transform(Vector2.ZERO)

func home_marker(pos,small=false):
	if small:
		draw_colored_polygon(PackedVector2Array([pos+Vector2(-5,-1),pos+Vector2(0,-5),pos+Vector2(5,-1),pos+Vector2(4,4),pos+Vector2(-4,4)]),GOLD)
		draw_rect(Rect2(pos+Vector2(-1,0),Vector2(2,4)),INK)
		return
	draw_colored_polygon(PackedVector2Array([pos+Vector2(-7,-1),pos+Vector2(0,-8),pos+Vector2(7,-1),pos+Vector2(6,6),pos+Vector2(-6,6)]),GOLD)
	draw_rect(Rect2(pos+Vector2(-2,0),Vector2(4,6)),INK)

func sight_on_map(bounds: Rect2, pos: Vector2, radius: float, color: Color):
	if bounds.grow(-radius).has_point(pos):
		draw_circle(pos,radius,color)
		return
	var circle=PackedVector2Array()
	for i in 48:
		circle.append(pos+Vector2.from_angle(i*TAU/48)*radius)
	var clip=PackedVector2Array([bounds.position,Vector2(bounds.end.x,bounds.position.y),bounds.end,Vector2(bounds.position.x,bounds.end.y)])
	for poly in Geometry2D.intersect_polygons(circle,clip):
		draw_colored_polygon(poly,color)

func cave_map(area,inset):
	var center=area.get_center()
	var scale_map=(area.size.x-4)/772.0
	draw_texture_rect_region(CAVE,area.grow(-2),Rect2(64,104,772,492))
	shopkeeper(center+Vector2(0,-125)*scale_map,scale_map)
	for mark in [[Vector2(0,-118),"Торговец",GOLD],[Vector2(16,150),"Сундук",GOLD],
			[Vector2(-255,0),"Полигон",MINT],[Vector2(255,0),"Общий мир",RED if player.level<3 else MINT]]:
		var pos=center+mark[0]*scale_map
		if inset:
			draw_rect(Rect2(pos-Vector2(3,3),Vector2(6,6)),mark[2])
		else:
			caption(mark[1],pos+Vector2.DOWN*32,mark[2],16)
	var size=Vector2(20,26) if inset else Vector2(58,77)
	draw_texture_rect_region(CHESTS,Rect2(center+Vector2(16,150)*scale_map-size*Vector2(.5,.625),size),Rect2(96*int(chest_frame),0,96,96))
	draw_rect(Rect2(center+Vector2(-45,118)*scale_map,Vector2(28,14)*scale_map),flag_color(player.flag))
	var me=center+here()*scale_map
	draw_circle(me,7,INK)
	draw_circle(me,4,Color.WHITE)

func map_size(width):
	var height=width
	if player.room<0: height=4+round((width-4)*492.0/772.0)
	elif player.room>0: height=4+round((width-4)*1880.0/2720.0)
	return Vector2(width,height)

func map_view(area: Rect2,inset=false):
	paint_box(area)
	if player.room<0:
		cave_map(area,inset)
		return
	var farm=player.room>0
	var center=area.get_center()
	var extent=Vector2(1360,940) if farm else Vector2.ONE*state.edge
	var window=extent/map_zoom if inset and not farm else extent
	var focus=Vector2(0,10) if farm else here().clamp(window-extent,extent-window)
	var scale_map=(area.size.x-4)/(2*window.x)
	var zero=center-focus*scale_map
	var location=Rect2(center-window*scale_map,window*2*scale_map)
	var inner=location.grow(-4)
	if farm:
		draw_texture_rect_region(FARM,location,Rect2(80,110,2720,1880))
	else:
		draw_land(location,zero,scale_map)
		draw_rect(location,Color("#120e1d3d"))
		for t in state.towers:
			var tower_pos=zero+xy(t.at)*scale_map
			if t.owner==player.flag and location.grow(780*scale_map).has_point(tower_pos):
				sight_on_map(location,tower_pos,780*scale_map,Color("#326460"))
	sight_on_map(location,zero+here()*scale_map,state.sight*scale_map,Color("#8fd3b966"))
	if farm or not inset:
		fog(location)
	elif fog_texture:
		var ratio=fog_texture.get_size()/(extent*2)
		draw_texture_rect_region(fog_texture,location,Rect2((focus-window+extent)*ratio,window*2*ratio))
	var size=(0.8 if not farm and map_zoom==1 else 1.4) if inset else 3.2
	for prop in map_props:
		var pos=zero+prop[0]*scale_map
		if not inner.has_point(pos): continue
		if prop[1] in ["fir","willow","oak","snag"]:
			draw_colored_polygon(PackedVector2Array([pos+Vector2.UP*size*1.6,pos+Vector2(-size,size),pos+Vector2(size,size)]),Color("#77b57c"))
		else:
			draw_rect(Rect2(pos-Vector2.ONE*size,Vector2.ONE*size*2),GOLD if prop[1]=="dummy" else MUTED)
	if farm:
		home_marker(zero+Vector2(0,state.farm[2]*scale_map))
	else:
		for rock in state.rocks:
			var pos=xy(rock)
			if charted(pos) and inner.has_point(zero+pos*scale_map): draw_circle(zero+pos*scale_map,size,Color("#c0ab94"))
		for base in state.get("entrances",[]):
			if base!=player.home and inner.has_point(zero+xy(base)*scale_map):
				home_marker(zero+xy(base)*scale_map,inset)
		for tower in state.get("landmarks",[]):
			if not inner.has_point(zero+xy(tower)*scale_map): continue
			draw_rect(Rect2(zero+xy(tower)*scale_map-Vector2(4,4),Vector2(8,8)),GOLD,false,1)
		for t in state.towers:
			var marker=zero+xy(t.at)*scale_map
			if not inner.has_point(marker): continue
			if t.underAttack and t.owner==player.flag: draw_circle(marker,9,RED)
			draw_rect(Rect2(marker-Vector2(4,4),Vector2(8,8)),flag_color(t.owner))
		if state.encounter and state.encounter.at and inner.has_point(zero+xy(state.encounter.at)*scale_map):
			caption("◆",zero+xy(state.encounter.at)*scale_map+Vector2.DOWN*4,Color("#cf80ff"),14)
		var home=zero+xy(player.home)*scale_map
		if location.has_point(home):
			home_marker(home.clamp(inner.position,inner.end),inset)
	for drop in state.loot:
		if drop.room==player.room and inner.has_point(zero+xy(drop.at)*scale_map): draw_circle(zero+xy(drop.at)*scale_map,1.3 if inset else 2,MINT if drop.xp else GOLD)
	for u in state.units:
		if u.room!=player.room: continue
		var pos=zero+xy(u.at)*scale_map
		if not location.has_point(pos): continue
		var color=flag_color(u.flag) if u.sprite<6 or u.flag==player.flag else RED
		if u.id!=player.id: draw_circle(pos,4 if u.sprite<6 else (1.8 if inset else 2.6),color)
	var me=(zero+here()*scale_map).clamp(inner.position,inner.end)
	draw_circle(me,4,INK)
	draw_circle(me,2.7 if inset else 4,Color.WHITE)
