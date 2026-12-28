// Bake walkable ground for both maps in world coordinates. Run with Node + pngjs 7.
'use strict';
const fs=require('fs'),{PNG}=require('pngjs');
const dir='desktop/assets/';
const meadow=PNG.sync.read(fs.readFileSync('tools/art/meadow.png'));
const sub=(x,n)=>(x%n+n)%n;
const mix=(a,b,t)=>a+(b-a)*t;
const clamp=t=>Math.max(0,Math.min(1,t));
function curve(t){t=clamp(t);return t*t*(3-2*t)}
let seed=8411;
const random=()=>((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296);
const cells=Float32Array.from({length:65536},()=>random()-.5);
function noise(x,y){
 const i=Math.floor(x),j=Math.floor(y),u=curve(x-i),v=curve(y-j);
 const a=i&255,b=(i+1)&255,c=(j&255)*256,d=((j+1)&255)*256;
 return mix(mix(cells[c+a],cells[c+b],u),mix(cells[d+a],cells[d+b],u),v);
}
// Ease the sample phase between runs to break up repeating patches of flowers.
function repeat(x,y,len){
 const k=Math.floor(y/len);
 const s=curve((y/len-k)*6);
 return sub(Math.floor(x+155*(k+s)),len);
}
function surface(farm){
 const w=farm?1440:2734,h=farm?1040:w;
 const img=new PNG({width:w,height:h});
 const span=farm?2:8200/w;
 const {width:mw,height:mh,data}=meadow;
 for(let j=0;j<h;j++)for(let i=0;i<w;i++){
  const x=(i-w/2)*span,y=(j-h/2)*span,p=4*(i+w*j);
  const large=noise(x/380,y/380),lit=noise(x/147+5,y/174),soil=noise(x/51,y/46),tiny=noise(x/11,y/9),grain=random()-.5;
  const a=farm?0:curve(.5+(x+470*large+130*soil+36*tiny)/560);
  const b=farm?0:curve(.5+(y+490*noise(y/430+7,x/430)+117*soil-32*tiny)/560);
  const u=repeat(x*1.52+18*large,y*1.52,mw),v=sub(Math.floor(y*1.52+16*lit),mh);
  const src=4*(u+mw*v);
  const light=1+.22*lit+.25*large+.08*tiny;
  const luminance=(data[src]*.32+data[src+1]*.6+data[src+2]*.08);
  const basalt=clamp(.65+soil*.6+lit*.37+tiny*.55);
  const rock=22+basalt*23+Math.floor(tiny*3)*4+grain*8;
  const trail=farm?Math.min(Math.abs(x-135*Math.cos(y/720)),Math.abs(y-105*Math.sin(x/520)))/70:
   Math.abs(noise(x/780+16,y/780))/.033;
  const edge=trail+soil*.47+tiny*.34+grain*.14;
  const wear=(1-curve((edge-.34)/.72))*(.79+tiny*.27);
  const stone=24+Math.floor(noise(x/21,y/12)*5)*6+soil*23+grain*16;
  const marsh=curve((soil*.5+lit*.8+large-.17)*5);
  for(let c=0;c<3;c++){
   const woods=farm?data[src+c]*.87+[3,3,7][c]:data[src+c]*[.63,.88,1.18][c]+[2,2,14][c];
   const pool=(20+noise(x/26,y/5)*17)*[.68,1.46,1.52][c]+[4,14,26][c];
   const swamp=mix(luminance*[.45,.82,.85][c]+[1,6,14][c],pool,marsh);
   const ore=mix(rock,luminance,.32)*[1.48,.94,.79][c]+[5,0,9][c];
   const ruin=mix(rock,luminance,.28)*[.88,.75,1.19][c]+[4,3,10][c];
   const base=mix(mix(woods,swamp,a),mix(ore,ruin,a),b);
   const path=stone+[66,45,32][c]+b*[-12,-7,14][c];
   img.data[p+c]=Math.round(255*clamp(light*mix(base,path,wear)/255));
  }
  img.data[p+3]=255;
 }
 // Chips of broken paving in the trail, with a bright lip above each stone.
 for(let k=0;k<(farm?10000:49000);k++){
  const x=10+Math.floor(random()*(w-20)),y=10+Math.floor(random()*(h-20));
  const p=4*(x+y*w),d=img.data;
  if(d[p]<62||d[p]<d[p+1]+7)continue;
  const l=2+Math.floor(random()*6);
  for(let u=0;u<l;u++)for(let v=0;v<3;v++)for(let c=0;c<3;c++){
   const index=p+4*(u+v*w)+c;
   d[index]=Math.min(255,d[index]*[1.25,1.06,.68][v]);
  }
 }
 fs.writeFileSync(dir+(farm?'farm':'wild_ground')+'.png',PNG.sync.write(img));
}
surface(true);
surface(false);
