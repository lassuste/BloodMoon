extends "res://World.gd"

var category := 0
var branch := 0
var slot_cache := {}
var net = preload("res://Session.gd").new()

func item_by_id(id):
	for item in player.bag:
		if item.id==id: return item
	return {}

func at_slot(place):
	for item in player.bag:
		if item.place==place: return item
	return {}

func worn():
	var result = {}
	for item in player.bag:
		if item.place==-1: result[int(item.slot)] = item
	return result

func strength(gear,index):
	if not gear.has(index): return 0
	return gear[index].level+gear[index].bonus

func preview(gear):
	var result = [player.max,player.stats.Attack,player.stats.Speed,player.stats.Reduction*100,player.stats.Interval,player.stats.Cooldown]
	var old = worn()
	var delta = []
	for i in 9:
		delta.append(strength(gear,i)-strength(old,i))
	result[0] += 4*delta[2]+9*delta[3]+6*delta[6]
	result[2] += 4*delta[5]
	var heavy = gear.get(0,{}).get("heavy",false)
	var previous = old.get(0,{}).get("heavy",false)
	result[1] = (result[1]/(1.25 if previous else 1.0)+2*delta[0]+delta[4]+delta[7])*(1.25 if heavy else 1.0)
	result[4] = result[4]/(1.18 if previous else 1.0)*(1.18 if heavy else 1.0)
	var armor = 0
	for i in range(1,6): armor += strength(gear,i)
	result[3] = minf(48,armor*1.5)
	result[5] = maxf(8,12-0.25*strength(gear,8)-0.11*player.ranks[player.active])
	return result

const STATS = ["Здоровье","Урон","Скорость","Защита","Интервал","Откат"]
func value_text(value,index):
	return str(snappedf(value,0.01))+["","","","%"," с"," с"][index]

func item_tip(item):
	var cls = db.names[item.hero] if item.hero>=0 else "Все классы"
	var lines = [item_name(item)+" · "+db.tiers[item.rarity],"%s · Ур. %d · %d×%d" % [cls,item.level,item.w,item.h]]
	if item.slot==9: return "\n".join(lines)+"\n+35 здоровья"
	var gear = worn()
	var before = preview(gear)
	var equipped = item.place==-1
	var wrong = item.hero>=0 and item.hero!=player.hero
	if equipped:
		gear.erase(int(item.slot))
	else:
		gear[int(item.slot)] = item
		if item.heavy: gear.erase(1)
		if item.slot==1 and gear.get(0,{}).get("heavy",false): gear.erase(0)
	var after = preview(gear)
	var bonuses = [{1:2},{3:1.5},{0:4,3:1.5},{0:9,3:1.5},{1:1,3:1.5},{2:4,3:1.5},{0:6},{1:1},{5:-0.25}][item.slot]
	for key in bonuses:
		var amount = bonuses[key]*(item.level+item.bonus)
		lines.append(STATS[key]+" "+("+" if amount>0 else "")+value_text(amount,key))
	if item.heavy: lines.append("Обе руки · урон ×1,25")
	if wrong: lines.append("!Другой класс")
	lines.append("Надето" if equipped else "Если надеть")
	for i in 6:
		var a = after[i] if equipped else before[i]
		var b = before[i] if equipped else after[i]
		var same = value_text(a,i)==value_text(b,i)
		if same and not bonuses.has(i): continue
		var mark = "~" if same or wrong else ("!" if (b<a)!=(i>=4) else "")
		lines.append(mark+STATS[i]+"   "+value_text(a,i)+" → "+value_text(b,i))
	return "\n".join(lines)

func equipment_cell(area,item,title,action):
	var hovered = area.has_point(point)
	var edge = Color(db.tierColors[item.rarity]) if item else BORDER
	paint_box(area,Color("#372338") if hovered else Color("#211928"),GOLD if hovered or (item and item.id==selected) else edge)
	targets.append([area,action,item])
	if item:
		icon(item,area.get_center()-Vector2(0,8 if title else 0),minf(57,minf(area.size.x,area.size.y)-4))
		if hovered: tip = item_tip(item)
	if title:
		text_at(title,area.position.x,area.end.y-5,12,MUTED,area.size.x,1)

