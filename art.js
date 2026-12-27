'use strict';
const TAU=Math.PI*2;
function seeded(seed){return ()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296)}
function surface(w,h){let c=document.createElement('canvas');c.width=w;c.height=h;return c}
function scenery(canvas,w,h){
 const H=400,W=Math.round(w/h*H),r=seeded(3231),rnd=n=>Math.floor(r()*n),c=canvas.getContext('2d');
 canvas.width=W;canvas.height=H;c.imageSmoothingEnabled=false;
 const mobile=w/h<1.24, X=Math.floor(W*(mobile?.72:.738)),Y=121,R=76;
 function rect(x,y,a,b,k){c.fillStyle=k;c.fillRect(Math.floor(x),Math.floor(y),Math.ceil(a),Math.ceil(b))}
 function line(x,y,u,v,k,s=1){let n=Math.max(Math.abs(x-u),Math.abs(y-v),1);for(let i=0;i<=n;i++)rect(x+(u-x)*i/n,y+(v-y)*i/n,s,s,k)}
 function poly(k,...p){let ys=p.filter((_,i)=>i%2),lo=Math.floor(Math.min(...ys)),hi=Math.ceil(Math.max(...ys));
 for(let y=lo;y<=hi;y++){let e=[];for(let i=0;i<p.length;i+=2){let j=(i+2)%p.length;if((p[i+1]<=y)!=(p[j+1]<=y))e.push(Math.round(p[i]+(y-p[i+1])*(p[j]-p[i])/(p[j+1]-p[i+1])))}
 e.sort((a,b)=>a-b);for(let i=1;i<e.length;i+=2)rect(e[i-1],y,e[i]-e[i-1],1,k)}}
 function glow(x,y,r,k){let g=c.createRadialGradient(x,y,0,x,y,r);g.addColorStop(0,k);g.addColorStop(1,'transparent');rect(x-r,y-r,r*2,r*2,g)}
 function grad(y,b,...colors){let g=c.createLinearGradient(0,y,0,b);colors.forEach((v,i)=>g.addColorStop(i/(colors.length-1),v));return g}
 rect(0,0,W,H,grad(0,325,'#0c091a','#341128','#751932','#e43836','#ff754a','#421028'));
 glow(X,Y,226,'#ff352ac4');
 for(let i=0;i<W*.66;i++){let x=rnd(W),y=rnd(155);rect(x,y,1,1,'rgba(255,201,161,'+r()*.7+')');if(i%47==0){line(x-1,y,x+1,y,'#ff926b');line(x,y-2,x,y+2,'#ff926b')}}
 function clouds(n,a,b,k){
 for(let i=0;i<n;i++){
 let x=rnd(W+140)-70,y=a+rnd(b-a),l=7+rnd(70);
 for(let j=0;j<12;j++){let v=rnd(l),d=Math.sin(v/l*3.14);rect(x+v,y-rnd(9)*d,3+rnd(l*.5),1+rnd(7)*d,k)}
 rect(x-12,y+5,l,1,k);
 }}
 clouds(W*.16,15,180,'#210c215c');clouds(W*.10,60,220,'#ff523424');
 glow(X,Y,133,'#ff532f');glow(X,Y,100,'#ff8b4e');
 let moon=grad(Y-R,Y+R,'#ffcf83','#ff9754','#ff5e3a','#eb2630');
 for(let i=-R;i<=R;i++){let d=Math.round(Math.sqrt(R*R-i*i));rect(X-d,Y+i,d*2,1,moon)}
 for(let i=0;i<120;i++){
 let x=rnd(144)-72,y=rnd(144)-72,s=2+rnd(9);if(Math.hypot(x,y)+s*1.6>R)continue;
 for(let j=0;j<14;j++)rect(X+x+rnd(s)-s/2,Y+y+rnd(s)-s/2,rnd(s)+1,1+rnd(4),'#d4352a13')}
 for(let i=0;i<26;i++){
 let y=Y-63+rnd(125),k=i%3?'#ac1d324d':'#ffb2686b',x=X+(i%2?34:-143)+rnd(33);
 rect(x,y,18+rnd(66),1+rnd(2),k);rect(x+9,y-2,16+rnd(30),2,k)}
 clouds(W*.045,145,192,'#8a143157');
 function pine(x,y,h,k){
 rect(x,y-h,Math.max(1,h/28),h,k);
 for(let i=1;i<=h*.86;i+=1+rnd(3)){let l=i*(.11+r()*.13);
 line(x,y-h+i,x-l,y-h+i+l*.72,k,1+h/55);line(x,y-h+i,x+l*.9,y-h+i+l*.6,k,1+h/60);
 if(i>10)rect(x-l*.54,y-h+i,l,Math.max(1,l*.65),k)}
 }
 function ridge(y,amp,k,t){
 let n=0,v=0;for(let i=0;i<W;i++){
 v=v*.83+(r()-.5)*1.8;n=.95*n+v*.45;
 let j=y+Math.sin(i*.036+y)*amp*.55+Math.sin(i*.015+y)*amp+n;
 rect(i,j,1,H,k);if(t&&rnd(4)==0)pine(i,j+2,4+rnd(t),k)}
 }
 ridge(206,21,'#aa293b',6);ridge(234,18,'#761b34',13);
 function rock(x,y,a,k){
 let v=0;for(let j=-a;j<a;j++){
 v=v*.82+(r()-.5)*6;let top=y+Math.pow(Math.abs(j)/a,1.9)*84+v;
 rect(x+j,top,1,H,k);
 if(rnd(4)==0)rect(x+j,top+2+rnd(8),1+rnd(3),4+rnd(48),'#e539371f');
 if(rnd(9)==0)pine(x+j,top+6,10+rnd(18),k)}
 }
 const dark='#1a0d21',side='#3e1429',rim='#b02732';
 function windowAt(x,y,w,h){rect(x,y,w,h,'#fa422b');rect(x,y+1,1,h-1,'#ffad54');rect(x,y-1,1,1,'#fa422b');glow(x,y+2,6,'#ff341f6e')}
 function tower(x,y,w,h,roof,flag=0){
 let l=x-Math.floor(w/2),top=y-h;
 rect(l,top,w,h,dark);rect(l,top,w*.26,h,side);rect(l,top,1,h*.7,rim);
 for(let j=0;j<h-9;j+=12){
 rect(l-1,top+j,w+2,2,'#110b1b');rect(l-1,top+j+2,w+1,1,'#61152a');
 for(let i=2;i<w-1;i+=4)if(r()>.44)windowAt(l+i,top+j+5,1,2+rnd(4))}
 rect(l-2,top-3,w+4,4,dark);
 for(let j=l-2;j<=l+w+1;j+=3)rect(j,top-5,2,3,dark);
 if(!roof)return;
 let peak=top-roof;
 poly(dark,l-3,top-3,x-3,top-roof*.39,x,peak,x+3,top-roof*.39,l+w+3,top-3);
 line(x,peak,x,peak-7,dark);line(x-2,peak-4,x+2,peak-4,dark);
 line(l-2,top-4,x-2,top-roof*.46,'#76172d');rect(x-1,top-roof*.48,3,2,'#100b1b');
 if(flag){line(x,peak,x,peak-15,dark);poly('#7b1024',x,peak-15,x-9,peak-14,x-22,peak-17,x-16,peak-12,x-24,peak-10,x-12,peak-9,x,peak-10)}
 }
 let L=X+52;
 rock(L+13,190,90,'#3b1026');
 for(let j=-55;j<80;j+=9)tower(L+j,203+rnd(16),7+rnd(7),18+rnd(28),11+rnd(21));
 tower(L+34,191,16,56,36);tower(L-17,190,15,66,34);tower(L+9,175,18,64,42,1);tower(L-4,164,9,47,37);
 tower(L+22,188,11,56,32);
 tower(L,190,26,38,27);tower(L-31,198,12,43,28,1);
 for(let i=0;i<3;i++)windowAt(L-7+i*6,162,3,12);
 tower(L+17,195,11,33,23);tower(L+48,200,12,55,26);
 for(let i=0;i<4;i++){let x=L-93+i*30;rect(x,206,31,5,dark);rect(x,211,4,36,dark);
 poly(dark,x+3,210,x+14,210,x+7,215,x+3,225);poly(dark,x+21,210,x+30,210,x+30,225,x+27,215)}
 tower(L-91,221,10,26,19);rock(L+8,188,75,dark);rock(L-99,217,40,'#301027');
 for(let i=0;i<66;i++){let x=rnd(W),y=228+rnd(67);rect(x,y,rnd(105),1+rnd(4),'#fe51401d')}
 ridge(278,18,'#341129',35);ridge(314,16,'#1c0c21',48);
 const black='#0a0813';
 for(let i=0;i<64;i++){let x=rnd(W);if(Math.abs(x-X)<107)continue;pine(x,367,50+rnd(108),black)}
 for(let i=0;i<18;i++){
 let x=X-142+rnd(152),y=76+rnd(93),s=2+rnd(4);
 if(i%4==0){x+=219;y-=21}
 poly('#200d1b',x-s*1.3,y-2,x-2,y-2,x,y,x+2,y-3,x+s*1.4,y-4,x+s*.65,y-2,x+1,y+2,x-1,y+2,x-3,y)}
 function cross(x,y,h){rect(x-2,y-h,5,h,black);rect(x-9,y-h+7,19,4,black);rect(x-3,y-h-1,7,3,black)}
 let A=X-37,B=317;
 poly(black,A-215,363,A-85,323,A-18,312,A+14,314,A+46,322,A+43,329,A+25,334,A+35,345,A+69,378,W,366,W,400,0,400,0,342);
 for(let j=-130;j<43;j++){
 let y=313+Math.abs(j)*.19+rnd(4);rect(A+j,y,1,80,black);
 if(r()>.45)line(A+j,y+4,A+j+rnd(7)-3,y-rnd(9),black);
 if(r()>.55)rect(A+j,y+3,rnd(6),1,'#6e1d2b')}
 cross(A-76,340,44);cross(A-105,342,29);
 function hero(){
 c.save();c.translate(A,B);
 const high='#f76542',mid='#ab2332',shade='#500f24',armor='#312036',lit='#96505a';
 function shape(k,...a){poly(k,...a)}
 // Wind-torn mantle and plated figure
 shape(black,-8,-65,8,-63,17,-52,10,-32,14,-22,13,-13,19,-2,18,0,6,0,1,-17,-3,-26,-10,-11,-11,-2,-23,0,-18,-9,-18,-22,-12,-35,-18,-49);
 shape(armor,4,-33,11,-28,10,-20,6,-18);line(9,-20,14,-4,lit,2);line(12,-15,17,-3,high);
 shape(armor,-5,-80,4,-79,9,-74,9,-66,6,-60,-5,-61,-9,-73);
 shape(black,-7,-75,0,-77,6,-74,9,-71,8,-65,4,-61,-6,-64);
 line(2,-79,7,-76,'#e05c42',2);line(8,-74,10,-67,'#ff9153');rect(5,-70,5,1,'#ff9153');line(6,-68,6,-63,lit);
 shape(black,3,-60,14,-57,19,-47,16,-44,17,-38,22,-32,16,-28,11,-37,8,-52);
 shape(armor,5,-58,13,-56,18,-48,10,-47);line(11,-57,17,-50,high);line(14,-46,19,-35,lit,2);
 line(15,-38,39,-6,black,4);line(22,-29,41,-5,'#863242',2);line(22,-30,42,-5,'#ff9b64');line(15,-26,26,-35,'#ca7142',2);
 shape(shade,6,-61,-8,-66,-20,-59,-44,-55,-64,-43,-90,-44,-72,-34,-49,-32,-53,-23,-73,-17,-44,-18,-54,-11,-23,-19,-27,-12,-4,-27,5,-47);
 shape(mid,7,-62,-8,-65,-22,-58,-43,-54,-64,-43,-84,-43,-70,-39,-53,-40,-42,-37,-16,-43,-3,-57);
 shape('#de2e2f',5,-62,-9,-64,-22,-57,-43,-53,-63,-43,-75,-43,-62,-41,-41,-50,-25,-51,-9,-58);
 shape('#8f172c',-8,-51,-24,-39,-38,-35,-48,-24,-63,-19,-43,-22,-28,-33);
 shape(black,-7,-49,-14,-32,-23,-21,-31,-18,-27,-24,-40,-21,-26,-28);
 line(5,-62,-8,-65,high);line(5,-61,7,-58,'#ff9456');line(-44,-54,-62,-45,high);
 c.restore()}
 hero();
 for(let j=0;j<220;j++){let x=rnd(W),y=155+rnd(245);rect(x,y,1,1+rnd(2),['#ab3033','#ff7042','#67152b'][rnd(3)]);if(j%6==0)glow(x,y,6,'#ff402b77')}
 let g=c.createLinearGradient(0,0,W,0);
 for(let [n,v] of [[0,.96],[.26,.86],[.41,.7],[.59,.05],[.8,0],[1,.23]])g.addColorStop(n,'rgba(8,6,15,'+v+')');
 rect(0,0,W,H,g);rect(0,0,W,H,grad(310,400,'#08060f00','#08060fd9'));
 if(mobile)rect(0,0,W,H,'#0b081369');
}
const patterns=[
['......tttt......','.....tggggt.....','....tgccccgt....','...tgccddccgt...','...gccddddccg...','..tgcdbbbbcdg...','..gcdbybbybdc...','..cdobbbbbbdc...','.tgcdooooddcgt..','.gcgcgyyygcgcg..','tgcogccyccgocgt.','gc.ooocccoood.g.','c..oybgggbyod.c.','...oooyyyooog...','..gcdocccodcg...','..gcdoobboodg...','.gccdoobboodcg..','.ccdboobboobdc..','....bb....bb....','...ooo....ooo...'],
['.........t......','........tg......','.......tgc......','......tgccc.....','.....tgcccd.....','....tgcggggc....','..ttgyyyyyyygt..','.ggcccccccccccg.','...dcbybbybcd...','...dgboooobgd...','...gcgbyybgcg...','..tgcgcyycgcgt..','..gcoccccccoct..','...o.gcyycg.o...','....ggcyycgg....','...tgccyyccgt...','...gcdcyycdcg...','..tgcdcyycdcgt..','.tgcddcyycddcgt.','....oo....oo....'],
['......rrr.......','.....rhhhrrr....','.....rh...rrr...','....tttttt..r...','...tggggggt.....','...tggttggc.....','...cbbttbbc.....','...cyyggyyc.....','...ggcggcgg.....','..rtgcggcgtrr...','.ttgrrrrrrgttt..','tggggrrrrgggggt.','gcgcgcyycgcgcgc.','cg.gggyyggg.gc..','go.cgccccgc.og..','...oyyyyyyo..r..','...ggcggcgg..rr.','...gcdrrdcg...r.','..tggg..gggt....','..cccc..cccc....'],
['....ssss....','...swwwws...','..swwwwwws..','..swbbwbbs..','..swrrwrrs..','...swwbws...','....swsw....','..sssoosss..','.sw.swows.ws','sw..swwws..s','ss..soooos..','...ss...ss..','..sw....sw..','..ss....sss.'],
['g............g','gg..........gg','gcg..g..g..gcg','gccggcggcggccg','.gcccbbbbcccg.','.gcgbrrrrbgcg.','..g.bbyybb.g..','.....gccg.....','......gg......'],
['r..........r','hr........rh','hhr..rr..rhh','.hrhhhhhhhr.','..hrrrrrrh..','..rbbyybbr..','..ryyyyyyr..','..rrhrrhrr..','.hhrhhhhrrh.','hhrrrhhrrrhh','hhrhhrrhhrhh','hh.rrrrrr.hh','...hh..hh...','..hhh..hhh..']
];
let palettes=[['#bafdf1','#48c7bf','#216272','#183042'],['#ffcdfd','#cc7cff','#703bb3','#391950'],['#fff8cd','#e5b870','#966855','#4e3443'],[],['','#a268d8','#47256e'],[]];
function addSprite(p,colors,at=patterns.length){
 let a=p.split(' '),len=Math.max(...a.map(v=>v.length));
 patterns.splice(at,0,a.map(s=>s.padEnd(len,'.')));palettes.splice(at,0,colors)
}
addSprite('.....ggggg...... ....tggcccg..... ...tgccdddcg.... ..tgccdddddcg... ..gccbbbbbbcg... ..gcbyybbyybc... ..dcbbbbbbbbd... ...dgggggggd.... ...drrhhrrrdrr.. ..tcrrrrrrrdc.rr .gggchccccgcg..h .gcoggggggcoc... .do.cccyycc.od.. .to.ooooyoo.ow.. .w..gcgddgc..t.. w..gccdbbdcg..w. ...cccd..dcc.... ...ogc....cgo... ...oo.....ooo... ..ooo.....ooo...', ['#d3ff91','#8fc840','#35592f','#1a2c31'],3);
addSprite('..t....tt....t.. ..gt..tggt..tg.. ..cgtggttggtgc.. ...ggggttgggg... ...tccggggcct... ...tgwwwwwwgt... ...tgbgwwgbgt... ...tgcwwwwcgt... ..tggctwwtcggt.. .tgggctggtcgggt. tgccgcttttcgccgt gcctgcyttycgtccg cggtgccyyccgtggc .w.tgcttttcgt.w. ..tgccgttgccgt.. ..tgcggttggcgt.. .tgccggttggccgt. .tgcggcttcggcgt. tgggctggggtcgggt ...tt......tt...', ['#e9ffff','#74d9ff','#3258b6','#22236f'],4);
addSprite('.......yy....... ....y.ytty.y.... ...ygggyygggy... ...gccttttccg... ..tgccggggccgt.. ..gcbbybbybbcg.. ..gcbbybbybbcg.. ..tgcbbbbbbcgt.. .ttgggccccgggtt. tgggcgyyyyccgggt gccgtccyycctgccg gcctcctggtcctccg .otgcctggtccgto. .ooggooyyooggoo. ...cgccyyccgc... ..gcgctggtcgcg.. ..ccgctggtcgcc.. ...gccc..cccg... ..tgggt..tgggt.. ..cccc....cccc..', ['#fff8dd','#f78a51','#983550','#5c2038'],5);
addSprite('.....tttt..... ...ttggggtt... ..tggccccggt.. ..tgcbbbbcgt.. .tgcbtyytbcgt. .tgcbbbbbbcgt. tgccggccggccgt tc.tgcggcgt.ct t..gccccccg..t ...gcgtggcg... ..tcgt..tgc... ..gt......ct.. .t.........t..',['#e8fff9','#78dec8','#2b7178','#284256']);
addSprite('.....rrrr..... ....ryyyyr.... ...ryhccchr... ..rhccbbccrh.. ..hcbyrrybch.. ..hccbbbbcch.. r..hrccccrh..r y..ggrrrrgg..y .rogcgyygcgo.. ..gccgyygccg.. ..gccgyrgccg.. .gcccgrrgcccg. .gccggggggccg. gggcccrrcccggg',['#ffc887','#b04477','#572344','#200f22']);
addSprite('tt........tt.. .tt..gggg.tt.. ..ttgggggtt... ..cgtggggtg... ...cbbbbbc.... ...cryyyrc.... .gggccccgggg.. gcccgyyygccccg tcgcggggcgcgct .cgccccccgcg.. .ccgcgggcccc.. ..tgcgggcgt... ...cg...gc.... ..ggc...cgg... .cccg...gccc..',['#fff8cf','#b0afbd','#574661','#27182f']);
addSprite('.....ttgg..... ...ttgggggg... ..tggggggccg.. .tggbbggbbccg. .gggyyggyyccg. tggggccccggccg ggggcggggccccc cccccccccccccc .ccc..ccc.ccc.',['#e2ff99','#8ebb38','#477d32','#30542a']);
addSprite('..ttgg.. .tggggg. .gbggbg. ggyggygg gccggccg .cc..cc.',['#e2ff99','#8ebb38','#477d32','#30542a']);
addSprite('t........yy........t tt.y....ytty....y.tt .ttgyyyggyyggyyygtt. .ggtgccggggggccgtgg. ..cgccccggggccccgc.. ..tgcbbbbbbbbbbcgt.. ..tgcbrrrbbrrrbcgt.. ...gccbyybb yy bccg... ...ggccbbbbbbccgg... .tgggggccccccgggggt. tggccgggyyyygggccggt gcgccgggyrrygggccgcg cgg.ggcgyrrygcgg.ggc ggc.gcgggyygggcg.cgg .cc.gggggyyggggg.cc. ..tgcccggooggcccgt.. ..gcccrroooorrcccg.. .gcccgrrggggrrgcccg. .cgccggg....gggccgc. .ccgggg......ggggcc.'.replace('byybb yy bcc','byybbyybcc'),['#ffdc96','#c84651','#65213d','#2d162b']);

