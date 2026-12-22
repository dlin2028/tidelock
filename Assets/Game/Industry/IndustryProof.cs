using System;
using UnityEngine;

namespace Tide
{
    public static class IndustryProof
    {
        public static void Run()
        {
            StreamingConstruction();
            ProductionAndTech();
            LandLaunches();
            AirFactoryEngineers();
            RampTraffic();
            EnclosedFactories();
            FactoryAtMapEdge();
            ConstructionDuringLaunch();
            NavalLaunches();
            LayoutAndPower();
            SalvageAndCapture();
            EnhancementsAndOrdnance();
        }

        static void StreamingConstruction()
        {
            using var w = TestWorld();
            w.Config.Income = 0;
            var p = w.Players[0];
            p.Mass = 8;
            p.Energy = 1000;
            var engineer = w.Find(0, Role.Engineer);
            var builder = w.Add(engineer, 0, new Vector2(62, 65));
            var assistant = w.Add(engineer, 1, new Vector2(65, 72));
            var generator = w.Find(0, Role.Generator);
            var site = new Vector2(70, 65);
            float buildTicks = generator.Work / (engineer.Power * World.Dt);
            int fundedTicks = Mathf.CeilToInt(buildTicks * p.Mass / generator.Mass);
            Issue(w, builder, ActionKind.Build, text: generator.Id, pos: site);
            Step(w, fundedTicks + 2);
            var foundation = w.Get(builder.First?.Target ?? 0);
            Check(foundation != null && foundation.Progress > 0 && foundation.Progress < .25f,
                "construction starts below total price and advances only while budget lasts");
            Check(p.Mass < .001f && p.Efficiency < .01f, "the streaming shortfall is visible in efficiency");
            float paid = foundation.Progress;

            Issue(w, foundation, ActionKind.Pause);
            p.Mass = 500;
            Step(w, 5);
            Check(Mathf.Abs(foundation.Progress - paid) < .001f, "pausing preserves invested work");
            Issue(w, foundation, ActionKind.Pause);
            Issue(w, assistant, ActionKind.Assist, target: foundation.Id);
            w.Remove(builder);
            Step(w, Mathf.CeilToInt(buildTicks));
            Check(foundation.Ready && p.Built == 1 && assistant.First?.Kind == ActionKind.Assist,
                "an allied assistant completes an orphaned project using the owner's resources");
        }

        static void ProductionAndTech()
        {
            using var w = TestWorld();
            var p = w.Players[0];
            p.Mass = 1200;
            p.Energy = 6000;
            var yard = w.Add(w.Find(0, Role.Factory, 1, Branch.Land), 0, new Vector2(72, 75));
            var tank = w.Find(0, Role.Tank, 1, Branch.Land);
            var point = new Vector2(96, 92);
            Issue(w, yard, ActionKind.Rally, pos: point);
            Issue(w, yard, ActionKind.Train, text: tank.Id);
            Issue(w, yard, ActionKind.Repeat);
            Step(w, 8);
            float paid = yard.Project;
            Check(paid > 0 && paid < 1, "a factory accumulates normalized production work");
            Issue(w, yard, ActionKind.Upgrade);
            Check(yard.Upgrade == yard.Def.Upgrade && yard.Project == 0, "an upgrade suspends the production slot");
            Step(w, 3);
            Issue(w, yard, ActionKind.RemoveProduction, value: -1);
            Check(yard.Upgrade.Length == 0 && yard.Project == paid, "cancelling upgrade restores paid production work");
            Unit rallying = null;
            int productionTicks = Mathf.CeilToInt(tank.Work / (yard.Def.Power * World.Dt));
            for (int i = 0; i < productionTicks && rallying == null; i++)
            {
                w.Step(null);
                foreach (var unit in w.Units)
                    if (unit.Def == tank && unit.Owner == 0)
                    {
                        rallying = unit;
                        break;
                    }
            }
            Check(rallying != null && rallying.First?.Kind == ActionKind.Move && rallying.First.Pos == point
                && yard.Queue.Count == 1 && yard.Queue[0] == tank.Id, "production inherits rally and repeats input");
            Check(!w.CanUpgrade(yard, yard.Def.SupportUpgrade), "support conversion requires branch HQ");
            var supportSpec = w.Specs[yard.Def.SupportUpgrade];
            var hq = w.Add(w.Specs[yard.Def.Upgrade], 1, new Vector2(122, 77));
            Check(w.CanUpgrade(yard, supportSpec.Id), "an allied matching branch HQ unlocks support conversion");
            var support = w.Add(supportSpec, 0, new Vector2(100, 65));
            var engineer = w.Find(0, Role.Engineer, 2, Branch.Land);
            Check(w.CanMake(support, engineer), "an operating HQ unlocks higher-tier output");
            Issue(w, support, ActionKind.Train, text: engineer.Id);
            Step(w, 2);
            paid = support.Project;
            w.Remove(hq);
            Step(w, 4);
            Check(!w.CanMake(support, engineer) && w.CanMake(support, tank)
                && support.Project == paid && support.Queue.Count == 1, "HQ destruction stalls high-tier queue and preserves work");
        }

