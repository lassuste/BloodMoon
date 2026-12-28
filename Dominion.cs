using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Script.Serialization;

static class MoonRules {
    public const int Edge=4100, Sight=380, Watch=780, DoorSight=365, Ring=144, ExitLevel=3;
    public const int FarmX=1360, FarmY=930, FarmDoor=850, FarmCount=76, Nodes=20, Leash=575, LootPotion=45, LootNormal=75, LootRare=120, Combat=8;
    public const int ShelterHPPerSecond=4;
    public const int Refill=90, Stock=300, Curse=45, Respawn=8, EventGap=150;
    public static readonly int[] Capture={0,12,18,24}, Income={0,6,10,16}, Cost={0,6,12};
    public static readonly int[] SkillPrices={3,6,9,12};
    public static int SkillCost(int node){return node%5==0?SkillPrices[node/5-1]:0;}
    public static int Need(int level){return level==1?54:level==2?76:48+level*12;}
}
// One compact profile for server collision, the two maps and the terrain shader.
// Rows are west/east (north to south), then north/south (west to east).
static class Volcano {
    const int Steps=64;
    static readonly byte[] rim=Build();
    public static readonly string Profile=Convert.ToBase64String(rim);
    static byte[] Build(){
        var samples=new byte[4*(Steps+1)];
        for(int side=0;side<4;side++){
            int start=side*(Steps+1);
            for(int i=0;i<=Steps;i++){
                double t=i+side*17;
                double coast=57+27*Math.Sin(.39*t)+15*Math.Cos(.83*t)+8*Math.Sin(1.63*t);
                double corner=190-20*Math.Min(i,Steps-i);
                // Keep the entire training arch and stairs on the plateau.
                if(side==3)coast=Math.Min(coast,10+12*Math.Max(0,Math.Abs(i-32)-3));
                samples[start+i]=(byte)Math.Round(Math.Max(corner,coast));
            }
            // A slope below one on both axes keeps corners traversable.
            for(int i=1;i<=Steps;i++)samples[start+i]=(byte)Math.Min(samples[start+i],samples[start+i-1]+21);
            for(int i=Steps-1;i>=0;i--)samples[start+i]=(byte)Math.Min(samples[start+i],samples[start+i+1]+21);
        }
        return samples;
    }
    static double Inset(int side,double t,bool farm){
        double u=Math.Max(0,Math.Min(Steps,(1+t)*Steps*.5));
        int i=Math.Min(Steps-1,(int)u),k=side*(Steps+1)+i;
        return (rim[k]+(u-i)*(rim[k+1]-rim[k]))*(farm?1:1.8);
    }
    public static bool Contains(Body p,int room,double pad){
        if(room<0)return true;
        bool farm=room>0;
        double w=farm?MoonRules.FarmX:MoonRules.Edge,h=farm?MoonRules.FarmY:MoonRules.Edge;
        return Math.Abs(p.x)+pad<=w-Inset(p.x<0?0:1,p.y/h,farm)
            && Math.Abs(p.y)+pad<=h-Inset(p.y<0?2:3,p.x/w,farm);
    }
    public static void Constrain(Body p,int room,double pad){
        if(room<0)return;
        bool farm=room>0;
        double w=farm?MoonRules.FarmX:MoonRules.Edge,h=farm?MoonRules.FarmY:MoonRules.Edge;
        if(Math.Abs(p.x)+pad<w-342&&Math.Abs(p.y)+pad<h-342)return;
        for(int i=0;i<12;i++){
            double x=p.x,y=p.y;
            p.x=Math.Sign(x)*Math.Min(Math.Abs(x),w-Inset(x<0?0:1,y/h,farm)-pad);
            p.y=Math.Sign(y)*Math.Min(Math.Abs(y),h-Inset(y<0?2:3,p.x/w,farm)-pad);
            if(x==p.x&&y==p.y)break;
        }
    }
}
class Pawn:Body {
    // Negative room = personal cave, positive = personal farm, zero = overworld.
    public int room,kind;
    public bool moving;
    public int facing; // 0 down, 1 right, 2 up, 3 left
    public double slow,stun,burnUntil,nextBurn,markUntil;
    public Hunter markedBy,burnOwner;
    public double burnPower;
}
partial class Hunter:Pawn {
    public Fighter seat;
    public Body home;
    public int flag,hearts=3,level=1,xp,points,frags,captures,events,revision,target,active;
    public int[] ranks=new int[3];
    public bool outOfPlay,manual,aimed,castFromBranch;
    public double ax,ay,dir,stale,curse,revive,combat,cast,dash,boost,shoot,block,hidden,haste,counter,think;
    public double dashAngle,lastLife,eliminated;
    public HashSet<Stronghold> discovered=new HashSet<Stronghold>();
    public double attackAt=-10,attackAngle;
    public string worldFog="";
    // Add a sight radius of scenery outside the playfield. Keep the original
    // rectangle first for targeting, the browser client and both maps.
    const int WorldPad=(MoonRules.Sight+81)/82,FarmPad=(MoonRules.Sight+39)/40;
    readonly byte[] worldCells=new byte[((100+2*WorldPad)*(100+2*WorldPad)+7)/8];
    static int FogIndex(int x,int y,int width,int height,int pad){
        if(x>=0&&x<width&&y>=0&&y<height)return y*width+x;
        // The extra cells follow in scan order, skipping the inner rectangle.
        int skipped=Math.Min(height,Math.Max(0,y))*width;
        if(y>=0&&y<height&&x>=width)skipped+=width;
        return width*height+(y+pad)*(width+2*pad)+x+pad-skipped;
    }
    // Reveal a cell as soon as the sight circle touches it. An object near
    // the front edge of the cell can be seen before its centre is in range.
    static bool InSightCell(double dx,double dy,double halfSize,int radius){
        dx=Math.Max(0,Math.Abs(dx)-halfSize);
        dy=Math.Max(0,Math.Abs(dy)-halfSize);
        return dx*dx+dy*dy<=radius*radius;
    }
    double worldX=-9999,worldY;
    public void ExploreWorld(Body center,int radius){
        if(center==this){
            if(x==worldX&&y==worldY)return;
            worldX=x;worldY=y;
        }
        if(Reveal(worldCells,center,radius,100,100,82,MoonRules.Edge,MoonRules.Edge,WorldPad))
            worldFog=Convert.ToBase64String(worldCells);
    }
    static bool Reveal(byte[] cells,Body center,int radius,int width,int height,int cell,int offsetX,int offsetY,int pad){
        int cx=(int)((center.x+offsetX)/cell),cy=(int)((center.y+offsetY)/cell);
        int span=radius/cell+1,half=cell/2;
        bool changed=false;
        for(int j=Math.Max(-pad,cy-span);j<=Math.Min(height+pad-1,cy+span);j++){
            for(int i=Math.Max(-pad,cx-span);i<=Math.Min(width+pad-1,cx+span);i++){
                double dx=i*cell+half-offsetX-center.x,dy=j*cell+half-offsetY-center.y;
                if(!InSightCell(dx,dy,half,radius))continue;
                int index=FogIndex(i,j,width,height,pad),mask=1<<(index%8);
                if((cells[index/8]&mask)!=0)continue;
                cells[index/8]|=(byte)mask;
                changed=true;
            }
        }
        return changed;
    }
    public bool Charted(Body b){
        int index=Math.Min(99,(int)((b.y+MoonRules.Edge)/82))*100+Math.Min(99,(int)((b.x+MoonRules.Edge)/82));
        return (worldCells[index/8]&(1<<(index%8)))!=0;
    }
    public int route;
    public bool returning,vault;
    public string explored="";
    public int viewX=720,viewY=450;
    public bool FarmCharted(Body b){
        if(Math.Abs(b.x)>MoonRules.FarmX||Math.Abs(b.y)>MoonRules.FarmY)return false;
        int col=Math.Min(67,(int)((b.x+MoonRules.FarmX)/40));
        int index=col+68*(int)((b.y+MoonRules.FarmY)/40);
        return (fog[index/8]&(1<<(index%8)))!=0;
    }
    readonly byte[] fog=new byte[((68+2*FarmPad)*(47+2*FarmPad)+7)/8];
    double lastX=-9999,lastY;
    public void Explore(){
        if(x==lastX&&y==lastY)return;
        lastX=x;lastY=y;
        if(Reveal(fog,this,MoonRules.Sight,68,47,40,MoonRules.FarmX,MoonRules.FarmY,FarmPad))
            explored=Convert.ToBase64String(fog);
    }
    public List<int> spending=new List<int>(),claims=new List<int>();
    public string cause="",note="";
    public int notice;
    public int Hero{get{return seat.hero;}}
    public void Say(string text){note=text;notice++;}
    public List<int> levels=new List<int>(),visits=new List<int>();
    public List<string> buys=new List<string>();
}
class Stronghold:Body {
    public Hunter owner,claim;
    public int building=1,guardLevel=1,stock;
    public double progress,next=MoonRules.Refill;
    public bool contested,starter;
    public bool Outpost{get{return starter&&owner==null;}}
    public double openUntil;
    public bool Maxed{get{return building==3&&guardLevel==3;}}
    public List<Beast> defenders=new List<Beast>();
    public int Required{get{return MoonRules.Capture[building];}}
}
class SpawnZone:Body {
    public int room,halfX,halfY;
    public List<double> pending=new List<double>();
}
partial class Dominion {
    public List<Hunter> players=new List<Hunter>();
    public List<Stronghold> towers=new List<Stronghold>();
    public List<Beast> beasts=new List<Beast>();
    readonly List<Body> rocks=new List<Body>();
    readonly List<SpawnZone> zones=new List<SpawnZone>();
    readonly Random rng;
    readonly int scenerySeed;
    int serial=10000;
    public double clock;
    public int winner;
    Hunter leader;
    double deadline;
    public string result="";
    const int Edge=MoonRules.Edge;
    static Body At(double x,double y){return new Body{x=x,y=y};}
    static double Bound(double v,int edge){return Math.Max(-edge,Math.Min(edge,v));}
    static int Seconds(double v){return Math.Max(0,(int)Math.Ceiling(v-1e-8));}
    static int[] XY(Body p){return new[]{(int)p.x,(int)p.y};}
    static int Region(Body p){return (p.x>0?1:0)+(p.y>0?2:0);}
    readonly bool developer;
    public Dominion(List<Fighter> party,int seed,bool developerMode=false){
        developer=developerMode&&party.Count(p=>!p.bot)==1&&party.Any(p=>p.bot);
        rng=new Random(seed);serial=Math.Max(serial,party.Max(p=>p.id));
        double turn=rng.NextDouble()*Math.PI*2;
        for(int i=0;i<party.Count;i++){
            double a=turn+Math.PI*2*i/party.Count;
            double radius=(Edge-130)/Math.Max(Math.Abs(Math.Cos(a)),Math.Abs(Math.Sin(a)));
            Fighter seat=party[i];
            var h=new Hunter{seat=seat,flag=i,id=seat.id,room=-seat.id,home=At(radius*Math.Cos(a),radius*Math.Sin(a))};
            Volcano.Constrain(h.home,0,133);
            players.Add(h);Outfit(h);h.hp=h.max;
            zones.Add(new SpawnZone{room=h.id,halfX=MoonRules.FarmX-40,halfY=MoonRules.FarmY-40});
        }
        // A first objective on every approach, plus a contested central site.
        foreach(var h in players){
            double a=h.home.Angle(At(0,0))+(rng.NextDouble()-.5)*.6;
            Tower(h.home.x+Math.Cos(a)*375,h.home.y+Math.Sin(a)*375,true);
        }
        Tower(rng.Next(-550,551),rng.Next(-550,551));
        for(int i=-5;i<=5;i++)for(int j=-5;j<=5;j++)
            zones.Add(new SpawnZone{x=740*i,y=740*j,halfX=360,halfY=360});
        // Isolated outcrops cannot form walls or seal an entrance.
        for(int i=0;i<260;i++){
            var b=At(rng.Next(-3850,3851),rng.Next(-3850,3851));
            if(Volcano.Contains(b,0,115)&&rocks.All(o=>o.Dist(b)>225)&&towers.All(t=>t.Dist(b)>450)&&
               players.All(h=>h.home.Dist(b)>300))rocks.Add(b);
        }
        foreach(var zone in zones)Populate(zone);
        scenerySeed=rng.Next();
    }
    void Tower(double x,double y,bool starter=false){
        var t=new Stronghold{x=x,y=y,id=++serial,starter=starter,stock=starter?MoonRules.Income[1]:0};
        towers.Add(t);Garrison(t);
    }
    void Garrison(Stronghold t){
        foreach(var m in t.defenders)m.hp=0;
        t.defenders.Clear();
        int count=t.Outpost?2:5;
        for(int i=0;i<count;i++){
            var m=SpawnBeast(t,0,i,count,0);
            m.tower=t;m.index=i;
            t.defenders.Add(m);
        }
        ScaleGuards(t);
    }
    void ScaleGuards(Stronghold t){
        foreach(var m in t.defenders){
            double pct=m.hp/m.max;
            m.kind=m.index%2==0?2:4;
            if(t.guardLevel>=2&&m.index==1)m.kind=9;
            if(t.guardLevel==3&&m.index==0)m.kind=8;
            m.max=MobHealth*(t.Outpost?31:m.kind==8?200:78)*(1+.35*(t.guardLevel-1));
            m.hp=pct*m.max;
        }
    }
    static bool Alive(Hunter h){return !h.outOfPlay&&h.hp>0;}
    bool Sees(Hunter h,Body b){
        if(h==null||h.outOfPlay)return false;
        if(
            h.room==0&&h.hp>0&&h.Dist(b)<=MoonRules.Sight||
            h.room<0&&h.hp>0&&h.home.Dist(b)<=MoonRules.DoorSight)return true;
        foreach(var t in towers)if(t.owner==h&&t.Dist(b)<=MoonRules.Watch)return true;
        return false;
    }
    bool Visible(Hunter h,int room,Body b){
        return room==0?Sees(h,b):room>0&&room==h.room&&Alive(h)&&h.Dist(b)<=MoonRules.Sight;
    }
    // Keep monsters in explored, on-screen cells live. This grants neither
    // exploration nor targeting range and never extends PvP vision.
    bool BeastVisible(Hunter h,Beast m){
        if(Visible(h,m.room,m))return true;
        if(!Alive(h)||m.room!=h.room||h.room<0||
            Math.Abs(h.x-m.x)>h.viewX+90||Math.Abs(h.y-m.y)>h.viewY+90)return false;
        return h.room>0?h.FarmCharted(m):h.Charted(m);
    }
    bool KnownLoot(Hunter h,Treasure drop){
        if(h.outOfPlay||drop.until<=clock)return false;
        if(drop.room<0)return h.room==drop.room;
        int viewer=1<<h.flag;
        if(Visible(h,drop.room,drop)){
            drop.seenBy|=viewer;
            return true;
        }
        return h.room==drop.room&&(drop.seenBy&viewer)!=0;
    }
    void Control(Stronghold t){
        if(clock+1e-7>=t.next){
            t.next+=MoonRules.Refill;
            if(t.stock==0)t.stock=MoonRules.Income[t.building];
        }
        if(t.defenders.Any(m=>m.hp>0))return;
        var inside=players.Where(h=>Alive(h)&&h.room==0&&h.Dist(t)<=MoonRules.Ring).ToList();
        if(!inside.Contains(t.claim)){t.claim=null;t.progress=0;}
        t.contested=inside.Count>1;
        if(inside.Count!=1||inside[0]==t.owner)return;
        if(t.claim==null&&t.owner!=null)t.owner.Say("Захватывают вашу башню №"+(towers.IndexOf(t)+1));
        t.claim=inside[0];
        t.claim.hidden=0;
        t.progress+=step;
        if(t.progress+1e-7<t.Required)return;
        if(t.owner!=null){
            t.owner.Say("Башня №"+(towers.IndexOf(t)+1)+" потеряна");
            t.building=Math.Max(1,t.building-1);
            t.guardLevel=Math.Max(1,t.guardLevel-1);
        }
        t.owner=t.claim;t.owner.ExploreWorld(t,MoonRules.Watch);t.owner.captures++;t.owner.claims.Add((int)clock);
        t.owner.Say("Башня ваша · сундук в центре");
        t.claim=null;t.progress=0;
        Garrison(t);
    }
    public void Forfeit(Fighter seat){
        Eliminate(players.First(h=>h.seat==seat));
    }
    void Eliminate(Hunter h){
        h.outOfPlay=true;h.hp=0;h.eliminated=clock;
        foreach(var t in towers.Where(t=>t.owner==h)){
            t.owner=null;t.claim=null;t.progress=0;t.contested=false;
            t.building=t.guardLevel=1;Garrison(t);
        }
    }
    void Death(Hunter h,string cause){
        h.hp=0;h.cause=cause;h.seat.deaths++;
        DropMoney(h);
        h.curse=MoonRules.Curse;
        if(h.hearts==0){Eliminate(h);return;}
        h.hearts--;h.revive=MoonRules.Respawn;
        Travel(h,-h.id);
    }
    void ExploreOverworld(Hunter h){
        h.ExploreWorld(h,MoonRules.Sight);
    }
    void Travel(Hunter h,int room){
        foreach(var b in bolts)if(b.shooter==h)b.end=0;
        foreach(var e in effects)if(e.owner==h)e.end=0;
        h.moving=false;h.vault=false;h.room=room;h.target=0;h.aimed=false;
        h.x=room==0?h.home.x:0;h.y=room==0?h.home.y:room>0?MoonRules.FarmDoor-65:0;
        if(room>0)h.Explore();
        if(room==0)ExploreOverworld(h);
        h.attackAt=-10;
        h.vx=h.vy=h.boost=h.hidden=h.block=h.haste=h.counter=h.burnUntil=h.markUntil=h.stun=h.slow=0;
        h.revision++;h.think=0;h.castFromBranch=false;
    }
    void UseDoor(Hunter h){
        if(h.room<0){
            if(h.Dist(At(-255,0))<105)Travel(h,h.id);
            else if(h.Dist(At(255,0))<105){
                if(h.level<MoonRules.ExitLevel)h.Say("Для выхода нужен 3-й уровень");
                else Travel(h,0);
            }else h.Say("Слева полигон · справа общий мир");
        }else if(h.room>0?h.Dist(At(0,MoonRules.FarmDoor))<105:h.Dist(h.home)<105)Travel(h,-h.id);
        else h.Say("Подойдите ко входу");
    }
    public void Input(Fighter seat,Command c){
        var h=players.First(p=>p.seat==seat);
        if(!Alive(h))return;
        if(c.op=="walk"){
            if(double.IsNaN(c.x)||double.IsNaN(c.y)||Math.Abs(c.x)>1||Math.Abs(c.y)>1)return;
            h.vx=c.x;h.vy=c.y;h.stale=0;
            h.viewX=Math.Max(720,Math.Min(2048,c.viewX));
            h.viewY=Math.Max(450,Math.Min(1440,c.viewY));
            if(c.x!=0||c.y!=0)h.dir=Math.Atan2(c.y,c.x);
            h.manual=c.rule==1;
            h.aimed=h.manual&&(c.slot!=0||c.level!=0);
            h.ax=Bound(c.slot,2000);h.ay=Bound(c.level,2000);
            if(h.manual)h.target=0;
            return;
        }
        if(c.op!="moon"||c.version!=h.revision)return;
        h.revision++;
        switch(c.name){
            case "devLevel":case "devItem":
                if(developer&&!seat.bot)DeveloperAction(h,c);
                break;
            case "door":UseDoor(h);break;
            case "focus":
                var enemy=players.Find(p=>p.id==c.choice);
                h.target=enemy!=null&&CanTarget(h,enemy)?enemy.id:0;break;
            case "dash":Roll(h);break;
            case "cast":Spell(h);break;
            case "chest":case "fort":case "guard":Improve(h,c.name);break;
            case "event":VisitEvent(h,c.choice);break;
            default:Inventory(h,c);break;
        }
    }
    void Improve(Hunter h,string op){
        var t=towers.Find(b=>b.owner==h&&h.Dist(b)<=(op=="chest"?62:MoonRules.Ring));
        if(t==null||h.room!=0){h.Say("Нужна своя башня");return;}
        if(op=="chest"){
            t.openUntil=clock+1.35;h.coins+=t.stock;h.Say(t.stock==0?"Сундук пуст":"Лунные монеты +"+t.stock);t.stock=0;return;
        }
        int rank=op=="fort"?t.building:t.guardLevel;
        if(rank>=3||h.coins<MoonRules.Cost[rank]){h.Say("Проверьте уровень и монеты");return;}
        h.coins-=MoonRules.Cost[rank];
        if(op=="fort")t.building++;
        else{t.guardLevel++;ScaleGuards(t);}
        h.buys.Add(op);h.Say("Улучшение применено");
    }
    double step;
    public void Step(double dt){
        if(result!="")return;
        clock+=dt;step=dt;
        UpdateEvent();
        foreach(var h in players){
            if(h.outOfPlay)continue;
            if(h.room==0&&!h.visits.Contains(Region(h)))h.visits.Add(Region(h));
            if(h.hp<=0){
                h.revive-=dt;
                if(h.revive<=1e-8){h.hp=h.max;h.revive=0;if(h.hearts==0)h.lastLife=clock;h.combat=0;h.Say(h.hearts==0?"Последняя жизнь":"Возрождение");}
                continue;
            }
            h.moving=false;
            HeroStep(h);
            if(!Alive(h))continue;
            if(h.room>0)h.Explore();
            if(h.room==0)ExploreOverworld(h);
            if(h.vault&&!NearVault(h))h.vault=false;
            if(h.room>=0)GatherExperience(h);
        }
        BattleStep();
        foreach(var t in towers)Control(t);
        drops.RemoveAll(d=>d.until<=clock);
        var remaining=players.Where(h=>!h.outOfPlay).ToList();
        if(remaining.Count<=1){
            result=remaining.Count==0?"draw":"survival";
            winner=remaining.Count==0?0:remaining[0].id;
        }else if(towers[0].owner!=null&&towers.All(t=>t.Maxed&&t.owner==towers[0].owner)){
            if(leader!=towers[0].owner){
                leader=towers[0].owner;
                deadline=clock+60;
                foreach(var p in players)p.Say(p==leader?"Удержите все башни 60 секунд":"Перехватите любую башню за 60 секунд!");
            }
            if(clock+1e-7>=deadline){result="towers";winner=leader.id;}
        }else if(leader!=null){
            leader=null;
            foreach(var p in players)p.Say("Башня потеряна · отсчёт отменён");
        }
    }
    static object Summary(Hunter h){
        return new {h.id,h.flag,name=h.seat.name,hero=h.Hero,h.level,h.hearts,h.outOfPlay,h.captures,h.frags,h.events,h.cause,h.ranks,gear=h.bag.Where(i=>i.place==-1).Select(ItemView)};
    }
    public void Log(string path,int seed){
        try{
            var data=new {mode="Dominion",seed,clock,winner,result,contacts,players=players.Select(h=>new {
                h.flag,hero=h.Hero,h.levels,h.visits,h.buys,h.spending,h.claims,h.eliminated,h.lastLife,h.ranks,h.captures,h.events,h.frags,h.hearts,h.outOfPlay,
                gear=h.bag.Where(i=>i.place==-1).Select(ItemView)})};
            System.IO.File.AppendAllText(path,new JavaScriptSerializer().Serialize(data)+Environment.NewLine);
        }catch(System.IO.IOException){Game.statsFailed=true;}
        catch(UnauthorizedAccessException){Game.statsFailed=true;}
    }
    public string Packet(Fighter seat,int host,int round,int phase,string msg){
        if(seat==null)return new JavaScriptSerializer().Serialize(new {realm=true,phase,round,me=0,msg,url=Server.link});
        var h=players.First(p=>p.seat==seat);
        var data=new {
            realm=true,scenerySeed,rim=Volcano.Profile,developer=developer&&!seat.bot,solo=players.Any(p=>p.seat.bot),host,round,phase,me=h.id,session=seat.session,url=Server.link,msg,
            t=(int)(clock*1000),winner,result,edge=Edge,sight=MoonRules.Sight,farm=new[]{MoonRules.FarmX,MoonRules.FarmY,MoonRules.FarmDoor},count=towers.Count,alive=players.Count(p=>!p.outOfPlay),
            finalist=leader==null?"":leader.seat.name,hold=leader==null?0:Seconds(deadline-clock),
            prices=MoonRules.SkillPrices,
            scores=phase==5?players.Select(Summary):null,
            self=new {h.id,h.flag,hero=h.Hero,h.room,x=(int)h.x,y=(int)h.y,home=XY(h.home),hp=Seconds(h.hp),max=(int)h.max,
                h.vault,worldFog=h.room==0?h.worldFog:null,explored=h.room>0?h.explored:null,maxed=towers.Count(t=>t.owner==h&&t.Maxed),
                h.hearts,h.level,h.xp,need=MoonRules.Need(h.level),h.points,h.active,h.ranks,h.revision,h.notice,h.note,h.manual,h.aimed,
                h.coins,h.gold,h.ore,h.bank,h.storedOre,h.forges,h.enchanted,h.outOfPlay,h.cause,h.target,held=towers.Count(b=>b.owner==h),
                potionWait=Seconds(h.potionReady-clock),potionCooldown=Gear.PotionCooldown,
                curse=Seconds(h.curse),revive=Seconds(h.revive),cast=Seconds(h.cast),dash=Seconds(h.dash),combat=Seconds(h.combat),
                stats=new {h.Attack,h.Speed,h.Interval,h.Reduction,h.Cooldown,h.SkillBonus},
                baseStats=new double[]{Balance.HP[h.Hero]+h.NodesAt(3)*4,Balance.Damage[h.Hero]+h.NodesAt(2),
                    Balance.Speed[h.Hero]+h.NodesAt(4)*3,0,Balance.Interval[h.Hero],12-.11*h.ranks[h.active],0},
                bag=h.bag.Where(i=>h.vault||i.place!=-2).Select(ItemView),shop=h.room<0?h.shop.Select(ItemView):null,stock=Seconds(h.refresh-clock)},
            landmarks=h.room!=0?null:towers.Where(h.Charted).Select(XY),
            entrances=h.room!=0?null:players.Where(p=>h.Charted(p.home)).Select(p=>XY(p.home)),
            bases=players.Where(p=>Sees(h,p.home)||h.room==0&&h.Charted(p.home)).Select(p=>new {p.flag,at=XY(p.home)}),
            towers=towers.Where(t=>Sees(h,t)).Select(t=>new {at=XY(t),number=towers.IndexOf(t)+1,opening=t.openUntil>clock,underAttack=t.claim!=null,owner=t.owner==null?-1:t.owner.flag,
                name=t.owner==null?"Нейтральная":t.owner.seat.name,t.building,t.guardLevel,t.stock,
                left=Seconds(t.next-clock),progress=(int)(100*t.progress/t.Required),t.contested,
                guards=t.defenders.Count(m=>m.hp>0),need=t.Required}),
            units=players.Where(p=>Alive(p)&&(p==h||p.room==0&&p.hidden<=0&&Sees(h,p))).Cast<Pawn>()
                .Concat(beasts.Where(m=>m.hp>0&&BeastVisible(h,m))).Select(p=>UnitView(p,h)),
            rocks=rocks.Where(o=>Sees(h,o)||h.room==0&&h.Charted(o)).Select(XY),
            loot=drops.Where(d=>KnownLoot(h,d)).Select(d=>new {at=XY(d),d.room,d.id,d.xp,d.gold,d.ore,gear=ItemView(d.item),left=Seconds(d.until-clock)}),
            fx=effects.Where(e=>Visible(h,e.room,e)).Select(e=>new {at=XY(e),e.room,e.type,e.size,left=Seconds(e.end-clock),e.id}),
            shots=bolts.Where(b=>Visible(h,b.room,b)).Select(b=>new {at=XY(b),b.room,b.color,angle=Math.Atan2(b.vy,b.vx)}),
            encounter=EventView(h)
        };
        return new JavaScriptSerializer().Serialize(data);
    }
}

