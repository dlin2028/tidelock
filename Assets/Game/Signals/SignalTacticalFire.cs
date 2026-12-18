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
                Size = SizeFor(hit, width, hit.Flight?.Damage ?? hit.Gun?.Damage ?? 0);
                Tint = Opacity(tint, Mathf.Lerp(.55f, .88f, Size / 4));

                bool explosive = !air && kind is (ShotKind.Shell or ShotKind.Rocket or ShotKind.Bomb
                    or ShotKind.Torpedo or ShotKind.Tactical);
                Pressure = explosive ? Mathf.InverseLerp(HeavySize, 4.8f, Size) : 0;
                Duration = kind switch
                {
                    ShotKind.AntiNuke => .96f,
                    ShotKind.Bolt when look.Cue == PayloadCue.Overcharge => .5f,
                    ShotKind.Tractor => .42f,
                    ShotKind.Disruptor => .28f + .13f * Size,
                    _ when explosive => .32f + .19f * Size + .3f * Pressure,
                    _ => .19f + .14f * Size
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

        void DrawImpact(CameraFrame frame, Camera camera, Vector3 pos, in Flash hit, in Impact impact,
            float age, float detail, bool heavy)
        {
            var look = impact.Look;
            var cue = look.Cue;
            var kind = hit.Gun?.Kind ?? ShotKind.Bolt;
            // The designator already keeps its marker on the moving target.
            if (kind == ShotKind.Beam && hit.Gun.Debuff == Debuff.Expose) return;
            var fx = frame.Flight;
            bool breach = cue is PayloadCue.CopperRain or PayloadCue.MeridianDriver or PayloadCue.FoundrySiege
                or PayloadCue.Caldera or PayloadCue.Furnace or PayloadCue.EstuarySalvo or PayloadCue.Scoriac;
            // Scale heavy impacts between the physical round and its real splash.
            // Cap the contribution of a wide area, especially on repeated salvos.
            float size = breach ? Mathf.Clamp(.74f * Mathf.Sqrt(impact.Size * hit.Radius), impact.Size, 1.84f * impact.Size)
                : impact.Size * .8f;
            float t = age / impact.Duration;
            float pixel = 2 * camera.orthographicSize / Mathf.Max(1, camera.pixelHeight);
            bool close = detail > .24f && (heavy || fx.Count < 2048) && size > 4 * pixel;
            int count = close ? look.Lobes : 2;
            float burst = age / Mathf.Min(impact.Duration, .33f + .12f * size);
            if (kind == ShotKind.Tractor)
            {
                if (burst < 1) DrawRelease(fx, pos, size, burst, look, impact.Tint, count);
                return;
            }
            int seed = (hit.Tick * 31 + hit.Slot * 71 + (hit.Flight?.Source ?? hit.Source) * 43
                + (hit.Flight?.Barrel ?? hit.Barrel) * 89 + Mathf.RoundToInt(pos.x * 12 + pos.z * 7)) & 65535;

            // The final flight segment is still present when a contact is interpolated.
            // Steep drops and rays without a segment get one stable, irregular lean.
            Vector3 incoming = hit.Flight == null ? Vector3.zero : hit.Flight.Pos - hit.Flight.Prev;
            incoming.y = 0;
            Vector3 axis = incoming.sqrMagnitude > .0001f ? incoming.normalized : Radial(Hash01(seed, 73) * 2 * Mathf.PI);
            Vector3 side = Vector3.Cross(Vector3.up, axis);

            // Splash carries its original position even when the visible hit was fitted to a hull.
            float ground = world.Map.Height(Xz(pos));
            bool contact = hit.TerrainImpact is Vector3 point && (hit.Kind == "hit" || (point - hit.Pos).sqrMagnitude < .001f);
            bool water = ground < -.05f && (hit.Pos.y <= .15f || contact && hit.Pos.y < .4f
                || hit.Gun?.Kind is ShotKind.Torpedo or ShotKind.AntiTorpedo);
            // Use the original contact depth before the surface pass lifts it above the water.
            if (water && hit.Pos.y < -.65f && kind is (ShotKind.Torpedo or ShotKind.AntiTorpedo))
            {
                if (detail > .03f && frame.Submerged.Count < 2048)
                    BurstCloud(frame.Submerged, hit.Pos, size, t, seed, Spindrift, true, close ? 4 : 1, submerged: true);
                return;
            }
            bool soil = ground >= 0 && contact && pos.y - ground < .42f + size * .18f;
            bool explosive = look.Style is ImpactStyle.Dust or ImpactStyle.Cluster or ImpactStyle.Eruption
                or ImpactStyle.Flak or ImpactStyle.Geyser or ImpactStyle.Spray;
            bool energy = kind is ShotKind.Beam or ShotKind.Disruptor;
            bool aerosol = look.Style == ImpactStyle.Aerosol;
            Color dust = cue switch
            {
                PayloadCue.Spore => SporeVapor,
                PayloadCue.Corrosive => CorrosiveVapor,
                _ => GroundDust
            };
            Color hot = cue switch
            {
                PayloadCue.MeridianDriver => Color.Lerp(impact.Tint, DriverHeat, .42f),
                PayloadCue.Furnace or PayloadCue.Caldera => Color.Lerp(impact.Tint, CalderaHeat, .46f),
                PayloadCue.Standard when !energy => Color.Lerp(new Color(1, .79f, .5f), impact.Tint, .2f),
                _ => impact.Tint
            };

            if (heavy && impact.Pressure > .25f && age < .2f)
                Impacts.Add((pos, age, .25f * impact.Pressure));

            if (world.SiegeRules && hit.Gun?.Battery == true && heavy && burst < .9f &&
                ground > -.05f && pos.y - ground < size * 1.5f && fx.Count < 3000)
            {
                // The pressure front outruns the debris, flattening into a low
                // rolling dust ring as the detonation vents upwards.
                float spread = Mathf.Sqrt(burst / .9f);
                float reach = size * (.25f + 2.53f * spread);
                float fade = 1 - spread;
                var rim = Opacity(Color.Lerp(dust, Ivory, .61f), .56f * fade);
                Vector3 last = default;
                for (int i = 0; i <= 32; i++)
                {
                    Vector2 p = Xz(pos + Radial(i * Mathf.PI / 16) * reach);
                    Vector3 next = Surface(p, .09f + size * .026f);
                    if (i > 0) fx.Streak(last, next, size * .053f, size * .053f, rim, rim);
                    if ((i & 1) != 0)
                        fx.Puff(next, size * (.22f + .56f * spread) * (.75f + .5f * Hash01(seed, i)),
                            Opacity(dust, fade * .64f), seed + 11 * i, spread);
                    last = next;
                }
            }

            if (water)
            {
                pos.y = .08f;
                WaterContact(fx, pos, axis, side, size, t, look, seed, close);
            }
            else
            {
                // The simulated contact can sit just inside an armor panel. Emit outward
                // along the last segment so the first glint and chips clear the panel.
                bool hull = !contact && hit.Flight != null && hit.Gun?.Hits is not (Targets.Air or Targets.None);
                if (hull)
                {
                    var outward = incoming.sqrMagnitude > .0001f ? -axis : Vector3.zero;
                    pos += outward * .16f + Vector3.up * .12f;
                }
                float heat = 1 - Mathf.Clamp01(age / (.046f + .016f * size));
                if (heat > 0 && !aerosol && !breach)
                {
                    // Only the inner quarter of the soft sprite reads as a hot spot.
                    // Hold that core near one pixel at play zoom, with a world-space cap.
                    float glint = hull ? Mathf.Min(.34f, 4.5f * pixel) : 0;
                    frame.Lights.Add(pos, hot, Mathf.Max(glint, size * 1.22f), heat * (.26f + .26f * impact.Pressure));
                    if (!energy) fx.Glow(pos, Mathf.Max(glint, size * (explosive ? .61f : .39f)), Opacity(hot, .76f * heat));
                }
                if (!breach && (explosive || aerosol && kind == ShotKind.Bomb) && burst < .28f)
                {
                    float flame = burst / .28f;
                    Vector3 tongue = axis * .25f + side * (Hash01(seed, 21) - .5f) * .5f
                        + Vector3.up * (.32f + flame * .47f * look.Rise);
                    if (kind == ShotKind.Tactical) tongue = Vector3.up * (.72f + .54f * flame) + axis * .42f;
                    fx.Flame(pos, pos + tongue * size, size * (.34f + .1f * flame),
                        Opacity(hot, .85f * (1 - flame)), seed, flame);
                }

                if (soil || aerosol || explosive && close && ground >= 0 && pos.y - ground < size * .75f)
                {
                    var surface = aerosol ? pos : new Vector3(pos.x, ground + .07f, pos.z);
                    float scale = soil || aerosol ? size : size * .67f;
                    fx.Puff(surface + (axis * .42f + Vector3.up * .24f) * (scale * t) + SmokeWind * (.38f * age),
                        scale * (.24f + Mathf.Sqrt(t) * .8f), Opacity(dust, .73f * (1 - t)), seed, t);
                }
                if (!aerosol && (explosive || !soil && close && cue != PayloadCue.Marker))
                {
                    // A dense, low pocket of smoke expands behind the fragment fan and lifts as it thins.
                    float drift = Hash01(seed, 28) - .5f;
                    Vector3 rise = Vector3.up * (.64f * look.Rise) + side * (.48f * drift);
                    if (cue == PayloadCue.MeridianDriver) rise += Vector3.up;
                    if (cue == PayloadCue.EstuarySalvo) rise -= axis;
                    float radius = size * (explosive ? .71f : .38f);
                    var center = pos + rise * (radius * t) + SmokeWind * age;
                    fx.Puff(center, radius * (.21f + Mathf.Sqrt(t)),
                        Opacity(Smoke, (explosive ? .66f : .44f) * (1 - t)), seed + 12, t);
                    if (close && explosive && t > .08f)
                        fx.Puff(center + (axis * .35f + Vector3.up * .54f) * (radius * t),
                            radius * (.18f + .62f * t), Opacity(Soot, .45f * (1 - t)), seed + 35, t);
                }
                if (close && (cue != PayloadCue.Standard || kind is ShotKind.Tactical or ShotKind.AntiNuke
                    or ShotKind.Bomb or ShotKind.Disruptor))
                    DrawPayload(fx, pos, axis, side, size, age, t, seed, look, kind, ground, soil, dust, hot);
                // Composite the escaping jets last, on the outside of the smoke.
                if (breach) DrawBreach(frame, pos, axis, side, size, age, seed, cue, hot, close);
            }
            if (burst >= 1) return;
            if (energy && !water && !aerosol)
            {
                switch (look.Style)
                {
                    case ImpactStyle.Lightning:
                    case ImpactStyle.ShortCircuit:
                        DrawDischarge(fx, camera, pos, size, burst, look, impact.Tint, seed, count, close);
                        break;
                    case ImpactStyle.EnergyFizz:
                        DrawFizz(fx, pos, size, burst, look, impact.Tint, seed, count);
                        break;
                    default:
                        DrawRelease(fx, pos, size, burst, look, impact.Tint, count);
                        break;
                }
                if (!close || look.Style == ImpactStyle.Condensation) return;
                count = 2;
            }
            float width = Mathf.Max(size * .028f, Mathf.Clamp(pixel * .74f, .012f, .05f));
            ContactFragments(frame, pos, axis, side, size, width, burst, look, seed, count, water, !water && (soil || aerosol), dust, hot);
        }

        static void DrawBreach(CameraFrame frame, Vector3 pos, Vector3 axis, Vector3 side, float size,
            float age, int seed, PayloadCue cue, Color hot, bool close)
        {
            bool driver = cue == PayloadCue.MeridianDriver;
            bool salvo = cue is PayloadCue.Scoriac or PayloadCue.EstuarySalvo or PayloadCue.Furnace;
            bool caldera = cue == PayloadCue.Caldera;
            float t = age / (salvo ? .21f : .28f + .018f * size);
            if (t >= 1) return;
            float flare = 1 - t * t;
            float expansion = Mathf.Sqrt(t);
            float lean = Hash01(seed, 29) - .5f;
            // Release from the entry side of the plate. Lift the vent as the front
            // breaks through the panel so it clears raised equipment on the deck.
            var up = Vector3.up;
            var vent = pos + (up * (.15f + .24f * expansion) - axis * (salvo ? .33f : .12f)) * size;
            var basePoint = pos - up * (.12f * size);
            var flame = Color.Lerp(hot, Ivory, driver ? .64f : .23f);
            var fx = frame.Flight;
            // Linked rounds can reach the same part of the hull on the same tick.
            float strength = cue is PayloadCue.Scoriac or PayloadCue.Caldera or PayloadCue.FoundrySiege ? .67f : .9f;
            float flash = strength * flare * flare;
            frame.Lights.Add(vent, flame, size * (salvo ? 3 : 3.7f), flash * (salvo ? .95f : 1.65f));
            fx.Glow(vent, size * (salvo ? 1.25f : 1.55f), Opacity(flame, flash));
            var thrust = cue switch
            {
                PayloadCue.MeridianDriver => up * 2.07f - axis * .24f,
                PayloadCue.EstuarySalvo => up * .97f - axis * 1.53f + side * lean,
                PayloadCue.Scoriac => up * 1.28f + side * (lean * 2.21f),
                PayloadCue.Caldera or PayloadCue.Furnace => up * 1.43f - axis * .85f + side * lean,
                _ => up * 1.25f + axis * .32f + side * lean
            };
            var end = vent + thrust * (size * (.67f + expansion));
            fx.Flame(basePoint, end, size * (driver ? .46f : .74f), Opacity(hot, strength * flare), seed, t);
            if (!close || driver) return;
            // A hot lip opens out across the surface on the siege shells. The
            // fluted jacket sheds longer, curling strips under the same pressure.
            int count = salvo ? 1 : 2;
            for (int i = 0; i < count; i++)
            {
                float sign = i == 0 ? 1 : -1;
                float splay = (.84f + .41f * Hash01(seed + 61, i)) * expansion;
                Vector3 jet = side * (sign * splay + lean * .64f) - axis * (.14f + .52f * expansion);
                jet += up * (caldera ? .63f + .84f * expansion : .24f + .39f * expansion);
                var tip = vent + jet * size;
                fx.Flame(basePoint, tip, size * (caldera ? .39f : .33f), Opacity(hot, .73f * strength * flare), seed + 19 * i, t);
            }
        }

        // Accelerate material out of one vent, then let it lose momentum and expand.
        // Two samples along its path keep the column connected as the tip lifts away.
        static void ImpactJet(FlightMesh fx, Vector3 origin, Vector3 travel, float width, Color material,
            int seed, float t)
        {
            if (t <= 0 || t >= 1) return;
            float extent = t * (2 - t);
            Vector3 offset = travel * extent;
            float radius = width * (.28f + extent);
            fx.Puff(origin + offset, radius, Opacity(material, .78f * (1 - t)), seed, t);
            fx.Puff(origin + offset * .46f, radius * .82f, Opacity(material, .58f * (1 - t)), seed + 71, t);
        }

        static void DrawPayload(FlightMesh fx, Vector3 pos, Vector3 axis, Vector3 side, float size, float age,
            float t, int seed, ImpactLook look, ShotKind kind, float ground, bool soil, Color dust, Color hot)
        {
            var cue = look.Cue;
            if (kind == ShotKind.AntiNuke)
            {
                // A successful intercept breaks up in the air. Cooling pieces fall away
                // separately, with no warhead detonation or terrain effect.
                for (int i = 0; i < 3; i++)
                {
                    float u = t * (1 + .3f * Hash01(seed, i));
                    if (u >= 1) continue;
                    Vector3 drift = axis * (i == 0 ? -1.8f : 1.36f) + side * (Hash01(seed + 1, i) - .5f) * 2.7f;
                    float lift = .4f + Hash01(seed + 3, i);
                    Vector3 tip = pos + (drift + Vector3.up * (lift - 2.3f * u)) * (size * u);
                    Vector3 tail = tip - (drift + Vector3.up * (lift - 4.6f * u)) * (size * Mathf.Min(u, .26f));
                    fx.Puff(tail, size * (.11f + .28f * u), Opacity(Soot, .76f * (1 - u)), seed + i, u);
                    fx.Flame(tip, tail, size * .09f, Opacity(hot, 1 - u), seed + 27 + i, u);
                }
                return;
            }
            if (look.Style == ImpactStyle.Lightning && size > .96f)
            {
                // Only the contact steams here. DrawChain owns all arcs to secondary victims.
                ImpactJet(fx, pos, (Vector3.up - axis * .3f) * size, .36f * size, Vapor, seed, age * 3.4f);
                return;
            }
            if (cue is PayloadCue.Corrosive or PayloadCue.Spore or PayloadCue.Scoriac)
            {
                bool liquid = cue == PayloadCue.Corrosive;
                bool crown = cue == PayloadCue.Scoriac;
                var mist = crown ? new Color(.39f, .69f, .54f) : liquid ? dust : SporeVapor;
                for (int i = 0; i < 3; i++)
                {
                    float rise = (liquid ? .17f : .51f) * (.64f + Hash01(seed, i));
                    Vector3 spread = axis * (.21f + .8f * Hash01(seed + 12, i)) + side * (i - .65f - .7f * Hash01(seed + 19, i));
                    if (crown) spread = side * ((i - 1) * 1.57f) - axis * .68f + Vector3.up * (.54f + .21f * i);
                    ImpactJet(fx, pos, (spread + Vector3.up * rise) * size + SmokeWind * age,
                        size * (liquid ? .34f : .53f), mist, seed + 13 * i, t * (1 + .13f * i));
                }
                return;
            }

            // Momentum drives direct fire across a plate. A plunging round vents
            // upwards, from a narrow bore for the driver or a broader siege blast.
            bool driver = cue == PayloadCue.MeridianDriver;
            bool siege = driver || cue is PayloadCue.CopperRain or PayloadCue.FoundrySiege
                || kind == ShotKind.Tactical || kind == ShotKind.Bomb && size > 1.4f;
            bool heavyShell = cue is PayloadCue.Caldera or PayloadCue.Furnace or PayloadCue.Broadside;
            if (!siege && !heavyShell && cue != PayloadCue.EstuarySalvo) return;
            var material = soil ? dust : Soot;
            if (ground < -.05f && pos.y < size + .6f)
            {
                Vector3 waterline = new Vector3(pos.x, .07f, pos.z);
                ImpactJet(fx, waterline, (Vector3.up * 1.18f - axis * .48f) * size, size * .43f, Spindrift, seed, t);
            }
            if (driver)
                ImpactJet(fx, pos, (Vector3.up * 2.24f - axis * .25f) * size, size * .46f,
                    Color.Lerp(material, Vapor, .52f), seed + 57, t);
            float lateral = driver ? .43f : siege ? 1.26f : .72f;
            float reach = siege ? .24f : cue == PayloadCue.EstuarySalvo ? 1.44f : 1.06f;
            for (int i = 0; i < 2; i++)
            {
                float lift = (siege ? 1.14f : .47f) * (.53f + .75f * Hash01(seed + 21, i));
                float shoulder = lateral * (.7f + .5f * Hash01(seed + 13, i)) * (i == 0 ? 1 : -1);
                Vector3 path = axis * (soil ? reach : -reach) + side * shoulder + Vector3.up * lift;
                ImpactJet(fx, pos, path * size, size * (siege ? .54f : .35f), material,
                    seed + 47 * i, t * (1.52f + .53f * Hash01(seed + 9, i)));
            }
        }

        static void WaterContact(FlightMesh fx, Vector3 pos, Vector3 axis, Vector3 side, float size, float t,
            ImpactLook look, int seed, bool close)
        {
            // Fine mist briefly follows the rising spray. Broken surface foam lingers underneath.
            float lift = t * (1 - t);
            var crest = pos + size * (Vector3.up * (lift * 2.65f * look.Rise) + axis * (.5f * t));
            fx.Puff(crest, size * (.19f + .51f * Mathf.Sqrt(t)), Opacity(Spindrift, .87f * (1 - t)), seed, t);
            if (!close) return;
            if (look.Cue is PayloadCue.HiveScreen or PayloadCue.HeavyTorpedo)
            {
                bool screen = look.Cue == PayloadCue.HiveScreen;
                // The linked slowing screen displaces a broad sheet of water.
                // A single heavy charge sends up a tall column with a broken crown.
                for (int i = 0; i < 2; i++)
                {
                    float height = (screen ? .46f : 1.8f) * (.76f + Hash01(seed, i) * .5f);
                    Vector3 path = Vector3.up * height + side * ((screen ? 1.54f : .37f) * (i == 0 ? -1 : 1));
                    ImpactJet(fx, pos, (path + axis * .38f) * size, size * .46f, Spindrift, seed + 19 * i, t);
                }
            }
            for (int i = 0; i < 3; i++)
            {
                Vector3 lean = axis * (.32f + Hash01(seed, i) * .64f) + side * (Hash01(seed + 79, i) - .5f);
                Vector3 end = pos + lean * (size * (.19f + Mathf.Sqrt(t)));
                fx.Wake(pos - lean * (size * .18f), end, size * (.09f + .18f * t), size * .09f,
                    Opacity(Spindrift, .59f * (1 - t)), Opacity(Spindrift, 0));
            }
        }

        static void ContactFragments(CameraFrame frame, Vector3 pos, Vector3 axis, Vector3 side, float size, float streakWidth,
            float t, ImpactLook look, int seed, int count, bool water, bool soil, Color dust, Color hot)
        {
            // Chips ricochet back off armor. Loose material carries forward along the incoming path.
            if (!water && !soil) axis = -axis;
            var cue = look.Cue;
            bool shear = !water && cue is PayloadCue.Overcharge or PayloadCue.Breakwater;
            bool casing = !water && cue is PayloadCue.Caldera or PayloadCue.Furnace;
            float spread = look.Style switch
            {
                ImpactStyle.Ricochet => .49f,
                ImpactStyle.Cluster or ImpactStyle.Flak => 1.32f,
                _ => .83f
            };
            if (shear) spread = 1.41f;
            if (water && cue == PayloadCue.HiveScreen) spread = 1.8f;
            float height = (water ? 1.06f : soil ? .51f : .67f) * look.Rise;
            for (int i = 0; i < count; i++)
            {
                float u = t * (1 + Hash01(seed + 7, i) * .68f);
                if (u >= 1) continue;
                float speed = .26f + Hash01(seed + 9, i);
                float lift = height * (.38f + Hash01(seed + 19, i) * .79f);
                if (shear) speed *= 1.72f;
                Vector3 path = axis * speed + side * ((Hash01(seed + 17, i) * 2 - 1) * spread);
                Vector3 tip = pos + size * (path * u + Vector3.up * (4 * lift * u * (1 - u)));
                if (casing && (i & 1) == 0)
                {
                    // Hot strips of the fluted jacket peel back, tumble and cool into dark slivers.
                    Vector3 tangent = path + Vector3.up * (4 * lift * (1 - 2 * u));
                    Vector3 seam = Vector3.Cross(side, tangent) * (size * .035f);
                    Vector3 root = tip - tangent * (size * Mathf.Min(u, .16f));
                    var strip = Color.Lerp(CalderaHeat, Soot, u * 1.44f);
                    frame.Effects.Triangle(root - seam, root + seam, tip, Opacity(strip, 1 - u));
                    frame.Flight.Streak(root, tip, 0, streakWidth * 1.55f,
                        Opacity(hot, 0), Opacity(hot, 1 - u * 2));
                }
                else if (soil && !shear)
                {
                    bool liquid = cue == PayloadCue.Corrosive;
                    float width = size * (.013f + .033f * Hash01(seed + 22, i));
                    Vector3 edge = side * width;
                    Vector3 shard = (axis + Vector3.up * (1 - 2 * u)) * (1.6f * width);
                    frame.Effects.Triangle(tip - edge, tip + edge, tip + shard, Opacity(Color.Lerp(dust, Soot, speed * .58f), 1 - u));
                    if (liquid && i < 3)
                        frame.Flight.Puff(tip, width * 3, Opacity(dust, .76f * (1 - u)), seed + i, u);
                }
                else
                {
                    float v = Mathf.Max(0, u - (water ? .075f : shear ? .24f : .13f));
                    Vector3 tail = pos + size * (path * v + Vector3.up * (4 * lift * v * (1 - v)));
                    Color color = water ? Spindrift : Color.Lerp(hot, shear ? Ivory : Ember, u);
                    frame.Flight.Streak(tail, tip, 0, shear ? streakWidth * 1.46f : streakWidth,
                        Opacity(color, 0), Opacity(color, (1 - u) * (water ? .68f : .94f)));
                }
            }
        }
    }
}
