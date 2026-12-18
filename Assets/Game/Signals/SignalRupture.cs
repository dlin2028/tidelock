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
                pos.y = Mathf.Max(0, pos.y) + .13f;
                if (ruin.Def.Layer == Layer.Air) pos.y += size * (ruin.Sinks ? .09f : .34f);
                else pos += DamageOutlet(ruin.Def, ruin.Id, ruin.Facing) * ruin.Radius
                    * (ruin.Def.Role == Role.Commander ? 1.28f : 1);
            }

            float burst = strategic ? 1.98f : .92f + force * .94f;
            float duration = linger > 0 ? linger : burst;
            if (age >= duration) return;
            float front = age / burst;
            float t = age / duration;
            float ground = world.Map.Height(Xz(pos));
            bool surface = pos.y - Mathf.Max(0, ground) < size * .75f + 1.2f;
            bool water = surface && ground < -.05f;
            bool submerged = water && !strategic && (ruin?.Impact.y ?? flash.Pos.y) < -.35f;
            var fx = frame.Flight;
            if (surface && !submerged && front < .8f && (close || strategic) &&
                (size > 1.35f || shock || water || strategic))
            {
                float reach = radius * (ruin != null ? 1.38f : .98f);
                DisplacedSurface(fx, pos, reach, front / .8f, seed, strategic || shock ? 17 : 9);
            }

            if (strategic)
            {
                var warhead = Projectile(flash.Emitter, flash.Gun, flash.Slot);
                // The ground burst and spray subside long before the column disperses.
                if (close && front < 1)
                    BurstCloud(fx, pos, size, front, seed + 61, Fire, water, 8, false, burst);
                DrawMushroom(frame, pos, radius, age, t, seed, warhead, water, close);
                return;
            }
            float pulse = 1 - Mathf.SmoothStep(0, 1, age / (.105f + .079f * force));
            Vector3 carry = ruin == null ? Vector3.zero :
                Vector3.ClampMagnitude(new Vector3(ruin.Velocity.x, 0, ruin.Velocity.y) * .22f, size * 1.29f);
            if (submerged)
            {
                // Only the bubbles that reach the waterline disturb the surface.
                if (close && ruin != null)
                    BurstCloud(frame.Submerged, ruin.Impact, size, t, seed, Spindrift, true, 6, true, duration, carry);
                return;
            }
            // A destructive area effect arrives as a second event at the same
            // site. The hull already supplied the ignition and metal fragments.
            if (shock && flash.Emitter != null)
            {
                if (close && pulse > 0)
                    frame.Lights.Add(pos + Vector3.up * (.22f * size), Ember, size * 3.3f, pulse * 1.12f);
                if (!water && close)
                    for (int i = 0; i < 4; i++)
                    {
                        float u = Mathf.Clamp01(t * (1 + .46f * Hash01(seed, i)));
                        Vector3 p = pos + SmokeWind * age + size * (Radial(seed + 2.4f * i) * Mathf.Sqrt(u)
                            + Vector3.up * u * (1.3f + Hash01(seed + 7, i)));
                        fx.Puff(p, size * (.33f + .92f * u),
                            Opacity(Color.Lerp(Soot, GroundDust, u), .38f * (1 - u)), seed + i, u);
                    }
                return;
            }
            if (close)
            {
                BurstCloud(fx, pos, size, t, seed, Ember, water, 5 + (int)(7 * force), false, duration, carry);
                if (front < 1)
                {
                    // Fractured ceramic, oxidized alloy and structural steel leave
                    // distinct chips even after their initially hot edges cool.
                    Color material = ruin?.Def.Faction switch
                    {
                        2 => new Color(.57f, .56f, .52f),
                        3 => new Color(.37f, .206f, .12f),
                        _ => new Color(.26f, .262f, .254f)
                    };
                    BurstFragments(frame, pos, size, age, seed, material, 5 + (int)(force * 13), carry, burst,
                        surface ? Mathf.Max(ground, 0) : pos.y);
                }
                if (ruin != null && !water && force > .28f && front < 1)
                {
                    int count = 1 + (int)(force * 2);
                    for (int i = 0; i < count; i++)
                    {
                        float start = .11f + .39f * (i + Hash01(seed, i)) / count;
                        float u = (front - start) * 2.1f;
                        if (u < 0 || u >= 1) continue;
                        var vent = pos + carry * (start * burst) +
                            Radial(i * 2.4f + seed) * ((.19f + .32f * Hash01(seed + 12, i)) * size);
                        float r = size * (.32f + .22f * Hash01(seed + 54, i));
                        BurstCloud(fx, vent, r, u, seed + 41 + i, Fire, false, 3, false, burst / 2.1f);
                        frame.Lights.Add(vent, Fire, 2.6f * r, .79f * (1 - u * 5));
                    }
                }
            }
            else if (detail > .03f)
            {
                fx.Puff(pos + Vector3.up * (size * t) + SmokeWind * age, size * (.54f + t),
                    Opacity(water ? Spindrift : Soot, .58f * (1 - t)), seed, t);
            }
            if (pulse <= 0) return;
            var core = Color.Lerp(Ember, Ivory, .76f);
            fx.Glow(pos, 1.87f * size, Opacity(core, pulse));
            if (close) frame.Lights.Add(pos + Vector3.up * (.34f * size), Color.Lerp(Ember, Gold, .33f),
                size * (3.4f + force), pulse * (1.23f + force));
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

        void DisplacedSurface(FlightMesh fx, Vector3 origin, float reach, float t, int seed, int count,
            float density = 1, Vector3 skid = default)
        {
            // Local patches outrun one another, then lose speed and settle.
            // Sample under each patch so a shoreline can shed both sand and spray.
            for (int i = 0; i < count; i++)
            {
                float u = (t - .087f * Hash01(seed + 12, i)) * (1.12f + .43f * Hash01(seed + 18, i));
                if (u <= 0 || u >= 1) continue;
                float distance = reach * (.34f + .67f * Hash01(seed + 7, i)) * u * (2 - u);
                Vector3 p = origin + skid * Hash01(seed + 22, i) + Radial(seed + i * 2.4f + Hash01(seed, i)) * distance;
                float ground = world.Map.Height(Xz(p));
                bool water = ground < -.05f;
                float w = reach * (.091f + .187f * u + .064f * Hash01(seed + 9, i));
                float strength = Mathf.Min(1, u * 8) * (1 - u);
                p.y = Mathf.Max(ground, 0) + .059f + w * (water ? 1.62f * u * (1 - u) : .32f);
                fx.Puff(p, w, Opacity(water ? Spindrift : GroundDust, strength * density * .59f), seed + i, u);
            }
        }

        static void BurstCloud(FlightMesh fx, Vector3 origin, float size, float t, int seed, Color tint,
            bool water, int count, bool submerged = false, float duration = 1, Vector3 carry = default)
        {
            for (int i = 0; i < count; i++)
            {
                float u = t * (1 + .42f * Hash01(seed + 17, i));
                if (u >= 1) continue;
                float expansion = Mathf.Sqrt(u);
                Vector3 dir = Radial(i * 2.4f + seed + Hash01(seed, i));
                float lift = .67f + 1.27f * Hash01(seed + 12, i);
                float speed = .29f + .76f * Hash01(seed + 19, i);
                bool spray = submerged || water && (i % 4 != 3);
                Vector3 point = origin + dir * (size * speed * u * (2 - u)) + carry * (u / (.31f + u));
                if (submerged)
                    point.y = Mathf.Min(-.08f, origin.y + size * lift * 2.2f * u);
                else if (spray)
                    point.y = Mathf.Lerp(origin.y, .06f, u) + size * lift * 3.7f * u * (1 - u);
                else
                    point += SmokeWind * (duration * t) + Vector3.up * (size * lift * (.23f * expansion + u));

                float spread = size * (.156f + (.49f + .21f * lift) * expansion);
                var ash = spray ? Spindrift : Color.Lerp(Char, Soot, .61f * u + .33f * Hash01(seed, i));
                // Ignition is measured in seconds, independent of the smoke lifetime.
                float heat = spray ? 0 : 1 - Mathf.SmoothStep(0, 1, t * duration / (.13f + .151f * Hash01(seed + 21, i)));
                fx.Puff(point, spread * (spray ? .59f : 1), Opacity(Color.Lerp(ash, tint, .74f * heat),
                    (spray ? .49f : .68f) * (1 - u * u)), seed + i, u);
                if (heat <= 0 || i % 3 != 0) continue;
                Vector3 flame = (dir * speed * .37f + Vector3.up * lift * .53f) * size;
                fx.Flame(point - flame * .15f, point + flame, size * .394f,
                    Opacity(tint, .64f * heat), seed + i + 32, 1 - heat);
            }
        }

        static void BurstFragments(CameraFrame frame, Vector3 origin, float size, float age, int seed, Color tint,
            int count, Vector3 carry, float duration, float floor)
        {
            float scale = Mathf.Sqrt(size);
            float heading = 6.283f * Hash01(seed, 51);
            for (int i = 0; i < count; i++)
            {
                // Clusters leave through the same breach, inherit the chassis
                // velocity, then slow horizontally while falling under gravity.
                float flight = Mathf.Min(duration, .16f + scale * (.29f + .48f * Hash01(seed + 61, i)));
                float u = age / flight;
                if (u >= 1) continue;
                float speed = scale * (1.5f + 4.41f * Hash01(seed + 43, i));
                Vector3 velocity = carry + Radial(heading + 2.4f * (i / 3) + .98f * Hash01(seed + 21, i)) * speed;
                float drag = 1 + .94f * age;
                Vector3 p = origin + velocity * (age / drag);
                float lift = 10 * flight + (floor - origin.y) / flight;
                p.y += age * (lift - 10 * age);
                float width = size * (.009f + .021f * Hash01(seed + 3, i));
                float spin = i + age * (11 + Hash01(seed, i) * 14);
                Vector3 edge = Radial(spin) * (width * 1.52f);
                Vector3 face = Vector3.up * (width * Mathf.Cos(spin * 1.3f))
                    + Vector3.Cross(edge, Vector3.up) * (.52f * Mathf.Sin(spin * 1.3f));
                float fade = 1 - u * u;
                float heat = Mathf.Clamp01(1 - age * 4.1f) * Hash01(seed + 5, i);
                Color plate = Color.Lerp(Char, tint, .35f + .55f * Hash01(seed, i));
                Color rim = Opacity(Color.Lerp(plate, Fire, heat), fade);
                plate.a = fade;
                frame.Effects.Quad(p - edge - face, p + edge - face * .41f, p + edge * .55f + face, p - edge * .73f + face * .56f,
                    plate, plate, rim, rim);
                if (heat > .24f)
                {
                    Vector3 tail = p - (velocity / (drag * drag) + Vector3.up * (lift - 20 * age)) * Mathf.Min(.026f, age);
                    frame.Flight.Streak(tail, p, .13f * width, .58f * width, Opacity(Ember, 0), Opacity(Gold, heat));
                }
            }
        }

        static void DrawMushroom(CameraFrame frame, Vector3 pos, float radius, float age, float t,
            int seed, in ProjectileLook warhead, bool water, bool close)
        {
            var fx = frame.Flight;
            var look = warhead.Impact;
            bool low = warhead.Form.Shape == FlightShape.SubLaunch;
            bool high = warhead.Form.Shape == FlightShape.Experimental;
            float spread = Mathf.Sqrt(t);
            float expansion = Mathf.Sqrt(Mathf.Clamp01(age / .48f));
            float fade = 1 - t * t;
            float heading = Hash01(seed, 53) * (2 * Mathf.PI);
            Vector3 crown = pos + Vector3.up * (radius * (.04f + .11f * expansion + spread * look.Rise))
                + SmokeWind * age;
            var heat = Color.Lerp(Fire, warhead.Tint, .43f);
            var steam = Color.Lerp(Spindrift, Ivory, .55f);

            // Dust or steam follows the rising core. The base detaches first.
            int levels = close ? 8 : 5;
            float column = Mathf.SmoothStep(0, 1, age / .46f);
            for (int i = 0; i < levels; i++)
            {
                float k = (i + .55f) / levels;
                float height = k + (1 - k) * t * t * .49f;
                Vector3 p = Vector3.Lerp(pos, crown, height) + Radial(heading + i * 2.4f + 3 * t) * (radius * .058f * expansion);
                float width = radius * (.12f * expansion + spread * (.21f - .13f * Mathf.Sin(k * Mathf.PI)));
                var ash = water ? Color.Lerp(steam, Smoke, k * .74f) : Color.Lerp(Soot, Char, k);
                var tint = Color.Lerp(heat, ash, Mathf.SmoothStep(0, 1, age / (.42f + .45f * k)));
                fx.Puff(p, width, Opacity(tint, .82f * column * fade * (1 - (1 - k) * t)), seed + i, t);
            }
            // The inner updraft folds over at the rim. Billows roll outward,
            // cool on top and descend at different rates along the outer edge.
            float reach = radius * (.094f * expansion + spread * (low ? .46f : .31f));
            float scale = radius * (.13f * expansion + .25f * spread);
            int count = close ? look.Lobes : Mathf.Min(look.Lobes, 7);
            for (int i = 0; i < count; i++)
            {
                float variation = Hash01(seed + 17, i);
                Vector3 side = Radial(heading + i * 2.4f + look.Spin * t * .42f);
                float roll = 7 * spread + 4.7f * Hash01(seed, i);
                Vector3 p = crown + side * (reach * (.73f + .39f * variation + .18f * Mathf.Sin(roll)))
                    + Vector3.up * (scale * .37f * Mathf.Cos(roll));
                float width = scale * (.92f + .26f * variation);
                var ash = Color.Lerp(Smoke, water ? steam : Vapor, .26f + .57f * Hash01(seed + 2, i));
                float cool = Mathf.SmoothStep(0, 1, age / (.64f + .93f * variation));
                fx.Puff(p, width, Opacity(Color.Lerp(heat, ash, cool), .85f * fade), seed + i + 8, t);
                if (high && i % 2 == 0)
                    fx.Puff(Vector3.Lerp(pos, p, .61f), width * .59f, Opacity(Soot, column * (1 - t)), seed + 27 + i, t);
            }
            var center = Color.Lerp(Gold, Soot, Mathf.SmoothStep(0, 1, age / 1.27f));
            fx.Puff(crown, scale * 1.49f, Opacity(center, fade), seed + 51, t);

            // Keep the bright source inside the rising cloud after the initial flash.
            float flash = 1 - Mathf.SmoothStep(0, 1, age / .42f);
            float fire = 1 - Mathf.SmoothStep(0, 1, age / (low ? .71f : .95f));
            if (fire <= 0) return;
            var core = Vector3.Lerp(pos, crown, .81f);
            var light = Color.Lerp(heat, Ivory, .79f * flash);
            frame.Lights.Add(core, light, radius * (1.09f + .73f * flash), 1.87f * flash + .71f * fire);
            fx.Glow(core, Mathf.Max(radius * .86f, 12 * frame.Canvas.UnitsPerPixel(core)), Opacity(light, fire));
            if (close)
                fx.Flame(core - Vector3.up * (.45f * scale), crown + Vector3.up * scale,
                    scale * 1.31f, Opacity(heat, .54f * fire), seed + 52, 1 - fire);
        }

        const float SmokeLife = 1.15f;

        void DrawDescent(CameraFrame frame, Ruin ruin, float age, int viewer, bool friendly)
        {
            float size = ruin.Radius;
            var fx = frame.Flight;
            Vector3 Fuselage(float time)
            {
                var point = ruin.Center(time);
                // FleetRuin raises the banking airframe to keep its wing above the ground.
                float fall = time / ruin.Drop;
                if (!ruin.Sinks) point.y += .86f * size * fall * fall * fall;
                return point;
            }
            var velocity = new Vector3(ruin.Velocity.x, 0, ruin.Velocity.y);
            float spacing = Mathf.Clamp(.58f * size / (ruin.Velocity.magnitude + 10), .019f, .066f);
            int first = Mathf.Max(0, Mathf.CeilToInt((age - SmokeLife) / spacing));
            int last = Mathf.FloorToInt(Mathf.Min(age, ruin.Drop) / spacing);
            for (int i = first; i <= last; i++)
            {
                float born = i * spacing;
                var p = Fuselage(born);
                if (!friendly && !world.Lit(viewer, Xz(p))) continue;
                float dt = age - born;
                float eddy = Hash01(ruin.Id, i);
                float t = dt / (SmokeLife * (.8f + .2f * eddy));
                if (t >= 1) continue;
                Vector3 curl = Radial(i * 2.4f + ruin.Id);
                float scale = size * (.79f + .4f * eddy);
                velocity.y = ruin.VerticalSpeed - 20 * born;
                var drift = velocity * (.42f * dt / (1 + 5 * dt)) + SmokeWind * dt;
                drift += (curl * .48f + Vector3.up * (.35f + .97f * t)) * (t * scale);
                fx.Puff(p + drift, scale * (.32f + .92f * t), Opacity(Color.Lerp(Char, Soot, t), .71f * (1 - t)),
                    ruin.Id + i, t);
                if (i % 8 != 0 || dt > .39f || age >= ruin.Drop) continue;
                var speed = velocity * .62f + curl * (2.1f * size);
                Vector3 shard = p + (speed + Vector3.down * (10 * dt)) * dt;
                Vector3 trail = (speed + Vector3.down * (20 * dt)) * Mathf.Min(.023f, dt);
                fx.Streak(shard - trail, shard, .004f * size, .016f * size,
                    Opacity(Cinder, 0), Opacity(Ember, .71f * (1 - dt / .39f)));
            }
            if (age >= ruin.Drop) return;
            var point = Fuselage(age);
            Vector3 flow = (Fuselage(Mathf.Max(0, age - .07f)) - point).normalized;
            float flicker = 1 + .17f * Mathf.Sin(age * 39 + ruin.Id);
            fx.Flame(point, point + (flow * 1.11f + Vector3.up * .32f) * (size * flicker),
                size * .31f, Opacity(Fire, .67f), ruin.Id, age / ruin.Drop);
        }

        static void DrawFlooding(FlightMesh fx, Ruin ruin, Vector3 center, float age, float detail)
        {
            float delay = Mathf.Min(1.4f, Mathf.Max(0, -ruin.Impact.y * .13f));
            float elapsed = age - ruin.Drop - delay;
            float radius = ruin.Radius;
            float sinking = ruin.SinkFraction(age);
            float strength = detail * Mathf.Clamp01(elapsed * 4) * Mathf.Clamp01((ruin.Settle - age) * 1.4f);
            if (strength < .01f) return;
            Vector3 axis = Quaternion.Euler(0, ruin.Facing, 0) * Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, axis);
            float length = radius * (ruin.Def.Layer == Layer.Air ? .63f : 1.14f);
            float churn = strength / (1 + Mathf.Max(0, -center.y) * .53f / radius);
            // Follow the listing hull. Each foam patch stays at its release site
            // as the ship glides past, then spreads across the surface.
            float trim = (ruin.Id & 2) == 0 ? 1 : -1;
            float list = (ruin.Id & 1) == 0 ? -1 : 1;
            for (int i = 0; i < 12; i++)
            {
                float life = .79f + .47f * Hash01(ruin.Id, i);
                float cycle = elapsed / life + i * .38197f;
                float t = Mathf.Repeat(cycle, 1);
                float birth = elapsed - t * life;
                if (birth < 0) continue;
                int seed = ruin.Id + (int)cycle * 17;
                float along = Hash01(seed, i) * 2 - 1;
                float bank = (i & 1) == 0 ? -1 : 1;
                Vector3 origin = ruin.Center(ruin.Drop + birth);
                float spread = .18f + .26f * Mathf.Clamp01(1 + origin.y / radius) + .48f * t * (2 - t);
                Vector3 p = origin + axis * (along * length) + side * (bank * spread * radius);
                float crest = .6f + .22f * (along * trim - bank * list);
                float froth = churn * Mathf.Min(1, t * 7) * (1 - t) * (.68f + .57f * crest);
                float width = (.14f + t * .29f + .084f * Hash01(seed + 4, i)) * radius;
                p.y = .061f;
                var wake = (axis + side * (bank * .38f)) * width;
                fx.Wake(p - wake, p + wake, width, width * .68f, Opacity(Spindrift, froth), Opacity(Spindrift, .31f * froth));
                p.y += (.11f + .44f * sinking) * radius * crest * t * (1 - t);
                fx.Puff(p, width * .81f, Opacity(Spindrift, .67f * froth), seed + i, t);
            }
        }

        void DrawSmolder(CameraFrame frame, Unit wreck, Vector3 center, float age, float detail)
        {
            var ruin = wreck.Ruin;
            if (ruin.Impact.y < -.35f) return;
            var fx = frame.Flight;
            float elapsed = age - ruin.Drop;
            bool mech = Fleet.Biped(ruin.Def);
            bool building = ruin.Def.Building;
            float radius = ruin.Radius * (ruin.Def.Role == Role.Commander ? 1.28f : 1);
            float sign = ruin.Def.Faction is 1 or 2 ? 1 : -1;
            Vector3 fall = mech ? Quaternion.Euler(0, ruin.Facing, 0) * Vector3.forward * (sign * radius * 1.5f) : Vector3.zero;
            // Match the load hitting the ground in Fleet.DrawFallenStrider,
            // the collapse of a structure or the skid of a moving wreck.
            float contact = mech ? ruin.Settle * .74f : building ? ruin.Settle * .56f : ruin.Drop;
            float dust = (age - contact) / (mech || building ? 1.22f : .93f);
            var skid = center - ruin.Impact;
            if (dust >= 0 && dust < 1 && (mech || building || Xz(skid).sqrMagnitude > .09f))
                DisplacedSurface(fx, ruin.Impact + fall, radius * (building ? 2 : 1.38f), dust,
                    ruin.Id + 71, mech || building ? 11 : 7, detail, skid);
            if (elapsed < .26f) return;
            float left = Mathf.Clamp01(wreck.HP / Mathf.Max(1, wreck.MaxHP));
            float size = radius * Mathf.Sqrt(left);
            float strength = detail * Mathf.Clamp01((elapsed - .26f) * 2) * Mathf.Clamp01(1 - elapsed / (5 + ruin.Radius));
            if (strength < .01f) return;
            Vector3 Mount(Vector3 at, float time)
            {
                if (!mech) return at;
                float tip = Mathf.Clamp01(time / contact);
                return at + fall * (tip * tip) + Vector3.up * (size * (1 - tip * tip));
            }
            var outlet = DamageOutlet(ruin.Def, ruin.Id, ruin.Facing);
            outlet.y = mech ? .41f : building ? .3f : ruin.Def.Layer == Layer.Air ? .33f : outlet.y * .9f;
            int vents = size > 3 ? 3 : 1;
            for (int i = 0; i < vents; i++)
            {
                int seed = ruin.Id + i * 53;
                Vector3 offset = (i == 0 ? outlet : Radial(i * 2.4f + ruin.Id) * .43f + Vector3.up * outlet.y) * size;
                Vector3 p = Mount(center, age) + offset;
                float heat = strength * Mathf.Clamp01(1 - elapsed / (1.36f + .38f * size + .61f * Hash01(seed, i)));
                if (heat > .02f)
                {
                    float flicker = .7f + .2f * Mathf.Sin(seed + age * 17) + .1f * Mathf.Sin(age * 33 + i);
                    Vector3 tip = p + (SmokeWind * .13f + Vector3.up * (.8f * flicker)) * size;
                    fx.Flame(p, tip, size * .22f, Opacity(Fire, heat * flicker), seed, Mathf.Repeat(age * 2 + i * .33f, 1));
                    if (i == 0) frame.Lights.Add(p, Ember, size * 1.43f, heat * flicker * .59f);
                }
                for (int j = 0; j < 4; j++)
                {
                    float life = 1.29f + .52f * Hash01(seed + 27, j);
                    float lag = elapsed - (j + i * .28f) * .31f;
                    if (lag < 0) continue;
                    float cycle = lag / life;
                    float t = Mathf.Repeat(cycle, 1);
                    float emitted = age - t * life;
                    Vector3 origin = emitted >= ruin.Settle ? p : Mount(ruin.Center(emitted), emitted) + offset;
                    int stamp = seed + j + (int)cycle * 11;
                    var drift = SmokeWind * (t * life) + Radial(stamp * 2.4f) * (.37f * t * size);
                    drift.y = size * t * (.95f + .76f * t + .47f * Hash01(stamp, j));
                    Color tint = Color.Lerp(Char, Soot, t * t);
                    fx.Puff(origin + drift, size * (.22f + .67f * t),
                        Opacity(tint, strength * Mathf.Min(1, 7 * t) * (1 - t) * .92f), stamp, t);
                }
            }
        }

        static void DrawSalvage(CameraFrame frame, Vector3 start, Vector3 end, Unit wreck, float clock, float detail)
        {
            if (detail < .28f) return;
            float size = wreck.Ruin.Radius * Mathf.Sqrt(Mathf.Clamp01(wreck.HP / Mathf.Max(1, wreck.MaxHP)));
            int count = size > 2 ? 3 : 2;
            for (int i = 0; i < count; i++)
            {
                float t = Mathf.Repeat(clock * 1.17f + (float)i / count, 1);
                var p = end + Radial(wreck.Id + i * 2.4f) * (.33f * size);
                float u = t * t;
                Vector3 fragment = Vector3.Lerp(p, start, u) + Vector3.up * (.39f * size * t * (1 - t));
                Vector3 tail = fragment + Vector3.ClampMagnitude((p - start) * (.046f * t), .27f);
                frame.Flight.Streak(tail, fragment, .014f, .043f, Opacity(Vapor, 0),
                    Opacity(Ivory, Mathf.Sin(t * Mathf.PI) * detail * .76f));
            }
        }
    }
}
