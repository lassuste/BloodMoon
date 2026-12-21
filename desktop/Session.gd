extends RefCounted

signal snapshot(data: Dictionary)
signal failed(reason: String)

var socket: WebSocketPeer
var address := ""
var host_pid := -1
var ready_path := ""
var ticket := ""
var deadline := 0
var retry_at := 0
var last_packet := 0
var last_ping := 0
var joined := false
var player_name := ""
var hero := 0
var auto_start := false
var round_id := 0
var revision := 0
var status := ""
var previous_round := -1

func begin(nickname: String, kind: int, endpoint: String, solo: bool, developer:=false):
	stop()
	player_name = nickname
	hero = kind
	auto_start = solo
	if endpoint != "":
		connect_server(endpoint.trim_prefix("http://").trim_suffix("/"))
		return
	var path = OS.get_executable_path().get_base_dir().path_join("BloodMoonServer.exe")
	var development_server=ProjectSettings.globalize_path("res://").trim_suffix("/").get_base_dir().path_join("BloodMoon-II.exe")
	if OS.has_feature("editor") and FileAccess.file_exists(development_server):
		path=development_server
	if not FileAccess.file_exists(path):
		fail("Поместите BloodMoonServer.exe рядом с игрой или укажите адрес сервера")
		return
	var nonce = Crypto.new().generate_random_bytes(16).hex_encode()
	ready_path = (OS.get_environment("TMP") if OS.has_environment("TMP") else OS.get_environment("TEMP")).path_join("bloodmoon-" + nonce)
	status = "Запуск сервера…"
	deadline = Time.get_ticks_msec() + 12000
	var args = ["--desktop", str(OS.get_process_id()), nonce]
	if solo:
		args.append("--local")
		if developer: args.append("--developer")
	host_pid = OS.create_process(path, args)
	if host_pid < 0:
		fail("Ошибка запуска BloodMoonServer.exe")

func connect_server(endpoint: String):
	var parts = endpoint.split(":")
	if parts.size() == 1:
		parts.append("8787")
	if parts.size() != 2 or not (parts[0].is_valid_ip_address() or parts[0] == "localhost") or not parts[1].is_valid_int() or int(parts[1])<1 or int(parts[1])>65535:
		fail("Укажите IPv4 и порт, например 192.168.1.5:8787")
		return
	address = parts[0] + ":" + str(int(parts[1]))
	status = "Подключение…"
	deadline = Time.get_ticks_msec() + 10000
	open_socket()

func open_socket():
	joined = false
	socket = WebSocketPeer.new()
	socket.inbound_buffer_size = 2097152
	socket.handshake_headers = PackedStringArray(["Origin: http://" + address])
	if socket.connect_to_url("ws://" + address + "/play") != OK:
		fail("Ошибка соединения с " + address)

func stop():
	if socket:
		socket.close()
	socket = null
	if host_pid > 0 and OS.is_process_running(host_pid):
		OS.kill(host_pid)
	host_pid = -1
	if ready_path != "" and FileAccess.file_exists(ready_path):
		DirAccess.remove_absolute(ready_path)
	ready_path = ""
	ticket = ""
	previous_round = -1
	status = ""
	address = ""
	retry_at = 0

func fail(reason):
	stop()
	failed.emit(reason)

func send(op: String, fields := {}):
	if socket and socket.get_ready_state() == WebSocketPeer.STATE_OPEN:
		fields["op"] = op
		fields["round"] = round_id
		socket.send_text(JSON.stringify(fields))

func action(command: String, choice := 0, slot := 0, extra: Dictionary = {}):
	var fields={"name":command,"choice":int(choice),"slot":int(slot),"version":revision}
	fields.merge(extra)
	send("moon",fields)
	revision += 1

func poll():
	var now = Time.get_ticks_msec()
	if ready_path != "":
		if now > deadline or not OS.is_process_running(host_pid):
			fail("Сервер не запустился. Проверьте .NET Framework и доступ к сети")
		elif FileAccess.file_exists(ready_path):
			var port = FileAccess.get_file_as_string(ready_path).strip_edges()
			if port.is_valid_int():
				DirAccess.remove_absolute(ready_path)
				ready_path = ""
				connect_server("127.0.0.1:" + port)
		return
	if retry_at > 0 and now >= retry_at:
		retry_at = 0
		open_socket()
	if not socket:
		return
	socket.poll()
	if socket.get_ready_state() == WebSocketPeer.STATE_CLOSED or now > deadline:
		if ticket.is_empty() or now - last_packet > 17500:
			fail("Потеряно соединение с " + address)
			return
		socket = null
		status = "Восстановление соединения…"
		retry_at = now + 800
		deadline = retry_at + 4000
		return
	if socket.get_ready_state() != WebSocketPeer.STATE_OPEN:
		return
	if not joined:
		joined = true
		if ticket.is_empty():
			send("join", {"name":player_name, "hero":hero})
		else:
			send("resume", {"name":ticket})
	if now-last_ping >= 1800:
		send("ping")
		last_ping = now
	while socket and socket.get_available_packet_count() > 0:
		var data = JSON.parse_string(socket.get_packet().get_string_from_utf8())
		if not data is Dictionary or not data.has("me"):
			continue
		if data.me == 0:
			if data.msg != "":
				fail(data.msg)
			elif data.phase != 0 and ticket.is_empty():
				fail("Матч уже идёт")
			continue
		if data.phase != 0 and not data.get("realm", false):
			fail("Выберите режим «Охота под Луной» на сервере")
			return
		status = ""
		last_packet = now
		deadline = now + 6000
		ticket = data.session
		round_id = int(data.round)
		if data.has("self"):
			revision = max(revision, int(data["self"].revision)) if round_id == previous_round else int(data["self"].revision)
			previous_round = round_id
		snapshot.emit(data)
		if auto_start and data.phase == 0 and data.host == data.me:
			auto_start = false
			start_match()

func start_match():
	send("option", {"name":"mode", "choice":7})
	send("start")
