using UnityEngine;

namespace Tide
{
    internal readonly struct RayLook
    {
        internal enum Shape { Needle, Focus, Fan, Pulse, Split, Discharge, Tractor }

        public readonly Color Tint;
        public readonly float Width;
        public readonly bool Heavy;
        public readonly ImpactLook Impact;
        internal readonly Shape Profile;
        internal readonly float Rate, Spread;

        RayLook(Shape profile, float width, float rate, float spread, Color tint, bool heavy, ImpactLook impact)
        {
            Profile = profile;
            Width = width;
            Rate = rate;
            Spread = spread;
            Tint = tint;
            Heavy = heavy;
            Impact = impact;
        }

        public static RayLook For(Spec emitter, Gun gun, int slot)
        {
            Role role = emitter?.Role ?? Role.Turret;
            int tier = emitter?.Tier ?? 1;
            int faction = emitter?.Faction ?? 0;
            var impact = ImpactLook.For(emitter, gun, slot);
            float scale = tier >= 4 ? 1.85f : tier == 3 ? 1.5f : 1;
            if (gun?.Sweeping == true && gun.BeamTicks > 0) scale *= 1.65f;
            RayLook Style(Shape profile, float width, float rate, Color tint, float spread = 0) =>
                new RayLook(profile, width * scale * (slot > 0 ? .91f : 1), rate + Mathf.Clamp(slot, 0, 4) * .17f,
                    spread, impact.Accent(tier >= 3 ? Color.Lerp(tint, Fleet.PowerColor(faction), .42f) : tint), tier >= 3, impact);

            if (gun?.Kind == ShotKind.Tractor)
                return Style(Shape.Tractor, .093f, 2.1f, new Color(.59f, .86f, .71f), 5.3f);
            if (gun?.Kind == ShotKind.Disruptor)
                return role switch
                {
                    Role.Walker => Style(Shape.Discharge, .132f, 13, new Color(.98f, .55f, .39f), 4.4f),
                    Role.Ark => Style(Shape.Discharge, .112f, 8, new Color(.72f, .64f, .96f), 2.7f),
                    Role.Battlecruiser => Style(Shape.Discharge, .081f, 6, new Color(.53f, .82f, .94f), 3.5f),
                    _ => Style(Shape.Discharge, .056f, 11, new Color(.89f, .75f, .49f), 2.2f)
                };

            if (role == Role.AA && tier >= 3)
                return faction switch
                {
                    0 => Style(Shape.Focus, .051f, 4, new Color(.55f, .78f, .9f), 2.4f),
                    1 => Style(Shape.Pulse, .046f, 6, new Color(.94f, .57f, .48f), .13f),
                    2 => Style(Shape.Split, .041f, 5, new Color(.68f, .64f, .93f), 2.3f),
                    _ => Style(Shape.Fan, .049f, 3, new Color(.9f, .73f, .42f), 2.1f)
                };

            return role switch
            {
                Role.Ark => Style(Shape.Split, .185f, 1.4f, new Color(.72f, .83f, 1), 2.45f),
                Role.FlyingCarrier => Style(Shape.Fan, .129f, 4, new Color(.78f, .71f, .99f), 3.5f),
                Role.Gunship when tier >= 4 => Style(Shape.Pulse, .096f, 5, new Color(1, .71f, .42f), .22f),
                Role.Gunship => Style(Shape.Pulse, .047f, 3.1f, new Color(.85f, .62f, .82f), .15f),
                Role.Commander => Style(Shape.Focus, .059f, 1.3f, new Color(.54f, .77f, .99f), 2.7f),
                Role.AA => Style(Shape.Pulse, .028f, 5.6f, new Color(.72f, .76f, .96f), .095f),
                Role.Fighter => Style(Shape.Pulse, .066f, 4.4f, new Color(.5f, .9f, .92f), .32f),
                Role.Tank when tier >= 2 => Style(Shape.Split, .052f, 2.6f, new Color(.6f, .84f, .92f), 1.7f),
                Role.Heavy when tier >= 3 => Style(Shape.Split, .089f, 1.9f, new Color(.75f, .69f, .98f), 2.05f),
                Role.Heavy => Style(Shape.Focus, .074f, 2.3f, new Color(.72f, .8f, .95f), 3.5f),
                Role.Turret when tier >= 2 => Style(Shape.Focus, .063f, 1, new Color(.87f, .74f, .98f), 1.9f),
                Role.Turret => Style(Shape.Needle, .04f, 3, new Color(.77f, .84f, .91f)),
                Role.Frigate => Style(Shape.Fan, .045f, 1.6f, new Color(.56f, .86f, .79f), 1.7f),
                Role.Destroyer => Style(Shape.Split, .083f, 1.1f, new Color(.66f, .83f, .88f), 2.8f),
                _ => Style(Shape.Needle, .033f, 2, new Color(.67f, .64f, .95f))
            };
        }
    }

