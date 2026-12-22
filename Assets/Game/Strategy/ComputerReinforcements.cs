using UnityEngine;

namespace Tide
{
    public partial class World
    {
        // Quotas include units already in production, including orders issued earlier
        // in this decision. A second factory can immediately fill a different need.
        Spec StrategyVariant(StrategyBrain brain, Unit factory, Role choice)
        {
            if (factory.Def.Id == "1.cell") return null;
            int tier = factory.Def.Tier, faction = factory.Def.Faction;
            string prefix = faction + ".";
            int Have(string name) => brain.Total(prefix + name);
            Spec Offer(string name) => Specs.TryGetValue(prefix + name, out var d) && CanMake(factory, d) ? d : null;
            var plan = brain.Economy;
            var battle = brain.Battle;
            bool pressure = brain.Threat != null;
            switch (factory.Def.Factory)
            {
                case Branch.Land:
                    int tanks = brain.Count(Role.Tank, Branch.Land) + brain.Count(Role.Heavy, Branch.Land);
                    int raiders = Have("raider1");
                    int line = tanks - raiders;
                    bool crossing = !plan.LandRoute && !pressure;
                    if (crossing && choice != Role.Engineer)
                    {
                        if (faction == 2 && tier >= 2 && battle.Shield != null && Have("specialist2") == 0)
                            return Offer("specialist2");
                        if (tier >= 2) return Offer("tank2");
                        return faction == 2 && line >= 2 && raiders == 0 ? Offer("raider1") : Offer("tank1");
                    }
                    if (tier >= 3 && !pressure && brain.EliteEngineers > 0 && line >= 4 &&
                        plan.Mass >= 35 && Have("deputy3") == 0 && choice is Role.Engineer or Role.Heavy or Role.Tank)
                        return Offer("deputy3");
                    if (choice == Role.Engineer)
                        return faction == 0 && tier >= 2 && brain.AdvancedEngineers > 0 && line >= 2 &&
                            Have("specialist2") == 0 && (tier == 2 || brain.EliteEngineers > 0) ? Offer("specialist2") : null;
                    if (choice is Role.AA or Role.Scout) return null;
                    if (tier >= 2 && faction == 2 && battle.Shield != null && Have("specialist2") < 1 + line / 6)
                        return Offer("specialist2");
                    if (choice == Role.Artillery && tier >= 3) return Offer("arty3");
                    if (choice is not (Role.Tank or Role.Heavy)) return null;
                    if (tier >= 2 && faction == 0 && line >= 4 && Have("specialist2") == 0 && !pressure)
                        return Offer("specialist2");
                    if (tier >= 2 && faction == 3 && line >= 2 && Have("specialist2") < 1 + line / (pressure ? 4 : 8))
                        return Offer("specialist2");
                    if (tier >= 3 && line >= 2)
                    {
                        bool siege = battle.Forts > 0 || brain.Operations.Forts > 0;
                        if (siege && Have("arty3") < 1 + line / 6) return Offer("arty3");
                        // Gatecrashers break forts, Huntsmen pursue, Apertures need
                        // a screen, and Riftjaws close on mobile targets.
                        bool favored = faction switch
                        {
                            0 => siege, 1 => !siege, 2 => battle.Armor > 0 || siege,
                            _ => !siege && battle.Armor > 0
                        };
                        if (Have("assault3") < 1 + line / (favored ? 3 : 6)) return Offer("assault3");
                    }
                    bool raid = battle.Exposed != null || brain.Operations.Raid > 0;
                    if (!pressure && line >= 2 && raiders < (raid ? 1 + line / 3 : line / 4))
                        return Offer("raider1");
                    break;
                case Branch.Air:
                    if (tier < 2 || choice is not (Role.Bomber or Role.Gunship)) break;
                    if (faction == 1 && battle.DroneTarget != null && Have("specialist2") == 0)
                        return Offer("specialist2");
                    // Keep gunships over mobile targets and send bombing passes
                    // through defended airspace. Some fighter IDs are AA escorts.
                    bool defended = battle.Flak > 0 || brain.Operations.EnemyAA > 0;
                    if (tier >= 3 && (!defended || Have("gunship3") == 0) &&
                        (pressure || battle.Armor > 0 || Have("gunship3") <= Have("bomber3")))
                        return Offer("gunship3");
                    if (tier >= 3 && brain.EnemyBuildings > 0 && choice == Role.Bomber) return Offer("bomber3");
                    if (defended || !pressure && Have("strike2") <= Have("gunship2")) return Offer("strike2");
                    return Offer("gunship2");
                case Branch.Naval:
                    if (tier < 3 || choice is not (Role.Battleship or Role.Submarine or Role.Cruiser)) break;
                    if (faction >= 2)
                        return brain.EnemySea > 0 && Have("escort3") < 1 + brain.EnemySea / 2 ? Offer("escort3") : null;
                    if (choice == Role.Submarine) break;
                    if (faction == 0 && brain.Sea >= 2 && Have("escort3") < 1 + brain.Sea / 6)
                        return Offer("escort3");
                    if (faction == 1 && (brain.EnemyBuildings > 0 || brain.Sea >= 2) &&
                        Have("escort3") < 1 + brain.Sea / 4) return Offer("escort3");
                    break;
            }
            return null;
        }

