using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        static void AntiTorpedoFx(in WeaponFx f)
        {
            Color water = Color.Lerp(new Color(.17f, .72f, .78f), f.Tint, .32f);
            Color foam = Color.Lerp(Spindrift, Color.white, .58f);
            switch (f.Stage)
            {
                case FxStage.Charge:
                case FxStage.Muzzle:
                    CountermeasureTube(f, water, foam);
                    break;
                case FxStage.Flight:
                    CountermeasureWake(f, water, foam);
                    break;
                case FxStage.Impact:
                    CountermeasurePulse(f, water, foam);
                    break;
            }
        }

        static void CountermeasureTube(in WeaponFx f, Color water, Color foam)
        {
            bool vent = f.Stage == FxStage.Charge;
            float s = f.Size, age = f.Age;
            if (age >= .86f) return;
            Vector3 side = WakeNormal(f.Axis);
            Vector3 lip = f.Start + f.Axis * (.08f * s);
            // Air bleeds from the valve before the compressed water leaves the tube.
            float push = vent ? .24f * f.T * f.T : 1 - .76f * Mathf.Exp(-14 * age);
            float pressure = f.Strength * (vent ? f.T : Mathf.Clamp01(1 - age / .33f) * Mathf.Exp(-9 * age));
            Vector3 front = lip + f.Axis * (s * push);
            f.Strip(Motif.Plume, lip, front, .08f * s, (.11f + .22f * push) * s, foam, pressure, .1f * pressure);
            if (!vent && age < .12f)
            {
                float pulse = f.Strength * (1 - age / .12f);
                f.Sprite(Motif.Halo, lip, s * .48f, water, pulse);
                f.Light(lip, water, 1.4f * s, .52f * pulse);
                f.Strip(Motif.Tracer, lip, front, .055f * s, .14f * s, foam, pulse, 0);
            }

            for (int i = 0; i < 4; i++)
            {
                float offset = f.Random(i + 13);
                float u = vent ? f.T * 1.32f - i * .14f : (age - i * .021f) / (.36f + .39f * offset);
                if (u <= 0 || u >= 1) continue;
                float spread = (f.Random(i) - .5f) * (vent ? .19f : .56f);
                float advance = vent ? u * .16f : push * (.32f + .64f * offset);
                Vector3 bead = lip + s * (f.Axis * advance + side * (spread * (.35f + u))
                    + Vector3.up * (u * (vent ? .27f : .67f)));
                if (lip.y < 0) bead.y = Mathf.Min(0, bead.y);
                float alpha = f.Strength * Mathf.Clamp01(9 * u) * (1 - u * u);
                if (!vent) alpha *= Mathf.Clamp01((1 - f.T) * 6);
                float r = s * (vent ? .066f : .126f) * (.66f + offset + .73f * u);
                f.Sprite(Motif.Mist, bead, r, foam, alpha, spread * 13 + u);
                if (i % 2 == 0)
                    f.Sprite(Motif.Shock, bead + side * (.44f * r), .41f * r, Spindrift, .54f * alpha, i);
            }
        }

        static void CountermeasureWake(in WeaponFx f, Color water, Color foam)
        {
            // A narrow white thread cores the short, wider cavitation sheath.
            float s = f.Size, run = Mathf.Clamp01(15 * f.Age);
            float width = Mathf.Max(.052f * s, f.Pixel);
            Vector3 stern = f.End, aft = -f.Axis * (s * run), side = WakeNormal(f.Axis);
            float power = f.Strength * run;
            f.Strip(Motif.Tracer, stern, stern + aft * 1.48f, width, .36f * width, foam, .86f * power, 0);
            f.Strip(Motif.Plume, stern, stern + aft * .86f, .07f * s, .24f * s, water, .72f * power, 0);
            for (int sign = -1; sign <= 1; sign += 2)
                f.Strip(Motif.Filament, stern, stern + aft + side * (sign * .15f * s * run),
                    width, .65f * width, Spindrift, .38f * power, 0);

            for (int i = 0; i < 3; i++)
            {
                float u = Mathf.Repeat(5 * f.Age + f.Random(i + 18), 1);
                float drift = (.5f - f.Random(i)) * (.12f + .44f * u);
                Vector3 bead = stern + u * aft + s * run * (side * drift + Vector3.up * (.16f * u * u));
                float alpha = power * 4 * u * (1 - u);
                f.Sprite(Motif.Mist, bead, (.07f + .11f * u) * s, foam, .63f * alpha, i + u);
                if (i % 2 == 0)
                    f.Sprite(Motif.Shock, bead, .06f * s, foam, .49f * alpha, i);
            }
        }

        static void CountermeasurePulse(in WeaponFx f, Color water, Color foam)
        {
            bool deep = f.Surface == StrikeSurface.Submerged;
            float s = f.Size, age = f.Age, power = f.Strength * Mathf.Clamp01((1 - f.T) * 6);
            if (age >= (deep ? 1.2f : .84f)) return;
            Vector3 p = f.Start;
            float azimuth = f.Random(34) * 6.28f;
            if (age < .13f)
            {
                float flash = power * (1 - age / .13f);
                f.Sprite(Motif.Flash, p, .61f * s, foam, flash, azimuth);
                f.Sprite(Motif.Halo, p, 1.27f * s, water, flash);
                f.Light(p, water, s * 2.75f, flash * 1.35f);
            }

            // The cavity rebounds once. Its second front travels through dispersed foam.
            for (int i = 0; i < 2; i++)
            {
                float u = (age - .17f * i) / (.41f + .15f * i);
                if (u < 0 || u >= 1) continue;
                float radius = s * (.16f + 1.68f * Mathf.Sqrt(u)) * (1 - .29f * i);
                f.Sprite(Motif.Shock, p, radius, i == 0 ? foam : water, power * (1 - u) * (.8f - .34f * i),
                    0, deep ? 1 : .48f);
            }

            // At depth, bubbles brake and rise. At the surface, the same impulse throws short jets.
            for (int i = 0; i < 6; i++)
            {
                float scatter = f.Random(i + 11);
                float launch = age - f.Random(i) * .072f;
                float life = (deep ? .74f : .38f) + .38f * scatter;
                float u = launch / life;
                if (u <= 0 || u >= 1) continue;
                Vector3 axis = Radial(azimuth + i * 2.4f + .64f * scatter);
                float reach = .31f + .86f * f.Random(i + 23);
                float spread = deep ? .75f * (1 - Mathf.Exp(-7 * u)) : 1.32f * u;
                float rise = deep ? u * (.72f + scatter) : u * (1 - u) * (2.1f + 3 * scatter);
                Vector3 tip = p + s * (axis * (reach * spread) + Vector3.up * rise);
                if (deep) tip.y = Mathf.Min(-.02f, tip.y);
                float alpha = power * Mathf.Clamp01(15 * u) * (1 - u * u);
                float r = s * (.13f + .14f * scatter + .12f * u);
                f.Sprite(Motif.Mist, tip, r, foam, alpha, .6f * axis.x + u, deep ? 1 : 1.4f);
                if (deep)
                    f.Sprite(Motif.Shock, tip + axis * (.6f * r), .38f * r, foam, .54f * alpha, i);
                else if (u < .59f)
                    f.Strip(Motif.Plume, p + axis * (.44f * s * reach * spread), tip,
                        .09f * s, r, Spindrift, alpha * (1 - u / .59f), 0);
                if (i % 2 == 0)
                {
                    Vector3 glint = tip + axis * r;
                    f.Sprite(Motif.Spark, glint, .49f * r, foam, alpha * (.65f - .49f * u), i);
                }
            }
        }
    }
}
