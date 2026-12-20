using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

// Numeric IDs are shared with the web client. A zero item means an empty slot.
enum Item { Empty, Health, Speed, Bait, Scroll }
enum Mark { Fragile, Weak, Slow, Bleed, Exhausted, Darkness }

class Drop:Body { public Item item; }
class Lure:Body { public Fighter owner; public double time; }

partial class Fighter {
    public readonly List<Mark> marks=new List<Mark>();
    public readonly Item[] slots=new Item[2];
    public readonly int[] charges=new int[2];
    public int inventoryVersion,itemsUsed,cleansed;
    public double itemWait,haste;

    public double MaxHealth(int healthRank){
        int health=Balance.HP[hero]+healthRank*Balance.HealthRank;
        double factor=marks.Contains(Mark.Fragile)?1-Balance.Fragility:1;
        if(pact==Pact.Berserker)factor*=1-Balance.PactHealth;
        return Math.Round(health*factor,MidpointRounding.AwayFromZero);
    }
    public void RefreshMax(){
        max=MaxHealth(rank[4]);
        hp=Math.Min(hp,max);
    }
    public void Heal(double amount){
        hp=Math.Min(max,hp+amount*(marks.Contains(Mark.Bleed)?1-Balance.HealingLoss:1));
    }
    public void ResetInventory(bool arena){
        for(int i=0;i<slots.Length;i++){
            if(arena&&slots[i]==Item.Speed)continue;
            slots[i]=Item.Empty;charges[i]=0;
        }
        if(!arena){marks.Clear();itemsUsed=cleansed=0;}
        itemWait=haste=0;
        inventoryVersion++;
    }
    public int SlotFor(Item item){
        for(int j=0;j<slots.Length;j++)if(slots[j]==item&&charges[j]<Balance.MaxCharges)return j;
        int i=Array.IndexOf(slots,item);
        return i>=0?i:Array.IndexOf(slots,Item.Empty);
    }
    public bool CanCarry(Item item){
        int i=SlotFor(item);
        return i>=0&&charges[i]<Balance.MaxCharges;
    }
}

partial class Game {
    readonly List<Drop> drops=new List<Drop>();
    readonly List<Lure> lures=new List<Lure>();