// Shaman, parasite and the Herald. Mirror the wings and crown around the mask.
addSprite('...t....w.......w. ..tgt...ww..t..ww. .tgcgt...wggtggw.. ..tgt....gtttttg.. ...y....gcccccctg. ..oyo...gcbbbbbcg. ...o....gbtgbgtbg. ...o....gcbbwbbcg. ...o...gccwwbwwccg ...owggccggwwggccg ...wgccgccgyygccgc ...o...gcccggcccg. ...o..gccccttccccg ...o..gcgctggtcgcg ...o.gccgccggccgccg ...o.gcgcccttcccgcc ...o...cc......cc..',['#afffbe','#36ca86','#643476','#362040']);
addSprite('...w....w... .w..wggw..w. ..wggttggw.. ..gtrrrrtg.. .wgcbyybcgw. w.bgbyybgb.w ..wgcggcgw.. .w..wwww..w. w...w..w...w',['#fffac4','#ff8762','#ad3060','#4c2944']);
const heraldHalf=[
 '........w.......','.......ww....y..','.......wg....yy.','..r....gwg..yrry',
 '..hr....gwgyrrrh','...hr..r.ggwwwww','r..hhr.rr.gwwggw','hr..hhrhrhcwgbbg',
 'hrr..hhrhhcwgbyr','hhrr..hhcccgwwgg','chhrr.cggggcgwwb','cchhrrghrrrhcgww',
 '.cchhhrryyrrhcgg','..ccchryhhyrhccy','...cchhhcchhccyr','..chhccgccccccry',
 '.chrc.ggcgchcccr','chr..ggccgchhccc','hr...wggc.cgchhc','r...w.wc..cgchhc',
 '...w..w..ccghchr','........cchhchhr','.......chrhchhrr','......chr.chhrhc',
 '.....chr..chrhc.','.....hr...hrhc..','.....r....rhc...','..........h.....'
];
addSprite(heraldHalf.map(row=>row+[...row].reverse().join('')).join(' '),['#fff5cd','#c17b62','#421732','#190b1d']);
function sprite(i,a=patterns[i]){
 let c=surface(a[0].length+2,a.length+2),g=c.getContext('2d'),[t,u,o,d]=palettes[i];
 let colors={t,g:u,c:o,d,b:'#160f21',o:'#944d3a',y:'#ffda66',r:'#f22e40',h:'#9b182f',s:'#a38087',w:'#fee2bc'};
 for(let pass=0;pass<2;pass++)a.forEach((row,y)=>[...row].forEach((v,x)=>{if(v!='.'){g.fillStyle=pass?colors[v]:'#0d0815';g.fillRect(x+pass,y+pass,3-pass*2,3-pass*2)}}));
 return c
}
const sprites=patterns.map((_,i)=>sprite(i));


