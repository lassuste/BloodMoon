// BloodMoon pixel sprites. Run after bake_gear.js with Node and pngjs 7.
// All coordinates relative to the pose centre. No resampling of the old units.
'use strict';
const fs=require('fs'),{PNG}=require('pngjs');
const {summit}=require('./materials');
const dir='desktop/assets/',kits=JSON.parse(fs.readFileSync(dir+'kits.json'));
const ink=0x100e20, black=0x20172a, ivory=0xfff4dd, gold=0xeab665, bronze=0x996047,
 iron=0x536179, silver=0xabc4d8, ice=0xe4f6ff, hide=0x573238, leather=0xa85838, skin=0xf5b281, fire=0xff5331;
const sign=[-1,1],round=Math.round;
function mix(a,b,t){
 let v=0;
 for(let shift of [0,8,16]) v|=round(((a>>shift)&255)*(1-t)+((b>>shift)&255)*t)<<shift;
 return v;
}
function atlas(w,h){return new PNG({width:w,height:h})}
function save(name,p){fs.writeFileSync(dir+name+'.png',PNG.sync.write(p))}
let buffer,size,flip,dx,dy;
function start(n,f=1,x=0,y=0){size=n;flip=f;dx=x;dy=y;buffer=new Int32Array(n*n)}
function dot(x,y,c){
 x=round((x+dx)*flip)+size/2;y=round(y+dy)+size/2;
 if(x>=0&&x<size&&y>=0&&y<size)buffer[y*size+x]=c;
}
function rect(x,y,w,h,c){for(let j=0;j<h;j++)for(let i=0;i<w;i++)dot(x+i,y+j,c)}
function line(x,y,a,b,c,w=1){
 const n=Math.max(Math.abs(x-a),Math.abs(y-b),1);
 for(let i=0;i<=n;i++)rect(x+(a-x)*i/n,y+(b-y)*i/n,w,w,c);
}
function oval(x,y,w,h,c){
 for(let j=-h;j<=h;j++){let r=Math.floor(w*Math.sqrt(1-j*j/(h*h)));rect(x-r,y+j,2*r+1,1,c)}
}
function poly(c,...p){
 let lo=100,hi=-100;
 for(let i=1;i<p.length;i+=2){lo=Math.min(lo,p[i]);hi=Math.max(hi,p[i])}
 for(let y=lo;y<=hi;y++){
  let crosses=[];
  for(let i=0,j=p.length-2;i<p.length;j=i,i+=2){
   if((p[i+1]>y)!=(p[j+1]>y))crosses.push(p[i]+(y-p[i+1])*(p[j]-p[i])/(p[j+1]-p[i+1]));
  }
  crosses.sort((a,b)=>a-b);
  for(let i=0;i+1<crosses.length;i+=2)for(let x=Math.ceil(crosses[i]);x<=crosses[i+1];x++)dot(x,y,c);
 }
 for(let i=0,j=p.length-2;i<p.length;j=i,i+=2)line(p[j],p[j+1],p[i],p[i+1],c);
}
function gem(x,y,r,c){
 for(let k=r+1;k>=0;k--){
  let w=r+1-k;
  rect(x-w,y-k,2*w+1,1,bronze);rect(x-w,y+k,2*w+1,1,bronze);
  if(w>0){rect(x-w+1,y+k,2*w-1,1,mix(c,ink,.42));rect(x-w+1,y-k,2*w-1,1,c)}
 }
 dot(x-1,y,ivory);dot(x,y-1,ivory)
}
function plate(x,y,w,h,c){
 rect(x+1,y,w-2,h,ink);rect(x,y+1,w,h-2,ink);
 rect(x+1,y+1,w-2,h-2,mix(c,ink,.45));rect(x+1,y+1,w-4,h-4,c);
 line(x+2,y+1,x+w-4,y+1,mix(c,ivory,.52));dot(x+1,y+2,ivory)
}
function blit(page,col,row){
 for(let i=0;i<buffer.length;i++){
  const c=buffer[i]||((buffer[i-1]||buffer[i+1]||buffer[i+size]||buffer[i-size])?ink:0);
  if(!c)continue;
  const j=4*((row*size+Math.floor(i/size))*page.width+col*size+i%size);
  page.data.writeUIntBE(c,j,3);page.data[j+3]=255;
 }
}
// Four independent layers per direction and step, including unarmored clothes.
const heroes=atlas(80*48,80*36);
for(let h=0;h<6;h++)for(let k=0;k<6;k++)for(let f=0;f<4;f++)for(let step=0;step<3;step++){
 const bare=k===5,side=f%2,back=f===2,sg=f===3?-1:1,walk=[0,1,-1][step];
 const col=3*f+step,row=6*h+k;
 const mage=h===1||h===4,heavy=h===2||h===5;
 let [,a,b]=kits[h][bare?0:k],base=bare?0x675465:parseInt(a,16),light=bare?0xb6957c:parseInt(b,16);
 const rim=bare?leather:[gold,0xffcf72,silver,0xe8a3d8,ice][k],dark=mix(base,ink,.55),shade=mix(base,ink,.27),hi=mix(base,light,.57),shine=mix(light,ivory,.56);
 const scarf=bare?hide:h===0?0xc62839:h===3?(k?light:0xc93348):h===2?(k?hi:0xc53349):shade;
 const width=side?8:heavy?12:10;
 // Feet and greaves.
 start(80,sg);
 for(let s of sign){
  let x=side?s*(3+walk*5):s*6,y=24-(step&&s===walk?3:0);
  plate(x-5,11,10,y-6,shade);plate(x-5,y-3,11,10,hide);
  plate(x-5+(side?2:s),y,12,7,heavy&&!bare?base:leather);
  rect(x-5,y+5,12,2,black);rect(x-4,y-2,9,2,rim);
  rect(x-4,y-4,9,2,hi);if(!bare)dot(x-2,y-2,ivory);
 }
 blit(heroes,col,row);
 // Body, belt and cloak.
 start(80,sg);
 const tail=side?-9-2*walk:walk*3;
 poly(dark,-width,-8,width,-8,width+4+tail,19,width-1+tail,17,tail,21,tail-width-5,18,-width-2,-2);
 for(let s of sign){
  line(s*width,1,tail+s*(width+2),16,shade,2);
  line(s*width,12,tail+s*(width+4),18,rim);
 }
 poly(shade,-width,-7,width,-7,width-2,8,width+2,15,0,17,-width-2,15,-width+2,8);
 poly(base,-width+1,-5,width-3,-5,width-5,10,0,14,-width+3,10);
 if(back){
  poly(base,-width,-5,width,-5,tail+width,15,tail,19,tail-width,15);
  for(let s of sign){
   line(3*s,0,tail+s*6,14,shade,2);line(s*width,0,tail+s*width,15,hi);
   line(s*7,1,0,8,rim,2);
  }
  gem(0,5,3,light);
 }else{
  if(heavy){
   for(let j=0;j<3;j++)for(let s of sign){
    line(s*(width-1),-5+j*4,0,j*4,ink,2);line(s*(width-1),-6+j*4,0,j*4-1,j?hi:rim,2);
   }
  }else if(!mage){
   line(-width+1,-5,width-3,9,hide,4);line(-width+1,-5,width-3,9,leather,2);rect(2,4,4,3,gold);
  }else{
   for(let s of sign){
    poly(base,0,1,s*(width-2),4,s*(width+6),21,0,24);
    line(s*3,2,s*6,21,hi,2);line(s*12,18,0,23,rim,2);
    line(0,0,s*7,-5,rim,2);
   }
  }
  rect(-width,8,2*width+1,5,hide);rect(-width,8,width*2,1,leather);
  plate((side?4:0)-3,7,7,6,rim);rect(side?6:-1,9,3,2,dark);
  if(!bare)gem(side?6:0,1,2,light);
 }
 blit(heroes,col+12,row);
 // Vambraces. The far arm disappears in profile.
 start(80,sg);
 for(let s of sign){
  if(side&&s<0)continue;
  let x=side?-3:s*(width+2),w=heavy?8:6;
  let hand=side?walk*5:s*17,y=9+(side?0:walk*s*3);
  line(x-3,-2,hand-3,y-2,dark,7);
  plate(hand-4,y-1,9,9,bare?skin:hide);
  for(let j=-2;j<3;j+=2)rect(hand+j,y+3,1,3,bare?leather:bronze);
  plate(hand-5,y-4,11,7,base);rect(hand-4,y,9,1,rim);
  poly(shade,x-w,1,x-w+1,-5,x-2,-9,x+w-2,-6,x+w,1,x,4);
  poly(base,x-w+2,0,x-w+3,-5,x-2,-8,x+w-3,-4,x+w-2,0);
  line(x-w+1,-2,x-2,-7,hi,2);line(x-w,0,x,3,rim);line(x,3,x+w,0,rim);
  if(!bare){
   if(k===1||h===5)poly(rim,x+3*s,-4,x+(w+2)*s,-10,x+w*s,-1);
   if(k===2||h===3)for(let j=-2;j<=2;j+=2)line(hand+j,y+3,hand+j+s,y+8,silver);
   gem(x,-2,2,light);
  }
 }
 blit(heroes,col+24,row);
 // Helm, hood or hat. Eyes are recessed under the brow.
 start(80,sg,side?2:0,step?1:0);
 let face=side?6:0;
 if(h===0&&!bare){
  const flutter=walk*3;
  poly(0x73162c,-7,-9,-18,-9,-29,-13+flutter,-35,-10+flutter,-29,-8+flutter,-34,-4+flutter,-23,-5,-9,-2);
  poly(scarf,-7,-8,-19,-8,-29,-12+flutter,-33,-10+flutter,-28,-8+flutter,-31,-6+flutter,-18,-6,-10,-3);
  line(-16,-8,-28,-12+flutter,0xfb6a54);
 }
 if(h===3)poly(scarf,-8,-10,-21,-8,-27,-12+walk*3,-23,-5+walk*3,-27,-1+walk*3,-10,-4);
 const hair=[0x944f2d,0xc96b36,0x71433b,0x544052,0xb7e6ff,0xd58432][h];
 oval(0,-16,13,13,dark);
 oval(-2,-18,11,10,base);
 if(!back){
  oval(face,-14,side?8:10,9,heavy&&!bare||h===3&&!bare?black:skin);
  for(let s of sign){
   if(side&&s<0)continue;
   let x=side?10:5*s;
   rect(x-2,-15,5,5,ink);rect(x-1,-14,3,3,heavy&&!bare?gold:light);dot(x-1,-14,ivory);
   if(!heavy&&h!==3){rect(x,-14,1,3,black);rect(x-2,-10,4,1,0xd57954)}
   line(x-3,-17-s,x+2,-17+s,ink,2);
  }
  if(mage||bare||h===0){
   rect(face-1,-8,3,1,0x993f37);dot(face+1,-10,0xc5734b)
  }
  if(mage||bare){
   for(let s of sign){
    if(side&&s===1)continue;
    let x=s*10;
    poly(hair,x-3,-19,x+3,-19,x+s*4,-5,x+s*2,2,x-s*3,-5);
    line(x-1,-16,x+s,-5,mix(hair,ivory,.38),2)
   }
  }
 }
 if(bare){
  poly(hair,-14,-13,-13,-24,-8,-28,3,-30,12,-25,14,-18,6,-21,1,-16,-2,-21,-8,-16);
  if(back)oval(0,-16,12,11,hair);
 }else if(h===0||h===3){
  poly(shade,-15,-9,-14,-22,-9,-28,0,-33,10,-27,15,-20,14,-9,10,-15,face,-21,-9,-16,-12,-6);
  poly(base,-13,-18,-9,-26,0,-32,7,-27,11,-21,0,-24);
  line(-12,-19,-9,-26,hi,2);line(-9,-26,0,-32,hi,2);
  if(!back){
   for(let s of sign){line(face,-21,s*12,-15,rim,2);line(face,-19,s*10,-14,ink)}
   gem(face,-22,2,light)
  }
  if(h===0){
   // Folded hood and a brass pin. The scarf sits above the cape.
   line(-12,-19,-6,-27,hi,2);line(-6,-27,0,-31,light);
   line(-8,-20,-2,-27,shade);line(9,-20,5,-25,dark);
   if(side||back){
    poly(base,-14,-17,-9,-25,-7,-16,-6,-10,-11,-8);
    line(-13,-12,-9,-10,hi);line(-11,-9,-8,-8,dark);
   }
   if(!back)gem(-10,-12,2,gold);
  }
  else if(!back){rect(face-8,-10,17,4,shade);line(face-8,-10,face+7,-10,hi)}
 }else if(h===1){
  poly(shade,-13,-19,-9,-27,4,-35,13,-34,5,-30,10,-20);
  poly(base,-12,-21,-8,-26,4,-34,2,-29,6,-21);
  line(-11,-23,3,-34,hi,2);rect(-11,-23,22,4,rim);
  poly(dark,-20,-18,-11,-21,11,-21,19,-18,13,-16,-16,-16);
  line(-19,-18,16,-18,hi);line(-14,-18,-6,-18,shine);
  gem(face,-21,3,light)
 }else if(h===4){
  for(let s of sign){
   poly(hi,s*7,-20,s*17,-30,s*14,-19,s*10,-14);
   line(16*s,-28,12*s,-19,ice,2);line(13*s,-18,0,-21,rim,2);
   line(4*s,-23,s*7,-30,shine,2)
  }
  poly(light,face-4,-23,face,-34,face+4,-23,face,-18);
  line(face,-32,face,-24,ivory);gem(face,-21,3,base);
 }else{
  oval(0,-21,13,8,shade);oval(-2,-22,11,6,base);
  for(let s of sign){
   line(s*12,-21,s*8,-26,hi,2);line(s*13,-18,s*12,-7,rim,2);
   if(h===5){
    poly(bronze,s*10,-24,s*17,-23,s*20,-32,s*21,-21,s*12,-17);
    line(s*12,-23,s*17,-22,ivory,2);line(s*18,-23,s*20,-30,gold,2);
   }
   if(!back){
    line(s*12,-18,face,-16,ink,3);line(s*13,-19,face,-17,rim,2);
    line(s*11,-10,face,-7,hi,2);
   }
  }
  if(h===2){
   poly(scarf,-3,-28,-10,-31,-17,-26,-16,-32,-9,-36,1,-34,5,-28);
   line(-14,-32,-7,-35,mix(scarf,ivory,.32),2);
   rect(-2,-31,5,5,gold)
  }
  if(!back)rect(face-1,-20,3,14,rim);
  gem(face,-21,3,light);
 }
 if(side&&!bare&&h===3){
  line(7,-17,13,-15,ink,2);rect(9,-14,4,3,light);dot(9,-14,ivory);
 }
 if(back){
  poly(shade,-11,-16,0,-20,11,-16,10,-7,0,-4,-11,-8);
  line(-9,-11,0,-7,hi);line(9,-11,0,-7,hi)
 }
 if(!bare){
  if(k===1)for(let s of sign)line(s*10,-21,s*14,-27,gold,2);
  if(k===2)line(-7,-23,0,-28,light,2);
  if(k===3)gem(-11,-16,2,light);
  if(k===4)for(let s of sign)line(11*s,-17,15*s,-11,light,2);
 }
 if(!bare&&h===0&&back){
  poly(base,-12,-16,0,-23,10,-16,9,-10,1,-7,-10,-9);
  line(-12,-15,-9,-10,hi,2);line(0,-20,3,-12,shade,2);
  line(-7,-12,-2,-10,hi);line(6,-11,10,-14,dark,2);
 }
 poly(scarf,-11,-7,0,-5,11,-7,9,-3,0,-1,-10,-3);
 line(-8,-6,0,-4,mix(scarf,ivory,.28));
 blit(heroes,col+36,row)
}
save('outfits',summit(heroes,80,80));

