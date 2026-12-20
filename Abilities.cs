using System;
using System.Collections.Generic;
using System.Linq;

enum EffectKind { Rain, FireRing, Flames, Ram, Poison, IceRing, IceTrail, Shock, Pulse, Storm, Phantom, Revenge, FireLine, StormMark }

class Effect : Body {
    public EffectKind kind;
    public Fighter owner;
    public double endX,endY,radius,age,duration,next,power;
    public HashSet<int> struck=new HashSet<int>();

    // Trails and the ram use the actual segment travelled, clipped at map edges.
    public bool Contains(Body t){
        double dx=endX-x,dy=endY-y,len=dx*dx+dy*dy;
        double u=len==0?0:Math.Min(1,Math.Max(0,((t.x-x)*dx+(t.y-y)*dy)/len));
        double ax=t.x-x-u*dx,ay=t.y-y-u*dy;
        return ax*ax+ay*ay<=radius*radius;
    }
}

partial class Game {
    readonly List<Effect> effects=new List<Effect>();
    IEnumerable<Body> Targets { get {if(phase!=4)return mobs;
        return mobs.Count==0?(IEnumerable<Body>)party:party.Cast<Body>().Concat(mobs);} }

    static bool Visible(Body t){
        var p=t as Fighter;
        return t.hp>0 && (p==null || (!p.away && !p.Hidden));
    }
    Body Nearest(Fighter f,double range){
        Body best=null;
        foreach(var t in Targets){
            if(Ally(f,t)||!Visible(t))continue;
            double d=t.Dist(f);
            if(d<range&&Sight(f,t)){range=d;best=t;}
        }
        return best;
    }
    Effect Area(Fighter f,EffectKind kind,Body center,double radius,double duration,double power=0){
        var e=new Effect{kind=kind,owner=f,x=center.x,y=center.y,endX=center.x,endY=center.y,
            radius=radius,duration=duration,power=power*(phase==4&&kind!=EffectKind.Poison?Balance.ArenaAttack:1)};
        effects.Add(e);
        return e;
    }
    void Cast(Fighter f){
        if(f.hp<=0||f.away||f.frozen>0||f.boost>0)return;
        if(f.Hidden){f.active=0;return;}
        if(f.cooldown>0)return;
        switch(f.hero){
            case 0:
                if(f.path==2){
                    Line(f,EffectKind.Rain,Balance.InterceptLength,Balance.InterceptWidth,
                        Balance.RainTime+f.ExtraTime+Balance.Warning,Balance.RainDamage*f.CastPower).next=Balance.Warning;
                    break;
                }
                Body mark=Nearest(f,phase==4?1180:490);
                if(mark==null)return;
                Area(f,EffectKind.Rain,mark,Balance.RainRadius,Balance.RainTime+f.ExtraTime+Balance.Warning,
                     Balance.RainDamage*f.CastPower).next=Balance.Warning;
                break;
            case 1:
                if(f.path==2){
                    Line(f,EffectKind.FireLine,Balance.FireLength*(f.longCast?1+Balance.ExtraRadius:1),
                        Balance.FireWidth,Balance.FireLineTime,Balance.FireDamage*f.CastPower);
                    break;
                }
                Area(f,EffectKind.FireRing,f,Balance.FireRadius*(f.longCast?1+Balance.ExtraRadius:1),
                     Balance.FireTime,Balance.FireDamage*f.CastPower);
                break;
            case 2: f.active=Balance.BastionTime+f.ExtraTime;break;
            case 3:
                if(f.path==2)Area(f,EffectKind.Poison,f,Balance.VeilRange,Balance.VeilTime+f.ExtraTime,f.CastPower);
                else f.active=Balance.StealthTime+f.ExtraTime;
                break;
            case 4:
                if(f.path==2)Line(f,EffectKind.IceRing,Balance.IceLength*f.CastPower,Balance.IceWidth,.45,0);
                else Area(f,EffectKind.IceRing,f,Balance.IceRadius*f.CastPower,.45);
                break;
            case 5:
                if(f.path==2){
                    Body at=Nearest(f,phase==4?Balance.ArenaRange:Balance.HuntRange);
                    if(at==null){
                        double a=Math.Atan2(f.lastY,f.lastX);
                        at=new Body{x=f.x+Math.Cos(a)*Balance.MarkAhead,y=f.y+Math.Sin(a)*Balance.MarkAhead};
                        Dry(at,1);
                    }
                    Area(f,EffectKind.StormMark,at,Balance.StormMark,Balance.StormTime+f.ExtraTime,
                        Balance.StormDamage*f.CastPower);
                    break;
                }
                Area(f,EffectKind.Storm,f,Balance.StormRange,Balance.StormTime+f.ExtraTime,
                     Balance.StormDamage*f.CastPower);
                break;
        }
        if(phase==4&&f.firstAbility<0)f.firstAbility=elapsed;
        f.cooldown=f.CastCooldown;
    }
    void Dash(Fighter f){
        if(f.dash>0||f.frozen>0||f.hp<=0||f.away)return;
        if(f.Hidden)f.active=0;
        double a=Math.Atan2(f.dy,f.dx);
        if(Math.Abs(f.dx)+Math.Abs(f.dy)<.1)a=Math.Atan2(f.lastY,f.lastX);
        if(phase==4&&f.firstDash<0)f.firstDash=elapsed;
        f.boost=Balance.DashTime;
        f.guard=Math.Max(f.guard,Balance.DashGuard);
        f.dash=f.Cool;
        f.vx=Balance.DashSpeed*Math.Cos(a);
        f.vy=Balance.DashSpeed*Math.Sin(a);
        if(f.rank[Balance.Phantom]>0)Summon(f,a);
        double scale=f.DashPower;
        switch(f.hero){
            case 0:
                Body target=Nearest(f,phase==4?1180:490);
                if(target!=null)a=f.Angle(target);
                for(int i=-2;i<=2;i++){
                    double angle=a+i*.26;
                    shots.Add(new Bolt{owner=f,id=++serial,x=f.x,y=f.y,vx=Math.Cos(angle)*570,
                        vy=Math.Sin(angle)*570,life=.52,power=(phase==4?Balance.FanArena:Balance.FanDamage)*scale,pierce=1,crit=true});
                }
                break;
            case 1:
                Area(f,EffectKind.Flames,f,Balance.TrailWidth,Balance.TrailTime,Balance.TrailDamage*scale);
                break;
            case 2:
                f.retreatPending=f.Retreat;
                if(!f.Retreat)Area(f,EffectKind.Ram,f,Balance.RamRadius,Balance.DashTime,Balance.RamDamage*scale);
                break;
            case 3:
                Area(f,EffectKind.Poison,f,Balance.CloudRadius,Balance.CloudTime,scale);
                break;
            case 4:
                Area(f,EffectKind.IceTrail,f,Balance.TrailWidth,Balance.TrailTime+Balance.IceTrailRank*f.rank[19]);
                break;
            // The thunder wave is emitted when movement ends.
        }
    }
    void Summon(Fighter f,double direction){
        effects.RemoveAll(e=>e.kind==EffectKind.Phantom&&e.owner==f);
        int count=f.evolutions.Contains(Balance.Army)?2:1;
        for(int i=0;i<count;i++){
            var clone=Area(f,EffectKind.Phantom,f,Balance.PhantomRange,Balance.PhantomLife,
                           f.rank[Balance.Phantom]*Balance.PhantomDamage);
            double offset=count==1?0:(i==0?-28:28);
            clone.x=Clamp(f.x-offset*Math.Sin(direction),-Edge,Edge);
            clone.y=Clamp(f.y+offset*Math.Cos(direction),-Edge,Edge);
            Dry(clone,12);
        }
    }
    void PhantomShot(Effect clone){
        if(clone.next>=clone.duration||clone.age+1e-8<clone.next)return;
        clone.next+=Balance.PhantomInterval;
        Body target=null;
        double range=clone.radius;
        foreach(var t in Targets){
            if(Ally(clone.owner,t)||!Visible(t))continue;
            double distance=clone.Dist(t);
            if(distance<range&&Sight(clone,t)){range=distance;target=t;}
        }
        if(target==null)return;
        double angle=clone.Angle(target);
        double speed=Balance.ShotSpeed[clone.owner.hero];
        shots.Add(new Bolt{owner=clone.owner,id=++serial,x=clone.x,y=clone.y,
            vx=speed*Math.Cos(angle),vy=speed*Math.Sin(angle),power=clone.power,
            life=clone.radius/speed,secondary=true});
    }
    void Pulse(Fighter f,Body at,EffectKind kind,double radius,double power,HashSet<int> excluded=null){
        var e=Area(f,kind,at,radius,.32,power);
        AreaReaction(e);
        foreach(var t in Targets)
            if(!Ally(f,t)&&t.hp>0&&e.Contains(t)&&(excluded==null||excluded.Add(t.id)))Hit(f,t,e.power);
    }
    void Poison(Fighter f,Body t,double scale){
        // Only the strongest active poison ticks. Other attackers cannot take credit for a pending tick.
        if(t.venom>0){
            double current=t.source.PoisonRank*t.poisonScale;
            if(f.PoisonRank*scale<current||(f!=t.source&&f.PoisonRank*scale==current))return;
        }
        if(t.venom<=0||t.source!=f)t.tick=.35;
        t.venom=Balance.PoisonTime;t.source=f;t.poisonScale=scale;
    }
    void Burn(Fighter f,Body t){
        if(t.burn>0&&t.burner!=f)return;
        if(t.burn<=0)t.burnTick=Balance.EffectTick;
        t.burn=Balance.BurnTime;t.burner=f;
    }
    void Slow(Fighter f,Body t,double seconds){
        if(seconds<t.frost)return;
        t.frost=seconds;t.chiller=f;
    }
    void Freeze(Fighter f,Body t){
        Mob mob=t as Mob;
        if(t.immune>0||mob!=null&&mob.Heavy)return;
        t.frozen=mob==null?Balance.PlayerFreeze:Balance.FreezeTime;
        t.immune=t.frozen+Balance.Immunity;
        t.freezer=f;
        t.iceHits=null;
    }
    void IceHit(Fighter f,Body t){
        if(t.immune>0||t is Mob&&((Mob)t).Heavy)return;
        if(t.iceHits==null)t.iceHits=new Dictionary<int,Queue<double>>();
        Queue<double> hits;
        if(!t.iceHits.TryGetValue(f.id,out hits))t.iceHits[f.id]=hits=new Queue<double>();
        while(hits.Count>0&&elapsed-hits.Peek()>Balance.FreezeWindow)hits.Dequeue();
        hits.Enqueue(elapsed);
        if(hits.Count>=Balance.FreezeHits)Freeze(f,t);
    }
    void Strike(Effect e,Body t){
        var f=e.owner;
        switch(e.kind){
            case EffectKind.Rain: Hit(f,t,e.power,false,"Дождь стрел");break;
            case EffectKind.FireLine:
            case EffectKind.FireRing:
            case EffectKind.Flames:
                Hit(f,t,e.power,false,e.kind==EffectKind.FireLine?"Огненный рубеж":e.kind==EffectKind.FireRing?"Огненная нова":"Пылающий след");
                if(t.hp>0)Burn(f,t);
                break;
            case EffectKind.Ram:
                var player=t as Fighter;
                if((player==null||!player.Protected)&&!(t is Mob&&((Mob)t).Heavy)){
                    double a=Math.Atan2(f.vy,f.vx);
                    Push(t,a);
                }
                if(player==null)Hit(f,t,e.power);
                else Contact(f,player,e.power,"Таран");
                break;
            case EffectKind.Poison: Poison(f,t,e.power);break;
            case EffectKind.IceRing:
                if(t is Mob&&!((Mob)t).Heavy)Freeze(f,t);
                else Slow(f,t,Balance.IceSlow+f.ExtraTime);
                break;
            case EffectKind.IceTrail: Slow(f,t,Balance.IceTrailSlow);break;
        }
    }
    void UpdateEffects(double dt){
        // A ram can add a retaliation wave. Process only effects present at tick start.
        int count=effects.Count;
        for(int i=0;i<count;i++){
            var e=effects[i];
            Fighter f=e.owner;
            if(f.hp<=0||f.away)continue;
            bool first=e.age==0;
            e.age+=dt;
            if(e.kind==EffectKind.Pulse||e.kind==EffectKind.Shock||e.kind==EffectKind.Revenge)continue;
            if(e.kind==EffectKind.Phantom){
                PhantomShot(e);
                continue;
            }
            if(first&&(e.kind==EffectKind.FireLine||e.kind==EffectKind.StormMark||e.kind==EffectKind.Storm||e.kind==EffectKind.IceRing||e.kind==EffectKind.FireRing))AreaReaction(e);
            if(e.kind==EffectKind.StormMark){
                if(e.next<e.duration&&e.age+1e-8>=e.next){
                    e.next+=Balance.EffectTick;
                    var victim=Targets.Where(t=>!Ally(f,t)&&Visible(t)&&e.Contains(t)&&Sight(e,t))
                        .OrderBy(t=>e.Dist(t)).FirstOrDefault();
                    if(victim!=null){Hit(f,victim,e.power,false,"Грозовая метка");Arc(e,victim);}
                }
                continue;
            }
            if(e.kind==EffectKind.Storm){
                e.x=e.endX=f.x;e.y=e.endY=f.y;
                if(e.next<e.duration&&e.age+1e-8>=e.next){
                    e.next+=Balance.EffectTick;
                    var target=Nearest(f,e.radius);
                    if(target!=null){Hit(f,target,e.power,false,"Грозовой шторм");Arc(f,target);}
                }
                continue;
            }
            if(e.kind==EffectKind.Flames||e.kind==EffectKind.IceTrail||e.kind==EffectKind.Ram){
                if(e.age<Balance.DashTime+dt){e.endX=f.x;e.endY=f.y;AreaReaction(e);}
            }
            bool ring=e.kind==EffectKind.FireRing;
            bool once=ring||e.kind==EffectKind.FireLine||e.kind==EffectKind.Ram;
            if(e.kind==EffectKind.IceRing&&!first)continue;
            if(!once){
                if(e.kind==EffectKind.Flames||e.kind==EffectKind.IceTrail){
                    // Apply along the whole trail as the dash ends, then at fixed intervals.
                    if(first)e.next=Balance.DashTime;
                }
                if(e.next>=e.duration||e.age+1e-8<e.next)continue;
                e.next+=Balance.EffectTick;
            }
            foreach(var t in Targets){
                if(Ally(f,t)||t.hp<=0||!e.Contains(t))continue;
                if(ring){
                    double distance=e.Dist(t);
                    if(distance>e.radius*e.age/e.duration||distance<e.radius*(e.age-dt)/e.duration-24)continue;
                }
                if(once&&!e.struck.Add(t.id))continue;
                if(t.guard<=0)Strike(e,t);
            }
        }
        effects.RemoveAll(e=>e.age>=e.duration-1e-8||e.owner.hp<=0||e.owner.away);
    }
    void Arc(Body a,Body b){
        if(arcs.Count<36)arcs.Add(new int[]{(int)a.x,(int)a.y,(int)b.x,(int)b.y});
    }
}
