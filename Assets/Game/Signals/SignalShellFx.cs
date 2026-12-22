using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        void ShellFx(in WeaponFx f)
        {
            bool driver = f.Cue == PayloadCue.MeridianDriver;
            bool aerosol = f.Cue is PayloadCue.Spore or PayloadCue.Corrosive;
            Color heat = driver ? DriverHeat : aerosol ? f.Tint : Color.Lerp(f.Tint, Fire, .39f);
            switch (f.Stage)
            {
                case FxStage.Charge: ShellPrimer(f, driver); break;
                case FxStage.Muzzle: ShellBrake(f, heat, driver); break;
                case FxStage.Flight: ShellTrace(f, heat, driver, aerosol); break;
                case FxStage.Impact: ShellBurst(f, heat, driver, aerosol); break;
            }
        }

        static void ShellPrimer(in WeaponFx f, bool driver)
        {
            float s = f.Size, t = f.T;
            Vector3 side = WakeNormal(f.Axis);
            if (driver)
            {
                // The accelerator draws filaments inward along the rails before discharge.
                for (int i = 0; i < 4; i++)
                {
                    float u = Mathf.Repeat(t * 1.75f + i * .39f, 1);
                    Vector3 rail = side * ((i % 2 == 0 ? -1 : 1) * (.09f + .14f * f.Random(i)));
                    Vector3 origin = f.Start + (rail - f.Axis * .83f) * ((1 - u) * s);
                    f.Strip(Motif.Fork, origin, f.Start, s * .08f, s * .025f, DriverHeat, 0,
                        f.Strength * Mathf.Sin(u * Mathf.PI) * t);
                }
                f.Sprite(Motif.Flare, f.Start, s * .73f, f.Tint, t * t * f.Strength);
                f.Light(f.Start, DriverHeat, 1.4f * s, t * t * f.Strength);
                return;
            }

            // A short release of gas through the brake ports. The bore stays dark.
            for (int i = 0; i < 4; i++)
            {
                float u = (t - .18f - i * .02f) / .74f;
                if (u <= 0 || u >= 1) continue;
                Vector3 outflow = side * (i % 2 == 0 ? -.31f : .31f) + Vector3.up * (.18f + .22f * f.Random(i));
                Vector3 tip = f.Start + (outflow * u - f.Axis * .13f) * s;
                f.Sprite(Motif.Mist, tip, s * (.06f + .22f * u), Vapor,
                    .42f * f.Strength * Mathf.Sin(u * Mathf.PI), i + .66f * u);
            }
        }

        static void ShellBrake(in WeaponFx f, Color heat, bool driver)
        {
            float s = f.Size, age = f.Age;
            float flash = f.Strength * Mathf.Clamp01(1 - age / (driver ? .12f : .085f));
            float pressure = 1 - Mathf.Exp(-17 * age);
            Vector3 side = WakeNormal(f.Axis);
            Vector3 lip = f.Start - f.Axis * (.11f * s);
            if (flash > 0)
            {
                f.Sprite(Motif.Flash, f.Start, s * (.49f + .41f * pressure), Ivory, flash, f.Random(5) * 6);
                f.Sprite(Motif.Flare, f.Start, 1.32f * s, heat, .74f * flash);
                f.Light(f.Start, heat, 2.5f * s, flash);
            }
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector3 vent = side * sign - f.Axis * (f.Cue == PayloadCue.Broadside ? .11f : .42f);
                Vector3 jet = vent * (s * (.34f + .81f * pressure));
                if (flash > 0)
                    f.Strip(driver ? Motif.Fork : Motif.Jet, lip, lip + jet, s * .11f, s * .29f, heat, flash, flash * .4f);
                for (int i = 0; i < 3; i++)
                {
                    float u = (age - i * .038f) / (.66f + .45f * f.Random(i + 7 + sign));
                    if (u <= 0 || u >= 1) continue;
                    float roll = i * 2.4f + sign * u;
                    Vector3 center = lip + jet * ((1 - .18f * i) * (1 - Mathf.Exp(-12 * u)));
                    center += SmokeWind * age + Vector3.up * (s * u * (.35f + .67f * f.Random(i)));
                    float alpha = Mathf.Clamp01(u * 17) * (1 - u) * (1 - u) * f.Strength;
                    f.Sprite(driver ? Motif.Mist : Motif.Smoke, center, s * (.17f + .53f * Mathf.Sqrt(u)),
                        Color.Lerp(Vapor, heat, flash), .54f * alpha, roll);
                }
            }
        }

        static void ShellTrace(in WeaponFx f, Color heat, bool driver, bool aerosol)
        {
            float s = f.Size, age = f.Age;
            float width = Mathf.Max(.075f * s, f.Pixel * 1.4f);
            float reach = s * Mathf.Clamp01(age * 15);
            float light = f.Strength * Mathf.Clamp01(age * 31);
            Vector3 tail = f.End - f.Axis * ((driver ? 2.4f : 1.55f) * reach);
            f.Strip(aerosol ? Motif.Plume : Motif.Tracer, f.End, tail, width, width * .42f, heat, light, 0);
            f.Sprite(Motif.Halo, f.End, width * 3, heat, .54f * light);
            f.Strip(Motif.Tracer, f.End, f.End - f.Axis * (.42f * reach), width * 1.6f, width, Ivory, light, 0);
            float glint = .23f + .77f * Mathf.Pow(.5f + .5f * Mathf.Cos(15 * age + f.Random(0) * 6), 5);
            f.Sprite(Motif.Spark, f.Start, width * 2.7f, Ivory, glint * light, age * 2);
            if (driver)
            {
                Vector3 edge = WakeNormal(f.Axis) * width;
                for (int sign = -1; sign <= 1; sign += 2)
                    f.Strip(driver ? Motif.Fork : Motif.Filament, f.End + edge * sign, tail + edge * (sign * 2),
                        width * .76f, width, heat, (driver ? .88f : .51f) * light, 0);
            }
        }

        void ShellBurst(in WeaponFx f, Color heat, bool driver, bool aerosol)
        {
            bool soil = f.Surface == StrikeSurface.Ground;
            bool hull = f.Surface == StrikeSurface.Hull;
            bool incendiary = f.Cue is PayloadCue.Furnace or PayloadCue.Caldera;
            bool copper = f.Cue == PayloadCue.CopperRain;
            float s = f.Size, age = f.Age, power = f.Strength;
            float turn = f.Random(71) * Mathf.PI * 2;
            Vector3 p = f.Start;
            Vector3 bias = new Vector3(f.Axis.x, 0, f.Axis.z) * (hull ? -1.32f : .58f);
            Color debris = aerosol ? f.Tint : soil ? GroundDust : Soot;

            // The pressure front outruns the slower, uneven columns of dirt or armor dust.
            float front = age / (f.Gun.Battery ? .27f : .19f);
            if (front < 1 && !aerosol && (f.Gun.Battery || driver || f.Gun.Splash >= 3))
                f.Sprite(Motif.Shock, p, s * (.18f + 1.75f * Mathf.Sqrt(front)), driver ? DriverHeat : Ivory,
                    .38f * power * (1 - front), turn);
            int columns = soil ? 4 : 3;
            for (int i = 0; i < columns; i++)
            {
                float u = (age - .019f * i) / (.77f + .85f * f.Random(11 + i));
                if (u <= 0 || u >= 1) continue;
                float roll = turn + i * 2.4f;
                float push = 1 - Mathf.Exp(-9 * u);
                float lift = driver ? 1.52f : soil ? .26f : .59f;
                Vector3 spread = Radial(roll) * (.46f + f.Random(21 + i)) + bias * .47f;
                Vector3 center = p + (spread * push + Vector3.up * (lift * push + u * u)) * s + SmokeWind * (.59f * age);
                float density = Mathf.Clamp01(12 * u) * (1 - u) * power;
                float radius = s * (.23f + .61f * Mathf.Sqrt(u));
                f.Sprite(soil ? Motif.Dust : Motif.Smoke, center, radius, debris, .67f * density, roll + .6f * u);
                if (i < 3)
                    f.Strip(Motif.Plume, p, center, radius * .3f, radius, debris, .54f * density, .12f * density);
            }

            float flash = Mathf.Clamp01(1 - age / .105f) * power * (aerosol ? .31f : 1);
            if (flash > 0)
            {
                f.Sprite(Motif.Flash, p, s * 1.26f, Color.Lerp(heat, Ivory, .75f), flash, turn);
                f.Sprite(Motif.Flare, p, s * 1.69f, heat, flash * .75f);
                f.Light(p + Vector3.up * (.33f * s), heat, 3.4f * s, 1.76f * flash);
            }

            // Shell fragments follow the shot through soil but deflect back from armor.
            for (int i = 0; i < (f.Gun.Battery ? 9 : 7); i++)
            {
                float mass = f.Random(31 + i);
                float u = age / (.34f + .54f * mass);
                if (u >= 1) continue;
                Vector3 drift = bias + Radial(turn + i * 2.4f + f.Random(i) * .75f) * (2.65f - 1.31f * mass);
                // The lightest flakes travel farthest and cool first.
                if (copper) drift *= 1.45f;
                if (f.Gun.Battery && mass < .42f && !aerosol)
                    drift += bias * (1.62f - 2 * mass);
                float lift = (driver ? 5.1f : copper ? 1.24f : 2.1f) + 3.75f * mass;
                Vector3 head = p + (drift + Vector3.up * (lift * (1 - u))) * (s * u);
                float fade = power * (1 - u * u);
                float width = Mathf.Max(.061f * s, f.Pixel * 1.26f);
                if (aerosol || (!copper && soil && i % 2 == 0) || mass > .74f)
                    f.Sprite(Motif.Shard, head, width * (1 + mass), debris, fade, turn + i + u * 7, .59f);
                else
                {
                    Vector3 streak = (drift + Vector3.up * (lift * (1 - 2 * u))) * (s * Mathf.Min(u, .105f));
                    f.Strip(driver ? Motif.Fork : Motif.Tracer, head - streak, head,
                        width * .43f, width, Color.Lerp(Ivory, heat, u), 0, fade);
                    if (incendiary || driver || (i & 1) == 0)
                        f.Sprite(incendiary ? Motif.Ember : Motif.Spark, head, width * (incendiary ? 3 : 1.8f), heat, fade, i + u);
                }
            }
        }
    }
}
