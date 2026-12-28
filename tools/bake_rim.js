// Original two-pixel terrain decorations. Run from the repository root with Node and pngjs 7.
'use strict';
const fs=require('fs');
const {PNG}=require('pngjs');
const side=80, sheet=new PNG({width:16*side,height:5*side});
let seed=17082, row, col;
const rnd=n=>Math.floor(((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296)*n);
const ink=0x171421;
function dot(x,y,c,a=255) {
  x=40+Math.round(x);y=40+Math.round(y);
  if(x<0||x>=side||y<0||y>=side)return;
  let i=4*((row*side+y)*sheet.width+col*side+x);
  sheet.data[i]=c>>16;sheet.data[i+1]=c>>8;sheet.data[i+2]=c;sheet.data[i+3]=a;
}
function box(x,y,w,h,c){for(let j=0;j<h;j++)for(let i=0;i<w;i++)dot(x+i,y+j,c)}
function line(x,y,u,v,c,w=1){
  const n=Math.max(Math.abs(x-u),Math.abs(y-v),1);
  for(let i=0;i<=n;i++)box(x+(u-x)*i/n,y+(v-y)*i/n,w,w,c);
}
function poly(c,...p){
  let y0=40,y1=-40;
  for(let i=1;i<p.length;i+=2){y0=Math.min(y0,p[i]);y1=Math.max(y1,p[i])}
  for(let y=y0;y<y1;y++){
    const hits=[];
    for(let i=0;i<p.length;i+=2){
      const j=(i+2)%p.length;
      if((p[i+1]>y)!==(p[j+1]>y))hits.push(Math.round(p[i]+(p[j]-p[i])*(y-p[i+1])/(p[j+1]-p[i+1])));
    }
    hits.sort((a,b)=>a-b);
    for(let k=0;k<hits.length;k+=2)line(hits[k],y,hits[k+1],y,c);
  }
}
function shadow(x,y,w,h){
  for(let u=-w;u<=w;u++)for(let v=-h;v<=h;v++)
    if(u*u/(w*w)+v*v/(h*h)<1)dot(x+u,y+v,0x0b0714,116);
}
const rocks=[
 [0x232033,0x393348,0x5a5367,0x847886],
 [0x1c202e,0x313344,0x4e5060,0x777481],
 [0x141629,0x252840,0x3f435c,0x6a7288],
 [0x241928,0x3b2834,0x59404a,0x86616a],
 [0x241c32,0x40344b,0x60546a,0x938597]];
const herbs=[
 [0x384128,0x637039,0x929e56],[0x273b28,0x48652e,0x91a741],
 [0x203739,0x35625b,0x6ca381],[0x673e2f,0x9e5e30,0xd79942],
 [0x333328,0x626137,0x918449]];
function tuft(x,y,h){
  const [a,b,c]=herbs[row];
  for(let i=-2;i<=2;i++){
    let yy=y-rnd(h)+1-h*.4,xx=x+i*2;
    line(x+i,y,xx,yy,a,2);
    line(x+i,y-1,xx,yy,b);
    dot(xx,yy-1,c);
  }
}
function vine(x,y,n){
  const [a,b,c]=herbs[row];
  for(let j=0;j<n;j++){
    if(rnd(4)===0)x+=rnd(3)-1;
    dot(x+1,y+j,ink);dot(x,y+j,a);
    if(rnd(3)===0){let s=rnd(2)?1:-1;dot(x+s,y+j,c);dot(x+s,y+j+1,b)}
  }
}
function root(x,y,n,s){
  for(let j=0;j<n;j++){
    if(j%5===0)s=-s;
    if(rnd(2))x+=s;
    let w=Math.max(1,Math.floor(4-j*4/n));
    box(x-1,y+j,w+2,1,ink);box(x,y+j,w,1,0x54362a);dot(x,y+j,0x875035);
    if(j===8)line(x,y+j,x+6*s,y+j+7,0x57332b);
  }
}
function boulder(x,y,w,h,growth){
  let [shade,dark,face,light]=rocks[row];
  let b=Math.round(w*(.28+rnd(20)/100)), l=x-w,r=x+w,t=y-h;
  let m=x-b+Math.floor(w*rnd(45)/100),z=y+Math.round(h*.46);
  shadow(x+1,z,w+2,Math.max(2,b));
  poly(ink,l-1,y,l+b-1,t+2,x+2,t-1,r-2,t+1,r+1,y,r,z,m,z+3,l+1,z);
  poly(shade,l,y,l+b,t+3,r-3,t+2,r,y,r-1,z,m,z+2,l+2,z);
  poly(dark,l,y,l+b,t+2,m+3,y-2,m,z+1,l+2,z-1);
  poly(face,l,y,l+b,t+2,x+2,t,r-3,t+2,r,y-1,m,y+2);
  line(l+1,y-1,l+b,t+2,light);
  line(l+b,t+2,x+2,t,light);
  if(w>7){
    line(m,y+2,r-2,y-1,light);
    line(x+b,y+1,x+b+2,z-1,ink);
    line(l+b,y-3,l+b+3,y-4,dark);
    line(r-3,t+2,x+1,t+4,dark);
  }
  if(!growth)return;
  const [a,k,c]=herbs[row];
  let left=x-w+rnd(4),right=x+w-3-rnd(4);
  for(let i=left;i<=right;i++){
    let d=Math.round((1-Math.abs(x-i)/w)*h*.72)+rnd(3);
    let base=y+1+rnd(3)-Math.floor(Math.abs(x-i)*.15);
    box(i,base-d,1,d+2,a);
    box(i,base-d-1,1,d,k);
    if(rnd(3))dot(i,base-d-1,c);
    if(rnd(4)===0)dot(i,base-d+2,a);
    if(rnd(9)===0)vine(i,base+1,3+rnd(10));
  }
  if(rnd(2))tuft(m,t+2,4);
}
function crystal(x,y,h,s){
  const w=Math.ceil(h*.23),u=x+s;
  poly(ink,x-w,y,x-w-1,y-h+5,u,y-h-2,x+w,y-h+5,x+w+1,y);
  poly(0x513475,x-w+1,y,x-w,y-h+6,u,y-h,x+w-1,y-h+6,x+w,y-1);
  poly(0x9e69c6,x-w+1,y-2,x-w,y-h+6,u,y-h,x+1,y-h+7,x,y-1);
  line(x-w+1,y-h+6,u,y-h,0xffcbf7);line(x-w+1,y-h+7,x-w+2,y-4,0xdc97e9);
}
function masonry(x,y,w,h){
  box(x-1,y-1,w+2,h+2,ink);box(x,y,w,h,0x4c4054);box(x,y,w,2,0x907983);
  box(x+w-4,y+2,4,h-2,0x312c40);box(x,y+2,1,h-3,0x706171);
  for(let j=0;j<w/3;j++)dot(x+rnd(w-2),y+rnd(h),0x665364);
}
function feature(n){
  if(row<2){
    boulder(-1,0,9+rnd(7),6+rnd(6),true);
    if(n%2===0)root(-5,2,16+rnd(9),1);
    else for(let j=0;j<4;j++)vine(rnd(12)-6,0,7+rnd(13));
    tuft(8,3,5);
  }else if(row===2){
    shadow(0,0,14,4);
    crystal(-3,0,15+rnd(12),-2);crystal(5,1,10+rnd(9),2);crystal(-8,2,7,-2);
    boulder(1,3,4,4,false);
  }else if(row===3){
    shadow(0,0,12,4);
    for(const s of [-1,1])line(0,-7,s*9,1,ink,3);
    poly(ink,-6,1,-3,-18,0,-13,4,-21,5,1);
    line(-3,-13,-2,-1,0x543338,2);line(3,-15,2,-5,0x924431);
    line(2,-7,7,-15,ink,2);tuft(-6,2,4);
  }else{
    shadow(1,1,14,4);
    if(n%2===0){
      masonry(-9,-5,18,6);masonry(-7,-27,14,22);masonry(-9,-31,18,5);
      poly(0x261724,-5,-16,-1,-22,3,-16,-1,-10);
      poly(0xe7b56b,-4,-16,-1,-20,2,-16,-1,-12);
      if(n===4){
        line(7,-26,24,-27,0xa3794a,2);
        poly(0x742f43,11,-25,22,-25,22,-8,17,-12,11,-8);
        line(12,-24,12,-11,0xdf995e);line(21,-24,21,-11,0xdf995e);
        poly(0xe2a451,14,-19,17,-22,19,-19,17,-15);
      }
    }else{
      masonry(-16,-5,13,6);masonry(-2,-5,16,6);masonry(-11,-12,14,6);
      vine(-8,-12,9);tuft(8,-6,3);
    }
    boulder(-7,1,5,4,true);
  }
}
for(row=0;row<5;row++)for(col=0;col<16;col++){
  if(col<4){
    boulder(0,0,15+rnd(8),9+rnd(10),row<2||row===4);
    if(row<2){
      root(rnd(14)-7,1,15+rnd(12),1);
      vine(9,2,7+rnd(10));
    }
    boulder(-14,6,6+rnd(5),6,row<2);
  }else if(col<8)feature(col);
  else if(col<12){
    boulder(0,0,5+rnd(6),5+rnd(4),row<2&&col%2===0);
    boulder(8,3,3,2,false);
  }else{
    for(let j=0;j<4;j++)boulder(rnd(19)-9,rnd(10)-5,1+rnd(3),2,false);
    if(col%2)tuft(5,2,3);
  }
}
fs.writeFileSync('desktop/assets/rim.png',PNG.sync.write(sheet));
