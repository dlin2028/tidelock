using UnityEngine;

namespace Tide
{
    public partial class World
    {
        bool EliteEnhance(Unit leader, EconomyPlan plan)
        {
            Enhancement upgrade = CanEnhance(leader, Enhancement.Resource) ? Enhancement.Resource :
                plan.Mass < 30 ? Enhancement.None : CanEnhance(leader, Enhancement.Range) ?
                Enhancement.Range : CanEnhance(leader, Enhancement.Shield) ? Enhancement.Shield : Enhancement.None;
            if (upgrade == Enhancement.None) return false;
            if (!StrategyFundEnhancement(leader, upgrade, plan)) return false;
            StrategySend(leader, ActionKind.Enhance, value: (int)upgrade);
            return true;
        }

        bool EliteAccelerate(Unit worker, StrategyBrain brain)
        {
            var plan = brain.Economy;
            Unit best = null;
            float score = 0;
            foreach (var factory in brain.Factories)
            {
                if (factory.Paused || factory.Off || factory.Def.Id == "1.cell" ||
                    plan.Claimed.Contains(factory.Id) || factory.Upgrade.Length == 0 && factory.Queue.Count == 0) continue;
                float distance = Vector2.Distance(factory.Pos, worker.Pos);
                if (distance > 60) continue;
                bool refit = factory.Upgrade.Length != 0;
                if (!refit && (plan.MassRoom < 20 || plan.EnergyRoom < 120)) continue;
                float value = (refit ? 8 : factory.Def.Tier) / (30 + distance);
                if (value > score) { score = value; best = factory; }
            }
            if (best == null || !plan.Spare || !StrategyReachable(worker, brain, best.Pos, best.Def.Radius)) return false;
            if (!StrategyFundAssist(plan, worker, best, true)) return false;
            plan.Claimed.Add(best.Id);
            StrategySend(worker, ActionKind.Assist, best.Pos, best.Id);
            return true;
        }

        bool EliteCapacity(Unit worker, Player player, StrategyBrain brain, Vector2 home, Vector2 front, int land, int air)
        {
            var plan = brain.Economy;
            if (!plan.Spare || plan.Mass < 13 || player.Energy < 740 || player.Mass < 145 ||
                brain.Count(Role.Factory) - brain.Factories.Count >= (plan.Mass >= 45 ? 3 : 1) || brain.Threat != null) return false;
            // Estimate the next 20s of throughput including the actual orders.
            // Idle factories will need enough mass for at least a basic unit.
            float spend = 0;
            foreach (var factory in brain.Factories)
            {
                if (factory.Off || factory.Paused || factory.Upgrade.Length > 0) continue;
                if (factory.Queue.Count == 0 || !Specs.TryGetValue(factory.Queue[0], out var product))
                {
                    spend += factory.Def.Power * .32f;
                    continue;
                }
                spend += product.Mass * (1 - factory.DiscountMass) * IndustryBuildPower(factory) /
                    Mathf.Max(1, product.Work);
            }
            bool filling = player.Mass + 20 * (plan.Mass - player.MassDemand) > player.MassCap * .85f;
            int target = Mathf.Clamp(1 + (int)(plan.Mass / (filling ? 7 : 10)), 2, 16);
            if (land + air >= target || spend > plan.Mass * .85f && !filling) return false;
            Branch focus = brain.Tuning?.Focus ?? Branch.None;
            bool wantAir = !plan.LandRoute || air == 0 || land >= 2 && (air * 2 <= land ||
                brain.Operations.MobileAir > brain.Count(Role.Fighter) || focus == Branch.Air);
            Branch branch = wantAir ? Branch.Air : Branch.Land;
            if (focus == Branch.Land && plan.LandRoute && air > 0) branch = Branch.Land;
            Vector2 side = new Vector2(-front.y, front.x);
            int row = (land + air) / 2;
            Vector2 site = home - front * (18 + row / 3 * 12) + side * ((land + air) % 2 == 0 ? 1 : -1) * (12 + row % 3 * 12);
            return StrategyBuild(worker, brain, Role.Factory, site, branch: branch);
        }

