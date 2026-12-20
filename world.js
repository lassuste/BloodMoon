'use strict';
const moonSpecies=['Костяной воин','Ночная мышь','Копейщик','Привидение','Лучник','Варвар','Плевун','Слизень','Страж','Маг','Паразит'];
let moonCursor=null;
arena.addEventListener('pointermove',e=>moonCursor=[e.clientX,e.clientY]);
arena.addEventListener('pointerleave',()=>moonCursor=null);
const moonRegions=['Чаща','Топи','Карьер','Руины'];
const moonFloors=['#182c29','#202935','#402c30','#282035','#27202d','#222d24'];
const moonArea=(x,y)=>(x>0?1:0)+(y>0?2:0);
const moonTint=n=>moonFlags[n]||'#e3c18d';
let moonShake=0;
function moonSound(s,before){
 const play=(a,b,len=.14,ch='fight',shape='triangle')=>{
  if(moonOptions[ch]>0)tone(a,b,len,shape,.00065*moonOptions[ch])
 };
 if(!before)return;
 if(s.self.held!==before.self.held)play(340,870,.65);
 if(s.self.hearts!==before.self.hearts)play(280,me.hearts?120:50,1);
 if(s.self.hp<before.self.hp){moonShake=.18;play(130,42,.14)}
 if(s.encounter&&!before.encounter)play(450,900,.65);
 for(const u of s.units){
  if(u.room!==me.room)continue;
  const old=before.units.find(p=>p.id===u.id);
  if(!old&&u.sprite>=6)play(65+7*u.sprite,95,.22,'ambient');
  if(old&&!old.hit&&u.hit)play(145,65,.09);
  if(u.wind&&!old?.wind)play(170+u.sprite*12,105,.24)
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
 for(let i=-1;i<=1;i++)terrainTile('R',x+38*i,y-(i?15:38),0,t);
 rect(x-36,y-43,72,76,'#100d19');rect(x-22,y-56,44,55,'#100d19');
 for(let i=0;i<4;i++)rect(x-36-i*4,y+16+i*6,72+i*8,5,i%2?'#4b3b4b':'#705058');
 if(!open)for(let i=-3;i<=3;i++)rect(x+i*10-2,y-42,5,61,'#65516a');
 const c=open?'#92ffe1':'#ffb57d';
 shine(x,y+7,49,c+'55');label(open?'◇':'×',x,y+8,c,26);
 for(let d of [-1,1])moonTorch(x+d*55,y-9,t);
 label(text,x,y+65,'#ffe1a3',19,'center',true);label(sub,x,y+85,c,14)
}
function moonGround(x,y,w,h,t){
 const base=me.room<0,farm=me.room>0,edge=state.edge;
 const ex=base?386:farm?state.farm[0]+16:edge,ey=base?246:farm?state.farm[1]+16:edge;
 g.save();
 if(base){g.beginPath();g.rect(-ex,-ey,2*ex,2*ey);g.clip()}
 for(let i=Math.floor((x-w)/48);i<=(x+w)/48;i++)for(let j=Math.floor((y-h)/40);j<=(y+h)/40;j++){
  const a=i*48,b=j*40,n=Math.abs(Math.imul(i,73471)^Math.imul(j,16567)^2329),region=base?4:farm?5:moonArea(a,b);
  rect(a,b,49,41,moonFloors[region]);
  if(!base&&(Math.abs(a+24)>ex||Math.abs(b+20)>ey)){
   rect(a,b,48,40,'#080e20aa');
   if(n%3===0)terrainTile(farm||region===0?'T':'R',a,b,n%123,t);
   continue
  }
  if(base){
   rect(a,b,47,39,n%3?'#3b3040':'#413342');
   rect(a+2,b+1,43,2,'#58434b');
   if(Math.abs(b+20)<55||Math.abs(a+24)<49&&b<0)rect(a,b,47,39,'#692738');
   if(Math.abs(b+20)===60)rect(a,b+(b<0?35:2),48,3,'#b77948')
  }else{
   if(Math.abs(b-105*Math.sin(a/520))<65||Math.abs(a-135*Math.cos(b/720))<62)rect(a,b,48,40,'#b58a632e');
   if(n%7===1)rect(a,b,48,40,'#00000012');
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
 if(!base&&!farm){
  for(const d of [-1,1]){
   rect(d*edge-2,-edge,4,edge*2,'#b98b66');
   rect(-edge,d*edge-2,edge*2,4,'#b98b66')
  }
  const haze=Math.max(0,1-Math.hypot(me.x,me.y)/2600);
  if(haze)rect(x-w,y-h,w*2,h*2,'rgba(151,21,35,'+haze*.24+')');
 }
 if(base||farm){
  for(let i=-ex;i<ex+25;i+=56)if(Math.abs(i-x)<w)for(let d of [-1,1])if(Math.abs(d*ey-y)<h)terrainTile(base?'R':'T',i,d*ey,1,t);
  for(let j=-ey;j<ey;j+=56)if(Math.abs(j-y)<h)for(let d of [-1,1])if(Math.abs(d*ex-x)<w)terrainTile(base?'R':'T',d*ex,j,1,t)
 }
 g.restore();
 if(base){
  for(let d of [-1,1]){
   moonTorch(d*132,-169,t);moonTorch(d*132,145,t);
   terrainTile('R',d*287,169,1,t)
  }
  moonGate(-255,0,'Полигон','Личная зона',t);
  moonGate(255,0,'Общий мир',me.level>=3?'PvPvE':'Уровень '+me.level+' / 3',t,me.level>=3);
  shine(0,-115,120,'#ffc25245');
  g.drawImage(sprites[1],-18,-161,36,49);rect(-70,-123,140,21,'#633337');rect(-74,-125,148,6,'#cb9056');
  terrainTile('B',54,-125,0,t);
  label('Торговец',0,-166,'#ffdc8a',16);
  moonFlag(-45,167,me.flag,t);terrainTile('B',16,150,0,t);label('Личный сундук · '+keyFor('bag'),0,193)
 }else if(farm)moonGate(0,state.farm[2],'На базу','',t);
 else{
  for(const [a,b] of state.rocks)terrainTile(moonArea(a,b)===0?'T':'R',a,b,1,t);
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
 for(let i=-2;i<=2;i++)rect(x+i*29-10,y-103,20,23,c);
 rect(x-67,y-85,134,6,c);moonFlag(x,y-88,b.owner,t);
 label(b.name+' · '+b.building,x,y-164,c,17);
 terrainTile('B',x,y+5,0,t);
 label(b.stock+' ☾ · '+b.left+' с',x,y-40,'#ffe997');
 const msg=b.guards?'Стража '+b.guardLevel+' · '+b.guards:b.contested?'Захват оспорен':b.owner===me.flag?'Ваша башня':'Захват '+b.progress+'% · '+b.need+' с';
 label(msg,x,y+78,c,15);if(b.progress)bar(x-55,y+86,110,7,b.progress/100,c)
}
function moonDrawMap(ctx,size,inset=false){
 const scale=size/(inset?760:state.edge*2),origin=inset?me.home:[0,0];
 ctx.save();ctx.fillStyle='#0c0915';ctx.fillRect(0,0,size,size);
 ctx.translate(size/2-origin[0]*scale,size/2-origin[1]*scale);
 const dot=([x,y],r,c,box=false)=>{
  ctx.fillStyle=c;ctx.beginPath();
  if(box)ctx.rect(x*scale-r,y*scale-r,r*2,r*2);else ctx.arc(x*scale,y*scale,r,0,TAU);
  ctx.fill()
 };
 if(!me.room)dot([me.x,me.y],state.sight*scale,'#2f4848');
 if(me.room<0)dot(me.home,365*scale,'#59414a');
 for(const b of state.towers)if(b.owner===me.flag)dot(b.at,780*scale,'#254242');
 for(const b of state.bases)dot(b.at,4,moonTint(b.flag),true);
 for(const b of state.towers)dot(b.at,5,moonTint(b.owner),true);
 if(state.encounter?.at){
  const [a,b]=state.encounter.at;ctx.fillStyle='#e99eff';ctx.font='16px sans-serif';ctx.fillText('◆',a*scale-7,b*scale+6)
 }
 for(const p of state.units)if(!p.room)dot(p.at,p.sprite<6?4:1.6,p.id===me.id?'#fff':p.sprite<6?moonTint(p.flag):'#d87852');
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
 const halfX=me.room>0?state.farm[0]:state.edge;
 const halfY=me.room>0?state.farm[1]:state.edge;
 // Fit a rectangle inside the server vision range. The camera stops at the playable edge.
 const k=base?Math.min((H-155)/500,(viewport-35)/800,1.25):Math.hypot(viewport,H)/(state.sight*1.94);
 const clampView=(pos,limit)=>Math.max(-limit,Math.min(limit,pos));
 const cx=base?0:clampView(me.x,halfX-Math.max(0,viewport/2-100)/k);
 const cy=base?0:clampView(me.y,halfY-Math.max(0,H/2-150)/k);
 const x=Math.round(viewport/2-cx*k+(Math.random()-.5)*moonShake*moonOptions.shake);
 const y=Math.round(H/2-cy*k+(base?8:0));
 moonCamera={x,y,k};
 rect(0,0,W,H,base?'#0e0b17':moonFloors[me.room?5:moonArea(me.x,me.y)]);
 g.save();g.translate(x,y);g.scale(k,k);
 moonGround(cx,cy,viewport/2/k+60,H/2/k+60,t);
 for(const d of state.loot)if(d.room===me.room){
  const [a,b]=d.at,c=d.gear?.rare?'#83beff':'#ffd682';
  shine(a,b,24,c+'77');label(d.gear?'✧':'●',a,b,c,22);
  if(d.left<=5)label(d.left,a,b-24,'#ff835f')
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
  if(kind===4||kind===9){
   g.beginPath();g.moveTo(...u.at);g.lineTo(a,b);g.lineWidth=3;g.strokeStyle='#ff6761';g.stroke()
  }else{
   const r=kind===6?86:kind===5?100:kind===8?115:kind===2?68:50;
   disk(a,b,r,'#e3493b43');disk(a,b,r,'#ff7552',2)
  }
 }
 for(const u of state.units)if(u.room===me.room){
  const [a,b]=u.at,hero=u.sprite<6,s=moonMonsterArt[u.sprite-6]||sprites[u.sprite],c=hero||u.flag>=0?moonTint(u.flag):'#fc775b';
  const scale=hero?3:u.sprite===14?2.7:2.35,w=s.width*scale,h=s.height*scale;
  disk(a,b,20,'#0a051b88');
  if(u.shield||u.id===me.target||u.id===me.id||u.cold)disk(a,b-6,u.shield?35:23,u.cold?'#9ae6ff':u.shield?'#82bffd':c,2);
  if(u.hit||u.dash)shine(a,b-12,65,'rgba(255,195,118,'+moonOptions.flash/100+')');
  g.drawImage(s,a-w/2,b-h+10+Math.sin(t*7+u.id)*(u.sprite===9?6:1.6),w,h);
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
 g.restore();
 const loc=base?'Убежище':me.room?'Полигон':moonRegions[moonArea(me.x,me.y)];
 rect(14,13,276,66,'#100b1be8');
 label(moonSigns[me.flag]+' '+names[me.hero]+' · Ур. '+me.level,26,36,moonTint(me.flag),16,'left');
 label(me.hearts?'♥ '.repeat(me.hearts):'Последняя жизнь',278,36,'#ff6e75',me.hearts?18:13,'right');
 bar(26,46,250,15,me.hp/me.max,'#b63c47');label(me.hp+' / '+me.max,151,58,'#fff0cf',12);
 bar(26,66,250,5,me.xp/me.need,'#6adaae');

 if(me.curse)label('Проклятие · −10% урона · '+me.curse+' с',26,101,'#ed92ff',15,'left');
 label(loc+'   ·   '+timeFmt(state.t),W/2,36,'#ffdd9e',22,'center',true);
 if(!me.room)label('Башни '+me.held+' / '+state.count+(Math.hypot(me.x,me.y)<1350?'   ·   Смертельная зона':''),W/2,60);
 if(!me.room&&state.encounter)label(state.encounter.name+' · '+moonRegions[state.encounter.district]+' · '+state.encounter.left+' с',W/2,84,'#e8a4ff');
 if(!pane&&(!me.room||base&&state.units.some(u=>u.room===0)))moonMini();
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
