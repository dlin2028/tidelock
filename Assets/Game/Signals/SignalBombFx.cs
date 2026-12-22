using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        void BombFx(in WeaponFx f)
        {
            if (f.Stage == FxStage.Impact) BombDetonation(f);
            else if (f.Stage == FxStage.Flight) BombFins(f);
            else BombBay(f);
        }

        // Air curls off the opening bay, then a short pneumatic kick clears the rack.
        static void BombBay(in WeaponFx f)
        {
            bool opening = f.Stage == FxStage.Charge;
            float s = f.Size, age = f.Age;
            if (!opening && age >= .37f) return;
            float travel = opening ? Mathf.SmoothStep(0, 1, f.T) : 1;
            Vector3 side = WakeNormal(f.Axis);
            Vector3 aft = Vector3.Cross(side, Vector3.up);
            Color vapor = Color.Lerp(Ivory, Spindrift, .36f);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector3 rail = side * sign;
                Vector3 lip = f.Start + s * (rail * (.07f + .14f * travel) + Vector3.down * .14f);
                float strength = f.Strength * travel * (opening ? 1 : Mathf.Clamp01(1 - age * 8));
                if (strength > 0)
                {
                    Vector3 end = lip + s * (aft + rail * .17f) * (.15f + .62f * travel);
                    f.Strip(Motif.Plume, lip, end, .062f * s, .15f * s, vapor, .49f * strength, 0);
                    f.Sprite(Motif.Mist, lip, .16f * s, vapor, .53f * strength, sign * travel);
                    f.Strip(Motif.Filament, lip, end, .022f * s, .046f * s, Ivory, .35f * strength, 0);
                }
                if (opening) continue;

                float kick = Mathf.Clamp01(age * 9);
                Vector3 ram = lip + s * (Vector3.down + rail * .21f + aft * .24f) * kick;
                if (kick < 1)
                    f.Strip(Motif.Plume, lip, ram, .075f * s, .27f * s, Ivory, f.Strength * (1 - kick), 0);
                for (int i = 0; i < 3; i++)
                {
                    float u = (age - .029f * i) / (.37f - .04f * i);
                    if (u <= 0 || u >= 1) continue;
                    float roll = f.Random(i + 4 * sign + 4);
                    Vector3 drift = aft * (.32f + roll) + rail * (.15f + .3f * i) + Vector3.down * (.66f - .13f * i);
                    f.Sprite(Motif.Mist, lip + drift * (s * Mathf.Sqrt(u)), s * (.14f + .34f * u),
                        vapor, .64f * f.Strength * (1 - u) * Mathf.Clamp01(16 * u), sign * (roll + u));
                }
            }
        }

        // Only the fin tips shed condensation. The casing stays dark between brief glints.
        static void BombFins(in WeaponFx f)
        {
            float dive = Mathf.Clamp01(-f.Axis.y);
            float speed = Mathf.Clamp01(f.Age * 6) * (.36f + .64f * dive);
            float s = f.Size, density = f.Strength * speed;
            float width = Mathf.Max(.04f * s, .68f * f.Pixel);
            Vector3 side = WakeNormal(f.Axis);
            Color mist = f.Cue == PayloadCue.Corrosive ? Color.Lerp(Ivory, CorrosiveVapor, .4f) : Ivory;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector3 fin = side * sign;
                Vector3 root = f.End + fin * (.095f * s);
                Vector3 tail = root + (fin * .12f - f.Axis) * (s * speed);
                f.Strip(Motif.Plume, root, tail, width, width * 2.3f, mist, density * .56f, 0);
                f.Strip(Motif.Filament, root, tail, width * .59f, width, mist, density * .45f, 0);
                float u = Mathf.Repeat(f.Age * 4 + f.Random(sign + 3), 1);
                Vector3 eddy = Vector3.Lerp(root, tail, u) + fin * (.035f * s * Mathf.Sin(u * 6));
                f.Sprite(Motif.Mist, eddy, s * (.07f + .09f * u), mist, density * .28f * Mathf.Sin(u * Mathf.PI), sign * u);
            }
        }

        void BombDetonation(in WeaponFx f)
        {
            float s = f.Size, age = f.Age;
            bool soil = f.Surface == StrikeSurface.Ground, acid = f.Cue == PayloadCue.Corrosive;
            float load = Mathf.InverseLerp(3, 8, f.Gun.Splash);
            Color heat = acid ? CorrosiveVapor : f.Cue == PayloadCue.Marker ? Spindrift : Fire;
            Color dust = acid ? SporeVapor : soil ? GroundDust : Soot;
            Vector3 p = f.Start, up = Vector3.up * s;
            Vector3 forward = new Vector3(f.Axis.x, 0, f.Axis.z) * s;
            float turn = 6.28f * f.Random(0);
            float flash = Mathf.Clamp01(1 - age / .105f);
            float burn = Mathf.Clamp01(1 - age / (.23f + load * .13f));
            float power = f.Strength * Mathf.Clamp01((1 - f.T) * 5);

            // Each bank of ejecta starts at the blast front, then lags and rolls upward in the draft.
            for (int i = 0; i < 5; i++)
            {
                float bias = f.Random(i + 7);
                float u = (age - bias * .046f) / (.69f + .36f * bias + .21f * load);
                if (u <= 0 || u >= 1) continue;
                Vector3 outflow = Radial(turn + i * 2.4f) * s + forward * .32f;
                float sweep = 1 - Mathf.Exp(-8 * u);
                float rise = (i & 1) == 0 ? .16f + .38f * u : (.45f + bias) * u + .22f;
                Vector3 bank = p + (outflow * (1.28f + .76f * bias) + up * rise) * sweep + SmokeWind * (.42f * age);
                float density = power * (.83f - .46f * u) * Mathf.Clamp01(u * 16) * Mathf.Clamp01(2 * (1 - u));
                f.Sprite(acid ? Motif.Mist : soil ? Motif.Dust : Motif.Smoke, bank,
                    s * (.16f + .39f * sweep + .32f * u), Color.Lerp(dust, heat, burn * .56f), density, bias * 6 + u);
                if (i % 2 == 0 && u < .42f)
                    f.Strip(Motif.Plume, p, bank, s * .084f, s * .37f, dust, 0, density * (1 - u / .42f));
            }

            // The hot vertical plume breaks through after the much faster lateral blast.
            for (int i = 0; i < 3; i++)
            {
                float t = age - .04f * i;
                if (t < 0) continue;
                Vector3 lean = Radial(turn + i * 2.4f) * (s * .45f) - forward * .22f;
                float lift = Mathf.Sqrt(t) * (1.1f + .6f * f.Random(15 + i));
                Vector3 head = p + (up + lean) * lift + SmokeWind * (.56f * t);
                float soot = Mathf.Clamp01(t * 6) * Mathf.Clamp01(1 - t / (1.24f + load * .42f));
                f.Sprite(acid ? Motif.Mist : Motif.Smoke, head, s * (.25f + .54f * lift),
                    acid ? CorrosiveVapor : Smoke, .72f * power * soot, turn + i + t);
                if (burn > 0)
                {
                    float ignition = i == 0 ? 1 : Mathf.Clamp01(t * 42);
                    f.Sprite(acid ? Motif.Mist : Motif.Ember, head, s * (.42f + .47f * lift),
                        Color.Lerp(heat, Ivory, flash), power * burn * ignition, lean.x + t, 1.32f);
                }
            }
            if (burn > 0)
            {
                Color core = Color.Lerp(heat, Ivory, flash);
                f.Light(p + up * .48f, core, s * 3.3f, power * (1.8f * flash + .96f * burn));
                f.Sprite(Motif.Halo, p + up * .13f, s * 1.4f, core, power * burn * .63f);
                if (flash > 0) f.Sprite(Motif.Flash, p, s * 1.32f, Ivory, power * flash, turn);
            }

            // A sparking casing cools into tumbling fragments before it falls back to the surface.
            for (int i = 0; i < 8; i++)
            {
                float weight = f.Random(20 + i);
                float u = age / (.47f + .54f * weight);
                if (u <= 0 || u >= 1) continue;
                Vector3 spread = Radial(turn + i * 2.4f + weight) * (s * (2.87f - weight)) + forward * .42f;
                Vector3 lift = up * (1.89f + 5.2f * weight);
                Vector3 chip = p + (spread + lift * (1 - u)) * u;
                float fade = power * Mathf.Clamp01((1 - u) * 4);
                if (u < .41f)
                {
                    Vector3 tail = chip - (spread + lift * (1 - 2 * u)) * Mathf.Min(.084f, u);
                    f.Strip(Motif.Tracer, tail, chip, .012f * s, .05f * s,
                        Color.Lerp(Ivory, heat, u * 4), 0, fade * (1 - u / .41f));
                }
                if (i % 2 == 0 && u > .22f)
                    f.Sprite(acid ? Motif.Mist : Motif.Shard, chip, s * (.044f + .05f * weight),
                        acid ? CorrosiveVapor : dust, fade * Mathf.Clamp01((u - .22f) * 7), turn + 12 * u);
            }
        }
    }
}
