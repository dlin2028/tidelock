using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public static class Individuals
    {
        public static void Run()
        {
            IndependentUnits();
            Hardpoints();
            WeaponCategories();
            HorizontalLimits();
            Cadence();
            FireOnTheMove();
            Engagement();
            Recovery();
            Factions();
        }

        static void IndependentUnits()
        {
            using var w = FlatWorld();
            Unit eastbound = Add(w, "0.tank1", 0, 35, 53);
            Unit northbound = Add(w, "0.tank1", 0, 35, 77);
            Vector2 startA = eastbound.Pos, startB = northbound.Pos;
            w.Step(new[] { Order(eastbound, ActionKind.Move, 0, pos: new Vector2(80, 53)), Order(northbound, ActionKind.Move, 0, pos: new Vector2(35, 122)) });
            Advance(w, 19);
            Vector2 a = eastbound.Pos - startA, b = northbound.Pos - startB;
            Test.Check("10.01", a.x > 4 && Mathf.Abs(a.y) < 2.5f && b.y > 6 && Mathf.Abs(b.x) < .1f,
                $"Two tanks on separate orders moved {a.ToString("F1")} eastbound and {b.ToString("F1")} northbound");
            Unit opponent = Add(w, "1.tank1", 1, 88, 140);
            float full = eastbound.MaxHP;
            w.Hit(eastbound, 63, opponent.Id);
            Test.Check("10.02", Near(eastbound.HP, full - 63) && Near(northbound.HP, full) && !eastbound.Dead,
                $"A hit changed only its recipient to {eastbound.HP:F1} HP and the other tank kept {northbound.HP:F1} HP");

            float before = eastbound.HP;
            w.Hit(opponent, opponent.HP, eastbound.Id);
            Test.Check("10.03", opponent.Dead && eastbound.Level == 1 && eastbound.Kills == 1 && eastbound.Experience >= 50 &&
                eastbound.MaxHP > full && eastbound.HP > before && northbound.Level == 0 && Near(northbound.MaxHP, full),
                $"One credited kill gave {eastbound.Experience:F0} XP, rank {eastbound.Level}, and {eastbound.MaxHP:F0} maximum HP while the second tank stayed rank {northbound.Level}");
        }

        static void Hardpoints()
        {
            using var w = FlatWorld();
            Unit tank = Add(w, "0.heavy3", 0, 100, 100);
            Unit surface = Add(w, "1.heavy3", 1, 131, 100);
            Unit aircraft = Add(w, "1.fighter3", 1, 100, 113);
            Unit closer = Add(w, "1.heavy3", 1, 79, 100);
            w.Step(new[] {
                Order(tank, ActionKind.Attack, 0, surface.Id),
                Order(closer, ActionKind.Stance, 1, value: 2),
                Order(surface, ActionKind.Stance, 1, value: 2),
                Order(aircraft, ActionKind.Stance, 1, value: 2),
                Order(aircraft, ActionKind.Patrol, 1, pos: new Vector2(180, 113))
            });
            float firstYaw = tank.Mounts[0].Yaw;
            float initialPitch = tank.Mounts[1].Pitch;
            int commanded = tank.Mounts[0].Target, automatic = tank.Mounts[1].Target;
            var fired = new HashSet<Shot>();
            Remember(w, tank, fired);
            for (int n = 0; n < 11; n++)
            {
                w.Step(null);
                Remember(w, tank, fired);
            }
            int surfaceShots = 0, airShots = 0;
            foreach (Shot shot in fired)
            {
                if (shot.Gun == tank.Def.Guns[0]) surfaceShots++;
                if (shot.Gun == tank.Def.Guns[1]) airShots++;
            }
            int parts = Fleet.ProbeWeaponParts(w, tank, out float[] alignment);
            Test.Check("10.04", commanded == surface.Id && tank.First?.Target == surface.Id && surfaceShots > 0 &&
                Vector2.Distance(tank.Pos, closer.Pos) < Vector2.Distance(tank.Pos, surface.Pos),
                $"The ordered hull was {surface.Id}, skipping closer hull {closer.Id}; the commanded mount fired {surfaceShots} rounds");
            Test.Check("10.05", commanded == surface.Id && automatic == aircraft.Id && surfaceShots > 0 && airShots > 0 && parts == 3,
                $"The surface gun aimed at hull {commanded} and fired {surfaceShots} times, the anti-air mount aimed at aircraft {automatic} and fired {airShots} times, and both slots had rendered weapon parts");
            float finalYaw = tank.Mounts[0].Yaw;
            Test.Check("10.06", firstYaw > 1 && firstYaw < 89 && Mathf.Abs(Mathf.DeltaAngle(finalYaw, 90)) < 5 &&
                alignment[0] > .999f,
                $"The turret traversed {firstYaw:F1}° on its first tick, then reached {finalYaw:F1}° from the rendered chassis heading {tank.Facing:F1}°");
            float finalPitch = tank.Mounts[1].Pitch;
            Test.Check("10.07", aircraft.Ready && tank.Mounts[1].Target == aircraft.Id &&
                initialPitch > 8 && finalPitch > 15 && alignment[1] > .999f,
                $"Anti-air pitch rose from {initialPitch:F1}° to {finalPitch:F1}° tracking aircraft {tank.Mounts[1].Target}, model alignment {alignment[1]:F5}");
        }

        static void WeaponCategories()
        {
            using var w = FlatWorld();
            Unit tank = Add(w, "0.tank1", 0, 80, 80);
            Unit aa = Add(w, "0.aa1", 0, 160, 80);
            Unit aircraft = Add(w, "1.fighter1", 1, 80, 93);
            Unit land = Add(w, "1.heavy3", 1, 160, 93);
            w.Step(new[] { Order(aircraft, ActionKind.Stance, 1, value: 2), Order(land, ActionKind.Stance, 1, value: 2) });
            bool rejected = tank.Target == 0 && aa.Target == 0 && w.Shots.Count == 0;
            Unit airTarget = Add(w, "1.fighter1", 1, 160, 101);
            Unit landTarget = Add(w, "1.heavy3", 1, 80, 101);
            w.Step(new[] { Order(airTarget, ActionKind.Stance, 1, value: 2), Order(landTarget, ActionKind.Stance, 1, value: 2) });
            bool surfaceShot = false, airShot = false;
            for (int tick = 0; tick < 4; tick++)
            {
                foreach (Shot shot in w.Shots)
                {
                    surfaceShot |= shot.Source == tank.Id && shot.Target == landTarget.Id;
                    airShot |= shot.Source == aa.Id && shot.Target == airTarget.Id;
                }
                w.Step(null);
            }
            Test.Check("10.13", rejected && tank.Target == landTarget.Id && aa.Target == airTarget.Id && surfaceShot && airShot,
                $"Ground and AA guns ignored nearer incompatible targets, then fired at matching hull {tank.Target} and aircraft {aa.Target}");
        }

        static void HorizontalLimits()
        {
            using (var w = FlatWorld())
            {
                Unit gun = Add(w, "0.arty1", 0, 60, 60);
                Unit insideDeadZone = Add(w, "1.heavy3", 1, 55, 60);
                Unit beyondRange = Add(w, "1.heavy3", 1, 60, 120);
                w.Step(new[] { Order(insideDeadZone, ActionKind.Stance, 1, value: 2), Order(beyondRange, ActionKind.Stance, 1, value: 2) });
                int rejected = gun.Mounts[0].Target;
                int shotsBefore = w.Shots.Count;
                Unit eligible = Add(w, "1.heavy3", 1, 60, 86);
                w.Step(new[] { Order(eligible, ActionKind.Stance, 1, value: 2) });
                int shotTarget = w.Shots.Count > 0 ? w.Shots[0].Target : 0;
                Test.Check("10.09", rejected == 0 && shotsBefore == 0 && shotTarget == eligible.Id,
                    $"The battery skipped a target 5 units away inside minimum {gun.Def.Guns[0].Min:F0} and fired at ID {shotTarget} at 26 units");
                Test.Check("10.10", rejected == 0 && gun.Mounts[0].Target == eligible.Id && shotTarget == eligible.Id,
                    $"The battery skipped a target 60 units away beyond maximum {gun.Def.Guns[0].Range:F0} and acquired ID {gun.Mounts[0].Target} at 26 units");
            }

            using (var w = FlatWorld())
            {
                Unit fighter = Add(w, "0.fighter1", 0, 110, 110);
                Unit rear = Add(w, "1.fighter1", 1, 110, 98);
                rear.Facing = 180;
                w.Step(new[] { Order(rear, ActionKind.Stance, 1, value: 2) });
                bool skippedRear = fighter.Mounts[0].Target == 0 && w.Shots.Count == 0;
                Unit ahead = Add(w, "1.fighter1", 1, 110, 125);
                w.Step(new[] { Order(ahead, ActionKind.Stance, 1, value: 2) });
                Test.Check("10.08", skippedRear && fighter.Mounts[0].Target == ahead.Id && w.Shots.Count == 1,
                    $"A {fighter.Def.Guns[0].Arc:F0}° fighter arc excluded a nearer enemy astern and fired ahead at unit {fighter.Mounts[0].Target}");
            }
        }

        static void Cadence()
        {
            using (var w = FlatWorld())
            {
                Unit tank = Add(w, "0.tank1", 0, 70, 70);
                Unit target = Add(w, "1.heavy3", 1, 70, 91);
                List<int> ticks = FireTimes(w, tank, target, 27);
                int delay = ticks.Count < 2 ? 0 : ticks[1] - ticks[0];
                float expected = tank.Def.Guns[0].Reload;
                Test.Check("10.11", ticks.Count >= 2 && Mathf.Abs(delay * World.Dt - expected) <= World.Dt + .001f,
                    $"The single-shot turret fired at ticks {string.Join(", ", ticks)} against a {expected:F2}s reload ({delay * World.Dt:F2}s observed)");
            }
            using (var w = FlatWorld())
            {
                Unit raider = Add(w, "1.tank1", 0, 70, 70);
                Unit target = Add(w, "1.heavy3", 1, 70, 90);
                List<int> ticks = FireTimes(w, raider, target, 32);
                float split = ticks.Count >= 3 ? (ticks[1] - ticks[0]) * World.Dt : 0;
                float reload = ticks.Count >= 3 ? (ticks[2] - ticks[1]) * World.Dt : 0;
                Test.Check("10.12", ticks.Count >= 4 && split > 0 &&
                    Mathf.Abs(split - raider.Def.Guns[0].SalvoDelay) <= World.Dt + .001f && reload > 1 && reload > 4 * split,
                    $"The two-rocket raider fired at ticks {string.Join(", ", ticks)}, with {split:F2}s between rockets and {reload:F2}s between volleys");
            }
        }

        static void FireOnTheMove()
        {
            using var w = FlatWorld();
            Unit tank = Add(w, "0.tank1", 0, 60, 60);
            Unit battery = Add(w, "0.arty2", 0, 160, 60);
            Unit first = Add(w, "1.heavy3", 1, 60, 83);
            Unit second = Add(w, "1.heavy3", 1, 160, 88);
            w.Step(new[] { Order(tank, ActionKind.Move, 0, pos: new Vector2(60, 128)),
                Order(battery, ActionKind.Move, 0, pos: new Vector2(160, 128)),
                Order(first, ActionKind.Stance, 1, value: 2), Order(second, ActionKind.Stance, 1, value: 2) });
            var tankFire = new HashSet<Shot>();
            var batteryFire = new HashSet<Shot>();
            float tankSpeed = 0, movingArtillery = 0;
            for (int n = 0; n < 8; n++)
            {
                int previous = tankFire.Count;
                Remember(w, tank, tankFire);
                Remember(w, battery, batteryFire);
                if (tankFire.Count > previous) tankSpeed = Mathf.Max(tankSpeed, tank.Velocity.magnitude);
                movingArtillery = Mathf.Max(movingArtillery, battery.Velocity.magnitude);
                w.Step(null);
            }
            int whileMoving = batteryFire.Count;
            w.Step(new[] { Order(battery, ActionKind.Stop, 0) });
            for (int n = 0; n < 20; n++)
            {
                Remember(w, battery, batteryFire);
                w.Step(null);
            }
            Test.Check("10.20", tankSpeed > .5f && tankFire.Count > 0 && movingArtillery > 1f && whileMoving == 0 && batteryFire.Count > 0,
                $"The mobile gun fired at speed up to {tankSpeed:F1}; moving artillery hit {movingArtillery:F1} speed and fired zero shots, then fired {batteryFire.Count} after braking");
        }

        static void Engagement()
        {
            using var w = FlatWorld();
            Unit source = Add(w, "0.tank1", 0, 80, 80);
            Unit near = Add(w, "1.heavy3", 1, 80, 95);
            Unit weak = Add(w, "1.scout1", 1, 94, 96);
            w.Step(new[] { Order(near, ActionKind.Stance, 1, value: 2), Order(weak, ActionKind.Stance, 1, value: 2) });
            int automatic = source.Mounts[0].Target;
            Test.Check("10.19", automatic == near.Id && source.First == null,
                $"Without an order the tank acquired nearest hostile {automatic}, while hostile {weak.Id} stood farther away");
            w.Step(new[] { Order(source, ActionKind.Stance, 0, value: 2) });
            int hold = source.Mounts[0].Target;
            w.Step(new[] { Order(source, ActionKind.Stance, 0, value: 1) });
            int beforeHit = source.Mounts[0].Target;
            w.Hit(source, 1, near.Id);
            w.Step(null);
            int returned = source.Mounts[0].Target;
            w.Step(new[] { Order(source, ActionKind.Stance, 0, value: 0), Order(source, ActionKind.Priority, 0, value: 1) });
            int priority = source.Mounts[0].Target;
            Test.Check("10.21", hold == 0 && beforeHit == 0 && returned == near.Id && priority == weak.Id,
                $"Hold and return-fire picked targets {hold} and {beforeHit} before a hit; return-fire acquired {returned} afterward and low-HP priority switched to {priority}");
        }

        static void Recovery()
        {
            using var w = FlatWorld();
            Unit regenerative = Add(w, "3.tank1", 0, 70, 105);
            Unit ordinary = Add(w, "0.tank1", 0, 95, 105);
            w.Hit(regenerative, 80);
            w.Hit(ordinary, 80);
            float regenBefore = regenerative.HP, normalBefore = ordinary.HP;
            Advance(w, 20);
            float regen = regenerative.HP - regenBefore, ordinaryRegen = ordinary.HP - normalBefore;
            Test.Check("10.22", Near(regen, 2 * regenerative.Def.Regen) && Near(ordinaryRegen, 0),
                $"Over two seconds the regenerative tank regained {regen:F2} HP and a tank without plating regained {ordinaryRegen:F2} HP");

            Unit engineer = Add(w, "0.engineer1", 0, 97, 110);
            float massBefore = w.Players[0].Mass;
            w.Step(new[] { Order(engineer, ActionKind.Repair, 0, ordinary.Id) });
            float applied = engineer.Power;
            Advance(w, 18);
            Test.Check("10.23", applied > 0 && ordinary.HP > normalBefore + 20 && w.Players[0].Mass < massBefore,
                $"The engineer applied {applied:F1} work/sec, raising the tank from {normalBefore:F1} to {ordinary.HP:F1} HP and spending {massBefore - w.Players[0].Mass:F1} mass");
        }

        static void Factions()
        {
            using var w = FlatWorld();
            var units = new Unit[4];
            var orders = new Command[4];
            var starts = new Vector2[4];
            for (int f = 0; f < units.Length; f++)
            {
                starts[f] = new Vector2(61 + f * 32, 60);
                units[f] = Add(w, f + ".commander", 0, starts[f].x, starts[f].y);
                orders[f] = Order(units[f], ActionKind.Move, 0, pos: starts[f] + new Vector2(0, 64));
            }
            w.Step(orders);
            Advance(w, 34);
            var travel = new float[4];
            var leg = new Vector3[4];
            for (int f = 0; f < travel.Length; f++)
            {
                travel[f] = Vector2.Distance(units[f].Pos, starts[f]);
                leg[f] = Fleet.ProbeLeg(units[f], 1.77f, 0);
            }
            bool distinct = true;
            for (int i = 0; i < travel.Length; i++)
                for (int j = i + 1; j < travel.Length; j++)
                    distinct &= Mathf.Abs(travel[i] - travel[j]) > .2f && Vector3.Distance(leg[i], leg[j]) > .015f;
            Test.Check("10.24", distinct && travel[1] > travel[2] && travel[2] > travel[0] && travel[0] > travel[3],
                $"Murican, Cybraig, Iskur and Xebyll command rigs traveled {travel[0]:F2}, {travel[1]:F2}, {travel[2]:F2} and {travel[3]:F2}; renderer sampled different leg poses {leg[0].ToString("F2")} {leg[1].ToString("F2")} {leg[2].ToString("F2")} {leg[3].ToString("F2")}");
        }

        static List<int> FireTimes(World w, Unit source, Unit target, int steps)
        {
            var seen = new HashSet<Shot>();
            var ticks = new List<int>();
            for (int i = 0; i < steps; i++)
            {
                w.Step(i == 0 ? new[] { Order(target, ActionKind.Stance, 1, value: 2) } : null);
                foreach (Shot shot in w.Shots)
                    if (shot.Source == source.Id && seen.Add(shot))
                        ticks.Add(w.Tick);
            }
            return ticks;
        }

        static void Remember(World w, Unit source, HashSet<Shot> seen)
        {
            foreach (Shot shot in w.Shots)
                if (shot.Source == source.Id)
                    seen.Add(shot);
        }

        static World FlatWorld()
        {
            var map = new CustomMap
            {
                Size = 300, Resolution = 2, Heights = new[] { 2f, 2f, 2f, 2f },
                Starts = new[] { new Vector2(30, 30), new Vector2(260, 260) },
                Deposits = Array.Empty<Deposit>(), Trees = Array.Empty<Vector2>(), Rocks = Array.Empty<Vector2>(), Ruins = Array.Empty<Vector2>()
            };
            var world = new World(new Setup
            {
                Army = 0, Map = MapKind.Custom, Custom = JsonUtility.ToJson(map), Mode = Rule.Sandbox, Fog = false,
                StartMass = 1200, StartEnergy = 5000,
                Seats = new[] { new Seat { Name = "Surface" }, new Seat { Name = "Air", Team = 1, Faction = 1, Spawn = 1 } }
            });
            foreach (Unit unit in world.Units) world.Remove(unit);
            return world;
        }

        static Unit Add(World w, string key, int owner, float x, float z) => w.Add(w.Specs[key], owner, new Vector2(x, z));
        static Command Order(Unit unit, ActionKind kind, int owner, int target = 0, int value = 0, Vector2 pos = default) =>
            new Command { Player = owner, Ids = new[] { unit.Id }, Kind = kind, Target = target, Value = value, Pos = pos };
        static void Advance(World w, int count)
        {
            for (int i = 0; i < count; i++) w.Step(null);
        }
        static bool Near(float a, float b) => Mathf.Abs(a - b) <= .05f;
    }

    public sealed partial class Fleet
    {
        internal static Vector3 ProbeLeg(Unit unit, float phase, int foot)
        {
            Gait gait = StriderGait(unit.Def.Faction);
            Vector3 offset = StrideLeg(gait, phase, 1, foot, out float pitch);
            return new Vector3(pitch, offset.y, offset.z);
        }

        internal static int ProbeWeaponParts(World world, Unit unit, out float[] alignment)
        {
            var fleet = new Fleet(world);
            try
            {
                Design design = fleet.GetDesign(unit.Def, unit.Id);
                int mounted = 0;
                alignment = new float[unit.Mounts.Length];
                Quaternion hull = Quaternion.Euler(8, unit.Facing, -5);
                foreach (Part part in design.Parts)
                    if (part.Motion == Motion.Gun && part.Batch.Mesh.vertexCount > 0)
                    {
                        mounted |= 1 << part.Index;
                        Mount mount = unit.Mounts[part.Index];
                        fleet.Pose(part, unit.Def, unit, hull, 0, 0, 0, 0, out _, out Quaternion local);
                        Vector3 expected = Quaternion.Euler(-mount.Pitch, mount.Yaw, 0) * Vector3.forward;
                        alignment[part.Index] = Vector3.Dot(hull * local * Vector3.forward, expected);
                    }
                return mounted;
            }
            finally
            {
                foreach (Batch batch in fleet.batches) UnityEngine.Object.DestroyImmediate(batch.Mesh);
                UnityEngine.Object.DestroyImmediate(fleet.armorMaterial);
                UnityEngine.Object.DestroyImmediate(fleet.weather);
                if (fleet.shadowMaterial != null) UnityEngine.Object.DestroyImmediate(fleet.shadowMaterial);
            }
        }
    }
}
