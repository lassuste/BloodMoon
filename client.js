'use strict';
const $=id=>document.getElementById(id);
const paths={
 book:'M12 6Q8 3 2 4v15q6-1 10 2 4-3 10-2V4q-6-1-10 2v15 M5 8l4 1 M5 12l4 1 M19 8l-4 1 M19 12l-4 1',
 barrier:'M12 2l9 4v6q-1 6-9 10Q3 18 3 12V6z M12 7l3 4-3 5-3-5z',
 thorns:'M3 19l1-12 5 7 3-12 3 12 5-7 1 12z M7 22h10',
 bounce:'M2 17l7-10 6 10 7-11 M15 6h7v7',
 focus:'M12 4a9 9 0 1 0 .1 0 M12 8v5l4 2 M9 1h6',
 phantom:'M4 21V10a8 8 0 1 1 16 0v11l-4-3-4 3-4-3z M9 10v2 M15 10v2',
 execute:'M4 3l14 14m-5 1 6-6m-2 4 5 5 M4 3l1 6 8 8M4 3l6 1 8 8 M5 14v7M2 17h6',
 spear:'M3 21L19 5 M12 7l9-4-4 9-5-5 M4 13l7 7 M2 17l5 5',
 inferno:'M3 12a9 9 0 1 0 18 0 M12 2q2 6-5 9c-2 10 14 9 9-2l-1 3z',
 toxic:'M11 3Q1 14 5 18q3 4 8 3 M18 3l-7 11h5l-1 7 7-12h-5z',
 revenge:'M12 2l8 5-1 9-7 6-7-6-1-9z M8 13l4-6 4 6-4-2z M1 5l4 5 M23 5l-4 5',
 army:'M7 21V10a5 5 0 1 1 10 0v11l-5-3z M4 17H2V7q1-4 6-4 M20 17h2V7q-1-4-6-4 M10 11v1m4-1v1',
 controls:'M2 5h20v14H2z M5 9h1m3 0h1m3 0h1m3 0h1M5 12h1m3 0h1m3 0h1m3 0h1M8 15h8',
 shield:'M12 2l9 4v6q-1 6-9 10Q3 18 3 12V6z M12 6v11',
 magnet:'M4 3v11a8 8 0 0 0 16 0V3h-5v11a3 3 0 0 1-6 0V3z M4 8h5M15 8h5',
 ice:'M12 2v20M3 7l18 10M3 17 21 7 M9 4l3 3 3-3M9 20l3-3 3 3 M4 10l3-1-1-4 M20 14l-3 1 1 4',
 venom:'M12 2Q5 11 5 15a7 7 0 0 0 14 0Q19 11 12 2 M9 14l2 2m4-2-2 2',
 halo:'M8 12a4 4 0 1 0 8 0 4 4 0 1 0-8 0 M2 12h3m14 0h3M12 2v3m0 14v3M5 5l2 2m10 10 2 2 M5 19l2-2M17 7l2-2',
 flame:'M11 2q2 8-5 10l-1-3q-6 11 7 13 13-2 6-15l-1 5z M12 15q-4 5 0 7 5-2 0-7z',

 sound:'M3 9h4l5-4v14l-5-4H3z M16 8q4 4 0 8 M19 5q7 7 0 14',
 mute:'M3 9h4l5-4v14l-5-4H3z M16 9l6 6m0-6-6 6',
 info:'M2 12a10 10 0 1 1 20 0a10 10 0 1 1-20 0 M9 9a3 3 0 1 1 5 2l-2 2v1 M12 17h.1',
 dice:'M3 5q0-2 2-2h14q2 0 2 2v14q0 2-2 2H5q-2 0-2-2z M7 7h.5 M16.5 7h.5 M7 17h.5 M16.5 17h.5 M12 12h.5',
 pen:'M5 8a4 4 0 1 0 8 0a4 4 0 1 0-8 0 M2 20v-1a7 5 0 0 1 14 0v1 M19 7v6 M16 10h6',
 invite:'M4 3h6v6H4z M14 3h6v6h-6z M4 13h6v6H4z M14 13h2v3h4v4 M14 19h1 M20 13v.2',
 close:'M5 5l14 14M5 19 19 5',
 swords:'M3 3l4 1 12 13-2 2L4 7z M21 21l-3-3 M15 20l5-5 M14 8l4-4 3-1-1 4-4 4 M10 15l-4 4-2-2 4-4 M3 21l3-3 M4 15l5 5',
 dash:'M3 5l7 7-7 7 M12 5l7 7-7 7',
 heart:'M12 21L3 12C-2 4 8 0 12 7c4-7 14-3 9 5z',
 bolt:'M14 2 4 14h7l-1 8 10-13h-7z',
 cross:'M12 2v20M2 12h20M4 12a8 8 0 1 0 16 0 8 8 0 1 0-16 0',
 orbit:'M12 4a8 8 0 1 1-8 8 M3 7a2 2 0 1 1 4 0 2 2 0 1 1-4 0 M10 12a2 2 0 1 1 4 0 2 2 0 1 1-4 0',
 multi:'M12 21V3l-3 3M12 3l3 3 M8 19 3 9v5M3 9l5 2 M16 19l5-10v5M21 9l-5 2',
 nova:'M12 2l2 7 7-3-4 6 5 5-8-1-2 6-2-6-8 1 5-5-4-6 7 3z'
};
const icon=k=>'<svg viewBox="0 0 24 24"><path d="'+paths[k]+'"/></svg>';
const icons=Object.fromEntries(Object.entries(paths).map(([id,path])=>[id,new Path2D(path)]));
for(let k of ['info','dice','pen','close','dash'])$(k).innerHTML=icon(k);
$('join').insertAdjacentHTML('afterbegin',icon('swords'));$('invite').insertAdjacentHTML('afterbegin',icon('invite'));
const names=['Следопыт','Чародейка','Рыцарь','Ассасин','Вьюга','Громовержец'],descs=['Быстрые стрелы · Высокая скорость','Сферы огня · Урон по области','Метательные топоры · 155 HP','Ядовитые кинжалы · Высокая скорость','Ледяные осколки · Замедление','Разряды · Молния бьёт вторую цель'];
const colors=['#68f3de','#db94ff','#ffbf6a','#bdf867','#7ecaff','#ff815d'];
const perks=[
 ['Мощь','+15% базового урона','swords'],
 ['Ветер','+12 к скорости','dash'],
 ['Азарт','+15% к темпу атак','bolt'],
 ['Залп','+1 снаряд с 72% урона','multi'],
 ['Стойкость','+20 макс. HP без лечения','heart'],
 ['Клинки','+1 клинок на орбите','orbit'],
 ['Пробой','+1 цель, −22% урона за проход','multi'],
 ['Молния','−0,35 с до рывка','dash'],
 ['Меткость','+8 п. п. к шансу крита','cross'],
 ['Вспышка','Удар вокруг героя каждые 2,8 с','nova'],
 ['Доспех','−6% урона от атак','shield'],
 ['Магнит','+35 к радиусу сбора опыта','magnet'],
 ['Баллистика','+20% к скорости снарядов','dash'],
 ['Иней','+0,44 с замедления · на арене +0,24 с','ice'],
 ['Отрава','Урон ядом в течение 2 с','venom'],
 ['Гроза','+1 переход, сильнее разряд','bolt'],
 ['Сверхновая','Больше снарядов в круговом залпе','halo'],
 ['Ищейка','Сильнее самонаведение','cross'],
 ['Ярость','+18% урона при HP ≤ 45%','flame'],
 ['Натиск','Сильнее особый рывок','swords'],
 ['Пламя','Поджог на 2 с, +1,5 урона за полсекунды','flame'],
 ['Барьер','+8 щита, восстановление за 12 с','barrier'],
 ['Шипы','Возврат 15% контактного урона','thorns'],
 ['Рикошет','+1 отскок с 65% урона','bounce'],
 ['Концентрация','−8% к перезарядке способности','focus'],
 ['Фантом','Копия стреляет после рывка','phantom']
];
const evolutions=[
 ['Казнь','Криты на 50% сильнее при HP цели до 30%','execute'],
 ['Ледяное копьё','Пробивающие удары копят заморозку','spear'],
 ['Адское кольцо','Орбитальные клинки поджигают врагов','inferno'],
 ['Токсический разряд','Цепная молния отравляет каждую цель','toxic'],
 ['Броня возмездия','Волна при контакте раз в 4 с','revenge'],
 ['Призрачная армия','Рывок оставляет две стреляющие копии','army']
];
const firstEvolution=perks.length+3;
function recipeProgress(pair){
 const parts=pair.map(id=>{
  const rank=Math.min(3,me?.[14][id]||0);
  return '<strong class="'+(rank===3?'complete':'')+'">'+perks[id][0]+' '+rank+'/3</strong>'
 });
 return '<div class="pair">'+parts.join(' + ')+'</div>'
}
function showBook(){
 const owned=me?.[29]||[];
 $('evolutionCount').textContent=owned.length+' / 2';
 $('recipeList').replaceChildren(...state.recipes.map((pair,i)=>{
  const [name,detail,graphic]=evolutions[i],row=document.createElement('div');
  const active=owned.includes(i);
  const ready=owned.length<2&&pair.every(k=>me?.[14][k]>=3);
  const status=active?'Выбрано':ready?'Готово':'';
  row.className='recipe'+(active?' active':ready?' ready':'');
  row.innerHTML=icon(graphic)+'<b>'+name+'<small>'+status+'</small></b>'+recipeProgress(pair)+'<span>'+detail+'</span>';
  return row
 }))
}
$('book').innerHTML=icon('book');
$('book').onclick=()=>{
 modal();$('rules').hidden=true;$('recipes').hidden=false;
 showBook();$('modal').scrollTop=0
};
$('bookClose').onclick=()=>$('close').click();
const castStrength=['+20% урона','+20% урона','Защита 45%','Скорость +60%','+20% к радиусу','+20% урона'];
const castLength=['+0,5 с обстрела','+20% к радиусу','+0,5 с защиты','+0,5 с скрытности','+0,5 с замедления','+0,5 с шторма'];
function upgradeText(index,i,p=me){
 if(p?.[46]?.path===2){
  if(index===1&&i===3)return '+20% к урону завесы';
  if(index===1&&i===4||index===2&&i===1)return '+20% к длине полосы';
  if(index===2&&i===3)return '+0,5 с завесы'
 }
 return ['−10% к перезарядке',castStrength[i],castLength[i]][index]
}
// Even accessing window.localStorage may throw. Keep each store independent.
function browserStore(name,warning){
 const memory=new Map();
 let volatile=false;
 function fallback(){
  if(!volatile)setTimeout(()=>toast(warning),0);
  volatile=true
 }
 return {
  get(key){
   if(!volatile)try{memory.set(key,window[name].getItem(key))}catch{fallback()}
   return memory.get(key)??null
  },
  set(key,value){
   if(memory.has(key)&&memory.get(key)===value)return !volatile;
   memory.set(key,value);
   if(!volatile)try{
    if(value===null)window[name].removeItem(key);
    else window[name].setItem(key,value)
   }catch{fallback()}
   return !volatile
  }
 }
}
const prefs=browserStore('localStorage','Настройки действуют до закрытия страницы.');
const seat=browserStore('sessionStorage','После обновления страницы место может не сохраниться.');
const savedHero=prefs.get('hero');
let ws,state,prev,me,hero=/^[0-5]$/.test(savedHero)?Number(savedHero):0,audio,enabled=prefs.get('sound')!='off',toastID,connected=false,lastPhase=0,lastUI='',lastCards='',arrived=0;
let W=0,H=0,dpr=1,mobile=false;
function tone(freq,to,len=.1,type='sine',vol=.035){
 if(!audio||!enabled||audio.state!='running')return;
 let osc=audio.createOscillator(),gain=audio.createGain(),t=audio.currentTime;
 osc.type=type;osc.frequency.setValueAtTime(freq,t);osc.frequency.exponentialRampToValueAtTime(to,t+len);
 gain.gain.setValueAtTime(vol,t);gain.gain.exponentialRampToValueAtTime(.0001,t+len);
 osc.connect(gain);gain.connect(audio.destination);osc.start();osc.stop(t+len)
}
function enableAudio(){try{audio??=new AudioContext();audio.resume()}catch{}}
document.addEventListener('pointerdown',()=>{if(enabled)enableAudio()},{once:true});
document.addEventListener('click',e=>{if(e.target.closest('button'))tone(380,190,.09,'triangle',.06)});
function soundIcon(){$('sound').innerHTML=icon(enabled?'sound':'mute')}
soundIcon();$('sound').onclick=()=>{enabled=!enabled;prefs.set('sound',enabled?'on':'off');if(enabled)enableAudio();soundIcon()};
function toast(s,duration=2400){$('toast').hidden=false;$('toast').textContent=s;clearTimeout(toastID);toastID=setTimeout(()=>$('toast').hidden=true,duration)}
function randomName(){let a=['Ворон','Мираж','Лис','Сумрак','Гроза','Филин','Искра','Тень','Метеор','Оникс','Север','Буря','Шторм'];return a[Math.floor(Math.random()*a.length)]}
$('nick').value=prefs.get("nick")||randomName();
$('dice').onclick=()=>{let n;do n=randomName();while(n==$('nick').value);$('nick').value=n};
function portrait(i){let c=surface(sprites[i].width,sprites[i].height);c.getContext('2d').drawImage(sprites[i],0,0);return c}
names.forEach((v,i)=>{
 let b=document.createElement('button');b.className='hero';b.style.setProperty('--glow',colors[i]+'3b');b.append(portrait(i),v);b.onclick=()=>choose(i);
 document.querySelector('.heroes').append(b)
});
const kits=[
 {icon:'multi',name:'Дождь стрел',cd:14,ability:'Обстрел позиции ближайшей цели на 3 с. Без цели заряд сохраняется.',passive:'На ходу',trait:'После 2 с движения атаки на 15% быстрее',dash:'Отступление',move:'Веер стрел в ближайшую цель'},
 {icon:'flame',name:'Огненная нова',cd:18,ability:'Кольцо огня поджигает врагов и бьёт каждого один раз.',passive:'Воспламенение',trait:'Попадания обновляют горение',dash:'Пылающий след',move:'Оставляет дорожку огня'},
 {icon:'shield',name:'Бастион',cd:20,ability:'На 3 с снижает урон от атак на 40% и блокирует отталкивание.',passive:'Несокрушимый',trait:'При HP ниже 35% урон от атак меньше на 15%',dash:'Таран',move:'Расталкивает врагов'},
 {icon:'venom',name:'Теневой шаг',cd:16,ability:'Скрывает и ускоряет на 2 с. Автоатака ждёт. Повторное нажатие или рывок снимает скрытность. Снаряды всё ещё опасны.',passive:'Слабое место',trait:'Удары по отравленным целям сильнее на 15%',dash:'Ядовитая тень',move:'Оставляет облако яда'},
 {icon:'ice',name:'Абсолютный ноль',cd:20,ability:'Замораживает обычных монстров вокруг и замедляет стражей и героев.',passive:'Обморожение',trait:'4 удара за 3 с замораживают цель, кроме стражей',dash:'Ледяной путь',move:'Оставляет замедляющий след'},
 {icon:'bolt',name:'Грозовой шторм',cd:18,ability:'Молнии 4 с бьют ближайшего врага в радиусе шторма.',passive:'Перегрузка',trait:'Каждое пятое попадание вызывает импульс',dash:'Разряд',move:'В конце рывка бьёт током вокруг'}
];
const actions={
 tree:['Навыки','Tab'],bag:['Рюкзак','KeyI'],aim:['Наведение','KeyV'],focus:['Цель PvP','KeyF'],
 up:['Вверх','KeyW','ArrowUp'],left:['Влево','KeyA','ArrowLeft'],
 down:['Вниз','KeyS','ArrowDown'],right:['Вправо','KeyD','ArrowRight'],
 dash:['Рывок','Space'],ability:['Способность','KeyQ'],map:['Карта','KeyM'],
 first:['Карточка 1','Digit3'],second:['Карточка 2','Digit4'],third:['Карточка 3','Digit5'],
 item1:['Предмет 1','Digit1'],item2:['Предмет 2','Digit2'],interact:['Взаимодействие','KeyE']
};
const defaults=Object.fromEntries(Object.entries(actions).map(([id,row])=>[id,row.slice(1)]));
const pickIds=['first','second','third'];
const keyNames={Mouse4:'М4',Mouse5:'М5',Space:'Пробел',ArrowUp:'↑',ArrowLeft:'←',ArrowDown:'↓',ArrowRight:'→',ShiftLeft:'L Shift',ShiftRight:'R Shift',Minus:'−',Equal:'=',Comma:',',Period:'.',Slash:'/'};
const validKey=code=>typeof code==='string'&&/^(Tab|Mouse[45]|Key[A-Z]|Digit[0-9]|Numpad[0-9]|Arrow(Left|Right|Down|Up)|Space|Shift(Left|Right)|Minus|Equal|Comma|Period|Slash|BracketLeft|BracketRight)$/.test(code);
const keyName=code=>keyNames[code]||code.replace(/^(Key|Digit)/,'').replace('Numpad','Num ').replace('BracketLeft','[').replace('BracketRight',']');
function storedBindings(){
 try{
  const saved=JSON.parse(prefs.get('bloodmoon.keys'));
  // Keep custom keys on upgrade. Only migrate the original 1/2/3 card defaults.
  if(saved&&!saved.item1&&!saved.item2){
   const oldCards=pickIds.every((id,i)=>saved[id]?.[0]==='Digit'+(i+1));
   if(oldCards)pickIds.forEach(id=>delete saved[id]);
   const taken=new Set(Object.values(saved).flat());
   const free=['Digit','Numpad'].flatMap(prefix=>Array.from('1234567890',v=>prefix+v));
   for(const id of ['item1','item2',...(oldCards?pickIds:[])]){
    const code=[defaults[id][0],...free].find(v=>!taken.has(v));
    saved[id]=[code];taken.add(code)
   }
  }
  if(saved&&!saved.interact){
   const taken=Object.values(saved).flat();
   saved.interact=[Array.from('EFRZXCGBVTHYUIOPKL',v=>'Key'+v).find(v=>!taken.includes(v))]
  }
  for(const id of ['tree','bag','aim','focus'])if(saved&&!saved[id]){
   const taken=Object.values(saved).flat();
   saved[id]=[[defaults[id][0],...Array.from('IVFRZXCGBTHYUJOPKL',v=>'Key'+v)].find(v=>!taken.includes(v))]
  }
  const all=Object.values(saved).flat();
  if(Object.keys(saved).length===Object.keys(defaults).length&&Object.keys(defaults).every(id=>Array.isArray(saved[id])&&saved[id].length===defaults[id].length)
   &&all.every(validKey)&&new Set(all).size===all.length)return saved;
 }catch{}
 return defaults
}
// Fields 32–37 are marks, deaths, slot pairs [type, charges], version, cooldown and haste (ms).
const itemIds=['item1','item2'];
const supplies=[
 ['Пусто','Подберите предмет','#baa1a0'],
 ['Зелье здоровья','До +25 HP','#ff667f'],
 ['Зелье скорости','+30% скорости на 5 с','#63f7df'],
 ['Кровавая приманка','Манит монстров 5 с','#ffa45c'],
 ['Свиток очищения','Снимает старейшую метку','#d4a0ff']
];
const curses=[
 ['Хрупкость','−10% макс. HP','heart'],
 ['Слабость','−10% урона','swords'],
 ['Оцепенение','−8% скорости','dash'],
 ['Кровоточивость','−15% лечения','venom'],
 ['Истощение','+15% КД умения','focus'],
 ['Притяжение тьмы','+35% заметности','cross']
];
function itemArt(type){
 const pic=surface(16,16),c=pic.getContext('2d'),tint=supplies[type][2];
 function box(x,y,w,h,color){c.fillStyle=color;c.fillRect(x,y,w,h)}
 const gold='#e8a05a',white='#fff7d1',shade='#23152d';
 if(type===4){
  box(4,2,9,12,shade);box(5,2,7,11,white);box(2,1,11,3,gold);box(3,2,9,1,white);
  box(4,12,10,3,gold);box(5,12,8,1,white);box(4,6,9,4,'#79298d');
  box(7,5,3,6,tint);box(8,7,1,2,white)
 }else if(type===3){
  box(2,6,12,6,'#90383c');box(4,4,8,10,'#b42d40');box(4,5,7,6,'#f75143');
  box(10,2,3,5,white);box(9,1,6,2,white);box(3,5,3,2,tint);box(5,4,2,2,white);
  box(6,7,2,2,shade);box(9,9,2,2,shade);box(5,11,2,2,shade)
 }else{
  box(5,1,6,2,gold);box(4,3,8,2,white);box(5,5,6,3,'#cfbaca');
  box(3,7,10,7,'#cfbaca');box(2,9,12,4,white);box(4,14,8,1,white);
  box(4,8,8,6,tint);box(3,9,10,3,tint);box(5,8,2,2,white);box(5,6,2,1,white);
  if(type===1){box(8,9,1,4,shade);box(7,10,3,1,shade)}
  else{box(9,8,2,2,shade);box(8,10,2,1,shade);box(7,11,2,2,shade)}
 }
 return pic
}
const suppliesArt=supplies.map((_,i)=>i?itemArt(i):null);
const itemRule=k=>!k?'':k===2?'Охота и арена':'Только охота';
function itemTitle(k){return [supplies[k][0],supplies[k][1],itemRule(k)].filter(Boolean).join(' · ')}
function useSlot(slot){
 if(!me||bigMap||!$('veil').hidden||!me[34][slot*2])return;
 send('use',{slot:slot+1,version:me[35]})
}
function inventory(s){
 const visible=!!me&&me[5]>0&&s.phase>=2&&s.phase<=4&&s.settings.supplies&&s.settings.mode!==4;
 $('inventory').hidden=!visible;
 if(!visible){$('replace').hidden=true;return}
 const [left,,right]=me[34],version=me[35];
 const old=prev?.p.find(f=>f[0]===me[0]);
 if(old&&old[35]!==version){
  const gained=[0,2].filter(i=>me[34][i]&&(old[34][i]!==me[34][i]||old[34][i+1]<me[34][i+1]));
  if(gained.length){toast(gained.map(i=>itemTitle(me[34][i])).join('  ·  '));tone(530,840,.13)}
  if(old[32].length>me[32].length)toast('Снята метка «'+curses[old[32][0]][0]+'»')
 }
 itemIds.forEach((id,i)=>{
  const button=$(id),k=me[34][2*i],n=me[34][2*i+1],key=keyFor(id);
  const wait=k&&me[36]>0?(Math.ceil(me[36]/100)/10).toFixed(1):'';
  const disabled=!k||!!wait||me[5]<=0||!!(me[19]&8)||s.phase===3||
   (k===1&&me[28]===10000)||(k===2&&!!me[37])||(k===4&&!me[32].length);
  const tag=[k,n,key,disabled].join('/');
  if(button.dataset.tag===tag){
   const timer=button.querySelector('span');
   if(timer.textContent!==wait)timer.textContent=wait;
   return
  }
  button.dataset.tag=tag;button.disabled=disabled;
  button.title=itemTitle(k);button.setAttribute('aria-label',button.title+' × '+n);
  button.style.setProperty('--tint',supplies[k][2]);
  button.innerHTML='<kbd>'+key+'</kbd><strong>'+(k?'×'+n:'')+'</strong><span>'+wait+'</span><small>'+
   (!k?'Пусто':k===2?'Арена ✓':'Охота')+'</small>';
  if(k)button.prepend(itemArt(k));
  button.onclick=()=>useSlot(i)
 });
 let near=null,range=s.swapRange;
 if(left&&right&&me[5]>0&&s.phase===2){
  for(const d of s.drops){
   if(d[3]===left||d[3]===right)continue;
   const distance=Math.hypot(me[3]-d[1],me[4]-d[2]);
   if(distance<range){near=d;range=distance}
  }
 }
 const panel=$('replace');
 panel.hidden=!near;
 if(!near)return;
 const tag=near[0]+'/'+version;
 if(panel.dataset.tag===tag)return;
 panel.dataset.tag=tag;
 const k=near[3];
 panel.innerHTML='<b>'+supplies[k][0]+'</b><small>'+supplies[k][1]+' · '+itemRule(k)+'</small><div></div>';
 panel.querySelector('b').prepend(itemArt(k));
 [left,right].forEach((current,i)=>{
  const b=document.createElement('button');
  b.append(itemArt(current),'Заменить '+(i+1));
  b.title='Потерять '+supplies[current][0].toLowerCase()+' × '+me[34][2*i+1];
  b.onclick=()=>send('swap',{slot:i+1,version,drop:near[0]});
  panel.lastChild.append(b)
 })
}
function drawSupplies(s,t){
 for(const [,x,y,ms] of s.lures){
  disk(x,y,s.lureRange,'#ff55300b');
  disk(x,y,s.lureRange,'#ff854b5c',2);
  disk(x,y,18+(t*60)%80,'#ff895da8',2);
  shine(x,y,48,'#ff5e3daf');g.drawImage(suppliesArt[3],x-19,y-22,38,38);
  label(Math.ceil(ms/1000)+' с',x,y+28,'#ffd3a6',15)
 }
 for(const [id,x,y,k] of s.drops){
  const tint=supplies[k][2],h=y+Math.sin(t*4+id)*3;
  shine(x,h,30,tint+'77');disk(x,h,17,'#150c1add');disk(x,h,17,tint,1.5);
  g.drawImage(suppliesArt[k],Math.round(x)-16,Math.round(h)-16,32,32)
 }
}
function drawCurses(x,y){
 me[32].forEach((id,i)=>{
  const [,effect,graphic]=curses[id],top=y+i*21;
  rect(x,top,135,20,'#320f21ee');
  g.save();g.translate(x+2,top+2);g.scale(.67,.67);g.lineWidth=2;g.strokeStyle='#ff8498';g.stroke(icons[graphic]);g.restore();
  label(effect,x+22,top+14,'#ffacb7',11,'left')
 });
 if(me[41])label(me[41]===1?'Берсерк':'Стеклянная пушка',x,y+(me[32].length+!!me[37])*21+14,'#ff87ae',12,'left');
 if(me[37])label('Скорость +30% · '+Math.ceil(me[37]/1000)+' с',x,y+me[32].length*21+14,'#71ffe6',12,'left')
}
let bindings=storedBindings(),listening=null;
const keyFor=id=>keyName(bindings[id][0]);
const walkKeys=()=>[0,1].map(n=>['up','left','down','right'].map(id=>keyName(bindings[id][n])).join('')).join(' / ');
function drawBindings(message){
 $('bindings').replaceChildren();
 for(const [id,keys] of Object.entries(bindings)){
  const title=document.createElement('span');
  title.textContent=actions[id][0];$('bindings').append(title);
  keys.forEach((code,i)=>{
   const b=document.createElement('button');
   const selected=listening?.id===id&&listening.index===i;
   b.textContent=selected?'…':keyName(code);
   b.className='secondary'+(selected?' listen':'');
   if(keys.length===1)b.style.gridColumn='span 2';
   b.onclick=()=>{listening={id,index:i};drawBindings('Нажмите клавишу или боковую кнопку мыши. Esc — отмена.')};
   $('bindings').append(b)
  })
 }
 $('keyHint').textContent=message||'Выберите действие и нажмите клавишу или боковую кнопку мыши М4 / М5.'
}
function bind(code){
 if(!validKey(code)){ $('keyHint').textContent='Нажмите клавишу или боковую кнопку М4 / М5.';return }
 const {id,index}=listening;
 const conflict=Object.keys(bindings).find(k=>bindings[k].includes(code));
 if(conflict&&bindings[id][index]!==code){
  $('keyHint').textContent=keyName(code)+' уже занята действием «'+actions[conflict][0]+'». Выберите другую клавишу.';return
 }
 saveBindings({...bindings,[id]:bindings[id].map((v,i)=>i===index?code:v)})
}
function saveBindings(next){
 bindings=next;listening=null;
 const stored=prefs.set('bloodmoon.keys',JSON.stringify(next));
 drawBindings(stored?'Настройки сохранены на этом устройстве.':'Настройки действуют до закрытия страницы.');
 choose(hero);lastCards='';resetKeys()
}
const toolsMenu=$('toolsMenu');
function expandTools(open){
 toolsMenu.parentElement.classList.toggle('open',open);
 toolsMenu.setAttribute('aria-expanded',String(open))
}
toolsMenu.onclick=()=>expandTools(toolsMenu.getAttribute('aria-expanded')!=='true');
document.addEventListener('click',e=>{if(!toolsMenu.contains(e.target))expandTools(false)});
$('controls').innerHTML=icon('controls');
$('controls').onclick=()=>{modal();$('rules').hidden=true;$('settings').hidden=false;drawBindings()};
$('defaults').onclick=()=>saveBindings(defaults);
$('done').onclick=()=>$('close').click();
function choose(i){
 hero=i;if(!state?.phase)prefs.set("hero",String(i));
 document.querySelectorAll('.hero').forEach((el,j)=>{el.classList.toggle('on',j==i);el.setAttribute('aria-pressed',j==i)});
 $('desc').textContent=descs[i];
 const kit=kits[i];
 $('kit').style.setProperty('--accent',colors[i]);
 $('kit').innerHTML=icon(kit.icon)+'<div><kbd>'+keyFor('ability')+'</kbd> <b>'+kit.name+'</b> · '+kit.cd+' с</div>'+
  icon('halo')+'<div><b>'+kit.passive+'</b> · '+kit.trait+'</div>'+
  icon('dash')+'<div><b>'+kit.dash+'</b> · '+kit.move+'</div>';
 $('kit').firstElementChild.nextElementSibling.title=kit.ability;
 $('mapKey').textContent=keyFor('map');$('walkKeys').textContent=walkKeys();
 $('interactKey').textContent=keyFor('interact');
 $('itemKeys').textContent=itemIds.map(keyFor).join(' и ');
 $('pickKeys').textContent=pickIds.map(keyFor).join(', ');
 $('dashKey').textContent=keyFor('dash');$('abilityKey').textContent=kit.name+' ('+keyFor('ability')+')';
 $('abilityHelp').textContent=kit.ability
}
choose(hero);
function modal(share=false){
 $('decision').hidden=true;$('altar').hidden=true;$('recipes').hidden=true;
 if(me&&!state?.realm){
  const bonuses=[0,1,2].filter(i=>me[27]&(1<<i)).map(i=>upgradeText(i,me[2]));
  const alt=me[46]?.path===2?pathsByHero[me[2]]:null;
  $('abilityKey').textContent=castName(me)+' ('+keyFor('ability')+')';
  $('abilityHelp').textContent=[...(alt&&me[2]!==2?alt.slice(1):[kits[me[2]].ability]),...bonuses,
   ...(alt&&me[2]===2?alt:[])].join(' · ')
 }
 resetKeys();listening=null;$('settings').hidden=true;$('veil').hidden=false;$('share').hidden=!share;$('rules').hidden=share;
 $('quit').hidden=!me||!state.phase||(state.realm?!state.solo:!state.p.some(f=>f[13]==1));
 if(share){$('url').value=state.url;drawQR($('qr'),state.url)}
}
$('info').onclick=()=>state?.realm&&me?moonOpen('help'):modal();$('invite').onclick=()=>state?modal(true):toast('Подключение к серверу…');
$('quit').onclick=()=>{send('back');$('close').click()};
$('ok').onclick=$('close').onclick=()=>{listening=null;$('veil').hidden=true};
$('veil').onclick=e=>{if(e.target==$('veil'))$('close').click()};
$('copy').onclick=async()=>{let input=$('url');input.select();input.setSelectionRange(0,100);
 try{if(navigator.clipboard)await navigator.clipboard.writeText(input.value);else if(!document.execCommand('copy'))throw Error();toast('Ссылка скопирована')}catch{toast('Выделите ссылку и выберите «Копировать»')}};
