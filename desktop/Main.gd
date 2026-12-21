extends "res://Panels.gd"

var nickname = LineEdit.new()
var endpoint = LineEdit.new()
var settings = ConfigFile.new()
var walk_time := 0.0
var last_motion = Vector2.ZERO
var press_origin := Vector2.ZERO
var clicked := []
var speakers := []
var sounds := {}
var voice = AudioStreamPlayer.new()
var active_round := -1
var voice_left := 0.0
var result_index := 0
var music = AudioStreamPlayer.new()
var ambience = AudioStreamPlayer.new()
const TRACK = preload("res://assets/nocturne.ogg")
const CAVE_SOUND = preload("res://assets/embers.ogg")
const FOREST_SOUND = preload("res://assets/night.ogg")

func volume(group):
	return linear_to_db(maxf(0.00001,preferences[group]/100.0))

func mix_audio():
	music.volume_db=volume("music")-7
	ambience.volume_db=volume("ambient")-10
	voice.volume_db=volume("fight")-2
	for source in speakers:
		if source.playing: source.volume_db=volume(source.get_meta("group"))

func set_ambience():
	var stream=CAVE_SOUND if player.room<0 else FOREST_SOUND
	if stream!=ambience.stream or not ambience.playing:
		ambience.stream=stream
		ambience.play()
	if not music.playing: music.play()


func _ready():
	add_child(lava)
	texture_filter = CanvasItem.TEXTURE_FILTER_NEAREST
	Engine.max_fps = 120
	get_window().min_size = Vector2i(960,600)
	settings.load("user://settings.cfg")
	for k in bindings:
		bindings[k]=settings.get_value("keys",k,bindings[k])
	for k in preferences:
		preferences[k]=clampi(settings.get_value("audio",k,preferences[k]),0,100)
	map_left=settings.get_value("play","sidebar_left",false)
	panel_mouse=settings.get_value("play","panel_mouse",false)
	aim_mouse=settings.get_value("play","aim_mouse",false)
	AudioServer.set_bus_mute(0,settings.get_value("play","muted",false))
	hero=settings.get_value("play","hero",0)
	setup_edit(nickname,Vector2(83,435),Vector2(480,48),"Имя героя","Странник",14)
	setup_edit(endpoint,Vector2(83,656),Vector2(300,45),"IPv4 сервера и порт","",32)
	net.snapshot.connect(receive)
	net.failed.connect(disconnected)
	voice.stream=preload("res://assets/voices.mp3")
	add_child(music)
	add_child(ambience)
	music.stream=TRACK
	mix_audio()
	add_child(voice)
	for i in 12:
		var sound=AudioStreamPlayer.new()
		add_child(sound)
		speakers.append(sound)
	for arg in OS.get_cmdline_user_args():
		if arg.begins_with("--connect="):
			endpoint.text=arg.trim_prefix("--connect=")
		if arg=="--solo": begin(true,false)

func setup_edit(edit,pos,extent,placeholder,initial,limit):
	add_child(edit)
	edit.position=pos
	edit.size=extent
	edit.placeholder_text=placeholder
	edit.text=settings.get_value("play",placeholder,initial)
	edit.max_length=limit
	edit.add_theme_font_size_override("font_size",19)
	edit.add_theme_color_override("font_color",PAPER)
	edit.add_theme_color_override("font_placeholder_color",MUTED)
	var style=StyleBoxFlat.new()
	style.bg_color=Color("#191320")
	style.border_color=BORDER
	style.set_border_width_all(1)
	style.content_margin_left=15
	edit.add_theme_stylebox_override("normal",style)

func save_settings():
	for k in preferences: settings.set_value("audio",k,preferences[k])
	for k in bindings: settings.set_value("keys",k,bindings[k])
	settings.set_value("play","hero",hero)
	settings.set_value("play","aim_mouse",aim_mouse)
	settings.set_value("play","sidebar_left",map_left)
	settings.set_value("play","panel_mouse",panel_mouse)
	settings.set_value("play","muted",AudioServer.is_bus_mute(0))
	for field in [nickname,endpoint]:
		settings.set_value("play",field.placeholder_text,field.text)
	settings.save("user://settings.cfg")

