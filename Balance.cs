using System;

// Hero order matches the IDs used by the lobby and sprite sheet.
static class Balance {
    public static readonly int[] HP = {110,100,155,95,115,125};
    public static readonly int[] Speed = {207,192,178,226,194,183};
    public static readonly int[] Damage = {17,23,35,11,20,27};
    public static readonly double[] Interval = {.41,.59,.77,.31,.52,.65};
    public static readonly int[] ShotSpeed = {490,380,415,555,445,480};

    // Classic. Keep profile modifiers separate from class/skill ranks.
    public const int PathLevel=8, SealPerPlayers=2, SealMinimum=2, SealRadius=46;
    public const int HuntRange=490,ArenaRange=1180;
    public const double SpreadRange=.64,SpreadAngle=.52,HeavyDelay=1.25;
    public const double IceLength=375,IceWidth=55,RetreatTime=1.25,RetreatDefense=.25;
    public const int CryptMinimum=300,CryptGate=25,CryptSeconds=15,CryptEdge=320;
    public const double Shard=12,MoonSpeed=.15,MoonTime=1.25;
    public static readonly int[,] CryptPack={
        {2,-235,-155},{2,235,-155},{4,-230,160},{4,230,160},{5,0,-245},{1,-150,30},{1,150,30}
    };
    public const double InterceptLength=520,InterceptWidth=55,FireLength=335,FireWidth=48,FireLineTime=2.5;
    public const double VeilRange=145,VeilTime=3.5,StormMark=185,MarkAhead=245,RetreatRank=.15;
    public const double BotTrialHP=.72,BotSupplyHP=.70,BotSealHP=.55;
    // Arena-only coefficients for the primary attack, in lobby hero order.
    public static readonly double[] ArenaPower={1.10,1.18,.79,.96,1.15,.84};
    public static readonly double[] ArenaVelocity={1,1.15,1,1,1.15,1};
    public const double TraitorVolley=.8;
    public const int TraitorShield=115, ExtraShield=60, BossCount=3, BossPause=10, WaveInterval=12, SabotageWait=24;
    public const int WallHealth=80, LavaRadius=87, LavaDps=19, LavaPeriod=6, GravePeriod=7;
    public const int Shaman=9,Parasite=10,Herald=11;
    public const int BossMinimum=300, BossRange=680, BossShot=14, SummonLimit=15, BreakLimit=2;
    public const int ContributionPool=120, BossGem=12, GoldReward=32, AuraRange=155;
    public const double MoonStart=.80, MoonSpawn=.78, VolleyTime=3.2, AuraBonus=.25;
    public const double ParasiteTime=1.2, ParasiteGrace=4;
    public const double PactPower=.20, PactHealth=.12, PactRate=.20, PactRisk=.12;
    public static readonly MonsterRole[] Roles={
        MonsterRole.Common,MonsterRole.Common,MonsterRole.Elite,MonsterRole.Specialist,
        MonsterRole.Specialist,MonsterRole.Elite,MonsterRole.Specialist,MonsterRole.Common,
        MonsterRole.Guardian,MonsterRole.Elite,MonsterRole.Specialist,MonsterRole.Boss
    };
    public static readonly int[] MobHP = {23,14,68,31,34,53,42,10,560,95,24,3600};
    public static readonly int[] MobSpeed = {82,131,55,110,66,93,65,161,53,75,148,60};
    public static readonly int[] Contact = {11,11,22,11,11,18,11,6,28,15,8,24};
    public static readonly int[] Reward = {2,2,5,2,2,5,2,1,20,7,3,0};
    public static readonly int[] Caps = {5,5,5,3,5,3,3,4,4,4,4,4,3,3,4,3,3,3,3,3,3,3,3,3,3,3};
    // Relative weights 5:4 retain access to every general skill.
    public static readonly int[][] Favored = {
        new[]{2,6,8,12,Bounce}, new[]{0,3,9,16,Flame}, new[]{4,6,10,18,Thorns},
        new[]{1,7,8,14,Phantom}, new[]{3,9,10,13,Barrier}, new[]{2,9,15,16,Focus}
    };
    public const int BaseWeight=4, FavoredWeight=5;
    public const int SpeedRank=12, HealthRank=20, MagnetRank=35;
    public const double RateRank=.15, DamageRank=.15, ArmorRank=.06, BallisticsRank=.20;
    public const double CritRank=.08, RageRank=.18, DashRank=.35, AssaultRank=.45;
    public const double DashCooldown=3.2, DashMinimum=1.5, IceTrailRank=.35;
    public const double VolleyScale=.72, PierceScale=.78, CritChance=.05, CritDamage=1.85;
    public const double BladeDps=165, ArenaBladeDps=35, FlashBase=9, FlashRank=10, FlashInterval=2.8;
    public const double FreezeRank=.44, PoisonRank=2.5, ArenaPoisonRank=.65, PoisonTime=2;
    public const double ChainRange=185, ChainFirst=.54, ChainRank=.09, ChainDecay=.65;
    public const double HaloRank=.20, HaloInterval=3.5, HaloPower=16, ArenaHaloPower=3;
    public const double SeekRank=2, TurnLimit=8, RageThreshold=.45;
    public const double ArenaAttack=.205, ArenaFlash=.26, ArenaTurn=.44, ArenaFrostTime=.55;
    public const int Flame=20, Barrier=21, Thorns=22, Bounce=23, Focus=24, Phantom=25;
    public const int QuickCast=26, StrongCast=27, LongCast=28, EvolutionStart=29;
    public const int Execute=0, IceSpear=1, Inferno=2, Toxic=3, Revenge=4, Army=5;
    public const int RecipeRank=3, EvolutionLimit=2;
    public static readonly int[][] Recipes={
        new[]{0,8},new[]{6,13},new[]{5,Flame},new[]{14,15},new[]{10,Thorns},new[]{19,Phantom}
    };
    public static readonly string RecipeJson="["+string.Join(",",Array.ConvertAll(Recipes,
        pair=>"["+string.Join(",",pair)+"]"))+"]";
    public const double FlameDamage=1.5, BarrierRank=8, BarrierTime=12, ReflectRank=.15;
    public const double BounceRange=235, BounceScale=.65, FocusRank=.08;
    public const double PhantomLife=2.4, PhantomInterval=.8, PhantomRange=360, PhantomDamage=7;
    public const double ExecuteHP=.3, ExecuteBonus=.5, RevengeRadius=128, RevengeDamage=30, RevengeTime=4;
    public const double CastReduction=.10, CastPower=.20, ExtraDefense=.05, ExtraSpeed=.15;
    public const double ExtraTime=.5, ExtraRadius=.2;
    public const int Preparation=7;
    public const int Reach=104,RangerReach=310,ZoneLimit=32,CacheXP=5;
    public const int HazardMob=36,HazardHero=12;
    public const double WarningTime=1.5,IceTime=6,PortalTime=3,InteractionTime=.7,MarshSpeed=.68;
    public const int MarkLimit=2, MaxCharges=2, DropLimit=64, PotionHP=25;
    public const int PickupRange=48, SwapRange=90, LureRange=340;
    public const double Fragility=.10, Weakness=.10, SlowMark=.08, HealingLoss=.15, Exhaustion=.15, Attraction=.35;
    public const double ItemChance=.14, ItemCooldown=1.5, HasteTime=5, HasteBonus=.30, LureTime=5;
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
