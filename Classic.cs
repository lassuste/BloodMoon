using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

partial class Fighter {
    public int weapon,exchange,path;
    public double visited,sealAt,spentAt,retreat;
    public bool retreatPending;
    public bool Retreat{get{return hero==2&&path==2;}}
    public bool Seal{get{return sealAt>=0&&weapon==0;}}
    public double WeaponDelay{get{return weapon==2?Balance.HeavyDelay:1;}}
    public void ResetClassic(){
        ResetTrial();visited=sealAt=spentAt=-1;weapon=exchange=path=0;retreat=0;retreatPending=false;
    }
}

partial class Game {
    bool armory=true,workshop=true,paths=true;
    int refuge=-1;
    readonly List<Body> seals=new List<Body>();
    bool Forge{get{return mode==Mode.Classic&&workshop&&supplies;}}
    bool Arms{get{return mode==Mode.Classic&&armory;}}
    bool PathOpen(Fighter p){
        return mode==Mode.Classic&&paths&&p.path==0&&p.level>=Balance.PathLevel;
    }
    void ClearClassic(){refuge=-1;seals.Clear();}
    static Body Site(int c){return new Body{x=Terrain.X(c),y=Terrain.Y(c)};}
    void PlaceClassic(){
        ClearClassic();
        if(!Arms&&!Forge&&!CryptEnabled)return;
        // Don't perturb scheduled hunts or the combat RNG in paired runs.
        var random=new Random(seed^0x62bd);
        var sites=Enumerable.Range(0,Terrain.Count).Where(c=>{
            int x=Terrain.X(c),y=Terrain.Y(c),d=x*x+y*y;
            return d>430*430&&d<1050*1050&&land.cells[c]==Tile.Floor&&c!=altarCell&&c!=moonAltarCell&&
                timeline.All(e=>e.cell!=c)&&new[]{1,-1,Terrain.Width,-Terrain.Width}.Count(k=>!land.Blocked(c+k))>=3;
        }).OrderBy(c=>random.Next()).ToList();
        Func<int,int> region=c=>Terrain.Region(Terrain.X(c),Terrain.Y(c));
        // A non-ruins clearing is the fallback if a future prefab seals the ruins.
        refuge=sites.OrderBy(c=>land.regions[region(c)]==3?0:1)
            .First(c=>party.All(p=>land.Reachable(Cell(p),c)));
        land.Put(refuge,Tile.Refuge);
        if(!Arms)return;
        int count=Math.Max(Balance.SealMinimum,(party.Count+Balance.SealPerPlayers-1)/Balance.SealPerPlayers);
        int start=random.Next(4);
        for(int i=0;i<count;i++){
            int quadrant=start^new[]{0,3,1,2}[i];
            int cell=sites.Where(c=>c!=refuge&&region(c)==quadrant)
                .OrderBy(c=>Site(c).Dist(Site(refuge))<360?1:0).First();
            seals.Add(Site(cell));
        }
    }
    void ClassicTick(){
        if(refuge<0)return;
        foreach(var f in party)if(!f.away&&f.hp>0&&f.visited<0&&f.Dist(Site(refuge))<=Balance.Reach)f.visited=elapsed;
        for(int i=seals.Count-1;i>=0;i--){
            var at=seals[i];
            var first=party.Where(f=>!f.away&&f.hp>0&&f.sealAt<0&&f.Dist(at)<Balance.SealRadius&&Sight(f,at))
                .OrderBy(f=>f.Dist(at)).FirstOrDefault();
            if(first==null)continue;
            first.sealAt=elapsed;seals.RemoveAt(i);
        }
    }
    static double AttackRange(Fighter f,bool duel){
        return (duel?Balance.ArenaRange:Balance.HuntRange)*(f.weapon==1?Balance.SpreadRange:1);
    }
    Effect Line(Fighter f,EffectKind kind,double length,double radius,double life,double power){
        Body target=Nearest(f,phase==4?Balance.ArenaRange:Balance.HuntRange);
        double angle=target!=null?f.Angle(target):Math.Atan2(f.lastY,f.lastX);
        var e=Area(f,kind,f,radius,life,power);
        e.endX+=length*Math.Cos(angle);e.endY+=length*Math.Sin(angle);
        return e;
    }
    // A read-only quote and a commit use the same slot calculation, under the game lock.
    string Trade(Fighter f,int recipe,bool commit){
        if(!Forge)return "Мастерская закрыта";
        if(f.exchange!=0)return "Обмен уже сделан";
        if(recipe==2&&!curses)return "Метки отключены";
        Item before=recipe==1?Item.Health:Item.Bait,after=recipe==1?Item.Speed:Item.Scroll;
        int from=Array.IndexOf(f.slots,before);
        if(from<0||f.charges[from]<1)return recipe==1?"Нужно зелье здоровья":"Нужна приманка";
        int to=Array.FindIndex(f.slots,k=>k==after);
        if(to<0||f.charges[to]>=Balance.MaxCharges)to=Array.IndexOf(f.slots,Item.Empty);
        if(to<0&&f.charges[from]==1)to=from;
        if(to<0)return "Нет места для результата";
        if(commit){
            if(--f.charges[from]==0)f.slots[from]=Item.Empty;
            f.slots[to]=after;f.charges[to]++;
            f.exchange=recipe;f.inventoryVersion++;
        }
        return "";
    }
    string ChooseClassic(Fighter p,Command cmd){
        int n=cmd.choice;
        if(mode!=Mode.Classic||cmd.round!=round||p.hp<=0||p.away||n<1||n>2)return "Выбор недоступен";
        if(cmd.name=="exit"&&p.room!=null&&phase==2){
            EndTrial(p,Trial.Exit);return "Попытка потрачена";
        }
        if(cmd.name=="relic"&&p.trial==Trial.Won&&p.relic==0&&(phase==2||phase==3)){
            p.relic=n;return "Реликвия выбрана";
        }
        if(cmd.name=="path"&&(phase==2||phase==3)&&PathOpen(p)){
            p.path=n;return "Направление выбрано";
        }
        if(phase!=2||refuge<0||cmd.slot!=refuge||Nearby(p)!=refuge)return "Подойдите к убежищу";
        if(p.interactWait>0)return "Дождитесь взаимодействия";
        if(cmd.version!=p.inventoryVersion)return "Запасы изменились · проверьте выбор";
        if(p.visited<0)p.visited=elapsed;
        if(cmd.name=="crypt")return EnterTrial(p);
        if(cmd.name=="weapon"){
            if(!Arms||p.weapon!=0)return "Покупка недоступна";
            if(!p.Seal)return "Нужна печать";
            p.weapon=n;p.spentAt=elapsed;p.inventoryVersion++;
        }else if(cmd.name=="trade"){
            string error=Trade(p,n,true);
            if(error!="")return error;
        }else return "Выбор недоступен";
        p.interactWait=Balance.InteractionTime;
        return cmd.name=="weapon"?"Оружие получено":"Обмен выполнен";
    }
    void BotChoice(Fighter f,string key,int n){
        ChooseClassic(f,new Command{name=key,choice=n,slot=refuge,version=f.inventoryVersion,round=round});
    }
    Body ClassicGoal(Fighter f){
        if(mode!=Mode.Classic)return null;
        if(PathOpen(f))BotChoice(f,"path",(seed^f.id)%3==0?1:2);
        if(f.trial==Trial.Won&&f.relic==0)BotChoice(f,"relic",f.hero%2+1);
        if(refuge<0||time<2)return null;
        bool attempt=CanEnter(f)&&f.level>=Balance.PathLevel&&f.hp>=f.max*Balance.BotTrialHP;
        int trade=f.marks.Count>0&&Trade(f,2,false)==""?2:f.hp>f.max*Balance.BotSupplyHP&&Trade(f,1,false)==""?1:0;
        if(f.Seal||trade!=0||attempt){
            if(Nearby(f)==refuge){
                if(f.Seal)BotChoice(f,"weapon",f.hero==1||f.hero==2?1:2);
                else if(trade!=0)BotChoice(f,"trade",trade);
                else f.requestTrial=true;
            }
            return Site(refuge);
        }
        if(f.sealAt<0&&f.hp>f.max*Balance.BotSealHP&&time>10)return seals.OrderBy(s=>s.Dist(f)).FirstOrDefault();
        return null;
    }
    void ClassicState(StringBuilder sb){
        if(mode!=Mode.Classic)return;
        sb.Append(",\"classic\":{\"site\":").Append(refuge).Append(",\"crypt\":").Append(CryptEnabled?1:0)
            .Append(",\"gate\":").Append(Balance.CryptGate).Append(",\"seconds\":").Append(Balance.CryptSeconds)
            .Append(",\"seals\":[");
        foreach(var s in seals)sb.Append(Cell(s)).Append(',');
        Trim(sb);sb.Append("],\"level\":").Append(Balance.PathLevel).Append('}');
    }
    string ClassicPlayer(Fighter f){
        if(mode!=Mode.Classic)return "null";
        var s=new StringBuilder();
        s.Append("{\"weapon\":").Append(f.weapon).Append(",\"trade\":").Append(f.exchange)
         .Append(",\"seal\":").Append(f.Seal?1:0).Append(",\"path\":").Append(f.path)
         .Append(",\"ready\":").Append(PathOpen(f)?1:0).Append(",\"guard\":").Append((int)(f.retreat*1000));
        s.Append(",\"trial\":").Append((int)f.trial).Append(",\"relic\":").Append(f.relic)
         .Append(",\"left\":").Append((int)Math.Ceiling(f.trialLeft*1000)).Append(",\"used\":").Append(f.relicUsed?1:0)
         .Append(",\"saved\":").Append((int)Math.Round(f.saved*100)).Append(",\"sprint\":").Append((int)(f.sprint*1000));
        if(refuge>=0&&f.room==null&&Nearby(f)==refuge){
            double hunt=Balance.HuntRange;
            s.Append(",\"quote\":[\"").Append(Trade(f,1,false)).Append("\",\"").Append(Trade(f,2,false))
             .Append("\"],\"profile\":[").Append(Math.Round(f.Delay*1000)).Append(',').Append(Math.Round(f.Delay*Balance.HeavyDelay*1000))
             .Append(',').Append((int)hunt).Append(',').Append(Math.Round(hunt*Balance.SpreadRange))
             .Append(',').Append(1+f.rank[3]).Append(',').Append(1+f.rank[6]+(f.hero==1?1:0)).Append(']');
        }
        return s.Append('}').ToString();
    }
}