        static void LandLaunches()
        {
            foreach (bool rear in new[] { false, true })
            {
                using var w = TestWorld(slope: rear ? .05f : 0);
                var yard = w.Add(rear ? w.Specs["0.bastion4"] : w.Specs["0.land1"], 0, new Vector2(100, 100));
                yard.Facing = yard.PrevFacing = 90;
                Vector2 forward = rear ? Vector2.left : Vector2.right;
                var tank = w.Specs["0.tank1"];
                var rally = yard.Pos + Vector2.up * 25;
                Issue(w, yard, ActionKind.Rally, pos: rally);
                Issue(w, yard, ActionKind.Train, text: tank.Id);
                yard.Project = 1;
                w.Step(null);
                var unit = w.Units.Find(u => u.Def == tank);
                Check(unit?.Launch?.Ramp != null, "a vehicle starts on the factory deck");
                var launch = unit.Launch;
                var ramp = launch.Ramp.Value;
                if (rear) Issue(w, yard, ActionKind.Move, pos: yard.Pos + Vector2.up * 35);
                bool crossed = false;
                for (int i = 0; i < launch.Ticks; i++)
                {
                    w.Step(null);
                    Vector2 offset = unit.Pos - yard.Pos;
                    float along = ramp.Along(unit.Pos);
                    if (along > 0 && along < ramp.Run) crossed = true;
                    float expected = along >= ramp.Run ? w.Map.Height(unit.Pos) :
                        Mathf.Lerp(launch.Deck, w.Map.Height(ramp.Foot), along / ramp.Run);
                    Check(Mathf.Abs(offset.y) < .001f && Vector2.Dot(unit.Pos - unit.Prev, forward) > 0 &&
                        Mathf.Abs(unit.Y - expected) < .001f, "the vehicle follows the deck and ramp centerline through touchdown");
                }
                Check(crossed && ramp.Along(unit.Pos) >= ramp.Run + tank.Radius && unit.First?.Pos == rally,
                    "the entire vehicle clears the ramp before turning toward its rally point");
                w.Step(null);
                Check(unit.Launch == null, "normal steering resumes once the vehicle is clear");
            }
        }

