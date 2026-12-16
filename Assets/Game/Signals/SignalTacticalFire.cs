using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        void DrawHeavyBlast(CameraFrame frame, Camera camera, Vector3 pos, Flash hit, float age, float force, float linger)
        {
            bool giant = hit.Emitter.Tier == 4;
            float radius = Mathf.Min(24, hit.Radius);
            int seed = (hit.Tick * 31 + Mathf.RoundToInt(pos.x * 12 + pos.z * 7)) & 65535;
            Color tint = ShotTint(hit.Emitter, hit.Gun, hit.Flight?.Slot ?? hit.Slot);
            float ground = world.Map.Height(Xz(pos));
            bool surface = pos.y - Mathf.Max(ground, 0) < radius * .65f + .75f;
            bool water = surface && ground < -.05f;
            Color rim = water ? Spindrift : Color.Lerp(tint, Ivory, .43f);
            if (age < .32f)
            {
                float heat = 1 - Mathf.SmoothStep(0, 1, age / .32f);
                frame.Flight.Glow(pos, radius * 1.24f, Opacity(tint, heat * .91f));
                frame.Flight.Glow(pos, radius * .55f, Opacity(Ivory, heat));
                frame.Lights.Add(pos + Vector3.up * (radius * .19f), tint, radius * 1.95f, heat * 1.6f);
                float strength = force * Mathf.InverseLerp(2, 9, radius);
                if (strength > .05f) Impacts.Add((pos, age, strength));
            }

            float wave = age / (giant ? .59f : .43f);
            float front = radius * (1 - .91f * (1 - wave) * (1 - wave));
            if (surface && wave < 1)
                GroundWave(frame.Effects, camera, Xz(pos), front,
                    .09f + radius * .036f, Opacity(rim, .81f * (1 - wave)), giant ? 36 : 24);
            if (camera.orthographicSize > 76 || radius * camera.pixelHeight < 30 * camera.orthographicSize) return;
            if (wave < 1)
            {
                // Put the strongest refraction on the outward-moving pressure front.
                frame.Lens(pos, front / .74f, Opacity(rim, 1 - wave * wave));
                if (!water) BurstFragments(frame, pos, radius * .51f, wave, seed, tint, giant ? 14 : 8);
                if (giant && wave > .17f)
                {
                    float t = (wave - .17f) / .83f;
                    Vector3 crown = pos + Vector3.up * (radius * (.12f + .69f * Mathf.Sqrt(t)));
                    frame.Flight.Flame(pos, crown, radius * .43f, Opacity(rim, 1 - t), seed, t);
                    BurstCloud(frame.Flight, crown, radius * .28f, t, seed + 53, water ? Spindrift : tint, water, 5);
                }
            }

            // Secondary bursts follow the expanding front. Only the original impact deals damage.
            int count = giant ? 8 : 4;
            for (int i = 0; i < count; i++)
            {
                float progress = (i + Hash01(seed, i)) / count;
                float delay = .055f + progress * (giant ? .42f : .27f);
                float life = linger > 0 ? (linger - delay) * (.56f + .44f * progress) : giant ? .51f : .39f;
                float t = (age - delay) / life;
                if (t < 0 || t >= 1) continue;
                Vector3 direction = Radial(seed + i * 2.4f);
                Vector3 point = pos + direction * (radius * (.31f + .48f * progress));
                if (surface) point = Surface(Xz(point), .18f);
                else point.y += radius * (Hash01(seed + 21, i) - .5f) * .64f;
                float size = radius * (.15f + .091f * Hash01(seed + 63, i));
                Color flame = water ? Spindrift : Color.Lerp(Fire, tint, .38f);
                BurstCloud(frame.Flight, point, size, t, seed + 37 * i, flame, water, 3);
                float ignition = 1 - Mathf.SmoothStep(0, 1, (age - delay) / .14f);
                if (ignition > 0)
                {
                    frame.Flight.Glow(point, size * .97f, Opacity(Ivory, ignition));
                    frame.Lights.Add(point, flame, size * 3.2f, ignition * .91f);
                }
                frame.Flight.Glow(point, size * 2.2f, Opacity(rim, (1 - t) * (1 - t)));
            }
        }

        void DrawImpact(CameraFrame frame, Vector3 pos, Flash hit, float age, float t, float detail, float force, bool lingering)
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
            float fire = lingering ? 1 - Mathf.SmoothStep(0, 1, t * 2.8f) : heat;
            float spread = Mathf.Sqrt(t);
            float fade = lingering ? 1 - t * t : (1 - t) * (1 - t);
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
                Color tint = Color.Lerp(ash, hot, fire * (i == 0 ? 1 : .52f));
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
