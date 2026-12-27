'use strict';
const moonSpecies=['Костяной воин','Ночная мышь','Копейщик','Привидение','Лучник','Варвар','Плевун','Слизень','Страж','Маг','Паразит','Мшистый панцирник','Лунный мотылёк'];
let moonCursor=null;
arena.addEventListener('pointermove',e=>moonCursor=[e.clientX,e.clientY]);
arena.addEventListener('pointerleave',()=>moonCursor=null);
const moonRegions=['Чаща','Топи','Карьер','Руины'];
const moonFloors=['#182c29','#202935','#402c30','#282035','#27202d','#222d24'];
const moonArea=(x,y)=>(x>0?1:0)+(y>0?2:0);
const moonTint=n=>moonFlags[n]||'#e3c18d';
let moonShake=0,moonDing=-Infinity,voiceBuffer,loadingVoice=false;
function moonVoices(){
 if(!audio||!enabled||loadingVoice||voiceBuffer)return;
 loadingVoice=true;
 fetch('voices.mp3').then(r=>r.arrayBuffer()).then(buf=>audio.decodeAudioData(buf))
  .then(decoded=>voiceBuffer=decoded).catch(()=>{loadingVoice=false})
}
function moonVoice(n){
 if(!audio||!enabled||!voiceBuffer||!moonOptions.fight)return;
 const src=audio.createBufferSource(),gain=audio.createGain();
 src.buffer=voiceBuffer;gain.gain.value=moonOptions.fight*.007;
 src.connect(gain);gain.connect(audio.destination);src.start(0,n*1.5,1.48)
}
// Call, answer and timbre of each species. Shorter, quieter calls on first sight.
const moonCalls=[
 [246,100,430,.12,'square'],[1650,2750,1320,.09,'sine'],[360,110,210,.17,'triangle'],
 [520,830,360,.56,'sine'],[885,185,76,.18,'triangle'],[98,45,126,.36,'sawtooth'],
 [165,418,89,.19,'square'],[72,245,162,.15,'sine'],[52,106,38,.51,'sawtooth'],
 [380,710,956,.31,'sine'],[1203,530,1550,.10,'triangle'],[115,76,210,.16,'square'],[812,1445,600,.28,'sine']
];
function moonCall(kind,attack){
 const [a,b,c,d,shape]=moonCalls[kind],vol=moonOptions[attack?'fight':'ambient']*(attack?.00042:.00016);
 if(!vol)return;
 tone(a,b,d,shape,vol);
 if(attack)setTimeout(()=>tone(b,c,d*.77,shape,vol*.81),d*740)
}
const threatened=s=>s.towers.filter(v=>v.owner===s.self.flag&&v.underAttack);
function moonSound(s,before){
 const play=(a,b,len=.14,ch='fight',shape='triangle')=>{
  if(moonOptions[ch]>0)tone(a,b,len,shape,.00065*moonOptions[ch])
 };
 moonVoices();
 if(!before){moonDing=-Infinity;return}
 if(me.cast>before.self.cast)moonVoice(me.hero*2);
 if(me.dash>before.self.dash)moonVoice(me.hero*2+1);
 if(me.level>before.self.level){
  moonDing=performance.now();
  [523,659,784,1047].forEach((v,i)=>setTimeout(()=>play(v,v,.42,'fight','sine'),i*95))
 }else if(me.xp>before.self.xp)play(690,1090,.1);
 if(threatened(s).some(b=>!threatened(before).some(old=>b.number===old.number))){
  play(470,211,.42,'fight','square');setTimeout(()=>play(470,211,.42,'fight','square'),350)
 }
 if(me.vault&&!before.self.vault)play(255,730,.35);
 if(s.self.held!==before.self.held)play(340,870,.65);
 if(s.self.hearts!==before.self.hearts)play(280,me.hearts?120:50,1);
 if(s.self.hp<before.self.hp){moonShake=.18;play(130,42,.14)}
 if(s.encounter&&!before.encounter)play(450,900,.65);
 for(const u of s.units){
  if(u.room!==me.room)continue;
  const old=before.units.find(p=>p.id===u.id);
  if(!old&&u.sprite>=6)moonCall(u.sprite-6,false);
  if(old&&!old.hit&&u.hit)play(145,65,.09);
  if(u.wind&&!old?.wind)moonCall(u.sprite-6,true)
 }
 for(const fx of s.fx)if(fx.room===me.room&&!before.fx.some(v=>v.id===fx.id)){
  if(fx.type>=10)play(270+fx.type*14,760+(fx.type-10)*105,.32);
  else if(fx.type===6||fx.type===7)play(fx.type===6?230:680,900,.23)
 }
 const beat=Math.floor(s.t/1400);
 if(beat!==Math.floor(before.t/1400)){
  const note=[110,165,146,130,110,220,196,165][beat%8];
  play(note,note,1.35,'music','sine');
  if(beat%3===0)play(me.room<0?92:125+moonArea(me.x,me.y)*46,67,2.4,'ambient','sine')
 }
}
function moonFlag(x,y,n,t){
 const c=moonTint(n);
 rect(x-2,y-58,4,62,'#d7b285');rect(x-4,y-62,8,7,'#ffdea2');
 for(let i=0;i<9;i++)rect(x+2+i*4,y-54+Math.sin(4*t+i*.6)*2,4,24-(i>5?4:0),c);
 label(moonSigns[n]||'◇',x+18,y-37,'#fffada',14)
}
function moonTorch(x,y,t){
 const f=Math.sin(9*t+x)*4;
 rect(x-4,y-4,9,29,'#533135');rect(x-9,y,18,6,'#a37456');
 shine(x,y-8,98+f,'#ff792ba1');
 rect(x-7,y-14+f,14,16-f,'#e94d23');rect(x-3,y-20+f,7,18-f,'#ffb537');rect(x-3,y-7,6,9,'#fff4bf')
}
function moonGate(x,y,text,sub,t,open=true){
 for(let i=-1;i<=1;i++)moonProp('rock',x+38*i,y+(i?12:-22),2+i,1.35);
 rect(x-36,y-43,72,76,'#100d19');rect(x-22,y-56,44,55,'#100d19');
 for(let i=0;i<4;i++)rect(x-36-i*4,y+16+i*6,72+i*8,5,i%2?'#4b3b4b':'#705058');
 if(!open)for(let i=-3;i<=3;i++)rect(x+i*10-2,y-42,5,61,'#65516a');
 const c=open?'#92ffe1':'#ffb57d';
 shine(x,y+7,49,c+'55');label(open?'◇':'×',x,y+8,c,26);
 for(let d of [-1,1])moonTorch(x+d*55,y-9,t);
 label(text,x,y+65,'#ffe1a3',19,'center',true);label(sub,x,y+85,c,14)
}
function moonGround(x,y,w,h,t){
 const base=me.room<0,farm=me.room>0,edge=state.edge,props=[];
 const ex=base?386:farm?state.farm[0]+16:edge,ey=base?246:farm?state.farm[1]+16:edge;
 g.save();
 if(base){g.beginPath();g.rect(-ex,-ey,2*ex,2*ey);g.clip()}
 for(let i=Math.floor((x-w)/48);i<=(x+w)/48;i++)for(let j=Math.floor((y-h)/40);j<=(y+h)/40;j++){
  const a=i*48,b=j*40,n=Math.abs(Math.imul(i,73471)^Math.imul(j,16567)^2329),region=base?4:farm?5:moonArea(a,b);
  rect(a,b,49,41,moonFloors[region]);
  if(!base&&(Math.abs(a+24)>ex||Math.abs(b+20)>ey)){
   rect(a,b,48,40,'#080e20aa');
   if(n%3===0)props.push([farm||region===0?'fir':'rock',a,b,n%5]);
   continue
  }
  if(base){
   rect(a,b,47,39,n%3?'#3b3040':'#413342');
   rect(a+2,b+1,43,2,'#58434b');
   if(Math.abs(b+20)<55||Math.abs(a+24)<49&&b<0)rect(a,b,47,39,'#692738');
   if(Math.abs(b+20)===60)rect(a,b+(b<0?35:2),48,3,'#b77948')
  }else{
   moonMeadow(a,b,n,region);
   if(!farm&&n%47===5)props.push([['fir','willow','ore','ruin'][region],a,b,n%7,.68]);
   if(farm&&Math.hypot(a,b-state.farm[2])>200){
    if(i%5===0&&j%5===0&&n%3!==0)props.push(['dummy',a,b,n%4,.8]);
    else if(n%29===3)props.push(['fir',a,b,n%6,.85])
   }
   const u=a+n%33,v=b+n%27;
   rect(u,v,8,3,'#b6d08437');rect(u+6,v-4,3,6,'#b4cd9430');
   if(n%53===1)rect(u,v+4,4,4,'#e5bf7966');
   if(!farm&&n%17===2){
    if(region===0){
     for(let q=0;q<5;q++)rect(u+q*3,v+q%2*4,2,7+q,'#417050');
     rect(u+9,v+3,4,4,'#ffb075')
    }else if(region===1){
     disk(u,v,17,'#274432');disk(u+5,v-2,4,'#96cc6555',1);rect(u-10,v+3,12,2,'#83ba77')
    }else if(region===2){
     for(let q=0;q<4;q++)rect(u+q*4,v+q%2*6,5,4,q===2?'#b77c50':'#69494a')
    }else{
     rect(u-7,v,17,5,'#443451');rect(u,v-8,4,19,'#443451');rect(u,v,4,4,'#af87db')
    }
   }
  }
 }
 for(const prop of props.sort((a,b)=>a[2]-b[2]))moonProp(...prop);
 if(!base&&!farm){
  for(const d of [-1,1]){
   rect(d*edge-2,-edge,4,edge*2,'#b98b66');
   rect(-edge,d*edge-2,edge*2,4,'#b98b66')
  }
  const haze=Math.max(0,1-Math.hypot(me.x,me.y)/2600);
  if(haze)rect(x-w,y-h,w*2,h*2,'rgba(151,21,35,'+haze*.24+')');
 }
 if(base||farm){
  for(let i=-ex;i<ex+25;i+=56)if(Math.abs(i-x)<w)for(let d of [-1,1])if(Math.abs(d*ey-y)<h)moonProp(base?'rock':'fir',i,d*ey,Math.abs(i)%5);
  for(let j=-ey;j<ey;j+=56)if(Math.abs(j-y)<h)for(let d of [-1,1])if(Math.abs(d*ex-x)<w)moonProp(base?'rock':'fir',d*ex,j,Math.abs(j)%5)
 }
 g.restore();
 if(base){
  for(let d of [-1,1]){
   moonTorch(d*132,-169,t);moonTorch(d*132,145,t);
   moonProp('ore',d*287,169,2+d)
  }
  moonGate(-255,0,'Полигон','',t);
  moonGate(255,0,'Общий мир',me.level>=3?'':'Уровень '+me.level+' / 3',t,me.level>=3);
  shine(0,-115,120,'#ffc25245');
  g.drawImage(sprites[1],-18,-161,36,49);rect(-70,-123,140,21,'#633337');rect(-74,-125,148,6,'#cb9056');
  moonChest(54,-125,t,pane==='shop','merchant');
  label('Торговец',0,-166,'#ffdc8a',16);
  moonFlag(-45,167,me.flag,t);moonChest(16,150,t,me.vault,'vault');label('Личный сундук · '+keyFor('interact'),0,193)
 }else if(farm)moonGate(0,state.farm[2],'На базу','',t);
 else{
  for(const [a,b] of state.rocks)moonProp(['fir','rock','ore','ruin'][moonArea(a,b)],a,b,Math.abs(a)%6);
  for(const b of state.bases){
   const [u,v]=b.at;moonGate(u,v,b.flag===me.flag?'Убежище':'Чужая база','',t,b.flag===me.flag);moonFlag(u+20,v-67,b.flag,t)
  }
  for(const tower of state.towers)moonFort(tower,t);
  const event=state.encounter;
  if(event?.at){
   const [a,b]=event.at;
   terrainTile(['B','g','C','O','B'][event.kind],a,b,0,t);label(event.name,a,b-54,'#ecafff',19)
  }
 }

}
function moonFort(b,t){
 const [x,y]=b.at,c=moonTint(b.owner);
 disk(x,y,144,c+'18');disk(x,y,144,c,2);
 for(let i=0;i<16;i++){
  const a=i*TAU/16;rect(x+142*Math.cos(a)-3,y+142*Math.sin(a)-3,6,6,c)
 }
 rect(x-63,y-86,126,126,'#211b29');
 for(let j=0;j<5;j++)for(let i=0;i<5;i++){
  if(j>2&&i>0&&i<4)continue;
  rect(x-60+24*i,y-82+24*j,23,23,j%2?'#44344b':'#503e54')
 }
 for(let i=-2;i<=2;i++){
  const a=x+i*29;
  rect(a-11,y-104,22,25,'#241827');rect(a-9,y-101,18,19,'#785969');rect(a-9,y-101,18,5,c);
  if(i%2){rect(a-5,y-71,10,20,'#170f1d');rect(a-2,y-69,4,14,'#ffb355');shine(a,y-60,25,'#ff7b3288')}
 }
 for(const d of [-1,1]){
  rect(x+d*48-10,y-40,20,73,'#29172a');rect(x+d*48-8,y-40,16,63,c);
  rect(x+d*48-2,y-30,4,32,'#fff0c1');rect(x+d*48-6,y-23,12,4,'#fff0c1')
 }
 rect(x-67,y-85,134,6,c);moonFlag(x,y-88,b.owner,t);
 label('№'+b.number+' · '+b.name+' · '+b.building,x,y-164,c,17);
 moonChest(x,y+5,t,b.opening,b.number);
 label(b.stock+' ☾ · '+b.left+' с',x,y-40,'#ffe997');
 const msg=b.guards?'Стража '+b.guardLevel+' · '+b.guards:b.contested?'Захват оспорен':b.owner===me.flag?'Ваша башня':'Захват '+b.progress+'% · '+b.need+' с';
 label(msg,x,y+78,c,15);if(b.progress)bar(x-55,y+86,110,7,b.progress/100,c)
}
// The terrain reveal uses the same server bitset as both maps. Keep the
// mask independent of the camera so revisiting a tile never darkens it.
let farmBits=null,farmMask;
function farmFog(){
 if(farmBits===me.explored)return farmMask;
 farmBits=me.explored;
 const data=atob(farmBits),cols=68,rows=47,cell=8,pad=8;
 const mask=farmMask||surface(cols*cell+pad*2,rows*cell+pad*2),ctx=mask.getContext('2d');
 ctx.save();
 ctx.fillStyle='#080611';ctx.fillRect(0,0,mask.width,mask.height);
 ctx.globalCompositeOperation='destination-out';
 ctx.shadowColor='#000';ctx.shadowBlur=6;
 ctx.beginPath();
 for(let n=0;n<cols*rows;n++)if(data.charCodeAt(n>>3)&(1<<(n%8)))
  ctx.rect(pad+n%cols*cell,pad+Math.floor(n/cols)*cell,cell,cell);
 ctx.fill();ctx.restore();
 farmMask=mask;
 return mask
}
function drawFarmFog(){
 const mask=farmFog(),[ex,ey]=state.farm;
 const x=-ex-40,y=-ey-40,w=mask.width*5,h=mask.height*5;
 g.save();
 g.imageSmoothingEnabled=true;
 g.drawImage(mask,x,y,w,h);
 // Outside the mask is beyond the perimeter fence.
 g.fillStyle='#080611';
 g.beginPath();g.rect(x-2400,y-2400,w+4800,h+4800);g.rect(x,y,w,h);g.fill('evenodd');
 g.restore()
}
function moonDrawMap(ctx,size,inset=false){
 const farm=me.room>0;
 const scale=size/(farm?2*state.farm[0]:inset?760:state.edge*2),origin=inset?me.home:[0,0];
 ctx.save();ctx.fillStyle='#0c0915';ctx.fillRect(0,0,size,size);
 ctx.translate(size/2-origin[0]*scale,size/2-origin[1]*scale);
 const dot=([x,y],r,c,box=false)=>{
  ctx.fillStyle=c;ctx.beginPath();
  if(box)ctx.rect(x*scale-r,y*scale-r,r*2,r*2);else ctx.arc(x*scale,y*scale,r,0,TAU);
  ctx.fill()
 };
 const house=([a,b])=>{
  const x=Math.max(-size/2+8,Math.min(size/2-8,(a-origin[0])*scale))+origin[0]*scale;
  const y=Math.max(-size/2+9,Math.min(size/2-8,(b-origin[1])*scale))+origin[1]*scale;
  ctx.fillStyle='#ffdc89';ctx.strokeStyle='#140d19';ctx.lineWidth=2;
  ctx.beginPath();ctx.moveTo(x-7,y);ctx.lineTo(x,y-7);ctx.lineTo(x+7,y);
  ctx.lineTo(x+6,y+6);ctx.lineTo(x-6,y+6);ctx.closePath();ctx.stroke();ctx.fill();
  ctx.fillStyle='#4d3025';ctx.fillRect(x-2,y,4,6)
 };
 if(farm){
  const [ex,ey,gate]=state.farm,grid=atob(me.explored);
  ctx.save();ctx.beginPath();ctx.rect(-ex*scale,-ey*scale,2*ex*scale,2*ey*scale);ctx.clip();
  ctx.fillStyle='#32443b';
  for(let n=0;n<68*47;n++)if(grid.charCodeAt(n>>3)&(1<<(n%8))){
   ctx.fillRect((n%68*40-ex)*scale,((n/68|0)*40-ey)*scale,40*scale+.6,40*scale+.6)
  }
  dot([me.x,me.y],state.sight*scale,'#557667');
  for(const u of state.units)if(u.room===me.room&&u.sprite>=6)dot(u.at,size>200?2.5:1.6,'#ff8366');
  ctx.restore();house([0,gate]);dot([me.x,me.y],3.5,'white');ctx.restore();return
 }
 if(!me.room)dot([me.x,me.y],state.sight*scale,'#2f4848');
 if(me.room<0)dot(me.home,365*scale,'#59414a');
 for(const b of state.towers)if(b.owner===me.flag)dot(b.at,780*scale,'#254242');
 for(const b of state.bases)if(b.flag!==me.flag)dot(b.at,4,moonTint(b.flag),true);
 for(const b of state.towers){
  if(b.underAttack&&b.owner===me.flag)dot(b.at,9,'#fe453d');
  dot(b.at,5,moonTint(b.owner),true)
 }
 if(state.encounter?.at){
  const [a,b]=state.encounter.at;ctx.fillStyle='#e99eff';ctx.font='16px sans-serif';ctx.fillText('◆',a*scale-7,b*scale+6)
 }
 for(const p of state.units)if(!p.room)dot(p.at,p.sprite<6?4:1.6,p.id===me.id?'#fff':p.sprite<6?moonTint(p.flag):'#d87852');
 house(me.home);
 ctx.restore()
}
function moonMini(){
 const x=W-166,y=65;
 g.save();g.translate(x,y);g.beginPath();g.rect(0,0,148,148);g.clip();moonDrawMap(g,148,me.room<0);g.restore();
 g.strokeStyle='#89614e';g.lineWidth=2;g.strokeRect(x,y,148,148);
 label(me.room<0?'У входа':keyFor('map')+' · Карта',x+74,y+169,'#e5c193',13)
}
function renderRealm(now){
 const t=now/1000,base=me.room<0;
 moonShake=Math.max(0,moonShake-.016);
 const viewport=pane?W-moonPanel.offsetWidth-18:W;
 const k=base?Math.min((H-155)/500,(viewport-35)/800,1.25):Math.min(W/1300,H/840,1.15);
 const cx=base?0:me.x,cy=base?0:me.y;
 const x=Math.round(viewport/2-cx*k+(Math.random()-.5)*moonShake*moonOptions.shake);
 const y=Math.round(H/2-cy*k+(base?8:0));
 moonCamera={x,y,k};
 rect(0,0,W,H,base?'#0e0b17':moonFloors[me.room?5:moonArea(me.x,me.y)]);
 g.save();g.translate(x,y);g.scale(k,k);
 moonGround(cx,cy,viewport/2/k+60,H/2/k+60,t);
 for(const d of state.loot)if(d.room===me.room){
  const [a,b]=d.at,c=d.gear?tintItem(d.gear):d.xp?'#56ffcf':'#ffd682';
  shine(a,b,24,c+'77');
  if(d.gear){
   rect(a-16,b-16,32,32,c);rect(a-14,b-14,28,28,'#151020');
   g.drawImage(moonIcon(d.gear),a-14,b-14,28,28)
  }else if(d.xp){
   const u=a+13,v=b-8+2*Math.sin(t*5+d.id);
   shine(u,v,17,'#3effba8f');rect(u-3,v-6,6,12,'#209c8a');rect(u-5,v-3,10,6,c);rect(u-2,v-5,3,7,'#caffee')
  }else label('●',a,b,c,22);
  if(d.left<=5)label(d.left,a,b-24,'#ff835f');
  else if(moonCursor&&Math.hypot(moonCursor[0]-x-a*k,moonCursor[1]-y-b*k)<20*k)
   label(d.gear?moonItem(d.gear):d.xp?'Опыт +'+d.xp:'Ресурсы',a,b-25,c,14)
 }
 for(const fx of state.fx)if(fx.room===me.room){
  const [a,b]=fx.at,c=['#fbdc88','#ffba62','#beeb61','#ff7244','#83cbff','#b68dff','#63d6ff','#fff8bf','#b4fa52','#f1543c'][fx.type]||colors[fx.type-10];
  disk(a,b,fx.size,c+'24');disk(a,b,fx.size,c,2);
  for(let i=0;i<9;i++){
   const r=t*3+TAU*i/9;rect(a+.86*fx.size*Math.cos(r),b+.86*fx.size*Math.sin(r),6,6,c)
  }
 }
 for(const u of state.units)if(u.room===me.room&&u.wind){
  const kind=u.sprite-6,[a,b]=u.wind;
  if(kind===4||kind===9||kind===12){
   g.beginPath();g.moveTo(...u.at);g.lineTo(a,b);g.lineWidth=3;g.strokeStyle='#ff6761';g.stroke()
  }else{
   const r=kind===6?86:kind===5?100:kind===8?115:kind===2?68:kind===11?62:50;
   disk(a,b,r,'#e3493b43');disk(a,b,r,'#ff7552',2)
  }
 }
 for(const u of state.units)if(u.room===me.room){
  const flying=[7,9,16,18].includes(u.sprite),frame=u.moving&&!flying?(Math.floor(t*9+u.id)%4):0;
  const [a,b]=u.at,hero=u.sprite<6,s=hero?moonHeroSteps[u.sprite][u.facing][frame]:moonSteps[u.sprite][frame],c=hero||u.flag>=0?moonTint(u.flag):'#fc775b';
  const scale=hero?3:u.sprite===14?2.7:2.35,w=s.width*scale,h=s.height*scale;
  disk(a,b,20,'#0a051b88');
  if(u.shield||u.id===me.target||u.id===me.id||u.cold)disk(a,b-6,u.shield?35:23,u.cold?'#9ae6ff':u.shield?'#82bffd':c,2);
  if(u.hit||u.dash)shine(a,b-12,65,'rgba(255,195,118,'+moonOptions.flash/100+')');
  const lift=flying?7+Math.sin(t*6+u.id)*5:frame%2?3:0;
  g.drawImage(s,a-w/2,b-h+10-lift,w,h);
  const hovered=!hero&&moonCursor&&Math.abs(moonCursor[0]-x-a*k)<24*k&&
   Math.abs(moonCursor[1]-y-(b-h/2)*k)<h*.7*k;
  if(hero||u.hp<u.max||hovered)bar(a-21,b-h+1,42,4,u.hp/u.max,c);
  if(hovered&&!u.wind)label(moonSpecies[u.sprite-6]+' · '+u.hp,a,b-h-8,c,13);
  if(hero||u.flag>=0&&!hovered)label((moonSigns[u.flag]||'')+' '+u.name,a,b-h-5,c,13);
  if(u.wind)label('!',a,b-h-8,'#ff976c',20)
 }
 for(const bolt of state.shots)if(bolt.room===me.room){
  const [a,b]=bolt.at,c=bolt.color===8?'#d590ff':colors[bolt.color]||'#ff5347';
  shine(a,b,20,c);disk(a,b,6,c);disk(a,b,2,'#fff')
 }
 if(manualAim()&&moonAim.some(Boolean))disk(me.x+moonAim[0],me.y+moonAim[1],11,'#ffd678',2);
 const age=(now-moonDing)/1350;
 if(age>=0&&age<1){
  g.save();g.globalAlpha=Math.min(1,(1-age)*3);
  for(const side of [-1,0,1]){
   const u=me.x+side*32,v=me.y-36-age*66-(side?0:40);
   shine(u,v,21,'#ffaa1588');rect(u-2,v,5,17,'#ffcf30');
   for(let j=0;j<4;j++)for(const d of [-1,1])rect(u+d*j*3-2,v+j*3,5,5,'#fff180')
  }
  g.restore()
 }
 if(me.room>0)drawFarmFog();
 else if(!base){
  const shadow=g.createRadialGradient(me.x,me.y,0,me.x,me.y,state.sight);
  shadow.addColorStop(0,'#08061600');shadow.addColorStop(.63,'#0906180c');
  shadow.addColorStop(.90,'#0c081956');shadow.addColorStop(1,'#080611');
  rect(cx-W/k,cy-H/k,W*2/k,H*2/k,shadow)
 }
 g.restore();
 const loc=base?'Убежище':me.room?'Полигон':moonRegions[moonArea(me.x,me.y)];
 rect(14,13,276,66,'#100b1be8');
 label(moonSigns[me.flag]+' '+names[me.hero]+' · Ур. '+me.level,26,36,moonTint(me.flag),16,'left');
 label(me.hearts?'♥ '.repeat(me.hearts):'Последняя жизнь',278,36,'#ff6e75',me.hearts?18:13,'right');
 bar(26,46,250,15,me.hp/me.max,'#b63c47');label(me.hp+' / '+me.max,151,58,'#fff0cf',12);
 bar(26,66,250,5,me.xp/me.need,'#6adaae');

 if(me.curse)label('Проклятие · −10% урона · '+me.curse+' с',26,101,'#ed92ff',15,'left');
 label(loc+'   ·   '+timeFmt(state.t),pane?Math.max(390,viewport/2):W/2,36,'#ffdd9e',22,'center',true);
 if(!me.room)label('Башни '+me.held+' / '+state.count+'    ·    На максимуме '+me.maxed+' / '+state.count+(Math.hypot(me.x,me.y)<1350?'   ·   Смертельная зона':''),pane?viewport/2:W/2,60);
 if(!me.room&&state.encounter)label(state.encounter.name+' · '+moonRegions[state.encounter.district]+' · '+state.encounter.left+' с',pane?viewport/2:W/2,84,'#e8a4ff');
 const attacks=threatened(state);
 if(attacks.length){
  rect(14,110,277,28,'#711d29');
  label('Захват вашей башни '+attacks.map(b=>'№'+b.number+' · '+b.progress+'%').join(', '),24,129,'#ffe7b0',14,'left')
 }
 if(!pane)moonMini();
 else if(pane==='map'&&$('moonMap'))moonDrawMap($('moonMap').getContext('2d'),370);
 const n=moonNearby();
 if(n)label('[ '+keyFor('interact')+' ]  '+n[1],viewport/2,H-87,'#98ffda',16);
 else if(base&&me.level===1&&!pane)label('К левой двери · '+keyFor('interact'),viewport/2,H-87,'#ffdfaa',15);
 if(me.room>0){
  const [dx,dy]=[-me.x,state.farm[2]-me.y];
  const distance=Math.hypot(dx,dy);
  if(distance>180){
   const a=Math.atan2(dy,dx);
   const arrow='→↘↓↙←↖↑↗'[(Math.round(a*4/Math.PI)+8)%8];
   label(arrow+' База',viewport/2,H-115,'#ffe9b2',15);
  }
 }
}

