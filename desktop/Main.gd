extends "res://Panels.gd"

var nickname = LineEdit.new()
var endpoint = LineEdit.new()
var settings = ConfigFile.new()
var walk_time := 0.0
var last_motion = Vector2.ZERO
var press_origin := Vector2.ZERO
var clicked := []
var battle_audio = preload("res://BattleAudio.gd").new()
var sounds := {}
var voice = AudioStreamPlayer.new()
var active_round := -1
const VOICES="res://assets/lines/"
var lines_by_name={}
var last_line={}
var next_hurt=0.0
var next_alert=0.0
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
	ambience.volume_db=volume("ambient")-(19 if ambience.stream==CAVE_SOUND else 10)
	voice.volume_db=volume("fight")-4
	battle_audio.set_levels(preferences)

func set_ambience():
	var stream=CAVE_SOUND if player.room<0 else FOREST_SOUND
	if stream!=ambience.stream or not ambience.playing:
		ambience.stream=stream
		mix_audio()
		ambience.play()
	if not music.playing: music.play()


func _ready():
	add_child(lava)
	add_child(battle_audio)
	texture_filter = CanvasItem.TEXTURE_FILTER_NEAREST_WITH_MIPMAPS
	Engine.max_fps = 120
	get_window().min_size = Vector2i(960,600)
	settings.load("user://settings.cfg")
	hero_lines=settings.get_value("audio","hero_lines",true)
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
	for file in ResourceLoader.list_directory(VOICES):
		if file.ends_with(".wav"):
			lines_by_name[file.get_basename()]=load(VOICES+file)
	add_child(music)
	add_child(ambience)
	music.stream=TRACK
	mix_audio()
	add_child(voice)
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
	settings.set_value("audio","hero_lines",hero_lines)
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
	split={}
	music.stop()
	ambience.stop()
	voice.stop()
	battle_audio.reset()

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
	battle_audio.play_stream(sounds[key],group)

func say(event):
	if not hero_lines or AudioServer.is_bus_mute(0) or not preferences.fight: return
	if voice.playing and event in ["dash","hurt","alert"]: return
	var key=event
	if event in ["cast","dash","hurt"]:
		key="%d_%s"%[player.hero,event]
		if event!="hurt":
			last_line[key]=1-last_line[key] if last_line.has(key) else randi_range(0,1)
			key+=str(last_line[key])
	if not lines_by_name.has(key): return
	voice.stream=lines_by_name[key]
	voice.play()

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
		battle_audio.reset()
		voice.stop()
		if active_round==int(data.round) and player.hp and old.get("hp",0):
			battle_audio.cue("door",-8.0,"ambient")
		if active_round!=int(data.round):
			next_alert=0.
			next_hurt=0.
			map_zoom=1
			dev_class=int(player.hero)
			dev_slot=0
			dev_tier=0
			dev_level=0
			dev_kit=0
			dev_count=1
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
	if split:
		var source=item_by_id(split.id)
		if sheet!="bag" or not source or source.place!=split.source or source.count!=split.total or old.vault!=player.vault:
			split={}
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
				if clock>=next_alert:
					next_alert=clock+12.
					say("alert")
		if state.encounter and not previous.encounter: tone(450,900,0.5)
		var prior_units={}
		for u in previous.units:
			previous_positions[u.id]=xy(u.at)
			prior_units[u.id]=u
		# Preserve the opening phase across a volley. Swing itself resets on
		# every shot, which would otherwise snap the book shut between hits.
		for u in data.units:
			if not u.sprite in [1,4] or u.get("offhandKit",-1)<0: continue
			var last=prior_units.get(u.id)
			if last and last.get("offhandKit",-1)==u.offhandKit and last.swing>=0 and last.swing+(data.t-previous.t)-u.swing<2000:
				u.open_since=last.get("open_since",previous.t-last.swing)
		if data.phase==2 and player.hp:
			battle_audio.snapshot(data,previous,prior_units)
			if player.cast>old.cast: say("cast")
			elif player.dash>old.dash: say("dash")
			elif player.max==old.max and player.hp<old.hp and player.hp<=player.max*.35 and clock>=next_hurt:
				next_hurt=clock+9.
				say("hurt")
		if player.level>old.level:
			upgraded_at=clock
			tone(523,1046,0.64)
			tone(659,1318,0.64)
		elif player.xp>old.xp: tone(714,980,0.10)
		if player.hp<old.hp:
			kick_time=0.17
		if player.held!=old.held: tone(350,800,0.5)
	if data.phase==5 and previous.get("phase")==2 and data.winner:
		say("won" if data.winner==player.id else "lost")
	update_fog()

