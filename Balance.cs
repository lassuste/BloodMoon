using System;

// Hero order matches the IDs used by the lobby and sprite sheet.
static class Balance {
    public static readonly int[] HP = {110,100,155,95,115,125};
    public static readonly int[] Speed = {207,192,178,226,194,183};
    public static readonly int[] Damage = {17,23,35,11,20,27};
    public static readonly double[] Interval = {.41,.59,.77,.31,.52,.65};
    public static readonly int[] ShotSpeed = {490,380,415,555,445,480};

    public static readonly int[] MobHP = {23,14,68,31,34,53,42,10,560};
    public static readonly int[] MobSpeed = {82,131,55,110,66,93,65,161,53};
    public static readonly int[] Contact = {11,11,22,11,11,18,11,6,28};
    public static readonly int[] Reward = {2,2,5,2,2,5,2,1,20};
    public static readonly int[] Caps = {8,4,6,3,7,3,3,3,4,4,5,4,4,3,4,3,4,3,4,4};
    public const int SpeedRank=18, HealthRank=35, MagnetRank=42;
    public const double RateRank=.21, DamageRank=.24, ArmorRank=.08, BallisticsRank=.16;
    public const double CritRank=.12, RageRank=.24, DashRank=.60, AssaultRank=.45;
    public const double ArenaAttack=.205, DashCooldown=3.2;
    public static double ArenaScale(int level){
        return 1/(1+Math.Max(0,level-7)*.055);
    }
    public static int Need(int level){
        int late=Math.Max(0,level-12);
        return 4+level*2+late*late/6;
    }
    public static double SpawnInterval(double progress,int players){
        return 1/((1.7+progress*2.35)*Math.Pow(players,.8));
    }
}
