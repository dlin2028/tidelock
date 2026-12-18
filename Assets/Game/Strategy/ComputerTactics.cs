using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public partial class World
    {
        readonly struct TacticalContact
        {
            public readonly Unit Unit;
            public readonly Targets Category, Hits;
            public readonly float Hull, Value, Range;
            public readonly Visibility Seen;

            public TacticalContact(Unit unit,Visibility sight)
            {
                Unit=unit;
                Seen=sight;
                Category=CombatCategory(unit);
                bool visual=sight==Visibility.Visible;
                Hull=visual ? unit.HP+unit.Shield : unit.Def.HP+unit.Def.Shield;
                Hits=Targets.None;
                Range=0;
                if (!visual || unit.Ready)
                    foreach (var gun in unit.Def.Guns)
                    {
                        if (CombatManual(gun) || CombatIntercepts(gun) || !CombatCanUseGun(unit,gun)) continue;
                        Hits|=gun.Hits;
                        Range=Mathf.Max(Range,visual ? CombatRange(unit,gun) : gun.Range);
                    }
                float health=visual ? unit.HP/unit.MaxHP : 1;
                Value=unit.Role switch
                {
                    Role.Commander => health<.55f ? 125 : 53,
                    Role.Artillery or Role.Bomber or Role.Gunship or Role.TorpedoBomber => 50,
                    Role.Turret or Role.Shield or Role.AA => 40,
                    Role.Engineer or Role.Extractor or Role.Fabricator => 33,
                    Role.Factory or Role.Generator or Role.Hydro => 24,
                    Role.Wall => 1,
                    _ => Hits!=Targets.None ? 38 : 10
                };
                Value+=unit.Def.Tier*5+18*(1-health);
            }
        }

        sealed class BattleSector
        {
            public readonly List<TacticalContact> Contacts=new List<TacticalContact>();
            public Unit Escort, Danger;
            public int Strength, Opposition;
        }

        sealed class BattlePlan
        {
            public readonly Dictionary<int,BattleSector> Sectors=new Dictionary<int,BattleSector>();
            public readonly Dictionary<int,float> Committed=new Dictionary<int,float>();
            readonly List<BattleSector> pool=new List<BattleSector>();
            public Unit Air, Ship, Objective, Raid;
            public Vector2 Destination;

            public BattleSector Sector(int index)
            {
                if (Sectors.TryGetValue(index,out var cell)) return cell;
                if (pool.Count==Sectors.Count) pool.Add(new BattleSector());
                cell=pool[Sectors.Count];
                cell.Contacts.Clear();
                cell.Escort=cell.Danger=null;
                cell.Strength=cell.Opposition=0;
                Sectors.Add(index,cell);
                return cell;
            }
        }

        void StrategyAssess(Player player,StrategyBrain brain,Vector2 home,Vector2 enemy)
        {
            var battle=brain.Battle;
            battle.Sectors.Clear();
            battle.Committed.Clear();
            battle.Air=battle.Ship=battle.Objective=battle.Raid=null;
            battle.Destination=enemy;
            foreach (var u in brain.Army)
            {
                if (u.Layer==Layer.Air || u.Def.Guns.Length==0 || u.Launch!=null) continue;
                var cell=battle.Sector(Bin(u.Pos.y)*across+Bin(u.Pos.x));
                if (u.Role!=Role.AA) cell.Strength+=u.Def.Tier*u.Def.Tier;
                if ((u.Role is Role.Tank or Role.Heavy or Role.Walker or Role.Behemoth) &&
                    (cell.Escort==null || u.Def.Tier>cell.Escort.Def.Tier)) cell.Escort=u;
            }
            float air=0, sea=0, objective=0, danger=0;
            foreach (var contact in brain.Contacts)
            {
                var info=new TacticalContact(contact,Seen(player.Id,contact));
                var cell=battle.Sector(Bin(contact.Pos.y)*across+Bin(contact.Pos.x));
                cell.Contacts.Add(info);
                float d=(contact.Pos-home).sqrMagnitude;
                if ((info.Hits&Targets.Surface)!=0)
                {
                    cell.Opposition+=contact.Def.Tier*contact.Def.Tier;
                    if (cell.Danger==null || contact.Def.Tier>cell.Danger.Def.Tier) cell.Danger=contact;
                    float radius=Mathf.Max(60+StrategyLevel*8,info.Range+15);
                    float threat=info.Value/(1+d*.0007f);
                    if (d<radius*radius && threat>danger)
                    {
                        danger=threat;
                        brain.Threat=contact;
                    }
                }
                float score=info.Value/(1+d*.00016f);
                if (info.Category==Targets.Air)
                {
                    if (score>air) { air=score; battle.Air=contact; }
                }
                else if ((info.Category&(Targets.Sea|Targets.Sub))!=0)
                {
                    if (score>sea) { sea=score; battle.Ship=contact; }
                }
                else
                {
                    if (contact.Role is Role.Extractor or Role.Fabricator or Role.Factory or Role.Generator) score*=2;
                    if (score>objective) { objective=score; battle.Objective=contact; }
                }
            }
            if (battle.Objective!=null) battle.Destination=battle.Objective.Pos;
            else
            {
                // Use a remembered position as an advance goal, never as a live attack target.
                float best=float.PositiveInfinity;
                foreach (var memory in Contacts(player.Id))
                {
                    if (memory.Def==null || !memory.Def.Building || Allies(memory.Owner,player.Id)) continue;
                    float d=(memory.Pos-home).sqrMagnitude;
                    if (d<best) { best=d; battle.Destination=memory.Pos; }
                }
            }
            foreach (var site in brain.Economy.Buildings)
                if (site.LastHit>Tick-50 && StrategyDanger(brain,site.Pos) is Unit raider)
                {
                    battle.Raid=raider;
                    break;
                }
        }

        Unit StrategyDanger(StrategyBrain brain,Vector2 point)
        {
            Unit nearest=null;
            float best=42*42;
            int right=Bin(point.x+42), top=Bin(point.y+42);
            for (int y=Bin(point.y-42);y<=top;y++)
                for (int x=Bin(point.x-42);x<=right;x++)
                {
                    if (!brain.Battle.Sectors.TryGetValue(y*across+x,out var cell) || cell.Danger==null) continue;
                    float d=(cell.Danger.Pos-point).sqrMagnitude;
                    if (d<best) { best=d; nearest=cell.Danger; }
                }
            return nearest;
        }

        bool StrategyUnsafe(StrategyBrain brain,Vector2 point) => StrategyDanger(brain,point)!=null;

        void StrategyTactics(Player player,StrategyBrain brain,Vector2 home,Vector2 enemy)
        {
            var battle=brain.Battle;
            float aggression=Mathf.Clamp(brain.Tuning?.Aggression ?? 1,.2f,3);
            int opening=brain.Tuning?.AssaultAt ?? 0;
            if (opening<=0) opening=(int)((27-StrategyLevel*5)/aggression);
            bool raid=StrategyRaiderSeat(player.Id);
            int needed=Mathf.Max(3,(int)((7-StrategyLevel)/aggression));
            Vector2 forward=(enemy-home).normalized;
            Vector2 flank=Map.Clamp(enemy+new Vector2(-forward.y,forward.x)*Mathf.Min(42,Size*.07f));
            foreach (var unit in brain.Army)
            {
                if (unit.Paused || unit.Off || unit.Launch!=null || unit.Role==Role.Transport) continue;
                bool air=unit.Layer==Layer.Air, sea=StrategySea(unit.Layer);
                bool attack=raid || Tick>=opening*10 && (air ? brain.Air>=Mathf.Max(2,needed/2) || Tick>650 :
                    sea || brain.Ground>=needed || Tick>1100);
                var current=unit.First;
                int age=current==null ? int.MaxValue : Tick-current.Started;
                if (air && !raid && brain.Count(Role.Staging)>0 &&
                    (unit.HP<unit.MaxHP*.62f || unit.Def.Fuel>0 && unit.Fuel<unit.Def.Fuel*.24f))
                {
                    if (current!=null) StrategySend(unit,ActionKind.Stop);
                    continue;
                }
                if (Doctrines && StrategySupport(unit,brain,home)) continue;
                if (unit.Role is Role.Scout or Role.Radar)
                {
                    if (age<85) continue;
                    Vector2 scout=StrategyScoutPoint(player.Id,home,flank,air,unit.Id);
                    if (air || StrategyOpenGoal(unit,scout,25,out scout)) StrategySend(unit,ActionKind.Move,scout);
                    continue;
                }
                if (current?.Kind==ActionKind.Move && age<21) continue;
                if (raid && current?.Kind==ActionKind.Advance && age<180) continue;
                if (brain.Contacts.Count>0 && StrategyEngage(unit,brain,home,raid)) continue;

                Unit danger=brain.Threat ?? battle.Raid;
                if (danger!=null && (air || (unit.Pos-danger.Pos).sqrMagnitude<105*105) &&
                    StrategyAttack(unit,danger)) continue;
                if (unit.Role is Role.Shield or Role.AA && StrategyEscort(unit,battle)) continue;
                if (current?.Kind==ActionKind.Advance && age<75) continue;
                if (unit.Role==Role.Fighter || unit.Role==Role.TorpedoBomber || sea)
                {
                    Unit intercept=unit.Role==Role.Fighter ? battle.Air : battle.Ship;
                    if (intercept!=null && (attack || unit.Role==Role.Fighter) && StrategyAttack(unit,intercept)) continue;
                    if (age<100) continue;
                    if (air)
                        StrategySend(unit,ActionKind.Patrol,Map.Clamp(!attack ? home+StrategyPolar(unit.Id*137.508f,32) :
                            unit.Role==Role.TorpedoBomber && brain.Coastal ? brain.Coast : Vector2.Lerp(battle.Destination,home,.24f)));
                    else if (attack && brain.Coastal) StrategySend(unit,ActionKind.Advance,brain.Coast);
                    continue;
                }
                if (!attack || current?.Kind==ActionKind.Attack && age<24) continue;
                if (air && battle.Objective!=null && StrategyAttack(unit,battle.Objective)) continue;
                Vector2 goal=unit.Id%5==0 && battle.Objective==null ? flank : battle.Destination;
                // Keep separate columns committed to the two river crossings
                // until they reach the far bank. Local threats still take priority.
                if (!air && Map.Bridgeheads.Count == 4 && brain.Ground >= 6 && brain.Threat == null &&
                    (home.x - home.y) * (enemy.x - enemy.y) < 0)
                {
                    bool west = home.x < home.y;
                    int approach = (unit.Id & 1) * 2 + (west ? 0 : 1);
                    Vector2 bridgehead = Map.Bridgeheads[approach];
                    float progress = (unit.Pos.x - unit.Pos.y) * (west ? 1 : -1);
                    if (progress < Size * .16f) goal = bridgehead;
                }
                if (unit.Role==Role.Artillery) goal-=forward*19;
                goal=Map.Clamp(goal+StrategyPolar(unit.Id*137.508f,5+unit.Id%13));
                if (air || StrategyOpenGoal(unit,goal,24,out goal)) StrategySend(unit,ActionKind.Advance,goal);
            }
        }

        bool StrategyEscort(Unit unit,BattlePlan battle)
        {
            Unit best=null;
            float distance=55*55;
            int right=Bin(unit.Pos.x+55), top=Bin(unit.Pos.y+55);
            for (int y=Bin(unit.Pos.y-55);y<=top;y++)
                for (int x=Bin(unit.Pos.x-55);x<=right;x++)
                {
                    if (!battle.Sectors.TryGetValue(y*across+x,out var cell) || cell.Escort==null) continue;
                    float d=(cell.Escort.Pos-unit.Pos).sqrMagnitude;
                    if (d<distance) { best=cell.Escort; distance=d; }
                }
            if (best==null) return false;
            if (unit.First?.Kind!=ActionKind.Guard || unit.First.Target!=best.Id)
                StrategySend(unit,ActionKind.Guard,best.Pos,best.Id);
            return true;
        }

        bool StrategyAttack(Unit unit,Unit target)
        {
            if (target==null) return false;
            if (unit.First?.Kind==ActionKind.Attack && unit.First.Target==target.Id) return true;
            foreach (var gun in unit.Def.Guns)
            {
                if ((CombatCategory(target)&gun.Hits)==0 || CombatManual(gun) || CombatIntercepts(gun) ||
                    !CombatCanUseGun(unit,gun)) continue;
                if (StrategySea(unit.Layer) && !StrategySea(target.Layer) &&
                    (unit.Pos-target.Pos).sqrMagnitude>gun.Range*gun.Range) continue;
                if (unit.Layer==Layer.Land && StrategySea(target.Layer) &&
                    (unit.Pos-target.Pos).sqrMagnitude>gun.Range*gun.Range) continue;
                StrategySend(unit,ActionKind.Attack,target.Pos,target.Id);
                return true;
            }
            return false;
        }

        bool StrategyEngage(Unit unit,StrategyBrain brain,Vector2 home,bool raid)
        {
            var battle=brain.Battle;
            bool air=unit.Layer==Layer.Air;
            Targets domain=CombatCategory(unit);
            float search=Mathf.Clamp(StrategyRange(unit)+(air ? 35 : 14),38,105);
            int right=Bin(unit.Pos.x+search), top=Bin(unit.Pos.y+search);
            int friends=0,enemies=0;
            Unit target=null,threat=null;
            Gun weapon=null;
            float best=float.NegativeInfinity, closest=search, reach=0;
            for (int y=Bin(unit.Pos.y-search);y<=top;y++)
                for (int x=Bin(unit.Pos.x-search);x<=right;x++)
                {
                    if (!battle.Sectors.TryGetValue(y*across+x,out var cell)) continue;
                    if (Mathf.Abs(x-Bin(unit.Pos.x))<=1 && Mathf.Abs(y-Bin(unit.Pos.y))<=1)
                    {
                        friends+=cell.Strength;
                        enemies+=cell.Opposition;
                    }
                    // Squads sample the same window in a crowded cell. Rotate through
                    // dense formations without doing an army-by-army target scan.
                    int count=cell.Contacts.Count;
                    int start=count>8 ? (unit.Id/8*7+Tick/20)%count : 0;
                    for (int i=0;i<Mathf.Min(count,8);i++)
                    {
                        var info=cell.Contacts[(start+i)%count];
                        var other=info.Unit;
                        float distance=Vector2.Distance(unit.Pos,other.Pos);
                        if (distance>search) continue;
                        bool dangerous=(domain&info.Hits)!=0 && distance<info.Range+6;
                        if (dangerous && distance<closest) { closest=distance; threat=other; reach=info.Range; }
                        foreach (var gun in unit.Def.Guns)
                        {
                            if ((gun.Hits&info.Category)==0 || CombatManual(gun) || CombatIntercepts(gun) ||
                                !CombatCanUseGun(unit,gun) || !CombatHasContact(gun,info.Seen)) continue;
                            float range=CombatRange(unit,gun);
                            bool chase=unit.Role!=Role.AA && StrategySea(unit.Layer)==StrategySea(other.Layer);
                            if (distance>range+(air ? 35 : chase ? 12 : 0)) continue;
                            float score=info.Value-distance*.43f+(dangerous ? 16 : 0);
                            if (distance>=gun.Min && distance<=range) score+=32;
                            if (unit.First?.Target==other.Id) score+=9;
                            if (other==brain.Threat) score+=12;
                            battle.Committed.TryGetValue(other.Id,out float committed);
                            if (committed>=info.Hull*1.08f) score-=100;
                            else if (info.Hull-committed<=gun.Damage*gun.Salvo) score+=35;
                            else if (committed>0) score+=12;
                            if (score<=best) continue;
                            target=other;
                            weapon=gun;
                            best=score;
                        }
                    }
                }

            if (!air && threat!=null && !raid)
            {
                bool damaged=unit.LastHit>Tick-55 && unit.HP<unit.MaxHP*.34f;
                bool overwhelmed=enemies>friends*2+2 && unit.LastHit>Tick-28 && (unit.Pos-home).sqrMagnitude>48*48;
                bool kite=weapon!=null && (closest<weapon.Min+4 || weapon.Range>reach+5 &&
                    closest<Mathf.Min(weapon.Range*.8f,reach+2) && (!weapon.Stationary || unit.Mounts[0].Cooldown>1.5f));
                if ((damaged || overwhelmed || kite || unit.Role==Role.Shield && unit.Shield<=0) &&
                    StrategyWithdraw(unit,brain,home,threat,damaged || overwhelmed ? 18 : 8)) return true;
            }
            if (target==null || !StrategyAttack(unit,target)) return false;
            battle.Committed.TryGetValue(target.Id,out float assigned);
            battle.Committed[target.Id]=assigned+weapon.Damage*weapon.Salvo;
            return true;
        }

        bool StrategyWithdraw(Unit unit,StrategyBrain brain,Vector2 home,Unit threat,float distance)
        {
            threat??=StrategyDanger(brain,unit.Pos);
            Vector2 back=(home-unit.Pos).normalized;
            Vector2 away=threat==null ? back : (unit.Pos-threat.Pos).normalized;
            if (away==Vector2.zero) away=-MotionDirection(unit.Facing);
            float angle=MotionHeading(away);
            float best=0;
            Vector2 goal=default;
            for (int i=0;i<7;i++)
            {
                Vector2 offset=StrategyPolar(angle+((i+1)/2)*(i%2==0 ? -26 : 26),distance);
                Vector2 point=Map.Clamp(unit.Pos+offset);
                if (!Map.Pass(point,unit.Layer,unit.Def.Radius) ||
                    !Map.Pass(Vector2.Lerp(unit.Pos,point,.5f),unit.Layer,unit.Def.Radius)) continue;
                float score=Vector2.Dot(point-unit.Pos,away+back*.45f);
                if (score>best) { best=score; goal=point; }
            }
            if (best<2) return false;
            StrategySend(unit,ActionKind.Move,goal);
            return true;
        }
    }
}