func _process(delta):
	position=(get_viewport_rect().size-MID*2)*0.5
	clock+=delta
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
	var half=get_viewport_rect().size*.5
	net.send("walk",{"x":last_motion.x,"y":last_motion.y,"rule":int(manual()),"slot":int(aim.x),"level":int(aim.y),
		"viewX":ceili(half.x+absf(world_center().x-MID.x)),"viewY":ceili(half.y)})

func nearby():
	var best=95.0
	var result=[]
	for d in state.loot:
		if d.room!=player.room or d.xp: continue
		var distance=near(d.at)
		if distance>best or (result and distance==best): continue
		best=distance
		result=["take",item_name(d.gear) if d.gear else "Ресурсы",d.id,d.at]
	if result: return result
	if player.room<0:
		if near([-255,0])<105: return ["door","На полигон"]
		if near([255,0])<105: return ["door","В общий мир"]
		if near([16,150])<=95: return ["closeVault","Закрыть сундук"] if player.vault else ["vault","Личный сундук"]
		if near([0,-118])<95: return ["shop","Торговец"]
		return []
	if near([0,state.farm[2]] if player.room>0 else player.home)<105: return ["door","На базу"]
	var t = own_tower()
	if t and t.stock and near(t.at)<=62: return ["chest","Забрать монеты"]
	if not player.room and state.encounter and state.encounter.at and not state.encounter.used and near(state.encounter.at)<=100:
		return ["event",["Защитить","Закрыть","Забрать","Реликвия","Амулет · 30 зол."][state.encounter.kind]]
	if t: return ["tower","Улучшения"]
	return []

func open_sheet(id):
	split={}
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
		"dev_slot":
			dev_slot=arg
			if arg==9 and dev_tier not in [0,2,3]: dev_tier=0
		"dev_kit": dev_kit=posmod(dev_kit+arg,5)
		"dev_count": dev_count=arg
		"dev_tier": dev_tier=arg
		"dev_level": dev_level=0 if arg==0 else clampi(item_level()+arg,1,100)
		"dev_give":
			if state.get("developer",false):
				net.action("devItem",dev_slot,dev_tier,{"hero":dev_class,"level":item_level(),"kit":dev_kit,"amount":dev_count if dev_slot==9 else 1})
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
		"hero_lines":
			hero_lines=not hero_lines
			if not hero_lines: voice.stop()
			save_settings()
		"sound":
			AudioServer.set_bus_mute(0,not AudioServer.is_bus_mute(0))
			save_settings()
		"panel_aim":
			panel_mouse=not panel_mouse
			save_settings()
		"fullscreen": fullscreen()

var drag_shift=false
var split={}
const SPLIT_BAR=Rect2(590,448,260,8)

func transfer(item,op,cell,shift):
	if shift and item.slot==9 and item.count>1:
		var vault=op=="storeAt"
		var quick=op=="belt"
		var location="Быстрый слот" if quick else ("Сундук" if vault else "Рюкзак")
		if quick and at_slot(-3-cell):
			toast("Выберите пустой быстрый слот")
			return
		if not quick:
			for other in player.bag:
				if vault and other.place!=-2 or not vault and other.place<0: continue
				var offset=int(other.vaultCell if vault else other.place)
				if Rect2i(offset%8,offset/8,other.w,other.h).has_point(Vector2i(cell%8,cell/8)):
					toast("Выберите пустую ячейку")
					return
		split={"id":item.id,"op":op,"cell":cell,"source":item.place,"total":int(item.count),
			"amount":floori(item.count*.5),"sliding":false,"digits":"","location":location}
		return
	net.action(op,item.id,cell)

