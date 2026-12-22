using UnityEngine;

namespace Tide
{
    // Only used when replaying games recorded before all difficulties shared
    // the same operations planner. New behavior belongs in the live planner.
    public partial class World
    {
        Vector2 LegacyScoutPoint(int player,Vector2 home,Vector2 toward,bool air,int id)
        {
            float spread=air ? 1 : .58f;
            Vector2 center=Vector2.Lerp(home,toward,spread);
            for (int i=0;i<8;i++)
            {
                float angle=(i*139+id*23+Tick/60*19)%360;
                Vector2 probe=Map.Clamp(center+StrategyPolar(angle,Mathf.Min(Size*.25f,10+i*6+Tick*.012f)));
                if (!Explored(player,probe)) return probe;
            }
            return center;
        }

        void LegacyTactics(Player player,StrategyBrain brain,Vector2 home,Vector2 enemy)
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
                if (AdaptiveStrategy && StrategySpecialOrders(unit,brain,home)) continue;
                if (StrategySupport(unit,brain)) continue;
                if (unit.Role is Role.Scout or Role.Radar)
                {
                    if (age<85) continue;
                    Vector2 scout=LegacyScoutPoint(player.Id,home,flank,air,unit.Id);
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
                if (!air && Map.Bridgeheads.Count == 4 && brain.Ground >= 6 && brain.Threat == null &&
                    (home.x - home.y) * (enemy.x - enemy.y) < 0)
                {
                    bool west = home.x < home.y;
                    int approach = (unit.Id & 1) * 2 + (west ? 0 : 1);
                    Vector2 bridgehead = Map.Bridgeheads[approach];
                    float progress = (unit.Pos.x - unit.Pos.y) * (west ? 1 : -1);
                    if (progress < Size * .16f) goal = bridgehead;
                }
                if (AdaptiveStrategy && StrategyLongRange(unit)) goal=StrategyFiringLine(unit,goal,home);
                else if (unit.Role==Role.Artillery) goal-=forward*19;
                goal=Map.Clamp(goal+StrategyPolar(unit.Id*137.508f,5+unit.Id%13));
                if (air || StrategyOpenGoal(unit,goal,24,out goal)) StrategySend(unit,ActionKind.Advance,goal);
            }
        }

        Role LegacyReinforcement(StrategyBrain brain,Unit factory,int sequence)
        {
            var plan=brain.Economy;
            int tier=factory.Def.Tier, engineers=brain.Count(Role.Engineer);
            Branch branch=factory.Def.Factory;
            bool land=branch==Branch.Land;
            bool pressure=brain.Threat!=null;
            int builders=Mathf.Clamp(2+(int)(plan.Mass/10)+brain.Count(Role.Factory)/2,3,10);
            if (engineers==0 || !pressure && (tier==3 && brain.EliteEngineers==0 ||
                tier>=2 && brain.AdvancedEngineers<2 || land && engineers<builders &&
                (engineers<3 || sequence<4))) return Role.Engineer;
            if (AdaptiveStrategy && land && plan.LandRoute && brain.EnemyAir==0 &&
                brain.Count(Role.Tank,Branch.Land)+brain.Count(Role.Heavy,Branch.Land)<2) return Role.Tank;
            if (branch==Branch.Air)
            {
                if (brain.Count(Role.Fighter)<Mathf.Max(2,brain.EnemyAir) || sequence<3) return Role.Fighter;
                if (tier>=2 && brain.EnemySea>0 && sequence<8) return Role.TorpedoBomber;
                if (!pressure && brain.Count(Role.Scout,Branch.Air)==0) return Role.Scout;
                if (!pressure && !plan.LandRoute && engineers>=3 && brain.Count(Role.Transport)==0) return Role.Transport;
                return tier==2 || tier>=3 && sequence<6 ? Role.Gunship : Role.Bomber;
            }
            if (branch==Branch.Naval) return StrategyFleetRole(brain,tier,sequence);
            if (brain.Count(Role.AA,Branch.Land)<Mathf.Max(1,Mathf.Max(brain.EnemyAir/2,brain.Ground/10))) return Role.AA;
            if (!plan.LandRoute && tier>=2) return Role.Tank;
            int structures=AdaptiveStrategy ? brain.Battle.Forts : brain.EnemyBuildings;
            if (brain.Count(Role.Artillery,Branch.Land)<Mathf.Max(1,Mathf.Max(structures/4,brain.Ground/5)) ||
                sequence==3) return Role.Artillery;
            if (!pressure && tier>=2 && plan.Energy-plan.Drain>7*plan.Mass+40 &&
                brain.Count(Role.Shield,Branch.Land)<brain.Ground/10) return Role.Shield;
            if (!pressure && brain.Count(Role.Scout,Branch.Land)==0) return Role.Scout;
            return tier>=2 && sequence!=6 ? Role.Heavy : Role.Tank;
        }

