extends "res://World.gd"

var category := 0
var branch := 0
var option_tab := 0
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

const STATS = ["Здоровье","Урон","Скорость","Защита","Удар каждые","Откат навыка"]
const BONUSES = [{1:2},{3:1.5},{0:4,3:1.5},{0:9,3:1.5},{1:1,3:1.5},{2:4,3:1.5},{0:6},{1:1},{5:-0.25}]

func value_text(value,index):
	return String.num(value,2).trim_suffix(".0").replace(".",",")+["","","","%"," с"," с"][index]

func item_tip(item):
	var cls=db.names[item.hero] if item.hero>=0 else "Все классы"
	var wrong=item.hero>=0 and item.hero!=player.hero
	var rows=[[item_name(item),"",Color(db.tierColors[item.rarity])],
		["%s · %s · Ур. %d · %d×%d" % [db.tiers[item.rarity],cls,item.level,item.w,item.h],"",MUTED]]
	if wrong: rows.append(["Другой класс","",RED])
	if item.level>player.level: rows.append(["Нужен уровень %d"%item.level,"",RED])
	if item.slot==9:
		rows.append(["Восстанавливает 35 здоровья","",MINT])
		return rows
	var gear=worn()
	var before=preview(gear)
	var equipped=item.place==-1
	var displaced={}
	if equipped:
		gear.erase(int(item.slot))
	else:
		if item.heavy: displaced=gear.get(1,{})
		if item.slot==1 and gear.get(0,{}).get("heavy",false): displaced=gear[0]
		if displaced: gear.erase(int(displaced.slot))
		gear[int(item.slot)]=item
	var after=preview(gear)
	var bonuses=BONUSES[item.slot]
	var flat=[]
	for key in bonuses:
		var amount=bonuses[key]*(item.level+item.bonus)
		flat.append(STATS[key]+" "+("+" if amount>0 else "")+value_text(amount,key))
	rows.append([" · ".join(flat),"",MUTED if wrong else PAPER])
	if item.heavy: rows.append(["Обе руки · Урон ×1,25 · Интервал ×1,18","",MUTED if wrong else PAPER])
	rows.append(["","",BORDER])
	rows.append(["Надето" if equipped else "Если надеть","",GOLD])
	for i in 6:
		var a=after[i] if equipped else before[i]
		var b=before[i] if equipped else after[i]
		var same=value_text(a,i)==value_text(b,i)
		if same and not bonuses.has(i) and not (i==4 and item.heavy): continue
		var gain=b<a if i>=4 else b>a
		var color=MUTED if same or wrong else (MINT if gain else RED)
		rows.append([STATS[i],value_text(a,i)+" → "+value_text(b,i),color])
	if displaced: rows.append(["Снимется "+item_name(displaced),"",RED])
	return rows

func wear_block(item):
	if item.hero>=0 and item.hero!=player.hero: return "Предмет другого класса"
	if player.level<item.level: return "Нужен уровень %d"%item.level
	return ""

func forge_block():
	if player.forges>=3: return "Лимит перековок исчерпан"
	if player.combat: return "После боя · %d с"%player.combat
	if player.ore<8: return "Не хватает руды"
	return ""

func equipment_cell(area,item,title,action):
	var hovered = area.has_point(point)
	var edge = Color(db.tierColors[item.rarity]) if item else BORDER
	paint_box(area,Color("#372338") if hovered else Color("#211928"),GOLD if hovered or (item and item.id==selected) else edge)
	targets.append([area,action,item])
	if item:
		icon(item,area.get_center()-Vector2(0,8 if title else 0),minf(57,minf(area.size.x,area.size.y)-4))
		if hovered: card=item_tip(item)
	elif action[0]=="wear":
		var ghost={"hero":player.hero,"slot":action[1],"heavy":false}
		icon(ghost,area.get_center()-Vector2(0,8),48,Color(0.55,0.50,0.60,0.28))
	elif action[0]=="belt":
		text_at("1×1",area.position.x+29,area.position.y+28,14,MUTED)
		if hovered: tip="Зелье или аксессуар"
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
		var valid = Rect2(0,0,8,6).encloses(footprint)
		for other in player.bag:
			if other.id==drag.id or (vault and other.place!=-2) or (not vault and other.place<0): continue
			var index = int(other.vaultCell if vault else other.place)
			if footprint.intersects(Rect2(index%8,index/8,other.w,other.h)): valid=false
		var preview_box = Rect2(origin+pos*45,footprint.size*45-Vector2(2,2))
		draw_rect(preview_box,MINT if valid else RED,false,2)

