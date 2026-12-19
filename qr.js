// QR Model 2, version 2-L, byte mode, mask 0
function drawQR(canvas,str){
 const size=25,mat=Array.from({length:size},()=>Array(size).fill(null));
 function bit(x,y,b){if(x>=0&&y>=0&&x<size&&y<size)mat[y][x]=+!!b}
 for(let i=0;i<size;i++){bit(6,i,1-i%2);bit(i,6,1-i%2)}
 for(const [x,y] of [[3,3],[21,3],[3,21],[18,18]]){
 let align=x==18,r=align?2:4;
 for(let a=-r;a<=r;a++)for(let b=-r;b<=r;b++){let d=Math.max(Math.abs(a),Math.abs(b));bit(x+a,y+b,align?d!=1:d!=2&&d!=4)}
 }
 for(let i=0;i<15;i++){
 let b=0x77c4>>i&1;
 if(i<8)bit(8,i+(i>=6?1:0),b);else bit(i==8?7:14-i,8,b);
 if(i<8)bit(24-i,8,b);else bit(8,10+i,b)
 }
 bit(8,17,1);
 let bits='0100',bin=(n,l)=>n.toString(2).padStart(l,'0');
 bits+=bin(str.length,8);for(let ch of str)bits+=bin(ch.charCodeAt(0),8);bits+='0000';
 let data=bits.match(/.{8}/g).map(s=>parseInt(s,2));
 for(let j=0;data.length<34;j++)data.push(j%2?17:236);
 function mul(a,b){let v=0;while(b){if(b&1)v^=a;b>>=1;a=(a<<1)^((a>>7)*285)}return v}
 let gen=[1];for(let i=0,k=1;i<10;i++,k=mul(2,k)){
 let q=[...gen,0];for(let j=0;j<gen.length;j++)q[j+1]^=mul(gen[j],k);gen=q}
 let rem=Array(10).fill(0);
 for(let v of data){v^=rem.shift();rem.push(0);for(let j=0;j<10;j++)rem[j]^=mul(v,gen[j+1])}
 bits=[...data,...rem].map(v=>bin(v,8)).join('');
 let idx=0,up=true;for(let x=24;x>0;x-=2){
 if(x==6)x--;
 for(let j=0;j<size;j++)for(let k=x;k>=x-1;k--){
 let y=up?24-j:j;if(mat[y][k]==null)bit(k,y,(+bits[idx++]||0)^((k+y)%2==0?1:0))}
 up=!up}
 canvas.width=canvas.height=264;let c=canvas.getContext('2d');c.fillStyle='#fff';c.fillRect(0,0,264,264);c.fillStyle='#100b15';
 mat.forEach((row,y)=>row.forEach((b,x)=>{if(b)c.fillRect((x+4)*8,(y+4)*8,8,8)}))
}
