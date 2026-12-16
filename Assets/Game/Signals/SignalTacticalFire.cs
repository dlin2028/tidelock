using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        void DrawImpact(CameraFrame frame, Camera camera, Vector3 pos, Flash hit, float age, float duration,
            float detail, float force, bool heavy)
        {
            Color tint;
            ImpactLook look;
            if (hit.Gun?.Kind is ShotKind.Beam or ShotKind.Disruptor or ShotKind.Tractor)
                look = Ray(hit.Emitter, hit.Gun, hit.Slot, out tint).Impact;
            else
            {
                var round = Projectile(hit.Emitter, hit.Gun, hit.Slot);
                look = round.Impact;
                tint = round.Tint;
            }

            bool blast = hit.Kind == "blast";
            float radius = Mathf.Min(24, hit.Radius);
            float size = blast ? Mathf.Clamp(.68f * radius, .8f, 7.8f) : Mathf.Clamp(radius, .48f, 1.3f);
            size *= 1 + .25f * force;
            // Preserve each silhouette when the camera pulls back or a salvo fills the mesh.
            bool close = detail > .24f && (heavy || frame.Flight.Count < 2048)
                && size * camera.pixelHeight > camera.orthographicSize * 9;
            int count = close ? look.Lobes : look.Style == ImpactStyle.FoamRing ? 3 : 2;
            int seed = (hit.Tick * 31 + hit.Slot * 71 + Mathf.RoundToInt(pos.x * 12 + pos.z * 7)) & 65535;
            float ground = world.Map.Height(Xz(pos));
            bool surface = pos.y - Mathf.Max(ground, 0) < size + .75f;
            bool water = surface && ground < -.05f;
            Vector3 incoming = hit.Flight == null ? Vector3.zero : hit.Flight.Prev - hit.Pos;
            Vector3 center = pos + Vector3.ClampMagnitude(incoming, size * .21f);
            center.y = Mathf.Max(center.y, pos.y) + .16f * size;
            var fx = frame.Flight;

            // Delay only the visual release. Damage, victims and pull are resolved at contact.
            float buildup = look.Style switch
            {
                ImpactStyle.Singularity => Mathf.Min(duration * .48f, .56f),
                ImpactStyle.Charge => Mathf.Min(duration * .34f, .38f),
                _ => 0
            };
            if (age < buildup)
            {
                DrawBuildup(frame, center, size, age / buildup, look, tint, count, heavy);
                return;
            }
            age -= buildup;
            duration -= buildup;
            if (heavy) DrawPressure(frame, camera, pos, radius, age, force, hit.Emitter.Tier == 4, surface, water, tint);

            float life = age / duration;
            float t = age / Mathf.Min(duration, 1.18f);
            if (duration > 1.18f)
                DrawFallout(fx, center, size, life, look, tint, seed, count, water);
            if (t >= 1) return;
            float heat = 1 - Mathf.SmoothStep(0, 1, age / (heavy ? .32f : blast ? .17f : .071f));
            if (heat > 0)
                frame.Lights.Add(center, tint, size * 3.1f, heat * (heavy ? 1.6f : blast ? .86f : .34f));

            switch (look.Style)
            {
                case ImpactStyle.Sparks:
                case ImpactStyle.Ricochet:
                    DrawShrapnel(fx, center, size, t, look, tint, seed, count, incoming);
                    break;
                case ImpactStyle.Dust:
                case ImpactStyle.Flak:
                case ImpactStyle.Eruption:
                    DrawEjecta(fx, center, size, t, look, tint, seed, count, water);
                    break;
                case ImpactStyle.Cluster:
                    DrawCluster(frame, center, size, t, look, tint, seed, count, surface, water);
                    break;
                case ImpactStyle.Geyser:
                case ImpactStyle.FoamRing:
                    DrawSplash(fx, center, size, t, look, tint, seed, count);
                    break;
                case ImpactStyle.RedFizzle:
                case ImpactStyle.Lightning:
                    DrawDischarge(fx, camera, center, size, t, look, tint, seed, count, close);
                    break;
                case ImpactStyle.EnergyFizz:
                    DrawFizz(fx, center, size, t, look, tint, seed, count);
                    break;
                case ImpactStyle.Sphere:
                case ImpactStyle.Charge:
                case ImpactStyle.Singularity:
                    DrawRelease(fx, center, size, t, look, tint, count);
                    break;
            }
        }

        void DrawPressure(CameraFrame frame, Camera camera, Vector3 pos, float radius, float age,
            float force, bool giant, bool surface, bool water, Color tint)
        {
            if (age < .32f)
            {
                float strength = force * Mathf.InverseLerp(2, 9, radius);
                if (strength > .05f) Impacts.Add((pos, age, strength));
            }
            float wave = age / (giant ? .59f : .43f);
            if (wave >= 1) return;
            Color rim = water ? Spindrift : Color.Lerp(tint, Ivory, .43f);
            float front = radius * (1 - .91f * (1 - wave) * (1 - wave));
            if (surface)
                GroundWave(frame.Effects, camera, Xz(pos), front,
                    .09f + radius * .036f, Opacity(rim, .81f * (1 - wave)), giant ? 36 : 24);
            if (camera.orthographicSize <= 76 && radius * camera.pixelHeight >= 30 * camera.orthographicSize)
                frame.Lens(pos, front / .74f, Opacity(rim, 1 - wave * wave));
        }

        static void DrawShrapnel(FlightMesh fx, Vector3 pos, float size, float t, ImpactLook look,
            Color tint, int seed, int count, Vector3 incoming)
        {
            bool ricochet = look.Style == ImpactStyle.Ricochet;
            float heading = ricochet && Xz(incoming).sqrMagnitude > .0001f ? Mathf.Atan2(incoming.z, incoming.x) : seed;
            float spread = ricochet ? 1.36f : Mathf.PI * 2;
            fx.Glow(pos, size * (ricochet ? 1.7f : .87f), Opacity(tint, 1 - 4 * t));
            for (int i = 0; i < count * 2; i++)
            {
                float angle = heading + spread * ((i + Hash01(seed, i)) / (count * 2) - .5f);
                float speed = (ricochet ? 2.6f : 1.36f) * (.61f + Hash01(seed + 7, i));
                float lift = look.Rise * (1 + 3 * Hash01(seed + 12, i));
                Vector3 velocity = Radial(angle) * speed + Vector3.up * (lift * (1 - t));
                Vector3 point = pos + velocity * (size * t);
                Vector3 tail = point - (velocity - Vector3.up * (lift * t)) * (size * Mathf.Min(t, ricochet ? .23f : .12f));
                float width = size * (ricochet ? .073f : .049f);
                fx.Streak(tail, point, 0, width, Opacity(tint, 0), Opacity(tint, 1 - t * t));
                fx.Glow(point, width * 2.5f, Opacity(i % 3 == 0 ? Ivory : tint, 1 - t));
            }
        }

        static void DrawEjecta(FlightMesh fx, Vector3 pos, float size, float t, ImpactLook look,
            Color tint, int seed, int count, bool water)
        {
            bool dust = look.Style == ImpactStyle.Dust;
            bool flak = look.Style == ImpactStyle.Flak;
            float spread = Mathf.Sqrt(t);
            Color ash = water ? Spindrift : dust ? new Color(.61f, .47f, .35f) : Char;
            float heat = 1 - Mathf.SmoothStep(0, 1, t * (flak ? 5 : 2.3f));
            fx.Glow(pos, size * (dust ? .82f : 2), Opacity(tint, heat));
            for (int i = 0; i < count; i++)
            {
                Vector3 side = Radial(seed + i * (2 * Mathf.PI / count));
                float lift = look.Rise * (.63f + Hash01(seed, i));
                float reach = spread * (.56f + Hash01(seed + 13, i));
                if (dust)
                {
                    Vector3 skirt = pos + (side * (reach * 1.32f) + Vector3.up * (.44f * lift * t)) * size;
                    fx.Puff(skirt, size * (.24f + .87f * spread), Opacity(ash, .88f * (1 - t)), seed + i, t);
                    Vector3 rock = pos + size * t * (side * 1.65f + Vector3.up * (lift * 3 * (1 - t)));
                    fx.Puff(rock, size * .115f, Opacity(water ? Spindrift : Char, 1 - t), seed + i + 11, t);
                }
                else if (flak)
                {
                    Vector3 axis = side + Vector3.up * ((i % 2 == 0 ? 1 : -1) * lift * .59f);
                    Vector3 tip = pos + axis * (size * reach);
                    fx.Puff(tip, size * (.38f + .51f * spread), Opacity(Color.Lerp(ash, tint, heat), 1 - t), seed + i, t);
                    fx.Streak(tip, tip + axis * (.86f * size * spread), .09f * size, 0, Opacity(tint, 1 - 2 * t), Opacity(tint, 0));
                }
                else
                {
                    Vector3 plume = pos + size * (side * reach * .59f + Vector3.up * (lift * (spread + .43f * t)));
                    fx.Puff(plume, size * (.25f + .84f * spread), Opacity(Color.Lerp(ash, tint, heat), .83f * (1 - t)), seed + i, t);
                    fx.Flame(pos, plume + Vector3.up * (size * lift), size * .67f, Opacity(tint, heat), seed + 21 + i, t);
                    fx.Glow(plume, size * .82f, Opacity(tint, heat));
                }
            }
        }

        void DrawCluster(CameraFrame frame, Vector3 pos, float size, float t, ImpactLook look,
            Color tint, int seed, int count, bool surface, bool water)
        {
            var fx = frame.Flight;
            fx.Glow(pos, size * 1.56f, Opacity(tint, 1 - 4 * t));
            for (int i = 0; i < count; i++)
            {
                float start = .46f * i / count;
                float u = (t - start) / (1 - start);
                var dir = Radial(seed + i * 2.4f);
                Vector3 point = pos + dir * (size * (.35f + 2.4f * start));
                if (surface) point = Surface(Xz(point), .18f);
                else point.y += size * (Hash01(seed + 21, i) - .5f) * look.Rise;
                if (u < 0)
                {
                    Vector3 spark = Vector3.Lerp(pos, point, t / start);
                    fx.Streak(Vector3.Lerp(pos, spark, .48f), spark, 0, .065f * size, Opacity(tint, 0), tint);
                    continue;
                }
                float width = size * (.28f + .23f * Hash01(seed + 31, i));
                float flare = 1 - Mathf.SmoothStep(0, 1, u * 3.5f);
                Vector3 up = Vector3.up * (width * look.Rise);
                fx.Puff(point + up * u, width * (.87f + u), Opacity(water ? Spindrift : Soot, 1 - u), seed + i, u);
                fx.Flame(point, point + up * 2 + dir * width, width, Opacity(tint, flare), seed + i, u);
                fx.Glow(point, width * 2.2f, Opacity(tint, flare));
                frame.Lights.Add(point, tint, width * 3, flare * .78f);
            }
        }

        static void DrawSplash(FlightMesh fx, Vector3 pos, float size, float t, ImpactLook look,
            Color tint, int seed, int count)
        {
            bool ring = look.Style == ImpactStyle.FoamRing;
            float spread = Mathf.Sqrt(t);
            float reach = (ring ? 1.84f : .77f) * spread;
            float crest = look.Rise * 4 * t * (1 - t);
            var foam = Color.Lerp(Spindrift, tint, .46f);
            fx.Glow(pos, size * 1.37f, Opacity(tint, 1 - t * 3));
            for (int i = 0; i < count; i++)
            {
                float angle = seed + i * (2 * Mathf.PI / count);
                Vector3 wave = pos + Radial(angle) * (size * reach);
                float lift = crest * (.47f + Hash01(seed, i)) * (ring ? .48f : 1.7f);
                Vector3 spray = wave + Vector3.up * (lift * size);
                fx.Puff(spray, size * (.34f + .38f * spread), Opacity(foam, .87f * (1 - t)), seed + i, t);
                if (ring)
                {
                    Vector3 next = pos + Radial(angle + 2 * Mathf.PI / count) * (size * reach);
                    fx.Wake(wave, next, size * .39f, size * .39f, Opacity(foam, 1 - t), Opacity(foam, 1 - t));
                }
                else
                    fx.Streak(pos, spray, .24f * size, .061f * size, Opacity(foam, .79f * (1 - t)), Opacity(Ivory, 0));
            }
        }
    }
}
