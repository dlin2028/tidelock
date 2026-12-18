using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        internal const float ContactTime = .083f;
        internal static float ContactDelay(Shot shot) => shot.Launch.HasValue ? shot.ContactSeconds : ContactTime;
        const float PlumeLife = .49f;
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
            public readonly bool LightsMount;
            public readonly Fleet.Outlet Port;
            public readonly ShotKind Kind;
            public readonly Color Tint;
            public readonly PayloadCue Cue;
            public readonly FlightShape Shape;
            public readonly bool Heavy, NoClearance;
            public readonly int Seed, Owner, Source, Fired, Barrel;
            public float NextPuff;
            readonly bool instant;
            public readonly float Born, Scale, Force;
            readonly Vector3 offset, reserve, departure, bank;
            readonly float travel, turn;
            public readonly FreeFlight? Launch;
            public readonly float MuzzleTime;
            readonly Vector3[] history;
            int saved = -1, oldest;

            public FlightPath(Shot shot, Fleet.Outlet port, float clock, int tick, float scale, bool aligned = true, ProjectileLook look = default)
            {
                Port = port;
                Kind = shot.Gun.Kind;
                Blast = GunBlast.For(shot, scale);
                LightsMount = !shot.Gun.Linked || shot.Barrel == 0;
                Tint = look.Tint;
                Cue = look.Cue;
                Shape = look.Form.Shape;
                Heavy = look.Radius >= .11f || look.Trail == TrailStyle.HeavyJet;
                Force = Spectacle.Force(shot.Gun, shot.Emitter);
                Barrel = shot.Barrel;
                Owner = shot.Owner;
                Source = shot.Source;
                Fired = tick - 1;
                instant = shot.Dead;
                Seed = (shot.Source * 97 + tick * 59 + shot.Slot * 17 + shot.Barrel * 13) & 65535;
                Born = clock;
                Scale = scale;
                Vector3 origin = shot.Origin;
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
                    NoClearance = aligned && instant && !Launch.HasValue;
                    return;
                }
                history = new Vector3[5];
                if (!aligned) return;
                offset = port.Point - origin;
                if (instant) return;

                // Carry the real outlet's displacement along the approach. Pulling
                // it back to the hull centreline just after launch makes a high
                // or outboard rack dive sideways and then straighten again.
                Vector3 firstStep = (shot.Pos - shot.Prev) / World.Dt;
                if (firstStep.sqrMagnitude < .0001f) firstStep = shot.Velocity;
                float eta = Vector3.Distance(shot.Goal, origin) / Mathf.Max(1, firstStep.magnitude);
                bool guided = Motor(Kind) || Kind is ShotKind.Torpedo or ShotKind.AntiTorpedo;
                // A hit partway through a tick gets a full contact interval.
                // Spread the difference from an average half tick over the
                // approach so a fast round doesn't outrun the target and return.
                travel = Mathf.Clamp(eta + ContactTime - .5f * World.Dt, World.Dt + ContactTime, guided ? 1.2f : .3f);
                if (guided) reserve = firstStep * Mathf.Max(0, travel - eta);
                turn = Mathf.Min(travel, .56f);
                Vector3 course = firstStep - (offset + reserve) / travel;
                departure = port.Direction * course.magnitude - course;
                bank = TurnSide(port.Direction, course.normalized) * (course.magnitude * turn);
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
                if (a == saved) return Sample(history[a % history.Length], a * World.Dt);
                return Segment(a, history[(a + 1) % history.Length], step - a);
            }

            public Vector3 Segment(int step, Vector3 end, float t)
            {
                Vector3 start = history[step % history.Length];
                Vector3 p = Vector3.Lerp(start, end, t);
                if (step > oldest)
                {
                    // Ease across a course change at a simulation tick, retaining
                    // both knots and the incoming tangent for the smoke samples.
                    Vector3 incoming = start - history[(step - 1) % history.Length];
                    p += (incoming - (end - start)) * (t * (1 - t) * (1 - t));
                }
                return Sample(p, (step + t) * World.Dt);
            }

            // Opposing directions need room to turn rather than reversing in place.
            static Vector3 TurnSide(Vector3 from, Vector3 to)
            {
                float bend = Mathf.InverseLerp(-.35f, -.98f, Vector3.Dot(from, to));
                if (bend <= 0) return default;
                Vector3 side = WakeNormal(from);
                if (Vector3.Dot(side, to) < 0) side = -side;
                return side * (.26f * bend);
            }

            // Build this once for the rendered interval. The head, body tangent and
            // all exhaust samples must use the same entry velocity and endpoint.
            public readonly struct ContactCurve
            {
                readonly Vector3 start, chord, bend, side;
                readonly float ratio;

                public ContactCurve(Vector3 from, Vector3 to, Vector3 incoming)
                {
                    start = from;
                    chord = to - from;
                    float length = chord.magnitude, speed = incoming.magnitude;
                    if (length < .0001f || speed < .0001f)
                    {
                        ratio = 1;
                        bend = side = default;
                        return;
                    }
                    ratio = speed * ContactTime / length;
                    Vector3 tangent = incoming / speed;
                    bend = tangent * length - chord;
                    side = TurnSide(tangent, chord / length) * (16 * length);
                }

                public Vector3 At(float t)
                {
                    // A grazing contact may have almost no distance left. Ease
                    // down without overshooting, or catch up on a longer segment.
                    float u = ratio > 1 ? ratio * t / (1 + (ratio - 1) * t)
                        : t + (ratio - 1) * t * (1 - t) * (1 - t);
                    float arc = u * (1 - u);
                    return start + chord * u + bend * (arc * (1 - .7f * u)) + side * (arc * arc);
                }
            }

            public ContactCurve Contact(Vector3 end, int step)
            {
                if (step == 0)
                    return new ContactCurve(Port.Point, end, Port.Direction * (Vector3.Distance(end, Port.Point) / ContactTime));
                float time = step * World.Dt;
                Vector3 start = Sample(history[step % history.Length], time);
                Vector3 incoming = step > oldest ? (start - Earlier(time - .002f)) / .002f : default;
                return new ContactCurve(start, end, incoming);
            }

            public Vector3 Sample(Vector3 raw, float age)
            {
                if (age <= 0) return Port.Point;
                if (instant)
                {
                    float t = Mathf.Clamp01(age / ContactTime);
                    Vector3 end = Port.Point - offset + (raw - Port.Point + offset) / t;
                    return Contact(end, 0).At(t);
                }
                if (age >= travel * 1.25f + .24f || travel <= 0) return raw;
                float progress = age / travel;
                // Feather the last quarter of the correction if the target moves
                // out of the way and the shot continues past the original aim.
                float remaining = Mathf.Max(0, 1.25f - progress);
                float carry = progress < .75f ? 1 - progress : remaining * remaining;
                float recover = age <= travel ? 1 : 1 - Mathf.SmoothStep(0, 1, (age - travel) / .24f);
                Vector3 shifted = raw + offset * carry - reserve * ((1 - carry) * recover);
                if (age >= turn) return shifted;
                float u = age / turn;
                float ease = 1 - u;
                return shifted + departure * (age * ease * ease) + bank * (16 * u * u * ease * ease);
            }
        }

        static bool Motor(ShotKind kind) => kind == ShotKind.Rocket || kind == ShotKind.AntiMissile ||
            kind == ShotKind.Nuke || kind == ShotKind.AntiNuke || kind == ShotKind.Tactical;

        FlightPath FindFlight(Shot shot, float clock, float age, ProjectileLook look)
        {
            if (paths.TryGetValue(shot, out var path)) return path;
            bool torpedo = shot.Gun.Kind is ShotKind.Torpedo or ShotKind.AntiTorpedo;
            Fleet.Outlet port = default;
            bool aligned = shot.Age <= World.Dt + .0001f && fleet != null && fleet.TryOutlet(shot.Source, shot.Slot, shot.Barrel, out port);
            if (!aligned)
            {
                if (!torpedo && !Motor(shot.Gun.Kind)) return null;
                port = new Fleet.Outlet(shot.Slot, shot.Origin, shot.Velocity.normalized);
            }
            // Match the brief release plume to the size of this mount's visible round.
            float departure = look.Scale * .46f + look.Radius * 3.1f;
            path = new FlightPath(shot, port, clock - age, world.Tick, departure, aligned, look);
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
            float ceiling = -.55f - 1.6f * radius;
            float rise = Mathf.Max(0, .9f - Mathf.Abs(point.y - ceiling));
            float cruise = Mathf.Max(floor, Mathf.Min(point.y, ceiling) - rise * rise / 3.6f);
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
            // If the two hulls overlap the end of the barrel, leave the flash
            // and contact in place without drawing a second shot from inside the hull.
            if (path?.NoClearance == true) return;
            float muzzleTime = path?.MuzzleTime ?? 0f;
            if (age < muzzleTime) return;
            FreeFlight? launch = path?.Launch ?? shot.Launch;
            Vector3 origin = path != null && (path.Launch.HasValue || !launch.HasValue) ? path.Port.Point : shot.Origin;
            if (!launch.HasValue) path?.Remember(step, shot.Prev);
            bool final = finalFraction >= 0;
            float duration = final ? ContactTime : World.Dt;
            float fraction = final ? finalFraction : Mathf.Clamp01((age - startTime) / duration);
            Vector3 endpoint = fraction > 0 ? shot.Prev + (raw - shot.Prev) / fraction : raw;
            // Fit the final curve to the underwater hit before sampling it.
            // Clipping the whole rising curve to the deck created a hard elbow.
            if (torpedo && final && shot.Prev.y < 0) endpoint.y = Mathf.Min(endpoint.y, shot.Prev.y);
            var contact = final && !launch.HasValue && path != null ? path.Contact(endpoint, step) : default;
            Vector3 Trajectory(float time)
            {
                if (launch is FreeFlight trajectory)
                    return trajectory.Position(origin, Mathf.Max(0f, time - muzzleTime));
                if (time < startTime)
                    return path != null ? path.Earlier(time) : shot.Prev + shot.Velocity * (time - startTime);
                float t = Mathf.Clamp01((time - startTime) / duration);
                if (path == null) return Vector3.Lerp(shot.Prev, endpoint, t);
                return final ? contact.At(t) : path.Segment(step, endpoint, t);
            }
            Vector3 At(float time)
            {
                Vector3 p = Trajectory(time);
                if (torpedo) p.y = TorpedoHeight(p, origin.y, time, look.Radius);
                return p;
            }
            Vector3 point = At(age);
            if (!friendly && !world.Lit(viewer, Xz(point))) return;
            if (finalFraction < 1 && (strategic || detail < 1))
                DrawProjectileMarker(frame.Canvas, point, shot, strategic, detail);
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
            bool salientMotor = strategic || look.Cue is PayloadCue.EstuarySalvo or PayloadCue.Scoriac;
            if (rocket && detail > .2f && pixel < (salientMotor ? .18f : .1f))
            {
                // Sample by distance. Wide plumes need fewer overlapping particles.
                float spacing = .27f * scale * Mathf.Max(.73f, look.Width);
                float interval = Mathf.Clamp(spacing / speed, .002f, .016f);
                path.NextPuff = Mathf.Max(path.NextPuff, age - World.Dt);
                while (path.NextPuff < age && exhaust.Count < 2400)
                {
                    float time = path.NextPuff;
                    path.NextPuff += interval;
                    Vector3 position = At(time);
                    if ((position - path.Port.Point).sqrMagnitude < length * length) continue;
                    Vector3 axis = (position - At(Mathf.Max(0, time - .003f))).normalized;
                    position -= axis * length;
                    int seed = path.Seed + Mathf.FloorToInt(time / interval);
                    if (!friendly && !world.Lit(viewer, Xz(position))) continue;
                    exhaust.Add(new Exhaust(position, time, path, look, seed));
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
                fleet.DrawFlightBody(camera, look.Form, point, direction, look.Length, length, body);
            if (submerged)
            {
                if (!close)
                {
                    float width = Mathf.Max(radius, pixel * .88f);
                    frame.Submerged.Streak(rear, point, width, width * .64f,
                        Opacity(body, detail * .37f), Opacity(body, detail * .65f));
                }
                return;
            }
            if (!close)
            {
                // Preserve the silhouette's taper when the model falls below a pixel.
                float thickness = Mathf.Max(radius, pixel);
                fx.Streak(rear, point, thickness, thickness * .81f,
                    Opacity(look.Tint, drop ? .31f : .44f), Opacity(Ivory, .23f));
            }

            float clearance = distance - length;
            // Project recent travel onto the moving round's axis. This keeps
            // the attached pressure cone tangent at the apex of an arc and
            // shortens it in tight turns. Detached smoke stays on the track.
            bool signature = false;
            if (!torpedo && clearance > pixel && detail > .08f &&
                (strategic || look.Cue != PayloadCue.Standard || kind == ShotKind.Bomb && radius >= .2f) &&
                (fx.Count < 2400 || strategic || look.Cue is PayloadCue.MeridianDriver or PayloadCue.CopperRain))
            {
                float span = Mathf.Min(clearance, SignatureSpan(kind, look));
                Vector3 prior = At(Mathf.Max(0, age - (length + span) / speed));
                span = Mathf.Min(span, Vector3.Dot(rear - prior, direction));
                Vector3 tail = rear - direction * span;
                if (span > pixel &&
                    (friendly || world.Lit(viewer, Xz(tail)) && world.Lit(viewer, Xz((rear + tail) * .5f))))
                {
                    DrawSignature(fx, look, kind, rear, tail, direction, pixel, detail, age, path?.Seed ?? shot.Source);
                    signature = true;
                }
            }
            if (world.SiegeRules && shot.Gun.Battery && launch is FreeFlight ballistic &&
                clearance > look.Length && fx.Count < 3200)
            {
                // Sample only the travelled arc. Never extend an enemy streak through fog.
                float start = Mathf.Max(0, age - (length + SignatureSpan(kind, look)) / speed);
                float span = Mathf.Min(start, Mathf.Min(ballistic.AimTime * .24f, 2.8f));
                float width = Mathf.Max(pixel * 1.09f, radius * .68f);
                float strength = Mathf.Lerp(.34f, .17f, detail);
                Vector3 head = At(start);
                if (friendly || world.Lit(viewer, Xz(head)))
                {
                    for (int i = 1; i <= 12 && span > .01f; i++)
                    {
                        float t = i / 12f;
                        Vector3 tail = At(start - span * t);
                        if (!friendly && (!world.Lit(viewer, Xz(tail)) || !world.Lit(viewer, Xz((tail + head) * .5f)))) break;
                        float fade = 1 - t;
                        fx.Streak(head, tail, width, width, Opacity(look.Tint, strength * (fade + 1 / 12f)),
                            Opacity(look.Tint, strength * fade));
                        head = tail;
                    }
                }
                fx.Glow(rear, Mathf.Max(width * 4.5f, radius * 2.2f), Opacity(look.Tint, .74f));
            }
            if (!drop && clearance > 0)
            {
                // Thin metal disappears against broken ground as it approaches a pixel.
                // Preserve a few pixels of reflected light, fading out at map zoom.
                float glint = detail * Mathf.InverseLerp(pixel * 2.25f, pixel * .66f, radius);
                float minimum = detail * Mathf.Min(.46f, pixel * (4.1f + .93f * look.Reach));
                if (rocket)
                    DrawJet(fx, look, kind, rear, direction, age, pixel, clearance, path.Seed, minimum, glint);
                else if (!signature)
                    DrawTracer(fx, look, rear, direction, pixel, clearance, speed, close, minimum, glint);
            }
        }

        void DrawProjectileMarker(SignalCanvas canvas, Vector3 point, Shot shot, bool strategic, float detail)
        {
            Vector2 p = canvas.Project(point);
            if (!canvas.Contains(p, 12)) return;
            float opacity = IconOpacity(detail);
            // Each tenfold increase adds about one pixel of radius, from light rounds to warheads.
            float radius = Mathf.Min(6f, 1.7f + 1.2f * Mathf.Log10(1 + Mathf.Max(0, shot.Damage) / 10));
            if (strategic)
            {
                ShotKind kind = shot.Gun.Kind;
                float size = kind == ShotKind.Nuke ? 7.6f : 5.7f;
                // Leave room inside the warning diamond for the dot and its outline.
                size = Mathf.Lerp(size, Mathf.Max(size, (radius + 1.5f) * Mathf.Sqrt(2)), opacity);
                Color marker = kind == ShotKind.Nuke ? Gold : kind == ShotKind.AntiNuke ? Teal : Coral;
                marker = Mods.Effect(world, shot.Gun.Effect, marker);
                canvas.Polygon(p, size, size, 4, 0, Opacity(NearBlack, .36f), Opacity(marker, .93f), 1.5f);
            }
            if (opacity > .03f)
                canvas.Polygon(p, radius, radius, 12, 0, Opacity(Color.yellow, opacity), Opacity(NearBlack, .88f * opacity));
        }

        // Lengths are relative to the flying body. Leave a gap in a ripple
        // barrage, while a single high-speed driver can carry a long wake.
        static float SignatureSpan(ShotKind kind, ProjectileLook look) => look.Length * (look.Cue switch
        {
            PayloadCue.MeridianDriver => 2.57f,
            PayloadCue.CopperRain => 1.9f,
            PayloadCue.FoundrySiege or PayloadCue.Caldera or PayloadCue.Furnace => 2.65f,
            PayloadCue.Overcharge => 3.4f,
            PayloadCue.Breakwater => 3.1f,
            PayloadCue.Broadside or PayloadCue.EstuarySalvo => 2.3f,
            PayloadCue.Scoriac or PayloadCue.Spore => 2.8f,
            PayloadCue.Marker => 1.3f,
            _ => kind switch
            {
                ShotKind.AntiNuke => 3.15f,
                ShotKind.Nuke => 2.4f,
                ShotKind.Bomb => 1.18f,
                _ => 1.82f
            }
        });

        static void DrawSignature(FlightMesh fx, ProjectileLook look, ShotKind kind, Vector3 rear,
            Vector3 tail, Vector3 axis, float pixel, float detail, float age, int seed)
        {
            // Give the shoulders a few pixels to resolve independently at
            // play zoom. Retain space between linked shots and cap the flare
            // relative to the body as the view approaches strategic scale.
            float footprint = look.Cue switch
            {
                PayloadCue.Marker => 1.65f,
                PayloadCue.Scoriac or PayloadCue.Corrosive or PayloadCue.Broadside => 2.16f,
                _ => 3.62f
            };
            float width = Mathf.Max(look.Radius, Mathf.Min(pixel * footprint, look.Length * .27f));
            Color tint = look.Tint;
            Color core = Color.Lerp(tint, Ivory, .32f);
            void Pressure(float start, float end, Color gas, float strength)
            {
                fx.VaporTrail(rear, tail, width * start, width * end, Opacity(gas, strength * detail),
                    Opacity(gas, 0), seed, age);
            }
            void Trace(float start, float end, float reach, Color hot, float strength)
            {
                fx.Streak(rear, Vector3.Lerp(rear, tail, reach), width * start, width * end,
                    Opacity(hot, strength * detail), Opacity(tint, 0));
            }

            switch (look.Cue)
            {
                case PayloadCue.MeridianDriver:
                    // The ice-blue shoulders pinch in around a fine hot filament.
                    Pressure(1.94f, .34f, DriverHeat, .83f);
                    Trace(.63f, .16f, 1, DriverHeat, .79f);
                    Trace(.27f, .08f, .59f, Ivory, .39f);
                    break;
                case PayloadCue.CopperRain:
                case PayloadCue.FoundrySiege:
                case PayloadCue.Broadside:
                    // Heavy indirect fire carries a rolled pressure front. The
                    // naval batteries throw a thinner, humid streak in volleys.
                    bool naval = look.Cue == PayloadCue.Broadside;
                    bool copper = look.Cue == PayloadCue.CopperRain;
                    Pressure(1.37f, naval ? 2.2f : copper ? 3.7f : 4.5f,
                        naval ? Spindrift : Color.Lerp(Vapor, tint, copper ? .46f : .13f), naval ? .53f : .74f);
                    Trace(1.02f, .13f, copper ? .63f : .86f, core, .82f);
                    if (copper)
                    {
                        Vector3 lip = WakeNormal(axis) * width * .65f;
                        Vector3 part = Vector3.Lerp(rear, tail, .48f);
                        for (int sign = -1; sign <= 1; sign += 2)
                            fx.Streak(rear + lip * sign, part + lip * (sign * 2), width * .37f, 0,
                                Opacity(Fire, .78f * detail), Opacity(tint, 0));
                    }
                    break;
                case PayloadCue.Overcharge:
                case PayloadCue.Breakwater:
                    bool charged = look.Cue == PayloadCue.Overcharge;
                    Pressure(charged ? 3.9f : 1.32f, charged ? .15f : 3.34f, tint, .83f);
                    Trace(charged ? 2.06f : 1.04f, .14f, 1, tint, .76f);
                    if (charged) Trace(.72f, .14f, .78f, Ivory, .92f);
                    break;
                case PayloadCue.Caldera:
                case PayloadCue.Furnace:
                    // Hot gas rolls out of the flutes, peeling away from the
                    // spinning airflow in two uneven streams.
                    bool twin = look.Cue == PayloadCue.Caldera;
                    Pressure(1.26f, twin ? 4.1f : 2.85f, CalderaHeat, .75f);
                    Vector3 side = WakeNormal(axis);
                    Vector3 vent = (side + Vector3.Cross(side, axis) * (.63f * Mathf.Sin(age * 17 + seed))) * width;
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        Vector3 end = Vector3.Lerp(rear, tail, sign < 0 ? .62f : .86f);
                        fx.Streak(rear + vent * (sign * .63f), end + vent * (sign * (twin ? 1.84f : .34f)),
                            width * .88f, 0, Opacity(tint, .92f * detail), Opacity(CalderaHeat, 0));
                    }
                    Trace(twin ? .62f : 1.07f, .11f, twin ? .43f : .66f, core, .86f);
                    break;
                case PayloadCue.Spore:
                case PayloadCue.Corrosive:
                    bool spore = look.Cue == PayloadCue.Spore;
                    Color mist = spore ? SporeVapor : CorrosiveVapor;
                    Pressure(spore ? 1.72f : 1.46f, spore ? 4.56f : 2.21f, mist, .78f);
                    if (spore)
                    {
                        // A billowing seed cloud catches light at the pod's base.
                        float roll = .5f + .35f * Mathf.Sin(age * 9 + seed);
                        fx.Puff(Vector3.Lerp(rear, tail, .45f), width * (1.85f + roll),
                            Opacity(mist, .45f * detail), seed, roll);
                        Trace(1.1f, .29f, .54f, tint, .59f);
                    }
                    else if (kind != ShotKind.Bomb) Trace(.87f, .18f, .77f, mist, .68f);
                    break;
                case PayloadCue.Marker:
                    Pressure(1.68f, 1.13f, tint, .6f);
                    if (kind != ShotKind.Bomb) Trace(.92f, .23f, .53f, core, .68f);
                    break;
                case PayloadCue.Scoriac:
                    Pressure(1.49f, 3.96f, Color.Lerp(Spindrift, SporeVapor, .36f), .7f);
                    break;
                case PayloadCue.EstuarySalvo:
                    Pressure(1.42f, 3.72f, Color.Lerp(Vapor, Soot, .39f), .8f);
                    break;
                default:
                    if (kind == ShotKind.Bomb)
                        Pressure(1.54f, 2.03f, Ivory, .38f * Mathf.Clamp01(-axis.y));
                    else if (kind == ShotKind.AntiNuke)
                        Pressure(1.5f, 2.64f, Spindrift, .8f);
                    else
                        Pressure(1.26f, 4.26f, Vapor, .78f);
                    break;
            }
        }

        static float JetPulse(float age, int seed) => .84f + .16f * Mathf.Sin(age * 31 + seed);

        static void DrawJet(FlightMesh fx, ProjectileLook look, ShotKind kind, Vector3 rear, Vector3 axis, float age,
            float pixel, float clearance, int seed, float minimum, float glint)
        {
            // The hot core stays on the rear nozzle. Cooler gas and smoke
            // follow the sampled course as the round steers away.
            bool vapor = look.Trail == TrailStyle.VaporJet;
            bool heavy = look.Trail == TrailStyle.HeavyJet;
            bool salvo = look.Cue == PayloadCue.EstuarySalvo;
            bool brood = look.Cue == PayloadCue.Scoriac;
            bool booster = kind is ShotKind.Nuke or ShotKind.Tactical;
            bool interceptor = kind == ShotKind.AntiNuke;
            float pulse = look.Trail == TrailStyle.PulseJet ? JetPulse(age, seed)
                : .97f + .03f * Mathf.Sin(age * 51 + seed);
            float extent = look.Scale * look.Reach * (vapor ? .26f : heavy ? .5f : .39f);
            if (booster || salvo)
            {
                // A brief boost lights up each staggered release, then decays
                // to a narrower sustained burn along the approach.
                float boost = 1 - Mathf.SmoothStep(0, 1, age / (booster ? .71f : .22f));
                extent = look.Length * (.64f + boost * .4f);
                pulse *= 1 + boost * .14f;
            }
            else if (brood || interceptor) extent = look.Length * 1.07f;
            float length = Mathf.Min(clearance, Mathf.Max(minimum, extent * pulse));
            float width = Mathf.Max(look.Radius * (.53f + .15f * look.Width), pixel * (.83f + .18f * look.Width + .26f * glint));
            bool prominent = booster || salvo || brood || interceptor;
            if (prominent) width = Mathf.Max(width * 1.43f, Mathf.Min(.25f * look.Length, pixel * (brood ? 2.08f : 3.15f)));
            Vector3 end = rear - axis * length;
            Color hot = Color.Lerp(look.Tint, Ivory, vapor ? .64f : .21f + .21f * glint);
            float intensity = prominent ? .82f : vapor ? .32f : .54f;
            fx.Streak(rear, end, width, width * (heavy ? .54f : .23f),
                Opacity(hot, (intensity + .19f * glint) * pulse), Opacity(look.Tint, 0));
            // Only split the hot core when the source is large enough to
            // resolve its edges. Use the same axes as the in-flight mesh.
            if (pixel < look.Radius * 1.65f && fx.Count < 3072)
            {
                Vector3 side = Vector3.Cross(Mathf.Abs(axis.y) > .98f ? Vector3.right : Vector3.up, axis).normalized;
                switch (look.Form.Faction)
                {
                    case 1:
                        // Two copper cheeks leave short scalloped tongues.
                        for (int sign = -1; sign <= 1; sign += 2)
                        {
                            Vector3 lip = side * (look.Radius * sign * .49f);
                            var tip = Vector3.Lerp(rear, end, .64f + .14f * sign * Mathf.Sin(age * 49 + seed));
                            fx.Streak(rear + lip, tip + lip * 1.31f, width * .41f, 0,
                                Opacity(hot, .58f * pulse), Opacity(look.Tint, 0));
                        }
                        break;
                    case 2:
                        // Clear violet waist with a white thread along its axis.
                        fx.Streak(rear, end, width * .36f, width * .06f, Opacity(Ivory, .83f), Opacity(hot, 0));
                        fx.Streak(rear, Vector3.Lerp(rear, end, .56f), width * 1.76f, 0,
                            Opacity(DriverHeat, .44f * pulse), Opacity(hot, 0));
                        break;
                    case 3:
                        // Small wisps peel away from a pulsing vent.
                        Vector3 drift = side * (width * Mathf.Sin(age * 37 + seed));
                        fx.Puff(Vector3.Lerp(rear, end, .43f) + drift * .36f, width * 1.46f,
                            Opacity(look.Tint, .34f * pulse), seed, Mathf.Repeat(age * 4, 1));
                        break;
                }
            }
            if ((booster || salvo || brood) && pixel < look.Radius * 2.8f)
                fx.Flame(rear, end, width * 1.94f, Opacity(look.Tint, .39f * pulse), seed, Mathf.Repeat(age * 3, 1));
            else if (heavy && pixel < look.Radius * 1.6f)
                fx.Flame(rear, end, width * 1.31f, Opacity(look.Tint, .17f), seed, Mathf.Repeat(age * 4, 1));
        }

        static void DrawTracer(FlightMesh fx, ProjectileLook look, Vector3 rear, Vector3 axis, float pixel,
            float clearance, float speed, bool close, float minimum, float glint)
        {
            // Keep fast rounds distinct at a distance without letting a streak
            // cross the launcher. Each mount supplies its own reach, width and metal tint.
            var (exposure, taper, gain) = look.Trail switch
            {
                TrailStyle.Rails  => (.008f, .09f, .48f),
                TrailStyle.Jacket => (.006f, .31f, .37f),
                TrailStyle.Ember  => (.004f, .48f, .28f),
                _ => (.0065f, .17f, .42f)
            };
            float extent = look.Reach * Mathf.Min(speed * exposure, look.Scale * .41f);
            float span = Mathf.Min(clearance, Mathf.Max(minimum, extent));
            float width = Mathf.Max(look.Radius * look.Width * .42f, pixel * (.82f + .21f * look.Width + .29f * glint));
            Color hot = Opacity(Color.Lerp(look.Tint, Ivory, .32f * glint), gain + Mathf.Max(close ? 0 : .14f, .26f * glint));
            var end = rear - axis * span;
            fx.Streak(rear, end, width, width * taper, hot, Opacity(look.Tint, 0));
            if (close && look.Form.Shape is FlightShape.Prism or FlightShape.Driver or FlightShape.Capacitor)
            {
                Vector3 edge = WakeNormal(axis) * (look.Radius * .57f);
                for (int sign = -1; sign <= 1; sign += 2)
                    fx.Streak(rear + edge * sign, end, width * .42f, width * .12f,
                        Opacity(look.Tint, .72f), Opacity(Ivory, 0));
            }
            if (close && look.Trail == TrailStyle.Jacket)
                fx.Streak(rear, Vector3.Lerp(rear, end, .34f), width * .52f, width * .21f,
                    Opacity(Ivory, .32f), Opacity(Ivory, 0));
        }
    }
}
