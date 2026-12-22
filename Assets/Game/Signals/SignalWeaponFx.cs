using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        enum FxStage { Charge, Muzzle, Flight, Impact }
        enum StrikeSurface { Hull, Ground, Water, Air, Submerged }

        // Sampling the presentation clock lets the guide replay a shot at any
        // point on the timeline without stepping a particle simulation.
        readonly struct WeaponFx
        {
            readonly FlightMesh mesh;
            readonly FlightLights lights;
            readonly float opacity;
            public readonly Spec Spec;
            public readonly Gun Gun;
            public readonly PayloadCue Cue;
            public readonly StrikeSurface Surface;
            public readonly FxStage Stage;
            public readonly Vector3 Start, End, Axis;
            public readonly Color Tint;
            public readonly float Pixel, Size, Age, T, Strength, Floor;
            public readonly int Seed;
            public bool Water => Surface is StrikeSurface.Water or StrikeSurface.Submerged;

            public WeaponFx(CameraFrame frame, Spec spec, Gun gun, FxStage stage, StrikeSurface surface,
                Vector3 start, Vector3 end, Vector3 axis, Color tint, int seed, float pixel, float size,
                float age, float t, float opacity, float floor)
            {
                mesh = surface == StrikeSurface.Submerged ? frame.Submerged : frame.Flight;
                lights = frame.Lights;
                this.opacity = opacity;
                Spec = spec;
                Gun = gun;
                Cue = ProjectileLook.CueFor(spec, gun);
                Surface = surface;
                Stage = stage;
                Start = start;
                End = end;
                Axis = axis.sqrMagnitude > .00001f ? axis.normalized : Vector3.forward;
                Tint = tint;
                Seed = seed;
                Pixel = pixel;
                // Rapid fire and linked barrels overlap. Reserve the brightest
                // exposure for charged rounds and single strategic detonations.
                Strength = Cue switch
                {
                    PayloadCue.Overcharge or PayloadCue.Breakwater or PayloadCue.MeridianDriver => .84f,
                    _ => gun.Kind switch
                    {
                        ShotKind.AntiMissile => .49f,
                        ShotKind.AntiTorpedo => .54f,
                        ShotKind.Bolt => .58f,
                        ShotKind.Rocket => gun.Hits == Targets.Air ? .51f : .65f,
                        ShotKind.Shell => gun.Battery ? .78f : .66f,
                        ShotKind.Beam => gun.Sweeping ? .76f : .68f,
                        ShotKind.Disruptor => .71f,
                        ShotKind.Tractor => .62f,
                        ShotKind.Torpedo => .68f,
                        ShotKind.Bomb => .71f,
                        ShotKind.Tactical => .77f,
                        ShotKind.AntiNuke => .74f,
                        ShotKind.Nuke => .82f,
                        _ => .6f
                    }
                };
                Size = Mathf.Max(size, pixel * 4);
                Age = age;
                T = Mathf.Clamp01(t);
                Floor = floor;
            }

            public float Random(int index) => Hash01(Seed, index);
            Color Ink(Color c, float alpha) => Opacity(c, Mathf.Clamp01(alpha * opacity));

            public void Sprite(Motif kind, Vector3 p, float radius, Color tint, float alpha,
                float angle = 0, float aspect = 1) =>
                mesh.Particle(kind, p, radius, Ink(tint, alpha), angle, aspect);

            public void Strip(Motif kind, Vector3 from, Vector3 to, float startRadius, float endRadius,
                Color tint, float a, float b)
            {
                // Preserve the taper but give a luminous filament a sample at combat zoom.
                if (kind is Motif.Tracer or Motif.Fork or Motif.Filament)
                {
                    float width = Mathf.Max(startRadius, endRadius);
                    float gain = width > 0 ? Mathf.Max(1, 1.25f * Pixel / width) : 1;
                    startRadius *= gain;
                    endRadius *= gain;
                }
                mesh.Strip(kind, from, to, startRadius, endRadius, Ink(tint, a), Ink(tint, b));
            }

            public void Light(Vector3 point, Color tint, float radius, float intensity) =>
                lights.Add(point, tint, radius, intensity * opacity * (Water ? .56f : 1));

            public void Wake(Vector3 from, Vector3 to, float startRadius, float endRadius, Color c, float a, float b) =>
                mesh.Wake(from, to, startRadius, endRadius, Ink(c, a), Ink(c, b));
        }

        void WeaponEffect(CameraFrame frame, Camera camera, Spec spec, Gun gun, int slot, FxStage stage,
            Vector3 point, Vector3 axis, int seed, float age, float t, float opacity = 1, Vector3 end = default,
            float radius = 0, StrikeSurface surface = StrikeSurface.Hull, float ground = 0)
        {
            if (opacity <= .03f || gun == null || spec == null || spec.Debris) return;
            var mesh = surface == StrikeSurface.Submerged ? frame.Submerged : frame.Flight;
            if (mesh.Count >= 6144 && gun.Kind != ShotKind.Nuke) return;
            float pixel = 2 * camera.orthographicSize / Mathf.Max(1, camera.pixelHeight);
            float size = radius > 0 ? radius : .54f + 1.12f * Spectacle.Force(gun, spec);
            if (frame == guideFrame && !(stage == FxStage.Impact && gun.Kind == ShotKind.Nuke))
                size = radius > 0 ? Mathf.Clamp(size, .18f * guideSpan, .36f * guideSpan) : .18f * guideSpan;
            if (gun.Linked) opacity /= Mathf.Sqrt(Mathf.Max(1, gun.Barrels));
            var f = new WeaponFx(frame, spec, gun, stage, surface, point, end, axis, ShotTint(spec, gun, slot),
                seed, pixel, size, age, t, opacity, Mathf.Max(0, ground));
            if (stage == FxStage.Impact && f.Water &&
                gun.Kind is ShotKind.Bolt or ShotKind.Shell or ShotKind.Rocket or ShotKind.Bomb or ShotKind.Tactical)
            {
                TorpedoColumn(f);
                return;
            }
            switch (gun.Kind)
            {
                case ShotKind.Bolt: BoltFx(f); break;
                case ShotKind.Shell: ShellFx(f); break;
                case ShotKind.Rocket: RocketFx(f); break;
                case ShotKind.Torpedo: TorpedoFx(f); break;
                case ShotKind.Bomb: BombFx(f); break;
                case ShotKind.Beam: BeamFx(f); break;
                case ShotKind.Disruptor: DisruptorFx(f); break;
                case ShotKind.Tractor: TractorFx(f); break;
                case ShotKind.Tactical: TacticalFx(f); break;
                case ShotKind.Nuke: NukeFx(f); break;
                case ShotKind.AntiMissile: AntiMissileFx(f); break;
                case ShotKind.AntiTorpedo: AntiTorpedoFx(f); break;
                case ShotKind.AntiNuke: AntiNukeFx(f); break;
            }
        }

        void MuzzleEffect(CameraFrame frame, Camera camera, Spec spec, Gun gun, int slot,
            Vector3 point, Vector3 axis, int seed, float age, float detail)
        {
            float duration = WeaponTiming.MuzzleTime(gun.Kind);
            if (age >= duration) return;
            float charge = WeaponTiming.ChargeTime(spec, gun);
            if (age < -charge) return;
            bool charging = age < 0;
            float t = charging ? 1 + age / charge : age / duration;
            WeaponEffect(frame, camera, spec, gun, slot, charging ? FxStage.Charge : FxStage.Muzzle,
                point, axis, seed, age, t, detail, surface: point.y < 0 && spec.Layer is Layer.Naval or Layer.Sub
                    ? StrikeSurface.Submerged : StrikeSurface.Hull);
        }

        void DrawPriming(Game game, CameraFrame frame, Camera camera, float clock, float detail)
        {
            if (fleet == null || detail <= .03f || world.Winner >= 0) return;
            // Fleet only attaches ports on visible models in this camera. Observe the
            // actual reload, aim and intercept state without scheduling any shots.
            foreach (var (id, slot) in fleet.WeaponOutlets)
            {
                if (slot < 0) continue;
                Unit unit = world.Get(id);
                if (unit == null || !unit.Powered || unit.Paused || unit.Stance == 2 || slot >= unit.Mounts.Length) continue;
                var mount = unit.Mounts[slot];
                if (mount == null || mount.DisabledUntil > world.Tick || mount.Fired == world.Tick - 1) continue;
                Gun gun = world.CombatGunAt(unit, slot);
                if (gun == null) continue;
                bool targeting = unit.Owner == game.Local && selectedIds.Contains(id);
                float delay = (Mathf.Ceil((mount.Cooldown - .001f) / World.Dt) - game.Alpha) * World.Dt;
                if (unit.Role == Role.Commander && slot == 0 && (targeting && game.Tool == ActionKind.Overcharge ||
                    unit.AutoCharge && unit.Target != 0 && unit.Cooldown <= WeaponTiming.MaxCharge))
                {
                    gun = world.OverchargeGun;
                    delay = unit.Cooldown;
                }
                else if (gun.Kind == ShotKind.Nuke)
                {
                    int tick = world.NextNukeLaunch(unit);
                    if (tick < 0) continue;
                    delay = tick * World.Dt - clock;
                }
                else if (gun.Kind is ShotKind.AntiMissile or ShotKind.AntiTorpedo or ShotKind.AntiNuke)
                {
                    if (mount.InterceptPose.Tick != world.Tick - 1) continue;
                }
                else if (gun.Kind == ShotKind.Tactical)
                {
                    if (unit.Ammo <= 0) continue;
                    if (unit.First?.Kind == ActionKind.Coordinate) delay = unit.First.Started * World.Dt - clock;
                    else if (!targeting || game.Tool != ActionKind.Missile) continue;
                }
                else
                {
                    if (mount.Target == 0 && mount.Burst == 0 && unit.First?.Kind is not (ActionKind.Ground or ActionKind.Coordinate)) continue;
                    if (gun.TracksBeam && mount.BeamEnd.HasValue) continue;
                    if (gun.Stationary && unit.Velocity.sqrMagnitude > .25f) continue;
                    if (mount.BraceStart >= 0) delay = Mathf.Max(delay, (mount.BraceStart + 6) * World.Dt - clock);
                    if (unit.First?.Kind == ActionKind.Coordinate) delay = Mathf.Max(delay, unit.First.Started * World.Dt - clock);
                }
                // A ready mount can spend seconds slewing or waiting for orders.
                // Don't freeze a full charge on it while the cooldown is idle.
                if (delay <= 0 || delay > WeaponTiming.MaxCharge) continue;
                int barrels = Mathf.Clamp(gun.Barrels, 1, 8);
                int count = gun.Linked ? barrels : 1;
                for (int i = 0; i < count; i++)
                {
                    int barrel = gun.Linked ? i : mount.Sequence % barrels;
                    if (!fleet.TryEffectOutlet(id, slot, barrel, out var port)) continue;
                    MuzzleEffect(frame, camera, unit.Def, gun, slot, port.Point, port.Direction,
                        id * 97 + slot * 17 + barrel, -delay, detail);
                }
            }
        }

        // The first frame owns the ejection point. A tank driving away or turning
        // its turret should leave its propellant cloud behind.
        readonly Dictionary<(int source, int slot, int barrel, int tick), Fleet.Outlet> launches = new();
        readonly Queue<(int source, int slot, int barrel, int tick)> launchOrder = new();

        void DrawMuzzleBurst(CameraFrame frame, Camera camera, in Flash flash, float age, float detail, int viewer)
        {
            if (detail <= .03f || flash.Gun == null || fleet == null ||
                age >= WeaponTiming.MuzzleTime(flash.Gun.Kind)) return;
            var key = (flash.Source, flash.Slot, flash.Barrel, flash.Tick);
            if (flash.Kind == "beam" || !launches.TryGetValue(key, out var port))
            {
                if (!fleet.TryEffectOutlet(flash.Source, flash.Slot, flash.Barrel, out port)) return;
                if (flash.Kind != "beam")
                {
                    if (age > World.Dt * 2) return;
                    if (launchOrder.Count >= 512) launches.Remove(launchOrder.Dequeue());
                    launches.Add(key, port);
                    launchOrder.Enqueue(key);
                }
            }
            if (!frame.Canvas.InView(port.Point, 8) || !Friendly(viewer, flash.Owner) && !world.Lit(viewer, Xz(port.Point))) return;
            int seed = (flash.Source * 97 + flash.Slot * 17 + flash.Barrel + flash.Tick * 59) & 65535;
            MuzzleEffect(frame, camera, flash.Emitter, flash.Gun, flash.Slot, port.Point, port.Direction, seed, age, detail);
        }
    }
}