func begin(solo,local,developer:=false):
	save_settings()
	sheet=""
	get_viewport().gui_release_focus()
	net.begin(nickname.text,hero,"" if local else endpoint.text.strip_edges(),solo,developer)

func stop_audio():
	music.stop()
	ambience.stop()
	voice.stop()
	for source in speakers: source.stop()

func disconnected(reason):
	stop_audio()
	waiting_key=""
	targets.clear()
	active_round=-1
	state={}
	player={}
	sheet=""
	drag={}
	clicked=[]
	if reason!="": toast(reason)

func _exit_tree():
	stop_audio()
	net.stop()

func tone(freq,end,length=0.16,group="fight"):
	if AudioServer.is_bus_mute(0): return
	var key=Vector3(freq,end,length)
	if not sounds.has(key):
		var wave = AudioStreamWAV.new()
		wave.format = AudioStreamWAV.FORMAT_16_BITS
		wave.mix_rate=22050
		var samples = PackedByteArray()
		var count=int(length*wave.mix_rate)
		samples.resize(count*2)
		for j in count:
			var u=float(j)/count
			var phase=TAU*length*u*(freq+(end-freq)*u*0.5)
			samples.encode_s16(j*2,int(3800*(1-u)*(sin(phase)+sin(phase*2.01)*0.27)))
		wave.data=samples
		sounds[key]=wave
	for source in speakers:
		if not source.playing:
			source.set_meta("group",group)
			source.volume_db=volume(group)
			source.stream=sounds[key]
			source.play()
			break

func say(index):
	voice.play(index*1.5)
	voice_left=1.46

const CALLS=[[246,100,430,0.12],[1650,2750,1320,0.09],[360,110,210,0.17],
	[520,830,360,0.56],[885,185,76,0.18],[98,45,126,0.36],[165,418,89,0.19],
	[72,245,162,0.15],[52,106,38,0.51],[380,710,956,0.31],[1203,530,1550,0.10]]

func mob_sound(sprite,attack):
	var c=CALLS[int(sprite)-6]
	if attack:
		tone(c[0],c[1],c[3])
		tone(c[1],c[2],c[3]*1.3)
	else:
		tone(c[0],c[2],c[3]*0.55,"ambient")

func receive(data):
	var old=player
	var previous=state
	state=data
	player=data.get("self",{})
	if data.msg!="" and previous.get("msg","")!=data.msg: toast(data.msg)
	if not player:
		if old:
			stop_audio()
			targets.clear()
			clicked=[]
			drag={}
			waiting_key=""
		sheet=""
		active_round=-1
		return
	var reset=active_round!=int(data.round) or old.get("room")!=player.room
	if sheet=="shop" and (player.room>=0 or near([0,-118])>=95): sheet=""
	if data.get("hold",0)>0 and previous.get("hold",0)==0:
		tone(660,155,1.2)
	if reset:
		if active_round!=int(data.round):
			map_zoom=1
			dev_class=int(player.hero)
			dev_slot=0
			dev_tier=0
			dev_level=0
		result_index=0
		tower_lids.clear()
		kick_time=0
		camera_kick=Vector2.ZERO
		set_ambience()
	if reset or not player.hp or data.phase==5:
		targets.clear()
		sheet=""
		selected=0
		drag={}
		waiting_key=""
		active_round=int(data.round)
	if player.hp and data.phase==2 and player.vault and not old.get("vault",false):
		sheet="bag"
		category=0
		selected=0
	if not player.vault and old.get("vault",false):
		drag={}
		selected=0
	if player.note!="" and player.notice!=old.get("notice",0): toast(player.note)
	previous_positions.clear()
	received_at=clock
	if not reset:
		var attacked=[]
		for t in previous.towers:
			if t.underAttack: attacked.append(t.number)
		for t in state.towers:
			if t.underAttack and t.owner==player.flag and not t.number in attacked:
				tone(590,180,0.65)
		if state.encounter and not previous.encounter: tone(450,900,0.5)
		var hits={}
		var winds={}
		for u in previous.units:
			previous_positions[u.id]=xy(u.at)
			winds[u.id]=u.wind!=null
			hits[u.id]=u.hit
		var arrivals=0
		for u in state.units:
			if u.room!=player.room: continue
			if u.hit and not hits.get(u.id,false): tone(160,60,0.1)
			if u.sprite>=6:
				if u.wind and not winds.get(u.id,false): mob_sound(u.sprite,true)
				elif not winds.has(u.id) and arrivals<2:
					mob_sound(u.sprite,false)
					arrivals+=1
		var seen={}
		for fx in previous.fx: seen[fx.id]=true
		for fx in state.fx:
			if fx.room==player.room and not seen.has(fx.id) and fx.type>=10:
				tone(270+fx.type*14,760+(fx.type-10)*105,0.32)
		if player.cast>old.cast: say(int(player.hero)*2)
		elif player.dash>old.dash: say(int(player.hero)*2+1)
		if player.level>old.level:
			upgraded_at=clock
			tone(523,1046,0.64)
			tone(659,1318,0.64)
		elif player.xp>old.xp: tone(714,980,0.10)
		if player.hp<old.hp:
			kick_time=0.17
			tone(140,46)
		if player.vault and not old.vault: tone(265,690,0.3)
		if player.held!=old.held: tone(350,800,0.5)
	update_fog()

