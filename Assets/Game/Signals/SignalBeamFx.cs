using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        static void BeamFx(in WeaponFx f)
        {
            bool mark = f.Gun.Debuff == Debuff.Expose;
            bool pulse = f.Gun.Hits == Targets.Air || f.Gun.Reload < .6f;
            float s = f.Size * (mark ? .48f : f.Gun.Sweeping ? 1.1f : pulse ? .67f : .86f);
            Color core = Color.Lerp(f.Tint, Color.white, .72f);
            switch (f.Stage)
            {
                case FxStage.Charge: BeamFocus(f, s, core); break;
                case FxStage.Muzzle: BeamLens(f, s, core); break;
                case FxStage.Flight: BeamColumn(f, s, core, pulse); break;
                case FxStage.Impact: BeamCut(f, s, core, mark); break;
            }
        }

        static void BeamFocus(in WeaponFx f, float s, Color core)
        {
            float t = f.T;
            float input = Mathf.SmoothStep(0, 1, t);
            float focus = input * f.Strength;
            Vector3 lens = f.Start + f.Axis * (.08f * s);
            f.Sprite(Motif.Halo, lens, (1.48f - .42f * input) * s, f.Tint, .93f * focus);
            f.Sprite(Motif.Flare, lens, (.29f + .94f * focus) * s, core, focus);
            f.Light(lens, f.Tint, 2.1f * s, 1.24f * focus);

            // A staggered fan of fine lines contracts into the focal point.
            Vector3 side = WakeNormal(f.Axis), up = Vector3.Cross(side, f.Axis);
            for (int i = 0; i < 5; i++)
            {
                float u = Mathf.Clamp01((t - f.Random(i) * .38f) / .62f);
                if (u <= 0 || u >= 1) continue;
                float phase = i * 2.4f + f.Random(10) * 6.28f + u * .55f;
                Vector3 ray = side * Mathf.Cos(phase) + up * Mathf.Sin(phase) + f.Axis * .56f;
                float length = s * (.86f + f.Random(i + 20) * .58f);
                Vector3 head = lens + ray * (length * (1 - u * u));
                float light = f.Strength * Mathf.Sin(Mathf.PI * u);
                f.Strip(Motif.Tracer, head + ray * (.45f * length * u), head, 0, s * .083f, f.Tint, 0, light);
                f.Sprite(Motif.Spark, head, .17f * s, core, light, phase);
            }
        }

        static void BeamLens(in WeaponFx f, float s, Color core)
        {
            float age = f.Age;
            Vector3 lens = f.Start + f.Axis * (.08f * s);
            float flash = f.Strength * Mathf.SmoothStep(1, 0, age / .14f);
            float after = f.Strength * Mathf.Exp(-9 * age);
            if (age < .14f)
            {
                f.Sprite(Motif.Flash, lens, .72f * s, core, flash, f.Random(0) * 6.28f);
                f.Light(lens, f.Tint, 1.8f * s, flash);
                f.Strip(Motif.Filament, lens, lens + f.Axis * s, .19f * s, .04f * s, core, flash, 0);
            }
            if (after > .01f)
                f.Sprite(Motif.Flare, lens, s * (.41f + .66f * after), f.Tint, after);

            // Short vapor ribbons peel from the cooling aperture after ignition.
            Vector3 side = WakeNormal(f.Axis);
            for (int i = 0; i < 2; i++)
            {
                float u = (age - .046f * (i + 1)) / (.29f + .24f * f.Random(i));
                if (u <= 0 || u >= 1) continue;
                Vector3 outward = side * ((i % 2 == 0 ? 1 : -1) * (.15f + .13f * f.Random(10 + i)));
                Vector3 start = lens + (outward * .4f - f.Axis * .14f) * s;
                Vector3 vent = start + (outward + Vector3.up * (.19f + .54f * u)) * (s * Mathf.Sqrt(u));
                float wisp = .32f * f.Strength * Mathf.Sin(Mathf.PI * u);
                f.Strip(Motif.Plume, start, vent, .09f * s, .25f * s, Color.Lerp(f.Tint, Vapor, u), wisp, 0);
            }
        }

        static void BeamColumn(in WeaponFx f, float s, Color core, bool pulse)
        {
            // The base ray defines the straight optical axis. Its thin outer sheath
            // carries traveling bright patches, without shifting the centerline.
            float width = Mathf.Max(f.Pixel * 1.68f, s * (f.Gun.Sweeping ? .18f : .097f));
            float power = f.Strength * (pulse ? Mathf.Lerp(1, .2f, Mathf.Clamp01(3 * f.T)) : 1);
            f.Strip(Motif.Tracer, f.Start, f.End, width, .82f * width, f.Tint, .58f * power, .49f * power);
            // The low-intensity sheath is widest where the beam leaves the lens.
            f.Strip(Motif.Tracer, f.Start, f.End, 5.2f * width, 3.8f * width, f.Tint, .22f * power, .11f * power);
            f.Sprite(Motif.Halo, f.End, .81f * s, f.Tint, .69f * power);
            float speed = Mathf.Clamp(72 / Mathf.Max(1, Vector3.Distance(f.Start, f.End)), 1.6f, 5.4f);
            for (int i = 0; i < 2; i++)
            {
                float t = Mathf.Repeat(f.Age * speed + (i + f.Random(i) * .5f) * .5f, 1);
                float gain = power * (4 * t * (1 - t));
                Vector3 head = Vector3.Lerp(f.Start, f.End, t);
                Vector3 tail = Vector3.Lerp(f.Start, f.End, t - .11f - .15f * f.Random(i + 7));
                f.Strip(Motif.Filament, tail, head, 4.1f * width, width, f.Tint, 0, .86f * gain);
                if (!pulse)
                    f.Strip(Motif.Tracer, tail, head, width, .6f * width, core, 0, .67f * gain);
            }
        }

        static void BeamCut(in WeaponFx f, float s, Color core, bool mark)
        {
            float age = f.Age;
            bool water = f.Surface is StrikeSurface.Water or StrikeSurface.Submerged;
            bool ground = f.Surface == StrikeSurface.Ground;
            bool metal = !water && !ground && f.Cue != PayloadCue.Corrosive;
            Color heat = metal ? CutHeat : water ? Spindrift : f.Tint;
            float flash = f.Strength * Mathf.SmoothStep(1, 0, age / .13f);
            if (flash > 0)
            {
                f.Sprite(Motif.Flare, f.Start, s * 1.13f, core, flash);
                f.Sprite(Motif.Flash, f.Start, s * .72f, f.Tint, flash, 6.28f * f.Random(5));
                f.Light(f.Start + Vector3.up * (.13f * s), f.Tint, s * 2, flash);
            }
            if (mark) return;

            // The beam boils off a thin layer of the struck material.
            float cut = f.Strength * Mathf.Exp(-age * (metal ? 6 : 11));
            if (cut > .01f) f.Sprite(Motif.Halo, f.Start, .5f * s, heat, cut);
            Vector3 lean = Radial(6.28f * f.Random(0));
            for (int i = 0; i < 2; i++)
            {
                float t = (age - .049f * i) / (.46f + .36f * f.Random(i + 1));
                if (t <= 0 || t >= 1) continue;
                float angle = 6.28f * f.Random(i + 7);
                Vector3 drift = lean * .32f + Radial(angle) * (ground ? .89f : .24f);
                Vector3 p = f.Start + (drift + Vector3.up * (ground ? .47f : 1.22f)) * (s * Mathf.Sqrt(t));
                p += SmokeWind * (.37f * age);
                float opacity = f.Strength * .42f * Mathf.Clamp01(t * 10) * (1 - t) * (1 - t);
                var vapor = water ? Spindrift : ground ? new Color(.62f, .53f, .41f) : Vapor;
                f.Sprite(ground ? Motif.Dust : water ? Motif.Mist : Motif.Smoke, p, s * (.24f + .48f * t),
                    Color.Lerp(vapor, heat, .4f * cut), opacity, angle + .66f * t);
            }

            // A narrow, asymmetric spray of melt separates into cooling droplets.
            for (int i = 0; i < (f.Gun.Sweeping ? 8 : 6); i++)
            {
                float u = (age - .13f * f.Random(20 + i)) / (.17f + .34f * f.Random(30 + i));
                if (u <= 0 || u >= 1) continue;
                Vector3 throwDir = lean * .94f + Radial(f.Random(40 + i) * 6.28f) * .88f;
                float lift = 1.1f + 2.3f * f.Random(50 + i);
                Vector3 head = f.Start + (throwDir + Vector3.up * (lift * (1 - u))) * (s * u);
                Vector3 tail = head - (throwDir + Vector3.up * (lift * (1 - 2 * u))) * (s * Mathf.Min(u, .14f));
                Color tint = Color.Lerp(core, heat, Mathf.Clamp01(u * 3));
                float brightness = f.Strength * (1 - u * u) * (metal ? 1 : .53f);
                f.Strip(Motif.Tracer, tail, head, 0, Mathf.Max(1.4f * f.Pixel, .057f * s), tint, 0, brightness);
                f.Sprite(Motif.Spark, head, .16f * s, tint, brightness, u * 4 + i);
            }
        }
    }
}
