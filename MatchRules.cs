using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

enum Mode { Classic, Survival, Teams, Hunters, Duel, Chaos, Traitor, Dominion }
enum Field { Circle, Coliseum, Ruins, Forge, Cemetery, Rift, Random }

partial class Fighter {
    public int team,chosenHero,roleShield;
}

partial class Game {
    Mode mode;
    Field field,selectedField;
    int density=1,mapSize,frequency=1;
    bool lateDeathCap;
    bool curses=true,supplies=true,bossEnabled=true,moonEnabled=true;
    int wave,bosses,winningTeam;
    double nextWave,bossAt,sabotage;
    bool success;
    Fighter traitor;
    bool Cooperative{get{return mode==Mode.Survival||mode==Mode.Hunters;}}
    bool Sides{get{return mode==Mode.Teams||mode==Mode.Traitor;}}
    bool HasBoss{get{return mode!=Mode.Hunters&&bossEnabled&&moonEnabled&&duration>=Balance.BossMinimum;}}
    double Density{get{return density==0?.7:density==2?1.4:1;}}
    int HuntEdge(){
        int n=party.Count;
        if(mapSize==0)return n<=2?1440:n<=4?1760:2000;
        return mapSize==1?1440:mapSize==2?1760:2000;
    }
    void Option(string key,int value){
        if(value<0)return;
        switch(key){
            case "crypt":crypt=value!=0;break;
            case "armory":armory=value!=0;break;
            case "workshop":workshop=value!=0;break;
            case "paths":paths=value!=0;break;
            case "mode":if(value<=7)mode=(Mode)value;break;
            case "field":if(value<=6)selectedField=(Field)value;break;
            case "density":if(value<=2)density=value;break;
            case "size":if(value<=3)mapSize=value;break;
            case "frequency":if(value<=2)frequency=value;break;
            case "lateDeathCap":if(value<=1)lateDeathCap=value==1;break;
            case "curses":if(value<=1)curses=value==1;break;
            case "supplies":if(value<=1)supplies=value==1;break;
            case "boss":if(value<=1)bossEnabled=value==1;break;
            case "moon":if(value<=1)moonEnabled=value==1;break;
        }
    }
    string InvalidStart(){
        if(mode==Mode.Teams&&(party.Count<4||party.Count%2!=0))return "Для команд нужно 4, 6 или 8 игроков";
        if(mode==Mode.Traitor&&party.Count<3)return "Для тайной роли нужно от 3 игроков";
        if(mode==Mode.Hunters&&duration<Balance.BossMinimum)return "Для серии боссов выберите от 5 минут";
        return "";
    }
    void ResetRules(){
        foreach(var f in party){f.hero=f.chosenHero;f.team=f.roleShield=0;}
        wave=bosses=winningTeam=0;nextWave=bossAt=sabotage=0;
        success=false;traitor=null;field=Field.Circle;
        ResetField();
    }
    void BeginMatch(){
        ResetOutcome();
        field=selectedField==Field.Random?(Field)rng.Next(6):selectedField;
        if(party.Count==1)party.Add(new Fighter(){id=++serial,name="Морок",hero=(party[0].hero+rng.Next(1,6))%6,bot=true});
        round++;phase=1;time=test?.3:3;
        // The public map seed must not disclose a private role.
        if(mode==Mode.Traitor)traitor=party[new Random(Guid.NewGuid().GetHashCode()).Next(party.Count)];
        for(int i=0;i<party.Count;i++){
            Fighter f=party[i];
            f.team=mode==Mode.Teams?1+i%2:mode==Mode.Traitor?(f==traitor?2:1):0;
            if(mode==Mode.Chaos)f.hero=rng.Next(6);
            f.Reset();
            if(mode==Mode.Chaos){
                f.level=4;Cards(f);
                while(f.cards.Length>0)Pick(f,f.cards[rng.Next(f.cards.Length)]);
            }
        }
        if(mode==Mode.Dominion){
            realm=new Dominion(party,seed,Server.DeveloperMode);
            phase=2;time=0;elapsed=0;
            return;
        }
        if(mode==Mode.Duel){BeginArena();return;}
        StartMap();Position(155);
    }
    void BeginArena(){
        CloseRooms();
        foreach(var p in party)if(!p.away&&p.hp<=0)p.Revive();
        ClearMap();
        phase=3;time=test?.5:Balance.Preparation;zone=Arena;elapsed=0;Position(395);
        foreach(var p in party){p.pendingBeforeArena=p.Pending;p.ResetArenaStats();p.ResetInventory(true);p.arenaHP=p.hp;}
        mobs.Clear();gems.Clear();shots.Clear();children.Clear();effects.Clear();arcs.Clear();drops.Clear();lures.Clear();
        if(traitor!=null){
            int opponents=party.Count(p=>!p.away&&p!=traitor);
            traitor.roleShield=Balance.TraitorShield*Math.Max(0,opponents-1)+Balance.ExtraShield*Math.Max(0,opponents-3);
            traitor.shield+=traitor.roleShield;
        }
        SetupField();
    }
    bool Ally(Fighter f,Body target){
        var other=target as Fighter;
        return f!=null&&other!=null&&(f==other||f.team!=0&&f.team==other.team);
    }
    bool ArenaDecided(){
        var alive=party.Where(f=>!f.away&&f.hp>0);
        return Sides?alive.Select(f=>f.team).Distinct().Count()<=1:alive.Count()<=1;
    }
    // One dodgeable shot per other opponent. It cannot proc effects or stack on one target.
    void TraitorVolley(Fighter f,Body primary,double speed,double power){
        foreach(var p in party){
            if(p==f||p==primary||!Visible(p)||f.Dist(p)>1180||!Sight(f,p))continue;
            double lead=Math.Min(.41,f.Dist(p)/speed)*.85;
            double a=Math.Atan2(p.y-f.y+p.vy*lead,p.x-f.x+p.vx*lead);
            shots.Add(new Bolt{owner=f,exclusiveTarget=p,secondary=true,id=++serial,x=f.x,y=f.y,
                vx=Math.Cos(a)*speed,vy=Math.Sin(a)*speed,life=3.2,power=power*Balance.TraitorVolley});
        }
    }
    void Sabotage(Fighter f){
        if(phase!=2||f!=traitor||sabotage>0||Progress<.2||f.frozen>0)return;
        var target=party.Where(p=>p!=f&&Visible(p)&&!byCell.ContainsKey(Cell(p))).OrderBy(p=>p.Dist(f)).FirstOrDefault();
        if(target==null||hazards.Count>=Balance.ZoneLimit)return;
        ZoneAt(Cell(target),Reaction.Meteor,115,.55);
        sabotage=Balance.SabotageWait;
    }
    void ModeTick(double dt){
        if(mode==Mode.Traitor)sabotage=Countdown(sabotage,dt);
        if(mode==Mode.Survival&&elapsed>=nextWave&&nextWave<huntLength){
            wave++;nextWave+=Balance.WaveInterval;
            int amount=(int)Math.Ceiling((8+party.Count(f=>!f.away)*(6+Math.Min(wave,12)))*Density);
            for(int i=0;i<amount&&mobs.Count<MonsterLimit;i++)Spawn();
        }
        if(Cooperative&&!party.Any(f=>!f.away&&f.hp>0)){Finish();return;}
        if(mode==Mode.Hunters){
            if(herald==null&&elapsed>=bossAt){
                SummonHerald();
            }else if(herald!=null&&bossKilled){
                bosses++;
                if(bosses>=Balance.BossCount){success=true;Finish();return;}
                bossAt=elapsed+Balance.BossPause;herald=null;
            }
        }
    }
    void RulesState(StringBuilder sb){
        sb.Append(",\"settings\":{\"mode\":").Append((int)mode).Append(",\"field\":").Append((int)selectedField)
          .Append(",\"density\":").Append(density).Append(",\"size\":").Append(mapSize)
          .Append(",\"crypt\":").Append(crypt?1:0)
          .Append(",\"armory\":").Append(armory?1:0).Append(",\"workshop\":").Append(workshop?1:0)
          .Append(",\"paths\":").Append(paths?1:0)
          .Append(",\"lateDeathCap\":").Append(lateDeathCap?1:0)
          .Append(",\"frequency\":").Append(frequency).Append(",\"curses\":").Append(curses?1:0)
          .Append(",\"supplies\":").Append(supplies?1:0).Append(",\"moon\":").Append(moonEnabled?1:0)
          .Append(",\"boss\":").Append(bossEnabled?1:0).Append("},\"field\":").Append((int)field)
          .Append(",\"wave\":").Append(wave).Append(",\"bosses\":").Append(bosses)
          .Append(",\"bossIn\":").Append(herald==null?Math.Max(0,(int)Math.Ceiling(bossAt-elapsed)):0)
          .Append(",\"teamWin\":").Append(winningTeam).Append(",\"success\":").Append(success?1:0);
        sb.Append(",\"inHunt\":").Append(land==null?0:1);
        FieldState(sb);
    }
    string PrivateRole(Fighter f){
        if(f==null||traitor!=f||phase>2)return "";
        return ",\"traitor\":1,\"sabotage\":"+Math.Ceiling(Math.Max(sabotage,huntLength*.2-elapsed));
    }
}
