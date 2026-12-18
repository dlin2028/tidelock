using UnityEngine;

namespace Tide
{
    internal readonly struct RayLook
    {
        internal enum Shape { Flash, Pulse, Designator, Focus, Sweep, Discharge, Tractor }

        public readonly Color Tint;
        public readonly float Width;
        public readonly bool Heavy;
        public readonly ImpactLook Impact;
        internal readonly Shape Profile;
        internal readonly float EndWidth;

        RayLook(Shape profile, float width, float endWidth, Color tint, ImpactLook impact, float opening)
        {
            Profile = profile;
            // Fit the bright core to its lens while retaining the shared
            // optical profile, target spot and bloom of each beam family.
            Width = opening > 0 ? Mathf.Min(width, opening * .84f) : width;
            EndWidth = endWidth;
            Tint = tint;
            Heavy = width >= .06f;
            Impact = impact;
        }

        public static RayLook For(Spec emitter, Gun gun, float opening = 0)
        {
            int faction = emitter?.Faction ?? 0;
            var impact = ImpactLook.For(emitter, gun);
            // Pick up the copper-red Brigade optics, Iskur's violet glass
            // and the green-blue inserts on the Xebyll swivels.
            Color glass = faction switch
            {
                1 => new Color(1, .4f, .21f),
                2 => new Color(.48f, .43f, 1),
                3 => new Color(.13f, .95f, .73f),
                _ => new Color(.6f, .84f, .97f)
            };

            if (impact.Cue == PayloadCue.Corrosive) glass = new Color(.84f, .93f, .32f);

            // Radii at the opening and at contact. Different platforms carrying the
            // same optics share a profile, even when mounted above or below the hull.
            RayLook Style(Shape shape, float source, float target) =>
                new RayLook(shape, source, target, Color.Lerp(glass, impact.Accent(glass), .35f), impact, opening);

            float output = gun?.Damage ?? 0;
            if (gun?.Sweeping == true && gun.BeamTicks > 0)
            {
                float width = emitter?.Tier == 4 ? .32f : emitter?.Tier == 3 ? .215f : .148f;
                return Style(Shape.Sweep, width, width * 1.2f);
            }
            if (gun?.Kind == ShotKind.Tractor)
                return Style(Shape.Tractor, .21f, .43f);
            if (gun?.Kind == ShotKind.Disruptor)
            {
                if (output >= 1000) return Style(Shape.Discharge, .119f, .161f);
                if (output >= 360) return Style(Shape.Discharge, .085f, .112f);
                return impact.Style == ImpactStyle.Lightning ? Style(Shape.Discharge, .043f, .062f)
                    : Style(Shape.Discharge, .034f, .037f);
            }
            if (gun?.Sweeping == true)
                return Style(Shape.Sweep, .193f, .24f);
            if (gun?.Debuff == Debuff.Expose)
                return Style(Shape.Designator, .021f, .031f);
            if (gun?.Hits == Targets.Air || gun?.Reload <= .6f)
            {
                // The forward fighter optic puts one pulse into a narrow spot.
                // Large tracking mounts on the sky nursery cover a much wider angle.
                if (output >= 360 && gun.Arc < 180) return Style(Shape.Pulse, .048f, .019f);
                return output >= 360 ? Style(Shape.Flash, .089f, .052f) : Style(Shape.Flash, .033f, .022f);
            }
            if (output >= 100 && gun.Splash >= 2.5f) return Style(Shape.Focus, .098f, .074f);
            return output >= 100 ? Style(Shape.Focus, .067f, .038f) : Style(Shape.Focus, .026f, .018f);
        }
    }

    public sealed partial class Signals
    {
        // A single wandering filament. The endpoints stay fixed, even on very short contacts.
        static void Lightning(FlightMesh fx, Camera camera, Vector3 start, Vector3 end, float width,
            float endWidth, Color color, float power, int seed)
        {
            Vector3 span = end - start;
            Vector3 side = Vector3.Cross(camera.transform.forward, span);
            float length = side.magnitude;
            if (length < .001f || power <= 0) return;
            int steps = Mathf.Clamp(Mathf.CeilToInt(length * .87f), 4, 16);
            side *= Mathf.Min(.088f, (width + endWidth) * 2.15f / length);
            Vector3 last = start;
            float previous = width;
            Color core = Opacity(Color.Lerp(color, Ivory, .48f), power);
            for (int i = 1; i <= steps; i++)
            {
                float u = i == steps ? 1 : (i + .58f * (Hash01(seed + 1, i) - .5f)) / steps;
                float jitter = (Hash01(seed, i) - .5f) * (4 * u * (1 - u));
                Vector3 next = i == steps ? end : start + span * u + side * jitter;
                float radius = Mathf.Lerp(width, endWidth, u) * (1 - .51f * Mathf.Abs(jitter));
                fx.Streak(last, next, previous, radius, core, core);
                last = next;
                previous = radius;
            }
        }

