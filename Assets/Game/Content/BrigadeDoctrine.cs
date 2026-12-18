using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public static partial class Catalog
    {
        internal static void BrigadeDoctrine(Dictionary<string, Spec> specs)
        {
            specs["1.scout1"].Description =
                "Stop within 300 m of a Brood Cell to relay orders. The anchored Latch trades long sight for production. Move to scout again.";
            foreach (var d in specs.Values)
                if (d.Faction == 1 && d.Role == Role.Engineer)
                    d.Description += " Builds a Brood Cell on land. A nearby Cutwater in the water speeds assembly.";

            specs.Add("1.cell", new Spec
            {
                Id = "1.cell", Name = "Brood Cell", Faction = 1, Tier = 1, Role = Role.Factory,
                Factory = Branch.Land, Layer = Layer.Land, Building = true, Speed = 0, Accel = 0,
                Radius = 3, HP = 520, Power = 10, Mass = 105, Energy = 470, Work = 120, Vision = 20,
                Description = "Threader nest. Produces paid Latches and Needlebacks while linked to a stopped Latch or patrolling Night Braid. Cannot upgrade."
            });

            Spec needle = specs["1.tank1"];
            needle.Description = "A light escort. Each Needleback with two others within 140 m gains 20% damage. Pay for each separately.";

            // A pack still needs an escort that can keep it together under pressure.
            specs["1.arty1"].Guns[0].Range = 52;
            specs["1.arty1"].Guns[0].Damage *= 1.28f;
            var dogleg = specs["1.arty2"].Guns[0];
            dogleg.Range = 72;
            dogleg.Damage *= 1.34f;
            dogleg.Splash = 3.3f;
            Spec skim = specs["1.tank2"];
            skim.HP *= 1.33f;
            skim.Guns[0].Range = 34;
            skim.Guns[0].Damage *= 1.30f;

            Spec guard = specs["1.heavy2"];
            guard.Guns[0].Damage *= .70f;
            guard.Guns[0].Range = 38;
            guard.HP *= 1.55f;
            guard.Description = "Guard caste. Takes 40% of hostile damage for T1 ground units within 120 m on move, advance or formation orders. Guards do not stack.";

            Spec decoy = specs["1.mobilejammer2"];
            decoy.Description = "Stop near a formation to project up to four matching ground contacts on enemy radar. Moving, losing power or visual scouting ends the deception.";

            Spec shore = specs["1.destroyer2"];
            shore.Guns[0].Damage *= .85f;
            shore.Description = "Amphibious nest ship. While afloat within 260 m of a Brood Cell construction site, helps Threaders build it 50% faster.";

            Spec raker = specs["1.heavy3"];
            raker.Capacity = 3;
            raker.HP *= 1.27f;
            raker.Guns[0].Range = 45;
            raker.Guns[0].Damage *= .86f;
            raker.Guns[0].Reload *= .92f;
            raker.Description = "A fast, stealthy brood carrier. Load up to three Needlebacks already in your army, then unload the pack together.";

            specs["1.airscout3"].Description =
                "A stealth scout with radar. Patrol to relay orders to Brood Cells within 900 m. Ground a Latch nearby before the plane refuels.";

            // The T4 platform pays for stealth and production with a smaller reserve of hull.
            specs["1.battlecruiser3"].HP *= 1.12f;
            specs["1.battlecruiser3"].Guns[0].Range = 67;
            specs["1.submarine2"].Guns[0].Damage *= .9f;
            specs["1.walker4"].HP *= .90f;
            specs["1.walker4"].Guns[0].Reload *= 1.2f;
            specs["1.carrier4"].HP *= .66f;
            specs["1.carrier4"].Guns[1].Damage *= .66f;
            specs["1.carrier4"].Guns[2].Reload *= 1.4f;
            Spec command = specs["1.missile4"];
            command.Role = Role.Radar;
            command.Guns = Array.Empty<Gun>();
            command.AmmoMax = 0;
            command.Drain = 180;
            command.Description =
                "Colony command. Keep a pack of three Needlebacks at each of two linked Brood Cells over 300 m apart. All linked Cells produce 50% faster at normal unit cost.";
        }
    }

    public partial class Unit
    {
        internal int BrigadeRelay, BrigadeGuard;
        internal bool BrigadeAnchored, BrigadePack;
    }

    public partial class World
    {
        const float BrigadeGroundRange = 30, BrigadeAirRange = 90, BrigadeEscortRange = 12, BrigadePackRange = 14;
        readonly List<Unit> brigadeCells = new List<Unit>();
        readonly List<Unit> brigadeCommand = new List<Unit>();
        readonly List<Unit> brigadeGuards = new List<Unit>();
        readonly HashSet<int> brigadeStaffed = new HashSet<int>();
        readonly int[] brigadeNestCount = new int[16];

        static bool BrigadeReady(Unit u) => u.Powered && !u.Paused && u.Launch == null;
        static bool BrigadeStopped(Unit u) => u.First == null && u.Velocity.sqrMagnitude < .01f;

        bool BrigadePatrol(Unit u) => (UnitClasses || u.First?.Kind == ActionKind.Patrol) && u.Fuel > 0 &&
            FlightPhase(u) == FlightMode.Cruise && motionStates.TryGetValue(u.Id, out var state) && state.Dock == 0;

        // Run after power allocation. The relay and guard assignments are rebuilt
        // from paid, deployed units, so loading or losing a group removes its effect.
        void BrigadeStep()
        {
            if (FieldSupport)
            {
                foreach (Unit u in Units)
                    if (u.Def.Id == "1.cell") u.BrigadeRelay = BrigadeReady(u) ? 1 : 0;
                return;
            }
            brigadeCells.Clear();
            brigadeCommand.Clear();
            brigadeGuards.Clear();
            brigadeStaffed.Clear();
            Array.Clear(brigadeNestCount, 0, brigadeNestCount.Length);
            foreach (Unit u in Units)
            {
                if (u.Def.Faction != 1) continue;
                u.BrigadeRelay = u.BrigadeGuard = 0;
                u.BrigadeAnchored = u.BrigadePack = false;
                if (u.Owner < 0 || !BrigadeReady(u)) continue;
                switch (u.Def.Id)
                {
                    case "1.cell":
                        brigadeCells.Add(u);
                        break;
                    case "1.missile4":
                        brigadeCommand.Add(u);
                        break;
                    case "1.tank1":
                        u.BrigadePack = BrigadeTrio(u.Pos, u.Owner, u);
                        break;
                    case "1.heavy2" when UnitClasses:
                        brigadeGuards.Add(u);
                        break;
                    case "1.mobilejammer2":
                        if (UnitClasses || BrigadeStopped(u))
                            foreach (Unit other in Nearby(u.Pos, BrigadePackRange))
                                if (BrigadeEchoSource(u, other))
                                {
                                    u.BrigadeAnchored = true;
                                    break;
                                }
                        break;
                    case "1.airscout3":
                        u.BrigadeAnchored = BrigadePatrol(u);
                        break;
                }
                // Escort through turns and pauses to engage on an advance order.
                if (!UnitClasses && BrigadeLight(u) &&
                    u.First?.Kind is ActionKind.Move or ActionKind.Advance or ActionKind.Formation)
                    BrigadeEscort(u);
            }

            if (UnitClasses)
            {
                BrigadeCover();
                BrigadeProduction();
                return;
            }

            // v24 replays require a stationary relay, then two staffed nests.
            foreach (Unit nest in brigadeCells)
            {
                foreach (Unit relay in Nearby(nest.Pos, BrigadeAirRange))
                {
                    if (relay.Owner != nest.Owner || !BrigadeReady(relay)) continue;
                    if (relay.Def.Id == "1.scout1" && BrigadeStopped(relay) &&
                        (relay.Pos - nest.Pos).sqrMagnitude <= BrigadeGroundRange * BrigadeGroundRange)
                    {
                        relay.BrigadeAnchored = true;
                        nest.BrigadeRelay = 1;
                    }
                    else if (relay.Def.Id == "1.airscout3" && relay.BrigadeAnchored)
                        nest.BrigadeRelay = 1;
                }
                if (nest.BrigadeRelay == 0 || brigadeCommand.Count == 0 || !BrigadeTrio(nest.Pos, nest.Owner))
                    continue;
                brigadeStaffed.Add(nest.Id);
                brigadeNestCount[nest.Owner]++;
            }

            // A staffed Cell outside this group must have its own trio. Checking
            // local groups also handles a third Cell between two distant nests.
            if (brigadeStaffed.Count < 2) return;
            int coordinated = 0;
            foreach (Unit nest in brigadeCells)
            {
                if (!brigadeStaffed.Contains(nest.Id) || (coordinated & (1 << nest.Owner)) != 0 ||
                    brigadeNestCount[nest.Owner] < 2) continue;
                int local = 0;
                foreach (Unit other in Nearby(nest.Pos, BrigadeGroundRange))
                    if (other.Owner == nest.Owner && brigadeStaffed.Contains(other.Id)) local++;
                if (local < brigadeNestCount[nest.Owner]) coordinated |= 1 << nest.Owner;
            }
            int online = 0;
            foreach (Unit command in brigadeCommand)
                if ((coordinated & (1 << command.Owner)) != 0)
                {
                    command.BrigadeRelay = 2;
                    online |= 1 << command.Owner;
                }
            if (online != 0)
                foreach (Unit nest in brigadeCells)
                    if (nest.BrigadeRelay == 1 && (online & (1 << nest.Owner)) != 0)
                        nest.BrigadeRelay = 2;
        }

        static bool BrigadeLight(Unit u) => u.Def.Tier == 1 && !u.Def.Building && u.Role != Role.Commander &&
            u.Layer is Layer.Land or Layer.Amphibious;

        // Scan from the few guards, so a large idle pack without guards does no escort queries.
        void BrigadeCover()
        {
            foreach (Unit guard in brigadeGuards)
                foreach (Unit u in Nearby(guard.Pos, BrigadeEscortRange))
                {
                    if (u.Owner != guard.Owner || u.Def.Faction != 1 || !BrigadeLight(u) || !BrigadeReady(u)) continue;
                    if (u.BrigadeGuard != 0 && Get(u.BrigadeGuard) is Unit other &&
                        (other.Pos - u.Pos).sqrMagnitude <= (guard.Pos - u.Pos).sqrMagnitude) continue;
                    u.BrigadeGuard = guard.Id;
                }
        }

        void BrigadeProduction()
        {
            int connected = 0;
            foreach (Unit command in brigadeCommand)
            {
                command.BrigadeRelay = 2;
                connected |= 1 << command.Owner;
            }
            foreach (Unit nest in brigadeCells)
            {
                // A Cell can always build its first Latch. A relay changes rate, never cost.
                nest.BrigadeRelay = (connected & (1 << nest.Owner)) != 0 ? 2 : 1;
                if (nest.BrigadeRelay == 2) continue;
                foreach (Unit relay in Nearby(nest.Pos, BrigadeAirRange))
                {
                    if (relay.Owner != nest.Owner || !BrigadeReady(relay)) continue;
                    if (relay.Def.Id == "1.airscout3" && relay.BrigadeAnchored ||
                        relay.Def.Id == "1.scout1" &&
                        (relay.Pos - nest.Pos).sqrMagnitude <= BrigadeGroundRange * BrigadeGroundRange)
                    {
                        relay.BrigadeAnchored = true;
                        nest.BrigadeRelay = 2;
                        break;
                    }
                }
            }
        }

        bool BrigadeTrio(Vector2 center, int owner, Unit member = null)
        {
            int count = member == null ? 0 : 1;
            foreach (Unit u in Nearby(center, BrigadePackRange))
                if (u != member && u.Owner == owner && u.Def.Id == "1.tank1" && BrigadeReady(u) &&
                    (member != null || u.BrigadePack) && ++count == 3)
                    return true;
            return false;
        }

        void BrigadeEscort(Unit u)
        {
            float nearest = float.PositiveInfinity;
            foreach (Unit guard in Nearby(u.Pos, BrigadeEscortRange))
            {
                if (guard.Owner != u.Owner || guard.Def.Id != "1.heavy2" || !BrigadeReady(guard)) continue;
                float distance = (u.Pos - guard.Pos).sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance;
                u.BrigadeGuard = guard.Id;
            }
        }

        float BrigadeProtection(Unit u, float damage, int attacker, int owner)
        {
            if (u.BrigadeGuard == 0 || owner < 0 || Allies(u.Owner, owner)) return damage;
            Unit guard = Get(u.BrigadeGuard);
            if (guard == null || guard.Owner != u.Owner || !BrigadeReady(guard) || guard.Def.Id != "1.heavy2" ||
                (guard.Pos - u.Pos).sqrMagnitude > BrigadeEscortRange * BrigadeEscortRange) return damage;
            float shared = Mathf.Min(guard.HP, damage * .4f);
            CombatDamage(guard, shared, attacker, owner);
            return damage - shared;
        }

        bool BrigadeCutwater(Unit site)
        {
            foreach (Unit ship in Nearby(site.Pos, 26))
                if (ship.Owner == site.Owner && ship.Def.Id == "1.destroyer2" && BrigadeReady(ship) &&
                    ship.Layer != Layer.Sub && Map.Height(ship.Pos) < 0) return true;
            return false;
        }

        static bool BrigadeEchoSource(Unit jammer, Unit other) => other != jammer &&
            other.Owner == jammer.Owner && BrigadeReady(other) && !other.Def.Building &&
            other.Layer is Layer.Land or Layer.Hover or Layer.Amphibious;

        internal string BrigadeStatus(Unit u)
        {
            if (!Doctrines || u == null || u.Def.Faction != 1 || !u.Ready) return "";
            if (u.BrigadeGuard != 0) return u.BrigadePack ? "Pack · Guarded" : "Guarded by Ghost Ram";
            if (u.Role == Role.Engineer && industryByActor.TryGetValue(u.Id, out var job) &&
                job.Kind == IndustryTask.Foundation && job.Site.Def.Id == "1.cell")
                return job.Coastal ? "Cutwater · +50% build speed" : "Building Brood Cell";
            return u.Def.Id switch
            {
                "1.scout1" when UnitClasses => u.BrigadeAnchored ? "Relay · +50% production" : "Auto relay · 300 m",
                "1.cell" when UnitClasses => u.BrigadeRelay == 2 ? "Relay · +50% production" :
                    u.BrigadeRelay == 1 ? "Autonomous production" : "Offline",
                "1.heavy2" when UnitClasses => "Auto guard · T1 within 120 m",
                "1.mobilejammer2" when UnitClasses => u.BrigadeAnchored ? "Mirroring formation" : "Auto decoys · 140 m",
                "1.airscout3" when UnitClasses => u.BrigadeAnchored ? "Relay active · 900 m" : "Relay on cruise",
                "1.missile4" when UnitClasses => u.BrigadeRelay == 2 ? "All Cells · +50% production" : "Offline",
                "1.scout1" => u.BrigadeAnchored ? "Anchored · Short sight" : "Stop near a Cell to link",
                "1.cell" => u.BrigadeRelay == 2 ? "Linked · +50% production" :
                    u.BrigadeRelay == 1 ? "Linked" : "No link · Stop a Latch nearby",
                "1.tank1" => u.BrigadePack ? "Pack · +20% damage" : "Needs a trio",
                "1.heavy2" => "Guard · Moving T1 units",
                "1.mobilejammer2" => u.BrigadeAnchored ? "Projecting formation" : "Park beside a formation",
                "1.destroyer2" => u.Layer != Layer.Sub && Map.Height(u.Pos) < 0 ?
                    "Nearby Cell build · +50%" : "Surface offshore to assist",
                "1.heavy3" => "Needlebacks aboard · " + u.Cargo.Count + "/3",
                "1.airscout3" => u.BrigadeAnchored ? "Relaying · 900 m" : "Patrol to relay",
                "1.missile4" => u.BrigadeRelay == 2 ? "Coordinating linked Cells" : "Station trios at two linked Cells",
                _ => ""
            };
        }
    }
}