func draw_bag():
	var tabs=["Все вещи","Оружие","Броня","Аксессуары"]
	var left=1029
	for i in 4:
		var width=[86,82,72,109][i]
		button(Rect2(left,92,width,32),tabs[i],["filter",i],category==i)
		left+=width+3
	text_at(db.names[player.hero]+" · Ур. "+str(int(player.level)),777,115,17,GOLD,230,1)
	var gear=worn()
	for i in 9:
		var slot=[0,2,1,4,3,5,7,6,8][i]
		var label="Обе руки" if slot==1 and gear.get(0,{}).get("heavy",false) else db.moonSlots[slot]
		equipment_cell(Rect2(772+(i%3)*81,131+i/3*90,78,87),gear.get(slot,{}),label,["wear",slot])
	grid(Vector2(1029,131),false)
	for i in 2:
		equipment_cell(Rect2(772+i*77,409,73,44),at_slot(-3-i),"",["belt",i])
		text_at(key_name("item"+str(i+1)),775+i*77,426,12,MINT)
	text_at("%d / %d опыта"%[player.xp,player.need],930,430,14,PAPER,127,1)
	bar(Rect2(938,438,110,4),player.xp/player.need,MINT)
	text_at("%d зол. · %d руды · %d ☾" % [player.gold,player.ore,player.coins],1061,437,14,GOLD,196,1)
	button(Rect2(1263,410,125,40),"Сортировка",["cmd","sort"])
	var values=preview(gear)
	for i in 6:
		var x=774+i%3*208
		var y=478+i/3*25
		text_at(STATS[i],x,y,15,PAPER)
		text_at(value_text(values[i],i),x,y,15,GOLD,192,2)
	draw_line(Vector2(774,511),Vector2(1387,511),BORDER)
	var item=item_by_id(selected)
	if player.vault:
		text_at("Личный сундук",773,539,19,GOLD,245,1,true)
		grid(Vector2(1029,520),true)
		if not item:
			text_at("%d зол. · %d руды" % [player.bank,player.storedOre],775,584,16,PAPER,240,1)
			button(Rect2(782,607,222,39),"Внести ресурсы",["cmd","deposit"],false,player.gold+player.ore>0)
			button(Rect2(782,655,222,39),"Забрать ресурсы",["cmd","withdraw"],false,player.bank+player.storedOre>0)
			text_at("Перетащите вещь между сетками",772,736,13,MUTED,246,1)
	else:
		var y=651 if item else 528
		button(Rect2(774,y,612,38),"Перетащите вещь сюда, чтобы отправить в сундук",["deposit_item"])
		text_at("Забрать можно на базе у сундука по "+key_name("interact"),775,y+63,15,MUTED,610,1)
	if item: draw_item_actions(item)

func draw_item_actions(item):
	var actions=[]
	var blocked=wear_block(item)
	if item.place==-2: actions.append(["retrieve","Взять",""])
	elif item.place==-1: actions.append(["remove","Снять",blocked])
	else:
		if item.slot==9:
			actions.append(["drink","Выпить","Полное здоровье" if player.hp>=player.max else ""])
		else: actions.append(["equip","Надеть",blocked])
		if item.place<=-3: actions.append(["unbelt","В рюкзак",""])
		elif item.slot>=6:
			for i in 2: actions.append(["belt","На "+key_name("item"+str(i+1)),"",i])
		actions.append(["store","В сундук",""])
		if item.place>=0 and player.room<0 and not item.starter:
			actions.append(["sell","Продать · %d"%int(item.price/2),""])
		if item.place>=0 and player.room>=0: actions.append(["drop","Выбросить",""])
	if player.room<0 and item.slot!=9 and item.place!=-2:
		actions.append(["forge","Ковка · 8 руды",forge_block()])
	var cols=2 if player.vault else 4
	var width=124 if player.vault else 154
	var y=565 if player.vault else 538
	text_at(item_name(item),774,y,15,Color(db.tierColors[item.rarity]),cols*width,1)
	for i in actions.size():
		var a=actions[i]
		var area=Rect2(774+i%cols*width,y+12+i/cols*40,width-5,36)
		button(area,a[1],["cmd",a[0],item.id,a[3] if a.size()>3 else 0],false,a[2]=="",a[2])

