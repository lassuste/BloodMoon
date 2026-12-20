'use strict';
const cueTitles=['','Золотой монстр','Нашествие','Метеоритный дождь','Спорный сундук','Кровавая луна'];
const siteColors={A:'#ff5680',L:'#6afee0',K:'#ffcd58'};
let altarCell=-1;
function altarMenu(id){
 modal();$('rules').hidden=true;$('altar').hidden=false;
 altarCell=id;checkAltar(state);
}
function checkAltar(s){
 if($('altar').hidden||$('veil').hidden)return;
 if(s.phase!==2||!me?.[5]||me[41]||me[38]!==altarCell||s.tiles[altarCell]!=='A'){
  $('close').click();return
 }
 const danger=s.zones.some(([id,kind,r])=>kind!==6&&kind!==7&&Math.hypot(me[3]-cellX(id),me[4]-cellY(id))<=r);
 $('altarNotice').textContent=danger?'Опасная зона! Отойдите от алтаря.':'Охота продолжается.'
}
for(const button of document.querySelectorAll('#altar [data-slot]')){
 button.onclick=()=>{
  send('pact',{round:state.round,choice:altarCell,slot:+button.dataset.slot});
  $('close').click()
 }
}
document.getElementById('decline').onclick=()=>$('close').click();

function drawSite(tile,t){
 const color=siteColors[tile],dark='#1a0d20';
 shine(0,-6,57,color+'77');disk(0,0,31,color+'99',2);
 if(tile==='K'){
  rect(-25,-22,50,42,dark);rect(-20,-26,40,9,dark);
  rect(-22,-19,44,36,'#9b4229');rect(-19,-22,38,10,'#ed8131');
  for(const x of [-18,12])rect(x,-22,6,39,color);
  rect(-22,-7,44,6,dark);rect(-6,-9,12,12,color);rect(-2,-6,4,6,dark);
  rect(-17,-22,34,3,'#fffbc8');rect(-23,13,46,4,'#e49836');
  return
 }
 for(let i=0;i<8;i++){
  const a=t*.55+i*TAU/8;
  rect(Math.cos(a)*31-2,Math.sin(a)*31-2,4,4,color)
 }
 rect(-24,12,48,9,dark);rect(-20,9,40,7,'#86718a');
 rect(-14,-10,28,21,'#493852');rect(-10,-8,5,18,'#816786');
 rect(-22,-14,44,9,dark);rect(-20,-13,40,4,color);
 g.save();g.translate(0,-30+Math.round(3*Math.sin(t*3)));
 shine(0,0,30,color+'99');
 if(tile==='L'){
  rect(-4,-13,8,26,color);rect(-12,-5,24,8,color);rect(-3,-4,6,6,'#edffed')
 }else{
  for(const side of [-1,1]){
   rect(side*16-2,-10,4,14,color);rect(side*12-3,0,6,6,color)
  }
  g.rotate(TAU/8);rect(-9,-9,18,18,color);rect(-5,-5,10,10,dark);rect(-2,-2,4,4,'#fff2b0')
 }
 g.restore()
}
function huntMonster(m,x,y,t){
 const flags=m[8],kind=m[3];
 if(flags&1){
  shine(x,y-20,67,'#ffb416de');disk(x,y,30,'#ffcf51',3);
  label('ЗОЛОТОЙ',x,y-58,'#ffdb68',12)
 }
 if(flags&2)disk(x,y,19,'#79ffad',2);
 if(flags&4)disk(x,y,18,'#ff4a7888',2);
 if(flags&8)disk(x,y,18,'#ff9954',2);

 if(kind===9&&!(m[6]&8)){
  disk(x,y,155,'#6cffaa15');disk(x,y,155,'#76ffab66',2);
  for(let i=0;i<12;i++){
   const a=t*.4+i*TAU/12;
   rect(x+154*Math.cos(a)-2,y+154*Math.sin(a)-2,4,4,'#a8ffc6')
  }
 }else if(kind===11){
  shine(x,y-32,105,'#ff143799');disk(x,y,39,'#ff325d',3);
  for(let i=0;i<9;i++){
   const a=-t*.8+i*TAU/9;
   disk(x+39*Math.cos(a),y+39*Math.sin(a),3,'#ffdf89')
  }
 }
}
function moonlight(t){
 const glow=g.createRadialGradient(W/2,H/2,0,W/2,H/2,Math.hypot(W,H)*.5);
 glow.addColorStop(0,'#cb133000');glow.addColorStop(.64,'#ac10202b');glow.addColorStop(1,'#e0103190');
 rect(0,0,W,H,glow);
 for(let i=0;i<42;i++){
  const x=(W*(i*.618%1)+18*Math.sin(t+i)),y=H-((t*(16+i%19)+i*61)%H);
  rect(x,y,2,4,i%3?'#ff3e4466':'#ffb66699')
 }
}
function eventMarkers(s,mid,k,large,now){
 function pin(x,y,color,sign){
  const u=mid+x*k,v=mid+y*k,r=large?9:5;
  disk(u,v,r+3+2*Math.sin(now*.006),color,1.5);
  disk(u,v,r,'#270c21');label(sign,u,v+(large?5:4),color,large?15:11)
 }
 const [kind,cell,wait]=s.event;
 if(kind&&(wait||kind===2||kind===3))pin(cellX(cell),cellY(cell),'#ffdf81','!');
 for(const m of s.m){
  if(m[8]&1)pin(m[1],m[2],'#ffda57','★');
  if(m[3]===11)pin(m[1],m[2],'#ff5572','☾')
 }
}
function huntBanner(s){
 if(s.phase!==2||bigMap)return;
 const [kind,cell,wait]=s.event,[boss,focus,dead,eligible]=s.herald;
 const m=boss&&s.m.find(m=>m[0]===boss);
 const narrow=W<620;
 let title='';
 if(s.settings.mode===3&&!boss&&!kind)title='Вестник в центре · '+s.bossIn+' с';
 else if(dead&&s.settings.mode!==3)title='Вестник повержен'+(me[43]?'  ·  +'+me[43]+' опыта':'');
 else if(m)title=focus===me[0]?'Вестник атакует вас':narrow?'Вестник Луны':'Вестник Кровавой Луны';
 else if(kind===4&&wait)title='Сундук · добыча для всех · '+wait+' с';
 else if(kind===4&&!wait&&s.tiles[cell]!=='K')title='Сундук открыт';
 else if(kind===1&&!wait&&!s.m.some(m=>m[8]&1))title='Золотой монстр убит';
 else if(kind)title=(kind===5&&eligible?'Луна и Вестник':cueTitles[kind])+(wait?' · '+wait+' с':'');
 else if(s.moon)title='Кровавая луна';
 if(!title)return;
 const x=W/2,y=narrow?62:78,color=s.moon?'#ff92a0':'#ffdc84';
 const size=W<365?10:narrow?11:14;
 label(title,x,y,color,size);
 if(m)bar(x-(narrow?54:99),y+5,narrow?108:198,4,m[5]/100,'#ff3856')
}