        Spec StrategyBudgetProduct(StrategyBrain brain, Unit factory, Role choice, Spec preferred)
        {
            var plan = brain.Economy;
            var branch = factory.Def.Factory;
            int faction = factory.Def.Faction;
            float power = IndustryBuildPower(factory);
            bool groundAttack = branch == Branch.Air && choice is Role.Gunship or Role.Bomber;
            bool Fund(Spec d)
            {
                if (!CanMake(factory, d) || !plan.LandRoute && d.Layer == Layer.Land && brain.Threat == null)
                    return false;
                if (groundAttack && DamageRate(d, Targets.Ground, out _) <= 0) return false;
                float upkeep = Mathf.Max(0, d.Drain - d.EnergyIn * Config.Income);
                if (upkeep > 0 && plan.Energy - plan.Drain < upkeep) return false;
                bool emergency = d.Tier == 1 && (d.Role == Role.Engineer && brain.Count(Role.Engineer) == 0 ||
                    brain.Threat != null && plan.BusyFactories == 0);
                if (!plan.Fund(d.Mass * (1 - factory.DiscountMass), d.Energy * (1 - factory.DiscountEnergy),
                    d.Work, power, emergency, upkeep)) return false;
                plan.Drain += upkeep;
                plan.BusyFactories++;
                return true;
            }

            if (Fund(preferred)) return preferred;
            // A basic engineer cannot unlock advanced power or construction.
            if (choice == Role.Engineer && brain.Count(Role.Engineer) > 0 && factory.Def.Tier >= 2)
                return null;
            // The first T2 bomber in the catalog attacks only ships, and some
            // gunships only cover the skies. Keep a ground attack order useful.
            if (groundAttack)
            {
                if (Specs.TryGetValue(faction + ".strike2", out var strike) && Fund(strike)) return strike;
                if (Specs.TryGetValue(faction + ".gunship2", out var gunship) && Fund(gunship)) return gunship;
            }
            else
            {
                for (int tier = factory.Def.Tier; tier > 0; tier--)
                {
                    var d = StrategySpec(faction, choice, tier, branch);
                    if (d == preferred || d?.Role != choice || !Fund(d)) continue;
                    return d;
                }
            }
            if (choice == Role.Engineer) return null;
            Role fallback = branch == Branch.Naval ? Role.Frigate : branch == Branch.Air ? Role.Bomber : Role.Tank;
            if (branch == Branch.Land && factory.Def.Tier >= 2)
            {
                var mobile = StrategySpec(faction, Role.Tank, 2, branch);
                if (Fund(mobile)) return mobile;
            }
            var basic = StrategySpec(faction, fallback, 1, branch);
            return Fund(basic) ? basic : null;
        }

        bool StrategyFieldEngineer(Unit worker, StrategyBrain brain)
        {
            if (worker.HP < worker.MaxHP * .55f || brain.Threat != null || brain.Ground < 3 ||
                brain.Economy.Energy < brain.Economy.Drain || !brain.Economy.LandRoute) return false;
            return StrategyEscort(worker, brain.Battle);
        }

        static bool StrategyRaider(Unit unit) =>
            unit.Def.Reinforcement && unit.Def.Tier == 1 && unit.Role == Role.Tank;

        static bool StrategyLongRange(Unit unit) => unit.Role == Role.Artillery ||
            unit.Def.Id is "0.assault3" or "2.assault3" or "1.escort3";

        bool StrategyClearShot(Unit unit, Gun gun, Unit target)
        {
            if (!gun.FriendlyFire || gun.Splash <= 0) return true;
            foreach (var ally in Nearby(target.Pos, gun.Splash + gun.Spread + 2))
                if (ally != unit && Allies(ally.Owner, unit.Owner) && (CombatCategory(ally) & gun.Hits) != 0)
                    return false;
            return true;
        }

        static bool StrategyFlakCover(StrategyBrain brain, Unit target)
        {
            foreach (var contact in brain.Contacts)
                foreach (var gun in contact.Def.Guns)
                    if ((gun.Hits & Targets.Air) != 0 && (contact.Pos - target.Pos).sqrMagnitude <= gun.Range * gun.Range)
                        return true;
            return false;
        }

