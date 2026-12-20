'use strict';
// Values follow Mode and Field in MatchRules.cs. The host sends one change at a time.
const modeNames=['Классика','Последний рубеж','Кровавые команды','Охотники на богов','Чистая арена','Хаос','Предатель · эксперимент'];
const modeText=[
 'Охота за усилениями, затем бой до последнего героя.',
 'Выдержите все волны вместе. Если весь отряд погибнет одновременно, вы проиграете.',
 'Две команды по 2–4 героя. Игроки распределяются по очереди входа. На арене побеждает последняя команда.',
 'Вместе убейте трёх Вестников в центре карты до конца охоты. Если весь отряд погибнет одновременно, вы проиграете.',
 'Сразу на арену. Все начинают с первого уровня и полным здоровьем, без усилений.',
 'Случайный герой, три случайных усиления и частые события. До 90 секунд действует лимит в одно событие.',
 'Один тайный враг может вызвать метеор над ближайшим героем. На арене он получит щит и выступит против всех.'
];
const fieldNames=['Кровавый круг','Колизей','Руины','Кузница','Могильник','Разлом','Случайная'];
const fieldTips=['Оставайтесь внутри круга','Стены движутся и блокируют выстрелы','Ломайте стены выстрелами или тараном','Уходите от раскалённых кругов','Нежить не даёт опыта и сердец','Безопасный круг перемещается','Арена определится при старте'];
const matchOptions={mode:modeNames,field:fieldNames,density:['Низкая','Обычная','Высокая'],size:['Авто','Малая','Средняя','Большая'],frequency:['Нет','Обычные','Частые']};
for(const el of document.querySelectorAll('[data-rule]')){
 const key=el.dataset.rule;
 if(matchOptions[key])matchOptions[key].forEach((text,i)=>el.add(new Option(text,i)));
 el.onchange=()=>send('option',{name:key,choice:el.type==='checkbox'?+el.checked:+el.value})
}
function sideName(s,n){
 return s.settings.mode===6?(n===2?'Предатель':'Отряд'):n===1?'Янтарь':'Лазурь'
}
const coop=s=>s.settings.mode===1||s.settings.mode===3;
const friendly=f=>f===me||!!me[44]&&f[44]===me[44];
const hostileId=id=>id!==me[0]&&!state.p.some(f=>f[0]===id&&friendly(f));
const showArena=s=>s.phase>=3&&!s.inHunt;
function matchLobby(s,host){
 const o=s.settings,n=s.p.length,solo=o.mode===4,team=o.mode===2;
 const problem=team&&(n<4||n%2)?'Нужно 4, 6 или 8 участников':o.mode===6&&n<3?'Нужно хотя бы 3 участника':o.mode===3&&s.duration<300?'Выберите охоту от 5 минут':'';
 for(const el of document.querySelectorAll('[data-rule]')){
  const key=el.dataset.rule;
  el.disabled=!host;
  if(el.type==='checkbox')el.checked=!!o[key];else el.value=o[key];
  if(key==='boss'){
   el.disabled=!host||!o.moon||s.duration<300||o.mode===3;
   el.checked=o.mode===3||!!(o.moon&&s.duration>=300&&o.boss)
  }
  if(key==='frequency'&&o.mode===5){el.value=2;el.disabled=true}
 }
 $('field').parentElement.hidden=$('duelTime').parentElement.hidden=$('tieRule').parentElement.hidden=coop(s);
 $('huntTime').parentElement.hidden=$('huntOptions').hidden=solo;
 $('huntTime').parentElement.classList.toggle('rule',coop(s));
 $('duelTime').parentElement.classList.toggle('rule',solo);
 $('fieldTip').hidden=coop(s);$('fieldTip').textContent=fieldTips[o.field];
 $('modeTip').textContent=modeText[o.mode];
 $('roster').replaceChildren(...s.p.map((p,i)=>{
  const tag=team?sideName(s,i%2+1):names[p[2]];
  const el=row(p,(p[0]===s.host?'♛  ':'')+tag);
  if(team)el.lastChild.style.color=i%2?'#7edcff':'#ffce87';
  return el
 }));
 $('note').textContent=problem||(!host?'Правила выбирает ведущий':n===1?'Можно сыграть с ботом или пригласить друзей':'');
 $('note').hidden=!$('note').textContent;
 $('note').classList.toggle('warn',!!problem);
 $('start').disabled=!host||!!problem;
 $('start').innerHTML=icon('swords')+(host?(n===1?'Играть с ботом':'Начать бой'):'Ждём старта…')
}
function victory(s){
 if(coop(s))return !!s.success;
 return s.teamWin?me[44]===s.teamWin:s.win===s.me
}
function matchResult(s,win){
 if(coop(s))return (s.success?'Победа отряда':'Поражение отряда');
 if(s.teamWin)return s.settings.mode===6?'Победил '+sideName(s,s.teamWin).toLowerCase():'Победа команды «'+sideName(s,s.teamWin)+'»';
 return victory(s)?'Победа!':'Победил '+(win?.[1]||'—')
}
function introText(s){
 switch(s.settings.mode){
  case 1:return 'Продержитесь вместе до конца охоты';
  case 2:return 'Ваша команда — '+sideName(s,me[44]);
  case 3:return 'Победите трёх Вестников в центре';
  case 5:return 'Ваш герой — '+names[me[2]];
  case 6:return s.traitor?'Вы предатель. Вызовите метеор':'Среди охотников есть предатель'
 }
 return 'Собирайте кристаллы и выбирайте усиления'
}
function modeHud(s,duel){
 const b=$('sabotage');
 b.hidden=!s.traitor||s.phase!==2||!me[5]||bigMap;
 if(!b.hidden){
  b.disabled=!!s.sabotage||!!(me[19]&8);
  const title='Метеор'+(s.sabotage?' · '+s.sabotage:'');
  if(b.textContent!==title)b.textContent=title
 }
 if(bigMap||s.phase===5)return;
 if(duel){
  const name=fieldNames[s.field]+(me[44]?' · '+sideName(s,me[44]):'');
  label(name,W/2,W<620?62:78,'#ffd397',W<620?11:14)
 }
}
document.getElementById('moreRules').ontoggle=e=>{
 if(e.target.open)e.target.scrollIntoView({block:'nearest'})
};
document.getElementById('sabotage').onclick=()=>send('sabotage',{round:state.round});
function drawField(s,t){
 for(const [x,y,w,h,hp] of s.walls){
  const ruins=s.field===2,c=ruins?'#f7ac68':'#80e3ff';
  g.save();g.translate(x,y);
  if(w<h)g.rotate(Math.PI/2);
  rect(-78,-17,156,44,'#130d1dba');
  rect(-78,-22,156,44,'#20192d');
  for(let i=0;i<6;i++){
   let l=-74+i*25;
   rect(l,-18,23,35,ruins?'#7c413f':'#39516a');rect(l,-17,23,22,ruins?'#ac6450':'#576f91');
   rect(l,-17,23,4,c);rect(l,3,23,3,'#151326');
   rect(l+8,-10,7,7,'#2c192c');rect(l+10,-9,4,4,c)
  }
  if(ruins){
   for(let i=0;i<7;i++)rect((i%3)*4-8,-18+5*i,4,6,'#ffd698');
   bar(-45,10,90,4,hp/100,c)
  }else{
   for(let j of [-1,1])for(let i=-2;i<=2;i++)rect(j*(66-Math.abs(i)*3),i*3-5,3,3,c)
  }
  g.restore()
 }
 for(const [x,y,r,warn] of s.lava){
  disk(x,y,r,warn?'#ff542438':'#bd2719ce');disk(x,y,r,'#ff9947',3);
  for(let i=0;i<36;i++){
   const a=i*2.4,d=(i*17+t*45)%r;
   rect(x+Math.cos(a)*d-4,y+Math.sin(a)*d-2,8,4,warn?'#ff7b3977':i%3?'#ff7935':'#ffd75d')
  }
  label(warn?'Лава · '+(warn/1000).toFixed(1):'ЛАВА',x,y-r-10,'#ffdf87',14)
 }
}
function fieldMap(s,mid,k){
 for(const [x,y,w,h] of s.walls)rect(mid+(x-w/2)*k,mid+(y-h/2)*k,Math.max(2,w*k),Math.max(2,h*k),s.field===2?'#ffc677':'#8de3ff');
 for(const [x,y,r,wait] of s.lava)disk(mid+x*k,mid+y*k,r*k,'#ff8845',wait?2:0);
 for(const m of s.m)disk(mid+m[1]*k,mid+m[2]*k,bigMap?3:2,'#de81ff');
}
