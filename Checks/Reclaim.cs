using System;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Tide
{
    public static class Reclaim
    {
        public static void Run()
        {
            BattleDebris();
            Hulls();
            Sinking();
            WreckPoses();
            RecoverMovingWrecks();
            FinalCollapse();
            SalvageCrew();
            ManualAndArea();
            Rebuild();
            Overlay();
            ContestedField();
            ResourceBudget();
            FactoryAssistance();
            ExperimentalWork();
            LargeCrew();
            CommanderAssistance();
            RelocateAndResume();
        }

        static void BattleDebris()
        {
            using var world = Match();
            var tank = Actor(world, Role.Tank, new Vector2(54, 64));
            var structure = Actor(world, Role.Generator, new Vector2(90, 64));
            var ship = Actor(world, Role.Frigate, new Vector2(194, 64));
            foreach (var unit in new[] { tank, structure, ship })
                Issue(world, unit, ActionKind.SelfDestruct);
            var tankWreck = At(world, Role.Wreck, tank.Pos);
            var structureWreck = At(world, Role.Wreck, structure.Pos);
            var shipWreck = At(world, Role.Wreck, ship.Pos);
            Test.Check("05.01", tank.Dead && tankWreck?.Salvage > 0 && tankWreck.SalvageEnergy == 0 && Close(tankWreck.Salvage, tank.Def.Mass * .81f),
                $"Tank destruction left {tankWreck?.Salvage:F1} mass and {tankWreck?.SalvageEnergy:F1} energy in wreckage");
            Test.Check("05.02", structure.Dead && structureWreck?.Salvage > 0,
                $"Generator destruction left {structureWreck?.Salvage:F1} mass in wreckage");
            Test.Check("05.03", ship.Dead && shipWreck?.Salvage > 0 && shipWreck.Y < 0 && Close(shipWreck.Y, world.Map.Height(ship.Pos)),
                $"Frigate wreckage held {shipWreck?.Salvage:F1} mass at {-shipWreck?.Y * 10:F0} m depth");

            var gun = Actor(world, Role.Artillery, new Vector2(116, 64));
            Issue(world, gun, ActionKind.Ground, point: structure.Pos);
            Until(world, () => structureWreck?.Dead == true, 650);
            Test.Check("05.16", structureWreck?.Dead == true && At(world, Role.Wreck, structure.Pos) == null,
                $"Ordered ground fire at generator wreck and left {world.Units.Count(u => !u.Dead && u.Role == Role.Wreck && u.Pos == structure.Pos)} wrecks there");
        }

        static void Hulls()
        {
            using var world = Match();
            int count = 0, shots = 0, planes = 0;
            var designs = world.Specs.Values.Where(d => !d.Debris).ToArray();
            foreach (var spec in designs)
            {
                var unit = world.Add(spec, 0, new Vector2(74, 64));
                unit.Facing = 93;
                unit.Velocity = new Vector2(8, 2);
                world.Kill(unit);
                Unit wreck = world.Units.Find(u => !u.Dead && u.Ruin?.Id == unit.Id);
                var ruin = wreck?.Ruin;
                float recovery = spec.Role == Role.Commander ? 0 : (spec.Tier switch { 1 => .81f, 2 => .72f, 3 => .63f, _ => .54f }) *
                    (unit.Layer == Layer.Air ? .5f : unit.Layer is Layer.Naval or Layer.Sub ? .6f : 1);
                if (ruin != null && ruin == world.Flashes.Last().Ruin && ruin.Def == spec && ruin.Id == unit.Id
                    && ruin.Facing == unit.Facing && ruin.Tick == world.Tick && ruin.Settle > ruin.Drop
                    && ruin.Center(0) == ruin.Start && ruin.Center(ruin.Settle) == ruin.Land && wreck.Owner == -1
                    && ruin.Land == new Vector3(wreck.Pos.x, wreck.Y, wreck.Pos.y)
                    && (!spec.Building && spec.Role != Role.Commander && spec.Role != Role.Walker || wreck.Pos == unit.Pos)
                    && (spec.Role != Role.Tank || wreck.Pos.x > unit.Pos.x && wreck.Pos.y > unit.Pos.y)
                    && Close(wreck.Salvage, spec.Mass * recovery) && wreck.SalvageEnergy == 0)
                    count++;
                if (spec.Layer == Layer.Air && ruin != null && ruin.Drop > 0 && Close(ruin.Center(0).y, unit.Y)
                    && ruin.Center(.5f * ruin.Drop).y > ruin.Land.y && ruin.Center(.5f * ruin.Drop).y < unit.Y
                    && Close(ruin.Impact.x, unit.Pos.x + unit.Velocity.x * ruin.Drop)
                    && Close(ruin.Impact.z, unit.Pos.y + unit.Velocity.y * ruin.Drop)
                    && ruin.Land.x > ruin.Impact.x && ruin.Land.z > ruin.Impact.z)
                    planes++;
                shots += spec.Guns.Count(gun => Spectacle.Force(gun, spec) > 0 && Spectacle.Force(gun, spec) <= 1);
                if (wreck != null) world.Remove(wreck);
            }
            Test.Check("05.01", count == designs.Length && count > 0 && planes == designs.Count(s => s.Layer == Layer.Air)
                && shots == designs.Sum(s => s.Guns.Length),
                $"{count}/{designs.Length} designs matched wreckage rules. {planes} aircraft descended. {shots} firing profiles had a visual intensity.");
        }

        static void Sinking()
        {
            using var world = Match();
            foreach (Role role in new[] { Role.Frigate, Role.Submarine, Role.Fighter })
            {
                var unit = Actor(world, role, new Vector2(185, 64));
                Step(world, 4);
                unit.Velocity = Vector2.right * unit.Def.Speed;
                world.Kill(unit);
                var wreck = world.Units.Find(u => u.Ruin?.Id == unit.Id);
                var ruin = wreck.Ruin;
                Vector3 middle = ruin.Center((ruin.SinkStart + ruin.Settle) * .5f);
                bool contact = role == Role.Fighter ? ruin.Drop > 0 && Close(ruin.Impact.y, 0) :
                    ruin.Drop == 0 && Close(ruin.Impact.y, role == Role.Frigate ? 0 : unit.Y);
                Test.Check("05.03", contact && ruin.Sinks && ruin.Center(ruin.Drop) == ruin.Impact &&
                    middle.y < ruin.Impact.y && middle.y > wreck.Y && middle.x > ruin.Impact.x &&
                    ruin.Center(ruin.Settle) == new Vector3(wreck.Pos.x, -8, wreck.Pos.y) && Close(wreck.Y, -8) &&
                    (role != Role.Frigate || ruin.Settle >= 4 && ruin.SinkStart > 0) &&
                    (role != Role.Submarine || ruin.Start.y < -1),
                    $"{role} sank from y={ruin.Impact.y:F1} through {middle.y:F1} to {wreck.Y:F1} in {ruin.Settle - ruin.Drop:F2}s, coasting {wreck.Pos.x - ruin.Impact.x:F1} after contact.");
            }
        }

        static void WreckPoses()
        {
            using var world = Match();
            using var fleet = new Fleet(world);
            var host = new GameObject("Wreck poses");
            host.SetActive(false);
            try
            {
                var game = host.AddComponent<Game>();
                game.W = world;
                var camera = host.AddComponent<Camera>();
                camera.orthographic = true;
                camera.pixelRect = new Rect(0, 0, 1200, 1000);
                foreach (string id in new[] { "0.frigate1", "2.battleship3", "1.destroyer2", "0.tank1", "0.turret1" })
                {
                    var spec = world.Specs[id];
                    var unit = world.Add(spec, 0, new Vector2(spec.HullLength > 0 ? 185 : 70, 64));
                    Step(world, 4);
                    camera.orthographicSize = id == "2.battleship3" ? 18 : camera.pixelHeight * spec.Radius / 20;
                    fleet.CheckWreckPose(game, camera, unit);
                }
                var unseen = Actor(world, Role.Tank, new Vector2(90, 64));
                fleet.CheckWreckPose(game, camera, unseen, offscreen: true);
            }
            finally { UnityEngine.Object.DestroyImmediate(host); }
        }

        static void RecoverMovingWrecks()
        {
            foreach (bool sea in new[] { false, true })
            {
                using var world = Match();
                var unit = Actor(world, sea ? Role.Frigate : Role.Fighter, new Vector2(sea ? 175 : 50, 100));
                unit.Velocity = Vector2.right * unit.Def.Speed;
                world.Kill(unit);
                var wreck = world.Units.First(u => u.Ruin?.Id == unit.Id);
                var ruin = wreck.Ruin;
                float expected = unit.Def.Mass * .81f * (sea ? .6f : .5f);
                bool hidden = sea || world.Seen(0, wreck) == Visibility.Hidden && !world.Near(wreck.Pos, 1).Contains(wreck);
                if (sea) Step(world, Mathf.CeilToInt(ruin.Settle / World.Dt));
                var worker = world.Add(world.Specs["0.engineer3"], 0, wreck.Pos + Vector2.up * 6);
                Issue(world, worker, ActionKind.Reclaim, wreck);
                if (!sea) Step(world, ruin.ImpactTick - world.Tick);
                bool intact = Close(wreck.Salvage, expected) && world.Players[0].Reclaimed == 0;
                bool found = world.Seen(0, wreck) == Visibility.Visible && world.Near(wreck.Pos, 1).Contains(wreck);
                if (worker.First == null) Issue(world, worker, ActionKind.Reclaim, wreck);
                Until(world, () => wreck.Dead, 160);
                Test.Check(sea ? "05.03" : "05.01", hidden && intact && found && wreck.Dead &&
                    Close(world.Players[0].Reclaimed, expected) && wreck.Pos.x > unit.Pos.x && ruin.Marker.y > 0,
                    $"{unit.Role} wreck traveled {wreck.Pos.x-unit.Pos.x:F1} units. Recovery at the final position returned {world.Players[0].Reclaimed:F2} of {expected:F2} mass. No early recovery = {intact}.");
            }
        }

        static void FinalCollapse()
        {
            using var world = Match();
            world.Config.Fog = true;
            var unit = Actor(world, Role.Commander, new Vector2(70, 88));
            world.Kill(unit);
            var wreck = world.Units.First(u => u.Ruin?.Id == unit.Id);
            world.Tick++;
            world.Winner = 1;
            var host = new GameObject("Final collapse");
            host.SetActive(false);
            try
            {
                host.AddComponent<Game>().CheckFinalCollapse(world, wreck);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        static void SalvageCrew()
        {
            using var world = Match();
            var unit = world.Add(world.Specs["3.heavy2"], 1, new Vector2(72, 62));
            var crew = Actor(world, Role.Engineer, new Vector2(67, 62), 3);
            world.Kill(unit);
            var wreck = At(world, Role.Wreck, unit.Pos);
            var player = world.Players[0];
            Step(world, 30);
            bool settled = world.Flashes.Count == 0 && wreck?.Ruin != null && world.Get(wreck.Id) == wreck;
            Issue(world, crew, ActionKind.Reclaim, wreck);
            Step(world, 5);
            bool partial = wreck != null && wreck.HP > 0 && wreck.HP < wreck.MaxHP &&
                Close(wreck.Salvage + player.Reclaimed, unit.Def.Mass * .72f);
            Until(world, () => wreck?.Dead == true, 120);
            Step(world, 5);
            Test.Check("05.06", settled && partial && wreck.Dead && world.Get(wreck.Id) == null && crew.First == null
                && Close(player.Mass, unit.Def.Mass * .72f) && player.Energy == 0,
                $"The wreck outlasted the explosion, depleted during reclaim and returned {player.Mass:F2} mass and {player.Energy:F2} energy.");
        }

        static void ManualAndArea()
        {
            var rockPoint = new Vector2(65, 66);
            var treePoint = new Vector2(69, 55);
            var ruinPoint = new Vector2(74, 64);
            using var world = Match(rocks: new[] { rockPoint }, trees: new[] { treePoint }, ruins: new[] { ruinPoint });
            var engineer = Actor(world, Role.Engineer, new Vector2(61, 62));
            var rock = At(world, Role.Rock, rockPoint);
            var tree = At(world, Role.Tree, treePoint);
            var ruin = At(world, Role.Wreck, ruinPoint);
            var player = world.Players[0];
            float rockMass = rock.Salvage, treeEnergy = tree.SalvageEnergy, ruinMass = ruin.Salvage;
            Issue(world, engineer, ActionKind.AreaReclaim, point: new Vector2(69, 62), value: 14);
            Step(world, 3);
            float automaticRock = rock.Salvage;
            Issue(world, engineer, ActionKind.Reclaim, target: ruin);
            Until(world, () => ruin.Salvage < ruinMass, 35);
            Test.Check("05.13", automaticRock < rockMass && Close(rock.Salvage, automaticRock) && ruin.Salvage < ruinMass,
                $"Area reclaim took {rockMass - automaticRock:F2} from nearer rock, then manual priority recovered {ruinMass - ruin.Salvage:F2} from farther ruin");
            Until(world, () => ruin.Dead, 450);
            float recoveredRuin = player.Reclaimed - (rockMass - automaticRock);
            Test.Check("05.06 05.07", ruin.Dead && Close(recoveredRuin, ruinMass) && ruinMass > rockMass * 5 && world.Tick < 450,
                $"Securing the opening ruin gave an engineer {recoveredRuin:F1} mass in {world.Tick * World.Dt:F1} seconds versus {rockMass:F1} for a rock");

            float previousMass = player.Mass, previousEnergy = player.Energy, treeMass = tree.Salvage;
            Issue(world, engineer, ActionKind.AreaReclaim, point: new Vector2(69, 62), value: 14);
            Until(world, () => rock.Dead && tree.Dead && engineer.First == null, 200);
            Test.Check("05.04 05.05 05.11", rock.Dead && tree.Dead && engineer.First == null && automaticRock > 0 && treeEnergy > 0
                && Close(player.Mass - previousMass, automaticRock + treeMass) && Close(player.Energy - previousEnergy, treeEnergy),
                $"One area order cleared rock and tree for {player.Mass - previousMass:F1} mass and {player.Energy - previousEnergy:F1} energy");

            var extraTree = world.Add(tree.Def, -1, new Vector2(71, 62));
            extraTree.SalvageEnergy = 35;
            previousEnergy = player.Energy;
            var destination = new Vector2(94, 62);
            Issue(world, engineer, ActionKind.Advance, point: destination);
            Until(world, () => extraTree.Dead && engineer.First == null, 240);
            Test.Check("05.12", extraTree.Dead && Close(player.Energy - previousEnergy, 35) && (engineer.Pos - destination).magnitude < 5,
                $"Attack-move recovered {player.Energy - previousEnergy:F0} energy en route and reached {engineer.Pos.x:F1},{engineer.Pos.y:F1}");

            var commander = Actor(world, Role.Commander, new Vector2(100, 58));
            Issue(world, commander, ActionKind.Stance, value: 2);
            var wall = Actor(world, Role.Wall, new Vector2(105, 67));
            float initial = player.Reclaimed;
            Issue(world, commander, ActionKind.Reclaim, target: wall);
            Until(world, () => wall.Dead, 180);
            var wreck = At(world, Role.Wreck, wall.Pos);
            bool indirect = wall.Dead && wreck != null && player.Reclaimed == initial;
            if (wreck != null) Issue(world, commander, ActionKind.Reclaim, wreck);
            Until(world, () => wreck?.Dead == true, 180);
            float wallMass = player.Reclaimed - initial;
            Test.Check("05.08 05.09", indirect && Close(wallMass, wall.Def.Mass * .81f) && wreck.Dead,
                $"Commander dismantled a wall and recovered {wallMass:F2} mass from its wreck");

            var enemy = Actor(world, Role.Scout, engineer.Pos + new Vector2(4, 0), owner: 1);
            var enemyBefore = enemy.HP;
            initial = player.Reclaimed;
            Issue(world, engineer, ActionKind.Reclaim, target: enemy);
            Step(world, 4);
            bool worked = enemy.HP < enemyBefore && !enemy.Dead && player.Reclaimed == initial;
            Until(world, () => enemy.Dead, 200);
            wreck = At(world, Role.Wreck, enemy.Pos);
            if (wreck != null) Issue(world, engineer, ActionKind.Reclaim, wreck);
            Until(world, () => wreck?.Dead == true, 180);
            Test.Check("05.10", worked && enemy.Dead && wreck?.Dead == true && Close(player.Reclaimed - initial, enemy.Def.Mass * .81f),
                $"Engineer began reclaiming a visible live hostile scout and recovered {player.Reclaimed - initial:F2} mass");
        }

        static void Rebuild()
        {
            Vector2 site = new Vector2(65, 65);
            using var world = Match(ruins: new[] { site });
            var wreck = At(world, Role.Wreck, site);
            var worker = Actor(world, Role.Engineer, site - Vector2.right * 8);
            var blueprint = world.Find(0, Role.Wall);
            float salvage = wreck.Salvage;
            var player = world.Players[0];
            Issue(world, worker, ActionKind.Build, point: site, blueprint: blueprint);
            Step(world, 4);
            float first = player.Reclaimed;
            bool clearing = first > 0 && first < salvage && !wreck.Dead && At(world, Role.Wall, site) == null;
            Until(world, () => At(world, Role.Wall, site)?.Ready == true, 350);
            Test.Check("05.15", clearing && wreck.Dead && At(world, Role.Wall, site)?.Ready == true
                && Close(player.Mass, salvage - blueprint.Mass),
                $"Wall order cleared {first:F1} of {salvage:F1} mass in four ticks then rebuilt, leaving {player.Mass:F1} mass");
        }

        static void Overlay()
        {
            using var world = Match(rocks: new[] { new Vector2(55, 65) }, ruins: new[] { new Vector2(75, 65) });
            var scene = new GameObject("Reclaim overlay test");
            scene.SetActive(false);
            var view = new GameObject("Reclaim overlay camera");
            try
            {
                var game = scene.AddComponent<Game>();
                game.W = world;
                var camera = view.AddComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = 30;
                camera.aspect = 1;
                camera.transform.SetPositionAndRotation(new Vector3(65, 50, 65), Quaternion.Euler(90, 0, 0));
                using var signals = new Signals(world);
                game.Salvage = false;
                string[] hidden = signals.ReclaimLabels(game, camera);
                game.Salvage = true;
                string[] shown = signals.ReclaimLabels(game, camera);
                Test.Check("05.14", hidden.Length == 0 && shown.Length == 2 && shown.Any(s => s.Contains("24"))
                    && shown.Any(s => s.Contains("180") && s.Contains("60")),
                    $"Turning on salvage changed {hidden.Length} label rows to {string.Join(", ", shown)} in the tactical camera");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(view);
                UnityEngine.Object.DestroyImmediate(scene);
            }
        }

        static void ContestedField()
        {
            var secured = FieldResult(true);
            var denied = FieldResult(false);
            Test.Check("05.17 05.18 27.32", secured.recovered >= 250 && secured.tankOwner == 0 && secured.winner == 0
                && denied.recovered == 0 && denied.rival >= 250 && denied.tankOwner == 1 && denied.winner == 1,
                $"Defender reclaimed {secured.recovered:F0} mass and funded seat {secured.tankOwner}, winner {secured.winner}. Rival reclaimed {denied.rival:F0} mass and funded seat {denied.tankOwner}, winner {denied.winner}");
        }

        static (float recovered, float rival, int tankOwner, int winner) FieldResult(bool defenderFirst)
        {
            using var world = Match(rule: Rule.Annihilation);
            var homeYard = Actor(world, Role.Factory, new Vector2(59, 70));
            var rivalYard = Actor(world, Role.Factory, new Vector2(105, 70), owner: 1);
            var home = Actor(world, Role.Engineer, new Vector2(75, 79), tier: 3);
            var rival = Actor(world, Role.Engineer, new Vector2(88, 75), tier: 3, owner: 1);
            var attacker = Actor(world, Role.Heavy, new Vector2(82, 70), owner: 1, tier: 3);
            Issue(world, attacker, ActionKind.SelfDestruct);
            var wreck = At(world, Role.Wreck, attacker.Pos);
            var tank = world.Find(0, Role.Tank, branch: Branch.Land);
            // The wreck supplies mass alone. Both factories already have energy.
            world.Players[0].Energy = world.Players[1].Energy = tank.Energy + 1;
            Issue(world, homeYard, ActionKind.Train, blueprint: tank);
            Issue(world, rivalYard, ActionKind.Train, blueprint: tank);
            Issue(world, defenderFirst ? home : rival, ActionKind.Reclaim, target: wreck);
            Until(world, () => wreck?.Dead == true, 440);
            Until(world, () => world.Units.Any(u => !u.Dead && u.Def == tank), 160);
            var reinforcement = world.Units.Find(u => !u.Dead && u.Def == tank);
            if (reinforcement != null)
            {
                Unit opposingEngineer = reinforcement.Owner == 0 ? rival : home;
                Unit opposingFactory = reinforcement.Owner == 0 ? rivalYard : homeYard;
                Issue(world, reinforcement, ActionKind.Attack, target: opposingEngineer);
                Until(world, () => opposingEngineer.Dead, 620);
                Issue(world, reinforcement, ActionKind.Attack, target: opposingFactory);
                var gun = tank.Guns[0];
                int volleys = Mathf.CeilToInt(opposingFactory.MaxHP / gun.Damage);
                Until(world, () => world.Winner >= 0, Mathf.CeilToInt(volleys * gun.Reload / World.Dt) + 100);
            }
            return (world.Players[0].Reclaimed, world.Players[1].Reclaimed, reinforcement?.Owner ?? -1, world.Winner);
        }

        static void ResourceBudget()
        {
            using var world = Match();
            var worker = Actor(world, Role.Engineer, new Vector2(55, 65));
            var radar = Actor(world, Role.Radar, new Vector2(105, 110));
            var target = new Vector2(65, 65);
            var wall = world.Find(0, Role.Wall);
            var player = world.Players[0];
            player.Mass = 500;
            Issue(world, worker, ActionKind.Build, point: target, blueprint: wall);
            Step(world, 3);
            var site = At(world, Role.Wall, target);
            bool lackedEnergy = site?.Progress == 0 && !radar.Powered;
            player.Mass = 0;
            player.Energy = 500;
            Step(world, 3);
            bool lackedMass = site?.Progress == 0 && radar.Powered;
            Test.Check("06.01 06.02", lackedEnergy && lackedMass,
                $"With either build resource absent, wall progress stayed at {site?.Progress:P0}; radar ran only in the energized case");

            player.Mass = 500;
            Step(world, 4);
            float fundedWork = site?.Progress ?? 0;
            float power = worker.Power;
            float material = player.Mass;
            Issue(world, worker, ActionKind.Stop);
            Step(world, 4);
            Test.Check("06.03", power > 0 && fundedWork > 0 && site?.Progress == fundedWork && player.Mass == material,
                $"A funded engineer applied {power:F1} build power for {fundedWork:P1} progress and the funded project stopped advancing once the engineer stopped");
        }

        static void FactoryAssistance()
        {
            using var world = Match();
            Fund(world);
            var factory = Actor(world, Role.Factory, new Vector2(65, 65));
            var worker = Actor(world, Role.Engineer, new Vector2(65, 53));
            var tank = world.Find(0, Role.Tank, branch: Branch.Land);
            Issue(world, factory, ActionKind.Train, blueprint: tank);
            float solo = ProjectStep(world, factory);
            Issue(world, worker, ActionKind.Assist, target: factory);
            float helped = ProjectStep(world, factory);
            Test.Check("06.04 06.17", solo > 0 && helped > solo && Close(worker.Power, worker.Def.Power) && factory.Def.Tier == 1,
                $"Engineer's {worker.Power:F1} power raised tier-one factory throughput from {solo:P2} to {helped:P2} per tick without a refit");

            var donor = Actor(world, Role.Factory, new Vector2(77, 65));
            Issue(world, donor, ActionKind.Train, blueprint: tank);
            Issue(world, donor, ActionKind.Assist, target: factory);
            float supported = ProjectStep(world, factory);
            Test.Check("06.11", supported > helped && donor.Power > 0 && donor.Project == 0 && donor.Queue.SequenceEqual(new[] { tank.Id }),
                $"Second factory diverted {donor.Power:F1} build power to its neighbor's tank queue, raising project throughput to {supported:P2} per tick");
            world.Remove(donor);
            Issue(world, worker, ActionKind.Stop);

            var station = Actor(world, Role.Station, new Vector2(65, 79), tier: 2);
            Vector2 stationPos = station.Pos;
            float stationary = ProjectStep(world, factory);
            float stationPower = station.Power;
            Until(world, () => world.Units.Any(u => u.Def == tank), 80);
            Test.Check("06.10", stationary > solo && stationPower > 0 && station.Pos == stationPos
                && world.Units.Any(u => u.Def == tank),
                $"Stationary gantry at {station.Pos.x:F0},{station.Pos.y:F0} added {stationPower:F1} power and finished a tank at {stationary:P2} progress per tick");
            world.Remove(station);

            Actor(world, Role.Generator, new Vector2(35, 50), tier: 2);
            Actor(world, Role.Extractor, new Vector2(35, 65), tier: 3);
            world.Config.Income = 1;
            var upgraded = world.Specs[factory.Def.Upgrade];
            Issue(world, factory, ActionKind.Upgrade);
            float refitSolo = ProjectStep(world, factory);
            Issue(world, worker, ActionKind.Assist, target: factory);
            float refitHelp = ProjectStep(world, factory);
            Until(world, () => factory.Def == upgraded, 950);
            Test.Check("06.06", refitHelp > refitSolo && refitSolo > 0 && factory.Def == upgraded,
                $"Engineer raised refit throughput from {refitSolo:P2} to {refitHelp:P2} per tick and completed the tier-{factory.Def.Tier} upgrade");
        }

        static void ExperimentalWork()
        {
            using var world = Match();
            var player = world.Players[0];
            var experiment = world.Find(0, Role.Behemoth, 4);
            player.Energy = 3600;
            player.Mass = player.Energy * experiment.Mass / experiment.Energy;
            var builder = Actor(world, Role.Engineer, new Vector2(53, 65), tier: 3);
            var assistant = Actor(world, Role.Engineer, new Vector2(58, 56));
            var second = Actor(world, Role.Engineer, new Vector2(65, 78), tier: 2);
            var point = new Vector2(65, 65);
            Issue(world, builder, ActionKind.Build, blueprint: experiment, point: point);
            Step(world, 2);
            var project = At(world, Role.Behemoth, point);
            var before = project?.Progress ?? 0;
            world.Step(null);
            float solo = (project?.Progress ?? 0) - before;
            Issue(world, assistant, ActionKind.Assist, target: builder);
            Issue(world, second, ActionKind.Assist, target: project);
            before = project?.Progress ?? 0;
            world.Step(null);
            float helped = (project?.Progress ?? 0) - before;
            float backup = assistant.Power + second.Power;
            Test.Check("06.05 06.07 06.09", solo > 0 && helped > solo && assistant.Power > 0 && second.Power > 0,
                $"Two engineers added {backup:F1} power via builder and project orders, raising experimental progress from {solo:P3} to {helped:P3} per tick");

            Until(world, () => player.Efficiency < .001f, 400);
            Test.Check("06.16", player.Mass < .02f && player.Energy < .02f && player.Efficiency < .001f && project is { Ready: false },
                $"Experimental project reached {project?.Progress:P1} and exhausted storage to {player.Mass:F3} mass and {player.Energy:F3} energy");
        }

        static void LargeCrew()
        {
            using var world = Match();
            Fund(world);
            var site = world.Add(world.Find(0, Role.Behemoth, 4), 0, new Vector2(65, 65), .01f);
            var crew = Enumerable.Range(0, 96).Select(i =>
            {
                float angle = (i % 32) * Mathf.PI / 16;
                var offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (8 + 2 * (i / 32));
                return Actor(world, Role.Engineer, site.Pos + offset);
            }).ToArray();
            world.Issue(new Command { Kind = ActionKind.Assist, Ids = crew.Select(u => u.Id).ToArray(), Target = site.Id });
            world.Step(null);
            var expected = crew.Sum(u => u.Def.Power);
            float measured = (site.Progress - .01f) * site.Def.Work / World.Dt;
            Test.Check("06.09", crew.All(u => u.Power > 0) && Mathf.Abs(measured - expected) < .01f,
                $"{crew.Count(u => u.Power > 0)} of {crew.Length} engineers contributed to one project. Progress accounted for {measured:F1} of {expected:F1} available build power.");
        }

        static void CommanderAssistance()
        {
            using var world = Match();
            Fund(world);
            var commander = Actor(world, Role.Commander, new Vector2(57, 65));
            var worker = Actor(world, Role.Engineer, new Vector2(60, 55));
            Vector2 point = world.Snap(world.Find(0, Role.Generator), new Vector2(69, 65));
            Issue(world, commander, ActionKind.Build, point: point, blueprint: world.Find(0, Role.Generator));
            Step(world, 3);
            var site = At(world, Role.Generator, point);
            float before = site?.Progress ?? 0;
            world.Step(null);
            float solo = (site?.Progress ?? 0) - before;
            before = site?.Progress ?? 0;
            Issue(world, worker, ActionKind.Assist, target: commander);
            world.Step(null);
            float helped = (site?.Progress ?? 0) - before;
            Test.Check("06.08", solo > 0 && helped > solo && worker.Power > 0 && commander.Power > 0,
                $"Engineer added {worker.Power:F1} power to the commander's construction and increased progress from {solo:P2} to {helped:P2} per tick");
        }

        static void RelocateAndResume()
        {
            using var world = Match();
            Fund(world);
            var builder = Actor(world, Role.Engineer, new Vector2(96, 70));
            var helper = Actor(world, Role.Engineer, new Vector2(51, 74), tier: 3);
            Vector2 origin = helper.Pos;
            Vector2 sitePoint = new Vector2(106, 70);
            Issue(world, builder, ActionKind.Build, point: sitePoint, blueprint: world.Find(0, Role.Generator));
            Step(world, 8);
            var site = At(world, Role.Generator, sitePoint);
            float paid = site?.Progress ?? 0;
            Issue(world, builder, ActionKind.SelfDestruct);
            Step(world, 10);
            bool held = paid > 0 && paid < 1 && site?.Progress == paid;
            Issue(world, helper, ActionKind.Assist, target: site);
            world.Step(null);
            bool outOfRange = helper.Power == 0 && site?.Progress == paid;
            Until(world, () => site?.Ready == true, 420);
            float traveled = (helper.Pos - origin).magnitude;
            Test.Check("06.13 06.14 06.15", builder.Dead && held && outOfRange && traveled > 30 && site?.Ready == true,
                $"Project retained {paid:P1} after builder loss. Replacement traveled {traveled * 10:F0} m and completed the foundation");

            Vector2 wallPoint = world.Snap(world.Find(0, Role.Wall), new Vector2(91, 92));
            Issue(world, helper, ActionKind.Build, point: wallPoint, blueprint: world.Find(0, Role.Wall));
            Until(world, () => At(world, Role.Wall, wallPoint)?.Ready == true, 220);
            var wall = At(world, Role.Wall, wallPoint);
            Test.Check("06.12", helper.Def.Tier == 3 && wall?.Ready == true && wall.Def.Tier == 1,
                $"Tier-{helper.Def.Tier} replacement built a tier-{wall?.Def.Tier} wall from its own build order");
        }

        static World Match(Vector2[] rocks = null, Vector2[] trees = null, Vector2[] ruins = null, Rule rule = Rule.Sandbox)
        {
            const int resolution = 21;
            var map = new CustomMap
            {
                Size = 250, Resolution = resolution, Heights = new float[resolution * resolution],
                Starts = new[] { new Vector2(42, 42), new Vector2(42, 210) },
                Deposits = Array.Empty<Deposit>(), Rocks = rocks ?? Array.Empty<Vector2>(),
                Trees = trees ?? Array.Empty<Vector2>(), Ruins = ruins ?? Array.Empty<Vector2>()
            };
            for (int i = 0; i < map.Heights.Length; i++)
                map.Heights[i] = i % resolution >= 12 ? -8 : 2;
            var world = new World(new Setup
            {
                Map = MapKind.Custom, Custom = JsonUtility.ToJson(map), Seats = new[] { new Seat(), new Seat { Team = 1, Spawn = 1 } },
                Army = 0, Mode = rule, Income = 0, StartMass = 0, StartEnergy = 0, Share = false, Fog = false
            });
            foreach (var unit in world.Units)
                if (unit.Owner >= 0)
                    world.Remove(unit);
            return world;
        }

        static Unit Actor(World world, Role role, Vector2 point, int tier = 1, int owner = 0)
        {
            var branch = role == Role.Factory || role == Role.Engineer ? Branch.Land : Branch.None;
            return world.Add(world.Find(0, role, tier, branch), owner, point);
        }

        static Unit At(World world, Role role, Vector2 point) => world.Units.Find(u => !u.Dead && u.Role == role && u.Pos == point);

        static void Issue(World world, Unit actor, ActionKind kind, Unit target = null, Spec blueprint = null,
            Vector2 point = default, int value = 0) => world.Issue(new Command
            {
                Player = actor.Owner, Ids = new[] { actor.Id }, Kind = kind, Target = target?.Id ?? 0,
                Text = blueprint?.Id ?? "", Pos = point, Value = value
            });

        static void Fund(World world)
        {
            world.Players[0].Mass = 1200;
            world.Players[0].Energy = 6000;
        }

        static void Step(World world, int ticks)
        {
            for (int i = 0; i < ticks; i++)
                world.Step(null);
        }

        static void Until(World world, Func<bool> observed, int limit)
        {
            for (int i = 0; i < limit && world.Winner == -1 && !observed(); i++)
                world.Step(null);
        }

        static float ProjectStep(World world, Unit project)
        {
            float before = project.Project;
            world.Step(null);
            return project.Project - before;
        }

        static bool Close(float a, float b) => Mathf.Abs(a - b) < .02f;
    }

    public sealed partial class Fleet
    {
        internal void CheckWreckPose(Game game, Camera camera, Unit unit, bool offscreen = false)
        {
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            var count = typeof(Batch).GetField("count", flags);
            var matrices = typeof(Batch).GetField("matrices", flags);
            Matrix4x4 ReadDraw(Batch batch)
            {
                int n = (int)count.GetValue(batch);
                count.SetValue(batch, 0);
                return ((Matrix4x4[])matrices.GetValue(batch))[n - 1];
            }

            var design = GetDesign(unit.Def, unit.Id);
            var guns = design.Parts.Where(p => p.Gimbal != null).ToArray();
            unit.Facing = unit.PrevFacing = 38;
            foreach (var mount in unit.Mounts)
            {
                mount.Cooldown = 1;
                mount.Yaw = mount.PrevYaw = unit.Facing + 76;
                mount.Pitch = mount.PrevPitch = 12;
            }
            PoseAlpha = game.Alpha = 1;
            DrawUnit(game, camera, unit, design, unit.Pos, ScaleOf(unit), 1, game.VisualTime);
            var live = ReadDraw(design.Body);
            var mounts = guns.Select(p => live.inverse * ReadDraw(p.Batch)).ToArray();
            if (offscreen) world.Tick += 20;
            world.Kill(unit);
            var wreck = world.Units.First(u => u.Ruin?.Id == unit.Id);
            var ruin = wreck.Ruin;
            float rise = 0, turn = 0, shift = 0;
            foreach (float age in new[] { 0f, .42f, ruin.Settle * .6f, ruin.Settle })
            {
                world.Tick = ruin.Tick + Mathf.CeilToInt(age / World.Dt);
                ExpirePoses();
                DrawRuin(game, camera, ruin, wreck, 1, ruin.Tick * World.Dt + age);
                var body = ReadDraw(design.Body);
                rise = Mathf.Max(rise, age == 0 ? Mathf.Abs(body.m13 - live.m13) : body.m13 - live.m13);
                for (int i = 0; i < guns.Length; i++)
                {
                    var local = body.inverse * ReadDraw(guns[i].Batch);
                    turn = Mathf.Max(turn, Quaternion.Angle(mounts[i].rotation, local.rotation));
                    shift = Mathf.Max(shift, Vector3.Distance(mounts[i].GetColumn(3), local.GetColumn(3)));
                }
                if (unit.Def.Building) break; // The emplacement breaks apart after the first frame.
            }
            Test.Check(design.Vessel ? "05.03 10.05" : "10.05", guns.Length > 0 && rise < .001f && turn < .1f && shift < .001f,
                $"{unit.Def.Id} wreck{(offscreen ? " after leaving view" : "")} rose {rise:F3} units. {guns.Length} turret parts turned up to {turn:F2}° and shifted {shift:F4} relative to the hull.");
        }
    }

    public sealed partial class Signals
    {
        internal string[] ReclaimLabels(Game game, Camera camera)
        {
            using var frame = new CameraFrame();
            frame.Begin(camera, new Rect(0, 0, 600, 600));
            DrawUnits(game, 1, frame);
            return frame.Labels.Select(label => label.Text).ToArray();
        }
    }

    public partial class Game
    {
        internal void CheckFinalCollapse(World world, Unit wreck)
        {
            W = world;
            var ruin = wreck.Ruin;
            int tick = W.Tick;
            int checksum = W.Checksum();
            for (int i = 0; i < 90; i++) AdvanceSimulation(1f / 30);
            float age = VisualTime - ruin.Tick * World.Dt;
            Test.Check("05.01", age >= ruin.Settle && W.Seen(0, wreck) == Visibility.Visible &&
                W.Seen(1, wreck) == Visibility.Hidden && tick == W.Tick && checksum == W.Checksum(),
                $"The commander finished collapsing after the result. Visual age {age:F1}s, match tick {W.Tick}, checksum {W.Checksum()}. Only the owner saw the wreck in fog.");
        }
    }
}
