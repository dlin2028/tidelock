using System;
using System.Linq;
using UnityEngine;

namespace Tide
{
    // Exercise the rendered barrel, independently of the outlet used by the effects renderer.
    public static class Articulation
    {
        public static void Run()
        {
            var map = new CustomMap {
                Size = 200, Resolution = 15, Heights = new float[15 * 15],
                Starts = new[] { new Vector2(20, 20), new Vector2(180, 180) },
                Deposits = Array.Empty<Deposit>(), Rocks = Array.Empty<Vector2>(),
                Trees = Array.Empty<Vector2>(), Ruins = Array.Empty<Vector2>()
            };
            using var world = new World(new Setup {
                Mode = Rule.Sandbox, Map = MapKind.Custom, Custom = JsonUtility.ToJson(map), Fog = false
            });
            using var fleet = new Fleet(world);

            // Side guns and the second sleeve of an alternating pair. A moving contact
            // must be led, while an arcing round starts above the line of sight.
            fleet.CheckSight("0.tank1", 0, 33, 8);
            fleet.CheckSight("0.tank2", 0, 40, 10);
            fleet.CheckSight("0.heavy2", 0, -30, 12);
            fleet.CheckSight("0.heavy3", 0, 65, 15);
            fleet.CheckSight("0.heavy2", 1, 45, 10, moving: true);
            fleet.CheckSight("0.bastion4", 1, -90, 23);
            fleet.CheckSight("0.bastion4", 0, 80, 38);
            fleet.CheckSight("2.heavy3", 1, -45, 16);
            fleet.CheckSight("3.heavy2", 1, 75, 15);
            fleet.CheckSight("0.commander", 0, -65, 12);
            fleet.CheckSight("3.walker4", 0, 80, 26);
            fleet.CheckSight("3.walker4", 2, -35, 29, moving: true);
            fleet.CheckSight("3.walker4", 2, 0, 13);

            // Banks crossing broadside, downward sweeps and a rear deck contact.
            fleet.CheckSight("1.walker4", 1, -45, 19);
            fleet.CheckSight("2.ark4", 0, 0, 22);
            fleet.CheckSight("2.ark4", 1, 95, 23);
            fleet.CheckSight("2.battleship3", 0, 180, 22);
            fleet.CheckSight("3.behemoth4", 0, -85, 24);
            fleet.CheckSight("2.tank2", 0, -92, 16, moving: true);
            fleet.CheckSight("2.tank2", 1, 48, 13, moving: true);

            // The rotating sights must be free to look across a banking airframe.
            // Fixed missile rails, bomb bays and torpedo tubes need no such motion.
            fleet.CheckSight("0.fighter3", 1, 42, 13, altitude: 7);
            fleet.CheckSight("1.fighter3", 0, -70, 13, altitude: 6);
            fleet.CheckSight("2.fighter3", 0, -56, 14, altitude: 17);
            fleet.CheckSight("3.fighter3", 1, 45, 12, altitude: 8);
            fleet.CheckSight("3.gunship4", 1, 160, 17, altitude: 4);
            // A crossing contact can momentarily have zero horizontal range.
            fleet.CheckSight("0.aa1", 0, 0, 0, altitude: 12, tracking: true);
            fleet.CheckCycles();
            fleet.CheckProjectileCues();
            fleet.CheckRunningGear();
            fleet.CheckLaunchers();
            fleet.CheckCommanderPorts();
        }
    }

