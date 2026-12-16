using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        void DrawImpact(CameraFrame frame, Vector3 pos, Flash hit, float age, float t, float detail, float force)
        {
            bool blast = hit.Kind == "blast";
            float radius = hit.Radius;
            bool water = pos.y < 1.2f && world.Map.Height(Xz(pos)) < -.05f;
            float size = blast ? Mathf.Clamp(.68f * radius, .8f, 4.3f) : Mathf.Clamp(radius, .48f, 1.3f);
            size *= 1 + .25f * force;
            if (blast && hit.Flight != null)
            {
                Vector3 incoming = hit.Flight.Prev - hit.Pos;
                pos += Vector3.ClampMagnitude(incoming, size * .32f);
            }
            int seed = (hit.Tick * 31 + Mathf.RoundToInt(pos.x * 12 + pos.z * 7)) & 65535;

            float heat = 1 - Mathf.SmoothStep(0, 1, age / (blast ? .16f : .055f));
            float spread = Mathf.Sqrt(t);
            float fade = (1 - t) * (1 - t);
            var ash = water ? Spindrift : blast ? Soot : Vapor;
            int slot = hit.Flight?.Slot ?? hit.Slot;
            var tintAtSource = ShotTint(hit.Emitter, hit.Gun, slot);
            bool energy = hit.Gun?.Kind is ShotKind.Beam or ShotKind.Tractor or ShotKind.Disruptor;
            var hot = Color.Lerp(blast ? Fire : Gold, tintAtSource, energy ? .85f : .36f);
            var fx = frame.Flight;
            int count = detail < .24f ? 1 : blast ? 5 : 3;
            for (int i = 0; i < count; ++i)
            {
                float lift = .65f + .65f * Hash01(seed, i);
                Vector3 side = Radial(6.28f * Hash01(seed + 17, i));
                float drift = i == 0 ? .1f : .4f + .58f * Hash01(seed + 7, i);
                float rise = water ? 3.5f * t * (1 - t) : .61f * spread + .92f * t;
                Vector3 center = pos + size * (side * (spread * drift) + Vector3.up * (lift * rise));
                float width = size * ((i == 0 ? .48f : .21f) + spread * lift);
                Color tint = Color.Lerp(ash, hot, heat * (i == 0 ? 1 : .52f));
                fx.Puff(center, width, Opacity(tint, fade * (blast ? .78f : .52f)), seed + i, t);

                if (blast && !water && i > 0 && t < .46f && detail > .5f)
                {
                    float u = t / .46f;
                    Vector3 chip = pos + size * u * (side * (1 + drift) + Vector3.up * (3 * lift * (1 - u)));
                    fx.Puff(chip, .058f * size, Opacity(Char, 1 - u), seed + 31 + i, u);
                }
            }
            if (heat <= 0) return;
            var flash = pos + Vector3.up * (size * .28f);
            fx.Puff(flash, size * (blast ? .49f : .26f), Opacity(Color.Lerp(hot, Ivory, .38f), heat), seed + 13, t);
            frame.Lights.Add(flash, hot, size * 2.7f, heat * (blast ? .86f : .34f));
        }
    }
}