func place_item(item,shift):
	for box in targets:
		if not box[0].has_point(point): continue
		var dest=box[1]
		if dest[0]=="key" and dest[1] in ["item1","item2"]:
			dest=["belt",0 if dest[1]=="item1" else 1]
		match dest[0]:
			"cell":
				if dest[1]:
					if player.vault: transfer(item,"storeAt",dest[2],shift)
				else:
					var op={-1:"removeAt",-2:"retrieveAt"}.get(int(item.place),"move")
					if item.place==-2 or item.slot==9: category=0
					transfer(item,op,dest[2],shift)
				return
			"deposit_item":
				if item.place==-1: toast("Сначала снимите предмет")
				else: net.action("store",item.id)
				return
			"wear":
				if item.slot!=dest[1] and not (ring(item.slot) and ring(dest[1])): toast("Предмет не подходит для этой ячейки")
				elif wear_block(item): toast(wear_block(item))
				else: net.action("equip",item.id,dest[1])
				return
			"belt":
				if item.place==-1 or item.place==-2 and item.slot!=9: toast("Сначала переместите предмет в рюкзак")
				elif item.slot<6: toast("В быстрый слот можно поместить зелье или аксессуар")
				else: transfer(item,"belt",dest[1],shift)
				return
		return
	if can_drop_here(item): net.action("drop",item.id)

func can_drop_here(item):
	return sheet=="bag" and item.place!=-2 and point.x<PANEL.position.x+panel_offset().x-12 and not hit_at(point) and not Rect2(-position,Vector2(350,196)).has_point(point)

func draw_split():
	targets.clear()
	card=[]
	tip=""
	draw_rect(Rect2(-position,get_viewport_rect().size),Color("#080612aa"))
	var area=Rect2(500,296,440,290)
	draw_rect(area.grow(6),Color("#0906128c"))
	paint_box(area,Color("#1a1424"),Color("#bd8c57"))
	text_at("Разделить стопку",524,339,23,GOLD,-1,0,true)
	button(Rect2(881,310,40,36),"×",["cancel_split"])
	var item=item_by_id(split.id)
	if not item: return
	paint_box(Rect2(524,359,57,57),Color("#302031"))
	icon(item,Vector2(552,387),48)
	text_at(item_name(item_by_id(split.id))+"  ×  %d"%split.total,597,380,17,PAPER)
	text_at("Останется  %d"%(split.total-split.amount),597,405,15,MUTED)
	text_at(str(split.amount),799,397,31,MINT,110,1,true)
	button(Rect2(525,432,42,40),"−",["adjust",-1],false,split.amount>1)
	button(Rect2(873,432,42,40),"+",["adjust",1],false,split.amount<split.total-1)
	var ratio=float(split.amount-1)/(split.total-2) if split.total>2 else .5
	var thumb=SPLIT_BAR.position+Vector2(SPLIT_BAR.size.x*ratio,4)
	paint_box(SPLIT_BAR,Color("#413146"))
	draw_rect(Rect2(SPLIT_BAR.position,Vector2(thumb.x-SPLIT_BAR.position.x,8)),MINT)
	draw_circle(thumb,11,INK)
	draw_circle(thumb,9,GOLD)
	draw_circle(thumb,4,Color("#76442f"))
	targets.append([SPLIT_BAR.grow(12),["slide"]])
	text_at("1",583,484,14,MUTED)
	text_at(str(split.total-1),827,484,14,MUTED,32,2)
	text_at(split.location,612,493,15,PAPER,216,1)
	button(Rect2(525,518,165,44),"Отмена · Esc",["cancel_split"])
	button(Rect2(700,518,215,44),"Разделить · Enter",["confirm_split"],true)