func node_center(n):
	var col=n%5 if n/5%2==0 else 4-n%5
	return Vector2(837+col*122,255+n/5*111)

func milestone_cost(n):
	if n>20 or n%5: return 0
	return int(state.get("prices",[3,6,9,12])[n/5-1])

func draw_tree():
	var rank=int(player.ranks[branch])
	var price=milestone_cost(rank+1)
	var can_study=player.points>0 and player.coins>=price
	text_at("%d очк."%player.points,1212,74,18,MINT,110,2)
	for i in 3:
		var title=db.moonBranches[int(player.hero)*3+i][0]
		var tab=Rect2(771+i*209,99,202,62)
		button(tab,"",["branch",i],branch==i,true,title+"\n"+db.nodes[player.hero][i][0][1])
		text_at(title,tab.position.x,125,17,GOLD,202,1)
		var status="%d / 20"%player.ranks[i]
		if player.active==i: status+=" · "+key_name("cast")
		if player.enchanted==i: status+=" · Руна"
		text_at(status,tab.position.x,148,14,MINT if i==player.active else PAPER,202,1)
	var next="Ветка завершена" if rank==20 else "Далее · "+db.nodes[player.hero][branch][rank][0]
	text_at(next,778,199,17,GOLD)
	text_at("В запасе · %d лунных монет"%player.coins,1070,199,15,MUTED,312,2)
	for i in range(1,20):
		var a=node_center(i-1)
		var b=node_center(i)
		var ink=MINT if i<rank else (GOLD if i==rank else Color("#624651"))
		draw_line(a,b,ink,2)
		if a.x!=b.x:
			var mid=(a+b)/2
			var dx=signf(b.x-a.x)
			draw_polyline(PackedVector2Array([mid+Vector2(-4*dx,-4),mid+Vector2(2*dx,0),mid+Vector2(-4*dx,4)]),ink,2)
	for i in 20:
		var node=db.nodes[player.hero][branch][i]
		var pos=node_center(i)
		var area=Rect2(pos-Vector2(57,27),Vector2(114,89))
		var ink=MINT if i<rank else (GOLD if i==rank else MUTED)
		var major=(i+1)%5==0
		draw_circle(pos,24,INK)
		if i==rank: draw_circle(pos,26+sin(clock*3)*2,Color(GOLD,0.32),false,2)
		draw_circle(pos,20,Color("#24473e") if i<rank else (Color("#71343c") if i==rank else Color("#281e30")))
		draw_circle(pos,20,PAPER if area.has_point(point) else ink,false,2)
		if major: draw_arc(pos,24,0,TAU,5,ink,2)
		caption("✓" if rank>i else str(i+1),pos+Vector2(0,6),ink,17)
		var lines=wrapped(node[0],110,14)
		for j in lines.size():
			var y=pos.y+29+j*17
			draw_rect(Rect2(pos.x-55,y,110,17),INK)
			text_at(lines[j],pos.x-55,y+13,14,ink,110,1)
		if major:
			var cost=milestone_cost(i+1)
			caption("%d ☾"%cost,pos+Vector2(35,-14),GOLD if rank<=i else MINT,13)
		if area.has_point(point):
			var status="Изучено" if rank>i else ("Следующий узел" if rank==i else "Требуется узел %d"%i)
			tip="%02d · %s\n%s\nСила +3%% · Откат −0,11 с\n%s"%[i+1,node[0],node[1],status]
			if rank<=i: tip+="\nЦена · 1 очко"+(" и %d ☾"%milestone_cost(i+1) if major else "")
		if rank==i and can_study: targets.append([area,["cmd","learn",branch,i]])
	if rank<20:
		button(Rect2(779,685,292,44),"Изучить · 1 очко"+(" + %d ☾"%price if price else ""),["cmd","learn",branch,rank],true,can_study,"Соберите монеты в своей башне" if player.coins<price else "")
	button(Rect2(1084,685,296,44),"Активная ветка" if player.active==branch else "Выбрать ветку",["cmd","select",branch],false,rank>0 and player.active!=branch)
	if player.room<0:
		var rune=player.enchanted==branch
		button(Rect2(779,741,601,42),"Руна установлена · +20%" if rune else "Усилить руной · 6 лунных монет",["cmd","rune",branch],rune,not rune and rank>0 and player.coins>=6,"Руна ветки\nУсиливает активный приём на 20%. Заменяет прежнюю руну.")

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
		if box.has_point(point): card=item_tip(item)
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
		var detail=["Доход за 90 с · 6 / 10 / 16 монет","Захват · 12 / 18 / 24 с"] if i==0 else ["Здоровье · 100 / 135 / 170%    Урон · 14 / 20 / 26","II · Маг-целитель       III · Элитный страж"]
		for j in 2: text_at(detail[j],790,366+i*160+j*27,17,PAPER if not j else MUTED)
		button(Rect2(1110,286+i*160,230,49),"Максимум" if rank==3 else "Улучшить · %d монет"%cost,["cmd","fort" if i==0 else "guard"],false,rank<3 and player.coins>=cost)
	text_at("При потере башни оба уровня снижаются на один",790,640,17,MUTED)