        static void AirFactoryEngineers()
        {
            for (int faction = 0; faction < 4; faction++)
            for (int tier = 1; tier <= 3; tier++)
            {
                using var w = TestWorld(slope: .04f);
                var engineer = w.Find(faction, Role.Engineer, tier, Branch.Land);
                var carrier = w.Add(w.Specs[$"{faction}.carrier3"], 0, new Vector2(45, 45));
                Check(!w.CanMake(carrier, engineer), "a carrier has no ground ramp");
                Unit support = null;
                if (tier > 1)
                {
                    support = w.Add(w.Specs[$"{faction}.air{tier}support"], 0, new Vector2(60, 80));
                    w.Add(w.Find(faction, Role.Factory, tier, Branch.Land), 0, new Vector2(60, 120));
                    Check(!w.CanMake(support, engineer), "a land HQ cannot unlock an air support factory");
                }
                var yard = w.Add(w.Find(faction, Role.Factory, tier, Branch.Air), 0, new Vector2(100, 100));
                if (support != null) Check(w.CanMake(support, engineer), "an air HQ unlocks shared engineers");
                yard.Facing = yard.PrevFacing = 90;
                Check(engineer == w.Find(faction, Role.Engineer, tier, Branch.Air) && w.CanMake(yard, engineer)
                    && !w.CanMake(yard, w.Find(faction, Role.Tank)), "air factories share only the regular engineer");
                var plane = w.Specs[$"{faction}.fighter1"];
                Issue(w, yard, ActionKind.Train, text: engineer.Id);
                Issue(w, yard, ActionKind.Train, text: plane.Id);
                Issue(w, yard, ActionKind.Train, text: engineer.Id);
                yard.Project = 1;
                w.Step(null);
                var worker = w.Get(yard.RampUnitId);
                Check(worker?.Def == engineer && worker.Launch?.Ramp != null &&
                    Mathf.Abs(worker.Y - yard.Y - FactoryRamp.Runway * yard.Def.Radius) < .001f,
                    "the regular engineer starts flush with the runway");
                var launch = worker.Launch;
                var ramp = launch.Ramp.Value;
                bool descended = false;
                for (int i = 0; i < launch.Ticks; i++)
                {
                    w.Step(null);
                    float along = ramp.Along(worker.Pos);
                    if (along > 0 && along < ramp.Run) descended = true;
                    float height = along >= ramp.Run ? w.Map.Height(worker.Pos) + worker.Def.HoverClearance :
                        Mathf.Lerp(launch.Deck, ramp.Ground, along / ramp.Run);
                    Check(yard.Queue.Count == 2 && yard.Project == 0 && Mathf.Abs(worker.Y - height) < .001f,
                        "the engineer follows the ramp before aircraft assembly begins");
                }
                Check(descended && ramp.Along(worker.Pos) >= ramp.Run, "the engineer clears the ramp");
                yard.Project = 1;
                w.Step(null);
                var fighter = w.Units.Find(u => u.Def == plane);
                Check(worker.Launch == null && fighter?.Launch != null && fighter.Launch.Ramp == null &&
                    fighter.Y > launch.Deck && yard.RampUnitId == 0, "aircraft retain takeoff clearance");
                Step(w, fighter.Launch.Ticks);
                Check(yard.Queue.Count == 1 && yard.Project == 0 && fighter.Y > launch.Deck,
                    "ground construction waits for takeoff");
                w.Remove(worker);
                yard.Project = 1;
                w.Step(null);
                Check(w.Get(yard.RampUnitId)?.Def == engineer && yard.Queue.Count == 0,
                    "the runway returns to ground production");
            }
        }

