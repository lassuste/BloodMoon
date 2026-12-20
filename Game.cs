using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

class Body{
    public double x,y,hp,max,vx,vy,flash,guard;
    public int id; public double frost,venom,tick;public Fighter source;
    public double poisonScale,burn,burnTick,frozen,immune;
    public Fighter burner,chiller,freezer;
    public Dictionary<int,Queue<double>> iceHits;
    public void ClearStatus(){
        frost=venom=tick=burn=burnTick=frozen=immune=0;
        source=burner=chiller=freezer=null;
        iceHits=null;
    }
    public void Forget(Fighter p){
        if(source==p){source=null;venom=0;}
        if(burner==p){burner=null;burn=0;}
        if(chiller==p){chiller=null;frost=0;}
        if(freezer==p){freezer=null;frozen=0;}
        if(iceHits!=null)iceHits.Remove(p.id);
    }
    public int StatusFlags{get{return (frost>0?1:0)|(venom>0?2:0)|(burn>0?4:0)|(frozen>0?8:0);}}
    public double Dist(Body b){double dx=x-b.x,dy=y-b.y;return Math.Sqrt(dx*dx+dy*dy);}
    public double Radius{get{return Math.Sqrt(x*x+y*y);}}
    public double Angle(Body b){return Math.Atan2(b.y-y,b.x-x);}
    public void Step(double dt){x+=vx*dt;y+=vy*dt;flash-=dt;guard-=dt;}
}
partial class Fighter:Body{
    public string name;
    public int hero,level,xp,kills,frags,picks,deaths;
    public double damageDone,damageTaken,arenaHP,arenaDone,arenaTaken,circleTaken,absorbed;
    public double neutralDamage;
    public double deathCap;
    public bool limitedRevival;
    public double RespawnHP{
        get{
            double normal=Math.Ceiling(max*.35);
            return deathCap>0?Math.Min(normal,deathCap):normal;
        }
    }
    public void Revive(){
        hp=RespawnHP;
        if(hp<Math.Ceiling(max*.35))limitedRevival=true;
        deathCap=0;
    }
    public readonly Queue<string> recentHits=new Queue<string>(3);
    public void ResetArenaStats(){
        recentHits.Clear();
        neutralDamage=arenaDone=arenaTaken=circleTaken=absorbed=0;
    }
    public double lastPick,choiceIntervals;
    public int huntPicks;
    public bool bot,away;
    public double dx,dy,dash,boost,shoot,respawn,nova,think,stale;
    public int[] rank=new int[Balance.Caps.Length];public double halo;
    public int[] cards=new int[0];
    public int offer;
    public bool rerolled,canReroll;
    public int Pending{get{return Math.Max(0,level-1-picks);}}
    public bool quickCast,strongCast,longCast;
    public readonly List<int> evolutions=new List<int>();
    public int nextRecipe;
    public double shield,shieldTime,revengeTime;
    public double ShieldMax{get{return Balance.BarrierRank*rank[Balance.Barrier];}}
    public bool Eligible(int recipe){
        if(evolutions.Count>=Balance.EvolutionLimit||evolutions.Contains(recipe))return false;
        int[] pair=Balance.Recipes[recipe];
        return rank[pair[0]]>=Balance.RecipeRank&&rank[pair[1]]>=Balance.RecipeRank;
    }
    public int PoisonRank{get{return rank[14]+(hero==3?1:0);}}
    public double CastPower{get{return strongCast?1+Balance.CastPower:1;}}
    public double ExtraTime{get{return longCast?Balance.ExtraTime:0;}}
    public double CastCooldown{get{return CastDelay(rank[Balance.Focus]);}}
    double CastDelay(int focus){
        return Balance.Cooldown[hero]*(quickCast?1-Balance.CastReduction:1)*(1-Balance.FocusRank*focus)
            *(marks.Contains(Mark.Exhausted)?1+Balance.Exhaustion:1);
    }
    public double cooldown,active,running;
    public int directHits;
    public bool Protected{get{return hero==2&&active>0;}}
    public bool Hidden{get{return hero==3&&active>0;}}
    public bool Running{get{return hero==0&&running+1e-8>=Balance.RunTime;}}
    public bool Tough{get{return hero==2&&hp<max*Balance.LowHP;}}
    public double DashPower{get{return 1+Balance.DamageRank*rank[0]+Balance.AssaultRank*rank[19];}}
    public string session=Guid.NewGuid().ToString("N");
    public double reconnectLeft;
    public double lastX,lastY;
    public int autoPicks,pendingBeforeArena;
    // Practice flags: walked, dashed, cast, collected XP, chose a card.
    public int lesson;
    public double walked;
    public double firstAbility,firstDash;
    public string defeat="";
    public void ClearCombat(){
        dx=dy=lastX=lastY=0;
        ClearStatus();
        shield=shieldTime=revengeTime=parasiteImmunity=0;
        retreatPending=false;retreat=0;active=running=boost=0;directHits=0;
    }
    public int Need{get{return Balance.Need(level);}}
    public double Speed{get{return (Balance.Speed[hero]+rank[1]*Balance.SpeedRank)
        *(marks.Contains(Mark.Slow)?1-Balance.SlowMark:1)*(haste>0?1+Balance.HasteBonus:1)*(sprint>0?1+Balance.MoonSpeed:1);}}
    public double Delay{get{return WeaponDelay*Balance.Interval[hero]/(1+Balance.RateRank*rank[2])/(pact==Pact.Glass?1+Balance.PactRate:1)/(Running?1+Balance.RunRate:1);}}
    public double Cool{get{return DashDelay(rank[7]);}}
    double DashDelay(int r){return Math.Max(Balance.DashMinimum,Balance.DashCooldown-Balance.DashRank*r);}
    public double BaseHit(int r){return Balance.Damage[hero]*(1+Balance.DamageRank*r);}
    public double SkillValue(int k,int r,bool arena){
        switch(k){
            case 0:return BaseHit(r);
            case 1:return Balance.Speed[hero]+Balance.SpeedRank*r;
            case 2:return WeaponDelay*Balance.Interval[hero]/(1+Balance.RateRank*r);
            case 3:return (weapon==1?3:1)+r;
            case 4:return MaxHealth(r);
            case 5:return r;
            case 6:return 1+r+(weapon==2?1:0)+(hero==1?1:0);
            case 7:return DashDelay(r);
            case 8:return 100*(Balance.CritChance+Balance.CritRank*r);
            case 9:return r==0?0:(Balance.FlashBase+Balance.FlashRank*r)*(arena?Balance.ArenaFlash:1);
            case 10:return 100*Balance.ArmorRank*r;
            case 11:return 168+Balance.MagnetRank*r;
            case 12:return Balance.ShotSpeed[hero]*(1+Balance.BallisticsRank*r)*(arena?Balance.ArenaVelocity[hero]:1);
            case 13:return (Balance.FreezeRank*r+(hero==4?.86:0))*(arena?Balance.ArenaFrostTime:1);
            case 14:return (r+(hero==3?1:0))*(arena?Balance.ArenaPoisonRank:Balance.PoisonRank);
            case 15:return r+(hero==5?1:0);
            case 16:return r==0?0:4+2*r;
            case 17:return r==0?0:130+50*r;
            case 18:return 100*Balance.RageRank*r;
            case 19:return Retreat?Balance.RetreatTime+Balance.RetreatRank*r:hero==4?Balance.TrailTime+Balance.IceTrailRank*r:100*Balance.AssaultRank*r;
            case Balance.Flame:return (Balance.FlameDamage*r+(hero==1?Balance.BurnDamage:0))*(arena?Balance.ArenaAttack:1);
            case Balance.Barrier:return Balance.BarrierRank*r;
            case Balance.Thorns:return 100*Balance.ReflectRank*r;
            case Balance.Bounce:return r;
            case Balance.Focus:return CastDelay(r);
            case Balance.Phantom:return Balance.PhantomDamage*r*(arena?Balance.ArenaAttack:1);
            default:throw new ArgumentOutOfRangeException("k");
        }
    }
    public string Forecast(bool arena){
        // Fixed-point hundredths keep the snapshot independent of host locale.
        var values=new List<string>();
        foreach(int k in cards){
            if(k>=rank.Length)continue;
            int recipe=Array.FindIndex(Balance.Recipes,pair=>pair.Contains(k));
            values.Add("["+k+","+Math.Round(100*SkillValue(k,rank[k],arena))+","+
                Math.Round(100*SkillValue(k,rank[k]+1,arena))+","+recipe+"]");
        }
        return "["+string.Join(",",values)+"]";
    }
    public void Reset(){
        deathCap=0;limitedRevival=false;lesson=0;walked=0;autoPicks=pendingBeforeArena=0;defeat="";firstAbility=firstDash=-1;
        ResetClassic();ResetArenaStats();ResetHunt();ResetInventory(false);
        evolutions.Clear();nextRecipe=0;
        offer=0;rerolled=canReroll=quickCast=strongCast=longCast=false;
        damageDone=damageTaken=arenaHP=lastPick=choiceIntervals=0;deaths=huntPicks=0;
        ClearCombat();cooldown=0;rank=new int[Balance.Caps.Length];halo=0;cards=new int[0];level=1;xp=kills=frags=picks=0;
        hp=max=Balance.HP[hero];shoot=dx=dy=vx=vy=boost=dash=respawn=nova=think=flash=0;
        guard=1.5;
    }
}
class Mob:Body{
    public int type;
    public double speed,cd,skill,dir,homeX,homeY;
    public bool golden,invader,summoned,warded;
    public MonsterRole Role{get{return Balance.Roles[type];}}
    public bool Heavy{get{return Role==MonsterRole.Guardian||Role==MonsterRole.Boss;}}
}
class Bolt:Body{public Fighter owner,exclusiveTarget;public double life,power; public int pierce,bounces;public bool enemy,crit,secondary,attack,fan;public int impacts;public HashSet<int> hits=new HashSet<int>();}
class Gem:Body{public int value;}
partial class Game{
    Dominion realm;
    public static bool test;
    public List<Peer> peers=new List<Peer>();
    List<Fighter> party=new List<Fighter>();
    List<Mob> mobs=new List<Mob>(); List<Gem> gems=new List<Gem>(); List<Bolt> shots=new List<Bolt>();
    Random rng=new Random();
    public static string statsPath;
    public static volatile bool statsFailed;
    const int Schema=3;
    int snapshot,skippedSends,measuredTicks;
    long sentBytes;
    // Tenths of a millisecond, with the last bin including ticks >= 100 ms.
    readonly int[] tickBins=new int[1001];
    public void RecordTick(double ms){
        if(!Battle||statsPath==null)return;
        tickBins[(int)Clamp(Math.Ceiling(ms*10),0,tickBins.Length-1)]++;
        measuredTicks++;
    }
    double? TickP95(){
        if(measuredTicks==0)return null;
        int left=(int)Math.Ceiling(measuredTicks*.95);
        for(int i=0;i<tickBins.Length;i++){
            left-=tickBins[i];
            if(left<=0)return i/10.0;
        }
        return null;
    }
    int seed,nextOffer;
    bool relativeHP=true,timedOut;
    int[] places;
    string outcome="playing";
    int[] finalists=new int[0];
    // Party order is stable throughout combat. Keep the last nonempty set
    // of contenders so an earlier elimination cannot win a simultaneous KO.
    int aliveMask;
    void RememberContenders(){
        int mask=0;
        for(int i=0;i<party.Count;i++)
            if(!party[i].away&&party[i].hp>0)mask|=1<<i;
        if(mask!=0)aliveMask=mask;
    }
    void ResetOutcome(){
        foreach(var peer in peers){peer.lastAction=0;peer.replies.Clear();}
        Array.Clear(tickBins,0,tickBins.Length);
        snapshot=skippedSends=measuredTicks=0;sentBytes=0;
        outcome="playing";winner=winningTeam=aliveMask=0;timedOut=false;
        finalists=new int[0];places=null;
    }
    int serial,phase,winner,round,duration=Balance.CryptMinimum,arenaTime=120;
    int Edge=Terrain.Edge;
    const int Arena=760;
    List<Mob> children=new List<Mob>();
    List<int[]> arcs=new List<int[]>();
    double time,elapsed,spawn,zone;
    public bool Battle{get{return phase>=1&&phase<=4;}}
    int Host{get{var h=party.FirstOrDefault(p=>!p.bot&&!p.away);return h==null?0:h.id;}}
    static double Clamp(double x,double min,double max){return Math.Max(min,Math.Min(max,x));}
    bool quick,practice;
    Action restoreLobby;
    void ApplyPreset(bool training){
        var oldMode=mode;var oldField=selectedField;var oldRule=relativeHP;
        int hunt=duration,arena=arenaTime,size=mapSize,rate=density;
        restoreLobby=delegate {
            mode=oldMode;selectedField=oldField;relativeHP=oldRule;
            duration=hunt;arenaTime=arena;mapSize=size;density=rate;
        };
        practice=training;quick=!training;
        mode=Mode.Classic;selectedField=Field.Circle;
        duration=training?60:180;arenaTime=60;mapSize=0;
        density=1;relativeHP=true;
    }
    double firstElimination=-1,firstContact=-1;
    public void Disconnect(Peer peer){
        var f=peer.player;
        if(f==null||!Battle){Leave(peer);return;}
        peers.Remove(peer);
        peer.player=null;
        f.dx=f.dy=0;
        f.reconnectLeft=20;
    }
    public void CheckConnections(double dt){
        for(int i=party.Count-1;i>=0;i--){
            var f=party[i];
            if(f.reconnectLeft<=0)continue;
            f.reconnectLeft=Countdown(f.reconnectLeft,dt);
            if(f.reconnectLeft==0){
                Leave(new Peer{player=f});
                return; // Leave may reset the whole party.
            }
        }
    }
    void Resume(Peer peer,string ticket){
        var f=party.Find(player=>!player.away&&player.reconnectLeft>0&&player.session==ticket);
        if(f==null){peer.notice="Место недоступно · дождитесь лобби";return;}
        f.reconnectLeft=0;
        peer.player=f;
        peer.sentLayout=null;
        peer.notice="Вы вернулись в матч";
    }
    void StartRound(){
        seed=fixedSeed??rng.Next();
        rng=new Random(seed);
        firstElimination=firstContact=-1;
        BeginMatch();
    }
    public void Leave(Peer peer){
        peers.Remove(peer);
        Fighter p=peer.player;if(p==null)return;
        if(p.room!=null)EndTrial(p,Trial.Exit);
        peer.player=null;p.away=true;p.reconnectLeft=0;p.session="";
        if(phase==5){
            if(Host==0)Reset();
            return;
        }
        p.hp=0;
        if(phase==0)party.Remove(p);
        shots.RemoveAll(b=>b.owner==p);
        effects.RemoveAll(e=>e.owner==p);
        lures.RemoveAll(l=>l.owner==p);
        foreach(var m in mobs)m.Forget(p);
        foreach(var other in party)other.Forget(p);
        p.ClearCombat();
        if(Host==0)Reset();
        else if(realm!=null)realm.Forfeit(p);
        else if(phase==4&&ArenaDecided())Finish(true);
        else if(Battle&&!Cooperative&&(party.Count(f=>!f.away)==1||
            Sides&&party.Where(f=>!f.away).Select(f=>f.team).Distinct().Count()<2))Finish(true);
    }
    void Reset(){
        if(restoreLobby!=null){restoreLobby();restoreLobby=null;}
        realm=null;quick=practice=false;
        foreach(var f in party)if(f.reconnectLeft>0)f.away=true;
        CloseRooms();ClearMap();ResetRules();
        ResetOutcome();phase=0;spawn=time=elapsed=zone=0;mobs.Clear();shots.Clear();gems.Clear();arcs.Clear();children.Clear();effects.Clear();drops.Clear();lures.Clear();
        party.RemoveAll(p=>p.away||p.bot);
        foreach(var p in party){p.Reset();p.x=p.y=0;}
    }
    static bool ValidVector(Command c){
        return !double.IsNaN(c.x)&&!double.IsNaN(c.y)&&!double.IsInfinity(c.x)&&!double.IsInfinity(c.y);
    }
    static void SetMotion(Fighter f,Command c){
        f.stale=0;f.dx=Clamp(c.x,-1,1);f.dy=Clamp(c.y,-1,1);
        if(Math.Abs(f.dx)+Math.Abs(f.dy)>=.1){f.lastX=f.dx;f.lastY=f.dy;}
    }
    string TryAction(Fighter f,Command c,out double wait){
        wait=0;
        if(phase!=2&&phase!=4)return "phase";
        if(f.hp<=0)return "dead";
        if(f.frozen>0){wait=f.frozen;return "frozen";}
        if(c.op=="ability"){
            if(f.boost>0){wait=f.boost;return "dashing";}
            if(!f.Hidden&&f.cooldown>0){wait=f.cooldown;return "cooldown";}
            Cast(f);
            if(f.hero==0&&f.cooldown<=0)return "noTarget";
        }else{
            if(f.dash>0){wait=f.dash;return "cooldown";}
            if(!ValidVector(c)||Math.Abs(c.x)+Math.Abs(c.y)<.1&&f.lastX==0&&f.lastY==0)return "direction";
            SetMotion(f,c);
            Dash(f);
        }
        return "ok";
    }
    void ActionInput(Peer peer,Command c){
        if(c.round!=round||c.seq<=peer.lastAction||peer.player.away)return;
        peer.lastAction=c.seq;
        double wait;
        string reason=TryAction(peer.player,c,out wait);
        if(practice&&reason=="ok")peer.player.lesson|=c.op=="dash"?2:4;
        if(peer.replies.Count>=4)peer.replies.RemoveAt(0);
        peer.replies.Add(new ActionReply{json="["+c.seq+",\""+c.op+"\",\""+reason+"\","+(int)Math.Ceiling(wait*1000)+"]"});
    }
    public void Input(Peer peer,Command cmd){
        Fighter p=peer.player;
        if(cmd.op!="move"&&cmd.op!="ping")peer.notice="";
        if(cmd.op=="leave"){Leave(peer);peers.Add(peer);return;}
        if(cmd.op=="resume"&&p==null){Resume(peer,cmd.name);return;}
        if(cmd.op=="practice"&&party.Count!=0){peer.notice="Для тренировки нужно пустое лобби";return;}
        if((cmd.op=="join"||cmd.op=="practice")&&p==null&&phase==0){
            if(party.Count>=8){peer.notice="Зал заполнен";return;}
            string n=Regex.Replace(cmd.name??"",@"[^\p{L}\p{Nd} _-]","").Trim();
            if(n.Length==0)n="Странник";if(n.Length>14)n=n.Substring(0,14);
            string baseName=n;int j=1;while(party.Any(a=>a.name==n))n=baseName+" "+(++j);
            peer.player=p=new Fighter(){id=++serial,name=n,hero=Math.Min(5,Math.Max(0,cmd.hero))};
            p.chosenHero=p.hero;p.Reset();party.Add(p);
            if(cmd.op!="practice")return;
        }
        if(p==null)return;
        if(cmd.op=="rematch"&&phase==5&&p.id==Host&&cmd.round==round){
            if(party.Any(f=>f.reconnectLeft>0)){peer.notice="Ждём переподключения игрока";return;}
            bool repeatQuick=quick,repeatPractice=practice;
            Reset();
            if(repeatQuick||repeatPractice)ApplyPreset(repeatPractice);
            peer.notice=InvalidStart();
            if(peer.notice!="")return;
            StartRound();return;
        }
        if(cmd.op=="back"&&p.id==Host&&(phase==5||party.Any(f=>f.bot))){Reset();return;}
        if(phase==0&&p.id==Host){
            if(cmd.op=="option")Option(cmd.name,cmd.choice);
            if(cmd.op=="time"&&new int[]{60,90,180,300,480,600}.Contains(cmd.time))duration=cmd.time;
            if(cmd.op=="arena"&&new int[]{60,120,180,300}.Contains(cmd.time))arenaTime=cmd.time;
            if(cmd.op=="rule"&&(cmd.rule==0||cmd.rule==1))relativeHP=cmd.rule==1;
            if(cmd.op=="quick"||cmd.op=="practice"){
                ApplyPreset(cmd.op=="practice");
                StartRound();return;
            }
            if(cmd.op=="start"){
                peer.notice=InvalidStart();if(peer.notice!="")return;
                StartRound();
            }
            return;
        }
        if(realm!=null){
            if(phase==2&&cmd.round==round)realm.Input(p,cmd);
            return;
        }
        if(p.room!=null&&!insideTrial&&cmd.op!="classic"){
            p.room.Input(peer,cmd);return;
        }
        if(cmd.op=="dash"||cmd.op=="ability"){ActionInput(peer,cmd);return;}
        if(!Battle||p.away||p.hp<=0)return;
        if(cmd.op=="classic"){
            peer.notice=ChooseClassic(p,cmd);return;
        }
        if(cmd.op=="sabotage"&&cmd.round==round){Sabotage(p);return;}
        if(cmd.op=="pact"){
            if(cmd.round==round)AcceptPact(p,cmd.choice,cmd.slot);
            return;
        }
        if(cmd.op=="interact"){
            if(cmd.round==round&&phase==2)Interact(p,cmd.choice);
            return;
        }
        if(cmd.op=="use"||cmd.op=="swap"){ItemCommand(p,cmd);return;}
        if(cmd.op=="move"&&(phase==2||phase==4)&&ValidVector(cmd))SetMotion(p,cmd);
        if((phase==2||phase==3)&&p.cards.Length>0&&cmd.offer==p.offer&&cmd.level==p.picks){
            if(cmd.op=="pick"&&p.cards.Contains(cmd.choice)){
                if(practice)p.lesson|=16;
                Pick(p,cmd.choice);
            }
            if(cmd.op=="reroll"&&p.canReroll)Cards(p,true);
        }
    }
    void Position(double r){
        var active=party.Where(f=>!f.away).ToList();
        for(int i=0;i<active.Count;i++){
            Fighter p=active[i];double a=Math.PI+i*Math.PI*2/active.Count;
            p.x=r*Math.Cos(a);p.y=r*Math.Sin(a);p.ClearCombat();p.shield=p.ShieldMax;p.cooldown=0;p.halo=1.6;p.vx=p.vy=p.boost=p.dash=p.respawn=p.flash=0;p.guard=1;p.shoot=.15;p.nova=1;
        }
    }
    int DrawSkill(int hero,List<int> pool){
        var favored=Balance.Favored[hero];
        int total=0;
        foreach(int k in pool)total+=favored.Contains(k)?Balance.FavoredWeight:Balance.BaseWeight;
        int roll=rng.Next(total);
        foreach(int k in pool){
            roll-=favored.Contains(k)?Balance.FavoredWeight:Balance.BaseWeight;
            if(roll<0)return k;
        }
        throw new InvalidOperationException("Empty skill pool");
    }
    void Cards(Fighter p,bool reroll=false){
        if(p.Pending==0||(!reroll&&p.cards.Length>0))return;
        var pool=new List<int>();
        for(int i=0;i<Balance.Caps.Length;i++)
            if(p.rank[i]<Balance.Caps[i])pool.Add(i);

        // A queued choice belongs to the level earned, even after several simultaneous level-ups.
        int level=p.picks+2;
        int special=-1;
        switch(level){
            case 10: special=Balance.QuickCast;break;
            case 20: special=Balance.StrongCast;break;
            case 30: special=Balance.LongCast;break;
        }
        // Reserve a single evolution slot, rotating ready recipes after a pass or reroll.
        var offer=new List<int>(3);
        if(!reroll&&special>=0)offer.Add(special);
        int ready=0;
        for(int i=0;i<Balance.Recipes.Length;i++){
            int recipe=(p.nextRecipe+i)%Balance.Recipes.Length;
            if(!p.Eligible(recipe))continue;
            if(ready==0)offer.Add(Balance.EvolutionStart+recipe);
            ready++;
        }
        if(ready>0)p.nextRecipe=(offer.Last()-Balance.EvolutionStart+1)%Balance.Recipes.Length;
        int available=pool.Count+offer.Count;
        if(available==0){
            p.picks=p.level-1;
            p.canReroll=false;
            return;
        }
        if(reroll){
            p.rerolled=true;
            // Keep old options only when fewer than three fresh cards remain.
            var fresh=pool.Where(k=>!p.cards.Contains(k)).ToList();
            while(offer.Count<3&&fresh.Count>0){
                int k=DrawSkill(p.hero,fresh);
                offer.Add(k);fresh.Remove(k);pool.Remove(k);
            }
        }
        while(offer.Count<3&&pool.Count>0){
            int k=DrawSkill(p.hero,pool);
            offer.Add(k);pool.Remove(k);
        }
        p.cards=offer.ToArray();
        p.offer=++nextOffer;
        p.canReroll=!p.rerolled&&(available>offer.Count||ready>1);
    }
    void Pick(Fighter p,int k){
        if(phase==2){
            if(p.huntPicks++>0)p.choiceIntervals+=elapsed-p.lastPick;
            p.lastPick=elapsed;
        }
        p.picks++;
        if(k>=Balance.EvolutionStart){
            p.evolutions.Add(k-Balance.EvolutionStart);
        }
        else if(k==Balance.QuickCast){
            p.quickCast=true;
            p.cooldown*=1-Balance.CastReduction;
        }
        else if(k==Balance.StrongCast)p.strongCast=true;
        else if(k==Balance.LongCast)p.longCast=true;
        else {
            double oldCooldown=p.CastCooldown;
            p.rank[k]++;
            if(k==4)p.RefreshMax();
            if(k==Balance.Focus)p.cooldown*=p.CastCooldown/oldCooldown;
            if(k==Balance.Barrier)p.shield+=Balance.BarrierRank;
            if(p.rank[k]==Balance.RecipeRank){
                for(int i=0;i<Balance.Recipes.Length;i++){
                    if(Balance.Recipes[i].Contains(k)&&p.Eligible(i)){p.nextRecipe=i;break;}
                }
            }
        }
        p.canReroll=false;
        p.cards=new int[0];Cards(p);
    }
    Mob NewMob(int kind,double x,double y){
        int hp=Balance.MobHP[kind];
        var m=new Mob{x=x,y=y,id=++serial,type=kind,speed=Balance.MobSpeed[kind],
            hp=hp,max=hp,skill=1+rng.NextDouble()};
        Dry(m,RadiusOf(m));m.homeX=m.x;m.homeY=m.y;
        return m;
    }
    void Spawn(){
        var targets=party.Where(p=>!p.away&&p.hp>0).ToArray();if(targets.Length==0)return;
        Fighter f=targets[rng.Next(targets.Length)];
        for(int i=0;i<16;i++){
            double a=rng.NextDouble()*6.283,r=390+rng.Next(200),x=f.x+Math.Cos(a)*r,y=f.y+Math.Sin(a)*r;
            if(Math.Abs(x)>Edge-8||Math.Abs(y)>Edge-8||targets.Any(t=>Math.Pow(t.x-x,2)+Math.Pow(t.y-y,2)<265*265))continue;
            if(land!=null&&!land.Fits(x,y,16,true))continue;
            int k=rng.Next(100);
            int kind=k<25?0:k<44?1:k<54?6:k<67?3:k<80?2:k<90?4:5;
            if(kind==5&&elapsed<Math.Min(25,duration/4))kind=1;
            if(land!=null&&land.regions[Terrain.Region(x,y)]==1&&kind==1)kind=0;
            if(Progress>=.4){
                int special=rng.Next(100);
                if(special<(moon?12:5))kind=Balance.Shaman;
                else if(special<(moon?30:14))kind=Balance.Parasite;
                else if(special<(moon?42:19))kind=5;
            }
            mobs.Add(NewMob(kind,x,y));return;
        }
    }
    void Hit(Fighter f,Body target,double damage,bool pure=false,string cause=null){
        if(target.hp<=0||(!pure&&target.guard>0))return;
        if(f!=null&&(f.away||Ally(f,target)||phase!=4&&target is Fighter))return;
        if(f!=null&&target is Mob&&((Mob)target).type==Balance.Herald&&f.Radius>Balance.BossRange)return;
        if(!pure&&f!=null&&f.pact==Pact.Berserker)damage*=1+Balance.PactPower;
        if(f!=null&&!pure&&f.marks.Contains(Mark.Weak))damage*=1-Balance.Weakness;
        if(!pure&&target is Fighter){
            var player=(Fighter)target;
            if(player.pact==Pact.Glass)damage*=1+Balance.PactRisk;
            double reduction=Balance.ArmorRank*player.rank[10];
            if(player.retreat>0&&cause!="Лава")reduction+=Balance.RetreatDefense;
            if(player.Tough)reduction+=Balance.Fortitude;
            if(player.Protected)reduction+=Balance.Bastion+(player.strongCast?Balance.ExtraDefense:0);
            damage*=1-Math.Min(phase==4?Balance.ArenaCap:.9,reduction);
            // Taper late-game burst damage in PvP while keeping PvE power intact.
            if(phase==4&&f!=null)damage*=Balance.ArenaScale(f.level);
            if(player.shield>0){
                double absorbed=Math.Min(player.shield,damage);
                if(phase==4)player.absorbed+=absorbed;
                player.shield-=absorbed;
                damage-=absorbed;
                if(player.shieldTime<=0&&player.shield<player.ShieldMax)player.shieldTime=Balance.BarrierTime;
            }
            if(phase==4&&cause!="Лава"&&damage>0&&player.relic==1&&!player.relicUsed){
                player.relicUsed=true;
                player.saved=Math.Min(damage,Balance.Shard);
                damage-=player.saved;
            }
        }
        double actual=Math.Min(damage,target.hp);
        if(phase==4&&target is Fighter&&actual>0){
            var victim=(Fighter)target;
            victim.arenaTaken+=actual;
            if(cause=="Круг")victim.circleTaken+=actual;
            if(f!=null){
                if(firstContact<0)firstContact=elapsed;
                f.arenaDone+=actual;
            }
            if(victim.recentHits.Count==3)victim.recentHits.Dequeue();
            // The player name is sanitized on join. All causes are server constants.
            string source=(f==null?"":f.name+" · ")+(cause??(f==null?"Опасность арены":"Атака"));
            victim.recentHits.Enqueue("["+(int)(elapsed*1000)+",\""+source+"\","+Math.Round(actual*100)+"]");
            if(actual>=target.hp)victim.defeat=source;
        }
        if(f!=null)f.damageDone+=actual;
        if(phase==4&&f!=null&&target is Mob)f.neutralDamage+=actual;
        if(f!=null&&target is Mob&&((Mob)target).type==Balance.Herald)f.bossDamage+=actual;
        if(target is Fighter)((Fighter)target).damageTaken+=actual;
        if(phase==2&&lateDeathCap&&mode==Mode.Classic&&time<=10+1e-8&&target is Fighter&&damage>=target.hp)
            ((Fighter)target).deathCap=Math.Max(1,Math.Ceiling(target.hp));
        target.hp-=damage;if(damage>=1)target.flash=.105;
        if(target.hp>0)return;
        target.hp=0;
        if(target is Mob){
            var m=(Mob)target;
            if(insideTrial||m.summoned||phase==4)return;
            if(f!=null)f.kills++;
            if(m.type==Balance.Herald){BossRewards(m);return;}
            int firstGem=gems.Count;
            int value=m.golden?Balance.GoldReward:Balance.Reward[m.type];
            if(moon&&!m.Heavy&&!m.golden)value++;
            gems.Add(new Gem(){id=++serial,x=m.x,y=m.y,value=value});
            // Negative values are physical heart pickups. Killing alone grants no HP.
            int hearts=m.type==8?3:m.type==7?0:rng.NextDouble()<(m.Role==MonsterRole.Elite?.16:.075)?1:0;
            for(int i=0;i<hearts;i++){
                double a=2.094*i;
                gems.Add(new Gem(){id=++serial,x=Clamp(m.x+28*Math.Cos(a),-Edge,Edge),y=Clamp(m.y+28*Math.Sin(a),-Edge,Edge),value=-25});
            }
            for(int i=firstGem;i<gems.Count;i++)Dry(gems[i],3);
            DropItem(m);
            if(m.type==6)for(int j=-1;j<=1;j+=2)children.Add(NewMob(7,Clamp(m.x+j*14,-Edge,Edge),m.y));
        }else{
            if(f!=null)f.frags++;
            var dead=(Fighter)target;
            if(phase==4&&firstElimination<0)firstElimination=elapsed;
            dead.ClearCombat();
            dead.deaths++;dead.haste=0;
            if(phase==2)DeathMark(dead);
            ((Fighter)target).respawn=2;
        }
    }
    // Only physical contact enters here. Reflections, waves and zone damage use Hit directly.
    void Contact(Body attacker,Fighter victim,double damage,string cause=null){
        double hp=victim.hp;
        Hit(attacker as Fighter,victim,damage,false,cause??(attacker is Mob?"Монстр":"Клинки"));
        double loss=hp-victim.hp;
        var mob=attacker as Mob;
        if(loss>0&&victim.hp>0&&mob!=null&&mob.type==Balance.Parasite&&victim.parasiteImmunity<=0){
            victim.frost=Math.Max(victim.frost,Balance.ParasiteTime);
            victim.parasiteImmunity=Balance.ParasiteGrace;
        }
        if(loss<=0||victim.rank[Balance.Thorns]==0)return;
        Hit(victim,attacker,loss*Balance.ReflectRank*victim.rank[Balance.Thorns],false,"Шипы");
        if(victim.hp>0&&victim.revengeTime<=0&&victim.evolutions.Contains(Balance.Revenge)){
            victim.revengeTime=Balance.RevengeTime;
            Pulse(victim,victim,EffectKind.Revenge,Balance.RevengeRadius,Balance.RevengeDamage);
        }
    }
    void Status(Body t,double dt){
        t.frost=Countdown(t.frost,dt);t.frozen=Countdown(t.frozen,dt);t.immune=Countdown(t.immune,dt);
        if(t.venom>0){
            t.venom=Countdown(t.venom,dt);t.tick-=dt;
            if(t.tick<=0&&t.source!=null){
                t.tick+=.5;
                int rank=t.source.PoisonRank;
                Hit(t.source,t,rank*(phase==4?Balance.ArenaPoisonRank:Balance.PoisonRank)*t.poisonScale,false,"Яд");
            }
        }
        if(t.burn>0){
            t.burn=Countdown(t.burn,dt);t.burnTick-=dt;
            if(t.burnTick<=1e-8&&t.burner!=null){
                t.burnTick+=Balance.EffectTick;
                double fire=(t.burner.hero==1?Balance.BurnDamage:0)+t.burner.rank[Balance.Flame]*Balance.FlameDamage;
                Hit(t.burner,t,fire*(phase==4?Balance.ArenaAttack:1),false,"Горение");
            }
        }
    }
    // Bots use the same offers as humans. Prefer finishing a pair already in progress.
    int CardPriority(Fighter f,int card){
        if(card>=Balance.EvolutionStart)return 10;
        if(card>=Balance.QuickCast)return 4;
        if(f.evolutions.Count<Balance.EvolutionLimit&&f.rank[card]<Balance.RecipeRank){
            foreach(var pair in Balance.Recipes){
                if(!pair.Contains(card))continue;
                int progress=Math.Min(Balance.RecipeRank,f.rank[pair[0]])+Math.Min(Balance.RecipeRank,f.rank[pair[1]]);
                if(progress>0)return 1+progress;
            }
        }
        return Balance.Favored[f.hero].Contains(card)?1:0;
    }
    void AI(Fighter f){
        if(f.cards.Length>0){
            if(f.canReroll&&f.cards.All(k=>CardPriority(f,k)==0))Cards(f,true);
            int best=f.cards.Max(k=>CardPriority(f,k));
            var choices=f.cards.Where(k=>CardPriority(f,k)==best).ToArray();
            Pick(f,choices[rng.Next(choices.Length)]);
        }
        if(f.think>0)return;
        f.think=.26;
        bool duel=phase==4;
        Body target=Nearest(f,duel?1180:490);
        double range=target==null?double.MaxValue:f.Dist(target);
        double a=f.Angle(center);
        BotItems(f,range);
        bool inCircle=!duel||f.Dist(center)<zone*.76;
        if(!duel){
            Gem loot=gems.Where(g=>g.value>0||f.hp<f.max)
                .OrderBy(g=>f.Dist(g)*(g.value<0?.35:1)).FirstOrDefault();
            Drop supply=drops.Where(d=>WantsDrop(f,d)&&f.Dist(d)<210)
                .OrderBy(d=>f.Dist(d)).FirstOrDefault();
            Body goal=supply!=null?(Body)supply:loot;
            Body journey=ClassicGoal(f);
            if(journey!=null&&range>48)a=land.Route(f,journey,15,f.Angle(journey));
            else if(range<74)a=f.Angle(target)+2.5;
            else if(mode==Mode.Hunters&&herald!=null&&herald.hp>0&&f.Radius>235)a=land.Route(f,herald,15,f.Angle(herald));
            else if(goal!=null)a=land==null?f.Angle(goal):land.Route(f,goal,15,f.Angle(goal));
            else a+=1;
        }else if(target!=null&&inCircle){
            // Close the distance for short-range spells and the knight's charge.
            double preferred=f.hero==1?45:f.hero==2?135:265;
            double offset=range>preferred?.42:1.75;
            a=f.Angle(target)+offset*Math.Sign(Math.Sin(elapsed*.95));
        }
        // Strafe around cover if every opponent is behind a moving wall.
        if(duel&&target==null&&walls.Count>0&&inCircle)a+=1.18;
        if(target!=null&&!f.Hidden&&f.cooldown<=0){
            bool cast=f.hero==0||f.hero==5&&range<Balance.StormRange||
                f.hero==1&&range<Balance.FireRadius*.8||f.hero==4&&range<Balance.IceRadius||
                f.hero==2&&range<(duel?360:105)||f.hero==3&&range<(duel?220:90);
            if(cast)Cast(f);
        }
        if(land!=null){
            int near=Nearby(f);
            if(near>=0){
                char k=land.cells[near];
                if(k==Tile.Altar)AcceptPact(f,near,f.hero==2?1:2);
                else if(k==Tile.Chest||k==Tile.Shrine||k==Tile.Crystal&&f.hero!=4)Interact(f,near);
            }
            foreach(var h in hazards)if(h.kind!=Reaction.Ice&&h.kind!=Reaction.Steam&&h.Dist(f)<h.radius+28){
                a=h.Angle(f);break;
            }
        }
        if(f.Hidden&&target!=null&&inCircle)a=f.Angle(target)+Math.PI;
        bool charge=inCircle&&f.dash<=0&&(f.hero==2&&range<155||duel&&f.hero==1&&range<210);
        if(duel&&inCircle&&lavaTime>Balance.LavaPeriod-Balance.WarningTime-2){
            foreach(var pool in lava)if(pool.Dist(f)<Balance.LavaRadius+28){
                a=pool.Angle(f);charge=false;break;
            }
        }
        if(charge)a=f.Angle(target)+(f.Retreat?Math.PI:0);
        f.dx=Math.Cos(a)*.89;f.dy=Math.Sin(a)*.89;
        if(!f.Hidden&&(charge||rng.NextDouble()<.055))Dash(f);
    }
    void Attack(Fighter f,double dt){
        bool duel=phase==4;
        IEnumerable<Body> targets=Targets;
        Body near=null;double range=AttackRange(f,duel);
        bool wave=f.rank[9]>0&&f.nova<=0;
        foreach(Body t in targets){
            if(Ally(f,t)||t.hp<=0)continue;
            double d=t.Dist(f);
            if(wave&&d<148)Hit(f,t,(Balance.FlashBase+Balance.FlashRank*f.rank[9])*(duel?Balance.ArenaFlash:1));
            if(f.rank[5]>0&&d<100&&d>43){
                for(int i=0;i<f.rank[5];i++){
                    double a=elapsed*3.7+i*2*Math.PI/f.rank[5];
                    if(Math.Abs(t.x-f.x-71*Math.Cos(a))>=20||Math.Abs(t.y-f.y-71*Math.Sin(a))>=20)continue;
                    if(duel&&t is Fighter)Contact(f,(Fighter)t,Balance.ArenaBladeDps*dt);
                    else Hit(f,t,Balance.BladeDps*dt);
                    if(f.hp<=0)return;
                    if(t.hp>0&&t.guard<=0&&f.evolutions.Contains(Balance.Inferno))Burn(f,t);
                    break;
                }
            }
            if(d<range&&Visible(t)&&Sight(f,t)){near=t;range=d;}
        }
        if(wave)f.nova=Balance.FlashInterval;
        if(near==null)return;
        if(f.rank[16]>0&&f.halo<=0){
            int count=4+f.rank[16]*2;f.halo=Balance.HaloInterval;
            for(int j=0;j<count;j++){
                double a=j*6.283/count+elapsed;
                shots.Add(new Bolt(){owner=f,id=++serial,x=f.x,y=f.y,vx=Math.Cos(a)*330,vy=Math.Sin(a)*330,life=1.35,power=(duel?Balance.ArenaHaloPower:Balance.HaloPower)*(1+Balance.HaloRank*f.rank[16]),pierce=1,crit=true});
            }
        }
        if(f.shoot>0)return;
        f.shoot=f.Delay;
        double speed=Balance.ShotSpeed[f.hero]*(1+Balance.BallisticsRank*f.rank[12]);
        if(duel)speed*=Balance.ArenaVelocity[f.hero];
        double lead=duel?Math.Min(.41,range/speed)*.85:0;
        double aim=Math.Atan2(near.y-f.y+near.vy*lead,near.x-f.x+near.vx*lead);
        bool fan=f.weapon==1;
        var shared=fan?new HashSet<int>():null;
        bool volleyCrit=false;
        for(int i=0;i<=f.rank[3]+(fan?2:0);i++){
            double a=aim+(i==0?0:((i+1)/2)*.185*(i%2==1?-1:1));
            if(fan&&i>0)a=aim+(i%2==1?-1:1)*Balance.SpreadAngle*((i+1)/2)/((3+f.rank[3])/2);
            if(i==0||!fan)volleyCrit=rng.NextDouble()<Balance.CritChance+Balance.CritRank*f.rank[8];
            bool crit=volleyCrit;
            double rage=f.hp<=f.max*Balance.RageThreshold?1+Balance.RageRank*f.rank[18]:1;
            double power=f.BaseHit(f.rank[0])*(crit?Balance.CritDamage:1)*(duel?Balance.ArenaAttack*Balance.ArenaPower[f.hero]:1)*(i==0?1:Balance.VolleyScale)*rage;
            var bolt=new Bolt{owner=f,id=++serial,x=f.x,y=f.y,vx=Math.Cos(a)*speed,vy=Math.Sin(a)*speed,
                life=fan?AttackRange(f,duel)/speed:duel?3.2:1.42,power=power,crit=crit,attack=true,
                bounces=f.rank[Balance.Bounce],pierce=f.rank[6]+(f.hero==1?1:0)+(i==0&&f.weapon==2?1:0)};
            if(fan){bolt.hits=shared;bolt.fan=true;}
            shots.Add(bolt);
            if(i==0&&duel&&f==traitor)TraitorVolley(f,near,speed,power);
        }
    }
    void MobAI(Mob m,double dt){
        if(m.type==Balance.Herald){HeraldAI(m,dt);return;}
        Fighter t=null;
        double d=double.MaxValue,priority=double.MaxValue;
        foreach(var p in party){
            if(!Visible(p))continue;
            double dist=m.Dist(p);
            double perceived=dist/(p.marks.Contains(Mark.Darkness)?1+Balance.Attraction:1);
            if(p.covered&&dist>(p.hero==3?62:160))continue;
            if(perceived<priority){priority=perceived;t=p;d=dist;}
        }
        Lure lure=Attraction(m);
        if(lure==null&&t==null)return;
        if(lure==null&&!m.Heavy&&!m.golden&&!m.invader&&priority>1250){m.hp=0;return;}
        double a=m.Angle(lure!=null?(Body)lure:t),v=m.speed*(m.frost>0?Balance.MobSlow:1);
        if(Mud(m))v*=Balance.MarshSpeed;
        m.skill-=dt;m.cd-=dt;
        if(lure!=null){
            if(m.Dist(lure)<8)v=0;
            if(m.type==5)m.skill=1;
        }else if(m.golden&&d<270)a+=Math.PI;
        else if(m.type==Balance.Shaman&&d<185)a+=d<115?Math.PI:Math.PI/2;
        else if(m.type==3)a+=.98*Math.Sin(elapsed*6+m.id);
        else if(m.type==8||m.type==4){
            bool boss=m.type==8;
            if(boss&&priority>610){
                double home=Math.Atan2(m.homeY-m.y,m.homeX-m.x);
                if(land!=null)home=land.Route(m,new Body{x=m.homeX,y=m.homeY},28,home);
                if(Math.Abs(m.homeX-m.x)<2&&Math.Abs(m.homeY-m.y)<2)v=0;
                m.vx=Math.Cos(home)*v;m.vy=Math.Sin(home)*v;Travel(m,dt);return;
            }
            if(!boss&&d<230)a+=d<145?Math.PI:Math.PI/2;
            if(m.skill<=0&&d<500&&Sight(m,t)){
                int n=boss?12:1;m.skill=boss?2.45:2.9;
                for(int j=0;j<n;j++){
                    double ang=m.Angle(t)+j*Math.PI*2/n;
                    shots.Add(new Bolt(){enemy=true,id=++serial,x=m.x,y=m.y,vx=245*Math.Cos(ang),vy=245*Math.Sin(ang),power=boss?16:10,life=2.3});
                }
            }
        }else if(m.type==5){
            if(m.skill>.65)m.dir=a;
            else if(m.skill>0)v=0;
            else if(m.skill>-.37){a=m.dir;v*=4.5;}else m.skill=2.7;
        }
        if(land!=null&&(m.type!=5||m.skill>.65||lure!=null))
            a=land.Route(m,lure!=null?(Body)lure:t,RadiusOf(m),a);
        m.vx=v*Math.Cos(a);m.vy=v*Math.Sin(a);
        foreach(var other in mobs){
            if(other==m||Math.Abs(m.x-other.x)>26||Math.Abs(m.y-other.y)>26)continue;
            double sep=m.Dist(other);if(sep<24&&sep>.1){m.vx+=(m.x-other.x)*(24-sep)*5/sep;m.vy+=(m.y-other.y)*(24-sep)*5/sep;}
        }
        Travel(m,dt);
        if(t!=null&&d<(m.type==8?40:m.type==7?20:27)&&m.cd<=0&&t.guard<=0){
            Contact(m,t,Balance.Contact[m.type]*(m.warded?1+Balance.AuraBonus:1));
            m.cd=.85;t.guard=.38;
        }
    }
    void Chain(Bolt bolt,Body first,IEnumerable<Body> targets,bool duel){
        var f=bolt.owner;
        int rank=f.rank[15],jumps=rank+(f.hero==5?1:0);
        if(jumps==0)return;
        // A jump is secondary damage. It cannot proc another chain or consume a piercing hit.
        var seen=new HashSet<int>(bolt.hits);
        Body from=first;
        double power=bolt.power*(Balance.ChainFirst+rank*Balance.ChainRank);
        for(int i=0;i<jumps;i++){
            Body next=null;
            double range=Balance.ChainRange;
            foreach(var t in targets){
                if(Ally(f,t)||!Visible(t)||t.guard>0||seen.Contains(t.id))continue;
                double d=from.Dist(t);
                if(d<range){range=d;next=t;}
            }
            if(next==null){
                if(!bolt.fan&&i==0&&duel&&f.hero==5&&party.Count(p=>p.hp>0)==2)
                    Hit(f,first,Balance.ChainBonus*Balance.Damage[f.hero]*Balance.ArenaAttack);
                break;
            }
            if(bolt.fan)bolt.hits.Add(next.id);
            Hit(f,next,power,false,"Цепная молния");
            if(next.hp>0&&f.evolutions.Contains(Balance.Toxic))Poison(f,next,1);
            Arc(from,next);
            seen.Add(next.id);
            power*=Balance.ChainDecay;
            from=next;
        }
    }
    bool Bounce(Bolt shot,IEnumerable<Body> targets){
        if(shot.bounces<=0)return false;
        Body next=null;
        double range=Balance.BounceRange;
        foreach(var t in targets){
            if(Ally(shot.owner,t)||t.guard>0||!Visible(t)||shot.hits.Contains(t.id))continue;
            double d=shot.Dist(t);
            if(d<range){range=d;next=t;}
        }
        if(next==null)return false;
        double speed=Math.Sqrt(shot.vx*shot.vx+shot.vy*shot.vy);
        double angle=shot.Angle(next);
        shot.vx=speed*Math.Cos(angle);shot.vy=speed*Math.Sin(angle);
        shot.bounces--;
        shot.power*=Balance.BounceScale;
        shot.secondary=true;shot.crit=false;
        return true;
    }
    void Shots(double dt,bool duel){
        IEnumerable<Body> targets=Targets;
        foreach(var b in shots){
            var f=b.owner;
            if(!b.enemy&&!b.secondary&&f.rank[17]>0){
                double d=130+50*f.rank[17];Body next=null;
                foreach(var t in targets)if(!Ally(f,t)&&Visible(t)&&!b.hits.Contains(t.id)&&b.Dist(t)<d){d=b.Dist(t);next=t;}
                if(next!=null){
                    double current=Math.Atan2(b.vy,b.vx),offset=b.Angle(next)-current;
                    double angle=current+Math.Sin(offset)*dt*Math.Min(Balance.TurnLimit,2+Balance.SeekRank*f.rank[17])*(duel?Balance.ArenaTurn:1),speed=Math.Sqrt(b.vx*b.vx+b.vy*b.vy);
                    b.vx=speed*Math.Cos(angle);b.vy=speed*Math.Sin(angle);
                }
            }
            if(!Projectile(b,b.fan?Math.Min(dt,b.life):dt)){b.life=0;continue;}
            b.life-=dt;
            IEnumerable<Body> pool=b.enemy?(IEnumerable<Body>)party:targets;
            foreach(var t in pool){
                if(b.exclusiveTarget!=null&&t!=b.exclusiveTarget)continue;
                if(Ally(f,t)||t.hp<=0||t.guard>0||Math.Abs(t.x-b.x)>40||b.hits.Contains(t.id)||t.Dist(b)>(t is Mob&&((Mob)t).Heavy?37:b.enemy?18:23))continue;
                if(b.enemy){Hit(null,t,b.power);t.guard=.22;b.life=0;break;}
                b.hits.Add(t.id);b.impacts++;
                if(b.secondary){
                    Hit(f,t,b.power,false,"Снаряд");
                    if(!Bounce(b,targets))b.life=0;
                    break;
                }
                double damage=b.power;
                if(f.hero==3&&t.venom>0)damage*=1+Balance.WeakSpot;
                if(b.attack&&b.crit&&t.hp<=t.max*Balance.ExecuteHP&&f.evolutions.Contains(Balance.Execute))
                    damage*=1+Balance.ExecuteBonus;
                Hit(f,t,damage,false,b.secondary?"Вторичный снаряд":"Снаряд");
                if(f.hp>0&&f.hero==5&&++f.directHits>=Balance.OverloadHits){
                    f.directHits=0;
                    Pulse(f,t,EffectKind.Pulse,Balance.OverloadRadius,Balance.OverloadDamage,b.fan?b.hits:null);
                }
                if(t.hp>0){
                    if(f.rank[13]>0||f.hero==4)Slow(f,t,(Balance.FreezeRank*f.rank[13]+(f.hero==4?.86:0))*(duel?Balance.ArenaFrostTime:1));
                    if(f.rank[14]>0||f.hero==3)Poison(f,t,1);
                    if(f.hero==4)IceHit(f,t);
                    if(b.attack&&(b.pierce>0||b.impacts>1)&&f.evolutions.Contains(Balance.IceSpear))IceHit(f,t);
                    if(f.hero==1||b.attack&&f.rank[Balance.Flame]>0)Burn(f,t);
                }
                if(f.hero==1){
                    foreach(var other in pool)if(other!=t&&!Ally(f,other)&&other.hp>0&&other.guard<=0&&other.Dist(t)<68&&(!b.fan||b.hits.Add(other.id))){
                        Hit(f,other,b.power*.48,false,"Взрыв сферы");
                        if(other.hp>0)Burn(f,other);
                    }
                }
                Chain(b,t,targets,duel);
                if(b.pierce<=0){
                    if(!Bounce(b,targets))b.life=0;
                    break;
                }
                b.pierce--;
                b.power*=Balance.PierceScale;
            }
        }
        shots.RemoveAll(b=>b.life<=0);
    }
    void Loot(double dt){
        CollectDrops();
        foreach(var g in gems){
            Fighter best=null;double d=double.MaxValue;
            foreach(var p in party){
                if(p.hp<=0||g.value<0&&p.hp>=p.max)continue;
                double r=p.Dist(g);
                if(r<d&&r<(g.value<0?64:168+p.rank[11]*Balance.MagnetRank)){best=p;d=r;}
            }
            if(best==null)continue;
            if(d<22){
                if(g.value<0)best.Heal(-g.value);
                else {if(practice)best.lesson|=8;Experience(best,g.value);}
                g.value=0;
            }else{
                double a=g.Angle(best);
                if(land==null){g.x+=Math.Cos(a)*dt*440;g.y+=Math.Sin(a)*dt*440;}
                else{
                    a=land.Route(g,best,3,a);
                    land.Slide(g,Math.Cos(a)*dt*440,Math.Sin(a)*dt*440,3);
                }
            }
        }
        gems.RemoveAll(g=>g.value==0);if(gems.Count>440)gems.RemoveRange(0,gems.Count-440);
    }
    IEnumerable<Fighter> Standings(){
        var ranked=party.Where(p=>!p.away)
            .OrderByDescending(p=>relativeHP?p.hp/p.max:p.hp)
            .ThenByDescending(p=>p.frags);
        if(!relativeHP)ranked=ranked.ThenByDescending(p=>p.kills);
        return ranked.ThenBy(p=>p.id);
    }
    void Finish(bool abandoned=false){
        if(phase==5)return;
        CloseRooms();
        int lastPhase=phase;
        bool draw=phase==4&&!abandoned&&!party.Any(p=>p.hp>0&&!p.away);
        timedOut=phase==4&&time<=0&&party.Count(p=>p.hp>0)>1;
        outcome=abandoned?"abandoned":draw?"draw":timedOut?"timeout":"lastAlive";
        phase=5;time=0;
        if(draw){
            finalists=party.Where((p,i)=>!p.away&&(aliveMask&(1<<i))!=0).Select(p=>p.id).ToArray();
            places=finalists.Concat(Standings().Select(p=>p.id).Except(finalists)).ToArray();
            winner=winningTeam=0;
        }else{
            places=Standings().Select(p=>p.id).ToArray();
            winner=places.FirstOrDefault();
            if(Cooperative){
                if(!success)winner=0;
            }else if(Sides&&winner!=0)winningTeam=party.First(f=>f.id==winner).team;
        }
        if(statsPath!=null)SaveStats(lastPhase==4?elapsed:0);
    }
    void SaveStats(double arenaSeconds){
        // Local, opt-in JSON lines. No player names or network addresses.
        var record=new {
            schema=Schema,round,measuredTicks,tickP95Ms=TickP95(),sentBytes,skippedSends,
            seed, duration, armory,workshop,paths,crypt,arenaTime, arenaSeconds, firstContact, firstElimination, quick, practice, lateDeathCap, outcome, finalists, winner, relativeHP, timedOut,
            mode,field,winningTeam,success,wave,bosses,density,mapSize,frequency,curses,supplies,bossEnabled,moonEnabled,
            players=party.Select(p=>new {
                p.id,p.hero,p.team,p.visited,p.sealAt,p.spentAt,p.weapon,p.exchange,p.path,p.trial,p.relic,p.relicUsed,p.saved,p.bot,p.away,p.level,p.kills,p.frags,p.deaths,
                p.arenaHP,p.limitedRevival,p.pendingBeforeArena,p.autoPicks,p.firstAbility,p.firstDash,p.hp,p.max,p.rank,p.damageDone,p.damageTaken,p.arenaDone,p.arenaTaken,p.circleTaken,p.absorbed,
                p.rerolled,p.quickCast,p.strongCast,p.longCast,p.evolutions,p.marks,p.itemsUsed,p.cleansed,p.pact,p.usedShrine,p.bossDamage,p.bossXP,
                meanPickSeconds=p.huntPicks>1?(double?)(p.choiceIntervals/(p.huntPicks-1)):null
            }).ToArray()
        };
        try{
            string line=new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(record);
            System.IO.File.AppendAllText(statsPath,line+Environment.NewLine);
            statsFailed=false;
        }catch(System.IO.IOException){statsFailed=true;}
        catch(UnauthorizedAccessException){statsFailed=true;}
    }
    static double Countdown(double seconds,double dt){
        return seconds<=dt+1e-8?0:seconds-dt;
    }
    public void Update(double dt){
        foreach(var peer in peers)
            for(int i=peer.replies.Count-1;i>=0;i--)
                if((peer.replies[i].life-=dt)<=0)peer.replies.RemoveAt(i);
        if(!Battle)return;
        if(realm!=null){
            realm.Step(dt);
            elapsed=realm.clock;
            if(realm.result!=""){
                phase=5;winner=realm.winner;outcome=realm.result;
                if(statsPath!=null)realm.Log(statsPath,seed);
            }
            return;
        }
        time-=dt;
        if(phase==1){
            if(time<=0){
                phase=2;time=test?(CryptEnabled?32:10):duration;elapsed=0;
                ScheduleHunt(time);PlaceClassic();
                bossAt=Math.Min(35,time*.12);
                foreach(int x in new[]{-1,1})foreach(int y in new[]{-1,1})mobs.Add(NewMob(8,x*1190,y*1190));
                if(mode!=Mode.Survival)for(int i=0;i<party.Count*5*Density;i++)Spawn();
            }
            return;
        }
        if(phase==2&&time<=0){
            if(Cooperative){
                success=mode==Mode.Survival&&party.Any(p=>p.hp>0&&!p.away);Finish();
            }else BeginArena();
            return;
        }
        if(phase==3){
            if(time<=0){
                phase=4;time=test?9:arenaTime;RememberContenders();
                foreach(var p in party){
                    if(p.away)continue;
                    while(p.cards.Length>0){p.autoPicks++;Pick(p,p.cards[0]);}
                }
            }
            return;
        }
        elapsed+=dt;
        if(phase==2&&party.Any(p=>p.room!=null)){
            TickRooms(dt);
        }else Simulate(dt);
        if(phase==2)foreach(var p in party)if(p.requestTrial){
            p.requestTrial=false;BotChoice(p,"crypt",1);
        }
    }
    void Simulate(double dt){
        bool duel=phase==4;
        if(duel){
            double progress=Clamp((elapsed-(test?1:7))/(test?6:arenaTime-13),0,1);
            zone=Arena-(Arena-25)*progress;
            if(time<=0||ArenaDecided()){Finish();return;}
            RememberContenders();
            FieldTick(dt);
        }else if(!insideTrial){
            AdvanceHunt(dt);
            EnvironmentTick(dt);
            foreach(var l in lures)l.time-=dt;
            lures.RemoveAll(l=>l.time<=1e-8);
            spawn-=dt;
            if(spawn<=0&&mode!=Mode.Survival){
                int players=party.Count(p=>!p.away);
                spawn=Balance.SpawnInterval(Progress,players)*(moon?Balance.MoonSpawn:1)/Density;
                if(mobs.Count<MonsterLimit)Spawn();
            }
        }
        foreach(var f in party){
            if(f.away)continue;
            if(f.hp<=0){
                if(!duel&&(f.respawn-=dt)<=1e-8){f.Revive();f.x=f.y=0;f.guard=2;f.ClearCombat();f.shield=f.ShieldMax;}
                continue;
            }
            f.sprint=Countdown(f.sprint,dt);
            f.retreat=Countdown(f.retreat,dt);
            f.parasiteImmunity=Countdown(f.parasiteImmunity,dt);
            f.interactWait=Countdown(f.interactWait,dt);
            f.itemWait=Countdown(f.itemWait,dt);f.haste=Countdown(f.haste,dt);
            f.revengeTime=Countdown(f.revengeTime,dt);
            if(f.shieldTime>0){
                f.shieldTime=Countdown(f.shieldTime,dt);
                if(f.shieldTime==0)f.shield=f.ShieldMax;
            }
            Status(f,dt);if(f.hp<=0)continue;
            f.dash=Countdown(f.dash,dt);f.shoot-=dt;f.nova-=dt;f.think-=dt;f.halo-=dt;f.stale+=dt;
            f.cooldown=Countdown(f.cooldown,dt);f.active=Countdown(f.active,dt);
            if(f.bot)AI(f);else if(f.stale>.65)f.dx=f.dy=0;
            bool dashing=f.boost>0;
            if(f.frozen>0)f.vx=f.vy=0;
            else if(!dashing){
                double magnitude=Math.Max(1,Math.Sqrt(f.dx*f.dx+f.dy*f.dy));
                double speed=f.Speed*(Mud(f)?Balance.MarshSpeed:1)*(f.frost>0?Balance.ArenaSlow:1)*(f.Hidden?Balance.StealthSpeed+(f.strongCast?Balance.ExtraSpeed:0):1);
                f.vx=f.dx*speed/magnitude;f.vy=f.dy*speed/magnitude;
            }
            double oldX=f.x,oldY=f.y;
            Travel(f,dt,dashing&&f.hero==2&&!f.Retreat);
            if(practice&&!f.bot&&!dashing&&f.frozen<=0&&f.walked<80&&(f.dx!=0||f.dy!=0)){
                double mx=f.x-oldX,my=f.y-oldY;
                f.walked+=Math.Sqrt(mx*mx+my*my);
                if(f.walked>=80)f.lesson|=1;
            }
            if(land!=null){
                int tile=Cell(f);
                f.covered=Cover(f);
                f.mire=Mud(f);
                if(land.cells[tile]==Tile.Trap)React(tile,Element.Impact);
            }
            f.running=(oldX!=f.x||oldY!=f.y)?f.running+dt:0;
            if(dashing){
                f.boost-=dt;
                if(duel&&f.boost<=0&&f.relic==2&&!f.relicUsed){
                    f.relicUsed=true;f.sprint=Balance.MoonTime;
                }
                if(f.boost<=0&&f.retreatPending){f.retreat=Balance.RetreatTime+f.rank[19]*Balance.RetreatRank;f.retreatPending=false;}
                if(f.boost<=0&&f.hero==5)Pulse(f,f,EffectKind.Shock,Balance.ShockRadius,Balance.ShockDamage*f.DashPower);
            }
            if(duel&&f.Dist(center)>zone){
                double limit=(zone+64)/f.Dist(center);
                if(limit<1){f.x=center.x+(f.x-center.x)*limit;f.y=center.y+(f.y-center.y)*limit;}
                Hit(null,f,dt*(30+Math.Max(0,12-time)*4),true,"Круг");
            }
            if(f.hp>0&&f.frozen<=0&&!f.Hidden)Attack(f,dt);
        }
        UpdateEffects(dt);
        foreach(var m in mobs){
            if(m.hp<=0)continue;
            Status(m,dt);
            if(m.frozen>0){m.vx=m.vy=0;m.Step(dt);}
            else if(m.hp>0)MobAI(m,dt);
        }
        Shots(dt,duel);mobs.RemoveAll(m=>m.hp<=0);mobs.AddRange(children);children.Clear();
        if(insideTrial)return;
        if(!duel){Loot(dt);ClassicTick();ModeTick(dt);}
        else if(ArenaDecided())Finish();
        else RememberContenders();
    }