const DEFAULT_KEYS = {"up":KEY_W,"left":KEY_A,"down":KEY_S,"right":KEY_D,"bag":KEY_I,"tree":KEY_TAB,"map":KEY_M,"interact":KEY_E,"cast":KEY_Q,"dash":KEY_SPACE,"aim":KEY_V,"focus":KEY_F,"item1":KEY_1,"item2":KEY_2}
var bindings = DEFAULT_KEYS.duplicate()
var waiting_key = ""
func key_name(id):
	var code = int(bindings[id])
	if code<0: return "M"+str(-code-4)
	if code==KEY_SPACE: return "Пробел"
	return OS.get_keycode_string(code)

func panel():
	var height={"tower":660,"shop":728,"help":650,"dev":725}.get(sheet,770)
	if sheet=="map": height=86+map_size(614).y
	if sheet=="bag" and not player.vault:
		height=700 if item_by_id(selected) else 590
	var box=Rect2(PANEL.position,Vector2(PANEL.size.x,height))
	draw_rect(box.grow(5),Color("#08051088"))
	paint_box(box)
	draw_line(box.position,box.position+Vector2(box.size.x,0),Color("#cc935a"),2)
	var titles={"dev":"Режим разработчика","bag":"Снаряжение","map":"Убежище" if player.get("room",0)<0 else ("Полигон" if player.get("room",0)>0 else "Земли Луны"),"tree":"Древо навыков","tower":"Улучшения","shop":"Торговец","options":"Настройки","help":"Охота под Луной"}
	text_at(titles[sheet],775,76,25,GOLD,-1,0,true)
	button(Rect2(1350,49,42,38),"×",["panel",""])
	match sheet:
		"bag": draw_bag()
		"tree": draw_tree()
		"shop": draw_shop()
		"tower": draw_tower_menu()
		"map": map_view(Rect2(Vector2(774,100),map_size(614)))
		"dev": draw_developer()
		"options": draw_options()
		"help": draw_help()

var dev_slot:=0
var dev_tier:=0
var dev_class:=0
var dev_level:=0

func item_level():
	return dev_level if dev_level else mini(100,int(player.level))

func draw_developer():
	if not state.get("developer",false): return
	text_at("Уровень героя · %d"%player.level,782,130,19,PAPER)
	for i in 3:
		var step=[1,5,10][i]
		button(Rect2(1045+i*114,100,103,43),"+%d"%step,["cmd","devLevel",step],false,player.level<100)
	draw_line(Vector2(780,166),Vector2(1380,166),BORDER)
	text_at("Класс предмета",782,209,17,PAPER)
	button(Rect2(1045,180,48,40),"‹",["dev_class",-1])
	text_at(db.names[dev_class],1095,207,18,GOLD,230,1)
	button(Rect2(1327,180,48,40),"›",["dev_class",1])
	for i in 11:
		var item={"hero":dev_class if i<6 or i==10 else -1,"slot":0 if i==10 else i,"heavy":i==10}
		var box=Rect2(782+i%6*100,245+i/6*89,93,81)
		var title="Двуручное" if i==10 else db.moonSlots[i]
		button(box,"",["dev_slot",i],dev_slot==i,true,item_name(item))
		icon(item,box.get_center()-Vector2(0,9),48)
		text_at(title,box.position.x,box.end.y-7,13,PAPER,93,1)
	var potion=dev_slot==9
	text_at("Редкость",782,459,17,PAPER)
	for i in 5:
		var box=Rect2(782+i*120,474,115,41)
		button(box,"",["dev_tier",i],i==(0 if potion else dev_tier),not potion)
		text_at(db.tiers[i],box.position.x,500,14,Color(db.tierColors[i]),115,1)
	text_at("Уровень вещи · %d"%(1 if potion else item_level()),782,565,17,PAPER)
	for i in 5:
		var step=[-10,-1,0,1,10][i]
		var label="Герой" if step==0 else "%+d"%step
		button(Rect2(1022+i*72,537,67,40),label,["dev_level",step],step==0 and dev_level==0,not potion)
	var chosen={"hero":dev_class if dev_slot<6 or dev_slot==10 else -1,"slot":0 if dev_slot==10 else dev_slot,"heavy":dev_slot==10}
	text_at(item_name(chosen),782,630,18,Color(db.tierColors[0 if potion else dev_tier]),592,1)
	button(Rect2(782,660,592,54),"Добавить в рюкзак",["dev_give"],true)

