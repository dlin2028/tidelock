using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Tide
{
    public static class Orders
    {
        public static void Run()
        {
            MovementOrders();
            CrowdContacts();
            GateTraffic();
            YieldControl();
            FactoryCourtyard();
            PassingColumns();
            FireOrders();
            EngineeringOrders();
            Transportation();
            QueueSequences();
            Waypoints();
            FactoryRoutes();
            FactoryRouteExecution();
        }

        static Vector2 P(float x, float z) => new Vector2(x, z);
        static float Distance(Unit u, Vector2 p) => Vector2.Distance(u.Pos, p);

        static World Fixture(float surface = 2)
        {
            var map = new CustomMap
            {
                Size = 300, Resolution = 2, Heights = new[] { surface, surface, surface, surface },
                Starts = new[] { P(30, 260), P(265, 260), P(265, 30) },
                Deposits = Array.Empty<Deposit>(), Rocks = Array.Empty<Vector2>(),
                Trees = Array.Empty<Vector2>(), Ruins = Array.Empty<Vector2>()
            };
            return new World(new Setup
            {
                Army = 0, Map = MapKind.Custom, Mode = Rule.Sandbox, Fog = false,
                Custom = JsonUtility.ToJson(map), StartMass = 1100, StartEnergy = 5900,
                Seats = new[] { new Seat(), new Seat { Spawn = 1 }, new Seat { Spawn = 2, Team = 1, Faction = 1 } }
            });
        }

        static Unit Add(World w, Role role, Vector2 p, int owner = 0, float progress = 1, int tier = 1, Branch branch = Branch.None) =>
            w.Add(w.Find(owner < 0 ? -1 : w.Players[owner].Seat.Faction, role, tier, branch), owner, p, progress);
        static void Send(World w, Unit unit, ActionKind kind, Vector2 pos = default, Unit target = null,
            bool append = false, string text = "", int value = 0, int stamp = 0) =>
            w.Issue(new Command { Player = unit.Owner, Ids = new[] { unit.Id }, Kind = kind, Pos = pos,
                Target = target?.Id ?? stamp, Append = append, Text = text, Value = value });
        static void Step(World w, int ticks, Func<bool> finished = null)
        {
            for (int i = 0; i < ticks && (finished == null || !finished()); i++) w.Step(null);
        }

        static void MovementOrders()
        {
            using var w = Fixture();
            var mover = Add(w, Role.Tank, P(35, 58));
            var goal = P(69, 58);
            Send(w, mover, ActionKind.Move, goal);
            Step(w, 160, () => mover.First == null);
            Test.Check("21.01", mover.First == null && Distance(mover, goal) < 2,
                $"Move consumed the order within {Distance(mover, goal):F2} units of the destination");

            Send(w, mover, ActionKind.Move, P(140, 58));
            Step(w, 20);
            w.Issue(new Command { Player = 0, Kind = ActionKind.Pause, Ids = new[] { mover.Id, mover.Id } });
            Step(w, 10);
            Vector2 rested = mover.Pos;
            Step(w, 20);
            float still = Distance(mover, rested);
            bool paused = mover.Paused && still < .05f && mover.First?.Kind == ActionKind.Move;
            Send(w, mover, ActionKind.Pause);
            Step(w, 20);
            float resumed = Distance(mover, rested);
            Test.Check("21.13", paused && !mover.Paused && resumed > 4, $"Pause held movement to {still:F2} units before resuming {resumed:F1} units");

            Send(w, mover, ActionKind.Move, P(180, 58), append: true);
            int before = mover.Orders.Count;
            Send(w, mover, ActionKind.Stop);
            Step(w, 10);
            var halted = mover.Pos;
            Step(w, 15);
            Test.Check("21.12", before == 2 && mover.Orders.Count == 0 && mover.Route.Count == 0 && Distance(mover, halted) < .05f,
                $"Stop cleared {before} orders and {mover.Route.Count} path nodes remained");

            var patrol = Add(w, Role.Scout, P(42, 111));
            var origin = patrol.Pos;
            var turn = P(63, 111);
            Send(w, patrol, ActionKind.Patrol, turn);
            Step(w, 180, () => Distance(patrol, turn) < 2);
            float closest = Distance(patrol, turn);
            Step(w, 180, () => Distance(patrol, origin) < 2);
            Test.Check("21.04", closest < 2 && Distance(patrol, origin) < 2 && patrol.First?.Kind == ActionKind.Patrol,
                $"Patrol visited the destination within {closest:F1} units and returned within {Distance(patrol, origin):F1} units");

            var ally = Add(w, Role.Scout, P(96, 165), 1);
            var escort = Add(w, Role.Tank, P(60, 165));
            Send(w, escort, ActionKind.Guard, target: ally);
            Send(w, ally, ActionKind.Move, P(112, 175));
            Step(w, 170);
            Test.Check("21.05", escort.First?.Kind == ActionKind.Guard && escort.First.Target == ally.Id && Distance(escort, ally.Pos) < 12 &&
                Distance(escort, P(60, 165)) > 35,
                $"Guard followed a moving allied scout and held {Distance(escort, ally.Pos):F1} units from it");

            var group = new[] { Add(w, Role.Tank, P(44, 211)), Add(w, Role.Tank, P(50, 211)),
                Add(w, Role.Tank, P(56, 211)), Add(w, Role.Tank, P(62, 211)) };
            goal = P(86, 211);
            w.Issue(new Command { Player = 0, Kind = ActionKind.Formation, Ids = group.Select(u => u.Id).Concat(new[] { group[0].Id, ally.Id }).ToArray(), Pos = goal });
            var slots = group.Select(u => u.First?.Pos ?? Vector2.zero).ToArray();
            Step(w, 190, () => group.All(u => u.First == null));
            float offset = slots.Select(p => Vector2.Distance(p, goal)).Max();
            int reached = group.Count(u => slots.Any(p => Distance(u, p) < 2.4f));
            Test.Check("21.16", slots.Distinct().Count() == 4 && offset < 4 && reached == 4 && ally.First == null,
                $"Four authorized tanks took four slots within {offset:F1} units of the anchor and {reached} reached a slot");
        }

        static void CrowdContacts()
        {
            using var w = Fixture();
            var pile = Enumerable.Range(0, 8).Select(_ => Add(w, Role.Tank, P(96, 96))).ToArray();
            var block = Add(w, Role.Factory, P(150, 96), branch: Branch.Land);
            var nested = Add(w, Role.Tank, block.Pos);
            var grounded = Add(w, Role.Tank, P(180, 82));
            var a = Add(w, Role.Fighter, grounded.Pos);
            var b = Add(w, Role.Fighter, grounded.Pos);
            w.Step(null);
            float firstShift = pile.Max(u => Distance(u, P(96, 96)));
            Step(w, 23);
            float nearest = float.MaxValue;
            for (int i = 0; i < pile.Length; i++)
            for (int j = 0; j < i; j++)
                nearest = Mathf.Min(nearest, Distance(pile[i], pile[j].Pos));
            Test.Check("10.17", nearest >= 2 * pile[0].Def.Radius && firstShift <= pile[0].Def.Radius && block.Pos == P(150, 96) &&
                Distance(nested, block.Pos) >= block.Def.Radius + nested.Def.Radius,
                $"Eight stacked tanks shifted up to {firstShift:F2} in the first tick and separated to {nearest:F2} between centers. The factory stayed fixed and the trapped tank moved {Distance(nested, block.Pos):F2} away.");
            Test.Check("10.17", Distance(a, b.Pos) >= a.Def.Radius + b.Def.Radius && grounded.Pos == P(180, 82),
                $"Two co-located fighters separated to {Distance(a, b.Pos):F2} without shifting the tank below.");

            var lead = Add(w, Role.Tank, P(36, 169));
            var approach = Add(w, Role.Tank, P(62, 169));
            Send(w, lead, ActionKind.Move, P(62, 169));
            Send(w, approach, ActionKind.Move, P(36, 169));
            nearest = float.MaxValue;
            for (int tick = 0; tick < 160; tick++)
            {
                w.Step(null);
                nearest = Mathf.Min(nearest, Distance(lead, approach.Pos));
            }
            Test.Check("10.17", nearest >= lead.Def.Radius + approach.Def.Radius &&
                Distance(lead, P(62, 169)) < 2 && Distance(approach, P(36, 169)) < 2,
                $"On opposing routes two tanks passed within {nearest:F2}, ending at X {lead.Pos.x:F1} and {approach.Pos.x:F1}.");

            using var sea = Fixture(-8);
            var bow = Add(sea, Role.Frigate, P(90, 110));
            var stern = Add(sea, Role.Frigate, P(90, 115));
            var left = Add(sea, Role.Frigate, P(150, 110));
            var right = Add(sea, Role.Frigate, P(155, 110));
            Step(sea, 10);
            Test.Check("10.17", Distance(bow, stern.Pos) >= 2.84f * bow.Def.Radius &&
                left.Pos == P(150, 110) && right.Pos == P(155, 110),
                $"Two frigates took {Distance(bow, stern.Pos):F2} end to end. A second pair stayed {Distance(left, right.Pos):F2} apart side by side.");
        }

        static float SweptGap(Unit a, Unit b)
        {
            var start = a.Prev - b.Prev;
            var change = a.Pos - b.Pos - start;
            float t = change.sqrMagnitude > 0 ? Mathf.Clamp01(-Vector2.Dot(start, change) / change.sqrMagnitude) : 0;
            return (start + t * change).magnitude - a.Def.Radius - b.Def.Radius;
        }

        static void GateTraffic()
        {
            var first = GateRun();
            var repeat = GateRun();
            Test.Check("10.17 21.01", first.crossed && first.clear && first.walls,
                $"Tank crossed the gate {first.crossed}. Idle ally moved {first.shift:F2} units. Minimum swept gap {first.gap:F2}, largest step {first.step:F2}, fixed walls {first.walls}.");
            bool deterministic = first.trace.SequenceEqual(repeat.trace);
            Test.Check("21.19", first.finished && deterministic,
                $"Visited both queued destinations {first.finished}. Two runs matched at every tick {deterministic} over {first.trace.Count} ticks.");
        }

        static (bool crossed, bool finished, float shift, bool clear, bool walls, float gap, float step, List<int> trace) GateRun()
        {
            using var w = Fixture();
            var walls = new List<Unit>();
            for (int offset = 5; offset <= 23; offset += 2)
            {
                walls.Add(Add(w, Role.Wall, P(68, 92 - offset)));
                walls.Add(Add(w, Role.Wall, P(68, 92 + offset)));
            }
            var gate = P(68, 92);
            var ally = Add(w, Role.Tank, gate, 1);
            var tank = Add(w, Role.Tank, P(47, 92));
            var turn = P(90, 92);
            var end = P(90, 111);
            Send(w, tank, ActionKind.Move, turn);
            Send(w, tank, ActionKind.Move, end, append: true);
            var trace = new List<int>();
            float gap = float.MaxValue, shift = 0, step = 0;
            bool crossed = false, visited = false, fixedWalls = true, idle = true;
            for (int tick = 0; tick < 300 && tank.First != null; tick++)
            {
                w.Step(null);
                trace.Add(w.Checksum());
                if (tank.Prev.x < gate.x && tank.Pos.x >= gate.x && Distance(tank, gate) < 4) crossed = true;
                if (Distance(tank, turn) < 2 && tank.Orders.Count > 0) visited = true;
                idle &= ally.First == null;
                shift = Mathf.Max(shift, Distance(ally, gate));
                step = Mathf.Max(step, Mathf.Max(Distance(ally, ally.Prev), Distance(tank, tank.Prev)));
                gap = Mathf.Min(gap, SweptGap(tank, ally));
                foreach (var wall in walls)
                {
                    fixedWalls &= wall.Prev == wall.Pos;
                    gap = Mathf.Min(gap, Mathf.Min(SweptGap(tank, wall), SweptGap(ally, wall)));
                }
            }
            bool finished = visited && tank.First == null && Distance(tank, end) < 2;
            return (crossed, finished, shift, idle && shift > ally.Def.Radius * .5f && gap >= -.01f && step < tank.Def.Radius, fixedWalls, gap, step, trace);
        }

        static void YieldControl()
        {
            using var w = Fixture();
            var lane = P(61, 64);
            var blocker = Add(w, Role.Tank, lane);
            var driver = Add(w, Role.Tank, P(40, 64));
            Send(w, driver, ActionKind.Move, P(95, 64));
            float shift = 0;
            for (int i = 0; i < 185; i++)
            {
                w.Step(null);
                shift = Mathf.Max(shift, Distance(blocker, lane));
            }
            Test.Check("21.01", shift > blocker.Def.Radius && Distance(blocker, lane) < .2f &&
                blocker.First == null && driver.First == null,
                $"An idle tank yielded {shift:F2} units and returned to within {Distance(blocker, lane):F2} of its starting position.");

            Send(w, driver, ActionKind.Move, P(37, 64));
            Step(w, 110, () => Distance(blocker, lane) > .5f);
            bool yielded = Distance(blocker, lane) > .5f;
            Vector2 goal = P(61, blocker.Pos.y > lane.y ? 90 : 38);
            Send(w, blocker, ActionKind.Move, goal);
            Step(w, 180);
            Test.Check("21.01 21.19", yielded && driver.First == null && blocker.First == null && Distance(blocker, goal) < 2,
                $"A new move order took priority while the tank was yielding {yielded}. Final distance to the new destination {Distance(blocker, goal):F2}.");

            var waiting = Add(w, Role.Tank, P(62, 135));
            Send(w, waiting, ActionKind.Pause);
            var passing = Add(w, Role.Tank, P(40, 135));
            Send(w, passing, ActionKind.Move, P(90, 135));
            Step(w, 200);
            Test.Check("21.13", waiting.Paused && Distance(waiting, P(62, 135)) == 0 &&
                passing.First == null && Distance(passing, P(90, 135)) < 2,
                $"Passing traffic completed the route. Paused tank displacement {Distance(waiting, P(62, 135)):F2}.");

            var stopAt = P(60, 210);
            var stopped = Add(w, Role.Tank, stopAt);
            var convoy = Add(w, Role.Tank, P(40, 210));
            Send(w, convoy, ActionKind.Move, P(95, 210));
            Step(w, 100, () => convoy.Pos.x > 62);
            Vector2 held = stopped.Pos;
            Send(w, stopped, ActionKind.Stop);
            Step(w, 80);
            Test.Check("21.12", (held - stopAt).magnitude > 1 && Distance(stopped, held) < .01f,
                $"Stop canceled the return after yielding {(held - stopAt).magnitude:F2} units. Subsequent displacement {Distance(stopped, held):F2}.");
        }

        static void FactoryCourtyard()
        {
            using var w = Fixture();
            var yards = new List<Unit>();
            foreach (var p in new[] { P(80, 70), P(80, 80), P(80, 90), P(70, 70), P(70, 90) })
                yards.Add(Add(w, Role.Factory, p, branch: Branch.Land));
            var worker = Add(w, Role.Engineer, P(70, 80), branch: Branch.Land);
            var goal = P(104, 80);
            var enemy = Add(w, Role.Scout, P(96, 80), 2);
            Send(w, worker, ActionKind.Move, goal);
            float gap = float.MaxValue, minX = worker.Pos.x, largestStep = 0;
            bool anchored = true;
            for (int tick = 0; tick < 400 && worker.First != null; tick++)
            {
                w.Step(null);
                minX = Mathf.Min(minX, worker.Pos.x);
                largestStep = Mathf.Max(largestStep, Distance(worker, worker.Prev));
                gap = Mathf.Min(gap, SweptGap(worker, enemy));
                anchored &= enemy.Pos == enemy.Prev;
                foreach (var yard in yards)
                {
                    anchored &= yard.Pos == yard.Prev;
                    gap = Mathf.Min(gap, SweptGap(worker, yard));
                }
            }
            Test.Check("10.17 21.01", minX < 65 && anchored && gap >= -.01f && largestStep < worker.Def.Radius &&
                worker.First == null && Distance(worker, goal) < 2,
                $"Engineer started at X 70, backed out to X {minX:F2} and ended {Distance(worker, goal):F2} from the goal beyond five factories. Minimum gap {gap:F2}, largest step {largestStep:F2}, factories and enemy stayed fixed {anchored}.");
        }

        static void PassingColumns()
        {
            using var w = Fixture();
            var tanks = new List<Unit>();
            for (int row = 0; row < 3; row++)
            {
                float y = 160 + row * 6;
                foreach (int x in new[] { 40, 80 })
                {
                    var tank = Add(w, Role.Tank, P(x, y));
                    tanks.Add(tank);
                    Send(w, tank, ActionKind.Move, P(120 - x, y));
                }
            }
            var goals = tanks.Select(u => u.First.Pos).ToArray();
            float gap = float.MaxValue;
            for (int tick = 0; tick < 300 && tanks.Any(u => u.First != null); tick++)
            {
                w.Step(null);
                for (int i = 0; i < tanks.Count; i++)
                for (int j = 0; j < i; j++)
                    gap = Mathf.Min(gap, SweptGap(tanks[i], tanks[j]));
            }
            int reached = tanks.Where((u, i) => u.First == null && Distance(u, goals[i]) < 2).Count();
            Test.Check("10.17 21.01", reached == tanks.Count && gap >= -.01f,
                $"Two opposing groups exchanged places. {reached} of {tanks.Count} finished with minimum swept gap {gap:F2}.");
        }

        static void FireOrders()
        {
            using var w = Fixture();
            var victim = Add(w, Role.MassStorage, P(75, 58), 2);
            var shooter = Add(w, Role.Tank, P(53, 58));
            Send(w, shooter, ActionKind.Stance, value: 2);
            float hp = victim.HP;
            Send(w, shooter, ActionKind.Attack, target: victim);
            Step(w, 150, () => victim.HP < hp);
            Test.Check("21.02", shooter.First?.Kind == ActionKind.Attack && shooter.First.Target == victim.Id && victim.HP < hp,
                $"Directed fire on hold-fire stance changed the targeted structure from {hp:F0} to {victim.HP:F0} HP");
            Send(w, shooter, ActionKind.Stop);

            w.Remove(victim); // Keep the first target out of the attack-move corridor.
            var assault = Add(w, Role.Tank, P(32, 108));
            var intercept = Add(w, Role.MassStorage, P(118, 108), 2);
            var far = P(138, 108);
            hp = intercept.HP;
            Send(w, assault, ActionKind.Advance, far);
            Step(w, 220, () => intercept.HP < hp);
            Test.Check("21.03", intercept.HP < hp && Distance(assault, far) > 5 && Distance(assault, P(32, 108)) > 15,
                $"Attack-move advanced {Distance(assault, P(32, 108)):F1} units and damaged an enemy {Distance(assault, far):F1} units before the destination");
            Send(w, assault, ActionKind.Stop);

            var gun = Add(w, Role.Artillery, P(54, 170));
            var other = Add(w, Role.Artillery, P(60, 170));
            Vector2 impact = P(84, 170);
            Send(w, gun, ActionKind.Stance, value: 2);
            Send(w, other, ActionKind.Stance, value: 2);
            Send(w, gun, ActionKind.Ground, impact);
            Step(w, 95, () => w.Shots.Exists(s => s.Source == gun.Id && s.Target == 0));
            bool ground = w.Shots.Exists(s => s.Source == gun.Id && s.Target == 0);
            Test.Check("21.15", ground && gun.First?.Kind == ActionKind.Ground,
                $"Ground fire produced {w.Shots.Count(s => s.Source == gun.Id && s.Target == 0)} untargeted artillery projectiles");
            Send(w, gun, ActionKind.Stop);
            Step(w, 100);

            w.Issue(new Command { Player = 0, Kind = ActionKind.Coordinate, Pos = impact, Ids = new[] { gun.Id, other.Id } });
            int released = gun.First?.Started ?? -1;
            int firstA = -1, firstB = -1;
            for (int i = 0; i < 85 && (firstA < 0 || firstB < 0); i++)
            {
                int tick = w.Tick;
                w.Step(null);
                if (firstA < 0 && w.Shots.Exists(s => s.Source == gun.Id && s.Target == 0)) firstA = tick;
                if (firstB < 0 && w.Shots.Exists(s => s.Source == other.Id && s.Target == 0)) firstB = tick;
            }
            Test.Check("21.17", released >= 0 && firstA == firstB && firstA == released,
                $"The pair fired at ticks {firstA} and {firstB}, with coordinated release scheduled at {released}");

            var hero = w.Get(w.Players[0].Commander);
            Send(w, hero, ActionKind.AutoCharge);
            bool armed = hero.AutoCharge;
            Send(w, hero, ActionKind.AutoCharge);
            Test.Check("21.18", armed && !hero.AutoCharge,
                $"Special ability enabled commander auto-overcharge and toggled it off again, ending at {hero.AutoCharge}");

            var sacrifice = Add(w, Role.Tank, P(190, 199));
            int losses = w.Players[0].Lost;
            Send(w, sacrifice, ActionKind.SelfDestruct);
            int wrecks = w.Units.Count(u => !u.Dead && u.Def.Debris && Distance(u, sacrifice.Pos) < 2);
            Test.Check("21.14", sacrifice.Dead && w.Get(sacrifice.Id) == null && w.Players[0].Lost == losses + 1 && wrecks == 1,
                $"Self-destruct recorded one loss and left {wrecks} nearby wreck");
        }

        static void EngineeringOrders()
        {
            using var w = Fixture();
            var crew = Add(w, Role.Engineer, P(43, 54));
            var project = Add(w, Role.Generator, P(51, 54), 1, .1f);
            Send(w, crew, ActionKind.Assist, target: project);
            Step(w, 125, () => project.Ready);
            Test.Check("21.06", project.Ready && project.Owner == 1 && crew.First?.Kind == ActionKind.Assist,
                $"An engineer assisted an allied foundation from 10% to {project.Progress:P0}");

            project.HP *= .42f;
            float hurt = project.HP;
            Send(w, crew, ActionKind.Repair, target: project);
            Step(w, 120, () => crew.First == null);
            Test.Check("21.07", project.HP >= project.MaxHP - .02f && crew.First == null,
                $"Repair raised the allied generator from {hurt:F0} to {project.HP:F0} of {project.MaxHP:F0} HP");

            var wreck = Add(w, Role.Wreck, P(46, 60), -1);
            wreck.Salvage = 18;
            var reclaimBefore = w.Players[0].Reclaimed;
            Send(w, crew, ActionKind.Reclaim, target: wreck);
            Step(w, 100, () => wreck.Dead);
            float credited = w.Players[0].Reclaimed - reclaimBefore;
            Test.Check("21.08", wreck.Dead && Mathf.Abs(credited - 18) < .02f,
                $"Targeted reclaim removed one wreck and credited {credited:F1} mass");

            var objective = Add(w, Role.MassStorage, P(47, 49), 2);
            Send(w, crew, ActionKind.Capture, target: objective);
            Step(w, 180, () => objective.Owner == 0);
            Test.Check("21.09", objective.Owner == 0 && objective.Def.Faction == 1 && !objective.Dead,
                $"Capture changed the live structure from seat 2 to seat {objective.Owner} and preserved its faction");

            var advanceStart = P(92, 69);
            var engineer = Add(w, Role.Engineer, advanceStart);
            var incidental = Add(w, Role.Wreck, P(98, 71), -1);
            incidental.Salvage = 17;
            var onward = P(123, 69);
            Send(w, engineer, ActionKind.Advance, onward);
            int automaticOrder = 0;
            bool staleDeleteProtected = false;
            for (int i = 0; i < 200 && engineer.First != null; i++)
            {
                w.Step(null);
                var head = engineer.First;
                if (head?.Kind == ActionKind.Reclaim && head.Target == incidental.Id)
                    automaticOrder = head.Stamp;
                if (!staleDeleteProtected && automaticOrder != 0 && incidental.Dead && head?.Kind == ActionKind.Advance)
                {
                    Send(w, engineer, ActionKind.Delete, stamp: automaticOrder);
                    staleDeleteProtected = engineer.First == head;
                }
            }
            Test.Check("21.33", automaticOrder != 0 && staleDeleteProtected && incidental.Dead && engineer.First == null && Distance(engineer, onward) < 2,
                $"An advancing engineer selected wreck {incidental.Id} without an explicit reclaim order and resumed travel to {Distance(engineer, onward):F1} units from its goal");
        }

        static void Transportation()
        {
            using var w = Fixture();
            var jet = Add(w, Role.Transport, P(24, 80));
            var passenger = Add(w, Role.Engineer, P(37, 80));
            var delivery = P(92, 101);
            Send(w, passenger, ActionKind.Load, target: jet);
            Step(w, 190, () => passenger.Carrier == jet.Id);
            bool boarded = passenger.Carrier == jet.Id && jet.Cargo.Contains(passenger.Id);
            Send(w, jet, ActionKind.Move, delivery);
            Send(w, jet, ActionKind.Unload, delivery, append: true);
            Step(w, 350, () => boarded && passenger.Carrier == 0 && jet.First == null);
            Test.Check("21.10", boarded && jet.Cargo.Count == 0 && passenger.Carrier == 0 && Distance(passenger, delivery) < 10,
                $"Passenger boarded transport {jet.Id} and unloaded {Distance(passenger, delivery):F1} units from its destination");

            var pickup = P(26, 164);
            var shuttle = Add(w, Role.Transport, pickup);
            var first = Add(w, Role.Engineer, pickup + P(4, 2));
            var drop = P(126, 164);
            Send(w, shuttle, ActionKind.Ferry, drop);
            Step(w, 410, () => first.Carrier == 0 && Distance(first, drop) < 10);
            float firstDistance = Distance(first, drop);
            Test.Check("21.11", first.Carrier == 0 && firstDistance < 10 && shuttle.First?.Kind == ActionKind.Ferry,
                $"Ferry collected an idle engineer and left it {firstDistance:F1} units from the delivery point");
            var second = Add(w, Role.Engineer, pickup + P(2, -4));
            Step(w, 420, () => second.Carrier == 0 && Distance(second, drop) < 10);
            Test.Check("21.34", firstDistance < 10 && second.Carrier == 0 && Distance(second, drop) < 10 &&
                shuttle.First?.Kind == ActionKind.Ferry && shuttle.First.Origin == pickup && shuttle.First.Pos == drop,
                $"The same ferry route delivered a later arrival {Distance(second, drop):F1} units from its goal and stayed active");
        }

        static void QueueSequences()
        {
            using var w = Fixture();
            var tank = Add(w, Role.Tank, P(32, 70));
            Send(w, tank, ActionKind.Move, P(48, 70));
            for (int i = 0; i < 90; i++)
                Send(w, tank, ActionKind.Move, i % 2 == 0 ? P(58, 70) : P(48, 70), append: true);
            Test.Check("21.19", tank.Orders.Count == 91 && tank.Orders[0].Pos == P(48, 70) &&
                tank.Orders.Select(o => o.Stamp).Distinct().Count() == 91 && tank.Orders[90].Pos == P(48, 70),
                $"Append kept the original waypoint and stored {tank.Orders.Count} distinct nodes in shift-queue order");
            int queued = tank.Orders.Count;
            Step(w, 270);
            Test.Check("21.20", queued == 91 && tank.Orders.Count < 88 && tank.Orders.Count > 0,
                $"The simulation consumed {queued - tank.Orders.Count} entries from the {queued}-entry queue");

            var crew = Add(w, Role.Engineer, P(55, 125));
            var wreck = Add(w, Role.Wreck, P(64, 125), -1);
            wreck.Salvage = 9;
            var plan = w.Find(0, Role.Generator);
            var site = w.Snap(plan, P(64, 125));
            var next = P(97, 125);
            Send(w, crew, ActionKind.Reclaim, target: wreck);
            Send(w, crew, ActionKind.Build, site, append: true, text: plan.Id);
            Send(w, crew, ActionKind.Move, next, append: true);
            string kinds = string.Join(", ", crew.Orders.Select(o => o.Kind));
            Test.Check("21.24", kinds == "Reclaim, Build, Move", $"One queue held {kinds} in that order");
            int reclaimedAt = -1, beganAt = -1, completedAt = -1, movedAt = -1;
            for (int i = 0; i < 330 && movedAt < 0; i++)
            {
                w.Step(null);
                var plant = w.Units.Find(u => !u.Dead && u.Def == plan && Distance(u, site) < 2);
                if (reclaimedAt < 0 && wreck.Dead) reclaimedAt = w.Tick;
                if (beganAt < 0 && plant != null) beganAt = w.Tick;
                if (completedAt < 0 && plant?.Ready == true) completedAt = w.Tick;
                if (Distance(crew, next) < 2) movedAt = w.Tick;
            }
            Test.Check("21.26", reclaimedAt >= 0 && beganAt > reclaimedAt && completedAt >= beganAt,
                $"Reclaim completed at tick {reclaimedAt}, and construction started at {beganAt} and completed at {completedAt}");
            Test.Check("21.25", completedAt >= 0 && movedAt > completedAt && Distance(crew, next) < 2,
                $"Construction completed at tick {completedAt} before the engineer arrived at its move target at {movedAt}");
        }

        static void Waypoints()
        {
            using var w = Fixture();
            var tank = Add(w, Role.Tank, P(65, 68));
            Send(w, tank, ActionKind.Move, P(66, 68));
            Send(w, tank, ActionKind.Move, P(85, 68), append: true);
            Send(w, tank, ActionKind.Move, P(93, 83), append: true);
            var rig = new GameObject("Order gestures");
            rig.SetActive(false);
            var game = rig.AddComponent<Game>();
            var camera = rig.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 26;
            camera.aspect = 1.5f;
            camera.transform.SetPositionAndRotation(new Vector3(81, 40, 72), Quaternion.Euler(90, 0, 0));
            game.W = w;
            game.Selected.Add(tank.Id);
            try
            {
                var counts = Signals.CheckOrderPath(game, camera);
                Test.Check("21.21", counts.vertices > 42 && counts.disabled == 0,
                    $"The tactical path renderer produced {counts.vertices} vertices when enabled and {counts.disabled} when disabled");

                var expectedStamp = tank.Orders[1].Stamp;
                var revised = P(88, 76);
                bool sent = game.CheckWaypointGesture(camera, tank.Orders[1], revised, out var edit);
                Step(w, 20, () => tank.Orders.Count == 2);
                w.Issue(edit);
                bool drawn = sent && edit.Target == expectedStamp && tank.First?.Stamp == expectedStamp && tank.First.Pos == revised &&
                    tank.Orders.Count == 2 && tank.Orders[1].Origin == revised;
                Test.Check("21.22", drawn,
                    $"Dragging a projected marker emitted order stamp {edit?.Target ?? 0}, and moved the surviving waypoint to {tank.First?.Pos}");

                Send(w, tank, ActionKind.Delete, value: 1, stamp: expectedStamp);
                bool deleted = tank.Orders.Count == 1 && tank.First?.Pos == P(93, 83);
                Send(w, tank, ActionKind.Edit, P(99, 90), value: 0, stamp: expectedStamp);
                Test.Check("21.23", drawn && deleted && tank.First?.Pos == P(93, 83),
                    $"Deleting previous stamp {expectedStamp} after the queue shifted left {tank.Orders.Count} order, and a stale edit left it at {tank.First?.Pos}");

                var crew = Add(w, Role.Engineer, P(66, 61));
                var wreck = Add(w, Role.Wreck, P(69, 62), -1);
                wreck.Salvage = 92;
                var center = P(81, 69);
                Send(w, crew, ActionKind.AreaReclaim, center, value: 16);
                Step(w, 12, () => crew.First?.Target == wreck.Id);
                bool working = crew.First?.Target == wreck.Id;
                game.Selected.Clear();
                game.Selected.Add(crew.Id);
                var newArea = P(91, 77);
                Command areaEdit = null;
                bool areaDrag = working && game.CheckWaypointGesture(camera, crew.First, newArea, out areaEdit);
                if (areaDrag) w.Issue(areaEdit);
                Test.Check("21.22", areaDrag && crew.First.Pos == newArea && crew.First.Target == 0,
                    $"Dragging the reclaim area's center to {newArea} left the radius at {crew.First?.Value ?? 0} and cleared the live wreck target");
            }
            finally
            {
                game.W = null;
                UnityEngine.Object.DestroyImmediate(rig);
            }
        }

        static void FactoryRoutes()
        {
            using var w = Fixture();
            var yard = Add(w, Role.Factory, P(93, 143), branch: Branch.Land);
            var helper = Add(w, Role.Factory, P(103, 143), branch: Branch.Land);
            var light = w.Find(0, Role.Scout, 1, Branch.Land);
            var tank = w.Find(0, Role.Tank, 1, Branch.Land);
            var waypoint = P(133, 143);
            var east = P(154, 143);
            var north = P(154, 156);
            Send(w, yard, ActionKind.Rally, waypoint);
            Send(w, yard, ActionKind.Rally, east, append: true, value: (int)ActionKind.Patrol);
            Send(w, yard, ActionKind.Rally, north, append: true, value: (int)ActionKind.Advance);
            Send(w, yard, ActionKind.Train, text: light.Id);
            Send(w, yard, ActionKind.Train, text: tank.Id);

            w.Step(null);
            float alone = yard.Project;
            Send(w, helper, ActionKind.Assist, target: yard);
            w.Step(null);
            float assisted = yard.Project - alone;
            Test.Check("21.32", assisted > alone * 1.35f && helper.First?.Target == yard.Id,
                $"Factory assistance moved production by {assisted:P2} in one tick versus {alone:P2} alone");
            Send(w, yard, ActionKind.Repeat);

            Step(w, 120, () => w.Units.Any(u => u.Def == light));
            var first = w.Units.Find(u => u.Def == light);
            bool validRoute = first != null && first.Orders.Count == 3;
            Test.Check("21.27", validRoute && first.Orders[0].Kind == ActionKind.Move && first.Orders[0].Pos == waypoint,
                $"First reinforcement inherited {first?.Orders.Count ?? 0} rally orders starting at {first?.First?.Pos}");
            Test.Check("21.28", validRoute && first.Orders[1].Kind == ActionKind.Patrol && first.Orders[1].Pos == east,
                $"A new reinforcement inherited a patrol node at {east} as the second rally order");
            Test.Check("21.29", validRoute && first.Orders[2].Kind == ActionKind.Advance && first.Orders[2].Pos == north,
                $"A new reinforcement inherited attack-move as its final rally leg to {north}");

            string cycle = string.Join(", ", yard.Queue);
            Test.Check("21.30", yard.Repeat && yard.Queue.Count == 2 && yard.Queue[0] == tank.Id && yard.Queue[1] == light.Id,
                $"The completed first item cycled to the end of the active production queue: {cycle}");
            Step(w, 680, () => w.Units.Count(u => u.Def == light || u.Def == tank) >= 7);
            int built = w.Units.Count(u => u.Def == light || u.Def == tank);
            Test.Check("21.31", built >= 7 && yard.Queue.Count == 2 && yard.Repeat,
                $"A two-entry queue built {built} reinforcements without new train commands and retained {yard.Queue.Count} entries");
        }

        static void FactoryRouteExecution()
        {
            using var w = Fixture();
            var patrolYard = Add(w, Role.Factory, P(54, 93), branch: Branch.Land);
            Vector2 port = P(88, 84), starboard = P(88, 107);
            var scout = w.Find(0, Role.Scout, 1, Branch.Land);
            Send(w, patrolYard, ActionKind.Rally, port, value: (int)ActionKind.Patrol);
            Send(w, patrolYard, ActionKind.Rally, starboard, append: true, value: (int)ActionKind.Patrol);
            Send(w, patrolYard, ActionKind.Train, text: scout.Id);
            Step(w, 180, () => w.Units.Exists(u => u.Def == scout));
            var patroller = w.Units.Find(u => u.Def == scout);
            int first = -1, second = -1, loop = -1;
            if (patroller != null)
            {
                Step(w, 210, () => Distance(patroller, port) < 2);
                if (Distance(patroller, port) < 2) first = w.Tick;
                Step(w, 210, () => Distance(patroller, starboard) < 2);
                if (Distance(patroller, starboard) < 2) second = w.Tick;
                Step(w, 210, () => Distance(patroller, port) < 2);
                if (Distance(patroller, port) < 2) loop = w.Tick;
            }
            Test.Check("21.28", first >= 0 && second > first && loop > second && patroller?.First?.Kind == ActionKind.Patrol,
                $"A produced scout visited the first node at tick {first}, the second at {second}, and returned to the first at {loop}");

            var battleYard = Add(w, Role.Factory, P(54, 177), branch: Branch.Land);
            var target = Add(w, Role.MassStorage, P(114, 177), 2);
            var targetHP = target.HP;
            var tank = w.Find(0, Role.Tank, 1, Branch.Land);
            Vector2 goal = P(161, 177);
            Send(w, battleYard, ActionKind.Rally, goal, value: (int)ActionKind.Advance);
            Send(w, battleYard, ActionKind.Train, text: tank.Id);
            Step(w, 380, () => target.HP < targetHP);
            var attacker = w.Units.Find(u => u.Def == tank);
            Test.Check("21.29", attacker?.First?.Kind == ActionKind.Advance && target.HP < targetHP && Distance(attacker, goal) > 10,
                $"A tank on factory attack-move changed the encountered target from {targetHP:F0} to {target.HP:F0} HP before reaching the rally point");
        }
    }

    public partial class Game
    {
        internal bool CheckWaypointGesture(Camera camera, Order order, Vector2 destination, out Command edit)
        {
            fieldPointerCamera = camera;
            fieldPointerPixel = camera.WorldToScreenPoint(FieldWaypointWorld(order.Pos));
            var gesture = PickWaypoint(false);
            Cursor = destination;
            if (gesture != null) EditFieldOrder(gesture, false);
            edit = pending.Count > 0 ? pending[pending.Count - 1] : null;
            pending.Clear();
            return gesture?.Waypoint == order && edit?.Kind == ActionKind.Edit;
        }
    }

    public sealed partial class Signals
    {
        internal static (int vertices, int disabled) CheckOrderPath(Game game, Camera camera)
        {
            const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
            using var handler = new Signals(game.W);
            using var frame = new CameraFrame();
            frame.Begin(camera, new Rect(0, 0, 900, 600));
            object mesh = typeof(SignalCanvas).GetField("mesh", privateInstance).GetValue(frame.Canvas);
            var vertices = (List<Vector3>)typeof(SignalMesh).GetField("vertices", privateInstance).GetValue(mesh);
            game.Ranges = false;
            handler.DrawSelectedCues(game, frame);
            int enabled = vertices.Count;
            game.Paths = false;
            frame.Begin(camera, new Rect(0, 0, 900, 600));
            handler.DrawSelectedCues(game, frame);
            return (enabled, vertices.Count);
        }
    }
}
