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
    public static readonly int[] Cooldown = {14,18,20,16,20,18};
    public const double DashTime=.165, DashSpeed=735, DashGuard=.32;
    public const double RunTime=2, RunRate=.15, FanDamage=23, FanArena=4;
    public const double RainRadius=135, RainTime=3, Warning=.4, RainDamage=12;
    public const double FireRadius=250, FireTime=.65, FireDamage=65;
    public const double BurnTime=2, BurnDamage=2, TrailWidth=39, TrailTime=2, TrailDamage=14;
    public const double LowHP=.35, Fortitude=.15, BastionTime=3, Bastion=.4, ArenaCap=.5;
    public const double RamRadius=55, RamDamage=34, Push=85;
    public const double StealthTime=2, StealthSpeed=1.45, WeakSpot=.15, CloudRadius=90, CloudTime=2.5;
    public const double FreezeWindow=3, FreezeTime=1.2, PlayerFreeze=.5, Immunity=3;
    public const int FreezeHits=4, OverloadHits=5;
    public const double IceRadius=235, IceSlow=2, IceTrailSlow=1.2;
    public const double StormTime=4, StormRange=490, StormDamage=8, ChainBonus=.2;
    public const double OverloadRadius=105, OverloadDamage=12, ShockRadius=145, ShockDamage=32;
    public const double EffectTick=.5, ArenaSlow=.7, MobSlow=.51;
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
