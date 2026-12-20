'use strict';
// Player field 46 is the authoritative Classic loadout. Button clicks are requests only.
const trialNames=['','Идёт испытание','Склеп пройден','Добровольный выход','Гибель в склепе','Склеп закрыт'];
const relicNames=['Без реликвии','Осколок стража','След Луны'];
function relicText(c){
 if(!c.relic)return relicNames[0];
 return relicNames[c.relic]+(c.used?(c.relic===1?' · поглощено '+c.saved/100+' HP':c.sprint?' · +15%':' · сработал'):' · готово')
}
const weaponNames=['Стандарт','Ближний веер','Тяжёлый пробой'];
const pathsByHero=[
 ['Перехват','Обстрел полосы 520 × 110 в сторону цели.','Держит проход, но хуже накрывает группу.'],
 ['Огненный рубеж','Огонь на 335 вперёд и 96 в ширину на 2,5 с.','По одному удару. Спина остаётся открытой.'],
 ['Отступление под щитом','После рывка −25% боевого урона на 1,25 с.','Без удара и отталкивания. От круга не защищает.'],
 ['Ядовитая завеса','Ядовитое облако радиусом 145 на 3,5 с.','Вы остаетесь видимым и продолжаете атаковать.'],
 ['Ледяная полоса','Холод на 375 вперёд, ширина 110.','Бьёт дальше, но оставляет фланги открытыми.'],
 ['Грозовая метка','Шторм на 4 с в точке цели, радиус 185.','Можно отойти, но противник может выйти из зоны.']
];
function castName(p){return p[2]===2?kits[2].name:pathName(p)}
function pathName(p){
 return p[46]?.path===2?pathsByHero[p[2]][0]:p[2]===2?kits[2].dash:kits[p[2]].name
}
function classicTags(p,tag){
 const c=p[46];
 tag(weaponNames[c.weapon],'gold');tag(pathName(p),'magic');
 if(c.trade)tag(c.trade===1?'Обмен · скорость':'Обмен · очищение');
 if(c.trial)tag(trialNames[c.trial]);
 if(c.relic)tag(relicText(c),'gold');
 if(c.seal)tag('Печать сохранена')
}
function openDecision(type){
 modal();$('rules').hidden=true;$('toast').hidden=true;
 const panel=$('decision');
 panel.hidden=false;panel.dataset.type=type;panel.dataset.key='';
 $('modal').scrollTop=0;classicUI(state)
}
function classicUI(s){
 const c=me?.[46],panel=$('decision'),b=$('special');
 $('escapeTrial').hidden=!s.room;
 $('escapeTrial').onclick=()=>openDecision('exit');
 const prize=c?.trial===2&&!c.relic;
 b.hidden=!c||!me[5]||![2,3].includes(s.phase)||(!c.ready&&!prize);
 if(!b.hidden){
  b.textContent=prize?'Выбрать реликвию':'Выбрать путь';b.onclick=()=>openDecision(prize?'relic':'path')
 }
 const before=prev?.p.find(p=>p[0]===s.me)?.[46];
 if(s.phase===2&&c?.trial>=2&&before?.trial===1)toast(trialNames[c.trial]);
 if(s.phase===4&&c?.used&&!before?.used)toast(relicText(c),1400);
 if(s.phase===2&&c?.seal&&!before?.seal)toast('Печать получена · идите к ⌂ в руинах');
 if(panel.hidden||$('veil').hidden)return;
 const type=panel.dataset.type;
 if(!c||!me[5]||![2,3].includes(s.phase)||(type==='site'?!c.quote:type==='relic'?!prize:type==='exit'?!s.room:!c.ready)){
  $('close').click();return
 }
 const key=JSON.stringify([s.round,type,c.quote,c.profile,me[35],!!me[39],me[14],s.t<s.classic.gate*1000]);
 if(panel.dataset.key===key)return;
 panel.dataset.key=key;panel.replaceChildren();
 const add=(parent,tag,text)=>resultPart(parent,tag,'',text);
 add(panel,'h2',({site:'Убежище в руинах',path:'Направление героя',relic:'Реликвия арены',exit:'Покинуть склеп?'})[type]);
 add(panel,'small',s.phase===3?'Выберите до начала боя':'Охота продолжается · следите за здоровьем');
 function option(name,n,title,action,cost,reason){
  const btn=add(panel,'button');
  btn.dataset.choice=name+n;btn.disabled=!!reason;
  add(btn,'b',title);add(btn,'span',action);add(btn,'span',cost);
  if(reason)add(btn,'small',reason);
  const intent={name,choice:n,round:s.round,slot:s.classic.site,version:me[35]};
  btn.onclick=()=>{send('classic',intent);$('close').click()}
 }
 if(type==='exit'){
  option('exit',1,'Вернуться в руины','Попытка будет потрачена.','Вы не получите реликвию.')
 }else if(type==='relic'){
  option('relic',1,relicNames[1],'Поглощает до 12 HP после обычной защиты.','Первое попадание на арене. Круг не расходует осколок.')
  option('relic',2,relicNames[2],'После первого рывка на арене скорость +15% на 1,25 с.','Длина рывка прежняя.')
 }else if(type==='path'){
  const hero=me[2],kit=kits[hero],key=keyFor(hero===2?'dash':'ability');
  option('path',1,key+' · '+pathName(me),hero===2?kit.move:kit.ability,'Оставить знакомое действие до конца матча.');
  const [name,action,cost]=pathsByHero[hero];
  option('path',2,key+' · '+name,action,cost)
 }else{
  const [base,delay,range,short,count,hits]=c.profile;
  const wait=me[39]?'Перезарядка взаимодействия':'';
  if(s.classic.crypt){
   const {gate,seconds}=s.classic;
   option('crypt',1,'Склеп · выжить '+seconds+' с','Одна попытка за реликвию для арены. Вход при остатке от '+gate+' с.',
    'Вернётесь с оставшимися HP. Выход или гибель лишают награды.',c.trial?'Попытка потрачена':s.t<gate*1000?'Вход закрыт':wait)
  }
  if(s.settings.armory){
   if(c.weapon)add(panel,'small','Куплено · '+weaponNames[c.weapon]);
   else{
    const price=!c.seal?'Нужна 1 печать ✦':wait;
    option('weapon',1,'Ближний веер · 1 печать','Автоатака · веер из '+(count+2)+' снар. Целей на линии — '+hits+'.',
     'Дальность '+range+' → '+short+' · '+base/1000+' с. Одно попадание на цель, включая цепь и взрыв.',price);
    option('weapon',2,'Тяжёлый пробой · 1 печать','Автоатака · '+count+' снар. Центр пробивает '+hits+' → '+(hits+1)+' целей.',
     'Интервал '+base/1000+' → '+delay/1000+' с · дальность '+range+'.',price);
    add(panel,'small','Совместимы · отскок '+me[14][23]+' · молния '+(me[14][15]+(me[2]===5?1:0))+' · яд '+(me[14][14]+(me[2]===3?1:0))+' · холод '+me[14][13]+' · огонь '+me[14][20]+'. Навыки героя сохраняются.')
   }
  }
  if(s.settings.workshop&&s.settings.supplies){
   const charges=k=>(me[34][0]===k?me[34][1]:0)+(me[34][2]===k?me[34][3]:0);
   if(c.trade)add(panel,'small','Обмен уже сделан');
   else{
    option('trade',1,'Здоровье → скорость','Отдать 1 зелье здоровья · останется '+Math.max(0,charges(1)-1)+'.','+1 ускорение · переносится на арену.',c.quote[0]||wait);
    option('trade',2,'Приманка → очищение','Отдать 1 приманку · останется '+Math.max(0,charges(3)-1)+'.','+1 свиток · снимает одну метку только на охоте.',c.quote[1]||wait)
   }
  }
 }
 const later=add(panel,'button','Закрыть без выбора');later.className='later';later.onclick=()=>$('close').click()
}
function siteUseful(c){
 return c&&((state.classic.crypt&&!c.trial&&state.t>=state.classic.gate*1000)||(state.settings.armory&&!c.weapon&&!!c.seal)||(state.settings.workshop&&state.settings.supplies&&!c.trade))
}
function drawRefuge(t){
 const gold=siteUseful(me[46])?'#ffc069':'#b0a7af';
 shine(0,-10,86,'#ffb4384d');
 rect(-42,-33,84,66,'#1b1120');rect(-37,-28,74,55,'#483242');
 for(const d of [-1,1]){
  const x=d*28;
  for(let i=0;i<5;i++){
   rect(x-9,17-i*12,18,11,'#84605c');rect(x-9,17-i*12,18,3,'#c19274')
  }
  rect(x-10,-49,20,13,'#442736');rect(x-11,-40,22,6,gold);
  rect(x-5,-11,10,14,gold);rect(x-2,-15+Math.sin(t*5)*3,5,16,'#fff6b8')
 }
 rect(-18,-18,36,49,'#130d1c');rect(-12,-26,24,7,gold);
 for(let i=0;i<3;i++)rect(-17-i*4,20+i*6,34+i*8,4,'#a57862');
 label('Убежище',0,-57,gold,15)
}
function drawSeals(s,t){
 for(const id of s.classic?.seals||[]){
  const x=cellX(id),y=cellY(id)+Math.sin(t*3)*4,c=me[46].seal||me[46].weapon?'#99909e':'#ffce5e';
  shine(x,y,38,c+'65');disk(x,y,17,'#271323');disk(x,y,14,c,3);
  rect(x-9,y-2,18,4,c);rect(x-2,y-9,4,18,c);rect(x-3,y-3,6,6,'#fff5b4');
  label('Печать',x,y-24,c,13)
 }
}
function classicMap(s,mid,k){
 const c=me[46],site=s.classic?.site;
 if(!(site>=0))return;
 for(const id of [site,...s.classic.seals]){
  const x=mid+cellX(id)*k,y=mid+cellY(id)*k,home=id===site;
  const color=home?(siteUseful(c)?'#74ffda':'#b5adbb'):c.seal||c.weapon?'#948999':'#ffcf51';
  disk(x,y,bigMap?10:6,'#170c1f');
  if(bigMap)label(home?'⌂':'✦',x,y+6,color,18);
  else{
   rect(x-4,y-1,8,home?5:2,color);rect(x-1,y-4,2,8,color);
   if(home)rect(x-3,y-2,6,2,color)
  }
 }
}
function classicHud(s,compact){
 if(!me[46]||!me[5])return;
 const c=me[46];
 if(s.room)label('Охота '+timeFmt(s.t),W/2,compact?63:79,'#ffd680',12);
 if(s.phase===4&&c.relic)label(relicText(c),W/2,compact?89:103,'#b3f5ff',12);
 if(s.phase===3){
  const supplies=[0,2].filter(i=>me[34][i]).map(i=>'Скорость ×'+me[34][i+1]);
  const top=prepBaseline();
  rect(0,top+39,W,48,'#0c0715ec');
  label(weaponNames[c.weapon]+' · '+pathName(me),W/2,top+58,'#ffda90',compact?13:16);
  label(relicNames[c.relic]+' · '+(supplies.join(' · ')||'Нет расходников'),W/2,top+79,'#a4ffdf',13)
 }else if(s.phase===2&&c.seal)label('✦ 1',W/2+57,49,'#ffe175',14)
}
function prepBaseline(){
 const limit=me[25]?$('cards').getBoundingClientRect().top:H;
 return Math.min(H*.44,limit-(me[46]?94:54))
}
