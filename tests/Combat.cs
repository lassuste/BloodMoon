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
        Attack(knight);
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
    public static void Main(){
        for(int hero=0;hero<6;hero++)new Game().Hunt(hero);
        new Game().Duel();
        new Game().Mechanics();
        Console.WriteLine("Combat checks passed");
    }
}
