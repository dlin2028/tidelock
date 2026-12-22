using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        static void RocketFx(in WeaponFx f)
        {
            bool dart = f.Gun.Hits == Targets.Air || f.Cue == PayloadCue.Marker;
            float scale = f.Size * (dart ? .72f : f.Cue == PayloadCue.EstuarySalvo ? 1.14f : 1);
            Color motor = Color.Lerp(f.Tint, Ivory, dart ? .56f : .27f);
            switch (f.Stage)
            {
                case FxStage.Charge:
                    // The rail vents before the igniter catches. No sustained light at the tube.
                    float t = f.T;
                    float bleed = 4 * t * (1 - t) * f.Strength;
                    Vector3 vent = f.Start + scale * (Vector3.up * .29f + f.Axis * .13f) * t;
                    f.Sprite(Motif.Mist, vent, scale * (.08f + .22f * t), Ivory, .34f * bleed, t);
                    f.Strip(Motif.Plume, f.Start, vent, .04f * scale, .14f * scale, Vapor, .47f * bleed, 0);
                    float ignition = Mathf.InverseLerp(.79f, .94f, t) * Mathf.InverseLerp(1, .94f, t);
                    f.Sprite(Motif.Spark, f.Start, scale * .17f, motor, ignition, f.Random(0));
                    break;
                case FxStage.Muzzle: RocketLaunch(f, scale, motor); break;
                case FxStage.Flight: RocketMotor(f, scale, motor); break;
                case FxStage.Impact: RocketWarhead(f, scale); break;
            }
        }

        static void RocketLaunch(in WeaponFx f, float s, Color motor)
        {
            float age = f.Age;
            if (age >= .84f) return;
            float heat = f.Strength * Mathf.SmoothStep(1, 0, age / .105f);
            Vector3 side = WakeNormal(f.Axis);
            // Push the backblast out around both sides of the launcher. The forward
            // jet and its trail already follow the rocket in RocketMotor and DrawExhaust.
            for (int i = 0; i < 3; i++)
            {
                float u = (age - (i / 2) * .041f) / (.48f + .26f * f.Random(i));
                if (u <= 0 || u >= 1) continue;
                float spread = 1 - Mathf.Exp(-9 * u);
                Vector3 escape = side * ((i % 2 == 0 ? 1 : -1) * (.24f + .41f * f.Random(8 + i)))
                    - f.Axis * (.16f + .42f * f.Random(16 + i));
                Vector3 drift = (Vector3.up * (.37f + .32f * i) + SmokeWind * .26f) * u;
                Vector3 end = f.Start + s * (escape * spread + drift);
                float alpha = f.Strength * Mathf.Clamp01(15 * u) * (1 - u) * (1 - u)
                    * Mathf.SmoothStep(1, 0, (f.T - .78f) / .22f);
                f.Sprite(Motif.Smoke, end, s * (.15f + .44f * spread + .26f * u),
                    Color.Lerp(Vapor, Ivory, u), alpha * .44f, f.Random(i) * 6 + u);
                if (i < 2)
                    f.Strip(Motif.Plume, f.Start, end, .09f * s, .34f * s, Vapor, alpha * .57f, .16f * alpha);
                if (i < 2 && heat > 0)
                    f.Strip(Motif.Jet, f.Start, end, .11f * s, .21f * s, motor, heat, 0);
            }
            if (heat <= 0) return;
            f.Sprite(Motif.Flare, f.Start, s * .65f, motor, heat * .83f);
            f.Light(f.Start - f.Axis * (.17f * s), motor, s * 1.76f, heat);
        }

        static void RocketMotor(in WeaponFx f, float s, Color motor)
        {
            // A hard boost settles into a narrow, wavering sustainer. Leave the
            // long curved smoke path to the world-space exhaust particles.
            float boost = 1 - Mathf.SmoothStep(0, 1, f.Age / .23f);
            float pulse = f.Cue == PayloadCue.Scoriac ? JetPulse(f.Age, f.Seed)
                : .96f + .04f * Mathf.Sin(f.Age * 43 + f.Random(0) * 6);
            float heat = f.Strength * pulse * Mathf.Clamp01(f.Age * 25);
            float width = Mathf.Max(f.Pixel * .8f, s * (.062f + .031f * boost));
            Vector3 trail = -f.Axis * (s * (.63f + .49f * boost) * pulse * Mathf.Clamp01(f.Age * 21));
            f.Strip(Motif.Jet, f.End, f.End + trail, width, width * 1.64f, f.Tint, heat, 0);
            f.Sprite(Motif.Halo, f.End, width * 4.7f, motor, .52f * heat);
            f.Strip(Motif.Tracer, f.End, f.End + trail * .56f, width * .72f, width * .17f, Ivory, heat, 0);
            for (int i = 0; i < 2; i++)
            {
                float distance = .21f + .19f * i;
                f.Sprite(Motif.Spark, f.End + trail * distance, width * 1.03f, motor, heat * (1 - distance));
            }
            if (f.Cue == PayloadCue.Scoriac)
            {
                float shear = Mathf.Sin(f.Age * 35 + f.Random(1) * 6);
                Vector3 tip = f.End + trail * 1.28f + WakeNormal(f.Axis) * (width * shear);
                f.Strip(Motif.Filament, f.End + trail * .35f, tip, width, 1.7f * width, motor, heat * .52f, 0);
            }
        }

        static void RocketWarhead(in WeaponFx f, float s)
        {
            float age = f.Age;
            bool hull = f.Surface == StrikeSurface.Hull;
            bool ground = f.Surface == StrikeSurface.Ground;
            bool aerosol = f.Cue is PayloadCue.Corrosive or PayloadCue.Scoriac;
            bool marker = f.Cue == PayloadCue.Marker;
            Color fuel = aerosol ? CorrosiveVapor : marker ? f.Tint : Color.Lerp(Fire, f.Tint, .28f);
            Color flash = Color.Lerp(fuel, Ivory, .72f);
            Vector3 p = f.Start;
            float turn = 6.28f * f.Random(23);
            float fade = f.Strength * Mathf.SmoothStep(1, 0, (f.T - .7f) / .3f);
            float pressure = Mathf.Clamp01(age / .16f);
            float heat = fade * (1 - pressure) * (1 - pressure);
            if (heat > 0)
            {
                f.Light(p + (Vector3.up - f.Axis) * (s * .29f), flash, 2.8f * s, 1.64f * heat);
                f.Sprite(Motif.Flash, p, s * (1.44f - pressure), flash, heat, turn);
                f.Sprite(Motif.Flare, p, s * 1.69f, fuel, .78f * heat);
                if (marker || f.Gun.Splash >= 2)
                    f.Sprite(marker ? Motif.Arc : Motif.Shock, p, s * (.18f + 1.36f * Mathf.Sqrt(pressure)),
                        fuel, .62f * heat, turn);
            }
            if (marker)
            {
                // Fragments of the marking pulse cling to the contact point.
                float u = age / .32f;
                if (u >= 1) return;
                for (int i = 0; i < 2; i++)
                {
                    Vector3 mote = p + Radial(turn + i * 2.4f + u) * (s * .6f * (1 - u));
                    f.Sprite(Motif.Spark, mote, s * .13f, fuel, fade * 4 * u * (1 - u), turn + i);
                }
                return;
            }
            if (age >= 1.08f) return;

            // On armor the burst splays back along the approach. In air the
            // casing carries forward, while a ground strike kicks up soil.
            Vector3 bias = hull ? -f.Axis : ground ? Vector3.up : f.Axis * .68f;
            Color ash = aerosol ? SporeVapor : ground ? Vapor : Soot;
            for (int i = 0; i < 2; i++)
            {
                float u = (age - i * .033f) / (.62f + .32f * f.Random(30 + i));
                if (u < 0 || u >= 1) continue;
                float rise = 1 - Mathf.Exp(-10 * u);
                Vector3 fan = bias * .37f + Radial(turn + i * 2.4f) * (.23f + .13f * i);
                Vector3 end = p + s * (fan * rise + Vector3.up * (u * .67f)) + SmokeWind * (.42f * u * u);
                float opacity = fade * (1 - u) * (1 - u);
                f.Sprite(aerosol ? Motif.Mist : ground ? Motif.Dust : Motif.Smoke, end,
                    s * (.22f + .61f * rise + .24f * u), ash, .65f * opacity * rise, turn + i + u);
                if (!aerosol && u < .29f)
                    f.Sprite(Motif.Ember, end, s * (.32f + .35f * rise), fuel,
                        opacity * Mathf.Clamp01(u * 31) * Mathf.SmoothStep(1, 0, u / .29f), turn + i * 2.4f, 1.23f);
            }

            if (age >= .56f) return;
            for (int i = 0; i < 6; i++)
            {
                float u = age / (.18f + .38f * f.Random(i));
                if (u >= 1) continue;
                Vector3 path = bias * (.55f + f.Random(10 + i)) + Radial(turn + 2.4f * i) * (1 + f.Random(40 + i));
                float lift = .49f + 1.63f * f.Random(50 + i);
                Vector3 tip = p + s * u * (path + Vector3.up * (lift - 2.4f * u));
                if (tip.y < f.Floor) continue;
                Vector3 motion = path + Vector3.up * (lift - 4.8f * u);
                Vector3 tail = tip - s * Mathf.Min(.14f, u) * motion;
                float width = Mathf.Max(f.Pixel * .69f, s * .033f);
                float spark = fade * (1 - u * u);
                if (ground || aerosol)
                    f.Strip(Motif.Plume, tail, tip, width * 2.7f, width, ash, 0, .78f * spark);
                else
                    f.Strip(Motif.Tracer, tail, tip, width * .32f, width, Color.Lerp(flash, fuel, u), 0, spark);
                if (i % 2 == 0)
                    f.Sprite(ground ? Motif.Shard : Motif.Spark, tip, width * (ground ? 1.8f : 2.53f),
                        ground ? Soot : fuel, spark, turn + i + 8 * u);
            }
        }
    }
}
