using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        static void TractorFx(in WeaponFx f)
        {
            var core = Color.Lerp(f.Tint, Ivory, .57f);
            if (f.Stage == FxStage.Impact)
            {
                TractorGrip(f, core);
                return;
            }

            Vector3 side = WakeNormal(f.Axis);
            Vector3 up = Vector3.Cross(f.Axis, side);
            float s = f.Size, t = f.T, power = f.Strength;
            float width = Mathf.Max(.052f * s, f.Pixel);
            if (f.Stage == FxStage.Charge)
            {
                // Separate strands arrive at the throat just before the field locks.
                float focus = t * t * t;
                Vector3 throat = f.Start + f.Axis * (.09f * s);
                f.Sprite(Motif.Arc, throat, s * (.48f - .29f * focus), f.Tint, power * t * .55f, t * 3);
                f.Sprite(Motif.Flare, throat, .65f * s, core, power * focus);
                f.Light(throat, f.Tint, 1.56f * s, .72f * power * focus);
                for (int i = 0; i < 3; i++)
                {
                    float delay = f.Random(i) * .41f;
                    float u = (t - delay) / (1 - delay);
                    if (u <= 0) continue;
                    float pull = u * u;
                    float turn = 2.4f * i + pull * 2.3f;
                    Vector3 spoke = side * Mathf.Cos(turn) + up * Mathf.Sin(turn);
                    Vector3 arc = Vector3.Cross(f.Axis, spoke);
                    float reach = (1 - pull) * (.64f + .33f * f.Random(i + 10));
                    Vector3 tip = throat + s * reach * (spoke + f.Axis * .4f);
                    Vector3 tail = tip + s * (.12f + .39f * pull) * (spoke - arc * .69f);
                    float alpha = power * Mathf.SmoothStep(0, 1, 2 * u) * Mathf.Clamp01(9 * (1 - u));
                    f.Strip(Motif.Filament, tail, tip, width * 1.7f, width, f.Tint, 0, alpha);
                    f.Sprite(Motif.Spark, tip, width * (1.6f + pull), core, alpha, turn);
                }
                return;
            }
            if (f.Stage == FxStage.Muzzle)
            {
                float lockIn = Mathf.Clamp01(f.Age / .15f);
                float flash = power * (1 - lockIn) * (1 - lockIn);
                Vector3 lens = f.Start + f.Axis * (.09f * s);
                f.Sprite(Motif.Flare, lens, .85f * s, core, flash);
                f.Light(lens, f.Tint, 1.8f * s, flash);
                // Each intake pulse draws a pair of opposite streamers into the lens.
                for (int i = 0; i < 3; i++)
                {
                    float u = (f.Age - .052f * i) / .29f;
                    if (u < 0 || u >= 1) continue;
                    float a = .47f * power * (1 - u);
                    float angle = i * 1.47f + 2.2f * u;
                    Vector3 edge = side * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                    Vector3 lip = lens + f.Axis * (s * .5f * (1 - u));
                    Vector3 offset = edge * (s * (.42f - .34f * u));
                    f.Strip(Motif.Filament, lip + offset, lens, width * 1.6f, width, f.Tint, a, 0);
                    f.Strip(Motif.Filament, lip - offset, lens, width * 1.6f, width, f.Tint, a, 0);
                }
                return;
            }

            // Moving folds of the field converge on the muzzle. A fold narrows
            // and accelerates as it travels from the wide end of the cone.
            Vector3 span = f.Start - f.End;
            float length = span.magnitude;
            if (length < Mathf.Max(f.Pixel, .001f)) return;
            float radius = Mathf.Min(.66f * s, .22f * length);
            // Phase follows beam time, so the moving victim cannot reverse the flow.
            float cycles = .65f * t + 1.8f * f.Age;
            for (int i = 0; i < 3; i++)
            {
                float u = Mathf.Repeat(cycles + .382f * i, 1);
                float tail = Mathf.Max(0, u - .21f);
                float angle = i * 2.4f + 2.3f * f.Age;
                Vector3 rim = radius * (side * Mathf.Cos(angle) + up * Mathf.Sin(angle));
                Vector3 from = f.End + span * (tail * tail) + rim * (1 - tail * tail);
                Vector3 tip = f.End + span * (u * u) + rim * (1 - u * u);
                float a = power * Mathf.Clamp01(5 * u) * Mathf.Clamp01(7 * (1 - u));
                f.Strip(Motif.Filament, from, tip, width * 3, width * 1.6f, f.Tint, 0, a);
                f.Sprite(Motif.Spark, tip, width * 2.4f, core, a * .78f, angle);
                f.Strip(Motif.Tracer, Vector3.Lerp(from, tip, .67f), tip,
                    width * .34f, width, core, 0, a * .74f);
            }
        }

        static void TractorGrip(in WeaponFx f, Color core)
        {
            // The initial catch and the following compression are separate beats.
            float age = f.Age, s = f.Size, power = f.Strength;
            if (age >= .65f) return;
            float pull = Mathf.Clamp01(age / .26f);
            float pinch = Mathf.Clamp01(1 - Mathf.Abs(age - .26f) / .092f);
            float pulse = power * (Mathf.Exp(-age * 24) + pinch * pinch);
            Vector3 center = f.Start + Vector3.up * (.23f * s * pull);
            f.Sprite(Motif.Shock, center, s * (1.42f - 1.25f * pull * pull), f.Tint,
                power * .52f * (1 - pull * pull), f.Random(31) * 6);
            f.Sprite(Motif.Flash, center, .76f * s, core, pulse, f.Random(32) * 6);
            f.Light(center, f.Tint, 2.2f * s, pulse);

            bool ground = f.Surface == StrikeSurface.Ground;
            bool hull = f.Surface == StrikeSurface.Hull;
            for (int i = 0; i < 6; i++)
            {
                float u = (age - .115f * f.Random(i)) / (.33f + .19f * f.Random(i + 10));
                if (u <= 0 || u >= 1) continue;
                float angle = i * 2.4f + f.Random(i + 20) + u * (1.1f + 2.3f * u);
                float radius = (.91f + .72f * f.Random(i + 40)) * (1 - u * u);
                float lift = (.06f + .67f * u) * (1 - u);
                Vector3 tip = center + s * (Radial(angle) * radius + Vector3.up * lift);
                Vector3 trail = center + s * (Radial(angle - .42f) * (radius + .32f * u) + Vector3.up * lift);
                float a = power * Mathf.Clamp01(u * 7) * Mathf.Clamp01(5 * (1 - u));
                f.Strip(Motif.Filament, trail, tip, .14f * s, .065f * s, f.Tint, 0, a);
                if (f.Water || ground)
                    f.Sprite(ground ? Motif.Dust : Motif.Mist, tip, s * (.39f - .26f * u),
                        ground ? Vapor : Spindrift, a * .59f, angle);
                else if (hull && (i & 1) == 0)
                    f.Sprite(Motif.Shard, tip, .073f * s, Soot, a, angle * 3);
                else
                    f.Sprite(Motif.Spark, tip, .15f * s, core, a, angle);
                if ((i & 1) == 0)
                    f.Strip(Motif.Tracer, tip, center, .039f * s, .012f * s, core, a * u, 0);
            }
        }
    }
}
