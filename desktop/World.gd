extends "res://Canvas.gd"

var fog_key := ""
var fog_texture: ImageTexture
var previous_positions := {}
var received_at = 0.0
var aim_mouse := false
var panel_mouse := false
var tower_lids = {}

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

func update_fog():
	if player.room<=0 or player.explored==fog_key:
		return
	fog_key = player.explored
	var bits = Marshalls.base64_to_raw(fog_key)
	var image = Image.create(68,47,false,Image.FORMAT_RGBA8)
	image.fill(Color("#080611"))
	for n in 68*47:
		if bits[n>>3] & (1<<(n%8)):
			image.set_pixel(n%68,n/68,Color.TRANSPARENT)
	if fog_texture:
		fog_texture.update(image)
	else:
		fog_texture = ImageTexture.create_from_image(image)

func fog(area):
	if fog_texture:
		draw_texture_rect(fog_texture,area,false)

func region(pos):
	return int(pos.x>0)+2*int(pos.y>0)

func draw_flag(pos,owner):
	draw_line(pos,pos+Vector2.UP*58,GOLD,3)
	var flutter = sin(clock*4)*4
	var pts = PackedVector2Array([pos+Vector2(0,-58),pos+Vector2(42,-54+flutter),pos+Vector2(31,-44+flutter),pos+Vector2(42,-31+flutter),pos+Vector2(0,-36)])
	draw_colored_polygon(pts,flag_color(owner))

func chest(pos,frame):
	draw_texture_rect_region(CHESTS,Rect2(pos-Vector2(48,60),Vector2(96,96)),Rect2(96*int(frame),0,96,96))

func terrain():
	if player.room<0:
		draw_texture(CAVE,Vector2(-450,-350))
		draw_flag(Vector2(-45,167),player.flag)
		chest(Vector2(16,150),chest_frame)
		caption("Полигон",Vector2(-255,72),GOLD,20)
		caption("Общий мир" if player.level>=3 else "Мир · ур. 3",Vector2(255,72),GOLD,20)
		caption("Торговец",Vector2(0,-169),GOLD)
		caption("Личный сундук",Vector2(0,193),GOLD)
		return
	if player.room>0:
		draw_texture(FARM,Vector2(-1440,-1040))
		caption("На базу",Vector2(0,910),GOLD)
		return
	var origin = (here()/960).floor()
	for j in range(-1,2):
		for i in range(-1,2):
			var corner = (origin+Vector2(i,j))*960
			draw_texture(LAND[region(corner+Vector2(480,480))],corner)
	var danger = clampf(1.0-here().length()/2600,0,1)
	draw_rect(Rect2(here()-MID,2*MID),Color(0.65,0.06,0.10,danger*0.22))
	for rock in state.rocks:
		var pos = xy(rock)
		var col = [0,4,2,3][region(pos)]
		draw_texture_rect_region(PROPS,Rect2(pos-Vector2(64,104),Vector2(128,128)),Rect2(col*128,0,128,128))
	for base in state.bases:
		var pos = xy(base.at)
		draw_texture(GATE,pos-Vector2(120,120))
		draw_flag(pos+Vector2(0,-65),base.flag)
		caption("Убежище" if base.flag==player.flag else "Чужая база",pos+Vector2(0,68))
	for t in state.towers:
		draw_tower(t)
	if state.encounter and state.encounter.at:
		var pos = xy(state.encounter.at)
		draw_circle(pos,70,Color("#ce7cff33"))
		draw_circle(pos,70,Color("#edbbff"),false,2)
		draw_texture_rect_region(PROPS,Rect2(pos-Vector2(64,104),Vector2(128,128)),Rect2(384,0,128,128))
		caption(state.encounter.name,pos+Vector2(0,48),GOLD)

func draw_tower(t):
	var pos = xy(t.at)
	var color = flag_color(t.owner)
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
	draw_flag(pos+Vector2(0,-98),t.owner)
	caption("№%d · %s · %d" % [t.number,t.name,t.building],pos+Vector2(0,-164),color)
	chest(pos,tower_lids.get(t.number,0))
	caption("%d монет · %d с" % [t.stock,t.left],pos+Vector2(0,-45),GOLD)
	var label="Захват %d%% · %d с" % [t.progress,t.need]
	if t.guards: label="Стража %d · %d" % [t.guardLevel,t.guards]
	elif t.contested: label="Захват оспорен"
	elif t.owner==player.flag: label="Ваша башня"
	caption(label,pos+Vector2(0,73),color)
	bar(Rect2(pos+Vector2(-62,80),Vector2(124,5)),t.progress/100.0,color)