func _process(delta):
	position=(get_viewport_rect().size-MID*2)*0.5
	clock+=delta
	if voice_left>0:
		voice_left-=delta
		if voice_left<=0: voice.stop()
	net.poll()
	point=get_local_mouse_position()
	nickname.visible=state.is_empty() and not net.status and not sheet
	endpoint.visible=nickname.visible
	if player and state.phase==2:
		animate_lids(delta)
		kick_time=maxf(kick_time-delta,0)
		camera_kick=Vector2(sin(clock*89),cos(clock*113))*kick_time*preferences.shake*0.48
		walk_time-=delta
		var motion=movement()
		if walk_time<=0 or motion!=last_motion:
			walk()
	update_lava()
	queue_redraw()

func held(id,arrow):
	var code=bindings[id]
	return Input.is_key_pressed(arrow) or (Input.is_mouse_button_pressed(-code) if code<0 else Input.is_physical_key_pressed(code))

func movement():
	if not get_window().has_focus() or waiting_key!="": return Vector2.ZERO
	return Vector2(int(held("right",KEY_RIGHT))-int(held("left",KEY_LEFT)),
		int(held("down",KEY_DOWN))-int(held("up",KEY_UP)))

func walk():
	if not player or not player.hp: return
	last_motion=movement()
	walk_time=0.05
	var aim=ground_aim() if manual() else Vector2.ZERO
	net.send("walk",{"x":last_motion.x,"y":last_motion.y,"rule":int(manual()),"slot":int(aim.x),"level":int(aim.y)})

func nearby():
	if player.room<0:
		if near([-255,0])<105: return ["door","На полигон"]
		if near([255,0])<105: return ["door","В общий мир"]
		if near([16,150])<95: return ["closeVault","Закрыть сундук"] if player.vault else ["vault","Личный сундук"]
		if near([0,-118])<95: return ["shop","Торговец"]
		return []
	if near([0,850] if player.room>0 else player.home)<105: return ["door","На базу"]
	var t = own_tower()
	if t and t.stock and near(t.at)<=62: return ["chest","Забрать монеты"]
	if not player.room and state.encounter and state.encounter.at and not state.encounter.used and near(state.encounter.at)<=100:
		return ["event",["Защитить","Закрыть","Забрать","Реликвия","Амулет · 30 зол."][state.encounter.kind]]
	var best=95.01
	var result=[]
	for d in state.loot:
		if d.room==player.room and not d.xp and near(d.at)<best:
			best=near(d.at)
			result=["take",item_name(d.gear) if d.gear else "Ресурсы",d.id]
	if result: return result
	if t: return ["tower","Улучшения"]
	return []