        static void RampTraffic()
        {
            using var w = TestWorld();
            var yard = w.Add(w.Specs["0.land1"], 0, new Vector2(100, 100));
            var tank = w.Specs["0.tank1"];
            var blocker = w.Add(w.Specs["0.scout1"], 0, yard.Pos + Vector2.up * 5.6f);
            blocker.Paused = true;
            Issue(w, yard, ActionKind.Train, text: tank.Id);
            yard.Project = 1;
            Step(w, 12);
            Check(yard.Project == 1 && yard.Queue.Count == 1 && !w.Units.Exists(u => u.Def == tank),
                "a blocked ramp holds paid production instead of sending it out through a wall");
            blocker.Paused = false;
            for (int i = 0; i < 40 && yard.Queue.Count > 0; i++) w.Step(null);
            Unit unit = w.Units.Find(u => u.Def == tank);
            Check(unit?.Launch?.Ramp is FactoryRamp track && track.DistanceSquared(blocker.Pos) >=
                blocker.Def.Radius * blocker.Def.Radius,
                "idle friendly traffic yields beside the ramp");

            var cross = w.Add(tank, 0, unit.Goal);
            cross.Paused = true;
            Step(w, unit.Launch.Ticks + 3);
            Check(unit.Launch != null && unit.Pos == unit.Prev && unit.Velocity == Vector2.zero &&
                yard.DoorOpenUntil >= w.Tick && Vector2.Distance(unit.Pos, cross.Pos) >= 2 * tank.Radius,
                "new traffic stops a departure without overlap or ramp retraction");
            w.Remove(cross);
            var first = unit.Pos;
            w.Step(null);
            Check(unit.Pos.y > first.y && (unit.Pos - first).magnitude < tank.Speed * World.Dt * 1.1f,
                "a stopped vehicle resumes from its position without jumping ahead");
            Step(w, 40);
            Check(unit.Launch == null && yard.Queue.Count == 0, "the cleared exit completes exactly one launch");

            w.Remove(blocker);
            for (int i = 0; i < 4; i++)
            {
                Issue(w, yard, ActionKind.Train, text: tank.Id);
                yard.Project = 1;
                for (int j = 0; j < 100 && yard.Queue.Count > 0; j++) w.Step(null);
                Check(yard.Queue.Count == 0, "successive vehicles without rally orders make room for the next one");
            }
            Unit last = w.Get(yard.RampUnitId);
            var ramp = last.Launch.Ramp.Value;
            var scout = w.Add(w.Specs["0.scout1"], 0, ramp.Foot + Vector2.left * 7);
            scout.Facing = scout.PrevFacing = 90;
            Issue(w, scout, ActionKind.Move, pos: ramp.Foot + Vector2.right * 7);
            for (int i = 0; i < last.Launch.Ticks; i++)
            {
                w.Step(null);
                Check(ramp.DistanceSquared(scout.Pos) >= scout.Def.Radius * scout.Def.Radius &&
                    Vector2.Distance(last.Pos, scout.Pos) >= tank.Radius + scout.Def.Radius,
                    "cross traffic stays clear of the ramp and departing vehicle");
            }
            Step(w, 90);
            Check(last.Launch == null && scout.Pos.x > yard.Pos.x, "traffic passes the factory after rollout");
        }

        static void EnclosedFactories()
        {
            foreach (var (branch, product) in new[] {
                (Branch.Land, "0.tank1"), (Branch.Air, "0.engineer1"), (Branch.Naval, "0.frigate1") })
            {
                using var w = TestWorld(branch == Branch.Naval ? -20 : 2);
                var yard = w.Add(w.Find(0, Role.Factory, 1, branch), 0, new Vector2(130, 130));
                var plan = w.Specs[product];
                var rally = yard.Pos + Vector2.right * 40;
                Issue(w, yard, ActionKind.Rally, pos: rally);
                Issue(w, yard, ActionKind.Train, text: plan.Id);
                Issue(w, yard, ActionKind.Repeat);

                // Build a solid ring after the factory has already chosen its exit.
                float width = 2 * yard.Def.Radius;
                for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                {
                    if (x == 0 && y == 0) continue;
                    var site = yard.Pos + new Vector2(x, y) * width;
                    Check(w.CanPlace(yard.Def, site), "factories can still share a full edge");
                    w.Add(yard.Def, 0, site, .5f);
                }

                for (int i = 1; i <= 2; i++)
                {
                    yard.Project = 1;
                    w.Step(null);
                    var unit = w.Units.FindLast(u => u.Def == plan);
                    Check(unit != null && w.Players[0].Built == i && yard.Project == 0 &&
                        yard.Queue.Count == 1 && yard.Queue[0] == plan.Id,
                        $"an enclosed {branch} factory completes exactly one unit per paid order");
                    Check(unit.Pos.x >= yard.Pos.x + 1.5f * width + plan.Radius &&
                        w.Map.Pass(unit.Pos, plan.Layer, plan.Radius) && unit.First?.Pos == rally &&
                        unit.First.Origin == unit.Pos && unit.Prev == unit.Pos,
                        $"{branch} production deploys in open space toward the rally without crossing buildings");
                    foreach (var other in w.Units)
                        if (other != unit && other.Def == plan)
                            Check(Vector2.Distance(unit.Pos, other.Pos) >= 2 * plan.Radius, "deployments do not stack");
                }
                var first = w.Units.Find(u => u.Def == plan);
                Step(w, 60);
                Check(first.Pos.x > yard.Pos.x + 1.5f * width + 2 * plan.Radius, "reinforcements can leave the base");
            }
        }

