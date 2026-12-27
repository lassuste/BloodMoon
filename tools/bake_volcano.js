// Original two-pixel basalt terraces. Run from repository root with Node and pngjs 7.
// Colour and flow are separate so scrolling never moves the cliffs or the stream beds.
'use strict';
const fs=require('fs');
const {PNG}=require('pngjs');
const width=1152, height=768, step=64, rows=height/step, branches=7;
const basalt=new PNG({width,height}), lava=new PNG({width,height});
const stone=basalt.data, flow=lava.data;
const mod=(n,m)=>(n%m+m)%m;
const clamp=n=>Math.min(255,Math.max(0,Math.round(n)));
let seed;
const rand=()=>((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296);
const pick=n=>Math.floor(rand()*n);
const offset=(x,y)=>4*(mod(Math.round(x),width)+Math.round(y)*width);
const jitter=()=>pick(3)-1;
function rock(x,y,tone,light=0){
 const k=offset(x,y);
 if(k<0||k>=stone.length)return;
 stone[k]=clamp(tone*1.11+light);
 stone[k+1]=clamp(tone*.79+light*.57);
 stone[k+2]=clamp(tone+13+light*.61);
 stone[k+3]=255;
 flow[k]=flow[k+1]=flow[k+2]=0;
 flow[k+3]=255;
}
// R = heat, G = downstream distance in pixels, B = shelf, fall or impact pool.
function melt(x,y,heat,distance,material){
 const k=offset(x,y);
 if(k<0||k>=flow.length||flow[k]>heat)return;
 flow[k]=clamp(heat);
 flow[k+1]=mod(Math.round(distance),256);
 flow[k+2]=material;
}
function column(cx,cy,r,h,value){
 const ry=Math.max(2,Math.round(r*(.37+.20*rand())));
 const split=Math.round((rand()-.5)*r*.58);
 const offsetY=jitter();
 for(let i=-r;i<=r;i++){
  const bevel=Math.max(0,Math.abs(i-split*.3)/r-.43);
  const lip=cy+Math.round(ry*(1-bevel*1.04)+offsetY*i/r+rand()*.65);
  const top=cy-Math.round(ry*(1-bevel)+rand()*.6);
  const face=Math.abs(i)>r*.8?-9:i<split?5:-3;
  const vein=pick(6)-3;
  for(let y=lip+1;y<=cy+h;y++){
   const t=(y-lip)/h;
   const crack=i===split||i===r||i===-r;
   const tint=value*.51+face+vein-Math.floor(t*5)*3;
   rock(cx+i,y,crack?13:Math.max(12,tint),y===lip+1?6:0);
  }
  for(let y=top;y<=lip;y++){
   const rim=y===lip?14+pick(10):y===top?-11:0;
   rock(cx+i,y,value+pick(5)-2,rim);
  }
 }
 // Pitted, occasionally chipped rims and fine strata.
 for(let k=0;k<r;k++){
  const x=cx+pick(r*1.6)-Math.floor(.8*r),y=cy+pick(ry)-Math.floor(ry/2);
  const v=value+pick(17)-12;
  for(let i=0;i<1+pick(3);i++)rock(x+i,y,v);
 }
 for(let k=0;k<r/5;k++){
  const x=cx+pick(2*r-4)-r+1,y=cy+ry+pick(Math.max(1,h-ry-4));
  for(let i=0;i<1+pick(4);i++)rock(x+i,y,value*.54+7);
  rock(x,y+1,value*.37);
 }
}
function shelf(row,x){
 const t=2*Math.PI*x/width,r=2*Math.PI*row/rows;
 return step*row+Math.round(15*Math.sin(3*t+r*2)+7*Math.sin(7*t-3*r)+3*Math.sin(18*t+r)+9*Math.sin(r+1.3));
}
function lips(row){
 seed=872154+mod(row,rows)*20617;
 return Array.from({length:branches},(_,b)=>{
  const x=Math.floor(width*(b+.5+.14*(row%2?1:-1))/branches)+pick(84)-42;
  const radius=3+pick(6)+(pick(6)===0?5:0);
  return {x,y:shelf(row,x)+9,w:radius};
 });
}
function stream(a,b,row,via){
 const dx=b.x-a.x,n=Math.max(1,Math.abs(dx),Math.abs(b.y-a.y)),bend=jitter()*9;
 let drift=0;
 for(let j=0;j<=n;j++){
  const t=j/n,x=Math.round(a.x+dx*t);
  drift=drift*.86+jitter();
  const y=Math.round(a.y+(b.y-a.y)*t+Math.sin(Math.PI*t)*(drift+bend+.5*(shelf(row,x)-row*step)));
  const w=Math.max(1,Math.round((a.w*(1-t)+b.w*t)*.46+Math.sin(j*.13)+rand()));
  for(let i=-w-1;i<=w+1;i++){
   const heat=198-62*Math.pow(Math.abs(i)/w,2)+pick(30);
   if(Math.abs(dx)<n)melt(x+i,y,heat,via+j,43);
   else melt(x,y+i,heat,via+j,43);
  }
 }
}
function cascade(a,b){
 const width=a.w, fall=b.y-a.y;
 for(let i=-width;i<=width;i++){
  const streak=pick(49)-20;
  for(let j=0;j<fall;j++){
   const taper=Math.sin(j*Math.PI/fall)*width*.21;
   const d=(Math.abs(i)+taper)/width;
   if(d>1.08)continue;
   melt(a.x+i,a.y+j,223+streak-81*d*d+pick(10),j+pick(2),150);
  }
 }
 const radius=width+6+pick(14);
 for(let i=-radius;i<=radius;i++){
  const half=Math.floor(.36*Math.sqrt(radius*radius-i*i)+rand()*2);
  for(let j=-half;j<=half;j++){
   const dist=Math.sqrt(i*i+j*j*6);
   melt(b.x+i,b.y+j,238-90*dist/radius+pick(24),dist,244);
  }
 }
}
// Extra rows on each end provide the identical overlap across the vertical seam.
for(let row=-2;row<=rows+1;row++){
 const sources=lips(row-1),outlets=lips(row);
 seed=mod(row,rows)*7331+239012;
 for(let band=0;band<3;band++){
  for(let x=0;x<width;){
   const r=band===2?7+pick(13):12+pick(14);
   const y=shelf(row,x)+(band-1)*15+pick(13)-6;
   column(x,y,r,92,band===0?34+pick(17):47+pick(26));
   x+=Math.round(r*1.35);
  }
 }
 const pools=sources.map(a=>({x:a.x,y:shelf(row,a.x)-9,w:a.w+3}));
 for(let i=0;i<branches;i++){
  stream(pools[i],outlets[i],row,0);
  if(pick(5)<2){
   const other={...outlets[(i+1)%branches]};
   if(i===branches-1)other.x+=width;
   stream(pools[i],other,row,24);
  }
 }
 for(let i=0;i<branches;i++)cascade(sources[i],pools[i]);
 // Broken spires sit in front of the channels, with smaller scree around them.
 for(let i=0;i<42;i++){
  const x=pick(width),y=shelf(row,x)+pick(34)-12;
  if(outlets.concat(pools).some(a=>Math.abs(a.x-x)<a.w+14))continue;
  const r=4+pick(11),h=r+pick(20);
  column(x,y-h,r,h,40+pick(29));
  for(let k=0;k<3;k++)column(x+pick(28)-14,y+pick(6)-5,3+pick(4),6,44+pick(24));
 }
}
// Diffuse the heat into nearby surfaces. Background light is baked, so the
// runtime shader only samples two images regardless of the number of falls.
function blur(src,axis,r){
 const dst=new Float32Array(src.length),n=axis===1?width:height;
 for(let i=0;i<src.length/n;i++){
  const start=axis===1?width*i:i;
  let sum=0;
  for(let j=-r;j<=r;j++)sum+=src[start+mod(j,n)*axis];
  for(let j=0;j<n;j++){
   dst[start+j*axis]=sum/(2*r+1);
   sum+=src[start+mod(j+r+1,n)*axis]-src[start+mod(j-r,n)*axis];
  }
 }
 return dst;
}
function glow(src,r){
 for(let pass=0;pass<2;pass++)src=blur(blur(src,1,r),width,r);
 return src;
}
const emission=Float32Array.from({length:width*height},(_,i)=>flow[i*4]/255);
const broad=glow(emission,14),local=glow(emission,4);
for(let i=0;i<emission.length;i++){
 const k=i*4;
 if(!stone[k+3])throw new Error('Empty texel '+i);
 const heat=Math.min(1,broad[i]*1.45+local[i]*1.04);
 const light=heat*(67+stone[k]*.72);
 stone[k]=clamp(stone[k]+light);
 stone[k+1]=clamp(stone[k+1]+light*.26);
 stone[k+2]=clamp(stone[k+2]+light*.068);
 if(!flow[k])flow[k+1]=clamp(heat*255);
}
for(const [name,img] of Object.entries({basalt,lava_flow:lava}))
 fs.writeFileSync('desktop/assets/'+name+'.png',PNG.sync.write(img));
