// Run from the repository root with Node and pngjs 7. Coordinates are native pixels.
'use strict';
const fs = require('fs');
const {PNG} = require('pngjs');
const dir = 'desktop/assets/';
const save = (name, image) => fs.writeFileSync(dir+name+'.png', PNG.sync.write(image));
const load = name => PNG.sync.read(fs.readFileSync(dir+name+'.png'));
let seed = 9841;
const random = () => ((seed = (Math.imul(seed,1664525)+1013904223)>>>0)/4294967296);
const rand = n => Math.floor(random()*n);
const ink=0x171526, stone=0x57516b, ash=0x9186a0, silver=0xd6c6bf, wood=0x78443b,
 bark=0x452a32, oak=0xb57148, gold=0xf1ba60, leaf=0x417850, moss=0x89b451,
 pine=0x254344, cream=0xffefb5, pink=0xd9617a, red=0x87314b, blue=0x4393ad, ice=0x80e0cd;
const {finish}=require("./materials");
let atlas, ox, oy, scale=1;
function pixel(x,y,c,a=255){
 const u=Math.round(scale*x),v=Math.round(scale*y);
 if(scale===2&&(u< -44||u>=44||v< -74||v>=14))return;
 const i=4*((oy+v)*atlas.width+ox+u);
 atlas.data[i]=c>>16;atlas.data[i+1]=c>>8;atlas.data[i+2]=c;atlas.data[i+3]=a;
}
function box(x,y,w,h,c){for(let j=0;j<h;j+=1/scale)for(let i=0;i<w;i+=1/scale)pixel(x+i,y+j,c)}
function line(x,y,a,b,c,w=1){
 const n=Math.ceil(Math.max(Math.abs(a-x),Math.abs(b-y),1)*scale);
 for(let i=0;i<=n;i++)box(x+(a-x)*i/n,y+(b-y)*i/n,w,w,c);
}
function oval(x,y,w,h,c){
 for(let j=-h;j<=h;j+=1/scale)for(let i=-w;i<=w;i+=1/scale)if(i*i*h*h+j*j*w*w<=w*w*h*h)pixel(x+i,y+j,c);
}
function panel(x,y,w,h,c,light){
 box(x-1,y-1,w+2,h+2,ink);box(x,y,w,h,c);box(x,y,w,1,light);box(x,y,1,h-1,light);
}
function beam(x,y,u,v){
 line(x-1,y-1,u-1,v-1,ink,5);line(x,y,u,v,wood,3);line(x,y,u,v,oak);
 for(let [a,b] of [[x,y],[u,v]])pixel(a+1,b+1,gold);
}
function post(x,y,h){beam(x,y,x,y-h)}
function tuft(x,y,c=leaf,l=moss){
 for(let i=-2;i<=2;i++){let u=x+i*2,v=y-2-rand(4);line(x+i,y,u,v,c);pixel(u,v,l)}
}
function orb(x,y,c,l,r){
 oval(x,y,r+1,r+1,ink);oval(x,y,r,r,c);oval(x-1,y-1,Math.ceil(r*.7),Math.ceil(r*.6),l);pixel(x-1,y-2,cream);
}
function crystal(x,y,h,c,l){
 for(let j=0;j<h;j++){
  const w=Math.min(j,Math.ceil(h*.23),h-j);
  line(x-w-1,y-h+j,x+w+1,y-h+j,ink);
  line(x-w,y-h+j,x+w,y-h+j,c);line(x-w,y-h+j,x,y-h+j,l);
 }
 line(x-1,y-h+2,x-1,y-h+Math.round(h/3),cream);
}
function bricks(x,y,w,rows){
 for(let j=0;j<rows;j++){
  for(let i=0;i<w;){
   const n=Math.min(w-i,i===0&&j%2?5:10);
   panel(x+i,y-4*j,n-1,3,rand(3)?stone:0x685973,ash);
   pixel(x+i+1,y-4*j+1,rand(2)?ash:stone);i+=n;
  }
 }
}
function wheel(x,y){
 oval(x,y,7,7,ink);oval(x,y,6,6,oak);oval(x,y,5,5,bark);
 for(let i=-1;i<=1;i++)line(x-5,y+5*i,x+5,y-5*i,wood);
 line(x,y-5,x,y+5,oak);box(x-1,y-1,3,3,stone);pixel(x,y,gold);
}
function barrel(x,y){
 panel(x-5,y-12,11,12,wood,oak);for(let i=-4;i<=4;i+=3)box(x+i,y-11,1,11,bark);
 for(let j of [-9,-3])panel(x-6,y+j,13,2,stone,ash);
 oval(x,y-12,6,2,ink);oval(x,y-12,5,1,oak);
}
function torch(x,y,c,l){
 post(x-1,y,13);panel(x-4,y-15,9,3,stone,gold);
 oval(x,y-18,3,4,c);line(x,y-19,x+1,y-24,l);oval(x-1,y-18,1,3,l);pixel(x,y-16,cream);
}
function cap(x,y,r,c,l){
 panel(x-1,y-r-2,3,r+2,ash,cream);
 oval(x,y-r-3,r+1,Math.ceil(.68*r)+1,ink);oval(x,y-r-4,r,Math.ceil(r*.65),c);
 line(x-r+2,y-r-5,x,y-r-7,l);box(x+1,y-r-4,2,2,cream);pixel(x-2,y-r-3,l);
}
function crown(x,y,r,c,l){
 oval(x,y,r+1,r,ink);oval(x,y,r,r-1,pine);
 for(let j=0;j<15;j++){
  let a=x+rand(r*2-4)-r+2,b=y+rand(r+1)-r+1;
  oval(a,b,3,2,c);line(a-1,b-2,a+1,b-2,l);
 }
}
function blade(x,y){
 box(x-1,y-11,3,13,ink);line(x,y-10,x,y,ash);line(x-1,y-9,x-1,y-2,silver);
 line(x-3,y-2,x+3,y-2,gold);line(x,y-1,x,y+3,wood);
}
function tent(x,y,c,l){
 for(let i=0;i<=18;i++){
  const w=Math.round(i*.75);
  line(x-w-1,y-18+i,x+w+1,y-18+i,ink);
  line(x-w,y-18+i,x+w,y-18+i,c);
  line(x-w,y-18+i,x-3+Math.round(i*.12),y-18+i,l);
  if(i>=8)line(x-Math.floor((i-8)*.45),y-18+i,x+Math.floor((i-8)*.45),y-18+i,bark);
 }
 line(x-15,y,x,y-21,cream);line(x,y-21,x+15,y,oak);post(x-1,y-19,7);box(x+2,y-26,6,4,l);
}
function scenery(k){
 switch(k){
 // Training camp
 case 0: // weapons
  for(let i of [-11,9])post(i,0,17);
  for(let i of [-7,-2,3,7]){if(i>0){post(i,-2,22);crystal(i+1,-22,7,stone,silver)}else blade(i,-9)}
  for(let y of [-12,-4])beam(-12,y,10,y);break;
 case 1: barrel(-7,-3);barrel(4,-6);barrel(1,1);break;
 case 2: // cart
  beam(-15,-6,16,-6);for(let y of [-19,-15,-11])panel(-10,y,21,4,wood,oak);
  post(-10,-8,12);post(7,-8,12);wheel(-5,-4);wheel(8,-4);break;
 case 3: tent(0,0,0x84444c,0xcc7460);break;
 case 4: // smith
  post(-2,0,9);panel(-8,-12,16,5,stone,ash);panel(-12,-16,21,4,stone,silver);
  for(let i=0;i<7;i++)line(9+i,-16,9+i,-12-Math.floor(i*.55),ash);
  beam(-11,-17,-3,-23);panel(-6,-26,8,5,stone,silver);break;
 case 5: // hay
  for(let [x,y] of [[-13,-8],[0,-8],[-6,-17]]){
   panel(x,y,13,9,0xc68a42,gold);
   for(let j=0;j<19;j++)box(x+rand(12),y+rand(8),2,1,rand(2)?gold:oak);
   for(let j of [2,10])box(x+j,y,1,9,bark);
  }break;
 case 6: // shield and fence
  for(let x=-13;x<=12;x+=8)post(x,0,15+rand(7));
  beam(-15,-9,14,-9);orb(0,-10,red,pink,7);line(0,-16,0,-4,gold);line(-6,-10,6,-10,gold);orb(0,-10,stone,silver,2);break;
 // Forest
 case 7: post(-2,0,21);crown(-7,-17,8,leaf,moss);crown(6,-18,8,leaf,moss);crown(0,-26,9,0x50854b,0xb5c757);break;
 case 8: cap(-7,0,5,red,pink);cap(3,-2,8,red,pink);cap(9,1,3,0xb24a34,gold);break;
 case 9: // fallen log
  for(let i=0;i<4;i++)beam(-12,-12+2*i,9,-7+2*i);
  oval(11,-3,5,5,ink);oval(11,-3,4,4,oak);oval(11,-3,2,2,wood);tuft(-6,-10);tuft(-11,-4);break;
 case 10: // honey hive
  post(-1,0,10);for(let i=-4;i<=4;i++){
   let w=9-Math.abs(i);panel(-w,-17+i*2,2*w,2,oak,gold);
  }oval(2,-13,2,2,ink);break;
 case 11: // briar
  for(let i of [-8,6,0])crown(i,i?-5:-10,6,pine,leaf);
  for(let i=0;i<11;i++){let x=rand(21)-10,y=-5-rand(9);box(x,y,2,2,red);pixel(x,y,pink)}break;
 case 12: // woodland shrine
  bricks(-8,-2,17,2);panel(-5,-24,11,17,stone,ash);panel(-7,-27,15,3,stone,silver);
  crystal(0,-10,11,leaf,ice);tuft(-8,0);tuft(5,-2);break;
 // Marsh
 case 13: for(let i=-12;i<=12;i+=4){let y=-8-rand(12);line(i/2,0,i,y,leaf);box(i-1,y-6,3,7,wood);pixel(i,y-6,gold);tuft(i/2,0)}break;
 case 14: cap(-6,0,7,0x24537c,ice);cap(5,-5,5,blue,ice);cap(6,1,3,blue,ice);break;
 case 15: // lotus pond
  oval(0,-4,18,8,0x152332);oval(0,-5,16,6,0x285065);
  for(let i=-10;i<15;i+=5){let y=-3-rand(6);oval(i,y,4,2,leaf);line(i-2,y-2,i+1,y-2,moss)}
  for(let i=-1;i<=1;i++)oval(i*3,-9+Math.abs(i)*2,2,4,pink);
  oval(0,-7,2,2,cream);break;
 case 16: // crooked dead wood
  beam(-3,0,2,-17);beam(2,-17,-4,-30);beam(-1,-10,-11,-16);post(-12,-16,6);beam(2,-14,11,-22);
  for(let i=0;i<8;i++){let x=i-10;box(x,-14,1,rand(9)+2,pine)}tuft(-6,0);break;
 case 17: // stilt house
  for(let x of [-10,7])post(x,0,12);
  for(let i=0;i<3;i++)panel(-12,-19+4*i,23,4,wood,oak);
  for(let i=0;i<12;i++)line(-i-3,-31+i,i+3,-31+i,i%3?pine:leaf,2);
  panel(-3,-17,7,8,bark,oak);box(-1,-15,3,4,gold);break;
 case 18: post(-2,0,26);beam(-4,-26,10,-26);line(8,-25,8,-20,ash);panel(5,-19,7,8,blue,ice);box(7,-17,3,5,cream);tuft(-6,0);break;
 // Quarry
 case 19: for(let x of [-8,6,0])crystal(x,0,x?14:27,0x834c93,0xe29adb);break;
 case 20: wheel(-8,-4);wheel(6,-4);for(let i=-8;i<=8;i+=5)orb(i,-14-rand(4),stone,ash,4);
  panel(-12,-14,25,9,stone,ash);panel(-14,-16,29,3,stone,silver);box(-8,-10,16,2,oak);break;
 case 21: // mine doorway
  oval(0,-9,17,12,stone);panel(-10,-19,21,20,ink,bark);for(let x of [-12,9])post(x,0,21);
  beam(-14,-22,12,-22);for(let i=-1;i<=1;i++)box(i*5-1,-18,2,18,bark);
  tuft(-13,0,wood,oak);break;
 case 22: // crane
  post(-7,0,29);beam(-7,-20,4,-30);beam(-10,-30,14,-30);line(13,-28,13,-13,gold);
  panel(10,-14,7,6,stone,ash);wheel(-6,-7);break;
 case 23: // fractured amber
  for(let i=-1;i<=1;i++){let x=8*i;panel(x-4,-10,9,10,stone,ash);crystal(x,-8,10+rand(12),0xc05c38,gold)}break;
 case 24: // kiln
  bricks(-10,-2,21,5);bricks(-5,-22,11,3);panel(-6,-10,12,10,bark,wood);
  for(let i=0;i<5;i++){box(-5+2*i,-7,1,6,pink);box(-5+2*i,-3,1,2,gold)}break;
 // Ruins
 case 25: // ruined arch
  for(let x of [-14,6])bricks(x,-2,9,6);
  for(let i=-2;i<=2;i++)panel(i*5-3,-29+i*i,6,6,stone,ash);
  crystal(0,-22,9,red,pink);tuft(-11,0);break;
 case 26: // cemetery
  for(let x of [-8,7]){panel(x-4,-14,9,13,stone,ash);oval(x,-14,4,3,ash);box(x,-13,1,8,ink);box(x-2,-11,5,1,ink)}
  tuft(-7,0);break;
 case 27: // fountain
  oval(0,-6,16,7,ink);oval(0,-7,15,6,ash);oval(0,-8,13,4,blue);bricks(-4,-11,9,3);
  oval(0,-21,8,3,ash);for(let x of [-6,-4,4,6])line(x,-21,x,-7,ice);orb(0,-25,blue,ice,3);break;
 case 28: // broken column
  bricks(-10,-2,21,2);panel(-6,-26,13,19,stone,ash);
  for(let x of [-4,0,4])box(x,-23,1,16,ash);
  panel(-8,-28,17,4,stone,silver);line(4,-24,-2,-20,ink);line(-2,-20,1,-17,ink);break;
 case 29: // bone altar
  bricks(-10,-2,21,3);torch(-11,-3,red,gold);torch(11,-3,red,gold);
  oval(0,-16,6,6,ash);oval(0,-17,5,5,silver);for(let x of [-3,2])box(x,-17,2,3,ink);
  box(-2,-12,5,3,silver);pixel(0,-12,bark);break;
 case 30: // abandoned library
  panel(-10,-23,21,24,bark,oak);
  for(let y of [-13,-3]){for(let x=-8;x<9;x+=3){
   let h=5+rand(4);box(x,y-h,2,h,[red,blue,wood,leaf][rand(4)]);box(x,y-3,2,1,gold)
  }box(-9,y,19,2,wood)}break;
 }
}
function props(){
 scale=2;
 atlas=new PNG({width:8*88,height:4*88});
 for(let k=0;k<31;k++){
  ox=k%8*88+44;oy=Math.floor(k/8)*88+74;
  for(let x=-16;x<=16;x+=.5)for(let y=-3;y<=3;y+=.5)if(x*x/256+y*y/9<1)pixel(x,y,ink,115);
  scenery(k);
  if(k%2===0)tuft(10,1,k<19?pine:bark,k<19?leaf:oak);
 }
 // Wood grain, mortar and mineral glints are smaller than the outlines.
 for(let p=0;p<atlas.data.length;p+=4){
  const c=atlas.data.readUIntBE(p,3),v=(p/4/atlas.width)|0,u=p/4%atlas.width;
  if((c===wood||c===bark)&&v%5===1&&(u+v*3)%11<6)atlas.data.writeUIntBE(c===wood?oak:wood,p,3);
  if(c===stone&&(u*321+v*13)%31===1)atlas.data.writeUIntBE(ash,p,3);
  if((c===gold||c===ice)&&(u+v)%13===2)atlas.data.writeUIntBE(cream,p,3);
 }
 save('wilds',finish(atlas,88));
 scale=1;
}
props();

