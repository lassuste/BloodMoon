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
		if row[0]==label: return row
	return ["","",Color.TRANSPARENT]

func check_equipment():
	var helm=game.worn()[2]
	var rows=game.item_tip(helm)
	check(stat(rows,"Здоровье").slice(1)==["119 → 123",game.MINT],"Worn helmet health gain")
	check(stat(rows,"Защита").slice(1)==["4,5% → 6%",game.MINT],"Worn helmet armor gain")
	var other=helm.duplicate()
	other.place=0
	check(stat(game.item_tip(other),"Защита").slice(1)==["6% → 6%",game.MUTED],"Equal armor stays visible")
	other.hero=1
	other.bonus=2
	check(stat(game.item_tip(other),"Здоровье")[2]==game.MUTED and game.wear_block(other)!="","Wrong class disabled and muted")
	var bow=game.player.shop[1]
	rows=game.item_tip(bow)
	check(bow.heavy and stat(rows,"Урон").slice(1)==["20 → 25",game.MINT],"Two-handed attack")
	check(stat(rows,"Удар каждые").slice(1)==["0,41 с → 0,48 с",game.RED],"Slower attack is worse")
	var amulet=other.duplicate()
	amulet.slot=8
	amulet.hero=-1
	check(stat(game.item_tip(amulet),"Откат навыка")[2]==game.MINT,"Faster cooldown is better")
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
	check_equipment()
	game.open_sheet("")
	for item in game.player.bag:
		check(game.item_tip(item).size()>0,"Item preview")
	await walk_to(Vector2(0,141))
	game.use_key("interact")
	await view("vault")
	check(game.player.vault and game.sheet=="bag","Open chest")
	var helm=game.worn()[2]
	mouse(Vector2(900,170),Vector2(1050,150))
	await create_timer(0.25).timeout
	check(game.item_by_id(helm.id).place==0,"Unequip by dragging")
	mouse(Vector2(1050,150),Vector2(1090,540))
	await create_timer(0.25).timeout
	check(game.item_by_id(helm.id).place==-2,"Store by dragging")
	mouse(Vector2(1090,540),Vector2(1090,150))
	await create_timer(0.25).timeout
	check(game.item_by_id(helm.id).place==1,"Retrieve by dragging")
	mouse(Vector2(1090,150),Vector2(900,170))
	await create_timer(0.25).timeout
	check(game.item_by_id(helm.id).place==-1,"Equip by dragging")
	mouse(Vector2(900,170),Vector2(1050,540))
	await create_timer(0.25).timeout
	check(game.item_by_id(helm.id).place==-2,"Equipped directly to chest")
	mouse(Vector2(1050,540),Vector2(900,170))
	await create_timer(0.25).timeout
	check(game.item_by_id(helm.id).place==-1,"Equip directly from chest")
	game.open_sheet("")
	await walk_to(Vector2(0,-116))
	game.use_key("interact")
	await view("shop")
	check(game.sheet=="shop","Merchant")
	for item in game.player.shop:
		check(game.item_tip(item).size()>0,"Shop preview")
	game.open_sheet("")
	await walk_to(Vector2(-230,0))
	game.use_key("interact")
	await create_timer(0.35).timeout
	check(game.player.room>0 and game.fog_texture!=null,"Private farm")
	var explored=game.player.explored
	game.use_key("map")
	await walk_to(Vector2(0,400))
	check(game.player.explored!=explored and game.sheet=="map","Explore with map open")
	await view("farm_map")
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