        bool EliteSiege(Unit worker, StrategyBrain brain, Vector2 home, Vector2 front)
        {
            if (ConstructionTier(worker) < 3 ||
                brain.Economy.MassRoom < 14 || brain.Economy.EnergyRoom < 110) return false;
            if (brain.Count(Role.AntiNuke) == 0)
                foreach (var intel in brain.Operations.Reports.Values)
                    if (intel.Spec.Role == Role.Silo && StrategyBuild(worker, brain, Role.AntiNuke, home - front * 10, 3))
                        return true;
            int guns = brain.Total(worker.Def.Faction + ".howitzer3");
            if (guns < (brain.Economy.Mass >= 100 ? 3 : 1) && brain.Operations.Reports.Count > 0 &&
                StrategyBuild(worker, brain, Role.Artillery, home - front * 28, 3)) return true;
            return brain.Count(Role.Silo) == 0 && brain.Economy.Mass > 55 &&
                StrategyBuild(worker, brain, Role.Silo, home - front * 31, 3);
        }

        bool EliteUpgradeWindow(StrategyBrain brain, Unit factory)
        {
            if (factory.Queue.Count != 0 || factory.Def.Id == "1.cell") return false;
            if (factory.Def.Tier >= 2 && brain.AdvancedEngineers == 0 &&
                CanMake(factory, StrategySpec(factory.Def.Faction, Role.Engineer, 2, factory.Def.Factory))) return false;
            if (factory.Def.Factory == Branch.Land && !brain.Economy.LandRoute &&
                brain.Count(Role.Factory, Branch.Air) > 0 && brain.AdvancedEngineers == 0) return false;
            int available = 0;
            foreach (var other in brain.Factories)
            {
                if (other == factory || other.Def.Factory != factory.Def.Factory || other.Def.Id == "1.cell") continue;
                if (other.Upgrade.Length != 0) return false;
                if (other.Ready && !other.Off && !other.Paused) available++;
                if (factory.Def.Tier == 1 && other.Def.HQ && other.Def.Tier == 2 && brain.AdvancedEngineers > 0 &&
                    brain.Economy.Mass >= 40 && CanUpgrade(other, other.Def.Upgrade)) return false;
            }
            if (available == 0 && (factory.Def.Factory == Branch.Air || brain.Economy.LandRoute &&
                factory.Def.Factory == Branch.Land) && (!AdaptiveStrategy || brain.Factories.Count < 2 ||
                brain.Economy.Mass < 20 || brain.Threat != null)) return false;
            // Keep an opening screen before committing to the first HQ.
            return brain.Economy.LandRoute ? brain.Operations.Line.Count >= 2 || Tick > 1600 :
                brain.Operations.Bombers.Count >= 1 || Tick > 1400;
        }

        Role StrategyFleetRole(StrategyBrain brain, int tier, int sequence)
        {
            if (brain.EnemySea>0 && (brain.Count(Role.Submarine)==0 || sequence<3)) return Role.Submarine;
            if (tier==3) return brain.Count(Role.Carrier)==0 && sequence==7 ? Role.Carrier : Role.Battleship;
            if (tier==2) return brain.EnemyAir>0 && sequence<7 ? Role.Cruiser : Role.Destroyer;
            return Role.Frigate;
        }