func open_sheet(id):
	if player and player.vault and sheet=="bag": net.action("closeVault")
	sheet="" if sheet==id else id
	waiting_key=""
	category=0
	selected=0
	drag={}
	if player:
		branch=int(player.active)
		walk()

func use_key(id):
	if id=="options":
		open_sheet(id)
		return
	if not player or not player.hp or state.phase!=2: return
	match id:
		"tree","map","bag": open_sheet(id)
		"cast","dash":
			walk()
			net.action(id)
		"aim":
			if sheet: panel_mouse=not panel_mouse
			else: aim_mouse=not aim_mouse
			save_settings()
			walk()
		"interact":
			var obj=nearby()
			if not obj:
				toast("Подойдите к двери, торговцу или сундуку" if player.room<0 else "Нет объектов рядом")
				return
			if obj[0] in ["tower","shop"]: open_sheet(obj[0])
			else: net.action(obj[0],int(obj[2]) if obj.size()>2 else 0)
		"item1","item2":
			var item=at_slot(-3 if id=="item1" else -4)
			if not item and id=="item1":
				for i in player.bag:
					if i.slot==9 and i.place>=0:
						item=i
						break
			if item: net.action("drink" if item.slot==9 else "equip",item.id)
			else: toast("Ячейка пуста")
		"focus":
			if manual(): toast("Выбор цели доступен при автонаведении")
			elif player.room==0: choose_target(true)

func choose_target(key):
	var pos=here() if key else point-view_offset()+Vector2(0,20)
	var distance=state.sight if key else 40
	var target=0
	for u in state.units:
		if u.id==player.id or u.room!=0 or u.sprite>=6 or near(u.at)>state.sight: continue
		var d=xy(u.at).distance_to(pos)
		if d<distance:
			distance=d
			target=u.id
	net.action("focus",0 if key and player.target else target)

func fullscreen():
	var full=get_window().mode==Window.MODE_FULLSCREEN
	get_window().mode=Window.MODE_WINDOWED if full else Window.MODE_FULLSCREEN

func handle(action):
	if not action: return
	var arg=action[1] if action.size()>1 else ""
	match action[0]:
		"hero": hero=arg
		"host": begin(false,true)
		"solo": begin(true,true)
		"developer": begin(true,true,true)
		"map_side":
			map_left=not map_left
			save_settings()
		"dev_class": dev_class=posmod(dev_class+arg,db.names.size())
		"dev_slot": dev_slot=arg
		"dev_tier": dev_tier=arg
		"dev_level": dev_level=0 if arg==0 else clampi(item_level()+arg,1,100)
		"dev_give":
			if state.get("developer",false):
				net.action("devItem",dev_slot,dev_tier,{"hero":dev_class,"level":item_level()})
		"join":
			if endpoint.text.strip_edges()=="": toast("Введите адрес сервера")
			else: begin(false,false)
		"start": net.start_match()
		"rematch": net.send("rematch")
		"back": net.send("back")
		"score": result_index=arg
		"options_tab":
			waiting_key=""
			option_tab=arg
		"defaults":
			bindings=DEFAULT_KEYS.duplicate()
			waiting_key=""
			save_settings()
		"main_aim":
			aim_mouse=not aim_mouse
			save_settings()
		"adjust":
			preferences[arg]=clampi(preferences[arg]+action[2],0,100)
			mix_audio()
			save_settings()
		"exit_match":
			net.send("leave")
			net.stop()
			disconnected("")
		"quit": get_tree().quit()
		"panel": open_sheet(arg)
		"key": use_key(arg)
		"filter":
			category=arg
			selected=0
		"branch": branch=arg
		"cmd":
			if arg=="retrieve": category=0
			net.action(arg,action[2] if action.size()>2 else 0,action[3] if action.size()>3 else 0)
		"bind": waiting_key=arg
		"sound":
			AudioServer.set_bus_mute(0,not AudioServer.is_bus_mute(0))
			save_settings()
		"panel_aim":
			panel_mouse=not panel_mouse
			save_settings()
		"fullscreen": fullscreen()

