using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        static void TacticalFx(in WeaponFx f)
        {
            switch (f.Stage)
            {
                case FxStage.Charge:
                case FxStage.Muzzle:
                    TacticalLaunch(f);
                    break;
                case FxStage.Flight:
                    TacticalMotor(f);
                    break;
                case FxStage.Impact:
                    TacticalBlast(f);
                    break;
            }
        }

        static void TacticalLaunch(in WeaponFx f)
        {
            // The two pressure relief ports open in sequence. The gas already
            // outside the tube keeps moving when the booster lights.
            bool priming = f.Stage == FxStage.Charge;
            float s = f.Size, age = f.Age;
            float power = priming ? f.Strength : f.Strength * Mathf.SmoothStep(1, 0, (f.T - .8f) * 5);
            float ventTime = priming ? f.T * .32f : .32f + age;
            Vector3 side = WakeNormal(f.Axis);
            Color steam = Color.Lerp(Spindrift, Ivory, .65f);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector3 outboard = side * sign;
                Vector3 lip = f.Start + outboard * (.13f * s);
                const int count = 2;
                for (int i = 0; i < count; i++)
                {
                    float u = (ventTime - (.05f + sign * .047f) - i * .14f) / .62f;
                    if (u <= 0 || u >= 1) continue;
                    float opacity = power * Mathf.Clamp01(13 * u) * (1 - u) * (1 - u);
                    Vector3 p = lip + s * (outboard * (.82f * Mathf.Sqrt(u)) + Vector3.up * (u * u * .86f));
                    f.Sprite(Motif.Mist, p, s * (.13f + .51f * u), steam, opacity, sign * (u + i));
                    if (i == 0)
                        f.Strip(Motif.Plume, lip, p, s * .034f, s * .135f, steam, opacity, .23f * opacity);
                }
            }
            if (priming) return;

            // Expansion along the deck gives way to a rising, wind-blown column.
            float heat = power * Mathf.Exp(-age * 14);
            for (int i = 0; i < 5; i++)
            {
                float u = (age - .021f * i) / (.83f + .36f * f.Random(i));
                if (u <= 0 || u >= 1) continue;
                float roll = u / (.085f + u);
                Vector3 outward = Radial(6.28f * f.Random(17) + 2.4f * i);
                Vector3 p = f.Start + outward * (s * roll * (.56f + .58f * f.Random(8 + i)))
                    + Vector3.up * (s * (u * u + u * f.Random(i))) + SmokeWind * (.64f * u);
                float density = Mathf.Clamp01(20 * u) * (1 - u * u) * power;
                f.Sprite(Motif.Smoke, p, s * (.23f + .7f * Mathf.Sqrt(u)), Color.Lerp(Vapor, Ivory, heat),
                    density * .63f, f.Random(i) * 6 + u * 1.6f);
            }
            if (f.Water || age >= .38f) return;
            Vector3 throat = f.Start + f.Axis * (.13f * s);
            f.Sprite(Motif.Flash, throat, .86f * s, Ivory, heat, f.Random(12) * 6);
            f.Light(throat, Gold, 2.3f * s, 1.6f * heat);
            f.Strip(Motif.Jet, throat, throat + f.Axis * (s * (.46f + 5 * age)),
                .24f * s, .11f * s, Fire, heat, heat * .4f);
        }

        static void TacticalMotor(in WeaponFx f)
        {
            // Shock cells contract with the transition to the cruise motor.
            float age = f.Age;
            float boost = 1 - Mathf.SmoothStep(0, 1, (age - .26f) / .38f);
            float burn = Mathf.Clamp01(age * 15) * f.Strength;
            float pulse = .95f + .05f * Mathf.Sin(51 * age + f.Seed);
            float length = Mathf.Min(f.Size, (f.Start - f.End).magnitude * 1.4f);
            float width = Mathf.Max(f.Pixel, length * (.073f + .038f * boost));
            Vector3 tail = -f.Axis * (length * (.87f + .66f * boost) * pulse);
            Color gas = Color.Lerp(f.Tint, Gold, boost * .67f);
            f.Strip(Motif.Jet, f.End, f.End + tail, width, width * .64f, gas, burn, .18f * burn);
            f.Sprite(Motif.Halo, f.End, width * 3, gas, .68f * burn * pulse);
            for (int i = 0; i < 2; i++)
            {
                float offset = .14f + .19f * i;
                float intensity = burn * (.8f - .18f * i);
                f.Strip(Motif.Tracer, f.End + tail * offset, f.End + tail * (offset + .105f),
                    width * .53f, width * .1f, Ivory, intensity, .12f * intensity);
            }
            Vector3 side = WakeNormal(f.Axis) * width;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector3 lip = f.End + side * (1.32f * sign);
                Vector3 drift = tail + side * (.52f * sign);
                f.Strip(Motif.Plume, lip, lip + drift, .14f * width, width * .78f, Ivory,
                    .34f * burn, 0);
            }
        }

        static void TacticalBlast(in WeaponFx f)
        {
            float age = f.Age, s = f.Size;
            float power = f.Strength * Mathf.SmoothStep(1, 0, (f.T - .8f) * 5);
            bool dirt = f.Surface == StrikeSurface.Ground;
            bool armor = f.Surface == StrikeSurface.Hull;
            Vector3 p = f.Start;
            Vector3 back = armor ? -f.Axis : Vector3.up;
            float angle = 6.28f * f.Random(29);
            float flash = power * Mathf.Exp(-age * 17);
            float heat = power * Mathf.Exp(-age * 6.8f);
            Color hot = Color.Lerp(Gold, Ivory, .7f);
            if (age < .37f)
            {
                float front = Mathf.Sqrt(age / .37f);
                heat *= 1 - Mathf.SmoothStep(0, 1, (age - .21f) / .16f);
                f.Light(p + back * (.32f * s), Color.Lerp(Fire, hot, flash), s * 3.2f, 2 * flash + heat);
                f.Sprite(Motif.Flash, p, s * (1.22f + front), hot, flash, angle);
                f.Sprite(Motif.Halo, p, s * 1.8f, Fire, heat * .68f);
                f.Sprite(Motif.Shock, p, s * (.25f + 2.2f * front), Ivory,
                    power * .45f * (1 - front), 0, dirt ? .63f : 1);
                f.Sprite(Motif.Flare, p, s * 2.3f, Ivory, .68f * flash);
            }

            // A low skirt of displaced earth or strips of scorched armor
            // peel back around the much faster flash.
            for (int i = 0; i < 4; i++)
            {
                float u = (age - i * .027f) / (1.12f + .46f * f.Random(11 + i));
                if (u < 0 || u >= 1) continue;
                Vector3 dir = Radial(angle + i * 2.4f);
                float roll = u / (.08f + u);
                Vector3 motion = dir * (dirt ? 1.52f : .71f) + back * (armor ? .49f : .12f);
                Vector3 center = p + s * (motion * roll + Vector3.up * (u * (dirt ? .46f : 1.28f)))
                    + SmokeWind * (.62f * u);
                float density = power * Mathf.Clamp01(19 * u) * (1 - u * u);
                f.Sprite(dirt ? Motif.Dust : Motif.Smoke, center, s * (.34f + .73f * Mathf.Sqrt(u)),
                    dirt ? Vapor : Soot, density * .74f, 6 * f.Random(i) + .87f * u);
                if (u < .32f)
                {
                    float fire = power * Mathf.Clamp01(38 * u) * (1 - Mathf.SmoothStep(0, 1, u / .32f));
                    f.Sprite(Motif.Ember, Vector3.Lerp(p, center, .68f), s * (.28f + .43f * roll),
                        Color.Lerp(Gold, Cinder, u * 4), fire, angle + i * 2 + u, 1.23f);
                }
            }

            // The casing opens into a fan. Follow fragments with their own
            // smoke trails sampled along the falling arc.
            for (int i = 0; i < 8; i++)
            {
                float u = (age - .046f * f.Random(31 + i)) / (.53f + .58f * f.Random(41 + i));
                if (u <= 0 || u >= 1) continue;
                Vector3 fan = Radial(angle + 2.4f * i + .51f * f.Random(51 + i));
                Vector3 step = fan * (1.3f + f.Random(61 + i)) + back * (armor ? 1.17f : .18f);
                Vector3 loft = Vector3.up * (1.6f + 4.3f * f.Random(71 + i));
                Vector3 tip = p + s * u * (step + loft * (1 - u));
                float fade = power * (1 - u * u);
                bool smoke = i < 2;
                float v = Mathf.Max(0, u - (smoke ? .28f : .12f));
                Vector3 tail = p + s * v * (step + loft * (1 - v));
                float width = Mathf.Max(f.Pixel, s * .045f);
                if (smoke)
                    f.Strip(Motif.Plume, tip, tail, width, .2f * s, Soot, fade, .18f * fade);
                else
                    f.Strip(Motif.Tracer, tip, tail, width, .25f * width, Color.Lerp(hot, Fire, u), fade, 0);
                if ((i & 1) == 0)
                    f.Sprite(smoke || dirt ? Motif.Shard : Motif.Spark, tip, width * 2,
                        smoke || dirt ? Soot : Gold, fade, angle + i + 14 * u);
            }
        }
    }
}