        static void FactoryAtMapEdge()
        {
            using var w = TestWorld();
            var site = new Vector2(130, w.Size - 4);
            var factory = w.Specs["0.land1"];
            var tank = w.Specs["0.tank1"];
            foreach (var side in new[] { Vector2.left, Vector2.right, Vector2.down })
                w.Add(factory, 0, site + side * (2 * factory.Radius));
            var yard = w.Add(factory, 0, site);
            Issue(w, yard, ActionKind.Train, text: tank.Id);
            yard.Project = 1;
            w.Step(null);
            var unit = w.Units.Find(u => u.Def == tank);
            Check(unit != null && w.Map.Pass(unit.Pos, tank.Layer, tank.Radius) && yard.Queue.Count == 0,
                "a factory built last against the edge deploys on the map without a rally point");
        }

        static void ConstructionDuringLaunch()
        {
            foreach (int version in new[] { Tape.FactoryDeploymentVersion - 1, Tape.CurrentVersion })
            {
                using var w = TestWorld(version: version);
                var yard = w.Add(w.Specs["0.land1"], 0, new Vector2(130, 130));
                var generator = w.Specs["0.gen1"];
                var tank = w.Specs["0.tank1"];
                Vector2 site = yard.Pos + Vector2.up * w.SiteSpacing(yard.Def, generator);
                bool legacy = version < Tape.FactoryDeploymentVersion;
                Check(w.CanPlace(generator, site), "an idle factory does not reserve a building site");
                Issue(w, yard, ActionKind.Rally, pos: yard.Pos + Vector2.up * 35);
                Issue(w, yard, ActionKind.Train, text: tank.Id);
                yard.Project = 1;
                w.Step(null);
                Check(w.Get(yard.RampUnitId)?.Launch?.Ramp != null && w.CanPlace(generator, site) == legacy,
                    "a foundation cannot cut off a vehicle already on the ramp");
                Step(w, 70);
                Check(w.CanPlace(generator, site), "the building site is released after rollout");
                w.Add(generator, 0, site);
                Issue(w, yard, ActionKind.Train, text: tank.Id);
                yard.Project = 1;
                w.Step(null);
                Check(legacy ? yard.Project == 1 && yard.Queue.Count == 1 && w.Players[0].Built == 1 :
                    yard.Project == 0 && yard.Queue.Count == 0 && w.Players[0].Built == 2,
                    "only older recordings wait for the generator to be removed");
            }
        }

        static void NavalLaunches()
        {
            for (int faction = 0; faction < 4; faction++)
            for (int tier = 1; tier <= 3; tier++)
            {
                using var w = TestWorld(-20);
                var engineer = w.Find(faction, Role.Engineer, tier, Branch.Land);
                var yard = w.Add(w.Find(faction, Role.Factory, tier, Branch.Naval), 0, new Vector2(112, 90));
                Check(w.Find(faction, Role.Engineer, tier, Branch.Naval) == engineer && w.CanMake(yard, engineer)
                    && !w.CanMake(yard, w.Find(faction, Role.Tank)), "shipyards share the regular engineer");
                Issue(w, yard, ActionKind.Train, text: engineer.Id);
                yard.Project = 1;
                w.Step(null);
                var worker = w.Units.Find(u => u.Def == engineer);
                Check(worker?.Launch != null && worker.Launch.Ramp == null && Mathf.Abs(worker.Y) < 1,
                    "shipyard engineers launch at the surface");
                Step(w, worker.Launch.Ticks + 1);
                Check(worker.Launch == null && worker.Y >= 0 && worker.Y < 1 &&
                    Vector2.Distance(yard.Pos, worker.Pos) >= yard.Def.Radius + engineer.Radius,
                    "shipyard engineers clear the slipway and stay afloat in deep water");
            }

            foreach (var (tier, id, length) in new[]
                     { (1, "frigate1", 2.6f), (2, "destroyer2", 7.8f), (3, "battleship3", 26f) })
            {
                using var w = TestWorld(-20);
                for (int faction = 0; faction < 4; faction++)
                    Check(Mathf.Abs(w.Specs[$"{faction}.{id}"].HullLength - length) < .001f,
                        $"faction {faction} tier {tier} has the intended waterline length");

                var yard = w.Add(w.Find(0, Role.Factory, tier, Branch.Naval), 0, new Vector2(112, 90));
                var ship = w.Specs["0." + id];
                w.Players[0].Mass = 1000;
                w.Players[0].Energy = 6000;
                Issue(w, yard, ActionKind.Train, text: ship.Id);
                yard.Project = .99999f;
                Step(w, 2);
                Unit departing = null;
                foreach (var unit in w.Units)
                    if (unit.Def == ship) departing = unit;
                Check(departing?.Launch != null, $"tier {tier} ship leaves its slipway");
                Step(w, departing.Launch.Ticks + 1);
                Check(departing.Launch == null && Vector2.Distance(yard.Pos, departing.Pos) >=
                    yard.Def.Radius + length * .5f, $"tier {tier} stern clears the shipyard");
            }
        }