    public partial class World
    {
        // Use the live discharge path so the reference includes lead, spread and
        // the actual ray contact. Bypass acquisition to pin the viewing geometry.
        internal Vector3 DischargeSight(Unit unit, Unit target, int slot, bool tracking)
        {
            var gun = unit.Def.Guns[slot];
            var mount = unit.Mounts[slot];
            mount.Target = target.Id;
            Vector3 origin = CombatMuzzle(unit, gun), point = CombatTargetPoint(gun, target);
            SolveAngles(CombatVelocity(gun, origin, point, target, false), unit.Facing, out mount.Yaw, out mount.Pitch);
            mount.PrevPitch = mount.Pitch;
            mount.PrevYaw = mount.Yaw;
            if (tracking) return point;
            if (!gun.Linked && gun.Barrels > 1) mount.Sequence = 1;
            int first = Shots.Count;
            CombatFire(unit, gun, target, origin, point, gun.Damage, slot);
            if (gun.Sweeping) CombatSweep(unit, slot, gun, target, origin, point, true);
            Tick++;
            if (mount.BeamEnd.HasValue) return mount.BeamEnd.Value;
            var shot = Shots[first];
            var flight = shot.Launch.Value;
            return shot.Origin + flight.Velocity * flight.AimTime;
        }
    }

    public sealed partial class Fleet
    {
        internal void CheckCycles()
        {
            int armed = 0, slots = 0, triggers = 0, articulated = 0;
            string errors = "";
            foreach (Spec d in world.Specs.Values)
            {
                if (d.Debris || d.Guns.Length == 0) continue;
                armed++;
                var model = GetDesign(d, 0);
                var unit = new Unit { Id = -1, Def = d, Owner = 0, Pos = new Vector2(88, 88),
                    Mounts = d.Guns.Select(_ => new Mount()).ToArray() };
                for (int slot = 0; slot < d.Guns.Length; slot++)
                {
                    slots++;
                    Gun gun = d.Guns[slot];
                    Mount m = unit.Mounts[slot];
                    var parts = model.Parts.Where(p => p.Motion == Motion.Gun && p.Index == slot).ToList();
                    var sockets = model.Fixed.Where(f => f.Slot == slot).ToList();
                    int outlets = sockets.Sum(f => f.Tips.Length);
                    if (parts.Count > 0)
                    {
                        articulated++;
                        outlets += parts[0].Tips?.Length ?? parts.Count;
                    }
                    bool ok = outlets >= gun.Barrels;
                    int count = 2 * Mathf.Max(1, outlets);
                    // Exercise two complete cycles, including mounts with several
                    // visual openings for a single catalog discharge.
                    for (int i = 0; i < count; i++)
                    {
                        int tick = 10 + i;
                        int index = i % Mathf.Max(1, outlets);
                        float prior = FiringPose.Barrel(unit, slot, index, tick, 1);
                        FiringPose.Fire(m, gun, tick, Vector3.forward);
                        triggers++;
                        if (parts.Count == 0)
                        {
                            ok &= sockets.All(f => ActiveTip(unit, slot, f.Tips[0], f.Tips) == f.Tips[i % f.Tips.Length]);
                            continue;
                        }
                        int active = 0;
                        foreach (Part part in parts)
                        {
                            if (!FiredBarrel(unit, part)) continue;
                            active++;
                            Vector3 tip = ActiveTip(unit, slot, part.Tip, part.Tips);
                            if (!gun.Linked) ok &= (tip - part.Gimbal.Sight(m, gun)).sqrMagnitude < .000001f;
                            if (gun.Linked || part.Barrel < 0) continue;
                            ok &= part.Barrel == index % parts.Count;
                            // A fresh sleeve cannot inherit the previous sleeve's kick.
                            if (outlets == parts.Count)
                                ok &= Mathf.Abs(FiringPose.Barrel(unit, slot, part.Barrel, tick + 1, 0) - prior) < .001f;
                        }
                        ok &= active == (gun.Linked ? parts.Count : 1);
                    }
                    if (!ok) errors += $" {d.Id}/{slot}";
                }
            }
            Test.Check("09.01 10.05", slots > 0 && errors.Length == 0,
                $"Cycled {slots} mounts ({articulated} articulated) on {armed} armed designs through {triggers} releases.{errors}");
        }

