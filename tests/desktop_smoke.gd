extends SceneTree

# Control movement independently of window focus on CI. All actions go through
# the desktop client's real input handlers, network and authoritative server.
class Driver extends "res://Main.gd":
	var direction=Vector2.ZERO
	func save_settings(): pass
	func movement():
		return direction

var game
var failures=0

func _initialize():
	run.call_deferred()

func check(ok,label):
	if not ok:
		failures+=1
		push_error(label)
	else:
		print("OK ",label)

func view(label):
	await create_timer(0.14).timeout
	if OS.has_environment("MOON_SHOTS") and DisplayServer.get_name()!="headless":
		await RenderingServer.frame_post_draw
		root.get_texture().get_image().save_png(OS.get_environment("MOON_SHOTS").path_join(label+".png"))

func walk_to(pos):
	var limit=Time.get_ticks_msec()+4000
	while game.player and game.here().distance_to(pos)>24 and Time.get_ticks_msec()<limit:
		game.direction=(pos-game.here()).normalized()
		await process_frame
	game.direction=Vector2.ZERO
	await create_timer(0.16).timeout

func mouse(from,to=null):
	for down in [true,false]:
		var event=InputEventMouseButton.new()
		event.button_index=MOUSE_BUTTON_LEFT
		event.pressed=down
		event.position=from if down or to==null else to
		root.push_input(event,true)

func stat(rows,label):
	for row in rows:
		if row[0]==label and row.size()==3: return row
	return ["","",Color.TRANSPARENT]

func check_equipment():
	var helm=game.worn()[2]
	var rows=game.item_tip(helm)
	var torso=game.worn()[3]
	torso.place=6
	var partial=game.item_tip(helm)
	check(partial.any(func(r): return r[1]=="Броня  3 / 4") and partial.any(func(r): return r[0]=="4 предмета" and r[2]==game.INACTIVE),"Weapon excluded from incomplete four-piece set")
	check(game.item_tip(torso).any(func(r): return r[0]=="4 предмета  ↑" and r[2]==game.GAIN),"Torso preview restores four-piece bonus")
	check(not game.item_tip(game.worn()[0]).any(func(r): return r.size()>3 and r[3]=="threshold"),"No armor bonuses listed on weapons")
	torso.place=-1
	check(stat(rows,"Здоровье").slice(1)==["119 → 123",game.GAIN],"Worn helmet health gain")
	check(stat(rows,"Защита").slice(1)==["4,5% → 6%",game.GAIN],"Worn helmet armor gain")
	var other=helm.duplicate()
	other.place=0
	check(stat(game.item_tip(other),"Защита").slice(1)==["6% → 6%",game.INACTIVE],"Equal armor stays visible")
	other.extras=[[4,0.64]]
	rows=game.item_tip(other)
	check(stat(rows,"Скорость атак").slice(1)==["0% → 0,64%",game.GAIN],"Small haste bonus visible despite rounded interval")
	check(not rows.any(func(r): return "×" in r[0]),"No item footprint in subtitle")
	var new_kit=other.duplicate()
	new_kit.kit=2
	var first=game.worn()[5]
	first.kit=2
	rows=game.item_tip(new_kit)
	check(rows.any(func(r): return r[0]=="2 предмета  ↑" and r[2]==game.GAIN),"Second unique piece previews set activation")
	check(rows.any(func(r): return r[0]=="4 предмета" and r[2]==game.INACTIVE),"Inactive four-piece threshold is gray")
	new_kit.slot=5
	check(game.item_tip(new_kit).any(func(r): return r[0]=="2 предмета" and r[2]==game.INACTIVE),"Replacing same piece does not count twice")
	first.kit=0
	var effect=helm.duplicate()
	effect.extras=[[4,0.64],[2,1.49],[5,0.04],[6,1.95]]
	effect.place=0
	var compare=game.item_tip(effect)
	check(stat(compare,"Сила навыка")[1]=="0% → 1,95%" and stat(compare,"Откат навыка")[1]=="12 с → 11,96 с" and stat(compare,"Скорость")[2]==game.GAIN and stat(compare,"Скорость атак")[2]==game.GAIN,"All four extra effects compared")
	check(game.item_tip(helm).any(func(r): return r[0]=="4 предмета" and r[2]==game.GAIN),"Worn four-piece threshold is green")
	other.hero=1
	other.bonus=2
	check(stat(game.item_tip(other),"Здоровье")[2]==game.INACTIVE and game.wear_block(other)!="","Wrong class disabled and muted")
	# Compare the two weapons with the same set focus, independent of shop rolls.
	var bow=game.worn()[0].duplicate()
	bow.place=0
	bow.heavy=true
	bow.bothHands=true
	rows=game.item_tip(bow)
	check(stat(rows,"Урон").slice(1)==["22,25 → 27,81",game.GAIN],"Two-handed attack with four-piece bonus")
	check(stat(rows,"Удар каждые").slice(1)==["0,41 с → 0,48 с",game.RED],"Slower attack is worse")
	var ring=helm.duplicate()
	ring.place=0
	ring.slot=7
	ring.core=[[5,0.25]]
	check(stat(game.item_tip(ring),"Откат навыка")[2]==game.GAIN,"Faster cooldown is better")
	check(game.forge_block()!="","Cannot forge without ore")