const reasons={phase:'Дождитесь начала боя',dead:'Герой выбыл',frozen:'Герой заморожен',dashing:'Сначала завершите рывок',cooldown:'Перезарядка',direction:'Сначала укажите направление',noTarget:'Нет цели в радиусе атаки'};
let actionSeq=0,ack=0;
const shown=new Map();
function actionHint(op,reason,ms){
 const key=op+reason,now=performance.now();
 if(now-(shown.get(key)??-Infinity)<1200)return;
 shown.set(key,now);
 toast(reasons[reason]+(reason==='cooldown'?' · '+(Math.ceil(ms/100)/10)+' с':''),900);
 tone(175,115,.07,'triangle',.03)
}
function acknowledge(s){
 for(const [seq,op,reason,ms] of s.replies||[]){
  if(seq<=ack)continue;
  ack=seq;
  if(+$(op).dataset.pending===seq)$(op).classList.remove('waiting');
  if(reason!=='ok')actionHint(op,reason,ms)
 }
}
function send(op,body={}){
 if(ws?.readyState!==1)return;
 if(op==='dash'||op==='ability'){
  const button=$(op),seq=++actionSeq;
  body={...body,round:state.round,seq};
  button.dataset.pending=seq;button.classList.add('waiting');
  setTimeout(()=>{if(+button.dataset.pending===seq)button.classList.remove('waiting')},500)
 }
 ws.send(JSON.stringify({op,...body}))
}
$('quick').onclick=()=>send('quick');
$('practice').onclick=()=>send('practice',{hero,name:$('nick').value.trim()||randomName()});
$('mapClose').onclick=()=>{bigMap=false};
const lessonKey='bloodmoon.lesson';
let skipped=0,lessonStep=0,lessonStart=0,lessonRound='',previousLesson=0;
$('tutorialOn').checked=prefs.get('tutorial')!=='off';
$('tutorialOn').onchange=()=>prefs.set('tutorial',$('tutorialOn').checked?'on':'off');
function skipLesson(mask){
 skipped|=mask;
 seat.set(lessonKey,lessonRound+':'+skipped);
 tutorial(state)
}
$('nextTip').onclick=()=>skipLesson(lessonStep);
$('skip').onclick=()=>skipLesson(31);
function tutorial(s){
 const active=s.practice&&$('tutorialOn').checked&&s.phase===2&&me[5]>0;
 $('lesson').hidden=true;
 for(const id of ['dash','ability'])$(id).classList.remove('guided');
 if(!active)return;
 const token=s.seed+'-'+s.round+'-'+s.me;
 if(token!==lessonRound){
  lessonRound=token;previousLesson=s.lesson;lessonStep=0;
  const [key,value]=(seat.get(lessonKey)||'').split(':');
  skipped=key===token?(Number(value)&31):0
 }
 const changed=s.lesson&~previousLesson;
 previousLesson=s.lesson;
 if(changed&&!skipped)tone(550,830,.13);
 const step=[1,2,4,8,16].find(bit=>!((s.lesson|skipped)&bit));
 if(!step){
  if(changed&&skipped!==31)toast('На арену перейдёте с текущим запасом HP');
  return
 }
 const now=performance.now();
 if(lessonStep!==step){lessonStep=step;lessonStart=now}
 if(bigMap||me[15].length&&step!==16)return;
 const tips={
  1:mobile?'Ведите пальцем слева':walkKeys()+' · Пройдите несколько шагов',
  2:mobile?'Нажмите рывок справа':keyFor('dash')+' · Сделайте рывок',
  4:me[2]===0&&!s.target?'Подойдите к монстру':mobile?'Нажмите знак героя справа':keyFor('ability')+' · Примените способность',
  8:'Подберите кристалл опыта',
  16:mobile?'Коснитесь карточки':pickIds.map(keyFor).join(' / ')+' · Выберите улучшение'
 };
 const help={1:'Двигайтесь в любую сторону',2:'Сначала сделайте шаг',4:kits[me[2]].name,8:'Ищите голубой ромб',16:'Повысьте уровень, собрав опыт'};
 $('tip').textContent=tips[step]+(now-lessonStart>=8000?' · '+help[step]:'');
 $('lesson').hidden=false;
 if(step===2||step===4)$(step===2?'dash':'ability').classList.add('guided')
}
$('join').onclick=()=>{let name=$('nick').value.trim()||randomName();prefs.set("nick",name);send('join',{hero,name});$('nick').blur()};
$('nick').onkeydown=e=>{if(e.key=='Enter')$('join').click()};
$('leave').onclick=()=>send('leave');$('start').onclick=()=>send('start');
$('reroll').innerHTML=icon('dice')+'Сменить · 1';
$('tieRule').onchange=e=>send('rule',{rule:+e.target.value});
$('huntTime').onchange=e=>send('time',{time:+e.target.value});$('duelTime').onchange=e=>send('arena',{time:+e.target.value});
const sessionKey='bloodmoon.seat';
let resuming=false,retryTimer,lastPacket=0;
function disconnected(){
 connected=false;resetKeys();lastUI='';
 $('practice').disabled=$('join').disabled=true;
 $('network').textContent='Переподключение…';
 $('status').classList.add('off');
 $('retry').hidden=false;
 clearTimeout(retryTimer);retryTimer=setTimeout(connect,1100)
}
$('retry').onclick=()=>{clearTimeout(retryTimer);connect()};
addEventListener('pagehide',()=>ws?.close());
function connect(){
 if(ws&&ws.readyState<2)return;
 lastPacket=performance.now();
 ws=new WebSocket('ws://'+location.host+'/play');
 ws.onopen=()=>{
 $('retry').hidden=true;
 const ticket=seat.get(sessionKey);
 resuming=!!ticket;
 if(ticket)send('resume',{name:ticket});
 connected=true;$('network').textContent='Локальная сеть';$('status').classList.remove('off')};
 ws.onclose=disconnected;
 ws.onmessage=e=>{
 lastPacket=performance.now();
 let s=JSON.parse(e.data);
 if(resuming&&!s.me&&!s.msg)return;
 resuming=false;
 seat.set(sessionKey,s.session||null);
 if(s.realm){acceptRealm(s);return}
 if(state?.realm)leaveRealm();
 if(s.round!==state?.round)shown.clear();
 acknowledge(s);
 readTerrain(s,state);arrived=performance.now();
 prev=state&&s.phase==state.phase&&s.round==state.round?state:null;state=s;
 me=s.p.find(f=>f[0]==s.me);
 if(me&&s.pos)[me[3],me[4]]=s.pos;
 checkAltar(s);
 if($('book').disabled)$('book').disabled=false;
 $('book').classList.toggle('ready',!!me?.[15].some(k=>k>=firstEvolution));
 if(!$('veil').hidden&&!$('recipes').hidden) {
  const prior=prev?.p.find(f=>f[0]===s.me);
  if(!prev||prior?.[16]!==me?.[16])showBook()
 }
 if(me&&me[2]!==hero)choose(me[2]);
 if(s.msg&&prev?.msg!=s.msg)toast(s.msg);
 if(lastPhase!=s.phase){
 resetKeys();watchId=0;bigMap=false;lastPhase=s.phase;particles=[];flashes=[];floats=[];if((s.phase==1||s.phase==3)&&me){$('veil').hidden=true;listening=null;tone(170,680,.7,'triangle',.13)}
 if(s.phase==5&&me){$('toast').hidden=true;$('close').click();
 if(s.outcome==='draw'){tone(330,330,.18);setTimeout(()=>tone(392,392,.2),190)}
 else tone(victory(s)?395:210,victory(s)?960:63,1,'triangle',.16)}
 }
 if(s.phase===4&&s.autoPicks&&prev?.phase!==4)toast('Автовыбор улучшений · '+s.autoPicks);
 if(prev&&prev.room!==s.room){particles=[];flashes=[];floats=[];bigMap=false;resetKeys()}
 else if(prev&&s.phase>0)events(s,prev);
 let id=[s.me,s.phase,s.host,s.duration,s.arenaTime,s.relativeHP,s.win,JSON.stringify(s.settings),s.p.map(p=>[p[0],p[13]]).join('.')].join('|');
 if(lastUI!=id){lastUI=id;interfaceUpdate(s)}
 let list=me&&me[5]>0&&(s.phase==2||s.phase==3)?me[15]:[],key=list.length?me[24]:'';
 if(list.length){
  const count=s.phase===3?'Автовыбор через '+Math.ceil(s.t/1000)+' с · Осталось '+me[25]:'Ур. '+(me[16]+2)+' · Осталось '+me[25];
  if($('pending').textContent!==count)$('pending').textContent=count
 }
 if(me)tutorial(s);
 if(s.practice&&s.phase===3&&prev?.phase===2)toast('На арене нет лечения · Сохраните HP');
 inventory(s);classicUI(s);
 if(list.length)key+=':'+me[46]?.path;
 if(lastCards!=key){lastCards=key;showPicks(list)}
 if(list.length)updateForecast(s);
 };
}
function row(f,text){
 let el=document.createElement('div');el.className='row';el.append(portrait(f[2]));
 let b=document.createElement('b');b.textContent=f[1]+(f==me?' · вы':'');el.append(b);
 let sm=document.createElement('small');sm.textContent=text;el.append(sm);return el
}
function interfaceUpdate(s){
 const play=s.phase>0&&!!me,host=s.me==s.host&&!!me;
 document.body.classList.toggle('play',play);$('match').hidden=!play;$('setup').hidden=!!me;$('lobby').hidden=!me;
 $('practice').disabled=!connected||!!s.phase||s.p.length>0;
 $('join').disabled=!connected||s.phase!=0||s.p.length>=8;
 $('join').innerHTML=icon('swords')+(s.phase?'Идёт бой · ждите лобби':s.p.length>=8?'Лобби заполнено':'Войти в лобби');
 $('tieHelp').textContent=s.relativeHP
  ?'По таймеру решает процент оставшегося HP, затем число побед над героями и порядок входа.'
  :'По таймеру решает запас HP, затем число побед над героями, монстрами и порядок входа.';
 if(!me){$('result').hidden=true;return;}
 if(!play){
 $('result').hidden=true;
 $('tieRule').disabled=!host;$('tieRule').value=s.relativeHP;
 $('count').textContent=s.p.length+' / 8';
 $('huntTime').disabled=$('duelTime').disabled=!host;$('huntTime').value=s.duration;$('duelTime').value=s.arenaTime;
 matchLobby(s,host);return
 }
 $('result').hidden=s.phase!=5;
 if(s.phase===5)results(s,host);
}
// Appended player fields 24–28: offer ID, pending choices, reroll, active upgrades, HP in basis points.
// Fields 29–31 hold acquired evolutions, remaining shield and seconds until recharge.
function pick(i,offer=me?.[24]){
 if(me?.[15]?.[i]!==undefined&&offer===me[24])send('pick',{level:me[16],choice:me[15][i],offer})
}
const valueNames=['Базовый удар','Базовая скорость','Интервал, с','Снаряды','HP','Клинки','Цели на линии','Рывок, с','Крит, %','Импульс','Броня, %','Сбор опыта','Скорость выстрела','Замедление, с','Яд за 0,5 с','Переходы','Снаряды волны','Дальность поиска','Ярость, %','Бонус рывка, %','Огонь за 0,5 с','Щит','Возврат, %','Отскоки','Способность, с','Удар копии'];
function updateForecast(s){
 for(const [k,before,after] of s.forecast||[]){
  const el=$('choices').querySelector('[data-skill="'+k+'"]');
  if(!el)continue;
  const label=k===19&&me[2]===4?'След, с':valueNames[k];
  const fmt=v=>(v/100).toLocaleString('ru-RU');
  let text=label+' '+fmt(before)+' → '+fmt(after);
  if(k===4){
   const hp=me[5];
   text=hp+'/'+fmt(before)+' → '+hp+'/'+fmt(after)+' HP';
   if(s.phase===3&&s.relativeHP)text+=' · '+Math.round(me[28]/100)+'% → '+Math.round(me[28]*before/after/100)+'%'
  }
  if(k===19&&me[2]===2&&me[46]?.path===2)text='Защита, с '+fmt(before)+' → '+fmt(after);
  if(k===11&&s.phase===3)text='На арене нет опыта';
  if(el.textContent!==text)el.textContent=text
 }
}
function showPicks(list){
 $('cards').hidden=!list.length;
 $('choices').replaceChildren();
 if(!list.length)return;
 const offer=me[24];
 $('reroll').hidden=!me[26];
 $('reroll').innerHTML=icon('dice')+(list.some(k=>k>=perks.length&&k<firstEvolution)?'Сменить и Q':'Сменить · 1');
 $('reroll').onclick=()=>send('reroll',{level:me[16],offer});
 tone(520,1150,.45,'triangle',.1);
 list.forEach((k,i)=>{
  const button=document.createElement('button');
  const evolved=k>=firstEvolution;
  const special=!evolved&&k>=perks.length;
  const kit=kits[me[2]];
  let [name,detail,graphic]=perks[k]||evolutions[k-firstEvolution]||[castName(me),upgradeText(k-perks.length,me[2]),kit.icon];
  const rank=evolved?'Эволюция':special?keyFor('ability'):(me[14][k]+1)+'/'+state.caps[k];
  let pair=null;
  if(evolved)pair=state.recipes[k-firstEvolution];
  else if(me[29].length<2)pair=state.recipes.find((ids,n)=>ids.includes(k)&&!me[29].includes(n));
  if(k===25&&me[14][25])detail='+7 урона за выстрел копии';
  if(k===14&&me[14][k])detail='Урон ядом выше каждые 0,5 с';
  if(k===19)detail=me[2]===2&&me[46]?.path===2?'+0,15 с защиты':me[2]===4?'+0,35 с ледяного следа':'+45% к урону рывка';
  if(k===9&&me[14][k])detail='+10 к урону импульса на охоте';
  if(pair&&!evolved){
   const needed=pair.reduce((sum,id)=>sum+Math.max(0,3-me[14][id]-(id===k?1:0)),0);
   const recipe=evolutions[state.recipes.indexOf(pair)][0];
   detail+=needed?' · До «'+recipe+'» ещё '+needed:' · Откроет «'+recipe+'»'
  }
  button.className=evolved?'pick evolution':special?'pick special':'pick';
  button.innerHTML='<small>'+keyFor(pickIds[i])+'</small>'+icon(graphic)+
   '<b>'+name+' <em>'+rank+'</em></b><span>'+detail+'</span>'+
   (k<perks.length?'<span class="forecast" data-skill="'+k+'"></span>':'')+(pair?recipeProgress(pair):'');
  button.onclick=()=>pick(i,offer);
  $('choices').append(button)
 })
}
let keys={},joy=null,oldMove='',lastMove=0;
function resetKeys(){keys={};joy=null;oldMove=''}
function movement(){
 const held=id=>Number(bindings[id].some(code=>keys[code]));
 if(joy)return{x:joy.dx/40,y:joy.dy/40};
 return{x:held('right')-held('left'),y:held('down')-held('up')}
}
function move(dash=false){
 if(state?.realm)return moonWalk();
 if(!me||!state.phase||state.phase==5||!me[5])return;
 let v=movement(),id=v.x+','+v.y;
 if(dash||id!=oldMove||performance.now()-lastMove>250){send(dash?'dash':'move',v);oldMove=id;lastMove=performance.now()}
}
setInterval(move,40);
setInterval(()=>{
 // A stalled TCP connection can outlive a short Wi-Fi outage.
 if(ws&&ws.readyState<2&&performance.now()-lastPacket>9000){
  ws.onopen=ws.onmessage=ws.onclose=null;ws.close();disconnected()
 }else send('ping')
},2000);
function pressAction(e){

 if(e.ctrlKey||e.altKey||e.metaKey)return;
 if(!$('veil').hidden){
  if(e.code==='Escape'){
   if(listening){listening=null;drawBindings()}else $('close').click()
  }else if(listening){
   e.preventDefault();if(!e.repeat)bind(e.code)
  }
  return
 }
 if(state?.realm&&me)return moonKey(e);
 if(!me||!state.phase||state.phase==5||e.target.matches?.('input,select,textarea'))return;
 const id=Object.keys(bindings).find(k=>bindings[k].includes(e.code));
 if(!id)return;
 e.preventDefault();if(e.repeat)return;
 keys[e.code]=true;
 if(id==='map')bigMap=!bigMap;
 else if(!me[5])return;
 else if(id==='ability')send('ability');
 else if(id==='interact')interact();
 else if(itemIds.includes(id))useSlot(itemIds.indexOf(id));
 else if(pickIds.includes(id))pick(pickIds.indexOf(id));
 else move(id==='dash')
}
addEventListener('keydown',pressAction);
function releaseAction(code){
 if(keys[code]){delete keys[code];move()}
}
addEventListener('keyup',e=>releaseAction(e.code));
// Back/forward are mouse buttons 3/4 in DOM. Keep navigation outside play.
const mouseHeld=new Set();
function sideButton(e){
 if(e.button!==3&&e.button!==4)return;
 const code='Mouse'+(e.button+1);
 const assigned=Object.values(bindings).some(group=>group.includes(code));
 const playing=me&&state.phase>0&&state.phase<5;
 if(!listening&&!mouseHeld.has(code)&&!(playing&&assigned))return;
 e.preventDefault();
 e.stopPropagation();
 if(e.type==='mousedown'){
  if(mouseHeld.has(code))return;
  mouseHeld.add(code);
  pressAction({code,target:e.target,preventDefault:()=>e.preventDefault()})
 }else if(e.type==='mouseup'){
  mouseHeld.delete(code);
  releaseAction(code)
 }
}
for(const type of ['mousedown','mouseup','auxclick'])addEventListener(type,sideButton,true);
addEventListener('blur',()=>mouseHeld.clear());
addEventListener('blur',resetKeys);
$('interact').onclick=interact;
for(const op of ['dash','ability'])$(op).onpointerdown=e=>{
 if(e.button!==0)return;
 e.preventDefault();
 if($(op).getAttribute('aria-disabled')==='true'){
  const ms=me[op==='dash'?11:20];
  actionHint(op,![2,4].includes(state.phase)?'phase':me[19]&8?'frozen':ms?'cooldown':'dashing',ms);
  return
 }
 if(op==='dash')move(true);else send('ability')
};
let arena=$('arena'),g=arena.getContext('2d');
arena.onpointerdown=e=>{if(state?.realm)return moonClick(e);if(e.button!==0)return;if(bigMap||(e.clientX>=mini.x-5&&e.clientY>=mini.y-5&&e.clientY<=mini.y+mini.size+5)){bigMap=!bigMap;return}if(!me?.[5]||joy||e.clientX>W*.75)return;arena.setPointerCapture(e.pointerId);joy={id:e.pointerId,x:e.clientX,y:e.clientY,dx:0,dy:0}};
arena.onpointermove=e=>{if(joy?.id!=e.pointerId)return;let x=e.clientX-joy.x,y=e.clientY-joy.y,k=Math.max(1,Math.hypot(x,y)/40);joy.dx=x/k;joy.dy=y/k};
arena.onpointerup=arena.onpointercancel=arena.onlostpointercapture=e=>{if(joy?.id==e.pointerId){joy=null;move()}};
function resize(){
 W=innerWidth;H=innerHeight;mobile=matchMedia('(pointer:coarse)').matches||W<680;dpr=Math.min(2,devicePixelRatio||1);
 arena.width=W*dpr;arena.height=H*dpr;g.setTransform(dpr,0,0,dpr,0,0);g.imageSmoothingEnabled=false;
 scenery($('scene'),W,H);$('sparks').width=W;$('sparks').height=H
}
addEventListener('resize',resize);


