using System;
using System.Collections.Generic;
using System.Linq;

class Gear {
    public const int StackLimit=16, PotionCooldown=5;
    public int Healing{get{return slot!=9?0:rarity==3?90:rarity==2?60:35;}}
    public bool CanStack(Gear other){return slot==9&&other.slot==9&&rarity==other.rarity;}
    public int kit,count=1;
    public int finger=7;
    public bool Ring{get{return slot==7||slot==8;}}
    public bool ArmorPiece{get{return slot>=2&&slot<=5;}}
    public int WearSlot{get{return Ring?(place==-1?finger:7):slot;}}
    public static readonly int[] RarityPower={0,1,2,4,7};
    // Stat indices are part of the snapshot format. Armor and haste are
    // percentage points, recovery is seconds taken off the skill cooldown.
    const int Life=0,Damage=1,Move=2,Armor=3,Haste=4,Recovery=5,Magic=6;
    static readonly int[,] Focus={
        {Move,Damage,Haste,Recovery,Life}, {Magic,Recovery,Damage,Life,Haste},
        {Armor,Life,Damage,Recovery,Move}, {Haste,Damage,Move,Magic,Recovery},
        {Recovery,Magic,Armor,Move,Life}, {Damage,Armor,Magic,Haste,Life}
    };
    static readonly double[] Unit={3,.45,1.5,.35,.65,.045,1};
    public int BasePower{get{return level+bonus-RarityPower[rarity];}}
    // Compact [stat, amount] lists are shared by combat and the tooltip.
    static double[] Line(int stat,double weight){
        double value=Math.Round(Unit[stat]*weight,2,MidpointRounding.AwayFromZero);
        return new double[]{stat,stat==Life?Math.Ceiling(value):value};
    }
    public double[][] Core{
        get{
            if(slot==9)return new double[0][];
            var lines=new List<double[]>();
            int p=BasePower;
            switch(slot){
                case 0:lines.Add(new double[]{Damage,2*p});break;
                case 2:lines.Add(new double[]{Life,4*p});break;
                case 3:lines.Add(new double[]{Life,9*p});break;
                case 4:case 7:lines.Add(new double[]{Damage,p});break;
                case 5:lines.Add(new double[]{Move,4*p});break;
                case 6:lines.Add(new double[]{Life,6*p});break;
                case 8:lines.Add(new double[]{Recovery,.25*p});break;
            }
            if(slot>=1&&slot<=5)lines.Add(new double[]{Armor,1.5*p});
            int focus=Focus[hero,kit];
            var line=Line(focus,1+.12*Math.Min(10,p-1));
            var same=lines.Find(l=>l[0]==focus);
            if(same!=null)same[1]+=line[1];else lines.Add(line);
            return lines.ToArray();
        }
    }
    public double[][] Extras{
        get{
            if(slot==9)return new double[0][];
            var lines=new double[rarity][];
            if(rarity==0)return lines;
            int focus=Focus[hero,kit];
            int affinity=Focus[hero,0];
            // A stable roll per item. Identical pieces can have different secondary stats.
            int next=(id+slot*3+kit)%7;
            int used=1<<focus;
            for(int i=0;i<rarity;i++){
                if(i==0&&affinity!=focus)next=affinity;
                while((used&(1<<next))!=0)next=(next+3)%7;
                used|=1<<next;
                lines[i]=Line(next,.55+.4*rarity+.04*Math.Min(level,10));
            }
            return lines;
        }
    }
    public double[] SetBonus(int parts){
        return Line(Focus[hero,parts==2?kit:(kit+1)%5],parts==2?3:5);
    }
    // -1 worn, -2 in the vault, -3/-4 belt, non-negative = top-left cell of the backpack.
    public int id,slot,level,hero,place,bonus,price;
    public int rarity,vaultCell=-1;
    public bool rare{get{return rarity>=2;}}
    public bool heavy,lunar,starter;
    public bool BothHands{get{return slot==0&&(heavy||hero==3);}}
    public int Width{get{return heavy||slot==3?2:1;}}
    public int Height{get{return heavy?3:slot<6?2:1;}}
    public int Power{get{return level+bonus;}}
}
class Treasure:Body {
    public double until;
    public int room,gold,ore,xp;
    public Gear item;
    public int seenBy;
}
partial class Hunter {
    public List<Gear> bag=new List<Gear>(),shop=new List<Gear>();
    public int gold,ore,coins,storedOre,bank,enchanted=-1,forges;
    public double refresh,potionReady;
    public Gear Worn(int slot){return bag.Find(i=>i.place==-1&&i.WearSlot==slot);}
    public int Kit(int slot){var i=Worn(slot);return i==null?-1:i.kit;}
    public int Power(int slot){var i=Worn(slot);return i==null?0:i.Power;}
    public int BasePower(int slot){var i=Worn(slot);return i==null?0:i.BasePower;}
    public int WeakerRing{get{return Power(7)<=Power(8)?7:8;}}
    public bool Upgrade(Gear item){
        return item.hero==Hero&&item.level<=level&&!(OffhandLocked&&item.slot==1)&&
            item.Power>Power(item.Ring?WeakerRing:item.slot);
    }
    public bool Heavy{get{var i=Worn(0);return i!=null&&i.heavy;}}
    public bool OffhandLocked{get{var i=Worn(0);return i!=null&&i.BothHands;}}
    public int Skill{get{return Hero*3+active;}}
    public int Rank{
        get{
            int n=ranks[active];
            return n==0?0:1+n/5;
        }
    }
    // Within each group of five, nodes 2, 3 and 4 give permanent bonuses.
    public int NodesAt(int step){
        int sum=0;
        foreach(int n in ranks)sum+=(n+5-step)/5;
        return sum;
    }
    readonly double[] equipment=new double[7];
    public double Cooldown{get{return 12-Math.Min(4,equipment[5]+ranks[active]*.11);}}
    public double Attack{get{return (Balance.Damage[Hero]+equipment[1]+NodesAt(2))*(Heavy?1.25:1);}}
    public double Interval{get{return Balance.Interval[Hero]*(Heavy?1.18:1)/(1+Math.Min(40,equipment[4])*.01);}}
    public double Speed{get{return Balance.Speed[Hero]+equipment[2]+NodesAt(4)*3;}}
    public double Reduction{get{return Math.Min(.48,equipment[3]*.01);}}
    public double SkillBonus{get{return equipment[6];}}
    public double Strength{get{return (1+ranks[active]*.03)*(active==enchanted?1.2:1)*(1+SkillBonus*.01);}}
    void AddLine(double[] line){equipment[(int)line[0]]+=line[1];}
    public void Recalculate(){
        Array.Clear(equipment,0,equipment.Length);
        var counts=new int[5];
        foreach(var gear in bag){
            if(gear.place!=-1)continue;
            foreach(var line in gear.Core)AddLine(line);
            foreach(var line in gear.Extras)AddLine(line);
            if(!gear.ArmorPiece)continue;
            int parts=++counts[gear.kit];
            if(parts==2||parts==4)AddLine(gear.SetBonus(parts));
        }
        max=Balance.HP[Hero]+equipment[0]+NodesAt(3)*4;
        hp=Math.Min(hp,max);
    }
}
partial class Dominion {
    readonly List<Treasure> drops=new List<Treasure>();
    static object ItemView(Gear g){
        if(g==null)return null;
        return new {g.id,slot=g.WearSlot,design=g.slot,g.place,g.vaultCell,g.hero,g.level,g.heavy,bothHands=g.BothHands,g.rare,g.rarity,g.bonus,g.price,g.lunar,g.starter,w=g.Width,h=g.Height,
            g.kit,g.count,heal=g.Healing,core=g.Core,extras=g.Extras,pair=g.ArmorPiece?g.SetBonus(2):null,full=g.ArmorPiece?g.SetBonus(4):null};
    }
    Gear Create(int hero,int slot,int level,bool rare=false,bool heavy=false){
        if(slot==9){level=1;rare=false;}
        return new Gear{id=++serial,hero=slot==9?-1:hero,kit=slot==9?0:rng.Next(5),level=level,slot=slot,rarity=rare?2:0,
            heavy=slot==0&&heavy,bonus=rare?2:0,price=slot==9?6:9+level*5+(rare?10:0)};
    }
    Gear Potion(int tier){
        var item=Create(0,9,1);
        item.rarity=tier;
        item.price=tier==3?20:tier==2?12:6;
        return item;
    }
    Gear DropPotion(){
        int roll=rng.Next(100);
        return Potion(roll<5?3:roll<25?2:0);
    }
    // A uniform roll from 0 to 99, conditional on an equipment drop.
    static int EquipmentTier(int roll){
        return roll<1?4:roll<6?3:roll<16?2:roll<46?1:0;
    }
    void Outfit(Hunter h){
        for(int i=0;i<6;i++){
            if(i==1&&h.Hero!=2)continue;
            var g=Create(h.Hero,i,1);
            g.place=-1;g.kit=0;g.starter=true;h.bag.Add(g);
        }
        h.Recalculate();Refresh(h);
    }
    void Refresh(Hunter h){
        h.shop.Clear();
        int level=Math.Min(10,h.level);
        foreach(int tier in new[]{0,2,3})h.shop.Add(Potion(tier));
        h.shop.Add(Create(h.Hero,0,level,false,true));
        h.shop.Add(Create(h.Hero,rng.Next(1,6),level));
        h.shop.Add(Create(h.Hero,rng.Next(6,9),level));
        var rare=Create(h.Hero,rng.Next(0,9),level,true);
        rare.lunar=true;rare.price=6;h.shop.Add(rare);
        h.refresh+=MoonRules.Stock;h.revision++;
    }
    static bool Fits(Hunter h,Gear item,int pos,bool vault=false){
        if(pos<0||pos>=48||pos%8+item.Width>8||pos/8+item.Height>6)return false;
        foreach(var g in h.bag){
            int cell=vault?(g.place==-2?g.vaultCell:-1):g.place;
            if(g==item||cell<0)continue;
            if(pos%8<cell%8+g.Width&&pos%8+item.Width>cell%8&&
                pos/8<cell/8+g.Height&&pos/8+item.Height>cell/8)return false;
        }
        return true;
    }
    // Validate the entire footprint before touching the source slot.
    static bool Pack(Hunter h,Gear item,bool vault=false,int? target=null){
        if(target.HasValue&&!Fits(h,item,target.Value,vault))return false;
        int cell=target??0;
        if(!target.HasValue){
            while(cell<48&&!Fits(h,item,cell,vault))cell++;
            if(cell==48)return false;
        }
        item.vaultCell=vault?cell:-1;
        item.place=vault?-2:cell;
        return true;
    }
    static string Equip(Hunter h,Gear gear,int target=0){
        bool vault=gear.place==-2;
        if(vault&&(!h.vault||!NearVault(h)))return "Откройте сундук";
        int dest=gear.slot;
        if(gear.Ring){
            dest=target==7||target==8?target:h.Worn(7)==null?7:h.Worn(8)==null?8:7;
            if(gear.place==-1){
                var existing=h.Worn(dest);
                if(existing!=null)existing.finger=gear.finger;
                gear.finger=dest;
                return "Кольцо перемещено";
            }
        }
        if(gear.place==-1||gear.slot==9)return "Сначала возьмите вещь в рюкзак";
        if(gear.hero>=0&&gear.hero!=h.Hero)return "Предмет другого класса";
        if(h.level<gear.level)return "Недостаточный уровень";
        if(gear.slot==1&&h.OffhandLocked)return "Сначала снимите оружие, занимающее обе руки";
        var displaced=h.bag.Where(g=>g.place==-1&&(g.WearSlot==dest||gear.BothHands&&g.slot==1)).ToList();
        int old=gear.place,cell=gear.vaultCell;
        gear.place=-1;
        gear.vaultCell=-1;
        foreach(var g in displaced.OrderByDescending(g=>g.Height)){
            if(old<=-3){g.place=old;continue;}
            if(vault&&Pack(h,g,true,cell))continue;
            if(Pack(h,g,vault))continue;
            foreach(var prior in displaced){
                prior.place=-1;
                prior.vaultCell=-1;
            }
            gear.place=old;
            gear.vaultCell=cell;
            return "Освободите место для снятых вещей";
        }
        if(gear.Ring)gear.finger=dest;
        h.Recalculate();return "Экипировка обновлена";
    }
    void DropMoney(Hunter h){
        int gold=h.gold/4,ore=h.ore/4;
        if(gold+ore==0)return;
        drops.Add(new Treasure{id=++serial,room=h.room,x=h.x,y=h.y,gold=gold,ore=ore,until=clock+MoonRules.LootNormal});
        h.gold-=gold;h.ore-=ore;
    }
    void ScatterGear(Body point,int room,Gear gear){
        drops.Add(new Treasure{id=++serial,room=room,x=point.x,y=point.y,item=gear,until=clock+(gear.slot==9?MoonRules.LootPotion:gear.rare?MoonRules.LootRare:MoonRules.LootNormal)});
    }
    void DropExperience(Body point,int room,int amount){
        if(amount<=0)return;
        drops.Add(new Treasure{id=++serial,room=room,x=point.x,y=point.y,xp=amount,until=clock+75});
    }
    void GatherExperience(Hunter h){
        int gained=0;
        for(int i=drops.Count-1;i>=0;i--){
            var d=drops[i];
            if(d.xp==0||d.room!=h.room||d.until<=clock)continue;
            double distance=h.Dist(d);
            if(distance>115||!Clear(h,d,h.room))continue;
            if(distance>26){
                double pull=Math.Min(distance,step*365)/distance;
                d.x+=(h.x-d.x)*pull;
                d.y+=(h.y-d.y)*pull;
                continue;
            }
            gained+=d.xp;drops.RemoveAt(i);
        }
        if(gained>0){h.xp+=gained;LevelUp(h);}
    }
    Gear DropEquipment(int hero,int slot,int level,bool heavy=false){
        var gear=Create(hero,slot,level,false,heavy);
        gear.rarity=EquipmentTier(rng.Next(100));
        gear.bonus=Gear.RarityPower[gear.rarity];
        gear.price+=5*gear.bonus;
        return gear;
    }
    void Reward(Hunter h,Beast m){
        bool farm=m.room>0,guard=m.tower!=null;
        h.gold+=farm?1:guard?5:3;
        h.ore+=farm?0:Region(m)==2?3:1;
        DropExperience(m,m.room,farm?(h.level<3?2:0):guard?5:2+(int)(m.danger*5));
        if(!farm&&rng.NextDouble()<.15)ScatterGear(m,0,DropPotion());
        if(!guard&&rng.NextDouble()>(farm?.11:.32))return;
        int hero=rng.Next(4)==0?rng.Next(6):h.Hero;
        int slot=farm?rng.Next(2,6):rng.Next(10);
        if(!farm&&Region(m)==2&&rng.Next(3)==0)slot=0;
        if(!farm&&Region(m)==1&&rng.Next(3)==0)slot=rng.Next(6,9);
        if(slot==9){ScatterGear(m,m.room,DropPotion());return;}
        var gear=DropEquipment(hero,slot,farm?1:h.level,Region(m)==2||rng.Next(2)==0);
        ScatterGear(m,m.room,gear);
    }
    void DeveloperAction(Hunter h,Command c){
        if(c.name=="devLevel"){
            if(c.choice!=1&&c.choice!=5&&c.choice!=10)return;
            int count=Math.Min(c.choice,100-h.level);
            if(count<=0){h.Say("Достигнут предел тестовой прокачки");return;}
            for(int i=0;i<count;i++)GainLevel(h);
            h.Say("Уровень "+h.level+" · Очки навыков +"+count);
            return;
        }
        if(c.choice<0||c.choice>10||c.slot<0||c.slot>=Gear.RarityPower.Length||
           c.kit<0||c.kit>=5||c.amount<0||c.amount>Gear.StackLimit||
           c.hero<0||c.hero>=6||c.level<1||c.level>100)return;
        bool heavy=c.choice==10;
        bool potion=c.choice==9;
        if(potion&&c.slot!=0&&c.slot!=2&&c.slot!=3)return;
        var item=potion?Potion(c.slot):Create(c.hero,heavy?0:c.choice,c.level,false,heavy);
        if(!potion){
            item.kit=c.kit;
            item.rarity=c.slot;
            item.bonus=Gear.RarityPower[item.rarity];
            item.price+=5*item.bonus;
        }else item.count=Math.Max(1,c.amount);
        if(!ReceiveGear(h,item)){h.Say("В рюкзаке нет места");return;}
        h.Say(potion?"Зелья получены":"Предмет добавлен в рюкзак");
    }
    void GainLevel(Hunter h){
        h.level++;
        h.points++;
        h.levels.Add((int)clock);
    }
    void LevelUp(Hunter h){
        while(h.xp>=MoonRules.Need(h.level)){
            h.xp-=MoonRules.Need(h.level);
            GainLevel(h);
            h.Say("Уровень "+h.level+" · +1 очко навыков");h.revision++;
        }
    }
    static void SortBag(Hunter h){
        var ordered=h.bag.Where(i=>i.place>=0).OrderByDescending(i=>i.Height)
            .ThenByDescending(i=>i.Width).ThenBy(i=>i.slot)
            .ThenByDescending(i=>i.Power).ThenBy(i=>i.id).ToArray();
        var original=ordered.Select(i=>i.place).ToArray();
        foreach(var i in ordered)i.place=-5;
        foreach(var i in ordered){
            if(Pack(h,i))continue;
            for(int j=0;j<ordered.Length;j++)ordered[j].place=original[j];
            h.Say("Не удалось разложить вещи");
            return;
        }
    }
    // Plan the entire pickup before modifying any stack or charging the buyer.
    // Manual placement always takes precedence over automatic belt filling.
    static bool ReceiveGear(Hunter h,Gear item){
        if(item.slot!=9){
            if(!Pack(h,item))return false;
            h.bag.Add(item);return true;
        }
        var partials=new List<Gear>();
        int left=item.count,empty=-1;
        for(int pos=-3;pos>=-4&&left>0;pos--){
            var old=h.bag.Find(g=>g!=item&&g.place==pos);
            if(old==null){if(empty==-1)empty=pos;continue;}
            if(!old.CanStack(item)||old.count==Gear.StackLimit)continue;
            partials.Add(old);left-=Math.Min(left,Gear.StackLimit-old.count);
        }
        if(left>0&&empty==-1){
            foreach(var old in h.bag){
                if(old==item||!old.CanStack(item)||old.place<0||old.count==Gear.StackLimit)continue;
                partials.Add(old);left-=Math.Min(left,Gear.StackLimit-old.count);
                if(left==0)break;
            }
            if(left>0&&!Pack(h,item))return false;
        }
        foreach(var old in partials){
            int amount=Math.Min(item.count,Gear.StackLimit-old.count);
            old.count+=amount;item.count-=amount;
        }
        if(item.count==0)h.bag.Remove(item);
        else{
            if(empty!=-1){item.place=empty;item.vaultCell=-1;}
            if(!h.bag.Contains(item))h.bag.Add(item);
        }
        return true;
    }
    // Destination is a bag cell, a vault cell, or a belt slot (-3/-4).
    // amount == 0 moves the whole stack, merging up to the cap.
    void MovePotions(Hunter h,Gear item,int dest,bool vault,int amount){
        bool belt=!vault&&(dest==-3||dest==-4);
        if(!belt&&(dest<0||dest>=48))return;
        if(amount<0||amount>=item.count)return;
        var other=h.bag.Find(g=>vault?g.place==-2&&g.vaultCell==dest:g.place==dest);
        if(other==item)return;
        if(other!=null&&other.CanStack(item)){
            int room=Gear.StackLimit-other.count;
            if(room==0||amount>0){h.Say("Выберите свободную ячейку");return;}
            int moved=Math.Min(item.count,room);
            item.count-=moved;other.count+=moved;
            if(item.count==0)h.bag.Remove(item);
            return;
        }
        if(belt&&other!=null){
            if(amount>0||item.place==-2){h.Say("Быстрая ячейка занята");return;}
            other.place=item.place;
        }
        if(!belt&&!Fits(h,item,dest,vault)){h.Say("Ячейка занята");return;}
        if(amount>0){
            item.count-=amount;
            item=Potion(item.rarity);
            item.count=amount;
            h.bag.Add(item);
        }
        item.place=vault?-2:dest;
        item.vaultCell=vault?dest:-1;
    }
    static bool NearVault(Hunter h){return h.room<0&&h.Dist(At(16,150))<=95;}
    void Inventory(Hunter h,Command c){
        if(c.name=="vault"){h.vault=NearVault(h);return;}
        if(c.name=="closeVault"){h.vault=false;return;}
        bool access=h.vault&&NearVault(h);
        if(c.name=="sort"){SortBag(h);return;}
        int n=c.choice;
        if(c.name=="take"){
            var d=drops.Find(t=>t.id==n&&t.xp==0&&t.room==h.room&&t.until>clock&&h.Dist(t)<=95);
            if(d==null){h.Say("Добыча больше недоступна");return;}
            if(d.item!=null&&!ReceiveGear(h,d.item)){h.Say("Рюкзак заполнен");return;}
            h.gold+=d.gold;h.ore+=d.ore;drops.Remove(d);h.Say("Добыча получена");return;
        }
        if(c.name=="learn"||c.name=="select"){
            if(n<0||n>=h.ranks.Length)return;
            int rank=h.ranks[n];
            if(c.name=="select"){
                if(rank>0)h.active=n;
                return;
            }
            if(rank>=MoonRules.Nodes||c.slot!=rank||h.points<1)return;
            int cost=MoonRules.SkillCost(rank+1);
            if(h.coins<cost){h.Say("Нужно лунных монет · "+cost);return;}
            h.coins-=cost;
            h.points--;
            h.ranks[n]++;
            h.active=n;
            h.Recalculate();
            h.spending.Add((int)clock);
            h.buys.Add("skill"+n);
            return;
        }
        if(h.room<0){
            if(n>=0&&n<3){
                if(c.name=="rune"&&h.ranks[n]>0&&n!=h.enchanted&&h.coins>=6){
                    h.coins-=6;h.enchanted=n;h.buys.Add("rune"+n);return;
                }
            }
            if(c.name=="deposit"){h.bank+=h.gold;h.storedOre+=h.ore;h.gold=h.ore=0;return;}
            if(access&&c.name=="withdraw"){h.gold+=h.bank;h.ore+=h.storedOre;h.bank=h.storedOre=0;return;}
            if(c.name=="buy"){
                if(h.Dist(At(0,-118))>=95){h.Say("Подойдите к торговцу");return;}
                var sale=h.shop.Find(g=>g.id==n);
                if(sale==null)return;
                if((sale.lunar?h.coins:h.gold)<sale.price){h.Say("Недостаточно монет");return;}
                if(!ReceiveGear(h,sale)){h.Say("Рюкзак заполнен");return;}
                if(sale.lunar)h.coins-=sale.price;else h.gold-=sale.price;
                h.buys.Add("gear"+sale.slot);h.shop.Remove(sale);return;
            }
        }
        Gear item=h.bag.Find(g=>g.id==n);
        if(item==null)return;
        if(c.name=="drop"){
            if(item.place==-2)return;
            bool worn=item.place==-1;
            h.bag.Remove(item);
            if(worn)h.Recalculate();
            item.place=0;
            int xLimit=h.room<0?365:h.room==0?Edge:MoonRules.FarmX;
            int yLimit=h.room<0?225:h.room==0?Edge:MoonRules.FarmY;
            Body landing=h;
            for(int i=0;i<8;i++){
                double a=(i+1)*Math.PI/4;
                var pos=At(h.x+65*Math.Cos(a),h.y+65*Math.Sin(a));
                if(Math.Abs(pos.x)>xLimit||Math.Abs(pos.y)>yLimit||!Volcano.Contains(pos,h.room,20)||!Clear(h,pos,h.room))continue;
                landing=pos;
                if(!drops.Any(d=>d.room==h.room&&d.item!=null&&pos.Dist(d)<42))break;
            }
            ScatterGear(landing,h.room,item);
            h.Say("Предмет на земле");
            return;
        }
        if(item.slot==9){
            if(item.place==-2&&!access)return;
            if(c.name=="belt"&&c.slot>=0&&c.slot<2){MovePotions(h,item,-3-c.slot,false,c.amount);return;}
            if(c.name=="move"||c.name=="storeAt"||c.name=="retrieveAt"){
                if(c.slot<0||c.slot>=48||(!access&&c.name!="move"))return;
                if(c.name=="move"&&item.place==-2||c.name=="retrieveAt"&&item.place!=-2)return;
                MovePotions(h,item,c.slot,c.name=="storeAt",c.amount);return;
            }
            if(c.name=="retrieve"&&item.place==-2){
                if(!ReceiveGear(h,item))h.Say("Рюкзак заполнен");
                return;
            }
        }
        if(c.name=="store"||c.name=="storeAt"){
            if(item.place==-1){
                if(!access||c.name!="storeAt")return;
                if(Pack(h,item,true,c.slot))h.Recalculate();
                else h.Say("Здесь предмет не помещается");
                return;
            }
            if(!access&&(c.name=="storeAt"||item.place==-2))return;
            bool exact=c.name=="storeAt";
            if(!Pack(h,item,true,exact?(int?)c.slot:null))
                h.Say(exact?"Здесь предмет не помещается":"В сундуке нет места");
            else if(!access)h.Say("Вещь в сундуке");
            return;
        }
        if(item.place==-2){
            if(!access)return;
            if(c.name=="equip"){
                h.Say(Equip(h,item,c.slot));
                return;
            }
            if(c.name=="retrieveAt"&&!Pack(h,item,false,c.slot))h.Say("Здесь предмет не помещается");
            if(c.name=="retrieve"&&!Pack(h,item))h.Say("Рюкзак заполнен");
            return;
        }
        if(item.place>=0||item.place<=-3){
            if(c.name=="belt"&&item.slot>=6&&c.slot>=0&&c.slot<2){
                int pos=-3-c.slot;
                var prev=h.bag.Find(i=>i.place==pos);
                if(prev!=null)prev.place=item.place;
                item.place=pos;return;
            }
            if(item.place<=-3&&c.name=="unbelt"){if(!Pack(h,item))h.Say("Рюкзак заполнен");return;}
            if(c.name=="move"){if(!Pack(h,item,false,c.slot))h.Say("Здесь предмет не помещается");return;}
            if(c.name=="drink"&&item.slot==9&&h.hp<h.max){
                if(h.potionReady-clock>1e-8){
                    h.Say("Зелье будет доступно через "+Seconds(h.potionReady-clock)+" с");return;
                }
                h.potionReady=clock+Gear.PotionCooldown;
                h.hp=Math.Min(h.max,h.hp+item.Healing);
                if(--item.count==0){
                    h.bag.Remove(item);
                    if(item.place<=-3){
                        var refill=h.bag.Find(g=>g.place>=0&&g.CanStack(item));
                        if(refill!=null)refill.place=item.place;
                    }
                }
                return;
            }
        }
        if(h.room<0){
            if(item.place>=0&&c.name=="sell"&&!item.starter){h.gold+=item.price/2*item.count;h.bag.Remove(item);return;}
            if(item.slot!=9&&item.place!=-2&&c.name=="forge"&&h.ore>=8&&h.forges<3&&h.combat<=0){
                h.ore-=8;h.forges++;item.bonus=Gear.RarityPower[item.rarity]+rng.Next(1,5);h.Recalculate();h.Say("Перековано · базовая сила "+item.BasePower);return;
            }
        }
        if(c.name=="equip")h.Say(Equip(h,item,c.slot));
        if(c.name=="removeAt"&&item.place==-1){
            if(Fits(h,item,c.slot)){item.place=c.slot;h.Recalculate();}
            else h.Say("Здесь предмет не помещается");
            return;
        }
        if(c.name=="remove"&&item.place==-1){
            if(!Pack(h,item))h.Say("Рюкзак заполнен");
            h.Recalculate();
        }
    }
}