func slide_to(x):
	var ratio=clampf((x-SPLIT_BAR.position.x)/SPLIT_BAR.size.x,0,1)
	split.amount=1+roundi((split.total-2)*ratio)
	split.digits=""

func split_input(event):
	var change=0
	var confirm=false
	if event is InputEventKey and event.pressed:
		match event.keycode:
			KEY_ESCAPE: split={}; return
			KEY_ENTER,KEY_KP_ENTER: confirm=true
			KEY_LEFT,KEY_DOWN: change=-1
			KEY_RIGHT,KEY_UP: change=1
			KEY_BACKSPACE:
				split.digits=split.digits.left(-1)
				split.amount=maxi(1,int(split.digits))
			_:
				if event.unicode>=48 and event.unicode<=57:
					var digit=String.chr(event.unicode)
					var number=split.digits+digit
					split.digits=digit if number.length()>2 or int(number)>=split.total else number
					split.amount=clampi(int(split.digits),1,split.total-1)
	if event is InputEventMouseMotion and split.sliding: slide_to(to_local(event.position).x)
	if event is InputEventMouseButton:
		var cursor=to_local(event.position)
		if event.button_index==MOUSE_BUTTON_LEFT:
			if not event.pressed:
				if split.sliding: slide_to(cursor.x)
				split.sliding=false
				return
			var hit=hit_at(cursor)
			if not hit: return
			match hit[1][0]:
				"cancel_split": split={}; return
				"slide": split.sliding=true; slide_to(cursor.x)
				"adjust": change=hit[1][1]
				"confirm_split": confirm=true
		elif event.button_index==MOUSE_BUTTON_RIGHT: split={}; return
		elif event.pressed and event.button_index==MOUSE_BUTTON_WHEEL_UP: change=1
		elif event.pressed and event.button_index==MOUSE_BUTTON_WHEEL_DOWN: change=-1
	if change:
		split.amount=clampi(split.amount+change,1,split.total-1)
		split.digits=""
	if confirm:
		net.action(split.op,split.id,split.cell,{"amount":split.amount})
		split={}
		selected=0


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
	if split:
		split_input(event)
		return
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
		drag_shift=event.shift_pressed
		press_origin=point
		clicked=hit
		if hit.size()>2 and hit[2]: drag=hit[2]
		if not hit and player and state.phase==2 and player.hp and not manual() and not sheet and not player.room:
			choose_target(false)
	else:
		if drag and press_origin.distance_to(point)>6 and player:
			place_item(drag,drag_shift or event.shift_pressed)
		elif hit and clicked and hit[1]==clicked[1]:
			if drag: selected=0 if selected==drag.id else drag.id
			else: handle(hit[1])
		drag={}
		clicked=[]

func title_background():
	var view=get_viewport_rect().size
	var size=Vector2(maxf(view.x,view.y*TITLE.get_width()/TITLE.get_height()),view.y)
	# Keep the summit and the moon in frame on wide displays.
	var backdrop=Rect2(Vector2(MID.x-size.x/2,-position.y),size)
	draw_texture_rect(TITLE,backdrop,false)
	for i in 36:
		var part=posmod(i*193,367)/367.
		var age=fmod(clock*(.09+.04*part)+i*.381,1.)
		var p=backdrop.position+Vector2(.44+.55*part,.96-.38*age)*size
		p.x+=sin(clock*.81+i)*8.
		var opacity=sin(age*PI)*.74
		glow(p,8,GOLD,opacity*.49)
		draw_rect(Rect2(p.round(),Vector2.ONE*2.),Color(GOLD,opacity))

