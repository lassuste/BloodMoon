using System;
using System.Linq;

// Values are shared with classic.js and the local match log.
enum Trial { None, Active, Won, Exit, Dead, Interrupted }
partial class Fighter {
    public Game room;
    public Trial trial;
    public bool requestTrial,relicUsed;
    public int relic;
    public double trialLeft,saved,sprint;
    public void ResetTrial(){
        room=null;trial=Trial.None;requestTrial=relicUsed=false;
        relic=0;trialLeft=saved=sprint=0;
    }
}

partial class Game {
    bool crypt=true,insideTrial;
    bool CryptEnabled{get{return !insideTrial&&mode==Mode.Classic&&crypt&&duration>=Balance.CryptMinimum;}}
    bool CanEnter(Fighter f){
        return CryptEnabled&&time+1e-8>=Balance.CryptGate&&f.trial==Trial.None;
    }
    string EnterTrial(Fighter f){
        if(!CanEnter(f))return f.trial==Trial.None?"Вход закрыт":"Попытка уже потрачена";
        var room=new Game{
            insideTrial=true,phase=2,time=time,elapsed=elapsed,round=round,duration=duration,
            seed=seed,land=Terrain.Crypt(),Edge=Balance.CryptEdge,serial=100000000,
            rng=new Random(seed^0x7bc),paths=paths,curses=curses,supplies=supplies,
            lateDeathCap=lateDeathCap,moonEnabled=false,armory=false,workshop=false,crypt=false
        };
        room.party.Add(f);
        for(int i=0;i<Balance.CryptPack.GetLength(0);i++){
            var pack=Balance.CryptPack;
            room.mobs.Add(room.NewMob(pack[i,0],pack[i,1],pack[i,2]));
        }
        // Keep the same fighter. Projectiles and lingering world effects cannot cross the door.
        shots.RemoveAll(b=>b.owner==f);effects.RemoveAll(e=>e.owner==f);lures.RemoveAll(l=>l.owner==f);
        foreach(var m in mobs)m.Forget(f);
        f.room=room;f.trial=Trial.Active;f.trialLeft=Balance.CryptSeconds;
        f.x=0;f.y=200;f.covered=f.mire=false;f.inventoryVersion++;
        return "Выживите в склепе";
    }
    void EndTrial(Fighter f,Trial outcome){
        f.room=null;f.trial=outcome;f.trialLeft=0;
        f.x=Terrain.X(refuge);f.y=Terrain.Y(refuge);
        f.inventoryVersion++;
        f.interactWait=Balance.InteractionTime;
        f.dx=f.dy=0;f.think=0;
    }
    void CloseRooms(){
        foreach(var f in party)if(f.room!=null)EndTrial(f,Trial.Interrupted);
    }
    void TickRooms(double dt){
        // No world targeting, splash, AI, zones, XP, loot attraction or boss rewards
        // can see a guest. Restore roster order before broadcasting or checking seats.
        var roster=party;
        party=roster.Where(f=>f.room==null).ToList();
        try{Simulate(dt);}finally{party=roster;}
        foreach(var f in roster){
            var room=f.room;
            if(room==null)continue;
            room.time=time;room.elapsed=elapsed;
            foreach(var l in room.lures)l.time-=dt;
            room.lures.RemoveAll(l=>l.time<=1e-8);
            room.Simulate(dt);
            f.trialLeft=Countdown(f.trialLeft,dt);
            if(f.hp<=0)EndTrial(f,Trial.Dead);
            else if(f.trialLeft<=0)EndTrial(f,Trial.Won);
        }
    }
}