// Original inventory miniatures. All drawing stays on the pixel grid.
const moonArtCache=new Map(),moonImages=new Map();
function moonArt(item){
 const {slot,hero,heavy}=item;
 const key=[slot,hero,heavy].join('/');
 if(moonArtCache.has(key))return moonArtCache.get(key);
 const canvas=surface(24,24),ctx=canvas.getContext('2d');
 const tone=['#47d9b2','#ff7a56','#eac772','#b894ef','#80d7ff','#f4ac52'][hero]||'#6fe5e0';
 const steel='#99aec3',light='#fff1d2',shadow='#465576',gold='#eba85a',hide='#a8583a',ink='#241d37';
 function box(x,y,w,h,color){ctx.fillStyle=color;ctx.fillRect(x,y,w,h)}
 function line(x,y,a,b,color,width=1){
  const steps=Math.max(1,Math.abs(a-x),Math.abs(y-b));
  for(let n=0;n<=steps;n++)box(Math.round(x+(a-x)*n/steps),Math.round(y+(b-y)*n/steps),width,width,color)
 }
 function jewel(x,y,r,color){
  for(let i=-r;i<=r;i++){
   const d=r-Math.abs(i);
   box(x-d,y+i,d*2+1,1,color);
   box(x-d,y+i,1,1,i<0?light:shadow)
  }
  box(x-1,y-1,2,2,light)
 }
 function blade(x,y,len){
  line(x-4,y+4,x,y,hide,2);line(x,y,x+len,y-len,shadow,4);
  line(x,y,x+len+2,y-len-2,steel,2);line(x,y,x+len+2,y-len-2,light);
  line(x-3,y-2,x+4,y+5,gold,2);jewel(x+1,y+1,2,tone)
 }
 if(slot===0&&hero===0){
  line(5,2,5,21,steel);
  for(let y=2;y<=20;y++){
   const x=5+Math.round(Math.sin((y-2)*Math.PI/18)*11);
   box(x,y,heavy?4:3,2,hide);box(x+1,y,2,1,gold)
  }
  line(2,12,21,12,light);line(18,9,21,12,tone);line(18,15,21,12,tone);
  box(2,10,3,5,tone)
 }else if(slot===0&&(hero===1||hero===4||hero===5)){
  line(3,19,16,6,hide,3);line(3,19,16,6,gold);
  if(hero===5){
   line(10,2,19,11,shadow,5);line(10,1,20,11,steel,3);
   line(8,3,18,13,gold,2)
  }else{
   line(10,3,10,10,gold,2);line(10,10,19,10,gold,2);
   box(19,7,3,3,light)
  }
  jewel(16,6,heavy?5:4,tone);jewel(4,20,2,tone)
 }else if(slot===0||slot===1&&hero===3){
  if(hero===3&&!heavy){blade(6,13,7);if(!slot)blade(12,16,7)}
  else blade(7,15,heavy?12:9)
 }else if(slot===1){
  for(let i=0;i<18;i++){
   const d=9-Math.max(0,i-9);
   box(12-d,3+i,d*2,1,gold);
   if(d>2&&i>1)box(14-d,3+i,d*2-4,1,shadow)
  }
  box(11,4,2,14,tone);jewel(12,10,4,tone)
 }else if(slot===2){
  box(6,4,12,15,shadow);box(4,8,16,12,steel);box(7,4,10,7,steel);
  box(6,7,4,3,light);box(4,11,16,2,gold);box(6,13,12,5,ink);
  box(11,12,2,9,tone);box(3,13,3,8,shadow);box(18,13,3,8,shadow);jewel(12,6,3,tone)
 }else if(slot===3){
  box(6,4,12,17,shadow);box(8,3,8,4,ink);box(7,9,10,8,steel);
  for(const d of [0,1]){
   const x=2+d*13;box(x,5,7,7,shadow);box(x,4,7,5,tone);box(x+1,4,4,1,light);
   line(6+11*d,8,11,14,gold,2)
  }
  box(6,17,12,2,hide);box(10,17,4,2,gold);jewel(12,11,3,tone)
 }else if(slot===4){
  box(6,9,12,10,steel);box(5,16,14,6,shadow);box(5,16,14,2,gold);
  for(let i=0;i<4;i++){const y=[5,2,3,5][i];box(6+i*3,y,2,9,steel);box(6+i*3,y,2,2,light)}
  line(2,9,6,14,steel,3);jewel(12,13,3,tone)
 }else if(slot===5){
  for(const [x,y] of [[11,2],[4,6]]){
   box(x,y,8,14,hide);box(x,y,9,3,gold);box(x+1,y+4,2,6,tone);
   box(x,y+10,12,5,shadow);box(x+6,y+10,5,3,steel);box(x,y+15,12,1,gold)
  }
 }else if(slot===6){
  line(3,2,11,13,gold,2);line(20,2,12,13,gold,2);
  jewel(12,15,7,gold);jewel(12,15,5,tone)
 }else if(slot<9){
  for(let i=0;i<60;i++){
   const a=i*TAU/60;
   box(10+Math.round(7*Math.cos(a)),12+Math.round(7*Math.sin(a)),3,3,i<30?gold:hide)
  }
  jewel(11,6,5,slot===7?'#f97872':'#a48fff')
 }else{
  box(9,2,6,8,hide);box(7,5,10,2,gold);box(8,7,8,4,steel);
  box(5,10,14,10,steel);box(7,9,10,13,steel);box(6,13,12,6,'#cc3050');
  box(8,17,8,4,'#a01445');box(7,11,2,5,light);box(11,16,4,2,'#ff7784')
 }
 moonImages.set(key,canvas);
 const src=canvas.toDataURL();moonArtCache.set(key,src);return src
}

