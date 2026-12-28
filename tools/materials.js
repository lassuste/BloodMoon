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
// A warm high-altitude key light and cool shadow, shared across every
// animation. Evaluate inside a single pose so frames never affect each other.
function summit(page,w,h,metal=false){
 const data=page.data,source=Buffer.from(data);
 const stride=page.width;
 for(let y=0;y<page.height;y++)for(let x=0;x<stride;x++){
  const p=(x+y*stride)*4;
  if(!source[p+3])continue;
  const u=x%w,v=y%h,c=source.readUIntBE(p,3);
  const mean=(source[p]*3+source[p+1]*5+source[p+2]*2)*.1;
  if(mean<27)continue;
  const lum=(dx,dy)=>{
   if(u+dx<0||u+dx>=w||v+dy<0||v+dy>=h)return 0;
   const i=p+4*(dx+dy*stride);
   return (source[i]*3+source[i+1]*5+source[i+2]*2)*.1;
  };
  const raised=(dx,dy)=>Math.max(0,Math.min(1,(mean-lum(dx,dy))/68));
  const top=raised(0,-1),left=raised(-1,0),bottom=raised(0,1),right=raised(1,0);
  const facet=(top+left-bottom-right)*.116+(raised(-2,-2)-raised(2,2))*.08;
  const volume=.22*(.9-u/w-v/h)+.053*Math.floor(Math.sin((u+v*.45)*.49)*1.8);
  const shine=metal&&mean>95&&((u+Math.floor(v*.65))%19)<3?.17:0;
  let amount=facet+volume+shine;
  if(mean<64)amount*=.53;
  let color=blend(c,0x231635,.072);
  color=blend(color,amount>0?0xffe6a3:0x1e1837,Math.min(.48,Math.abs(amount)));
  if(mean>192&&top>.55)color=blend(color,0xfff6d5,.31);
  data.writeUIntBE(color,p,3);
 }
 return page;
}
module.exports={blend,finish,summit};
