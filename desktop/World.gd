extends "res://Canvas.gd"

const EVENTS=preload("res://assets/events.png")
const FX_COLORS=["ffd982","ff793f","b9f272","ff6257","72cbff","bb89ff","63d6ff","fff5bc","b4fa52","ff5146"]
const HERO_COLORS=["6ef1d4","ff8349","ffe798","c480fa","7edafa","b0a8ff"]
const NIGHT=Color("#090612")
var light=radial_texture()
var scenery=JSON.parse_string(FileAccess.get_file_as_string("res://assets/scenery.json"))
var chart_bits=PackedByteArray()
var map_props=[]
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
	if key==fog_key: return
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
	if farm:
		for prop in scenery[4]:
			if charted(xy(prop)): map_props.append([xy(prop),prop[2]])
	else:
		for y in range(-5,5):
			for x in range(-5,5):
				var corner=Vector2(x,y)*960
				var center=corner+Vector2(480,480)
				var mirror=hash(Vector2i(corner))&1
				for prop in scenery[region(center)]:
					var pos=center+Vector2(-prop[0] if mirror else prop[0],prop[1])
					if charted(pos): map_props.append([pos,prop[2]])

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

# Draw clipped ground tiles for both the camera and the map. Trees are separate
# so a tile boundary or the edge of a fog cell cannot amputate their crowns.
func draw_land(area: Rect2, origin: Vector2, factor: float):
	var first=((area.position-origin)/960/factor).floor()
	var last=((area.end-origin)/960/factor).ceil()
	for j in range(first.y,last.y):
		for i in range(first.x,last.x):
			var corner=Vector2(i,j)*960
			var tile=LAND[region(corner+Vector2(480,480))]
			var start=origin+corner*factor
			var dest=area.intersection(Rect2(start,Vector2.ONE*960*factor))
			if not dest.has_area(): continue
			var source=Rect2((dest.position-start)/factor,dest.size/factor)
			if hash(Vector2i(corner))&1:
				source.position.x=960-source.end.x
				dest.size.x=-dest.size.x
			draw_texture_rect_region(tile,dest,source)

func draw_props(area: Rect2):
	for prop in map_props:
		var pos=prop[0]
		if not area.has_point(pos): continue
		var col=PROP_NAMES.find(prop[1])
		if col<0: continue
		var variant=posmod(hash(Vector2i(pos)),6)
		var scale_prop=0.85 if player.room>0 else 0.68
		var dest=Rect2(pos-Vector2(64,104)*scale_prop,Vector2(128,128)*scale_prop)
		draw_texture_rect_region(PROPS,dest,Rect2(col*128,variant*128,128,128))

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
		chest(Vector2(54,-125),4 if sheet=="shop" else 0)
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
		caption("Торговец",Vector2(0,-189),GOLD)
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
		caption("Убежище" if base.flag==player.flag else "Чужая база",pos+Vector2(0,68))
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

func draw_tower(t,visible_now=true):
	var pos = xy(t.at)
	var color = flag_color(t.owner) if visible_now else MUTED
	draw_circle(pos,144,Color(color,0.12))
	draw_circle(pos,144,color,false,2)
	paint_box(Rect2(pos-Vector2(68,88),Vector2(136,132)),INK,color)
	for y in range(6):
		for x in range(5):
			if y<2 or x==0 or x==4:
				draw_rect(Rect2(pos+Vector2(26*x-64,21*y-86),Vector2(24,19)),Color("#584359"))
	for x in range(-2,3):
		var corner=pos+Vector2(x*28-10,-102)
		draw_rect(Rect2(corner,Vector2(20,19)),Color("#785969"))
		draw_rect(Rect2(corner,Vector2(20,5)),color)
		if x%2:
			draw_rect(Rect2(corner+Vector2(5,32),Vector2(10,20)),INK)
			draw_rect(Rect2(corner+Vector2(8,35),Vector2(4,14)),GOLD)
	for side in [-1,1]:
		var anchor=pos+Vector2(side*51,-12)
		draw_rect(Rect2(anchor-Vector2(8,29),Vector2(16,58)),color)
		draw_line(anchor-Vector2(0,17),anchor+Vector2(0,14),PAPER,4)
		draw_line(anchor-Vector2(6,8),anchor+Vector2(6,-8),PAPER,4)
	if visible_now:
		draw_flag(pos+Vector2(0,-98),t.owner)
		chest(pos,tower_lids.get(t.number,0))
	else:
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

