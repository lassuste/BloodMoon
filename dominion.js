'use strict';
const moonPanel=$('moonPanel'), moonHud=$('moonHud');
const moonFlags=['#65e2cf','#ff755f','#a3acff','#ffbf55','#bbef73','#e193ff','#ff8abb','#70c1ff'];
const moonSigns='◆✦▲✚●✶⬟■';
const moonBranches=[
 ['Снайпер','Точный выстрел','Метка на 4 с','Пробитие цели','Усиленная метка'],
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
 ['Преследователь','Метка и ускорение','Бонус против раненых','Долгая метка','Уход после добивания'],
 ['Ледяное копьё','Выстрел льдом','Сквозное копьё','Сильнее удар','Раскол на три осколка'],
 ['Метель','Ледяной вихрь','Расширение','Замедление группы','Долгий холод'],
 ['Ледяной панцирь','Блок и холод','След после рывка','Дольше блок','Ускорение при попадании'],
 ['Цепь','Цепной разряд','Ещё одна цель','Ещё одна цель','Бонус за плотную группу'],
 ['Грозовая метка','Грозовая зона','Дольше гроза','Сильнее разряды','Тройной финальный удар'],
 ['Громовой рывок','Прыжок с разрядом','Усиление удара','Сброс рывка','Ускорение после рывка']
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
 if(me.vault&&pane==='bag')moonCmd('closeVault');
 const was=manualAim();pane=pane===id?'':id;
 if(was!==manualAim())moonAim=[0,0];
 moonCache='';chosen=dragID=0;treeBranch=-1;bagCategory=0;hideMoonTip();moonUI()
}
function moonAt(at){return Math.hypot(me.x-at[0],me.y-at[1])}
function moonFocus(){
 const others=state.units.filter(u=>u.sprite<6&&u.room===0&&u.id!==me.id&&moonAt(u.at)<=state.sight).sort((a,b)=>moonAt(a.at)-moonAt(b.at));
 moonCmd('focus',me.target?0:others[0]?.id||0)
}
function moonNearby(){
 const tower=!me.room&&state.towers.find(t=>moonAt(t.at)<=144);
 const item=state.loot.filter(i=>!i.xp&&i.room===me.room&&moonAt(i.at)<=95).sort((a,b)=>moonAt(a.at)-moonAt(b.at))[0];
 const event=!me.room&&state.encounter?.at&&moonAt(state.encounter.at)<=100&&!state.encounter.used;
 let door=me.room<0?moonAt([-255,0])<105?'На полигон':moonAt([255,0])<105?'В общий мир':'':moonAt(me.room?[0,state.farm[2]]:me.home)<105?'На базу':'';
 if(me.room<0&&moonAt([16,150])<95)return me.vault?['closeVault','Закрыть сундук']:['vault','Личный сундук'];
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
 }else if(id==='item1'||id==='item2'){
  const pos=id==='item1'?-3:-4;
  const quick=me.bag.find(i=>i.place===pos)||(pos===-3&&me.bag.find(i=>i.slot===9&&i.place>=0));
  if(quick)moonCmd(quick.slot===9?'drink':'equip',quick.id);else toast('Ячейка пуста')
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
 hideMoonTip();moonPanel.hidden=moonHud.hidden=true;document.body.classList.remove('dominion')
}
function acceptRealm(s){
 const fresh=!state?.realm||state.round!==s.round||state.me!==s.me;
 if(fresh){
  treeBranch=-1;bagCategory=0;hideMoonTip();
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
 if(me.vault&&!old?.vault){pane='bag';bagCategory=chosen=dragID=0;moonCache='';moonAim=[0,0]}
 if(old?.vault&&!me.vault){chosen=dragID=0;hideMoonTip()}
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
let bagCategory=0,treeBranch=-1;
const itemType=i=>i.slot<2?1:i.slot<6?2:i.slot<9?3:0;
const tiers=['Обычный','Необычный','Редкий','Эпический','Легендарный'];
const tierColors=['#b6b5bf','#69e296','#6facff','#cc8aff','#ffda43'];
const tintItem=i=>tierColors[i?.rarity||0];
const artTag=i=>`<img draggable="false" alt="" class="itemArt" src="${moonArt(i)}">`;
const mb=(name,title,id=0,disabled=false,extra='')=>`<button data-op="${name}" data-id="${id}" ${disabled?'disabled':''} ${extra}>${title}</button>`;
const statUnits={hp:'Здоровье',attack:'Урон',speed:'Скорость',reduction:'Защита',interval:'Удар каждые',cooldown:'Откат навыка'};
function statValue(key,value){
 const n=Number(value.toFixed(2)).toLocaleString('ru');
 if(key==='interval'||key==='cooldown')return n+' с';
 return key==='reduction'?n+'%':n
}
function equipmentStats(){
 const s=me.stats;
 return {hp:me.max,attack:s.Attack,speed:s.Speed,reduction:s.Reduction*100,interval:s.Interval,cooldown:s.Cooldown}
}
// Flat bonuses before caps and two-handed multipliers.
function moonBonuses(i){
 const p=moonPower(i);
 return [{attack:p*2},{reduction:p*1.5},{hp:p*4,reduction:p*1.5},{hp:p*9,reduction:p*1.5},
  {attack:p,reduction:p*1.5},{speed:p*4,reduction:p*1.5},{hp:p*6},{attack:p},{cooldown:-p*.25}][i.slot]
}
// Compare complete loadouts, including the hand vacated by a two-handed weapon.
function moonCompare(item){
 const before=equipmentStats(),after={...before};
 const worn=Array.from({length:9},(_,i)=>moonEquip(i));
 const next=worn.slice();
 next[item.slot]=item.place===-1?null:item;
 if(item.heavy)next[1]=null;
 if(item.slot===1&&worn[0]?.heavy)next[0]=null;
 const diff=i=>moonPower(next[i])-moonPower(worn[i]);
 after.hp+=4*diff(2)+9*diff(3)+6*diff(6);
 after.speed+=4*diff(5);
 after.attack=(before.attack/(worn[0]?.heavy?1.25:1)+2*diff(0)+diff(4)+diff(7))*(next[0]?.heavy?1.25:1);
 after.interval=before.interval/(worn[0]?.heavy?1.18:1)*(next[0]?.heavy?1.18:1);
 after.reduction=Math.min(48,next.slice(1,6).reduce((sum,i)=>sum+1.5*moonPower(i),0));
 after.cooldown=Math.max(8,12-moonPower(next[8])*.25-me.ranks[me.active]*.11);
 const equipped=item.place===-1,wrong=item.hero>=0&&item.hero!==me.hero;
 const [from,to]=equipped?[after,before]:[before,after],bonus=moonBonuses(item);
 const changes=[];
 for(const key in to){
  const delta=to[key]-from[key];
  const same=statValue(key,from[key])===statValue(key,to[key]);
  if(same&&!(key in bonus)&&!(key==='interval'&&item.heavy))continue;
  const gain=['interval','cooldown'].includes(key)?delta<0:delta>0;
  const style=wrong||same?'neutral':gain?'positive':'negative';
  changes.push(`<div class="${style}">${statUnits[key]} <span class="${style}">${statValue(key,from[key])} → ${statValue(key,to[key])}</span></div>`)
 }
 if(item.heavy&&worn[1])changes.push('Снимется '+moonItem(worn[1]));
 if(item.slot===1&&worn[0]?.heavy)changes.push('Снимется '+moonItem(worn[0]));
 const lines=Object.entries(bonus).map(([k,v])=>statUnits[k]+' '+(v>0?'+':'')+statValue(k,v));
 if(item.heavy)lines.push('Урон ×1,25 · интервал ×1,18');
 return `<div class="${wrong?'neutral':''}">${lines.join(' · ')}<hr><strong>${equipped?'Надето':'Если надеть'}</strong>${changes.join('')}</div>`
}
function moonInfo(i){
 const wrong=i.hero>=0&&i.hero!==me.hero;
 return `<b style="color:${tintItem(i)}">${moonItem(i)}</b>
 <small>${tiers[i.rarity]} · ${i.hero<0?'Все классы':names[i.hero]} · Ур. ${i.level} · ${i.w}×${i.h}${i.heavy?' · Обе руки':''}</small>
 ${wrong?'<em>Другой класс</em>':me.level<i.level?'<em>Нужен уровень '+i.level+'</em>':''}
 ${i.slot===9?'Восстанавливает 35 HP':moonCompare(i)}`
}
function gridArea(cell,w=1,h=1){
 return `grid-area:${1+Math.floor(cell/8)} / ${1+cell%8} / span ${h} / span ${w}`
}
function itemGrid(vault){
 const attr=vault?'data-vault-cell':'data-cell';
 const cells=Array.from({length:48},(_,j)=>`<div ${attr}="${j}" style="${gridArea(j)}"></div>`).join('');
 const items=me.bag.filter(v=>vault?v.place===-2:v.place>=0).map(v=>{
  if(vault||!bagCategory||bagCategory===itemType(v))return gearButton(v);
  return `<div class="occupied" aria-label="Занято" style="${gridArea(v.place,v.w,v.h)}"></div>`
 }).join('');
 return `<div class="gridBag ${vault?'stored':'packGrid'}" aria-label="${vault?'Личный сундук':'Рюкзак'}">${cells}${items}</div>`
}
function gearButton(v,slot){
 const grid=slot===undefined;
 const title=grid?moonItem(v):moonSlots[slot];
 const pos=grid?`style="${gridArea(v.place===-2?v.vaultCell:v.place,v.w,v.h)}"`:'';
 const tags=grid?'':'data-slot="'+slot+'"';
 const classes=[v?'tier'+v.rarity:'',v?.id===chosen?'chosen':'',v?'':'empty'].join(' ');
 const img=v?artTag(v):artTag({slot,hero:me.hero});
 const subtitle=grid?'':`<small>${slot===1&&moonEquip(0)?.heavy?'Две руки':title}</small>`;
 return mb('inspect',img+subtitle,v?.id||0,false,`class="${classes}" aria-label="${title}" draggable="${!!v}" ${tags} ${pos}`)
}
function itemActions(i){
 const base=me.room<0;
 if(i.place===-2)return me.vault?mb('retrieve','Взять',i.id):'';
 const list=[];
 if(i.place===-1)list.push(mb('remove','Снять',i.id,me.combat));
 else if(i.slot===9){
  list.push(mb('drink','Выпить',i.id,me.hp===me.max));
 }
 else list.push(mb('equip','Надеть',i.id,me.combat||i.level>me.level||i.hero>=0&&i.hero!==me.hero));
 if(i.place<=-3)list.push(mb('unbelt','В рюкзак',i.id));
 if(i.place>=0&&i.slot>=6)for(let j=0;j<2;j++)list.push(mb('belt','На '+keyFor('item'+(j+1)),i.id,false,'data-index="'+j+'"'));
 if(base&&i.slot!==9)list.push(mb('forge','Перековать · 8 руды',i.id,me.combat||me.ore<8||me.forges>=3));
 if(i.place>=0){
  list.push(mb('store','В сундук',i.id));
  if(base)list.push(mb('sell','Продать · '+Math.floor(i.price/2),i.id,i.starter));
  else list.push(mb('drop','Выбросить',i.id))
 }
 return list.join('')
}
function moonPack(){
 const selected=me.bag.find(i=>i.id===chosen);
 const tabs=['Все вещи','Оружие','Броня','Аксессуары'].map((v,n)=>mb('filter',v,n,false,bagCategory===n?'class="on"':'')).join('');
 const actions=selected?'<div class="itemActions"><b>'+moonItem(selected)+'</b> '+itemActions(selected)+'</div>':'';
 const stats=Object.entries(equipmentStats()).map(([k,v])=>`<div>${statUnits[k]} <b>${statValue(k,v)}</b></div>`).join('');
 const belt=[0,1].map(n=>{
  const v=me.bag.find(i=>i.place===-3-n);
  return mb('inspect','<kbd>'+keyFor('item'+(n+1))+'</kbd>'+(v?artTag(v):'1×1'),v?.id||0,false,`data-belt="${n}" class="${v?'tier'+v.rarity:'empty'}" title="Зелье или аксессуар" draggable="${!!v}"`)
 }).join('');
 return `<div class="bagLayout">
 <section><div class="bagHead">${names[me.hero]} · Ур. ${me.level}</div>
 <div class="worn">${[0,2,1,4,3,5,7,6,8].map(k=>gearButton(moonEquip(k),k)).join('')}</div></section>
 <section><div class="bagHead">${tabs}</div>
 ${itemGrid(false)}</section></div>
 <div class="bagTools"><div class="belt">${belt}</div><span>${me.combat?'Смена через '+me.combat+' с':me.xp+' / '+me.need+' опыта'}</span>
 ${me.gold} зол. · ${me.ore} руды · ${me.coins} ☾ ${mb('sort','Сортировать')}</div>
 ${me.vault?'':actions}
 <div class="heroStats">${stats}</div>
 ${me.vault?`<section id="vault" class="bagLayout">
 <div class="vaultTools"><b>Личный сундук</b>
 ${actions||`<span>${me.bank} зол. · ${me.storedOre} руды</span>
 <div>${mb('deposit','Внести',0,!me.gold&&!me.ore)}${mb('withdraw','Забрать',0,!me.bank&&!me.storedOre)}</div>
 <small>Перетащите вещь между сетками</small>`}</div>
 ${itemGrid(true)}</section>`:
 '<section id="vault" data-vault>В сундук ↓  ·  Чтобы забрать вещи, нажмите '+keyFor('interact')+' у сундука на базе</section>'}`
}
moonPanel.ondragstart=e=>{
 const b=e.target.closest('button');
 if(!b?.draggable){e.preventDefault();return}
 hideMoonTip();dragID=+b.dataset.id;e.dataTransfer.setData('text/plain',String(dragID))
};
// Resolve the underlying cell even when the item covers its own drop target.
function gridTarget(e){
 const grid=e.target.closest('.gridBag');
 if(!grid)return null;
 const box=grid.getBoundingClientRect();
 const col=Math.floor((e.clientX-box.left)*8/box.width);
 const row=Math.floor((e.clientY-box.top)*6/box.height);
 if(col<0||col>=8||row<0||row>=6)return null;
 return grid.children[row*8+col]
}
function clearDrop(){
 for(const cell of moonPanel.querySelectorAll('.dropCell,.badDrop'))cell.classList.remove('dropCell','badDrop')
}
moonPanel.ondragover=e=>{
 e.preventDefault();
 clearDrop();
 const cell=gridTarget(e),item=me.bag.find(i=>i.id===dragID);
 if(!cell||!item)return;
 const vault=cell.dataset.vaultCell!==undefined,pos=+(cell.dataset.vaultCell??cell.dataset.cell);
 const x=pos%8,y=Math.floor(pos/8);
 const blocked=me.combat&&item.place===-1||x+item.w>8||y+item.h>6||me.bag.some(i=>{
  if(i===item||(vault?i.place!==-2:i.place<0))return false;
  const p=vault?i.vaultCell:i.place,u=p%8,v=Math.floor(p/8);
  return x<u+i.w&&u<x+item.w&&y<v+i.h&&v<y+item.h
 });
 for(let b=y;b<Math.min(6,y+item.h);b++)for(let a=x;a<Math.min(8,x+item.w);a++)
  cell.parentElement.children[8*b+a].classList.add(blocked?'badDrop':'dropCell')
};
moonPanel.ondragend=()=>{clearDrop();dragID=0};
moonPanel.ondrop=e=>{
 e.preventDefault();clearDrop();
 const i=me.bag.find(v=>v.id===dragID),d=(gridTarget(e)||e.target.closest('[data-slot],[data-belt],[data-vault]'))?.dataset;dragID=0;
 if(!i||!d)return;
 if(d.vaultCell!==undefined&&me.vault)moonCmd('storeAt',i.id,+d.vaultCell);
 if(d.vault!==undefined&&(i.place>=0||i.place<=-3))moonCmd('store',i.id);
 if(d.belt!==undefined&&i.slot>=6)moonCmd('belt',i.id,+d.belt);
 if(d.cell!==undefined&&i.place===-2&&bagCategory&&bagCategory!==itemType(i))bagCategory=0;
 if(d.cell!==undefined)moonCmd(i.place===-2?'retrieveAt':i.place===-1?'removeAt':'move',i.id,+d.cell);
 if(+d.slot===i.slot&&i.place!==-1)moonCmd('equip',i.id)
};

// Branch-specific effects are interleaved with permanent character improvements.
const moonDescriptions=[
 'Стрела летит по прямой и наносит 165% силы навыка первой цели.',
 'Ловушка ждёт 7 секунд. При срабатывании задевает всех врагов в круге.',
 'Семь стрел расходятся веером. Подойдите ближе, чтобы попасть несколькими.',
 'Поджигает врагов в круге. Огонь наносит урон каждые полсекунды.',
 'На 3 секунды создаёт полосу огня. Перекройте противнику путь.',
 'Барьер снижает входящий урон. Используйте перед сильной атакой.',
 'Рывок вперёд с ударом по области в конце пути.',
 'Снижает входящий урон от серии ударов. На старших ступенях усиливает ответ.',
 'Короткое парирование отсекает 90% урона и бьёт атакующего в ответ.',
 'Скрывает и ускоряет героя. Первая атака после выхода из тени усилена.',
 'Ядовитая завеса остаётся на месте 4 секунды и наносит урон каждые полсекунды.',
 'На 2 секунды ускоряет героя и помечает врагов в круге на 4 секунды.',
 'Пробивает цель ледяным снарядом и замедляет её на 1,3 секунды.',
 'Ледяной вихрь наносит урон и замедляет врагов в круге на 3,5 секунды.',
 'Панцирь снижает входящий урон и замедляет атакующего.',
 'Молния переходит между соседними врагами. Каждую цель задевает один раз.',
 'Грозовое поле бьёт врагов каждые полсекунды в течение 3 секунд.',
 'Стремительный рывок с электрическим ударом по области при приземлении.'
];
// The three columns describe the effects at nodes 5, 10 and 20.
const moonMilestones=[
 ['Отмечает врага на 4 с. Ваши удары по нему сильнее на 35%.','Стрела проходит сквозь первую цель и может поразить следующую.','Урон по отмеченному врагу повышается на 65% вместо 35%.'],
 ['Растяжка замедляет врагов на 1,3 с.','Радиус срабатывания вырастает до 100.','Вторая растяжка появляется на полпути к цели.'],
 ['После рывка герой ускоряется на 1,5 с.','Каждая стрела наносит 85% силы приёма.','После рывка выпускает пять стрел назад.'],
 ['Горение длится 3 с.','Горение наносит 30% силы приёма каждые полсекунды.','Уже горящие враги получают дополнительный удар при попадании.'],
 ['Расширяет каждую секцию огня до радиуса 50.','Урон огня за полсекунды повышается до 28% силы приёма.','Вдоль первой стены появляется параллельная полоса огня.'],
 ['Барьер длится 2,94 с.','Барьер поглощает 64% входящего урона.','При ударе по барьеру волна бьёт врагов рядом. Срабатывает раз в 2 с.'],
 ['В течение 2 с после обычного рывка следующая атака усилена.','Урон в точке приземления повышается на 20%.','После тарана даёт 3 с на усиленную атаку.'],
 ['После блока даёт 3 с на усиленную атаку.','Блок поглощает 64% урона.','Заблокированные удары наносят ответный урон атакующему.'],
 ['Парирование усиливает следующий удар в течение 3 с.','Окно парирования увеличивается до 1,31 с.','Ответ при парировании возвращает 105% входящего урона плюс силу второй руки.'],
 ['Повышает урон первого удара из тени.','Скрытность длится 3,05 с.','Ускорение сохраняется ещё 1,5 с после выхода.'],
 ['Облако оставляет на противнике яд на 1 с.','Пока враг в облаке, урон яда растёт с каждым попаданием.','Яд остаётся на цели 3 с после выхода.'],
 ['Удваивает урон по целям с запасом здоровья ниже 45%.','Метка остаётся на цели 6 с.','После убийства героя ускоряет вас на 4 с.'],
 ['Копьё может поразить до трёх врагов.','Урон копья вырастает до 165% силы навыка.','При первом попадании выпускает три ледяных осколка.'],
 ['Радиус вихря увеличивается до 165.','Холод удерживается на целях 1,7 с после последнего попадания.','Замедление длится ещё 2,4 с после последнего попадания.'],
 ['После рывка остаётся ледяная зона на 2 с.','Панцирь поглощает 64% урона.','При попадании по панцирю герой ускоряется на 2 с.'],
 ['Молния задевает до четырёх врагов.','Молния задевает до пяти врагов.','Переходы после первой цели наносят на 40% больше урона.'],
 ['Продлевает грозу с 3 до 4 с.','Увеличивает урон разряда до 38% силы навыка.','Последний разряд наносит тройной урон.'],
 ['Урон разряда при приземлении повышается на 20%.','Громовой рывок мгновенно восстанавливает обычный рывок.','После обычного рывка герой ускоряется на 1,5 с.']
];
const moonFourth=[
 ['Дальний дубль','С дистанции от 240 выпускает вторую стрелу с 75% силы приёма.'],
 ['Капкан','Попавшие в ловушку враги оглушены на 0,9 с.'],
 ['На бегу','Залп в движении мгновенно восстанавливает рывок.'],
 ['Угли','После вспышки ещё 2 с горит земля.'],
 ['Разлом','Последняя секция стены взрывается при создании.'],
 ['Жар щита','Атакующий барьер загорается на 2 с.'],
 ['Сотрясение','Таран оглушает врагов вокруг на 0,8 с.'],
 ['Тяжесть','Блок замедляет нападающего на 2 с.'],
 ['Обезоруживание','Успешное парирование оглушает на 0,5 с.'],
 ['Дымовая бомба','При уходе в тень оставляет облако яда на 2 с.'],
 ['Вязкий яд','Облако замедляет врагов ещё на 1 с после выхода.'],
 ['Погоня','Помеченные приёмом противники замедлены на 2 с.'],
 ['Промерзание','Копьё оглушает уже замедленного врага на 0,65 с.'],
 ['Ледяное ядро','В центре метели сразу проходит дополнительный удар.'],
 ['Иней','При попадании по панцирю вокруг возникает ледяная зона.'],
 ['Перегрузка','Вокруг третьей цели происходит взрыв.'],
 ['Печать грозы','При создании поля помечает цели на 4 с.'],
 ['Громовой след','В месте приземления остаётся грозовое поле на 2 с.']
];
function moonNode(branch,n){
 const index=me.hero*3+branch,[,first,second,third,last]=moonBranches[index];
 const boosts=[
  ['Мастерство','Усиливает активный приём ветки и ускоряет его восстановление.'],
  ['Сила','+1 к базовому урону оружия.'],
  ['Стойкость','+4 к максимальному здоровью.'],
  ['Проворство','+3 к скорости передвижения.']
 ];
 if(n===1)return [first,moonDescriptions[index]];
 if(n%5!==0)return boosts[n%5-1];
 if(n===15)return moonFourth[index];
 const titles=[second,third,'',last];
 const desc=moonMilestones[index][[5,10,20].indexOf(n)];
 return [titles[n/5-1],desc]
}
function branchTip(branch,n){
 const index=me.hero*3+branch;
 if(!n)return '<b>'+moonBranches[index][0]+'</b><p>'+moonDescriptions[index]+'</p>';
 const [title,effect]=moonNode(branch,n);
 const rank=me.ranks[branch];
 const status=n<=rank?'Изучено':rank+1===n?'1 очко навыка':'Требуется узел '+(n-1);
 return `<b>${title} · ${n}</b><p>${effect}</p>
 <small>${moonBranches[index][0]} · Сила +3% · Откат −0,11 с</small><hr>${status}${n%5===0?` · ${state.prices[n/5-1]} ☾`:""}`
}
function moonTree(){
 const k=treeBranch<0?me.active:treeBranch,n=me.ranks[k];
 const tabs=me.ranks.map((rank,i)=>{
  const title=moonBranches[me.hero*3+i][0];
  return mb('branch',`${title}<small>${rank}/20 ${i===me.active?' · '+keyFor('ability'):''}${me.enchanted===i?' ☾':''}</small>`,i,false,`data-branch="${i}" class="${i===k?'on':''}"`)
 }).join('');
 const rows=[];
 for(let i=1;i<=20;i+=5){
  const nodes=[];
  for(let j=i;j<i+5;j++){
   const [label]=moonNode(k,j);
   const css=j<=n?'owned':j===n+1?'next':'locked';
   nodes.push(`<li class="${css}" tabindex="0" data-branch="${k}" data-node="${j}"><span>${j<=n?'✓':j}</span>${label}</li>`)
  }
  rows.push('<ol class="moonNodes">'+nodes.join('')+'</ol>')
 }
 const cost=n<20&&(n+1)%5===0?state.prices[(n+1)/5-1]:0;
 const learn=n===20?'<b>Ветка завершена</b>':mb('learn','Изучить · '+moonNode(k,n+1)[0]+(cost?' · '+cost+' ☾':''),k,me.coins<cost||!me.points,'class="on"');
 return `<div class="branchTabs">${tabs}</div>
 <div class="branchBar"><b>${me.points} очк.</b> ${learn}
 ${n&&k!==me.active?mb('select','Выбрать',k,false):''}
 ${me.room<0&&n&&me.enchanted!==k?mb('rune','Руна · 6 ☾',k,me.coins<6,'data-rune="1"'):''}</div>
 ${rows.join('')}`
}
function moonShop(){
 const rows=me.shop.map(i=>`<div class="shopRow tier${i.rarity}" data-sale="${i.id}" tabindex="0">
 ${artTag(i)}<div><b>${moonItem(i)}</b><small>Ур. ${i.level} · ${i.hero<0?'Все классы':names[i.hero]}</small></div>
 ${mb('buy',i.price+(i.lunar?' ☾':' зол.'),i.id,i.price>(i.lunar?me.coins:me.gold))}</div>`);
 return `<div class="bagTools">${me.gold} зол. · ${me.coins} ☾ <span>Обновление <b id="stockClock"></b></span></div>
 ${rows.join('')}${mb('bag','Продать вещи')+mb('tree','Руны и навыки')}`
}
const moonTip=document.createElement('div');
moonTip.id='moonTip';moonTip.hidden=true;moonTip.setAttribute('role','tooltip');
document.body.append(moonTip);
function hideMoonTip(){moonTip.hidden=true}
function showMoonTip(e){
 if(!pane||dragID||!me)return hideMoonTip();
 const el=e.target.closest('[data-branch],[data-rune],[data-sale],[data-op="inspect"]');
 if(!el)return hideMoonTip();
 const d=el.dataset;
 let html;
 if(d.branch!==undefined)html=branchTip(+d.branch,+d.node||0);
 else if(d.rune)html='Усиливает выбранную ветку на 20%. Заменяет прежнюю руну.';
 else{
  const gear=d.sale?me.shop?.find(i=>i.id===+d.sale):me.bag.find(i=>i.id===+d.id);
  if(!gear)return hideMoonTip();
  html=moonInfo(gear)
 }
 moonTip.innerHTML=html;moonTip.hidden=false;
 const r=el.getBoundingClientRect();
 const left=r.left>moonTip.offsetWidth+20?r.left-moonTip.offsetWidth-12:r.right+12;
 moonTip.style.left=Math.max(6,Math.min(innerWidth-moonTip.offsetWidth-6,left))+'px';
 moonTip.style.top=Math.max(6,Math.min(innerHeight-moonTip.offsetHeight-6,r.top-8))+'px'
}
moonPanel.onpointerover=moonPanel.onfocusin=showMoonTip;
moonPanel.onpointerleave=moonPanel.onfocusout=moonPanel.onscroll=hideMoonTip;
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
  hideMoonTip();moonPanel.hidden=true;return
 }
 if(!me.hp)html=`<div class="moonBox"><h3>${me.outOfPlay?'Вы выбыли':'Возрождение через '+me.revive+' с'}</h3>${me.cause} · Осталось героев ${state.alive}<br>${me.outOfPlay?mb('leave','Покинуть матч'):''}</div>`;
 else html=`<div id="moonDock">${me.room<0?'':key('ability',me.cast?me.cast+' с':moonBranches[3*me.hero+me.active][0])}
 ${key('dash',me.dash?me.dash+' с':'Рывок')}${key('tree','Навыки'+(me.points?' +'+me.points:''),pane==='tree'||me.points)}
 ${[0,1].map(n=>{const i=me.bag.find(v=>v.place===-3-n);return i?key('item'+(1+n),artTag(i)):''}).join('')}
 ${key('bag','Рюкзак',pane==='bag')}${key('map','Карта',pane==='map')}${key('aim',manualAim()?'Мышь':'Авто')}
 ${!manualAim()&&!me.room?key('focus',me.target?'Снять':'Цель'):''}
 ${tower?mb('tower','Башня'):''}${near?.[0]==='event'&&!state.encounter.kind?mb('event','Перехватить',1):''}</div>`;
 if(html!==moonHudCache){moonHud.innerHTML=moonHudCache=html}
 moonPanel.hidden=!pane;
 moonPanel.className=pane;
 if(!pane)hideMoonTip();
 if(!pane||dragID)return;
 const titles={tree:'Древо · '+names[me.hero],bag:'Снаряжение',map:me.room>0?'Полигон':'Земли Луны',shop:'Торговец',tower:'Башня',help:'Охота под Луной'};
 const content={tree:moonTree,bag:moonPack,shop:moonShop,tower:moonTower,
 map:()=>'<canvas id="moonMap" width="370" height="370"></canvas><small>Белая точка — вы · дом — база. '+(me.room>0?'Путь открывается по мере разведки. Красные точки — враги в поле зрения.':'Квадрат — башня · ромб — событие. Обзор дают герой, свои башни и вход с базы.')+'</small>',
 help:()=>`<article>${walkKeys()} · движение. ${keyFor('interact')} · дверь, предмет, событие или сундук. Выход слева ведёт на полигон. На 3-м уровне вернитесь к правой двери.</article>
 <article>Зачистите гарнизон и удерживайте кольцо. Заберите монеты в центре. Удерживайте все башни и улучшите каждую башню и её гарнизон до III уровня или останьтесь последним в живых.</article>
 <article>После третьей смерти есть ещё одна попытка. При смерти теряется четверть золота и руды вне сундука. Проклятие снижает урон на 10% на 45 с.</article>
 <article>Подбирайте бирюзовые кристаллы опыта. ${keyFor('item1')} / ${keyFor('item2')} · зелья и аксессуары. ${keyFor('focus')} или щелчок по врагу · цель PvP. Режим при открытой панели настраивается отдельно. Движение и бой продолжаются.</article>${state.solo?mb('back','Вернуться в лобби'):mb('leave','Покинуть матч')}`};
 const next=`<div class="panelClose">${mb('close','✕')}</div><h3>${titles[pane]}</h3>${content[pane]()}`;
 if(next!==moonCache){
  const scroll=moonCache?moonPanel.scrollTop:0;
  hideMoonTip();
  moonPanel.innerHTML=moonCache=next;moonPanel.scrollTop=scroll;

 }
 if($('stockClock'))$('stockClock').textContent=timeFmt(me.stock*1000);
}
for(const parent of [moonPanel,moonHud])parent.onclick=e=>{
 const b=e.target.closest('button');if(!b||b.disabled)return;
 const op=b.dataset.op,n=+b.dataset.id;
 hideMoonTip();
 if(op==='inspect'){chosen=chosen===n?0:n;moonUI()}
 else if(op==='filter'){bagCategory=n;chosen=0;moonUI()}
 else if(op==='branch'){treeBranch=n;moonUI()}
 else if(op==='close')moonOpen('');
 else if(['leave','back','rematch'].includes(op))send(op,{round:state.round});
 else if(op in bindings||['shop','tower'].includes(op))moonAction(op);
 else{
  if(op==='retrieve')bagCategory=0;
  moonCmd(op,n,op==='learn'?me.ranks[n]:Number(b.dataset.index||0))
 }
};
