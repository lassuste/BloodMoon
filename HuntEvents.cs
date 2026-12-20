using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

enum HuntEvent { Gold=1, Invasion, Meteors, Chest, Moon }
enum Pact { None, Berserker, Glass }
enum MonsterRole { Common, Specialist, Elite, Guardian, Boss }

class HuntCue {
    public HuntEvent kind;
    public double start;
    public int cell;
}

partial class Fighter {
    public Pact pact;
    public bool usedShrine;
    public double bossDamage,creditedDamage,parasiteImmunity;
    public int bossXP;
    public void ResetHunt(){
        pact=Pact.None;usedShrine=false;
        bossDamage=creditedDamage=parasiteImmunity=bossXP=0;
    }
}

partial class Game {
    readonly List<HuntCue> timeline=new List<HuntCue>();
    int nextCue,volley,focusId,breaks,summons;
    double huntLength,noticeTime;
    HuntCue activeCue;
    bool moon,bossKilled;
    Mob herald;
    double Progress{get{return huntLength>0?elapsed/huntLength:0;}}
    double WarningLead{get{return Math.Min(8,huntLength*.07);}}
    int MonsterLimit{get{return 52+party.Count(p=>!p.away)*18;}}
    void ResetEvents(){
        nextCue=volley=focusId=breaks=summons=0;
        timeline.Clear();activeCue=null;herald=null;
        noticeTime=huntLength=0;moon=bossKilled=false;
    }
    void ScheduleHunt(double seconds){
        ResetEvents();
        huntLength=seconds;
        var random=new Random(seed^0x527a);
        var sites=new List<int>();
        for(int i=0;i<Terrain.Count;i++){
            int x=Terrain.X(i),y=Terrain.Y(i),dist=x*x+y*y;
            if(land.cells[i]==Tile.Floor&&dist>450*450&&dist<1050*1050)sites.Add(i);
        }
        // Keep event locations separate and in walkable, reachable cells.
        sites=sites.OrderBy(i=>random.Next()).ToList();
        if(curses)land.Put(sites[0],Tile.Shrine);
        int opposite=Terrain.Region(Terrain.X(sites[0]),Terrain.Y(sites[0]))^3;
        int other=sites.First(i=>Terrain.Region(Terrain.X(i),Terrain.Y(i))==opposite);
        if(curses)land.Put(other,Tile.Shrine);
        sites.Remove(other);sites.RemoveAt(0);
        double[] times=duration<=90?new[]{.34}:duration<300?new[]{.29,.65}:
            duration<480?new[]{.27,.48,.66}:new[]{.24,.36,.48,.61,.72};
        if(frequency==0&&mode!=Mode.Chaos)times=new double[0];
        else if(duration>90&&(frequency==2||mode==Mode.Chaos)){
            int count=duration<300?3:duration<480?5:7;
            times=Enumerable.Range(0,count).Select(i=>.26+.46*i/(count-1)).ToArray();
        }
        if(quick&&times.Length>0){
            times[0]=38.0/duration;
            // Keep at least two open approaches to the contested chest.
            int index=sites.FindIndex(c=>new[]{c-1,c+1,c-Terrain.Width,c+Terrain.Width}
                .Count(n=>!land.Blocked(n))>=2);
            if(index>0){int swap=sites[0];sites[0]=sites[index];sites[index]=swap;}
        }
        var early=new[]{HuntEvent.Gold,HuntEvent.Invasion,HuntEvent.Meteors}.OrderBy(k=>random.Next()).ToArray();
        for(int i=0;i<times.Length;i++){
            var kind=i==times.Length-1&&times.Length>1?HuntEvent.Chest:early[i%early.Length];
            if(quick)kind=i==0?HuntEvent.Chest:early[(i-1)%early.Length];
            timeline.Add(new HuntCue{kind=kind,start=times[i]*seconds,cell=sites[i]});
        }
        if(moonEnabled)timeline.Add(new HuntCue{kind=HuntEvent.Moon,start=Balance.MoonStart*seconds,cell=Terrain.Cell(0,0)});
        altarCell=times.Length==0?-1:sites[times.Length];moonAltarCell=sites[times.Length+1];
    }
    int altarCell,moonAltarCell;
    void AdvanceHunt(double dt){
        if(huntLength<=0)return;
        noticeTime=Countdown(noticeTime,dt);
        if(Progress>=.6&&duration>90&&altarCell>=0){
            land.Put(altarCell,Tile.Altar);altarCell=-1;
        }
        while(nextCue<timeline.Count&&elapsed+1e-8>=timeline[nextCue].start){
            activeCue=timeline[nextCue++];
            noticeTime=Math.Min(8,huntLength*.065);
            BeginEvent(activeCue);
        }
        // One non-stacking shaman aura. It changes contact damage only.
        foreach(var m in mobs)m.warded=false;
        foreach(var shaman in mobs){
            if(shaman.type!=Balance.Shaman||shaman.hp<=0||shaman.frozen>0)continue;
            foreach(var m in mobs){
                if(m==shaman||m.Heavy||m.hp<=0||m.warded)continue;
                if(shaman.Dist(m)<=Balance.AuraRange&&Sight(shaman,m))m.warded=true;
            }
        }
    }
    void BeginEvent(HuntCue cue){
        int c=cue.cell;
        switch(cue.kind){
            case HuntEvent.Gold:
                var gold=NewMob(2,Terrain.X(c),Terrain.Y(c));
                gold.golden=true;
                mobs.Add(gold);
                break;
            case HuntEvent.Invasion:
                for(int i=0;i<4+party.Count*2&&mobs.Count<MonsterLimit;i++){
                    int spawnCell=OpenCell(c,i,180);
                    if(spawnCell<0)continue;
                    var m=NewMob(i%3==0?Balance.Parasite:1,Terrain.X(spawnCell),Terrain.Y(spawnCell));
                    m.invader=true;
                    mobs.Add(m);
                }
                break;
            case HuntEvent.Meteors:
                for(int i=0;i<7;i++){
                    int site=i==0?c:OpenCell(c,i,220);
                    if(site>=0)ZoneAt(site,Reaction.Meteor,95,.55);
                }
                break;
            case HuntEvent.Chest: land.Put(c,Tile.Chest);break;
            case HuntEvent.Moon:
                moon=true;
                land.Put(moonAltarCell,Tile.Altar);
                if(HasBoss)SummonHerald();
                break;
        }
    }
    void SummonHerald(){
        bossKilled=false;volley=focusId=breaks=summons=0;
        herald=NewMob(Balance.Herald,0,0);
        herald.skill=2;mobs.Add(herald);
    }
    int OpenCell(int center,int index,int distance){
        for(int i=0;i<10;i++){
            double a=2.4*index+i*.61;
            int c=Terrain.Cell(Terrain.X(center)+Math.Cos(a)*distance,Terrain.Y(center)+Math.Sin(a)*distance);
            if(land.cells[c]!=Tile.Floor||byCell.ContainsKey(c))continue;
            if(party.Any(p=>p.hp>0&&Math.Abs(p.x-Terrain.X(c))<88&&Math.Abs(p.y-Terrain.Y(c))<88))continue;
            return c;
        }
        return -1;
    }
    void Experience(Fighter p,int xp){
        p.xp+=xp;
        while(p.xp>=p.Need){p.xp-=p.Need;p.level++;Cards(p);}
    }
    void Scatter(double x,double y,int count,int value){
        for(int i=0;i<count;i++){
            double a=i*Math.PI*2/count;
            var g=new Gem{id=++serial,x=x+68*Math.Cos(a),y=y+68*Math.Sin(a),value=value};
            Dry(g,3);gems.Add(g);
        }
    }
    void OpenChest(int c){
        land.Remove(c);
        Scatter(Terrain.X(c),Terrain.Y(c),6,6);
        Scatter(Terrain.X(c),Terrain.Y(c),2,-25);
    }
    void AcceptPact(Fighter f,int c,int offer){
        if(phase!=2||c<0||f.interactWait>0||f.pact!=Pact.None||Nearby(f)!=c||
            land.cells[c]!=Tile.Altar||(offer!=1&&offer!=2))return;
        f.pact=(Pact)offer;
        f.RefreshMax();
        f.interactWait=Balance.InteractionTime;
    }
    void Cleanse(Fighter f){
        if(f.usedShrine||f.marks.Count==0)return;
        double before=f.CastCooldown;
        f.cleansed+=f.marks.Count;
        f.marks.Clear();f.usedShrine=true;f.RefreshMax();
        f.cooldown*=f.CastCooldown/before;
        f.interactWait=Balance.InteractionTime;
    }
    void HeraldAI(Mob m,double dt){
        m.skill-=dt;m.cd-=dt;
        var candidates=party.Where(p=>Visible(p)&&m.Dist(p)<Balance.BossRange&&p.Radius<Balance.BossRange).ToList();
        var target=candidates.Find(p=>p.id==focusId);
        if(target==null||m.skill<=0){
            int previous=candidates.IndexOf(target);
            target=candidates.Count==0?null:candidates[(previous+1)%candidates.Count];
            focusId=target==null?0:target.id;
        }
        if(target!=null&&m.skill<=0){
            m.skill=Balance.VolleyTime;
            volley++;
            double a=m.Angle(target);
            for(int i=0;i<14;i++){
                double angle=a+i*Math.PI*2/14;
                shots.Add(new Bolt{enemy=true,id=++serial,x=m.x,y=m.y,vx=200*Math.Cos(angle),
                    vy=200*Math.Sin(angle),power=Balance.BossShot,life=3.1});
            }
            ZoneAt(Cell(target),Reaction.Doom,125,.55);
            if(volley%2==0){
                for(int i=0;i<3&&summons<Balance.SummonLimit&&mobs.Count+children.Count<MonsterLimit;i++){
                    int c=OpenCell(Cell(m),volley+i,210);
                    if(c<0)continue;
                    var child=NewMob(i==0?Balance.Parasite:1,Terrain.X(c),Terrain.Y(c));
                    child.summoned=true;children.Add(child);summons++;
                }
                if(breaks<Balance.BreakLimit){
                    int wall=-1;double best=800*800;
                    for(int i=0;i<Terrain.Count;i++){
                        if(land.cells[i]!=Tile.Fragile||byCell.ContainsKey(i))continue;
                        double x=Terrain.X(i)-m.x,y=Terrain.Y(i)-m.y;
                        if(x*x+y*y<best){best=x*x+y*y;wall=i;}
                    }
                    if(wall>=0&&hazards.Count<Balance.ZoneLimit){ZoneAt(wall,Reaction.Ruin,105,.5);breaks++;}
                }
            }
        }
        Body goal=target!=null&&target.Radius<260?target:new Body();
        double dir=m.Angle(goal);
        double speed=m.Dist(goal)<14?0:m.speed*(m.frost>0?Balance.MobSlow:1);
        m.vx=Math.Cos(dir)*speed;m.vy=Math.Sin(dir)*speed;
        Travel(m,dt);
        foreach(var p in candidates)if(m.Dist(p)<45&&m.cd<=0&&p.guard<=0){
            Contact(m,p,Balance.Contact[m.type]);p.guard=.38;m.cd=.85;break;
        }
    }
    void BossRewards(Mob m){
        if(bossKilled)return;
        bossKilled=true;focusId=0;
        // Credit actual damage, excluding overkill. The remainder is common physical loot.
        foreach(var f in party){
            if(f.away||f.bossDamage<=f.creditedDamage)continue;
            int xp=(int)Math.Floor(Balance.ContributionPool*(f.bossDamage-f.creditedDamage)/m.max+1e-8);
            f.bossXP+=xp;f.creditedDamage=f.bossDamage;Experience(f,xp);
        }
        Scatter(m.x,m.y,8,Balance.BossGem);
        Scatter(m.x,m.y,4,-25);
    }
    void EventState(StringBuilder sb){
        HuntCue upcoming=nextCue<timeline.Count?timeline[nextCue]:null;
        bool warning=upcoming!=null&&upcoming.start-elapsed<=WarningLead;
        HuntCue cue=warning?upcoming:noticeTime>0?activeCue:null;
        sb.Append(",\"moon\":").Append(moon?1:0).Append(",\"event\":[");
        if(cue!=null)sb.Append((int)cue.kind).Append(',').Append(cue.cell).Append(',')
            .Append(warning?(int)Math.Ceiling(upcoming.start-elapsed):0);
        sb.Append("],\"herald\":[").Append(herald==null?0:herald.id).Append(',')
            .Append(focusId).Append(',').Append(bossKilled?1:0).Append(',')
            .Append(HasBoss?1:0).Append(']');
    }
}
