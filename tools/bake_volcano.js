// Run from the repository root with Node and pngjs 7.
// Build a data texture for the shader. The source painting stays unchanged.
'use strict';
const fs = require('fs');
const {PNG} = require('pngjs');
const dir = 'desktop/assets/';
const art = PNG.sync.read(fs.readFileSync(dir+'basalt.png'));
const width = art.width-240, height = art.height-176;
const clamp = x => Math.max(0, Math.min(1,x));
const wrap = (i,n) => (i+n)%n;
const offset = (x,y) => 4*(x+y*art.width);

// Hide the tiling seam in a low-contrast path between the clouds.
function cut(length, overlap, pair) {
  const parent = new Int16Array(length*overlap);
  let cost = new Float64Array(overlap);
  for (let i=0; i<length; i++) {
    const next = new Float64Array(overlap);
    for (let j=0; j<overlap; j++) {
      const [a,b] = pair(i,j);
      let k=j;
      if (j>0 && cost[j-1]<cost[k]) k=j-1;
      if (j+1<overlap && cost[j+1]<cost[k]) k=j+1;
      parent[i*overlap+j]=k;
      let error=0;
      for(let c=0;c<3;c++) error+=Math.abs(art.data[a+c]-art.data[b+c]);
      // Keep joins in dim crevices instead of cutting through the hot core.
      next[j]=cost[k]+error+.16*(art.data[a]+art.data[b])+((j<4||j>overlap-5)?1000:0);
    }
    cost=next;
  }
  let col=cost.indexOf(Math.min(...cost));
  const result=new Int16Array(length);
  for(let i=length-1;i>=0;i--){
    result[i]=col;
    col=parent[i*overlap+col];
  }
  return result;
}
const seamX = cut(art.height,art.width-width,(y,x)=>[offset(x,y),offset(x+width,y)]);
const sx=(x,y)=>x<seamX[y]?x+width:x;
const seamY = cut(width,art.height-height,(x,y)=>[offset(sx(x,y),y),offset(sx(x,y+height),y+height)]);
const data=new PNG({width,height});
const at=(x,y)=>4*(wrap(x,width)+width*wrap(y,height));
for(let y=0;y<height;y++)for(let x=0;x<width;x++){
  const v=y<seamY[x]?y+height:y,u=sx(x,v),i=offset(u,v),j=at(x,y);
  const [r,g,b]=art.data.subarray(i,i+3);
  data.data[j]=Math.round(255*clamp((r-g-39)/57)*clamp((r-b-23)/78));
  data.data[j+2]=(u>x?85:0)+(v>y?170:0);
  data.data[j+3]=255;
}
// A small halo around the molten streams, independent from cloud light.
for(let y=0;y<height;y++)for(let x=0;x<width;x++){
  let light=0;
  for(let n=2;n<=12;n+=2)for(const d of [n,-n])
    light+=(data.data[at(x+d,y)]+data.data[at(x,y+d)])*(14-n);
  data.data[at(x,y)+1]=Math.round(light/168);
}
fs.writeFileSync(dir+'lava_flow.png',PNG.sync.write(data));
