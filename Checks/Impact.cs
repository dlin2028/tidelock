using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Tide
{
    public static class Impact
    {
        public static void Run()
        {
            FlightVisuals();
            TimeVelocityAndAftermath();
            VisibleFlight();
            HullContacts();
            FiringAnimations();
            LeadAndDodge();
            TrackingAndTurning();
            Dispersion();
            TerrainAndCollision();
            AreaAndFriendlyFire();
            Interceptions();
            ShieldCollision();
            BombFlight();
            ExplosiveDeaths();
            ExcessFire();
            ExperienceShare();
            Promotion();
            EliteUnits();
            RetreatAndRepair();
        }

        static void MountedFlights(Camera camera, Game game)
        {
            void Launch(string id, int slot, float reach, Layer targetLayer, float facing = 90, bool moving = false,
                string targetId = null)
            {
                using var w = Fixture(height: targetLayer == Layer.Naval || id.Contains("carrier") ? -12 : 2);
                game.W = w;
                var emitter = w.Add(w.Specs[id], 0, Point(48, 60));
                emitter.Facing = emitter.PrevFacing = facing;
                emitter.Stance = 0;
                foreach (var m in emitter.Mounts)
                {
                    m.Yaw = m.PrevYaw = 90;
                    m.Cooldown = 10;
                }
                emitter.Mounts[slot].Cooldown = .33f;
                var marker = Mobile("flight-marker", moving ? 5 : 0);
                marker.HP = 50000;
                marker.Layer = targetLayer;
                marker.Role = targetLayer == Layer.Air ? Role.Gunship : targetLayer == Layer.Naval ? Role.Frigate : Role.Tank;
                marker.Altitude = 12;
                var target = w.Add(targetId == null ? marker : w.Specs[targetId], 1, emitter.Pos + Vector2.right * reach);
                target.Stance = 2;
                target.Facing = target.PrevFacing = 270;
                foreach (var m in target.Mounts) m.Cooldown = 10;
                if (moving) w.Step(new[] { Move(target, target.Pos + Vector2.up * 35) });
                Shot shot = null;
                bool Source(Shot s) => s != null && s.Source == emitter.Id && s.Slot == slot;
                for (int i = 0; i < 45 && shot == null; i++)
                {
                    w.Step(null);
                    shot = w.Shots.FirstOrDefault(Source) ?? w.Flashes.Select(f => f.Flight).FirstOrDefault(Source);
                }
                using var fleet = new Fleet(w);
                using var signals = new Signals(w, fleet);
                string label = $"{emitter.Def.Name} slot {slot}, range {reach}";
                if (shot == null || !fleet.ProbeLaunch(game, camera, emitter, shot, out var port))
                {
                    Test.Check("09.01", false, $"{label}. Shot {shot != null}, outlet missing.");
                    return;
                }
                bool moved = !moving || target.Velocity.sqrMagnitude > 1;
                bool smooth = signals.ProbePath(camera, shot, port, out var report);
                Test.Check("09.01", moved && smooth, $"{label}. {report}");
            }
            Launch("1.walker4", 0, 10, Layer.Land);
            Launch("1.walker4", 0, 12, Layer.Land);
            Launch("1.walker4", 0, 16, Layer.Land);
            Launch("1.walker4", 0, 36, Layer.Land, moving: true);
            Launch("0.bastion4", 2, 13, Layer.Air, 0);
            Launch("2.ark4", 2, 15, Layer.Air, 0);
            Launch("1.carrier4", 0, 15, Layer.Air, 0);
            Launch("1.heavy3", 0, 10, Layer.Land, targetId: "0.heavy3");
            Launch("1.carrier4", 0, 12, Layer.Air, 0, targetId: "1.gunship2");
            Launch("0.bastion4", 2, 12.6f, Layer.Air, 0, targetId: "1.gunship2");
            Launch("3.gunship4", 0, 25, Layer.Land);
            Launch("0.heavy3", 0, 23, Layer.Land);
            Launch("3.walker4", 0, 26, Layer.Land);
            Launch("3.walker4", 2, 26, Layer.Land);
            Launch("0.bastion4", 0, 36, Layer.Land);
            Launch("0.breakwater4", 1, 21, Layer.Naval, 270);
            game.W = null;
        }

        static void StockTransit(Camera camera, float step, int impactTick, float damage)
        {
            using var w = Fixture();
            Unit tank = w.Add(w.Specs["0.tank1"], 0, Point(40, 60));
            Unit target = w.Add(Platform("range-marker"), 1, Point(64, 60));
            tank.PrevFacing = tank.Facing = 90;
            tank.Mounts[0].PrevYaw = tank.Mounts[0].Yaw = 90;
            Attack(w, tank, target);
            Shot round = FindShot(w, ShotKind.Bolt);
            float travel = round == null ? 0 : Vector3.Distance(round.Pos, round.Prev);
            if (round != null)
            {
                using var fleet = new Fleet(w);
                using var signals = new Signals(w, fleet);
                signals.ProbeOrdnance(camera, round);
            }
            bool airborne = round != null && !round.Dead && Close(target.HP, target.MaxHP);
            for (int tick = 2; tick < impactTick && airborne; tick++)
            {
                w.Step(null);
                airborne = !round.Dead && Close(target.HP, target.MaxHP);
            }
            w.Step(null);
            Test.Check("02.10 09.03", Close(tank.Def.Radius, .936f, .001f) && Close(travel, step) &&
                airborne && round.Dead && Close(target.HP, target.MaxHP - damage),
                $"stock tank radius {tank.Def.Radius:F3}. First tick travel {travel:F2}. Marker at 24 units untouched until tick {impactTick} {airborne}. Damage {target.MaxHP - target.HP:F2}.");
        }

        static void TimeVelocityAndAftermath()
        {
            using var w = Fixture();
            Unit shooter = w.Add(Platform("time", Bolt()), 0, Point(44, 62));
            Unit target = w.Add(Platform("time-target"), 1, Point(75, 62));
            Attack(w, shooter, target);
            Shot shot = FindShot(w, ShotKind.Bolt);
            float firstHull = target.HP;
            float speed = shot?.Velocity.magnitude ?? -1f;
            float displacement = shot == null ? -1f : Vector3.Distance(shot.Pos, shot.Prev);
            Test.Check("09.01 09.03", shot != null && Close(speed, 40f) && Close(displacement, 4f) && Close(firstHull, 100f),
                $"Bolt moved {displacement:F2} in the first {World.Dt:F1}s at {speed:F1} per second while target hull stayed {firstHull:F1}");
            w.Kill(shooter);
            Steps(w, 12);
            Test.Check("09.18", shot != null && shooter.Dead && shot.Dead && Close(target.HP, 65f),
                $"The source was destroyed before impact and its bolt still left target hull at {target.HP:F1}");
        }

        static void VisibleFlight()
        {
            using var w = Fixture();
            Unit source = w.Add(Platform("near", Bolt(speed: 100)), 0, Point(40, 60));
            Unit target = w.Add(Platform("receiver"), 1, Point(48, 60));
            Attack(w, source, target);
            Flash hit = w.Flashes.FirstOrDefault(f => f.Kind == "hit" && f.Flight?.Source == source.Id);
            Vector3 local = Quaternion.Inverse(Quaternion.AngleAxis(target.Facing, Vector3.up)) *
                (hit.Pos - new Vector3(target.Pos.x, target.Y, target.Pos.y)) / target.Def.Radius;
            var body = GroundFrame.For(target.Role, target.Def.Tier, target.Def.Faction);
            bool reachesHull = Mathf.Abs(local.x) >= body.Axle + body.Belt || Mathf.Abs(local.z) >= body.Length * .88f;
            Test.Check("09.01 09.03", reachesHull && local.y >= body.Deck && w.Shots.Count == 0 && hit.Flight != null && hit.Flight.Dead &&
                hit.Flight.Age <= World.Dt && hit.Flight.Prev == hit.Flight.Origin &&
                Close(target.HP, 65) && hit.Flight.Launch.HasValue && Signals.ProbeFlight(hit.Flight, hit.Pos),
                $"one tick left hull at {target.HP:F0}. The visible segment reaches the outer hull at {local:F2} in model space.");
            using var far = Fixture();
            Unit heavy = far.Add(Platform("distant", Bolt()), 0, Point(40, 60));
            Unit receiver = far.Add(Platform("remote"), 1, Point(72, 60));
            Attack(far, heavy, receiver);
            var round = FindShot(far, ShotKind.Bolt);
            Test.Check("09.01", round != null && round.Launch.HasValue && Signals.ProbeFlight(round, round.Goal) &&
                heavy.Mounts[0].Sequence == 1 && Close(receiver.HP, 100),
                $"the visible head starts on the model opening, leaves along its axis, and rejoins the in-flight simulation.");
        }

        static void FlightVisuals()
        {
            var palette = new ModPack { Id = "flight-test", Name = "Flight test",
                Effects = new[] { new ModEffect { Id = "flight-test.blue", Color = "#0000FF" } } };
            using var world = Fixture(height: -9f, mods: Mods.Embed(new[] { new Mods.LocalPack { Pack = palette, Active = true } }));
            var view = new GameObject("Flight trail camera");
            try
            {
                var camera = view.AddComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = 14;
                camera.aspect = 1;
                camera.transform.SetPositionAndRotation(new Vector3(48, 50, 60), Quaternion.Euler(90, 0, 0));
                using var signals = new Signals(world);
                signals.ProbeTrails(camera);
                StockTransit(camera, 35 * Catalog.MapScale * World.Dt, 4, 26);
                view.SetActive(false);
                var game = view.AddComponent<Game>();
                MountedFlights(camera, game);
                {
                    using var battle = Fixture();
                    using var fleet = new Fleet(battle);
                    using var effects = new Signals(battle, fleet);
                    effects.ProbePayloads(camera, game);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(view);
            }
        }

        static void HullContacts()
        {
            const int count = 8;
            (Vector3[] directions, Vector3[] contacts, bool valid) Volley(ShotKind kind)
            {
                using var w = Fixture();
                Gun gun = Bolt(100, 6);
                gun.Kind = kind;
                gun.Reload = World.Dt * 2;
                Unit source = w.Add(Platform("battery", gun), 0, Point(40, 60));
                Unit target = w.Add(Platform("hull"), 1, Point(58, 60));
                var center = new Vector3(target.Pos.x, target.Y, target.Pos.y);
                var frame = GroundFrame.For(target.Role, target.Def.Tier, target.Def.Faction);
                var directions = new Vector3[count];
                var contacts = new Vector3[count];
                bool valid = gun.Spread == 0;
                for (int i = 0; i < count; i++)
                {
                    Attack(w, source, target);
                    Shot round = FindShot(w, ShotKind.Bolt);
                    Flash beam = w.Flashes.LastOrDefault(f => f.Kind == "beam");
                    directions[i] = kind == ShotKind.Beam ? (beam.End - beam.Pos).normalized : round?.Velocity.normalized ?? Vector3.zero;
                    w.Step(null);
                    Flash hit = w.Flashes.LastOrDefault(f => f.Kind == "hit");
                    Vector3 local = contacts[i] = (hit.Pos - center) / target.Def.Radius;
                    valid &= Close(target.HP, target.MaxHP - (i + 1) * gun.Damage)
                        && Close(-local.x, frame.Axle + frame.Belt) && Mathf.Abs(local.z) <= frame.Length
                        && local.y >= frame.Deck && local.y <= frame.Deck + .25f;
                    valid &= kind == ShotKind.Beam
                        ? beam.End == hit.Pos && source.Mounts[0].BeamEnd == hit.Pos
                        : round != null && hit.Flight == round;
                }
                return (directions, contacts, valid);
            }

            foreach (ShotKind kind in new[] { ShotKind.Bolt, ShotKind.Beam })
            {
                var first = Volley(kind);
                var replay = Volley(kind);
                bool same = first.directions.SequenceEqual(replay.directions) && first.contacts.SequenceEqual(replay.contacts);
                int angles = first.directions.Select(v => Vector3Int.RoundToInt(v * 1000)).Distinct().Count();
                int spots = first.contacts.Select(v => Vector3Int.RoundToInt(v * 50)).Distinct().Count();
                Test.Check("09.01 09.03", first.valid && replay.valid && angles >= 4 && spots >= 4 && same,
                    $"{count} zero-spread {kind} shots produced {angles} directions and {spots} hull contacts. Direct hits {first.valid}, repeat identical {same}.");

            }
        }

        static void FiringAnimations()
        {
            using var w = Fixture();
            int slots = 0, rays = 0, projectiles = 0, fail = 0, pairedBanks = 0, bursts = 0;
            foreach (var spec in w.Specs.Values)
            {
                var unit = new Unit { Def = spec, Mounts = new Mount[spec.Guns.Length] };
                for (int slot = 0; slot < spec.Guns.Length; slot++)
                {
                    var gun = spec.Guns[slot];
                    var m = unit.Mounts[slot] = new Mount();
                    bool laser = gun.Kind == ShotKind.Beam;
                    bool ray = laser || gun.Kind == ShotKind.Tractor || gun.Kind == ShotKind.Disruptor;
                    bool paired = gun.Kind == ShotKind.Bolt && gun.Barrels > 1;
                    if (paired) pairedBanks++;
                    FiringPose.Prime(m, gun, 9, World.Dt);
                    var ready = FiringPose.Sample(unit, slot, 10, .8f);
                    bool ok = (ready.Focus > .5f) == ray && ready.Visible == ray &&
                        ready.Kick == 0 && ready.Rock == 0 && ready.Heat == 0;
                    FiringPose.Fire(m, gun, 10, Vector3.right);
                    if (paired)
                        for (int i = 0; i < gun.Barrels; i++)
                            ok &= (FiringPose.Sample(unit, slot, 11, .8f, i).Kick > 0) == (gun.Linked || i == 0);
                    var peak = FiringPose.Sample(unit, slot, 11, .8f);
                    var rest = FiringPose.Sample(unit, slot, 42, .9f);
                    ok &= !rest.Visible && peak.Visible == (laser || !ray) && (peak.Heat > .5f) == laser &&
                        peak.Focus == 0 && (peak.Kick > .1f) == !ray &&
                        (peak.Rock > 0) == !ray && (m.FiredDirection == Vector3.zero) == ray;
                    if (ray)
                    {
                        float duration = FiringPose.Sustain(gun);
                        if (gun.Sweeping && !gun.ContinuousBeam)
                            ok &= Mathf.Approximately(duration, gun.Salvo * gun.SalvoDelay);
                        else if (gun.Salvo > 1)
                        {
                            bursts++;
                            float interval = Mathf.Ceil(gun.SalvoDelay / World.Dt) * World.Dt;
                            ok &= duration >= World.Dt && duration <= interval;
                        }
                        else ok &= duration > .22f;
                        ok &= FiringPose.BeamIntensity(.5f * duration, duration) > .8f &&
                            FiringPose.BeamIntensity(duration, duration) == 0;
                    }
                    if (!ok) fail++;
                    slots++;
                    if (ray) rays++; else projectiles++;
                }
            }
            Test.Check("09.01", slots == w.Specs.Values.Sum(d => d.Guns.Length) && slots > 0 && rays > 0 && projectiles > 0 && pairedBanks > 0 && bursts > 0 && fail == 0,
                $"Checked {slots} mounts including {rays} rays ({bursts} pulsed) and {projectiles} projectile mounts ({pairedBanks} multi-barrel bolts). {fail} incorrect firing or rest poses.");

            var bolt = Bolt();
            var actor = w.Add(Platform("salvo", bolt), 0, Point(32, 64));
            var mount = actor.Mounts[0];
            FiringPose.Fire(mount, bolt, 10, Vector3.forward);
            float first = FiringPose.Barrel(actor, 0, 0, 11, .8f);
            float idle = FiringPose.Barrel(actor, 0, 1, 11, .8f);
            var before = FiringPose.Sample(actor, 0, 12, 1);
            FiringPose.Fire(mount, bolt, 12, Vector3.forward);
            var after = FiringPose.Sample(actor, 0, 13, 0);
            float old = FiringPose.Barrel(actor, 0, 0, 13, .8f);
            float second = FiringPose.Barrel(actor, 0, 1, 13, .8f);
            Test.Check("09.01", first > .8f && idle == 0 && old > 0 && old < second && Close(first, second) &&
                Close(before.Kick, after.Kick) && Close(before.Rock, after.Rock) && after.Kick > 0,
                $"Paired mount travel was {first:F3} and {idle:F3}, then {old:F3} and {second:F3}. Chassis response across the second trigger stayed at {after.Kick:F3}.");

            var beam = new Gun { Kind = ShotKind.Beam, Damage = 120 };
            var light = w.Add(Platform("thermal", beam), 0, Point(45, 64));
            var tube = light.Mounts[0];
            FiringPose.Fire(tube, beam, 10, Vector3.right);
            float hot = FiringPose.Sample(light, 0, 12, 0).Heat;
            float warm = FiringPose.Sample(light, 0, 19, 1).Heat;
            FiringPose.Fire(tube, beam, 19, Vector3.right);
            float start = FiringPose.Sample(light, 0, 20, 0).Heat;
            float hotter = FiringPose.Sample(light, 0, 21, 0).Heat;
            Test.Check("09.01", warm > 0 && warm < hot && Close(start, warm) && hotter > hot &&
                FiringPose.Sample(light, 0, 48, 0).Heat == 0,
                $"Laser heat fell from {hot:F2} to {warm:F2}, resumed at {start:F2}, reached {hotter:F2} on the second shot and cooled back to zero.");

            var ion = new Gun { Kind = ShotKind.Disruptor, Reload = 2, Range = 65, Damage = 12, Traverse = 1500 };
            var walker = w.Add(Platform("coil", ion), 0, Point(51, 80));
            var victim = w.Add(Platform("contact"), 1, Point(79, 80));
            walker.Mounts[0].Cooldown = 1.05f;
            actor.Stance = light.Stance = 2;
            Attack(w, walker, victim);
            Steps(w, 6);
            float early = FiringPose.Sample(walker, 0, w.Tick, .5f).Focus;
            Steps(w, 2);
            float onset = FiringPose.Sample(walker, 0, w.Tick, .5f).Focus;
            Steps(w, 1);
            int hash = w.Checksum();
            float late = FiringPose.Sample(walker, 0, w.Tick, .5f).Focus;
            bool same = late == FiringPose.Sample(walker, 0, w.Tick, .5f).Focus && w.Checksum() == hash;
            walker.Off = true;
            bool unpowered = !FiringPose.Sample(walker, 0, w.Tick, .5f).Visible;
            walker.Off = false;
            w.Remove(victim);
            Steps(w, 5);
            Test.Check("09.01", early == 0 && onset > 0 && onset < late && late > .8f && same && unpowered &&
                !FiringPose.Sample(walker, 0, w.Tick, .5f).Visible && walker.Mounts[0].Sequence == 0,
                $"Charge held at {early:F2}, then rose from {onset:F2} to {late:F2} in the last tick before firing. Identical paused samples and checksum {same}. Power cut cleared the field {unpowered}. Shots after losing the target {walker.Mounts[0].Sequence}.");
        }

        static void LeadAndDodge()
        {
            using var w = Fixture();
            Gun leadGun = Bolt(speed: 32f);
            Unit shooter = w.Add(Platform("lead", leadGun), 0, Point(41, 68));
            Unit moving = w.Add(Mobile("leading-target", 12f), 1, Point(75, 68));
            shooter.Stance = 2;
            w.Step(new[] { Move(moving, Point(75, 138)) });
            Steps(w, 11);
            Attack(w, shooter, moving);
            Shot aimed = FindShot(w, ShotKind.Bolt);
            float launchZ = moving.Pos.y;
            float aimZ = aimed == null || aimed.Velocity.x < .1f ? -1f
                : aimed.Pos.z + aimed.Velocity.z * (moving.Pos.x - aimed.Pos.x) / aimed.Velocity.x;
            Steps(w, 15);
            Test.Check("09.04", aimed != null && aimZ > launchZ + 10f && Close(moving.HP, 65f),
                $"Shot aimed at crossing z={aimZ:F1} while target was at z={launchZ:F1} and hit for {100f - moving.HP:F1} hull");

            using var dodgeWorld = Fixture();
            Unit gun = dodgeWorld.Add(Platform("dodge-attacker", Bolt(speed: 23f)), 0, Point(42, 64));
            Unit dodge = dodgeWorld.Add(Mobile("dodger", 16f), 1, Point(80, 64));
            Attack(dodgeWorld, gun, dodge);
            Shot original = FindShot(dodgeWorld, ShotKind.Bolt);
            dodgeWorld.Step(new[] { Move(dodge, Point(80, 130)) });
            Steps(dodgeWorld, 25);
            Test.Check("09.05 09.24", original != null && original.Pos.x > dodge.Pos.x + 3f && dodge.Pos.y > 75f && Close(dodge.HP, 100f),
                $"After the shot was fired the target moved from z=64 to z={dodge.Pos.y:F1} and the bolt passed at z={original?.Pos.z:F1} with {dodge.HP:F1} hull remaining");
        }

        static void TrackingAndTurning()
        {
            using var w = Fixture();
            Gun rocket = Bolt(speed: 19f);
            rocket.Kind = ShotKind.Rocket;
            rocket.Turn = 24f;
            Unit launcher = w.Add(Platform("tracker", rocket), 0, Point(46, 68));
            Unit target = w.Add(Mobile("tracked", 11f), 1, Point(91, 68));
            target.Facing = 90;
            Attack(w, launcher, target);
            Shot shot = FindShot(w, ShotKind.Rocket);
            Vector3 LocalGoal() => Quaternion.AngleAxis(-target.Facing, Vector3.up) *
                (shot.Goal - new Vector3(target.Pos.x, target.Y, target.Pos.y));
            Vector3 start = shot == null ? Vector3.zero : LocalGoal();
            Vector3 oldDirection = shot?.Velocity ?? Vector3.zero;
            float maxTurn = 0f, drift = 0f;
            float headingChange = 0f;
            Vector3 previous = oldDirection;
            for (int i = 0; i < 12; i++)
            {
                w.Step(i == 0 ? new[] { Move(target, Point(91, 132)) } : null);
                if (shot == null || shot.Dead) break;
                drift = Mathf.Max(drift, Vector3.Distance(start, LocalGoal()));
                maxTurn = Mathf.Max(maxTurn, Vector3.Angle(previous, shot.Velocity));
                headingChange = Vector3.Angle(oldDirection, shot.Velocity);
                previous = shot.Velocity;
            }
            Test.Check("09.06", shot != null && !shot.Dead && shot.Target == target.Id && headingChange > 5f
                && target.Pos.y > 74 && Mathf.Abs(Mathf.DeltaAngle(90, target.Facing)) > 60
                && new Vector2(start.x, start.z).magnitude > .001f && drift < .001f,
                $"The rocket tracked local point {start:F3} with {drift:F4} drift as the target turned to {target.Facing:F1}° and moved to z={target.Pos.y:F1}.");
            Test.Check("09.07", maxTurn > 1f && maxTurn <= rocket.Turn * World.Dt + .06f,
                $"Largest measured per-tick steering was {maxTurn:F2} degrees against the gun limit of {rocket.Turn * World.Dt:F2}");
        }

        static void Dispersion()
        {
            using var w = Fixture();
            Gun straight = Bolt();
            Gun scatteredA = Bolt();
            Gun scatteredB = Bolt();
            scatteredA.Spread = scatteredB.Spread = 8f;
            Unit shooter = w.Add(Platform("accuracy", straight, scatteredA, scatteredB), 0, Point(45, 74));
            Ground(w, shooter, Point(96, 74));
            float precise = w.Shots.FirstOrDefault(s => s.Gun == straight)?.Velocity.z ?? -1f;
            float first = w.Shots.FirstOrDefault(s => s.Gun == scatteredA)?.Velocity.z ?? 0f;
            float second = w.Shots.FirstOrDefault(s => s.Gun == scatteredB)?.Velocity.z ?? 0f;
            Test.Check("09.08", w.Shots.Count == 3 && Mathf.Abs(precise) < .001f && Mathf.Abs(first - second) > .09f
                && Mathf.Max(Mathf.Abs(first), Mathf.Abs(second)) <= straight.Speed * Mathf.Sin(8.1f * Mathf.Deg2Rad),
                $"Precise lateral velocity {precise:F2} compared with dispersed rounds {first:F2} and {second:F2} inside an 8-degree envelope");
        }

        static void TerrainAndCollision()
        {
            using var w = Fixture(ridge: true);
            Gun shell = Bolt(speed: 27f, damage: 26f);
            shell.Kind = ShotKind.Shell;
            Unit battery = w.Add(Platform("battery", Bolt(), shell), 0, Point(40, 70));
            Unit fort = w.Add(Platform("ridge-fort"), 1, Point(100, 70));
            Attack(w, battery, fort);
            Shot arc = FindShot(w, ShotKind.Shell);
            int directFired = w.Shots.Count(s => s.Gun.Kind == ShotKind.Bolt);
            float startHeight = arc?.Prev.y ?? -1f;
            Steps(w, 10);
            float crest = arc?.Pos.y ?? -1f;
            float ridge = w.Map.Height(Point(70, 70));
            float rising = arc?.Velocity.y ?? -999f;
            Steps(w, 13);
            float ending = arc?.Velocity.y ?? 999f;
            Test.Check("09.02", arc != null && crest > ridge + 1f && crest > startHeight + 3f && rising > 0f && ending < 0f,
                $"Shell rose from y={startHeight:F2} to y={crest:F2} over a ridge of y={ridge:F2} and vertical speed turned from {rising:F2} to {ending:F2}");
            Test.Check("09.11", directFired == 0 && Close(fort.HP, 74f),
                $"Direct fire acquired no path through the ridge and an indirect shell reduced far-side hull to {fort.HP:F1}");
            Ground(w, battery, fort.Pos);
            Shot blocked = FindShot(w, ShotKind.Bolt);
            Steps(w, 15);
            Test.Check("09.10", blocked != null && blocked.Dead && blocked.Pos.x < 70f && Close(fort.HP, 74f),
                $"A deliberately fired direct round struck terrain at x={blocked?.Pos.x:F2} before the crest and the far-side hull stayed {fort.HP:F1}");

            using var collision = Fixture();
            Unit rifle = collision.Add(Platform("collision-bolt", Bolt()), 0, Point(41, 74));
            Unit obstacle = collision.Add(Platform("collision-wall"), 1, Point(55, 74));
            Unit target = collision.Add(Platform("collision-target"), 1, Point(81, 74));
            Attack(collision, rifle, target);
            Steps(collision, 12);

            using var water = Fixture(height: -9f);
            Gun torpedo = Bolt(30f, 44f);
            torpedo.Kind = ShotKind.Torpedo;
            torpedo.Hits = Targets.Sea | Targets.Sub;
            torpedo.Turn = 125;
            Unit sub = water.Add(Platform("collision-sub", torpedo, Layer.Sub), 0, Point(41, 74));
            Unit ship = water.Add(Platform("collision-ship", Bolt(), Layer.Naval), 1, Point(72, 74));
            Attack(water, sub, ship);
            Steps(water, 13);
            Test.Check("09.12", Close(obstacle.HP, 65f) && Close(target.HP, 100f) && Close(ship.HP, 56f) && Close(sub.HP, 100f),
                $"Bolt struck an intervening hull at {obstacle.HP:F1} and left its target at {target.HP:F1}. Torpedo hit a ship at {ship.HP:F1} while the submerged hull stayed {sub.HP:F1}");
        }

        static void AreaAndFriendlyFire()
        {
            var off = SplashTrial(false);
            var on = SplashTrial(true);
            Test.Check("09.09", off.Near < off.Medium && off.Medium < 100f && Close(off.Far, 100f),
                $"One shell left hull at {off.Near:F1} near impact, {off.Medium:F1} farther away, and {off.Far:F1} outside the blast");
            Test.Check("09.19", Close(off.Ally, 100f) && on.Ally < 95f && Close(off.Near, on.Near),
                $"Identical shell trials left allied hull at {off.Ally:F1} with friendly fire disabled and {on.Ally:F1} with it enabled");
        }

        static (float Near, float Medium, float Far, float Ally) SplashTrial(bool friendlyFire)
        {
            using var w = Fixture();
            Gun splash = Bolt(24f, 72f);
            splash.Kind = ShotKind.Shell;
            splash.Splash = 7f;
            splash.FriendlyFire = friendlyFire;
            Unit art = w.Add(Platform("splash", splash), 0, Point(46, 72));
            Unit near = w.Add(Platform("splash-near"), 1, Point(83, 72));
            Unit medium = w.Add(Platform("splash-medium"), 1, Point(80, 77));
            Unit far = w.Add(Platform("splash-far"), 1, Point(80, 84));
            Unit ally = w.Add(Platform("splash-ally"), 0, Point(80, 68));
            Ground(w, art, Point(80, 72));
            Steps(w, 18);
            return (near.HP, medium.HP, far.HP, ally.HP);
        }

        static void Interceptions()
        {
            Interception("09.13", ShotKind.Rocket, ShotKind.AntiMissile);
            Interception("09.14", ShotKind.Tactical, ShotKind.AntiMissile);
            Interception("09.15", ShotKind.Torpedo, ShotKind.AntiTorpedo);
        }

        static void Interception(string id, ShotKind offense, ShotKind defense)
        {
            var undefended = InterceptionTrial(offense, defense, false);
            var defended = InterceptionTrial(offense, defense, true);
            Test.Check(id, undefended.Hull < 55f && Close(defended.Hull, 100f) && defended.Launched && defended.Removed,
                $"{defense} met a live {offense} before impact, leaving hull {defended.Hull:F1} instead of {undefended.Hull:F1} with no defense");
        }

        static (float Hull, bool Launched, bool Removed) InterceptionTrial(ShotKind offense, ShotKind defense, bool protect)
        {
            bool water = offense == ShotKind.Torpedo;
            using var w = Fixture(height: water ? -9f : 2f);
            Gun attack = Bolt(31f, 58f);
            attack.Range = 105f;
            attack.Kind = offense;
            attack.Turn = 90f;
            if (water) attack.Hits = Targets.Sea | Targets.Sub;
            if (offense == ShotKind.Tactical) attack.Splash = 4f;
            Spec sourceSpec = Platform("incoming", attack, water ? Layer.Sub : Layer.Land);
            sourceSpec.AmmoMax = 1;
            Unit shooter = w.Add(sourceSpec, 0, Point(37, 73));
            shooter.Ammo = 1;
            Unit target = w.Add(Platform("interception-target", null, water ? Layer.Naval : Layer.Land), 1, Point(94, 73));
            if (protect)
            {
                Gun intercept = Bolt(115f, 1f);
                intercept.Kind = defense;
                intercept.Range = 45f;
                intercept.Hits = Targets.None;
                w.Add(Platform("interceptor", intercept, water ? Layer.Naval : Layer.Land), 1, Point(68, 63));
            }
            if (offense == ShotKind.Tactical)
                w.Step(new[] { new Command { Player = 0, Kind = ActionKind.Missile, Ids = Ids(shooter), Pos = target.Pos } });
            else Attack(w, shooter, target);
            Shot incoming = FindShot(w, offense);
            bool launched = false, finalSegments = false;
            for (int i = 0; i < 28; i++)
            {
                launched |= FindShot(w, defense) != null;
                w.Step(null);
                if (!protect || incoming == null || !incoming.Dead || finalSegments) continue;
                var hit = w.Flashes.FirstOrDefault(f => f.Kind == "blast" && f.Gun?.Kind == defense);
                finalSegments = hit.Flight?.Gun.Kind == defense && hit.Flight.Dead && incoming.Prev != incoming.Pos &&
                    w.Flashes.Any(f => f.Kind == "tracer" && f.Tick == hit.Tick && f.Flight == incoming);
            }
            if (protect)
                Test.Check("09.01", finalSegments,
                    $"{offense} and {defense} keep both final flight segments through the intercept.");
            return (target.HP, launched, incoming != null && incoming.Dead);
        }

        static void ShieldCollision()
        {
            using var w = Fixture();
            Unit source = w.Add(Platform("striker", Bolt(65f, 75f)), 0, Point(45, 67));
            Unit target = w.Add(Platform("protected"), 1, Point(79, 67));
            Spec emitter = Platform("shield");
            emitter.Role = Role.Shield;
            emitter.Shield = 50f;
            emitter.Bubble = 9f;
            Unit field = w.Add(emitter, 1, Point(78, 72));
            Attack(w, source, target);
            Steps(w, 8);
            int contacts = w.Flashes.Count(f => f.Kind == "shield");
            Test.Check("09.16", Close(field.Shield, 0f) && Close(field.HP, 100f) && Close(target.HP, 75f) && contacts == 1,
                $"Bubble absorbed 50 of 75 damage with {contacts} boundary contact, emitter hull {field.HP:F1}, and target hull {target.HP:F1}");
        }

        static void BombFlight()
        {
            using var w = Fixture();
            Gun drop = Bolt(22f, 64f);
            drop.Kind = ShotKind.Bomb;
            drop.Splash = 3f;
            Spec plane = Platform("bomber", drop, Layer.Air);
            plane.Role = Role.Bomber;
            plane.Altitude = 14f;
            plane.Speed = 14;
            plane.Accel = 65;
            plane.Turn = 540;
            Unit bomber = w.Add(plane, 0, Point(51, 71));
            bomber.Facing = bomber.PrevFacing = 90;
            bomber.Velocity = Point(plane.Speed, 0);
            Unit target = w.Add(Platform("bomb-target"), 1, Point(72, 71));
            Attack(w, bomber, target);
            Shot bomb = FindShot(w, ShotKind.Bomb);
            for (int i = 0; i < 15 && bomb == null; i++)
            {
                w.Step(null);
                bomb = FindShot(w, ShotKind.Bomb);
            }
            float release = bomb?.Prev.y ?? -1f;
            float firstHull = target.HP;
            float firstVertical = bomb?.Velocity.y ?? 0f;
            Steps(w, 6);
            float airborne = bomb?.Pos.y ?? -1f;
            float falling = bomb?.Velocity.y ?? 0f;
            Steps(w, 14);
            Test.Check("09.17", bomb != null && release > airborne + 2f && airborne > 5f && falling < firstVertical - 5f
                && Close(firstHull, 100f) && Close(target.HP, 36f),
                $"Bomb released at y={release:F1}, fell past y={airborne:F1} at vertical speed {falling:F1}, and hit later for {100f - target.HP:F1} hull");
        }

        static void ExplosiveDeaths()
        {
            using var crash = Fixture();
            Spec aircraft = Platform("crash-plane", null, Layer.Air);
            aircraft.Role = Role.Fighter;
            aircraft.Mass = 250f;
            aircraft.Altitude = 16f;
            Unit plane = crash.Add(aircraft, 0, Point(46, 70));
            plane.Velocity = Point(14, 0);
            plane.PrevHeight = plane.Y - 2 * World.Dt;
            Unit under = crash.Add(Platform("under-plane"), 1, Point(49, 70));
            Unit bystander = crash.Add(Platform("crash-victim"), 1, Point(68, 70));
            crash.Kill(plane);
            Flash wreck = crash.Flashes.First(f => f.Kind == "crash");
            Ruin fall = wreck.Ruin;
            int ticks = Mathf.CeilToInt(fall.Drop / World.Dt);
            Steps(crash, ticks);
            float before = bystander.HP;
            crash.Step(null);
            Flash blast = crash.Flashes.FirstOrDefault(f => f.Kind == "blast" && f.Emitter == aircraft);
            Test.Check("09.20", plane.Dead && before == bystander.MaxHP && bystander.HP < 60f && under.HP == under.MaxHP &&
                wreck.Pos.y > wreck.End.y + 10f && Close(wreck.End.y, 2f) && blast.Pos == fall.Impact &&
                Close(fall.VerticalSpeed, 2) && fall.Center(.1f).y > plane.Y && Close(fall.Center(.5f).x, 53) &&
                Close(fall.Impact.x, plane.Pos.x + 14 * fall.Drop) && fall.Land.x > fall.Impact.x,
                $"The fighter coasted from x={plane.Pos.x:F1} to {fall.Impact.x:F1} in {fall.Drop:F2}s. Hull at impact fell from {before:F1} to {bystander.HP:F1} on tick {blast.Tick}. Hull under the loss stayed at {under.HP:F1}.");

            using var ridge = Fixture(ridge: true);
            Spec jet = Platform("low-pass", null, Layer.Air);
            jet.Altitude = 4;
            Unit low = ridge.Add(jet, 0, Point(52, 70));
            low.Velocity = Point(64, 0);
            ridge.Kill(low);
            Ruin slope = ridge.Flashes.Last().Ruin;
            Unit edge = ridge.Add(jet, 0, Point(138, 90));
            edge.Velocity = Point(18, 8);
            ridge.Kill(edge);
            Ruin boundary = ridge.Flashes.Last().Ruin;
            Test.Check("09.20", slope.Impact.x > 60 && slope.Impact.x < 70 && slope.Impact.y > 2 &&
                Close(slope.Impact.y, ridge.Map.Height(Point(slope.Impact.x, slope.Impact.z))) &&
                Close(boundary.Impact.x, ridge.Size) && Close(boundary.Land.x, ridge.Size) &&
                Close(boundary.Impact.z, edge.Pos.y + edge.Velocity.y * boundary.Drop),
                $"A low pass struck the near side of a ridge at x={slope.Impact.x:F2}. At the boundary another plane retained its along-edge motion to {boundary.Impact}.");

            using var chain = Fixture();
            Spec reactor = Platform("chain-reactor");
            reactor.Role = Role.Reactor;
            reactor.HP = 450f;
            reactor.DeathBlast = 6f;
            reactor.Explosive = true;
            Unit first = chain.Add(reactor, 0, Point(64, 70));
            Unit second = chain.Add(reactor, 0, Point(69, 70));
            Unit outside = chain.Add(Platform("chain-victim"), 0, Point(74, 70));
            chain.Hit(second, 411f);
            chain.Kill(first);
            chain.Step(null);
            Flash[] blasts = chain.Flashes.Where(f => f.Kind == "blast" && Close(f.Radius, 6f)).ToArray();
            Test.Check("09.21", first.Dead && blasts.Any(f => Close(f.Pos.x, 64f)),
                $"Destruction triggered a six-unit explosion at x=64, with {blasts.Length} full-sized explosion events");
            Test.Check("09.22 09.23", second.Dead && blasts.Any(f => Close(f.Pos.x, 69f)) && outside.HP < 70f,
                $"First blast killed the adjacent reactor, which exploded at x=69 and left a hull outside the first radius at {outside.HP:F1}");
        }

        static void ExcessFire()
        {
            using var w = Fixture();
            Unit source = w.Add(Platform("double-volley", Bolt(40f, 140f), Bolt(40f, 140f)), 0, Point(44, 72));
            Spec victimSpec = Platform("overkill-target");
            victimSpec.Mass = 0;
            Unit target = w.Add(victimSpec, 1, Point(68, 72));
            Attack(w, source, target);
            int launched = w.Shots.Count;
            Steps(w, 9);
            float wasted = w.Shots.Count == 1 ? w.Shots[0].Damage : 0f;
            Test.Check("09.25", launched == 2 && target.Dead && source.Kills == 1 && Close(w.Players[0].Damage, 100f) && Close(wasted, 140f),
                $"Two 140-damage rounds yielded one kill and {w.Players[0].Damage:F1} actual hull damage, with {wasted:F1} still flying past the destroyed target");
        }

        static void ExperienceShare()
        {
            using var w = Fixture();
            Unit first = w.Add(Platform("experienced-worker-a"), 0, Point(44, 72));
            Unit support = w.Add(Platform("experienced-worker-b"), 0, Point(44, 80));
            Unit idle = w.Add(Platform("experienced-worker-idle"), 0, Point(44, 88));
            first.Def.Mass = 80;
            Unit prize = Prize(w, 160f);
            w.Hit(prize, 75f, first.Id);
            w.Hit(prize, 100f, support.Id);
            Test.Check("24.01 24.03", Close(first.Experience, 120f) && Close(support.Experience, 40f) && idle.Experience == 0f,
                $"A 75 to 25 split of actual hull damage awarded {first.Experience:F1} and {support.Experience:F1} experience while an idle unit kept {idle.Experience:F1}");

            Unit smaller = Prize(w, 50f);
            w.Hit(smaller, smaller.HP, first.Id);
            Test.Check("24.02", Close(first.Experience + support.Experience, 210f) && Close(first.Experience, 170f),
                $"A 160-mass defeat awarded 160 total experience and a 50-mass defeat raised the contributor from 120 to {first.Experience:F1}");
        }

        static void Promotion()
        {
            using var w = Fixture();
            Unit veteran = w.Add(Platform("promoted"), 0, Point(44, 72));
            Unit fresh = w.Add(Platform("fresh"), 0, Point(44, 80));
            float untrainedHull = veteran.MaxHP;
            w.Hit(veteran, 60f);
            w.Hit(fresh, 60f);
            float injured = veteran.HP;
            EarnTwoRanks(w, veteran);
            float promotedHull = veteran.HP;
            Test.Check("24.04", veteran.Level == 2 && fresh.Level == 0,
                $"Earning {veteran.Experience:F1} mass experience promoted one unit from rank 0 to rank {veteran.Level} while its peer remained rank {fresh.Level}");
            Test.Check("24.05", Close(untrainedHull, 100f) && Close(veteran.MaxHP, 120f),
                $"Rank {veteran.Level} raised maximum hull from {untrainedHull:F1} to {veteran.MaxHP:F1}");
            Test.Check("24.07", Close(injured, 40f) && Close(promotedHull, 60f),
                $"Damaged rank-zero unit rose instantly from {injured:F1} hull to {promotedHull:F1} on promotion without a simulation tick");
            Steps(w, 50);
            Test.Check("24.06", Close(veteran.HP, promotedHull + 10) && Close(fresh.HP, 40f),
                "Promotion healed 10 HP in the first five seconds after damage");
            Steps(w, 20);
            Test.Check("24.06", Close(veteran.HP - promotedHull, 14f) && Close(fresh.HP, 40f),
                $"In seven seconds the veteran repaired {veteran.HP - promotedHull:F1} hull passively while the fresh unit gained {fresh.HP - 40f:F1}");
        }

        static void EliteUnits()
        {
            using var w = Fixture();
            Unit commander = w.Add(w.Find(0, Role.Commander), 0, Point(40, 41));
            float commanderBase = commander.MaxHP;
            Unit prize = Prize(w, 1000f);
            w.Hit(prize, prize.HP, commander.Id);
            Test.Check("24.08", commander.Level == 1 && Close(commander.Experience, 1000f) &&
                Close(commander.MaxHP, commanderBase * 1.1f, .3f),
                $"Catalog commander reached rank {commander.Level} with {commander.Experience:F1} experience and max hull rose from {commanderBase:F0} to {commander.MaxHP:F0}");

            Spec experimental = w.Find(0, Role.Behemoth, 4);
            Unit veteran = w.Add(experimental, 0, Point(42, 80));
            Unit fresh = w.Add(experimental, 0, Point(42, 112));
            prize = Prize(w, experimental.Mass * .5f);
            w.Hit(prize, prize.HP, veteran.Id);
            Test.Check("24.09", veteran.Def.Tier == 4 && veteran.Level == 1 && veteran.Experience > 0f &&
                veteran.MaxHP > fresh.MaxHP,
                $"Catalog experimental {experimental.Name} reached rank {veteran.Level} at {veteran.Experience:F0} experience and gained {veteran.MaxHP - fresh.MaxHP:F0} max hull");
            float sameDamage = fresh.MaxHP * 1.04f;
            w.Hit(fresh, sameDamage);
            w.Hit(veteran, sameDamage);
            Test.Check("24.13", fresh.Dead && !veteran.Dead && veteran.HP > 0f,
                $"Equal {sameDamage:F0}-hull damage destroyed the fresh experimental while the veteran survived at {veteran.HP:F0} hull");
        }

        static void RetreatAndRepair()
        {
            var holding = RetreatTrial(false);
            var withdrawing = RetreatTrial(true);
            Test.Check("24.10", holding.Dead && !withdrawing.Dead && withdrawing.Position < 50f && withdrawing.Before > 0f,
                $"Holding position lost the damaged unit while an issued move took its counterpart to x={withdrawing.Position:F1} alive at {withdrawing.Before:F1} hull");
            Test.Check("24.11", !withdrawing.Dead && withdrawing.Repaired - withdrawing.Before > 25f && withdrawing.MassSpent > 0f,
                $"Engineer repair spent {withdrawing.MassSpent:F1} mass and restored the withdrawn veteran from {withdrawing.Before:F1} to {withdrawing.Repaired:F1} hull");
            Test.Check("24.12", holding.Dead && !withdrawing.Dead && withdrawing.Level == 2 &&
                Close(withdrawing.XP, 220f) && Close(withdrawing.Repaired, 120f) && Close(withdrawing.FreshMax, 100f),
                $"Retreat and repair preserved rank {withdrawing.Level}, {withdrawing.XP:F1} experience, and {withdrawing.Repaired:F1} hull compared with a replacement maximum of {withdrawing.FreshMax:F1}");
        }

        static (bool Dead, float Position, float Before, float Repaired, float MassSpent, int Level, float XP, float FreshMax)
            RetreatTrial(bool withdraw)
        {
            using var w = Fixture();
            Spec own = Mobile("retreat-veteran", 19f);
            Unit veteran = w.Add(own, 0, Point(73, 70));
            veteran.Facing = 270f;
            EarnTwoRanks(w, veteran);
            Gun battery = Bolt(44f, 21f);
            battery.Range = 18f;
            battery.Reload = .63f;
            Unit tower = w.Add(Platform("retreat-opponent", battery), 1, Point(83, 70));
            w.Hit(veteran, veteran.HP - 42f, tower.Id);
            w.Step(withdraw ? new[] { Move(veteran, Point(45, 70)) } : null);
            Steps(w, 48);
            float oldHull = veteran.HP;
            float mass = w.Players[0].Mass;
            if (withdraw && !veteran.Dead)
            {
                Unit engineer = w.Add(w.Find(0, Role.Engineer, 1, Branch.Land), 0, Point(43, 76));
                w.Step(new[] { new Command { Player = 0, Kind = ActionKind.Repair, Ids = Ids(engineer), Target = veteran.Id } });
                Steps(w, 90);
            }
            return (veteran.Dead, veteran.Pos.x, oldHull, veteran.HP, mass - w.Players[0].Mass, veteran.Level,
                veteran.Experience, own.HP);
        }

        static void EarnTwoRanks(World w, Unit veteran)
        {
            var first = Prize(w, 500f);
            w.Hit(first, first.HP, veteran.Id);
            Test.Check("24.04", veteran.Level == 1 && Close(veteran.Experience, 110f),
                $"A single large kill granted rank {veteran.Level} and {veteran.Experience:F1} experience");
            var second = Prize(w, 110f);
            w.Hit(second, second.HP, veteran.Id);
        }

        static Unit Prize(World w, float mass)
        {
            Spec prize = Platform("veterancy-prize");
            prize.Mass = mass;
            return w.Add(prize, 1, Point(124, 118));
        }

        static World Fixture(bool ridge = false, float height = 2f, string mods = "")
        {
            const int res = 15;
            var map = new CustomMap
            {
                Size = 140f, Resolution = res, Heights = new float[res * res],
                Starts = new[] { Point(22, 24), Point(118, 116) },
                Deposits = Array.Empty<Deposit>(), Rocks = Array.Empty<Vector2>(),
                Trees = Array.Empty<Vector2>(), Ruins = Array.Empty<Vector2>()
            };
            for (int i = 0; i < map.Heights.Length; i++)
                map.Heights[i] = ridge && i % res == 7 ? 9f : height;
            var world = new World(new Setup
            {
                Map = MapKind.Custom, Custom = JsonUtility.ToJson(map), Mode = Rule.Sandbox, Army = 0, Fog = false, Mods = mods,
                Seats = new[] { new Seat { Name = "West" }, new Seat { Name = "East", Faction = 1, Team = 1, Spawn = 1 } }
            });
            for (int i = 0; i < world.Units.Count; i++) world.Remove(world.Units[i]);
            return world;
        }

        static Spec Platform(string id, params Gun[] guns) => new Spec
        {
            Id = id, Name = id, Role = Role.Tank, Layer = Layer.Land, Speed = 0f, Faction = 0,
            HP = 100f, Mass = 55f, Radius = 1.2f, Guns = guns
        };

        static Spec Platform(string id, Gun gun, Layer layer)
        {
            Spec spec = gun == null ? Platform(id) : Platform(id, gun);
            spec.Layer = layer;
            return spec;
        }

        static Spec Mobile(string id, float speed)
        {
            Spec spec = Platform(id);
            spec.Speed = speed;
            spec.Turn = 540f;
            spec.Accel = 65f;
            return spec;
        }

        static Gun Bolt(float speed = 40f, float damage = 35f) => new Gun
        {
            Kind = ShotKind.Bolt, Range = 90f, Damage = damage, Speed = speed, Reload = 999f, Traverse = 1500f
        };

        static void Attack(World w, Unit source, Unit target) => w.Step(new[]
        {
            new Command { Player = source.Owner, Kind = ActionKind.Attack, Ids = Ids(source), Target = target.Id }
        });

        static void Ground(World w, Unit source, Vector2 target) => w.Step(new[]
        {
            new Command { Player = source.Owner, Kind = ActionKind.Ground, Ids = Ids(source), Pos = target }
        });

        static Command Move(Unit unit, Vector2 point) => new Command
        {
            Player = unit.Owner, Kind = ActionKind.Move, Ids = Ids(unit), Pos = point
        };

        static void Steps(World w, int count)
        {
            for (int i = 0; i < count; i++) w.Step(null);
        }

        static Shot FindShot(World w, ShotKind kind) => w.Shots.FirstOrDefault(s => s.Gun.Kind == kind);
        static int[] Ids(Unit unit) => new[] { unit.Id };
        static Vector2 Point(float x, float z) => new Vector2(x, z);
        static bool Close(float actual, float expected, float margin = .08f) => Mathf.Abs(actual - expected) < margin;
    }

    public partial class World
    {
        internal Gun ProbeOvercharge => combatOvercharge;
        internal Gun ProbeCommanderGun(Unit unit, int slot) => CombatGunAt(unit, slot);
    }

    public sealed partial class Fleet
    {
        internal bool ProbeLaunch(Game game, Camera camera, Unit emitter, Shot shot, out Outlet port)
        {
            PoseAlpha = 0;
            DrawUnit(game, camera, emitter, GetDesign(emitter.Def, emitter.Id), emitter.Prev, ScaleOf(emitter),
                1, game.VisualTime);
            return TryOutlet(shot.Source, shot.Slot, shot.Barrel, out port);
        }

        internal Matrix4x4 ProbeHead(ProjectileForm form)
        {
            if (!flightBodies.TryGetValue(form, out var batch)) return default;
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            var count = typeof(Batch).GetField("count", flags);
            int n = (int)count.GetValue(batch);
            if (n == 0) return default;
            count.SetValue(batch, 0);
            return ((Matrix4x4[])typeof(Batch).GetField("matrices", flags).GetValue(batch))[n - 1];
        }

        internal Mesh ProbeFlightBody(ProjectileForm form) => flightBodies.TryGetValue(form, out var body) ? body.Mesh : null;

        private sealed partial class Forge
        {
            public Vector3[] FlightPoints() => vertices.Distinct().OrderBy(v => v.x).ThenBy(v => v.y).ThenBy(v => v.z).ToArray();
        }

        internal static Vector3[] ProbeFlightPoints(ProjectileForm form) =>
            FlightModel(new ProjectileForm(form.Shape, form.Cap, form.Faction, 1)).FlightPoints();
    }

    public sealed partial class Signals
    {
        internal bool ProbePath(Camera camera, Shot shot, Fleet.Outlet port, out string report)
        {
            using var frame = new CameraFrame();
            var look = Projectile(shot.Emitter, shot.Gun, shot.Slot);
            var path = FindFlight(shot, 0, 0, look);
            float release = path?.MuzzleTime ?? 0;
            Vector3 last = port.Point, previous = default, endpoint = default;
            float time = 0, oldSpeed = 0, heading = 0, turn = 0, jump = 1, slip = 0, gap = 0, bend = 0;
            float furthest = last.x, reversal = 0;

            for (int tick = 0; tick < 30; tick++)
            {
                bool final = shot.Dead;
                float duration = final ? ContactDelay(shot) : World.Dt;
                float start = final && !shot.Launch.HasValue ? tick * World.Dt : shot.Age - duration;
                endpoint = final && !shot.Launch.HasValue
                    ? world.Flashes.First(f => f.Flight == shot).Pos : shot.Pos;
                float first = Mathf.Max(start, release);
                if (tick == 0 && release > 0)
                {
                    frame.Begin(camera, new Rect(0, 0, 800, 800));
                    DrawProjectile(camera, frame, shot, shot.Prev, 0, 0, 1, true, 0, -1);
                    if (fleet.ProbeHead(look.Form) != default)
                    {
                        report = "Projectile visible before clearing the barrel.";
                        return false;
                    }
                    time = release;
                }
                for (int j = 0; first < start + duration && j < (final ? 11 : 10); j++)
                {
                    float sample = oldSpeed == 0 ? .002f : Mathf.Min(.9999f, j * .1f);
                    float age = Mathf.Lerp(first, start + duration, sample);
                    float f = (age - start) / duration;
                    frame.Begin(camera, new Rect(0, 0, 800, 800));
                    DrawProjectile(camera, frame, shot, Vector3.Lerp(shot.Prev, endpoint, f),
                        age, age, 1, true, 0, final ? f : -1);
                    var matrix = fleet.ProbeHead(look.Form);
                    Vector3 p = matrix.GetColumn(3);
                    Vector3 axis = matrix.MultiplyVector(Vector3.forward).normalized;
                    if (axis == Vector3.zero || !(p.sqrMagnitude < float.MaxValue) || age <= time)
                    {
                        report = $"Invalid rendered pose at {age:F4} seconds.";
                        return false;
                    }
                    var step = p - last;
                    furthest = Mathf.Max(furthest, p.x);
                    reversal = Mathf.Max(reversal, furthest - p.x);
                    float speed = Mathf.Max(.15f * shot.Gun.Speed, step.magnitude / (age - time));
                    if (oldSpeed == 0)
                    {
                        gap = step.magnitude;
                        heading = Vector3.Angle(axis, port.Direction);
                    }
                    else
                    {
                        float angle = Vector3.Angle(previous, step);
                        turn = Mathf.Max(turn, angle);
                        bend += angle;
                        jump = Mathf.Max(jump, Mathf.Max(oldSpeed / speed, speed / oldSpeed));
                        slip = Mathf.Max(slip, Vector3.Angle(axis, step));
                    }
                    oldSpeed = speed;
                    previous = step;
                    last = p;
                    time = age;
                }
                if (final) break;
                world.Step(null);
            }
            if (shot.Gun.Kind == ShotKind.Torpedo)
            {
                endpoint.y = Mathf.Min(shot.Prev.y, endpoint.y);
                endpoint.y = TorpedoHeight(endpoint, port.Point.y, time, look.Radius);
            }
            bool hull = true;
            if (shot.Launch is FreeFlight arc)
            {
                hull = Vector3.Distance(last, shot.Pos) < .5f;
                endpoint = shot.Gun.DirectProjectile
                    ? port.Point + (shot.Goal - port.Point).normalized * (shot.Gun.Speed * (time - release))
                    : arc.Position(shot.Origin, time) + (port.Point - shot.Origin) * (1 - time / arc.AimTime);
            }
            float miss = Vector3.Distance(last, endpoint);
            float excess = Mathf.Max(0, bend - Vector3.Angle(port.Direction, endpoint - port.Point));
            report = $"{shot.Gun.Kind} start gap {gap:F3}, heading error {heading:F1}°, peak turn {turn:F1}°, " +
                $"excess bend {excess:F1}°, speed ratio {jump:F2}, reversal {reversal:F3}, tangent error {slip:F1}°, endpoint gap {miss:F3}.";
            return shot.Dead && gap < .04f && hull && miss <= .01f && heading < 6 && turn < 12 &&
                jump < 1.45f && slip < 8 && (shot.Gun.Kind != ShotKind.Rocket || excess < 30 && reversal < .02f);
        }

        bool SharedOptics(Camera camera, CameraFrame frame, List<Vector3> vertices, string a, string b,
            RayLook.Shape profile, float? contact)
        {
            bool valid = true;
            (float width, Vector3[] bare, Vector3[] mounted) Sample(string id)
            {
                var d = world.Specs[id];
                var gun = d.Guns[0];
                var standard = RayLook.For(d, gun);
                var fitted = Ray(d, gun, 0, out var tint);
                float opening = fleet.OutletRadius(d, 0);
                valid &= opening > 0 && fitted.Width > 0 && fitted.Width <= opening &&
                    fitted.Profile == profile && standard.Profile == profile &&
                    fitted.Heavy == standard.Heavy && fitted.EndWidth == standard.EndWidth;
                Vector3[] Trace(RayLook look)
                {
                    frame.Begin(camera, camera.pixelRect);
                    DrawRay(frame, camera, new Vector3(40, 6, 60), new Vector3(50, 6, 60),
                        contact, 1, tint, true, true, look, .1f, FiringPose.Sustain(gun), 97);
                    return vertices.ToArray();
                }
                return (fitted.Width, Trace(standard), Trace(fitted));
            }
            var first = Sample(a);
            var second = Sample(b);
            return valid && first.bare.Length > 0 && first.bare.SequenceEqual(second.bare) &&
                first.mounted.Length == first.bare.Length && second.mounted.Length == second.bare.Length &&
                first.mounted.SequenceEqual(second.mounted) == (first.width == second.width);
        }

        internal void ProbePayloads(Camera camera, Game game)
        {
            using var frame = new CameraFrame();
            var screen = new Rect(0, 0, 1440, 900);
            camera.pixelRect = screen;
            camera.orthographicSize = 30;
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var points = (List<Vector3>)typeof(FlightMesh).GetField("positions", flags).GetValue(frame.Flight);
            var parameters = (List<Vector4>)typeof(FlightMesh).GetField("parameters", flags).GetValue(frame.Flight);
            var colors = (List<Color>)typeof(FlightMesh).GetField("colors", flags).GetValue(frame.Flight);
            var sprite = typeof(FlightMesh).GetNestedType("Sprite", BindingFlags.NonPublic);
            float vapor = Convert.ToSingle(Enum.Parse(sprite, "Vapor"));
            var from = new Vector3(40, 6, 60);
            var to = new Vector3(50, 6, 60);
            Shot Sample(string id, int slot = 0, Gun extra = null)
            {
                var d = world.Specs[id];
                return new Shot { Emitter = d, Gun = extra ?? d.Guns[slot], Slot = slot, Source = 1,
                    Origin = from, Prev = from, Pos = to, Velocity = (to - from) / World.Dt, Age = World.Dt,
                    Goal = to + Vector3.right * 20, Life = 1 };
            }

            var silhouettes = new HashSet<(int volumes, int sprites)>();
            for (int faction = 0; faction < 4; faction++)
            foreach (string unit in new[] { "commander", "silo3" })
            {
                string id = $"{faction}.{unit}";
                var hit = new Flash { Kind = "nuke", Emitter = world.Specs[id], Radius = 25,
                    Gun = new Gun { Kind = ShotKind.Nuke }, Pos = to };
                float duration = Spectacle.LargeBlastDuration(hit);
                void SampleBlast(float age)
                {
                    frame.Begin(camera, screen);
                    DrawRupture(frame, camera, hit, to, age, 1, 1, duration);
                }
                if (faction == 1)
                {
                    float glow = Convert.ToSingle(Enum.Parse(sprite, "Glow"));
                    int HotFragments(float seconds)
                    {
                        SampleBlast(seconds);
                        return parameters.Where((v, i) => v.z == glow && colors[i].a > .1f).Count() / 4;
                    }
                    int initial = HotFragments(0), early = HotFragments(.25f);
                    int opening = HotFragments(1), later = HotFragments(5);
                    Test.Check("09.01", initial == early && early >= opening && opening >= 30 && opening > 2 * later,
                        $"{id} glowing fragments at ignition, 0.25s, 1s and 5s were {initial}, {early}, {opening} and {later}.");
                }
                SampleBlast(3);
                bool Surface(FlightMesh.Shell shell) => parameters.Where((v, i) =>
                    Mathf.FloorToInt(v.z) == (int)shell && colors[i].a > .01f).Any();
                var core = points.Where((p, i) => Mathf.FloorToInt(parameters[i].z) == (int)FlightMesh.Shell.Core).ToArray();
                bool burning = core.Length > 0 && core.Max(p => p.y) - core.Min(p => p.y) > hit.Radius
                    && Surface(FlightMesh.Shell.Fire);
                // Atlas quads carry tile UVs. Only the volume vertices encode a faction.
                bool atlas = parameters.Any(v => v.z == (int)FlightMesh.Sprite.Atlas);
                bool themed = atlas == (unit == "silo3") && Surface(FlightMesh.Shell.Torus) == (faction == 3)
                    && parameters.Where(v => v.z < 0 && v.z != (int)FlightMesh.Sprite.Atlas && Mathf.FloorToInt(v.z) is not (-5 or -7))
                        .All(v => v.x == faction && v.y > 0 && (FlightMesh.Shell)Mathf.FloorToInt(v.z) is
                            FlightMesh.Shell.Core or FlightMesh.Shell.Fire or FlightMesh.Shell.Smoke or FlightMesh.Shell.Torus);
                if (unit == "silo3") silhouettes.Add((points.Count - 4 * frame.Flight.Count, frame.Flight.Count));
                SampleBlast(13);
                bool cloud = Surface(FlightMesh.Shell.Smoke) && !Surface(FlightMesh.Shell.Fire);
                SampleBlast(duration);
                Test.Check("09.01", burning && themed && cloud && points.Count == 0,
                    $"{id} fireball at 3s {burning}, faction surfaces {themed}, cloud at 13s {cloud}, vertices at {duration}s {points.Count}.");
            }

            Test.Check("09.01", silhouettes.Count == 4,
                $"Equal-radius strikes produced {silhouettes.Count} distinct geometry and particle counts at 3s.");

            // Two simultaneous detonations share the same mesh with a standard particle.
            frame.Begin(camera, screen);
            foreach (int faction in new[] { 2, 3 })
            {
                var hit = new Flash { Kind = "nuke", Emitter = world.Specs[$"{faction}.silo3"],
                    Gun = new Gun { Kind = ShotKind.Nuke }, Radius = 25, Pos = to };
                DrawRupture(frame, camera, hit, to, 3, .05f, 1, Spectacle.NukeDuration);
            }
            frame.Flight.Glow(to, 1, Ivory);
            var mixed = frame.Flight.Upload();
            var offsets = new List<Vector4>();
            mixed.GetUVs(1, offsets);
            bool valid = offsets.Count == mixed.vertexCount && offsets.Last() == Vector4.zero
                && parameters.Any(v => v.x == 2 && Mathf.FloorToInt(v.z) == (int)FlightMesh.Shell.Fire)
                && parameters.Any(v => v.x == 3 && Mathf.FloorToInt(v.z) == (int)FlightMesh.Shell.Torus);
            frame.Begin(camera, screen);
            frame.Flight.Glow(to, 1, Ivory);
            var cleared = frame.Flight.Upload();
            Test.Check("09.01", valid && cleared.vertexCount == 4 && cleared.GetIndexCount(0) == 6,
                $"Mixed faction volumes share a mesh {valid}. Next frame contains {cleared.vertexCount} glow vertices.");

            var missing = new List<string>();
            Vector3[] Trace(string id, int slot, PayloadCue expected, Gun extra = null)
            {
                var s = Sample(id, slot, extra);
                frame.Begin(camera, screen);
                DrawProjectile(camera, frame, s, to, s.Age, s.Age, 1, true, 0, -1);
                var look = Projectile(s.Emitter, s.Gun, slot);
                float Width(float end) => parameters.Where(v => v.z >= vapor && v.y == end)
                    .Select(v => Mathf.Abs(v.x)).DefaultIfEmpty().Max();
                bool plume = parameters.Where((v, i) => v.z >= vapor && colors[i].a > 0).Any();
                bool taper = expected switch
                {
                    PayloadCue.MeridianDriver => Width(0) > Width(1),
                    PayloadCue.CopperRain or PayloadCue.FoundrySiege => Width(0) < Width(1),
                    _ => true
                };
                if (look.Cue != expected || plume != (expected != PayloadCue.Standard) || !taper)
                    missing.Add($"{id}/{slot} expected {expected}, got {look.Cue}, vapor {plume}, taper {taper}");
                return points.ToArray();
            }
            var copper = Trace("0.supergun4", 0, PayloadCue.CopperRain);
            var driver = Trace("2.supergun4", 0, PayloadCue.MeridianDriver);
            var siege = Trace("0.bastion4", 0, PayloadCue.FoundrySiege);
            Trace("0.bastion4", 1, PayloadCue.Standard);
            Trace("0.bastion4", 2, PayloadCue.Standard);
            Trace("0.breakwater4", 0, PayloadCue.Breakwater);
            Trace("0.battleship3", 0, PayloadCue.Broadside);
            Trace("0.battleship3", 3, PayloadCue.Broadside);
            Trace("1.battleship3", 0, PayloadCue.Standard);
            Trace("1.walker4", 0, PayloadCue.EstuarySalvo);
            Trace("2.arty1", 0, PayloadCue.Standard);
            Trace("3.gunship4", 0, PayloadCue.Corrosive);
            Trace("3.walker4", 0, PayloadCue.Caldera);
            Trace("3.behemoth4", 1, PayloadCue.Furnace);
            Trace("3.behemoth4", 2, PayloadCue.Standard);
            var pod = Trace("3.arty1", 0, PayloadCue.Corrosive);
            var acid = Trace("3.heavy3", 0, PayloadCue.Corrosive);
            var mortar = Trace("3.howitzer3", 0, PayloadCue.Standard);
            bool upgrades = true;
            foreach (var d in world.Specs.Values.Where(d => d.Role == Role.Commander))
            {
                Trace(d.Id, 0, PayloadCue.Overcharge, world.ProbeOvercharge);
                var unit = new Unit { Def = d, Enhancements = { Enhancement.Torpedo, Enhancement.Missile, Enhancement.Special } };
                int slot = d.Guns.Length;
                Gun first = world.ProbeCommanderGun(unit, slot), second = world.ProbeCommanderGun(unit, slot + 1);
                upgrades &= first?.Kind == ShotKind.Torpedo && Projectile(d, first, slot).Impact.Style == ImpactStyle.Spray &&
                    second?.Kind == ShotKind.Tactical && Projectile(d, second, slot + 1).Impact.Style == ImpactStyle.Eruption;
                if (d.Faction == 3)
                {
                    var third = world.ProbeCommanderGun(unit, slot + 2);
                    upgrades &= third?.Kind == ShotKind.Beam && third.Salvo == 2 && Ray(d, third, slot + 2, out _).Profile == RayLook.Shape.Focus;
                }
            }
            bool artillery = !copper.SequenceEqual(driver) && !siege.SequenceEqual(mortar);
            bool chemical = !pod.SequenceEqual(acid) && !pod.SequenceEqual(mortar);
            Test.Check("09.01 10.05", missing.Count == 0 && artillery && chemical,
                $"Zoom 30 distinguishes siege trails {artillery} and pod, corrosive and conventional shells {chemical}." +
                (missing.Count == 0 ? "" : $" Incorrect payloads on {string.Join(", ", missing)}."));

            ProjectileLook Round(string id, int slot) => Projectile(world.Specs[id], world.Specs[id].Guns[slot], slot);
            var screenTorpedo = Round("1.carrier4", 1);
            var heavyTorpedo = Round("0.breakwater4", 1);
            var walkerTorpedo = Round("1.walker4", 2);
            bool heavy = heavyTorpedo.Cue == PayloadCue.HeavyTorpedo && walkerTorpedo.Cue == heavyTorpedo.Cue &&
                walkerTorpedo.Form.Shape == heavyTorpedo.Form.Shape && walkerTorpedo.Form.Cap == heavyTorpedo.Form.Cap &&
                walkerTorpedo.Trail == heavyTorpedo.Trail && walkerTorpedo.Impact.Style == heavyTorpedo.Impact.Style;
            bool naval = screenTorpedo.Cue == PayloadCue.HiveScreen && screenTorpedo.Form.Shape != heavyTorpedo.Form.Shape &&
                Round("1.carrier4", 0).Impact.Style == ImpactStyle.Flak && Round("1.carrier4", 2).Impact.Style == ImpactStyle.Spray;
            Test.Check("09.01 10.05", heavy && naval && upgrades,
                $"Heavy torpedo designs match {heavy}. The carrier has distinct screening, air defense and countermeasures {naval}. Commander upgrades match their mounted effects {upgrades}.");

            Vector3[] Beam(string id, int slot = 0, float age = .1f, float? contact = null)
            {
                var d = world.Specs[id];
                var gun = d.Guns[slot];
                var look = Ray(d, gun, slot, out var tint);
                frame.Begin(camera, screen);
                DrawRay(frame, camera, from, to, contact, 1, tint, true, true, look, age, FiringPose.Sustain(gun), 97);
                return points.ToArray();
            }
            var sweep = Beam("2.ark4");
            bool motion = !sweep.SequenceEqual(Beam("2.ark4", age: .22f));
            var spine = Round("3.behemoth4", 0);
            var dart = Round("2.arty1", 0);
            bool models = world.Specs["3.behemoth4"].Guns[0].Kind == ShotKind.Bolt &&
                spine.Form.Shape == FlightShape.Spine && dart.Form.Shape == FlightShape.Dart &&
                Round("0.commander", 0).Form.Shape == FlightShape.Sleeve &&
                Projectile(world.Specs["0.commander"], world.ProbeOvercharge, 0).Form.Shape == FlightShape.Capacitor;
            foreach (string id in new[] { "3.aa3", "3.fighter3" })
            {
                var d = world.Specs[id];
                var g = d.Guns[1];
                var ray = Ray(d, g, 1, out _);
                models &= g.Kind == ShotKind.Beam && g.Salvo == (id == "3.aa3" ? 1 : 2) && ray.Impact.Cue == PayloadCue.Corrosive &&
                    ray.Impact.Style == ImpactStyle.Aerosol;
            }
            Test.Check("09.01", models && Round("0.tank1", 0).Impact.Style == ImpactStyle.Sparks &&
                Round("0.aa1", 0).Impact.Style == ImpactStyle.Ricochet && Round("0.tank2", 0).Impact.Style == ImpactStyle.Ricochet,
                $"Current firing profiles match unit roles {models}. Crawler {spine.Form.Shape}, observer {dart.Form.Shape}.");
            bool optics = SharedOptics(camera, frame, points, "2.ark4", "2.flyingcarrier4", RayLook.Shape.Sweep, null) &&
                          SharedOptics(camera, frame, points, "2.commander", "2.frigate1", RayLook.Shape.Focus, null) &&
                          !sweep.SequenceEqual(Beam("2.ark4", 1)) &&
                          !Beam("2.heavy3").SequenceEqual(Beam("2.heavy2")) && !Beam("2.fighter3").SequenceEqual(Beam("2.aa2"));
            Test.Check("09.01 10.05", motion && optics,
                $"Zoom 30 preserves shared and distinct beam profiles {optics}. Moving optics follow the active unit profiles {motion}.");

            game.W = world;
            game.Alpha = .75f;
            world.Step(null);
            for (int i = 0; i <= FlightLimit; i++) world.Shots.Add(Sample("0.tank1"));
            var shell = Sample("2.supergun4");
            var form = Projectile(shell.Emitter, shell.Gun, shell.Slot).Form;
            fleet.ProbeHead(form);
            world.Shots.Add(shell);
            world.Shots.Add(Sample("0.missile2"));
            world.Shots.Add(Sample("0.silo3"));
            world.Shots.Add(Sample("0.antinuke3"));
            frame.Begin(camera, screen);
            DrawEffects(game, camera, 1, frame);
            bool visible = fleet.ProbeHead(form) != default;
            camera.orthographicSize = 180;
            frame.Begin(camera, screen);
            DrawEffects(game, camera, 0, frame);
            var canvas = typeof(SignalCanvas).GetField("mesh", flags).GetValue(frame.Canvas);
            var ink = (List<Color32>)typeof(SignalMesh).GetField("colors", flags).GetValue(canvas);
            bool warnings = new[] { Coral, Gold, Teal }.All(c => ink.Contains((Color32)Opacity(c, .93f)));
            Test.Check("09.01 17.04", visible && warnings,
                $"Beyond the ordinary flight budget the siege shell rendered {visible} and all three strategic markers remained visible {warnings}.");
            game.W = null;
        }

        internal void ProbeOrdnance(Camera camera, Shot live)
        {
            using var frame = new CameraFrame();
            camera.orthographicSize = Mathf.Min(12, .0015f * Mathf.Max(1, camera.pixelHeight));
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var vertices = (List<Vector3>)typeof(FlightMesh).GetField("positions", flags).GetValue(frame.Flight);
            var colors = (List<Color>)typeof(FlightMesh).GetField("colors", flags).GetValue(frame.Flight);
            int before = world.Checksum();
            var invalid = new List<string>();
            var unstable = new List<string>();
            var geometry = new Dictionary<ProjectileForm, Vector3[]>();
            var samples = new Dictionary<(string, int), (Mesh body, Vector3[] points, Color[] tint)>();
            void Draw(Spec emitter, Gun gun, int slot, Shot round = null)
            {
                frame.Begin(camera, new Rect(0, 0, 800, 800));
                Mesh body = null;
                bool valid;
                if (gun.Kind is ShotKind.Beam or ShotKind.Disruptor or ShotKind.Tractor)
                {
                    var look = Ray(emitter, gun, slot, out Color tint);
                    DrawRay(frame, camera, live.Prev, live.Pos, .2f, 1, tint, true, true, look, live.Age,
                        FiringPose.Sustain(gun), 97 * live.Source);
                    valid = vertices.Count > 0 && colors.Any(c => c.a > 0);
                }
                else
                {
                    round ??= new Shot { Emitter = emitter, Gun = gun, Slot = slot, Source = live.Source,
                        Pos = live.Pos, Prev = live.Prev, Origin = live.Origin, Velocity = live.Velocity,
                        Goal = live.Goal, Age = live.Age, Life = live.Life };
                    DrawProjectile(camera, frame, round, round.Pos, round.Age, round.Age, 1, true, 0, -1);
                    var look = Projectile(emitter, gun, slot);
                    body = fleet.ProbeFlightBody(look.Form);
                    if (!geometry.TryGetValue(look.Form, out var points))
                        geometry[look.Form] = points = Fleet.ProbeFlightPoints(look.Form);
                    valid = body != null && body.vertexCount > 0 && look.Radius > 0 && look.Length > 0 &&
                        points.Length > 0 && points.All(p => p.sqrMagnitude < float.MaxValue);
                }
                string id = emitter?.Id ?? "unknown";
                if (!valid || vertices.Any(v => !(v.sqrMagnitude < float.MaxValue))) invalid.Add($"{id}/{slot}");
                if (emitter != null && samples.TryGetValue((id, slot), out var prior) &&
                    (prior.body != body || !prior.points.SequenceEqual(vertices) || !prior.tint.SequenceEqual(colors)))
                    unstable.Add($"{id}/{slot}");
                samples[(id, slot)] = (body, vertices.ToArray(), colors.ToArray());
            }
            foreach (Spec d in world.Specs.Values)
                for (int i = 0; i < d.Guns.Length; i++)
                {
                    Shot round = d == live.Emitter && i == live.Slot ? live : null;
                    Draw(d, d.Guns[i], i, round);
                    Draw(d, d.Guns[i], i, round);
                }
            int mounts = samples.Count;
            Vector3[] Body(string id, int slot = 0)
            {
                var emitter = world.Specs[id];
                return geometry[Projectile(emitter, emitter.Guns[slot], slot).Form];
            }

            bool shared = samples[("0.aa3", 0)].body == samples[("0.aaturret3", 0)].body &&
                          samples[("1.aa2", 0)].body == samples[("1.fighter2", 0)].body;
            bool distinct = !Body("0.tank1").SequenceEqual(Body("0.heavy3")) &&
                            !Body("0.bomber1").SequenceEqual(Body("0.navalbomber2")) &&
                            !Body("1.heavy3").SequenceEqual(Body("1.heavy3", 1));
            bool focus = SharedOptics(camera, frame, vertices, "2.commander", "2.frigate1", RayLook.Shape.Focus, .2f);
            bool pulse = SharedOptics(camera, frame, vertices, "2.heavy2", "2.destroyer2", RayLook.Shape.Sweep, .2f);
            bool sweep = SharedOptics(camera, frame, vertices, "2.ark4", "2.flyingcarrier4", RayLook.Shape.Sweep, .2f);
            bool differentRays = !samples[("2.fighter3", 0)].points.SequenceEqual(samples[("2.ark4", 0)].points) &&
                                 !samples[("2.turret1", 0)].points.SequenceEqual(samples[("2.turret2", 0)].points);
            Test.Check("09.01 10.05", shared && distinct && focus && pulse && sweep && differentRays,
                $"Shared missile meshes {shared}, distinct bolt, bomb and rocket shapes {distinct}. Shared focus {focus}, pulse {pulse} and sweep {sweep}, distinct beam roles {differentRays}.");
            Draw(null, live.Gun, live.Slot);
            Draw(null, world.Specs["2.ark4"].Guns[0], 0);
            var bolt = samples[(live.Emitter.Id, live.Slot)];
            Draw(live.Emitter, live.Gun, live.Slot, live);
            var repeated = samples[(live.Emitter.Id, live.Slot)];
            bool stable = bolt.body == repeated.body && bolt.points.SequenceEqual(repeated.points) && bolt.tint.SequenceEqual(repeated.tint);
            bool unchanged = before == world.Checksum();
            Test.Check("09.01", invalid.Count == 0 && unstable.Count == 0 && stable && unchanged,
                $"Drew {mounts} stock mounts and two unknown emitters. Repeated live bolt matched {stable}, simulation unchanged {unchanged}." +
                (invalid.Count == 0 ? "" : $" Invalid outputs from {string.Join(", ", invalid)}.") +
                (unstable.Count == 0 ? "" : $" Unstable outputs from {string.Join(", ", unstable)}."));

            bool Different(string a, string b, int slot = 0)
            {
                var first = samples[(a, 0)];
                var second = samples[(b, slot)];
                return first.body != second.body || !first.points.SequenceEqual(second.points) || !first.tint.SequenceEqual(second.tint);
            }
            bool bolts = Different("0.tank1", "0.heavy3") && Different("0.heavy3", "0.bastion4", 1);
            bool shells = Different("0.frigate1", "0.supergun4"), bombs = Different("0.bomber1", "0.navalbomber2");
            bool rockets = Different("1.fighter1", "1.heavy3"), slots = Different("1.heavy3", "1.heavy3", 1);
            bool beams = Different("2.fighter3", "2.ark4");
            Test.Check("09.01 10.05", bolts && shells && bombs && rockets && slots && beams,
                $"Distinct flight models or effects on the same path. Bolts {bolts}, shells {shells}, bombs {bombs}, rockets {rockets}, dual rocket mounts {slots}, beams {beams}.");
        }

        internal void ProbeTrails(Camera camera)
        {
            using var frame = new CameraFrame();
            var view = new Rect(0, 0, 800, 800);
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var vertices = (List<Vector3>)typeof(FlightMesh).GetField("positions", flags).GetValue(frame.Flight);
            var colors = (List<Color>)typeof(FlightMesh).GetField("colors", flags).GetValue(frame.Flight);
            var parameters = (List<Vector4>)typeof(FlightMesh).GetField("parameters", flags).GetValue(frame.Flight);
            // Detached bubbles can rise ahead of the wake. Follow the ribbon itself.
            int[] Ribbon() => Enumerable.Range(0, vertices.Count)
                .Where(i => parameters[i].z == (int)FlightMesh.Sprite.Wake).ToArray();
            var start = new Vector3(43, -.4f, 60);
            var corner = start + Vector3.right * 4;
            var shot = new Shot { Gun = new Gun { Kind = ShotKind.Torpedo }, Origin = start, Prev = start,
                Age = World.Dt, Velocity = Vector3.right * 40, Life = 3 };
            void Show(float clock, Vector3 head, float final = -1)
            {
                frame.Begin(camera, view);
                BeginFlightTrails(0, clock);
                DrawProjectile(camera, frame, shot, head, clock, clock, 1, true, 0, final);
                DrawWakes(camera, frame, clock, 0, 1);
            }
            Show(World.Dt, corner);
            var ribbon = Ribbon();
            int count = ribbon.Length;
            Vector3 First() => (vertices[ribbon[0]] + vertices[ribbon[1]]) * .5f;
            Vector3 Last() => (vertices[ribbon[^1]] + vertices[ribbon[^2]]) * .5f;
            bool first = count >= 4 && Xz(First()) == Xz(start) && Xz(Last()) == Xz(corner);
            float opacity = first ? colors[ribbon[0]].a : 0;
            Show(World.Dt, corner);
            bool single = Ribbon().Length == count;
            shot.Prev = corner;
            shot.Age = 2 * World.Dt;
            shot.Velocity = Vector3.forward * 40;
            var end = corner + Vector3.forward * 4;
            Show(shot.Age, end);
            ribbon = Ribbon();
            bool turned = first && ribbon.Length > count && Xz(First()) == Xz(start) && Xz(Last()) == Xz(end)
                && Xz((vertices[ribbon[count - 1]] + vertices[ribbon[count - 2]]) * .5f) == Xz(corner);
            shot.Prev = end;
            shot.Age += World.Dt;
            shot.Dead = true;
            var contact = end + Vector3.forward + Vector3.up;
            Show(2 * World.Dt + ContactTime, contact, 1);
            frame.Begin(camera, view);
            DrawWakes(camera, frame, .55f, 0, 1);
            ribbon = Ribbon();
            bool lingering = ribbon.Length >= 4 && Xz(First()) == Xz(start) && Xz(Last()) == Xz(contact)
                && colors[ribbon[0]].a > 0 && colors[ribbon[0]].a < opacity;
            frame.Begin(camera, view);
            DrawWakes(camera, frame, 1.5f, 0, 1);
            Test.Check("09.06", single && turned && lingering && vertices.Count == 0 && TrailsFor(frame).Wakes.Count == 0,
                $"Torpedo wake retained its first leg after turning {turned}, single emission across views {single}, faded after contact {lingering}, expired to {vertices.Count} vertices.");
            camera.orthographicSize = .02f * Mathf.Max(1, camera.pixelHeight);
            shot = new Shot { Gun = new Gun { Kind = ShotKind.Rocket }, Origin = start, Prev = corner,
                Age = .3f, Velocity = Vector3.forward * 40, Life = 3 };
            Show(shot.Age, end);
            var exhaust = TrailsFor(frame).Exhausts;
            int emitted = exhaust.Count;
            Show(shot.Age, end);
            bool once = emitted > 0 && emitted == exhaust.Count;
            shot.Dead = true;
            DrawExhaust(camera, frame, .4f, 0);
            int live = exhaust.Count;
            BeginFlightTrails(0, 0);
            Test.Check("09.01", once && live > 0 && exhaust.Count == 0,
                $"Rocket first seen in flight shed {emitted} puffs without a visible launcher. {live} remained after removal. Rewind left {exhaust.Count}.");

            camera.orthographicSize = 180;
            var canvas = typeof(SignalCanvas).GetField("mesh", flags).GetValue(frame.Canvas);
            var ink = (List<Color32>)typeof(SignalMesh).GetField("colors", flags).GetValue(canvas);
            float DotRadius(float damage, ShotKind kind = ShotKind.Bolt, float detail = 0, float final = -1)
            {
                var round = new Shot { Gun = new Gun { Kind = kind }, Damage = damage, Origin = start, Prev = start,
                    Pos = corner, Velocity = Vector3.right * 40, Age = World.Dt, Life = 3 };
                frame.Begin(camera, view);
                DrawProjectile(camera, frame, round, corner, World.Dt, World.Dt, detail, true, 0, final);
                if (ink.Count == 0) return 0;
                if (!ink.Contains((Color32)Color.yellow)) return -1;
                var center = frame.Canvas.Project(corner);
                return frame.Canvas.OverviewPositions().Max(p => Vector2.Distance(p, center));
            }
            float light = DotRadius(10), medium = DotRadius(100), heavy = DotRadius(1000);
            Test.Check("01.03 09.01", light > 0 && light < medium && medium < heavy && heavy < DotRadius(10000) &&
                DotRadius(100, ShotKind.Torpedo) > 0 && DotRadius(100, detail: 1) == 0 && DotRadius(100, final: 1) == 0,
                $"Strategic yellow dot radii for 10/100/1000 damage were {light:F2}/{medium:F2}/{heavy:F2} including outlines.");

            bool Marker(string id, Color expected, string effect = null)
            {
                var emitter = world.Specs[id];
                var gun = emitter.Guns[0];
                if (effect != null) gun = new Gun { Kind = gun.Kind, Effect = effect };
                var origin = new Vector3(43, 6, 60);
                var missile = new Shot { Emitter = emitter, Gun = gun, Origin = origin, Prev = origin,
                    Pos = origin + Vector3.right * 5, Velocity = Vector3.right * 50, Age = World.Dt, Life = 3 };
                frame.Begin(camera, view);
                DrawProjectile(camera, frame, missile, missile.Pos, World.Dt, World.Dt, 0, true, 0, -1);
                if (!ink.Contains((Color32)Opacity(expected, .93f))) return false;
                if (gun.Kind != ShotKind.Nuke) return ink.Contains((Color32)Color.yellow);
                var center = frame.Canvas.Project(missile.Pos);
                var points = frame.Canvas.OverviewPositions();
                return !ink.Contains((Color32)Color.yellow) && points.Count(p =>
                    Mathf.Abs(Vector2.Distance(p, center) - 11 * .77f) < .01f) == 24;
            }
            bool tactical = Marker("0.missile2", Coral), nuke = Marker("0.silo3", Gold), intercept = Marker("0.antinuke3", Teal);
            bool custom = Marker("0.silo3", Color.blue, "mod:flight-test.blue");
            Test.Check("01.04 17.04 17.05", tactical && nuke && intercept && custom,
                $"Strategic icons at map zoom. Coral tactical {tactical}, gold nuclear {nuke}, teal interceptor {intercept}, custom blue {custom}.");
        }

        internal static bool ProbeFlight(Shot shot, Vector3 contact)
        {
            Vector3 tip = shot.Origin + new Vector3(2, .18f, .35f);
            bool free = shot.Launch.HasValue;
            if (free && shot.Dead) contact = shot.Pos;
            var outlet = new Fleet.Outlet(0, tip, free ? (contact - tip).normalized : Vector3.right);
            var path = new FlightPath(shot, outlet, 0, 1, 1);
            if (free != path.Launch.HasValue) return false;
            float duration = free ? (shot.Dead ? shot.ContactSeconds : shot.Launch.Value.AimTime) :
                shot.Dead ? ContactTime : .4f;
            Vector3 At(float t) => free ? path.Launch.Value.Position(tip, t) :
                path.Sample(shot.Dead ? Vector3.Lerp(shot.Origin, contact, t / duration) :
                shot.Origin + shot.Velocity * t, t);
            Vector3 p = At(0);
            if (Vector3.Distance(p, tip) > .0001f ||
                Vector3.Dot((At(.0005f) - p).normalized, outlet.Direction) < .9999f) return false;
            for (int i = 1; i <= 80; ++i)
            {
                Vector3 next = At(i * duration / 80);
                if (!(next.x > p.x)) return false;
                p = next;
            }
            Vector3 end = shot.Dead || free ? contact : shot.Origin + shot.Velocity * duration;
            return Vector3.Distance(p, end) < .0001f;
        }
    }
}