        Spec LegacyProduct(StrategyBrain brain, Unit factory, Role choice, int sequence)
        {
            int tier=factory.Def.Tier;
            Branch branch=factory.Def.Factory;
            Spec unit=LegacySpecialist(brain,factory,choice,sequence);
            for (int t=tier;unit==null && t>0;t--)
            {
                var candidate=StrategySpec(factory.Def.Faction,choice,t,branch);
                if (CanMake(factory,candidate)) { unit=candidate; break; }
            }
            if (unit==null)
            {
                Role fallback=branch==Branch.Land ? Role.Tank : branch==Branch.Air ? Role.Bomber : Role.Frigate;
                unit=StrategySpec(factory.Def.Faction,fallback,1,branch);
            }
            return unit;
        }

        Spec LegacySpecialist(StrategyBrain brain, Unit factory, Role choice, int sequence)
        {
            int tier = factory.Def.Tier;
            Spec Offer(string id) => Specs.TryGetValue(id, out Spec d) && CanMake(factory, d) ? d : null;
            if (factory.Def.Id == "1.cell") return Offer("1.tank1");
            var variant = ReinforcementVariant(brain, factory, choice, sequence);
            if (variant != null) return variant;
            if (choice is Role.Engineer or Role.AA) return null;
            if (factory.Def.Factory == Branch.Air && tier >= 2)
            {
                if (factory.Def.Faction == 1)
                {
                    if (choice == Role.Fighter)
                    {
                        if (tier >= 3 && sequence % 3 == 0) return Offer("1.fighter3");
                        if (brain.Total("1.fighter2") < 1 + brain.EnemyAir / 3) return Offer("1.fighter2");
                        return Offer("1.fighter1");
                    }
                    if (choice == Role.Gunship) return Offer("1.gunship2");
                }
                if (factory.Def.Faction == 2 && choice == Role.Fighter &&
                    brain.Total("2.fighter2") < 1 + brain.EnemyAir / 4) return Offer("2.fighter2");
                if (factory.Def.Faction == 3 && choice == Role.Gunship)
                {
                    if (brain.Total("3.fighter2") <= brain.Ground / 12) return Offer("3.fighter2");
                    return Offer("3.gunship2");
                }
                if (factory.Def.Faction == 0 && tier >= 3 && brain.Air >= 4 &&
                    brain.Total("0.airscout3") == 0) return Offer("0.airscout3");
            }
            if (factory.Def.Factory == Branch.Naval && tier >= 3 && choice == Role.Battleship)
            {
                if (factory.Def.Faction == 1) return Offer("1.battleship3");
                if (factory.Def.Faction is 2 or 3 && brain.Total(factory.Def.Faction + ".battleship3") > brain.Sea / 6)
                    return Offer(factory.Def.Faction + ".battlecruiser3");
            }
            if (factory.Def.Faction == 0 && factory.Def.Factory == Branch.Land && tier >= 2 && brain.Ground >= 8 && sequence == 7 &&
                brain.Total("0.mobilejammer2") == 0) return Offer("0.mobilejammer2");
            if (factory.Def.Factory == Branch.Naval && factory.Def.Faction == 2 && tier >= 2 &&
                brain.Sea >= 2 && brain.Total("2.mobilesonar2") == 0) return Offer("2.mobilesonar2");
            if (factory.Def.Factory != Branch.Land) return null;
            switch (factory.Def.Faction)
            {
                case 0:
                    if (tier >= 3 && brain.Total("0.heavy3") == 0) return Offer("0.heavy3");
                    if (tier >= 2 && brain.Ground >= 6 && brain.Total("0.mobileshield2") == 0) return Offer("0.mobileshield2");
                    if (tier >= 2 && sequence < 5 && brain.Economy.LandRoute) return Offer("0.heavy2");
                    break;
                case 1:
                    if (brain.Total("1.cell") > 0 && brain.Total("1.scout1") == 0) return Offer("1.scout1");
                    if (brain.Total("1.tank1") < 3) return Offer("1.tank1");
                    if (tier >= 2 && brain.Total("1.heavy2") == 0) return Offer("1.heavy2");
                    if (tier >= 2 && brain.Ground >= 8 && brain.Total("1.mobilejammer2") == 0)
                        return Offer("1.mobilejammer2");
                    break;
                case 2:
                    if (brain.Total("2.arty1") < Mathf.Max(1, brain.Ground / 8)) return Offer("2.arty1");
                    if (tier == 1 && choice == Role.Artillery) return Offer("2.tank1");
                    if (tier >= 2 && brain.Total("2.heavy2") == 0) return Offer("2.heavy2");
                    break;
                case 3:
                    if (tier < 2 || brain.Ground < 4) break;
                    if (brain.Total("3.tank2") == 0) return Offer("3.tank2");
                    if (brain.Total("3.heavy2") == 0) return Offer("3.heavy2");
                    if (brain.Total("3.mobileshield2") == 0) return Offer("3.mobileshield2");
                    if (brain.Ground >= 8 && brain.Total("3.mobilejammer2") == 0) return Offer("3.mobilejammer2");
                    break;
            }
            return null;
        }
    }
}