    public sealed partial class Signals
    {
        static void Lightning(FlightMesh fx, Camera camera, Vector3 start, Vector3 end, float width,
            Color color, float power, int seed)
        {
            Vector3 span = end - start;
            float length = span.magnitude;
            if (length < .1f || power < .02f) return;
            int steps = Mathf.Clamp(Mathf.CeilToInt(length * 1.45f), 6, 26);
            Vector3 side = Vector3.Cross(camera.transform.forward, span).normalized * Mathf.Min(length * .16f, width * 7);
            Vector3 last = start;
            Color glow = Opacity(color, .62f * power);
            Color core = Opacity(Ivory, power);
            for (int i = 1; i <= steps; i++)
            {
                float u = i / (float)steps;
                float jitter = (Hash01(seed, i) * 2 - 1) * (4 * u * (1 - u));
                Vector3 next = start + span * u + side * jitter;
                fx.Streak(last, next, width * 1.9f, width * 1.9f, glow, glow);
                fx.Streak(last, next, width * .46f, width * .46f, core, core);
                if (i % 5 == 3 && i < steps)
                {
                    Vector3 elbow = next + side * (jitter > 0 ? .84f : -.84f) + span * (.48f / steps);
                    fx.Streak(next, elbow, width * .91f, width * .52f, core, glow);
                    fx.Streak(elbow, elbow + span / steps + side * jitter, width * .52f, 0, glow, Opacity(color, 0));
                }
                last = next;
            }
        }

        void DrawChain(Game game, CameraFrame frame, Camera camera, Flash hit, Vector3 start, float age, Color color)
        {
            if (age >= .42f || camera.orthographicSize > 64) return;
            float width = Mathf.Max(.07f, 2 * camera.orthographicSize / Mathf.Max(1, camera.pixelHeight));
            foreach (Unit victim in hit.ArcTargets)
            {
                if (victim == null || age < 0) break;
                // Dead units drop out of intel immediately. Keep their last pose only in open view.
                if (victim.Dead ? world.Config.Fog && !Friendly(game.Viewer, victim.Owner)
                    : world.Seen(game.Viewer, victim) != Visibility.Visible) continue;
                Vector3 end = Pose(victim, game.Alpha) + Vector3.up * (.58f * victim.Def.Radius);
                float power = color.a * (1 - Mathf.SmoothStep(0, 1, age / .26f));
                Lightning(frame.Flight, camera, start, end, width, color, power, victim.Id + Mathf.FloorToInt(age * 19));
                frame.Flight.Glow(end, width * 6, Opacity(color, power));
                start = end;
                age -= .04f;
            }
        }

