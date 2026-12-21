using System;
using System.Collections.Generic;
using System.Linq;

class Gear {
    // -1 worn, -2 in the vault, -3/-4 belt, non-negative = top-left cell of the backpack.
    public int id,slot,level,hero,place,bonus,price;
    public int rarity,vaultCell=-1;
    public bool rare{get{return rarity>=2;}}
    public bool heavy,lunar,starter;
    public int Width{get{return heavy||slot==3?2:1;}}
    public int Height{get{return heavy?3:slot<6?2:1;}}
    public int Power{get{return level+bonus;}}
}
class Treasure:Body {
    public double until;
    public int room,gold,ore,xp;
    public Gear item;
}
partial class Hunter {
    public List<Gear> bag=new List<Gear>(),shop=new List<Gear>();
    public int gold,ore,coins,storedOre,bank,enchanted=-1,forges;
    public double refresh;
    public Gear Worn(int slot){return bag.Find(i=>i.place==-1&&i.slot==slot);}
    public int Power(int slot){var i=Worn(slot);return i==null?0:i.Power;}
    public bool Heavy{get{var i=Worn(0);return i!=null&&i.heavy;}}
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
    public double Cooldown{get{return 12-Math.Min(4,Power(8)*.25+ranks[active]*.11);}}
    public double Attack{get{return (Balance.Damage[Hero]+Power(0)*2+Power(4)+Power(7)+NodesAt(2))*(Heavy?1.25:1);}}
    public double Interval{get{return Balance.Interval[Hero]*(Heavy?1.18:1);}}
    public double Speed{get{return Balance.Speed[Hero]+Power(5)*4+NodesAt(4)*3;}}
    public double Reduction{get{return Math.Min(.48,.015*(Power(1)+Power(2)+Power(3)+Power(4)+Power(5)));}}
    public double Strength{get{return (1+ranks[active]*.03)*(active==enchanted?1.2:1);}}
    public void Recalculate(){
        max=Balance.HP[Hero]+Power(3)*9+Power(2)*4+Power(6)*6+NodesAt(3)*4;
        hp=Math.Min(hp,max);
    }
}
partial class Dominion {
    readonly List<Treasure> drops=new List<Treasure>();
    static object ItemView(Gear g){
        if(g==null)return null;
        return new {g.id,g.slot,g.place,g.vaultCell,g.hero,g.level,g.heavy,g.rare,g.rarity,g.bonus,g.price,g.lunar,g.starter,w=g.Width,h=g.Height};
    }
    Gear Create(int hero,int slot,int level,bool rare=false,bool heavy=false){
        return new Gear{id=++serial,hero=slot>=6?-1:hero,level=level,slot=slot,rarity=rare?2:0,
            heavy=slot==0&&heavy,bonus=rare?2:0,price=slot==9?6:9+level*5+(rare?10:0)};
    }
    void Outfit(Hunter h){
        for(int i=0;i<6;i++){
            if(i==1&&h.Hero!=2&&h.Hero!=3)continue;
            var g=Create(h.Hero,i,1);
            g.place=-1;g.starter=true;h.bag.Add(g);
        }
        h.Recalculate();Refresh(h);
    }
    void Refresh(Hunter h){
        h.shop.Clear();
        int level=Math.Min(10,h.level);
        h.shop.Add(Create(h.Hero,9,1));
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
    static string Equip(Hunter h,Gear gear){
        bool vault=gear.place==-2;
        if(vault&&(!h.vault||!NearVault(h)))return "Откройте сундук";
        if(gear.place==-1||gear.slot==9)return "Сначала возьмите вещь в рюкзак";
        if(gear.hero>=0&&gear.hero!=h.Hero)return "Предмет другого класса";
        if(h.level<gear.level)return "Недостаточный уровень";
        var displaced=h.bag.Where(g=>g.place==-1&&(g.slot==gear.slot||g.heavy&&gear.slot==1||gear.heavy&&g.slot==1)).ToList();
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
    void Reward(Hunter h,Beast m){
        bool farm=m.room>0,guard=m.tower!=null;
        h.gold+=farm?1:guard?5:3;
        h.ore+=farm?0:Region(m)==2?3:1;
        DropExperience(m,m.room,farm?(h.level<3?2:0):guard?5:2+(int)(m.danger*5));
        if(!farm&&rng.NextDouble()<.15)ScatterGear(m,0,Create(0,9,1));
        if(!guard&&rng.NextDouble()>(farm?.11:.32))return;
        int hero=rng.Next(4)==0?rng.Next(6):h.Hero;
        int slot=farm?rng.Next(2,6):rng.Next(10);
        if(!farm&&Region(m)==2&&rng.Next(3)==0)slot=0;
        if(!farm&&Region(m)==1&&rng.Next(3)==0)slot=rng.Next(6,9);
        var gear=Create(hero,slot,farm?1:h.level,false,Region(m)==2||rng.Next(2)==0);
        if(slot!=9){
            double roll=rng.NextDouble()*(guard?.25:farm?1.6:1-.55*m.danger);
            gear.rarity=roll<.012?4:roll<.07?3:roll<.25?2:roll<.55?1:0;
            gear.bonus=RarityPower[gear.rarity];
            gear.price+=5*gear.bonus;
        }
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
        if(c.choice<0||c.choice>10||c.slot<0||c.slot>=RarityPower.Length||
           c.hero<0||c.hero>=6||c.level<1||c.level>100)return;
        bool heavy=c.choice==10;
        bool potion=c.choice==9;
        var item=Create(c.hero,heavy?0:c.choice,potion?1:c.level,false,heavy);
        if(!potion){
            item.rarity=c.slot;
            item.bonus=RarityPower[item.rarity];
            item.price+=5*item.bonus;
        }
        if(!Pack(h,item)){h.Say("В рюкзаке нет места");return;}
        h.bag.Add(item);
        h.Say("Предмет добавлен в рюкзак");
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
    static readonly int[] RarityPower={0,1,2,4,7};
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
            if(d.item!=null){
                if(!Pack(h,d.item)){h.Say("Рюкзак заполнен");return;}
                h.bag.Add(d.item);
            }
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
                if(!Pack(h,sale)){h.Say("Рюкзак заполнен");return;}
                if(sale.lunar)h.coins-=sale.price;else h.gold-=sale.price;
                h.buys.Add("gear"+sale.slot);h.shop.Remove(sale);h.bag.Add(sale);return;
            }
        }
        Gear item=h.bag.Find(g=>g.id==n);
        if(item==null)return;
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
                h.Say(Equip(h,item));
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
                h.hp=Math.Min(h.max,h.hp+35);h.bag.Remove(item);return;
            }
            if(c.name=="drop"&&h.room>=0){h.bag.Remove(item);ScatterGear(h,h.room,item);return;}
        }
        if(h.room<0){
            if(item.place>=0&&c.name=="sell"&&!item.starter){h.gold+=item.price/2;h.bag.Remove(item);return;}
            if(item.slot!=9&&item.place!=-2&&c.name=="forge"&&h.ore>=8&&h.forges<3&&h.combat<=0){
                h.ore-=8;h.forges++;item.bonus=RarityPower[item.rarity]+rng.Next(1,5);h.Recalculate();h.Say("Перековано · бонус +"+item.bonus);return;
            }
        }
        if(c.name=="equip")h.Say(Equip(h,item));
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
