using System;
using System.Linq;
using UnityEngine;

namespace Tide
{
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

            fleet.CheckSight("0.tank1", 0, 33, 8);
            fleet.CheckSight("0.tank2", 0, 40, 10);
            fleet.CheckSight("0.heavy2", 0, -30, 12);
            fleet.CheckSight("0.heavy3", 0, 65, 15);
            fleet.CheckSight("0.heavy2", 1, 45, 10, moving: true);
            fleet.CheckSight("0.bastion4", 1, -90, 23);
            fleet.CheckSight("0.bastion4", 0, 80, 38);
            fleet.CheckSight("0.supergun4", 0, 41, 85);
            fleet.CheckSight("2.supergun4", 0, -113, 85);
            fleet.CheckSight("0.howitzer3", 0, -137, 64);
            fleet.CheckSight("1.howitzer3", 0, 31, 64);
            fleet.CheckSight("2.howitzer3", 0, -47, 64);
            fleet.CheckSight("2.arty2", 0, 119, 38);
            fleet.CheckSight("2.heavy3", 1, -45, 16);
            fleet.CheckSight("3.heavy2", 1, 75, 15);
            fleet.CheckSight("0.commander", 0, -65, 12);
            fleet.CheckSight("1.commander", 0, 35, 15, tracking: true);
            fleet.CheckSight("2.commander", 0, -45, 16);
            fleet.CheckSight("3.commander", 0, 60, 17);
            fleet.CheckSight("3.walker4", 0, 80, 26);
            fleet.CheckSight("3.walker4", 2, -35, 29, moving: true);
            fleet.CheckSight("3.walker4", 2, 0, 13);

            fleet.CheckSight("1.walker4", 1, -45, 19);
            fleet.CheckSight("2.ark4", 0, 0, 22);
            fleet.CheckSight("2.ark4", 1, 95, 23);
            fleet.CheckSight("2.battleship3", 0, 0, 35);
            fleet.CheckSight("2.battleship3", 5, 180, 35);
            fleet.CheckSight("3.behemoth4", 0, -85, 24);
            fleet.CheckSight("2.tank2", 0, -92, 16, moving: true);
            fleet.CheckSight("2.tank2", 1, 48, 13, moving: true);

