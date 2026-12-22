using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        static void AntiMissileFx(in WeaponFx f)
        {
            Color exhaust = Color.Lerp(DriverHeat, f.Tint, .23f);
            switch (f.Stage)
            {
                case FxStage.Charge:
                case FxStage.Muzzle:
                    CounterLaunch(f, exhaust);
                    break;
                case FxStage.Flight:
                    CounterMotor(f, exhaust);
                    break;
                case FxStage.Impact:
                    CounterIntercept(f, exhaust);
                    break;
            }
        }

        static void CounterLaunch(in WeaponFx f, Color exhaust)
        {
            float s = f.Size, age = f.Age;
            bool priming = f.Stage == FxStage.Charge;
            if (!priming && age >= .34f) return;
            Vector3 side = WakeNormal(f.Axis);
            float vent = priming ? Mathf.SmoothStep(0, 1, f.T) : 1;
            float fade = priming ? vent : Mathf.SmoothStep(1, 0, age / .34f);

            // Gas bleeds from paired relief ports and rolls away from the tube at launch.
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector3 lip = f.Start + side * (sign * .09f * s);
                Vector3 flow = side * sign + .26f * f.Axis;
                Vector3 edge = lip + flow * (s * (.18f * vent + .42f * (1 - fade)));
                f.Strip(Motif.Plume, lip, edge, .045f * s, .14f * s, Spindrift, .56f * fade * f.Strength, 0);
                float lift = priming ? 0 : age * .68f;
                Vector3 center = edge + (Vector3.up + SmokeWind * .3f) * (lift * s);
                f.Sprite(Motif.Mist, center, s * (.12f + lift), Ivory, .53f * fade * f.Strength, sign * (1 + lift));
            }
            if (priming)
            {
                // The pressure seal opens just before release.
                float u = Mathf.Clamp01((f.T - .54f) / .46f);
                Vector3 seal = f.Start + f.Axis * (s * .38f * u);
                f.Strip(Motif.Plume, f.Start, seal, s * .065f, s * .17f, Ivory, .55f * u, 0);
                return;
            }

            float flash = f.Strength * Mathf.SmoothStep(1, 0, age / .084f);
            Vector3 ignition = f.Start + f.Axis * (.16f * s);
            f.Sprite(Motif.Flash, ignition, .64f * s, Ivory, flash, f.Random(6) * 6);
            f.Light(ignition, exhaust, s * 1.76f, flash);
            f.Sprite(Motif.Flare, ignition, s, exhaust, .67f * flash, aspect: .28f);
        }

        static void CounterMotor(in WeaponFx f, Color exhaust)
        {
            float s = f.Size, age = f.Age;
            float start = Mathf.SmoothStep(0, 1, age / .028f);
            float boost = Mathf.SmoothStep(1, 0, (age - .04f) / .17f);
            float power = f.Strength * start * (.68f + .32f * boost);
            float width = Mathf.Max(.06f * s, .76f * f.Pixel);
            Vector3 wake = -f.Axis * (s * start * (.82f + .57f * boost));
            f.Strip(Motif.Tracer, f.End, f.End + wake, width, .24f * width, exhaust, power, 0);
            f.Strip(Motif.Jet, f.End, f.End + .46f * wake, 1.5f * width, width, Ivory, power, 0);
        }

        static void CounterIntercept(in WeaponFx f, Color exhaust)
        {
            float s = f.Size, age = f.Age;
            if (age >= .68f) return;
            bool wet = f.Surface is StrikeSurface.Water or StrikeSurface.Submerged;
            float flash = f.Strength * Mathf.SmoothStep(1, 0, age / .098f);
            float plume = Mathf.Clamp01(age * 22) * Mathf.SmoothStep(1, 0, age / .68f);
            float spin = f.Random(24) * 6.28f;
            Vector3 drift = (SmokeWind * .41f + Vector3.up * .85f) * (age * s);
            f.Sprite(wet ? Motif.Mist : Motif.Smoke, f.Start + drift, (.29f + .91f * Mathf.Sqrt(age)) * s,
                wet ? Spindrift : Smoke, .57f * plume * f.Strength, spin + age);
            f.Sprite(Motif.Flash, f.Start, 1.24f * s, Ivory, flash, spin);
            f.Light(f.Start, exhaust, 2.8f * s, 1.45f * flash);
            f.Sprite(Motif.Flare, f.Start, 1.77f * s, exhaust, .8f * flash, aspect: .21f);

            // A transverse spray of splinters. The two heavy casing pieces carry through
            // in opposite directions while the smaller sparks brake sharply in the air.
            Vector3 side = WakeNormal(f.Axis), up = Vector3.Cross(side, f.Axis);
            for (int i = 0; i < 5; i++)
            {
                bool casing = i < 2;
                float t = age - (casing ? .025f : .014f * f.Random(i));
                float life = casing ? .55f : .16f + .19f * f.Random(i + 12);
                if (t <= 0 || t >= life) continue;
                float angle = casing ? spin + i * Mathf.PI : spin + i * 2.4f + f.Random(i);
                Vector3 radial = side * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                Vector3 direction = casing ? radial * .38f + f.Axis * (i == 0 ? 1 : -.74f)
                    : radial + f.Axis * (.76f * f.Random(i + 30) - .38f);
                if (wet || f.Surface == StrikeSurface.Ground) direction.y = Mathf.Abs(direction.y);
                Vector3 velocity = direction * ((casing ? 6 : 12 + 7 * f.Random(i + 42)) * s);
                float drag = 1 / (1 + t * (casing ? 2 : 7));
                Vector3 tip = f.Start + velocity * (t * drag) - Vector3.up * (4.905f * t * t);
                Vector3 trail = (velocity * (drag * drag) - Vector3.up * (9.81f * t)) * Mathf.Min(t, .053f);
                float fade = f.Strength * Mathf.SmoothStep(1, 0, t / life);
                float width = Mathf.Max(f.Pixel * .67f, s * (casing ? .064f : .036f));
                Color heat = wet ? Spindrift : Color.Lerp(Gold, Cinder, t / life);
                f.Strip(Motif.Tracer, tip - trail, tip, width * .21f, width, heat, 0, fade);
                if (casing)
                {
                    f.Strip(Motif.Plume, tip, tip - trail * 3, width, width * 4,
                        wet ? Spindrift : Soot, .68f * fade, 0);
                    f.Sprite(Motif.Shard, tip, width * 1.36f, Smoke, fade, angle + 18 * t);
                }
            }
        }
    }
}
