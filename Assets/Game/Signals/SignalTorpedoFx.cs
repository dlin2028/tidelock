using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        static void TorpedoFx(in WeaponFx f)
        {
            if (f.Stage == FxStage.Impact)
            {
                TorpedoColumn(f);
                return;
            }

            Vector3 side = WakeNormal(f.Axis);
            Color foam = Color.Lerp(Spindrift, Color.white, .68f);
            float s = f.Size, age = f.Age;
            if (f.Stage == FxStage.Flight)
            {
                // Only the screw and the detached blade tips live here. The long wake
                // follows the recorded path through turns in DrawWakes.
                bool immersed = f.Start.y <= 0;
                float run = Mathf.Clamp01(age * 9);
                float density = f.Strength * run * (immersed ? .87f : .19f);
                float width = s * (f.Cue == PayloadCue.HeavyTorpedo ? .14f : .095f);
                Vector3 stern = f.End;
                Vector3 tail = stern - f.Axis * (s * run * .96f);
                Vector3 up = Vector3.Cross(side, f.Axis);
                Color wash = f.Cue == PayloadCue.Corrosive ? Color.Lerp(Spindrift, CorrosiveVapor, .53f) : foam;
                f.Strip(Motif.Plume, stern, tail, width, width * 2.3f, wash, density, 0);
                const int count = 5;
                for (int i = 0; i < count; ++i)
                {
                    float u = Mathf.Repeat(age * 3.9f + i / (float)count, 1);
                    float phase = (age - u / 3.9f) * 38 + f.Random(7) * 6.28f;
                    Vector3 blade = side * Mathf.Cos(phase) + up * Mathf.Sin(phase);
                    Vector3 p = Vector3.Lerp(stern, tail, u) + blade * (width * (.58f + 1.25f * u));
                    if (immersed) p.y = Mathf.Min(0, p.y + s * .19f * u * u);
                    float alpha = density * Mathf.Sin(u * Mathf.PI);
                    f.Sprite(Motif.Mist, p, width * (.53f + u), wash, alpha, phase);
                    if ((i & 1) == 0)
                        f.Sprite(Motif.Spark, p, Mathf.Max(f.Pixel, width * .42f), foam, alpha * .58f, phase);
                }
                return;
            }

            // Pressure bleeds off before the tube opens. A dropped weapon instead
            // leaves a pair of short condensation streams in the slipstream.
            bool priming = f.Stage == FxStage.Charge;
            bool airborne = f.Start.y > .5f * s;
            if (!priming && age >= .77f) return;
            float t = priming ? f.T : Mathf.Clamp01(age / .77f);
            float fade = f.Strength * (priming ? t * t : (1 - t) * (1 - t) * (1 - f.T));
            Vector3 drift = airborne ? -f.Axis : Vector3.up;
            Vector3 vent = f.Start + f.Axis * (s * .12f);
            float extent = priming ? .1f * t : 1 - Mathf.Exp(-age * 12);
            Vector3 flow = (airborne ? Vector3.down * .32f - f.Axis : f.Axis) * (extent * s);
            if (!priming) f.Strip(Motif.Plume, vent, vent + flow, .11f * s, .31f * s, foam, fade, .36f * fade);
            for (int i = 0; i < 5; ++i)
            {
                float u = Mathf.Clamp01((t - .055f * i) * 1.42f);
                float jitter = f.Random(9 + i);
                Vector3 lip = vent + side * (s * (i % 2 == 0 ? 1 : -1) * (.09f + jitter * u * .19f));
                Vector3 p = lip + flow * (.4f + jitter) + drift * (s * u * (priming ? .23f : .64f));
                float alpha = fade * (.51f + .29f * jitter) * Mathf.Clamp01(u * 9);
                f.Sprite(Motif.Mist, p, s * (.09f + (priming ? .08f : .23f) * u), foam, alpha, jitter * 6);
                if (!airborne)
                    f.Sprite(Motif.Spark, p + Vector3.up * (s * .1f), s * .047f, Spindrift, alpha, jitter * 4);
            }
        }

        // Small rounds share the same water response as torpedoes, at a lower impulse.
        static void TorpedoColumn(in WeaponFx f)
        {
            bool deep = f.Surface == StrikeSurface.Submerged;
            bool light = f.Gun.Kind == ShotKind.Bolt || f.Cue == PayloadCue.HiveScreen;
            float s = f.Size * (light ? .63f : 1);
            float age = f.Age, strength = f.Strength * Mathf.Clamp01((1 - f.T) * 4);
            if (age >= (deep ? 1.36f : 1.49f)) return;
            float spin = f.Random(78) * Mathf.PI * 2;
            Vector3 p = f.Start;
            if (!deep) p.y = .052f;
            Color foam = Color.Lerp(Spindrift, Color.white, .78f);
            Color water = f.Cue == PayloadCue.Corrosive ? Color.Lerp(Spindrift, CorrosiveVapor, .61f) : Spindrift;

            // Light from the detonation is filtered by the water and gone before the spray peaks.
            float flash = Mathf.Clamp01(1 - age / .106f);
            if (flash > 0)
            {
                float power = flash * flash * strength;
                f.Sprite(Motif.Flash, p, s * (.43f + .69f * (1 - flash)), foam, power, spin);
                f.Sprite(Motif.Halo, p, s * 1.51f, water, .76f * power);
                f.Light(p + Vector3.up * (s * .16f), water, s * 2.44f, power * 1.4f);
            }
            if (deep)
            {
                // A pressure bubble rebounds, then separates into rising foam. Keep
                // the gas below the surface, even for a shallow underwater contact.
                float travel = 1 - Mathf.Exp(-age * 7);
                float pulse = travel * (.53f + .35f * Mathf.Sin(age * 18) * Mathf.Exp(-age * 3));
                float opacity = strength * Mathf.Clamp01(1 - age / 1.36f);
                f.Sprite(Motif.Shock, p, s * 1.83f * travel, water, opacity * (1 - travel), spin);
                for (int i = 0; i < 8; i++)
                {
                    float u = Mathf.Clamp01((age - .021f * i) * 1.13f);
                    float buoyancy = .45f + f.Random(i);
                    Vector3 axis = Radial(spin + i * 2.4f);
                    Vector3 pocket = p + axis * (s * (pulse + u * .35f) * f.Random(i + 20));
                    pocket.y = Mathf.Min(-.04f, p.y + s * buoyancy * age);
                    float density = opacity * Mathf.Clamp01(u * 13);
                    f.Sprite(Motif.Mist, pocket, s * (.16f + .26f * u), water, density, spin + i + u);
                    f.Sprite(Motif.Spark, pocket, s * .087f, foam, density * .53f, spin + i);
                }
                return;
            }

            // Break the waterline into tangent strips so the wash lies on the
            // surface from every camera angle. The crest outruns the falling spray.
            float wash = Mathf.Clamp01(age / 1.49f);
            float radius = s * (.18f + 2.31f * Mathf.Sqrt(wash));
            float opacityRim = strength * Mathf.Clamp01(age * 9) * (1 - wash);
            const int count = 9;
            Vector3 previous = p + Radial(spin) * radius;
            for (int i = 1; i <= count; i++)
            {
                float edge = i == count ? 1 : .91f + f.Random(i + 29) * .18f;
                Vector3 next = p + Radial(spin + i * (Mathf.PI * 2 / count)) * (radius * edge);
                float width = s * (.08f + .16f * wash + f.Random(i + 48) * .09f);
                f.Wake(previous, next, width, width * .8f, foam, opacityRim * .86f, opacityRim * .52f);
                previous = next;
            }

            // Staggered jets fan out from one entry point. Their bases collapse first;
            // loose droplets continue along the tangent, then kick up a second spray.
            float height = f.Cue == PayloadCue.HeavyTorpedo ? 1.94f : light ? .96f : 1.48f;
            Vector3 drift = new Vector3(f.Axis.x, 0, f.Axis.z) * .35f;
            for (int i = 0; i < 5; ++i)
            {
                float grain = f.Random(i);
                float u = (age - .019f * i) / (.68f + .39f * grain);
                if (u <= 0 || u > 1.22f) continue;
                Vector3 outward = Radial(spin + i * 2.4f) * (1.5f - grain) + drift;
                float lift = 4 * height * (.51f + .49f * grain);
                if (u < 1)
                {
                    Vector3 tip = p + (outward + Vector3.up * (lift * (1 - u))) * (s * u);
                    float density = strength * Mathf.Clamp01(u * 9) * (1 - u);
                    f.Strip(Motif.Plume, p + outward * (s * u * .52f), tip,
                        .26f * s, .14f * s, water, density, density * .86f);
                    f.Sprite(Motif.Mist, tip, (.18f + .33f * u) * s, foam, density, spin + i - u);
                    Vector3 velocity = outward * 1.31f + Vector3.up * (lift * (1 - 2 * u));
                    Vector3 drop = tip + outward * (.31f * s * u);
                    f.Strip(Motif.Tracer, drop - velocity * (s * .04f), drop,
                        s * .009f, Mathf.Max(f.Pixel, s * .026f), foam, 0, strength * .58f * Mathf.Clamp01(u * 6));
                }
            }
        }
    }
}
