using System;
using System.Linq;
using UnityEngine;

namespace Tide
{
    public static class PowerLoss
    {
        public static void Run()
        {
            AimThroughOutage("2.heavy3");
            AimThroughOutage("0.commander");
            AttackMove();
            Radar();
            PartialSupply();
            Fighter();
            Construction("0.commander");
            Construction("0.engineer1");
            foreach (string id in new[] { "0.heavy2", "2.heavy3", "0.turret1", "0.commander", "3.walker4", "0.engineer1", "0.land1" })
            {
                using var arena = Arena();
                using var fleet = new Fleet(arena);
                fleet.CheckPoseChanges(id);
            }
        }

        static World Arena()
        {
            var map = new CustomMap {
                Size = 300, Resolution = 2, Heights = new[] { 2f, 2f, 2f, 2f },
                Starts = new[] { new Vector2(20, 20), new Vector2(280, 280) },
                Deposits = Array.Empty<Deposit>(), Rocks = Array.Empty<Vector2>(),
                Trees = Array.Empty<Vector2>(), Ruins = Array.Empty<Vector2>()
            };
            var w = new World(new Setup {
                Mode = Rule.Sandbox, Map = MapKind.Custom, Custom = JsonUtility.ToJson(map),
                Fog = false, Income = 0, Seats = new[] { new Seat(), new Seat { Team = 1, Spawn = 1 } }
            });
            foreach (var u in w.Units) w.Remove(u);
            return w;
        }

        static void AimThroughOutage(string id)
        {
            using var w = Arena();
            using var fleet = new Fleet(w);
            var unit = w.Add(w.Specs[id], 0, new Vector2(100, 100));
            if (unit.Role == Role.Commander) unit.Enhancements.Add(Enhancement.Shield);
            var target = w.Add(w.Specs["0.land1"], 1, new Vector2(118, 108));
            var gun = unit.Mounts[0];
            gun.Cooldown = 2;
            for (int i = 0; i < 12; i++) w.Step(null);
            var before = fleet.PowerLossPose(unit);
            w.Players[0].Energy = 0;
            bool tracked = true;
            float jump = 0;
            for (int i = 0; i < 16; i++)
            {
                w.Step(null);
                tracked &= unit.PowerStarved && unit.Target == target.Id && gun.Target == target.Id;
                jump = Mathf.Max(jump, Quaternion.Angle(before, fleet.PowerLossPose(unit)));
            }
            Test.Check("10.05", tracked && jump < .1f && gun.Sequence == 0 && gun.Cooldown == 0,
                $"{id} kept aim {tracked}, maximum pose change {jump:F2}°, shots during outage {gun.Sequence}.");
            target.Pos += Vector2.up * 10;
            float initial = gun.Yaw;
            for (int i = 0; i < 6; i++) w.Step(null);
            float turn = Mathf.Abs(Mathf.DeltaAngle(initial, gun.Yaw));
            bool held = gun.Target == target.Id && gun.Sequence == 0;
            w.Players[0].Energy = 500;
            w.Step(null);
            Test.Check("10.06", held && turn > 10 && gun.Sequence == 1 && unit.Target == target.Id,
                $"{id} tracked a {turn:F1}° change without firing and fired {gun.Sequence} times at restart.");
            w.Players[0].Energy = 0;
            w.Step(null);
            Test.Check("10.06", (!unit.Def.Guns[0].Sweeping || gun.Burst == 0) && !gun.BeamEnd.HasValue && gun.Sequence == 1 &&
                unit.Target == target.Id && gun.Target == target.Id,
                $"{id} stopped firing mid-attack and retained its contact.");
            w.Remove(target);
            w.Step(null);
            Test.Check("10.06", unit.Target == 0 && gun.Target == 0, $"{id} released a destroyed contact while out of power.");
        }

