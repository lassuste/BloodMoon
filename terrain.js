'use strict';
// Tile codes and reaction order mirror Terrain.cs and Environment.cs.
const regions=['Проклятый лес','Кладбище','Ядовитое болото','Руины'];
const regionColors=['#45ba85','#bd94ed','#a7dd50','#ed835e'];
const objects={U:'Убежище',A:'Алтарь',L:'Очищение',K:'Сундук',C:'Кристалл',b:'Поджечь куст',B:'Бочка',g:'Могила',x:'Капкан',m:'Гриб',
 O:'Портал','~':'Вода',p:'Топь',F:'Хрупкая стена'};
const zoneNames=['Огонь','Взрыв','Яд','Капкан','Разряд','Осколки','Пар','Лёд','Нежить','Метеор','Печать Вестника','Обвал'];
const zoneColors=['#ff8b37','#ff414b','#a1ea4d','#ffdb77','#76edff','#bdefff','#f1e7f6','#8acfff','#cf86fa','#ff793f','#ff2951','#ffa947'];
const cellX=i=>i%50*80-1960,cellY=i=>Math.floor(i/50)*80-1960;
function readTerrain(s,previous){
 if(!s.inHunt)return;
 if(s.tiles){
  if(previous?.room!==s.room||previous?.seed!==s.seed||previous?.round!==s.round||!previous.tiles)delete maps[false];
  s.features=[];
  for(let i=0;i<s.tiles.length;i++)if(s.tiles[i]!=='.'&&Math.abs(cellX(i))<s.edge&&Math.abs(cellY(i))<s.edge)s.features.push(i)
 }else{
  s.tiles=previous?.tiles;s.features=previous?.features;s.regions=previous?.regions
 }
}
function interact(){
 if(me&&state.phase===2&&me[38]>=0&&!me[39]&&!bigMap&&$('veil').hidden){
  if(state.tiles[me[38]]==='U')openDecision('site');
  else if(state.tiles[me[38]]==='A')altarMenu(me[38]);
  else send('interact',{choice:me[38],round:state.round})
 }
}
function interactionButton(s){
 const b=$('interact'),id=me[38];
 b.hidden=s.phase!==2||id<0||bigMap;
 if(b.hidden)return;
 const tile=s.tiles[id],key=keyFor('interact');
 let action=objects[tile];
 const ice=s.zones.some(z=>z[0]===id&&z[1]===7);
 if(ice&&'FBC'.includes(tile))action='Расколоть';
 else if(me[2]===4&&'~pFBC'.includes(tile))action='Заморозить';
 else if('~p'.includes(tile))action=me[2]===5?'Разряд':'Испарить';
 const title=(me[39]>0?(Math.ceil(me[39]/100)/10).toFixed(1)+' с':action);
 b.disabled=me[39]>0;
 if(b.dataset.tag!==title+key){
  b.dataset.tag=title+key;b.textContent=title;
  const k=document.createElement('kbd');k.textContent=key;b.prepend(k)
 }
}
function terrainTile(k,x,y,id,t){
 g.save();g.translate(x,y);
 const shade='#0b0b17',flash=Math.sin(4*t+id);
 function box(x,y,w,h,color){rect(x,y,w,h,color)}
 if(k==='U')drawRefuge(t);
 else if(siteColors[k])drawSite(k,t);
 else if(k==='~'||k==='p'){
  const water=k==='~';
  box(-40,-40,80,80,water?'#081932':'#1c3522');
  box(-37,-37,74,74,water?'#104467':'#3e5229');
  box(-33,-33,66,66,water?'#153557':'#2c4026');
  for(let i=0;i<16;i++){
   const u=(id*7+i*19)%72-38,v=i%2?-38:33;
   box(u,v,6,6,water?'#345367':'#576b35');
   if(i%3===0)box(u,v-5,3,7,water?'#4d8770':'#899947')
  }
  for(let i=0;i<9;i++){
   const u=(i*17+id)%56-29,v=i*7-29;
   box(u+(flash>0?3:0),v,water?12:5,3,water?'#439cc3':'#90b639');
   if(!water)box(u+2,v-3,3,3,'#acc95c')
  }
 }else if(k==='#'||k==='F'){
  const broken=k==='F';
  box(-40,-48,80,88,shade);
  for(let j=0;j<4;j++)for(let i=0;i<3;i++){
   let l=Math.max(-39,-39+i*39-(j%2)*18),r=Math.min(39,-1+i*39-(j%2)*18);
   if(l>=r)continue;
   box(l,j*20-46,r-l,18,broken?'#7b4746':'#48435a');
   box(l,j*20-46,r-l,4,broken?'#b77454':'#756781');
   box(l+3,j*20-39,7,3,'#352f42')
  }
  box(-39,-49,78,7,broken?'#efad6e':'#92849b');
  if(broken)for(let i=0;i<9;i++)box([0,-4,-9,-5,0,6,2,-3,-9][i],-43+8*i,5,9,i%2?'#ffbf6a':'#fe8739')
 }else if(k==='T'||k==='b'){
  const tree=k==='T';
  if(tree){
   box(-37,-25,74,63,'#0e101c');box(-13,-30,26,63,'#513039');box(-8,-18,6,49,'#985641');
   box(-27,26,54,8,'#5f3536')
  }
  for(let i=0;i<3;i++){
   const u=[-16,16,0][i],v=(i===2?-16:0)-(tree?28:0),r=tree?22:16;
   box(u-r-3,v-r+6,2*r+6,2*r-6,shade);box(u-r+5,v-r-3,2*r-10,2*r+8,shade);
   box(u-r,v-r+9,2*r,2*r-13,tree?'#14403a':'#3a643c');
   box(u-r+7,v-r,2*r-14,2*r-8,tree?'#22604d':'#588843');
   box(u-r+7,v-r,2*r-14,5,tree?'#49946b':'#9dbf61');
   box(u-r+3,v-r+8,8,6,tree?'#60a97f':'#a4cc63');
   for(let j=0;j<7;j++){
    const dx=(id+j*17+i*3)%(2*r-10)-r+5;
    box(u+dx,v+((id*5+j*11)%24-12),5,4,j%3===0?'#84b76b':tree?'#163e36':'#335334')
   }
   if(!tree)box(u+4,v-5,5,5,'#fc7186')
  }
 }else if(k==='R'){
  box(-39,-28,78,65,shade);box(-27,-41,57,79,shade);
  box(-33,-21,68,49,'#403956');box(-24,-36,48,53,'#5b5472');
  box(-17,-36,34,11,'#8e8497');box(-33,-20,10,19,'#777088');
  box(6,-6,26,27,'#494364');box(7,-6,18,5,'#817992')
 }else if(k==='O'){
  shine(0,0,60,'#8366ff77');
  for(let r=33;r>8;r-=6)disk(0,0,r,r%4===1?'#9779ff':'#362873',3);
  for(let j=0;j<8;j++){
   let a=t+j*TAU/8;box(Math.cos(a)*29-3,Math.sin(a)*29-3,6,6,'#ffd7ff')
  }
  disk(0,0,9,'#17132b')
 }else{
  disk(0,7,21,'#100d1ccc');
  if(k==='C'){
   g.translate(0,flash*3-5);shine(0,0,43,'#49ffe38c');
   for(let j=-5;j<=5;j++){
    const w=3*(6-Math.abs(j));box(-w,4*j,w*2,4,'#16aeac');box(-w,4*j,w,4,'#66ffe5')
   }
   box(-5,-15,5,13,'#fffada')
  }else if(k==='B'){
   box(-17,-28,34,46,'#361923');box(-14,-26,28,40,'#b13731');
   box(-9,-25,5,37,'#ee6d3e');
   for(let j of [-22,5])box(-17,j,34,5,'#deb67a');
   box(-3,-13,6,10,'#ffecaa');box(-3,-1,6,4,'#ffecaa')
  }else if(k==='g'){
   box(-18,-29,36,44,'#42364d');box(-13,-35,26,47,'#796886');
   box(-19,7,38,7,'#ad8e9b');box(-3,-27,6,26,shade);box(-10,-19,20,6,shade);
   box(-9,-34,18,4,'#d3b9c9')
  }else if(k==='m'){
   shine(0,0,33,'#88f44248');
   for(let u of [-12,8]){
    const v=u===8?-14:0;box(u-4,v,8,15,'#ddda96');box(u-12,v-8,24,10,'#7cbb47');
    box(u-7,v-15,14,9,'#bdea73');box(u,v-8,6,4,'#542c61')
   }
  }else if(k==='x'){
   for(let j=0;j<10;j++){g.rotate(TAU/10);box(-5,-22,10,7,'#94596a');box(-2,-17,4,7,'#ffbf89')}
   box(-6,-6,12,12,'#dc4c4a')
  }
 }
 g.restore()
}
function drawTerrain(s,cx,cy,scale,t){
 if(!s.tiles)return;
 const e=s.edge;
 for(const sign of [-1,1]){
  const offset=sign>0?e:-e-1200;
  rect(offset,-e-1200,1200,e*2+2400,'#090815ee');
  rect(-e,offset,e*2,1200,'#090815ee');
  rect(sign*e-2,-e,4,e*2,'#ac6450');
  rect(-e,sign*e-2,e*2,4,'#ac6450')
 }
 for(const id of s.features){
  const x=cellX(id),y=cellY(id);
  if(Math.abs(x-cx)*scale>W/2+120||Math.abs(y-cy)*scale>H/2+130)continue;
  terrainTile(s.tiles[id],x,y,id,t);
  if(me[38]===id)disk(x,y,34+Math.sin(5*t)*2,'#ffe297',2)
 }
 for(const [id,kind,r,warn,life] of s.zones){
  const x=cellX(id),y=cellY(id),color=zoneColors[kind];
  if(Math.abs(x-cx)*scale>W/2+190||Math.abs(y-cy)*scale>H/2+190)continue;
  if(kind===7){
   rect(x-40,y-40,80,80,'#8adfff9c');
   for(let i=-3;i<=3;i++)rect(x+i*7,y-i*8,18,4,'#deffffcb')
  }else if(warn){
   disk(x,y,r,'#ff263641');disk(x,y,r,'#ff5962',3);
   g.beginPath();g.arc(x,y,r-6,-Math.PI/2,TAU*(1-warn/1500)-Math.PI/2);
   g.lineWidth=4;g.strokeStyle='#ffde9a';g.stroke()
  }else{
   disk(x,y,r,color+'40');disk(x,y,r,color,2);
   for(let i=0;i<22;i++){
    const a=TAU*i/22+t*.6,d=(i*19+t*45)%r;
    rect(x+Math.cos(a)*d,y+Math.sin(a)*d,6,kind===0?12:5,color)
   }
  }
  label((warn?'! ':'')+zoneNames[kind]+' '+Math.ceil((warn||life)/1000),x,y-16,warn?'#ffe5ae':color,15)
 }
}
function mapFeatures(s,mid,k,large){
 if(!s.tiles)return;
 const size=80*k;
 for(const id of s.features){
  const tile=s.tiles[id],x=mid+cellX(id)*k,y=mid+cellY(id)*k;
  if(siteColors[tile]){
   const color=siteColors[tile];
   disk(x,y,large?8:3.5,'#1b1027');
   if(large)label(tile==='A'?'◆':tile==='L'?'+':'▣',x,y+5,color,15);
   else disk(x,y,2.4,color)
  }else if(tile==='O')disk(x,y,large?6:3,'#bc9aff',2);
  else if(tile==='C')rect(x-2,y-2,4,4,'#79ffed');
  else if('#FRT~p'.includes(tile))rect(x-size/2,y-size/2,size,size,tile==='~'?'#3ea9da':tile==='p'?'#82973f':'#0a0915ce');
  else if(large&&'xBm'.includes(tile))disk(x,y,2,'#ffa06a')
 }
 for(const [id,kind,r,warn] of s.zones)disk(mid+cellX(id)*k,mid+cellY(id)*k,Math.max(3,r*k),warn?'#ff475b':zoneColors[kind],2)
}