func draw_unit(u):
	var pos = xy(u.at)
	if previous_positions.has(u.id):
		pos = previous_positions[u.id].lerp(pos,clampf((clock-received_at)/0.05,0,1))
	var friendly = u.sprite<6 or u.flag>=0
	var color = flag_color(u.flag) if friendly else RED
	var flying = int(u.sprite) in [7,9,16]
	var phase = int(clock*9+u.id)%4
	var frame = [0,1,0,2][phase] if u.moving and not flying else 0
	var lift = 9+sin(clock*6)*4 if flying else (3 if frame else 0)
	draw_circle(pos,18,Color("#100b1888"))
	if u.id==player.id or u.id==player.target or u.shield:
		draw_circle(pos,31 if u.shield else 22,MINT if u.shield else color,false,2)
	var kind = int(u.sprite)
	var factor = 3 if kind<6 or kind==14 else 2.45
	var tint = Color(2,1.3,1.2) if u.hit else (Color("#89dafa") if u.cold else Color.WHITE)
	var body = pos+Vector2(0,8-lift)
	if kind>=6 and frame:
		body.x += 2 if frame==1 else -2
	actor(kind,u.facing,frame,body,factor,tint)
	var hovered = (pos+Vector2.UP*17).distance_to(point-view_offset())<27
	if friendly or hovered or u.hp<u.max:
		bar(Rect2(pos+Vector2(-24,-62),Vector2(48,5)),u.hp/u.max,color)
	if kind<6 or hovered:
		caption(u.name if kind<6 else db.moonSpecies[kind-6]+" · "+str(int(u.hp)),pos+Vector2(0,-69),color,14)
	if u.wind:
		caption("!",pos+Vector2(0,-84),RED,22)
	if u.id==player.id and clock-upgraded_at<1.3:
		for i in range(-1,2):
			caption("↑",pos+Vector2(i*34,-32-(clock-upgraded_at)*68),Color.YELLOW,29)

func draw_world():
	draw_rect(Rect2(Vector2.ZERO,MID*2),Color("#0c0914"))
	draw_set_transform(view_offset(),0,Vector2.ONE*camera_zoom())
	terrain()
	for d in state.loot:
		if d.room!=player.room: continue
		var pos = xy(d.at)
		if d.gear:
			paint_box(Rect2(pos-Vector2(17,17),Vector2(34,34)),INK,Color(db.tierColors[d.gear.rarity]))
			icon(d.gear,pos,32)
		elif d.xp:
			pos += Vector2(12,-7+sin(clock*5)*3)
			draw_circle(pos,11,Color("#5effc844"))
			draw_circle(pos,6,MINT)
			draw_circle(pos,3,Color.WHITE)
		else:
			draw_circle(pos,8,GOLD)
	for fx in state.fx:
		if fx.room!=player.room: continue
		var color = Color("#bcf25b") if fx.type==8 else (RED if fx.type==9 else GOLD)
		draw_circle(xy(fx.at),fx.size,Color(color,0.18))
		draw_circle(xy(fx.at),fx.size,color,false,2)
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
		var color = RED if shot.color==7 else (Color("#de94ff") if shot.color==8 else GOLD)
		draw_circle(xy(shot.at),11,Color(color,0.32))
		draw_circle(xy(shot.at),5,color)
		draw_circle(xy(shot.at),2,Color.WHITE)
	if player.room>0:
		fog(Rect2(-1360,-930,2720,1880))
	elif player.room==0:
		var radius = state.sight
		draw_circle(here(),radius+580,Color("#090612"),false,1160)
		for j in 12:
			draw_circle(here(),radius-j*6,Color(0.04,0.02,0.09,0.75-j*0.06),false,6)
	if manual() and player.room>=0:
		draw_circle(camera_position()+ground_aim(),12,GOLD,false,2)
	draw_set_transform(Vector2.ZERO)

func map_view(area: Rect2):
	paint_box(area)
	var center = area.get_center()
	var farm = player.room>0
	var ratio = (area.size.x-20)/(2720 if farm else state.edge*2)
	if farm:
		var location = Rect2(center-Vector2(1360,930)*ratio,Vector2(2720,1880)*ratio)
		draw_rect(location,Color("#436453"))
		fog(location)
		caption("⌂",center+Vector2(0,850*ratio),GOLD,20)
	else:
		if player.room==0:
			draw_circle(center+here()*ratio,state.sight*ratio,Color("#31504a"))
		elif player.room<0:
			draw_circle(center+xy(player.home)*ratio,365*ratio,Color("#31504a"))
		for t in state.towers:
			if t.owner==player.flag:
				draw_circle(center+xy(t.at)*ratio,780*ratio,Color("#24443e"))
		for t in state.towers:
			var marker = center+xy(t.at)*ratio
			if t.underAttack: draw_circle(marker,9,RED)
			draw_rect(Rect2(marker-Vector2(4,4),Vector2(8,8)),flag_color(t.owner))
		if state.encounter and state.encounter.at:
			draw_circle(center+xy(state.encounter.at)*ratio,5,Color("#cf80ff"))
		caption("⌂",center+xy(player.home)*ratio+Vector2(0,4),GOLD,21)
	for u in state.units:
		if u.room!=(player.room if farm else 0): continue
		var color = flag_color(u.flag) if u.sprite<6 else RED
		draw_circle(center+xy(u.at)*ratio,3 if u.sprite<6 else 1.7,color)
	if player.room>=0:
		draw_circle(center+here()*ratio,4,Color.WHITE)
