using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        static readonly Color Cinder = new Color(.98f, .165f, .025f);
        static readonly Color Char = new Color(.076f, .067f, .064f);
        static readonly Color Spindrift = new Color(.63f, .84f, .90f);

        static Vector3 Radial(float angle) => new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));

        const float StrategicCoreScale = .41f;
        static float RuptureRadius(in Flash flash) => Mathf.Clamp(flash.Radius, .5f, 68);

        void DrawRupture(CameraFrame frame, Camera camera, Flash flash, Vector3 pos, float age, float detail, float force,
            float linger = 0)
        {
            var ruin = flash.Ruin;
            bool strategic = flash.Kind == "nuke";
            bool shock = ruin == null && !strategic;
            int seed = ((ruin?.Id ?? flash.Flight?.Source ?? flash.Source) * 27 + flash.Tick * 59
                + Mathf.RoundToInt(pos.x * 9 + pos.z * 13)) & 65535;
            float radius = RuptureRadius(flash);
            float size = ruin != null ? ruin.Radius * (1 + force * .18f)
                : strategic ? radius * StrategicCoreScale
                : Mathf.Clamp(radius * .21f, .76f, 11);
            bool close = detail > .16f && size * camera.pixelHeight > camera.orthographicSize * 14;
            if (ruin != null)
            {
                pos = ruin.Impact;
                float height = ruin.Sinks ? .09f : ruin.Def.Role is Role.Commander or Role.Walker ? 1.28f : .34f;
                pos.y = Mathf.Max(0, pos.y) + .13f + size * height;
            }

            var warhead = strategic ? Projectile(flash.Emitter, flash.Gun, flash.Slot) : default;
            Color tint = strategic ? Color.Lerp(Cinder, warhead.Tint, .42f) : Cinder;
            float burst = strategic ? 1.98f : .92f + force * .94f;
            float duration = linger > 0 ? linger : burst;
            if (age >= duration) return;
            float front = age / burst;
            float t = age / duration;
            float ground = world.Map.Height(Xz(pos));
            bool surface = pos.y - Mathf.Max(0, ground) < size * .75f + 1.2f;
            bool water = surface && ground < -.05f;
            bool submerged = water && ruin != null && ruin.Impact.y < -.35f;
            if (surface && (size > 1.35f || shock || water || strategic))
            {
                float wave = Mathf.Clamp01(front * (strategic ? 1.28f : 1.65f));
                if (wave < 1 && (close || force >= .4f || shock || strategic))
                {
                    float reach = radius * (ruin != null ? 1.51f : 1.04f);
                    float distance = reach * (1 - .93f * (1 - wave) * (1 - wave));
                    var crest = water ? Spindrift : Color.Lerp(tint, Ivory, .42f);
                    if (!strategic && ruin == null)
                        GroundWave(frame.Effects, camera, Xz(pos), distance, .025f * reach + .07f,
                            Opacity(crest, (1 - wave) * .71f), shock ? 48 : 24);
                    if (close && force > .38f)
                    {
                        int count = strategic || shock ? 24 : 13;
                        for (int i = 0; i < count; i++)
                        {
                            Vector3 delta = Radial((i + Hash01(seed, i) * .36f) * (Mathf.PI * 2 / count));
                            var p = Surface(Xz(pos + delta * distance), .11f + .045f * reach * wave);
                            frame.Flight.Puff(p, reach * (.1f + wave * .29f), Opacity(water ? Spindrift : Vapor,
                                Mathf.Sin(wave * Mathf.PI) * .49f), seed + i, wave);
                        }
                    }
                }
            }

            float pulse = 1 - Mathf.SmoothStep(0, 1, front * (strategic ? 2.4f : 3.68f));
            var fx = frame.Flight;
            if (close)
            {
                BurstCloud(fx, pos, size, t, seed, tint, water, 4 + (int)(8 * force), submerged);
                if (!strategic && !submerged && front < 1) BurstFragments(frame, pos, size, front, seed, tint, 6 + (int)(force * 20));
                if (ruin != null && !water && force > .28f)
                {
                    int count = 1 + (int)(force * 3);
                    for (int i = 0; i < count; i++)
                    {
                        float start = .12f + .42f * (i + Hash01(seed, i)) / count;
                        float u = (t - start) * 2.5f;
                        if (u < 0 || u >= 1) continue;
                        var vent = pos + Radial(i * 2.4f + seed) * (size * (.38f + .5f * Hash01(seed + 12, i)));
                        float r = size * (.32f + .22f * Hash01(seed + 54, i));
                        BurstCloud(fx, vent, r, u, seed + 41 + i, Fire, false, 4);
                        fx.Glow(vent, r * 1.72f, Opacity(Gold, 1 - u));
                        frame.Lights.Add(vent, Fire, 4 * r, 1.45f * (1 - u));
                    }
                }
            }
            else if (detail > .03f)
            {
                fx.Puff(pos + Vector3.up * (size * t), size * (.62f + t), Opacity(water ? Spindrift : Soot, .64f * (1 - t)), seed, t);
            }
            if (strategic)
            {
                DrawMushroom(fx, pos, radius, t, seed, warhead);
                if (pulse > 0) frame.Lights.Add(pos + Vector3.up * size, tint, size * 4, pulse);
                return;
            }
            if (pulse <= 0 || submerged) return;
            var core = Color.Lerp(tint, Ivory, .62f);
            fx.Glow(pos, 2.71f * size, Opacity(tint, .8f * pulse));
            fx.Glow(pos, size * 1.13f, Opacity(core, pulse));
            if (close) frame.Lights.Add(pos + Vector3.up * (.47f * size), Color.Lerp(tint, Gold, .29f),
                size * (4.2f + force), pulse * (1.32f + force));
        }

        void DrawBreakup(CameraFrame frame, in Flash flash, float age, float detail)
        {
            Vector3 pos = flash.Pos;
            float ground = world.Map.Height(Xz(pos));
            bool submerged = ground < -.35f && pos.y < -.35f;
            float size = flash.Radius;
            if (flash.Ruin is Ruin hull)
                size *= Mathf.Lerp(.46f, 1, Mathf.Sqrt(hull.IntegrityAtBreak * Mathf.Clamp01(hull.Progress)));
            bool surface = pos.y - Mathf.Max(ground, 0) < size;
            bool water = surface && ground < -.05f;
            bool close = detail > .14f && size > 5 * frame.Canvas.UnitsPerPixel(pos);
            int seed = (flash.Tick * 37 + Mathf.RoundToInt(pos.x * 11 + pos.z * 17)) & 65535;
            var fx = submerged ? frame.Submerged : frame.Flight;
            if (!submerged) pos.y += .23f * size;
            BurstCloud(fx, pos, size, age / 1.5f, seed, Ember, water, close ? 7 : 2, submerged);
            if (submerged) return;
            if (age < .16f) fx.Glow(pos, 1.35f * size, Opacity(water ? Spindrift : Gold, 1 - age / .16f));
            if (!close) return;
            // Toss torn plates in short arcs. Each kicks up dust or spray where it lands.
            for (int i = 0; i < 10; i++)
            {
                float flight = .38f + .54f * Hash01(seed, i);
                float t = Mathf.Clamp01(age / flight);
                Vector3 dir = Radial(seed + i * 2.4f);
                Vector3 p = pos + dir * (size * (.74f + Hash01(seed + 17, i)) * t);
                float floor = surface ? world.Map.Height(Xz(p)) : pos.y - size;
                if (age < flight)
                {
                    p.y = Mathf.Lerp(pos.y, surface ? Mathf.Max(0, floor) : floor, t) + 10 * t * (1 - t) * flight * flight;
                    float width = size * (.043f + .055f * Hash01(seed + 31, i));
                    Vector3 edge = Radial(i + age * 17) * width;
                    Vector3 top = Vector3.up * (width * Mathf.Cos(i + age * 19));
                    frame.Effects.Triangle(p - edge, p + edge, p + top, Char, Smoke, Color.Lerp(Ember, Char, 3 * t));
                    fx.Streak(p - dir * (.32f * size), p, 0, width * .5f, Opacity(Ember, 0), Opacity(Gold, 1 - t));
                }
                else if (surface && age < flight + .56f)
                {
                    float dust = (age - flight) / .56f;
                    p.y = Mathf.Max(0, floor) + size * (.07f + .19f * dust);
                    fx.Puff(p, size * (.11f + .32f * dust), Opacity(floor < 0 ? Spindrift : GroundDust,
                        .53f * (1 - dust)), seed + i, dust);
                }
            }
        }

        static void BurstCloud(FlightMesh fx, Vector3 origin, float size, float t, int seed, Color tint, bool water, int count, bool submerged = false)
        {
            float expansion = Mathf.Sqrt(t);
            for (int i = 0; i < count; i++)
            {
                var dir = Radial(i * 2.4f + Hash01(seed, i));
                float lift = .55f + 1.27f * Hash01(seed + 12, i);
                float speed = .47f + .9f * Hash01(seed + 19, i);
                bool spray = submerged || water && (i & 1) == 0;
                float heat = 1 - Mathf.SmoothStep(0, 1, t * (2.6f + 2 * Hash01(seed + 21, i)));
                Vector3 point = origin + dir * (size * expansion * speed);
                point.y += size * lift * (spray ? 4 * t * (1 - t) : .77f * t + .38f * expansion);
                point.x += size * .36f * t;
                float spread = size * (.26f + (.55f + .22f * lift) * expansion);
                var ash = spray ? Spindrift : Color.Lerp(Char, Soot, .5f * t + .3f * Hash01(seed, i));
                var rim = spray ? Spindrift : tint;
                fx.Puff(point, spread, Opacity(Color.Lerp(ash, rim, heat), .74f * (1 - t)), seed + i, t);
                if (heat <= 0 || spray) continue;
                fx.Flame(origin + (point - origin) * .25f, point + (dir * speed + Vector3.up * lift) * (size * .73f),
                    spread, Opacity(rim, .72f * heat), seed + i + 32, 1 - heat);
                fx.Glow(point, spread * .8f, Opacity(rim, .43f * heat));
            }
        }

        static void BurstFragments(CameraFrame frame, Vector3 origin, float size, float t, int seed, Color tint, int count)
        {
            var fx = frame.Flight;
            var hot = Color.Lerp(tint, Ivory, .71f);
            for (int i = 0; i < count; i++)
            {
                float u = t * (1.31f + 2 * Hash01(seed + 61, i));
                if (u >= 1) continue;
                Vector3 slope = Radial(i * 2.4f + Hash01(seed + 21, i)) * (.95f + 1.62f * Hash01(seed + 43, i));
                float lift = 1.5f + Hash01(seed + 3, i) * 5;
                Vector3 p = origin + (slope + Vector3.up * (lift * (1 - u))) * (u * size);
                Vector3 tail = p - (slope + Vector3.up * (lift * (1 - 2 * u))) * (Mathf.Min(u, .093f) * size);
                float width = size * (.016f + .024f * Hash01(seed + 3, i));
                fx.Streak(tail, p, width * .4f, width, Opacity(tint, 0), Opacity(hot, 1 - u));
                if ((i & 3) != 0) continue;
                float spin = i + 17 * u;
                Vector3 edge = Radial(spin) * (width * (2 - u));
                Vector3 ridge = Vector3.up * (Mathf.Cos(spin * 1.3f) * width * 1.65f);
                var plate = Opacity(Color.Lerp(tint, Char, u * 3), 1 - u * u);
                frame.Effects.Triangle(p - edge, p + edge, p + ridge, plate, plate, Opacity(Soot, 1 - u));
                fx.Glow(p, width * 5, Opacity(tint, 1 - u));
                for (int j = 1; j <= 3; j++)
                {
                    float past = u - j * .063f;
                    if (past <= 0) break;
                    Vector3 drift = origin + (slope + Vector3.up * (lift * (1 - past))) * (past * size);
                    fx.Puff(drift, size * (.084f + .052f * j), Opacity(Char, (.74f - .16f * j) * (1 - u)),
                        seed + i + j, u);
                }
            }
        }

        static void DrawMushroom(FlightMesh fx, Vector3 pos, float radius, float t, int seed, ProjectileLook warhead)
        {
            float spread = Mathf.Sqrt(t);
            var look = warhead.Impact;
            var crown = pos + Vector3.up * (radius * (.19f + spread * look.Rise));
            var heat = Color.Lerp(Gold, warhead.Tint, .46f);
            int count = look.Lobes;
            for (int i = 0; i < 8; i++)
            {
                float k = i / 8f;
                Vector3 p = Vector3.Lerp(pos, crown, k) + Radial(seed + i * 2.4f) * (radius * .052f);
                float width = radius * (.14f + spread * (.19f - .11f * Mathf.Sin(k * Mathf.PI)));
                fx.Puff(p, width, Opacity(Color.Lerp(heat, Char, t * 1.63f), 1 - t * t), seed + i, t);
            }
            // The submarine warhead rolls out low and wide. The experimental silo
            // raises a taller stem with a second shelf below the cap.
            float reach = warhead.Form == ProjectileForm.Booster ? .55f : .38f;
            for (int i = 0; i < count; i++)
            {
                Vector3 side = Radial(i * (2 * Mathf.PI / count) + look.Spin * t * .63f);
                Vector3 p = crown + side * (radius * spread * (reach + .1f * Hash01(seed, i)));
                float roll = Mathf.Sin(5 * t + i * .67f);
                p.y += radius * spread * .079f * roll;
                float width = radius * (.16f + spread * (.25f + .053f * roll));
                Color tint = Color.Lerp(heat, Char, t * (1 + .5f * Hash01(seed + 2, i)));
                fx.Puff(p, width, Opacity(tint, 1 - t * t), seed + i + 8, t);
                if (warhead.Form == ProjectileForm.Strategic && warhead.Trail == TrailStyle.SplitJet && i % 2 == 0)
                    fx.Puff(Vector3.Lerp(pos, p, .63f), width * .62f, Opacity(Soot, 1 - t), seed + 27 + i, t);
            }
            fx.Puff(crown, radius * (.31f + .28f * spread), Opacity(Color.Lerp(heat, Soot, t * 1.4f), 1 - t), seed + 51, t);
            fx.Glow(crown, radius * .74f, Opacity(heat, 1 - 2.6f * t));
        }

        const float SmokeLife = 1.15f;

        void DrawDescent(CameraFrame frame, Ruin ruin, float age, int viewer, bool friendly)
        {
            float size = ruin.Radius;
            var fx = frame.Flight;
            float spacing = Mathf.Clamp(.58f * size / (ruin.Velocity.magnitude + 10), .019f, .066f);
            int first = Mathf.Max(0, Mathf.CeilToInt((age - SmokeLife) / spacing));
            int last = Mathf.FloorToInt(Mathf.Min(age, ruin.Drop) / spacing);
            for (int i = first; i <= last; i++)
            {
                float born = i * spacing;
                var p = ruin.Center(born);
                if (!friendly && !world.Lit(viewer, Xz(p))) continue;
                float t = (age - born) / SmokeLife;
                Vector3 curl = Radial(i * 2.4f + ruin.Id);
                float scale = size * (.81f + .39f * Hash01(ruin.Id, i));
                p += (curl * .38f + new Vector3(.53f, 1.16f, -.21f)) * (t * scale);
                fx.Puff(p, scale * (.47f + .96f * t), Opacity(Color.Lerp(Char, Smoke, t), .81f * (1 - t)),
                    ruin.Id + i, t);
                if (i % 5 != 0 || t > .51f) continue;
                Vector3 shard = p + (curl * 2.6f + Vector3.down * (t * 7.5f)) * (t * size);
                Vector3 trail = (curl * 2.6f + Vector3.down * (t * 15)) * (.036f * size);
                fx.Streak(shard - trail, shard, .004f * size, .018f * size, Opacity(Cinder, 0), Opacity(Ember, 1 - 2 * t));
            }
            if (age >= ruin.Drop) return;
            var point = ruin.Center(age);
            Vector3 flow = (ruin.Center(Mathf.Max(0, age - .07f)) - point).normalized;
            float flicker = 1 + .17f * Mathf.Sin(age * 39 + ruin.Id);
            fx.Flame(point, point + (flow * 1.55f + Vector3.up * .46f) * (size * flicker),
                size * .49f, Opacity(Fire, .8f), ruin.Id, age / ruin.Drop);
        }

        static void DrawFlooding(FlightMesh fx, Ruin ruin, Vector3 center, float age, float detail)
        {
            float elapsed = age - ruin.Drop;
            float radius = ruin.Radius;
            float sinking = ruin.SinkFraction(age);
            float strength = detail * Mathf.Clamp01(elapsed * 3) * Mathf.Clamp01((ruin.Settle - age) * 1.4f);
            if (strength < .01f) return;
            Vector3 axis = Quaternion.Euler(0, ruin.Facing, 0) * Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, axis);
            float immersed = Mathf.Clamp01(-center.y / radius);
            float length = radius * (ruin.Def.Layer == Layer.Air ? .63f : 1.14f);
            float churn = strength * (1 - .68f * immersed);
            for (int i = 0; i < 14; i++)
            {
                float cycle = elapsed * .96f + i * .38197f;
                float t = Mathf.Repeat(cycle, 1);
                float aft = Hash01(ruin.Id + (int)cycle, i) * 2 - 1;
                float bank = (i & 1) == 0 ? -1 : 1;
                Vector3 origin = ruin.Center(Mathf.Max(ruin.Drop, age - t / .96f));
                float spread = .37f * (1 - Mathf.Clamp01(-origin.y / radius)) + .15f + .61f * t;
                origin.y = .085f;
                Vector3 p = origin + axis * (aft * length) + side * (bank * spread * radius);
                float froth = churn * Mathf.Sin(Mathf.PI * t);
                float width = (.17f + t * .35f) * radius;
                Vector3 wake = axis * (.47f * radius);
                fx.Wake(p - wake, p + wake, width, width * .74f, Opacity(Spindrift, froth * .76f), Opacity(Spindrift, 0));
                p.y += (.04f + .14f * sinking) * radius * Mathf.Sin(t * Mathf.PI);
                fx.Puff(p, width * .66f, Opacity(Spindrift, .52f * froth), ruin.Id + i, t);
            }
        }

        void DrawDust(FlightMesh fx, Ruin ruin, Vector3 center, float age, float detail)
        {
            float radius = ruin.Radius;
            bool walker = ruin.Def.Role is Role.Commander or Role.Walker;
            float contact = walker ? ruin.Settle * .74f : ruin.Drop;
            float t = (age - contact) / (walker ? 1.22f : .93f);
            if (t < 0 || t >= 1 || ruin.Def.Building) return;
            if (walker)
            {
                if (ruin.Def.Role == Role.Commander) radius *= 1.28f;
                float sign = ruin.Def.Faction is 1 or 2 ? 1 : -1;
                center += Quaternion.Euler(0, ruin.Facing, 0) * Vector3.forward * (sign * radius * 1.25f);
            }
            else if (Xz(ruin.Land - ruin.Impact).sqrMagnitude < .09f) return;
            int count = walker ? 13 : 8;
            float spread = Mathf.Sqrt(t);
            for (int i = 0; i < count; i++)
            {
                Vector3 origin = walker ? center : Vector3.Lerp(ruin.Impact, center, Hash01(ruin.Id, i));
                float reach = (.83f + .54f * Hash01(ruin.Id + 7, i)) * spread;
                var p = origin + Radial(2.4f * i + ruin.Id) * (radius * reach);
                var point = Surface(Xz(p), radius * (.08f + .29f * t));
                fx.Puff(point, radius * (.23f + .52f * spread), Opacity(Soot, detail * .55f * (1 - t)), ruin.Id + i, t);
            }
        }

        void DrawSmolder(CameraFrame frame, Unit wreck, Vector3 center, float age, float detail)
        {
            var ruin = wreck.Ruin;
            var fx = frame.Flight;
            DrawDust(fx, ruin, center, age, detail);
            float elapsed = age - ruin.Drop;
            if (elapsed < .26f) return;
            float left = Mathf.Clamp01(wreck.HP / Mathf.Max(1, wreck.MaxHP));
            float size = ruin.Radius * Mathf.Sqrt(left);
            float strength = detail * Mathf.Clamp01((elapsed - .26f) * 2) * Mathf.Clamp01(1 - elapsed / (5 + size));
            if (strength < .01f) return;
            Vector3 fall = Vector3.zero;
            if (ruin.Def.Role is Role.Commander or Role.Walker)
            {
                float sign = ruin.Def.Faction is 1 or 2 ? 1 : -1;
                fall = Quaternion.Euler(0, ruin.Facing, 0) * Vector3.forward * (sign * size * 1.5f);
            }
            Vector3 Mount(Vector3 at, float time)
            {
                float tip = Mathf.Clamp01(time / (ruin.Settle * .74f));
                return at + fall * (tip * tip);
            }
            int vents = size > 3 ? 3 : 1;
            for (int i = 0; i < vents; i++)
            {
                Vector3 offset = (Radial(i * 2.4f + ruin.Id) * .48f + Vector3.up * .33f) * size;
                Vector3 p = Mount(center, age) + offset;
                float flicker = .7f + .2f * Mathf.Sin(ruin.Id + i + age * 12) + .1f * Mathf.Sin(age * 29 + i);
                fx.Glow(p, size * .68f, Opacity(Cinder, strength * flicker));
                fx.Flame(p, p + Vector3.up * (size * flicker), size * .38f, Opacity(Fire, strength * flicker),
                    ruin.Id + i, .5f + .5f * Mathf.Sin(age * 5 + i));
                for (int j = 0; j < 4; j++)
                {
                    float birth = (j + i * .28f) * .39f;
                    float lag = elapsed - birth;
                    if (lag < 0) continue;
                    float cycle = lag / 1.56f;
                    float t = Mathf.Repeat(cycle, 1);
                    float emitted = Mathf.Max(ruin.Drop, age - t * 1.56f);
                    Vector3 origin = emitted >= ruin.Settle ? p : Mount(ruin.Center(emitted), emitted) + offset;
                    var drift = new Vector3(t * (.4f + .7f * t), t * (1 + .6f * i), t * -.21f);
                    if (size > 1.4f)
                    {
                        Vector3 spark = origin + (drift + Radial(ruin.Id + j * 2.4f + i) * (t * .68f)) * size;
                        fx.Streak(spark - Vector3.up * (.083f * size), spark, .007f * size, .015f * size,
                            Opacity(Cinder, 0), Opacity(Gold, strength * Mathf.Sin(t * Mathf.PI)));
                    }
                    fx.Puff(origin + drift * size, size * (.21f + .63f * t), Opacity(Char, strength * Mathf.Sin(t * Mathf.PI) * .75f),
                        ruin.Id + i * 5 + j + Mathf.Floor(cycle), t);
                }
            }
        }

        static void DrawSalvage(CameraFrame frame, Vector3 start, Vector3 end, Unit wreck, float clock, float detail)
        {
            if (detail < .28f) return;
            float size = wreck.Ruin.Radius * Mathf.Sqrt(Mathf.Clamp01(wreck.HP / Mathf.Max(1, wreck.MaxHP)));
            for (int i = 0; i < 6; i++)
            {
                float t = Mathf.Repeat(clock * 1.17f + i / 6f, 1);
                var p = end + Radial(wreck.Id + i * 2.4f) * (.64f * size);
                float u = t * t;
                Vector3 fragment = Vector3.Lerp(p, start, u) + Vector3.up * (size * t * (1 - t));
                Vector3 tail = Vector3.Lerp(fragment, p, .24f);
                frame.Flight.Streak(tail, fragment, .012f, .044f, Opacity(Gold, 0), Opacity(Gold, detail));
                frame.Flight.Glow(fragment, .18f + size * .046f, Opacity(Gold, Mathf.Sin(t * Mathf.PI) * detail));
            }
        }
    }
}