        internal void CheckProjectileCues()
        {
            int banks = 0, linked = 0;
            string errors = "";
            PoseAlpha = 1;
            foreach (Spec spec in world.Specs.Values)
            for (int slot = 0; slot < spec.Guns.Length; slot++)
            {
                Gun gun = spec.Guns[slot];
                if (spec.Debris || gun.Kind != ShotKind.Bolt || gun.Barrels < 2) continue;
                banks++;
                if (gun.Linked) linked++;
                var unit = new Unit { Def = spec, Mounts = new Mount[spec.Guns.Length] };
                var parts = GetDesign(spec, 0).Parts.FindAll(p => p.Motion == Motion.Gun && p.Index == slot);
                bool ok = parts.Count > 0;
                for (int next = 0; next < gun.Barrels; next++)
                {
                    // Inspect both the material response and the actual world-space
                    // effects sent to the renderer, before and during release.
                    var m = unit.Mounts[slot] = new Mount { Sequence = next };
                    FiringPose.Prime(m, gun, world.Tick - 1, World.Dt);
                    Vector4 Response(Part part) => Respond(unit, slot, part.Barrel, part.Tip, part.Tips,
                        Vector3.forward, Vector3.zero, Quaternion.identity, 1);
                    Responses.Clear();
                    ok &= parts.All(p => Response(p) == Vector4.zero) && Responses.Count == 0;
                    FiringPose.Fire(m, gun, world.Tick - 1, Vector3.forward);
                    ok &= parts.All(p => Response(p) == Vector4.zero);
                    int expected = gun.Linked ? gun.Barrels : 1;
                    ok &= Responses.Count == expected && Responses.Select(r => r.port.Point).Distinct().Count() == expected;
                    foreach (var r in Responses)
                        ok &= r.pose.Kick > 0 && r.pose.Focus == 0 && parts.Any(p => FiredBarrel(unit, p) &&
                            p.Batch.Mesh.vertices.Any(vertex => (vertex - r.port.Point).sqrMagnitude < .000001f));
                }
                if (!ok) errors += $" {spec.Id}/{slot}";
            }
            Responses.Clear();
            Test.Check("09.01 10.05", linked > 0 && linked < banks && errors.Length == 0,
                $"No barrel glow and correct release points on {banks - linked} alternating banks and {linked} linked banks.{errors}");
        }

        internal void CheckLaunchers()
        {
            int hatches = 0, pods = 0, tracking = 0;
            string errors = "";
            foreach (Spec d in world.Specs.Values)
            {
                if (d.Debris || d.Guns.Length == 0) continue;
                var unit = new Unit { Def = d, Mounts = d.Guns.Select(_ => new Mount()).ToArray() };
                bool ok = true;
                foreach (Part part in GetDesign(d, 0).Parts)
                {
                    Vector3 Sample(float alpha, out Quaternion turn)
                    {
                        PoseAlpha = alpha;
                        Pose(part, d, unit, Quaternion.identity, 0, 0, 0, 0, out var pivot, out turn);
                        return pivot;
                    }
                    if (part.Motion == Motion.Door && d.Role is Role.Silo or Role.AntiNuke)
                    {
                        hatches++;
                        var m = unit.Mounts[0];
                        m.Fired = -1;
                        float closed = Mathf.Abs(Sample(1, out _).x);
                        unit.Ammo = 1;
                        float ready = Mathf.Abs(Sample(1, out _).x);
                        unit.Ammo = 0;
                        m.Fired = world.Tick - 1;
                        ok &= ready > closed && Mathf.Abs(Sample(.5f, out _).x) == ready;
                        m.Fired = world.Tick - 11;
                        ok &= Mathf.Abs(Sample(1, out _).x) == closed;
                    }
                    if (part.Motion != Motion.Gun) continue;
                    Gun gun = d.Guns[part.Index];
                    if (gun.Kind is not (ShotKind.Rocket or ShotKind.Tactical or ShotKind.AntiMissile)) continue;
                    pods++;
                    Mount mount = unit.Mounts[part.Index] = new Mount();
                    if (gun.Kind == ShotKind.AntiMissile)
                    {
                        tracking++;
                        mount.Yaw = 20;
                        FiringPose.TrackInterceptor(mount, gun, world.Tick - 1, 0, 24, 0);
                        Sample(.5f, out var half);
                        ok &= Mathf.Abs(Mathf.DeltaAngle(half.eulerAngles.y, 12)) < .01f;
                    }
                    FiringPose.Fire(mount, gun, world.Tick - 1, Vector3.forward);
                    var after = Sample(.8f, out _);
                    if (d.Role is Role.Commander or Role.Walker)
                    {
                        var hip = Vector3.up * Hip;
                        after = hip + Quaternion.Inverse(WaistRotation(unit, Quaternion.identity, 0, 0, 0)) * (after - hip);
                    }
                    var basePoint = part.Gimbal.Root;
                    ok &= Mathf.Abs((after - basePoint).magnitude - part.Gimbal.Hinge.magnitude) < .001f;
                }
                if (!ok) errors += " " + d.Id;
            }
            Test.Check("10.05", hatches > 0 && tracking > 0 && errors.Length == 0,
                $"{hatches} hatch panels opened before release, {pods} pods stayed seated and {tracking} interceptors turned during acquisition.{errors}");
        }