        Role StrategyReinforcement(StrategyBrain brain, Unit factory, int sequence)
        {
            int tier = factory.Def.Tier;
            var plan = brain.Operations;
            var economy = brain.Economy;
            int builders = brain.Count(Role.Engineer);
            int tanks = brain.Count(Role.Tank, Branch.Land) + brain.Count(Role.Heavy, Branch.Land);
            bool pressure = brain.Threat != null;
            bool land = factory.Def.Factory == Branch.Land;
            if (builders == 0 || land && builders < 2 && !pressure) return Role.Engineer;
            if (factory.Def.Id == "1.cell") return Role.Tank;
            if (land && !pressure && economy.LandRoute && brain.Count(Role.Scout, Branch.Land) == 0 && Tick < 1600)
                return Role.Scout;
            if (land && economy.LandRoute && tanks < 2 && plan.MobileAir == 0) return Role.Tank;
            if (!pressure && (tier == 3 && brain.EliteEngineers < 2 || tier >= 2 && brain.AdvancedEngineers < 2))
                return Role.Engineer;
            if (land && !pressure && builders < Mathf.Clamp(4 + (int)(economy.Mass / 8), 5, 17) &&
                (builders < 4 || sequence < 5 || !economy.LandRoute)) return Role.Engineer;
            if (factory.Def.Factory == Branch.Air)
            {
                if (!economy.LandRoute && tier >= 2 && !pressure && builders >= 4 &&
                    brain.Count(Role.Transport) == 0 && plan.Bombers.Count >= 3) return Role.Transport;
                if (!pressure && brain.Count(Role.Scout, Branch.Air) == 0) return Role.Scout;
                int fighters = brain.Count(Role.Fighter);
                if (fighters < Mathf.Max(plan.MobileAir, (plan.Bombers.Count + 1) / 3)) return Role.Fighter;
                if (tier >= 2 && brain.EnemySea > 0 && brain.Count(Role.TorpedoBomber) < brain.EnemySea)
                    return Role.TorpedoBomber;
                if (tier == 2 && (plan.EnemyAA == 0 || sequence < 8)) return Role.Gunship;
                return Role.Bomber;
            }
            if (!land) return StrategyFleetRole(brain, tier, sequence);
            if (brain.Count(Role.AA, Branch.Land) < Mathf.Max(plan.MobileAir / 2, tanks / 7)) return Role.AA;
            if (!economy.LandRoute) return Role.Tank;
            if (tier >= 2 && tanks >= 6 && brain.Count(Role.Shield, Branch.Land) < tanks / 8 &&
                economy.EnergyRoom > 85) return Role.Shield;
            if (tanks >= 2 && brain.Count(Role.Artillery, Branch.Land) < Mathf.Max(1, tanks / 4 + plan.Forts))
                return Role.Artillery;
            if (brain.Count(Role.Scout, Branch.Land) == 0 && !pressure) return Role.Scout;
            return tier >= 2 && sequence < 10 ? Role.Heavy : Role.Tank;
        }

        Spec StrategyProduct(StrategyBrain brain, Unit factory, Role choice, int sequence)
        {
            Branch branch = factory.Def.Factory;
            Spec Best(Role role)
            {
                for (int t = factory.Def.Tier; t >= 1; t--)
                {
                    var spec = StrategySpec(factory.Def.Faction, role, t, branch);
                    if (CanMake(factory, spec)) return spec;
                }
                return null;
            }
            var product = ReinforcementVariant(brain, factory, choice, sequence) ?? Best(choice);
            // Iskur's T1 artillery slot is a target designator. Its role is
            // Radar, so a quota for Artillery would otherwise never be met.
            if (choice == Role.Artillery && product?.Role == Role.Radar &&
                brain.Total(product.Id) >= Mathf.Max(1, brain.Count(Role.Tank, Branch.Land) / 8))
                product = Best(Role.Tank);
            if (product == null)
                product = Best(branch == Branch.Land ? Role.Tank : branch == Branch.Air ? Role.Bomber : Role.Frigate);
            if (product == null)
                foreach (var spec in Specs.Values)
                    if (spec.ProducedBy(factory.Def) && spec.Guns.Length != 0 && CanMake(factory, spec)) return spec;
            return product;
        }
    }
}
