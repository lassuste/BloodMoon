using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

class ArenaWall:Body {
    public int w,h;
    public double sign;
    public bool Covers(double px,double py,int r){
        return Math.Abs(px-x)<w/2+r&&Math.Abs(py-y)<h/2+r;
    }
    // Clip the line segment to both slabs of the wall.
    static bool Slab(double p,double d,double r,ref double lo,ref double hi){
        if(d==0)return Math.Abs(p)<=r;
        double a=(-r-p)/d,b=(r-p)/d;
        lo=Math.Max(lo,Math.Min(a,b));hi=Math.Min(hi,Math.Max(a,b));
        return lo<=hi;
    }
    public bool Crosses(Body a,Body b){
        double lo=0,hi=1;
        return Slab(a.x-x,b.x-a.x,w/2,ref lo,ref hi)&&Slab(a.y-y,b.y-a.y,h/2,ref lo,ref hi);
    }
}

partial class Game {
    readonly List<ArenaWall> walls=new List<ArenaWall>();
    readonly List<Body> lava=new List<Body>();
    readonly Body center=new Body();
    double lavaTime,graveTime;
    void ResetField(){
        walls.Clear();lava.Clear();center.x=center.y=lavaTime=graveTime=0;
    }
    void SetupField(){
        ResetField();
        if(field!=Field.Coliseum&&field!=Field.Ruins)return;
        for(int i=0;i<4;i++){
            bool vertical=i%2==0;
            int sign=i<2?1:-1;
            walls.Add(new ArenaWall{x=vertical?sign*208:0,y=vertical?0:sign*208,
                w=vertical?38:152,h=vertical?152:38,sign=sign,hp=Balance.WallHealth});
        }
    }
    void ArenaSlide(Body b,double dx,double dy,int r,bool ram){
        int steps=1+(int)(Math.Max(Math.Abs(dx),Math.Abs(dy))/10);
        dx/=steps;dy/=steps;
        for(int i=0;i<steps;i++){
            if(ram&&field==Field.Ruins)walls.RemoveAll(w=>w.Covers(b.x+dx,b.y+dy,r));
            bool free=true;
            foreach(var wall in walls)if(wall.Covers(b.x+dx,b.y,r)){free=false;break;}
            if(free)b.x+=dx;
            free=true;
            foreach(var wall in walls)if(wall.Covers(b.x,b.y+dy,r)){free=false;break;}
            if(free)b.y+=dy;
        }
    }
    bool FieldProjectile(Bolt b,double dt){
        shotStart.x=b.x;shotStart.y=b.y;b.Step(dt);
        for(int i=0;i<walls.Count;i++){
            var wall=walls[i];
            if(!wall.Crosses(shotStart,b))continue;
            if(field==Field.Ruins&&(wall.hp-=b.power)<=0)walls.RemoveAt(i);
            return false;
        }
        return true;
    }
    void FieldTick(double dt){
        if(field==Field.Rift){
            double offset=Math.Min(195,Arena-zone)*Math.Min(1,elapsed/9);
            center.x=Math.Cos(elapsed*.29)*offset;center.y=Math.Sin(elapsed*.29)*offset;
        }
        if(walls.Count>0){
            // Withdraw the whole wall before the shrinking boundary can seal either exit.
            if(zone<365)walls.Clear();
            else if(field==Field.Coliseum)foreach(var wall in walls){
                double x=wall.x,y=wall.y;
                double shift=wall.sign*70*Math.Sin(elapsed*.85);
                if(wall.w<wall.h)wall.y+=Clamp(shift-y,-60*dt,60*dt);
                else wall.x+=Clamp(-shift-x,-60*dt,60*dt);
                if(party.Any(p=>p.hp>0&&wall.Covers(p.x,p.y,16))){wall.x=x;wall.y=y;}
            }
        }
        if(field==Field.Forge){
            lavaTime-=dt;
            if(lavaTime<=0){
                lava.Clear();lavaTime=Balance.LavaPeriod;
                if(zone>145){
                    double angle=rng.NextDouble()*Math.PI;
                    for(int i=0;i<3;i++){
                        double a=angle+i*Math.PI*2/3;
                        lava.Add(new Body{x=Math.Cos(a)*zone*.53,y=Math.Sin(a)*zone*.53});
                    }
                }
            }
            if(lavaTime<=Balance.LavaPeriod-Balance.WarningTime&&lavaTime>Balance.LavaPeriod-Balance.WarningTime-2)
                foreach(var f in party)if(f.hp>0&&lava.Any(l=>l.Dist(f)<Balance.LavaRadius))Hit(null,f,dt*Balance.LavaDps,false,"Лава");
        }
        if(field==Field.Cemetery&&(graveTime-=dt)<=0&&zone>145){
            graveTime=Balance.GravePeriod;
            for(int i=0;i<3&&mobs.Count<12;i++){
                double a=elapsed+i*2*Math.PI/3;
                var m=NewMob(0,zone*.86*Math.Cos(a),zone*.86*Math.Sin(a));
                if(party.Any(p=>p.hp>0&&p.Dist(m)<90))continue;
                m.summoned=true;mobs.Add(m);
            }
        }
    }
    void FieldState(StringBuilder sb){
        sb.Append(",\"center\":[").Append((int)center.x).Append(',').Append((int)center.y).Append("],\"walls\":[");
        foreach(var w in walls)sb.Append('[').Append((int)w.x).Append(',').Append((int)w.y).Append(',')
            .Append(w.w).Append(',').Append(w.h).Append(',').Append((int)(100*w.hp/Balance.WallHealth)).Append("],");
        Trim(sb);sb.Append("],\"lava\":[");
        double wait=lavaTime-(Balance.LavaPeriod-Balance.WarningTime);
        if(wait> -2)foreach(var l in lava)sb.Append('[').Append((int)l.x).Append(',').Append((int)l.y).Append(',')
            .Append(Balance.LavaRadius).Append(',').Append(Math.Max(0,(int)Math.Ceiling(wait*1000))).Append("],");
        Trim(sb);sb.Append(']');
    }
}
