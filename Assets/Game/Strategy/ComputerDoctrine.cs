using UnityEngine;

namespace Tide
{
    public partial class World
    {
        // Count queued specialists too, so two factories never fill the same vacancy.
        Spec StrategySpecialist(StrategyBrain brain, Unit factory, Role choice, int sequence)
        {
            int tier = factory.Def.Tier;
            Spec Offer(string id) => Specs.TryGetValue(id, out Spec d) && CanMake(factory, d) ? d : null;
            if (factory.Def.Id == "1.cell") return Offer("1.tank1");
            if (choice is Role.Engineer or Role.AA) return null;
            if (UnitClasses)
            {
                if (factory.Def.Factory == Branch.Air && tier >= 2)
                {
                    // Count planned air screens as well as interceptors, without replacing
                    // a surface attack request with another air-only flier.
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
            }
            if (factory.Def.Factory == Branch.Naval && factory.Def.Faction == 2 && tier >= 2 &&
                brain.Sea >= 2 && brain.Total("2.mobilesonar2") == 0) return Offer("2.mobilesonar2");
            if (factory.Def.Factory != Branch.Land) return null;
            switch (factory.Def.Faction)
            {
                case 0:
                    if (tier >= 3 && brain.Total("0.heavy3") == 0) return Offer("0.heavy3");
                    if (tier >= 2 && brain.Ground >= 6 && brain.Total("0.mobileshield2") == 0 &&
                        (UnitClasses || brain.Total("0.engineer1") > 0)) return Offer("0.mobileshield2");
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

        bool StrategySupport(Unit unit, StrategyBrain brain, Vector2 home)
        {
            switch (unit.Def.Id)
            {
                case "0.mobilejammer2" when UnitClasses:
                case "1.fighter2" when UnitClasses:
                case "2.fighter2" when UnitClasses:
                    return StrategyEscort(unit, brain.Battle);
                case "0.airscout3" when UnitClasses:
                    foreach (var wing in brain.Army)
                        if (wing != unit && wing.Ready && wing.Layer == Layer.Air && wing.Def.Guns.Length != 0)
                        {
                            if (unit.First?.Target != wing.Id) StrategySend(unit, ActionKind.Guard, wing.Pos, wing.Id);
                            return true;
                        }
                    return false;
                case "1.scout1" when !FieldSupport:
                    foreach (var nest in brain.Factories)
                    {
                        if (nest.Def.Id != "1.cell" || nest.Owner != unit.Owner) continue;
                        // Assign a single Latch. Other scouts remain free to explore.
                        foreach (var other in brain.Army)
                            if (other.Def.Id == "1.scout1" && other.Id < unit.Id) return false;
                        if ((unit.Pos - nest.Pos).sqrMagnitude < 24 * 24)
                        {
                            if (unit.First != null) StrategySend(unit, ActionKind.Stop);
                        }
                        else if (unit.First?.Kind != ActionKind.Move || (unit.First.Pos-nest.Pos).sqrMagnitude > 24*24)
                            StrategySend(unit, ActionKind.Move, Map.Clamp(Vector2.Lerp(nest.Pos, home, .25f)));
                        return true;
                    }
                    break;
                case "0.mobileshield2":
                    if (unit.Cargo.Count != 0 || unit.First?.Kind == ActionKind.Load) return true;
                    if (UnitClasses) return StrategyEscort(unit, brain.Battle);
                    foreach (var worker in brain.Workers)
                    {
                        if (worker.Def.Id != "0.engineer1" || !GeuParked(worker)) continue;
                        foreach (var tank in brain.Army)
                        {
                            if (tank.HP > tank.MaxHP * .42f || !CanCarry(unit,tank) ||
                                (tank.Pos-unit.Pos).sqrMagnitude > 34*34) continue;
                            StrategySend(unit, ActionKind.Load, tank.Pos, tank.Id);
                            return true;
                        }
                    }
                    return StrategyEscort(unit, brain.Battle);
                case "2.arty1":
                case "3.mobileshield2":
                case "3.mobilejammer2":
                    return StrategyEscort(unit, brain.Battle);
                case "1.mobilejammer2":
                    if (UnitClasses) return StrategyEscort(unit, brain.Battle);
                    foreach (var tank in brain.Army)
                        if (tank.Role == Role.Tank && (unit.Pos-tank.Pos).sqrMagnitude < 12*12)
                        {
                            if (unit.First != null) StrategySend(unit, ActionKind.Stop);
                            return true;
                        }
                    return StrategyEscort(unit, brain.Battle);
                case "2.mobilesonar2":
                    foreach (var ship in brain.Army)
                        if (ship.Layer == Layer.Naval && ship.Def.Guns.Length != 0)
                        {
                            if (unit.First?.Target != ship.Id) StrategySend(unit, ActionKind.Guard, ship.Pos, ship.Id);
                            return true;
                        }
                    return true;
            }
            return false;
        }
    }
}