        void DrawChain(Game game, CameraFrame frame, Camera camera, Flash hit, Vector3 start, float age, Color color)
        {
            if (age >= .42f || camera.orthographicSize > 64) return;
            float width = Mathf.Max(.034f, 1.8f * camera.orthographicSize / Mathf.Max(1, camera.pixelHeight));
            foreach (Unit victim in hit.ArcTargets)
            {
                if (victim == null || age < 0) break;
                // Dead units drop out of intel immediately. Keep their last pose only in open view.
                if (victim.Dead ? world.Config.Fog && !Friendly(game.Viewer, victim.Owner)
                    : world.Seen(game.Viewer, victim) != Visibility.Visible) continue;
                Vector3 end = Pose(victim, game.Alpha) + Vector3.up * (.58f * victim.Def.Radius);
                float power = 1 - Mathf.SmoothStep(0, 1, age / .19f);
                Lightning(frame.Flight, camera, start, end, width, width * .76f, color, power, victim.Id + Mathf.FloorToInt(age * 22));
                frame.Flight.Glow(end, width * 4, Opacity(color, power * .62f));
                start = end;
                age -= .04f;
            }
        }

        // A white cutting line inside a wider, violet optical path. The outer light
        // converges just beyond the lens and spreads toward the moving contact.
        static void DrawSweep(FlightMesh fx, Vector3 start, Vector3 end, float aperture, float spot, Color energy,
            float power, float age, float detail, bool sourceVisible, bool contact)
        {
            float source = power * (sourceVisible ? 1 : .12f);
            float target = power * (contact ? 1 : .12f);
            var hot = Color.Lerp(energy, Ivory, .83f);
            var blue = Color.Lerp(energy, new Color(.26f, .74f, 1), .64f);
            fx.Streak(start, end, aperture * .73f, spot * .56f, Opacity(hot, source), Opacity(hot, target * .97f));
            fx.Streak(start, end, aperture * 1.57f, spot * 1.36f, Opacity(blue, source * .45f), Opacity(energy, target * .53f));
            if (detail <= 0 || fx.Count >= 4096) return;

            float drift = .5f + .5f * Mathf.Sin(8 * age);
            Vector3 waist = Vector3.Lerp(start, end, .18f + .035f * drift);
            var shoulder = Opacity(energy, power * detail * .085f);
            fx.Streak(start, waist, aperture * 3.2f, aperture, Opacity(energy, source * detail * .29f), shoulder);
            fx.Streak(waist, end, aperture, spot * (2.4f + .29f * drift), shoulder,
                Opacity(blue, target * detail * .21f));
        }

        // The field is widest at the picked-up material. Flecks accelerate
        // inward, converge on the collector and disappear into the opening.
        static void DrawTractor(FlightMesh fx, Vector3 start, Vector3 end, float aperture, float spot, Color energy,
            float power, float age, float detail, float pixel, int seed, bool sourceVisible, bool contact)
        {
            var intake = Opacity(energy, sourceVisible ? power : 0);
            var edge = Opacity(energy, contact ? power : 0);
            fx.Streak(start, end, aperture * 1.65f, spot * 1.94f, Opacity(intake, .26f), Opacity(edge, .14f));
            fx.Streak(start, end, aperture * .48f, spot * .65f, Opacity(intake, .39f), Opacity(edge, .21f));
            if (!contact || !sourceVisible || fx.Count >= 4096) return;

            Vector3 span = end - start;
            float length = span.magnitude;
            if (length < .1f) return;
            Vector3 side = WakeNormal(span / length);
            Vector3 across = Vector3.Cross(span / length, side);
            int count = detail > .2f ? 9 : 4;
            float rate = Mathf.Clamp(48 / length, 1.9f, 3.6f);
            for (int i = 0; i < count; i++)
            {
                float cycle = age * rate + Hash01(seed, i);
                int batch = Mathf.FloorToInt(cycle);
                float t = cycle - batch;
                float angle = Hash01(seed + batch, i + 31) * (2 * Mathf.PI);
                float radius = spot * (.45f + .91f * Hash01(seed + batch, i + 11));
                Vector3 offset = (side * Mathf.Cos(angle) + across * Mathf.Sin(angle)) * radius;
                Vector3 At(float u) => start + (span + offset * (1 - u)) * (1 - u * (.24f + .76f * u));
                float strength = power * (4 * t * (1 - t));
                float width = Mathf.Max(.92f * pixel, radius * .135f);
                var fleck = Color.Lerp(energy, Ivory, t * .71f);
                fx.Streak(At(Mathf.Max(0, t - .105f)), At(t), width * .34f, width,
                    Opacity(energy, 0), Opacity(fleck, strength * .85f));
            }
        }