let maps={},particles=[],floats=[],flashes=[],lastFrame=0;
function makeMap(duel,s){
 let size=duel?900:2110,tex=surface(size,size),c=tex.getContext('2d'),rand=seeded(duel?9128:s.seed),int=n=>Math.floor(rand()*n);
 c.translate(size/2,size/2);
 function box(x,y,w,h,k){c.fillStyle=k;c.fillRect(x|0,y|0,w,h)}
 function circle(r,k,l=1){c.beginPath();c.arc(0,0,r,0,TAU);c.strokeStyle=k;c.lineWidth=l;c.stroke()}
 box(-size/2,-size/2,size,size,duel?'#2a1929':'#181a28');
 for(let i=0;i<(duel?900:2900);i++){
 let x=int(size)-size/2,y=int(size)-size/2;
 for(let j=0;j<20;j++)box(x+int(48),y+int(40),int(18),int(15),i%2?'#0c091a15':'#60455b13')
 }
 for(let y=-1000;y<1000;y+=12)for(let x=-1008+(y%24?0:8);x<1000;x+=16){
 let d=Math.hypot(x,y);
 if(duel?d<392:d<90||Math.abs(d-600)<21||Math.abs(Math.abs(x)-Math.abs(y))<23||Math.abs(x+Math.sin(y/83)*42)<26+int(18)||Math.abs(y+Math.sin(x/86)*40)<26+int(16)){
 let k=duel?['#362137','#352134','#402338','#48293a']:['#242536','#2d2b3d','#232536','#29273b'];
 if(int(18)){box(x,y,15,11,'#12101e');box(x,y,15,10,k[int(4)]);box(x+1,y,13,1,'#eed0ff0c');box(x,y+9,1,1,'#151324')}
 }}
 for(let i=0;i<size*19;i++){
 let x=int(size)-size/2,y=int(size)-size/2;
 box(x,y,1+int(4),1,int(2)?'#0000002f':'#ffcfcf0d');
 if(!duel&&int(7)==0){
 let k=['#34364b','#332e44','#252e3d','#39293e'][int(4)];
 for(let j=0;j<5;j++)box(x+int(9),y+int(4),1,1+int(4),k);
 if(int(5)==0)box(x+1,y,2,2,'#ac445c')
 }}
 for(let d of duel?[73,77,145,147,200,210,215,287,290,361,371,380]:[63,66,79])circle(d,duel?'#a255545e':'#71596660');
 c.save();
 for(let i=0;i<24;i++){
 c.rotate(Math.PI/12);let r=duel?369:71;box(-2,r-2,4,4,duel?'#af5352':'#544559');box(-1,r-3,2,6,'#dc875855');
 if(i%3==0){box(-1,r-9,2,7,'#8e5a56');box(-4,r-7,8,1,'#8e5a56')}
 }
 c.restore();
 if(duel){
 let fog=c.createRadialGradient(0,0,379,0,0,448);
 fog.addColorStop(0,'#100b1700');fog.addColorStop(1,'#100b17');
 box(-size/2,-size/2,size,size,fog)
 }else{
 for(let j=0;j<4;j++){
 c.rotate(Math.PI/2);box(-1010,1001,2020,54,'#0e0b15');
 for(let i=-1008;i<1009;i+=12){box(i,1001,11,6,'#452e42');box(i,1002,11,1,'#92605c');box(i,1008,11,6,'#271b30');if(i%48==0){box(i-1,995,12,16,'#141020');box(i-1,994,12,10,'#4a3448');box(i,994,10,1,'#936860')}}
 }
 }
 if(!duel){
 const tones=s.regions.map(i=>regionColors[i]);
 for(let i=0;i<4;i++){
 let h=tones[i];c.save();c.translate((i%2?1:-1)*595,(i<2?-1:1)*595);
 let fall=c.createRadialGradient(0,0,85,0,0,650);
 fall.addColorStop(0,h+'48');fall.addColorStop(1,h+'00');box(-650,-650,1300,1300,fall);
 for(let j=0;j<570;j++){
 let a=rand()*TAU,r=140+rand()*380,x=Math.cos(a)*r,y=Math.sin(a)*r;
 if(Math.abs(x)>385||Math.abs(y)>385)continue;
 box(x-4,y,10,3,'#06091770');box(x,y-5,3,6,h+'40');box(x+1,y-6,1,2,h+'c0');box(x-2,y-3,2,4,h+'69')
 }
 c.beginPath();c.arc(0,0,108,0,TAU);c.fillStyle='#161425c2';c.fill();
 for(let r of [36,41,88,92,104,108])circle(r,h+'67');
 for(let j=0;j<32;j++){
 c.rotate(Math.PI/16);box(-1,95,2,6,h+'ab');
 if(j%4==0){box(-6,88,12,22,'#171223');box(-5,88,10,17,'#584362');box(-6,88,12,5,'#90758c');box(-3,87,6,6,h);box(-1,86,2,5,'white')}
 }
 c.restore()
 }
 }

 return tex
}
function burst(x,y,k,n=8){
 for(let i=0;i<n;i++){let a=Math.random()*TAU,d=30+Math.random()*90;particles.push({x,y,vx:Math.cos(a)*d,vy:Math.sin(a)*d,ttl:.24+Math.random()*.15,k})}
}
function events(s,old){
 if(!me)return;
 for(let [x,y,u,v] of s.arc||[])flashes.push({x,y,u,v,ttl:.14});
 const alive=new Set(s.m.map(m=>m[0]));
 for(let m of old.m)if(!alive.has(m[0]))burst(m[1],m[2],'#f04a4f');
 let oldMe=old.p.find(p=>p[0]==s.me);
 if(oldMe&&oldMe[5]>0&&me[5]>oldMe[5]){tone(520,1150,.3,'sine',.09);burst(me[3],me[4],'#ff5064',14);floats.push({x:me[3],y:me[4]-56,ttl:.8,heal:true,n:me[5]-oldMe[5]})}
 if(oldMe&&oldMe[5]>me[5])tone(120,40,.14,'sawtooth',.045);
 if(oldMe&&me[8]>oldMe[8])tone(940,1400,.13,'sine',.04);
 let seen=new Set(old.b.map(b=>b[0]));
 if(s.b.some(b=>b[5]==s.me&&!seen.has(b[0])))tone(330,63,.12,'triangle',.04);
 for(let f of s.p){
 let o=old.p.find(p=>p[0]==f[0]);if(!o)continue;
 if(f[3]===null)continue;
 if(f[5]<o[5]&&o[5]-f[5]>=4)floats.push({x:f[3],y:f[4]-45,ttl:.6,n:o[5]-f[5]});
 if(f[12]==2&&o[12]!=2){burst(f[3],f[4],colors[f[2]],16);if(f==me)tone(130,660,.19,'triangle',.11)}
 }
}
function rect(x,y,w,h,k){g.fillStyle=k;g.fillRect(Math.round(x),Math.round(y),Math.round(w),Math.round(h))}
function disk(x,y,r,k,width=0){g.beginPath();g.arc(x,y,r,0,TAU);if(width){g.strokeStyle=k;g.lineWidth=width;g.stroke()}else{g.fillStyle=k;g.fill()}}
function shine(x,y,r,k){let q=g.createRadialGradient(x,y,0,x,y,r);q.addColorStop(0,k);q.addColorStop(1,'transparent');rect(x-r,y-r,2*r,2*r,q)}
function label(v,x,y,k='#fff4d6',sz=14,align='center',serif=false){
 g.textAlign=align;g.font='bold '+sz+'px '+(serif?'Georgia,serif':'"Segoe UI",sans-serif');
 g.lineWidth=3.5;g.strokeStyle='#090713eb';g.lineJoin='round';g.strokeText(v,x,y);g.fillStyle=k;g.fillText(v,x,y)
}
function bar(x,y,w,h,frac,k){rect(x-1,y-1,w+2,h+2,'#110914');rect(x,y,w,h,'#4f2d3b');rect(x,y,w*Math.max(0,Math.min(1,frac)),h,k);rect(x,y,w*frac,1,'#ffffff55')}
function timeFmt(t){let n=Math.max(0,Math.ceil(t/1000));return Math.floor(n/60)+':'+String(n%60).padStart(2,'0')}
function statusMarks(bits,x,y,t){
 if(bits&1)disk(x,y,21,'#8bdfff',2);
 if(bits&2)disk(x,y,18,'#b3ed53',2);
 if(bits&4)for(let i=-1;i<=1;i++){
  const h=7+4*Math.sin(t*17+i*3);
  rect(x+i*8-3,y+10-h,7,h,'#ff5426');rect(x+i*8-1,y+6-h,3,6,'#ffe774')
 }
 if(bits&8){
  disk(x,y,25,'#58caff63');disk(x,y,25,'#a8f4ff',3);
  for(let i=-1;i<=1;i++)rect(x+i*9-2,y-21,4,36,'#dcfcff99')
 }
}
// Effect order follows EffectKind on the server. All geometry is in world units.
function groundEffect([kind,owner,x,y,u,v,r,age,life],t,duel){
 if(kind===10)return;
 const hostile=duel&&hostileId(owner),phase=age/life;
 const color=['#6df8cf','#ff813a','#ff622d','#ffd180','#acf75b','#89edff','#7bcfff','#fff277','#ffc054','#ffc86a','#b994ff','#ffe58c','#ff843f','#ffcb59'][kind];
 const rim=hostile?'#ff5362':color;
 g.save();
 if([2,3,6,12].includes(kind)||x!==u||y!==v){
  g.beginPath();g.moveTo(x,y);g.lineTo(u,v);g.lineCap='round';
  g.lineWidth=r*2;g.strokeStyle=rim+(kind===0&&age<400?'44':'99');g.stroke();
  g.lineWidth=r*2-5;g.strokeStyle=color+'44';g.stroke();
  for(let i=0;i<22;i++){
   const k=i/22,px=x+(u-x)*k+Math.sin(i*37)*r*.65,py=y+(v-y)*k+Math.cos(i*13)*r*.65;
   rect(px,py,5,kind===2||kind===12?-12+Math.sin(t*14+i)*7:6,color);rect(px,py,3,3,'#fffada')
  }
 }else if(kind===9){
  disk(x,y,40,color+'38',4);
  for(let i=0;i<8;i++){
   const a=t*3+i*TAU/8;rect(x+Math.cos(a)*39,y+Math.sin(a)*39,5,5,color)
  }
 }else{
  const size=kind===1?phase*r:r;
  disk(x,y,size,color+(kind===1?'14':'22'));disk(x,y,size,rim,3);
  if(kind===0&&age<400){
   disk(x,y,r*(1-age/400),rim,2);
   rect(x-15,y,30,3,rim);rect(x,y-15,3,30,rim)
  }else if(kind===0||kind===4){
   for(let i=0;i<18;i++){
    const a=2.4*i,d=r*Math.sqrt((i+.3)/18);
    const px=x+d*Math.cos(a),py=y+d*Math.sin(a);
    const offset=(t*2+i*.73)%1;
    if(kind===0){
     rect(px,py-80+80*offset,3,19,color);rect(px-2,py-64+80*offset,7,4,'#fff5b9')
    }else rect(px,py-20*offset,7,7,color+'be')
   }
  }else{
   if(kind!==1)disk(x,y,r*phase,color,4);
   for(let i=0;i<40;i++){
    const a=i*TAU/40+t*.4;
    rect(x+Math.cos(a)*size-3,y+Math.sin(a)*size,7,kind===1?-8-6*Math.cos(i+t*20):5,color)
   }
  }
 }
 g.restore()
}
function skillButtons(s){
 const kit=kits[me[2]],hidden=me[2]===3&&me[21]>0;
 const unavailable=me[5]<=0||!!(me[19]&8)||![2,4].includes(s.phase);
 $('matchActions').hidden=s.phase===5||bigMap||me[5]<=0;
 function update(id,graphic,title,ms,active){
  const button=$(id),time=ms>0?(Math.ceil(ms/100)/10).toFixed(1):'';
  const text=id==='ability'&&hidden?'Атака':time;
  const disabled=unavailable||!!time&&!(id==='ability'&&hidden)||id==='ability'&&me[12]===2;
  const key=keyFor(id),tag=[title,text,key,disabled,active].join('/');
  if(button.dataset.tag===tag)return;
  button.dataset.tag=tag;button.setAttribute('aria-disabled',String(disabled));
  button.title=title;button.setAttribute('aria-label',disabled?title+' · '+(time?time+' с':'Недоступно'):title);
  button.classList.toggle('busy',!!text);button.classList.toggle('active',active);
  button.innerHTML=icon(graphic)+'<span>'+text+'</span><kbd>'+key+'</kbd>';
  if(id==='ability')button.style.setProperty('--tint',colors[me[2]])
 }
 update('ability',kit.icon,castName(me),me[20],me[21]>0);
 update('dash','dash',me[2]===2?pathName(me):kit.dash,me[11],me[12]===2||!!me[46]?.guard)
}
function world(s,dt,now){
 let duel=showArena(s),tex=maps[duel]??=makeMap(duel,s),t=s.elapsed/1000,ratio=Math.min(1,(now-arrived)/50),blink=Math.floor(now/170)%2;
 g.fillStyle='#100b17';g.fillRect(0,0,W,H);
 let old=new Map();if(prev)for(let a of [prev.p,prev.m,prev.b,prev.g])for(let f of a)old.set(f[0],f);
 function mix(f,i){let a=old.get(f[0]);return a&&a[i]!==null&&Math.abs(f[i]-a[i])<300?(f[i]-a[i])*ratio+a[i]:f[i]}
 let camera=duel&&me[5]===0?watched(s):me;
 let scale=Math.min(1.35,Math.max(.63,Math.min(W,H)/665));
 let cx=mix(camera,3),cy=mix(camera,4);
 if(duel){
 scale=Math.min(1.45,Math.max(mobile?.65:.79,Math.min(W,H)/(Math.max(260,s.zone)*2+110)));
 let limitX=Math.max(0,s.zone+95-W/scale/2),limitY=Math.max(0,s.zone+140-H/scale/2);
 cx=Math.max(s.center[0]-limitX,Math.min(cx,s.center[0]+limitX));
 cy=Math.max(s.center[1]-limitY,Math.min(cy,s.center[1]+limitY))
 }
 g.save();g.translate(Math.round(W/2-cx*scale),Math.round(H/2-cy*scale));g.scale(scale,scale);
 g.drawImage(tex,-tex.width,-tex.height,tex.width*2,tex.height*2);
 if(duel){
 g.save();g.translate(...s.center);
 g.beginPath();g.rect(-2200,-1800,4400,3600);g.arc(0,0,s.zone,0,TAU);g.fillStyle='#af142444';g.fill('evenodd');
 disk(0,0,s.zone,'#ff314c77',10);disk(0,0,s.zone,'#ff8960',3);
 for(let j=0;j<56;j++){let a=j*TAU/56+t*.09;rect(Math.cos(a)*s.zone-2,Math.sin(a)*s.zone-2,5,5,'#ffd688')}
 g.restore();drawField(s,t)
 }
 for(let i=0;i<(duel?12:20);i++){
 let a=i*TAU/(duel?12:20),d=duel?792:(i%2?1220:344),x=Math.round(d*Math.cos(a)),y=Math.round(d*Math.sin(a));
 rect(x-6,y-14,12,21,'#100d19');rect(x-4,y-13,8,17,'#513346');rect(x-9,y-14,18,6,'#a76d4b');
 shine(x,y-20,55+Math.sin(i+now/150)*7,'#ff5b297a');rect(x-5,y-24,10,10,'#f64025');rect(x-3,y-30+blink*4,5,15-blink*4,'#ff9136');rect(x-2,y-20,4,6,'#ffed86')
 }
 if(!duel){drawTerrain(s,cx,cy,scale,t);drawSeals(s,t)}
 for(const effect of s.fx)groundEffect(effect,t,duel);
 drawSupplies(s,t);
 for(let m of s.g){
 let x=mix(m,1),y=mix(m,2)+Math.sin(t*5+m[0])*2,k=m[3]==5?'#fab8ff':'#55f9de';
 if(Math.abs(x-cx)*scale>W/2+40||Math.abs(y-cy)*scale>H/2+40)continue;
 if(m[3]<0){shine(x,y,26,'#ff205795');heart(x,y,2.4);continue}if(m[3]>5)k='#ffcb59';
 shine(x,y,18,k+'63');rect(x-3,y-6,6,12,k);rect(x-5,y-3,10,6,k);rect(x-2,y-4,2,5,'white')
 }
 function actor(f,i,x,y,sz,flash,walk){
 let pic=sprites[i],w=pic.width*sz,h=pic.height*sz;
 g.save();g.translate(Math.round(x),Math.round(y));g.scale(1,.34);disk(0,29,sz*7,'#070517aa');g.scale(1,1/.34);
 if(walk)g.rotate(Math.sin(now*.018+f[0])*.07);
 if(flash)g.filter='brightness(2.6)';
 g.drawImage(pic,-w/2,-h+13-(walk?blink*3:0),w,h);g.restore()
 }
 for(const [kind,id,x,y,,,,age,life] of s.fx){
  if(kind!==10)continue;
  const owner=s.p.find(f=>f[0]===id);
  if(!owner)continue;
  const tint=duel&&!friendly(owner)?'#fe577e':'#c696ff';
  disk(x,y,18,tint,2);
  g.globalAlpha=Math.min(.62,(life-age)/400);
  actor(owner,owner[2],x,y,2.25,false,false);g.globalAlpha=1;
  for(let j=0;j<5;j++)rect(x-17+j*8,y-((age/18+11*j)%48),3,5,tint)
 }
 for(let m of s.m){
 let x=mix(m,1),y=mix(m,2);if(Math.abs(x-cx)*scale>W/2+85||Math.abs(y-cy)*scale>H/2+115)continue;
 let kind=m[3],sz=[2.5,2.5,3.5,2.6,2.7,3,2.7,2,4,2.6,2.25,3.8][kind];
 if(m[0]===s.target)disk(x,y,27,'#fff093',2);
 huntMonster(m,x,y,t);
 if(m[6]&16){g.save();g.translate(x,y);g.rotate(m[7]/100);rect(0,-5,164,10,'#ff314853');rect(0,-1,164,2,'#ff785f');g.restore()}
 statusMarks(m[6],x,y-5,t);
 if(kind==8){shine(x,y-19,75,'#ff873044');disk(x,y,39,'#ffbd5066',3);label('СТРАЖ',x,y-93,'#ffd583',13)}
 if(kind==3)g.globalAlpha=.79;
 actor(m,kind+6,x,y,sz,m[4],true);g.globalAlpha=1;
 if((m[8]&16)&&!(m[8]&1)){
  const top=y-sprites[kind+6].height*sz-2;
  for(let i=-1;i<=1;i++)rect(x-2+4*i,top-3*Math.abs(i),4,4,'#ffb150')
 }
 if(kind!==11&&(m[5]<99||kind==8)){let w=kind==8?75:30;bar(x-w/2,y-sprites[kind+6].height*sz+4,w,kind==8?6:3,m[5]/100,kind==8?'#f8bc47':'#dc4557')}

 }
 for(let f of s.p){
 if(f[5]<=0||f[3]===null)continue;
 if(f[0]===s.target)disk(mix(f,3),mix(f,4),27,'#fff093',2);
 let x=mix(f,3),y=mix(f,4),mine=f==me,k=mine?'#6ef5c2':duel&&!friendly(f)?'#ff5362':'#84c4ff',a=old.get(f[0]);
 if(s.herald[1]===f[0])disk(x,y,33,'#ff395fcc',3);
 if(mine||f[12]==2)shine(x,y,48,k+'35');
 if(f[12]==3||f[12]==2)disk(x,y-8,30,k+'bb',2);
 if(mine&&f[40])label(f[40]===1?'В укрытии':'Топь · −32%',x,y+51,f[40]===1?'#8cffb6':'#c3da7e',12);
 if(f[37]>0)for(let j=0;j<4;j++)rect(x-25+(j*13+now*.06)%44,y+6-j*4,8,3,'#77f9df');
 if(f[30]>0){
  disk(x,y-17,33,'#67d9ff1a');disk(x,y-17,33,'#82eaffaa',2);
  bar(x-26,y-46,52,3,f[30]/(8*f[14][21]+f[45]),'#6bdfff')
 }
 for(let i=0;i<f[14][5];i++){
 let ang=t*3.7+i*TAU/f[14][5];g.save();g.translate(x+Math.cos(ang)*71,y+Math.sin(ang)*71);g.rotate(ang+.5);if(f[29].includes(2)){rect(-6,-12,12,24,'#ff632b');rect(-3,-16,5,7,'#ffde82')}rect(-4,-10,8,20,'#724558');rect(-2,-10,5,17,'#fff0c1');rect(-5,5,11,3,'#ffa447');g.restore()}
 if(f[14][9]&&f[17]>2350)disk(x,y,148*(2800-f[17])/450,'#ffd36399',3);
 statusMarks(f[19],x,y-8,t);
 if(f[2]===2&&f[21]>0){
  disk(x,y-16,38,'#ffbc4933');disk(x,y-16,38,'#ffd582',3)
 }
 if(mine&&f[21]>0)label(kits[f[2]].name+' '+(f[21]/1000).toFixed(1),x,y+34,colors[f[2]],13);
 else if(mine&&f[22]>0)label(kits[f[2]].passive+(f[2]===5?' '+f[22]+'/5':''),x,y+34,colors[f[2]],12);
 if(f[2]===3&&f[21]>0)g.globalAlpha=.44;
 if(mine)disk(x,y+3,19,k,2);
 actor(f,f[2],x,y,2.5,f[12]==1,a&&(a[3]!=f[3]||a[4]!=f[4]));
 g.globalAlpha=1;
 bar(x-26,y-52,52,5,f[5]/f[6],k);label(f[1],x,y-58,k,13);
 if(mine){rect(x-4,y-84,8,3,k);rect(x-2,y-81,4,3,k)}
 }
 for(let b of s.b){
 let x=mix(b,1),y=mix(b,2),k=b[5]==0||duel&&hostileId(b[5])?'#ff333d':colors[b[3]];if(Math.abs(x-cx)*scale>W/2+50||Math.abs(y-cy)*scale>H/2+50)continue;
 g.save();g.translate(x,y);g.rotate(b[4]/100);
 shine(0,0,20,k+'b5');rect(-19,-2,18,4,k+'55');
 if(b[3]==0){rect(-10,-2,19,4,k);rect(6,-4,5,8,k);rect(10,-2,4,4,'#fff3be')}
 if(b[3]==1){disk(0,0,9,k);disk(1,0,5,'#fff6d8')}
 if(b[3]==2){g.rotate(t*13);rect(-2,-10,4,22,'#cd7749');rect(-9,-7,18,6,k);rect(-10,-10,4,12,'#fff0bf')}
 if(b[3]==3){rect(-10,-2,16,5,k);rect(4,-1,6,3,'#efffab');rect(-7,-5,3,11,'#cc9a50')}
 if(b[3]==4){for(let j=0;j<5;j++)rect(-10+j*3,-j,5,j*2+1,k);rect(5,-2,6,5,'#eefcff');rect(-6,0,11,2,'white')}
 if(b[3]==5){for(let j=0;j<6;j++){rect(-14+j*4,Math.sin(j*2.35)*4,7,5,k);rect(-12+j*4,Math.sin(j*2.35)*4,4,2,'#fff9bd')}}
 if(b[3]==6){disk(0,0,10,'#470e2a');disk(0,0,8,'#ff3443');disk(0,0,4,'#ffe381');disk(0,0,10,'#ffb17a',1)}

 if(b[6]===1)disk(0,0,12,'#ffdc68',1);
 if(b[6]===2){rect(-19,-3,9,6,'#edc3ff');rect(-26,-2,5,4,'#a279ed')}g.restore()
 }
 for(let a of flashes){
 a.ttl-=dt;g.beginPath();g.moveTo(a.x,a.y);
 for(let j=1;j<8;j++)g.lineTo(a.x+(a.u-a.x)*j/8+Math.random()*12-6,a.y+(a.v-a.y)*j/8+Math.random()*12-6);
 g.lineTo(a.u,a.v);g.lineWidth=7;g.strokeStyle='#ffae3c60';g.stroke();g.lineWidth=2;g.strokeStyle='#fff9ba';g.stroke()
 }
 flashes=flashes.filter(a=>a.ttl>0);
 for(let p of particles){p.x+=p.vx*dt;p.y+=p.vy*dt;p.ttl-=dt;rect(p.x,p.y,p.ttl*13,p.ttl*13,p.k)}
 particles=particles.filter(p=>p.ttl>0);
 for(let p of floats){p.ttl-=dt;p.y-=50*dt;label((p.heal?'+':'-')+p.n,p.x,p.y,p.heal?'#75fbb8':'#ff9379',18)}
 floats=floats.filter(p=>p.ttl>0);
 g.restore();
 let grad=g.createRadialGradient(W/2,H/2,Math.min(W,H)*.24,W/2,H/2,Math.hypot(W,H)*.56);
 grad.addColorStop(0,'#00000000');grad.addColorStop(1,me[12]==1?'#af0f1aae':'#070510aa');rect(0,0,W,H,grad);
}
let watchId=0;
function watched(s){
 const alive=s.p.filter(p=>p[5]>0&&p[3]!==null);
 return alive.find(p=>p[0]===watchId)||alive.find(friendly)||alive[0]||me
}
$('watch').onclick=()=>{
 const alive=state.p.filter(p=>p[5]>0&&p[3]!==null);
 if(alive.length)watchId=alive[(alive.indexOf(watched(state))+1)%alive.length][0]
};
let bigMap=false,mini={x:9999,y:0,size:0};
function heart(x,y,size){
 const lines=[[-3,2],[-4,4],[-4,4],[-3,3],[-2,2],[-1,1],[0,0]];
 g.save();g.translate(Math.round(x),Math.round(y));g.scale(size,size);
 for(let i=0;i<lines.length;i++){let [a,b]=lines[i];if(i==0){rect(-3,-3,3,1,'#ff7388');rect(1,-3,3,1,'#ff7388')}else rect(a,i-3,b-a+1,1,i<3?'#ff5368':'#ed183a')}
 rect(-3,-2,2,1,'#fff6d8');g.restore()
}

