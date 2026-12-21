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

func _ready():
	texture_filter = CanvasItem.TEXTURE_FILTER_NEAREST
	Engine.max_fps = 120
	get_window().min_size = Vector2i(960,600)
	settings.load("user://settings.cfg")
	for k in bindings:
		bindings[k]=settings.get_value("keys",k,bindings[k])
	panel_mouse=settings.get_value("play","panel_mouse",false)
	aim_mouse=settings.get_value("play","aim_mouse",false)
	AudioServer.set_bus_mute(0,settings.get_value("play","muted",false))
	hero=settings.get_value("play","hero",0)
	setup_edit(nickname,Vector2(83,435),Vector2(480,48),"Имя героя","Странник",14)
	setup_edit(endpoint,Vector2(83,656),Vector2(300,45),"IPv4 сервера и порт","",32)
	net.snapshot.connect(receive)
	net.failed.connect(disconnected)
	voice.stream=preload("res://assets/voices.mp3")
	voice.volume_db=-4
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
	for k in bindings: settings.set_value("keys",k,bindings[k])
	settings.set_value("play","hero",hero)
	settings.set_value("play","aim_mouse",aim_mouse)
	settings.set_value("play","panel_mouse",panel_mouse)
	settings.set_value("play","muted",AudioServer.is_bus_mute(0))
	for field in [nickname,endpoint]:
		settings.set_value("play",field.placeholder_text,field.text)
	settings.save("user://settings.cfg")

func begin(solo,local):
	save_settings()
	sheet=""
	get_viewport().gui_release_focus()
	net.begin(nickname.text,hero,"" if local else endpoint.text.strip_edges(),solo)

func disconnected(reason):
	voice.stop()
	for source in speakers: source.stop()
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
	net.stop()

func tone(freq,end,length=0.16):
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
			source.stream=sounds[key]
			source.play()
			break

func say(index):
	voice.play(index*1.5)
	voice_left=1.46

func receive(data):
	var old=player
	var previous=state
	state=data
	player=data.get("self",{})
	if data.msg!="" and previous.get("msg","")!=data.msg: toast(data.msg)
	if not player:
		sheet=""
		active_round=-1
		return
	var reset=active_round!=int(data.round) or old.get("room")!=player.room
	if reset: tower_lids.clear()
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
		for u in state.units:
			if u.room!=player.room: continue
			if u.hit and not hits.get(u.id,false): tone(160,60,0.1)
			if u.sprite>=6 and u.wind and not winds.get(u.id,false):
				var call = [230,1520,328,570,872,97,163,75,52,436,1140][int(u.sprite)-6]
				tone(call,call*(0.45 if int(u.sprite)%2==0 else 1.65),0.21)
		if player.cast>old.cast: say(int(player.hero)*2)
		elif player.dash>old.dash: say(int(player.hero)*2+1)
		if player.level>old.level:
			upgraded_at=clock
			tone(523,1046,0.64)
			tone(659,1318,0.64)
		elif player.xp>old.xp: tone(714,980,0.10)
		if player.hp<old.hp: tone(140,46)
		if player.vault and not old.vault: tone(265,690,0.3)
		if player.held!=old.held: tone(350,800,0.5)
	update_fog()

func _process(delta):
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
		walk_time-=delta
		var motion=movement()
		if walk_time<=0 or motion!=last_motion:
			walk()
	queue_redraw()

func movement():
	if not get_window().has_focus() or waiting_key!="": return Vector2.ZERO
	return Vector2(
		int(Input.is_physical_key_pressed(KEY_D) or Input.is_key_pressed(KEY_RIGHT))-int(Input.is_physical_key_pressed(KEY_A) or Input.is_key_pressed(KEY_LEFT)),
		int(Input.is_physical_key_pressed(KEY_S) or Input.is_key_pressed(KEY_DOWN))-int(Input.is_physical_key_pressed(KEY_W) or Input.is_key_pressed(KEY_UP))
	)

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
	var best=96.0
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
			if not obj: return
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
		"focus": choose_target(true)

func choose_target(key):
	var pos=here() if key else point-view_offset()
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
		"join":
			if endpoint.text.strip_edges()=="": toast("Введите адрес сервера")
			else: begin(false,false)
		"start": net.start_match()
		"rematch": net.send("rematch")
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
		match dest[0]:
			"cell":
				if dest[1]:
					if item.place!=-1: net.action("storeAt",item.id,dest[2])
				else:
					var op={-1:"removeAt",-2:"retrieveAt"}.get(int(item.place),"move")
					if item.place==-2: category=0
					net.action(op,item.id,dest[2])
				return
			"deposit_item": net.action("store",item.id)
			"wear":
				if item.slot==dest[1]: net.action("equip",item.id)
			"belt": net.action("belt",item.id,dest[1])

func bind_key(code):
	if code in [KEY_W,KEY_A,KEY_S,KEY_D,KEY_LEFT,KEY_RIGHT,KEY_UP,KEY_DOWN,KEY_F11]:
		toast("Эта клавиша занята")
		return
	var other=bindings.find_key(code)
	if other!=null: bindings[other]=bindings[waiting_key]
	bindings[waiting_key]=code
	waiting_key=""
	save_settings()