        static void DrawRayContact(CameraFrame frame, Camera camera, Vector3 start, Vector3 end,
            float targetRadius, RayLook look, Color energy, float power, float age, float detail, float pixel, int shotSeed)
        {
            // Bias only in depth so the hull can't bury the visible contact.
            bool pull = look.Profile == RayLook.Shape.Tractor;
            bool mark = look.Profile == RayLook.Shape.Designator;
            bool sweep = look.Profile == RayLook.Shape.Sweep;
            bool pulse = look.Profile is RayLook.Shape.Pulse or RayLook.Shape.Flash;
            float size = .068f + look.EndWidth * (pull ? 1.43f : 3.4f);
            Vector3 center = end - camera.transform.forward * Mathf.Max(.35f * size, .55f * targetRadius);
            var fx = frame.Flight;
            frame.Lights.Add(end, energy, .55f + size * (sweep ? 3.6f : 2.3f), power * (sweep ? .89f : .43f));
            fx.Glow(center, Mathf.Max(pixel * 4, size * 1.67f), Opacity(energy, power * (pull ? .51f : .86f)));
            if (mark)
            {
                // The illuminated spot stays put on the marked hull. No ejection or blast.
                fx.Glow(center, Mathf.Max(pixel * 6, size * 2.7f), Opacity(energy, power * .33f));
                return;
            }
            if (power * detail < .04f || fx.Count >= (look.Heavy ? 4096 : 2048)) return;
            if (pull || look.Profile == RayLook.Shape.Discharge || pulse && age > .18f) return;

            Vector3 incoming = (end - start).normalized;
            if (sweep)
            {
                // Localized flash vapor at the moving cut. The larger release
                // happens only on simulation hits, not while traversing between them.
                Vector3 plume = Vector3.up * (size * .59f) - incoming * (size * .32f);
                fx.Puff(center + plume, size * 1.29f, Opacity(Vapor, power * detail * .48f),
                    shotSeed, .41f + .18f * Mathf.Sin(age * 8));
                fx.Streak(center, center + plume * 1.66f, size * .37f, size * .12f,
                    Opacity(CutHeat, power * detail * .82f), Opacity(CutHeat, 0));
            }

            int count = sweep ? 7 : look.Heavy ? 4 : 2;
            float width = Mathf.Max(.83f * pixel, size * .066f);
            for (int i = 0; i < count; i++)
            {
                float cycle = age * (sweep ? 4.9f : 6.8f) + Hash01(shotSeed, i);
                int wave = Mathf.FloorToInt(cycle);
                float t = cycle - wave;
                int seed = shotSeed + wave * 47 + 11 * i;
                Vector3 side = Radial(2 * Mathf.PI * Hash01(seed, 1));
                float travel = (.84f + Hash01(seed, 2)) * size * (sweep ? 1.49f : 1);
                Vector3 velocity = side - incoming * .67f + Vector3.up * (look.Impact.Rise * Hash01(seed, 3));
                Vector3 tip = center + (velocity - Vector3.up * (.87f * t)) * (travel * t);
                Vector3 tail = tip - (velocity - Vector3.up * (1.74f * t)) * (travel * Mathf.Min(t, .2f));
                float spark = power * detail * (4 * t * (1 - t));
                fx.Streak(tail, tip, 0, width, Opacity(energy, 0), Opacity(sweep ? CutHeat : Ivory, spark));
            }
        }