func grid(origin,vault):
	for j in 48:
		var box = Rect2(origin+Vector2(j%8,j/8)*45,Vector2(43,43))
		paint_box(box,Color("#29202e") if box.has_point(point) else Color("#181320"),Color("#493444"))
		targets.append([box,["cell",vault,j]])
	for item in player.bag:
		if vault and item.place!=-2: continue
		if not vault and item.place<0: continue
		var cell = int(item.vaultCell if vault else item.place)
		var box = Rect2(origin+Vector2(cell%8,cell/8)*45,Vector2(item.w,item.h)*45-Vector2(2,2))
		var group = 1 if item.slot<2 else (2 if item.slot<6 else 3)
		if not vault and category and (item.slot==9 or category!=group):
			paint_box(box,Color("#38303c"))
			continue
		equipment_cell(box,item,"",["inspect",item.id])
	if drag and Rect2(origin,Vector2(360,270)).has_point(point):
		var pos = ((point-origin)/45).floor()
		var footprint = Rect2(pos,Vector2(drag.w,drag.h))
		var valid = Rect2(0,0,8,6).encloses(footprint) and not (vault and drag.place==-1)
		for other in player.bag:
			if other.id==drag.id or (vault and other.place!=-2) or (not vault and other.place<0): continue
			var index = int(other.vaultCell if vault else other.place)
			if footprint.intersects(Rect2(index%8,index/8,other.w,other.h)): valid=false
		var preview_box = Rect2(origin+pos*45,footprint.size*45-Vector2(2,2))
		draw_rect(preview_box,MINT if valid else RED,false,2)

func draw_bag():
	for i in 4:
		button(Rect2(1027+i*91,92,89,32),["Всё","Оружие","Броня","Украш."][i],["filter",i],category==i)
	text_at(db.names[player.hero]+" · Ур. "+str(int(player.level)),777,115,17,GOLD,230,1)
	var gear = worn()
	for i in 9:
		var slot = [0,2,1,4,3,5,7,6,8][i]
		equipment_cell(Rect2(772+(i%3)*81,131+i/3*90,78,87),gear.get(slot,{}),db.moonSlots[slot],["wear",slot])
	grid(Vector2(1029,131),false)
	for i in 2:
		equipment_cell(Rect2(772+i*82,409,78,44),at_slot(-3-i),"",["belt",i])
		text_at(key_name("item"+str(i+1)),777+i*82,427,13,MINT)
	text_at("%d зол.   %d руды   %d лун." % [player.gold,player.ore,player.coins],950,437)
	button(Rect2(1230,410,158,40),"Сортировка",["cmd","sort"])
	var values = preview(gear)
	for i in 6:
		text_at(STATS[i]+"   "+value_text(values[i],i),775+i%3*208,477+i/3*24,15,PAPER)
	var item = item_by_id(selected)
	if player.vault:
		text_at("Личный сундук",773,539,20,GOLD,245,1,true)
		grid(Vector2(1029,520),true)
		if not item:
			text_at("%d зол. · %d руды" % [player.bank,player.storedOre],775,584,16,PAPER,240,1)
			button(Rect2(782,607,222,39),"Внести ресурсы",["cmd","deposit"])
			button(Rect2(782,655,222,39),"Забрать ресурсы",["cmd","withdraw"])
	else:
		button(Rect2(1030,705,355,44),"Перетащите вещь в сундук",["deposit_item"])
		text_at("Забрать можно у сундука на базе",1030,775,15,MUTED)
	if item:
		text_at(item_name(item),775,568,17,GOLD,240,1)
		var actions = []
		if item.place==-2: actions.append(["retrieve","Взять"])
		elif item.place==-1: actions.append(["remove","Снять"])
		else:
			actions.append(["drink","Выпить"] if item.slot==9 else ["equip","Надеть"])
			if item.place<=-3: actions.append(["unbelt","В рюкзак"])
			actions.append(["store","В сундук"])
			if item.place>=0 and player.room<0 and not item.starter: actions.append(["sell","Продать · "+str(int(item.price/2))])
			if item.place>=0 and player.room>=0: actions.append(["drop","Выбросить"])
		if player.room<0 and item.slot!=9 and item.place!=-2: actions.append(["forge","Перековать · 8 руды"])
		for i in actions.size():
			button(Rect2(779,579+41*i,230,37),actions[i][1],["cmd",actions[i][0],item.id])
	if player.combat:
		text_at("После боя · %d с" % player.combat,776,786,14,RED)

func draw_tree():
	var index = int(player.hero)*3+branch
	var rank = int(player.ranks[branch])
	text_at("Очки   %d" % player.points,1200,75,18,MINT)
	for i in 3:
		var line = db.moonBranches[int(player.hero)*3+i]
		button(Rect2(771+i*209,107,202,52),line[0]+"  "+str(int(player.ranks[i]))+"/20",["branch",i],branch==i)
	for i in 20:
		var node = db.nodes[player.hero][branch][i]
		var pos = Vector2(780+(i%2)*307,185+(i/2)*49)
		var help = node[0]+"\n"
		var count = 0
		for word in node[1].split(" "):
			if count+word.length()>35:
				help+="\n"
				count=0
			help+=word+" "
			count+=word.length()+1
		var can_learn = rank==i and player.points>0 and player.room<=0
		button(Rect2(pos,Vector2(300,42)),("%02d   "%(i+1))+node[0],["cmd","learn",branch,i],rank>i,can_learn,help)
	if player.room>0:
		text_at("Изучение на базе и в общем мире",788,720,17,MUTED)
	elif rank<20:
		button(Rect2(780,695,287,43),"Изучить · 1 очко",["cmd","learn",branch,rank],true,player.points>0)
	button(Rect2(1086,695,294,43),"Активная ветка" if player.active==branch else "Выбрать ветку",["cmd","select",branch],false,player.room<=0 and rank>0)
	if player.room<0:
		button(Rect2(780,750,287,37),"Руна · 6 лунных монет",["cmd","rune",branch],player.enchanted==branch,rank>0 and player.coins>=6)

