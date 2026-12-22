using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        static void AntiNukeFx(in WeaponFx f)
        {
            Vector3 side = WakeNormal(f.Axis);
            Color ice = Color.Lerp(Spindrift, f.Tint, .26f);
            if (f.Stage == FxStage.Impact) AntiNukeBreakup(f, side, ice);
            else if (f.Stage == FxStage.Flight) AntiNukeMotor(f, side, ice);
            else AntiNukeCell(f, side, ice);
        }

        static void AntiNukeCell(in WeaponFx f, Vector3 side, Color ice)
        {
            // Two banks of relief valves open in succession. Each last puff of
            // cold gas continues away from the cell after the motor lights.
            bool ready = f.Stage == FxStage.Charge;
            float s = f.Size, age = Mathf.Max(0, f.Age);
            float expansion = age / (.19f + age);
            float density = f.Strength * Mathf.SmoothStep(1, 0, age / 1.15f);
            const int ports = 4;
            for (int i = 0; i < ports; ++i)
            {
                float pressure = ready ? Mathf.SmoothStep(0, 1, (f.T - .11f * i) * 1.6f) : 1;
                if (pressure <= 0) continue;
                Vector3 radial = (i < 2 ? side : Vector3.Cross(f.Axis, side)) * ((i & 1) == 0 ? 1 : -1);
                Vector3 vent = f.Start + radial * (.18f * s);
                Vector3 jet = radial + f.Axis * (.24f + .26f * f.Random(i));
                Vector3 steam = vent + jet * (s * (.41f * pressure + expansion * (.51f + .63f * f.Random(i + 4))))
                    + (Vector3.up * (.43f * s) + SmokeWind) * age;
                float width = s * (.23f * pressure + .43f * expansion);
                float gain = density * pressure;
                f.Sprite(Motif.Mist, steam, width, ice, .68f * gain, f.Random(10 + i) * 6 + age);
                if (age < .24f)
                    f.Strip(Motif.Plume, vent, steam, .06f * s, width, Ivory, gain * (1 - age / .24f), 0);
            }
            if (ready) return;

            float ignition = f.Strength * Mathf.SmoothStep(1, 0, age / .16f);
            Vector3 lift = f.Start + f.Axis * (s * (.2f + expansion)) + SmokeWind * age;
            f.Sprite(Motif.Smoke, lift, s * (.34f + .77f * expansion), Vapor, .71f * density, .6f + age);
            if (ignition <= 0) return;
            f.Strip(Motif.Jet, f.Start, f.Start + f.Axis * (s * (1.8f - 6 * age)),
                .31f * s, .13f * s, Gold, ignition, .25f * ignition);
            f.Sprite(Motif.Flash, f.Start, .82f * s, Ivory, ignition, f.Random(17) * 6);
            f.Light(f.Start + f.Axis * (.38f * s), Ivory, 3.1f * s, 1.6f * ignition);
        }

        static void AntiNukeMotor(in WeaponFx f, Vector3 side, Color ice)
        {
            // A brief pressure drop separates the booster from the slim cruise jet.
            float age = f.Age, s = f.Size;
            float boost = Mathf.SmoothStep(1, 0, (age - .19f) / .09f);
            float sustain = Mathf.SmoothStep(0, 1, (age - .26f) / .08f);
            float thrust = Mathf.Clamp01(age * 22) * (.22f + .78f * (boost + sustain));
            float gain = f.Strength * thrust;
            float r = Mathf.Max(.7f * f.Pixel, s * (.084f + .061f * boost));
            Color tint = Color.Lerp(ice, Gold, boost);
            Vector3 length = -f.Axis * (s * (1.64f + .62f * boost) * thrust * JetPulse(age, f.Seed));
            f.Strip(Motif.Jet, f.End, f.End + length, r * 1.53f, r, tint, .94f * gain, 0);
            f.Sprite(Motif.Halo, f.End, r * 4.4f, tint, .76f * gain);
            for (int i = 0; i < 3; i++)
            {
                float u = .13f + i * .17f;
                Vector3 apex = f.End + length * u;
                f.Strip(Motif.Tracer, apex, apex + length * .11f, r * (.92f - u), .08f * r, Ivory, gain * (1 - u), 0);
            }
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector3 edge = side * (sign * r);
                f.Strip(Motif.Filament, f.End + edge, f.End + length * 1.27f + edge * .41f,
                    .69f * r, .1f * r, tint, .59f * gain, 0);
            }
        }

        static void AntiNukeBreakup(in WeaponFx f, Vector3 side, Color ice)
        {
            float s = f.Size, age = f.Age;
            if (age >= 1.58f) return;
            float angle = f.Random(34) * 6.28f;
            float flash = f.Strength * Mathf.SmoothStep(1, 0, age / .139f);
            float spread = age / (age + .085f);
            Vector3 drift = (SmokeWind + Vector3.up * (.34f * s)) * age;
            float haze = f.Strength * spread * Mathf.SmoothStep(1, 0, age / 1.58f);
            f.Sprite(f.Water ? Motif.Mist : Motif.Smoke, f.Start + drift, s * (spread + age * .38f),
                f.Water ? Spindrift : Soot, haze * .63f, angle + age * .65f);
            if (flash > 0)
            {
                f.Sprite(Motif.Halo, f.Start, 2.38f * s, ice, flash);
                f.Sprite(Motif.Flash, f.Start, 1.86f * s, Ivory, flash, angle);
                f.Light(f.Start, ice, 5 * s, 2.2f * flash);
                f.Sprite(Motif.Flare, f.Start, s * 2.73f, ice, .84f * flash, 0, .22f);
            }
            if (age < .32f)
                f.Sprite(Motif.Shock, f.Start, s * (3.35f * spread), ice,
                    .64f * f.Strength * Mathf.SmoothStep(1, 0, age / .32f), angle);

            // The casing shears across the flight path. Drag strips the hot
            // streaks away, exposing tumbling fragments on falling arcs.
            Vector3 across = Vector3.Cross(f.Axis, side);
            for (int i = 0; i < 7; ++i)
            {
                float roll = angle + 2.4f * i + .37f * f.Random(i);
                float mass = f.Random(i + 9);
                float u = age / (.78f + .79f * mass);
                if (u >= 1) continue;
                Vector3 radial = side * Mathf.Cos(roll) + across * Mathf.Sin(roll);
                Vector3 throwAxis = radial * (1.72f + f.Random(i + 18)) + f.Axis * (f.Random(i + 26) * 2 - .82f);
                float past = Mathf.Max(0, age - .097f - .09f * mass);
                Vector3 tip = f.Start + s * (throwAxis * spread - Vector3.up * (age * age));
                Vector3 tail = f.Start + s * (throwAxis * (past / (past + .085f)) - Vector3.up * (past * past));
                float fade = f.Strength * Mathf.SmoothStep(1, 0, (u - .36f) / .64f);
                float heat = fade * Mathf.SmoothStep(1, 0, age / (.35f + .5f * mass));
                float width = Mathf.Max(f.Pixel, s * (.035f + .04f * mass));
                if ((i & 1) == 0)
                    f.Strip(Motif.Plume, tip, tail + drift * .36f, width, width * 3, Vapor, .61f * fade, 0);
                f.Sprite(Motif.Shard, tip, width * 1.44f, Soot, fade, roll + age * (7 + 8 * mass), .54f);
                Color metal = Color.Lerp(Ivory, Fire, Mathf.Clamp01(age * 3));
                f.Strip(Motif.Tracer, tip, tail, 1.15f * width, width * .16f, metal, heat, 0);
            }
            // The separated motor flashes once farther along the intercept axis.
            if (age > .1f && age < .42f)
            {
                float t = (age - .1f) / .32f;
                Vector3 motor = f.Start + s * (f.Axis * (1.6f * spread) - Vector3.up * age * age);
                float spark = Mathf.Clamp01(t * 8) * (1 - t) * f.Strength;
                f.Sprite(Motif.Ember, motor, s * (.46f + .57f * t), Fire, spark, angle + t);
                f.Sprite(Motif.Flash, motor, .79f * s, Gold, spark * (1 - t), angle);
            }
        }
    }
}