        static void LayoutAndPower()
        {
            using var w = TestWorld();
            var extractor = w.Find(0, Role.Extractor);
            var deposit = w.Map.Deposits[0].Pos;
            Check(w.Snap(extractor, deposit + Vector2.right * 4) == deposit
                && w.CanPlace(extractor, deposit) && !w.CanPlace(extractor, deposit + Vector2.right * 6),
                "mass construction snaps to and requires a fixed deposit");
            var mex = w.Add(extractor, 0, deposit);
            var stockpile = w.Find(0, Role.MassStorage);
            var storePosition = w.Snap(stockpile, deposit + new Vector2(w.SiteSpacing(extractor, stockpile) + .16f, .11f));
            Check(w.CanPlace(stockpile, storePosition), "a storage building snaps to an off-grid deposit's edge");
            var store = w.Add(stockpile, 1, storePosition);
            var generator = w.Find(0, Role.Generator);
            var plant = w.Add(generator, 0, new Vector2(70, 65));
            var factory = w.Find(0, Role.Factory, 1, Branch.Land);
            var yard = w.Add(factory, 0, plant.Pos + Vector2.up * w.SiteSpacing(generator, factory));
            var radar = w.Add(w.Find(0, Role.Radar, 1), 2, new Vector2(202, 201));
            var p = w.Players[0];
            p.Mass = 9000;
            w.Step(null);
            Check(w.AdjacencyEdge(mex, store) > 0 && mex.MassBonus > 0 && yard.DiscountEnergy > 0,
                "shared edges raise extractor income and lower adjacent industrial energy cost");
            Check(w.Players[1].Mass > 0 && w.Players[2].Mass == 0 && p.Mass == p.MassCap,
                "automatic resource overflow fills eligible ally storage");
            Check(!radar.Powered, "energy shortage turns off active intelligence");
            w.Add(w.Find(0, Role.Generator, 2), 2, new Vector2(194, 201));
            w.Step(null);
            Check(radar.Powered, "intelligence recovers when power returns");
            Issue(w, radar, ActionKind.Toggle);
            w.Step(null);
            Check(!radar.Powered && w.Players[2].EnergySpend == 0, "turning off a consumer stops its upkeep");
        }

        static void SalvageAndCapture()
        {
            using var w = TestWorld();
            var engineer = w.Add(w.Find(0, Role.Engineer), 0, new Vector2(65, 65));
            var wreck = w.Add(w.Find(-1, Role.Wreck), -1, new Vector2(71, 65));
            wreck.Salvage = 18;
            wreck.SalvageEnergy = 10;
            Issue(w, engineer, ActionKind.AreaReclaim, value: 8, pos: wreck.Pos);
            Step(w, 65);
            Check(wreck.Dead && Mathf.Abs(w.Players[0].Reclaimed - 18) < .02f
                && Mathf.Abs(w.Players[0].Energy - 10) < .02f, "area reclaim recovers mass and energy without creating another wreck");
            var store = w.Add(w.Find(1, Role.MassStorage), 2, new Vector2(73, 65));
            Issue(w, engineer, ActionKind.Capture, target: store.Id);
            Step(w, 170);
            Check(store.Owner == 2 && store.Capture > 0 && store.Capture < 1, "capture takes sustained work");
            Step(w, 250);
            Check(store.Owner == 0 && store.Def.Faction == 1 && store.Capture == 0,
                "capture transfers the original faction blueprint and clears capture progress");
        }

