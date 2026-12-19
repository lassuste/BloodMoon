using System;
using System.Linq;

// Compile with the same sources as the server and /main:Game. No sockets or wall clock required.
partial class Game {
    static void Check(bool ok,string message){
        if(!ok)throw new Exception(message);
    }
    static void Close(double got,double expected,string message){
        Check(Math.Abs(got-expected)<.00001,message+" "+got+" != "+expected);
    }
    Fighter Add(int hero){
        var peer=new Peer();
        peers.Add(peer);
        Input(peer,new Command{op="join",hero=hero,name="Test"});
        peer.player.guard=0;
        return peer.player;
    }
    void Tick(int frames){
        for(int i=0;i<frames;i++)Update(.025);
    }
    void Fire(Fighter f,Body target){
        shots.Add(new Bolt{owner=f,x=target.x,y=target.y,life=1,power=10,id=++serial});
        Shots(.025,phase==4);
    }
    void Hunt(int hero){
        var f=Add(hero);
        var other=Add(1);
        other.x=20;
        phase=2;time=60;spawn=30;
        f.dx=1;
        f.shoot=other.shoot=10;
        if(hero==0){
            Cast(f);
            Check(f.cooldown==0,"empty rain");
        }
        var m=NewMob(2,32,0);
        mobs.Add(m);
        m.hp=m.max=5000;m.speed=0;m.cd=100;
        Input(peers[0],new Command{op="ability"});
        Check(f.cooldown==Balance.Cooldown[hero],"cast");
        int count=effects.Count;
        if(hero!=3)Input(peers[0],new Command{op="ability"});
        Check(effects.Count==count,"duplicate cast");
        if(hero==0){
            m.x=35;
            Tick(12);
            Check(m.hp==m.max&&effects[0].x==32,"fixed warning");
        }
        if(hero==3){
            Check(f.Hidden&&!Visible(f),"stealth");
            Check(f.active>0,"stealth timer");
        }
        Dash(f);Dash(f);
        Check(f.guard>0&&!f.Hidden,"dash");
        Check(shots.Count==(hero==0?5:0),"exclusive fan");
        Tick(9);
        if(hero==1)Check(m.burn>0&&m.hp<m.max,"fire");
        if(hero==2)Check(m.x>90&&f.Protected,"ram");
        if(hero==3)Check(m.source==f&&m.venom>0,"cloud");
        if(hero==4)Check(m.frozen>0&&m.frost>0,"ice ring and trail");
        if(hero==5)Check(effects.Any(e=>e.kind==EffectKind.Shock&&e.x>100),"dash end");
        Tick(160);
        Check(effects.Count==0,"expired areas");
        if(hero!=4)Check(m.hp<m.max,"ability damage");
        Check(other.hp==other.max&&other.StatusFlags==0&&other.x==20,"hunt PvP");
        Check(f.cooldown>0,"cooldown");
        f.hp=12;time=.01;
        Tick(1);
        Check(phase==3&&f.hp==12&&f.cooldown==0&&f.dash==0&&shots.Count==0,"transition");
        Input(peers[0],new Command{op="ability"});
        Check(f.cooldown==0,"countdown");
        time=.01;Tick(1);
        Leave(peers[1]);
        Check(phase==5&&winner==f.id,"disconnect");
        Input(peers[0],new Command{op="back"});
        Check(phase==0&&party.Count==1&&f.hp==f.max&&f.level==1,"rematch");
    }
    void Duel(){
        var knight=Add(2);
        var assassin=Add(3);
        phase=4;time=60;zone=760;
        knight.hp=50;
        Hit(assassin,knight,10);
        Close(knight.hp,41.5,"low HP");
        Cast(knight);
        Hit(assassin,knight,10);
        Close(knight.hp,36.5,"arena reduction cap");
        knight.guard=1;
        Hit(null,knight,10,true);
        Close(knight.hp,26.5,"zone");
        knight.guard=0;
        Cast(assassin);
        Check(Nearest(knight,1000)==null,"no targeting");
        Attack(knight,.025);
        Check(shots.Count==0,"no auto attack against hidden target");
        Fire(knight,assassin);
        Close(assassin.hp,85,"projectile in flight");
        Cast(assassin);
        Check(!assassin.Hidden&&assassin.cooldown>0,"voluntary exit");
        knight.active=0;knight.hp=100;
        Fire(assassin,knight);Fire(assassin,knight);
        Close(knight.hp,78.5,"weak spot");
        Status(knight,.35);
        Close(knight.hp,77.85,"poison not amplified");
        knight.ClearStatus();
        assassin.hero=4;
        for(int i=0;i<4;i++)Fire(assassin,knight);
        Close(knight.frozen,.5,"freeze duration");
        for(int i=0;i<20;i++)Status(knight,.025);
        Freeze(assassin,knight);
        Check(knight.frozen==0&&knight.immune>0,"immunity");
        knight.hp=150;
        assassin.hero=5;
        for(int i=0;i<5;i++)Fire(assassin,knight);
        Check(assassin.directHits==0&&effects.Count==1,"single overload");
        Close(knight.hp,100-(5*Balance.ChainBonus*Balance.Damage[5]+Balance.OverloadDamage)*Balance.ArenaAttack,"duel chain");
    }
    void Mechanics(){
        var f=Add(0);Add(0);
        phase=2;time=60;spawn=30;
        double interval=f.Delay;
        for(int i=0;i<80;i++){
            Input(peers[0],new Command{op="move",x=1});
            Tick(1);
        }
        Close(f.Delay,interval/1.15,"running");
        f.dx=0;Tick(1);
        Close(f.Delay,interval,"stopped");
        for(int kind=0;kind<9;kind++){
            elapsed=0;var early=NewMob(kind,0,0);
            elapsed=duration;var late=NewMob(kind,0,0);
            Check(early.hp==late.hp&&early.speed==late.speed,"scaling");
        }
        var boss=NewMob(8,0,0);
        Freeze(f,boss);
        Check(boss.frozen==0,"guardian");
        Hit(f,boss,10000);Hit(f,boss,10000);
        Check(gems.Count==4&&gems.Sum(g=>Math.Max(0,g.value))==20,"guardian rewards");
        Loot(.025);
        Check(gems.Count(g=>g.value<0)==3,"full HP");
        var target=NewMob(2,f.x+60,0);
        target.hp=target.max=1000;
        mobs.Add(target);
        f.hero=1;Cast(f);
        for(int i=0;i<26;i++)UpdateEffects(.025);
        Close(target.max-target.hp,Balance.FireDamage,"single ring");
        Check(target.burner==f,"burn owner");
        Hit(null,f,500);
        Check(f.hp==0,"death");
        Tick(79);
        Check(f.hp==0,"respawn delay");
        Tick(1);
        Check(f.hp==Math.Ceiling(f.max*.35)&&f.cooldown>0,"respawn HP and cooldown");
        Leave(peers[0]);
        Check(target.burn==0&&effects.Count==0,"leave cleanup");
    }
    void Choices(){
        rng=new Random(21);
        var f=Add(0);
        Add(1);
        phase=2;time=60;spawn=60;
        gems.Add(new Gem{value=24});
        Loot(.025);
        Check(f.Pending==3&&f.level==4&&f.cards.Distinct().Count()==3,"stacked XP");
        var old=f.cards;
        var roll=new Command{op="reroll",offer=f.offer,level=0};
        Input(peers[0],roll);
        Check(f.Pending==3&&f.rerolled&&!f.canReroll&&!f.cards.Intersect(old).Any(),"free reroll");
        int fresh=f.offer;
        Input(peers[0],new Command{op="reroll",offer=fresh});
        Input(peers[0],new Command{op="pick",offer=roll.offer,choice=f.cards[0]});
        Input(peers[0],new Command{op="pick",offer=fresh,choice=99});
        Check(f.offer==fresh&&f.Pending==3,"stale offer, exhausted reroll or invalid card");
        var cmd=new Command{op="pick",offer=fresh,choice=f.cards[0]};
        Input(peers[0],cmd);
        Input(peers[0],cmd);
        Check(f.picks==1&&f.Pending==2&&f.rank.Sum()==1,"replayed choice");
        f.level=110;
        while(f.cards.Length>0){
            int level=f.picks+2;
            var options=f.cards;
            int available=f.rank.Where((n,i)=>n<Balance.Caps[i]).Count();
            bool milestone=level==10||level==20||level==30;
            Check(options.Distinct().Count()==Math.Min(3,available+(milestone?1:0)),"distinct cards");
            Check(options.All(k=>k>=20||f.rank[k]<Balance.Caps[k]),"capped offers");
            Check(options.Count(k=>k>=20)==(milestone?1:0),"milestone in sequence");
            Pick(f,options[0]);
            Check(f.picks<111,"finite queue");
        }
        Check(f.quickCast&&f.strongCast&&f.longCast&&f.rank.SequenceEqual(Balance.Caps),"full build");
        Check(f.Pending==0&&f.hp==110&&f.max==210,"pool exhaustion, no healing");
        Close(f.CastCooldown,12.6,"active cooldown");
        Close(f.Delay,.41/1.75,"attack speed");
        Close(f.Speed,267,"movement speed");
        Close(f.Cool,1.8,"dash ranks");
        f.Reset();
        Check(!f.rerolled&&!f.quickCast&&!f.strongCast&&!f.longCast&&f.Pending==0,"reset choices");
        f.level=4;Cards(f);time=.01;Tick(1);
        Check(phase==3&&f.Pending==3&&f.canReroll,"preparation preserves choices");
        Input(peers[0],new Command{op="pick",offer=f.offer,choice=f.cards[1]});
        Check(f.Pending==2,"preparation choice");
        time=.01;Tick(1);
        Check(phase==4&&f.rank.Sum()==3&&f.Pending==0&&f.cards.Length==0,"finish queue");
    }
    void Limits(){
        var f=Add(0);
        var other=Add(1);
        phase=2;
        f.rank[5]=1;f.shoot=9;
        var target=NewMob(8,71,0);
        mobs.Add(target);
        Attack(f,.01);Attack(f,.03);
        Close(target.max-target.hp,.04*Balance.BladeDps,"time-based blades");
        f.rank[15]=3;
        for(int i=1;i<=4;i++)mobs.Add(NewMob(8,71+i*120,0));
        Fire(f,target);
        Check(arcs.Count==3&&mobs[4].hp==mobs[4].max,"bounded jumps");
        Check(mobs[1].hp<mobs[2].hp&&mobs[2].hp<mobs[3].hp,"chain decay");
        f.rank[14]=other.rank[14]=1;
        Poison(f,target,1);Burn(f,target);
        Status(target,.3);
        Poison(other,target,1);Burn(other,target);
        target.hp=2;
        Status(target,.05);
        Check(f.kills==1&&other.kills==0,"damage source");
        phase=4;
        f.rank[10]=4;f.hero=2;f.hp=30;
        Cast(f);Hit(other,f,20);
        Close(f.hp,20,"combined defense cap");
        Dash(f);Hit(null,f,5,true);
        Close(f.hp,15,"zone ignores defense and dash");
        f.guard=0;f.boost=0;f.active=0;
        Slow(other,f,10);f.dx=1;
        time=60;mobs.Clear();shots.Clear();Tick(1);
        Close(f.vx,f.Speed*.7,"arena slow cap");
    }
    void TimeoutRule(){
        var tank=Add(2);
        var ranger=Add(0);
        tank.hp=100;ranger.hp=90;
        Input(peers[1],new Command{op="rule",rule=0});
        Check(relativeHP,"host only");
        Input(peers[0],new Command{op="rule",rule=0});
        Check(Standings().First()==tank,"absolute HP");
        Input(peers[0],new Command{op="rule",rule=1});
        phase=4;time=.01;
        Input(peers[0],new Command{op="rule",rule=0});
        Tick(1);
        Check(timedOut&&winner==ranger.id,"relative HP at timeout");
        tank.hp=tank.max/2;ranger.hp=ranger.max/2;
        ranger.frags=1;tank.kills=20;
        Check(Standings().First()==ranger,"equal fraction, frags decide");
        tank.frags=1;
        Check(Standings().First()==tank,"stable join order");
        tank.away=true;
        Check(Standings().First()==ranger,"exclude disconnected");
    }
    public static void Main(){
        new Game().Choices();
        new Game().Limits();
        new Game().TimeoutRule();
        for(int hero=0;hero<6;hero++)new Game().Hunt(hero);
        new Game().Duel();
        new Game().Mechanics();
        Console.WriteLine("Combat checks passed");
    }
}
