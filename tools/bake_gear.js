// Original BloodMoon equipment. Run from repository root with Node and pngjs 7.
// One row per class/set. Each sprite is drawn on its own 64 px canvas in 32 design units.
'use strict';
const fs=require('fs'), {PNG}=require('pngjs');
const dir='desktop/assets/';
const kits=[
 [['Зелёный дозор','506b31','c3df68'],['Соколиный глаз','b75a32','fff398'],['Шквал','456db4','7beaff'],['След Луны','735899','feb4fa'],['Дубовая стража','69652a','c8f481']],
 [['Искра','9250b5','ffd177'],['Час затмения','493999','91f8e9'],['Огнецвет','be3547','ffca52'],['Пепельная роза','894057','ff94cc'],['Солнечный вихрь','c67a38','fff6c4']],
 [['Караул','a06e3a','ffdd91'],['Львиное сердце','ab2945','ffc358'],['Чёрный клинок','49415f','ff667d'],['Клятва','425799','99e1ff'],['Всадник зари','548176','edffbb']],
 [['Ночной шип','4b773b','bcff70'],['Алая тень','982b51','ff807b'],['Шёпот ветра','1d727a','83fff3'],['Печать яда','7543aa','d4ff6c'],['Мираж','394e89','ccaaff']],
 [['Иней','437dca','c6faff'],['Полярная звезда','6361cb','ffdefd'],['Ледяная стена','376479','76f6ff'],['Метель','278981','dbfff7'],['Белый лотос','9576a9','fff8fc']],
 [['Медный гром','b54e2b','ffdc70'],['Горный оплот','565979','ccdeff'],['Небесный раскат','354ab6','9ee9ff'],['Грозовой фронт','813ea3','ffb1ff'],['Сердце бури','327464','bfff87']]
];
fs.writeFileSync(dir+'kits.json',JSON.stringify(kits,null,1)+'\n');
const atlas=new PNG({width:704,height:1920});
const ink=0x100e20,white=0xfff8de,iron=0x66708a,steel=0xc6d8e6,wood=0x814639;
const {blend,finish,summit}=require('./materials.js');
function icon(hero,k,slot){
 const [,color,light]=kits[hero][k],mid=parseInt(color,16),gem=parseInt(light,16);
 const deep=blend(mid,ink,.53),bright=blend(mid,white,.49),metal=[0xe9b057,0xf5c267,0xa3bdd8,0xc189dd,0xe2e4af][k];
 const image=new PNG({width:64,height:64}),data=image.data;
 function dot(x,y,c){
  x=Math.round(x*2);y=Math.round(y*2);if(x<1||x>62||y<1||y>62)return;
  const i=(x+y*64)*4;data.writeUIntBE(c,i,3);data[i+3]=255;
 }
 function rect(x,y,w,h,c){for(let i=0;i<w;i+=.5)for(let j=0;j<h;j+=.5)dot(x+i,y+j,c)}
 function line(x,y,a,b,c,w=1){
  const n=Math.ceil(Math.max(Math.abs(x-a),Math.abs(y-b),1)*2);
  for(let i=0;i<=n;i++)rect(x+(a-x)*i/n,y+(b-y)*i/n,w,w,c);
 }
 function poly(coords,c){
  let previous=coords.length-2;
  for(let y=.5;y<=31;y+=.5){
   const hits=[];
   for(let i=0;i<coords.length;i+=2){
    let x1=coords[i],y1=coords[i+1],x2=coords[previous],y2=coords[previous+1];
    if((y1>y)!=(y2>y))hits.push(x1+(x2-x1)*(y-y1)/(y2-y1));
    previous=i;
   }
   hits.sort((a,b)=>a-b);
   for(let i=0;i+1<hits.length;i+=2)for(let x=Math.ceil(2*hits[i])/2;x<=hits[i+1];x+=.5)dot(x,y,c);
  }
  for(let i=0;i<coords.length;i+=2){line(coords[previous],coords[previous+1],coords[i],coords[i+1],c,.5);previous=i}
 }
 function ellipse(x,y,a,b,c){
  for(let j=-b;j<=b;j+=.5)for(let i=-a;i<=a;i+=.5)if(i*i*b*b+j*j*a*a<=a*a*b*b)dot(x+i,y+j,c);
 }
 function stone(x,y,r){
  const w=k===2?r+1:r,round=k===1||k===4;
  function cut(d,c){
   if(round)ellipse(x,y,w+d,r+d,c);
   else poly([x-w-d,y,x,y-r-d,x+w+d,y,x,y+r+d],c);
  }
  cut(1,ink);cut(.5,metal);cut(0,gem);
  poly([x-w,y,x,y,x,y+r],mid);
  poly([x,y,x+w,y,x,y+r],deep);
  line(x-w+.5,y,x,y-r+.5,white,.5);
  rect(x-.5,y-.5,1,1,white);
 }
 function crest(x,y){
  for(let s of [-1,1]){
   const u=x+s*3;
   if(k===0)line(x,y+3,u+s,y,metal);
   if(k===1)line(u,y,u+4*s,y-5,metal,2);
   if(k===2){line(u,y,u+s,y-4,bright);line(u,y,u+s,y+4,gem)}
   if(k===3){line(u,y+2,u+2*s,y-3,metal);dot(u+2*s,y+1,gem)}
   if(k===4){line(x,y,u+3*s,y-2,metal);line(x,y+2,u+s,y+1,gem)}
  }
  stone(x,y,2);
 }
 function blade(x,y,len,w){
  const a=x+len,b=y-len;
  poly([x-w,y-w,a-w,b,a+2,b-2,a,b+w,x+w,y+w],iron);
  poly([x-w,y-w,a-w,b,a+2,b-2,x,y],steel);
  line(x-w,y-w,a-w,b,white);line(x,y,a,b,mid);
  line(x-len*.38,y+len*.38,x,y,wood,3);
  line(x-w-2,y-w-2,x+w+2,y+w+2,metal,2);stone(x,y,2);
  if(k%2)line(a-5,b+4,a-2,b+1,gem,2);
 }
 function bow(heavy){
  let r=heavy?4:2;
  line(3,4,27,28,steel);
  poly([3,3,14,4,24,8,28,19,28,28,24,24,21,13,10,7,5,7],deep);
  line(4,3,16,5,bright,r);line(17,5,24,12,mid,r);line(24,12,28,27,bright,r);
  line(4,26,25,5,metal);line(4,26,5,22,gem,2);line(4,26,9,25,gem,2);
  if(heavy){line(9,8,15,12,metal,2);line(20,15,24,21,metal,2)}
  crest(21,10);rect(3,3,4,2,gem);rect(27,25,2,4,gem);
 }
 function staff(heavy){
  line(4,27,22,9,deep,heavy?5:3);line(4,27,21,10,metal,2);
  for(let i=7;i<=15;i+=4)line(i,30-i,i+3,33-i,mid,2);
  if(hero===1){
   poly([16,14,13,10,15,4,18,8,23,1,25,7,29,5,28,13,22,16],mid);
   poly([18,13,20,7,22,9,25,5,25,12,22,15],gem);
  }else{
   for(let i=0;i<6;i++)line(21,10,21+8*Math.cos(i*Math.PI/3),10+8*Math.sin(i*Math.PI/3),gem,2);
  }
  if(heavy){line(12,6,14,15,metal,2);line(14,15,24,18,metal,2)}
  crest(21,10);stone(5,27,2);
 }
 switch(slot){
 case 0:case 10:{
  let heavy=slot===10;
  if(!hero)bow(heavy);
  if(hero===1||hero===4)staff(heavy);
  if(hero===2)blade(10,21,16,heavy?5:3);
  if(hero===3){
   if(heavy){line(3,27,21,9,metal,3);blade(17,14,10,4)}
   else{blade(7,17,11,2);blade(14,24,12,2)}
  }
  if(hero===5){
   line(3,27,20,10,deep,4);line(3,27,20,10,metal,2);
   let w=heavy?9:6;
   poly([16-w,13-w,23-w,6-w,23+w,6+w,16+w,13+w],iron);
   for(let j=-w;j<=w;j++){
    line(16+j,13+j,23+j,6+j,Math.abs(j)>=w-2?metal:mid);
    if(Math.abs(j)==w-1)line(17+j,12+j,22+j,7+j,white);
   }if(heavy){line(9,8,16,2,gem,3);line(22,21,29,14,gem,3)}
   crest(20,10);stone(5,27,2);
  }
  break;
 }
 case 1:
  if(hero===3){blade(11,20,13,3);break}
  if(hero===0){
   for(let i=0;i<3;i++){let x=10+i*5;line(x,18,x+3,4,metal,2);line(x+2,8,x+6,3,gem,2)}
   poly([6,11,23,14,17,29,4,26],deep);line(6,11,22,14,metal,3);line(6,15,4,24,bright,2);crest(13,20);break
  }
  if(hero===1||hero===4){
   poly([4,7,22,3,28,24,9,29],metal);poly([4,7,21,4,26,22,8,26],deep);line(8,7,12,25,mid,3);
   line(11,24,25,21,white);line(5,8,21,4,bright);crest(16,14);break
  }
  if(hero===5){ellipse(16,16,13,13,metal);ellipse(16,16,11,11,deep);ellipse(16,16,8,8,mid)}
  else{
   poly([4,6,16,2,28,6,26,21,16,29,6,21],metal);
   poly([7,8,16,5,25,8,23,20,16,26,9,20],deep);
   poly([7,8,16,5,16,25,9,20],mid);
  }
  line(16,5,16,25,metal,2);crest(16,15);break;
 case 2:{
  if(hero===1){
   poly([5,21,12,7,25,2,21,10,24,20],deep);poly([6,20,12,7,25,2,17,11,15,20],mid);
   line(12,7,23,2,bright,2);line(8,16,22,16,metal,2);
   poly([2,22,11,18,24,19,30,23,21,26,6,25],mid);line(3,22,16,19,bright);crest(16,17);break
  }
  let hood=hero===0||hero===3;
  poly([4,27,6,11,16,3,26,11,28,27,21,25,16,29,11,25],deep);
  poly([5,24,7,10,16,3,25,10,26,23,17,18,11,22],mid);
  poly([8,17,16,11,24,17,22,23,16,26,10,23],ink);
  line(7,12,16,5,bright,2);line(10,18,13,19,gem);line(19,19,22,18,gem);
  if(!hood){
   line(7,15,24,15,metal,2);rect(15,15,3,10,metal);
   if(hero===2){line(15,6,20,2,red(),4);line(20,2,27,6,red(),3)}
   else for(let s of [-1,1]){line(16+s*7,12,16+s*13,5,metal,2);line(16+s*12,6,16+s*12,2,gem,2)}
  }else if(hero===3){line(9,22,22,22,metal,2);line(21,22,29,26,mid,2)}
  else{line(21,11,26,3,gem,3);line(22,12,29,4,metal)}
  crest(16,11);break
 }
 case 3:{
  let robes=hero===1||hero===4;
  poly([9,4,15,8,22,4,28,8,24,16,robes?27:23,29,16,26,robes?5:9,29,8,14,3,9],deep);
  poly([9,5,16,9,22,5,23,15,17,22,10,17],mid);
  for(let s of [-1,1]){
   let x=16+s*9,y=hero===2||hero===5?4:7;
   poly([x-5,y+3,x,y,x+4,y+2,x+5,y+9,x-4,y+9],mid);
   line(x-4,y+3,x,y,bright,2);line(x-4,y+8,x+4,y+8,metal,2);
   if(hero===5||k===1)line(x,y+2,x+s*3,y-3,metal,2);
   line(16+s*3,20,16+s*(robes?9:5),27,bright,2);
   if(hero===2||hero===5)for(let i=0;i<3;i++)line(16,18-i*3,x,15-i*3,steel);
  }
  if(hero===0||hero===3)line(9,7,22,19,wood,3);
  if(robes)line(16,10,16,27,gem,2);
  rect(9,19,15,3,wood);rect(14,19,5,3,metal);crest(16,13);break;
 }
 case 4:
  for(let x of [3,17]){
   rect(x+1,6,10,9,deep);rect(x+2,6,9,6,mid);
   for(let j=0;j<4;j++)rect(x+j*3,11,2,11+((j+1)%3),j%2?mid:bright);
   rect(x,5,12,3,metal);rect(x,9,12,2,bright);
   if(hero===2||hero===5)rect(x,16,11,2,steel);
   if(hero===3)for(let i=0;i<3;i++)line(x+i*4,21,x+i*4-2,27,steel,2);
   stone(x+5,12,2);
   if(k===1||k===4)line(x,7,x+5,2,bright,2);
   if(k===2||k===3)rect(x+1,19,10,2,metal);
   for(let j=0;j<3;j++)line(x+j*3,14,x+j*3,20,deep);
   rect(x==3?x+10:x-2,11,4,6,mid);
  }break;
 case 5:
  for(let x of [3,17]){
   poly([x,4,x+10,4,x+9,17,x+12,21,x+12,26,x,26],deep);
   poly([x+1,6,x+9,6,x+7,17,x+11,21,x+3,22],mid);
   rect(x,23,13,3,metal);rect(x-1,5,12,3,bright);
   if(hero===2||hero===5)rect(x+6,20,7,3,steel);
   if(hero===0||hero===4)line(x+1,15,x-1,10,gem,2);
   if(k%2)line(x+1,11,x+7,16,metal,2);
   if(k===2||k===4)line(x+2,9,x-1,2,gem,2);
   if(k===3)rect(x-1,17,11,2,metal);
   stone(x+5,10,2);
  }break;
 case 6:
  for(let s of [-1,1])for(let i=0;i<10;i++)rect(15+s*(11-i),3+i*1.4,2,2,i%2?metal:bright);
  poly([9,18,16,13,23,18,16,29],metal);poly([11,18,16,15,21,18,16,26],deep);
  crest(16,20);break;
 case 7:case 8:{
  let r=slot===7?10:9;
  for(let y=-r;y<=r;y+=.5)for(let x=-r;x<=r;x+=.5){
   let d=x*x+y*y;if(d<=r*r&&d>=(r-4)*(r-4))dot(16+x,18+y,d>=(r-2)*(r-2)?metal:deep);
  }
  line(9,21,12,25,white);line(22,22,25,16,bright,2);
  if(slot===8){line(9,11,15,5,bright,2);line(16,5,22,11,bright,2);stone(16,9,5)}
  else{crest(16,10);stone(16,8,3)}
  break;
 }
 case 9:{
  // Three flasks in rows 0, 2 and 3. Shape and trim also distinguish sizes without colour.
  const large=k===3,medium=k===2,r=large?11:medium?10:8;
  const glass=large?0xb579ec:medium?0x63b5ff:0xbecddc;
  const rim=large?0xf9ac4b:medium?0x95e3ff:iron;
  rect(12,5,9,10,glass);rect(14,6,5,8,0x964257);
  if(large){
   poly([5,15,12,10,20,10,27,15,27,25,22,29,10,29,5,25],glass);
   poly([7,16,13,12,19,12,25,16,25,24,20,28,12,28,7,24],0x711044);
   rect(8,16,16,8,0xe83954);rect(11,24,10,2,0xb01e50);
   for(let s of [-1,1]){line(16+s*6,10,16+s*12,15,rim,1.5);line(16+s*12,23,16+s*6,29,rim,1.5)}
  }else{
   ellipse(16,19,r,r,glass);ellipse(16,19,r-1,r-1,0x651e47);
   ellipse(16,20,r-2,r-3,0xe83954);
   if(medium){line(9,24,13,27,rim);line(19,27,23,24,rim)}
  }
  rect(12,3,9,4,0xb46a32);rect(11,7,11,2,rim);
  rect(18-r,15,1.5,6,white);rect(20-r,14,2,1.5,white);
  rect(15,16,2.5,7,white);rect(13,18,6.5,2.5,white);break;
 }
 }
 // Keep the five silhouettes readable even with the item tint disabled.
 if(slot===3||slot===2){
  for(let s of [-1,1]){
   const x=16+s*9;
   if(k===1)poly([x,10,x+s*5,2,x+s*4,11],metal);
   if(k===2){line(x,12,x+s*4,14,gem,2);line(x,15,x+s*4,17,bright,2)}
   if(k===3){line(x,7,x+s*3,4,gem,2);line(x,9,x+s*4,7,gem,2);stone(x,13,2)}
   if(k===4)poly([x,10,x+s*3,14,x+s*3,24,x-s*2,19],mid);
  }
 }
 if(slot>=6&&slot<=8){
  const y=slot===6?19:11;
  for(let s of [-1,1]){
   if(hero===0)line(16+6*s,y,16+10*s,y-6,gem,2);
   if(hero===1)line(16+4*s,y-2,16+3*s,y-8,mid,2);
   if(hero===2)rect(15+6*s,y-3,3,6,metal);
   if(hero===3)line(16+6*s,y,16+5*s,y+5,steel,2);
   if(hero===4)stone(16+6*s,y-2,1);
   if(hero===5)line(16+7*s,y,16+3*s,y-5,metal,3);
  }
 }
 function red(){return k?gem:0xc63444}
 // Stitching, fluted greaves and articulated knuckles.
 if(slot===3){
  for(const s of [-1,1]){
   const x=16+s*9,y=hero===2||hero===5?4:7;
   line(x-3,y+4,x,y+2,bright,.5);line(x,y+2,x+3,y+4,deep,.5);
   for(const dx of [-3,0,3])rect(x+dx,y+8.5,1,1,white);
   for(let h=0;h<3;h++)line(16+s*(2+h),22+h*1.5,16+s*(4+h),23+h*1.5,metal,.5);
  }
  rect(13,19,6,3.5,ink);rect(13.5,19.5,5,2.5,metal);rect(14.5,20,3,1.5,wood);
  rect(15,20,2,.5,white);
 }
 if(slot===4||slot===5)for(const x of [3,17]){
  if(slot===4){
   for(let f=0;f<4;f++){
    const u=x+3*f;
    rect(u,15,2,1.5,metal);rect(u,18,2,1,deep);rect(u,20,2,1,bright);
   }
   for(let j=1;j<12;j+=3)rect(x+j,6,1,1,white);
  }else{
   for(let h=0;h<3;h++){
    line(x+1,12+h*2,x+5,14+h*2,deep);
    line(x+5,14+h*2,x+8,12+h*2,metal,.5);
   }
   line(x+2,20,x+9,18,metal);line(x+8,20,x+12,22,bright);
   for(let j=0;j<13;j+=3)rect(x+j,25,2,1.5,deep);
  }
 }
 if(slot===2&&hero!==1){
  for(const s of [-1,1]){
   line(16+s*5,10,16+s*8,13,deep,.5);
   line(16+s*2,7,16+s*8,12,metal,.5);
   for(let j=0;j<3;j++)rect(16+s*(9+j*.5),18+j*2,1,1,metal);
  }
 }
 if(slot===9){
  ellipse(19,23,1.5,1.5,0xff8795);ellipse(13,24,1,1,0xffac9d);
  rect(12,4,8,.5,0xffdf83);rect(12,9,9,1,deep);
 }
 const original=Buffer.from(data);
 for(let y=0;y<64;y++)for(let x=0;x<64;x++){
  const i=(x+y*64)*4;
  if(!original[i+3]&&[i-256,i+256,i+4,i-4,i-252,i+252,i-260,i+260].some(p=>original[p+3]))dot(x/2,y/2,ink);
 }
 PNG.bitblt(finish(image,64),atlas,0,0,64,64,slot*64,(hero*5+k)*64);
}
for(let h=0;h<6;h++)for(let k=0;k<5;k++)for(let slot=0;slot<=10;slot++)icon(h,k,slot);
fs.writeFileSync(dir+'equipment.png',PNG.sync.write(summit(atlas,64,64,true)));