        static readonly Color CutHeat = new Color(1, .69f, .34f);

        static void DrawRay(CameraFrame frame, Camera camera, Vector3 start, Vector3 end,
            float? targetRadius, float power, Color energy, bool sourceVisible, bool targetVisible, RayLook look,
            float age, float duration, int shotSeed = 0)
        {
            if (power <= 0) return;
            float zoom = camera.orthographicSize;
            float pixel = 2 * zoom / Mathf.Max(1, camera.pixelHeight);
            float detail = Mathf.InverseLerp(54, 23, zoom);
            bool pull = look.Profile == RayLook.Shape.Tractor;
            bool sweep = look.Profile == RayLook.Shape.Sweep;
            bool arc = look.Profile == RayLook.Shape.Discharge;
            bool pulse = look.Profile == RayLook.Shape.Pulse;
            bool flash = look.Profile == RayLook.Shape.Flash;
            bool contact = targetVisible && targetRadius.HasValue;
            float life = Mathf.Clamp01(age / Mathf.Max(.01f, duration));
            float ignition = 1 - Mathf.SmoothStep(0, 1, age / (look.Heavy ? .13f : .075f));
            // An air pulse opens bright and fades rapidly. The sustained optics
            // keep tracking the mount, including sweeps lasting several reloads.
            float hold = pulse ? 1 - .81f * Mathf.SmoothStep(0, 1, life * 2.83f)
                : flash ? 1 - .55f * Mathf.SmoothStep(0, 1, life * 1.95f) : 1;
            int stamp = shotSeed + Mathf.FloorToInt(age * 18);
            if (arc) hold *= .81f + .19f * Hash01(stamp, 0);
            float strength = hold * power;
            // The pixel footprint keeps the heavy-light distinction at play zoom.
            float footprint = (sweep || pull ? 1.85f : look.Heavy ? 1.13f : .86f) * pixel;
            float radius = Mathf.Sqrt(footprint * footprint + look.Width * look.Width * hold);
            float endRadius = Mathf.Sqrt(footprint * footprint + look.EndWidth * look.EndWidth * hold);
            var fx = frame.Flight;
            if (sweep)
                DrawSweep(fx, start, end, radius, endRadius, energy, strength, age, detail, sourceVisible, contact);
            else if (pull)
                DrawTractor(fx, start, end, radius, endRadius, energy, strength, age, detail, pixel, shotSeed, sourceVisible, contact);
            else if (arc && detail > .12f && fx.Count < 4096)
            {
                if (look.Heavy)
                    fx.Streak(start, end, radius * 2.8f, endRadius * 2.5f,
                        Opacity(energy, strength * .19f), Opacity(energy, strength * .29f));
                Lightning(fx, camera, start, end, radius, endRadius, energy, strength * .94f, stamp);
            }
            else
            {
                Color core = Color.Lerp(energy, Ivory, pulse ? .68f : .36f);
                float opacity = strength * (look.Profile == RayLook.Shape.Designator ? .46f : .74f);
                fx.Streak(start, end, radius, endRadius,
                    Opacity(core, opacity * (sourceVisible ? 1 : .15f)), Opacity(core, opacity * (targetVisible ? .92f : .15f)));
                if ((look.Heavy || pulse) && detail > .1f)
                    fx.Streak(start, end, radius * 2.4f, endRadius * 1.7f,
                        Opacity(energy, strength * detail * .21f), Opacity(energy, strength * detail * .11f));
            }

            if (sourceVisible)
            {
                float emission = sweep ? .73f + .2f * ignition : pull ? .66f : .34f + .46f * ignition;
                frame.Lights.Add(start, energy, .54f + look.Width * 8, strength * emission);
                fx.Glow(start, .058f + radius * (look.Heavy ? 4.9f : 3.2f), Opacity(energy, strength * emission));
                if ((pulse || flash || arc) && ignition > .02f && detail > .1f)
                    fx.Streak(start, Vector3.Lerp(start, end, .18f), radius * 3, radius,
                        Opacity(energy, strength * ignition * detail * .72f), Opacity(energy, 0));
            }
            if (contact && frame.Canvas.InView(end, 5))
                DrawRayContact(frame, camera, start, end, targetRadius.Value, look, energy, strength, age, detail, pixel, shotSeed);
        }
    }
}