func _input(event):
	if event is InputEventKey and event.pressed and not event.echo:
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
	point=event.position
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
func _draw():
	targets.clear()
	tip=""
	if not player:
		draw_texture_rect(TITLE,Rect2(0,0,1440,900),false)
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
		panel()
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
	button(Rect2(83,509,480,58),"Играть с ботами",["solo"],true)
	button(Rect2(83,579,480,52),"Создать игру по локальной сети",["host"])
	button(Rect2(395,656,168,45),"Подключиться",["join"])
	button(Rect2(83,737,235,44),"Управление",["panel","options"])
	button(Rect2(328,737,235,44),"Выйти",["quit"])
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

func draw_hud():
	var x=world_center().x
	paint_box(Rect2(19,18,332,83))
	text_at("%s  ·  Ур. %d"%[db.names[player.hero],player.level],32,48,17,flag_color(player.flag))
	text_at("♥ ".repeat(int(player.hearts)) if player.hearts else "Последняя жизнь",196,48,15,RED,143,2)
	bar(Rect2(33,58,304,20),player.hp/player.max,Color("#b43448"))
	caption("%d / %d"%[player.hp,player.max],Vector2(185,74),PAPER,14)
	bar(Rect2(33,84,304,6),player.xp/player.need,MINT)
	if player.curse: caption("Проклятие · −10% урона · %d с"%player.curse,Vector2(185,126),RED)
	var y=157
	for t in state.towers:
		if t.owner==player.flag and t.underAttack:
			paint_box(Rect2(20,y-25,310,38),Color("#712232"))
			caption("Захват вашей башни №%d · %d%%"%[t.number,t.progress],Vector2(174,y),PAPER)
			y+=40
	var place="Убежище" if player.room<0 else ("Полигон" if player.room>0 else db.moonRegions[region(here())])
	var center=537 if sheet else 720
	caption(place+"    ·    "+clock_text(state.t/1000),Vector2(center,46),GOLD,21)
	if player.room==0:
		caption("Башни  %d / %d    ·    На максимуме  %d / %d"%[player.held,state.count,player.maxed,state.count],Vector2(center,74))
		if state.encounter:
			var e=state.encounter
			caption("%s · %s · %d с"%[e.name,db.moonRegions[e.district],e.left],Vector2(center,98),MINT)
	if not sheet:
		var map_box=Rect2(1212,25,200,200)
		map_view(map_box)
		targets.append([map_box,["key","map"]])
		button(Rect2(1212,235,200,37),"Меню · Esc",["panel","options"])
	if not player.hp:
		draw_rect(Rect2(0,0,1440,900),Color("#0c0819b9"))
		caption("Вы выбыли" if player.outOfPlay else "Возрождение через %d с"%player.revive,MID,GOLD,34)
		caption("Осталось героев · %d"%state.alive,MID+Vector2(0,42))
		if player.outOfPlay: button(Rect2(560,536,320,50),"В главное меню",["exit_match"])
		return
	var obj=nearby()
	if obj:
		button(Rect2(x-141,776,282,42),key_name("interact")+"   "+obj[1],["key","interact"],true)
		if obj[0]=="event" and state.encounter.kind==0:
			button(Rect2(x-141,722,282,42),"Перехватить",["cmd","event",1])
		if obj[0]=="chest":
			button(Rect2(x-141,722,282,42),"Улучшить башню",["panel","tower"])
	elif player.room<0 and player.level<3:
		caption("К левой двери   ·   "+key_name("interact"),Vector2(x,805),GOLD)
	elif player.room>0:
		var home=Vector2(0,state.farm[2])-here()
		caption("→↘↓↙←↖↑↗"[(roundi(home.angle()*4/PI)+8)%8]+"  На базу",Vector2(x,805),GOLD)
	var actions=["cast","dash","tree","bag","map","aim"]
	var labels=[db.moonBranches[3*int(player.hero)+int(player.active)][0] if not player.cast else "%d с"%player.cast,"Рывок" if not player.dash else "%d с"%player.dash,"Ветки"+(" +%d"%player.points if player.points else ""),"Рюкзак","Карта","Мышь" if manual() else "Авто"]
	for i in actions.size():
		var id=actions[i]
		button(Rect2(211+i*171,838,164,45),key_name(id)+"   "+labels[i],["key",id],sheet==id or id=="tree" and player.points>0)

func draw_results():
	draw_texture_rect(TITLE,Rect2(0,0,1440,900),false)
	paint_box(Rect2(321,70,798,760))
	var title={"towers":"Все башни улучшены","survival":"Последний выживший","draw":"Ничья"}
	text_at(title.get(state.result,"Матч завершён"),350,137,28,GOLD,740,1,true)
	for i in state.scores.size():
		var p=state.scores[i]
		var y=212+63*i
		actor(p.hero,0,0,Vector2(385,y+12),2.5)
		text_at(p.name+("  ·  Победа" if p.id==state.winner else ""),421,y,19,flag_color(p.flag),300)
		text_at("Ур. %d   ·   Захваты %d   ·   Убийства %d"%[p.level,p.captures,p.frags],712,y,17,PAPER)
	if state.host==state.me:
		button(Rect2(367,738,340,56),"Играть ещё",["rematch"],true)
	button(Rect2(733,738,340,56),"В главное меню",["exit_match"])
