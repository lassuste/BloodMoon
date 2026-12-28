using System;
using System.Collections.Generic;
using System.Linq;

class Beast:Pawn {
    public SpawnZone zone;
    public double danger;
    public Stronghold tower;
    public Body post;
    public Hunter anger;
    public int index;
    public double attack,windup,angle,orbit;
    public double attackAt=-10,attackAngle,windDuration;
    public Body strike;
}
class Missile:Body {
    public Pawn shooter;
    public int room,color,pierce;
    public double power,end;
    public bool split,basic;
    public HashSet<int> hits=new HashSet<int>();
}
class FieldEffect:Body {
    public Hunter owner;
    public int room,type,size;
    public double end,next,power;
}
partial class Dominion {
    readonly List<Missile> bolts=new List<Missile>();
    readonly List<FieldEffect> effects=new List<FieldEffect>();
    readonly List<int> contacts=new List<int>();
    object UnitView(Pawn p,Hunter viewer){
        var h=p as Hunter;
        var mob=p as Beast;
        return new {p.id,p.moving,p.facing,at=XY(p),p.room,hp=Seconds(p.hp),max=Seconds(p.max),
            weapon=h==null||h.Worn(0)==null?0:h.Heavy?2:1,
            weaponTier=h==null||h.Worn(0)==null?0:h.Worn(0).rarity,
            weaponKit=h==null||h.Worn(0)==null?0:h.Worn(0).kit,
            offhandKit=h==null?-1:h.Kit(1),
            outfit=h==null?null:new[]{h.Kit(2),h.Kit(3),h.Kit(4),h.Kit(5)},
            swing=(int)((clock-(h==null?mob.attackAt:h.attackAt))*1000),angle=h==null?mob.attackAngle:h.attackAngle,
            charge=mob!=null&&mob.windup>0?1-mob.windup/mob.windDuration:0,
            sprite=h==null?6+p.kind:h.Hero,name=h==null?"":h.seat.name,
            flag=h!=null?h.flag:mob.tower==null?-1:mob.tower.owner==null?-2:mob.tower.owner.flag,
            hit=p.flash>0,shield=h!=null&&h.block>0,wind=mob!=null&&mob.windup>0&&Visible(viewer,mob.room,mob.strike)?XY(mob.strike):null,
            dash=h!=null&&h.boost>0,cold=p.slow>0};
    }
    const double MobHealth=2.5,MobDamage=2;
    Beast SpawnBeast(Body center,int room,int i,int count,int kind){
        double a=i*Math.PI*2/count,r=room>0?75:128;
        var m=new Beast{room=room,id=++serial,post=center,x=center.x+r*Math.Cos(a),y=center.y+r*Math.Sin(a),
            angle=a,orbit=r,kind=kind,attack=.45+i*.08};
        m.hp=m.max=MobHealth*(room>0?30:42+Balance.MobHP[kind]*.65);
        beasts.Add(m);return m;
    }
    // Spawn zones only set a local population budget. Each monster has its own home and return time.
    static readonly int[] WildKinds={0,1,2,3,4,5,6,7,9,10};
    const int Crab=11,Moth=12;
    static readonly int[] FarmKinds={0,0,1,1,Crab,Crab,Moth};
    static double Danger(Body p){
        return Math.Max(0,1-p.Radius/4700);
    }
    void Populate(SpawnZone zone){
        double danger=Danger(zone);
        int count=zone.room>0?MoonRules.FarmCount:5+players.Count/4+(int)(11*danger*danger);
        for(int i=0;i<count;i++)if(!SpawnWild(zone))zone.pending.Add(1+rng.NextDouble()*4);
    }
    bool SpawnWild(SpawnZone zone){
        bool farm=zone.room>0;
        var owner=farm&&clock>0?players.Find(h=>Alive(h)&&h.room==zone.room):null;
        // Prefer a previously cleared approach. Keep the entrance and immediate
        // melee range safe. Fall back to the full field if nothing is explored yet.
        bool revisit=owner!=null&&rng.Next(4)!=0;
        for(int attempt=0;attempt<(revisit?38:18);attempt++){
            var point=At(zone.x+rng.Next(-zone.halfX,zone.halfX),zone.y+rng.Next(-zone.halfY,zone.halfY));
            if(farm){
                if(revisit&&attempt<20){
                    double a=rng.NextDouble()*Math.PI*2,r=rng.Next(365,650);
                    point=At(owner.x+r*Math.Cos(a),owner.y+r*Math.Sin(a));
                    if(Math.Abs(point.x)>zone.halfX||Math.Abs(point.y)>zone.halfY||!owner.FarmCharted(point))continue;
                }
                if(point.Dist(At(0,MoonRules.FarmDoor))<235)continue;
                if(beasts.Any(b=>b.room==zone.room&&b.hp>0&&point.Dist(b)<88))continue;
            }else{
                if(rocks.Any(b=>point.Dist(b)<95)||players.Any(h=>h.home.Dist(point)<330)||
                   towers.Any(t=>point.Dist(t)<305))continue;
            }
            if(!Volcano.Contains(point,zone.room,32))continue;
            if(clock>0&&players.Any(h=>Alive(h)&&h.room==zone.room&&h.Dist(point)<(farm?360:485)))continue;
            double danger=farm?0:Danger(point);
            int kind=farm?FarmKinds[rng.Next(FarmKinds.Length)]:WildKinds[rng.Next(WildKinds.Length)];
            if(!farm&&rng.NextDouble()<danger*.22)kind=rng.Next(2)==0?5:9;
            var m=SpawnBeast(point,zone.room,0,1,kind);
            m.zone=zone;m.danger=danger;m.x=point.x;m.y=point.y;
            m.angle=rng.NextDouble()*Math.PI*2;m.orbit=rng.Next(20,65);
            if(!farm)m.hp=m.max=MobHealth*(31+Balance.MobHP[kind]*.55)*(1+1.35*danger);
            return true;
        }
        return false;
    }
    void Replenish(){
        foreach(var m in beasts){
            if(m.hp>0||m.zone==null)continue;
            double delay=m.room>0?1+rng.NextDouble()*1.5:rng.Next(32,59)*.5*(1-.35*m.danger);
            m.zone.pending.Add(clock+delay);
        }
        beasts.RemoveAll(m=>m.hp<=0);
        foreach(var zone in zones){
            for(int i=zone.pending.Count-1;i>=0;i--){
                if(zone.pending[i]>clock)continue;
                if(SpawnWild(zone))zone.pending.RemoveAt(i);
                else zone.pending[i]=clock+1+rng.NextDouble()*4;
            }
        }
    }
    bool Clear(Body a,Body b,int room){
        if(room!=0)return true;
        double dx=b.x-a.x,dy=b.y-a.y,len=dx*dx+dy*dy;
        foreach(var o in rocks){
            if(Math.Abs(o.x-a.x)>Math.Abs(dx)+46||Math.Abs(o.y-a.y)>Math.Abs(dy)+46)continue;
            double u=len==0?0:Math.Min(1,Math.Max(0,((o.x-a.x)*dx+(o.y-a.y)*dy)/len));
            double x=o.x-a.x-u*dx,y=o.y-a.y-u*dy;
            if(x*x+y*y<45*45)return false;
        }
        return true;
    }
    void Walk(Pawn p,double dx,double dy){
        double x=p.x,y=p.y;
        p.x=Bound(x+dx,p.room==0?Edge:p.room>0?MoonRules.FarmX:365);
        p.y=Bound(y+dy,p.room==0?Edge:p.room>0?MoonRules.FarmY:225);
        if(p.room==0)foreach(var o in rocks){
            if(Math.Abs(o.x-p.x)>60||o.Dist(p)>=60)continue;
            double a=o.Angle(p);
            p.x=o.x+60*Math.Cos(a);p.y=o.y+60*Math.Sin(a);
        }
        Volcano.Constrain(p,p.room,16);
        dx=p.x-x;dy=p.y-y;
        p.moving=dx*dx+dy*dy>.001;
        if(p.moving)p.facing=Math.Abs(dx)>Math.Abs(dy)+.001?(dx>0?1:3):(dy>0?0:2);
    }
    static bool Hostile(Hunter h,Pawn target){
        var m=target as Beast;
        return target!=h&&target.hp>0&&h.room>=0&&target.room==h.room&&
            (m==null||m.tower==null||m.tower.owner!=h);
    }
    bool CanTarget(Hunter h,Pawn p){
        var enemy=p as Hunter;
        return Hostile(h,p)&&(enemy==null||enemy.hidden<=0)&&h.Dist(p)<=MoonRules.Sight&&Clear(h,p,h.room);
    }
    Pawn Aim(Hunter h){
        var enemy=players.Find(p=>p.id==h.target);
        if(enemy!=null&&CanTarget(h,enemy))return enemy;
        h.target=0;
        Pawn best=null;
        double range=530;
        foreach(var m in beasts){
            if(m.room!=h.room||Math.Abs(m.x-h.x)>range||m.Dist(h)>=range||!CanTarget(h,m))continue;
            best=m;range=m.Dist(h);
        }
        return best;
    }
    double Direction(Hunter h,Pawn target){
        return h.manual&&h.aimed?Math.Atan2(h.ay,h.ax):target!=null?h.Angle(target):h.dir;
    }
    IEnumerable<Pawn> NearbyEnemies(Hunter h,Body center,double radius){
        return beasts.Cast<Pawn>().Concat(players).Where(p=>Hostile(h,p)&&
            p.Dist(center)<=radius&&Clear(center,p,h.room)).ToList();
    }
    void Show(Body p,int room,int type,int size,double life,Hunter owner=null,double power=0){
        effects.Add(new FieldEffect{x=p.x,y=p.y,room=room,id=++serial,type=type,size=size,end=clock+life,owner=owner,power=power});
    }
    void Damage(Pawn from,Pawn victim,double amount,bool reflect=false){
        if(victim.hp<=0||from.room<0||victim.room!=from.room||victim.guard>0)return;
        var h=from as Hunter;
        var player=victim as Hunter;
        var mob=victim as Beast;
        if(h!=null){
            if(!Hostile(h,victim)||h.hp<=0)return;
            h.combat=MoonRules.Combat;
            if(h.curse>0)amount*=.9;
            if(victim.markUntil>clock&&victim.markedBy==h)amount*=h.Rank==5?1.65:1.35;
            if(mob!=null)mob.anger=h;
            if(player!=null){
                amount*=.48;
                if(contacts.Count==0||clock-contacts.Last()>8)contacts.Add((int)clock);
            }
        }
        if(player!=null){
            player.combat=MoonRules.Combat;
            if(player.block>0){
                bool parry=player.Skill==8;
                if(player.Rank>=4&&!reflect){
                    if(player.Skill==5)BurnTarget(player,from,5,2);
                    if(player.Skill==7)Chill(from,2);
                    if(parry)from.stun=Math.Max(from.stun,.5);
                    if(player.Skill==14)Show(player,player.room,4,94,1.1,player,3);
                }
                double response=amount*(.35+.14*player.Rank)+player.BasePower(1);
                amount*=parry?.1:player.Rank>=3?.36:.45;
                Show(player,player.room,parry?7:6,40,.25);
                if(!reflect&&player.Skill==5&&player.Rank==5&&player.counter<=0){
                    player.counter=2;
                    Show(player,player.room,6,150,.3);
                    foreach(var enemy in NearbyEnemies(player,player,150))Damage(player,enemy,response,true);
                }else if(!reflect&&(parry||player.Rank>=5))Damage(player,from,response,true);
                if(player.Skill==7&&player.Rank>=2||parry&&player.Rank>=2)player.counter=3;
                if(player.Skill==14){if(player.Rank==5)player.haste=2;from.slow=2;}
            }
            amount*=1-player.Reduction;
        }
        victim.flash=.13;victim.hp=Math.Max(0,victim.hp-amount);
        if(victim.hp>0)return;
        if(player!=null){
            if(h!=null){h.frags++;if(h.Skill==11&&h.Rank==5)h.haste=4;}
            Death(player,h==null?"Монстр":h.seat.name);
        }else if(h!=null)Reward(h,mob);
    }
    void Fire(Pawn from,double angle,double damage,double range,int color,int pierce=0,bool split=false,bool basic=false){
        double v=from is Hunter?610:285;
        bolts.Add(new Missile{id=++serial,x=from.x,y=from.y,shooter=from,room=from.room,color=color,
            vx=v*Math.Cos(angle),vy=v*Math.Sin(angle),power=damage,end=clock+range/v,pierce=pierce,split=split,basic=basic});
    }
    static void Chill(Pawn p,double duration){
        p.slow=Math.Max(p.slow,duration);
    }
    void Impact(Hunter h,Body center,int radius,double power,int type){
        Show(center,h.room,type,radius,.35);
        foreach(var p in NearbyEnemies(h,center,radius)){
            if(type==4)Chill(p,2);
            Damage(h,p,power);
        }
    }
    void Roll(Hunter h){
        if(h.dash>0||h.stun>0||h.boost>0)return;
        h.castFromBranch=false;h.dash=3.2;h.boost=.18;h.guard=.28;h.dashAngle=h.dir;
        if(h.room<0)return;
        if(h.Skill==2&&h.Rank>=2||h.Skill==17&&h.Rank==5)h.haste=1.5;
        if(h.Skill==6&&h.Rank>=2)h.counter=2;
        if(h.Skill==14&&h.Rank>=2)Show(h,h.room,4,85,2,h,4);
    }
    void Spell(Hunter h){
        bool directed=h.Skill!=5&&h.Skill!=7&&h.Skill!=8&&h.Skill!=9&&h.Skill!=10&&h.Skill!=14;
        if(h.room<0||h.cast>0||h.boost>0||h.stun>0)return;
        if(h.Worn(0)!=null&&directed&&h.manual&&!h.aimed)return;
        Pawn target=h.manual?null:Aim(h);
        double a=Direction(h,target);
        double range=h.manual?Math.Sqrt(h.ax*h.ax+h.ay*h.ay):target==null?230:h.Dist(target);
        range=Math.Min(500,range);
        var at=At(h.x+range*Math.Cos(a),h.y+range*Math.Sin(a));
        if(h.Worn(0)!=null&&directed&&!Clear(h,at,h.room))return;
        h.attackAt=clock;
        h.attackAngle=a;
        if(h.Worn(0)==null){
            h.cast=h.Cooldown;
            Impact(h,h,72,h.Attack*1.6,7);
            return;
        }
        int rank=h.Rank;
        double power=(34+h.BasePower(0)*2)*h.Strength;
        h.cast=h.Cooldown;
        Show(h,h.room,10+h.Hero,36,.23);
        switch(h.Skill){
            case 0: // Aimed shot
                Fire(h,a,power*1.65,660,0,rank>=3?1:0);
                if(rank>=4&&range>=240)Fire(h,a,power*.75,660,0);
                break;
            case 1:
                Show(at,h.room,1,82+rank*6,7,h,power*.3);
                if(rank==5)Show(At((at.x+h.x)/2,(at.y+h.y)/2),h.room,1,88,7,h,power*.3);
                break;
            case 2:
                if(rank>=4&&h.moving)h.dash=0;
                for(int i=-3;i<=3;i++)Fire(h,a+i*.21,power*(rank>=3?.85:.72),415,0);break;
            case 3:
                foreach(var p in NearbyEnemies(h,at,146)){
                    if(rank>=5&&p.burnUntil>clock)Damage(h,p,power);
                    BurnTarget(h,p,power*(rank>=3?.30:.24),rank>=2?3:2);
                }
                Impact(h,at,146,power,3);
                if(rank>=4)Show(at,h.room,3,95,2,h,power*.18);
                break;
            case 4:
                for(int i=1;i<=5;i++){
                    var point=At(h.x+i*65*Math.Cos(a),h.y+i*65*Math.Sin(a));
                    if(!Clear(h,point,h.room))break;
                    Show(point,h.room,3,44+rank*3,3,h,power*(rank>=3?.28:.22));
                    if(rank>=4&&i==5)Impact(h,point,104,power*.75,3);
                    if(rank==5){
                        var second=At(point.x-100*Math.Sin(a),point.y+100*Math.Cos(a));
                        if(Clear(h,second,h.room))Show(second,h.room,3,54,3,h,power*(rank>=3?.28:.22));
                    }
                }
                break;
            case 5:case 7:case 8:case 14:
                h.block=(h.Skill==8?.65:2.5)+rank*.22;break;
            case 6:case 17:
                h.castFromBranch=true;h.dashAngle=a;h.boost=.32;h.guard=.35;
                if(h.Skill==17&&rank>=3)h.dash=0;
                if(h.Skill==6&&rank==5)h.counter=3;
                break;
            case 9:
                if(rank>=4)Show(h,h.room,2,100,2,h,power*.27);
                h.hidden=2+rank*.35;h.haste=h.hidden+(rank==5?1.5:0);h.counter=h.hidden+1;break;
            case 10:
                Show(h,h.room,2,140,4,h,power*.32);break;
            case 11:
                h.haste=2;
                foreach(var p in NearbyEnemies(h,at,125)){
                    if(rank>=4)Chill(p,2);
                    Mark(h,p);Damage(h,p,power*(rank>=2&&p.hp<p.max*.45?2:1));
                }
                Show(at,h.room,7,125,.3);break;
            case 12:
                Fire(h,a,power*(rank>=3?1.65:1.45),640,4,rank>=2?2:0,rank==5);break;
            case 13:
                if(rank>=4)Impact(h,at,110,power*.55,4);
                Show(at,h.room,4,145+rank*10,3.5,h,power*.32);break;
            case 15:
                var hits=new HashSet<Pawn>();
                for(int jump=0;jump<2+rank;jump++){
                    var next=NearbyEnemies(h,at,jump==0?140:215).Where(p=>!hits.Contains(p)).OrderBy(p=>p.Dist(at)).FirstOrDefault();
                    if(next==null)break;
                    if(rank>=4&&jump==2)Impact(h,next,90,power*.5,5);
                    hits.Add(next);at=At(next.x,next.y);
                    Damage(h,next,power*(rank==5&&jump>0?1.4:1));Show(at,h.room,5,38,.3);
                }
                break;
            case 16:
                if(rank>=4)MarkStorm(h,at);
                Show(at,h.room,5,160,rank>=2?4:3,h,power*(rank>=3?.38:.30));break;
        }
    }
    void MarkStorm(Hunter h,Body center){
        foreach(var p in NearbyEnemies(h,center,160))Mark(h,p);
        Show(center,h.room,7,160,.4);
    }
    void Mark(Hunter h,Pawn p){p.markUntil=clock+(h.Skill==11&&h.Rank>=3?6:4);p.markedBy=h;}
    void BurnTarget(Hunter h,Pawn p,double power,double duration){
        if(p.burnUntil<=clock)p.nextBurn=clock+.5;
        p.burnOwner=h;p.burnPower=power;p.burnUntil=clock+duration;
    }
    void StatusStep(Pawn p){
        p.slow-=step;p.flash-=step;p.guard-=step;p.stun-=step;
        if(p.burnOwner!=null&&p.burnUntil>=clock&&clock>=p.nextBurn){
            p.nextBurn+=.5;
            if(p.burnOwner.room==p.room)Damage(p.burnOwner,p,p.burnPower);
        }
    }
    void HeroStep(Hunter h){
        if(clock>=h.refresh)Refresh(h);
        StatusStep(h);if(h.hp<=0)return;
        if(h.room>=0)h.hp=Math.Min(h.max,h.hp+step);
        h.cast-=step;h.dash-=step;h.shoot-=step;h.curse-=step;h.block-=step;
        h.hidden-=step;h.counter-=step;h.haste-=step;h.combat-=step;h.stale+=step;
        if(h.target!=0&&!players.Any(p=>p.id==h.target&&CanTarget(h,p)))h.target=0;
        if(h.seat.bot)Bot(h);
        else if(h.stale>.55){h.vx=h.vy=0;h.aimed=false;}
        if(h.stun>0)return;
        if(h.boost>0){
            Walk(h,step*735*Math.Cos(h.dashAngle),step*735*Math.Sin(h.dashAngle));
            h.boost-=step;
            if(h.boost<=0&&h.room>=0){
                if(h.castFromBranch&&h.Rank>=4){
                    if(h.Skill==6){
                        foreach(var p in NearbyEnemies(h,h,130))p.stun=Math.Max(p.stun,.8);
                    }else if(h.Skill==17)Show(h,h.room,5,115,2,h,7);
                }
                if(h.castFromBranch)Impact(h,h,130,38*h.Strength*(h.Heavy?1.25:1)*(h.Rank>=(h.Skill==17?2:3)?1.2:1),5);
                if(h.Skill==2&&h.Rank==5&&h.Worn(0)!=null)for(int j=-2;j<=2;j++)Fire(h,h.dir+Math.PI+j*.2,20,350,0);
            }
        }else{
            double speed=h.Speed*(h.haste>0?1.45:1)*(h.slow>0?.68:1);
            speed/=Math.Max(1,Math.Sqrt(h.vx*h.vx+h.vy*h.vy));
            Walk(h,h.vx*step*speed,h.vy*step*speed);
        }
        if(h.room<0){
            if(h.combat<=0)h.hp=Math.Min(h.max,h.hp+step*MoonRules.ShelterHPPerSecond);
            return;
        }
        if(h.shoot>0||h.hidden>0)return;
        Pawn target=h.manual?null:Aim(h);
        if(target==null&&(!h.manual||!h.aimed))return;
        double angle=Direction(h,target);
        bool unarmed=h.Worn(0)==null;
        int reach=unarmed?58:h.Hero==2?112:h.Hero==3?82:h.Hero==5?103:0;
        if(reach>0&&target!=null&&h.Dist(target)>reach)return;
        double power=h.Attack;
        if(h.counter>0&&h.Skill!=5){power*=1.65+h.Rank*.12;h.counter=0;}
        bool crit=rng.NextDouble()<.07;
        if(crit){power*=1.7;Show(h,h.room,7,30,.2);}
        h.shoot=h.Interval;
        h.attackAt=clock;
        h.attackAngle=angle;
        if(reach==0){
            Fire(h,angle,power,540,h.Hero,h.Heavy?1:0,false,true);
            return;
        }
        double arc=unarmed?.7:h.Hero==3?.94:1.55;
        foreach(var p in NearbyEnemies(h,h,reach).OrderBy(h.Dist)){
            if(Math.Cos(h.Angle(p)-angle)<Math.Cos(arc))continue;
            if(!unarmed&&h.Hero==3)BurnTarget(h,p,2,1.5);
            Damage(h,p,power);
            if(unarmed)break;
        }
    }
    void Projectiles(){
        int count=bolts.Count;
        for(int i=0;i<count;i++){
            var b=bolts[i];
            if(b.shooter.room!=b.room||clock>b.end||b.shooter.hp<=0){b.end=0;continue;}
            b.Step(step);
            if(b.room==0&&rocks.Any(r=>r.Dist(b)<45)){b.end=0;continue;}
            var h=b.shooter as Hunter;
            if(h==null){
                var m=(Beast)b.shooter;
                foreach(var victim in players)if(Enemy(m,victim)&&b.Dist(victim)<24){
                    Damage(m,victim,b.power);b.end=0;break;
                }
                continue;
            }
            foreach(var p in NearbyEnemies(h,b,25)){
                if(p.guard>0||!b.hits.Add(p.id))continue;
                if(!b.basic&&h.Skill==0&&h.Rank>=2)Mark(h,p);
                if(b.color==4&&p.guard<=0){
                    if(!b.basic&&h.Skill==12&&h.Rank>=4&&p.slow>0)p.stun=Math.Max(p.stun,.65);
                    Chill(p,1.3);
                }
                Damage(h,p,b.power);
                if(b.split){
                    b.split=false;
                    for(int j=-1;j<=1;j+=2){
                        Fire(h,Math.Atan2(b.vy,b.vx)+j*.26,b.power*.55,265,4);
                        Missile shard=bolts.Last();shard.x=b.x;shard.y=b.y;shard.hits.Add(p.id);
                    }
                }
                if(b.pierce--<=0){b.end=0;break;}
            }
        }
        bolts.RemoveAll(b=>b.end<=clock);
    }
    static bool Enemy(Beast m,Hunter h){
        return Alive(h)&&h.room==m.room&&h.hidden<=0&&(m.tower==null||m.tower.owner!=h);
    }
    static bool Ranged(Beast m){return m.kind==4||m.kind==6||m.kind==9||m.kind==Moth;}
    static int Reach(Beast m){return m.kind==5?100:m.kind==8?115:m.kind==2?68:m.kind==Crab?62:50;}
    void Pursue(Beast m){
        bool guard=m.tower!=null;
        double leash=guard?MoonRules.Leash:630;
        Hunter target=null;
        double range=double.MaxValue;
        foreach(var h in players){
            if(!Enemy(m,h)||Math.Abs(m.post.x-h.x)>leash||m.post.Dist(h)>leash)continue;
            double d=m.Dist(h);
            double alert=guard?(m.tower.Outpost?226:380):315+m.danger*60;
            if(d<range&&(m.anger==h||d<alert)){range=d;target=h;}
        }
        m.anger=target;m.attack-=step;
        if(target==null){
            m.windup=0;
            double a=m.angle+(guard?0:clock*.58);
            var pos=At(m.post.x+m.orbit*Math.Cos(a),m.post.y+m.orbit*Math.Sin(a));
            if(m.Dist(pos)>5)Advance(m,m.Angle(pos),120);
            return;
        }
        if(m.windup>0){
            m.windup-=step;
            if(m.windup>0)return;
            m.attackAt=clock;
            double damage=MobDamage*(m.room>0?3:guard?(m.tower.Outpost?4:7+3*(m.tower.guardLevel-1)):Balance.Contact[m.kind]*(.56+.58*m.danger));
            if(m.kind==9)
                foreach(var ally in beasts)if(ally.hp>0&&ally.room==m.room&&(ally.post==m.post||m.zone!=null&&ally.zone!=null&&m.Dist(ally)<175))ally.hp=Math.Min(ally.max,ally.hp+7);
            if(m.kind==6)Show(m.strike,m.room,8,86,3,null,damage*.45);
            else if(m.kind==9&&m.zone!=null){
                for(int i=-1;i<=1;i++)Fire(m,m.Angle(m.strike)+i*.24,damage*.64,490,8);
            }else if(m.kind==Moth)Fire(m,m.attackAngle,damage*.75,385,9);
            else if(Ranged(m))Fire(m,m.Angle(m.strike),damage,490,7);
            else{
                if(m.kind==5){
                    if(Region(m)==2)rocks.RemoveAll(r=>r.Dist(m.strike)<120);
                    double a=m.Angle(m.strike);
                    for(int i=0;i<10&&m.Dist(m.strike)>12;i++)Advance(m,a,480);
                }
                Show(m.strike,m.room,9,Reach(m),.26);
                foreach(var h in players)if(Enemy(m,h)&&h.Dist(m.strike)<=Reach(m)&&Clear(m,h,m.room)){
                    if(m.kind==10&&h.guard<=0)Chill(h,1.15);
                    Damage(m,h,damage);
                }
            }
            m.attack=guard?1.55:m.kind==Moth?2.15:1.48-.48*m.danger;return;
        }
        bool far=Ranged(m);
        if(range<(m.kind==Moth?262:far?390:m.kind==5?215:Reach(m))&&Clear(m,target,m.room)){
            if(m.attack<=0){
                m.strike=At(target.x,target.y);
                m.attackAngle=m.Angle(m.strike);
                m.windup=m.windDuration=m.kind==5||m.kind==8?.92:far?.63:m.kind==Crab?.52:.36;
            }else if(far&&m.Dist(m.post)<335)Advance(m,m.Angle(target)+1.85,50);
            return;
        }
        if(m.kind==3&&range>135&&m.attack<=0){
            double a=m.Angle(target);
            Walk(m,105*Math.Cos(a),105*Math.Sin(a));
            Show(m,0,4,35,.23);m.attack=.95;return;
        }
        double side=m.kind==1&&range>110?(m.id%2==0?.58:-.58):0;
        if(m.kind==Crab&&range>90)side=.68*Math.Sin(clock*4+m.id);
        if(m.kind==Moth)side=.52*Math.Sin(clock*2.7+m.id);
        double speed=m.kind==Crab?92:m.kind==Moth?112:Balance.MobSpeed[m.kind];
        Advance(m,m.Angle(target)+side,(speed+(guard?28:0))*(1+.36*m.danger)*(m.slow>0?.68:1));
    }
    void Advance(Pawn p,double a,double speed){Walk(p,Math.Cos(a)*step*speed,Math.Sin(a)*step*speed);}
    void BattleStep(){
        int count=beasts.Count;
        for(int i=0;i<count;i++){
            var m=beasts[i];
            if(m.hp<=0)continue;
            m.moving=false;StatusStep(m);
            if(m.hp<=0||m.stun>0)continue;
            if(m.anger!=null){Pursue(m);continue;}
            foreach(var h in players)if(h.room==m.room&&Math.Abs(h.x-m.x)<830&&Math.Abs(h.y-m.y)<830){
                Pursue(m);break;
            }
        }
        Projectiles();
        for(int i=effects.Count-1;i>=0;i--){
            var e=effects[i];
            var h=e.owner;
            if(e.end<clock||h!=null&&(h.room!=e.room||!Alive(h))){effects.RemoveAt(i);continue;}
            if(e.power==0||clock<e.next)continue;
            e.next=clock+.5;
            if(h==null){
                foreach(var p in players)if(Alive(p)&&p.room==e.room&&p.Dist(e)<=e.size)
                    Damage(new Pawn{room=e.room},p,e.power);
                continue;
            }
            foreach(var p in NearbyEnemies(h,e,e.size)){
                if(p.guard>0)continue;
                if(e.type==1&&h.Rank>=2)Chill(p,1.3);
                if(e.type==1&&h.Rank>=4)p.stun=Math.Max(p.stun,.9);
                if(e.type==2&&h.Skill==10&&h.Rank>=4)Chill(p,1);
                if(e.type==4)Chill(p,h.Rank==5?2.4:h.Rank>=3?1.7:1.3);
                if(e.type==2&&h.Rank>=2){
                    double stacks=h.Rank>=3&&p.burnOwner==h&&p.burnUntil>clock?Math.Min(e.power,p.burnPower+e.power*.1):e.power*.35;
                    BurnTarget(h,p,stacks,h.Rank==5?3:1);
                }
                Damage(h,p,e.power*(e.type==1?3:e.type==5&&h.Rank==5&&e.end-clock<=.51?3:1));
                if(e.type==1)e.end=0;
            }
        }
        Replenish();
    }
    Body Scout(Hunter h){
        foreach(var t in towers)if(Sees(h,t))h.discovered.Add(t);
        if(leader!=null&&leader!=h){
            var counter=h.discovered.OrderBy(h.Dist).FirstOrDefault();
            if(counter!=null)return counter;
        }
        var upgrade=h.discovered.Where(v=>v.owner==h&&!v.Maxed&&(v.stock>0||h.coins>=MoonRules.Cost[Math.Min(v.building,v.guardLevel)]||towers.All(b=>b.owner==h)))
            .OrderBy(v=>h.Dist(v)).FirstOrDefault();
        if(upgrade!=null)return upgrade;
        var objective=h.discovered.Where(v=>v.owner!=h).OrderBy(v=>h.Dist(v)).FirstOrDefault();
        if(objective!=null)return objective;
        // Search the approach to the centre, then the opposite edge and transverse routes.
        if(h.route==0)return At(0,0);
        if(h.route==1)return At(-h.home.x*.8,-h.home.y*.8);
        int index=(h.route-2)%16;
        int y=-3500+1000*(index/2);
        return At(index%4==0||index%4==3?-3650:3650,y);
    }
    void BotEquipment(Hunter h){
        var potion=h.bag.Find(i=>i.slot==9&&i.place!=-2);
        if(h.hp<h.max-30&&potion!=null&&clock>=h.potionReady)Inventory(h,new Command{name="drink",choice=potion.id});
        if(h.room==0){
            var drop=drops.Find(d=>d.room==0&&d.item!=null&&h.Dist(d)<92&&
                (d.item.slot==9||h.Upgrade(d.item)));
            if(drop!=null)Inventory(h,new Command{name="take",choice=drop.id});
        }
        if(h.combat>0)return;
        var upgrade=h.bag.Find(i=>i.place>=0&&h.Upgrade(i));
        if(upgrade!=null)Equip(h,upgrade,upgrade.Ring?h.WeakerRing:0);
        if(h.room>=0)return;
        if(h.forges<3&&h.ore>=8&&h.Worn(0)!=null&&h.Power(0)<h.level+2)
            Inventory(h,new Command{name="forge",choice=h.Worn(0).id});
        var old=h.bag.Find(i=>i.place>=0&&!i.starter&&i.slot!=9&&!h.Upgrade(i));
        if(old!=null)Inventory(h,new Command{name="sell",choice=old.id});
    }
    static Gear BotOffer(Hunter h){
        return h.shop.Find(i=>!i.lunar&&i.price<=h.gold&&(i.slot==9||h.Upgrade(i))&&
            Enumerable.Range(0,48).Any(cell=>Fits(h,i,cell)));
    }
    bool Evade(Hunter h,Body goal){
        double dx=0,dy=0;
        foreach(var b in bolts){
            if(b.room!=h.room||b.shooter==h||b.Dist(h)>150)continue;
            double vx=h.x-b.x,vy=h.y-b.y,speed=Math.Sqrt(b.vx*b.vx+b.vy*b.vy);
            if(speed==0||vx*b.vx+vy*b.vy<=0)continue;
            double offset=(vy*b.vx-vx*b.vy)/speed;
            if(Math.Abs(offset)>34)continue;
            double side=offset<0?-1:1;
            dx-=side*b.vy/speed;dy+=side*b.vx/speed;
        }
        foreach(var m in beasts){
            if(m.room!=h.room||m.windup<=0||m.anger!=h||m.Dist(h)>480)continue;
            double direction=m.Angle(h)+Math.PI/2;
            if(Ranged(m)&&m.kind!=6){
                dx+=Math.Cos(direction);dy+=Math.Sin(direction);
            }else if(h.Dist(m.strike)<Reach(m)+28){
                dx+=Math.Cos(m.Angle(h));dy+=Math.Sin(m.Angle(h));
            }
        }
        foreach(var e in effects)if(e.type==8&&h.Dist(e)<e.size+15){
            dx+=Math.Cos(e.Angle(h));dy+=Math.Sin(e.Angle(h));
        }
        if(Math.Abs(dx)+Math.Abs(dy)<.1)return false;
        if(h.Dist(goal)<140&&h.Dist(goal)>85){
            dx+=(goal.x-h.x)/55;dy+=(goal.y-h.y)/55;
        }
        h.dir=Math.Atan2(dy,dx);
        h.vx=Math.Cos(h.dir);h.vy=Math.Sin(h.dir);
        return true;
    }
    void Bot(Hunter h){
        h.think-=step;if(h.think>0)return;
        h.think=h.room==0?.12:.18;h.vx=h.vy=0;
        BotEquipment(h);
        Body goal;
        var orb=drops.Where(d=>d.xp>0&&d.room==h.room&&h.Dist(d)<=MoonRules.Sight&&Clear(h,d,h.room)).OrderBy(h.Dist).FirstOrDefault();
        if(h.points>0){
            int branch=Array.FindIndex(h.ranks,n=>n<MoonRules.Nodes&&MoonRules.SkillCost(n+1)<=h.coins);
            if(branch>=0)Inventory(h,new Command{name="learn",choice=branch,slot=h.ranks[branch]});
        }
        bool melee=h.Hero==2||h.Hero==3||h.Hero==5||h.Worn(0)==null;
        if(h.room<0){
            h.returning=false;
            if(h.combat>0||h.hp<h.max)return;
            var offer=BotOffer(h);
            if(offer!=null){
                goal=At(0,-118);
                if(h.Dist(goal)<90){
                    Inventory(h,new Command{name="buy",choice=offer.id});
                    return;
                }
            }else{
                goal=At(h.level<3?-255:255,0);
                if(h.Dist(goal)<70){UseDoor(h);return;}
            }
        }else if(h.room>0){
            if(h.level>=3||h.hp<h.max*.3){
                goal=At(0,MoonRules.FarmDoor);
                if(h.Dist(goal)<75){UseDoor(h);return;}
            }else if(orb!=null)goal=orb;
            else{
                goal=beasts.Where(m=>m.room==h.room&&m.hp>0).OrderBy(m=>h.Dist(m)).FirstOrDefault();
                if(goal==null)return;
                if(h.cast<=0)Spell(h);
                if(h.Dist(goal)<(melee?50:280))return;
            }
        }else{
            var foe=players.Find(p=>CanTarget(h,p)&&h.Dist(p)<480);
            h.target=foe==null?0:foe.id;
            goal=Scout(h);
            if(!(goal is Stronghold)&&h.Dist(goal)<160){h.route++;goal=Scout(h);}
            var owned=towers.Find(t=>t.owner==h&&h.Dist(t)<144);
            if(owned!=null){
                if(owned.stock>0&&h.Dist(owned)<=62)Improve(h,"chest");
                if(!owned.Maxed){
                    if(owned.stock>0)goal=owned;
                    int rank=Math.Min(owned.building,owned.guardLevel);
                    if(h.coins>=MoonRules.Cost[rank])Improve(h,owned.building<=owned.guardLevel?"fort":"guard");
                }
            }
            if(orb!=null&&owned==null&&h.Dist(goal)>150&&(h.level<11||h.Dist(orb)<175))goal=orb;
            var heal=drops.Where(d=>d.room==0&&d.item!=null&&d.item.slot==9&&h.Dist(d)<340&&Clear(h,d,0))
                .OrderBy(h.Dist).FirstOrDefault();
            if(h.hp<h.max-28&&heal!=null&&h.Dist(heal)>85)goal=heal;
            if(h.hp<h.max*.42&&h.Dist(h.home)<2700)h.returning=true;
            if(h.returning){
                goal=h.home;
                if(h.Dist(goal)<80){UseDoor(h);return;}
            }
            var mob=Aim(h);
            if(mob!=null){
                if(h.cast<=0)Spell(h);
                if(Evade(h,goal)){
                    if(h.dash<=0&&mob.Dist(h)<125)Roll(h);
                    return;
                }
                if(melee&&!h.returning&&h.Dist(mob)>50)goal=mob;
                if(!melee&&!h.returning&&h.Dist(mob)<(h.level<11?330:285)&&h.Dist(goal)>140){
                    double turn=Math.Sin(clock*.52)>0?1:-1;
                    h.dir=h.Angle(mob)+turn*Math.PI*(h.Dist(mob)<190?.72:.5);
                    if(h.dash<=0&&h.Dist(mob)<105)Roll(h);
                    h.vx=Math.Cos(h.dir);h.vy=Math.Sin(h.dir);return;
                }
            }
            if(h.Dist(goal)<(goal is Treasure?32:50))return;
            if(h.returning&&h.dash<=0){h.dir=h.Angle(goal);Roll(h);}
        }
        double a=h.Angle(goal);
        if(h.room==0)foreach(var o in rocks){
            if(o.Dist(h)>125)continue;
            double diff=h.Angle(o)-a;
            if(Math.Cos(diff)>0&&Math.Abs(Math.Sin(diff))*o.Dist(h)<67){
                a=h.Angle(o)+(Math.Sin(diff)>0?-1:1)*1.32;break;
            }
        }
        h.dir=a;h.vx=Math.Cos(a);h.vy=Math.Sin(a);
    }
}