    public void Broadcast(){
        if(realm!=null){
            foreach(var peer in peers)if(peer.busy==0)
                peer.Send(realm.Packet(peer.player,Host,round,phase,peer.notice));
            return;
        }
        var sb=new StringBuilder(8000);
        if(insideTrial)sb.Append(",\"room\":1");
        sb.Append(",\"schema\":").Append(Schema).Append(",\"snapshot\":").Append(++snapshot);
        sb.Append(",\"relativeHP\":").Append(relativeHP?1:0)
            .Append(",\"timedOut\":").Append(timedOut?1:0)
            .Append(",\"recipes\":").Append(Balance.RecipeJson)
            .Append(",\"caps\":[").Append(string.Join(",",Balance.Caps)).Append("]");
        sb.Append(",\"outcome\":\"").Append(outcome).Append("\",\"finalists\":[").Append(string.Join(",",finalists)).Append(']');
        ClassicState(sb);ItemState(sb);MapState(sb);EventState(sb);RulesState(sb);
        if(phase==5){
            sb.Append(",\"places\":[").Append(string.Join(",",places)).Append("],\"totals\":{");
            foreach(var p in party)sb.Append('"').Append(p.id).Append("\":[")
                .Append((int)Math.Round(p.damageDone)).Append(',').Append((int)Math.Round(p.damageTaken))
                .Append(',').Append((int)Math.Ceiling(p.arenaHP)).Append(',').Append(p.itemsUsed)
                .Append(',').Append((int)Math.Round(p.bossDamage)).Append(',')
                .Append((int)Math.Round(p.arenaDone)).Append(',').Append((int)Math.Round(p.arenaTaken)).Append(',')
                .Append((int)Math.Round(p.absorbed)).Append(',').Append(p.arenaTaken>0?(int)Math.Round(100*p.circleTaken/p.arenaTaken):-1)
                .Append(',').Append((int)Math.Round(p.damageDone-p.arenaDone-p.neutralDamage)).Append("],");
            Trim(sb);sb.Append('}');
        }
        sb.Append(",\"phase\":").Append(phase).Append(",\"t\":").Append((int)(time*1000)).Append(",\"elapsed\":").Append((int)(elapsed*1000)).Append(",\"zone\":").Append((int)zone).Append(",\"host\":").Append(Host).Append(",\"round\":").Append(round).Append(",\"win\":").Append(winner).Append(",\"duration\":").Append(duration).Append(",\"arenaTime\":").Append(arenaTime).Append(",\"edge\":").Append(Edge).Append(",\"arenaRadius\":").Append(Arena).Append(",\"p\":[");
        foreach(var p in party){
            sb.Append("[").Append(p.id).Append(",\"").Append(p.name).Append("\",").Append(p.hero).Append(',').Append(p.Hidden||p.room!=null&&!insideTrial?"null,null":(int)p.x+","+(int)p.y).Append(',').Append((int)Math.Ceiling(p.hp)).Append(',').Append((int)p.max).Append(',').Append(p.level).Append(',').Append(p.xp).Append(',').Append(p.kills).Append(',').Append(p.frags).Append(',').Append(Math.Max(0,(int)(p.dash*1000))).Append(',').Append(p.boost>0?2:p.flash>0?1:p.guard>0?3:0).Append(',').Append(p.bot?1:p.away?2:0).Append(",[").Append(string.Join(",",p.rank)).Append("],[").Append(string.Join(",",p.cards)).Append("],").Append(p.picks).Append(',').Append((int)(p.nova*1000)).Append(',').Append((int)Math.Ceiling(p.respawn)).Append(',').Append(p.StatusFlags)
                .Append(',').Append(Math.Max(0,(int)Math.Ceiling(p.cooldown*1000)))
                .Append(',').Append(Math.Max(0,(int)Math.Ceiling(p.active*1000)))
                .Append(',').Append(p.Running||p.Tough?1:p.directHits)
                .Append(',').Append(p.Need).Append(',').Append(p.offer)
                .Append(',').Append(p.Pending).Append(',').Append(p.canReroll?1:0)
                .Append(',').Append((p.quickCast?1:0)|(p.strongCast?2:0)|(p.longCast?4:0))
                .Append(',').Append((int)Math.Round(10000*p.hp/p.max))
                .Append(",[").Append(string.Join(",",p.evolutions)).Append("],")
                .Append((int)Math.Ceiling(p.shield)).Append(',').Append((int)Math.Ceiling(p.shieldTime))
                .Append(",[").Append(string.Join(",",p.marks.Select(m=>(int)m))).Append("],")
                .Append(p.deaths).Append(",[").Append((int)p.slots[0]).Append(',').Append(p.charges[0])
                .Append(',').Append((int)p.slots[1]).Append(',').Append(p.charges[1]).Append("],")
                .Append(p.inventoryVersion).Append(',').Append((int)Math.Ceiling(p.itemWait*1000))
                .Append(',').Append((int)Math.Ceiling(p.haste*1000))
                .Append(',').Append(Nearby(p)).Append(',').Append((int)Math.Ceiling(p.interactWait*1000))
                .Append(',').Append(p.covered?1:p.mire?2:0)
                .Append(',').Append((int)p.pact).Append(',').Append(p.usedShrine?1:0)
                .Append(',').Append(p.bossXP).Append(',').Append(mode==Mode.Traitor&&phase<3?0:p.team).Append(',').Append(p.roleShield).Append(',').Append(ClassicPlayer(p)).Append("],");
        }
        Trim(sb);sb.Append("],\"m\":[");
        foreach(var m in mobs)sb.Append('[').Append(m.id).Append(',').Append((int)m.x).Append(',').Append((int)m.y).Append(',').Append(m.type).Append(',').Append(m.flash>0?1:0).Append(',').Append((int)(m.hp/m.max*100)).Append(',').Append(m.StatusFlags|(m.type==5&&m.skill<=.65?16:0)).Append(',').Append((int)(m.dir*100))
            .Append(',').Append((m.golden?1:0)|(m.warded?2:0)|(m.summoned?4:0)|(m.invader?8:0)|(m.Role==MonsterRole.Elite?16:0)).Append("],");
        Trim(sb);sb.Append("],\"g\":[");
        foreach(var g in gems)sb.Append('[').Append(g.id).Append(',').Append((int)g.x).Append(',').Append((int)g.y).Append(',').Append(g.value).Append("],");
        Trim(sb);sb.Append("],\"b\":[");
        foreach(var b in shots)sb.Append('[').Append(b.id).Append(',').Append((int)b.x).Append(',').Append((int)b.y).Append(',').Append(b.enemy?6:b.owner.hero).Append(',').Append((int)(Math.Atan2(b.vy,b.vx)*100)).Append(',').Append(b.enemy?0:b.owner.id).Append(',').Append(b.crit?1:b.secondary?2:0).Append("],");
        Trim(sb);sb.Append("],\"fx\":[");
        foreach(var e in effects){
            sb.Append('[').Append((int)e.kind).Append(',').Append(e.owner.id)
                .Append(',').Append((int)e.x).Append(',').Append((int)e.y)
                .Append(',').Append((int)e.endX).Append(',').Append((int)e.endY)
                .Append(',').Append((int)e.radius).Append(',').Append((int)(e.age*1000))
                .Append(',').Append((int)(e.duration*1000)).Append("],");
        }
        Trim(sb);sb.Append("],\"arc\":[");
        foreach(var arc in arcs)sb.Append('[').Append(string.Join(",",arc)).Append("],");
        arcs.Clear();Trim(sb);sb.Append("]}");string suffix=sb.ToString();
        foreach(var peer in peers){
            var p=peer.player;
            if(p!=null&&p.room!=null&&!insideTrial){
                p.room.peers.Add(peer);
                p.room.Broadcast();
                p.room.peers.Clear();
                if(Battle&&statsPath!=null)sentBytes+=peer.payloadBytes;
                continue;
            }
            string own=p!=null&&p.Hidden?",\"pos\":["+(int)p.x+","+(int)p.y+"]":"";
            if(p!=null){
                Body target=null;
                if((phase==2||phase==4)&&p.hp>0&&!p.Hidden&&p.frozen<=0)
                    target=Nearest(p,AttackRange(p,phase==4));
                own+=",\"session\":\""+p.session+"\",\"target\":"+(target==null?0:target.id)
                    +",\"autoPicks\":"+p.autoPicks+",\"arenaHP\":"+(int)Math.Ceiling(p.arenaHP)
                    +",\"defeat\":\""+p.defeat+"\",\"practice\":"+(practice?1:0);
            }
            if(p!=null&&p.cards.Length>0&&(phase==2||phase==3))own+=",\"forecast\":"+p.Forecast(phase==3);
            if(p!=null&&p.deathCap>0)own+=",\"reviveHP\":"+p.RespawnHP;
            if(p!=null&&phase==5)own+=",\"recentHits\":["+string.Join(",",p.recentHits)+"]";
            if(p!=null&&practice)own+=",\"lesson\":"+p.lesson;
            if(p!=null&&peer.replies.Count>0)
                own+=",\"replies\":["+string.Join(",",peer.replies.Select(r=>r.json))+"]";
            own+=PrivateRole(p);
            string layout=land==null?null:land.layout;
            if(layout!=null&&peer.sentLayout!=layout)
                own+=",\"tiles\":\""+layout+"\",\"regions\":["+string.Join(",",land.regions)+"]";
            if(peer.Send("{\"me\":"+(p==null?0:p.id)+own+",\"url\":\""+Server.link+"\",\"msg\":\""+peer.notice+"\""+suffix)){
                peer.sentLayout=layout;
                if(Battle&&statsPath!=null)sentBytes+=peer.payloadBytes;
            }else if(Battle&&statsPath!=null)skippedSends++;
        }
    }
    void Trim(StringBuilder sb){if(sb[sb.Length-1]==',')sb.Length--;}
}