// Layered heroes, NPCs and animated enemies share these palettes.
require('./bake_cast.js');

// Hand sprites. The grip at (16,24) and the tip are shared with the attack arc.
const hands=new PNG({width:112,height:30*48});
for(let hero=0;hero<6;hero++)for(let k=0;k<5;k++)for(let h=0;h<=1;h++){
 const row=hero*5+k;
 const mid=parseInt(kits[hero][k][1],16),light=parseInt(kits[hero][k][2],16);
 const gold=0xefbc6d,shade=blend(ink,mid,.5),edge=blend(steel,light,.4);
 const pixels=new Map();
 function put(x,y,c){pixels.set((y+24)*56+x+16,c)}
 function block(x,y,w,b,c){for(let i=0;i<w;i++)for(let j=0;j<b;j++)put(x+i,y+j,c)}
 function gem(x,y,r){
  for(let i=-r;i<=r;i++)for(let j=-r;j<=r;j++)if(Math.abs(i)+Math.abs(j)<=r)put(x+i,y+j,j<0?light:mid);
  put(x,y-1,white);
 }
 if(hero===0){
  let span=h?19:15;
  for(let s of [-1,1])for(let i=0;i<=span;i++){
   let x=Math.round(3*Math.sin(i/span*Math.PI)-5*i*i/span/span);
   let y=i*s;
   block(x-1,y,3+h,1,shade);put(x,y,i%6===0?gold:mid);put(x+1,y,i<span-3?edge:gold);
   if(i===span-3-k)block(x-2,y,4,1,gold);
   if(i===span)put(x,y,light);
  }
  block(-1,-3,3,7,wood);
 }else{
  let len=h?32:hero===3?18:25;
  let handle=hero===3&&h?13:hero===1||hero===4?10:6;
  block(-handle,-1,len+handle,3,shade);
  block(-handle,-1,len+handle,1,mid);
  for(let i=-handle+2;i<4;i+=3)put(i,0,gold);
  block(-handle,-1,2,3,gold);
  if(hero===2||hero===3){
   let start=hero===3&&h?13:5;
   for(let x=start;x<=len;x++){
    let w=Math.min(len-x,(h?4:2)+(x===start+2?1:0));
    for(let y=-w;y<=w;y++)put(x,y,y===-w?white:y<0?edge:y===0?mid:y===w?iron:steel);
    if(k&&x===start+3+k)put(x,0,light);
   }
   for(let s of [-1,1])for(let i=0;i<(h?8:6);i++){
    let x=start-1+Math.floor(i*i/15);
    block(x,s*i,2,1,i%4===0?white:gold);
   }
   gem(start,0,2);
  }else if(hero===5){
   let x=len-(h?12:9),he=h?11:8;
   block(x,-he,len-x+1,2*he+1,shade);
   for(let s of [-1,1]){
    let end=he*s;
    block(x-1,end-1,len-x+3,3,iron);block(x,end,len-x+1,1,edge);
    block(x+1,(he-3)*s,len-x-1,1,gold);
   }
   block(x,-he+2,2,he*2-4,mid);block(len-1,-he+2,2,he*2-4,edge);
   gem(x+(h?6:4),0,3);
  }else{
   let x=len-6;
   for(let i=0;i<=x;i++)put(i,-1,i%5?gold:light);
   gem(x,0,h?6:4);
   for(let s of [-1,1])for(let i=0;i<11;i++){
    let y=Math.round((h?7:5)*Math.sin(i*.22));
    put(x-7+i,s*y,gold);put(x-7+i,s*(y+1),mid);
    if(hero===4&&i%3===0)put(x-7+i,s*(y+2),light);
   }
   if(hero===1)gem(len-1,0,2);
  }
 }
 for(const [p,c] of pixels)for(let d of [0,1,-1,56,-56]){
  if(d&&pixels.has(p+d))continue;
  const i=4*((row*48+Math.floor((p+d)/56))*112+h*56+(p+d)%56);
  hands.data.writeUIntBE(d?ink:c,i,3);hands.data[i+3]=255;
 }
}
fs.writeFileSync(dir+'hands.png',PNG.sync.write(summit(finish(hands,56,48,.65),56,48,true)));
