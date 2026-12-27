// BloodMoon II scenery, with the same one-pixel contours and upper left lighting as the cast.
// Invoked by bake_desktop.py after the ground layers are created.
'use strict';
const fs=require('fs'),{PNG}=require('pngjs'),{finish,blend}=require('./materials');
const dir='desktop/assets/';
const load=name=>PNG.sync.read(fs.readFileSync((process.argv[2]||dir)+'/'+name+'.png'));
let seed=5514;
const rand=n=>Math.floor(n*((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296));
const ink=0x141121,shade=0x302439,iron=0x64596e,high=0xa59396,wood=0x743937,oak=0xba6441,
      bronze=0x9b5636,gold=0xf5b253,sun=0xffefb4,ember=0xe55238,teal=0x7fffe2;
let page,ox,oy;
function start(w,h,source){page=source||new PNG({width:w,height:h});ox=oy=0}
function save(name){fs.writeFileSync(dir+name+'.png',PNG.sync.write(page))}
function pixel(x,y,c,opacity=1){
 x=Math.round(x+ox);y=Math.round(y+oy);
 if(x<0||y<0||x>=page.width||y>=page.height)return;
 const i=4*(x+y*page.width),d=page.data;
 const alpha=opacity+(1-opacity)*d[i+3]/255;
 if(opacity<1)c=blend(d.readUIntBE(i,3),c,opacity/alpha);
 d.writeUIntBE(c,i,3);d[i+3]=Math.round(255*alpha);
}
function box(x,y,w,h,c,a){for(let j=0;j<h;j++)for(let i=0;i<w;i++)pixel(x+i,y+j,c,a)}
function line(x,y,u,v,c,r=1,a){
 const n=Math.max(Math.abs(x-u),Math.abs(y-v),1);
 for(let i=0;i<=n;i++)box(x+(u-x)*i/n,y+(v-y)*i/n,r,r,c,a);
}
function oval(x,y,w,h,c,a){
 for(let j=-h;j<=h;j++){
  const half=Math.floor(w*Math.sqrt(1-j*j/(h*h)));
  box(x-half,y+j,2*half+1,1,c,a);
 }
}
function poly(points,c,a){
 for(let y=Math.min(...points.map(p=>p[1]));y<=Math.max(...points.map(p=>p[1]));y++){
  const xs=[];
  points.forEach(([x1,y1],i)=>{
   const [x2,y2]=points[(i+1)%points.length];
   if((y1>y)!=(y2>y))xs.push(Math.round(x1+(x2-x1)*(y-y1)/(y2-y1)));
  });
  xs.sort((a,b)=>a-b);
  for(let i=0;i<xs.length;i+=2)box(xs[i],y,xs[i+1]-xs[i]+1,1,c,a);
 }
}
function rim(x,y,w,h,c,light){
 box(x-1,y-1,w+2,h+2,ink);box(x,y,w,h,c);box(x,y,w,2,light);
 box(x,y,2,h-1,blend(c,light,.55));box(x,y+h-2,w,2,ink,.5);box(x+w-2,y+2,2,h-2,ink,.45);
}
function gem(x,y,w,h,c){
 for(let i=2;i>=0;i--)poly([[x-w-i,y],[x,y-h-i],[x+w+i,y],[x,y+h+i]],i===2?ink:i?gold:c);
 poly([[x,y-h],[x-w,y],[x,y+h]],sun,.5);
 poly([[x+w,y],[x-w,y],[x,y+h]],ink,.4);box(x-1,y-2,2,2,sun);
}
function glow(x,y,r,c,a){
 for(let j=-r;j<=r;j++)for(let i=-r;i<=r;i++){
  const d=1-(i*i+j*j)/(r*r);
  if(d>0)pixel(x+i,y+j,c,d*d*a);
 }
}
function rock(x,y,w,h,c){
 const edge=x+Math.round(w*.55),top=y-h;
 poly([[x,y],[x+2,top+9],[x+9,top],[x+w-7,top],[x+w,top+11],[x+w,y]],ink);
 const face=[[x+2,y-2],[x+4,top+10],[x+10,top+2],[x+w-9,top+2],[x+w-2,top+12],[x+w-2,y-2]];
 poly(face,c);
 poly([face[1],face[2],face[3],[edge,top+9]],blend(c,high,.65));
 poly([face[3],face[4],face[5],[edge-3,y-2],[edge,top+9]],blend(c,ink,.42));
 line(x+6,top+8,x+10,top+3,high,2);line(edge-1,top+10,edge-4,y-5,shade);
 for(let j=0;j<12;j++)box(x+4+rand(w-10),top+10+rand(h-13),rand(3)+1,rand(2)+1,j%2?ink:high,.27);
}
function shrine(){
 start(240,240);ox=120;oy=120;
 oval(0,42,99,10,ink,.44);
 for(let s of [-1,1]){
  rock(s*57-35,25,70,72,iron);rock(s*80-26,32,49,39,0x514258);
  rock(s*45-25,35,50,37,iron);
 }
 oval(0,-13,51,52,ink);box(-49,-14,99,49,ink);
 glow(0,25,43,teal,.16);
 for(let i=0;i<4;i++)rim(-38-i*3,25+i*5,76+i*6,5,0x4d4358,0x786577);
 for(let s of [-1,1])for(let i=0;i<3;i++)rim(s*49-9,12-i*17,19,16,iron,high);
 for(let j=0;j<=8;j++){
  const angle=Math.PI*j/8;
  const pt=(a,r)=>[Math.round(r*Math.cos(a)),Math.round(-18-r*Math.sin(a))];
  for(let t=0;t<3;t++){
   const h=.196-t*.016,r=61-t*2,R=39+t;
   poly([pt(angle-h,R),pt(angle-h,r),pt(angle+h,r),pt(angle+h,R)],[ink,high,j%2?iron:0x736479][t]);
  }
 }
 gem(0,-68,7,10,teal);
 for(let s of [-1,1]){
  const x=s*65;
  rim(x-3,0,7,23,wood,oak);rim(x-10,-2,21,6,bronze,gold);
  glow(x,-8,45,0xff7834,.6);
  for(const k of [0,1,2])oval(x,-9,7-k*2,15-3*k,[ember,gold,sun][k]);
  for(let i=0;i<11;i++)box(x+rand(20)-10,-rand(16)-22,2,2,gold,.7);
 }
 save('gate');
}
function props(){
 start(768,768);
 for(let v=0;v<6;v++)for(let k=0;k<6;k++){
  ox=k*128+64;oy=v*128+104;
  oval(0,1,39,10,ink,.45);
  if(k===0||k===1){
   const palette=k===1?[0x132331,0x1d4141,0x286053,0x448453,0x9cae55]:
    v%2?[0x12232d,0x19383b,0x28514b,0x39785c,0x71a36c]:[0x111d2a,0x183039,0x234758,0x376572,0x60948c];
   for(let s of [-1,1]){
    line(-5,-35,s*14,-2,ink,7);line(-3,-34,s*14,-2,wood,5);
   }
   rim(-6,-62,13,64,wood,oak);
   if(k===0){
    for(let n=0;n<5;n++){
     const y=-15-n*14-v,r=40-n*7+rand(4);
     for(let i=0;i<2;i++)poly([[0,y-27-i*2],[r-i*3,y],[0,y+3],[-r+i*3,y]],palette[i]);
     for(let j=0;j<3;j++)for(let x=-r+j*6;x<r-j*6;x+=3){
      const h=y-Math.round(13*(1-Math.abs(x)/r))-j*6+rand(5),u=x+Math.sign(x)*4;
      line(x,h,u,h+8,palette[1],3);line(x,h,u,h+5,palette[x<0?3:2],2);
      if(rand(4)===1)line(x,h,u,h+2,palette[4]);
     }
    }
   }else{
    for(let j=0;j<10;j++){
     const x=rand(61)-30,y=-63+rand(27)-v;
     line(0,-36,x,y,wood,4);
     oval(x,y,17,14,palette[0]);oval(x,y-2,16,13,palette[2]);oval(x-3,y-5,11,9,palette[3]);
     for(let i=0;i<9;i++){
      const u=x+rand(30)-15,len=rand(25)+10;
      line(u,y,u-2,y+len,palette[1],3);line(u,y,u-2,y+len-4,palette[2],2);
      for(let f=0;f<len;f+=4)line(u-2,y+f+1,u,y+f,palette[3]);
      box(u,y-7-rand(6),3,2,palette[4]);
     }
    }
   }
  }else if(k===2||k===4){
   rock(-21,-9,47,39+v,iron);rock(-46,1,47,30+rand(8),0x55495e);rock(-2,1,47,25+rand(8),iron);
   if(k===2)for(let [x,y] of [[-26,-19],[-5,-38],[17,-20],[23,-12]]){
    const t=x+rand(9)-4;
    poly([[x-6,y],[t-3,y-17],[t+4,y-25],[x+6,y-2]],bronze);
    poly([[x-4,y-2],[t-3,y-17],[t+4,y-25],[x+2,y-5]],gold);
    line(t-3,y-17,t+3,y-23,sun,2);glow(x,y-10,15,gold,.2);
   }
  }else if(k===3){
   rim(-19,-72,39,66,iron,high);
   for(let i=-1;i<=1;i++)rim(i*12-4,-67,9,55,0x51445c,iron);
   for(let j=0;j<2;j++){rim(-27+j*3,-8-j*7,55-j*6,8,iron,high);rim(-25,-75+j*6,51,6,iron,high)}
   gem(0,-43,7,13,0xb780ff);glow(0,-43,24,0xdc9aff,.3);
   for(let i=0;i<15;i++)line(-23+rand(18),-74,-25+rand(19),-64+rand(23),0x38594b,2);
  }else{
   for(let s of [-1,1]){line(-3,-50,21*s,-4,ink,7);line(-2,-50,21*s,-4,oak,4)}
   for(let [r,c] of [[27,ink],[25,wood],[22,gold],[20,0xa23839],[15,0xeab579],[10,0x962939],[5,sun]])oval(0,-48,r,r,c);
   for(let j=0;j<5;j++)line(-19,-60+6*j,19,-60+6*j,ink,1,.28);
   for(let i=0;i<=v%3;i++){
    const x=rand(18)-8,y=-53+rand(12);
    line(x,y,x+20,y-14,ink,3);line(x,y,x+20,y-14,oak);line(x+16,y-12,x+24,y-17,teal,2);
   }
  }
 }
 finish(page,128,128,.7);save('props');
}
function chests(){
 start(480,96);
 for(let f=0;f<5;f++){
  ox=f*96+48;oy=0;
  oval(0,73,34,6,ink,.47);
  rim(-30,47,61,24,wood,oak);
  const y=38-5*f;
  rim(-29,y,59,20,bronze,gold);
  for(let j=0;j<3;j++)rim(-26,y+3+j*5,53,5,0x99462b,oak);
  rim(-32,y+16,65,5,bronze,gold);
  if(f){
   rim(-27,y+20,55,53-y-19,shade,gold);
   for(let i=0;i<16;i++){
    const x=(i*37)%47-23;
    oval(x,52-rand(f*3),4,2,gold);box(x,50,3,1,sun);
   }
   glow(0,47,38,gold,.15*f);
  }
  for(let i=0;i<3;i++)rim(-29,55+6*i,59,6,wood,oak);
  for(let s of [-1,1]){
   const x=s*24;
   rim(x-4,y+1,9,19,bronze,gold);rim(x-4,54,9,20,bronze,gold);
   for(let p of [y+5,y+14,58,68]){box(x-1,p,3,3,shade);box(x-1,p,2,2,sun)}
  }
  rim(-8,y+13,17,14,bronze,gold);gem(0,y+20,4,4,teal);
  if(f===0)box(-1,57,3,6,ink);
 }
 finish(page,96,96,.55);save('chests');
}
function events(){
 start(640,128);
 for(let k=0;k<5;k++){
  ox=64+k*128;oy=64;
  oval(0,22,32,8,ink,.45);
  if(k===0||k===4){
   rim(-18,-24,36,47,wood,bronze);rim(-14,-22,27,42,k?0x66409b:0xab3243,gold);
   for(const y of [-23,16])rim(-21,y,42,6,bronze,gold);
   gem(0,-5,5,9,k?teal:ember);box(-2,8,5,5,sun);
  }else if(k===1){
   rim(-15,-29,30,49,iron,high);rim(-20,17,40,9,shade,high);
   box(-3,-21,6,32,ink);box(-10,-13,20,6,ink);gem(0,-10,3,4,0xa085fc);
  }else{
   const c=k===2?teal:0xab82ff;
   glow(0,0,59,c,.47);
   if(k===2)gem(0,-4,15,24,c);
   else{
    for(const r of [33,21,13]){
     oval(0,0,r,r,c);oval(0,0,r-3,r-3,shade);
    }
    for(let i=0;i<8;i++)gem(Math.cos(i*Math.PI/4)*32,Math.sin(i*Math.PI/4)*32,3,4,c);
   }
  }
 }
 finish(page,128);save('events');
}
function ramparts(){
 // Interlocking stonework with copper cuffs at the four corners.
 for(let s of [-1,1]){
  const x=s*366;
  box(x-26,-243,53,490,shade);
  for(let i=0;i<16;i++){
   const y=-244+i*30;
   rock(x-27,y+32,55,34,blend(iron,shade,.24+rand(5)*.064));
   line(x-18,y+21,x-13,y+16,high,1,.46);
  }
  for(const y of [-218,-126,-49,48,140,214]){
   rim(x-21,y-20,43,41,0x44384e,iron);
   for(const v of [-1,1])rim(x-24,y+v*16-3,49,7,0x65404b,0xb17a52);
   gem(x,y,5,8,0xb47680);
  }
  // Ore seams at the side of the vault.
  const u=s*288;
  rock(u-42,174,48,37,iron);rock(u-16,175,59,48,iron);
  for(const [dx,y] of [[-25,154],[0,143],[18,151]]){
   const a=u+dx;
   poly([[a-7,y+6],[a-4,y-13],[a+6,y-23],[a+4,y-3]],bronze);
   poly([[a-5,y+5],[a-3,y-12],[a+6,y-23],[a,y-4]],gold);
   line(a-3,y-12,a+5,y-21,sun,2);glow(a,y-8,20,gold,.17);
  }
 }
 box(-388,205,777,42,shade);
 for(let j=0;j<2;j++)for(let i=0;i<17;i++){
  const x=-391+47*i-j*21,y=226+j*21;
  rock(x,y,48,25,blend(iron,shade,.23+rand(6)*.06));
 }
 for(let x=-354;x<=354;x+=118){
  rim(x-16,204,33,36,shade,iron);
  rim(x-18,201,37,7,iron,high);
  gem(x,220,4,7,0xb47680);
 }
}
// Share the exterior arch and torch lighting. Only the keystone changes by destination.
function entrance(x,y,accent){
 const gate=PNG.sync.read(fs.readFileSync(dir+'gate.png'));
 for(let j=0;j<gate.height;j++)for(let i=0;i<gate.width;i++){
  const p=(j*gate.width+i)*4;
  if(gate.data[p+3])pixel(x+i-120,y+j-120,gate.data.readUIntBE(p,3),gate.data[p+3]/255);
 }
 if(accent!==teal)gem(x,y-68,7,10,accent);
}
function backdrop(){
 start(0,0,load('cave'));
 // The centre of the rug is the player spawn. Keep the centre calm behind the health bars.
 for(let y=111;y<551;y+=40)for(let x=112;x<789;x+=48){
  const u=x+rand(31),v=y+rand(27);
  box(x+1,y+1,46,2,high,.11);box(x+1,y+2,2,36,high,.11);
  box(x+3,y+37,43,2,ink,.18);
  if(rand(4)===1){
   line(u,v,u+5,v+3,ink,1,.47);line(u+5,v+3,u+10,v,ink,1,.4);
   line(u+2,v+2,u+5,v+4,high,1,.36);
  }
  for(let i=0;i<8;i++)box(x+rand(41)+2,y+rand(35)+2,rand(3)+1,2,i%2?high:ink,.13);
 }
 ox=450;oy=350;
 for(let s of [-1,1]){
  for(let p=0;p<3;p++){
   const c=[0xc48749,0x522733,0xb85e3d][p];
   box(s*131-86,s*(41-p*3),173,2,c);
   box(s*(47-p*3),-242,2,201,c);
  }
  for(let i=-12;i<=12;i++){
   const x=i*15;
   if(s>0||Math.abs(x)>46){
    line(x-4,s*33,x,s*29,0xd18c52,1,.65);line(x,s*29,x+4,s*33,0xd18c52,1,.65);
   }
   if(i< -3)box(s*38,i*15,3,3,0xe68c47,.6);
  }
  entrance(s*255,0,s<0?teal:gold);
  for(let y of [-169,145]){
   const x=s*132;
   rim(x-9,y+4,19,6,bronze,gold);rim(x-4,y+11,9,11,wood,oak);
   gem(x,y+21,3,3,ember);
  }
 }
 for(let r of [34,30,20]){
  oval(0,0,r,r,0xd59658,.6);oval(0,0,r-2,r-2,0x672437);
 }
 for(let k=0;k<8;k++){
  const a=k*Math.PI/4;
  const pt=(d,r)=>[Math.round(r*Math.cos(a+d)),Math.round(r*Math.sin(a+d))];
  poly([pt(0,28),pt(-.46,10),[0,0],pt(.46,10)],k%2?0xa35042:0xc57949);
 }
 gem(0,0,6,10,ember);
 rim(-71,-127,143,25,wood,oak);
 for(let x=-62;x<70;x+=16)rim(x-7,-124,15,21,wood,0x995137);
 rim(-74,-129,149,7,bronze,gold);box(-70,-106,140,2,bronze);
 for(let x of [-65,-34,0,34,65])gem(x,-113,3,4,teal);
 ramparts();
 save('cave');
}
function ground(){
 start(0,0,load("farm"));
 // Irregular islands of vegetation and gravel, subtler than pickups or active skills.
 const n=1250;
 for(let j=0;j<n;j++){
  const x=rand(page.width-120)+60,y=rand(page.height-120)+60;
  const tint=0x899957;
  for(let k=0;k<11;k++){
   const u=x+rand(43)-20,v=y+rand(28)-14;
   const h=1+rand(6);
   box(u-1,v,2+h,1,ink,.25);
   if(j%3===0){
    box(u,v-h,2,h,tint,.45);line(u+1,v,u+h,v-h,tint,1,.5);
    if(k%3===0)box(u,v-h-1,2,2,j%2?gold:0xe9aeca,.62);
   }else{
    box(u,v-1,h+1,2,tint,.22);box(u,v-1,h,1,tint,.33);
   }
  }
 }
 entrance(1440,1890,teal);
 save("farm");
}
function sky(){
 start(0,0,load('title'));
 for(let i=0;i<175;i++){
  const x=100+rand(600),y=rand(110);
  if(x>440&&x<628&&y>34)continue;
  pixel(x,y,sun,.18+rand(35)/100);
 }
 for(let i=0;i<70;i++){
  const x=270+rand(440),y=268+rand(130);
  box(x,y,1+rand(2),2,ember,.6);glow(x,y,4,gold,.12);
 }
 save('title');
}
shrine();props();events();chests();backdrop();ground();sky();
