// Palette-preserving pixel shading. Work inside the sprite so adjacent tiles never cast shadows.
'use strict';
function blend(a,b,t){
 let v=0;
 for(let shift of [0,8,16]) v|=Math.round(((a>>shift)&255)*(1-t)+((b>>shift)&255)*t)<<shift;
 return v;
}
function finish(img,size,height=size,amount=1){
 const {width:w,data}=img,old=Buffer.from(data);
 for(let y=0;y<img.height;y++)for(let x=0;x<w;x++){
  const p=4*(x+y*w);
  if(old[p+3]<230)continue;
  const c=old.readUIntBE(p,3);
  if(Math.max(c>>16,c>>8&255,c&255)<47)continue;
  const u=x%size,v=y%height;
  const edge=(dx,dy)=>{
   if(u+dx<0||u+dx>=size||v+dy<0||v+dy>=height)return 1;
   const q=p+4*(dx+w*dy);
   if(!old[q+3])return 1;
   return Math.min(1,(Math.abs(old[p]-old[q])+Math.abs(old[p+1]-old[q+1])+Math.abs(old[p+2]-old[q+2]))/135);
  };
  const top=edge(0,-1),left=edge(-1,0),bottom=edge(0,1),right=edge(1,0);
  const gleam=(u+Math.floor(v*.42))%23;
  const light=(.25*top+.14*left-.24*bottom-.18*right+
    (gleam<2?.13:gleam<5?.055:0)+(.43-v/height)*.16)*amount;
  data.writeUIntBE(blend(c,light>0?0xfff0cc:0x100f27,Math.abs(light)),p,3);
 }
 return img;
}
module.exports={blend,finish};