func place_item(item):
	for box in targets:
		if not box[0].has_point(point): continue
		var dest=box[1]
		if dest[0]=="key" and dest[1] in ["item1","item2"]:
			dest=["belt",0 if dest[1]=="item1" else 1]
		match dest[0]:
			"cell":
				if dest[1]:
					if player.vault: net.action("storeAt",item.id,dest[2])
				else:
					var op={-1:"removeAt",-2:"retrieveAt"}.get(int(item.place),"move")
					if item.place==-2: category=0
					net.action(op,item.id,dest[2])
				return
			"deposit_item":
				if item.place==-1: toast("Сначала снимите предмет")
				else: net.action("store",item.id)
			"wear":
				if item.slot!=dest[1]: toast("Предмет не подходит для этой ячейки")
				elif wear_block(item): toast(wear_block(item))
				else: net.action("equip",item.id)
			"belt":
				if item.place in [-1,-2]: toast("Сначала переместите предмет в рюкзак")
				elif item.slot<6: toast("В быстрый слот можно поместить зелье или аксессуар")
				else: net.action("belt",item.id,dest[1])

func bind_key(code):
	if code in [KEY_LEFT,KEY_RIGHT,KEY_UP,KEY_DOWN,KEY_F8,KEY_F11]:
		toast("Эта клавиша занята")
		return
	var other=bindings.find_key(code)
	if other!=null: bindings[other]=bindings[waiting_key]
	bindings[waiting_key]=code
	waiting_key=""
	save_settings()

func _input(event):
	if event is InputEventKey and event.pressed and not event.echo:
		if event.keycode==KEY_F8 and state.get("developer",false) and state.phase==2 and player.hp and not waiting_key:
			open_sheet("dev")
			return
		if event.keycode==KEY_F11:
			fullscreen()
			return
		if event.keycode==KEY_ESCAPE:
			if waiting_key: waiting_key=""
			elif net.status: handle(["exit_match"])
			elif sheet or (player and state.phase==2): open_sheet("" if sheet else "options")
			else: get_viewport().gui_release_focus()
			return
		if get_viewport().gui_get_focus_owner(): return
		var code=event.physical_keycode if event.physical_keycode else event.keycode
		if waiting_key: bind_key(code)
		else:
			var id=bindings.find_key(code)
			if id!=null: use_key(id)
	if not event is InputEventMouseButton: return
	point=to_local(event.position)
	if event.pressed and event.button_index in [MOUSE_BUTTON_WHEEL_UP,MOUSE_BUTTON_WHEEL_DOWN] and player and player.room==0 and not sheet:
		var over=hit_at(point)
		if over and over[1]==["key","map"] and over[0].size.y>40:
			map_zoom=mini(4,map_zoom*2) if event.button_index==MOUSE_BUTTON_WHEEL_UP else maxi(1,map_zoom/2)
		return
	if event.button_index in [MOUSE_BUTTON_XBUTTON1,MOUSE_BUTTON_XBUTTON2] and event.pressed:
		var code=-int(event.button_index)
		if waiting_key: bind_key(code)
		else:
			var id=bindings.find_key(code)
			if id!=null: use_key(id)
		return
	if event.button_index!=MOUSE_BUTTON_LEFT: return
	var hit=hit_at(point)
	if event.pressed:
		press_origin=point
		clicked=hit
		if hit.size()>2 and hit[2]: drag=hit[2]
		if not hit and player and state.phase==2 and player.hp and not manual() and not sheet and not player.room:
			choose_target(false)
	else:
		if drag and press_origin.distance_to(point)>6 and player:
			place_item(drag)
		elif hit and clicked and hit[1]==clicked[1]:
			if drag: selected=0 if selected==drag.id else drag.id
			else: handle(hit[1])
		drag={}
		clicked=[]