    void DeathMark(Fighter f){
        // A pre-death command must not consume a saved charge after respawning.
        f.inventoryVersion++;
        if(!curses)return;
        double before=f.CastCooldown;
        var choices=((Mark[])Enum.GetValues(typeof(Mark))).Where(k=>!f.marks.Contains(k)).ToArray();
        if(f.marks.Count>=Balance.MarkLimit)f.marks.RemoveAt(0);
        f.marks.Add(choices[rng.Next(choices.Length)]);
        f.RefreshMax();
        f.cooldown*=f.CastCooldown/before;
    }
    void DropItem(Mob m){
        if(phase!=2||!supplies)return;
        bool elite=m.Role==MonsterRole.Elite;
        if(m.type!=8&&(!elite||rng.NextDouble()>=Balance.ItemChance))return;
        if(drops.Count>=Balance.DropLimit)drops.RemoveAt(0);
        var d=new Drop{id=++serial,x=m.x,y=m.y,item=(Item)rng.Next((int)Item.Health,(int)Item.Scroll+(curses?1:0))};
        Dry(d,4);drops.Add(d);
    }
    static void Collect(Fighter f,int slot,Drop d){
        if(f.slots[slot]!=d.item)f.charges[slot]=0;
        f.slots[slot]=d.item;
        f.charges[slot]++;
        f.inventoryVersion++;
    }
    void CollectDrops(){
        for(int i=drops.Count-1;i>=0;i--){
            Drop d=drops[i];
            Fighter nearest=null;
            double range=Balance.PickupRange;
            foreach(var p in party){
                if(p.away||p.hp<=0||!p.CanCarry(d.item))continue;
                double dist=p.Dist(d);
                if(dist<range&&Sight(p,d)){nearest=p;range=dist;}
            }
            if(nearest==null)continue;
            Collect(nearest,nearest.SlotFor(d.item),d);
            drops.RemoveAt(i);
        }
    }
    void ItemCommand(Fighter f,Command cmd){
        int slot=cmd.slot-1;
        if(slot<0||slot>=f.slots.Length||cmd.version!=f.inventoryVersion)return;
        if(cmd.op=="use"){UseItem(f,slot);return;}
        if(phase!=2||f.slots.Contains(Item.Empty))return;
        Drop d=drops.Find(x=>x.id==cmd.drop);
        if(d==null||f.Dist(d)>Balance.SwapRange||!Sight(f,d)||f.slots.Contains(d.item))return;
        Collect(f,slot,d);
        drops.Remove(d);
    }
    void UseItem(Fighter f,int slot){
        if(f.hp<=0||f.away||f.frozen>0||f.itemWait>0||f.charges[slot]<=0)return;
        Item item=f.slots[slot];
        if(phase!=2&&!(phase==4&&item==Item.Speed))return;
        switch(item){
            case Item.Health:
                if(f.hp>=f.max)return;
                f.Heal(Balance.PotionHP);
                break;
            case Item.Speed:
                if(f.haste>0)return;
                f.haste=Balance.HasteTime;
                break;
            case Item.Bait:
                lures.RemoveAll(l=>l.owner==f);
                lures.Add(new Lure{owner=f,x=f.x,y=f.y,time=Balance.LureTime});
                break;
            case Item.Scroll:
                if(f.marks.Count==0)return;
                double before=f.CastCooldown;
                f.marks.RemoveAt(0);
                f.cleansed++;
                f.RefreshMax();
                f.cooldown*=f.CastCooldown/before;
                break;
            default:return;
        }
        if(--f.charges[slot]==0)f.slots[slot]=Item.Empty;
        f.itemWait=Balance.ItemCooldown;
        f.itemsUsed++;
        f.inventoryVersion++;
    }
    Lure Attraction(Mob m){
        if(m.Heavy)return null;
        Lure nearest=null;
        double range=Balance.LureRange;
        foreach(var l in lures){
            double dist=m.Dist(l);
            if(dist<range){nearest=l;range=dist;}
        }
        return nearest;
    }
    bool WantsDrop(Fighter f,Drop d){
        if(f.CanCarry(d.item))return true;
        return d.item==Item.Scroll&&f.marks.Count>0&&!f.slots.Contains(Item.Scroll);
    }
    void BotItems(Fighter f,double range){
        if(f.itemWait>0)return;
        if(phase==2&&f.marks.Count>0&&f.SlotFor(Item.Scroll)<0){
            var scroll=drops.Find(d=>d.item==Item.Scroll&&f.Dist(d)<=Balance.SwapRange);
            if(scroll!=null){
                int slot=f.slots[0]==Item.Speed||f.slots[1]==Item.Bait?2:1;
                ItemCommand(f,new Command{op="swap",version=f.inventoryVersion,slot=slot,drop=scroll.id});
            }
        }
        for(int i=0;i<f.slots.Length;i++){
            Item item=f.slots[i];
            if(item==Item.Scroll||item==Item.Health&&f.max-f.hp>=Balance.PotionHP||
               item==Item.Bait&&range<140||item==Item.Speed&&(phase==4||range<100||range>300))
                UseItem(f,i);
            if(f.itemWait>0)break;
        }
    }
    void ItemState(StringBuilder sb){
        sb.Append(",\"drops\":[");
        foreach(var d in drops)sb.Append('[').Append(d.id).Append(',').Append((int)d.x)
            .Append(',').Append((int)d.y).Append(',').Append((int)d.item).Append("],");
        Trim(sb);sb.Append("],\"lures\":[");
        foreach(var l in lures)sb.Append('[').Append(l.owner.id).Append(',').Append((int)l.x)
            .Append(',').Append((int)l.y).Append(',').Append((int)(l.time*1000)).Append("],");
        Trim(sb);sb.Append("],\"swapRange\":").Append(Balance.SwapRange)
            .Append(",\"lureRange\":").Append(Balance.LureRange);
    }
}
