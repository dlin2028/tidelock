using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        static readonly Color Fire = new Color(1, .46f, .145f);
        static readonly Color Vapor = new Color(.63f, .605f, .56f);
        static readonly Color Soot = new Color(.28f, .264f, .241f);
        static readonly Color CorrosiveVapor = new Color(.77f, .88f, .32f);
        static readonly Color SporeVapor = new Color(.59f, .67f, .36f);
        static readonly Color CalderaHeat = new Color(1f, .43f, .19f);
        static readonly Color DriverHeat = new Color(.53f, .8f, 1f);

        static Vector3 WakeNormal(Vector3 direction) =>
            Vector3.Cross(direction, Mathf.Abs(direction.y) > .96f ? Vector3.right : Vector3.up).normalized;

        const int WakeLimit = 4096;

        readonly struct Wake
        {
            public readonly Vector3 A, B;
            public readonly float Start, End, Width, Life, Delay, Foam;
            public readonly TrailStyle Style;
            public readonly PayloadCue Cue;
            public readonly Color Tint;
            public readonly int Owner;

            public Wake(Vector3 a, Vector3 b, float start, float end, ProjectileLook look, int owner)
            {
                A = a;
                B = b;
                Start = start;
                End = end;
                Width = Mathf.Min(look.Width, look.Radius * 2);
                Life = look.Reach + WeaponTiming.TrailTime;
                Delay = Mathf.Min(.16f, look.Length * (end - start) / (Vector3.Distance(a, b) * Life));
                Style = look.Trail;
                Cue = look.Cue;
                Foam = Cue == PayloadCue.HeavyTorpedo ? .8f : Cue == PayloadCue.HiveScreen ? .44f : .6f;
                Tint = Cue == PayloadCue.Corrosive ? Color.Lerp(Spindrift, CorrosiveVapor, .44f) :
                    Color.Lerp(Ivory, Spindrift, Style == TrailStyle.Foam ? .24f : Style == TrailStyle.Bubbles ? .73f : .45f);
                Owner = owner;
            }

            public Color Bubbles(float age, float detail)
            {
                float release = Mathf.SmoothStep(0, 1, (age - Delay) * 34);
                float density = Style == TrailStyle.Foam ? .69f : Style == TrailStyle.Bubbles ? .38f : .54f;
                if (Cue is PayloadCue.HeavyTorpedo or PayloadCue.HiveScreen) density = .83f;
                return Opacity(Tint, density * detail * release * (1 - age) * (1 - age));
            }
        }

        void DrawWakes(Camera camera, CameraFrame frame, float clock, int viewer, float detail)
        {
            var wakes = TrailsFor(frame).Wakes;
            int kept = 0;
            int drawn = 0;
            float pixel = camera.orthographicSize * 2 / Mathf.Max(1, camera.pixelHeight);
            for (int i = 0; i < wakes.Count; i++)
            {
                var span = wakes[i];
                float age = (clock - span.End) / span.Life;
                if (age >= 1) continue;
                if (kept != i) wakes[kept] = span;
                kept++;
                if (age < 0 || drawn >= 2048 || detail <= .03f || !frame.Canvas.InView(span.B, 5) ||
                    !Friendly(viewer, span.Owner) && (!world.Lit(viewer, Xz(span.A)) || !world.Lit(viewer, Xz(span.B)))) continue;
                float old = Mathf.Clamp01((clock - span.Start) / span.Life);
                float width = Mathf.Max(span.Width, pixel * 1.15f);
                float spread = span.Style == TrailStyle.Foam ? 1.93f : span.Style == TrailStyle.Bubbles ? .69f : 1.19f;
                float a = width * (.59f + spread * old);
                float b = width * (.59f + spread * age);
                Color tail = span.Bubbles(old, detail);
                Color nose = span.Bubbles(age, detail);
                Vector3 start = span.A, end = span.B;
                start.y += Mathf.Min(-start.y, .85f) * old;
                end.y += Mathf.Min(-end.y, .85f) * age;
                var fx = frame.Submerged;
                if (span.Style == TrailStyle.Vee && pixel < .19f && drawn < 2047)
                {
                    Vector3 side = Vector3.Cross(Vector3.up, end - start).normalized * width;
                    float opening = span.Cue == PayloadCue.HeavyTorpedo ? 3.25f :
                        span.Cue == PayloadCue.HiveScreen ? 1.32f : 1.62f;
                    float foam = span.Cue == PayloadCue.HeavyTorpedo ? 1.08f : .62f;
                    Vector3 aft = side * (.2f + opening * old), fore = side * (.2f + opening * age);
                    fx.Wake(start - aft, end - fore, a * foam, b * foam, tail, nose);
                    fx.Wake(start + aft, end + fore, a * foam, b * foam, tail, nose);
                    drawn++;
                }
                else
                {
                    fx.Wake(start, end, a, b, tail, nose);
                    if (pixel < .12f && drawn < 2047)
                    {
                        float drift = Hash01(span.Owner, Mathf.RoundToInt(span.End * 100));
                        Vector3 bubble = end + WakeNormal((end - start).normalized) * (b * (drift - .5f));
                        bubble.y += Mathf.Min(-bubble.y, age * drift);
                        fx.Puff(bubble, b * (.26f + .51f * drift), nose, span.End * 47, age);
                        drawn++;
                    }
                }
                drawn++;

                if (drawn < 2048)
                {
                    // Lighter pockets detach from the churn, spread sideways and
                    // rise to the surface at different rates. Deep wakes stay below.
                    int seed = Mathf.RoundToInt(span.End * 40);
                    float offset = Hash01(seed, span.Owner + 3);
                    float elapsed = clock - span.End;
                    float lift = elapsed * (.43f + .85f * offset);
                    Vector3 pocket = span.B + WakeNormal((span.B - span.A).normalized)
                        * (width * (offset - .5f) * (1 + 5 * age));
                    pocket.y = Mathf.Min(.026f, pocket.y + lift);
                    float radius = width * (.55f + 1.5f * age) * (.6f + offset);
                    float foam = detail * (.25f + .65f * span.Foam) * Mathf.SmoothStep(0, 1, elapsed * 8) *
                        (1 - Mathf.SmoothStep(0, 1, age));
                    var mesh = pocket.y < 0 ? fx : frame.Flight;
                    mesh.Particle(Motif.Mist, pocket, radius * 1.65f, Opacity(span.Tint, foam), offset * 6 + age, 1);
                    if (span.Foam >= .5f && drawn < 2047)
                    {
                        // Join consecutive pockets with a thin aerated core at screw depth.
                        fx.Strip(Motif.Plume, start, end, a, b, Opacity(tail, span.Foam), Opacity(nose, span.Foam));
                        drawn++;
                    }
                    drawn++;
                    if (span.Foam > .6f && pocket.y >= 0 && drawn < 2048)
                    {
                        var edge = Vector3.ProjectOnPlane(span.B - span.A, Vector3.up).normalized * radius;
                        mesh.Wake(pocket - edge, pocket + edge, radius, radius * .65f,
                            Opacity(Ivory, foam * .7f), Opacity(Spindrift, foam * .4f));
                        drawn++;
                    }
                }

                bool heavy = span.Cue is PayloadCue.HiveScreen or PayloadCue.HeavyTorpedo;
                float strength = (heavy ? .92f : .21f) * Mathf.Clamp01(1 + .58f * span.B.y);
                if (strength > 0 && drawn < 2048)
                {
                    start.y = end.y = .025f;
                    float release = heavy ? 14 : 7;
                    float spreadAtSurface = heavy ? 1.51f : 1.18f;
                    frame.Flight.Wake(start, end, a * spreadAtSurface, b * spreadAtSurface,
                        Opacity(tail, strength * Mathf.Clamp01(old * release)),
                        Opacity(nose, strength * Mathf.Clamp01(age * release)));
                    drawn++;
                }
            }
            if (kept < wakes.Count) wakes.RemoveRange(kept, wakes.Count - kept);
        }

        readonly struct Exhaust
        {
            public readonly Vector3 Point;
            public readonly float Time, Scale, Life;
            public readonly Color Tint;
            public readonly int Owner, Seed;

            public Exhaust(Vector3 point, float age, FlightPath path, ProjectileLook look, int seed)
            {
                Point = point;
                Time = path.Born + age;
                Scale = look.Scale * look.Width;
                float boost = path.Cue == PayloadCue.EstuarySalvo ?
                    1 - Mathf.SmoothStep(0, 1, age / .22f) : 0;
                if (path.Cue == PayloadCue.EstuarySalvo) Scale *= 1.18f + .57f * boost;
                float pulse = look.Trail == TrailStyle.PulseJet ? JetPulse(age, path.Seed) : 1;
                if (path.Cue == PayloadCue.Scoriac) Scale *= pulse * 1.36f;
                float lifetime = look.Trail switch
                {
                    TrailStyle.HeavyJet => .47f,
                    TrailStyle.VaporJet => .24f,
                    TrailStyle.PulseJet => .29f,
                    _ => .34f
                };
                Life = lifetime * Mathf.Clamp(.69f + .33f * look.Reach, .85f, 1.28f);
                if (path.Cue == PayloadCue.Marker) Life *= .58f;
                // Neighbouring exhaust parcels cool at different rates, so the
                // trail breaks apart gradually instead of leaving a dotted line.
                Life += WeaponTiming.TrailTime * (.54f + .46f * Hash01(seed, 9));
                Tint = path.Cue switch
                {
                    PayloadCue.EstuarySalvo => Color.Lerp(Vapor, Soot, .35f + boost * .62f),
                    PayloadCue.Scoriac => Opacity(Color.Lerp(Spindrift, SporeVapor, .41f), pulse),
                    PayloadCue.Corrosive => Color.Lerp(Vapor, CorrosiveVapor, .44f),
                    PayloadCue.Marker => Opacity(Ivory, .24f),
                    _ when path.Kind == ShotKind.AntiNuke => Color.Lerp(Ivory, Spindrift, .45f),
                    _ when look.Form.Faction == 2 => Opacity(Color.Lerp(DriverHeat, Ivory, .46f), .48f),
                    _ when look.Form.Shape == FlightShape.Quill => Opacity(SporeVapor, .74f * pulse),
                    _ => look.Trail switch
                    {
                        TrailStyle.HeavyJet => Color.Lerp(Soot, Vapor, .37f),
                        TrailStyle.VaporJet => Opacity(Color.Lerp(Ivory, Vapor, .58f), .53f),
                        TrailStyle.PulseJet => Opacity(Vapor, .86f * pulse),
                        _ => Color.Lerp(Vapor, Soot, .16f)
                    }
                };
                Owner = path.Owner;
                Seed = seed;
            }
        }

        void DrawExhaust(Camera camera, CameraFrame frame, float clock, int viewer)
        {
            var exhaust = TrailsFor(frame).Exhausts;
            int kept = 0;
            int drawn = 0;
            for (int i = 0; i < exhaust.Count; i++)
            {
                var puff = exhaust[i];
                float t = (clock - puff.Time) / puff.Life;
                if (t >= 1) continue;
                if (kept != i) exhaust[kept] = puff;
                kept++;
                if (t < 0 || drawn >= 1250 || !frame.Canvas.InView(puff.Point, 2)) continue;
                float spread = Mathf.Sqrt(t);
                float offset = Hash01(puff.Seed, 0) - .5f;
                Vector3 wind = new Vector3(.64f + offset * .39f, .89f, -.36f - offset * .52f);
                Vector3 point = puff.Point + wind * (clock - puff.Time);
                if (!Friendly(viewer, puff.Owner) && !world.Lit(viewer, Xz(point))) continue;
                float size = (.159f + spread * .427f) * puff.Scale * (1 + .35f * offset);
                float opacity = Mathf.Min(1, t * 19) * .226f * (1 - t) * (1 - t);
                // Rotate each parcel independently as it cools and spreads.
                float turn = 6.28f * Hash01(puff.Seed, 21) + offset * t * 2;
                var mask = (puff.Seed & 3) == 0 ? Motif.Mist : Motif.Smoke;
                frame.Flight.Particle(mask, point, size, Opacity(puff.Tint, opacity * 1.2f), turn, 1 + offset * .47f);
                drawn++;
            }
            if (kept < exhaust.Count) exhaust.RemoveRange(kept, exhaust.Count - kept);
        }

        Fleet.Outlet LiveMuzzle(FlightPath launch)
        {
            if (launch.Source == 0) return launch.Port;
            int slot = launch.Port.Slot;
            var mounts = world.Get(launch.Source)?.Mounts;
            if (mounts != null && (uint)slot < (uint)mounts.Length && mounts[slot]?.Fired == launch.Fired &&
                fleet.TryOutlet(launch.Source, slot, launch.Barrel, out var current)) return current;
            return launch.Port;
        }

        static void DrawSiloWarning(CameraFrame frame, Unit silo, Vector3 hatch, float remaining, float detail, float speed)
        {
            if (remaining <= 0 || remaining > World.NukeCountdown) return;
            // Limit the flash rate even when watching a fast replay.
            float phase = (World.NukeCountdown - remaining) / Mathf.Max(1, speed);
            float pulse = Mathf.SmoothStep(0, 1, .5f - .65f * Mathf.Cos(phase * 2 * Mathf.PI));
            float strength = detail * (.09f + .91f * pulse);
            Color red = new Color(1, .014f, .006f);
            float radius = silo.Def.Radius;
            Quaternion facing = Quaternion.AngleAxis(silo.Facing, Vector3.up);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 lamp = hatch + facing * new Vector3(side * .664f, .135f, -.34f) * radius;
                frame.Flight.Glow(lamp, .33f * radius, Opacity(red, .82f * strength));
                frame.Flight.Glow(lamp, .092f * radius, Opacity(new Color(1, .22f, .12f), strength));
                frame.Lights.Add(lamp, red, .76f * radius, 2.4f * strength);
            }
        }

        // Rebuild the last two seconds of smoke from the launch tick so clouds
        // persist through liftoff and stay in sync when paused or replayed.
        static void DrawSiloVents(FlightMesh fx, Unit silo, Vector3 origin, int launchTick, float clock, float detail)
        {
            const float life = 2f, interval = .1f;
            if (launchTick < 0) return;
            float elapsed = clock - launchTick * World.Dt + World.NukeCountdown;
            if (elapsed < 0 || elapsed >= World.NukeCountdown + life) return;
            float radius = silo.Def.Radius;
            int seed = silo.Id * 97 + launchTick;
            int first = Mathf.Max(1, Mathf.CeilToInt((elapsed - life) / interval));
            for (int i = first; i * interval <= Mathf.Min(elapsed, World.NukeCountdown); i++)
            {
                float born = i * interval;
                float t = (elapsed - born) / life;
                float pressure = born / World.NukeCountdown;
                float angle = i * 2.4f + Hash01(seed, i);
                Vector3 radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                float spread = .16f * Mathf.SmoothStep(0, 1, born / 2.4f) + t * (.25f + .45f * pressure);
                float rise = t * (.65f + .68f * pressure + .38f * Hash01(seed + 1, i));
                Vector3 center = origin + (radial * spread + Vector3.up * rise) * radius + SmokeWind * (t * t);
                float size = radius * (.065f + .105f * pressure + t * (.23f + .22f * pressure));
                float opacity = Mathf.SmoothStep(0, 1, t * 12) * (1 - t) * (.36f + .44f * pressure);
                fx.Puff(center, size, Opacity(Color.Lerp(Vapor, Ivory, .28f + .4f * t), opacity * detail), seed + i, t);
            }
        }

        void DrawDepartures(Camera camera, CameraFrame frame, float clock, float detail, int viewer)
        {
            var smoke = TrailsFor(frame).Smoke;
            DrawExhaust(camera, frame, clock, viewer);
            bool close = detail > .2f && camera.orthographicSize < 60;
            float pixel = camera.orthographicSize * 2 / Mathf.Max(1, camera.pixelHeight);
            int count = 0, lingering = 0, kept = 0;
            for (int i = 0; i < smoke.Count; i++)
            {
                var launch = smoke[i];
                bool gun = launch.Blast.Life > 0;
                float age = clock - launch.Born;
                if (gun) age -= Mathf.Max(0, launch.MuzzleTime);
                if (age >= (gun ? launch.Blast.Life : PlumeLife)) continue;
                smoke[kept++] = launch;
                Vector3 origin = launch.Port.Point;
                if (age < 0 || !frame.Canvas.InView(origin, Mathf.Max(5, 2 * launch.Blast.Length)) ||
                    !Friendly(viewer, launch.Owner) && !world.Lit(viewer, Xz(origin))) continue;
                bool cloud = gun && age >= launch.Blast.Flash;
                if (cloud ? ++lingering > 96 : ++count > 170) continue;
                if (gun)
                {
                    DrawGunfire(frame, launch, age, pixel, close, (cloud ? lingering : count) <= 48, launch.LightsMount);
                    continue;
                }

                float force = launch.Force;
                bool heavy = launch.Heavy;
                float scale = launch.Scale * .69f * (1 + force * .19f);
                float duration = .057f + .016f * force;
                float pulse = age / duration;
                if (!close && pulse >= 1) continue;
                float heat = 1 - Mathf.SmoothStep(0, 1, pulse);
                bool induction = launch.Shape is FlightShape.Prism or FlightShape.Driver or FlightShape.Capacitor or FlightShape.Ram;
                bool mist = launch.Cue is PayloadCue.Spore or PayloadCue.Corrosive ||
                    launch.Shape is FlightShape.Quill or FlightShape.Cyst;
                Color tint = launch.Cue == PayloadCue.Standard && !induction && !mist
                    ? Color.Lerp(launch.Tint, new Color(1, .765f, .48f), .52f)
                    : launch.Tint;
                Vector3 axis = launch.Port.Direction;
                if (close)
                {
                    Vector3 side = WakeNormal(axis);
                    Vector3 up = Vector3.Cross(side, axis);
                    float t = age / PlumeLife;
                    float expansion = Mathf.Sqrt(t);
                    float opacity = Mathf.Min(1, age * 32) * (1 - t) * (1 - t) *
                        .3f * (1 + force * .37f);
                    Color gas = launch.Cue switch
                    {
                        PayloadCue.Spore => SporeVapor,
                        PayloadCue.Corrosive => CorrosiveVapor,
                        PayloadCue.Scoriac => Color.Lerp(Spindrift, SporeVapor, .41f),
                        PayloadCue.Caldera or PayloadCue.Furnace => Color.Lerp(Vapor, CalderaHeat, .33f),
                        _ when mist => Color.Lerp(SporeVapor, tint, .47f),
                        _ => induction ? Color.Lerp(Ivory, tint, .46f) : Vapor
                    };
                    if (induction) opacity *= .52f;
                    int plumes = count > 48 || induction ? 1 : heavy ? 4 : 2;
                    for (int j = 0; j < plumes; j++)
                    {
                        float angle = j * 2.4f + Hash01(launch.Seed, j);
                        float distance = (j + 1) / (float)plumes;
                        Vector3 radial = side * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                        Vector3 shift = axis * (distance * (.18f + expansion * 1.24f)) +
                            radial * (expansion * (.09f + .32f * distance)) + Vector3.up * (t * t * .79f);
                        Color tone = Color.Lerp(gas, Soot, distance * (induction || mist ? .16f : .57f));
                        float radius = scale * (.12f + expansion * (.42f + distance * .38f));
                        frame.Flight.Puff(origin + shift * scale, radius, Opacity(tone, opacity), launch.Seed + j, t);
                    }
                }
                if (pulse >= 1) continue;
                Fleet.Outlet muzzle = LiveMuzzle(launch);
                origin = muzzle.Point;
                axis = muzzle.Direction;
                var fx = frame.Flight;
                float extent = scale * (.27f + .58f * heat) * (.91f + .18f * Hash01(launch.Seed, 7));
                float span = Mathf.Max(scale * .18f, pixel * 1.06f);
                fx.Flame(origin, origin + axis * extent, span, Opacity(tint, .37f * heat), launch.Seed, pulse);
                if (!close) continue;
                Vector3 flare = origin + axis * (.18f * extent);
                frame.Lights.Add(flare + Vector3.up * (.12f * scale), tint, (2.1f + 1.52f * force) * scale,
                    (.68f + .79f * force) * heat);
            }
            if (kept < smoke.Count) smoke.RemoveRange(kept, smoke.Count - kept);
        }
    }
}