function moonIcon(i){
 const key=[i.slot,i.hero,i.heavy].join('/');
 if(!moonImages.has(key))moonArt(i);
 return moonImages.get(key)
}
// Separate creature silhouettes. The archer is a bone crossbowman, the mage a many-eyed idol.
const moonMonsterArt={};
function creature(kind,rows,palette){
 const data=rows.trim().split(/\s+/);
 const c=surface(Math.max(...data.map(s=>s.length))+2,data.length+2),ctx=c.getContext('2d');
 for(let outline of [1,0])data.forEach((s,y)=>[...s].forEach((ch,x)=>{
  if(ch==='.')return;
  ctx.fillStyle=outline?'#100b1b':palette[ch];
  ctx.fillRect(x+1-outline,y+1-outline,1+2*outline,1+2*outline)
 }));
 moonMonsterArt[kind]=c
}
const bones={w:'#fff3cd',s:'#b39579',b:'#43273b',r:'#ff4843',g:'#96889c',t:'#ffd07a',d:'#57465f'};
creature(0,`
....wwwww.....
...wswwwww....
...wbbwbbw..w.
...wrbwrbs..w.
....sbbbs...s.
....w.w.w..sw.
..gbbsssbg.sw.
.sg.wwwwws.s..
.w..sswss..g..
.s..wwwww.ttt.
..w...s...sg..
....ggbgg.....
.....s.s......
....w..w......
....s...s.....
...ww...ww....`,bones);
creature(1,`
r.................r
sr....w.....w....rs
bsr...sw...ws...rsb
bbsr...ggggg...rsbb
brrsr.gbbbbb.gsr rrb
brbrsgbyybyybg sbrbb
bb.bbrbwwbwwbrbb.bb
b...b.gbbbbbg.b...b
......sbgggbs......
.......s...s.......`.replaceAll(' ',''),{...bones,y:'#ffe042',s:'#b63c6a',b:'#391c3e',g:'#72517b'});
creature(3,`
......tttt......
....tttttttt....
...ttwwwwwwtt...
...twwwwwwwwt...
..ttwbbwbbwwtt..
..twwrbwrbwwwt..
..twwwwwwwwwwt..
..twwwwbbwwwst..
.ttwsswbbsswstt.
.twsttsssssttwt.
.twst.ttsst.twt.
twst..twsst..twt
ts.t.twwsst.t.st
s....twsst.t...s
.....tsst..t....
....tst.........
....t...........`,{...bones,t:'#3fbcc7',s:'#86ebdd',w:'#e7ffff',r:'#af3fff'});
creature(4,`
....ddddds.......
...dgggggds......
...gwwwwwgd....t.
..dgwbwbwgds...t.
..ggwrwrwggs...w.
...ggsssggg...ws.
....gwswsg...ws..
..dg.bbb.gd..s...
..wswwswwsw..s...
..s..wsw..s..s...
.ttgtttttttttwttt
..w..wsw..w..s...
....ddbdd....ws..
....s...w.....ws.
....w...s......w.
...ww...ww.....t.`,{...bones,g:'#699691',d:'#304e57'});
creature(5,`
..w....rrr....w...t..
..sw..rrrrr..ws..ttt.
...sstooooootss.gtttg
....oobboobboo..gwgwg
....ooyyooyyoo..gdgdg
....tooooboooot..dtd.
....owwggggwwo....s..
..tttsswwwwssttt..s..
.toootsoooostoooots..
.osssoottttoosssoss..
.oowooossssoowoools..
.ssoootbbbttooossss..
..ww..tttttt...w..s..
......drdrdr......s..
.....dodddood.....s..
.....oo....oo.....s..
....sss....sss.......
...gddd....dddg......`,{...bones,o:'#c45132',l:'#a03e2a',y:'#ffef46',s:'#843730'});
creature(9,`
..t.....t.....t..
..gt...gtg...tg..
...gtgggtgggtg...
..gddtttttttddg..
..gdryrdrdryrdg..
..gddddtttddddg..
..gddttwwwttddg..
...gtwwbrbwwtg...
...dgttwwwttgd...
....ddgtttgdd....
..tttdgggggdttt..
.tgddttgrygttddgt
tgddggtttttggddgt
gdtgdtgdgdgtdgtdg
t.t..tddgddt..t.t
....ggd...dgg....
...tdg.....gdt...`,{...bones,g:'#9b58e0',d:'#3a225d',t:'#eeabff',y:'#ffcb61'});
for(const [kind,source] of [[2,8],[6,12],[7,9],[8,13],[10,15]]){
 const sprite=sprites[source],c=surface(sprite.width+(kind===2?6:0),sprite.height+2),ctx=c.getContext('2d');
 ctx.drawImage(sprite,0,2);
 if(kind===2){
  ctx.fillStyle='#be7756';ctx.fillRect(c.width-5,4,2,c.height-4);
  ctx.fillStyle='#f7d994';ctx.fillRect(c.width-6,1,4,5);ctx.fillRect(c.width-5,0,2,2)
 }else if(kind===6){
  ctx.fillStyle='#ddff70';ctx.fillRect(3,c.height-6,3,4);ctx.fillRect(7,c.height-5,2,5)
 }
 moonMonsterArt[kind]=c
}
// Alternate support and swing legs. Leave the spear and bow fixed to the torso.
function moonStride(sprite,kind,phase){
 if(!phase)return sprite;
 const w=sprite.width,h=sprite.height,c=surface(w,h),ctx=c.getContext('2d');
 if(kind===7||kind===6){
  ctx.drawImage(sprite,0,phase>0?2:-1,w,h-(phase>0?2:-1));return c
 }
 const cut=h-Math.max(4,Math.floor(h*.24));
 const right=kind===2?w-6:kind===5?w-5:w,mid=right>>1;
 ctx.drawImage(sprite,0,0,w,cut,0,0,w,cut);
 if(right<w)ctx.drawImage(sprite,right,cut,w-right,h-cut,right,cut,w-right,h-cut);
 for(const side of [-1,1]){
  const x=side<0?0:mid,width=side<0?mid:right-mid,lift=phase===side?2:0;
  ctx.drawImage(sprite,x,cut,width,h-cut,x+(lift?-side:0),cut,width,h-cut-lift)
 }
 return c
}
creature(11,`
.......g.g.......
.....ggyyggg.....
.r..gttggttgg..r.
rrr.gygygygyg.rrr
rbr.rrrrrrrrr.rbr
.rorobyoooyboror.
...robbwwbbor....
..r..rrrrrrr..r..
.r..r.......r..r.`.replaceAll(' ',''),{...bones,y:'#cbe779',g:'#618347',o:'#ed9948',r:'#a6433d'});
creature(12,`
ww....g...g....ww
wggg...g.g...gggw
.gtyg..ggg..gytg.
..gyygwbybwgyyg..
..gggggwwwggggg..
.gwwgg.rrr.ggwwg.
.ggg...gyg...ggg.
.w......g......w.`.replaceAll(' ',''),{...bones,g:'#6776cf',y:'#ffe076',w:'#84fff2'});
const moonSteps=Array.from({length:19},(_,id)=>[0,1,0,-1].map(phase=>moonStride(id<6?sprites[id]:moonMonsterArt[id-6],id-6,phase)));