func _draw():
	targets.clear()
	tip=""
	card=[]
	if not player:
		title_background()
		var menu_panel=Rect2(54,52,538,796)
		paint_box(menu_panel,Color("#100c19e7"))
		trim(menu_panel)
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
		var obj=nearby() if player.hp and sheet in ["","bag"] and not split else []
		key_anchor=interaction_anchor(obj) if obj else Vector2.INF
		draw_world()
		draw_hud(obj)
	if sheet:
		if not player: targets.clear()
		draw_anchored(panel_offset(),panel)
	if net.status and player: caption(net.status,MID,GOLD,22)
	if split:
		draw_split()
	else:
		if drag and press_origin.distance_to(point)>6 and can_drop_here(drag):
			caption("Отпустите на землю",point+Vector2.UP*37,GOLD)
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
	trim(Rect2(19,18,332,83))
	text_at("%s  ·  Ур. %d"%[db.names[player.hero],player.level],32,48,17,flag_color(player.flag))
	text_at("♥ ".repeat(int(player.hearts)) if player.hearts else "Последняя жизнь",196,48,15,RED,143,2)
	bar(Rect2(33,58,304,20),player.hp/player.max,Color("#b43448"))
	caption("%d / %d"%[player.hp,player.max],Vector2(185,74),PAPER,14)
	bar(Rect2(33,84,304,6),player.xp/player.need,MINT)
	draw_belt()

func draw_hud(obj):
	draw_anchored(-position,draw_health)
	var warning_y=830+position.y
	if player.curse: caption("Проклятие · −10%% урона · %d с"%player.curse,Vector2(world_center().x,warning_y+35),RED)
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
		draw_anchored(Vector2(x,y),draw_sidebar.bind(width,obj))
	if obj: draw_interaction()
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

func interaction_anchor(obj):
	match obj[0]:
		"shop": return Vector2(0,-224)
		"take": return xy(obj[3])+Vector2.UP*(22+17/camera_zoom())
		"vault","closeVault": return Vector2(16,72)
		"door":
			if player.room<0: return Vector2(-255 if player.x<0 else 255,-99)
			if player.room>0: return Vector2(-55,state.farm[2]-85)
			return xy(player.home)+Vector2.UP*172
		"event": return xy(state.encounter.at)+Vector2.UP*81
		"chest": return xy(own_tower().at)+Vector2.UP*71
		"tower": return xy(own_tower().at)+Vector2.UP*198
	return Vector2.ZERO

func draw_interaction():
	var key=key_name("interact")
	var center=(view_offset()+key_anchor*camera_zoom()).round()
	var width=maxf(22,ThemeDB.fallback_font.get_string_size(key,0,-1,14).x+10)
	var box=Rect2(center-Vector2(width/2,11),Vector2(width,22))
	paint_box(box.grow(2),Color("#0c0817cd"),Color.TRANSPARENT)
	paint_box(box,Color("#241925"),GOLD)
	text_at(key,box.position.x,center.y+5,14,GOLD,width,1)
	draw_colored_polygon(PackedVector2Array([center+Vector2(-4,13),center+Vector2(4,13),center+Vector2(0,17)]),GOLD)

func draw_sidebar(width,obj):
	var map_box=Rect2(Vector2.ZERO,map_size(width))
	map_view(map_box,true)
	trim(map_box)
	targets.append([map_box,["key","map"]])
	var y=map_box.end.y+7
	button(Rect2(0,y,width*.46,33),key_name("map")+" · Карта",["key","map"])
	button(Rect2(width*.46+4,y,width*.54-44,33),"Меню",["panel","options"],false,true,"Esc · Настройки")
	button(Rect2(width-36,y,36,33),"?",["panel","help"],false,true,"Правила и управление")
	if player.hp: draw_actions(width,y+40,obj)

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
			potion_timer(item,box)
			quantity(item,box.end-Vector2(4,4))
		else:
			draw_arc(center+Vector2.DOWN*4,11,0,TAU,5,Color(BORDER,0.8),2)
		paint_box(Rect2(center.x-18,108,36,21),INK,edge)
		text_at(key_name(id),center.x-18,124,14,GOLD,36,1)
		if box.has_point(point):
			tip=item_name(item) if item else "Быстрый слот · зелье или аксессуар"
		targets.append([box,["key",id],item if sheet=="bag" else {}])

func draw_actions(width,top,obj):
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