        static void Construction(string id)
        {
            using var w = Arena();
            using var fleet = new Fleet(w);
            var worker = w.Add(w.Specs[id], 0, new Vector2(100, 100));
            var site = w.Add(w.Specs["0.gen1"], 0, new Vector2(110, 104), .25f);
            w.Issue(new Command { Kind = ActionKind.Repair, Ids = new[] { worker.Id }, Target = site.Id });
            w.Step(null);
            float progress = site.Progress;
            var before = fleet.PowerLossPose(worker, tool: true);
            w.Players[0].Energy = 0;
            w.Step(null);
            float jump = Quaternion.Angle(before, fleet.PowerLossPose(worker, tool: true));
            bool stalled = worker.Power == 0 && site.Progress == progress && worker.First?.Target == site.Id;
            w.Players[0].Energy = 500;
            w.Step(null);
            Test.Check("06.01", progress > .25f && stalled && jump < 1 && site.Progress > progress,
                $"{id} tool moved {jump:F2}° on construction stall, progress {progress:F4} to {site.Progress:F4} after restart.");
        }

        static void PartialSupply()
        {
            using var w = Arena();
            w.Config.Income = 1;
            var p = w.Players[0];
            p.Energy = 0;
            var plant = w.Add(w.Specs["0.hydro1"], 0, new Vector2(50, 50));
            var radar = w.Add(w.Specs["0.radar2"], 0, new Vector2(100, 100));
            int changes = 0, paid = 0;
            for (int i = 0; i < 100; i++)
            {
                bool powered = radar.Powered;
                w.Step(null);
                if (powered != radar.Powered) changes++;
                if (radar.Powered) paid++;
            }
            float balance = (100 * plant.Def.EnergyIn - paid * radar.Def.Drain) * World.Dt;
            Test.Check("03.17", changes < 10 && paid > 0 && paid < 100 && p.Energy < radar.Def.Drain && Mathf.Abs(balance - p.Energy) < .01f,
                $"Radar on partial supply switched {changes} times in 10 seconds, powered for {paid} ticks with {p.Energy:F1} energy left.");
            p.Energy = 0;
            w.Step(null);
            bool dark = radar.PowerStarved;
            w.Add(plant.Def, 0, new Vector2(60, 50));
            w.Step(null);
            Test.Check("03.17", dark && radar.Powered && p.Energy < radar.Def.Drain,
                $"A second generator restored radar immediately with {p.Energy:F1} energy left.");
        }

        static void Fighter()
        {
            using var w = Arena();
            var plane = w.Add(w.Specs["0.fighter2"], 0, new Vector2(100, 100));
            var target = w.Add(w.Specs["0.airscout1"], 1, new Vector2(100, 125));
            plane.Mounts[0].Cooldown = 2;
            w.Step(null);
            w.Players[0].Energy = 0;
            // Large battles plan movement in a separate world before the tick.
            for (int i = 0; i < 1000; i++)
                w.Add(w.Specs["0.wall1"], 0, new Vector2(160 + i % 40 * 3, 160 + i / 40 * 3));
            for (int i = 0; i < 4; i++)
            {
                w.PrepareMovement();
                w.Step(null);
            }
            var phase = w.FlightPhase(plane);
            Test.Check("10.06", plane.PowerStarved && !target.Dead && phase is World.FlightMode.Pursue or World.FlightMode.Extend,
                $"Interceptor phase {phase}, target alive {!target.Dead}, power lost {plane.PowerStarved}.");
        }

        static void AttackMove()
        {
            using var w = Arena();
            var unit = w.Add(w.Specs["2.heavy3"], 0, new Vector2(100, 100));
            var target = w.Add(w.Specs["0.land1"], 1, new Vector2(100, 126));
            unit.Mounts[0].Cooldown = 5;
            w.Issue(new Command { Kind = ActionKind.Advance, Ids = new[] { unit.Id }, Pos = new Vector2(225, 100) });
            for (int i = 0; i < 10; i++) w.Step(null);
            var start = unit.Pos;
            int drops = 0;
            for (int i = 0; i < 30; i++)
            {
                w.Players[0].Energy = i % 2 == 0 ? 0 : 100;
                w.Step(null);
                if (unit.Target != target.Id) drops++;
            }
            float drift = Vector2.Distance(start, unit.Pos);
            Test.Check("21.03", unit.First?.Kind == ActionKind.Advance && drops == 0 && drift < .01f,
                $"Attack-move dropped its in-range target {drops} times and drifted {drift:F2} units across power cuts.");
            w.Issue(new Command { Kind = ActionKind.Toggle, Ids = new[] { unit.Id } });
            w.Step(null);
            Test.Check("03.16", unit.Off && !unit.PowerStarved && unit.Target == 0 && w.Players[0].EnergySpend == 0,
                "Manual shutdown still turns off tracking and upkeep.");
        }