        static void DrawRayContact(CameraFrame frame, Camera camera, Vector3 end, float targetRadius,
            RayLook look, Color energy, float power, float age, float detail, float pixel)
        {
            // Keep the light at the hit. Bias the sprites towards the camera so the hull
            // doesn't bury their core, without shifting the contact on screen.
            float size = .12f + 4 * look.Width;
            Vector3 center = end - camera.transform.forward * Mathf.Max(.35f * size, .55f * targetRadius);
            float flicker = .9f + .1f * Mathf.Sin(age * 43);
            frame.Lights.Add(end, energy, .8f + size * 1.7f, power * flicker * .61f);
            var fx = frame.Flight;
            float radius = Mathf.Max(4.5f * pixel, size * flicker);
            fx.Glow(center, radius * 1.6f, Opacity(energy, power * .78f));
            fx.Glow(center, radius * .72f, Opacity(Ivory, power));
            float strength = power * detail;
            if (strength < .03f || fx.Count >= (look.Heavy ? 4096 : 2048)) return;

            // Stagger the sparks over the whole beam lifetime, including between damage pulses.
            bool pull = look.Profile == RayLook.Shape.Tractor;
            int count = look.Heavy ? 6 : 3;
            float width = Mathf.Max(.9f * pixel, size * .08f);
            for (int i = 0; i < count; i++)
            {
                float cycle = age * 4.5f + i / (float)count;
                int wave = Mathf.FloorToInt(cycle);
                float t = cycle - wave;
                float angle = i * (2 * Mathf.PI / count) + wave * look.Impact.Spin;
                float reach = size * (1.1f + Hash01(wave, i));
                Vector3 offset = (Radial(angle) + Vector3.up * (.68f * look.Impact.Rise)) * reach;
                float travel = pull ? 1 - t : t;
                Vector3 tip = center + offset * travel;
                Vector3 tail = center + offset * (pull ? travel + .29f : Mathf.Max(0, travel - .29f));
                float flash = strength * Mathf.Sin(Mathf.PI * t);
                fx.Streak(tail, tip, 0, width, Opacity(energy, 0), Opacity(Ivory, flash));
                fx.Glow(tip, width * 3, Opacity(energy, flash));
            }
        }

