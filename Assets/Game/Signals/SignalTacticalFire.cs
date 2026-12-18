using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        readonly struct Impact
        {
            public const float HeavySize = 1.4f;
            public readonly ImpactLook Look;
            public readonly Color Tint;
            public readonly float Size, Duration, Pressure;

            public static float SizeFor(in Flash hit, float width, float damage)
            {
                var kind = hit.Gun?.Kind ?? ShotKind.Bolt;
                bool air = hit.Gun?.Hits == Targets.Air;
                // Tier bonuses widen gameplay splash even for small secondary mounts.
                // Bound the visible burst by the round's radius or ray's width and its per-shot damage.
                float power = Mathf.Sqrt(Mathf.Max(0, damage));
                float limit = kind switch
                {
                    ShotKind.AntiMissile or ShotKind.AntiTorpedo => .36f,
                    ShotKind.AntiNuke => 1.15f,
                    _ when air => Mathf.Min(.85f, .12f + 4 * width),
                    ShotKind.Beam or ShotKind.Tractor => .12f + 4 * width,
                    ShotKind.Disruptor => .045f * power + 2 * width,
                    ShotKind.Bolt => .035f * power + 1.8f * width,
                    ShotKind.Rocket or ShotKind.Torpedo => .04f * power + 4 * width,
                    _ => .077f * power + 3.25f * width
                };
                float radius = hit.Kind switch
                {
                    "blast" => hit.Radius * .42f,
                    "beam" => 3 * width + .02f * power,
                    _ => hit.Radius * .64f
                };
                return Mathf.Clamp(Mathf.Min(radius, limit), .19f, 5.8f);
            }

            public Impact(in Flash hit, ImpactLook look, Color tint, float width)
            {
                Look = look;
                var kind = hit.Gun?.Kind ?? ShotKind.Bolt;
                bool air = hit.Gun?.Hits == Targets.Air;
                Size = SizeFor(hit, width, hit.Gun?.Damage ?? 0);
                Tint = Opacity(tint, Mathf.Lerp(.55f, .88f, Size / 4));

                bool explosive = !air && kind is (ShotKind.Shell or ShotKind.Rocket or ShotKind.Bomb
                    or ShotKind.Torpedo or ShotKind.Tactical);
                Pressure = explosive ? Mathf.InverseLerp(HeavySize, 4.8f, Size) : 0;
                Duration = kind switch
                {
                    ShotKind.Tractor => .42f,
                    ShotKind.Disruptor => .28f + .13f * Size,
                    _ when explosive => .22f + .2f * Size + .8f * Pressure,
                    _ => .14f + .15f * Size
                };
            }
        }

        internal float ScarRadius(in Flash hit)
        {
            if (hit.Kind == "nuke") return RuptureRadius(hit) * StrategicCoreScale;
            float width = hit.Gun.Kind is ShotKind.Beam or ShotKind.Disruptor
                ? Ray(hit.Emitter, hit.Gun, hit.Slot, out _).Width
                : Projectile(hit.Emitter, hit.Gun, hit.Slot).Radius;
            return Impact.SizeFor(hit, width, hit.Flight?.Damage ?? hit.Gun.Damage);
        }

        Impact Contact(in Flash hit)
        {
            if (hit.Gun?.Kind is ShotKind.Beam or ShotKind.Disruptor or ShotKind.Tractor)
            {
                var ray = Ray(hit.Emitter, hit.Gun, hit.Slot, out var tint);
                return new Impact(hit, ray.Impact, tint, ray.Width);
            }
            var round = Projectile(hit.Emitter, hit.Gun, hit.Slot);
            return new Impact(hit, round.Impact, round.Tint, round.Radius);
        }

        Color GroundDust => world.Map.Kind switch
        {
            MapKind.Desert => new Color(.78f, .65f, .45f),
            MapKind.Ares => new Color(.64f, .38f, .24f),
            MapKind.Umbra => new Color(.42f, .41f, .4f),
            MapKind.Nix => new Color(.84f, .87f, .89f),
            _ => world.Map.Alpine ? new Color(.73f, .76f, .77f) : new Color(.53f, .43f, .31f)
        };

        void DrawBlastFront(CameraFrame frame, Vector3 center, float radius, float age, float duration,
            float detail, Color tint, int seed)
        {
            // Reach the damage boundary early enough to show it at full strength before fading.
            float t = age / Mathf.Min(duration, Mathf.Min(1.55f, .26f + .043f * radius));
            if (t >= 1) return;
            float pixel = Mathf.Max(.001f, frame.Canvas.UnitsPerPixel(center));
            float pixels = radius / pixel;
            if (pixels < 1) return;
            float travel = Mathf.Clamp01(t / .56f);
            float reach = radius * (1 - .88f * (1 - travel) * (1 - travel));
            float fade = 1 - Mathf.SmoothStep(0, 1, (t - .56f) / .44f);
            float width = Mathf.Clamp(1.7f * pixel, radius * .053f, radius * .26f);

            float ground = world.Map.Height(Xz(center));
            bool submerged = center.y < -.65f && ground < -.65f;
            bool surface = !submerged && center.y - Mathf.Max(0, ground) < Mathf.Max(.5f, radius * .25f);
            var fx = submerged ? frame.Submerged : frame.Flight;
            bool close = pixels > 13 && detail > .14f && fx.Count < 3000;
            int segments = close ? (pixels > 60 ? 48 : 24) : 12;
            Color rim = Opacity(Color.Lerp(tint, submerged ? Spindrift : Ivory, .6f), .52f * fade);
            Vector3 last = default;
            for (int i = 0; i <= segments; i++)
            {
                Vector3 p = center + Radial(i * (2 * Mathf.PI / segments)) * reach;
                float height = surface ? world.Map.Height(Xz(p)) : 0;
                if (surface) p.y = Mathf.Max(0, height) + .09f + .28f * width;
                if (i > 0) fx.Streak(last, p, width, width, rim, rim);
                last = p;
                if (!close || i % 3 != 1) continue;
                // Dust and foam trail the front, changing material where it crosses a shore.
                Color material = submerged || height < 0 ? Spindrift : surface ? GroundDust : tint;
                float size = radius * (.06f + .12f * travel) * (.7f + .6f * Hash01(seed, i));
                p.y += .36f * size * travel;
                fx.Puff(p, size, Opacity(material, .5f * travel * fade), seed + i, t);
            }
        }

        void DrawImpact(CameraFrame frame, Camera camera, Vector3 pos, in Flash hit, in Impact impact,
            float age, float detail, bool heavy)
        {
            var look = impact.Look;
            var tint = impact.Tint;
            float size = impact.Size;
            float duration = impact.Duration;
            // Preserve each silhouette when the camera pulls back or a salvo fills the mesh.
            bool close = detail > .24f && (heavy || frame.Flight.Count < 2048)
                && size * camera.pixelHeight > camera.orthographicSize * 9;
            int minimum = look.Style == ImpactStyle.FoamRing ? 3 : 2;
            int count = close ? Mathf.Max(minimum, Mathf.RoundToInt(look.Lobes * Mathf.Lerp(.48f, .85f, size / 4)))
                : minimum;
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
            if (heavy && impact.Pressure > 0)
                DrawPressure(frame, camera, pos, size * 1.85f, age, impact.Pressure, surface, water, tint);

            const float burst = .85f;
            float t = age / Mathf.Min(duration, burst);
            if (duration > burst)
                DrawFallout(fx, center, size, age / duration, look, tint, seed, (count + 1) / 2, water);
            if (t >= 1) return;
            float heat = 1 - Mathf.SmoothStep(0, 1, age / (.05f + .03f * size));
            if (heat > 0)
                frame.Lights.Add(center, tint, size * 2.4f, heat * Mathf.Lerp(.2f, 1, size / 4));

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
            float pressure, bool surface, bool water, Color tint)
        {
            if (age < .32f && pressure > .15f) Impacts.Add((pos, age, .55f * pressure));
            float wave = age / Mathf.Lerp(.22f, .43f, pressure);
            if (wave >= 1) return;
            Color rim = water ? Spindrift : Color.Lerp(tint, Ivory, .43f);
            float front = radius * (1 - .91f * (1 - wave) * (1 - wave));
            if (surface)
                GroundWave(frame.Effects, camera, Xz(pos), front,
                    .045f + radius * .027f, Opacity(rim, .56f * pressure * (1 - wave)), pressure > .6f ? 36 : 24);
            if (pressure > .25f && camera.orthographicSize <= 76 && radius * camera.pixelHeight >= 30 * camera.orthographicSize)
                frame.Lens(pos, front / .74f, Opacity(rim, .62f * pressure * (1 - wave * wave)));
        }

        static void DrawShrapnel(FlightMesh fx, Vector3 pos, float size, float t, ImpactLook look,
            Color tint, int seed, int count, Vector3 incoming)
        {
            bool ricochet = look.Style == ImpactStyle.Ricochet;
            float heading = ricochet && Xz(incoming).sqrMagnitude > .0001f ? Mathf.Atan2(incoming.z, incoming.x) : seed;
            float spread = ricochet ? 1.36f : Mathf.PI * 2;
            fx.Glow(pos, size * (ricochet ? 1.2f : .87f), Opacity(tint, 1 - 4 * t));
            int sparks = count + 1;
            Color white = Opacity(Ivory, tint.a);
            for (int i = 0; i < sparks; i++)
            {
                float angle = heading + spread * ((i + Hash01(seed, i)) / sparks - .5f);
                float speed = (ricochet ? 1.8f : 1.1f) * (.61f + Hash01(seed + 7, i));
                float lift = look.Rise * (.75f + 2 * Hash01(seed + 12, i));
                Vector3 velocity = Radial(angle) * speed + Vector3.up * (lift * (1 - t));
                Vector3 point = pos + velocity * (size * t);
                Vector3 tail = point - (velocity - Vector3.up * (lift * t)) * (size * Mathf.Min(t, ricochet ? .23f : .12f));
                float width = size * (ricochet ? .073f : .049f);
                fx.Streak(tail, point, 0, width, Opacity(tint, 0), Opacity(tint, 1 - t * t));
                fx.Glow(point, width * 2.5f, Opacity(i % 3 == 0 ? white : tint, 1 - t));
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
            fx.Glow(pos, size * (dust ? .82f : 1.35f), Opacity(tint, heat));
            for (int i = 0; i < count; i++)
            {
                Vector3 side = Radial(seed + i * (2 * Mathf.PI / count));
                float lift = look.Rise * (.63f + Hash01(seed, i));
                float reach = spread * (.56f + Hash01(seed + 13, i));
                if (dust)
                {
                    Vector3 skirt = pos + (side * (reach * 1.32f) + Vector3.up * (.44f * lift * t)) * size;
                    fx.Puff(skirt, size * (.24f + .67f * spread), Opacity(ash, .63f * (1 - t)), seed + i, t);
                    Vector3 rock = pos + size * t * (side * 1.65f + Vector3.up * (lift * 3 * (1 - t)));
                    fx.Puff(rock, size * .115f, Opacity(water ? Spindrift : Char, 1 - t), seed + i + 11, t);
                }
                else if (flak)
                {
                    Vector3 axis = side + Vector3.up * ((i % 2 == 0 ? 1 : -1) * lift * .59f);
                    Vector3 tip = pos + axis * (size * reach);
                    fx.Puff(tip, size * (.31f + .45f * spread), Opacity(Color.Lerp(ash, tint, heat), .7f * (1 - t)), seed + i, t);
                    fx.Streak(tip, tip + axis * (.86f * size * spread), .09f * size, 0, Opacity(tint, 1 - 2 * t), Opacity(tint, 0));
                }
                else
                {
                    Vector3 plume = pos + size * (side * reach * .59f + Vector3.up * (lift * (.7f * spread + .26f * t)));
                    fx.Puff(plume, size * (.25f + .67f * spread), Opacity(Color.Lerp(ash, tint, heat), .68f * (1 - t)), seed + i, t);
                    fx.Flame(pos, plume + Vector3.up * (.72f * size * lift), size * .52f, Opacity(tint, .58f * heat), seed + 21 + i, t);
                    fx.Glow(plume, size * .66f, Opacity(tint, .45f * heat));
                }
            }
        }

        void DrawCluster(CameraFrame frame, Vector3 pos, float size, float t, ImpactLook look,
            Color tint, int seed, int count, bool surface, bool water)
        {
            var fx = frame.Flight;
            fx.Glow(pos, size * 1.2f, Opacity(tint, 1 - 4 * t));
            count = Mathf.Min(count, 2 + (int)size);
            for (int i = 0; i < count; i++)
            {
                float start = .35f * i / count;
                float u = (t - start) / (1 - start);
                var dir = Radial(seed + i * 2.4f);
                Vector3 point = pos + dir * (size * (.28f + 2 * start));
                if (surface) point = Surface(Xz(point), .18f);
                else point.y += size * (Hash01(seed + 21, i) - .5f) * look.Rise;
                if (u < 0)
                {
                    Vector3 spark = Vector3.Lerp(pos, point, t / start);
                    fx.Streak(Vector3.Lerp(pos, spark, .48f), spark, 0, .065f * size, Opacity(tint, 0), tint);
                    continue;
                }
                float width = size * (.21f + .18f * Hash01(seed + 31, i));
                float flare = 1 - Mathf.SmoothStep(0, 1, u * 3.5f);
                Vector3 up = Vector3.up * (width * look.Rise);
                fx.Puff(point + up * u, width * (.87f + u), Opacity(water ? Spindrift : Soot, .67f * (1 - u)), seed + i, u);
                fx.Flame(point, point + up * 2 + dir * width, width, Opacity(tint, .62f * flare), seed + i, u);
                fx.Glow(point, width * 1.7f, Opacity(tint, .63f * flare));
                if (size > Impact.HeavySize) frame.Lights.Add(point, tint, width * 2.2f, flare * .35f);
            }
        }

        static void DrawSplash(FlightMesh fx, Vector3 pos, float size, float t, ImpactLook look,
            Color tint, int seed, int count)
        {
            bool ring = look.Style == ImpactStyle.FoamRing;
            float spread = Mathf.Sqrt(t);
            float reach = (ring ? 1.55f : .72f) * spread;
            float crest = look.Rise * 4 * t * (1 - t);
            var foam = Color.Lerp(Spindrift, tint, .46f);
            fx.Glow(pos, size * 1.37f, Opacity(tint, 1 - t * 3));
            for (int i = 0; i < count; i++)
            {
                float angle = seed + i * (2 * Mathf.PI / count);
                Vector3 wave = pos + Radial(angle) * (size * reach);
                float lift = crest * (.47f + Hash01(seed, i)) * (ring ? .4f : 1.25f);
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
