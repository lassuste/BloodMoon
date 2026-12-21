using System;
using System.Linq;
using System.Globalization;

// Run with build.ps1 -MoonProbe. Keep live combat code, freeze only the targets.
// Reports combined damage per second (not damage per target or a PvP win rate).
partial class Dominion {
    static double Probe(int hero,int branch,int distance,int count,int seed){
        var seats=Enumerable.Range(1,2).Select(i=>new Fighter{id=i,hero=hero,name="Probe"+i}).ToList();
        var run=new Dominion(seats,seed);
        var h=run.players[0];
        run.Travel(h,h.id);
        h.x=h.y=0;
        run.beasts.Clear();run.zones.Clear();
        for(int i=0;i<count;i++){
            run.beasts.Add(new Beast{id=++run.serial,room=h.id,x=distance,
                y=i==0?0:i==1?-70:70,post=At(distance,0),hp=100000,max=100000,stun=999});
        }
        if(branch>=0){
            h.level=21;
            h.active=branch;
            h.ranks[branch]=20;
            h.Recalculate();
            h.hp=h.max;
        }
        run.step=.025;
        for(int frame=0;frame<800;frame++){
            run.clock+=run.step;
            if(branch>=0&&h.cast<=0)run.Spell(h);
            run.HeroStep(h);
            run.BattleStep();
        }
        if(run.beasts.Any(m=>m.moving||m.stun<900))throw new Exception("Target moved");
        return run.beasts.Sum(m=>m.max-m.hp)/20;
    }
    public static void Main(){
        Console.WriteLine("hero,branch,near,far,near_three");
        for(int hero=0;hero<6;hero++)for(int branch=-1;branch<3;branch++){
            var row=new[]{new[]{70,1},new[]{280,1},new[]{70,3}}.Select(pair=>
                Enumerable.Range(41,20).Average(seed=>Probe(hero,branch,pair[0],pair[1],seed))
                .ToString("F1",CultureInfo.InvariantCulture));
            Console.WriteLine(hero+","+branch+","+string.Join(",",row));
        }
    }
}
