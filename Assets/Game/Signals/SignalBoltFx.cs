using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        static void BoltFx(in WeaponFx f)
        {
            bool charged = f.Cue is PayloadCue.Overcharge or PayloadCue.Breakwater;
            float load = f.Gun.Damage / (f.Gun.Linked ? Mathf.Max(1, f.Gun.Barrels) : 1);
            float scale = charged ? 1.12f : Mathf.Lerp(.65f, 1, Mathf.InverseLerp(18, 160, load));
            float size = f.Size * scale;
            Color hot = f.Cue == PayloadCue.Standard ? Color.Lerp(f.Tint, Gold, .35f) : f.Tint;
            switch (f.Stage)
            {
                case FxStage.Charge: BoltPrimer(f, size, charged); break;
                case FxStage.Muzzle: BoltMuzzle(f, size, hot, charged); break;
                case FxStage.Flight: BoltTracer(f, size, hot, charged); break;
                case FxStage.Impact: BoltStrike(f, size, hot, charged); break;
            }
        }

        static void BoltPrimer(in WeaponFx f, float s, bool charged)
        {
            Vector3 side = WakeNormal(f.Axis);
            float t = f.T;
            if (!charged)
            {
                // A short sliding reflection as the sleeve seats, gone by ignition.
                float stroke = Mathf.SmoothStep(0, 1, (t - .45f) / .53f);
                float gleam = 4 * stroke * (1 - stroke) * f.Strength;
                if (gleam <= 0) return;
                Vector3 latch = f.Start - f.Axis * (s * (.34f - .27f * stroke));
                Vector3 edge = (side + Vector3.up * .7f) * (.13f * s);
                f.Strip(Motif.Tracer, latch - edge, latch + edge, .069f * s, .05f * s, Ivory, .59f * gleam, .29f * gleam);
                f.Sprite(Motif.Spark, latch + edge, .21f * s, Ivory, .85f * gleam);
                if (f.Gun.Damage >= 100)
                    f.Sprite(Motif.Mist, latch - edge + Vector3.up * (s * .17f * stroke),
                        s * (.12f + .15f * stroke), Vapor, .21f * gleam, -.6f);
                return;
            }

            // Rail fields pinch closed over the bore before the capacitor releases.
            Vector3 up = Vector3.Cross(side, f.Axis);
            float power = f.Strength * t * t;
            Vector3 lens = f.Start + f.Axis * (.09f * s);
            f.Sprite(Motif.Halo, lens, (1.36f - .52f * t) * s, f.Tint, f.Strength * t);
            f.Sprite(Motif.Flare, lens, (.31f + .91f * power) * s, Ivory, power);
            f.Light(lens, f.Tint, 2.1f * s, power * 1.6f);
            for (int i = 0; i < 4; i++)
            {
                float turn = i * 2.4f + t * t * 3;
                Vector3 radial = side * Mathf.Cos(turn) + up * Mathf.Sin(turn);
                Vector3 rail = f.Start + s * (radial * (.83f - .74f * power) - f.Axis * (.76f - .51f * t));
                f.Strip(Motif.Filament, rail, lens, .125f * s, .18f * s, f.Tint, .32f * power, f.Strength * t);
                f.Sprite(Motif.Spark, rail, .19f * s, Ivory, f.Strength * t, turn);
            }
        }

        static void BoltMuzzle(in WeaponFx f, float s, Color hot, bool charged)
        {
            float age = f.Age;
            float travel = age / (charged ? .12f : .064f);
            Vector3 side = WakeNormal(f.Axis);
            if (travel < 1)
            {
                float heat = f.Strength * (1 - travel * travel);
                Vector3 exit = f.Start + f.Axis * (s * (.14f + .31f * travel));
                f.Sprite(Motif.Flash, exit, .61f * s, hot, heat, f.Random(7) * 6);
                f.Light(exit, hot, 1.9f * s, heat);
                f.Sprite(Motif.Flare, exit, .77f * s, Ivory, .58f * heat);
                if (charged || f.Gun.Damage >= 100)
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        Vector3 vent = f.Start + (side * sign + f.Axis * .24f) * (s * (.22f + .33f * travel));
                        f.Strip(charged ? Motif.Fork : Motif.Jet, f.Start, vent, s * .11f, s * .07f, hot, .77f * heat, 0);
                    }
            }
            // Muzzle brake vents send gas sideways, separate from the axial propellant cloud.
            float u = age / (charged ? .32f : .43f);
            if (u >= 1) return;
            float spread = age / (.044f + age);
            float opacity = spread * (1 - u) * f.Strength;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector3 offset = side * (sign * spread * (.43f + .21f * f.Random(9 + sign))) + Vector3.up * (.43f * u);
                Vector3 vent = f.Start + offset * s + SmokeWind * (.4f * age);
                float width = s * (.09f + .25f * u);
                f.Strip(Motif.Plume, vent - offset * (s * .68f), vent, width * .46f, width, Vapor, .46f * opacity, 0);
            }
        }

        static void BoltTracer(in WeaponFx f, float s, Color hot, bool charged)
        {
            // Different exposures for the fine trailing line and the compact burning base.
            float speed = f.Gun.Speed;
            float reach = Mathf.Min(3.8f * s, speed * Mathf.Min(.038f, f.Age));
            float width = Mathf.Max(f.Pixel * 1.2f, .052f * s);
            Vector3 tail = f.End - f.Axis * reach;
            float gain = f.Strength * Mathf.Clamp01(f.Age * 60);
            f.Strip(Motif.Tracer, tail, f.End, width * .28f, width, hot, 0, gain);
            f.Strip(Motif.Tracer, f.End - f.Axis * Mathf.Min(reach, .39f * s), f.End,
                width, width * 2.6f, hot, 0, .68f * gain);
            f.Sprite(Motif.Spark, f.End, .17f * s, Ivory, gain);
            if (charged) f.Sprite(Motif.Halo, f.End, .38f * s, hot, gain * .38f);
            if (charged)
                f.Strip(Motif.Fork, tail, f.End, width * 3, width * 2, hot, 0, .66f * gain);
        }

        static void BoltStrike(in WeaponFx f, float s, Color hot, bool charged)
        {
            float age = f.Age;
            bool soil = f.Surface == StrikeSurface.Ground;
            bool corrosive = f.Cue == PayloadCue.Corrosive;
            Vector3 p = f.Start - f.Axis * (.08f * s);
            float flash = f.Strength * Mathf.Clamp01(1 - age / (charged ? .16f : .084f));
            if (flash > 0)
            {
                f.Sprite(Motif.Flash, p, .93f * s, hot, flash, f.Random(10) * 6);
                f.Light(p, hot, 2.7f * s, 1.62f * flash);
                f.Sprite(Motif.Flare, p, 1.18f * s, Ivory, .76f * flash);
            }
            if (charged && age < .31f)
            {
                float u = age / .31f;
                f.Sprite(Motif.Arc, p, s * (1.9f * Mathf.Sqrt(u) + .1f), hot, f.Strength * (1 - u), u);
                f.Sprite(Motif.Halo, p, 1.34f * s, hot, f.Strength * (1 - u) * (1 - u));
            }

            float life = age / (soil || corrosive ? .61f : .36f);
            if (life >= 1) return;
            Vector3 side = WakeNormal(f.Axis);
            Vector3 push = soil ? f.Axis : -f.Axis;
            push.y = soil ? 1.3f : .63f;
            float fade = f.Strength * (1 - life);
            if (soil || corrosive || charged)
            {
                float swell = Mathf.Sqrt(life);
                Color dust = corrosive ? CorrosiveVapor : soil ? Vapor : Smoke;
                Vector3 tip = p + push * (s * swell) + SmokeWind * (.35f * age);
                f.Sprite(soil ? Motif.Dust : Motif.Mist, tip, s * (.16f + .69f * swell), dust,
                    (soil || corrosive ? .86f : .35f) * fade, f.Random(6) * 6 + life);
                f.Strip(Motif.Plume, p, tip, .12f * s, s * swell * .53f, dust, .58f * fade, 0);
            }

            // Forward dirt spray on a graze. On armor the fragments fan back off the plate.
            int fragments = charged ? 8 : 5;
            for (int i = 0; i < fragments; i++)
            {
                float mass = f.Random(30 + i);
                float t = age / ((soil ? .29f : .15f) + .19f * mass);
                if (t >= 1) continue;
                Vector3 direction = push * (.32f + f.Random(i)) + side * (2.2f * f.Random(14 + i) - 1.1f);
                direction.y += .93f - 1.48f * f.Random(50 + i);
                Vector3 velocity = direction * (s * (9.6f - 5.1f * mass));
                Vector3 chip = p + (velocity - Vector3.up * (4.905f * age)) * age;
                if (chip.y < f.Floor) continue;
                float alpha = fade * (1 - t * t);
                if (soil || corrosive || (i % 4 == 3 && f.Surface != StrikeSurface.Air))
                {
                    f.Sprite(Motif.Shard, chip, s * (.037f + .065f * mass), corrosive ? hot : Soot,
                        alpha, i + t * 7, .66f);
                    continue;
                }
                Color spark = charged ? hot : Color.Lerp(Ivory, Fire, t);
                Vector3 streak = (velocity - Vector3.up * (9.81f * age)) * Mathf.Min(.048f, age);
                float width = Mathf.Max(s * .064f, 1.45f * f.Pixel);
                f.Strip(Motif.Tracer, chip - streak, chip, width * .38f, width, spark, 0, alpha);
                if (charged || i % 2 == 0) f.Sprite(Motif.Spark, chip, width * 2.95f, spark, alpha, i);
            }
        }
    }
}