func title_background():
	var view=get_viewport_rect().size
	var size=MID*2*maxf(view.x/1440,view.y/900)
	draw_texture_rect(TITLE,Rect2(Vector2(MID.x-size.x/2,-position.y),size),false)

func _draw():
	targets.clear()
	tip=""
	card=[]
	if not player:
		title_background()
		draw_rect(Rect2(54,52,538,796),Color("#100c19df"))
		if net.status:
			text_at(net.status,83,400,23,GOLD)
			button(Rect2(83,445,480,53),"Отмена",["exit_match"])
		elif state.is_empty():
			draw_menu()
		else:
			draw_lobby()
	elif state.phase==5:
		draw_results()
	else:
		draw_world()
		draw_hud()
	if sheet:
		if not player: targets.clear()
		draw_anchored(panel_offset(),panel)
	if net.status and player: caption(net.status,MID,GOLD,22)
	draw_notice()

func draw_menu():
	text_at("BloodMoon II",81,135,58,GOLD,-1,0,true)
	text_at("О Х О Т А    П О Д    Л У Н О Й",85,172,18,PAPER)
	draw_line(Vector2(84,199),Vector2(562,199),BORDER)
	for i in 6:
		var box=Rect2(83+i*81,229,75,102)
		button(box,"",["hero",i],i==hero,true,db.names[i])
		actor(i,0,[0,1,0,2][int(clock*5)%4] if i==hero else 0,box.get_center()+Vector2(0,34),3.2)
	text_at(db.names[hero],83,371,24,GOLD,-1,0,true)
	text_at(db.moonWeapons[hero],330,371,18,MUTED,230,2)
	text_at("Имя героя",83,421,16,MUTED)
	button(Rect2(83,509,480,58),"Играть с ботом",["solo"],true)
	button(Rect2(83,579,480,52),"Создать игру по локальной сети",["host"])
	button(Rect2(395,656,168,45),"Подключиться",["join"])
	button(Rect2(83,737,235,44),"Управление",["panel","options"])
	button(Rect2(328,737,235,44),"Выйти",["quit"])
	button(Rect2(308,795,255,41),"Режим разработчика",["developer"],false,true,"Игра с ботом · F8 открывает выдачу уровней и предметов")
	text_at("Версия "+ProjectSettings.get_setting("application/config/version"),83,820,14,MUTED)

func draw_lobby():
	text_at("Локальная игра",83,130,38,GOLD,-1,0,true)
	text_at("Адрес для друзей",83,182,17,MUTED)
	text_at(state.url.trim_prefix("http://"),83,218,23,MINT)
	for i in state.p.size():
		var p=state.p[i]
		var y=277+i*53
		actor(p[2],0,0,Vector2(108,y+11),2)
		text_at(p[1],143,y,19,GOLD if p[0]==state.me else PAPER,200)
		text_at(db.names[p[2]],349,y,17,MUTED,211,2)
	if state.host==state.me:
		button(Rect2(83,693,480,53),"Начать матч",["start"],true)
	else:
		text_at("Ждём начала матча…",83,725,20,MINT)
	button(Rect2(83,763,480,47),"В главное меню",["exit_match"])

func draw_health():
	paint_box(Rect2(19,18,332,83))
	text_at("%s  ·  Ур. %d"%[db.names[player.hero],player.level],32,48,17,flag_color(player.flag))
	text_at("♥ ".repeat(int(player.hearts)) if player.hearts else "Последняя жизнь",196,48,15,RED,143,2)
	bar(Rect2(33,58,304,20),player.hp/player.max,Color("#b43448"))
	caption("%d / %d"%[player.hp,player.max],Vector2(185,74),PAPER,14)
	bar(Rect2(33,84,304,6),player.xp/player.need,MINT)
	draw_belt()