// Profiles drawn facing east. Mirror the finished animation for west.
const profiles=[
 `......tttt...... .....tggggt..... ....tgcccggt.... ...tgccddccgt... ...gccddddcggt..
  ..tgcdddcbbbb... ..gcdddcbbbyb... ..gcdddcbbbb.... ..cgccggoooo.... ..cgctgcyygc....
  .tcgtggcgccg.... .gcgcgcccoog.... .cgdcooggooy.... .gcdcooyyooo.... gcdcccgccgcd....
  cdcgggddddgc.... ...ccod..dgo.... ...ood...doo....`,
 `...ttt.......... ....ggt......... .....cgt........ .....gcgt....... ....tgccgt......
  ...tgcggggt..... ..tgyyyyyygt.... .ggccccccccgggt. ...dgggcbbbby... ...dgcgcbbbo....
  ...gccggcyyg.... ..tgcgtgggcg.... ..gcgggccoyyo... ..gcgcooocoyw... .tgcgggcyycg....
  .gcggcccyyccg... tgcgccdgcyycgt.. gccdddgcgcyycg..`,
 `...rrrrrrr...... ..rrhhhhhrr..... .rr.....hr...... .r...ttttttt....
  ....tgggggggt... ....ggccggttgt.. ....gcggcbbbb... ....gccgcbyyy... ....ggggggggt...
  ...hrrrtgggg.... ..rrrtgggggr.... ..rrtggccggrg... .rrhgcgggcggg... .rhhcgcgggooo...
  rhhrccooooyyo... rhhrggcccgggg... rhr.ccgdddgcc... rr..ggd..dgg....`,
 `......gggg...... .....gccggg..... ....gccdcggg.... ...gccdddccgg... ...gcddddbbbbg..
  ..gcccddbbbyb... ..dcgggcbbbbb... ..dcccccgggg.... .rrrhrrrrrrr.... rrh.gcggcccg....
  h..ggcgggcccg... ..ggccgccocgg... ..gcc.oggooyoo.. ..dgc.ooocgg.ww. .wggccgggcgd....
  .wgcgggddgcg.... .cgcgdd..dcg.... ...god...dgo....`,
 `....tt......t... ....tgt....tg... ...tgcgttttgt... ...ggcgggggggt.. ...gcgtggttgct..
  ..tgccgwwwwwt... ..gccgwwbbbyw... ..gccgwgwwww.... ..gccgggtwtt.... .tgggctggtggt...
  .gctgtggcgycg... tgctgcggccgcg... gcggccgggcgggo.. gctgcoooyycg.w.. cggcgccggtcg....
  cgggcccggtcgt... .gcgddgcggtcgt.. .gcccgcddgggggt.`,
 `........y....... ....y..yty..y... ....gyggtggyg... ....ggttttggt...
  ...tggccgggggt.. ...gcddcggbbbb.. ...gcddcgbybyb.. ..tgcggcgbbbb... ..ggccgggtttt...
  .tgggggctgggt... .gcgtggccyycg... tgccgggcccgcc... gcccgccgggcooo.. gccgcoggggoyoo..
  cgcccoooyyoo.... cgccggggccgg.... .ccgcggddcgg.... ...cgcd..dcg....`
].map(s=>s.trim().split(/\s+/));
const backs=[
 `......tttt...... .....tggggt..... ....tggggcgt.... ...tgggccgcgt... ...ggcccgcccg...
  ..tgccgcccdcg... ..gcgccccdddc... ..cggccccdddc... .tgccggggcccg... .gcggccccgggcg..`,
 `.........t...... ........tg...... .......tgc...... ......tgccc..... .....tgcccd.....
  ....tgcggggc.... ..ttgyyyyyyygt.. .ggcccccccccccg. ...dggooooggd... ...goooooooog...`,
 `......rrr....... .....rhhhrrr.... .....rh...rrr... ....ttrrtt..r... ...tggrrggt.....
  ...tggggggc..... ...cggccggc..... ...cggccggc..... ...gggggggg..... ..rrrrrrrrrrr...`,
 `.....ggggg...... ....tggcccg..... ...tgcccddcg.... ..tgcccddcdcg... ..gccdccccdcg...
  ..gcccggccdcg... ..dcccccggccd... ...dgggggggd.... ...drrhhrrrdrr.. ..tcrrrrrrrdc.rr`,
 `..t....tt....t.. ..gt..tggt..tg.. ..cgtggttggtgc.. ...ggggttgggg... ...tccggggcct...
  ...tgtggggtgt... ...tgggttgggt... ...tggcttcggt... ..tggggttggggt.. .tggggggggggggt.`,
 `.......yy....... ....y.ytty.y.... ...ygggyygggy... ...gccttttccg... ..tgccggggccgt..
  ..gcggccccggcg.. ..gcccggggcccg.. ..tgccggggccgt.. .ttgggccccgggtt. tgggcggggggcgggt`
].map(s=>s.trim().split(/\s+/));
const insignia=[
 ['..t..','.ttt.','t.t.t','..t..','..t..'],
 ['...t.','..tg.','.tygt','tgtyg','.ggg.'],
 ['..t..','..t..','ttttt','..t..','..t..'],
 ['t...t','.t.t.','..y..','.t.t.','t...t'],
 ['t.t.t','.ttt.','ttwtt','.ttt.','t.t.t'],
 ['..yy.','.yy..','yyyyy','..yy.','.yy..']
];
function heroBack(id){
 const cloak=['tggcggggggggcggt','gcgggccccccgggcg','cogcgccddccgcgoc','.ogcgccddccgcgo.','..gcgccddccgcg..','..gcgccddccgcg..','.tgcgccddccgcgt.','.gggggggggggggg.'];
 const rows=cloak.map((line,y)=>{
  const mark=insignia[id][y-1];
  if(mark)line=[...line].map((p,x)=>mark[x-5]&&mark[x-5]!=='.'?mark[x-5]:p).join('');
  return id===2?line.replaceAll('c','h').replaceAll('g','r'):line
 });
 return sprite(id,[...backs[id],...rows,...patterns[id].slice(-2)])
}
function sideStep(id,phase){
 const boot=id===2||id===5?'g':id===4?'t':'o';
 const feet=phase===0?['.....bb..bb.....','.....ooo.ooo....']:
  phase>0?['...oob....bo....','...oo.....oooo..']:['.....bo..boo....','....ooo..oo.....'];
 return sprite(id,[...profiles[id],...feet.map(line=>line.replaceAll('o',boot))])
}
function mirrorStep(frame){
 const c=surface(frame.width,frame.height),ctx=c.getContext('2d');
 ctx.translate(c.width,0);ctx.scale(-1,1);ctx.drawImage(frame,0,0);
 return c
}
const moonHeroSteps=profiles.map((_,id)=>{
 const phases=[0,1,0,-1],right=phases.map(p=>sideStep(id,p)),back=heroBack(id);
 return [moonSteps[id],right,phases.map(p=>moonStride(back,-1,p)),right.map(mirrorStep)]
});