// Separate lid state per chest. Both positive and negative transitions are animated.
const moonLids=new Map();
function moonChest(x,y,t,open,key){
 const last=moonLids.get(key)||{v:0,t};
 const v=Math.max(0,Math.min(1,last.v+(open?1:-1)*Math.min(.1,t-last.t)*3.2));
 moonLids.set(key,{v,t});
 const lift=Math.round(17*Math.sin(v*Math.PI/2)),edge='#190e1c';
 g.save();g.translate(x,y);
 rect(-32,9,65,10,'#100d17aa');
 rect(-29,-9,58,25,edge);
 for(let i=0;i<3;i++){
  rect(-26,-6+i*7,52,6,i===2?'#7b3826':'#99462b');
  rect(-24,-6+i*7,48,2,'#c3743d')
 }
 rect(-29,-11,58,7,'#e39e43');rect(-24,-10,48,5,edge);
 for(const d of [-1,1]){
  const a=d*21-3;
  rect(a,-7,7,22,'#ac5934');rect(a,-6,5,19,'#efa948');
  for(const p of [-4,9])rect(a+1,p,3,3,'#fff2a1')
 }
 const top=-22-lift;
 rect(-30,top+6,60,14,edge);rect(-26,top,52,14,edge);
 rect(-27,top+7,54,10,'#873328');rect(-24,top+2,48,10,'#c46534');
 rect(-21,top+4,42,3,'#f59641');rect(-28,top+13,56,4,'#e7a54a');
 for(const d of [-1,1]){
  rect(d*21-3,top+3,6,13,'#edaa46');rect(d*21-3,top+4,3,9,'#ffec93')
 }
 if(v>0){
  rect(-25,top+18,50,lift+1,edge);
  shine(0,-11,53*v,'#ffbd3bd9');
  for(let i=0;i<8;i++)rect(i*6-22,-10-v*(2+(t*22+i*5)%14),4,3,'#ffeb89')
 }
 rect(-7,top+13,14,12,edge);rect(-5,top+14,10,9,'#ffd267');rect(-2,top+16,4,5,'#4e2431');
 g.restore()
}
// Small deterministic pixel-art tiles are cached rather than re-painted for every tree.
const moonProps=new Map();
function moonProp(kind,x,y,variant=0,scale=1){
 const key=kind+variant;
 if(!moonProps.has(key)){
  const c=surface(49,58),p=c.getContext('2d'),rand=seeded(103*variant+7),r=n=>Math.floor(rand()*n);
  const box=(a,b,w,h,color)=>{p.fillStyle=color;p.fillRect(24+Math.round(a),47+Math.round(b),w,h)};
  const ink='#141323',stone='#60546a';
  box(-16,-1,34,6,'#110e1b70');box(-11,4,22,3,'#110e1b45');
  if(kind==='fir'){
   box(-4,-30,8,33,ink);box(-3,-25,6,27,'#633637');box(-3,-8,2,9,'#ac6b45');
   const palette=variant%2?['#10202a','#143137','#215049','#387153','#67915e']:['#15182a','#182939','#214350','#305f69','#57958b'];
   for(let layer=0;layer<5;layer++){
    const radius=18-layer*3,base=-8-layer*7;
    for(let i=-radius;i<=radius;i++){
     const top=base-radius+Math.round(Math.abs(i)*.78)-r(3),len=base-top+r(4);
     box(i,top,1,len+2,palette[0]);box(i,top,1,len,palette[1]);
     box(i,top,1,1+r(Math.ceil(len*.72)),palette[i>2?2:3]);
     if(r(4)===0)box(i,top,2,1,palette[4])
    }
   }
  }else if(kind==='willow'){
   for(let j=0;j<35;j++){
    const a=4*Math.sin(j/9);
    box(a-3,-j,6,2,'#382638');box(a-3,-j,2,2,'#855046')
   }
   for(let j=0;j<6;j++){
    const a=r(24)-14,b=r(14)-40;
    for(let i=0;i<11;i++){
     const top=b+Math.abs(i-5);
     box(a+i,top,1,r(13)+8,'#14303a');
     box(a+i,top,1,r(10)+3,'#20574e');
     box(a+i,top,1,r(3)+1,'#418863')
    }
   }
   for(let i=0;i<7;i++)box(r(33)-17,-r(19),1,1,'#f5fb87')
  }else if(kind==='dummy'){
   for(let i=-1;i<=1;i++)for(let j=0;j<20;j++)box(i*j*.56,-16+j,3,2,i===1?'#593036':'#95533b');
   for(let n=13;n>0;n-=3)for(let j=-n;j<=n;j++){
    const w=Math.round(Math.sqrt(n*n-j*j));
    box(-w,-21+j,2*w+1,1,({13:ink,10:'#bd8c57',7:'#882e34',4:'#ebb672',1:'#ed4d35'})[n])
   }
   for(let j=0;j<15;j++)box(j,-20-j*.55,2,1,'#eec576');
   box(14,-30,4,3,'#df6031')
  }else if(kind==='ruin'){
   for(let j=0;j<6;j++){
    const w=j===0||j===5?13:10;
    box(-w,-6-j*6,2*w,7,ink);box(-w+1,-5-j*6,2*w-2,5,stone);
    box(-w+1,-5-j*6,w+1,1,'#a48b91');box(w-6,-4-j*6,5,4,'#413445')
   }
   for(let i=0;i<6;i++)box(-11+r(10),-35,2,r(20),'#42604f');
   box(-2,-24,3,14,'#b587fa');box(-5,-21,9,2,'#e4ceff')
  }else{
   for(let i=-1;i<=1;i++){
    const a=i*10,b=i===0?-8:1,h=10+r(8);
    for(let j=0;j<h;j++){
     const w=5+Math.min(5,j)+r(2);
     box(a-w,b-h+j,w*2,2,ink);box(a-w+1,b-h+j,w*2-2,1,j<4?'#a68583':stone);
     box(a+3-j*.25,b-h+j,w-3,1,'#3b3046')
    }
    if(kind==='ore')for(let j=0;j<12;j++){
     box(a-j*.33,b-h+j-6,Math.min(4,1+j),1,'#bc6d42');
     box(a-j*.33,b-h+j-6,2,1,'#ffda79')
    }
   }
  }
  moonProps.set(key,c)
 }
 g.drawImage(moonProps.get(key),x-48*scale,y-94*scale,98*scale,116*scale)
}
function moonMeadow(a,b,n,region){
 const rand=seeded(n),r=k=>Math.floor(rand()*k);
 const pathDistance=Math.min(Math.abs(b+20-105*Math.sin((a+24)/520)),Math.abs(a+24-135*Math.cos((b+20)/720)));
 const path=pathDistance<52;
 if(pathDistance<85)rect(a,b,48,40,'rgba(181,138,99,'+((85-pathDistance)/390)+')');
 const colors=['#63834c','#5a8785','#b16946','#816ba0','#745b66','#8e9b55'];
 const color=colors[region];
 if(path){
  for(let i=0;i<10;i++){
   const x=a+r(47),y=b+r(38),w=5+r(14);
   rect(x,y,w,5,'#140c1c38');rect(x,y-2,w,4,'#b585673d');rect(x+1,y-2,w-3,1,'#eabd8857')
  }
 }else{
  const count=r(4);
  for(let i=0;i<count;i++){
   const x=a+r(46),y=b+r(39);
   rect(x-3,y,13,3,'#0e111941');
   for(let f=-1;f<=1;f++){
    const h=3+r(7);
    rect(x+f*4,y-h,2,h,color+'5a');rect(x+f*5,y-h,2,2,color+'a1')
   }
   if(n%7===1&&i===0)rect(x-1,y-9,4,4,['#ffc46d','#6de9df','#ff9860','#cb94ff','#d896bf','#eddc8a'][region])
  }
 }
 if(region===2&&n%7===1){
  for(let j=0;j<6;j++){
   const x=a+r(35),y=b+r(28),w=4+r(10);
   rect(x,y,w,6,'#261626');rect(x,y-2,w,5,'#694348');rect(x+1,y-2,w-3,2,'#a4674b')
  }
 }
 if(region===1&&n%11===1){
  for(let i=0;i<9;i++)rect(a+3+r(24),b+r(21),20+r(12),5,'#37637566');
  rect(a+8,b+6,16,2,'#9ccfcd88');rect(a+24,b+12,7,2,'#9ccfcd88')
 }
}
