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
        Act(peers[0],"ability");
        Check(f.cooldown==Balance.Cooldown[hero],"cast");
        int count=effects.Count;
        if(hero!=3)Act(peers[0],"ability");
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
        Act(peers[0],"ability");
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
            bool eligible=Enumerable.Range(0,Balance.Recipes.Length).Any(f.Eligible);
            int size=available+(milestone?1:0)+(eligible?1:0);
            Check(options.Length==Math.Min(3,size)&&options.Distinct().Count()==options.Length,"distinct cards");
            Check(options.Count(k=>k>=Balance.EvolutionStart)==(eligible?1:0),"guaranteed evolution");
            Check(options.All(k=>k>=Balance.Caps.Length||f.rank[k]<Balance.Caps[k]),"capped offers");
            Check(options.Count(k=>k>=Balance.QuickCast&&k<Balance.EvolutionStart)==(milestone?1:0),"milestone in sequence");
            Pick(f,options[0]);
            Check(f.picks<111,"finite queue");
        }
        Check(f.quickCast&&f.strongCast&&f.longCast&&f.rank.SequenceEqual(Balance.Caps),"full build");
        Check(f.evolutions.Distinct().Count()==2&&f.evolutions.Count==2,"evolution cap");
        Check(f.Pending==0&&f.hp==110&&f.max==210,"pool exhaustion, no healing");
        Close(f.CastCooldown,12.6*.76,"active cooldown");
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
    void RecipeChoices(){
        var f=Add(3);
        phase=2;
        for(int i=0;i<Balance.Recipes.Length;i++){
            f.Reset();
            var pair=Balance.Recipes[i];
            f.rank[pair[0]]=2;f.rank[pair[1]]=3;
            f.level=8;f.picks=5;
            Check(!f.Eligible(i),"only purchased ranks count");
            Pick(f,pair[0]);
            int card=Balance.EvolutionStart+i;
            Check(f.evolutions.Count==0&&f.cards.Contains(card),"next level guarantee");
            int offer=f.offer;
            Input(peers[0],new Command{op="reroll",offer=offer,level=6});
            Check(f.cards.Contains(card)&&f.offer!=offer,"single recipe survives reroll");
            Input(peers[0],new Command{op="pick",offer=offer,level=6,choice=card});
            Check(f.evolutions.Count==0,"reject stale evolution");
            var cmd=new Command{op="pick",offer=f.offer,level=6,choice=card};
            Input(peers[0],cmd);Input(peers[0],cmd);
            Check(f.evolutions.SequenceEqual(new[]{i})&&f.Pending==0&&!f.Eligible(i),"one choice per recipe");
            Check(pair.All(k=>f.rank[k]==3),"keep both ingredients");
        }
        f.Reset();
        f.level=24;f.picks=18;
        foreach(var pair in Balance.Recipes.Take(3))foreach(int k in pair)f.rank[k]=3;
        Cards(f);
        Check(f.cards[0]==Balance.StrongCast&&f.cards[1]==Balance.EvolutionStart,"Q and evolution");
        Cards(f,true);
        Check(f.cards[0]==Balance.EvolutionStart+1,"reroll rotates recipes");
        Pick(f,f.cards[1]);
        Check(f.cards[0]==Balance.EvolutionStart+2,"pass rotates recipes");
        Pick(f,f.cards[0]);Pick(f,f.cards[0]);
        Check(f.evolutions.Count==2&&f.cards.All(k=>k<Balance.EvolutionStart),"no third evolution");
        f.Reset();
        f.cooldown=f.CastCooldown/2;
        for(int i=0;i<3;i++)Pick(f,Balance.Focus);
        Close(f.cooldown,Balance.Cooldown[3]*.76/2,"current Q recharge");
        Check(f.evolutions.Count==0&&f.shield==0,"rematch cleanup");
    }
    void Defenses(){
        var f=Add(0);var other=Add(1);
        phase=2;time=60;spawn=30;
        var mob=NewMob(8,20,0);
        Pick(f,Balance.Barrier);
        f.rank[Balance.Thorns]=3;
        Contact(mob,f,6);
        Check(f.hp==f.max&&f.shield==2&&mob.hp==mob.max,"absorbed contact");
        Hit(null,f,4,true);
        Check(f.hp==f.max-4&&f.shield==2,"zone bypasses shield");
        Contact(mob,f,12);
        Close(mob.max-mob.hp,4.5,"reflect only HP lost");
        Tick(479);
        Check(f.shield==0,"no early recharge");
        Tick(1);
        Check(f.shield==8&&f.hp==f.max-14,"recharge without healing");
        f.rank[10]=3;
        f.evolutions.Add(Balance.Revenge);
        mobs.Add(mob);
        Contact(mob,f,20);Contact(mob,f,20);
        Check(effects.Count==1&&effects[0].kind==EffectKind.Revenge,"retaliation cooldown");
        Check(other.hp==other.max,"no hunt PvP");
        time=.01;Tick(1);
        Check(f.shield==8&&f.revengeTime==0&&effects.Count==0&&f.evolutions.Count==1,"arena preparation");
        time=.01;Tick(1);
        f.guard=other.guard=0;other.x=f.x+40;
        other.rank[Balance.Thorns]=3;
        double hp=f.hp;
        Contact(other,f,20);
        Close(hp-f.hp,20*(1-3*Balance.ArmorRank)-8,"no recursive retaliation");
        Check(other.hp<other.max&&effects.Count==1,"arena wave");
        Hit(null,f,2,true);
        Check(effects.Count==1,"zone cannot trigger wave");
    }
    void Projectiles(){
        var f=Add(0);var other=Add(3);
        phase=2;
        for(int i=0;i<5;i++)mobs.Add(NewMob(2,60*i,0));
        f.rank[Balance.Flame]=f.rank[Balance.Bounce]=3;
        Attack(f,.025);
        var b=shots.Single();
        double power=b.power;
        for(int i=0;i<50;i++)Shots(.025,false);
        Check(shots.Count==0&&b.hits.Count==4&&mobs[4].hp==mobs[4].max,"bounded ricochets");
        Close(mobs[3].max-mobs[3].hp,power*Math.Pow(.65,3),"bounce decay");
        Check(mobs[0].burner==f&&mobs.Skip(1).All(t=>t.burn==0),"no secondary burn");
        double hp=mobs[0].hp;
        Status(mobs[0],.5);
        Close(hp-mobs[0].hp,4.5,"flame stacks");
        Check(other.hp==other.max&&other.StatusFlags==0,"projectiles ignore allies");
        f.rank[14]=f.rank[15]=3;f.evolutions.Add(Balance.Toxic);
        Fire(f,mobs[0]);
        Check(mobs.Take(4).All(t=>t.source==f)&&mobs[4].venom==0&&arcs.Count==3,"toxic jumps");
        f.Reset();mobs.Clear();
        var target=NewMob(2,71,0);
        target.max=target.hp=1000;
        mobs.Add(target);
        f.rank[5]=f.rank[Balance.Flame]=3;
        f.evolutions.Add(Balance.Inferno);
        f.shoot=9;Attack(f,.025);
        Check(target.burner==f,"blades ignite");
        f.Reset();target.ClearStatus();
        f.rank[6]=f.rank[13]=3;
        f.evolutions.Add(Balance.IceSpear);
        f.evolutions.Add(Balance.Execute);
        for(int i=0;i<4;i++){
            target.hp=i==0?301:300;
            shots.Add(new Bolt{owner=f,x=target.x,life=.01,power=10,crit=true,attack=true,pierce=3});
            Shots(.025,false);
            Close(target.hp,i==0?291:285,"execute threshold");
            Check((target.frozen>0)==(i==3),"piercing hits accumulate frost");
        }
    }
    void Copies(){
        var f=Add(5);var other=Add(0);
        phase=2;
        f.rank[Balance.Phantom]=f.rank[19]=3;
        f.rank[15]=f.rank[Balance.Bounce]=3;
        Dash(f);
        Check(effects.Count==1,"one phantom");
        f.evolutions.Add(Balance.Army);
        f.dash=0;Dash(f);
        Check(effects.Count==2,"replace rather than stack copies");
        mobs.Add(NewMob(8,100,0));mobs.Add(NewMob(8,200,0));
        for(int i=0;i<96;i++)UpdateEffects(.025);
        Check(effects.Count==0&&shots.Count==6&&shots.All(b=>b.secondary),"three shots per copy");
        for(int i=0;i<40;i++)Shots(.025,false);
        Close(mobs[0].max-mobs[0].hp,6*21,"phantom damage");
        Check(other.hp==other.max&&arcs.Count==0&&f.directHits==0&&mobs[1].hp==mobs[1].max,"no copy procs");
        f.dash=0;Dash(f);
        Leave(peers[0]);
        Check(effects.Count==0,"remove disconnected phantoms");
    }
    Drop Supply(Item item,double x=0){
        var d=new Drop{id=++serial,item=item,x=x};
        drops.Add(d);return d;
    }
    void Inventory(){
        var f=Add(0);var other=Add(1);other.x=400;
        phase=2;time=60;spawn=60;
        Check(f.charges.Sum()==0&&f.slots.All(k=>k==Item.Empty),"empty at start");
        Supply(Item.Health);Supply(Item.Health);Supply(Item.Health);CollectDrops();
        Check(f.charges[0]==2&&f.slots[1]==Item.Empty&&drops.Count==1,"one stack of two");
        Supply(Item.Speed);CollectDrops();
        var use=new Command{op="use",slot=1,version=f.inventoryVersion};
        Input(peers[0],use);
        Check(f.charges[0]==2&&f.itemWait==0,"full health preserves potion");
        f.hp=30;
        Input(peers[0],use);Input(peers[0],use);
        Close(f.hp,55,"atomic potion");
        Input(peers[0],new Command{op="use",slot=2,version=f.inventoryVersion});
        Check(f.haste==0&&f.charges[1]==1,"shared cooldown");
        drops.Clear();Tick(61);
        Input(peers[0],use);
        Check(f.hp==55&&f.charges[0]==1,"reject replay after cooldown");
        f.hp=f.max-1;
        Input(peers[0],new Command{op="use",slot=1,version=f.inventoryVersion});
        Check(f.hp==f.max&&f.slots[0]==Item.Empty,"healing capped");
        Supply(Item.Scroll);CollectDrops();
        var lure=Supply(Item.Bait,180);
        var swap=new Command{op="swap",slot=1,version=f.inventoryVersion,drop=lure.id};
        Input(peers[0],swap);
        Check(drops.Count==1,"distant swap rejected");
        lure.x=0;CollectDrops();
        Check(drops.Count==1,"full inventory leaves loot");
        Input(peers[0],swap);Input(peers[0],swap);
        Check(f.slots[0]==Item.Bait&&f.charges[0]==1&&drops.Count==0,"atomic swap");
        f.itemWait=0;UseItem(f,0);
        Supply(Item.Health);CollectDrops();
        Check(lures.Count==1,"deploy bait");
        time=.01;Tick(1);
        Check(phase==3&&f.slots[0]==Item.Empty&&f.slots[1]==Item.Speed&&lures.Count==0,"arena filter");
        UseItem(f,1);
        Check(f.haste==0,"no use during countdown");
        time=.01;Tick(1);UseItem(f,1);
        Close(f.Speed,Balance.Speed[0]*1.3,"speed in arena");
        Check(f.charges.Sum()==0,"last charge");
        f.hp=30;f.itemWait=0;f.slots[0]=Item.Health;f.charges[0]=1;
        UseItem(f,0);
        Check(f.hp==30&&f.charges[0]==1,"no arena healing");
        Reset();
        Check(f.charges.Sum()==0&&f.haste==0&&f.itemsUsed==0,"new round");
    }
    void Curses(){
        var f=Add(0);var other=Add(1);
        phase=2;time=60;spawn=60;
        f.marks.Add(Mark.Fragile);f.hp=40;f.RefreshMax();
        Check(f.hp==40&&f.max==99,"fragility never heals");
        Pick(f,4);
        Check(f.max==117&&f.hp==40,"health rank while cursed");
        Supply(Item.Scroll);Supply(Item.Scroll);CollectDrops();
        UseItem(f,0);
        Check(f.max==130&&f.hp==40&&f.marks.Count==0,"cleanse without healing");
        f.itemWait=0;UseItem(f,0);
        Check(f.charges[0]==1&&f.itemWait==0,"no waste without curses");
        f.marks.Add(Mark.Exhausted);f.marks.Add(Mark.Bleed);
        f.cooldown=f.CastCooldown/2;
        Close(f.cooldown,8.05,"exhaustion");
        UseItem(f,0);
        Close(f.cooldown,7,"cleanse keeps cooldown progress");
        Check(f.marks.SequenceEqual(new[]{Mark.Bleed}),"remove oldest only");
        gems.Add(new Gem{value=-25});Loot(.025);
        Close(f.hp,61.25,"reduced heart");
        Supply(Item.Health);CollectDrops();f.itemWait=0;UseItem(f,0);
        Close(f.hp,82.5,"reduced potion");
        f.marks.Clear();f.marks.Add(Mark.Slow);f.marks.Add(Mark.Weak);
        Close(f.Speed,Balance.Speed[0]*.92,"slower movement");
        var mob=NewMob(8,10,0);Hit(f,mob,10);
        Close(mob.max-mob.hp,9,"reduced outgoing damage");
        for(int i=0;i<8;i++){
            Mark last=f.marks.Last();
            f.guard=0;Hit(null,f,500);
            Check(f.marks.Count==2&&f.marks.Distinct().Count()==2&&f.marks.First()==last,"rotate marks");
            Tick(80);
            Check(f.hp==Math.Ceiling(f.max*.35)&&f.guard>0,"cursed respawn");
        }
        f.guard=0;Hit(null,f,500);
        var saved=f.marks.ToArray();
        time=.01;Tick(1);
        Check(f.hp==Math.Ceiling(f.max*.35)&&f.marks.SequenceEqual(saved),"death at hunt end");
        time=.01;Tick(1);Hit(null,f,500,true);
        Check(f.marks.SequenceEqual(saved)&&f.hp==0&&other.hp>0,"no arena curse or revive");
        Reset();
        Check(f.marks.Count==0&&f.max==Balance.HP[0],"clear all marks");
    }
    void Bait(){
        var f=Add(0);var other=Add(1);
        phase=2;time=60;spawn=30;
        f.x=-100;other.x=120;
        var mob=NewMob(0,0,0);
        other.marks.Add(Mark.Darkness);
        MobAI(mob,.025);
        Check(mob.vx>0,"darkness attracts from farther away");
        Supply(Item.Bait,-100);CollectDrops();UseItem(f,0);
        MobAI(mob,.025);
        Check(mob.vx<0&&f.hp==f.max&&other.hp==other.max,"lure only targets mobs");
        var guardian=NewMob(8,0,0);
        MobAI(guardian,.025);
        Check(guardian.vx>0,"guardian ignores bait");
        Tick(200);
        Check(lures.Count==0,"bait expires");
        Hit(f,guardian,9999);
        Check(drops.Count==1&&gems.Count==4,"guardian supplies plus normal loot");
        Supply(Item.Bait,-100);CollectDrops();UseItem(f,0);
        Leave(peers[0]);
        Check(lures.Count==0,"disconnect cleanup");
        Reset();
        Check(drops.Count==0,"reset clears floor");
    }
    void ItemCompetition(){
        var f=Add(0);var other=Add(1);
        phase=2;time=60;spawn=30;
        f.x=20;other.x=5;
        Supply(Item.Speed);CollectDrops();
        Check(other.charges[0]==1&&f.charges[0]==0&&drops.Count==0,"nearest eligible player only");
        other.frozen=.5;
        var cmd=new Command{op="use",slot=1,version=other.inventoryVersion};
        Input(peers[1],cmd);
        Check(other.charges[0]==1&&other.itemWait==0,"frozen player keeps charge");
        Hit(null,other,500);
        Tick(80);Input(peers[1],cmd);
        Check(other.charges[0]==1&&other.haste==0,"pre-death use packet expires");
        other.x=400;
        Supply(Item.Bait);Supply(Item.Speed);CollectDrops();
        f.marks.Add(Mark.Slow);
        Supply(Item.Scroll);
        BotItems(f,200);
        Check(f.cleansed==1&&f.slots.Contains(Item.Speed)&&drops.Count==0,"bot swaps for scroll");
        for(int i=0;i<Balance.DropLimit+5;i++)DropItem(NewMob(8,0,0));
        Check(drops.Count==Balance.DropLimit,"ground loot cap");
    }
    void MapGeneration(){
        for(int i=0;i<100;i++){
            var a=new Terrain(i);var b=new Terrain(i);
            Check(a.layout==b.layout&&a.regions.SequenceEqual(b.regions),"repeatable seed");
            Check(a.regions.Distinct().Count()==4&&a.Connected(),"every region reachable");
            Check(a.layout.Count(Tile.Solid)>50&&a.layout.Contains("~"),"generated terrain");
            Check(a.portals.Distinct().Count()==4&&a.portals.All(c=>a.cells[c]==Tile.Portal),"portals");
            foreach(int x in new[]{-1,1})foreach(int y in new[]{-1,1}){
                Check(a.Fits(x*1190,y*1190,140),"guardian clearance");
                Check(a.cells[Terrain.Cell(x*200,y*200)]==Tile.Crystal,"equal starting caches");
            }
            Check(a.Fits(0,0,180),"safe start and respawn");
        }
        Check(new Terrain(42).layout!=new Terrain(43).layout,"layout variation");
        var rng2=new Random(4332);
        // Includes a former corner oscillation on seed 11, with the largest enemy radius.
        for(int s=0;s<16;s++){
            var map=new Terrain(s);
            for(int i=0;i<20;i++){
                var a=new Body{x=rng2.Next(-1950,1950),y=rng2.Next(-1950,1950)};
                var b=new Body{x=rng2.Next(-1950,1950),y=rng2.Next(-1950,1950)};
                int radius=i%2==0?12:28;
                map.Place(a,radius);map.Place(b,radius);
                for(int k=0;k<2000&&a.Dist(b)>10;k++){
                    double dir=map.Route(a,b,radius,a.Angle(b));
                    map.Slide(a,Math.Cos(dir)*5,Math.Sin(dir)*5,radius);
                }
                Check(a.Dist(b)<=10,"monster detour");
            }
        }
    }
    void Collisions(){
        var f=Add(0);Add(1);
        phase=2;time=60;spawn=60;seed=66;StartMap();
        int at=Terrain.Cell(120,40);
        foreach(char k in new[]{Tile.Tree,Tile.Rock,Tile.Wall,Tile.Fragile}){
            land.cells[at]=k;
            f.x=35;f.y=40;f.vx=1000;
            Travel(f,.2);
            Check(f.x<66&&land.Fits(f.x,f.y,15),"hero cannot tunnel");
            var m=NewMob(0,40,40);m.vx=800;
            Travel(m,.25);
            Check(m.x<69&&land.Fits(m.x,m.y,12),"mob cannot tunnel");
            Push(m,0);Check(m.x<69,"ram cannot push through a wall");
            var shot=new Bolt{x=40,y=40,owner=f,attack=true,vx=1000};
            Check(!Projectile(shot,.25),"blocked hero projectile");
            shot.x=40;shot.enemy=true;shot.owner=null;
            Check(!Projectile(shot,.25),"blocked monster projectile");
            var loot=new Gem{x=120,y=40};Dry(loot,3);
            Check(land.Fits(loot.x,loot.y,3,true),"loot placed outside solids");
        }
        f.x=35;f.dx=1;f.shoot=10;
        Dash(f);Tick(8);
        Check(f.x<66&&land.cells[at]==Tile.Fragile,"dash stops");
        f.hero=2;f.dash=0;f.dx=1;Dash(f);Tick(8);
        Check(f.x>130&&land.cells[at]==Tile.Floor,"knight breaks brittle wall");
        f.dash=0;f.dx=1;land.cells[at+2]=Tile.Wall;
        Dash(f);Tick(8);
        Check(f.x<226&&land.cells[at+2]==Tile.Wall,"solid wall survives ram");
        for(int i=0;i<150;i++)Spawn();
        Check(mobs.All(m=>land.Fits(m.x,m.y,RadiusOf(m),true)),"safe spawn");
    }
    void Reactions(){
        var f=Add(1);var other=Add(4);
        phase=2;time=60;spawn=60;StartMap();
        int c=Terrain.Cell(40,40);
        f.x=other.x=40;f.y=other.y=40;
        land.cells[c]=Tile.Bush;
        Cast(f);UpdateEffects(.025);
        Check(byCell[c].kind==Reaction.Fire&&other.hp==other.max,"fire telegraph only");
        Cast(other);UpdateEffects(.025);
        Check(byCell[c].kind==Reaction.Steam,"ice extinguishes burning bush");
        EnvironmentTick(3);
        Check(other.hp==other.max&&hazards.Count==0,"steam harmless");
        land.cells[c]=Tile.Water;
        Check(land.Blocked(c),"water blocks travel");
        React(c,Element.Ice);Check(!land.Blocked(c),"ice bridge");
        gems.Add(new Gem{x=40,y=40,value=2});
        mobs.Add(NewMob(0,0,0));mobs[0].x=mobs[0].y=40;
        EnvironmentTick(Balance.IceTime);
        Check(land.Blocked(c)&&land.Fits(f.x,f.y,15)&&land.Fits(mobs[0].x,mobs[0].y,12)
            &&land.Fits(gems[0].x,gems[0].y,3),"thaw rescues bodies and loot");
        React(c,Element.Ice);React(c,Element.Fire);
        Check(land.Blocked(c)&&byCell[c].kind==Reaction.Steam,"melt and steam");
        EnvironmentTick(3);
        React(c,Element.Lightning);
        Check(byCell[c].kind==Reaction.Shock,"water conducts lightning");
        EnvironmentTick(Balance.WarningTime);
        Check(other.hp==other.max&&f.hp==f.max,"warning window");
        EnvironmentTick(.025);EnvironmentTick(.025);
        Close(other.max-other.hp,Balance.HazardHero,"one neutral hit");
        Check(f.damageDone==0&&f.frags==0,"no player credit for terrain");
        EnvironmentTick(3);
        land.cells[c]=Tile.Mushroom;React(c,Element.Impact);React(c,Element.Fire);
        Check(byCell[c].kind==Reaction.Blast&&byCell[c].warning>0,"ignited gas warns again");
        EnvironmentTick(2);EnvironmentTick(1);
        land.cells[c]=Tile.Crystal;
        int n=gems.Count;
        React(c,Element.Ice);React(c,Element.Impact);React(c,Element.Impact);
        Check(byCell[c].kind==Reaction.Shards&&gems.Count==n+1,"single frozen cache");
        time=.01;Tick(1);
        Check(phase==3&&land==null&&hazards.Count==0&&byCell.Count==0,"clean arena");
    }
    void Objects(){
        var f=Add(0);Add(3);
        phase=2;time=60;spawn=60;seed=42;StartMap();
        f.x=f.y=40;
        int c=Terrain.Cell(200,40);
        land.cells[c]=Tile.Grave;
        Check(Nearby(f)==c,"remote ranger");
        f.hero=1;Interact(f,c);Check(land.cells[c]==Tile.Grave,"reject out of range");
        f.hero=0;Interact(f,c);Interact(f,c);
        Check(hazards.Count==1&&mobs.Count==0,"grave warning");
        EnvironmentTick(2);EnvironmentTick(.1);
        Check(mobs.Count==1&&land.Fits(mobs[0].x,mobs[0].y,12),"one revenant");
        c=land.portals[0];f.x=Terrain.X(c);f.y=Terrain.Y(c);f.interactWait=0;
        Interact(f,c);
        Check(Cell(f)==land.portals[3]&&land.Fits(f.x,f.y,15,true),"safe portal");
        Interact(f,Cell(f));Check(Cell(f)==land.portals[3],"portal cooldown");
        f.x=f.y=40;c=Cell(f);
        land.cells[c]=Tile.Bog;Check(Mud(f),"marsh slow");
        land.cells[c]=Tile.Trap;Tick(1);
        Check(byCell[c].kind==Reaction.Trap&&byCell[c].warning>0,"trap warning");
        Reset();
        Check(land==null&&hazards.Count==0&&f.interactWait==0,"terrain reset");
    }
    void CoverAndPortals(){
        var f=Add(3);var ally=Add(1);
        phase=2;time=60;spawn=60;StartMap();
        ally.x=800;f.x=f.y=40;f.shoot=9;
        var mob=NewMob(0,155,40);
        land.cells[Cell(f)]=Tile.Bush;
        Tick(1);MobAI(mob,.025);
        Check(f.covered&&mob.vx>0,"assassin loses a pursuer in cover");
        f.hero=0;MobAI(mob,.025);
        Check(mob.vx<0,"ordinary hero spotted sooner");
        int cell=land.portals[1],exit=land.portals[2];
        f.x=Terrain.X(cell);f.y=Terrain.Y(cell);
        mobs.Add(NewMob(0,Terrain.X(exit),Terrain.Y(exit)));
        var cmd=new Command{op="interact",choice=cell,round=round};
        Input(peers[0],cmd);
        Check(Cell(f)==cell,"no portal into a monster");
        mobs.Clear();
        ZoneAt(exit,Reaction.Fire,87,3);Input(peers[0],cmd);
        Check(Cell(f)==cell,"no portal into danger");
        EndZone(hazards.Single());
        cmd.round--;Input(peers[0],cmd);
        Check(Cell(f)==cell,"previous round command");
        cmd.round++;Input(peers[0],cmd);
        Check(Cell(f)==exit,"portal opens when safe");
    }
    void NeutralZones(){
        var f=Add(5);var other=Add(1);
        phase=2;time=60;spawn=60;StartMap();
        f.x=other.x=40;f.y=other.y=40;
        int cell=Cell(f);
        land.cells[cell]=Tile.Bog;
        Cast(f);UpdateEffects(.025);
        Check(byCell[cell].kind==Reaction.Shock&&gems.Count==0,"storm conducts without breaking distant caches");
        // The storm also reaches nearby water in generated swamp fragments.
        while(hazards.Count>0)EndZone(hazards[0]);
        land.cells[cell]=Tile.Barrel;
        var shot=new Bolt{x=0,y=40,vx=200,owner=other,attack=true};
        Projectile(shot,.25);
        Check(byCell[cell].kind==Reaction.Blast&&other.hp==other.max,"barrel by projectile warns");
        other.hp=1;EnvironmentTick(Balance.WarningTime);EnvironmentTick(.025);
        Check(other.hp==0&&other.marks.Count==1&&f.frags==0&&other.frags==0,"neutral death");
        EnvironmentTick(1);
        for(int i=0;i<100;i++)ZoneAt(i,Reaction.Fire,87,3);
        Check(hazards.Count==Balance.ZoneLimit,"bounded zone count");
        EnvironmentTick(2);EnvironmentTick(4);
        Check(hazards.Count==0&&byCell.Count==0,"finite zones");
    }
    void IndependentBridges(){
        var first=Add(4);var second=Add(4);
        phase=2;StartMap();
        first.x=first.y=40;second.x=second.y=-120;
        int a=Cell(first),b=Cell(second);
        land.cells[a]=land.cells[b]=Tile.Water;
        React(a,Element.Ice);EnvironmentTick(2);React(b,Element.Ice);
        EnvironmentTick(Balance.IceTime-2);
        Check(Cell(first)!=a&&Cell(second)==b&&land.frozen[b],"only thawing tile displaces occupants");
        React(b,Element.Fire);
        Check(Cell(second)!=b&&land.Fits(second.x,second.y,15,true),"fire melts remaining bridge");
    }
    void EventTimeline(int seconds,int small){
        phase=2;duration=seconds;seed=666;StartMap();ScheduleHunt(seconds);
        Check(timeline.Count==small+1&&timeline.Last().kind==HuntEvent.Moon,"event count");
        Check(timeline.First().start>=.2*seconds&&timeline.First().start<=.4*seconds,"early hunt");
        Check(timeline.Take(small).Select(c=>c.kind).Distinct().Count()==Math.Min(small,4),"variety");
        Check(land.cells.Count(c=>c==Tile.Shrine)==2,"cleansing sites");
        foreach(var cue in timeline){
            elapsed=cue.start-1;
            AdvanceHunt(.025);
            var sb=new System.Text.StringBuilder();EventState(sb);
            Check(sb.ToString().Contains("\"event\":["+(int)cue.kind+","+cue.cell+",1]"),"advance notice");
            Check(!moon&&herald==null,"no early moon");
            elapsed=cue.start;AdvanceHunt(.025);
            Check(activeCue==cue,"scheduled event");
        }
        Check(land.cells.Count(c=>c==Tile.Altar)==(seconds>90?2:1),"altar limit");
        Check(moon&&(herald!=null)==(seconds>=300),"short hunt has no boss");
        Check(land.cells.Count(c=>c==Tile.Chest)==(small>1?1:0),"contested chest");
        for(int i=0;i<Balance.MobHP.Length;i++){
            var late=NewMob(i,0,0);
            elapsed=0;var early=NewMob(i,0,0);
            Check(early.hp==late.hp&&early.speed==late.speed&&early.Role==late.Role,"fixed monster stats");
            elapsed=seconds-1;
        }
        time=.01;Tick(1);
        Check(phase==3&&herald==null&&!moon&&timeline.Count==0&&hazards.Count==0,"optional boss and reset");
    }
    void EventMonsters(){
        var f=Add(0);
        phase=2;StartMap();ScheduleHunt(300);
        var a=NewMob(Balance.Shaman,85,0);var b=NewMob(Balance.Shaman,110,0);
        var m=NewMob(0,5,0);
        mobs.AddRange(new[]{a,b,m});
        AdvanceHunt(.025);
        Check(m.warded,"shaman aura");
        MobAI(m,.025);
        Close(f.max-f.hp,Balance.Contact[0]*1.25,"non-stacking contact bonus");
        a.frozen=b.frozen=1;AdvanceHunt(.025);
        Check(!m.warded,"disable aura");
        f.guard=0;var parasite=NewMob(Balance.Parasite,5,0);
        Contact(parasite,f,1);
        Close(f.frost,Balance.ParasiteTime,"parasite slow");
        f.frost=0;Contact(parasite,f,1);
        Check(f.frost==0,"no continuous slow");
        int c=Terrain.Cell(280,40);
        BeginEvent(new HuntCue{kind=HuntEvent.Gold,cell=c});
        Hit(f,mobs.Last(),1000);
        Check(gems.Any(g=>g.value==Balance.GoldReward),"golden reward");
        BeginEvent(new HuntCue{kind=HuntEvent.Invasion,cell=c});
        Check(mobs.Any(x=>x.invader),"invasion");
        BeginEvent(new HuntCue{kind=HuntEvent.Meteors,cell=c});
        Check(hazards.Count>0&&hazards.All(h=>h.kind==Reaction.Meteor&&h.warning>0),"meteor warnings");
        moon=true;Hit(f,m,1000);
        Check(gems.Any(g=>g.value==Balance.Reward[0]+1),"moon reward");
    }
    void BossFight(){
        var a=Add(4);var b=Add(1);var far=Add(0);
        phase=2;duration=300;StartMap();ScheduleHunt(duration);
        a.x=-160;b.x=160;far.x=1000;
        BeginEvent(timeline.Last());
        Freeze(a,herald);
        Check(herald.Heavy&&herald.frozen==0&&Attraction(herald)==null,"heavy boss");
        Hit(far,herald,5000);
        Check(herald.hp==herald.max,"out of range");
        HeraldAI(herald,.025);
        int target=focusId;
        herald.skill=0;HeraldAI(herald,.025);
        Check(focusId!=target&&focusId!=far.id&&shots.Count==14&&shots.All(s=>s.enemy),"volley and focus");
        Check(hazards.Any(h=>h.kind==Reaction.Doom&&h.warning>0),"warned boss strike");
        int wall=Terrain.Cell(280,120);
        land.cells[wall]=Tile.Fragile;
        for(int i=0;i<14;i++){
            herald.skill=0;HeraldAI(herald,.025);
            if(i==0)Check(land.cells[wall]==Tile.Fragile&&byCell[wall].kind==Reaction.Ruin,"warn before breaking");
            EnvironmentTick(2);EnvironmentTick(1);
        }
        Check(land.cells[wall]==Tile.Floor&&breaks<=Balance.BreakLimit,"limited destruction");
        Check(children.Count>0&&children.Count<=Balance.SummonLimit&&children.All(m=>m.summoned),"limited summons");
        foreach(var child in children)Hit(a,child,999);
        Check(gems.Count==0&&a.kills==0&&drops.Count==0,"summons cannot be farmed");
        Hit(a,herald,herald.max*.75);Hit(b,herald,10000);Hit(b,herald,10000);
        Check(bossKilled&&a.bossXP==90&&b.bossXP==30&&far.bossXP==0,"credit excludes overkill");
        Check(gems.Count(g=>g.value==Balance.BossGem)==8&&gems.Count(g=>g.value<0)==4,"shared loot once");
        Reset();
        Check(a.bossXP==0&&b.bossDamage==0&&herald==null&&!bossKilled,"reset boss");
    }
    void Altars(){
        var f=Add(0);var second=Add(1);
        phase=2;StartMap();
        int c=Terrain.Cell(40,40);
        land.Put(c,Tile.Altar);
        f.x=f.y=40;
        Interact(f,c);
        Input(peers[0],new Command{op="pact",round=round-1,choice=c,slot=1});
        AcceptPact(f,c,3);
        f.x=200;AcceptPact(f,c,2);
        Check(f.pact==Pact.None,"explicit current local choice");
        f.x=40;f.marks.Add(Mark.Fragile);f.RefreshMax();
        ZoneAt(c,Reaction.Doom,125,.55);
        Input(peers[0],new Command{op="pact",round=round,choice=c,slot=1});
        Check(f.pact==Pact.Berserker&&f.hp==f.max,"cap and pact during warning");
        double hp=f.hp;
        var m=NewMob(0,0,0);Hit(f,m,10);
        Close(m.hp,m.max-12,"berserker");
        f.interactWait=0;AcceptPact(f,c,2);
        Check(f.pact==Pact.Berserker,"one pact");
        second.x=second.y=40;
        double delay=second.Delay;
        AcceptPact(second,c,2);
        Close(second.Delay,delay/1.2,"glass attack speed");
        Hit(f,second,10);Close(second.hp,second.max,"no direct PvP");
        Hit(null,second,10);Close(second.hp,second.max-11.2,"glass cost");
        int shrine=Terrain.Cell(-40,-40);land.Put(shrine,Tile.Shrine);
        f.x=f.y=-40;Interact(f,shrine);
        Check(f.usedShrine&&f.marks.Count==0&&f.hp==hp&&f.max<Balance.HP[0]&&f.max>hp,"price persists, no heal");
        f.marks.Add(Mark.Weak);f.interactWait=0;Interact(f,shrine);
        Check(f.marks.Count==1,"one cleansing");
        int chest=Terrain.Cell(120,120);land.Put(chest,Tile.Chest);
        f.x=f.y=second.x=second.y=120;second.interactWait=0;
        Interact(f,chest);Interact(second,chest);
        Check(gems.Count==8&&land.cells[chest]==Tile.Floor,"one chest reward");
        time=.01;Tick(1);
        Check(f.pact==Pact.Berserker&&f.hp==hp&&second.pact==Pact.Glass,"arena keeps pacts");
        Reset();Check(f.pact==Pact.None&&!f.usedShrine&&f.max==Balance.HP[0],"new round clears pacts");
    }
    void MatchSettings(){
        var host=Add(0);Add(1);
        Input(peers[1],new Command{op="option",name="density",choice=2});
        Check(density==1,"only the host selects density");
        Input(peers[0],new Command{op="option",name="density",choice=2});
        Option("density",3);Option("mode",-1);
        Check(density==2&&mode==Mode.Classic,"validated options");
        Option("mode",2);Input(peers[0],new Command{op="start"});
        Check(phase==0,"reject undersized teams");
        Option("mode",6);Check(InvalidStart()!="","traitor requires three");
        Option("mode",3);duration=60;Check(InvalidStart()!="","no one-minute boss series");
        Option("mode",0);Option("frequency",0);Option("moon",0);Option("supplies",0);Option("curses",0);
        Input(peers[0],new Command{op="start"});
        Input(peers[0],new Command{op="option",name="density",choice=0});
        time=.01;Tick(1);
        Check(Edge==1440&&density==2&&timeline.Count==0&&!land.layout.Contains("L"),"locked compact hunt");
        elapsed=55;AdvanceHunt(.025);DeathMark(host);DropItem(NewMob(8,0,0));
        Check(!moon&&herald==null&&host.marks.Count==0&&drops.Count==0&&!land.layout.Contains("A"),"disabled features");
        Reset();Option("size",3);Option("frequency",2);Option("moon",1);Option("boss",0);
        duration=300;StartMap();ScheduleHunt(300);elapsed=241;AdvanceHunt(.025);
        Check(Edge==2000&&moon&&herald==null&&timeline.Count==6,"frequent events without boss");
        foreach(int size in new[]{1440,1760,2000})for(int i=0;i<30;i++){
            var map=new Terrain(i,size);
            Check(map.Connected()&&map.Fits(1190,1190,140)&&!map.Fits(size,0,15),"bounded connected map");
            Check(map.portals.All(id=>map.cells[id]==Tile.Portal),"portals survive scaling");
        }
    }
    void VariantFields(){
        var f=Add(2);var other=Add(0);
        mode=Mode.Duel;selectedField=Field.Coliseum;BeginMatch();
        Check(phase==3&&land==null&&f.hp==f.max&&f.level==1&&walls.Count==4,"equal arena start");
        Close(f.Radius,other.Radius,"equal positions");
        phase=4;f.x=0;f.y=0;other.x=400;other.y=0;
        Check(!Sight(f,other),"cover");
        ArenaSlide(f,500,0,15,true);
        Check(f.x<190&&walls.Count==4,"dash blocked");
        Check(!Projectile(new Bolt{vx=1000,power=100},.5)&&walls.Count==4,"coliseum blocks shots");
        elapsed=1;FieldTick(.025);Check(walls[0].y>0,"moving cover");
        zone=360;FieldTick(.025);Check(walls.Count==0,"exits remain reachable");
        field=Field.Ruins;SetupField();
        Check(!Projectile(new Bolt{vx=1000,power=100},.5)&&walls.Count==3,"ruins destructible");
        f.x=0;ArenaSlide(f,-400,0,15,true);Check(f.x< -300&&walls.Count==2,"ram breaks ruins");
        field=Field.Forge;SetupField();FieldTick(.025);f.guard=0;f.x=lava[0].x;f.y=lava[0].y;
        FieldTick(.5);Close(f.hp,f.max,"lava warns");
        FieldTick(1.05);Check(f.hp<f.max,"lava damage");
        field=Field.Cemetery;SetupField();FieldTick(.025);
        Check(mobs.Count>0&&Targets.Contains(mobs[0]),"neutral monsters targetable");
        double hp=f.hp;
        Hit(f,mobs[0],1000);
        Check(gems.Count==0&&drops.Count==0&&f.hp==hp&&f.xp==0,"no arena rewards");
        field=Field.Rift;SetupField();elapsed=21;FieldTick(.025);
        Check(center.Radius>100&&center.Radius+zone<=Arena,"moving zone");
        Reset();Check(center.Radius==0&&lava.Count==0&&walls.Count==0,"field reset");
    }
    void TeamsAndRoles(){
        var f=Add(4);var enemy=Add(1);var ally=Add(0);Add(2);
        mode=Mode.Teams;BeginMatch();BeginArena();phase=4;
        Check(f.team==ally.team&&enemy.team!=f.team,"teams alternate");
        foreach(var p in party)p.guard=0;
        f.x=f.y=ally.x=ally.y=0;
        Hit(f,ally,30);Cast(f);UpdateEffects(.025);
        Check(ally.hp==ally.max&&ally.StatusFlags==0&&Nearest(f,1200)!=ally,"no friendly control or damage");
        Hit(f,enemy,10000);Check(!ArenaDecided(),"team still alive");
        Hit(f,party.Last(),10000);Check(ArenaDecided(),"last surviving team");
        Finish();Check(winningTeam==f.team,"team result");
        Reset();mode=Mode.Traitor;BeginMatch();time=.01;Tick(1);
        Check(party.Count(p=>PrivateRole(p)!="")==1,"one private role");
        elapsed=huntLength*.31;
        Sabotage(party.First(p=>p!=traitor));Check(hazards.Count==0,"role authorization");
        Sabotage(traitor);Sabotage(traitor);
        Check(hazards.Count==1&&hazards[0].warning>0&&sabotage>0,"neutral telegraph and cooldown");
        BeginArena();
        Check(traitor.shield==2*Balance.TraitorShield&&PrivateRole(traitor)=="","revealed role");
        Reset();mode=Mode.Chaos;BeginMatch();
        Check(party.All(p=>p.level==4&&p.rank.Sum()==3),"random starting skills");
        Reset();Check(f.hero==4&&f.level==1&&f.team==0&&traitor==null,"restore original hero");
    }
    void CooperativeModes(){
        var f=Add(0);var other=Add(2);
        mode=Mode.Survival;BeginMatch();time=.01;Tick(2);
        Check(wave==1&&mobs.Count>0,"first wave");
        f.hp=other.hp=0;ModeTick(.025);
        Check(phase==5&&!success&&winner==0,"shared defeat");
        Reset();BeginMatch();time=.01;Tick(1);time=.01;Tick(1);
        Check(phase==5&&success,"survive without PvP");
        Reset();mode=Mode.Hunters;duration=300;BeginMatch();time=.01;Tick(1);
        for(int i=1;i<=3;i++){
            elapsed=bossAt;ModeTick(.025);
            Check(herald!=null&&herald.hp==herald.max,"next boss");
            Hit(f,herald,9999);ModeTick(.025);
            Check(f.bossXP==i*Balance.ContributionPool&&bosses==i,"separate contribution");
        }
        Check(phase==5&&success,"boss series win");
    }
    void TraitorProjectiles(){
        var f=Add(5);var a=Add(0);var b=Add(0);var c=Add(0);var hidden=Add(3);
        mode=Mode.Traitor;phase=4;traitor=f;
        foreach(var p in party){p.team=1;p.x=100;p.y=0;}
        f.team=2;f.x=0;f.rank[3]=3;f.rank[Balance.Bounce]=2;
        hidden.active=3;a.x=80;
        Attack(f,.025);
        var main=shots.First();
        Check(shots.Count==6&&shots.Count(s=>s.exclusiveTarget==b)==1&&shots.Count(s=>s.exclusiveTarget==c)==1,
            "one extra bolt per visible secondary target");
        shots.RemoveAll(s=>s.exclusiveTarget==null);
        a.x=100;
        foreach(var shot in shots){
            Close(shot.power,main.power*Balance.TraitorVolley,"secondary damage");
            shot.x=100;shot.vx=shot.vy=0;
        }
        Shots(.025,true);
        Close(a.hp,a.max,"primary cannot intercept");
        Close(b.hp,b.max-main.power*Balance.TraitorVolley,"first overlap");
        Close(c.hp,c.max-main.power*Balance.TraitorVolley,"second overlap");
        Check(f.directHits==0&&effects.Count==0&&shots.Count==0,"no overload or bounce");
        phase=2;f.shoot=0;f.hero=1;
        mobs.Add(NewMob(0,40,0));Attack(f,.025);
        Check(shots.Count==4&&shots.All(s=>s.exclusiveTarget==null),"no volley during hunt");
        Close(shots[0].vx,Balance.ShotSpeed[f.hero],"unchanged hunt speed");
    }
    void TraitorBarrier(){
        for(int i=0;i<8;i++)Add(0);
        mode=Mode.Traitor;BeginMatch();
        traitor.rank[Balance.Barrier]=1;BeginArena();
        var f=traitor;
        Close(f.shield,6*Balance.TraitorShield+4*Balance.ExtraShield+f.ShieldMax,"eight-player shield");
        phase=4;time=60;
        foreach(var p in party){p.guard=0;p.shoot=30;}
        Hit(null,f,f.shield);
        Close(f.hp,f.max,"absorption");
        Close(f.shield,0,"depleted");
        Tick((int)(Balance.BarrierTime*40)+2);
        Close(f.shield,f.ShieldMax,"only ordinary barrier recharges");
    }
    void QuickCycle(){
        var host=Add(1);var guest=Add(2);
        var owner=peers[0];var other=peers[1];
        mode=Mode.Teams;duration=480;arenaTime=300;selectedField=Field.Rift;density=2;mapSize=1;relativeHP=false;
        Input(owner,new Command{op="quick"});
        Tick(125);
        Check(phase==2&&duration==180&&arenaTime==60&&quick,"quick start");
        var chest=timeline.Single(c=>c.kind==HuntEvent.Chest);
        Close(chest.start,38,"early chest");Close(WarningLead,8,"warning");
        BeginEvent(chest);
        guest.x=host.x=Terrain.X(chest.cell);guest.y=host.y=Terrain.Y(chest.cell);
        int before=gems.Count;
        Interact(host,chest.cell);Interact(guest,chest.cell);
        Check(gems.Count==before+8,"one chest reward");
        Act(owner,"dash");
        Check(host.dash==0&&owner.replies.Last().json.Contains("direction"),"no blind dash");
        Input(owner,new Command{op="move",x=-1});
        Input(owner,new Command{op="move"});
        Act(owner,"dash");
        Check(host.dash>0&&host.vx<0,"last direction");
        guest.hp=37;guest.dx=1;
        string token=guest.session;
        Disconnect(other);CheckConnections(1);
        Check(guest.dx==0&&guest.reconnectLeft==19,"held seat");
        var back=new Peer();peers.Add(back);
        Input(back,new Command{op="resume",name=token});
        Input(other,new Command{op="resume",name=token});
        Check(back.player==guest&&other.player==null&&guest.hp==37&&party.Count==2,"single owner");
        BeginArena();
        Check(host.lastX==0&&guest.arenaHP==37,"arena reset");
        time=0;Tick(1);
        Act(owner,"ability");
        Check(host.firstAbility==0&&host.firstDash<0,"arena actions only");
        Hit(host,guest,1000,true,"Снаряд");
        Check(firstContact==0,"first PvP damage");
        Check(guest.defeat==host.name+" · Снаряд"&&firstElimination==0,"defeat");
        Tick(1);
        Check(phase==5,"finished");
        var again=new Command{op="rematch",round=round};
        Input(owner,again);Input(owner,again);
        Check(phase==1&&round==2&&quick&&guest.defeat==""&&host.cooldown==0&&guest.hp==guest.max,"clean rematch");
        Disconnect(back);CheckConnections(20);
        Input(other,new Command{op="resume",name=token});
        Check(other.player==null&&guest.away&&phase==5,"expired seat");
        Input(owner,new Command{op="back"});
        Check(mode==Mode.Teams&&duration==480&&arenaTime==300&&selectedField==Field.Rift&&density==2&&mapSize==1&&!relativeHP,"restore manual rules");
    }
    void Training(){
        var peer=new Peer();peers.Add(peer);
        Input(peer,new Command{op="practice",hero=3});
        Tick(125);
        Check(practice&&duration==60&&party.Count==2&&party[1].bot&&peer.player.hero==3,"training");
        var f=peer.player;
        gems.Add(new Gem{x=f.x,y=f.y,value=f.Need});
        Loot(.025);
        Input(peer,new Command{op="pick",offer=f.offer,choice=f.cards[0],level=f.picks});
        Check(f.lesson==24,"early card does not finish practice");
        Act(peer,"dash");Check(f.lesson==24,"failed dash");
        Input(peer,new Command{op="move",x=1});Tick(20);
        Check((f.lesson&1)!=0,"walking toward center");
        Act(peer,"ability");Check(f.lesson==29,"cast before dash");
        Act(peer,"dash");Check(f.lesson==31,"all five actions");
        Disconnect(peer);CheckConnections(20);
        Check(phase==0&&party.Count==0,"abandoned training");
        Add(1);frequency=0;
        Input(peers[0],new Command{op="quick"});Tick(125);
        Check(phase==2&&!timeline.Any(c=>c.kind==HuntEvent.Chest),"events off");
    }
    void Act(Peer peer,string op){
        Input(peer,new Command{op=op,seq=peer.lastAction+1,round=round});
    }
    void LocalMetrics(){
        var f=Add(0);Add(1);phase=2;
        statsPath="unused";
        try{
            for(int i=0;i<19;i++)RecordTick(2.42);
            RecordTick(101);
            Close(TickP95().Value,2.5,"95th percentile");
            f.level=4;Cards(f);BeginArena();
            Check(f.pendingBeforeArena==3,"pending at preparation");
            Reset();
            Check(!TickP95().HasValue&&f.pendingBeforeArena==0,"metrics reset");
        }finally{statsPath=null;}
    }
    void LateRevival(){
        var f=Add(0);Add(1);curses=false;
        Option("lateDeathCap",1);
        phase=2;time=10.01;f.hp=1;Hit(null,f,10,true);f.Revive();
        Check(f.hp==39&&!f.limitedRevival,"outside window");
        time=10;f.hp=8;Hit(null,f,20,true);f.respawn=.01;Tick(1);
        Check(f.hp==8&&f.deathCap==0&&f.limitedRevival,"normal return cap");
        f.Heal(25);Check(f.hp==33,"heart after revival");
        f.hp=.3;time=.01;Hit(null,f,20,true);Tick(1);
        Check(phase==3&&f.arenaHP==1&&f.deathCap==0,"boundary return cap");
        Reset();Check(!f.limitedRevival,"revive reset");
        phase=2;time=1;f.hp=70;Hit(null,f,100,true);f.Revive();
        Check(f.hp==39,"normal maximum");
        lateDeathCap=false;f.hp=1;Hit(null,f,100,true);f.Revive();
        Check(f.hp==39,"original rules");
    }
    void ArenaReport(){
        var f=Add(0);var t=Add(1);
        phase=4;t.shield=10;
        Hit(f,t,15);Hit(null,t,8,true,"Круг");
        Close(t.absorbed,10,"shield contribution");
        Close(t.arenaTaken,13,"actual damage");Close(t.circleTaken,8,"circle amount");
        Close(f.arenaDone,5,"PVP excludes shield");
        Hit(f,t,3);Hit(f,t,900);
        Check(t.recentHits.Count==3&&t.recentHits.Peek().Contains("Круг"),"last three hits");
        Close(t.arenaTaken,t.max,"no overkill");
        t.Reset();Check(t.recentHits.Count==0&&t.absorbed==0&&t.arenaTaken==0,"report reset");
    }
    void CardForecast(){
        for(int hero=0;hero<6;hero++){
            var f=Add(hero);
            for(int k=0;k<Balance.Caps.Length;k++){
                for(int r=0;r<Balance.Caps[k];r++){
                    f.rank[k]=r;
                    f.cards=new[]{k};
                    string preview=f.Forecast(true);
                    Check(f.rank[k]==r&&preview.StartsWith("[["+k+","),"pure forecast");
                    double value=f.SkillValue(k,r+1,true);
                    Pick(f,k);
                    Check(f.rank[k]==r+1,"next rank");
                    if(k==4)Close(f.max,value,"max forecast");
                    if(k==7)Close(f.Cool,value,"dash forecast");
                    if(k==Balance.Focus)Close(f.CastCooldown,value,"Q forecast");
                }
            }
        }
    }
    void ActionChecks(){
        var f=Add(1);Add(0);phase=4;round=9;time=60;
        var peer=peers[0];
        Input(peer,new Command{op="dash",x=1,round=9,seq=1});
        Act(peer,"ability");
        Check(f.cooldown==0&&peer.replies.Last().json.Contains("dashing"),"Q during dash");
        f.boost=0;
        Input(peer,new Command{op="ability",round=9,seq=2});
        Input(peer,new Command{op="ability",round=8,seq=3});
        Check(f.cooldown==0&&peer.replies.Count==2,"stale actions");
        Act(peer,"ability");
        Check(f.cooldown>0&&peer.replies.Last().json.Contains("ok"),"accepted cast");
        for(int i=0;i<5;i++)Act(peer,"ability");
        Check(peer.replies.Count==4&&peers[1].replies.Count==0,"private replies");
        Tick(82);Check(peer.replies.Count==0,"expire replies");
    }
    void LastTick(Mode kind,int early,int count=4){
        for(int i=0;i<count;i++)Add(i);
        mode=kind;BeginMatch();if(phase!=3)BeginArena();
        time=.01;Tick(1);
        var outFirst=party[early];
        if(kind==Mode.Traitor)outFirst=party.First(p=>p!=traitor);
        outFirst.frags=10;
        Hit(null,outFirst,999,true,"Круг");
        Tick(1);
        Check(phase==4,"more than one side left");
        foreach(var f in party)if(f.hp>0){f.x=900;f.hp=.1;}
        Tick(1);
        Check(phase==5&&outcome=="draw"&&winner==0&&winningTeam==0&&!timedOut,"draw");
        Check(finalists.Length==count-1&&!finalists.Contains(outFirst.id)&&places.Last()==outFirst.id,"finalists only");
        Finish();Check(outcome=="draw","finish once");
        Input(peers[0],new Command{op="rematch",round=round});
        Check(outcome=="playing"&&finalists.Length==0,"reset draw");
    }
    void RefugeChecks(){
        for(int i=0;i<8;i++)Add(i%6);
        frequency=0;duration=60;
        for(int seedId=0;seedId<64;seedId++){
            seed=seedId;mapSize=1+seed%3;
            StartMap();Position(155);phase=2;ScheduleHunt(60);PlaceClassic();
            int first=refuge;
            var sources=seals.Select(Cell).ToArray();
            Check(seals.Count==4&&party.All(f=>land.Reachable(Cell(f),refuge)),"accessible refuge");
            Check(seals.Select(s=>Terrain.Region(s.x,s.y)).Distinct().Count()==4,"seal routes");
            StartMap();ScheduleHunt(60);PlaceClassic();
            Check(first==refuge&&sources.SequenceEqual(seals.Select(Cell)),"repeat layout");
        }
        var a=party[0];var b=party[1];
        a.x=b.x=seals[0].x;a.y=b.y=seals[0].y;ClassicTick();
        Check(a.Seal&&!b.Seal&&seals.Count==3,"single pickup");
        BotChoice(a,"weapon",1);Check(a.weapon==0,"out of range");
        Hit(null,a,500,true);a.Revive();Check(a.Seal,"saved seal");
        a.x=b.x=Terrain.X(refuge);a.y=b.y=Terrain.Y(refuge);
        var intent=new Command{op="classic",round=round,slot=refuge,name="weapon",choice=1,version=a.inventoryVersion};
        Input(peers[0],intent);a.interactWait=0;intent.choice=2;Input(peers[0],intent);
        Check(a.weapon==1&&!a.Seal,"one purchase");
        a.x=seals[0].x;a.y=seals[0].y;ClassicTick();
        Check(seals.Count==3,"no second seal");
        b.slots[0]=Item.Health;b.slots[1]=Item.Speed;b.charges[0]=b.charges[1]=2;
        BotChoice(b,"trade",1);Check(b.exchange==0&&b.charges.Sum()==4,"failed trade");
        b.charges[0]=1;BotChoice(b,"trade",1);b.interactWait=0;BotChoice(b,"trade",1);
        Check(b.exchange==1&&b.slots[0]==Item.Speed&&b.charges.Sum()==3,"freed slot");
        var c=party[2];c.slots[0]=Item.Bait;c.charges[0]=2;
        c.slots[1]=Item.Scroll;c.charges[1]=1;
        Check(Trade(c,2,true)==""&&c.charges[0]==1&&c.charges[1]==2,"stack exchange");
        BeginArena();Check(b.charges.Sum()==3&&c.charges.Sum()==0&&a.weapon==1,"carry");
        Reset();Check(party.All(p=>p.weapon+p.exchange+p.path==0&&p.sealAt<0),"clean round");
    }
    void FirstPaths(){
        var ice=Add(4);var knight=Add(2);phase=2;time=40;spawn=40;
        BotChoice(ice,"path",2);Check(ice.path==0,"early");
        Experience(ice,100);int offer=ice.offer;
        BotChoice(ice,"path",2);BotChoice(ice,"path",1);
        Check(ice.path==2&&ice.offer==offer&&ice.cards.Length>0,"separate path choice");
        var m=NewMob(2,270,0);mobs.Add(m);
        Cast(ice);Check(effects.Single().Contains(m)&&!effects.Single().Contains(new Body{y=110}),"line");
        UpdateEffects(.025);Check(m.frozen>0,"line freeze");
        phase=3;knight.level=8;BotChoice(knight,"path",2);
        phase=4;knight.dx=1;Dash(knight);
        Check(effects.All(e=>e.kind!=EffectKind.Ram),"no ram");
        Tick(7);Check(knight.retreat>0,"retreat");
        double hp=knight.hp;knight.guard=0;Hit(null,knight,20);Hit(null,knight,10,true,"Круг");
        Close(hp-knight.hp,25,"retreat excludes zone");
    }
    void WeaponChecks(){
        var f=Add(0);var other=Add(1);phase=2;
        var m=NewMob(2,14,0);mobs.Add(m);m.hp=1000;
        f.weapon=1;f.rank[3]=3;f.rank[6]=1;Attack(f,.025);
        Check(shots.Count==6&&shots.All(b=>b.hits==shots[0].hits),"shared fan");
        double cap=shots[0].power;Shots(.025,false);
        Close(1000-m.hp,cap,"one hit");Close(other.hp,other.max,"no pvp");
        shots.Clear();f.shoot=0;f.weapon=2;Attack(f,.025);
        Close(f.shoot,Balance.Interval[0]*1.25,"heavy delay");
        Check(shots.Count==4&&shots[0].pierce==2&&shots[1].pierce==1,"central pierce");
    }
    void TrialChecks(){
        var a=Add(2);var b=Add(4);var c=Add(5);var d=Add(0);
        duration=180;BeginMatch();time=.01;Tick(1);
        Check(!CryptEnabled,"short hunt");Reset();
        duration=300;BeginMatch();time=.01;Tick(1);
        foreach(var p in party){p.x=Terrain.X(refuge);p.y=Terrain.Y(refuge);}
        time=24.99;BotChoice(a,"crypt",1);Check(a.room==null,"too late");
        time=25;a.cooldown=8;a.dash=1;a.hp=86;a.slots[0]=Item.Health;a.charges[0]=1;
        BotChoice(a,"crypt",1);BotChoice(b,"crypt",1);BotChoice(c,"crypt",1);
        Check(a.room!=b.room&&a.room.party.Single()==a&&b.room.mobs.Count==7,"parallel trials");
        Check(a.hp==86&&a.cooldown==8&&a.dash==1&&a.charges[0]==1,"carry into room");
        Check(!a.room.land.Clear(a,new Body{y=-200},0),"cover");
        Input(peers[1],new Command{op="ability",round=round,seq=1});
        Check(b.room.effects.Count==1&&!effects.Any()&&!a.room.effects.Any(),"room command routing");
        Hit(null,c,999,true);Tick(1);
        Check(c.trial==Trial.Dead&&c.marks.Count==1&&c.deaths==1&&c.respawn>0,"normal death");
        BotChoice(b,"exit",1);time=60;BotChoice(b,"crypt",1);BotChoice(b,"relic",1);
        Check(b.trial==Trial.Exit&&b.relic==0&&b.room==null,"exit consumes attempt");
        var room=a.room;
        foreach(var m in room.mobs)room.Hit(a,m,999,true);
        Check(!room.gems.Any()&&!room.drops.Any(),"no trial drops");
        var peer=peers[0];Disconnect(peer);Tick(120);
        Check(a.trialLeft<13&&a.room==room,"timer while away");
        peers.Add(peer);Resume(peer,a.session);Check(peer.player==a&&a.room==room,"resume room");
        Tick(479);Check(a.trial==Trial.Won&&a.room==null&&Cell(a)==refuge&&a.hp==86,"return after 15s");
        BotChoice(a,"relic",1);BotChoice(a,"relic",2);Check(a.relic==1,"one relic");
        d.x=Terrain.X(refuge);d.y=Terrain.Y(refuge);d.hp=d.max;BotChoice(d,"crypt",1);
        BeginArena();Check(d.room==null&&d.trial==Trial.Interrupted&&d.relic==0,"phase change");
        b.trial=Trial.Won;BotChoice(b,"relic",2);
        phase=4;a.guard=0;a.shield=10;
        Hit(null,a,5,true,"Круг");Hit(null,a,8);
        Check(!a.relicUsed&&a.hp==81,"zone and shield");
        Hit(null,a,22);Check(a.relicUsed&&a.hp==73&&a.saved==12,"shard after defense");
        Hit(null,a,12);Check(a.hp==61,"single proc");
        b.dx=1;b.dash=1;Dash(b);Check(!b.relicUsed,"failed dash");
        b.dash=0;double speed=b.Speed;Dash(b);Close(b.Speed,speed,"unchanged dash");
        Tick(7);Check(b.relicUsed&&b.sprint>0,"first dash");Close(b.Speed,speed*1.15,"moon sprint");
        Tick(51);Close(b.Speed,speed,"speed reset");
        Reset();Check(a.relic==0&&b.trial==Trial.None&&!a.relicUsed,"reset trials");
    }
    void ClassCombination(int hero,int profile){
        var f=Add(hero);var other=Add(0);
        phase=2;time=30;f.level=8;f.weapon=profile;f.strongCast=f.longCast=f.quickCast=true;
        f.rank[6]=f.rank[13]=3;f.evolutions.Add(Balance.IceSpear);
        f.rank[Balance.Phantom]=1;f.rank[19]=3;f.evolutions.Add(Balance.Army);
        BotChoice(f,"path",2);
        var m=NewMob(2,100,0);mobs.Add(m);m.hp=m.max=5000;
        Cast(f);Close(f.cooldown,Balance.Cooldown[hero]*.9,"cast ranks");
        Check(!f.Hidden&&f.path==2,"alternate path");
        if(hero==5)f.x=-350;
        for(int i=0;i<17;i++)UpdateEffects(.025);
        switch(hero){
            case 0:Check(m.hp<5000&&effects.Single().endX>500,"intercept");break;
            case 1:Check(m.burn>0&&effects.Single().endX>390,"fire front");break;
            case 2:Check(f.Protected,"bastion preserved");break;
            case 3:Check(m.venom>0&&m.poisonScale>1,"venom curtain");break;
            case 4:Check(m.frozen>0,"ice line");break;
            case 5:Check(m.hp<5000&&effects.Single().x==100,"storm stays");break;
        }
        f.x=0;Attack(f,.025);for(int i=0;i<12;i++)Shots(.025,false);
        Check(m.hp<5000&&other.hp==other.max,"weapon and path, friendly hunt");
        f.dx=1;Dash(f);Check(effects.Count(e=>e.kind==EffectKind.Phantom)==2,"army");
        BeginArena();phase=4;f.x=f.y=other.y=0;other.x=80;other.guard=0;Cast(f);
        for(int i=0;i<20;i++)UpdateEffects(.025);
        if(hero==4)Check(other.frost>0&&other.frozen==0,"arena cold limit");
        if(hero==3)Check(other.venom>0,"arena veil");
        if(hero!=2&&hero!=3&&hero!=4)Check(other.hp<other.max&&other.hp>other.max*.7,"arena scaling");
    }
    void ClassicSwitches(){
        var f=Add(4);var other=Add(5);
        for(int bit=0;bit<4;bit++){
            int index=0;
            foreach(string k in new[]{"armory","workshop","crypt","paths"})
                Option(k,bit==index++?1:0);
            duration=300;BeginMatch();time=.01;Tick(1);f.level=8;
            Check((refuge>=0)==(bit!=3)&&(seals.Count>0)==(bit==0),"independent placement");
            Check(Forge==(bit==1)&&CryptEnabled==(bit==2)&&PathOpen(f)==(bit==3),"independent settings");
            Reset();
        }
        foreach(Mode variant in Enum.GetValues(typeof(Mode))){
            if(variant==Mode.Classic)continue;
            mode=variant;armory=workshop=paths=crypt=true;f.level=8;
            PlaceClassic();
            Check(refuge<0&&!PathOpen(f)&&!Forge&&!Arms&&!CryptEnabled,"classic only");
        }
        mode=Mode.Classic;BeginMatch();time=.01;Tick(1);
        f.x=Terrain.X(refuge);f.y=Terrain.Y(refuge);f.slots[0]=Item.Health;f.charges[0]=2;
        var cmd=new Command{op="classic",round=round-1,slot=refuge,version=f.inventoryVersion,name="trade",choice=1};
        var seat=peers[0];Input(seat,cmd);Check(f.exchange==0,"old round");
        cmd.round=round;Input(seat,cmd);Disconnect(seat);Resume(seat,f.session);peers.Add(seat);
        f.interactWait=0;Input(seat,cmd);
        Check(f.charges[0]==1&&f.charges[1]==1&&f.exchange==1,"replay after reconnect");
        BotChoice(f,"crypt",1);Check(f.room!=null,"enter before abandonment");
        Leave(peers.First(p=>p.player==other));
        Check(phase==5&&f.room==null&&f.trial==Trial.Interrupted,"no stuck room on leave");
    }
    public static void Main(){
        Dominion.Verify();
        new Game().ClassicSwitches();
        for(int h=0;h<6;h++)for(int w=1;w<=2;w++)new Game().ClassCombination(h,w);
        new Game().TrialChecks();
        new Game().RefugeChecks();
        new Game().FirstPaths();
        new Game().WeaponChecks();
        new Game().LocalMetrics();
        new Game().LateRevival();
        new Game().ArenaReport();
        new Game().CardForecast();
        new Game().ActionChecks();
        new Game().LastTick(Mode.Duel,0);
        new Game().LastTick(Mode.Classic,3);
        new Game().LastTick(Mode.Classic,0,3);
        new Game().LastTick(Mode.Teams,0);
        new Game().LastTick(Mode.Traitor,0);
        new Game().QuickCycle();
        new Game().Training();
        new Game().TraitorProjectiles();
        new Game().TraitorBarrier();
        new Game().MatchSettings();
        new Game().VariantFields();
        new Game().TeamsAndRoles();
        new Game().CooperativeModes();
        new Game().Altars();
        new Game().EventMonsters();
        new Game().BossFight();
        new Game().EventTimeline(60,1);
        new Game().EventTimeline(90,1);
        new Game().EventTimeline(180,2);
        new Game().EventTimeline(300,3);
        new Game().EventTimeline(480,5);
        new Game().EventTimeline(600,5);
        new Game().IndependentBridges();
        new Game().CoverAndPortals();
        new Game().NeutralZones();
        new Game().MapGeneration();
        new Game().Collisions();
        new Game().Reactions();
        new Game().Objects();
        new Game().ItemCompetition();
        new Game().Inventory();
        new Game().Curses();
        new Game().Bait();
        new Game().RecipeChoices();
        new Game().Defenses();
        new Game().Projectiles();
        new Game().Copies();
        new Game().Choices();
        new Game().Limits();
        new Game().TimeoutRule();
        for(int hero=0;hero<6;hero++)new Game().Hunt(hero);
        new Game().Duel();
        new Game().Mechanics();
        Console.WriteLine("Combat checks passed");
    }
}

