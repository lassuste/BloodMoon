using System;
using System.Linq;
using System.Globalization;

// The first seat stays in its base. Only the second seat explores and attacks.
partial class Dominion {
    public static void Main(){
        Console.WriteLine("hero,seed,seconds,condition,winner,firstPoint,level,captures,hearts");
        for(int i=0;i<6;i++){
            int map=41+i;
            var seats=Enumerable.Range(1,2).Select(j=>new Fighter{
                id=j,hero=i,name="Test"+j,bot=j==2
            }).ToList();
            var d=new Dominion(seats,map);
            var h=d.players[1];
            for(int j=0;j<40*1500&&d.result=="";j++)d.Step(.025);
            Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                "{0},{1},{2:F2},{3},{4},{5},{6},{7},{8}",
                i,map,d.clock,d.result==""?"ongoing":d.result,d.winner,h.levels.FirstOrDefault(),h.level,h.captures,h.hearts));
        }
    }
}