        bool StrategySpecialOrders(Unit unit, StrategyBrain brain, Vector2 home)
        {
            var battle = brain.Battle;
            if (unit == battle.Spotter)
            {
                if (unit.First?.Kind != ActionKind.Move || (unit.First.Pos - battle.Observation).sqrMagnitude > 25)
                    StrategySend(unit, ActionKind.Move, battle.Observation);
                return true;
            }
            // Hold autonomous fire on one-shot drones and friendly-fire batteries.
            // Explicit attack orders still fire when the selected shot is clear.
            if (unit.Def.Reinforcement && (unit.Def.Id == "1.specialist2" ||
                unit.Def.Guns[0].FriendlyFire && StrategyLongRange(unit)))
            {
                if (unit.Stance != 2) StrategySend(unit, ActionKind.Stance, value:2);
                if (unit.First?.Kind == ActionKind.Attack && Get(unit.First.Target) is Unit target &&
                    Seen(unit.Owner, target) >= Visibility.Tracked && !StrategyClearShot(unit, unit.Def.Guns[0], target))
                    StrategySend(unit, ActionKind.Stop);
            }
            switch (unit.Def.Id)
            {
                case "0.escort3":
                    Unit flagship = null;
                    float priority = 0;
                    foreach (var ship in brain.Army)
                    {
                        if (ship.Layer != Layer.Naval || ship.Role == Role.Shield || ship.Launch != null) continue;
                        float score = ship.Def.Mass / (50 + Vector2.Distance(ship.Pos, unit.Pos));
                        if (score > priority) { priority = score; flagship = ship; }
                    }
                    if (flagship == null) return false;
                    if (unit.First?.Target != flagship.Id) StrategySend(unit, ActionKind.Guard, flagship.Pos, flagship.Id);
                    return true;
                case "1.specialist2":
                    if (battle.DroneTarget != null && StrategyAttack(unit, battle.DroneTarget)) return true;
                    if (unit.First?.Kind == ActionKind.Attack) StrategySend(unit, ActionKind.Move, home);
                    return true;
                case "2.escort3":
                case "3.escort3":
                    return battle.Sub != null && StrategyAttack(unit, battle.Sub);
                case "2.specialist2":
                    return battle.Shield != null && (unit.Pos - battle.Shield.Pos).sqrMagnitude < 95 * 95 &&
                        StrategyAttack(unit, battle.Shield);
                case "3.specialist2":
                    // Let approaching prey enter the ambusher's burst range.
                    var prey = StrategyDanger(brain, unit.Pos);
                    if (prey == null || prey.Layer == Layer.Air || Seen(unit.Owner, prey) != Visibility.Visible ||
                        Vector2.Dot(prey.Pos - unit.Pos, prey.Velocity) >= 0 ||
                        (prey.Pos - unit.Pos).magnitude <= unit.Def.Guns[0].Range) return false;
                    if (unit.First != null) StrategySend(unit, ActionKind.Stop);
                    return true;
            }
            if (StrategyRaider(unit) && brain.Legacy && Tick >= 10 * (brain.Tuning?.AssaultAt ?? 0) &&
                brain.Threat == null && battle.Exposed != null &&
                !StrategyUnsafe(brain, battle.Exposed.Pos) && !StrategyUnsafe(brain, unit.Pos))
                return StrategyAttack(unit, battle.Exposed);
            return false;
        }

        void StrategySpotter(StrategyBrain brain)
        {
            // Optical contact extends Iskur's sniper and siege laser range.
            // Send a single observer to the near side of an identified radar track.
            var battle = brain.Battle;
            foreach (var gunner in brain.Army)
            {
                if (gunner.Def.Id is not ("2.assault3" or "2.arty3") || gunner.Launch != null) continue;
                var gun = gunner.Def.Guns[0];
                foreach (var target in brain.Contacts)
                {
                    if ((CombatCategory(target) & gun.Hits) == 0) continue;
                    float distance = Vector2.Distance(gunner.Pos, target.Pos);
                    if (distance > gun.Range || distance <= IskurRange(gunner, gun, target)) continue;
                    float best = float.PositiveInfinity;
                    foreach (var scout in brain.Army)
                    {
                        if (scout.Role != Role.Scout && scout.Def.Id != "2.arty1" || scout.Launch != null ||
                            scout.Paused || scout.Off || scout.Layer == Layer.Air && EliteServicing(scout, brain)) continue;
                        var point = Vector2.MoveTowards(target.Pos, gunner.Pos, scout.Def.Vision * .8f);
                        float travel = (point - scout.Pos).sqrMagnitude;
                        if (travel >= best || !StrategyOpenGoal(scout, point, 8, out point)) continue;
                        battle.Observation = point;
                        battle.Spotter = scout;
                        best = travel;
                    }
                    if (battle.Spotter != null) return;
                }
            }
        }

        static Vector2 StrategyFiringLine(Unit unit, Vector2 objective, Vector2 home)
        {
            var gun = unit.Def.Guns[0];
            float offset = Mathf.Lerp(gun.Min, gun.Range, .65f);
            return Vector2.MoveTowards(objective, home, offset);
        }
    }
}
