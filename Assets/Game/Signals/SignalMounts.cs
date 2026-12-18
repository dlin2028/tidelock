using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        void DrawResponse(CameraFrame frame, Camera camera, Unit unit, Fleet.Outlet port, FiringPose pose, float clock, float detail)
        {
            float opacity = detail * Mathf.InverseLerp(59, 30, camera.orthographicSize);
            if (opacity < .025f) return;
            var mount = unit.Mounts[port.Slot];
            Gun gun = mount.Primed > mount.Fired ? mount.PrimingGun : mount.LastGun;
            if (gun == null || pose.Kind == ShotKind.Bomb) return;
            int seed = (unit.Id * 113 + port.Slot * 37 + pose.OutletIndex * 17) & 16383;
            float pixel = camera.orthographicSize * 2 / Mathf.Max(1, camera.pixelHeight);
            if (pose.Kind is ShotKind.Torpedo or ShotKind.AntiTorpedo)
            {
                // An airborne drop has no tube wash. Keep this under the water
                // and local to the visible port. The flight renderer owns the wake.
                if (unit.Layer != Layer.Air && !unit.Cloaked && port.Point.y < 0 && pose.Age < .19f && pose.Kick > 0)
                    DrawTubeWash(frame.Submerged, port, Projectile(unit.Def, gun, port.Slot), pose.Age, seed, pixel, opacity);
                return;
            }

            bool fresh = pose.Age <= World.Dt && (pose.Kick > 0 || pose.Rock != 0);
            if (!fresh && pose.Focus <= .04f && pose.Heat <= .035f) return;
            // An escort gun and a main battery can share a chassis. Size each
            // response from the ammunition or optic at this opening.
            bool ray = pose.Kind is ShotKind.Beam or ShotKind.Disruptor or ShotKind.Tractor;
            var round = ray ? default : Projectile(unit.Def, gun, port.Slot);
            float radius = ray ? Ray(unit.Def, gun, port.Slot, out _).Width : round.Radius;
            float size = Mathf.Clamp(.23f + 7 * radius, .36f, 2.8f);
            bool close = size > pixel * 9;
            if (close && pose.Focus > .04f)
                DrawFocus(frame, port, gun, pose.Focus, size, opacity, ShotTint(unit.Def, gun, port.Slot));
            if (pose.Heat > .035f)
                DrawVent(frame, unit, port, pose.Heat, clock, size, seed, opacity, close, gun.Sweeping);
            if (!fresh || ray || unit.Layer == Layer.Air) return;
            if (!Fleet.Waterborne(unit) || round.Cue == PayloadCue.Broadside)
                ReleaseGust(port, unit, pose, mount, size, seed, round.Cue);
        }

        static void DrawFocus(CameraFrame frame, Fleet.Outlet port, Gun gun, float focus, float size,
            float opacity, Color tint)
        {
            // Only use the simulation's priming interval. The beam and flight
            // renderers take over at ignition, including the actual light cast.
            float power = focus * opacity;
            if (gun.Linked) power /= Mathf.Sqrt(Mathf.Max(1, gun.Barrels));
            bool pull = gun.Kind == ShotKind.Tractor;
            bool sweep = gun.Sweeping;
            bool discharge = gun.Kind == ShotKind.Disruptor;
            var fx = frame.Flight;
            Vector3 center = port.Point + port.Direction * (.04f * size);
            fx.Glow(center, size * (.11f + .22f * focus), Opacity(tint, power * .51f));
            frame.Lights.Add(center, tint, size * (sweep || pull ? 1.65f : .91f), power * .24f);
            if (!(sweep || pull || discharge) || fx.Count >= 4096) return;

            // Sweep optics fill across their width. The tractor instead draws
            // light inward, and the disruptor's charge bridges its narrow gap.
            Vector3 edge = WakeNormal(port.Direction);
            if (discharge) edge = Vector3.Cross(edge, port.Direction);
            edge *= size * (pull ? .47f - .32f * focus : sweep ? .13f + .26f * focus : .13f);
            Color hot = Opacity(Color.Lerp(tint, Ivory, .36f), power * .76f);
            for (int sign = -1; sign <= 1; sign += 2)
                fx.Streak(center + edge * sign, center, size * .024f, size * .086f, Opacity(tint, 0), hot);
        }

        static void DrawTubeWash(FlightMesh fx, Fleet.Outlet port, ProjectileLook round, float age,
            int seed, float pixel, float opacity)
        {
            if (round.Radius < .75f * pixel || fx.Count >= 2048) return;
            bool heavy = round.Cue is PayloadCue.HeavyTorpedo or PayloadCue.HiveScreen;
            float t = age / .19f;
            float reach = round.Radius * (heavy ? 5.3f : 3.6f);
            float churn = Mathf.Sqrt(t);
            Vector3 center = port.Point + port.Direction * (reach * churn);
            center.y = Mathf.Min(-.04f, center.y + reach * t * .36f);
            float radius = reach * (.23f + .72f * churn);
            Color foam = Opacity(Spindrift, opacity * (1 - t) * .55f);
            fx.Puff(center, radius, foam, seed, t);
            if (heavy)
                fx.Streak(port.Point, center, round.Radius, radius, foam, Opacity(foam, .18f));
        }

        void DrawVent(CameraFrame frame, Unit unit, Fleet.Outlet port, float heat, float clock,
            float size, int seed, float opacity, bool close, bool sweep)
        {
            var fx = frame.Flight;
            var vent = port.Point - port.Direction * (.24f * size);
            float strength = heat * heat * opacity;
            Color hot = Color.Lerp(Cinder, Fire, heat * heat);
            fx.Glow(port.Point, size * .16f, Opacity(hot, strength * .22f));
            if (!close || heat < .25f || port.Point.y < 0) return;

            int stamp = Mathf.FloorToInt(clock * 5 + Hash01(seed, 11));
            Vector3 lateral = WakeNormal(port.Direction) * ((stamp & 1) == 0 ? size : -size);
            float life = .39f + .16f * heat;
            Vector3 drift = SmokeWind * life + lateral * (.15f + .1f * Hash01(seed, stamp));
            Release(unit, port.Slot, PuffKind.Vent, stamp, vent + lateral * .12f, drift,
                Opacity(Vapor, (sweep ? .35f : .2f) * heat), life, size * (sweep ? 1.15f : .75f));
        }

        void ReleaseGust(Fleet.Outlet port, Unit unit, FiringPose pose, Mount mount, float size, int seed, PayloadCue cue)
        {
            // Linked openings share one disturbance. Keep it on the terrain
            // below the rendered outlet after the chassis moves away.
            int stamp = mount.Fired * 16;
            if (emissions.Contains((unit.Id, port.Slot, PuffKind.Gust, stamp))) return;
            if (world.SiegeRules && mount.LastGun?.Battery == true)
            {
                // One low pressure front per volley. The gusts stay on the
                // ground at the firing position even if the vehicle pulls away.
                if (mount.PreviousFired >= 0 && mount.Fired - mount.PreviousFired < 6) return;
                bool afloat = Fleet.Waterborne(unit);
                for (int i = 0; i < 16; i++)
                {
                    float jitter = Hash01(seed ^ stamp, i);
                    Vector2 dir = Xz(Radial((i + jitter * .48f) * Mathf.PI / 8));
                    float r = unit.Def.Radius;
                    Vector3 start = Surface(unit.Pos + dir * (.91f * r), .06f);
                    Vector3 end = Surface(unit.Pos + dir * (r * (2.06f + jitter * .65f)), r * (.11f + .21f * jitter));
                    Release(unit, port.Slot, PuffKind.Gust, stamp + i, start, end - start,
                        Opacity(afloat ? Spindrift : GroundDust, .57f), (afloat ? .84f : 1.67f) + .55f * jitter,
                        r * (.59f + jitter * .36f));
                }
                return;
            }
            Vector2 point = Xz(port.Point);
            float ground = world.Map.Height(point);
            float clearance = port.Point.y - Mathf.Max(0, ground);
            bool siege = cue is PayloadCue.CopperRain or PayloadCue.FoundrySiege or PayloadCue.MeridianDriver;
            if (clearance < 0 || !siege && clearance > 3.2f * size) return;
            bool water = ground < -.04f;
            bool rapid = mount.PreviousFired >= 0 && (mount.Fired - mount.PreviousFired) * World.Dt <= .26f;
            float pressure = pose.Kind switch
            {
                ShotKind.Shell => .25f + .20f * pose.Force,
                ShotKind.Bolt => .095f + .16f * pose.Force,
                _ => .15f + .17f * pose.Force
            };
            // On an elevated siege battery the kick travels through the
            // carriage, lifting dust at the supports rather than below the tip.
            if (siege)
            {
                point = unit.Pos;
                water = false;
                size = unit.Def.Radius * .68f;
            }
            else pressure *= Mathf.InverseLerp(3.2f, .65f, clearance / size) * (rapid ? .54f : 1);
            if (pressure < .035f) return;
            var facing = new Vector3(port.Direction.x, 0, port.Direction.z);
            if (siege || facing.sqrMagnitude < .01f) facing = Quaternion.Euler(0, unit.Facing, 0) * Vector3.forward;
            else facing.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, facing);
            Color tint = Opacity(water ? Spindrift : GroundDust, pressure);
            float life = (water ? .29f : .43f) + .26f * pose.Force;
            int count = pressure > .18f ? 2 : 1;
            for (int i = 0; i < count; i++)
            {
                float sign = ((i + mount.Sequence) & 1) == 0 ? 1 : -1;
                float scatter = Hash01(seed ^ stamp, i);
                Vector3 start = Surface(point + Xz(side * (size * sign * (siege ? 1.25f : .2f))), size * .08f);
                Vector3 drift = (side * (sign * (.44f + .31f * scatter)) + facing * (.19f + .42f * scatter)) * size;
                drift.y = Surface(Xz(start + drift), size * (water ? .41f : .24f)).y - start.y;
                float scale = size * (.64f + .27f * scatter + .23f * pose.Force);
                Release(unit, port.Slot, PuffKind.Gust, stamp + i, start, drift, tint, life, scale);
            }
        }
    }
}