        internal void CheckCommanderPorts()
        {
            var position = new Vector3(15, 1, 10);
            var turn = Quaternion.Euler(4, 63, 0);
            int count = 0;
            bool valid = true;
            foreach (Spec d in world.Specs.Values.Where(d => d.Role == Role.Commander))
            {
                var unit = new Unit { Id = -100 - d.Faction, Def = d };
                var torso = GetDesign(d, 0).Parts.Single(p => p.Motion == Motion.Torso);
                int first = d.Guns.Length;
                Attach(unit.Id, 0, position, turn, 1, Vector3.zero, Vector3.forward);
                AttachCommanderUpgrades(unit, torso, position, turn, 1, false);
                for (int i = 0; i < 3; i++) valid &= !TryOutlet(unit.Id, first + i, out _);
                unit.Enhancements.AddRange(new[] { Enhancement.Torpedo, Enhancement.Missile, Enhancement.Special });
                AttachCommanderUpgrades(unit, torso, position, turn, 1, false);
                int expected = d.Faction == 3 ? 3 : 2;
                valid &= torso.Tips.Distinct().Count() == expected;
                for (int i = 0; i < expected; i++)
                {
                    count++;
                    valid &= TryOutlet(unit.Id, first + i, out var port) &&
                        port.Point == position + turn * torso.Tips[i] &&
                        port.Direction == turn * (i == 1 ? Vector3.up : Vector3.forward);
                }
            }
            Test.Check("10.05", valid && count == 9, $"{count} commander upgrades have separate sockets that follow the torso.");
        }

