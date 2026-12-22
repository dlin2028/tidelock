using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        static void DisruptorFx(in WeaponFx f)
        {
            Color corona = Color.Lerp(f.Tint, new Color(.19f, .41f, 1), .34f);
            Color core = Color.Lerp(corona, Ivory, .72f);
            switch (f.Stage)
            {
                case FxStage.Charge: DisruptorCharge(f, corona, core); break;
                case FxStage.Muzzle: DisruptorRelease(f, corona, core); break;
                case FxStage.Flight: DisruptorChannel(f, corona, core); break;
                case FxStage.Impact: DisruptorImpact(f, corona, core); break;
            }
        }

        static void DisruptorCharge(in WeaponFx f, Color corona, Color core)
        {
            float s = f.Size, t = f.T;
            float pinch = t * t;
            float current = f.Strength * pinch;
            Vector3 focus = f.Start + f.Axis * (.09f * s);
            Vector3 side = WakeNormal(f.Axis), up = Vector3.Cross(f.Axis, side);
            float turn = f.Random(30) * 6.28f + 3 * pinch;
            f.Sprite(Motif.Halo, focus, s * (.31f + .29f * t), corona, .62f * current);
            f.Sprite(Motif.Spark, focus, .31f * s, core, current, turn);
            f.Light(focus, corona, 1.34f * s, current * .76f);

            // Inward streamers brighten as their ends converge on the electrode.
            for (int i = 0; i < 4; i++)
            {
                float delay = .26f * f.Random(i);
                float u = Mathf.Clamp01((t - delay) / (1 - delay));
                float angle = turn + 2.4f * i + .5f * f.Random(i + 5);
                Vector3 normal = side * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                Vector3 outer = focus + s * (normal * (.42f + .32f * f.Random(i + 10)) - f.Axis * .26f);
                Vector3 tip = Vector3.Lerp(outer, focus, u * u);
                float strength = f.Strength * u * (1 - u) * 3.6f;
                f.Strip(Motif.Filament, outer, tip, s * .12f, s * .057f, corona, 0, strength);
                f.Sprite(Motif.Spark, tip, .103f * s, core, strength, angle);
            }
            f.Sprite(Motif.Arc, focus, s * (.51f - .35f * pinch), corona, .63f * current, -turn);
        }

        static void DisruptorRelease(in WeaponFx f, Color corona, Color core)
        {
            float s = f.Size, age = f.Age;
            if (age >= .59f) return;
            Vector3 p = f.Start + f.Axis * (.09f * s);
            float flash = f.Strength * (1 - Mathf.SmoothStep(0, 1, age / .102f));
            if (flash > 0)
            {
                f.Sprite(Motif.Flash, p, .68f * s, core, flash, f.Random(2) * 6.28f);
                f.Light(p, corona, s * 2.2f, 1.24f * flash);
                f.Sprite(Motif.Flare, p, 1.09f * s, corona, flash * .61f, 0, .43f);
            }

            // Ionized air leaves the muzzle in short, curling ribbons.
            Vector3 side = WakeNormal(f.Axis);
            for (int i = 0; i < 3; i++)
            {
                float u = (age - .035f * i) / (.29f + .19f * f.Random(i));
                if (u <= 0 || u >= 1) continue;
                float curl = Mathf.Sin(i * 4.3f + u * 5);
                float energy = f.Strength * (1 - u) * (1 - u);
                Vector3 a = p + s * u * (Vector3.up * .34f + side * (.22f * curl));
                Vector3 b = a + s * (f.Axis * (.34f + .46f * u) + Vector3.up * (.46f * u));
                f.Strip(Motif.Filament, a, b, s * .09f, s * (.09f + .13f * u), corona, energy, 0);
                f.Sprite(Motif.Mist, b, s * (.22f + .24f * u), Spindrift, .61f * u * energy, curl);
            }
        }

        static void DisruptorChannel(in WeaponFx f, Color corona, Color core)
        {
            // Draw short-lived branches around the main ray. Only change the path between pulses.
            Vector3 span = f.End - f.Start;
            float s = Mathf.Min(f.Size, .18f * span.magnitude);
            if (s <= .001f) return;
            Vector3 side = WakeNormal(f.Axis), up = Vector3.Cross(f.Axis, side);
            float width = Mathf.Max(f.Pixel * 2.3f, s * .105f);
            for (int i = 0; i < 3; i++)
            {
                float cycle = f.Age * (5.7f + f.Random(i) * 3) + f.Random(i + 4);
                int strike = Mathf.FloorToInt(cycle);
                float t = cycle - strike;
                float power = f.Strength * Mathf.Clamp01(t * 8) * (1 - t);
                int key = strike * 17 + i * 3;
                float along = .065f + .56f * f.Random(key + 15);
                float angle = f.Random(key + 16) * 6.28f;
                Vector3 normal = side * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                Vector3 a = f.Start + span * along;
                Vector3 b = a + span * (.18f + .16f * f.Random(key + 17));
                Vector3 knee = Vector3.Lerp(a, b, .36f + .17f * t) + normal * (s * (.23f + .2f * t));
                f.Strip(Motif.Fork, a, knee, width, width, corona, .84f * power, power);
                f.Strip(Motif.Fork, knee, b, width, width * .71f, core, power, power * .48f);
                f.Strip(Motif.Fork, knee, knee + s * (normal * .44f + f.Axis * .62f),
                    width * .64f, width * .23f, corona, power * .87f, 0);
            }
        }

        static void DisruptorImpact(in WeaponFx f, Color corona, Color core)
        {
            float s = f.Size, age = f.Age;
            if (age >= .69f) return;
            bool water = f.Surface is StrikeSurface.Water or StrikeSurface.Submerged;
            bool hull = f.Surface == StrikeSurface.Hull;
            bool soil = f.Surface == StrikeSurface.Ground;
            Vector3 p = f.Start;
            float flash = f.Strength * (1 - Mathf.SmoothStep(0, 1, age / .115f));
            float turn = f.Random(37) * 6.28f;
            if (flash > 0)
            {
                f.Sprite(Motif.Halo, p, 1.36f * s, corona, .74f * flash);
                f.Sprite(Motif.Flash, p, .84f * s, core, flash, turn);
                f.Sprite(Motif.Flare, p, 1.26f * s, core, .67f * flash, 0, .52f);
            }

            // The arc strikes a few conductive points. A weaker return stroke follows the
            // same path after the initial flash, briefly illuminating the disturbed surface.
            float illumination = flash;
            float width = Mathf.Max(2f * f.Pixel, s * .125f);
            for (int i = 0; i < 4; i++)
            {
                Vector3 radial = Radial(turn + 2.4f * i + f.Random(i));
                Vector3 tip = p + radial * (s * (.43f + .54f * f.Random(5 + i)) * (water ? 1.42f : 1));
                if (hull) tip.y += s * (.58f * f.Random(10 + i) - .18f);
                else if (!water && !soil) tip.y += s * (f.Random(10 + i) - .5f);
                float delay = .035f * f.Random(15 + i);
                float local = age - delay;
                if (local < 0) continue;
                float echo = .13f + .24f * f.Random(20 + i);
                float strike = Mathf.Clamp01(1 - local / .115f);
                float back = Mathf.Clamp01(1 - Mathf.Abs(local - echo) / .067f);
                float power = f.Strength * (strike + .68f * back);
                if (power > 0)
                {
                    illumination = Mathf.Max(illumination, power);
                    Vector3 knee = Vector3.Lerp(p, tip, .59f) + Vector3.up * (s * (water ? .06f : .31f));
                    f.Strip(Motif.Fork, p, knee, width, width, corona, power, power);
                    f.Strip(Motif.Fork, knee, tip, width, .59f * width, core, power, power);
                    f.Sprite(Motif.Spark, tip, s * .24f, core, power, turn + i);
                    f.Strip(Motif.Fork, knee, tip + Vector3.Cross(radial, Vector3.up) * (.35f * s),
                        .68f * width, .31f * width, corona, power, 0);
                }
                float u = local / (.43f + .22f * f.Random(25 + i));
                if (u >= 1) continue;
                float fade = f.Strength * Mathf.Clamp01(12 * u) * (1 - u) * (1 - u);
                Vector3 drift = radial * (soil ? .69f : .24f) + Vector3.up * (water ? 1.45f : .84f);
                Vector3 source = Vector3.Lerp(p, tip, .77f);
                Vector3 gas = source + (drift * s + SmokeWind * .22f) * u;
                if (soil || water || hull)
                    f.Sprite(soil ? Motif.Dust : water ? Motif.Mist : Motif.Smoke, gas,
                        s * (.18f + .53f * u), soil ? Vapor : water ? Spindrift : Soot, fade * .56f, turn + i + u);
                else
                    f.Strip(Motif.Filament, source, gas, width, .47f * width, corona, 0, fade);
            }
            if (illumination > 0) f.Light(p + Vector3.up * (.21f * s), corona, 2.47f * s, 1.53f * illumination);
        }
    }
}
