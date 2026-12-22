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
            public Unit Air, Ship, Objective, Raid, Exposed, Shield, Sub, DroneTarget, Spotter;
            public int Forts, Armor, Flak;
            public Vector2 Destination, Observation;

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
            battle.Exposed=battle.Shield=battle.Sub=battle.DroneTarget=battle.Spotter=null;
            battle.Forts=battle.Armor=battle.Flak=0;
            battle.Destination=enemy;
            foreach (var u in brain.Army)
            {
                if (u.Layer==Layer.Air || u.Def.Guns.Length==0 || u.Launch!=null) continue;
                var cell=battle.Sector(Bin(u.Pos.y)*across+Bin(u.Pos.x));
                if (u.Role!=Role.AA) cell.Strength+=u.Def.Tier*u.Def.Tier;
                if ((u.Role is Role.Tank or Role.Heavy or Role.Walker or Role.Behemoth) &&
                    (cell.Escort==null || u.Def.Tier>cell.Escort.Def.Tier)) cell.Escort=u;
            }
            float air=0, sea=0, objective=0, danger=0, exposed=0, drone=0;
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
                    float radius=Mathf.Max(60+brain.Skill.Level*8,info.Range+15);
                    float threat=info.Value/(1+d*.0007f);
                    if (d<radius*radius && threat>danger)
                    {
                        danger=threat;
                        brain.Threat=contact;
                    }
                }
                float score=info.Value/(1+d*.00016f);
                if (AdaptiveStrategy)
                {
                    if ((info.Hits&Targets.Air)!=0) battle.Flak++;
                    if (contact.Def.Building && (info.Hits&Targets.Surface)!=0) battle.Forts++;
                    if (contact.Role is Role.Heavy or Role.Walker or Role.Behemoth) battle.Armor++;
                    if (info.Category==Targets.Sub) battle.Sub??=contact;
                    if ((info.Category&Targets.Surface)!=0)
                    {
                        if (contact.Def.Shield>0 && (info.Seen!=Visibility.Visible || contact.Shield>0))
                            battle.Shield??=contact;
                        if (contact.Role is Role.Engineer or Role.Extractor or Role.Fabricator && score>exposed)
                        {
                            battle.Exposed=contact;
                            exposed=score;
                        }
                        if (info.Seen==Visibility.Visible && (contact.Role==Role.Commander || contact.Def.Mass>=250) &&
                            (info.Hits&Targets.Air)==0 && score>drone)
                        {
                            battle.DroneTarget=contact;
                            drone=score;
                        }
                    }
                }
                if (info.Category==Targets.Air)
                {
                    if (score>air) { air=score; battle.Air=contact; }
                }
                else if ((info.Category&(Targets.Sea|Targets.Sub))!=0)
                {
                    if (score>sea) { sea=score; battle.Ship=contact; }
                }
                else if (brain.Legacy)
                {
                    if (contact.Role is Role.Extractor or Role.Fabricator or Role.Factory or Role.Generator) score*=2;
                    if (score>objective) { objective=score; battle.Objective=contact; }
                }
            }
            if (battle.DroneTarget!=null && battle.Flak>0 && StrategyFlakCover(brain,battle.DroneTarget))
                battle.DroneTarget=null;
            if (AdaptiveStrategy && (brain.Total("2.assault3")>0 || brain.Total("2.arty3")>0)) StrategySpotter(brain);
            if (!brain.Legacy) return;
            if (battle.Objective!=null) battle.Destination=battle.Objective.Pos;
            else
            {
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
            if (AdaptiveStrategy && unit.Def.Reinforcement && !StrategyClearShot(unit,unit.Def.Guns[0],target))
            {
                if (unit.First?.Target==target.Id) StrategySend(unit,ActionKind.Stop);
                return false;
            }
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
            bool siege=AdaptiveStrategy && StrategyLongRange(unit);
            float search=Mathf.Clamp(StrategyRange(unit)+(air ? 35 : 14),38,siege ? Size : 105);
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
                                !CombatCanUseGun(unit,gun) || info.Seen<Visibility.Unknown) continue;
                            float range=AdaptiveStrategy ? IskurRange(unit,gun,other) : CombatRange(unit,gun);
                            bool chase=unit.Role!=Role.AA && StrategySea(unit.Layer)==StrategySea(other.Layer);
                            if (distance>range+(air ? 35 : chase ? 12 : 0)) continue;
                            if (AdaptiveStrategy && unit.Def.Reinforcement && !StrategyClearShot(unit,gun,other)) continue;
                            float score=info.Value-distance*(siege ? .1f : .43f)+(dangerous ? 16 : 0);
                            if (siege)
                            {
                                if (distance<gun.Min) score-=100;
                                if (other.Def.Building && other.Role!=Role.Wall) score+=32;
                                if (other.Role is Role.Artillery or Role.Turret) score+=20;
                            }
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