        static void EnhancementsAndOrdnance()
        {
            using var w = TestWorld();
            var p = w.Players[0];
            p.Mass = 1200;
            p.Energy = 7000;
            var commander = w.Add(w.Find(0, Role.Commander), 0, new Vector2(60, 65));
            var higher = w.Find(0, Role.Generator, 3);
            Check(!w.CanMake(commander, higher) && w.CanEnhance(commander, Enhancement.Engineering),
                "engineering is initially available and higher-tier structures are gated");
            Issue(w, commander, ActionKind.Enhance, value: (int)Enhancement.Engineering);
            w.Add(w.Specs["0.gen2"], 0, new Vector2(120, 120));
            w.Add(w.Specs["0.mex1"], 0, new Vector2(100, 120));
            Step(w, 1020);
            Check(commander.Has(Enhancement.Engineering) && w.CanMake(commander, w.Specs["0.gen2"])
                && !w.CanMake(commander, higher) && w.CanEnhance(commander, Enhancement.Industry),
                "T2 engineering unlocks T2 construction and the T3 upgrade");
            Issue(w, commander, ActionKind.RemoveEnhancement, value: (int)Enhancement.Engineering);
            Check(!commander.Has(Enhancement.Engineering) && !w.CanMake(commander, higher)
                && !w.CanEnhance(commander, Enhancement.Industry), "T3 engineering requires the T2 upgrade");

            commander.Enhancements.Add(Enhancement.Missile);
            p.Mass = 450;
            p.Energy = 5000;
            Issue(w, commander, ActionKind.Ammo);
            Check(commander.Queue.Count == 1 && w.AmmoCapacity(commander) == 1,
                "a tactical enhancement exposes ammunition production");
            Step(w, 710);
            Check(commander.Ammo == 1 && commander.Queue.Count == 0, "ammunition takes work and enters ordnance inventory");
        }

        static World TestWorld(float elevation = 2, float slope = 0, int version = Tape.CurrentVersion)
        {
            const int resolution = 21;
            var map = new CustomMap
            {
                Size = 250, Resolution = resolution, Heights = new float[resolution * resolution],
                Starts = new[] { new Vector2(38, 42), new Vector2(42, 205), new Vector2(205, 42) },
                Deposits = new[] { new Deposit { Pos = new Vector2(80.37f, 88.21f), Kind = DepositKind.Mass } },
                Rocks = Array.Empty<Vector2>(), Trees = Array.Empty<Vector2>(), Ruins = Array.Empty<Vector2>()
            };
            for (int i = 0; i < map.Heights.Length; i++)
                map.Heights[i] = elevation + slope * (i % resolution) * map.Size / (resolution - 1);
            var w = new World(new Setup
            {
                Map = MapKind.Custom, Custom = JsonUtility.ToJson(map), Army = 0, Mode = Rule.Sandbox,
                Fog = false, StartMass = 0, StartEnergy = 0,
                Seats = new[] { new Seat(), new Seat { Spawn = 1 }, new Seat { Spawn = 2, Team = 1, Faction = 1 } }
            }, version);
            foreach (var unit in w.Units)
                w.Remove(unit);
            return w;
        }

        static void Issue(World world, Unit actor, ActionKind kind, int value = 0, int target = 0,
            string text = "", Vector2 pos = default)
        {
            world.Issue(new Command
            {
                Player = actor.Owner, Kind = kind, Ids = new[] { actor.Id }, Value = value,
                Target = target, Text = text, Pos = pos
            });
        }

        static void Step(World world, int ticks)
        {
            for (int i = 0; i < ticks; i++)
                world.Step(null);
        }

        static void Check(bool condition, string requirement)
        {
            if (!condition)
                throw new InvalidOperationException("Industry proof failed: " + requirement);
        }
    }
}