        static void DrawRay(CameraFrame frame, Camera camera, Vector3 start, Vector3 end,
            float? targetRadius, float power, Color energy, bool sourceVisible, bool targetVisible, RayLook look,
            float age, float duration)
        {
            if (power <= 0) return;
            float zoom = camera.orthographicSize;
            float pixel = 2 * zoom / Mathf.Max(1, camera.pixelHeight);
            float detail = Mathf.InverseLerp(54, 23, zoom);
            float phase = age * look.Rate;
            float beat = Mathf.Sin(phase * (2 * Mathf.PI));
            float life = Mathf.Clamp01(age / Mathf.Max(.01f, duration));
            float width = Mathf.Max(1.22f * pixel, look.Width * (1 + .073f * beat - .12f * life));
            bool focus = look.Profile == RayLook.Shape.Focus;
            bool fan = look.Profile == RayLook.Shape.Fan;
            float source = focus ? Mathf.Lerp(1, look.Spread, detail) : 1;
            float target = fan ? Mathf.Lerp(1, look.Spread, detail) : 1;
            float opacity = power * Mathf.Lerp(.55f, .68f, detail);
            if (look.Profile == RayLook.Shape.Pulse || look.Profile == RayLook.Shape.Tractor)
                opacity *= .69f;
            var fx = frame.Flight;
            bool discharge = look.Heavy && look.Profile == RayLook.Shape.Discharge && detail > .1f;
            if (!discharge)
                fx.Streak(start, end, width * source, width * target,
                    Opacity(energy, opacity * (focus ? .55f : 1)), Opacity(energy, opacity * (fan ? .43f : .86f)));
            if (look.Heavy)
            {
                if (discharge)
                    Lightning(fx, camera, start, end, width, energy, power, Mathf.FloorToInt(age * 21 + start.x));
                else
                {
                    fx.Streak(start, end, width * 2.6f, width * 2, Opacity(energy, power * .29f), Opacity(energy, power * .18f));
                    fx.Streak(start, end, width * .39f, width * .48f, Opacity(Ivory, power * .86f), Opacity(Ivory, power * .61f));
                }
                if (sourceVisible) fx.Glow(start, width * 6, Opacity(energy, power * (.83f + beat * .14f)));
            }
            if (sourceVisible)
            {
                float pulse = age / (look.Heavy ? .19f : .11f);
                float ignition = look.Profile == RayLook.Shape.Tractor ? 0 : detail * (1 - Mathf.SmoothStep(0, 1, pulse));
                frame.Lights.Add(start, energy, 1.43f + look.Width * 9, power * .46f + ignition * .69f);
                if (detail > 0) fx.Glow(start, .1f + width * 1.65f, Opacity(energy, power * detail * .43f));
                if (ignition > .01f && frame.Canvas.InView(start, 4))
                {
                    float scale = .28f + look.Width * 5;
                    fx.Glow(start, scale * 1.27f, Opacity(energy, ignition));
                    fx.Glow(start, scale * .43f, Opacity(Ivory, ignition));
                    if (look.Heavy && scale > pixel * 7)
                        DrawMuzzleWave(fx, start, (end - start).normalized, scale, pulse, energy, ignition);
                }
            }
            if (targetVisible && targetRadius.HasValue && frame.Canvas.InView(end, 5))
                DrawRayContact(frame, camera, end, targetRadius.Value, look, energy, power, age, detail, pixel);
            if (discharge || detail <= 0 || power < .03f) return;

            Vector3 span = end - start;
            float length = span.magnitude;
            if (length < width * 14) return;
            float strength = detail * power;
            if (look.Heavy)
            {
                bool reverse = look.Profile == RayLook.Shape.Tractor;
                fx.Torrent(start, end, width * 4.2f, Opacity(energy, strength), (reverse ? -1 : 1) * age * 37);
                if (sourceVisible && targetVisible)
                {
                    float u = Mathf.Repeat(age * 2.6f, 1);
                    Vector3 crest = start + span * (reverse ? 1 - u : u);
                    float heat = strength * Mathf.Clamp01(9 * Mathf.Min(u, 1 - u));
                    if (heat > .01f && frame.Canvas.InView(crest, width * 9))
                    {
                        frame.Lens(crest, width * 9, Opacity(energy, heat));
                        fx.Orb(crest, width * 3.1f, Opacity(energy, heat), age * 17);
                        frame.Lights.Add(crest, energy, 1 + width * 14, heat);
                    }
                }
            }
            if (focus || fan || look.Profile == RayLook.Shape.Needle)
            {
                float intensity = strength * (.27f + .08f * beat);
                fx.Streak(start, end, width * .55f, width * .49f, Opacity(energy, intensity), Opacity(energy, intensity * .86f));
                return;
            }
            if (look.Profile == RayLook.Shape.Pulse)
            {
                float u = Mathf.Repeat(phase, 1);
                float extent = look.Spread;
                float front = Mathf.Min(1, u + .24f * extent);
                Vector3 tip = start + span * u;
                Color peak = Opacity(energy, strength * .58f * Mathf.Clamp01(Mathf.Min(u, 1 - u) * 18));
                Color clear = Opacity(energy, 0);
                fx.Streak(start + span * Mathf.Max(0, u - extent), tip, width, width * 1.95f, clear, peak);
                fx.Streak(tip, start + span * front, width * 1.95f, width * .5f, peak, clear);
                return;
            }

            Vector3 side = Vector3.Cross(camera.transform.forward, span);
            float projected = side.magnitude;
            if (projected < pixel * 24) return;
            side *= Mathf.Min(projected * .028f, width * look.Spread) * detail / projected;
            float thread = Mathf.Max(pixel * .91f, width * .49f);
            if (look.Profile == RayLook.Shape.Split)
            {
                Color filament = Opacity(energy, strength * (.29f + .05f * beat));
                Color low = Opacity(energy, strength * .09f);
                Vector3 offset = side * (.93f + .07f * beat);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector3 a = start + span * .095f + offset * sign;
                    Vector3 b = end - span * .14f + offset * sign;
                    fx.Streak(start, a, thread, thread, low, filament);
                    fx.Streak(a, b, thread, thread, filament, filament);
                    fx.Streak(b, end, thread, thread, filament, low);
                }
                return;
            }

            bool pull = look.Profile == RayLook.Shape.Tractor;
            int pieces = pull ? 10 : Mathf.Clamp(Mathf.CeilToInt(length * .39f), 5, 11);
            Vector3 last = start;
            Vector3 opposite = start;
            Color previous = Opacity(energy, strength * .13f);
            for (int j = 1; j <= pieces; j++)
            {
                float u = j / (float)pieces;
                float window = 4 * u * (1 - u);
                float wave = Mathf.Cos((u * 2 + phase) * (2 * Mathf.PI));
                float displacement = pull ? .78f + .22f * wave : .71f * Mathf.Sin(phase * 5 + j * 7.53f) + .29f * wave;
                Vector3 middle = j == pieces ? end : start + span * u;
                Vector3 deviation = side * (window * displacement);
                Color color = Opacity(energy, strength * (.30f + .15f * wave));
                fx.Streak(last, middle + deviation, thread, thread, previous, color);
                if (pull)
                {
                    fx.Streak(opposite, middle - deviation, thread, thread, previous, color);
                    opposite = middle - deviation;
                }
                last = middle + deviation;
                previous = color;
            }
        }
    }
}