        internal void CheckRunningGear()
        {
            int checkedModels = 0, wheels = 0, belts = 0;
            string errors = "";
            foreach (Spec spec in world.Specs.Values)
            {
                if (spec.Building || spec.Debris) continue;
                Design model = GetDesign(spec, 0);
                var parts = model.Parts.FindAll(p => p.Motion is Motion.Wheel or Motion.Drive or Motion.Auger);
                if (parts.Count == 0) continue;
                checkedModels++;
                var unit = new Unit { Def = spec, Off = true };
                float movement = 0, heading = 0;
                float scale = ScaleOf(spec);
                Odometer drive;
                float Sample(float z, float time, out Odometer state) => Travel(unit, model, Vector2.up * (z * scale),
                    scale, time, ref heading, ref movement, out _, out _, out state);
                Sample(0, 0, out _);
                Sample(.12f, .1f, out drive);
                bool ok = Mathf.Abs(drive.Distance - .12f) < .001f;
                Sample(0, .2f, out drive);
                ok &= Mathf.Abs(drive.Distance) < .001f;
                heading = 2;
                float travel = Sample(0, .3f, out drive);
                foreach (Part part in parts)
                {
                    Pose(part, spec, unit, Quaternion.identity, 0, 0, 0, travel, out var pivot, out var local, drive: drive);
                    if (part.Motion == Motion.Wheel)
                    {
                        wheels++;
                        float radius = part.Pivot.y - .012f * part.TravelScale;
                        ok &= Mathf.Abs(Mathf.DeltaAngle(0, local.eulerAngles.x) * radius + 2 * part.Pivot.x) < .001f;
                    }
                    else if (part.Motion == Motion.Drive)
                    {
                        belts++;
                        ok &= Mathf.Abs(pivot.z - part.Batch.Bounds.center.x * 2 * Mathf.Deg2Rad) < .001f;
                    }
                    else ok &= Mathf.Abs(Mathf.DeltaAngle(0, local.eulerAngles.z)) > .01f;
                }
                float angle = drive.Turn;
                Sample(0, .3f, out drive);
                ok &= drive.Turn == angle;
                if (!ok) errors += " " + spec.Id;
            }
            Test.Check("10.05", checkedModels > 0 && errors.Length == 0,
                $"Forward, reverse, pivot and pause on {checkedModels} chassis, including {wheels} wheels and {belts} belts.{errors}");
        }