function rosterHeight(s){
 if(!s.classic)return 23;
 return Math.min(37,Math.max(31,Math.floor((H-62)/(s.p.length+1))))
}
function roster(s,x,y,width){
 const row=rosterHeight(s),headings=['Герой','Ур.','HP','Смерти','Убито','Метки'];
 const columns=[8,width-194,width-156,width-112,width-67,width-23];
 function cell(value,i,line,color){
  label(value,x+columns[i],y+line*row+16,color,11,i?'center':'left')
 }
 rect(x,y,width,(1+s.p.length)*row,'#130d1af5');
 headings.forEach((v,i)=>cell(v,i,0,'#efbd76'));
 s.p.forEach((p,index)=>{
  const line=index+1,top=y+line*row;
  if(p===me||index%2===0)rect(x,top,width,row,p===me?'#134039':'#241723');
  const color=p===me?'#75f4cc':p[5]?'#ffead5':'#b1989e';
  const limit=Math.floor((width-219)/8);
  const name=p[1].length>limit?p[1].slice(0,limit-1)+'…':p[1];
  [name,p[7],Math.round(p[28]/100)+'%',p[33],p[9]].forEach((v,i)=>cell(v,i,line,color));
  if(p[46])label(pathName(p),x+8,top+row-4,'#ebc593',11,'left');
  if(!p[32].length)cell('—',5,line,'#a6939b');
  p[32].forEach((id,j)=>{
   g.save();g.translate(x+width-39+17*j,top+4);g.scale(.6,.6);
   g.lineWidth=2;g.strokeStyle='#ff8498';g.stroke(icons[curses[id][2]]);g.restore()
  })
 })
}
function drawMap(s,duel,now){
 if(s.phase==5)return;
 const short=mobile||H<550,side=W>=530&&W>H;
 const tableWidth=Math.min(W-20,side?Math.max(300,W*.35):W*.94,390);
 const tableHeight=rosterHeight(s)*(s.p.length+1);
 let sz=short?Math.min(96,Math.floor(W*.225),Math.floor(H*.19)):Math.min(175,Math.floor(H*.218));
 let x=W-sz-(short?11:21),y=W<620?80:H<500?96:105;
 if(bigMap){
  sz=Math.floor(Math.min(575,side?W-tableWidth-42:W*.87,side?H-112:H-tableHeight-142));
  x=Math.round((W-sz-(side?tableWidth+18:0))/2);
  y=Math.round((H-sz-(side?0:tableHeight+20))/2)
 }
 mini={x,y,size:sz};
 let mid=sz/2,bound=duel?s.arenaRadius+65:s.edge,k=mid/bound;
 if(bigMap)rect(0,0,W,H,'#0b0615ab');
 g.save();g.translate(x,y);
 rect(-3,-3,sz+6,sz+6,'#19111c');rect(-2,-2,sz+4,sz+4,'#bc8357');rect(-1,-1,sz+2,sz+2,'#0d0a18');
 g.beginPath();g.rect(0,0,sz,sz);g.clip();
 let tex=maps[duel];g.imageSmoothingEnabled=true;g.globalAlpha=.78;
 g.drawImage(tex,(tex.width-bound)/2,(tex.height-bound)/2,bound,bound,0,0,sz,sz);
 g.imageSmoothingEnabled=false;g.globalAlpha=1;
 if(!duel){
 for(let i=0;i<4;i++){
 let xx=i%2?mid:0,yy=i<2?0:mid;
 rect(xx,yy,mid,mid,regionColors[s.regions[i]]+'34');

 }
 for(let i=1;i<4;i++){rect(i*sz/4,0,1,sz,'#ffeaaa24');rect(0,i*sz/4,sz,1,'#ffeaaa24')}
 mapFeatures(s,mid,k,bigMap);
 if(bigMap&&!s.room){
  for(let i=0;i<4;i++)label(regions[s.regions[i]],(i%2+.5)*mid,(i<2?.45:1.55)*mid,'#ffe9c6',sz>400?14:11);
  disk(mid,mid,sz*.04,'#f3d99680',1.5)
 }
 for(let a of s.g)if(a[3]>0)rect(mid+a[1]*k,mid+a[2]*k,bigMap?2:1,bigMap?2:1,'#75f5e592');
 for(const [,dx,dy,type] of s.drops){
  const u=mid+dx*k,v=mid+dy*k;
  if(bigMap)g.drawImage(suppliesArt[type],u-7,v-7,14,14);
  else rect(u-1,v-1,3,3,supplies[type][2])
 }
 for(const [,dx,dy] of s.lures)disk(mid+dx*k,mid+dy*k,s.lureRange*k,'#ff9348',1);
 for(let m of s.m)if(m[3]!=8)disk(mid+m[1]*k,mid+m[2]*k,bigMap?2:short?.85:1.35,'#f46b68');
 for(let a of s.g)if(a[3]<0)heart(mid+a[1]*k,mid+a[2]*k,bigMap?1.35:short?.6:.89);
 for(let m of s.m)if(m[3]==8){
 let u=mid+m[1]*k,v=mid+m[2]*k;
 g.save();g.translate(u,v);g.rotate(.785);let side=bigMap?7:short?3:4;rect(-side,-side,2*side,2*side,'#ffc44c');rect(1-side,1-side,2*side-2,2*side-2,'#752636');g.restore();
 }
 eventMarkers(s,mid,k,bigMap,now);classicMap(s,mid,k);
 }else{
 g.beginPath();g.rect(0,0,sz,sz);g.arc(mid+s.center[0]*k,mid+s.center[1]*k,s.zone*k,0,TAU);g.fillStyle='#be092956';g.fill('evenodd');disk(mid+s.center[0]*k,mid+s.center[1]*k,s.zone*k,'#ff9379',1.5);fieldMap(s,mid,k)
 }
 let tags=[];
 for(let f of s.p.filter(p=>p[5]>0&&p[3]!==null).sort((a,b)=>(a==me)-(b==me))){
 let u=mid+f[3]*k,v=mid+f[4]*k,r=bigMap?5:short?2.7:3.7;
 if(f==me)disk(u,v,r+3+Math.sin(now*.006),'#a2ffe5',1.2);
 disk(u,v,r+1,'#100d17');disk(u,v,r,f==me?'#57ffbd':friendly(f)?'#7bdfff':duel?'#ff5a47':'#fff7dd');
 if(bigMap){
 let tx=Math.min(sz-45,Math.max(45,u)),ty=v<25?v+21:v-10;
 for(let j=0;j<8&&tags.some(([a,b])=>Math.abs(a-tx)<80&&Math.abs(b-ty)<13);j++)ty+=v<sz/2?15:-15;
 tags.push([tx,ty]);label(f[1],tx,ty,f==me?'#57ffbd':'#fff9ee',11)
 }
 }
 g.restore();
 if(bigMap){
 const tableX=side?x+sz+18:(W-tableWidth)/2;
 const tableY=side?Math.max(10,(H-tableHeight)/2):y+sz+12;
 roster(s,tableX,tableY,tableWidth);
 label(duel?fieldNames[s.field]:s.room?'Склеп':'Карта · '+s.seed,x+mid,y-14,'#ffe9bf',18,'center',true);
 const bottom=side?Math.max(y+sz,tableY+tableHeight):tableY+tableHeight;
 label(duel?'Зелёный — вы    ·    Красные — соперники':s.classic?.site>=0?'⌂ Убежище   ·   ✦ Печать   ·   ◆ Алтарь':'◆ Алтарь  ·  + Очищение  ·  ▣ Сундук',W/2,bottom+20,'#ffd9a8',13);
 label('Коснитесь карты или нажмите '+keyFor('map'),W/2,bottom+39,'#e1cdd3',12)
 }else if(!short){
 let loc=s.room?'Склеп':duel?fieldNames[s.field]:Math.hypot(me[3],me[4])<380?'Святилище':regions[s.regions[(me[3]>0?1:0)+(me[4]>0?2:0)]];
 label(loc,x+mid,y+sz+19,'#eacd9e',13,'center',true);
 }
}