func draw_hud():
	draw_anchored(-position,draw_health)
	var warning_y=830+position.y
	if player.curse: caption("Проклятие · −10% урона · %d с"%player.curse,Vector2(world_center().x,warning_y+35),RED)
	for t in state.towers:
		if t.owner==player.flag and t.underAttack:
			var center_x=world_center().x
			paint_box(Rect2(center_x-155,warning_y-25,310,38),Color("#712232"))
			caption("Захват вашей башни №%d · %d%%"%[t.number,t.progress],Vector2(center_x,warning_y),PAPER)
			warning_y-=40
	draw_anchored(Vector2(0,-position.y),draw_match_status)
	if not sheet:
		var width=sidebar_width()
		var x=19-position.x if map_left else 1440+position.x-width-19
		var y=(199 if map_left else 18)-position.y
		draw_anchored(Vector2(x,y),draw_sidebar.bind(width))
	if not player.hp:
		targets.clear()
		draw_rect(Rect2(-position,get_viewport_rect().size),Color("#0c0819b9"))
		caption("Вы выбыли" if player.outOfPlay else "Возрождение через %d с"%player.revive,MID,GOLD,34)
		caption(player.cause+"   ·   Осталось героев · %d"%state.alive,MID+Vector2(0,42))
		if player.outOfPlay: button(Rect2(560,536,320,50),"В главное меню",["exit_match"])
		return

func draw_match_status():
	var place="Убежище" if player.room<0 else ("Полигон" if player.room>0 else db.moonRegions[region(here())])
	var center=537 if sheet else 720
	caption(place+"    ·    "+clock_text(state.t/1000),Vector2(center,46),GOLD,21)
	if player.room==0:
		caption("Башни  %d / %d    ·    На максимуме  %d / %d"%[player.held,state.count,player.maxed,state.count],Vector2(center,74))
		if state.encounter:
			var e=state.encounter
			caption("%s · %s · %d с"%[e.name,db.moonRegions[e.district],e.left],Vector2(center,98),MINT)
	if state.get("hold",0)>0:
		var message_text="%s · До победы %d с"%[state.finalist,state.hold]
		paint_box(Rect2(center-177,153,354,40),Color("#702136"),GOLD)
		caption(message_text,Vector2(center,179),GOLD,16)

func draw_sidebar(width):
	var map_box=Rect2(Vector2.ZERO,map_size(width))
	map_view(map_box,true)
	targets.append([map_box,["key","map"]])
	var y=map_box.end.y+7
	button(Rect2(0,y,width*.46,33),key_name("map")+" · Карта",["key","map"])
	button(Rect2(width*.46+4,y,width*.54-44,33),"Меню",["panel","options"],false,true,"Esc · Настройки")
	button(Rect2(width-36,y,36,33),"?",["panel","help"],false,true,"Правила и управление")
	if player.hp: draw_actions(width,y+40)

func draw_belt():
	for i in 2:
		var id="item"+str(i+1)
		var item=at_slot(-3-i)
		var box=Rect2(20+i*78,118,66,66)
		var edge=Color(db.tierColors[item.rarity]) if item else BORDER
		var center=box.get_center()
		paint_box(box,Color("#201523ec"),GOLD if box.has_point(point) else edge)
		draw_rect(box.grow(-4),Color(edge,0.38),false,1)
		if item:
			icon(item,center+Vector2.DOWN*4,48)
		else:
			draw_arc(center+Vector2.DOWN*4,11,0,TAU,5,Color(BORDER,0.8),2)
		paint_box(Rect2(center.x-18,108,36,21),INK,edge)
		text_at(key_name(id),center.x-18,124,14,GOLD,36,1)
		if box.has_point(point):
			tip=item_name(item) if item else "Быстрый слот · зелье или аксессуар"
		targets.append([box,["key",id]])