func weapon_at(u,body,face,age):
	var kind=int(u.sprite)
	var weapon=int(u.get("weapon",1))
	var heavy=weapon==2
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
	var accent=Color(HERO_COLORS[kind])
	if u.get("weaponTier",0)>0: accent=Color(db.tierColors[u.weaponTier])
	if not weapon:
		if attacking:
			var fist=palm+Vector2.from_angle(aim)*pulse*24
			draw_line(palm,fist,Color("#543837"),8)
			draw_rect(Rect2(fist-Vector2(5,5),Vector2(10,10)),Color("#ffd19e"))
			draw_arc(origin,24+pulse*19,aim-.45,aim+.45,12,Color(PAPER,pulse),2)
		return
	if melee:
		if attacking:
			var sweep=smoothstep(0.0,0.81,progress)
			angle=aim+side*lerpf(-1.3,1.3,sweep)
			var radius=66 if heavy else (43 if kind==3 else 56)
			draw_arc(origin,radius,angle-side*1.25,angle,24,Color(accent,pulse*.6),6)
			draw_arc(origin,radius+4,angle-side*.84,angle,16,Color(PAPER,pulse),2)
			palm=origin+Vector2.from_angle(angle)*17
		else:
			angle=-1.05 if side>0 else -2.09
	elif kind!=0:
		angle=aim if attacking else (-1.35 if side>0 else -1.79)
		palm-=Vector2.from_angle(aim)*pulse*5
	if not attacking and face in [0,2]:
		palm=origin+Vector2(21*side,5)
		if kind==0: angle=0 if side>0 else PI
	if kind==3 and not heavy:
		var second=origin-Vector2.from_angle(aim+PI/2)*side*13
		var point_at=second+Vector2.from_angle(aim+side*(.4-pulse))*21
		draw_line(second,point_at,INK,7)
		draw_line(second,point_at,Color("#d3e2fe"),4)
		draw_circle(second,4,GOLD)
	draw_set_transform(view_offset()+palm*camera_zoom(),angle,Vector2.ONE*camera_zoom())
	var wood=Color("#b66c43")
	var metal=Color("#e2ecff")
	var length=40 if heavy else 30
	if kind==0:
		var half=24 if heavy else 18
		var bow=PackedVector2Array([Vector2(-6,-half),Vector2(3,-half*.55),Vector2(5,0),Vector2(3,half*.55),Vector2(-6,half)])
		draw_polyline(bow,INK,6)
		draw_polyline(bow,GOLD if heavy else wood,3)
		var pull=-7-pulse*9
		draw_polyline(PackedVector2Array([bow[0],Vector2(pull,0),bow[-1]]),PAPER,1)
		draw_line(Vector2(pull,0),Vector2(13,0),accent,2)
		draw_rect(Rect2(10,-2,5,5),metal)
	elif kind in [1,4]:
		draw_line(Vector2(-16,0),Vector2(length,0),INK,7)
		draw_line(Vector2(-16,0),Vector2(length,0),wood,4)
		var gem=Vector2(length,0)
		glow(gem,22+16*pulse,accent,.65)
		draw_arc(gem,9,0.55,TAU-.55,9,GOLD,3)
		draw_colored_polygon(PackedVector2Array([gem+Vector2(-6,0),gem+Vector2(0,6),gem+Vector2(10,0),gem+Vector2(0,-6)]),accent)
		draw_circle(gem,3,Color.WHITE)
	elif kind==5:
		draw_line(Vector2(-8,0),Vector2(length,0),wood,6)
		draw_rect(Rect2(length-9,-14,17,28),INK)
		draw_rect(Rect2(length-7,-12,13,24),metal)
		draw_rect(Rect2(length-7,-7,13,14),Color("#584863"))
		draw_rect(Rect2(length-5,-3,8,6),accent)
	else:
		if kind==3 and not heavy: length=22
		var width=6 if heavy else 4
		draw_line(Vector2(-7,0),Vector2(8,0),wood,5)
		draw_colored_polygon(PackedVector2Array([Vector2(5,-width),Vector2(length-6,-width),Vector2(length,0),Vector2(length-6,width),Vector2(5,width)]),metal)
		draw_line(Vector2(5,1),Vector2(length-3,1),Color("#778ab0"),3)
		draw_line(Vector2(5,-9),Vector2(5,9),GOLD,3)
		draw_line(Vector2(9,-2),Vector2(length-7,-2),accent,2)
		if heavy and kind==3: draw_line(Vector2(-24,0),Vector2(0,0),wood,5)
	draw_rect(Rect2(-4,-4,8,8),Color("#e7ad81"))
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
	var flying = int(u.sprite) in [7,9,16]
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
	if kind<6 and face==2: weapon_at(u,body,face,age)
	actor(kind,face,frame,body,factor,tint)
	if kind<6 and face!=2: weapon_at(u,body,face,age)
	var hovered = (pos+Vector2.UP*17).distance_to((point-view_offset())/camera_zoom())<27
	if friendly or hovered or u.hp<u.max:
		bar(Rect2(pos+Vector2(-24,-62),Vector2(48,5)),u.hp/u.max,color)
	if kind<6 or hovered:
		caption(SIGNS[int(u.flag)]+" "+u.name if kind<6 else db.moonSpecies[kind-6]+" · "+str(int(u.hp)),pos+Vector2(0,-69),color,14)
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
			paint_box(Rect2(pos-Vector2(17,17),Vector2(34,34)),INK,color)
			draw_rect(Rect2(pos-Vector2(16,16),Vector2(32,32)),color,false,2)
			icon(d.gear,pos,30)
		elif d.xp:
			draw_colored_polygon(PackedVector2Array([pos+Vector2.UP*8,pos+Vector2.RIGHT*5,pos+Vector2.DOWN*8,pos+Vector2.LEFT*5]),MINT)
			draw_line(pos+Vector2(-1,-4),pos+Vector2(-1,2),PAPER,2)
		else: draw_circle(pos,7,GOLD)
		if d.left<=5: caption("%d"%d.left,pos+Vector2.UP*24,RED)
		if (point-view_offset()).distance_to(pos)<19:
			loot_label=item_name(d.gear) if d.gear else ("Опыт +%d"%d.xp if d.xp else "%d зол. · %d руды"%[d.gold,d.ore])
			label_at=pos+Vector2.UP*42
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
		if int(u.sprite) in [10,15]:
			draw_line(xy(u.at),target,RED,3)
		else:
			var radius = {12:86,11:100,14:115,8:68}.get(int(u.sprite),50)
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
		if prop[1] in ["fir","willow"]:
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