// Separate merchant with a turban, jewellery, ledger and an idle blink.
const merchant=atlas(240,80);
for(let f=0;f<3;f++){
 start(80,1,0,f===1?-1:0);
 for(let s of sign){
  oval(s*13,14,12,17,0x552043);
  oval(s*14,12,10,14,0xa3364f);
  line(s*21,8,s*23,19,0xe17142,2);
  plate(s*17-6,19,13,9,gold);plate(s*16-5,25,11,7,skin)
 }
 poly(0x134452,-11,0,10,0,14,29,-13,29);
 for(let s of sign){line(9*s,4,0,22,gold,2);line(7*s,4,0,17,0x49b595,2)}
 gem(0,21,4,0x80e9c2);
 oval(0,-5,15,15,0x904537);oval(-1,-7,14,13,0xe49a60);
 for(let s of sign){
  oval(s*15,-4,3,5,0xb96844);gem(s*16,0,2,gold);
  line(4*s,-10,11*s,-11,hide,2);
  if(f===2)line(3*s,-6,9*s,-6,ink,2);
  else {oval(s*6,-6,2,3,black);dot(s*6,-7,ivory)}
  poly(0xad795c,s*15,-2,s*13,8,s*8,15,0,19,0,6);
  line(11*s,4,0,16,0xe5bb90,3);
  poly(ivory,0,0,7*s,-1,12*s,4,7*s,6,0,3)
 }
 rect(-3,-5,6,6,0xbb5c40);rect(-2,-4,3,3,skin);
 oval(0,-20,18,11,0x104852);oval(-1,-22,16,9,0x258588);
 for(let j=0;j<3;j++){
  line(-16,-19-j*3,3,-13-j*4,j?0x67cbb0:gold,2);
  line(3,-13-j*4,15,-18-j*3,j?0x185161:gold,2);
 }
 poly(0xdb503f,6,-24,8,-35,16,-38,12,-28);line(5,-20,13,-36,gold);
 gem(3,-19,5,0xff8953);plate(-23,25,18,5,bronze);rect(-21,26,14,2,ivory);
 blit(merchant,f,0)
}
save('merchant',merchant);

