using System;
using System.Linq;
using System.Globalization;

// The same path through Input/Update as a real lobby. No shortened clocks or free gear.
partial class Game {
    public static void Main(){
        System.Threading.Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
        Console.WriteLine("seed,seats,hunt,features,visits,seals,weapons,trades,paths,attempts,won,relics,procs,arenaHP,firstOut,arenaSeconds");
        foreach(int hunt in new[]{60,180,300,600})foreach(int n in new[]{1,2,4,8})
            new Game().ClassicRun(n,hunt,2000+n+hunt,true);
        foreach(int map in new[]{501,502,503,504}){
            new Game().ClassicRun(4,300,map,map%2==0);
            new Game().ClassicRun(4,300,map,map%2!=0);
        }
    }
    void ClassicRun(int n,int hunt,int map,bool enabled){
        fixedSeed=map;duration=hunt;arenaTime=60;
        for(int i=0;i<n;i++){
            var peer=new Peer();peers.Add(peer);
            Input(peer,new Command{op="join",hero=(map+i)%6,name="Seat"});
        }
        foreach(string rule in new[]{"armory","workshop","crypt","paths"})
            Input(peers[0],new Command{op="option",name=rule,choice=enabled?1:0});
        Input(peers[0],new Command{op="start"});
        if(party.Count!=Math.Max(n,2))throw new Exception("Party size");
        foreach(var f in party)f.bot=true;
        for(int frame=0;Battle&&frame<(hunt+80)*40;frame++){
            Update(.025);
            if(phase==2&&(CryptEnabled!=(hunt>=300&&enabled)||(refuge>=0)!=enabled))
                throw new Exception("Hunt flags");
            if(phase>=3&&party.Any(f=>f.room!=null||f.hp>f.arenaHP))
                throw new Exception("Room leak or healing");
        }
        if(phase!=5||places.Length!=party.Count||winner==0&&outcome!="draw")
            throw new Exception("Final result");
        Console.WriteLine(string.Join(",",new object[]{map,n,hunt,enabled?1:0,
            party.Count(f=>f.visited>=0),party.Count(f=>f.sealAt>=0),party.Count(f=>f.weapon!=0),
            party.Count(f=>f.exchange!=0),party.Count(f=>f.path!=0),party.Count(f=>f.trial!=Trial.None),
            party.Count(f=>f.trial==Trial.Won),party.Count(f=>f.relic!=0),party.Count(f=>f.relicUsed),
            Math.Round(party.Average(f=>f.arenaHP),2),Math.Round(firstElimination,3),Math.Round(elapsed,3)}));
        foreach(var peer in peers)peer.player.bot=false;
        Input(peers[0],new Command{op="rematch",round=round});
        if(phase!=1||round!=2||party.Count!=Math.Max(2,n)||party.Any(f=>f.sealAt>=0||f.path+f.weapon+f.exchange+f.relic!=0||f.trial!=Trial.None))
            throw new Exception("Rematch reset");
        while(phase==1)Update(.025);
        if(phase!=2)throw new Exception("Next hunt");
    }
}
