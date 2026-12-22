using UnityEngine;

namespace Tide
{
    public partial class World
    {
        Spec ReinforcementVariant(StrategyBrain brain, Unit factory, Role choice, int sequence)
        {
            if (AdaptiveStrategy) return StrategyVariant(brain, factory, choice);
            if (ReplayVersion < Tape.ReinforcementsVersion || factory.Def.Id == "1.cell") return null;
            int tier = factory.Def.Tier, faction = factory.Def.Faction;
            Spec Offer(string suffix) => Specs.TryGetValue(faction + "." + suffix, out var d) && CanMake(factory, d) ? d : null;
            switch (factory.Def.Factory)
            {
                case Branch.Land:
                    if (tier == 1 && choice == Role.Tank && sequence % 3 == 0 &&
                        brain.Count(Role.Tank, Branch.Land) > 0) return Offer("raider1");
                    if (tier < 2 || choice is Role.AA or Role.Scout) return null;
                    if (tier == 3 && brain.EliteEngineers > 0 && brain.Economy.Spare &&
                        brain.Economy.Mass >= 35 && brain.Total(faction + ".deputy3") == 0 &&
                        (choice == Role.Engineer || sequence == 7)) return Offer("deputy3");
                    if (choice == Role.Engineer)
                        return faction == 0 && brain.AdvancedEngineers > 0 && tier == 2 &&
                            brain.Total("0.specialist2") == 0 ? Offer("specialist2") : null;
                    if (!brain.Economy.LandRoute) return null;
                    if (choice == Role.Artillery && tier == 3) return Offer("arty3");
                    if (choice is Role.Tank or Role.Heavy)
                    {
                        if (faction >= 2 && sequence % 4 == 0) return Offer("specialist2");
                        if (tier == 3 && sequence % 2 == 1) return Offer("assault3");
                    }
                    break;
                case Branch.Air:
                    if (tier < 2 || choice is not (Role.Gunship or Role.Bomber)) break;
                    if (faction == 1 && sequence % 5 == 0) return Offer("specialist2");
                    if (tier == 2 && (choice == Role.Bomber || sequence % 2 == 0)) return Offer("strike2");
                    if (tier == 3 && (choice == Role.Gunship || sequence % 3 == 0)) return Offer("gunship3");
                    break;
                case Branch.Naval:
                    if (tier < 3 || choice is not (Role.Battleship or Role.Submarine)) break;
                    if (faction == 0 && (brain.Sea < 2 || brain.Economy.EnergyRoom < 115 ||
                        brain.Total("0.escort3") >= 1 + brain.Sea / 6)) break;
                    if (choice == Role.Submarine && faction >= 2 || sequence % 3 == 0) return Offer("escort3");
                    break;
            }
            return null;
        }

        bool StrategySupport(Unit unit, StrategyBrain brain)
        {
            switch (unit.Def.Id)
            {
                case "0.mobilejammer2":
                case "1.fighter2":
                case "2.fighter2":
                    return StrategyEscort(unit, brain.Battle);
                case "0.airscout3":
                    foreach (var wing in brain.Army)
                        if (wing != unit && wing.Ready && wing.Layer == Layer.Air && wing.Def.Guns.Length != 0)
                        {
                            if (unit.First?.Target != wing.Id) StrategySend(unit, ActionKind.Guard, wing.Pos, wing.Id);
                            return true;
                        }
                    return false;
                case "0.mobileshield2":
                case "1.mobilejammer2":
                case "2.arty1":
                case "3.mobileshield2":
                case "3.mobilejammer2":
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
