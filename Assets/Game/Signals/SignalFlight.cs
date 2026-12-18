using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        internal const float ContactTime = .083f;
        internal static float ContactDelay(Shot shot) => shot.Launch.HasValue ? shot.ContactSeconds : ContactTime;
        const float PlumeLife = .58f;
        ConditionalWeakTable<Shot, FlightPath> paths = new ConditionalWeakTable<Shot, FlightPath>();
        readonly List<FlightPath> smoke = new List<FlightPath>(64);

        int trailViewer;
        float trailClock;

        void BeginFlightTrails(int viewer, float clock)
        {
            if (trailViewer != viewer || clock < trailClock)
            {
                paths = new ConditionalWeakTable<Shot, FlightPath>();
                smoke.Clear();
                exhaust.Clear();
                wakes.Clear();
            }
            trailViewer = viewer;
            trailClock = clock;
        }

        sealed class FlightPath
        {
            public readonly GunBlast Blast;
            public readonly Fleet.Outlet Port;
            public readonly ShotKind Kind;
            public readonly Color Tint;
            public readonly bool Heavy;
            public readonly int Seed, Owner, Source, Fired;
            public float NextPuff;
            readonly bool instant;
            public readonly float Born, Scale, Force;
            readonly Vector3 origin;
            readonly float join;
            public readonly FreeFlight? Launch;
            public readonly float MuzzleTime;
            readonly Vector3[] history;
            int saved = -1, oldest;

            public FlightPath(Shot shot, Fleet.Outlet port, float clock, int tick, float scale, bool aligned = true, Color tint = default)
            {
                Port = port;
                Kind = shot.Gun.Kind;
                Blast = GunBlast.For(shot, scale);
                Tint = tint;
                Heavy = ProjectileLook.Heavy(shot.Emitter, shot.Gun);
                Force = Spectacle.Force(shot.Gun, shot.Emitter);
                Owner = shot.Owner;
                Source = shot.Source;
                Fired = tick - 1;
                instant = shot.Dead;
                Seed = (shot.Source * 97 + tick * 59 + shot.Slot * 17) & 65535;
                Born = clock;
                Scale = scale;
                origin = shot.Origin;
                if (shot.Launch is FreeFlight launch)
                {
                    // Fit the path from the visible barrel to the same predicted contact.
                    float time = instant ? shot.ContactSeconds : launch.AimTime;
                    if (aligned && time > .0001f)
                    {
                        Vector3 velocity = launch.Velocity + (origin - port.Point) / time;
                        // Point-blank contacts can occur behind the visible muzzle.
                        if (Vector3.Dot(velocity, launch.Velocity) > 0f)
                        {
                            if (shot.Gun.DirectProjectile)
                            {
                                // Account for travel inside the barrel without slowing nearby shots.
                                float ratio = velocity.magnitude / launch.Velocity.magnitude;
                                MuzzleTime = time * (1f - ratio);
                                velocity /= ratio;
                            }
                            Launch = new FreeFlight(velocity, launch.Gravity, time - MuzzleTime);
                        }
                    }
                    return;
                }
                history = new Vector3[5];
                if (!aligned) return;
                float speed = Mathf.Max(1, shot.Velocity.magnitude);
                float offset = Vector3.Distance(port.Point, origin);
                float distance = Vector3.Distance(shot.Goal, origin);
                float blend = Mathf.Clamp(3 * offset / speed, .13f, .34f);
                join = shot.Dead ? ContactTime : Mathf.Min(shot.Life, Mathf.Min(blend, Mathf.Max(.1f, distance / speed * .78f)));
            }

            public void Remember(int step, Vector3 previous)
            {
                if (step == saved) return;
                if (saved + 1 != step)
                {
                    oldest = step;
                    NextPuff = step * World.Dt;
                }
                oldest = Mathf.Max(oldest, step - history.Length + 1);
                history[step % history.Length] = previous;
                saved = step;
            }

            public Vector3 Earlier(float age)
            {
                float step = Mathf.Clamp(age / World.Dt, oldest, saved);
                int a = (int)step;
                return Vector3.Lerp(history[a % history.Length], history[(a + 1) % history.Length], step - a);
            }

            public Vector3 Sample(Vector3 raw, float age)
            {
                if (age <= 0) return Port.Point;
                if (age >= join) return raw;
                float t = age / join;
                Vector3 fromOrigin = raw - origin;
                if (instant)
                {
                    Vector3 toEnd = (origin - Port.Point) + fromOrigin / t;
                    Vector3 control = Port.Direction * (.47f * toEnd.magnitude);
                    return Port.Point + control * (2 * t * (1 - t)) + toEnd * (t * t);
                }
                Vector3 along = Port.Direction * fromOrigin.magnitude;
                float fade = (1 - t) * (1 - t);
                return raw + ((Port.Point - origin) * (1 + 2 * t) + along - fromOrigin) * fade;
            }
        }

        static bool Motor(ShotKind kind) => kind == ShotKind.Rocket || kind == ShotKind.AntiMissile ||
            kind == ShotKind.Nuke || kind == ShotKind.AntiNuke || kind == ShotKind.Tactical;

        FlightPath FindFlight(Shot shot, float clock, float age, ProjectileLook look)
        {
            if (paths.TryGetValue(shot, out var path)) return path;
            bool torpedo = shot.Gun.Kind is ShotKind.Torpedo or ShotKind.AntiTorpedo;
            Fleet.Outlet port = default;
            bool aligned = shot.Age <= World.Dt + .0001f && fleet != null && fleet.TryOutlet(shot.Source, shot.Slot, out port);
            if (!aligned)
            {
                if (!torpedo && !Motor(shot.Gun.Kind)) return null;
                port = new Fleet.Outlet(shot.Slot, shot.Origin, shot.Velocity.normalized);
            }
            path = new FlightPath(shot, port, clock - age, world.Tick, look.Scale, aligned, look.Tint);
            paths.Add(shot, path);
            if (aligned && !torpedo && path.Kind != ShotKind.Bomb) smoke.Add(path);
            return path;
        }

        float TorpedoHeight(Vector3 point, float launchHeight, float time, float radius)
        {
            // Surface targets are aimed at just below the waterline. Give the fins
            // clearance while preserving the deeper course of a shot tracking a sub.
            float bed = world.Map.Height(Xz(point));
            if (bed >= 0) return point.y;
            float floor = bed + Mathf.Min(1.5f * radius, -.5f * bed);
            float cruise = Mathf.Max(floor, Mathf.Min(point.y, -.55f - 1.6f * radius));
            float dive = Mathf.SmoothStep(0, 1, time / (.16f + Mathf.Clamp(launchHeight * .04f, 0, .4f)));
            if (point.y > 0) dive *= Mathf.SmoothStep(0, 1, -bed);
            return Mathf.Lerp(point.y, cruise, dive);
        }

        void DrawProjectile(Camera camera, CameraFrame frame, Shot shot, Vector3 raw, float age, float clock,
            float detail, bool friendly, int viewer, float finalFraction)
        {
            ShotKind kind = shot.Gun.Kind;
            bool torpedo = kind == ShotKind.Torpedo || kind == ShotKind.AntiTorpedo;
            bool strategic = kind == ShotKind.Nuke || kind == ShotKind.AntiNuke || kind == ShotKind.Tactical;
            bool rocket = Motor(kind);
            bool drop = kind == ShotKind.Bomb || torpedo;
            var look = Projectile(shot.Emitter, shot.Gun, shot.Slot);
            float scale = look.Scale;
            float pixel = camera.orthographicSize * 2 / Mathf.Max(camera.pixelHeight, 1);
            int step = Mathf.Max(0, Mathf.FloorToInt((shot.Age - .0001f) / World.Dt));
            float startTime = step * World.Dt;
            var path = FindFlight(shot, clock, age, look);
            float muzzleTime = path?.MuzzleTime ?? 0f;
            if (age < muzzleTime) return;
            FreeFlight? launch = path?.Launch ?? shot.Launch;
            Vector3 origin = path != null && (path.Launch.HasValue || !launch.HasValue) ? path.Port.Point : shot.Origin;
            if (!launch.HasValue) path?.Remember(step, shot.Prev);
            bool final = finalFraction >= 0;
            float duration = final ? ContactTime : World.Dt;
            Vector3 Trajectory(float time)
            {
                if (launch is FreeFlight trajectory)
                    return trajectory.Position(origin, Mathf.Max(0f, time - muzzleTime));
                Vector3 p;
                if (time >= startTime)
                    p = Vector3.Lerp(shot.Prev, raw, (time - startTime) / Mathf.Max(.00001f, age - startTime));
                else if (path != null) p = path.Earlier(time);
                else p = shot.Prev + shot.Velocity * (time - startTime);
                if (path != null)
                {
                    Vector3 shifted = path.Sample(p, time);
                    if (final && time > startTime && step > 0)
                        shifted = Vector3.Lerp(shifted, p, Mathf.SmoothStep(0, 1, (time - startTime) / duration));
                    p = shifted;
                }
                return p;
            }
            Vector3 At(float time)
            {
                Vector3 p = Trajectory(time);
                if (torpedo)
                {
                    // The final flash may be on deck. Keep the approach underwater.
                    if (final && shot.Prev.y < 0 && time >= startTime) p.y = Mathf.Min(p.y, shot.Prev.y);
                    p.y = TorpedoHeight(p, origin.y, time, look.Radius);
                }
                return p;
            }
            Vector3 point = At(age);
            if (!friendly && !world.Lit(viewer, Xz(point))) return;
            var fx = frame.Flight;
            bool submerged = torpedo && point.y <= 0;
            if (submerged)
            {
                if (detail <= .03f) return;
                const float spacing = World.Dt * .25f;
                float from = Mathf.Max(path.NextPuff, age - World.Dt);
                bool impact = finalFraction >= 1;
                while (from < age && wakes.Count < WakeLimit)
                {
                    float end = from + spacing;
                    if (end > age + .00001f && !impact) break;
                    if (end > age || age - end < .00001f) end = age;
                    Vector3 a = At(from), b = At(end);
                    if (a.y <= 0 && b.y <= 0 &&
                        (friendly || world.Lit(viewer, Xz(a)) && world.Lit(viewer, Xz(b))))
                    {
                        if ((b - a).sqrMagnitude > .00001f)
                            wakes.Add(new Wake(a, b, path.Born + from, path.Born + end, look, shot.Owner));
                    }
                    from = end;
                }
                path.NextPuff = wakes.Count < WakeLimit ? from : age;
            }

            Vector3 tangent = !torpedo && launch is FreeFlight arc ? arc.Velocity - Vector3.up * (arc.Gravity * age)
                : point - At(Mathf.Max(0, age - .003f));
            Vector3 direction = tangent.sqrMagnitude > .000001f ? tangent.normalized : path?.Port.Direction ?? shot.Velocity.normalized;
            float distance = Vector3.Distance(point, origin);
            float length = Mathf.Min(distance, look.Length);
            Vector3 rear = point - direction * length;
            float speed = Mathf.Max(1, shot.Velocity.magnitude);
            if (rocket && detail > .2f && pixel < .1f)
            {
                float interval = Mathf.Clamp(.2f * scale * Mathf.Max(.85f, look.Width) / speed, .002f, .014f);
                path.NextPuff = Mathf.Max(path.NextPuff, age - World.Dt);
                while (path.NextPuff < age && exhaust.Count < 2400)
                {
                    float time = path.NextPuff;
                    path.NextPuff += interval;
                    Vector3 position = At(time);
                    if ((position - path.Port.Point).sqrMagnitude < length * length) continue;
                    Vector3 axis = (position - At(Mathf.Max(0, time - .004f))).normalized;
                    position -= axis * length;
                    int seed = path.Seed + Mathf.FloorToInt(time / interval);
                    if (look.Trail == TrailStyle.SplitJet)
                        position += WakeNormal(axis) * (look.Radius * ((seed & 1) == 0 ? 1 : -1));
                    if (!friendly && !world.Lit(viewer, Xz(position))) continue;
                    exhaust.Add(new Exhaust(position, path.Born + time, path.Owner, look, seed));
                }
            }
            if (final && finalFraction >= 1) return;

            float radius = look.Radius;
            if (shot.Gun.Deck.Active && shot.Gun.DirectProjectile && detail > .03f)
            {
                // Keep a short, bright thread visible against water. Grow it from the muzzle
                // and fade it as the tactical marker takes over at map zoom.
                float span = Mathf.Min(distance - length, Mathf.Clamp(14f * pixel, 1.2f, 2.5f));
                Vector3 tail = rear - direction * span;
                if (span > pixel && (friendly || world.Lit(viewer, Xz(tail)) && world.Lit(viewer, Xz((point + tail) * .5f))))
                {
                    float width = Mathf.Max(.65f * radius, 1.6f * pixel);
                    fx.Streak(rear, tail, width, width * .35f,
                        Opacity(Color.Lerp(look.Tint, Ivory, .5f), .86f * detail), Opacity(look.Tint, 0));
                }
            }
            bool close = fleet != null && detail > .18f && pixel < radius * 2.3f;
            Color body = submerged ? Color.Lerp(look.Tint, Spindrift, .74f) : look.Tint;
            if (close)
                fleet.DrawFlightBody(camera, look.Form, point, direction, radius, length, age * look.Spin, body);
            if (submerged)
            {
                if (!close)
                {
                    float width = Mathf.Max(radius, pixel * 1.2f);
                    frame.Submerged.Streak(rear, point, width, width * .72f,
                        Opacity(body, detail * .52f), Opacity(body, detail * .91f));
                }
                return;
            }
            if (look.Trail == TrailStyle.Plasma)
            {
                float phase = age * 11 * look.Impact.Spin + (shot.Source & 31);
                float size = Mathf.Max(pixel * 1.7f, radius * (1.18f + .09f * Mathf.Sin(phase * 2)));
                Vector3 tail = At(Mathf.Max(0, age - .02f * scale * look.Reach));
                if (friendly || world.Lit(viewer, Xz(tail)))
                {
                    if (close && look.Form == ProjectileForm.Crescent)
                        fx.Torrent(tail, point, size * look.Width, Opacity(look.Tint, .78f), phase);
                    else
                        fx.Streak(tail, point, size * .09f, size * look.Width, Opacity(look.Tint, 0), Opacity(look.Tint, .88f));
                }
                if (detail > .2f && radius > pixel * 2)
                {
                    frame.Lens(point, size * 2.46f, Opacity(look.Tint, .86f));
                    frame.Lights.Add(point, look.Tint, size * 6, .93f);
                }
                fx.Glow(point, size * 3.2f, Opacity(look.Tint, .71f));
                if (look.Impact.Style == ImpactStyle.Singularity) fx.BlackHole(point, size * 1.38f, look.Tint, phase);
                else if (look.Impact.Style == ImpactStyle.Charge) fx.Sphere(point, size, look.Tint, phase);
                else fx.Orb(point, size, look.Tint, phase);
                return;
            }
            if (!close)
            {
                float thickness = Mathf.Max(radius, pixel * .79f);
                fx.Streak(rear, point, thickness * 1.28f, thickness, Opacity(look.Tint, .57f), Opacity(Ivory, .34f));
            }

            float clearance = distance - length;
            if (rocket && clearance > 0)
                DrawJet(fx, look, rear, direction, age, pixel, clearance, path.Seed);
            else if (!drop && clearance > 0)
                DrawTracer(fx, look, rear, direction, pixel, clearance, speed, close);
            if (!torpedo && detail > .2f && clearance > 0 && ProjectileLook.Heavy(shot.Emitter, shot.Gun))
            {
                // Follow the actual path through the bend of a launch or an arcing shell.
                Vector3 hot = rocket ? rear : point;
                float width = Mathf.Max(radius, pixel);
                float pulse = .86f + .14f * Mathf.Sin(age * 37);
                fx.Glow(hot, width * 4.5f, Opacity(look.Tint, .71f * pulse));
                fx.Glow(hot, width * 1.8f, Opacity(Ivory, .86f));
                if (close) frame.Lights.Add(hot, look.Tint, scale * 2, .57f * pulse);
                float trail = Mathf.Min(age, scale * (drop ? .10f : .046f));
                Vector3 tail = At(age - trail);
                if (friendly || world.Lit(viewer, Xz(tail)))
                {
                    fx.Streak(tail, hot, width * .17f, width * 2.1f, Opacity(look.Tint, 0), Opacity(look.Tint, .55f));
                    if (close && !rocket)
                    {
                        // A falling bomb compresses a wider bow wave than a fast kinetic round.
                        frame.Lens(hot, width * (drop ? 5 : 3.8f), Opacity(look.Tint, pulse * .79f));
                        fx.Flame(hot, tail, width * 2.4f, Opacity(Color.Lerp(Fire, look.Tint, .48f), .65f),
                            shot.Source, Mathf.Repeat(age * 3, 1));
                    }
                }
            }
            if (strategic)
            {
                Vector2 p = frame.Canvas.Project(point);
                if (frame.Canvas.Contains(p, 8))
                {
                    float size = kind == ShotKind.Nuke ? 7.6f : 5.7f;
                    Color marker = kind == ShotKind.Nuke ? Gold : kind == ShotKind.AntiNuke ? Teal : Coral;
                    marker = Mods.Effect(world, shot.Gun.Effect, marker);
                    frame.Canvas.Polygon(p, size, size, 4, 0, Opacity(NearBlack, .36f), Opacity(marker, .93f), 1.5f);
                }
            }
        }

        static void DrawJet(FlightMesh fx, ProjectileLook look, Vector3 rear, Vector3 axis, float age,
            float pixel, float clearance, int seed)
        {
            float pulse = look.Trail == TrailStyle.PulseJet ? .76f + .24f * Mathf.Sin(31 * age)
                : .94f + .06f * Mathf.Sin(age * 63);
            float length = Mathf.Min(clearance, look.Scale * look.Reach * pulse);
            float width = Mathf.Max(look.Radius * 1.72f, pixel * 1.75f);
            float time = Mathf.Repeat(age * 4, 1);
            Vector3 end = rear - axis * length;
            if (look.Trail == TrailStyle.SplitJet && pixel < look.Radius * 1.35f)
            {
                Vector3 shift = Quaternion.AngleAxis(look.Spin * age, axis) * WakeNormal(axis) * (look.Radius * .76f);
                var flame = Opacity(look.Tint, .49f);
                fx.Flame(rear - shift, end - shift * 1.45f, width * .61f, flame, seed, time);
                fx.Flame(rear + shift, end + shift * 1.45f, width * .61f, flame, seed + 1, time);
            }
            else
            {
                bool vapor = look.Trail == TrailStyle.VaporJet;
                fx.Flame(rear, end, width * (vapor ? .68f : 1), Opacity(look.Tint, vapor ? .39f : .58f * pulse), seed, time);
                if (look.Trail == TrailStyle.HeavyJet && pixel < look.Radius * 2)
                    fx.Streak(rear, Vector3.Lerp(rear, end, .58f), width * .53f, 0, Opacity(Ivory, .53f), Opacity(look.Tint, 0));
            }
        }

        static void DrawTracer(FlightMesh fx, ProjectileLook look, Vector3 rear, Vector3 axis, float pixel,
            float clearance, float speed, bool close)
        {
            float span = Mathf.Min(clearance, Mathf.Min(speed * .021f, look.Scale * look.Reach));
            float width = Mathf.Max(look.Radius * look.Width, pixel * 1.58f);
            Vector3 end = rear - axis * span;
            Color clear = Opacity(look.Tint, 0);
            Color hot = Opacity(look.Tint, close ? .71f : .82f);
            if (look.Trail == TrailStyle.Rails && pixel < look.Radius * 2)
            {
                Vector3 side = WakeNormal(axis) * (width * .53f);
                fx.Streak(rear - side, end - side * 1.6f, width * .68f, width * .2f, hot, clear);
                fx.Streak(rear + side, end + side * 1.6f, width * .68f, width * .2f, hot, clear);
                return;
            }
            if (look.Trail == TrailStyle.Ember)
            {
                fx.Flame(rear, end, width * 1.1f, Opacity(look.Tint, .48f), 17, .7f);
                return;
            }
            fx.Streak(rear, end, width, width * .22f, hot, clear);
            if (look.Trail == TrailStyle.Jacket && close)
                fx.Streak(rear, Vector3.Lerp(rear, end, .58f), width * .39f, width * .24f, Opacity(Ivory, .53f), clear);
        }
    }
}
