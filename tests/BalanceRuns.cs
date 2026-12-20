using System;
using System.Linq;
using System.Globalization;

// Run with build.ps1 -Balance. Normal simulation ticks, no network or wall-clock timers.
partial class Game {
    public static void Main(string[] args){
        System.Threading.Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
        int offset=args.Length==0?0:int.Parse(args[0]);
        bool shortRun=args.Length>1&&args[1]=="duel";
        Console.WriteLine("mode,seed,arena,players,heroes,traitor,winner,team,seconds,timeout");
        for(int field=0;field<6;field++){
            for(int i=0;i<6;i++)for(int j=i+1;j<6;j++)for(int k=0;k<2;k++){
                int map=offset+10000+field*1000+i*100+j*10+k;
                new Game().Sample(Mode.Duel,field,map,new[]{i,j},-1);
                new Game().Sample(Mode.Duel,field,map,new[]{j,i},-1);
            }
        }
        if(shortRun)return;
        foreach(int n in new[]{3,4,6,8})for(int run=0;run<12;run++){
            int seat=(run+offset/1000)%n;
            var heroes=Enumerable.Range(0,n).Select(i=>(12+i-seat+run)%6).ToArray();
            new Game().Sample(Mode.Traitor,(run/2+n+offset/1000)%6,offset+20000+n*100+run,heroes,seat);
        }
        for(int run=0;run<36;run++){
            var shuffle=new Random(offset+40000+run);
            var players=Enumerable.Range(0,6).OrderBy(i=>shuffle.Next()).ToArray();
            new Game().Sample(Mode.Duel,run%6,offset+30000+run,players,-1);
        }
    }
    void Sample(Mode kind,int arena,int map,int[] heroes,int seat){
        fixedSeed=map;mode=kind;selectedField=(Field)arena;duration=arenaTime=60;
        foreach(var hero in heroes){
            var p=new Peer();peers.Add(p);
            Input(p,new Command{op="join",hero=hero,name="Bot"});
        }
        Input(peers[0],new Command{op="start"});
        // Fix the secret seat only in this test, independently of the live role draw.
        if(seat>=0)traitor=party[seat];
        foreach(var f in party){
            f.bot=true;
            if(seat>=0)f.team=f==traitor?2:1;
        }
        for(int tick=0;Battle&&tick<6000;tick++){
            if(traitor!=null&&tick%20==0&&traitor.hp>0)Sabotage(traitor);
            Update(.025);
            if(phase==4&&(gems.Count>0||drops.Count>0||party.Any(f=>f.hp>f.arenaHP)))
                throw new Exception("Arena loot or healing on map "+map);
        }
        if(phase!=5||(winner==0&&outcome!="draw"))throw new Exception("Unfinished match on map "+map);
        Console.WriteLine("{0},{1},{2},{3},{4},{5},{6},{7},{8:F3},{9}",mode,seed,field,heroes.Length,
            string.Join("-",heroes),seat,party.FindIndex(f=>f.id==winner),winningTeam,elapsed,timedOut?1:0);
    }
}