function hud(s,now){
 let duel=showArena(s),compact=W<620,pad=compact?10:21,y=compact?16:24,len=compact?Math.min(135,W*.33):205;
 let need=me[23];
 rect(0,0,W,compact?72:92,'#0a0813ac');
 label('Ур. '+me[7]+'   '+me[5]+' / '+me[6],pad,y+4,'#ffebc5',compact?12:16,'left');
 bar(pad,y+11,len,compact?8:11,me[5]/me[6],'#de3851');bar(pad,y+25,len,6,me[8]/need,'#47dfc5');
 if(me[14][21]||me[30]){
  const amount=me[30]?'Щит '+me[30]:'Щит через '+me[31]+' с';
  label(amount,pad,y+46,'#86eaff',12,'left')
 }
 let pos=0;
 const perRow=Math.max(5,Math.min(11,Math.floor((W*(compact?.44:.37)-pad)/(compact?24:29))));
 const startY=compact?75:me[14][21]||me[30]?78:62;
 function badge(graphic,n,evolved){
 if(!n)return;
 const px=pad+(pos%perRow)*(compact?24:29),py=startY+Math.floor(pos/perRow)*25;pos++;
 rect(px,py,compact?22:26,24,evolved?'#754325':'#1f1021d9');
 g.save();g.translate(px+2,py+2);g.scale(.67,.67);g.lineWidth=2;g.strokeStyle=evolved?'#fff5b7':'#edbd79';g.stroke(icons[graphic]);g.restore();
 if(!evolved)label(n,px+(compact?17:20),py+21,'#fff4d6',11)
 }
 me[29].forEach(id=>badge(evolutions[id][2],1,true));
 me[14].forEach((n,i)=>badge(perks[i][2],n,false));
 drawCurses(pad,startY+Math.ceil(pos/perRow)*25+3);
 modeHud(s,duel);huntBanner(s);
 label(duel?'АРЕНА':s.room?'СКЛЕП':s.settings.mode===1?'ВОЛНА '+s.wave:s.settings.mode===3?'БОСС '+s.bosses+'/3':s.moon?'ЛУНА':'ОХОТА',W/2,y+2,s.moon?'#ff6376':'#fabe73',compact?12:16,'center',true);
 label(timeFmt(s.room?me[46].left:s.t),W/2,y+(compact?27:33),s.t<10000?'#ff6859':'#ffedd2',compact?23:31,'center',true);
 if(W>910)label('Убито  '+me[9]+'     '+(duel?'В живых  '+s.p.filter(f=>f[5]>0).length:'Опыт  '+me[8]+' / '+need),W-200,33,'#f9dfbe',14,'right');
 if(!mobile&&W>830)label(walkKeys()+'   Движение       '+keyFor('dash')+'   Рывок       '+keyFor('ability')+'   '+castName(me)+'       '+keyFor('map')+'   Карта',W/2,H-10,'#d3bfbb',12);
 skillButtons(s);interactionButton(s);
 $('watch').hidden=s.phase!==4||me[5]>0||bigMap||s.p.filter(f=>f[5]>0&&f[3]!==null).length<2;
 if(mobile&&s.phase!==5&&me[5]>0){
  let x=joy?.x??83,y=joy?.y??H-97;
  disk(x,y,49,'#130d1c66');disk(x,y,49,'#f9d1ab66',2);disk(x+(joy?.dx||0),y+(joy?.dy||0),19,'#ffdfb47d')
 }
 if(s.phase===5)bigMap=false;
 $('mapClose').hidden=!bigMap;
 $('match').classList.toggle('expanded',bigMap);
 drawMap(s,duel,now);
 if(bigMap)return;
 classicHud(s,compact);
 if(s.phase===4&&me[5]===0){
 const target=watched(s);
 if(s.defeat)label(s.defeat+' · Старт '+s.arenaHP+' HP',W/2,compact?125:144,'#ffb398',compact?12:15);
 label(target===me?'Вы выбыли':'Наблюдаем · '+target[1],W/2,compact?104:121,'#ffe0a2',compact?13:16);
 return
 }
 if(s.phase==1||s.phase==3||me[5]<=0&&s.phase!=5){
 let title=s.phase==1?'Охота начнётся через '+Math.ceil(s.t/1000):s.phase==3?'Арена через '+Math.ceil(s.t/1000):duel?'Вы выбыли':'Возрождение через '+me[18];
 let by=s.phase==1||s.phase==3?H*.44:H*.34;
 if(s.phase===3)by=prepBaseline();
 rect(0,by-45,W,95,'#0c0715d9');label(title,W/2,by,'#ffd692',compact?22:34,'center',true);
 label(s.phase==1?introText(s):s.phase==3?(me[25]?'Успейте выбрать улучшения':fieldTips[s.field]):duel?'Наблюдаем за боем':me[32].length?'Метка · '+curses[me[32].at(-1)][0]:'Улучшения сохранятся',W/2,by+26,'#f1d8ce',compact?13:16);
 }else if(duel&&s.phase==4&&Math.hypot(me[3]-s.center[0],me[4]-s.center[1])>s.zone)label('Вернитесь в круг!',W/2,110,'#ff7864',20);
 if(s.phase===2&&s.settings.mode===0&&s.settings.lateDeathCap&&s.t<=10000)
  label(s.reviveHP?'Возврат · '+s.reviveHP+' HP':'Смерть не прибавит HP',W/2,compact?109:131,'#ffa481',compact?13:18);
 else if(!duel&&!coop(s)&&s.phase==2&&s.t<15500&&s.t>9500)label('Соберите сердца до арены!',W/2,compact?109:131,'#ffa481',compact?13:18);
 if(!connected)label('Возвращаемся в матч…',W/2,H/2,'#ff866e',20)
}
let embers=Array.from({length:65},()=>[Math.random(),Math.random(),.03+Math.random()*.07,Math.random()*5]);
function render(now){
 requestAnimationFrame(render);
 let dt=Math.min(.09,(now-lastFrame)/1000);lastFrame=now;
 if(!me||!state.phase){
 let c=$('sparks').getContext('2d');c.clearRect(0,0,W,H);
 for(let a of embers){let t=now/1000,y=(1-(a[1]+a[2]*t)%1);c.fillStyle='rgba(255,116,50,'+(Math.sin(a[3]+t*2)*.32+.34)+')';c.fillRect(W*(.42+.59*a[0])+Math.sin(t+a[1]*9)*24,y*H,2,3)}
 return
 }
 if(state.realm)return renderRealm(now);
 world(state,dt,now);if(state.moon)moonlight(state.elapsed/1000);hud(state,now)
}
resize();connect();requestAnimationFrame(render);