partial class Dominion {
    static readonly string[] Events={"Караван","Прорыв","Лунный осколок","Склеп","Странствующий торговец"};
    Body site;
    double nextFind=25,nextEvent=MoonRules.EventGap,started;
    int eventType=-1;
    int siteSeenBy;
    readonly List<Beast> wave=new List<Beast>();
    readonly List<Hunter> customers=new List<Hunter>();
    void UpdateEvent(){
        if(clock>=nextFind){
            nextFind+=35;
            var spot=At(rng.Next(-3800,3801),rng.Next(-3800,3801));
            if(rocks.All(b=>b.Dist(spot)>60))ScatterGear(spot,0,DropPotion());
        }
        if(clock>=nextEvent){
            siteSeenBy=0;
            started=clock;nextEvent+=MoonRules.EventGap;
            eventType=eventType<0?rng.Next(Events.Length):(eventType+1+rng.Next(Events.Length-1))%Events.Length;
            site=At(rng.Next(-2600,2601),rng.Next(-2600,2601));
            while(rocks.Any(b=>site.Dist(b)<200)||towers.Any(t=>site.Dist(t)<350))
                site=At(rng.Next(-2600,2601),rng.Next(-2600,2601));
            customers.Clear();wave.Clear();
            if(eventType==0||eventType==1||eventType==3){
                int n=eventType==3?4:eventType==0?5:9;
                for(int i=0;i<n;i++)wave.Add(SpawnBeast(site,0,i,n,eventType==3&&i==0?8:i%2==0?2:4));
            }
        }
        if(site==null)return;
        if(eventType==0&&clock-started<60)site.x+=step*14;
        if(clock-started>=120)EndEvent();
    }
    void EndEvent(){site=null;foreach(var m in wave)m.hp=0;}
    void VisitEvent(Hunter h,int action){
        if(site==null||h.room!=0||h.Dist(site)>100||customers.Contains(h))return;
        if(eventType==4){
            if(h.gold<30){h.Say("Нужно 30 золота");return;}
            var g=Create(h.Hero,6,h.level,true);
            if(!Pack(h,g)){h.Say("Рюкзак заполнен");return;}
            h.bag.Add(g);h.gold-=30;customers.Add(h);
        }else{
            if(eventType==2&&clock-started<30){h.Say("Осколок ещё летит");return;}
            if(eventType==0&&action==1){h.gold+=18;}
            else if(wave.Any(m=>m.hp>0)){h.Say("Добейте охрану");return;}
            else if(eventType==0){
                h.Say("Скидка 25% до обновления товаров");
                foreach(var g in h.shop)if(!g.lunar)g.price=g.price*3/4;
            }else ScatterGear(site,0,DropEquipment(h.Hero,rng.Next(9),h.level));
            EndEvent();
        }
        h.events++;DropExperience(h,0,6);
    }
    object EventView(Hunter h){
        if(site==null)return null;
        bool visible=Sees(h,site);
        int viewer=1<<h.flag;
        if(visible&&(eventType!=0||clock-started>=60))siteSeenBy|=viewer;
        bool known=visible||(h.room==0&&!h.outOfPlay&&(siteSeenBy&viewer)!=0);
        return new {name=Events[eventType],district=Region(site),kind=eventType,left=Seconds(started+120-clock),
            at=known?XY(site):null,used=customers.Contains(h)};
    }
}