// Separate wing joints, eyes, legs and claws. Eight poses per cycle.
function creatures(){
 atlas=new PNG({width:8*36,height:5*36});
 for(let species=0;species<5;species++)for(let f=0;f<8;f++){
  ox=f*36+17;oy=species*36+18;
  let flap=Math.cos(Math.PI*f/4);
  for(let s of [-1,1]){
   if(species===0||species===1){
    const moth=species===1;
    const spread=13+Math.round(2*Math.sin(Math.PI*f/4));
    for(let i=0;i<=spread;i++){
     let u=i/spread,x=s*(i+1),top=Math.round(-3-u*flap*10-Math.sin(u*3)*3);
     let h=Math.round((moth?13:9)*(1-u*.58)*(1-.4*Math.abs(flap)));
     if(!moth)h-=Math.round(Math.abs(Math.sin(u*3*Math.PI))*3);
     if(i===spread)h=0;
     line(x,top-1,x,top+h+1,ink);
     line(x,top,x,top+h,moth?0x544087:0x782045);
     line(x,top,x,top+Math.floor(h*.55),moth?blue:0xbb3152);
     pixel(x,top,moth?ice:0xff7b76);
     if(i%5===1)line(x,top+1,x,top+h-1,moth?ice:pink);
     if(moth&&i<10){
      let y=Math.round(4-u*flap*6);
      line(x,y,x,y+5,0x6453a0);line(x,y+3,x,y+4,ice);pixel(x,y+5,ink);
     }
    }
    if(moth){orb(s*9,Math.round(-2-flap*6),0x553b91,gold,2);line(s,-3,s*4,-9,cream);pixel(5*s,-9,ice)}
    else{line(2*s,-2,4*s,-7,ink,2);line(2*s,-2,4*s,-6,pink)}
   }
   if(species===2){
    // Scuttle out of phase. Last two poses are the open and closed pincers.
    for(let i=0;i<3;i++){
     let dy=(f+i+(s>0?1:0))%2*2;
     line(s*4,5,s*(12-i*2),3+i*2,ink,3);line(s*(12-i*2),3+i*2,s*(14-i*2),9-dy,ink,3);
     line(s*4,5,s*(12-i*2),3+i*2,oak,2);line(s*(12-i*2),3+i*2,s*(14-i*2),9-dy,red,2);
    }
    let x=s*(f===7?8:12),y=f===6?-7:f===7?4:-2+Math.round(flap);
    line(6*s,4,x,y,red,3);orb(x,y,red,0xd46638,4);
    for(let t of [-1,1]){
     let end=x+(f===7?t:t*4);
     line(x+t*2,y,end,y-5,0xde663f,2);line(end,y-5,end-t,y-6,gold);
    }
   }
   if(species===3){
    let u=s*(10+Math.round(3*flap));
    line(s*4,-2,u,-9,ink,2);line(u,-9,s*10,-13,ice);
    for(let i=0;i<3;i++){
     let y=4+Math.round(3*Math.sin(f*.785+i*2+s));
     line(3*s,0,(10+i)*s,y,leaf,2);line((10+i)*s,y,(6+i)*s,y+4,moss);
    }
   }
   if(species===4){
    let y=f%4===(s===1?1:3)?7:10;
    panel(s*5-2,y-6,5,7,stone,ash);
    panel(8*s-3,-4,7,9,0x38435c,0x92a6bf);box(8*s-1,-1,3,2,ice);
   }
  }
  if(species===0){
   oval(0,1,5,5,ink);oval(0,0,4,3,0x633f68);box(-4,-1,9,3,0x291937);
   for(let x of [-3,1]){box(x,-1,2,2,gold);pixel(x+1,-1,cream);box(x+1,2,1,2,cream)}
  }else if(species===1){
   oval(0,2,3,7,ink);oval(0,2,2,6,0x60418c);
   for(let j=2;j<=6;j+=2)line(-1,j,1,j,ice);
   orb(0,-2,0x294962,ice,3);for(let x of [-2,1])box(x,-3,2,2,ink);
  }else if(species===2){
   oval(0,0,9,8,ink);oval(0,0,8,7,red);oval(0,-3,8,5,pine);
   oval(0,-5,6,4,leaf);tuft(-2,-6);tuft(3,-5);
   box(-6,-1,13,5,bark);for(let x of [-5,3]){box(x,0,3,2,gold);pixel(x,0,cream)}
   line(-2,4,2,4,oak);
  }else if(species===3){
   oval(0,-1,7,8,ink);oval(0,-1,6,7,pine);orb(0,-2,leaf,moss,5);
   oval(0,-2,2,4,red);line(0,-4,0,0,ink);pixel(-1,-4,cream);
   for(let x of [-3,3])line(x,4,0,7,ice);
  }else{
   panel(-6,-8,13,15,stone,ash);crystal(0,5,9,blue,ice);
   panel(-6,-13,13,9,0x334059,ash);box(-5,-9,11,3,ink);
   for(let x of [-4,2])box(x,-9,3,2,ice);
   for(let x of [-6,0,6])box(x-1,-16,3,5,ash);
  }
 }
 save('flight',atlas);
}
creatures();

