using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        static readonly Color Ember = new Color(1f, .43f, .18f);
        static readonly Color Smoke = new Color(.16f, .18f, .21f);

        const float CapitalFireScale = 1.35f;

        static float NavalFireSize(in Flash hit, in Impact impact)
        {
            // Include amphibious vessels and the experimental carrier. A beam pulse
            // has a gun and an emitter but no projectile. Strategic blasts draw separately.
            var ship = hit.Emitter;
            if (ship == null || (ship.MadeAt != Branch.Naval && ship.Role != Role.Carrier) ||
                hit.Gun == null || hit.Gun.Kind == ShotKind.Nuke) return 0;

            // Narrow rays and split salvos can deliver the same punch as one large
            // round. Set a floor for each battery, leaving flak and interceptors small.
            float floor = ship.Tier == 1 ? .24f : .43f;
            if (hit.Gun.Deck.Main)
                floor = ship.Role switch
                {
                    Role.Frigate => .52f,
                    Role.Cruiser => .45f,
                    Role.Battlecruiser => 1.14f,
                    Role.Destroyer when ship.Tier == 2 => 1.5f,
                    // The Brigade battleship uses the destroyer movement role.
                    Role.Battleship or Role.Destroyer => 2.5f,
                    _ => floor
                };
            else if (hit.Gun.Kind == ShotKind.Torpedo)
                floor = ship.Tier switch { 1 => .54f, 2 => .75f, _ => ship.Role == Role.MissileSub ? 1.6f : .95f };

            float scale = ship.Tier switch { 1 => 1f, 2 => 1.22f, _ => CapitalFireScale };
            return Mathf.Clamp(impact.Size * scale, floor, 4.8f);
        }

        static int NavalHitSeed(in Flash hit) =>
            (hit.Tick * 31 + hit.Slot * 71 + (hit.Flight?.Source ?? hit.Source) * 43
                + Mathf.RoundToInt(hit.Pos.x * 12 + hit.Pos.z * 7)) & 65535;

        void DrawNavalFire(CameraFrame frame, Vector3 pos, in Flash hit, float size, float age, float duration)
        {
            bool submerged = hit.Pos.y < -.65f && world.Map.Height(Xz(hit.Pos)) < -.05f;
            var fx = submerged ? frame.Submerged : frame.Flight;
            if (fx.Count >= 2048) return;

            float t = age / duration;
            int seed = NavalHitSeed(hit);
            // Keep an incandescent core and tint the expanding rim to match the weapon.
            (Color flame, Color rim) = hit.Emitter.Faction switch
            {
                1 => (new Color(1f, .19f, .055f), new Color(1f, .62f, .17f)),
                2 => (new Color(.41f, .38f, 1f), new Color(.44f, .91f, 1f)),
                3 => (new Color(.65f, .9f, .13f), new Color(1f, .73f, .11f)),
                _ => (new Color(1f, .31f, .045f), new Color(1f, .74f, .19f))
            };
            float ignition = 1 - Mathf.SmoothStep(0, 1, age / (.12f + .035f * size));
            float burning = 1 - Mathf.SmoothStep(0, 1, age / (.34f + .11f * size));
            float expansion = Mathf.Sqrt(Mathf.Clamp01(age / (.3f + .1f * size)));

            if (submerged)
            {
                // Keep the hot gas below the water. The pressure front reaches the
                // surface a little later, even when the hull hides the flash.
                fx.Glow(hit.Pos, size * (1 + .45f * expansion), Opacity(flame, burning * .8f));
                fx.Glow(hit.Pos, size * .66f, Opacity(Ivory, ignition));
                float ripple = (age + hit.Pos.y * .025f) / (.38f + .12f * size);
                if (ripple >= 0 && ripple < 1 && frame.Flight.Count < 2048)
                {
                    pos.y = .08f;
                    DrawPressureRing(frame.Flight, pos, size, ripple, Hash01(seed, 19) * Mathf.PI * 2);
                }
                return;
            }

            pos.y += size * .12f;
            Vector3 core = pos + Vector3.up * (size * (.12f + .34f * expansion));
            if (burning > 0)
            {
                frame.Lights.Add(core, flame, size * 3.1f, burning * 1.25f);
                fx.Glow(core, size * (.92f + .55f * expansion), Opacity(flame, burning));
                fx.Glow(core, size * .72f, Opacity(Ivory, ignition));
                // Several expanding tongues give the fireball an uneven, incandescent rim.
                for (int i = 0; i < 5; i++)
                {
                    Vector3 direction = Radial(i * 2.4f + Hash01(seed, i) * Mathf.PI);
                    Vector3 tip = core + size * (direction * (.25f + .75f * expansion)
                        + Vector3.up * (.45f + .66f * Hash01(seed + 12, i)) * expansion);
                    fx.Flame(core, tip, size * (.28f + .28f * expansion),
                        Opacity(Color.Lerp(flame, rim, Hash01(seed + 29, i)), .86f * burning), seed + i, 1 - burning);
                }
            }

            // Leave gaps between repeated pulses and rapid salvos.
            int puffs = hit.Flight == null || hit.Gun.Salvo > 3 || hit.Emitter.Tier == 1 ? 2 : 5;
            BurstCloud(fx, pos, size * .92f, t, seed, flame, false, puffs);
        }

        static void DrawPressureRing(FlightMesh fx, Vector3 pos, float size, float t, float angle)
        {
            float radius = size * (.28f + 2.2f * Mathf.Sqrt(t));
            float width = size * (.08f + .14f * t);
            Color foam = Opacity(Spindrift, .86f * (1 - t));
            Vector3 last = pos + Radial(angle) * radius;
            for (int i = 1; i <= 16; i++)
            {
                Vector3 next = pos + Radial(angle + i * Mathf.PI / 8) * radius;
                fx.Wake(last, next, width, width, foam, foam);
                last = next;
            }
        }

        void DrawNavalImpact(CameraFrame frame, Vector3 pos, in Flash hit, in Impact impact, float age, float size)
        {
            var kind = hit.Gun.Kind;
            bool torpedo = kind is ShotKind.Torpedo or ShotKind.AntiTorpedo;
            bool surface = hit.TerrainImpact is Vector3 point &&
                (hit.Kind == "hit" || (point - hit.Pos).sqrMagnitude < .001f);
            bool water = (torpedo || hit.Pos.y <= .15f || surface && hit.Pos.y < .4f)
                && world.Map.Height(Xz(pos)) < -.05f;
            bool deep = water && torpedo && hit.Pos.y < -.65f;
            var fx = deep ? frame.Submerged : frame.Flight;
            if (fx.Count >= 2048) return;
            if (water) pos.y = deep ? hit.Pos.y : .08f;

            float t = age / impact.Duration;
            int seed = NavalHitSeed(hit);
            float angle = Hash01(seed, 19) * Mathf.PI * 2;
            Color hot = Color.Lerp(impact.Tint, Ivory, .62f);
            Color edge = water ? Spindrift : kind == ShotKind.Bolt ? impact.Tint : Ember;
            float pulse = 1 - Mathf.Clamp01(age / Mathf.Min(.16f, impact.Duration * .48f));
            if (pulse > 0)
            {
                fx.Glow(pos, size * (2.4f - pulse), Opacity(water ? Spindrift : hot, pulse));
                Vector3 flare = Radial(angle) * (size * (2 - pulse));
                fx.Streak(pos, pos + flare, size * .11f, 0, Opacity(hot, pulse), Opacity(hot, 0));
                fx.Streak(pos, pos - flare, size * .11f, 0, Opacity(hot, pulse), Opacity(hot, 0));
            }

            if (water && !deep) DrawPressureRing(fx, pos, size, t, angle);

            // Stagger the jets so the crown breaks up as the fragments cool.
            int count = kind == ShotKind.Shell || torpedo ? 8 : 5;
            for (int i = 0; i < count; i++)
            {
                float u = t * (1 + .45f * Hash01(seed, i));
                if (u >= 1) continue;
                float spread = water ? 1.38f : kind == ShotKind.Bolt ? 2.8f : 2.1f;
                Vector3 path = Radial(angle + i * 2.4f) * (spread * (.67f + .55f * Hash01(seed + 7, i)));
                float rise = (water ? 7 : 4) * (.65f + .65f * Hash01(seed + 23, i));
                Vector3 head = pos + size * u * (path + Vector3.up * (rise * (1 - u)));
                if (deep)
                {
                    head.y = Mathf.Min(-.1f, pos.y + size * u * rise * .46f);
                    fx.Puff(head, size * (.1f + .22f * u), Opacity(Spindrift, .8f * (1 - u)), seed + i, u);
                    continue;
                }
                float v = Mathf.Max(0, u - (water ? .23f : .16f));
                Vector3 tail = pos + size * v * (path + Vector3.up * (rise * (1 - v)));
                float width = size * (water ? .14f : .064f);
                Vector3 crest = Vector3.Lerp(tail, head, .78f);
                Color glint = Opacity(Color.Lerp(hot, edge, u * 2), 1 - u);
                fx.Streak(tail, crest, 0, width, Opacity(edge, 0), glint);
                fx.Streak(crest, head, width, 0, glint, Opacity(edge, 0));
                if (water || kind == ShotKind.Rocket)
                    fx.Puff(head, size * (.13f + .23f * u), Opacity(water ? Spindrift : Smoke, .7f * (1 - u)), seed + i, u);
            }
        }

        void DrawEffects(Game game, Camera camera, float detail, CameraFrame frame)
        {
            int viewer = game.Viewer;
            SignalMesh mesh = frame.Effects;
            int ordinaryFlashes = 0;
            int lingeringBlasts = 0;
            int largeBursts = 0;
            int heavyBursts = 0;
            int navalBursts = 0;
            int fireBursts = 0;
            int projectiles = 0;
            float clock = Clock(game);
            BeginFlightTrails(viewer, clock);
            // A sweep can outlast the entire flash history while traversing. Draw one ray per active mount.
            foreach (var (source, slot) in world.SweepingBeams)
            {
                if (!source.Powered) continue;
                Mount mount = source.Mounts[slot];
                // A commander may have used the same mount for overcharge this tick.
                if (!mount.BeamEnd.HasValue) continue;
                Gun gun = mount.LastGun;
                var beam = new Flash
                {
                    Source = source.Id, Owner = source.Owner, Emitter = source.Def, Gun = gun, Slot = slot,
                    Pos = World.CombatMuzzle(source, gun), End = mount.BeamPoint(game.Alpha)
                };
                if (!frame.Canvas.InView((beam.Pos + beam.End) * .5f, (beam.End - beam.Pos).magnitude * .5f + 10)) continue;
                float age = Age(game, mount.Sweep.Started);
                float duration = gun.BeamTicks > 0 ? FiringPose.Sustain(gun) : float.PositiveInfinity;
                // Keep a heavy beam bright through its final pulse, then fade the last two ticks.
                float power = FiringPose.BeamIntensity(age, gun.Sweeping ? float.PositiveInfinity : duration);
                if (gun.Sweeping && gun.BeamTicks > 0)
                    power *= Mathf.SmoothStep(0, 1, (duration - age) / (2 * World.Dt));
                if (world.Winner != -1) power *= 1 - Mathf.SmoothStep(0, 1, Age(game, world.Tick) / .24f);
                DrawBeam(game, frame, camera, beam, mount, age, duration, power);
            }
            for (int i = world.Flashes.Count - 1; i >= 0; i--)
            {
                // Past the ordinary-effects budget only lingering blasts and
                // nukes can draw. Skip the run of newer ordinary impacts.
                if (ordinaryFlashes >= 180 && i > world.LastLargeFlash)
                {
                    i = world.LastLargeFlash;
                    if (i < 0) break;
                }
                Flash flash = world.Flashes[i];
                if (flash.Kind == "fire" || flash.Kind == "launch") continue;
                float linger = Spectacle.LargeBlastDuration(flash);
                bool priority = linger > 0 && lingeringBlasts < 24;
                if (!priority && flash.Kind != "nuke" && ordinaryFlashes >= 180) continue;
                float age = Age(game, flash.Tick);
                if (flash.Kind == "beam")
                {
                    if (flash.Gun?.TracksBeam == true) continue;
                    float sustain = FiringPose.Sustain(flash.Gun);
                    if (age >= sustain) continue;
                    Mount mount = null;
                    if (flash.Source != 0 && flash.Slot >= 0)
                    {
                        Unit source = world.Get(flash.Source);
                        if (source == null || !source.Powered) continue;
                        if (flash.Slot < source.Mounts.Length)
                        {
                            mount = source.Mounts[flash.Slot];
                            if (mount.Fired > flash.Tick) continue;
                        }
                    }
                    if (DrawBeam(game, frame, camera, flash, mount, age, sustain, FiringPose.BeamIntensity(age, sustain)))
                        ordinaryFlashes++;
                    continue;
                }
                bool friendly = Friendly(viewer, flash.Owner);
                if (flash.Kind == "shatter")
                {
                    if (age < 1.5f && frame.Canvas.InView(flash.Pos, 4 * flash.Radius) &&
                        (friendly || world.Lit(viewer, Xz(flash.Pos))))
                    {
                        DrawBreakup(frame, flash, age, detail);
                        ordinaryFlashes++;
                    }
                    continue;
                }
                if (flash.Flight != null)
                {
                    var shot = flash.Flight;
                    float delay = ContactDelay(shot);
                    if (age < World.Dt && projectiles < 560)
                    {
                        float fraction = delay > 0f ? Mathf.Clamp01(age / delay) : 1f;
                        var head = Vector3.Lerp(shot.Prev, shot.Launch.HasValue ? shot.Pos : flash.Pos, fraction);
                        if (frame.Canvas.InView(head, 16) && (friendly || world.Lit(viewer, Xz(head))))
                        {
                            float previous = shot.Launch.HasValue ? shot.Age - delay :
                                Mathf.Floor((shot.Age - .0001f) / World.Dt) * World.Dt;
                            DrawProjectile(camera, frame, shot, head, previous + Mathf.Min(age, delay),
                                clock, detail, friendly, viewer, fraction);
                            projectiles++;
                        }
                    }
                    age -= delay;
                    if (age < 0 || flash.Kind == "tracer") continue;
                }
                if (flash.Kind == "crash" && flash.Ruin != null) continue;
                bool contact = flash.Kind == "hit" || flash.Kind == "blast" && flash.Gun != null;
                // Contact effects with a fixed origin can be culled before resolving the
                // projectile profile. Attached flashes still need their moving outlet.
                bool fixedContact = contact && flash.Source == 0 && flash.Ruin == null;
                float margin = Mathf.Max(4, flash.Radius * 1.6f);
                if (fixedContact && !frame.Canvas.InView(flash.Pos, margin)) continue;
                var impact = contact ? Contact(flash) : default;
                float fireSize = contact && detail > .2f ? NavalFireSize(flash, impact) : 0;
                if (fireSize * camera.pixelHeight <= camera.orthographicSize * 4) fireSize = 0;
                float force = 0;
                if (flash.Ruin != null) force = flash.Ruin.Weight;
                else if (flash.Kind == "nuke") force = 1;
                else if (!contact && flash.Kind == "blast" && flash.Radius >= 5)
                    force = Mathf.Clamp(flash.Radius / 26, .36f, 1);
                bool rupture = !contact && force > 0 && (detail > .08f || flash.Kind == "nuke");
                float duration = contact ? impact.Duration : linger;
                if (fireSize > 0)
                {
                    float lingerTime = flash.Emitter.Tier == 1 || flash.Flight == null ? .55f : .85f;
                    duration = Mathf.Max(duration, lingerTime + .15f * Mathf.Min(3, impact.Size));
                }
                if (duration <= 0) duration = rupture ? 2 : FlashDuration(flash.Kind);
                if (age >= duration) continue;
                if (flash.Ruin != null) friendly = Friendly(viewer, flash.Ruin.Owner);
                bool startVisible = friendly || world.Lit(viewer, Xz(flash.Pos));
                if (startVisible && flash.Source != 0 && fleet != null && fleet.TryOutlet(flash.Source, flash.Slot, out var port))
                    flash.Pos = port.Point;
                Vector3 origin = flash.Ruin?.Impact ?? flash.Pos;
                if (!startVisible || (!fixedContact && !frame.Canvas.InView(origin, margin))) continue;
                if (rupture || contact)
                    origin.y = Mathf.Max(origin.y, Mathf.Max(0, world.Map.Height(Xz(origin))) + .14f);
                if (rupture)
                {
                    float quality = largeBursts++ < 32 || flash.Kind == "nuke" ? detail : .12f;
                    DrawRupture(frame, camera, flash, origin, age, quality, force, linger);
                }
                else if (contact)
                {
                    if (age < impact.Duration)
                    {
                        bool heavy = (impact.Size > Impact.HeavySize || flash.ArcTargets != null)
                            && flash.Emitter?.Tier >= 3 && detail > .2f && heavyBursts++ < 24;
                        DrawImpact(frame, camera, origin, flash, impact, age, detail, heavy);
                        if (fireSize > 0 && flash.Emitter.Tier >= 3 && detail > .24f && navalBursts < 16)
                        {
                            float size = Mathf.Max(impact.Size, fireSize / CapitalFireScale);
                            if (size * camera.pixelHeight > camera.orthographicSize * 6)
                            {
                                DrawNavalImpact(frame, origin, flash, impact, age, size);
                                navalBursts++;
                            }
                        }
                        if (heavy && flash.ArcTargets != null) DrawChain(game, frame, camera, flash, origin, age, impact.Tint);
                    }
                    if (fireSize > 0 && fireBursts < 16)
                    {
                        DrawNavalFire(frame, origin, flash, fireSize, age, duration);
                        fireBursts++;
                    }
                }
                else DrawFlash(game, camera, frame, flash, age, age / duration, detail);
                if (priority) lingeringBlasts++;
                else ordinaryFlashes++;
            }

            foreach (Shot shot in world.Shots)
            {
                if (shot.Dead || shot.Gun == null) continue;
                ShotKind kind = shot.Gun.Kind;
                if (projectiles >= 560 && kind != ShotKind.Nuke && kind != ShotKind.AntiNuke) continue;
                Vector3 point = Vector3.LerpUnclamped(shot.Prev, shot.Pos, game.Alpha);
                bool friendly = Friendly(viewer, shot.Owner);
                if (!frame.Canvas.InView(point, 16) || (!friendly && !world.Lit(viewer, Xz(point)))) continue;
                float elapsed = Mathf.Max(0, shot.Age - (1 - game.Alpha) * World.Dt);
                DrawProjectile(camera, frame, shot, point, elapsed, clock, detail, friendly, viewer, -1);
                projectiles++;
            }

            DrawWakes(camera, frame, clock, viewer, detail);
            DrawDepartures(camera, frame, clock, detail, viewer);
            if (detail <= .03f) return;
            if (camera.orthographicSize < 76) DrawPuffs(frame, clock, viewer, camera.orthographicSize, detail);
            if (fleet != null && camera.orthographicSize < 59)
                foreach (var response in fleet.Responses)
                    DrawResponse(frame, camera, response.unit, response.port, response.pose, clock, detail);
            int smoldering = 0, damaged = 0, activity = 0;
            float zoom = camera.orthographicSize;
            bool serviceView = zoom < 48;
            int shields = 0;
            int beams = 0;
            foreach (Unit unit in world.Units)
            {
                if (!unit.Ready) continue;
                if (unit.Ruin != null)
                {
                    Ruin ruin = unit.Ruin;
                    float age = Mathf.Max(0, clock - ruin.Tick * World.Dt);
                    if (smoldering >= 48 || age >= 12 || zoom > 83 || detail < .12f) continue;
                    bool moving = age < ruin.Settle;
                    if (!moving && (ruin.Sinks || age > ruin.Drop + 5 + ruin.Radius)) continue;
                    Vector3 center = ruin.Center(age);
                    bool friendly = moving && Friendly(viewer, ruin.Owner);
                    bool visible = moving ? friendly || world.Lit(viewer, Xz(center)) : world.Seen(viewer, unit) == Visibility.Visible;
                    if (!visible) continue;
                    float margin = 3 * ruin.Radius;
                    bool descent = ruin.Drop > 0 && age < ruin.Drop + SmokeLife;
                    if (descent) margin += SmokeLife * ruin.Velocity.magnitude;
                    if (!frame.Canvas.InView(center, margin)) continue;
                    if (descent) DrawDescent(frame, ruin, age, viewer, friendly);
                    if (age >= ruin.Drop)
                    {
                        if (world.Winner != -1 && ruin.Drop > 0 && age < ruin.Drop + 2 &&
                            ruin.ImpactTick >= world.Tick)
                        {
                            var impact = new Flash { Ruin = ruin, Radius = ruin.Radius * 1.5f, Tick = ruin.Tick };
                            DrawRupture(frame, camera, impact, ruin.Impact, age - ruin.Drop, detail, ruin.Weight);
                        }
                        if (ruin.Sinks) DrawFlooding(frame.Flight, ruin, center, age, detail);
                        else DrawSmolder(frame, unit, center, age, detail);
                    }
                    smoldering++;
                    continue;
                }
                if (unit.Def.Debris) continue;
                bool smoke = damaged < 42 && zoom < 76 && unit.HP < .46f * unit.MaxHP;
                bool working = unit.Powered && !unit.Paused && serviceView && activity < 64 && HasActivity(unit);
                if (!smoke && !working && (!unit.Powered || unit.Def.Bubble <= 0 && (!unit.Def.Builder || unit.Power <= .03f))) continue;
                if (world.Seen(viewer, unit) != Visibility.Visible) continue;
                Vector3 position = Pose(unit, game.Alpha);
                if (!frame.Canvas.InView(position, Mathf.Max(16, unit.Def.Bubble))) continue;
                if (smoke)
                {
                    DrawDamage(frame, unit, position, game.Alpha, clock, detail);
                    damaged++;
                }
                if (!unit.Powered) continue;
                if (working && DrawActivity(frame, camera, unit, position, clock, detail)) activity++;
                if (unit.Def.Bubble > 0 && unit.Shield > 0 && shields < 32)
                {
                    DrawShield(mesh, camera, position, unit, Clock(game), detail);
                    shields++;
                }
                if (unit.Def.Builder && unit.Power > .03f && beams < 70 && DrawWorkBeam(game, frame, camera, unit, position, detail))
                    beams++;
            }
        }

        bool DrawBeam(Game game, CameraFrame frame, Camera camera, Flash flash, Mount mount,
            float age, float duration, float intensity)
        {
            int viewer = game.Viewer;
            bool startVisible = Friendly(viewer, flash.Owner) || world.Lit(viewer, Xz(flash.Pos));
            Unit victim = mount?.BeamVictim > 0 ? world.Get(mount.BeamVictim) : null;
            bool endVisible = victim == null || world.Seen(viewer, victim) == Visibility.Visible;
            if (endVisible && victim != null && mount.Sweep == null)
            {
                Vector2 p = Vector2.Lerp(victim.Prev, victim.Pos, game.Alpha);
                float height = Mathf.Lerp(victim.PrevHeight, victim.Y, game.Alpha);
                float facing = Mathf.LerpAngle(victim.PrevFacing, victim.Facing, game.Alpha);
                flash.End = new Vector3(p.x, height, p.y) + Quaternion.AngleAxis(facing, Vector3.up) * mount.BeamLocalOffset;
            }
            endVisible = endVisible && world.Lit(viewer, Xz(flash.End));
            if (!startVisible && !endVisible) return false;
            if (startVisible && flash.Source != 0 && fleet != null && fleet.TryOutlet(flash.Source, flash.Slot, out var port))
                flash.Pos = port.Point;
            Vector3 start = startVisible ? flash.Pos : Vector3.Lerp(flash.End, flash.Pos, .16f);
            Vector3 end = endVisible ? flash.End : Vector3.Lerp(flash.Pos, flash.End, .16f);
            RayLook ray = Ray(flash.Emitter, flash.Gun, flash.Slot, out var energy);
            float? targetRadius = mount?.Sweep?.Miss == true ? null : victim?.Def.Radius ?? 0;
            DrawRay(frame, camera, start, end, targetRadius, intensity, energy, startVisible, endVisible, ray, age, duration);
            return true;
        }

        static float FlashDuration(string kind)
        {
            switch (kind)
            {
                case "shield": return .62f;
                case "crash": return 1.6f;
                case "build": return 1.25f;
                case "teleport": return 1.36f;
                default: return 1.05f;
            }
        }

        void DrawFlash(Game game, Camera camera, CameraFrame frame, Flash flash, float age, float t, float detail)
        {
            Vector3 pos = flash.Pos;
            if (flash.Kind == "crash" && flash.End != default)
                pos = Vector3.Lerp(pos, flash.End, Mathf.Clamp01(age * 3.2f) * .97f);
            pos.y = Mathf.Max(pos.y, Mathf.Max(0, world.Map.Height(Xz(pos))) + .14f);
            float radius = Mathf.Clamp(flash.Radius, .4f, world.Size * .25f);
            float brightness = 1 - t;
            Vector3 elevated = pos + Vector3.up * radius * .22f;
            var mesh = frame.Effects;
            switch (flash.Kind)
            {
                case "shield":
                    float size = Mathf.Clamp(radius * .12f, .72f, 3.3f);
                    Billboard(mesh, camera, pos, size * (1 + t * 1.6f), size * (.75f + t), Opacity(Blue, .85f * brightness));
                    ScreenPulse(frame.Canvas, pos, 5 + 23 * t, Opacity(Teal, brightness * .85f), 1.45f, 6);
                    break;

                case "build":
                    GroundWave(mesh, camera, Xz(pos), radius * (.8f + t * 1.3f), .16f, Opacity(Teal, brightness * .85f), 4);
                    ScreenPulse(frame.Canvas, elevated, 8 + 17 * t, Opacity(Teal, brightness * .55f), 1.3f, 4);
                    Billboard(mesh, camera, elevated, radius * .33f, radius * (1.2f + t * 2.6f), Opacity(Teal, .40f * brightness));
                    break;

                case "teleport":
                    GroundWave(mesh, camera, Xz(pos), radius * (.25f + t * 1.8f), .26f, Opacity(Violet, brightness * .92f), 24);
                    GroundWave(mesh, camera, Xz(pos), radius * (.19f + t * 1.2f), .19f, Opacity(Teal, brightness * .78f), 16);
                    Billboard(mesh, camera, pos + Vector3.up * radius * 1.65f, radius * (.30f + t * .25f),
                        radius * (1.9f + t), Opacity(Violet, brightness * .82f));
                    DrawSparks(mesh, camera, pos, radius * 1.02f, t, 9, Teal, flash.Tick);
                    break;

                case "crash":
                case "blast":
                    DrawBlast(mesh, camera, pos, radius, t, detail, flash.Tick);
                    if (detail < .72f && radius >= 1.1f)
                        ScreenPulse(frame.Canvas, pos, Mathf.Lerp(6, 18, t), Opacity(Gold, .71f * brightness * (1 - detail)), 1.35f, 12);
                    break;

                default:
                    Color color = Mods.Effect(world, flash.Kind, Teal);
                    Billboard(mesh, camera, elevated, radius * (1 + t), radius * (.7f + t), Opacity(color, .79f * brightness));
                    ScreenPulse(frame.Canvas, elevated, 6 + 14 * t, Opacity(color, .72f * brightness), 1.35f, 8);
                    break;
            }
        }

        void DrawBlast(SignalMesh mesh, Camera camera, Vector3 pos, float radius, float t, float detail, int seed)
        {
            float growth = 1 - (1 - t) * (1 - t);
            float heat = (1 - t) * (1 - t);
            Billboard(mesh, camera, pos + Vector3.up * radius * (.25f + t * .34f), radius * (.49f + growth * .99f),
                radius * (.57f + growth * .85f), Opacity(Ember, .84f * heat), 14);
            Billboard(mesh, camera, pos + Vector3.up * radius * .37f, radius * (.35f + growth * .4f),
                radius * (.40f + growth * .44f), Opacity(Gold, heat * .89f), 12);
            if (radius > .75f)
                GroundWave(mesh, camera, Xz(pos), radius * (.29f + growth * 1.53f), Mathf.Clamp(radius * .075f, .16f, .50f),
                    Opacity(Gold, (1 - t) * .67f), radius > 4 ? 32 : 18);
            if (detail <= .16f) return;

            DrawSparks(mesh, camera, pos, radius * 1.43f, t, radius > 4 ? 12 : 6, Gold, seed);
            if (t <= .13f) return;
            for (int i = 0; i < 3; i++)
            {
                float a = Hash01(seed, i) * 6.28f;
                float shift = radius * (.12f + t * .45f) * (i + 1);
                Vector3 smoke = pos + new Vector3(Mathf.Cos(a) * shift, radius * (t * .90f + .19f + .23f * i), Mathf.Sin(a) * shift);
                float spread = radius * (.26f + t * .51f);
                Billboard(mesh, camera, smoke, spread, spread * 1.17f, Opacity(Smoke, detail * (1 - t) * .53f), 9);
            }
        }

        void DrawShield(SignalMesh mesh, Camera camera, Vector3 center, Unit unit, float clock, float detail)
        {
            float max = unit.Def.Shield + (unit.Has(Enhancement.Shield) ? 650 : 0);
            float power = Mathf.Clamp01(unit.Shield / Mathf.Max(1, max));
            float alert = unit.LastHit < 0 ? 0 : 1 - Mathf.Clamp01((clock - unit.LastHit * World.Dt) / .9f);
            float alpha = detail * (.47f + .53f * power);
            float radius = unit.Def.Bubble;
            const int segments = 28;
            const int layers = 7;
            Vector3 look = -camera.transform.forward;
            Color tint = Color.Lerp(Blue, Teal, .37f + .22f * Mathf.Sin(clock * 1.9f));

            for (int level = 0; level < layers; level++)
            {
                float latitude = level * (Mathf.PI * .5f / layers);
                float nextLatitude = (level + 1) * (Mathf.PI * .5f / layers);
                for (int i = 0; i < segments; i++)
                {
                    float a = i * (Mathf.PI * 2 / segments);
                    float b = (i + 1) * (Mathf.PI * 2 / segments);
                    Vector3 na = DomeLatitude(latitude, a);
                    Vector3 nb = DomeLatitude(latitude, b);
                    Vector3 nc = DomeLatitude(nextLatitude, b);
                    Vector3 nd = DomeLatitude(nextLatitude, a);
                    float facing = Vector3.Dot((na + nb + nc + nd) * .25f, look);
                    if (facing < -.15f) continue;
                    Color ca = DomeTint(tint, look, na, alpha, alert);
                    Color cb = DomeTint(tint, look, nb, alpha, alert);
                    Color cc = DomeTint(tint, look, nc, alpha, alert);
                    Color cd = DomeTint(tint, look, nd, alpha, alert);
                    mesh.Quad(center + radius * na, center + radius * nb, center + radius * nc, center + radius * nd,
                        ca, cb, cc, cd);

                    if (level == 2 || level == 5)
                    {
                        Color line = Opacity(tint, alpha * (.065f + alert * .15f));
                        Ribbon(mesh, camera, center + radius * na, center + radius * nb, .075f, line, line);
                    }
                }
            }
            GroundWave(mesh, camera, Xz(center), radius, .15f, Opacity(tint, alpha * (.28f + .25f * alert)), 42);
        }

        static Vector3 DomeLatitude(float latitude, float longitude)
        {
            float flat = Mathf.Cos(latitude);
            return new Vector3(flat * Mathf.Cos(longitude), Mathf.Sin(latitude), flat * Mathf.Sin(longitude));
        }

        static Color DomeTint(Color color, Vector3 look, Vector3 normal, float alpha, float alert)
        {
            float edge = 1 - Mathf.Abs(Vector3.Dot(look, normal));
            return Opacity(color, (edge * edge * (.15f + alert * .24f) + .025f) * alpha);
        }

        bool DrawWorkBeam(Game game, CameraFrame frame, Camera camera, Unit builder, Vector3 start, float detail)
        {
            Order order = builder.First;
            if (order == null) return false;
            Unit next = world.Get(order.Target);
            if (next == null || world.Seen(game.Viewer, next) != Visibility.Visible) return false;
            Color tint = WaypointColor(order.Kind);
            if (fleet != null && fleet.TryOutlet(builder.Id, -1, out var outlet)) start = outlet.Point;
            else start.y += builder.Def.Radius * .94f + .22f;
            Vector3 end = Pose(next, game.Alpha);
            end.y += next.Def.Radius * (.33f + .34f * next.Progress);
            float clock = Clock(game);
            bool salvage = next.Ruin != null && (order.Kind == ActionKind.Reclaim || order.Kind == ActionKind.AreaReclaim);
            if (salvage)
            {
                end = next.Ruin.Center(clock - next.Ruin.Tick * World.Dt) + Vector3.up * (.3f * next.Ruin.Radius * Mathf.Sqrt(Mathf.Clamp01(next.HP / next.MaxHP)));
                DrawSalvage(frame, start, end, next, clock, detail);
            }
            float pulse = .77f + Mathf.Sin(clock * 15 + builder.Id) * .17f;
            Ribbon(frame.Effects, camera, start, end, .31f, Opacity(tint, .42f * pulse * detail), Opacity(tint, .82f * pulse * detail));
            Ribbon(frame.Effects, camera, start, end, .097f, Opacity(Ivory, .68f * detail), Opacity(tint, .82f * detail));
            for (int i = 0; i < 3; i++)
            {
                float slider = Mathf.Repeat(clock * 2.3f + i / 3f + builder.Id * .17f, 1);
                Vector3 step = Vector3.Lerp(start, end, salvage ? 1 - slider : slider);
                Billboard(frame.Effects, camera, step, .18f, .21f, Opacity(Ivory, .81f * detail), 6);
            }
            Billboard(frame.Effects, camera, end, .49f, .36f, Opacity(tint, .74f * detail), 8);
            if (camera.orthographicSize < 54)
            {
                Color light = Fleet.PowerColor(builder.Def.Faction);
                frame.Flight.Glow(start, .88f, Opacity(light, pulse * .9f));
                frame.Flight.Glow(end, 1.24f, Opacity(tint, pulse));
                float spread = Mathf.Min(next.Def.Radius, 3) * .29f;
                for (int i = 0; i < 3; i++)
                {
                    float angle = clock * 3 + i * (Mathf.PI * 2 / 3);
                    Vector3 site = end + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * spread;
                    frame.Flight.Streak(start, site, .023f, .047f, Opacity(light, .12f), Opacity(light, .64f));
                    frame.Flight.Glow(site, .28f, Opacity(Ivory, pulse));
                }
            }
            return true;
        }

        void GroundWave(SignalMesh mesh, Camera camera, Vector2 center, float radius, float width, Color color, int segments)
        {
            Vector3 previous = Surface(center + Vector2.right * radius, .29f);
            for (int i = 1; i <= segments; i++)
            {
                float angle = i * (Mathf.PI * 2 / segments);
                Vector2 point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                Vector3 next = Surface(point, .29f);
                Ribbon(mesh, camera, previous, next, width, color, color);
                previous = next;
            }
        }

        static void DrawSparks(SignalMesh mesh, Camera camera, Vector3 center, float radius, float t, int count, Color color, int seed)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = (i + Hash01(seed + 77, i) * .63f) * (Mathf.PI * 2 / count);
                float lift = .35f + Hash01(seed, i) * .67f;
                Vector3 velocity = new Vector3(Mathf.Cos(angle), lift, Mathf.Sin(angle)) * radius;
                Vector3 point = center + velocity * (t + .08f);
                point.y -= t * t * radius * .39f;
                Vector3 tail = point - velocity * (.08f + t * .18f);
                Ribbon(mesh, camera, tail, point, Mathf.Clamp(radius * .042f, .085f, .47f),
                    Opacity(color, 0), Opacity(color, (1 - t) * .95f));
            }
        }

        static float Hash01(int seed, int i)
        {
            unchecked
            {
                uint n = (uint)(seed * 123763 + i * 91987 + 2317655);
                n = (n ^ (n >> 15)) * 1597334677u;
                return ((n ^ (n >> 13)) & 65535u) / 65535f;
            }
        }

        static void ScreenPulse(SignalCanvas canvas, Vector3 point, float radius, Color color, float width, int sides)
        {
            Vector2 p = canvas.Project(point);
            if (canvas.Contains(p, radius)) canvas.Ring(p, radius, radius * .85f, color, sides, width);
        }

        static void Ribbon(SignalMesh mesh, Camera camera, Vector3 start, Vector3 end, float width, Color a, Color b)
        {
            Vector3 side = Vector3.Cross(camera.transform.forward, end - start);
            if (side.sqrMagnitude <= .000001f) side = camera.transform.right;
            else side.Normalize();
            side *= width * .5f;
            mesh.Quad(start - side, end - side, end + side, start + side, a, b, b, a);
        }

        static void Billboard(SignalMesh mesh, Camera camera, Vector3 point, float width, float height, Color color, int sides = 10)
        {
            Vector3 right = camera.transform.right * width;
            Vector3 up = camera.transform.up * height;
            Vector3 prev = point + right;
            Color transparent = Opacity(color, 0);
            for (int i = 1; i <= sides; i++)
            {
                float theta = i * (Mathf.PI * 2 / sides);
                Vector3 next = point + right * Mathf.Cos(theta) + up * Mathf.Sin(theta);
                mesh.Triangle(point, prev, next, color, transparent, transparent);
                prev = next;
            }
        }
    }
}