func draw_actions(width,top):
	var obj=nearby()
	var rows=[]
	if obj:
		rows.append(["interact",obj[1]])
	elif player.room<0:
		rows.append(["interact","Левая дверь" if player.level<3 else "Правая дверь"])
	elif player.room>0:
		var home=Vector2(0,state.farm[2])-here()
		rows.append(["interact","→↘↓↙←↖↑↗"[(roundi(home.angle()*4/PI)+8)%8]+" На базу"])
	if player.room>=0:
		var skill=db.moonBranches[3*int(player.hero)+int(player.active)][0]
		if not worn().has(0): skill="Удар кулаком"
		rows.append(["cast",skill if not player.cast else "Навык · %d с"%player.cast])
	rows.append(["dash","Рывок" if not player.dash else "Рывок · %d с"%player.dash])
	rows.append(["tree","Навыки"+(" +%d"%player.points if player.points else "")])
	rows.append(["bag","Рюкзак"])
	rows.append(["aim","Мышь" if manual() else "Авто"])
	if player.room==0 and not manual(): rows.append(["focus","Снять цель" if player.target else "Цель PvP"])
	paint_box(Rect2(0,top,width,10+rows.size()*30),Color("#100c19df"))
	for i in rows.size():
		var id=rows[i][0]
		var y=top+5+i*30
		var area=Rect2(5,y,width-10,29)
		var highlight=(id=="interact" and obj.size()>0) or (id=="tree" and player.points>0)
		if area.has_point(point) or highlight: draw_rect(area,Color("#533342"))
		paint_box(Rect2(9,y+3,59,23),Color("#302033"))
		text_at(key_name(id),9,y+20,13,GOLD,59,1)
		text_at(rows[i][1],79,y+20,14,GOLD if highlight else PAPER,width-88)
		if id!="interact": targets.append([area,["key",id]])
	var bottom=top+17+rows.size()*30
	if obj and obj[0]=="event" and state.encounter.kind==0:
		button(Rect2(0,bottom,width,31),"Перехватить",["cmd","event",1])
		bottom+=36
	if own_tower():
		button(Rect2(0,bottom,width,31),"Башня",["panel","tower"])
		bottom+=36
	if state.get("developer",false):
		button(Rect2(0,bottom,width,31),"F8 · Разработчик",["panel","dev"])

func draw_results():
	title_background()
	paint_box(Rect2(127,68,1186,764))
	var title={"towers":"Все башни улучшены","survival":"Последний выживший","draw":"Ничья"}
	text_at(title.get(state.result,"Матч завершён"),160,132,30,GOLD,1120,1,true)
	for i in state.scores.size():
		var p=state.scores[i]
		var y=160+68*i
		button(Rect2(164,y,620,62),"",["score",i],i==result_index)
		actor(p.hero,0,0,Vector2(200,y+51),2.2)
		text_at(p.name+("  ·  Победа" if p.id==state.winner else ""),237,y+26,18,flag_color(p.flag),295)
		text_at("%s · Ур. %d"%[db.names[p.hero],p.level],237,y+48,15,PAPER)
		text_at("Выбыл · "+(p.cause if p.cause else "Выход") if p.outOfPlay else "Сердца · %d"%p.hearts,515,y+26,15,RED,254,2)
		text_at("Башни %d · PvP %d · События %d"%[p.captures,p.frags,p.events],510,y+48,15,PAPER,259,2)
	var score=state.scores[result_index]
	paint_box(Rect2(806,160,470,538))
	text_at(score.name,831,202,23,flag_color(score.flag),420,1,true)
	for j in 3:
		text_at(db.moonBranches[3*int(score.hero)+j][0],836,244+j*34,17,PAPER)
		text_at("%d / 20"%score.ranks[j],835,244+j*34,17,MINT,410,2)
	draw_line(Vector2(830,337),Vector2(1250,337),BORDER)
	for i in score.gear.size():
		var gear=score.gear[i]
		icon(gear,Vector2(852,366+37*i),34)
		text_at(item_name(gear),880,372+37*i,16,Color(db.tierColors[gear.rarity]),306)
		text_at("+%d"%(gear.level+gear.bonus),1187,372+37*i,16,GOLD,57,2)
	if state.host==state.me:
		button(Rect2(169,739,344,52),"Реванш",["rematch"],true)
		button(Rect2(546,739,344,52),"В лобби",["back"])
	button(Rect2(923,739,344,52),"В главное меню",["exit_match"])