// A continuous three-unit pixel field. Bend the transition masks themselves
// and feather the colours, without distorting grass blades in the source art.
function ground(){
 const tiles=[0,1,2,3].map(i=>load('land'+i).data);
 const cells=Float32Array.from({length:65536},()=>random()-.5);
 const mix=(a,b,t)=>a+(b-a)*t;
 function curve(t){return t<0?0:t>1?1:t*t*(3-2*t)}
 function noise(x,y){
  let a=Math.floor(x),b=Math.floor(y),t=curve(x-a),s=curve(y-b);
  let u=(a&255),v=(a+1)&255,j=(b&255)*256,k=((b+1)&255)*256;
  return mix(mix(cells[j+u],cells[j+v],t),mix(cells[k+u],cells[k+v],t),s);
 }
 const n=2734,img=new PNG({width:n,height:n});
 for(let j=0;j<n;j++)for(let i=0;i<n;i++){
  const x=(i-n/2)*3,y=(j-n/2)*3;
  const broad=noise(x/390,y/390),fine=noise(x/97,y/97),grain=noise(x/26,y/26);
  const a=curve(.5+(x+470*broad+124*fine+42*grain)/570);
  const b=curve(.5+(y+495*noise(y/430+7,x/430)+117*fine-32*grain)/550);
  const u=(i*3+Math.floor(j/320)*77)%960,v=(j*3+Math.floor(i/320)*89)%960;
  const t=(u+960*v)*4,p=(i+n*j)*4;
  const patch=Math.round((broad*.6+fine*.34+grain*.19)*11)*2;
  const path=Math.abs(noise(x/780+16,y/780)+fine*.033+grain*.012);
  const wear=(1-curve((path-.006)/.028))*(.36+grain*.26);
  for(let c=0;c<3;c++){
   const k=t+c;
   const val=mix(mix(tiles[0][k],tiles[1][k],a),mix(tiles[2][k],tiles[3][k],a),b);
   img.data[p+c]=Math.max(0,Math.round(mix(val,[105,79,66][c],wear)+patch));
  }
  img.data[p+3]=255;
 }
 // Small, low-contrast patches of gravel stay below the contrast of interactive objects.
 for(let i=0;i<3800;i++){
  const u=rand(n-42),v=rand(n-32);
  for(let j=0;j<14;j++){
   const p=4*(u+rand(40)+n*(v+rand(30)));
   for(let c=0;c<3;c++){
    img.data[p+c]=Math.min(255,img.data[p+c]+(c===2?9:16));
    img.data[p+n*4+c]=Math.floor(img.data[p+n*4+c]*.84);
   }
  }
 }
 save('wild_ground',img);
}
ground();
