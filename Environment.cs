using System;
using System.Collections.Generic;
using System.Text;

enum Reaction { Fire, Blast, Gas, Trap, Shock, Shards, Steam, Ice, Grave, Meteor, Doom, Ruin }
enum Element { Impact, Fire, Ice, Lightning }
class Hazard:Body {
    public Reaction kind;
    public int cell,radius;
    public double warning,life;
    public readonly HashSet<int> struck=new HashSet<int>();
}

partial class Fighter {
    public double interactWait;
    public bool covered,mire;
}

partial class Game {
    Terrain land;
    public static int? fixedSeed;
    readonly List<Hazard> hazards=new List<Hazard>();
    readonly Dictionary<int,Hazard> byCell=new Dictionary<int,Hazard>();
    static int Cell(Body b){return Terrain.Cell(b.x,b.y);}
    static int RadiusOf(Body b){return b is Fighter?15:b is Mob&&((Mob)b).Heavy?28:12;}
    void StartMap(){
        Edge=HuntEdge();land=new Terrain(seed,Edge);
        land.ramImpact=c=>React(c,Element.Impact);
    }
    void ClearMap(){
        ClearClassic();ResetEvents();
        land=null;hazards.Clear();byCell.Clear();
        foreach(var f in party){f.interactWait=0;f.covered=f.mire=false;}
    }
    void Travel(Body b,double dt,bool ram=false){
        if(land==null){
            if(walls.Count>0){
                b.flash-=dt;b.guard-=dt;ArenaSlide(b,b.vx*dt,b.vy*dt,RadiusOf(b),ram);return;
            }
            b.Step(dt);b.x=Clamp(b.x,-Edge,Edge);b.y=Clamp(b.y,-Edge,Edge);
            return;
        }
        b.flash-=dt;b.guard-=dt;
        land.Slide(b,b.vx*dt,b.vy*dt,RadiusOf(b),ram);
    }
    bool Sight(Body from,Body to){if(land!=null)return land.Clear(from,to,0);
        if(field==Field.Coliseum)foreach(var wall in walls)if(wall.Crosses(from,to))return false;
        return true;}
    void Push(Body b,double angle){
        double dx=Math.Cos(angle)*Balance.Push,dy=Math.Sin(angle)*Balance.Push;
        if(land!=null)land.Slide(b,dx,dy,RadiusOf(b));
        else if(walls.Count>0)ArenaSlide(b,dx,dy,RadiusOf(b),false);
        else {b.x=Clamp(b.x+dx,-Edge,Edge);b.y=Clamp(b.y+dy,-Edge,Edge);}
    }
    void Dry(Body b,int radius){
        if(land!=null)land.Place(b,radius);
    }
    bool Cover(Fighter f){
        if(land.cells[Cell(f)]==Tile.Bush)return true;
        foreach(var h in hazards)if(h.kind==Reaction.Steam&&h.Dist(f)<=h.radius)return true;
        return false;
    }
    bool Mud(Body b){
        return land!=null&&land.cells[Cell(b)]==Tile.Bog&&!land.frozen[Cell(b)];
    }
    static Element Affinity(Fighter f){
        if(f.hero==4)return Element.Ice;
        if(f.hero==5)return Element.Lightning;
        if(f.hero==1||f.rank[Balance.Flame]>0)return Element.Fire;
        return Element.Impact;
    }
    readonly Body shotStart=new Body();
    bool Projectile(Bolt b,double dt){
        if(land==null)return FieldProjectile(b,dt);
        double dx=b.vx*dt,dy=b.vy*dt;
        int n=(int)(Math.Max(Math.Abs(dx),Math.Abs(dy))/6)+1;
        for(int i=0;i<n;i++){
            shotStart.x=b.x;shotStart.y=b.y;
            b.x+=dx/n;b.y+=dy/n;
            if(Math.Abs(b.x)>Edge||Math.Abs(b.y)>Edge)return false;
            int c=Cell(b);
            char k=land.cells[c];
            bool solid=Tile.Solid(k);
            if(Cell(shotStart)!=c&&!land.Clear(shotStart,b,0,c))return false;
            if(!b.enemy&&!b.secondary&&(k!=Tile.Floor||byCell.ContainsKey(c))&&k!=Tile.Portal&&k!=Tile.Grave&&k!=Tile.Trap){
                Element element=Affinity(b.owner);
                if(k==Tile.Fragile&&element==Element.Impact&&!land.frozen[c])return false;
                if(solid||Math.Abs(b.x-Terrain.X(c))<27&&Math.Abs(b.y-Terrain.Y(c))<27)
                    React(c,element);
            }
            if(solid)return false;
        }
        return true;
    }
    void AreaReaction(Effect e){
        if(land==null)return;
        Element element;
        switch(e.kind){
            case EffectKind.FireLine:case EffectKind.FireRing:case EffectKind.Flames:element=Element.Fire;break;
            case EffectKind.IceRing:case EffectKind.IceTrail:element=Element.Ice;break;
            case EffectKind.StormMark:case EffectKind.Storm:case EffectKind.Shock:element=Element.Lightning;break;
            case EffectKind.Ram:element=Element.Impact;break;
            default:return;
        }
        int a=Terrain.Cell(Math.Min(e.x,e.endX)-e.radius,Math.Min(e.y,e.endY)-e.radius);
        int b=Terrain.Cell(Math.Max(e.x,e.endX)+e.radius,Math.Max(e.y,e.endY)+e.radius);
        int w=Terrain.Width;
        var point=new Body();
        for(int j=a/w;j<=b/w;j++)for(int i=a%w;i<=b%w;i++){
            int c=i+j*w;
            char k=land.cells[c];
            if(k==Tile.Portal||k==Tile.Grave||k==Tile.Trap||k==Tile.Floor&&!byCell.ContainsKey(c))continue;
            // A storm conducts through wet tiles without opening every cache in its radius.
            if((e.kind==EffectKind.Storm||e.kind==EffectKind.StormMark)&&k!=Tile.Water&&k!=Tile.Bog)continue;
            point.x=Terrain.X(c);point.y=Terrain.Y(c);
            if(e.Contains(point))React(c,element);
        }
    }
    // A client may only request the object currently offered by the server.
    int Nearby(Fighter f){
        if(land==null||phase!=2||f.hp<=0||f.away||f.frozen>0||f.boost>0)return -1;
        int range=f.hero==0?Balance.RangerReach:Balance.Reach;
        int a=Terrain.Cell(f.x-range,f.y-range),b=Terrain.Cell(f.x+range,f.y+range);
        int w=Terrain.Width,best=-1;
        double distance=range*range;
        var point=new Body();
        for(int j=a/w;j<=b/w;j++)for(int i=a%w;i<=b%w;i++){
            int cell=j*w+i;
            char k=land.cells[cell];
            if(k==Tile.Floor||k==Tile.Tree||k==Tile.Rock||k==Tile.Wall)continue;
            Element element=Affinity(f);
            bool site=k==Tile.Refuge||k==Tile.Altar||k==Tile.Shrine||k==Tile.Chest;
            if(!site&&byCell.ContainsKey(cell)&&!land.frozen[cell])continue;
            if(land.frozen[cell]&&(k==Tile.Water||k==Tile.Bog)&&element!=Element.Fire)continue;
            if(k==Tile.Bush&&element!=Element.Fire)continue;
            if(k==Tile.Fragile&&!land.frozen[cell]&&element!=Element.Ice)continue;
            if((k==Tile.Bog||k==Tile.Water)&&element!=Element.Ice&&element!=Element.Lightning&&
                !(element==Element.Fire&&(k==Tile.Bog||land.frozen[cell])))continue;
            point.x=Terrain.X(cell);point.y=Terrain.Y(cell);
            double dx=point.x-f.x,dy=point.y-f.y,d=dx*dx+dy*dy;
            if(k==Tile.Altar&&f.pact!=Pact.None||k==Tile.Shrine&&(f.usedShrine||f.marks.Count==0))continue;
            bool local=k==Tile.Portal||site;
            if(d>distance||local&&d>Balance.Reach*Balance.Reach)continue;
            if(!land.Clear(f,point,0,cell))continue;
            if(k==Tile.Fragile&&!land.frozen[cell]&&d>Balance.Reach*Balance.Reach)continue;
            best=cell;distance=d;
        }
        return best;
    }
    void Interact(Fighter f,int c){
        if(c<0||f.interactWait>0||Nearby(f)!=c)return;
        if(land.cells[c]==Tile.Altar||land.cells[c]==Tile.Refuge)return;
        if(land.cells[c]==Tile.Shrine){Cleanse(f);return;}
        if(land.cells[c]==Tile.Chest){OpenChest(c);f.interactWait=Balance.InteractionTime;return;}
        if(land.cells[c]==Tile.Portal){
            int index=Array.IndexOf(land.portals,c);
            if(index<0)return;
            int to=land.portals[3-index];
            var dest=new Body{x=Terrain.X(to),y=Terrain.Y(to)};
            if(!land.Fits(dest.x,dest.y,15,true)||hazards.Exists(h=>h.Dist(dest)<h.radius+15)||
                mobs.Exists(m=>m.hp>0&&m.Dist(dest)<60))return;
            f.x=dest.x;f.y=dest.y;f.interactWait=Balance.PortalTime;
            return;
        }
        React(c,land.frozen[c]&&land.cells[c]!=Tile.Water&&land.cells[c]!=Tile.Bog?Element.Impact:Affinity(f));
        f.interactWait=Balance.InteractionTime;
    }
    void ZoneAt(int c,Reaction kind,int radius,double life){
        if(hazards.Count>=Balance.ZoneLimit||byCell.ContainsKey(c))return;
        var h=new Hazard{cell=c,x=Terrain.X(c),y=Terrain.Y(c),kind=kind,radius=radius,life=life,
            warning=kind==Reaction.Ice||kind==Reaction.Steam?0:Balance.WarningTime};
        hazards.Add(h);byCell.Add(c,h);
        if(kind==Reaction.Ice)land.Freeze(c,true);
    }
    void EndZone(Hazard h){
        byCell.Remove(h.cell);hazards.Remove(h);
        if(h.kind!=Reaction.Ice)return;
        land.Freeze(h.cell,false);
        if(land.cells[h.cell]!=Tile.Water)return;
        foreach(var p in party)Rescue(h,p,15);
        foreach(var m in mobs)Rescue(h,m,RadiusOf(m));
        foreach(var g in gems)Rescue(h,g,3);
        foreach(var d in drops)Rescue(h,d,4);
        foreach(var l in lures)Rescue(h,l,4);
    }
    void Rescue(Hazard thaw,Body b,int radius){
        int extent=Terrain.Size/2+radius;
        if(Math.Abs(thaw.x-b.x)<=extent&&Math.Abs(thaw.y-b.y)<=extent&&!land.Fits(b.x,b.y,radius))
            Dry(b,radius);
    }
    void React(int c,Element element){
        if(land==null)return;
        char k=land.cells[c];
        Hazard old;
        if(byCell.TryGetValue(c,out old)){
            bool ice=old.kind==Reaction.Ice;
            if(ice&&element==Element.Fire||old.kind==Reaction.Fire&&element==Element.Ice){
                EndZone(old);ZoneAt(c,Reaction.Steam,85,2);return;
            }
            if(ice&&element==Element.Impact&&(k==Tile.Fragile||k==Tile.Crystal||k==Tile.Barrel)){
                EndZone(old);land.Remove(c);ZoneAt(c,Reaction.Shards,104,.45);
                if(k==Tile.Crystal)Treasure(c);
            }else if(old.kind==Reaction.Gas&&element==Element.Fire){
                EndZone(old);ZoneAt(c,Reaction.Blast,112,.45);
            }
            return;
        }
        if(element==Element.Ice&&(k==Tile.Water||k==Tile.Bog||k==Tile.Fragile||k==Tile.Crystal||k==Tile.Barrel)){
            ZoneAt(c,Reaction.Ice,40,Balance.IceTime);return;
        }
        if(k==Tile.Water||k==Tile.Bog){
            if(element==Element.Lightning)ZoneAt(c,Reaction.Shock,112,2);
            if(element==Element.Fire&&k==Tile.Bog)ZoneAt(c,Reaction.Blast,110,.45);
            return;
        }
        if(k==Tile.Bush&&element==Element.Fire){
            land.Remove(c);ZoneAt(c,Reaction.Fire,87,3);
        }else if(k==Tile.Barrel){
            land.Remove(c);ZoneAt(c,Reaction.Blast,115,.45);
        }else if(k==Tile.Mushroom){
            land.Remove(c);
            if(element==Element.Fire)ZoneAt(c,Reaction.Blast,112,.45);
            else ZoneAt(c,Reaction.Gas,95,3);
        }else if(k==Tile.Grave){
            land.Remove(c);ZoneAt(c,Reaction.Grave,85,.3);
        }else if(k==Tile.Trap){
            land.Remove(c);ZoneAt(c,Reaction.Trap,76,.6);
        }else if(k==Tile.Crystal){
            land.Remove(c);Treasure(c);
        }else if(k==Tile.Fragile&&element==Element.Impact)land.Remove(c);
    }
    void Treasure(int c){
        gems.Add(new Gem{id=++serial,x=Terrain.X(c),y=Terrain.Y(c),value=Balance.CacheXP});
    }
    void EnvironmentTick(double dt){
        if(land==null)return;
        for(int i=hazards.Count-1;i>=0;i--){
            Hazard h=hazards[i];
            if(h.warning>0){h.warning=Countdown(h.warning,dt);continue;}
            if(h.kind==Reaction.Ruin&&land.cells[h.cell]==Tile.Fragile)land.Remove(h.cell);
            if(h.kind==Reaction.Grave){
                if(mobs.Count<MonsterLimit)mobs.Add(NewMob(0,h.x,h.y));
                EndZone(h);continue;
            }
            if(h.kind!=Reaction.Ice&&h.kind!=Reaction.Steam){
                foreach(var f in party)HazardHit(h,f);
                foreach(var m in mobs)HazardHit(h,m);
            }
            h.life=Countdown(h.life,dt);
            if(h.life==0)EndZone(h);
        }
    }
    void HazardHit(Hazard h,Body t){
        if((h.kind==Reaction.Doom||h.kind==Reaction.Ruin)&&t is Mob&&((Mob)t).type==Balance.Herald)return;
        if(t.hp<=0||t.guard>0||h.Dist(t)>h.radius||!Sight(h,t)||!h.struck.Add(t.id))return;
        // The environment is neutral. It neither credits the activator nor triggers combat procs.
        Hit(null,t,t is Mob?Balance.HazardMob:Balance.HazardHero);
        if(t is Fighter)t.guard=Math.Max(t.guard,.6);
        else if(h.kind==Reaction.Trap)t.frost=Math.Max(t.frost,1.5);
    }
    void MapState(StringBuilder sb){
        sb.Append(",\"seed\":").Append(seed).Append(",\"zones\":[");
        foreach(var h in hazards)sb.Append('[').Append(h.cell).Append(',').Append((int)h.kind)
            .Append(',').Append(h.radius).Append(',').Append((int)Math.Ceiling(h.warning*1000))
            .Append(',').Append((int)Math.Ceiling(h.life*1000)).Append("],");
        Trim(sb);sb.Append(']');
    }
}