// Thirteen enemy rows. Eight phase columns support flight, walking and bites.
const monsters=atlas(64*8,64*13);
const teal=0x65efda,blue=0x357598,purple=0x9851cc,pink=0xf49ede,moss=0x648838,lime=0xc4ef61,bone=0xf9dda4;
function eyes(x,y,d,c){
 for(const s of sign){const z=x+s*d;oval(z,y,3,3,ink);rect(z-1,y-1,3,3,c);dot(z,y-1,ivory)}
}
function fang(x,y,n){poly(bone,x-1,y,x+2,y,x,y+n);line(x,y,x,y+n-1,ivory)}
function horn(s,x,y,t){
 poly(bronze,s*x,y,s*(x+6),y-6,s*(x+8),y-12,s*(x+8),y-3,s*(x+4),y+3);
 line(s*x,y,s*(x+6),y-6,t,2);line(s*(x+6),y-6,s*(x+8),y-12,ivory)
}
for(let id=0;id<13;id++)for(let f=0;f<8;f++){
 const wave=Math.cos(f*Math.PI/4),phase=round(Math.sin(f*Math.PI/4)*4);
 const foot=[0,1,-1,0,1,-1,0,0][f];
 start(64);
 if([0,2,4,5,8,9].includes(id)){
  const w=id===5||id===8?11:7;
  const tone=({0:bone,2:0xb93440,4:0x238379,5:leather,8:iron,9:purple})[id];
  const metal=id===9?gold:id===8?teal:silver;
  for(let s of sign){
   let x=s*(w-1),y=13-(foot===s?4:0);
   plate(x-4,5,9,y-1,id===0?bone:hide);plate(x-5,y,11,7,id===0?iron:tone);
   rect(x-3,y+1,7,1,metal);rect(x-4,y+5,9,1,black);
  }
  poly(mix(tone,ink,.45),-w-3,-7,w+3,-6,w,2,w+2,9,0,12,-w-2,9,-w,3);
  for(let s of sign){
   line(s*w-2,-3,s*(w+5)-2,3+foot*s*2,ink,6);
   line(s*w-1,-3,s*(w+5)-1,3+foot*s*2,tone,4);
   plate(s*(w+5)-3,4+foot*s*2,8,7,id===5?skin:tone);
   plate(s*w-5,-9,11,9,tone);
   line(0,0,s*w,-6,metal,2);
  }
  plate(-w-1,5,2*w+2,5,leather);gem(0,7,2,metal);
  if(id===0||id===4){
   for(let j=0;j<3;j++)for(let s of sign)line(s*6,-3+j*3,0,-1+j*3,bone);
   oval(0,-12,10,9,bronze);oval(-1,-13,9,8,bone);
   plate(-6,-10,13,7,bone);for(let x=-3;x<=3;x+=3)rect(x,-7,1,3,hide);
   rect(-1,-11,2,2,ink);eyes(0,-13,4,id===4?teal:fire);
   if(id===4){
    poly(0x134456,-13,-5,-11,-19,0,-26,11,-19,13,-5,9,-12,7,-16,0,-18,-8,-15);
    for(let s of sign)line(0,-22,s*10,-16,tone,2);
    gem(0,-20,2,teal);line(-13,6,9,-1,leather,3);
    if(f!==7){
     for(let s of sign)line(17,4,13,4+s*15,gold,2);
     line(13,-11,13,19,bone)
    }
   }else{
    poly(iron,-11,-15,-9,-21,1,-24,9,-20,10,-16);
    line(-10,-16,9,-17,silver,2);gem(0,-18,2,fire);
    line(-16,9,-21,-8,leather,3);poly(silver,-25,-10,-20,-17,-15,-6,-20,-3);
    line(-25,-10,-20,-17,ice,2)
   }
  }else if(id===2||id===5){
   const skin2=id===2?0xc63747:0xd06837;
   for(let s of sign){
    poly(skin2,7*s,-16,19*s,-20,12*s,-10,7*s,-8);
    line(11*s,-15,17*s,-18,skin,1);
    horn(s,7,-15,id===2?gold:bone);
   }
   oval(0,-12,w+2,9,mix(skin2,ink,.4));oval(-1,-13,w+1,8,skin2);
   if(id===5){
    poly(0x983229,-11,-18,-8,-25,-5,-22,0,-30,3,-23,10,-26,11,-19,0,-16);
    for(let s of sign)line(s*6,-20,0,-24,fire,2);
    for(let s of sign)plate(s*13-6,-6,12,9,iron)
   }else plate(-10,-21,21,6,iron);
   eyes(0,-13,4,gold);
   line(-7,-8,6,-8,ink,2);fang(-5,-8,5);fang(5,-8,5);rect(-1,-12,2,3,skin);
   for(let s of sign)line(1*s,-15,7*s,-17,hide,2)
  }else if(id===8){
   plate(-12,-22,25,17,iron);plate(-9,-17,19,7,black);eyes(0,-14,5,teal);
   for(let s of sign){
    plate(s*15-7,-11,15,12,iron);plate(s*18-6,1,13,12,iron);
    line(s*14,-7,s*18,-5,teal);rect(s*18-4,7,9,2,black);
    poly(0x2d8774,5*s,-21,10*s,-29,11*s,-19);line(10*s,-28,8*s,-20,teal);
   }
   plate(-10,-6,21,15,iron);gem(0,1,6,teal)
  }else{
   poly(0x4f287c,-8,-4,8,-4,14,18,3,14,0,20,-7,14,-14,17);
   for(let s of sign){line(s*5,0,s*9,13,pink,2);horn(s,7,-14,pink)}
   oval(0,-12,11,10,black);eyes(0,-12,5,pink);
   poly(purple,-12,-12,-10,-20,0,-27,10,-20,12,-12,0,-17);
   gem(0,-19,4,pink);gem(0,1,3,gold);
   line(-16,16,-19,-13,bronze,3);gem(-18,-15,5,pink)
  }
 }else if(id===1||id===12){
  const moth=id===12;
  let lift=round(13*wave);
  for(let s of sign){
   if(moth){
    poly(blue,4*s,-5,17*s,-11-lift,29*s,-14-lift,25*s,1-lift,10*s,6,16*s,14,11*s,18,4*s,5);
    poly(teal,5*s,-5,18*s,-9-lift,26*s,-11-lift,21*s,-lift,10*s,4);
    line(6*s,1,25*s,-10-lift,ice,2);line(7*s,4,13*s,14,teal);
    gem(19*s,-4-lift,3,gold);line(2*s,-5,7*s,-14,ivory);rect(7*s,-15,2,2,gold)
   }else{
    poly(0x692146,s*4,2,s*15,-8-lift,s*29,-6-lift,s*26,6-lift,s*22,3-lift,s*17,8-lift/2,s*13,5,s*6,10);
    for(let j=0;j<3;j++)line(15*s,-8-lift,(12+j*7)*s,4+(j%2)*2-lift*j/2,0xb63b5d,2);
    line(4*s,1,15*s,-9-lift,pink,2);line(15*s,-9-lift,29*s,-6-lift,0xe76281,2);
    poly(purple,s*3,-4,s*10,-13,s*8,2);
   }
  }
  oval(0,4,7,moth?11:7,black);oval(0,0,8,6,moth?blue:0x533057);
  eyes(0,-1,4,moth?gold:fire);
  if(moth)gem(0,8,3,teal);else{fang(-3,4,4);fang(3,4,4)}
 }else if(id===3){
  for(let s of sign){
   poly(blue,s*7,-11,s*16,-4,s*21,10,s*13,4,s*10,13,s*6,5);
   line(s*12,-4,s*20,7,teal,2)
  }
  oval(0,-8,12,13,blue);oval(0,-9,10,11,teal);
  poly(teal,-10,-7,10,-6,8+phase,13,3,8,phase,18,-6,8,-10+phase,14);
  oval(0,-8,8,8,0x183958);eyes(0,-10,4,ice);oval(0,-4,2,3,ink);
  for(let s of sign)line(0,-19,s*8,-15,ivory,2);
  gem(0,4,3,ivory)
 }else if(id===6||id===7){
  const acid=id===6,base=acid?moss:blue,hi=acid?lime:teal;
  let y=4-Math.abs(foot)*2;
  for(let s of sign)oval(12*s,13,8,5,base);
  oval(0,y,16,14,mix(base,ink,.42));oval(-1,y-2,14,12,base);
  oval(-4,y-6,9,6,hi);oval(-7,y-8,4,2,ivory);
  if(acid){
   for(let s of sign){oval(s*10,y-4,5,6,moss);gem(10*s,y-5,2,fire)}
   oval(0,y+3,8,7,lime);oval(0,y+3,6,5,black);oval(0,y+5,4,2,moss);fang(4,y,4);fang(-4,y,4)
  }else{eyes(0,y,6,ivory);line(-4,y+6,3,y+6,ink,2);gem(8,y-7,2,ice)}
 }else if(id===10){
  for(let s of sign)for(let j=0;j<3;j++){
   let x=s*(6+5*j);
   line(4*s,0,x+phase,8,moss,4);line(x+phase,8,x+4*s,16-j*2,lime,2);
   rect(x+4*s,14-j*2,2,3,fire)
  }
  oval(0,-3,13,13,moss);oval(0,-4,10,10,0x59264d);
  oval(0,-4,7,7,pink);oval(0,-4,2,6,ink);rect(-4,-8,3,3,ivory);
  for(let s of sign)horn(s,5,-11,lime)
 }else{
  let gap=f===6?8:f===7?0:3;
  for(let s of sign){
   for(let j=0;j<3;j++){
    let y=4+j*5;
    line(8*s,3,19*s+phase,y,hide,4);line(19*s+phase,y,21*s+phase,y+5,leather,2)
   }
   let x=s*22;
   oval(x,0,7,8,0x993645);
   poly(0xc35841,x-6,-2,x-gap,-12,x,-6,x+gap,-12,x+6,-2);
   line(x-4,-3,x-gap,-11,skin,2)
  }
  oval(0,1,16,12,hide);oval(0,-3,15,10,bronze);
  oval(0,-8,14,8,moss);eyes(0,2,6,gold);
  for(let i=-2;i<=2;i++){let x=i*5,y=-14+Math.abs(i);line(x,y+3,x+phase/2,y-5+Math.abs(i),lime,2);dot(x+1,y-3,ivory)}
  gem(0,-9,4,teal)
 }
 blit(monsters,f,id)
}
save('creatures',summit(monsters,64,64));