        static void Radar()
        {
            using var w = Arena();
            using var fleet = new Fleet(w);
            var radar = w.Add(w.Specs["0.mobileradar2"], 0, new Vector2(90, 90));
            var start = fleet.PowerLossPose(radar);
            w.Players[0].Energy = 0;
            w.Step(null);
            var stopped = fleet.PowerLossPose(radar);
            for (int i = 0; i < 14; i++) w.Step(null);
            var held = fleet.PowerLossPose(radar);
            w.Players[0].Energy = 500;
            w.Step(null);
            var resumed = fleet.PowerLossPose(radar);
            w.Step(null);
            float step = Quaternion.Angle(resumed, fleet.PowerLossPose(radar));
            Test.Check("10.05", Quaternion.Angle(start, stopped) < 5 && Quaternion.Angle(held, stopped) < .1f &&
                Quaternion.Angle(held, resumed) < 5 && step > 4 && step < 5,
                $"Mobile radar moved {Quaternion.Angle(start, stopped):F1}° at cutoff, {Quaternion.Angle(held, resumed):F1}° at restart, then {step:F1}°.");
        }
    }

    public sealed partial class Fleet
    {
        internal void CheckPoseChanges(string id)
        {
            var unit = world.Add(world.Specs[id], 0, new Vector2(100, 100));
            bool builder = unit.Def.Builder;
            var design = GetDesign(unit.Def, unit.Id);
            var parts = design.Parts.Where(p => p.Motion is Motion.Gun or Motion.Housing or Motion.Traverse
                or Motion.Torso or Motion.Tool or Motion.Door or Motion.Fabricator or Motion.Hoist).ToArray();
            var previous = new UnityEngine.Pose[parts.Length];
            float atEvent = 0, shift = 0, perFrame = 0;
            // PoseHistory allows 1.5x traverse for parallax, per axis. Check the combined
            // rotation at 60 Hz including hull movement and pitch.
            float traverse = unit.Def.Guns.Select(g => g.Traverse).DefaultIfEmpty().Max();
            float degreesPerSecond = Mathf.Clamp(traverse * 1.5f, 120, 270);
            float frameLimit = Mathf.Max(4, (Mathf.Sqrt(2) * degreesPerSecond + unit.Def.Turn) / 60 + .1f);
            bool Smooth() => atEvent < .1f && shift < .0001f && perFrame > 0 && perFrame < frameLimit;
            string Report() => $"Tick boundary {atEvent:F2}°, pivot shift {shift:F5}, max frame {perFrame:F2}°.";
            void Sample(float alpha)
            {
                PoseAlpha = alpha;
                float time = (world.Tick - 1 + alpha) * World.Dt;
                float heading = StriderFacing(unit, Mathf.LerpAngle(unit.PrevFacing, unit.Facing, alpha));
                var p = Vector2.Lerp(unit.Prev, unit.Pos, alpha);
                float movement = 0;
                float travel = Travel(unit, design, p, ScaleOf(unit), time, ref heading, ref movement,
                    out _, out _, out _);
                time += unit.Id * .1564f;
                var body = Quaternion.Euler(0, heading, 0);
                float phase = GaitPhase(unit.Def, time, travel);
                var history = BeginPose(unit, design, body, time, phase, movement);
                var cycle = unit.Role == Role.Factory ? ProductionCycle(unit) : default;
                for (int i = 0; i < parts.Length; i++)
                {
                    Pose(parts[i], unit.Def, unit, body, time, phase, movement, travel, out var pivot, out var turn,
                        new Vector3(p.x, unit.Y, p.y), factoryCycle: cycle, history: history);
                    var pose = new UnityEngine.Pose(body * pivot, body * turn);
                    float delta = Quaternion.Angle(previous[i].rotation, pose.rotation);
                    if (alpha == 0)
                    {
                        atEvent = Mathf.Max(atEvent, delta);
                        shift = Mathf.Max(shift, Vector3.Distance(previous[i].position, pose.position));
                    }
                    else perFrame = Mathf.Max(perFrame, delta);
                    previous[i] = pose;
                }
            }
            void Advance(int ticks)
            {
                for (int tick = 0; tick < ticks; tick++)
                {
                    world.Step(null);
                    // The end of one tick and the start of the next are the same instant.
                    for (int frame = 0; frame <= 6; frame++) Sample(frame / 6f);
                }
            }
            void Order(ActionKind kind, int target = 0) =>
                world.Issue(new Command { Kind = kind, Ids = new[] { unit.Id }, Target = target });

            if (unit.Role == Role.Factory)
            {
                unit.Queue.Add("0.tank1");
                unit.Project = unit.PrevProject = .5f;
                Sample(1);
                perFrame = 0;
                Order(ActionKind.RemoveProduction);
                Advance(10);
                Test.Check("10.05", unit.Queue.Count == 0 && Smooth(), $"{id} cancelled production. {Report()}");
                return;
            }

            if (unit.Role != Role.Engineer)
            {
                foreach (var mount in unit.Mounts) mount.Cooldown = 2;
                var enemy = world.Add(world.Specs["0.land1"], 1, new Vector2(117, 108));
                for (int i = 0; i < 14; i++) world.Step(null);
                Sample(1);
                bool acquired = unit.Target == enemy.Id;
                var initial = previous.ToArray();
                perFrame = 0;
                if (unit.Def.Building) enemy.Pos = new Vector2(240, 240);
                else world.Remove(enemy);
                Advance(1);
                bool released = unit.Target == 0 && unit.Mounts.All(m => m.Target == 0);
                Advance(31);
                float turn = initial.Select((p, i) => Quaternion.Angle(p.rotation, previous[i].rotation)).Max();
                Test.Check("10.05", acquired && released && turn > 25 && Smooth(),
                    $"{id} lost its target and returned {turn:F1}° to rest. {Report()}");
            }
            else Sample(1);

            atEvent = shift = perFrame = 0;
            bool changed;
            if (builder)
            {
                var site = world.Add(world.Specs["0.gen1"], 0, new Vector2(110, 104), .1f);
                Order(ActionKind.Repair, site.Id);
                Advance(9);
                changed = unit.First?.Target == site.Id && site.Progress > .1f;
                Order(ActionKind.Stop);
                Advance(20);
                changed &= unit.First == null;
            }
            else
            {
                var next = world.Add(world.Specs["0.land1"], 1, new Vector2(84, 108));
                next.HP = next.MaxHP = 100000;
                Order(ActionKind.Attack, next.Id);
                Advance(13);
                changed = unit.Target == next.Id;
                Order(ActionKind.Toggle);
                Advance(3);
                changed &= unit.Off;
                Order(ActionKind.Toggle);
                world.Remove(next);
                var replacement = world.Add(world.Specs["0.land1"], 1, new Vector2(116, 110));
                replacement.HP = replacement.MaxHP = 100000;
                Advance(20);
                changed &= !unit.Off && unit.Target == replacement.Id;
            }
            Test.Check("10.05", changed && Smooth(),
                $"{id} {(builder ? "started and stopped work" : "switched off, restarted and retargeted")}. {Report()}");
        }

        internal Quaternion PowerLossPose(Unit u, bool tool = false)
        {
            PoseAlpha = 1;
            var motion = tool ? Motion.Tool : u.Role == Role.Radar ? Motion.Sweep : Motion.Gun;
            var part = GetDesign(u.Def, u.Id).Parts.First(p => p.Motion == motion && p.Index == 0);
            var body = Quaternion.Euler(0, StriderFacing(u, u.Facing), 0);
            Pose(part, u.Def, u, body, world.Tick * World.Dt, 0, 0, 0, out _, out var rotation,
                new Vector3(u.Pos.x, u.Y, u.Pos.y));
            return body * rotation;
        }
    }
}