func check_controls():
	game.handle(["defaults"])
	game.handle(["bind","up"])
	game.bind_key(KEY_G)
	check(game.bindings.up==KEY_G,"Rebind movement")
	for i in [1,2]:
		var id="item"+str(i)
		game.handle(["bind",id])
		var button=InputEventMouseButton.new()
		button.button_index=MOUSE_BUTTON_XBUTTON1 if i==1 else MOUSE_BUTTON_XBUTTON2
		button.pressed=true
		root.push_input(button,true)
		check(game.key_name(id)=="M"+str(i+3),"Side button "+str(i))
	game.handle(["defaults"])
	check(game.bindings==game.DEFAULT_KEYS,"Restore defaults")

func run():
	game=Driver.new()
	root.add_child(game)
	await view("menu")
	game.endpoint.text=OS.get_environment("MOON_ENDPOINT")
	mouse(Vector2(190,270))
	check(game.hero==1,"Mouse hero selection")
	mouse(Vector2(120,270))
	mouse(Vector2(470,600 if game.endpoint.text.is_empty() else 676))
	var limit=Time.get_ticks_msec()+13000
	while game.net.status and Time.get_ticks_msec()<limit:
		await process_frame
	if game.state.is_empty():
		push_error("No lobby. "+game.message)
		quit(1)
		return
	await view("lobby")
	mouse(Vector2(220,710))
	await create_timer(0.8).timeout
	if not game.player:
		push_error("No match. "+game.message)
		quit(1)
		return
	check(game.player.room<0 and game.state.solo,"Solo match")
	await view("base")
	for id in ["bag","tree","map","options"]:
		game.use_key(id)
		await view(id)
		check(game.sheet==id,id)
	check_controls()
	check(game.ITEMS.get_size()==Vector2(11*64,30*64) and game.SHEETS.size()==3 and game.SHEETS.all(func(sheet): return sheet.get_width()>=1200 and sheet.get_height()>=1200),"High resolution gear and scenery atlases")
	var saved_lines=game.hero_lines
	game.hero_lines=true
	check(game.lines_by_name.size()==33 and game.lines_by_name.values().all(func(v): return v.get_length()>.1),"All spoken cues present in export")
	game.say("cast")
	var take=game.voice.stream
	game.say("cast")
	check(game.voice.playing and game.voice.stream!=take,"Alternate class skill takes")
	game.handle(["hero_lines"])
	game.say("dash")
	check(not game.voice.playing,"Voice setting stops and suppresses playback")
	game.hero_lines=saved_lines
	check_equipment()
	game.open_sheet("")
	for item in game.player.bag:
		check(game.item_tip(item).size()>0,"Item preview")
	await walk_to(Vector2(0,141))
	game.use_key("interact")
	await view("vault")
	check(game.player.vault and game.sheet=="bag","Open chest")
	check(game.key_anchor.is_finite(),"Interaction prompt stays above the open chest")
	var helm=game.worn()[2]
	mouse(Vector2(900,170),Vector2(1050,150))
	await create_timer(0.25).timeout
	check(game.item_by_id(helm.id).place==0,"Unequip by dragging")
	mouse(Vector2(1050,150),Vector2(1090,576))
	await create_timer(0.25).timeout
	check(game.item_by_id(helm.id).place==-2,"Store by dragging")
	mouse(Vector2(1090,576),Vector2(1090,150))
	await create_timer(0.25).timeout
	check(game.item_by_id(helm.id).place==1,"Retrieve by dragging")
	mouse(Vector2(1090,150),Vector2(900,170))
	await create_timer(0.25).timeout
	check(game.item_by_id(helm.id).place==-1,"Equip by dragging")
	mouse(Vector2(900,170),Vector2(1050,576))
	await create_timer(0.25).timeout
	check(game.item_by_id(helm.id).place==-2,"Equipped directly to chest")
	mouse(Vector2(1050,576),Vector2(900,170))
	await create_timer(0.25).timeout
	check(game.item_by_id(helm.id).place==-1,"Equip directly from chest")
	game.open_sheet("")
	await walk_to(Vector2(0,-116))
	game.use_key("interact")
	await view("shop")
	check(game.sheet=="shop","Merchant")
	var sizes=game.player.shop.filter(func(i): return i.slot==9).map(func(i): return int(i.heal))
	check(sizes==[35,60,90],"Merchant stocks the three sizes")
	for item in game.player.shop:
		check(game.item_tip(item).size()>0,"Shop preview")
	game.open_sheet("")
	await walk_to(Vector2(-230,0))
	game.use_key("bag")
	await view("door_bag")
	check(game.key_anchor==Vector2(-255,-99),"Door prompt while backpack is open")
	game.use_key("interact")
	await create_timer(0.35).timeout
	check(game.player.room>0 and game.fog_texture!=null,"Private farm")
	await view("farm_entry")
	check(game.rim_charted(Vector2(0,1030)) and not game.rim_charted(Vector2(720,1030)),"Only the nearby southern slope is revealed on entry")
	check(game.key_anchor.is_finite() and absf(game.key_anchor.x-game.player.x)>32,"Farm door key clears the spawning hero")
	check(not game.map_props.any(func(p): return absf(p[0].x)<155 and absf(p[0].y-game.state.farm[2])<158),"Farm arch clear of scenery")
	var explored=game.player.explored
	game.use_key("map")
	await walk_to(Vector2(0,400))
	check(game.player.explored!=explored and game.sheet=="map","Explore with map open")
	await view("farm_map")
	check(game.rim_charted(Vector2(0,1030)),"Visited slope persists after leaving the gate")
	game.open_sheet("")
	game.use_key("aim")
	await create_timer(0.25).timeout
	check(game.player.manual==game.aim_mouse,"Aim setting")
	game.use_key("dash")
	await view("farm")
	game.use_key("cast")
	await create_timer(0.5).timeout
	check(game.player.dash>0,"Dash")
	var pid=game.net.host_pid
	var addr=game.net.address
	game.handle(["exit_match"])
	await create_timer(0.3).timeout
	if pid>0:
		var probe=StreamPeerTCP.new()
		probe.connect_to_host("127.0.0.1",int(addr.get_slice(":",1)))
		await create_timer(0.25).timeout
		probe.poll()
		check(probe.get_status()!=StreamPeerTCP.STATUS_CONNECTED,"Server shutdown")
	print("Desktop failures ",failures)
	quit(1 if failures else 0)