func draw_help():
	var steps=[
		["Первые шаги","Подойдите к левой двери и нажмите %s. Атаки автоматические. Собирайте кристаллы опыта, вещи подбирайте по %s."%[key_name("interact"),key_name("interact")]],
		["Развитие","Открывайте ветки по %s в любой зоне. Каждые 5 узлов нужны монеты башен. На 3-м уровне идите в правую дверь базы."%key_name("tree")],
		["Снаряжение","%s открывает рюкзак. Отправлять вещи в сундук можно отовсюду. Забирайте их на базе. Быстрые слоты — %s и %s."%[key_name("bag"),key_name("item1"),key_name("item2")]],
		["Бой и жизни","%s переключает прицел, %s выбирает противника в авторежиме. После трёх возрождений смерть окончательна. При гибели теряется четверть золота и руды вне сундука."%[key_name("aim"),key_name("focus")]],
		["Победа","Уничтожьте гарнизон и удерживайте кольцо башни. Собирайте монеты и доведите все башни и гарнизоны до III уровня и удерживайте их 60 с или останьтесь последним в живых."]]
	var y=126
	for step in steps:
		text_at(step[0],784,y,19,GOLD)
		for line in wrapped(step[1],590):
			y+=24
			text_at(line,784,y,16,PAPER)
		y+=42
	if state.solo: button(Rect2(783,610,590,44),"Вернуться в лобби",["back"])

func draw_options():
	for i in 2:
		button(Rect2(780+i*304,109,292,44),["Управление","Звук и эффекты"][i],["options_tab",i],option_tab==i)
	if option_tab==0:
		var labels=["Вверх","Влево","Вниз","Вправо","Рюкзак","Навыки","Карта","Действие","Способность","Рывок","Наведение","Цель PvP","Предмет 1","Предмет 2"]
		var ids=bindings.keys()
		for i in ids.size():
			var id=ids[i]
			var x=784+(i%2)*303
			var y=207+i/2*49
			text_at(labels[i],x,y)
			button(Rect2(x+141,y-26,141,37),"Нажмите…" if waiting_key==id else key_name(id),["bind",id])
		button(Rect2(783,542,592,40),"Обычное наведение · "+("мышь" if aim_mouse else "авто"),["main_aim"])
		button(Rect2(783,591,592,40),"При открытой панели · "+("мышь" if panel_mouse else "авто"),["panel_aim"])
		text_at("Поддерживаются M4 и M5. Стрелки всегда управляют движением.",783,661,15,MUTED)
		button(Rect2(783,680,287,38),"Восстановить клавиши",["defaults"])
		button(Rect2(1082,680,293,38),"Миникарта · "+("слева" if map_left else "справа"),["map_side"])
	else:
		var names=["Бой и голоса","Музыка","Окружение","Яркость вспышек","Тряска камеры"]
		var keys=preferences.keys()
		for i in keys.size():
			var y=219+i*78
			var key=keys[i]
			var value=preferences[key]
			text_at(names[i],786,y,18,PAPER)
			button(Rect2(990,y-27,42,40),"−",["adjust",key,-5],false,value>0)
			bar(Rect2(1045,y-12,186,10),value/100.0,MINT)
			text_at("%d%%"%value,1242,y,16,GOLD,62,1)
			button(Rect2(1325,y-27,42,40),"+",["adjust",key,5],false,value<100)
		button(Rect2(783,600,284,46),"Звук · "+("выкл" if AudioServer.is_bus_mute(0) else "вкл"),["sound"])
		button(Rect2(1082,600,292,46),"Полный экран · F11",["fullscreen"])
	if player:
		button(Rect2(783,738,592,44),"Завершить матч для всех" if net.host_pid>0 else "Выйти из матча",["exit_match"])
