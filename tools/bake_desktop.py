from pathlib import Path
import base64,json,subprocess
import shutil
from playwright.sync_api import sync_playwright
target=Path("desktop/assets")
with sync_playwright() as pw:
 b=pw.chromium.launch(executable_path=shutil.which('chromium'))
 p=b.new_page()
 p.on('pageerror',lambda e: print(e))
 p.route("http://game.local/**", lambda r: r.fulfill(path=Path(r.request.url.split("/")[-1] or "index.html")))
 p.add_init_script("window.requestAnimationFrame = () => 1; window.WebSocket=class {readyState=0;send(){};close(){}}")
 p.goto("http://game.local/")
 print(p.title())
 p.evaluate("""() => {
 window.tiles={};window.saveTile=(name,c)=>tiles[name]=c.toDataURL().split(',')[1];
 let bg=surface(800,450);scenery(bg,800,450);saveTile("title",bg);
 const atlas=surface(32*12,32*9),ctx=atlas.getContext("2d");
 function stamp(c,x,y){ctx.drawImage(c,x*32+Math.floor((32-c.width)/2),y*32+30-c.height)}
 for(let i=0;i<6;i++)for(let d=0;d<4;d++)[0,1,3].forEach((f,j)=>stamp(moonHeroSteps[i][d][f],d*3+j,i));
 for(let k=0;k<11;k++)[0,1,3].forEach((f,j)=>stamp(moonSteps[k+6][f],k,6+j));
 saveTile('units',atlas);
 let gear=surface(24*11,24*7),c=gear.getContext('2d');
 for(let i=0;i<=6;i++)for(let j=0;j<=10;j++)c.drawImage(moonIcon({hero:i===6?-1:i,slot:j%10,heavy:j===10}),j*24,i*24);
 saveTile('gear',gear);
 const was=g,oldState=state,oldMe=me,oldLabel=label;
 label=()=>{};me={room:-1,flag:0,x:0,y:0,level:3};state={edge:4100,farm:[1360,930,850],rocks:[],bases:[],towers:[]};
 function bake(name,w,h,body){
 let tex=surface(w,h);g=tex.getContext('2d');g.imageSmoothingEnabled=false;g.translate(w/2,h/2);body();saveTile(name,tex)
 }
 // Keep animated objects out of the static backdrop.
 const flag=moonFlag,chest=moonChest,prop=moonProp,gate=moonGate;
 // Godot draws the arches separately on both maps.
 moonGate=()=>{};
 moonFlag=moonChest=()=>{};
 bake("cave",900,700,()=>{
  const draw=g.drawImage.bind(g);
  // The animated shopkeeper is a separate foreground layer.
  g.drawImage=(img,...args)=>{if(img!==sprites[1])draw(img,...args)};
  moonGround(0,0,450,350,0)
 });
 moonFlag=flag;moonChest=chest;
 window.sceneryPoints=[[],[],[],[],[]];
 let layer=4,ox=0,oy=0;
 moonProp=(kind,x,y,...args)=>{
  if(layer===4?Math.abs(x)<=1360&&Math.abs(y)<=930:Math.abs(x-ox)<480&&Math.abs(y-oy)<480)
   sceneryPoints[layer].push([x-ox,y-oy,kind]);
  // Render the complete sprite in Godot, including crowns crossing the ground tile.
 };
 me.room=1;
 bake("farm",2880,2080,()=>moonGround(0,0,1440,1040,0));
 me.room=0;
 for(let i=0;i<4;i++){
 let x=i%2?1680:-1680,y=i>=2?1680:-1680;me.x=x;me.y=y;layer=i;ox=x;oy=y;
 bake('land'+i,960,960,()=>{g.translate(-x,-y);moonGround(x,y,480,480,0)})
 }
 moonProp=prop;moonGate=gate;
 bake('props',768,768,()=>{
  for(let v=0;v<6;v++)['fir','willow','ore','ruin','rock','dummy'].forEach((s,i)=>moonProp(s,i*128-320,v*128-280,v))
 });
 bake('events',640,128,()=>['B','g','C','O','B'].forEach((s,i)=>terrainTile(s,i*128-256,0,0,0)));
 bake('gate',240,240,()=>moonGate(0,0,'','',0));
 bake('chests',480,96,()=>{for(let i=0;i<5;i++){moonLids.set('a',{v:i/4,t:0});moonChest(i*96-192,12,0,true,'a')}});
 g=was;state=oldState;me=oldMe;label=oldLabel
 }""")
 for key in p.evaluate("Object.keys(tiles)"):
  # The desktop client has its own splash art, shelter and training ground.
  if key in {"title","cave","farm"}: continue
  (target/(key+".png")).write_bytes(base64.b64decode(p.evaluate("key=>tiles[key]",key)))
 data=p.evaluate("""() => ({names,moonSlots,moonWeapons,moonSets,moonSpecies,moonRegions,moonFlags,tiers,tierColors,moonBranches,
 nodes:Array.from({length:6},(_,hero)=>{const old=me;me={hero};const rows=[0,1,2].map(k=>Array.from({length:20},(_,n)=>moonNode(k,n+1)));me=old;return rows})})""")
 (target/"scenery.json").write_text(json.dumps(p.evaluate("sceneryPoints"),separators=(',',':')))
 (target/"catalog.json").write_text(json.dumps(data,ensure_ascii=False,indent=1))
 b.close()
subprocess.run(["node","tools/bake_realms.js"],check=True)