        internal void CheckSight(string id, int slot, float bearing, float range, float altitude = 0, bool moving = false,
            bool tracking = false)
        {
            var origin = new Vector2(92, 92);
            var unit = world.Add(world.Specs[id], 0, origin);
            unit.Facing = unit.PrevFacing = 0;
            bool flying = unit.Layer == Layer.Air;
            unit.Y = unit.PrevHeight = flying ? 12 : 0;
            var offset = Quaternion.AngleAxis(bearing, Vector3.up) * Vector3.forward * range;
            var target = world.Add(new Spec {
                Id = "marker", Name = "Marker", Layer = altitude > 0 ? Layer.Air : Layer.Land,
                Role = altitude > 0 ? Role.Gunship : Role.Tank, Radius = 1, HP = 50000
            }, 1, origin + new Vector2(offset.x, offset.z));
            target.Y = target.PrevHeight = altitude;
            if (moving) target.Velocity = Vector2.left * 6;
            var mount = unit.Mounts[slot];
            var gun = unit.Def.Guns[slot];
            var model = GetDesign(unit.Def, unit.Id);
            Vector3 pos = new Vector3(origin.x, unit.Y, origin.y);
            bool tank = slot == 0 && unit.Def.Faction == 0 && unit.Role is (Role.Tank or Role.Heavy);
            Quaternion BearingAt(float alpha)
            {
                PoseAlpha = alpha;
                var head = model.Parts.First(p => p.Motion == Motion.Gun && p.Index == slot);
                Pose(head, unit.Def, unit, Quaternion.identity, 0, 0, 0, 0, out _, out var bearingAt, pos);
                return bearingAt;
            }
            Quaternion ready = default;
            if (tank)
            {
                world.DischargeSight(unit, target, slot, true);
                mount.Cooldown = World.Dt;
                mount.Sequence = !gun.Linked && gun.Barrels > 1 ? 1 : 0;
                ready = BearingAt(1);
                mount.Cooldown = 0;
            }
            Vector3 goal = world.DischargeSight(unit, target, slot, tracking);
            if (mount.BeamEnd.HasValue && gun.Salvo > 1) mount.Cooldown = gun.SalvoDelay;
            if (tank)
            {
                float jump = Quaternion.Angle(ready, BearingAt(0));
                // The collar follows the same hinge, but only the firing tubes slide.
                PoseAlpha = .8f;
                var collar = model.Parts.Single(p => p.Motion == Motion.Housing && p.Index == slot);
                Pose(collar, unit.Def, unit, Quaternion.identity, 0, 0, 0, 0, out var seat, out var hinge, pos);
                bool seated = true;
                int sliding = 0;
                foreach (Part tube in model.Parts.Where(p => p.Motion == Motion.Gun && p.Index == slot))
                {
                    Pose(tube, unit.Def, unit, Quaternion.identity, 0, 0, 0, 0, out var pivot, out var rotation, pos);
                    Vector3 slide = Quaternion.Inverse(hinge) * (seat - pivot);
                    seated &= Quaternion.Angle(hinge, rotation) < .1f && Mathf.Abs(slide.x) < .001f &&
                        Mathf.Abs(slide.y) < .001f && slide.z >= -.001f && slide.z < tube.Tip.z * .08f;
                    if (slide.z > .001f) sliding += gun.Linked ? tube.Tips?.Length ?? 1 : 1;
                    seated &= (slide.z > .001f) == FiredBarrel(unit, tube);
                }
                Test.Check("10.06 10.07", jump < .1f && seated && sliding == (gun.Linked ? gun.Barrels : 1),
                    $"{unit.Def.Name} changed aim by {jump:F3}° at release. Barrels in recoil {sliding}, aligned with collar {seated}.");
            }
            if (mount.BeamEnd.HasValue && mount.Sweep == null)
            {
                // The tractor already pulled its victim. For other moving targets
                // apply a translation and turn. Check the hull contact mid-frame.
                Vector3 contact = goal - new Vector3(target.Prev.x, target.PrevHeight, target.Prev.y);
                if (moving)
                {
                    target.Pos += Vector2.up * .8f;
                    target.Facing += 30;
                }
                Vector2 midpoint = (target.Prev + target.Pos) * .5f;
                goal = new Vector3(midpoint.x, (target.Y + target.PrevHeight) * .5f, midpoint.y) +
                    Quaternion.AngleAxis((target.Facing - target.PrevFacing) * .5f, Vector3.up) * contact;
            }
            Quaternion body = Quaternion.Euler(0, StriderFacing(unit, 0), flying ? 12 : 0);

            PoseAlpha = .5f;
            ReactToFire(unit, ScaleOf(unit), ref pos, ref body);
            Vector3 muzzle = default, direction = default;
            int sockets = 0;
            foreach (var part in model.Parts)
            {
                if (part.Motion != Motion.Gun || part.Index != slot || !FiredBarrel(unit, part)) continue;
                Pose(part, unit.Def, unit, body, 0, 0, 0, 0, out var pivot, out var turn, pos);
                var points = part.Batch.Mesh.vertices;
                var normals = part.Batch.Mesh.normals;
                // Locate each firing face on the actual detailed mesh. Linked parallel
                // barrels share a sight through the centroid of their openings.
                var tips = gun.Linked && part.Tips != null ? part.Tips :
                    new[] { ActiveTip(unit, slot, part.Tip, part.Tips) };
                foreach (Vector3 tip in tips)
                {
                    int face = -1;
                    for (int j = 0; j < points.Length; j++)
                        if ((points[j] - tip).sqrMagnitude < .000001f && normals[j].z > .99f)
                        {
                            face = j;
                            break;
                        }
                    if (face < 0) continue;
                    muzzle += pos + body * (pivot + turn * points[face]) * ScaleOf(unit);
                    direction += body * turn * normals[face];
                    sockets++;
                }
            }
            float error = sockets == 0 ? 180 : Vector3.Angle(direction, goal - muzzle / sockets);
            Test.Check("10.06 10.07", sockets == (gun.Linked ? gun.Barrels : 1) &&
                (!mount.BeamEnd.HasValue || mount.BeamVictim == target.Id) && error < .5f,
                $"{unit.Def.Name} {gun.Kind} slot {slot} at {bearing}°, {sockets} firing faces, alignment error {error:F3}°.");
            world.Remove(target);
            world.Remove(unit);
        }
    }
}
