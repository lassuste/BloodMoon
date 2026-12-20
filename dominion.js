'use strict';
const moonPanel=$('moonPanel'), moonHud=$('moonHud');
const moonFlags=['#65e2cf','#ff755f','#a3acff','#ffbf55','#bbef73','#e193ff','#ff8abb','#70c1ff'];
const moonSigns='◆✦▲✚●✶⬟■';
const moonBranches=[
 ['Снайпер','Прицельный выстрел','Метка на 4 с','Пробитие цели','Усиленная метка'],
 ['Ловчий','Растяжка на 7 с','Замедление','Шире зона','Вторая ловушка'],
 ['Застрельщик','Веер из семи стрел','Ускорение после рывка','Сильнее залп','Ответный залп после рывка'],
 ['Пиромант','Вспышка огня','Ожог на 3 с','Сильнее горение','Взрыв горящих целей'],
 ['Огненный рубеж','Стена пламени','Шире огонь','Сильнее ожог','Второй рубеж'],
 ['Чародейская защита','Барьер','Дольше защита','Усиленный барьер','Ответная волна'],
 ['Штурмовик','Таран с ударом','Ответ после рывка','Сильнее удар','Добивание после тарана'],
 ['Щитоносец','Блок серии атак','Ответный удар','Дольше блок','Отражение урона'],
 ['Дуэлянт','Парирование','Контрудар','Дольше окно','Усиленное отражение'],
 ['Тень','Скрытность и скорость','Удар из тени','Дольше скрытность','Ускорение на выходе'],
 ['Алхимик','Облако яда','Отравление','Накопление яда','Долгий яд после выхода'],
 ['Преследователь','Метка и ускорение','Бонус против раненых','Усиление метки','Уход после добивания'],
 ['Ледяное копьё','Выстрел льдом','Сквозное копьё','Сильнее удар','Раскол на три осколка'],
 ['Метель','Ледяной вихрь','Расширение','Замедление группы','Долгий холод'],
 ['Ледяной панцирь','Блок и холод','След после рывка','Дольше блок','Ускорение при попадании'],
 ['Цепь','Цепной разряд','Ещё одна цель','Ещё одна цель','Бонус за плотную группу'],
 ['Грозовая метка','Грозовая зона','Повторные разряды','Сильнее разряды','Тройной финальный удар'],
 ['Громовой рывок','Прыжок с разрядом','Усиление удара','Сброс рывка','Ускорение при приземлении']
];
const moonSlots=['Оружие','Вторая рука','Шлем','Корпус','Перчатки','Сапоги','Амулет','Кольцо I','Кольцо II','Зелье'];
const moonWeapons=['Короткий лук','Огненный жезл','Меч','Парные кинжалы','Ледяной посох','Грозовой молот'];
const moonSets=['Лёгкая кожа','Мантия ученицы','Кольчуга','Тёмная кожа','Тёплая мантия','Походная броня'];
const moonOptions={};
let pane='',chosen=0,dragID=0,moonAim=[0,0],moonCamera={x:0,y:0,k:1},moonVersion=0,moonCache='',moonHudCache='';
const manualAim=()=>!!moonOptions[pane?'paneAim':'aim'];
function moonSet(id,n){
 const was=manualAim();moonOptions[id]=+n;
 prefs.set('moon.'+id,String(n));
 if(was!==manualAim())moonAim=[0,0];
 $('moon-'+id).value=n
}
for(const [id,title,start] of [['aim','Наведение',0],['paneAim','Наведение при открытом окне',0],['fight','Бой',70],['ambient','Окружение',45],['music','Музыка',25],['flash','Вспышки',65],['shake','Тряска камеры',25]]){
 const row=document.createElement('label');
 row.textContent=title;
 const input=document.createElement(start?'input':'select');
 if(start)input.type='range';
 else ['Автонаведение','Наведение мышкой'].forEach((v,i)=>input.add(new Option(v,i)));
 input.id='moon-'+id;row.append(input);$('moonSettings').append(row);
 moonSet(id,prefs.get('moon.'+id)??start);
 input.oninput=()=>moonSet(id,input.value)
}
$('domStart').onclick=()=>{send('option',{name:'mode',choice:7});send('start')};
function moonWalk(){
 if(!me?.hp||state.phase!==2)return;
 send('walk',{round:state.round,...movement(),rule:+manualAim(),slot:moonAim[0],level:moonAim[1]})
}
function moonCmd(name,choice=0,slot=0){
 if(!me?.hp||state.phase!==2)return;
 if(name==='dash'||name==='cast')moonWalk();
 send('moon',{round:state.round,version:moonVersion++,name,choice,slot})
}
function moonOpen(id){
 const was=manualAim();pane=pane===id?'':id;
 if(was!==manualAim())moonAim=[0,0];
 moonCache='';chosen=dragID=0;moonUI()
}
function moonAt(at){return Math.hypot(me.x-at[0],me.y-at[1])}
function moonFocus(){
 const others=state.units.filter(u=>u.sprite<6&&u.room===0&&u.id!==me.id&&moonAt(u.at)<=680).sort((a,b)=>moonAt(a.at)-moonAt(b.at));
 moonCmd('focus',me.target?0:others[0]?.id||0)
}
function moonNearby(){
 const tower=!me.room&&state.towers.find(t=>moonAt(t.at)<=144);
 const item=state.loot.filter(i=>i.room===me.room&&moonAt(i.at)<=95).sort((a,b)=>moonAt(a.at)-moonAt(b.at))[0];
 const event=!me.room&&state.encounter?.at&&moonAt(state.encounter.at)<=100&&!state.encounter.used;
 let door=me.room<0?moonAt([-255,0])<105?'На полигон':moonAt([255,0])<105?'В общий мир':'':moonAt(me.room?[0,260]:me.home)<105?'На базу':'';
 if(door)return ['door',door];
 if(tower&&tower.owner===me.flag&&tower.stock&&moonAt(tower.at)<=62)return ['chest','Забрать ☾ '+tower.stock];
 if(event)return ['event',['Защитить','Закрыть','Забрать','Реликвия','Амулет · 30 з.'][state.encounter.kind]];
 if(item)return ['take',item.gear?moonItem(item.gear):'Ресурсы',item.id];
 if(tower&&tower.owner===me.flag)return ['tower','Улучшения'];
 if(me.room<0&&moonAt([0,-118])<95)return ['shop','Торговец'];
}
function moonAction(id){
 if(['map','bag','tree','shop','tower','help',''].includes(id))moonOpen(id);
 else if(id==='aim'){
  moonSet(pane?'paneAim':'aim',+!manualAim());moonWalk();moonUI()
 }else if(id==='focus'&&!manualAim())moonFocus();
 else if(id==='interact'){
  const n=moonNearby();
  if(!n)return toast(me.room<0?'Подойдите к двери или торговцу':'Нет объектов рядом');
  if(['tower','shop'].includes(n[0]))moonOpen(n[0]);else moonCmd(n[0],n[2])
 }else if(id==='item1'){
  const potion=me.bag.find(i=>i.slot===9&&i.place>=0);
  if(potion)moonCmd('drink',potion.id);else toast('Нет зелий')
 }else if(id==='ability'||id==='dash')moonCmd(id==='ability'?'cast':id)
}
function moonKey(e){
 if(e.code==='Escape'){moonOpen('');return}
 if(state.phase===5)return;
 const id=Object.keys(bindings).find(k=>bindings[k].includes(e.code));
 if(!id)return;
 e.preventDefault();if(e.repeat)return;
 keys[e.code]=true;
 if(['up','down','right','left'].includes(id))moonWalk();else moonAction(id)
}
function moonPointer(e){
 const {x,y,k}=moonCamera;
 return [Math.round((e.clientX-x)/k-me.x),Math.round((e.clientY-y)/k-me.y)]
}
arena.addEventListener('pointermove',e=>{if(state?.realm&&me&&manualAim())moonAim=moonPointer(e)});
addEventListener('blur',()=>{moonAim=[0,0];if(state?.realm)moonWalk()});
function moonClick(e){
 if(e.button!==0||!me||state.phase===5)return;
 const [x,y]=moonPointer(e);
 if(manualAim()){moonAim=[x,y];moonWalk();return}
 const target=state.units.find(u=>u.sprite<6&&!u.room&&u.id!==me.id&&Math.hypot(u.at[0]-me.x-x,u.at[1]-me.y-y-16)<35);
 moonCmd('focus',target?.id||0)
}
function leaveRealm(){
 resetKeys();state=prev=me=null;lastPhase=-1;lastUI='';pane='';
 moonPanel.hidden=moonHud.hidden=true;document.body.classList.remove('dominion')
}
function acceptRealm(s){
 const fresh=!state?.realm||state.round!==s.round||state.me!==s.me;
 if(fresh){
  resetKeys();$('close').click();lastUI=moonCache=moonHudCache=pane='';chosen=dragID=0;moonAim=[0,0];
  document.body.classList.toggle('dominion',!!s.me);document.body.classList.toggle('play',!!s.me);
  $('lobby').hidden=true;$('setup').hidden=!!s.me;
  moonPanel.hidden=true;moonHud.hidden=$('match').hidden=!s.me;
  $('join').disabled=$('practice').disabled=true;$('join').textContent='Идёт охота · ждите лобби'
 }
 prev=fresh?null:state;state=s;me=s.self;arrived=performance.now();
 if(s.msg&&prev?.msg!==s.msg)toast(s.msg);
 if(!me)return;
 moonVersion=me.revision;
 const old=prev?.self;
 if(s.phase===5&&prev?.phase!==5)$('close').click();
 if(!me.hp||s.phase===5||old&&old.room!==me.room){
  pane='';moonAim=[0,0];dragID=0
 }
 if(me.note&&me.notice!==old?.notice)toast(me.note,1800);
 moonSound(s,prev);moonUI()
}
function moonItem(i){
 if(!i.slot)return i.heavy?['Длинный лук','Посох пламени','Двуручный клинок','Глефа','Кристальный посох','Боевой молот'][i.hero]:moonWeapons[i.hero];
 if(i.slot===1)return i.hero===3?'Кинжал':'Щит';
 return moonSlots[i.slot]+(i.slot<6?' · '+moonSets[i.hero]:'')
}
const moonPower=i=>i?i.level+i.bonus:0;
const moonEquip=s=>me.bag.find(i=>i.slot===s&&i.place===-1);
function moonInfo(i){
 const p=moonPower(i),equipped=moonEquip(i.slot),diff=p-moonPower(equipped);
 const props=['Удар +'+p*2,'Броня +'+p,'HP +'+p*4,'HP +'+p*9,'Удар +'+p,'Скорость +'+p*4,'HP +'+p*6,'Удар +'+p,'Откат −'+p*.25+' с','Лечение 35 HP'];
 return `<b>${moonItem(i)}${i.rare?' ✧':''}</b> · ${i.hero<0?'Все классы':names[i.hero]}
 <small>${moonSlots[i.slot]} · ${i.w}×${i.h} · Ур. ${i.level} · Требуется ${i.level} ур.</small>
 ${props[i.slot]}${i.slot>1&&i.slot<6?' · Броня +'+p:''}${i.heavy?' · +25% урона, пауза +18%, обе руки':''}
 ${i.place!==-1&&i.slot<9?' · Сила '+(diff>=0?'+':'')+diff+(i.heavy&&moonEquip(1)?' · снимет вторую руку':i.slot===1&&moonEquip(0)?.heavy?' · снимет оружие':''):''}`
}
const mb=(name,title,id=0,disabled=false,extra='')=>`<button data-op="${name}" data-id="${id}" ${disabled?'disabled':''} ${extra}>${title}</button>`;
function moonPack(){
 const base=me.room<0,items=me.bag,i=items.find(a=>a.id===chosen);
 function tile(v,k){
  const grid=k===undefined;
  const pos=grid?`style="grid-area:${1+Math.floor(v.place/8)} / ${1+v.place%8} / span ${v.h} / span ${v.w}"`:'';
  const text=grid?'⚔◈♜♛✊♟♦○○✚'[v.slot]:moonSlots[k]+(v?' +'+moonPower(v):k===1&&moonEquip(0)?.heavy?' ×':' —');
  return mb('inspect',text,v?.id||0,!v,`class="${v?.rare?'rare':''} ${i&&v===i?'chosen':''}" title="${v?moonItem(v):moonSlots[k]}" draggable="${!!v}" ${grid?'':'data-slot="'+k+'"'} ${pos}`)
 }
 const cells=Array.from({length:48},(_,j)=>`<div data-cell="${j}" style="grid-area:${1+Math.floor(j/8)} / ${1+j%8}"></div>`).join('');
 return `<small>${me.combat?'Смена через '+me.combat+' с':'Выберите предмет или перетащите в слот'}</small>
 <div class="worn">${moonSlots.slice(0,9).map((_,k)=>tile(moonEquip(k),k)).join('')}</div>
 <div class="gridBag">${cells}${items.filter(a=>a.place>=0).map(v=>tile(v)).join('')}</div>
 ${i?'<article>'+moonInfo(i)+'<br>'+(
 i.place===-2?mb('retrieve','Взять',i.id):
 (i.place===-1?mb('remove','Снять',i.id,me.combat):i.slot===9?mb('drink','Выпить',i.id):mb('equip','Надеть',i.id,me.combat||i.level>me.level||i.hero>=0&&i.hero!==me.hero))+
 (base&&i.slot!==9?mb('forge','Перековать · 8 руды',i.id,me.combat||me.ore<8||me.forges>=3):'')+
 (i.place>=0?base?mb('store','В сундук',i.id)+mb('sell','Продать · '+Math.floor(i.price/2),i.id,i.starter):mb('drop','Выбросить',i.id):''))+'</article>':''}
 ${base?'<b>Сундук · '+me.bank+' золота · '+me.storedOre+' руды</b><br>'+mb('deposit','Внести всё')+mb('withdraw','Забрать всё')+'<br>'+items.filter(a=>a.place===-2).map(v=>mb('inspect',moonItem(v),v.id)).join(''):''}`
}
moonPanel.ondragstart=e=>{dragID=+e.target.dataset.id;e.dataTransfer.setData('text/plain',String(dragID))};
moonPanel.ondragover=e=>e.preventDefault();
moonPanel.ondragend=()=>dragID=0;
moonPanel.ondrop=e=>{
 e.preventDefault();
 const i=me.bag.find(v=>v.id===dragID),d=e.target.dataset;dragID=0;
 if(!i)return;
 if(d.cell!==undefined)moonCmd(i.place===-1?'removeAt':'move',i.id,+d.cell);
 if(+d.slot===i.slot&&i.place>=0)moonCmd('equip',i.id)
};
function moonTree(){
 const lock=me.room>=0;
 return `Очки · <b>${me.points}</b> · Уровень ${me.level}<small>${lock?'Покупка и выбор только на базе':'Первые 4 узла по 1 очку, последний за 2. Требуется предыдущий.'} Каждый ранг усиливает приём на 12% и сокращает откат на 0,45 с до 8 с. Урон по героям 48%.</small>`+
 me.ranks.map((n,k)=>{
  const [name,first,second,third,last]=moonBranches[me.hero*3+k],active=me.active===k,cost=n===4?2:1;
  return `<article class="${active?'on':''}"><b>${name}</b> · ${n}/5 ${active?'· '+keyFor('ability'):''} ${me.enchanted===k?'☾':''}
  <ol class="moonNodes">${[first,second,third,'Быстрее восстановление',last].map((s,j)=>
   '<li class="'+(n>j?'owned':n===j?'next':'')+'"><span>'+(n>j?'✓':j+1)+'</span>'+s+'</li>').join('')}</ol>
  ${n<5?mb('learn','Открыть '+(n+1)+' · '+cost+' оч.',k,lock||me.points<cost):''}
  ${n&&!active?mb('select','Выбрать',k,lock):''}
  ${n&&me.enchanted!==k?mb('rune','Руна +20% · 6 ☾',k,lock||me.coins<6):''}</article>`
 }).join('')+'<small>Активна одна руна. Открытие узла выбирает ветку.</small>'
}
function moonShop(){
 return `Товары сменятся через <b>${timeFmt(me.stock*1000)}</b>${me.shop.map(i=>'<article>'+moonInfo(i)+'<br>'+mb('buy','Купить · '+i.price+(i.lunar?' ☾':' золота'),i.id,i.price>(i.lunar?me.coins:me.gold))+'</article>').join('')}
 ${mb('bag','Сундук и продажа')+mb('tree','Руны и навыки')}`
}
function moonTower(){
 const t=state.towers.find(b=>b.owner===me.flag&&moonAt(b.at)<=144);
 if(!t)return 'Подойдите к своей башне';
 return `<b>Сундук · ${t.stock} ☾</b> · пополнение через ${t.left} с
 ${mb('chest','Забрать',0,!t.stock||moonAt(t.at)>62)}
 <article>Здание · ${t.building}/3<small>Доход 6 / 10 / 16 ☾ · захват 12 / 18 / 24 с</small>
 ${moonUpgrade('fort',t.building)}</article>
 <article>Гарнизон · ${t.guardLevel}/3<small>+35% здоровья и сильнее удар. На втором уровне шаман, на третьем элитный страж.</small>
 ${moonUpgrade('guard',t.guardLevel)}</article>При потере башни оба уровня снизятся на один.`
}
function moonUpgrade(id,n){return n===3?'Максимум':mb(id,'Улучшить · '+6*n+' ☾',0,me.coins<6*n)}
function moonResults(){
 const win=state.scores.find(p=>p.id===state.winner);
 return `<section class="moonBox"><h3>${win?win.name+' · '+(state.result==='towers'?'Все башни':'Последний в живых'):'Ничья'}</h3>
 ${state.scores.map(p=>`<article><b style="color:${moonFlags[p.flag]}">${moonSigns[p.flag]} ${p.name}</b> · ${names[p.hero]} ${p.level} ур. · ${p.outOfPlay?'Выбыл · '+(p.cause||'Выход'):p.hearts+' ♥'}
 <small>Захваты ${p.captures} · Победы в PvP ${p.frags} · События ${p.events}</small>
 <details><summary>Навыки и снаряжение</summary>${p.ranks.map((r,j)=>moonBranches[3*p.hero+j][0]+' '+r).join(' · ')}<br>${p.gear.map(i=>moonItem(i)+' +'+moonPower(i)).join(' · ')}</details></article>`).join('')}
 ${state.host===me.id?mb('rematch','Реванш')+mb('back','В лобби'):mb('leave','Покинуть матч')}</section>`
}
function moonUI(){
 if(!me)return;
 const near=moonNearby(),tower=!me.room&&state.towers.find(t=>t.owner===me.flag&&moonAt(t.at)<=144);
 const key=(id,title,active=false)=>mb(id,`<kbd>${keyFor(id)}</kbd> ${title}`,0,false,active?'class="on"':'');
 let html='';
 if(state.phase===5){
  if(moonHudCache!==state.round+'end'+state.host){
   moonHud.innerHTML=moonResults();moonHudCache=state.round+'end'+state.host
  }
  moonPanel.hidden=true;return
 }
 if(!me.hp)html=`<div class="moonBox"><h3>${me.outOfPlay?'Вы выбыли':'Возрождение через '+me.revive+' с'}</h3>${me.cause} · Осталось героев ${state.alive}<br>${me.outOfPlay?mb('leave','Покинуть матч'):''}</div>`;
 else html=`<div id="moonDock">${me.room<0?mb('shop','Торговец'):key('ability',me.cast?me.cast+' с':moonBranches[3*me.hero+me.active][0])}
 ${key('dash',me.dash?me.dash+' с':'Рывок')}${key('tree','Навыки'+(me.points?' +'+me.points:''),pane==='tree'||me.points)}
 ${key('bag','Рюкзак',pane==='bag')}${key('map','Карта',pane==='map')}${key('aim',manualAim()?'Мышь':'Авто')}
 ${!manualAim()&&!me.room?key('focus',me.target?'Снять':'Цель'):''}
 ${tower?mb('tower','Башня'):''}${near?.[0]==='event'&&!state.encounter.kind?mb('event','Перехватить',1):''}</div>`;
 if(html!==moonHudCache){moonHud.innerHTML=moonHudCache=html}
 moonPanel.hidden=!pane;
 if(!pane||dragID)return;
 const titles={tree:'Древо · '+names[me.hero],bag:'Снаряжение',map:'Земли Луны',shop:'Торговец',tower:'Башня',help:'Охота под Луной'};
 const content={tree:moonTree,bag:moonPack,shop:moonShop,tower:moonTower,
 map:()=>'<canvas id="moonMap" width="370" height="370"></canvas><small>Белая точка — вы · квадрат — башня · ромб — событие. Обзор дают герой, свои башни и вход с базы.</small>',
 help:()=>`<article>${walkKeys()} · движение. ${keyFor('interact')} · дверь, предмет, событие или сундук. Выход слева ведёт на полигон. На 3-м уровне вернитесь к правой двери.</article>
 <article>Зачистите гарнизон и удерживайте кольцо. Заберите монеты в центре. Захватите все башни одновременно или останьтесь последним в живых.</article>
 <article>После третьей смерти есть ещё одна попытка. При смерти теряется четверть золота и руды вне сундука. Проклятие снижает урон на 10% на 45 с.</article>
 <article>${keyFor('item1')} · зелье. ${keyFor('focus')} или щелчок по врагу · цель PvP. Режим при открытой панели настраивается отдельно. Движение и бой продолжаются.</article>${state.solo?mb('back','Вернуться в лобби'):mb('leave','Покинуть матч')}`};
 const next=`<div style="float:right">${mb('close','✕')}</div><h3>${titles[pane]}</h3>${content[pane]()}`;
 if(next!==moonCache){
  const scroll=moonCache?moonPanel.scrollTop:0;
  moonPanel.innerHTML=moonCache=next;moonPanel.scrollTop=scroll
 }
}
for(const parent of [moonPanel,moonHud])parent.onclick=e=>{
 const b=e.target.closest('button');if(!b||b.disabled)return;
 const op=b.dataset.op,n=+b.dataset.id;
 if(op==='inspect'){chosen=n;moonUI()}
 else if(op==='close')moonOpen('');
 else if(['leave','back','rematch'].includes(op))send(op,{round:state.round});
 else if(op in bindings||['shop','tower'].includes(op))moonAction(op);
 else moonCmd(op,n,op==='learn'?me.ranks[n]:0)
};
