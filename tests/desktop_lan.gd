extends SceneTree

class Driver extends "res://Main.gd":
	func save_settings(): pass

var game
var guest = preload("res://Session.gd").new()
var remote = {}
var problem = ""

func _initialize():
	run.call_deferred()

func _process(_delta):
	guest.poll()
	return false

func check(condition,label):
	if condition:
		print("OK ",label)
		return true
	push_error(label+" "+problem+" "+game.message)
	quit(1)
	return false

func run():
	game=Driver.new()
	root.add_child(game)
	await process_frame
	game.endpoint.text=OS.get_environment("MOON_ENDPOINT")
	game.begin(false,game.endpoint.text.is_empty())
	var timeout=Time.get_ticks_msec()+13000
	while game.net.status and Time.get_ticks_msec()<timeout:
		await process_frame
	if not check(game.state.get("phase")==0,"Lobby"): return
	guest.snapshot.connect(func(data): remote=data)
	guest.failed.connect(func(reason): problem=reason)
	guest.begin("Друг",4,game.net.address,false)
	await create_timer(0.9).timeout
	if not check(game.state.p.size()==2 and remote.get("me",0)>0,"Two clients"): return
	game.net.start_match()
	await create_timer(0.9).timeout
	if not check(remote.get("realm") and not game.state.solo and remote.self.hero==4,"LAN match"): return
	var id=remote.me
	var previous=remote.t
	guest.socket.close()
	await create_timer(2.7).timeout
	if not check(remote.me==id and remote.t>previous+1000 and not guest.status,"Resume guest"): return
	guest.send("leave")
	await create_timer(0.75).timeout
	if not check(game.state.phase==5 and game.state.winner==game.state.me,"Victory"): return
	guest.stop()
	game.handle(["rematch"])
	await create_timer(0.75).timeout
	if not check(game.state.phase==2 and game.state.solo,"Rematch"): return
	game.handle(["exit_match"])
	quit(0)