            fleet.CheckSight("0.fighter3", 1, 42, 13, altitude: 7);
            fleet.CheckSight("1.fighter3", 0, -70, 13, altitude: 6);
            fleet.CheckSight("2.fighter3", 0, -56, 14, altitude: 17);
            fleet.CheckSight("3.fighter3", 1, 45, 12, altitude: 8);
            fleet.CheckSight("3.gunship4", 1, 160, 17, altitude: 4);
            fleet.CheckSight("0.aa1", 0, 0, 0, altitude: 12, tracking: true);
            fleet.CheckCycles();
            fleet.CheckHowitzerCarriages();
            fleet.CheckProjectileCues();
            fleet.CheckRunningGear();
            fleet.CheckAirFactoryDecks();
            fleet.CheckLaunchers();
            fleet.CheckCommanderPorts();
            fleet.CheckCommanderGaits();
            fleet.CheckSiloCountdown();
        }
    }

    public sealed partial class Signals
    {
        internal static void CheckSiloVents(Unit silo, int launch)
        {
            using var frame = new CameraFrame();
            DrawSiloWarning(frame, silo, Vector3.zero, 5.1f, 1, 1);
            bool idleLights = frame.Flight.Count == 0;
            DrawSiloWarning(frame, silo, Vector3.zero, 4.5f, 1, 1);
            int lit = frame.Flight.Count;
            DrawSiloWarning(frame, silo, Vector3.zero, 0, 1, 1);
            var clip = Resources.Load<AudioClip>("Field/siloSiren");
            var siren = new float[clip.samples * clip.channels];
            bool loaded = clip.GetData(siren, 0);
            float peak = siren.Max(s => Mathf.Abs(s));
            bool seamless = Enumerable.Range(0, clip.channels).All(c =>
                Mathf.Abs(siren[c] - siren[siren.Length - clip.channels + c]) < .1f);
            Test.Check("10.05", idleLights && lit > 0 && frame.Flight.Count == lit && loaded &&
                clip.samples == clip.frequency && peak > .25f && peak < 1 && seamless,
                $"Silo countdown rendered {lit} beacon quads with a {clip.length:F2} s siren peaking at {peak:F2}");
            using var fx = new FlightMesh();
            int Puffs(float seconds)
            {
                int before = fx.Count;
                DrawSiloVents(fx, silo, Vector3.zero, launch, launch * World.Dt + seconds, 1);
                return fx.Count - before;
            }
            int idle = Puffs(-5.1f), early = Puffs(-4.5f), full = Puffs(-1), fading = Puffs(1), clear = Puffs(2.1f);
            Test.Check("10.05", idle == 0 && early > 0 && full > early && fading > 0 && fading < full && clear == 0,
                $"Silo smoke before countdown, during opening, before release, after release and at rest measured {idle}, {early}, {full}, {fading}, {clear} puffs");
        }
    }

    public partial class World
    {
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
            if (Shots.Count == first)
                throw new InvalidOperationException($"{unit.Def.Id} mount {slot} did not discharge at {mount.Yaw}°.");
            var shot = Shots[first];
            var flight = shot.Launch.Value;
            return shot.Origin + flight.Velocity * flight.AimTime;
        }
    }

    public sealed partial class Fleet
    {
        internal void CheckAirFactoryDecks()
        {
            PoseAlpha = 1;
            foreach (var d in world.Specs.Values.Where(d => d.Factory == Branch.Air && d.Building))
            {
                var parts = GetDesign(d, 0).Parts;
                var ramp = parts.Single(p => p.Motion == Motion.Ramp);
                var deflector = parts.Single(p => p.Motion == Motion.Deflector);
                var yard = new Unit { Def = d, Project = 1, PrevProject = 1 };
                var engineer = world.Find(d.Faction, Role.Engineer, d.Tier, Branch.Land);
                yard.Queue.Add(engineer.Id);
                var building = ProductionCycle(yard);
                yard.Queue.Clear();
                yard.RampUnitId = int.MaxValue;
                yard.DoorOpenUntil = world.Tick + 5;
                var departure = ProductionCycle(yard);
                var pivot = ramp.Pivot;
                var angle = Quaternion.identity;
                PoseFactory(ramp, departure, ref pivot, ref angle);
                yard.RampUnitId = 0;
                var takeoff = ProductionCycle(yard);
                Test.Check("20.03", building.Product == engineer && building.Assembly == 1 &&
                    building.Ramp == 0 && building.Deflector == 0 && departure.Deflector == 0 &&
                    Mathf.Abs(pivot.y - FactoryRamp.Runway) < .001f &&
                    Mathf.Abs(pivot.z - FactoryRamp.Pivot(false)) < .001f &&
                    (angle * Vector3.forward).y < 0 && takeoff.Ramp == 0 && takeoff.Deflector == 1 &&
                    deflector.Pivot.z < 0, $"{d.Id} lowers its ramp for engineers and raises its blast deflector for aircraft.");
            }
        }

        internal void CheckHowitzerCarriages()
        {
            for (int faction = 0; faction < 4; faction++)
            {
                Spec d = world.Specs[$"{faction}.howitzer3"];
                var model = GetDesign(d, 0);
                Part Find(Motion motion) => model.Parts.Single(p => p.Motion == motion);
                Part turntable = Find(Motion.Traverse), cradle = Find(Motion.Housing), gun = Find(Motion.Gun);
                Part strut = Find(Motion.Equilibrator), rod = Find(Motion.EquilibratorRod);
                Vector3 axis = (rod.Pivot - strut.Pivot).normalized;
                float total = strut.Batch.Mesh.vertices.Max(p => Vector3.Dot(p, axis))
                    - rod.Batch.Mesh.vertices.Min(p => Vector3.Dot(p, axis));
                Vector3[] saddle = cradle.Batch.Mesh.vertices, barrel = gun.Batch.Mesh.vertices;
                Vector3 root = turntable.Gimbal.Root;
                bool aligned = faction switch
                {
                    0 => Mathf.Abs(root.x) < .001f && Mathf.Abs(root.z) < .001f && gun.Pivot.z < -.5f,
                    1 => root.x < -.3f,
                    2 => root.x > .3f,
                    _ => Mathf.Abs(root.x) < .001f
                };
                float gap = float.PositiveInfinity, overlap = float.PositiveInfinity;
                int samples = 0;
                for (int yaw = 0; yaw < 360; yaw += 15)
                for (int pitch = 0; pitch <= 90; pitch += 5)
                {
                    samples++;
                    (Vector3 position, Quaternion rotation) At(Part part)
                    {
                        Vector3 position = part.Pivot;
                        AimCarriage(part, yaw, pitch, ref position, out var rotation);
                        return (position, rotation);
                    }
                    var deck = At(turntable);
                    var sleeve = At(cradle);
                    var lower = At(strut);
                    var upper = At(rod);
                    var tube = At(gun);
                    Vector3 expected = root + Quaternion.AngleAxis(yaw, Vector3.up) * (gun.Pivot - root);
                    aligned &= Vector3.Distance(tube.position, expected) < .001f &&
                        Vector3.Distance(sleeve.position, deck.position + deck.rotation * HowitzerHinge) < .001f &&
                        Vector3.Distance(sleeve.position, tube.position) < .001f;
                    Vector3 span = upper.position - lower.position;
                    aligned &= (lower.rotation * axis - span.normalized).magnitude < .001f &&
                        (upper.rotation * axis - span.normalized).magnitude < .001f &&
                        Vector3.Distance(lower.position, deck.position + deck.rotation * EquilibratorFoot) < .001f &&
                        Vector3.Distance(upper.position, sleeve.position + sleeve.rotation * EquilibratorLug) < .001f;
                    overlap = Mathf.Min(overlap, total - span.magnitude);
                    // Yaw leaves the height of each vertex unchanged.
                    if (yaw != 0) continue;
                    float top = deck.position.y + .079f;
                    foreach (var vertex in saddle)
                        gap = Mathf.Min(gap, (sleeve.position + sleeve.rotation * vertex).y - top);
                    foreach (var vertex in barrel)
                        gap = Mathf.Min(gap, (tube.position + tube.rotation * (vertex - Vector3.forward * .14f)).y - top);
                }
                Test.Check("10.05 17.10", aligned && overlap > 0 && gap > 0,
                    $"{d.Name} at {samples} angles, carriage and struts aligned {aligned}, minimum engagement {overlap:F3}, clearance at full recoil {gap:F3}.");
                if (faction == 0)
                {
                    // The saddle sweeps the entire deck outside the central bearing.
                    float apron = model.Body.Mesh.vertices.Where(v => v.x * v.x + v.z * v.z > .51f * .51f).Max(v => v.y);
                    float underside = turntable.Pivot.y + turntable.Batch.Bounds.min.y;
                    Test.Check("10.05", underside > apron,
                        $"{d.Name} carriage underside {underside:F3} clears the fixed deck at {apron:F3} through a full turn.");
                }
            }
        }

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
                    if (slot == 0 && (d.Role == Role.Supergun || d.Role == Role.Artillery && gun.Kind == ShotKind.Shell ||
                        d.Id == "0.bastion4"))
                    {
                        var turret = model.Parts.Single(p => p.Motion == Motion.Traverse && p.Index == slot);
                        float width = turret.Batch.Bounds.size.x;
                        float length = parts.Count == 1 ? parts[0].Tip.z : 0;
                        Test.Check("10.05 17.10", (d.Id == "0.bastion4" || d.Guns.Length == 1) &&
                            gun.Salvo == 1 && gun.Barrels == 1 && !gun.Linked && outlets == 1 &&
                            parts.Count == 1 && Mathf.Abs(parts[0].Tip.x) < .0001f && length > 3 * width &&
                            (d.Building || d.Role != Role.Artillery || length > model.Body.Bounds.size.z),
                            $"{d.Name} has {parts.Count} main barrel, {outlets} muzzle and {gun.Salvo} shell per cycle. " +
                            $"Barrel length {length:F2}, turret width {width:F2}.");
                    }
                    int count = 2 * Mathf.Max(1, outlets);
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
                        float released = Mathf.Abs(Sample(.5f, out _).x);
                        ok &= released > closed && (d.Role == Role.Silo ? ready == closed : ready == released);
                        m.Fired = world.Tick - 31;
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
                        mount.Yaw = gun.Bearing + 20;
                        FiringPose.TrackInterceptor(mount, gun, world.Tick - 1, 0, gun.Bearing + 24, 0);
                        Sample(.5f, out var half);
                        ok &= Mathf.Abs(Mathf.DeltaAngle(half.eulerAngles.y, gun.Bearing + 12)) < .01f;
                    }
                    FiringPose.Fire(mount, gun, world.Tick - 1, Vector3.forward);
                    var after = Sample(.8f, out _);
                    if (d.CanRefit || d.Role == Role.Walker)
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

        internal void CheckSiloCountdown()
        {
            var silo = world.Add(world.Specs["0.silo3"], 0, new Vector2(30, 70));
            silo.Ammo = 2;
            var panel = GetDesign(silo.Def, silo.Id).Parts.First(p => p.Motion == Motion.Door);
            float Opening()
            {
                PoseAlpha = 1;
                Pose(panel, silo.Def, silo, Quaternion.identity, 0, 0, 0, 0, out var pivot, out _);
                return Mathf.Abs(pivot.x);
            }
            float closed = Opening();
            world.SpecialOrder(silo, new Command { Kind = ActionKind.Missile, Pos = new Vector2(170, 140) });
            int launch = world.NextNukeLaunch(silo);
            Signals.CheckSiloVents(silo, launch);
            var alerts = new System.Collections.Generic.List<Unit>();
            world.CollectWarningSilos(alerts);
            bool warning = alerts.Contains(silo);
            for (int i = 0; i < 12; i++) world.Step(null);
            float partial = Opening();
            for (int i = 0; i < 38; i++) world.Step(null);
            float open = Opening();
            world.Step(null);
            world.CollectWarningSilos(alerts);
            Test.Check("10.05", warning && !alerts.Contains(silo), "Silo siren active during countdown and cleared at launch");
            bool held = Opening() == open && silo.Mounts[0].Fired == launch;
            for (int i = 0; i < 30; i++) world.Step(null);
            Test.Check("10.05", closed < partial && partial < open && held && Opening() == closed,
                $"Loaded silo door moved from {closed:F2} through {partial:F2} to {open:F2}, held at launch and closed again");
        }

        internal void CheckCommanderGaits()
        {
            foreach (var d in world.Specs.Values.Where(d => d.Role == Role.Commander))
            {
                var parts = GetDesign(d, 0).Parts;
                var thighs = parts.Where(p => p.Motion == Motion.Stride).OrderBy(p => p.Index).ToArray();
                var shins = parts.Where(p => p.Motion == Motion.Shin).OrderBy(p => p.Index).ToArray();
                var feet = parts.Where(p => p.Motion == Motion.Foot).OrderBy(p => p.Index).ToArray();
                bool pair = thighs.Length == 2 && shins.Length == 2 && feet.Length == 2;
                Test.Check("10.24", pair, $"{d.Id} has exactly two articulated legs.");
                if (!pair) continue;

                float bend = KneeOffset(d.Faction);
                int lifted = 0;
                bool joined = true, grounded = true;
                for (int frame = 0; frame < 24; frame++)
                {
                    float travel = 4 * StriderGait(d.Faction).Length * frame / 24;
                    float phase = GaitPhase(d, 0, travel);
                    bool contact = false;
                    for (int i = 0; i < 2; i++)
                    {
                        Pose(thighs[i], d, null, Quaternion.identity, 0, phase, 1, travel, out var hip, out var thigh);
                        Pose(shins[i], d, null, Quaternion.identity, 0, phase, 1, travel, out var knee, out var shin);
                        Pose(feet[i], d, null, Quaternion.identity, 0, phase, 1, travel, out var foot, out _);
                        joined &= Vector3.Distance(hip + thigh * V(0, -LegHalf, bend), knee) < .001f &&
                            Vector3.Distance(knee + shin * V(0, -LegHalf, -bend), foot) < .001f;
                        float rise = foot.y - Ankle - CommanderDrop(d);
                        contact |= Mathf.Abs(rise) < .001f;
                        if (rise > .1f) lifted |= 1 << i;
                    }
                    grounded &= contact;
                }
                Test.Check("10.24", joined && grounded && lifted == 3,
                    $"{d.Id} alternates footfalls with connected knees and ankles through a full stride.");
            }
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
                var parts = model.Parts.FindAll(p => p.Motion is Motion.Wheel or Motion.Drive);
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
                }
                float angle = drive.Turn;
                Sample(0, .3f, out drive);
                ok &= drive.Turn == angle;
                if (!ok) errors += " " + spec.Id;
            }
            Test.Check("10.05", checkedModels > 0 && errors.Length == 0,
                $"Forward, reverse, pivot and pause on {checkedModels} chassis, including {wheels} wheels and {belts} belts.{errors}");
        }

        static bool RecessedMuzzle(Vector3 tip, Vector3[] points, Vector3[] normals, out Vector3 center, out Vector3 normal)
        {
            // The open muzzle has an annular face and a dark cap farther down the bore.
            var min = Vector3.positiveInfinity;
            var max = Vector3.negativeInfinity;
            normal = Vector3.zero;
            bool cap = false;
            int rim = 0;
            for (int j = 0; j < points.Length; j++)
            {
                if (normals[j].z < .99f) continue;
                var delta = points[j] - tip;
                if (delta.z < -.001f && delta.z > -.12f && delta.x * delta.x + delta.y * delta.y < .000001f)
                    cap = true;
                if (Mathf.Abs(delta.z) > .0001f) continue;
                min = Vector3.Min(min, points[j]);
                max = Vector3.Max(max, points[j]);
                normal += normals[j];
                rim++;
            }
            normal = normal.normalized;
            center = (min + max) * .5f;
            return cap && rim >= 8 && max.x - min.x > .01f && max.y - min.y > .01f &&
                (center - tip).sqrMagnitude < .000001f;
        }

        internal void CheckSight(string id, int slot, float bearing, float range, float altitude = 0, bool moving = false,
            bool tracking = false)
        {
            var origin = new Vector2(92, 92);
            int firstShot = world.Shots.Count;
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
            if (mount.BeamEnd.HasValue && moving)
            {
                target.Pos += Vector2.up * .8f;
                target.Facing += 30;
            }
            if (mount.BeamEnd.HasValue && !gun.TracksBeam)
            {
                Vector3 contact = goal - new Vector3(target.Prev.x, target.PrevHeight, target.Prev.y);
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
                    Vector3 center, normal;
                    if (face >= 0)
                    {
                        center = points[face];
                        normal = normals[face];
                    }
                    else if (!unit.Def.HasLongGun || slot != 0 ||
                        !RecessedMuzzle(tip, points, normals, out center, out normal)) continue;
                    muzzle += pos + body * (pivot + turn * center) * ScaleOf(unit);
                    direction += body * turn * normal;
                    sockets++;
                }
            }
            float error = sockets == 0 ? 180 : Vector3.Angle(direction, goal - muzzle / sockets);
            Test.Check("10.06 10.07", sockets == (gun.Linked ? gun.Barrels : 1) &&
                (!mount.BeamEnd.HasValue || mount.BeamVictim == target.Id) && error < .5f,
                $"{unit.Def.Name} {gun.Kind} slot {slot} at {bearing}°, {sockets} firing faces, alignment error {error:F3}°.");
            world.Remove(target);
            world.Remove(unit);
            // A later countdown steps this world. Keep range-test shells out of that simulation.
            world.Shots.RemoveRange(firstShot, world.Shots.Count - firstShot);
        }
    }
}