partial class Dominion {
    static void Expect(bool condition,string reason){
        if(!condition)throw new Exception("Dominion: "+reason);
    }
    static Dominion Session(int count,int seed){
        return new Dominion(Enumerable.Range(1,count).Select(i=>new Fighter{id=i,hero=(i-1)%6,name="Test"+i}).ToList(),seed);
    }
    static void VerifyVault(){
        var run=Session(2,91);
        var h=run.players[0];
        var sword=run.Create(0,0,1,false,true);
        h.bag.Add(sword);
        run.Inventory(h,new Command{name="storeAt",choice=sword.id,slot=1});
        Expect(sword.place==0,"cannot rearrange without open vault");
        h.y=150;
        run.Inventory(h,new Command{name="vault"});
        run.Inventory(h,new Command{name="storeAt",choice=sword.id,slot=30});
        Expect(sword.place==-2&&sword.vaultCell==30,"2x3 fits bottom right");
        foreach(int slot in new[]{-1,7,31,32,48}){
            run.Inventory(h,new Command{name="storeAt",choice=sword.id,slot=slot});
            Expect(sword.vaultCell==30,"invalid target keeps original position");
        }
        var ring=run.Create(0,6,1);
        h.bag.Add(ring);
        run.Inventory(h,new Command{name="storeAt",choice=ring.id,slot=47});
        Expect(ring.place==0,"cannot overlap footprint");
        run.Inventory(h,new Command{name="retrieveAt",choice=sword.id,slot=0});
        Expect(sword.place==-2&&sword.vaultCell==30,"occupied bag retains vault item");
        run.Inventory(h,new Command{name="storeAt",choice=sword.id,slot=29});
        Expect(sword.vaultCell==29,"can shift over own footprint");
        for(int i=0;i<42;i++){
            var gem=run.Create(0,6,1);
            Expect(Pack(h,gem,true),"fill vault");
            h.bag.Add(gem);
        }
        run.Inventory(h,new Command{name="store",choice=ring.id});
        Expect(ring.place==0&&h.bag.Count(g=>g.place==-2)==43,"full chest is atomic");
        SortBag(h);
        Expect(h.bag.Where(i=>i.place==-2).All(i=>Fits(h,i,i.vaultCell,true)),"vault independent of bag");
        run.Inventory(h,new Command{name="retrieveAt",choice=sword.id,slot=30});
        Expect(sword.place==30&&sword.vaultCell==-1,"release chest footprint");
        run.Inventory(h,new Command{name="store",choice=ring.id});
        Expect(ring.place==-2&&ring.vaultCell==29,"first available cell");
    }
    static void VerifyExpedition(){
        VerifyVault();
        var run=Session(2,89);
        var h=run.players[0];
        run.Walk(h,0,-12);Expect(h.moving&&h.facing==2,"face north");
        run.Walk(h,0,0);Expect(!h.moving&&h.facing==2,"keep facing at rest");
        run.Walk(h,-10,0);Expect(h.facing==3,"face west");
        run.Walk(h,10,0);Expect(h.facing==1,"face east");
        run.Walk(h,0,12);Expect(h.facing==0,"face south");
        var g=run.Create(0,6,1);
        h.bag.Add(g);
        run.Travel(h,0);
        h.points=1;
        run.Inventory(h,new Command{name="learn",choice=1,slot=0});
        Expect(h.points==0&&h.ranks[1]==1,"field study");
        run.Inventory(h,new Command{name="store",choice=g.id});
        run.Inventory(h,new Command{name="vault"});
        run.Inventory(h,new Command{name="retrieve",choice=g.id});
        Expect(!h.vault&&g.place==-2,"deposit only outside");
        run.Travel(h,-h.id);
        h.bank=10;
        run.Inventory(h,new Command{name="vault"});
        run.Inventory(h,new Command{name="withdraw"});
        run.Inventory(h,new Command{name="retrieveAt",choice=g.id,slot=3});
        Expect(!h.vault&&h.bank==10&&g.place==-2,"remote vault blocked");
        h.y=150;
        run.Inventory(h,new Command{name="vault"});
        run.Inventory(h,new Command{name="retrieveAt",choice=g.id,slot=3});
        Expect(h.vault&&g.place==3,"drag out");
        run.Inventory(h,new Command{name="store",choice=g.id});
        h.y=0;run.Step(.025);
        Expect(!h.vault&&g.place==-2,"close when walking away");
        var helm=h.Worn(2);
        var store=new Command{name="storeAt",choice=helm.id,slot=6};
        run.Inventory(h,store);
        Expect(helm.place==-1,"worn cannot store remotely");
        h.y=150;
        run.Inventory(h,new Command{name="vault"});
        run.Inventory(h,store);
        Expect(helm.place==-2&&helm.vaultCell==6,"worn to open vault");
        run.Inventory(h,new Command{name="equip",choice=helm.id});
        Expect(helm.place==-1&&helm.vaultCell==-1,"vault to worn");
        var bottle=run.Create(0,9,1);
        h.bag.Add(bottle);
        run.Inventory(h,new Command{name="belt",choice=bottle.id,slot=1});
        SortBag(h);
        Expect(bottle.place==-4,"belt survives sort");
        h.hp=h.max-36;
        run.Inventory(h,new Command{name="drink",choice=bottle.id});
        Expect(!h.bag.Contains(bottle)&&h.hp==h.max-1,"drink from belt");
        var amulet=run.Create(0,6,1);
        h.bag.Add(amulet);
        run.Inventory(h,new Command{name="belt",choice=amulet.id,slot=0});
        run.Inventory(h,new Command{name="equip",choice=amulet.id});
        Expect(amulet.place==-1&&h.Worn(6)==amulet,"equip quick item");
        run.Travel(h,h.id);
        h.xp=130;
        run.LevelUp(h);
        Expect(h.level==3&&h.points==2,"one point per level");
        h.ranks[0]=4;
        var learn=new Command{name="learn",choice=0,slot=4};
        run.Inventory(h,learn);
        Expect(h.points==2&&h.ranks[0]==4,"milestone needs coins");
        h.coins=3;
        run.Inventory(h,learn);
        run.Inventory(h,learn);
        Expect(h.points==1&&h.ranks[0]==5&&h.coins==0,"farm milestone once");
        h.level=1;
        var mob=run.beasts.First(m=>m.room==h.id);
        Expect(mob.max==75&&MoonRules.Sight==380,"expedition balance");
        run.Reward(h,mob);
        var gem=run.drops.First(d=>d.xp>0);
        run.GatherExperience(h);
        Expect(h.xp==0&&gem.xp==2,"experience on ground");
        h.x=gem.x-90;h.y=gem.y;
        run.step=.025;
        run.GatherExperience(h);
        Expect(h.Dist(gem)<90&&h.xp==0,"magnetic pull before pickup");
        h.x=gem.x;h.y=gem.y;
        run.GatherExperience(h);run.GatherExperience(h);
        Expect(h.xp==2&&!run.drops.Contains(gem),"physical pickup once");
        h.x=-900;h.y=400;h.Explore();
        var left=Convert.FromBase64String(h.explored);
        h.x=900;h.Explore();
        var right=Convert.FromBase64String(h.explored);
        Expect(!left.SequenceEqual(right)&&left.Select((b,i)=>(right[i]&b)==b).All(v=>v),"exploration accumulates");
        run.Travel(h,-h.id);run.Travel(h,h.id);
        Expect(Convert.FromBase64String(h.explored).SequenceEqual(right),"exploration persists");
    }
    static void VerifyWeapons(){
        var run=Session(6,23);
        run.beasts.Clear();
        run.step=.025;
        foreach(var h in run.players){
            run.Travel(h,h.id);
            var foe=run.SpawnBeast(h,h.room,0,1,0);
            foe.x=h.x+49;
            var behind=run.SpawnBeast(h,h.room,0,1,0);
            behind.x=h.x-50;
            double health=foe.hp;
            run.HeroStep(h);
            bool melee=h.Hero==2||h.Hero==3||h.Hero==5;
            Expect((foe.hp<health)==melee&&behind.hp==health,"melee arc");
            Expect(run.bolts.Count==(melee?0:1),"attack type");
            run.bolts.Clear();
            h.Worn(0).place=0;
            h.shoot=0;
            health=foe.hp;
            run.HeroStep(h);
            Expect(foe.hp<health&&run.bolts.Count==0,"unarmed strike");
            run.Spell(h);
            Expect(run.bolts.Count==0&&h.cast>0,"unarmed skill");
        }
    }
    static void VerifyTraining(){
        var run=Session(2,189);
        var h=run.players[0];
        run.Travel(h,h.id);
        run.clock=1;run.step=.025;
        var zone=run.zones.First(z=>z.room==h.id);
        run.beasts.RemoveAll(b=>b.room==h.id);
        for(int x=-600;x<=0;x+=150){
            h.x=x;h.y=0;h.Explore();
        }
        int revisits=0;
        for(int i=0;i<60;i++){
            Expect(run.SpawnWild(zone),"training replacement");
            var spawned=run.beasts.Last();
            Expect(h.Dist(spawned)>=360&&spawned.Dist(At(0,MoonRules.FarmDoor))>=235,"safe respawn");
            if(h.FarmCharted(spawned)&&h.Dist(spawned)<650)revisits++;
            run.beasts.Remove(spawned);
        }
        Expect(revisits>30,"prefer previously explored training routes");
        foreach(int kind in new[]{Crab,Moth}){
            var m=run.SpawnBeast(At(0,0),h.id,0,1,kind);
            m.x=kind==Crab?44:220;m.attack=0;
            double before=h.hp;
            run.Pursue(m);
            Expect(m.windup>0&&m.attackAt<0&&m.strike.Dist(h)==0,"training windup");
            for(int i=0;i<32&&m.windup>0;i++){run.clock+=run.step;run.Pursue(m);}
            Expect(m.attackAt==run.clock&&m.windup<=0,"attack pose at release");
            if(kind==Crab)Expect(h.hp<before,"pincer hit");
            else Expect(run.bolts.Count==1&&run.bolts[0].color==9&&run.bolts[0].vx<0,"moth pollen bolt");
        }
    }
    static void VerifyGearSets(){
        var run=Session(6,234);
        foreach(var h in run.players){
            for(int kit=0;kit<5;kit++){
                var part=run.Create(h.Hero,2,1);
                part.kit=kit;
                var basic=part.Core;
                for(int tier=0;tier<=4;tier++){
                    part.rarity=tier;part.bonus=Gear.RarityPower[tier];
                    var extra=part.Extras;
                    Expect(part.Core.SelectMany(r=>r).SequenceEqual(basic.SelectMany(r=>r)),"rarity leaves base stats intact");
                    Expect(extra.Length==tier&&extra.Select(r=>r[0]).Distinct().Count()==tier&&extra.All(r=>r[1]>0),"distinct rarity lines");
                }
            }
        }
        var hero=run.players[0];
        var first=run.Create(0,7,1);
        var second=run.Create(0,7,1);
        first.kit=second.kit=3;
        ReceiveGear(hero,first);ReceiveGear(hero,second);
        double cooldown=hero.Cooldown;
        Equip(hero,first);Equip(hero,second);
        Expect(hero.Worn(7)==first&&hero.Worn(8)==second,"rings automatically choose either vacant slot");
        Expect(Math.Abs(cooldown-hero.Cooldown-2*first.Core.Last()[1])<.00001,"two rings only grant their own stats");
        var assassin=run.players[3];
        var chest=assassin.Worn(3);
        double attack=assassin.Attack;
        run.Inventory(assassin,new Command{name="remove",choice=chest.id});
        Expect(Math.Abs(attack-assassin.Attack-chest.SetBonus(4)[1])<.00001,"paired knives cannot complete armor set");
        Equip(assassin,chest);
        Expect(assassin.Attack==attack,"four armor pieces restore full bonus");
        var knight=run.players[2];
        var boots=knight.Worn(5);
        var gloves=knight.Worn(4);
        var helm=knight.Worn(2);
        run.Inventory(knight,new Command{name="remove",choice=boots.id});
        run.Inventory(knight,new Command{name="remove",choice=gloves.id});
        double defense=knight.Reduction;
        run.Inventory(knight,new Command{name="remove",choice=helm.id});
        Expect(Math.Abs(100*(defense-knight.Reduction)-helm.Core.Last()[1]-helm.SetBonus(2)[1])<.00001,"shield and sword cannot complete armor pair");
        Equip(hero,first,8);
        Expect(hero.Worn(8)==first&&hero.Worn(7)==second,"swap worn rings");
        var third=run.Create(0,8,1);
        third.kit=2;
        ReceiveGear(hero,third);Equip(hero,third,7);
        Expect(hero.Worn(7)==third&&second.place>=0,"other ring design fits first slot");
        run.Inventory(hero,new Command{name="drop",choice=first.id});
        Expect(hero.Worn(8)==null&&hero.Cooldown==cooldown-.25,"remove worn bonuses on drop");
        var loot=run.drops.Single();
        Expect(run.KnownLoot(hero,loot)&&!run.KnownLoot(run.players[1],loot),"private shelter loot");
        run.Inventory(run.players[1],new Command{name="take",choice=loot.id});
        run.Inventory(hero,new Command{name="take",choice=loot.id});
        Expect(run.drops.Count==0&&hero.bag.Contains(first)&&first.place>=0,"pick up dropped gear");
    }
    static void VerifyPotionTiers(){
        var counts=new int[5];
        for(int i=0;i<100;i++)counts[EquipmentTier(i)]++;
        Expect(counts.SequenceEqual(new[]{54,30,10,5,1}),"specified equipment drop chances");
        var run=Session(2,67);
        var h=run.players[0];
        var small=run.Potion(0);var medium=run.Potion(2);var large=run.Potion(3);
        medium.count=4;large.count=3;
        foreach(var p in new[]{small,medium,large})
            Expect(p.Extras.Length==0&&ReceiveGear(h,p),"receive distinct healing potions");
        Expect(small.place==-3&&medium.place==-4&&large.place==0,"separate potion sizes");
        run.Inventory(h,new Command{name="move",choice=medium.id,slot=0});
        Expect(large.count==3&&medium.count==4,"no cross-tier merge");
        run.Inventory(h,new Command{name="move",choice=large.id,amount=1,slot=5});
        var part=h.bag.Single(g=>g.place==5);
        Expect(part.rarity==3&&part.price==large.price&&large.count==2,"split keeps potency and price");
        h.hp=h.max;
        run.Inventory(h,new Command{name="drink",choice=large.id});
        Expect(h.potionReady==0&&large.count==2,"full HP never starts potion cooldown");
        h.hp=h.max-80;
        run.Inventory(h,new Command{name="drink",choice=medium.id});
        Expect(h.hp==h.max-20&&medium.count==3,"medium restores 60");
        run.clock=4.99;
        foreach(var p in new[]{small,medium,large})run.Inventory(h,new Command{name="drink",choice=p.id});
        Expect(h.hp==h.max-20&&medium.count==3&&large.count==2&&small.count==1,"shared cooldown across belt and bag");
        run.clock=5;h.hp=h.max-91;
        run.Inventory(h,new Command{name="drink",choice=part.id});
        Expect(h.hp==h.max-1&&!h.bag.Contains(part),"large restores 90 exactly at cooldown");
        run.clock=10;
        run.Inventory(h,new Command{name="drink",choice=small.id});
        Expect(h.hp==h.max&&!h.bag.Contains(small)&&large.place==0,"cap healing without refilling from another size");
    }
    static void VerifyStacks(){
        VerifyPotionTiers();
        var run=Session(2,67);
        var h=run.players[0];
        var a=run.Create(0,9,1);a.count=12;
        var b=run.Create(0,9,1);b.count=11;
        var c=run.Create(0,9,1);c.count=16;
        Expect(ReceiveGear(h,a)&&ReceiveGear(h,b)&&ReceiveGear(h,c),"auto receive");
        Expect(a.place==-3&&a.count==16&&b.place==-4&&b.count==16&&c.place==0&&c.count==7,"quick slots then backpack");
        foreach(int invalid in new[]{-1,16,17})run.Inventory(h,new Command{name="move",choice=a.id,amount=invalid,slot=1});
        run.Inventory(h,new Command{name="move",choice=a.id,amount=4,slot=0});
        Expect(a.count==16&&c.count==7,"invalid requests or occupied split targets");
        run.Inventory(h,new Command{name="move",choice=a.id,amount=12,slot=7});
        var d=h.bag.Single(g=>g.place==7);
        run.Inventory(h,new Command{name="move",choice=d.id,slot=0});
        Expect(a.count==4&&c.count==16&&d.count==3,"merge with remainder");
        h.y=150;run.Inventory(h,new Command{name="vault"});
        run.Inventory(h,new Command{name="storeAt",choice=a.id,slot=15,amount=3});
        var v=h.bag.Single(g=>g.place==-2);
        Expect(v.vaultCell==15&&v.count==3&&a.count==1,"split to chest");
        h.y=0;run.Inventory(h,new Command{name="retrieveAt",choice=v.id,slot=11,amount=1});
        Expect(v.count==3,"cannot split remotely from chest");
        h.hp=h.max-50;
        run.Inventory(h,new Command{name="drink",choice=a.id});
        Expect(h.hp==h.max-15&&c.place==-3&&c.count==16&&!h.bag.Contains(a),"one drink then refill");
        run.Inventory(h,new Command{name="drop",choice=d.id});
        var loot=run.drops.Single();
        Expect(loot.item.count==3&&!h.bag.Contains(d),"drop full stack");
        for(int i=0;i<48;i++)Expect(ReceiveGear(h,run.Create(0,7,1)),"fill backpack");
        b.count=15;
        run.Inventory(h,new Command{name="take",choice=loot.id});
        Expect(b.count==15&&d.count==3&&run.drops.Count==1,"no partial pickup on full bag");
        b.count=13;
        run.Inventory(h,new Command{name="take",choice=loot.id});
        Expect(b.count==16&&run.drops.Count==0,"pickup into partial stack when bag full");
    }
    static void VerifyRimFog(){
        foreach(bool farm in new[]{true,false}){
            int w=farm?68:100,h=farm?47:100,size=farm?40:82,pad=farm?10:5;
            int edge=farm?MoonRules.FarmX:MoonRules.Edge,top=farm?MoonRules.FarmY:MoonRules.Edge;
            foreach(var pos in new[]{At(0,0),At(0,-top+93),At(0,top-125),At(-edge+92,0),At(edge-115,0),At(edge-219,-top+220)}){
                var hero=new Hunter{x=pos.x,y=pos.y};
                if(farm)hero.Explore();else hero.ExploreWorld(hero,MoonRules.Sight);
                var bits=Convert.FromBase64String(farm?hero.explored:hero.worldFog);
                int extra=w*h;
                for(int y=-pad;y<h+pad;y++)for(int x=-pad;x<w+pad;x++){
                    int n=(x>=0&&y>=0&&x<w&&y<h)?y*w+x:extra++;
                    double dx=pos.x+edge-x*size,dy=pos.y+top-y*size;
                    dx-=Math.Min(size,Math.Max(0,dx));dy-=Math.Min(size,Math.Max(0,dy));
                    bool visible=dx*dx+dy*dy<=MoonRules.Sight*MoonRules.Sight;
                    Expect(((bits[n/8]&(1<<(n%8)))!=0)==visible,"sight covers only visited ground and rim cells");
                }
            }
        }
    }
    static void VerifyChart(){
        VerifyRimFog();
        var run=Session(2,81);
        var h=run.players[0];
        run.Travel(h,0);
        var outpost=run.towers[0];
        var guard=outpost.defenders[0];
        var view=run.UnitView(guard,h);
        Expect(view.GetType().GetProperty("hp").GetValue(view,null).Equals(
            view.GetType().GetProperty("max").GetValue(view,null)),"full guard health displayed consistently");
        Expect(run.Sees(h,outpost)&&h.Charted(outpost),"visible starter tower always recorded");
        var start=Convert.FromBase64String(h.worldFog);
        Expect(h.Charted(h.home)&&!h.Charted(At(0,0)),"limited world map");
        h.x=h.y=0;
        run.ExploreOverworld(h);
        Expect(!run.Sees(h,outpost)&&h.Charted(outpost),"landmark persists without live tower details");
        run.Travel(h,-h.id);
        run.Travel(h,0);
        var current=Convert.FromBase64String(h.worldFog);
        Expect(h.Charted(At(0,0))&&start.Select((b,i)=>(current[i]&b)==b).All(v=>v),"permanent world exploration");
        Expect(!run.Sees(h,At(0,0)),"exploration is not live vision");
        h.x=32;h.y=0;
        run.ExploreOverworld(h);
        Expect(h.Charted(At(411,0)),"near edge of world cell inside sight");
        run.site=At(411,0);
        run.eventType=2;
        run.EventView(h);
        h.x=-200;
        var knownEvent=run.EventView(h);
        var location=knownEvent.GetType().GetProperty("at");
        Expect(location.GetValue(knownEvent,null)!=null,"discovered shard persists");
        Expect(location.GetValue(run.EventView(run.players[1]),null)==null,"no event position for unseen player");
        run.EndEvent();
        Expect(run.EventView(h)==null,"finished event disappears");
        foreach(int room in new[]{0,h.id}){
            run.Travel(h,room);
            h.x=0;h.y=0;
            if(room==0)run.ExploreOverworld(h);else h.Explore();
            var monster=new Beast{room=room,x=350,y=0,hp=10};
            h.x=-200;
            Expect(run.BeastVisible(h,monster)&&!run.CanTarget(h,monster),"explored mob stays visible outside targeting range");
            monster.x=590;
            Expect(!run.BeastVisible(h,monster),"do not reveal unexplored cells");
            monster.x=350;h.x=-600;
            run.Input(h.seat,new Command{op="walk",viewX=720,viewY=450});
            Expect(!run.BeastVisible(h,monster),"off-screen mob culled");
            run.Input(h.seat,new Command{op="walk",viewX=1160,viewY=450});
            Expect(run.BeastVisible(h,monster),"ultrawide view");
            h.x=0;
            var drop=new Treasure{room=room,x=380,y=0,until=30};
            Expect(run.KnownLoot(h,drop),"loot at exact sight boundary");
            h.x=-100;
            Expect(!run.Visible(h,room,drop)&&run.KnownLoot(h,drop),"remember discovered loot");
            Expect(!run.KnownLoot(h,new Treasure{room=room,x=380,until=30}),"no unseen drops");
            Expect(!run.KnownLoot(run.players[1],drop),"private discovery");
            run.Travel(h,-h.id);
            Expect(!run.KnownLoot(h,drop),"no remembered loot in cave");
            run.Travel(h,room);
            drop.until=run.clock;
            Expect(!run.KnownLoot(h,drop),"expired loot forgotten");
        }
    }
    static void VerifyHands(){
        var run=Session(4,86);
        var h=run.players[3];
        var pair=h.Worn(0);
        Expect(h.OffhandLocked&&!h.Heavy&&h.Worn(1)==null,"pair occupies both hands without heavy bonuses");
        var knife=run.Create(3,1,1);
        h.bag.Add(knife);
        Equip(h,knife);
        Expect(knife.place==0&&h.Worn(0)==pair&&h.Worn(1)==null,"blocked second hand");
        run.Inventory(h,new Command{name="remove",choice=pair.id});
        Equip(h,knife);
        Expect(!h.OffhandLocked&&h.Worn(1)==knife,"unlock when unequipped");
        var view=run.UnitView(h,run.players[0]);
        Expect((int)view.GetType().GetProperty("offhandKit").GetValue(view,null)==knife.kit,"offhand visible to other players");
        Equip(h,pair);
        view=run.UnitView(h,h);
        Expect((int)view.GetType().GetProperty("offhandKit").GetValue(view,null)==-1,"offhand disappears when stowed");
        Expect(h.OffhandLocked&&knife.place>=0&&h.Worn(1)==null,"pair stows offhand");
        h.y=150;
        run.Inventory(h,new Command{name="vault"});
        run.Inventory(h,new Command{name="storeAt",choice=knife.id,slot=3});
        run.Inventory(h,new Command{name="equip",choice=knife.id});
        Expect(knife.place==-2&&knife.vaultCell==3&&h.Worn(0)==pair,"no bypass from vault");
    }
    static void VerifyIceStun(){
        var run=Session(2,89);
        var h=run.players[0];
        h.seat.hero=4;
        h.ranks[0]=15;
        run.Travel(h,h.id);
        run.beasts.Clear();
        var m=run.SpawnBeast(At(h.x,h.y),h.room,0,1,0);
        m.x=h.x+16;
        run.step=.025;
        foreach(double duration in new[]{.9,.2}){
            m.slow=1;m.stun=duration;
            run.Fire(h,0,1,100,4);
            run.Projectiles();
            Expect(m.stun==Math.Max(.65,duration),"ice lance preserves longer stuns");
        }
    }
    static void VerifyShelter(){
        var run=Session(2,89);
        var h=run.players[0];
        h.hp=30;
        h.combat=2;
        for(int i=0;i<40;i++)run.Step(.025);
        Expect(h.hp==30,"shelter combat lock");
        h.combat=0;
        for(int i=0;i<40;i++)run.Step(.025);
        Expect(Math.Abs(h.hp-34)<.001,"four shelter HP per second");
        h.hp=h.max-.02;
        run.Step(.025);
        Expect(h.hp==h.max,"shelter health cap");
        run.Travel(h,h.id);
        h.hp=30;
        run.Step(.025);
        for(int i=1;i<40;i++)run.Step(.025);
        Expect(Math.Abs(h.hp-31)<.001,"one HP per second on farm");
        run.Travel(h,0);
        run.beasts.Clear();h.combat=5;
        for(int i=0;i<40;i++)run.Step(.025);
        Expect(Math.Abs(h.hp-32)<.001,"world healing during combat");
    }
    static void VerifyDeveloper(){
        var human=new Fighter{id=1,hero=0,name="Test"};
        var other=new Fighter{id=2,hero=1,name="Second"};
        var party=new[]{human,other}.ToList();
        foreach(bool solo in new[]{false,true}){
            other.bot=solo;
            foreach(bool enabled in new[]{false,true}){
                var run=new Dominion(party,11,enabled);
                var h=run.players[0];
                int initial=h.bag.Count;
                var level=new Command{op="moon",name="devLevel",choice=5,version=h.revision};
                run.Input(human,level);
                run.Input(human,level);
                run.Input(human,new Command{op="moon",name="devItem",choice=10,slot=4,hero=0,level=6,version=h.revision});
                if(!solo||!enabled){
                    Expect(h.level==1&&h.bag.Count==initial,"developer blocked outside test game");
                    continue;
                }
                Expect(h.level==6&&h.points==5,"developer levels once");
                var item=h.bag.Last();
                Expect(item.heavy&&item.level==6&&item.rarity==4&&item.place>=0,"developer weapon");
                run.Input(human,new Command{op="moon",name="devItem",choice=20,slot=9,level=-1,version=h.revision});
                Expect(h.bag.Count==initial+1,"invalid developer item");
                run.Input(other,new Command{op="moon",name="devLevel",choice=10,version=run.players[1].revision});
                Expect(run.players[1].level==1,"developer host only");
            }
        }
    }
    public static void Verify(){
        VerifyIceStun();
        VerifyShelter();
        VerifyDeveloper();
        VerifyWeapons();
        VerifyTraining();
        VerifyGearSets();
        VerifyStacks();
        VerifyChart();
        VerifyHands();
        VerifyExpedition();
        for(int i=0;i<30;i++){
            var r=Session(8,i);
            foreach(var p in r.players)Expect(r.towers.Count(tower=>tower.Dist(p.home)<=380&&tower.owner==null&&tower.defenders.Count==2)==1,"one starter tower");
            foreach(var b in r.towers)Expect(b.Dist(r.players.OrderBy(p=>b.Dist(p.home)).First().home)>=374&&
                r.towers.All(v=>b==v||b.Dist(v)>700)&&Math.Max(Math.Abs(b.x),Math.Abs(b.y))<MoonRules.Edge,"layout");
        }
        var game=Session(8,1);
        Expect(MoonRules.FarmX*MoonRules.FarmY==510*310*8,"farm area");
        Expect(game.beasts.All(m=>Volcano.Contains(m,m.room,15)),"spawn on solid ground");
        Expect(game.players.All(p=>Volcano.Contains(p.home,0,132)),"base clear of cliff");
        foreach(int room in new[]{0,1})foreach(int sx in new[]{1,-1})foreach(int sy in new[]{1,-1}){
            var walker=new Pawn{room=room};
            for(int n=0;n<150;n++){
                game.Walk(walker,sx*43,sy*42);
                Expect(Volcano.Contains(walker,room,15),"diagonal dash stays on land");
            }
            double edge=room==0?MoonRules.Edge:MoonRules.FarmX;
            Expect(Math.Abs(walker.x)<edge-50,"corner cut follows rim");
            for(int n=0;n<80;n++)game.Walk(walker,0,-sy*10);
            Expect(Volcano.Contains(walker,room,15),"walk away from cliff");
        }
        Expect(game.beasts.Count(m=>m.room==1)==76,"farm population");
        Expect(game.beasts.Where(m=>m.room==1).Select(m=>m.kind).Distinct().Count()==4,"four training species");
        var wild=game.beasts.Where(m=>m.room==0&&m.zone!=null).ToList();
        Expect(wild.Select(m=>m.kind).Distinct().Count()==10,"wild species");
        Expect(wild.Count(m=>m.Radius<1000)>wild.Count(m=>m.Radius>3000&&m.Radius<3160),"central density");
        var farmMob=game.beasts.First(m=>m.room==1);
        farmMob.hp=0;game.Replenish();
        Expect(farmMob.zone.pending.Count==1&&farmMob.zone.pending[0]<=2.5,"faster farm spawn");
        var fallen=wild.First();
        fallen.hp=0;game.Replenish();
        Expect(fallen.zone.pending.Any(when=>when>=10&&when<=29),"faster world spawn");
        game.clock=14;game.Replenish();
        Expect(game.beasts.Count(m=>m.room==1)==76,"farm repopulation");
        foreach(var p in game.players){
            Expect(Enumerable.Range(0,6).All(s=>s==1||p.Power(s)==1)&&p.Power(6)+p.Power(7)+p.Power(8)==0,"starter");
            for(int i=0;i<3;i++){
                p.points=20;p.coins=30;
                for(int n=0;n<20;n++){
                    var action=new Command{op="moon",version=p.revision,name="learn",choice=i,slot=n};
                    game.Input(p.seat,action);game.Input(p.seat,action);
                    Expect(p.ranks[i]==n+1&&p.points==19-n,"rank");
                }
                Expect(p.coins==0,"milestone spending");
                game.Travel(p,p.id);p.cast=0;game.Spell(p);Expect(p.cast>0,"cast");
                game.Travel(p,-p.id);
            }
        }
        var h=game.players[2];
        var foreign=game.Create(1,0,1);
        Pack(h,foreign);h.bag.Add(foreign);Equip(h,foreign);Expect(foreign.place>=0,"class lock");
        h.bag.Remove(foreign);
        var big=game.Create(2,0,1,false,true);Pack(h,big);h.bag.Add(big);
        Equip(h,big);Expect(h.Heavy&&h.Worn(1)==null,"heavy");
        var shield=h.bag.Find(g=>g.slot==1);
        Equip(h,shield);
        Expect(h.Worn(0)==big&&shield.place>=0,"cannot replace greatsword via locked hand");
        var one=h.bag.Find(g=>g.place>=0&&g.slot==0);
        for(int i=0;i<44;i++){var ring=game.Create(2,6,1);Expect(Pack(h,ring),"fill");h.bag.Add(ring);}
        Equip(h,one);Expect(h.Heavy&&one.place>=0,"atomic swap");
        SortBag(h);
        Expect(h.Heavy&&h.bag.Where(i=>i.place>=0).All(i=>Fits(h,i,i.place)),"sort full pack");
        game=Session(2,18);
        h=game.players[0];var other=game.players[1];
        var t=game.towers[0];
        game.Travel(h,0);h.x=t.x;h.y=t.y;
        foreach(var m in t.defenders)m.hp=0;
        game.step=.025;
        for(int i=0;i<120;i++)game.Control(t);
        game.Travel(other,0);other.x=t.x;other.y=t.y;
        game.Control(t);Expect(t.contested&&Math.Abs(t.progress-3)<.001,"contest");
        game.Travel(h,-h.id);game.Control(t);
        Expect(t.claim==other&&t.progress<.1,"interrupt");
        for(int i=0;i<479;i++)game.Control(t);
        Expect(t.owner==other&&t.defenders.All(m=>m.hp>0)&&game.Sees(other,t)&&!game.Sees(h,t),"capture");
        game.Improve(other,"chest");
        Expect(other.coins==6,"starter income");
        other.coins=40;
        game.Improve(other,"fort");game.Improve(other,"fort");game.Improve(other,"guard");
        game.clock=91;game.Control(t);
        game.Travel(other,-other.id);game.Travel(h,0);h.x=t.x;h.y=t.y;
        game.Improve(h,"chest");Expect(h.coins==0,"owner only");
        foreach(var m in t.defenders)m.hp=0;
        game.Control(t);
        Expect(other.note.Contains("Захватывают")&&t.claim==h,"early warning");
        for(int i=1;i<960;i++)game.Control(t);
        Expect(t.owner==h&&t.building==2&&t.guardLevel==1&&t.next==180&&t.stock==16&&!game.Sees(other,t),"recapture");
        game.Improve(h,"chest");game.Improve(h,"chest");Expect(h.coins==16&&t.stock==0,"single withdrawal");
        for(int i=0;i<4;i++){
            game.Travel(h,0);game.Damage(new Beast(),h,5000);
            if(i<3){
                Expect(h.hearts==2-i&&!h.outOfPlay,"hearts");
                for(int j=0;j<320;j++)game.Step(.025);
                Expect(h.hp==h.max&&h.curse==45&&game.result=="","respawn");
            }
        }
        game.Step(.025);Expect(game.result=="survival"&&game.winner==other.id,"last life");
        game=Session(2,2);
        foreach(var p in game.players){p.hearts=0;game.Death(p,"test");}
        game.Step(.025);Expect(game.result=="draw","draw");
        game=Session(4,4);
        foreach(var b in game.towers)b.owner=game.players[2];
        game.Step(.025);Expect(game.result=="","ownership alone");
        foreach(var b in game.towers)b.building=3;
        game.Step(.025);Expect(game.result=="","guards required");
        foreach(var b in game.towers)b.guardLevel=3;
        game.Step(.025);Expect(game.result==""&&game.leader==game.players[2],"countdown");
        game.clock+=59;
        game.towers[0].owner=game.players[1];
        game.Step(.025);Expect(game.result==""&&game.leader==null,"interrupted");
        game.towers[0].owner=game.players[2];
        game.Step(.025);
        game.clock+=59;
        game.Step(.025);Expect(game.result=="","new countdown");
        game.clock+=1;
        game.Step(.025);Expect(game.result=="towers"&&game.winner==3,"conquest");
        game=Session(2,15);
        h=game.players[0];other=game.players[1];
        game.Travel(other,0);other.x=h.home.x;other.y=h.home.y;
        Expect(game.Sees(h,other)&&!game.Visible(other,h.room,h)&&!game.CanTarget(h,other),"cave window");
        h.x=255;game.UseDoor(h);Expect(h.room==-h.id,"locked exit");
        h.level=3;game.UseDoor(h);Expect(h.room==0,"exit");
        h.target=other.id;Expect(game.Aim(h)==other,"explicit PvP target");
        game.Damage(other,h,30);Expect(h.hp<h.max&&h.combat>0,"PvP");
        var armor=h.Worn(3);
        game.Inventory(h,new Command{name="remove",choice=armor.id});
        Expect(armor.place>=0,"remove armor during combat");
        game.Inventory(h,new Command{name="equip",choice=armor.id});
        Expect(armor.place==-1&&h.combat>0,"equip armor during combat");
        var weapon=h.Worn(0);
        game.Inventory(h,new Command{name="removeAt",choice=weapon.id,slot=3});
        Expect(weapon.place==3,"drag weapon off during combat");
        game.Inventory(h,new Command{name="equip",choice=weapon.id});
        Expect(h.Worn(0)==weapon,"equip weapon during combat");
        var charm=game.Create(h.Hero,6,1);
        charm.place=-3;h.bag.Add(charm);
        game.Inventory(h,new Command{name="equip",choice=charm.id});
        Expect(h.Worn(6)==charm&&h.combat>0,"belt equip in combat");
        h.gold=80;h.ore=100;h.coins=12;
        game.Damage(other,h,10000);
        Expect(h.hearts==2&&h.gold==60&&h.ore==75&&h.coins==12&&other.frags==1,"PvP death");
        var money=game.drops.Single();
        game.Inventory(other,new Command{name="take",choice=money.id});
        game.Inventory(other,new Command{name="take",choice=money.id});
        Expect(other.gold==20&&other.ore==25&&game.drops.Count==0,"one pickup");
        game.nextFind=200; // Keep ambient loot out of the three expiration samples.
        game.ScatterGear(other,0,game.Create(1,9,1));
        game.ScatterGear(other,0,game.Create(1,0,1));
        game.ScatterGear(other,0,game.Create(1,0,1,true));
        game.clock=45;game.Step(.025);Expect(game.drops.Count==2,"expire potion");
        game.clock=75;game.Step(.025);Expect(game.drops.Count==1,"expire gear");
        game.clock=120;game.Step(.025);Expect(game.drops.Count==0,"expire rare");
        t=game.towers[0];var sentry=t.defenders[0];
        other.x=t.x;other.y=t.y;game.Pursue(sentry);
        Expect(sentry.anger==other,"guard attack");
        other.x+=MoonRules.Leash+50;game.Pursue(sentry);
        Expect(sentry.anger==null&&sentry.windup==0,"guard leash");
        game=Session(2,17);h=game.players[0];
        var stock=h.shop.First();h.gold=100;
        game.Inventory(h,new Command{name="buy",choice=stock.id});
        Expect(h.gold==100,"merchant out of range");
        h.y=-118;
        game.Inventory(h,new Command{name="buy",choice=stock.id});
        game.Inventory(h,new Command{name="buy",choice=stock.id});
        Expect(h.gold==94&&h.bag.Contains(stock),"single purchase");
        game.clock=299;game.Step(.025);Expect(h.shop.Count==6,"stock before refresh");
        game.clock=300;game.Step(.025);Expect(h.shop.Count==7&&h.refresh==600,"merchant");
        var previous=game.eventType;
        for(int i=3;i<=16;i++){
            game.clock=150*i;game.Step(.025);
            Expect(game.site!=null&&previous!=game.eventType,"event rotation");
            previous=game.eventType;
        }
        Console.WriteLine("Dominion checks passed");
    }
}