func draw_shop():
	text_at("%d зол.   ·   %d лунных монет" % [player.gold,player.coins],785,129)
	text_at("Обновление  "+clock_text(player.stock),1170,129,16,GOLD)
	for i in player.shop.size():
		var item = player.shop[i]
		var box = Rect2(777,160+99*i,609,89)
		paint_box(box,Color("#211827"))
		icon(item,box.position+Vector2(47,44),64)
		text_at(item_name(item),873,box.position.y+36,20,Color(db.tierColors[item.rarity]))
		text_at("Ур. %d   ·   %s"%[item.level,db.names[item.hero] if item.hero>=0 else "Все классы"],873,box.position.y+64,15,MUTED)
		button(Rect2(1220,box.position.y+21,145,47),str(int(item.price))+(" лун." if item.lunar else " зол."),["cmd","buy",item.id],false,item.price<=(player.coins if item.lunar else player.gold))
		if box.has_point(point): tip=item_tip(item)
	button(Rect2(777,690,290,48),"Продать вещи",["panel","bag"])
	button(Rect2(1080,690,290,48),"Навыки и руны",["panel","tree"])

func own_tower():
	if player.room==0:
		for t in state.towers:
			if t.owner==player.flag and near(t.at)<=144: return t
	return {}

func draw_tower_menu():
	var t=own_tower()
	if not t:
		text_at("Войдите в кольцо своей башни",790,150)
		return
	text_at("Башня №%d   ·   %d лунных монет" % [t.number,player.coins],790,142,22,GOLD)
	button(Rect2(790,180,560,50),"Сундук · %d монет   /   обновление через %d с" % [t.stock,t.left],["cmd","chest"],false,t.stock>0 and near(t.at)<=62)
	for i in 2:
		var rank = int(t.building if i==0 else t.guardLevel)
		var cost = [0,6,12,0][rank]
		text_at(("Здание" if i==0 else "Гарнизон")+"  %d/3" % rank,790,310+i*160,22,GOLD)
		text_at("Доход и время захвата" if i==0 else "Здоровье, урон и состав стражи",790,342+i*160)
		button(Rect2(1110,286+i*160,230,49),"Максимум" if rank==3 else "Улучшить · %d монет"%cost,["cmd","fort" if i==0 else "guard"],false,rank<3 and player.coins>=cost)
	text_at("При потере башни оба уровня снижаются на один",790,640,17,MUTED)

var bindings = {"bag":KEY_I,"tree":KEY_TAB,"map":KEY_M,"interact":KEY_E,"cast":KEY_Q,"dash":KEY_SPACE,"aim":KEY_V,"focus":KEY_F,"item1":KEY_1,"item2":KEY_2}
var waiting_key = ""
func key_name(id):
	var code = int(bindings[id])
	if code<0: return "M"+str(-code-4)
	if code==KEY_SPACE: return "Пробел"
	return OS.get_keycode_string(code)

func panel():
	paint_box(PANEL)
	var titles={"bag":"Снаряжение","map":"Карта","tree":"Навыки","tower":"Улучшения","shop":"Торговец","options":"Управление"}
	text_at(titles[sheet],775,76,25,GOLD,-1,0,true)
	button(Rect2(1350,49,42,38),"×",["panel",""])
	match sheet:
		"bag": draw_bag()
		"tree": draw_tree()
		"shop": draw_shop()
		"tower": draw_tower_menu()
		"map":
			map_view(Rect2(780,112,600,600))
			text_at("Белая точка — герой   ·   Дом — база   ·   Квадрат — башня",780,752,16,MUTED)
		"options": draw_options()

func draw_options():
	var labels = ["Рюкзак","Навыки","Карта","Взаимодействие","Способность","Рывок","Наведение","Цель PvP","Предмет 1","Предмет 2"]
	var ids = bindings.keys()
	for i in ids.size():
		var id = ids[i]
		text_at(labels[i],790,135+43*i)
		button(Rect2(1100,110+43*i,260,36),"Нажмите клавишу…" if waiting_key==id else key_name(id),["bind",id])
	button(Rect2(790,562,576,40),"Наведение при открытой панели · "+("мышь" if panel_mouse else "авто"),["panel_aim"])
	button(Rect2(790,615,280,42),"Звук · "+("выкл" if AudioServer.is_bus_mute(0) else "вкл"),["sound"])
	button(Rect2(1086,615,280,42),"Полный экран · F11",["fullscreen"])
	text_at("Движение · WASD или стрелки. Можно назначить M4 и M5.",785,703,16,MUTED)
	if player:
		button(Rect2(790,734,575,44),"Завершить игру на этом ПК",["exit_match"])
