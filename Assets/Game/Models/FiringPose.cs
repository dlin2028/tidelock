using UnityEngine;

namespace Tide
{
    internal readonly struct FiringPose
    {
        public readonly ShotKind Kind;
        public readonly float Force, Age, Kick, Rock, Heat, Focus;
        public readonly int OutletIndex;
        public bool Visible => Heat > .008f || Focus > .008f || Kick > .008f || Mathf.Abs(Rock) > .008f;

        internal static void TrackInterceptor(Mount mount, Gun gun, int tick, float facing, float yaw, float pitch)
        {
            // Pose interpolation normally trails by one tick. Finish the last part
            // of the turn before the launch flash takes over the opening.
            float step = gun.Traverse > 0 ? gun.Traverse * World.Dt : 360;
            float endYaw = Mathf.MoveTowardsAngle(mount.Yaw, yaw, step);
            float endPitch = Mathf.MoveTowards(mount.Pitch, pitch, step);
            mount.PreviousInterceptPose = mount.InterceptPose;
            mount.InterceptPose = (tick, Mathf.DeltaAngle(facing, endYaw), endPitch);
        }

        internal static void Prime(Mount mount, Gun gun, int tick, float wait = 0)
        {
            // Only a ray has an optic to focus. Projectile cues start at release.
            if (gun.Kind is not (ShotKind.Beam or ShotKind.Disruptor or ShotKind.Tractor)) return;
            float delay = Mathf.Max(mount.Cooldown, wait);
            if (delay > Mathf.Clamp(gun.Reload * .2f, .16f, .25f)) return;
            mount.PrimingGun = gun;
            if (mount.Primed != tick - 1 || mount.Fired == tick - 1)
            {
                mount.PrimeStart = tick;
                mount.PrimeDuration = delay > .001f ? Mathf.Ceil(delay / World.Dt) * World.Dt : World.Dt;
            }
            mount.Primed = tick;
        }

        internal static float Sustain(Gun gun)
        {
            if (gun == null) return .22f;
            if (gun.BeamTicks > 0) return gun.BeamTicks * World.Dt;
            float seconds = gun.Kind == ShotKind.Tractor ? .86f : gun.Kind == ShotKind.Disruptor ? .96f : .82f;
            float duration = Mathf.Clamp(gun.Reload * .74f, .28f, seconds);
            // The beam and its moving contact share one clock, including the
            // dark gap between the two pulses of a burst.
            return gun.Salvo > 1 ? Mathf.Min(duration, Mathf.Max(World.Dt, gun.SalvoDelay)) : duration;
        }

        internal static float BeamIntensity(float age, float duration)
        {
            float t = Mathf.Clamp01(age / duration);
            float ignition = .56f + .44f * Mathf.SmoothStep(0, 1, age / .073f);
            float hold = ignition * (1 - .18f * t + .042f * Mathf.Sin(age * 54) * t);
            return hold * (1 - Mathf.SmoothStep(0, 1, (t - .57f) / .43f));
        }

        // The emitter and the visible ray must follow exactly the same point on a moving hull.
        internal static Vector3 BeamContact(Mount mount, Unit victim, float alpha)
        {
            Vector2 p = Vector2.Lerp(victim.Prev, victim.Pos, alpha);
            float height = Mathf.Lerp(victim.PrevHeight, victim.Y, alpha);
            float facing = Mathf.LerpAngle(victim.PrevFacing, victim.Facing, alpha);
            return new Vector3(p.x, height, p.y) + Quaternion.AngleAxis(facing, Vector3.up) * mount.BeamLocalOffset;
        }

        internal static void Fire(Mount mount, Gun gun, int tick, Vector3 velocity, Vector3? sight = null)
        {
            mount.PreviousBarrelFired = mount.PreviousFired;
            mount.PreviousFired = mount.Fired;
            mount.Fired = tick;
            if (gun.Barrels > 2 && !gun.Linked)
            {
                if (mount.BarrelTicks == null || mount.BarrelTicks.Length != gun.Barrels)
                {
                    mount.BarrelTicks = new int[gun.Barrels];
                    System.Array.Fill(mount.BarrelTicks, -1);
                }
                int index = mount.Sequence % gun.Barrels;
                mount.PreviousBarrelFired = mount.BarrelTicks[index];
                mount.BarrelTicks[index] = tick;
            }
            mount.Sequence++;
            mount.LastGun = gun;
            mount.BeamEnd = null;
            mount.FiredSight = sight;
            mount.FiredDirection = Impulse(gun.Kind) > 0 ? velocity.normalized : Vector3.zero;
            if (gun.Kind == ShotKind.Beam) HeatBeam(mount, gun, tick);
        }

        internal static void HeatBeam(Mount mount, Gun gun, int tick)
        {
            float age = (tick - mount.Heated) * World.Dt;
            mount.ResidualHeat = mount.Heated < 0 ? 0 : Cooling(mount.StoredHeat, age);
            mount.StoredHeat = Mathf.Min(1, mount.ResidualHeat + .69f + .14f * Mathf.Clamp01(gun.Damage / 280));
            mount.Heated = tick;
        }

        static float Cooling(float peak, float age) =>
            peak * (1 - Mathf.SmoothStep(0, 1, (age - .13f) / (1.06f + peak * 1.55f)));

        static float Impulse(ShotKind kind) => kind switch
        {
            ShotKind.Beam or ShotKind.Tractor or ShotKind.Disruptor => 0,
            ShotKind.Bomb => .27f,
            ShotKind.Torpedo or ShotKind.AntiTorpedo => .46f,
            ShotKind.Rocket or ShotKind.AntiMissile or ShotKind.Tactical or ShotKind.Nuke or ShotKind.AntiNuke => .64f,
            ShotKind.Bolt => .87f,
            _ => 1
        };

        static float Stroke(float age, float force)
        {
            if (age < 0 || age >= .6f) return 0;
            float snap = .05f + force * .03f;
            return Mathf.SmoothStep(0, 1, age / snap) *
                (1 - Mathf.SmoothStep(0, 1, (age - snap - .045f) / (.32f + .15f * force)));
        }

        static float Travel(Mount mount, float age, float force, int barrel)
        {
            // The first charge is visible before the mount has any recoil history.
            if (mount.LastGun == null) return 0;
            float kick = Stroke(age, force);
            // When a barrel fires again mid-return, continue from its own stroke.
            int previous = barrel < 0 || mount.LastGun.Linked ? mount.PreviousFired : mount.PreviousBarrelFired;
            if (previous < 0 || age >= World.Dt) return kick;
            float lag = (mount.Fired - previous) * World.Dt;
            return Mathf.Lerp(Stroke(age + lag, force), 1, kick);
        }

        static float Sway(float age, float force)
        {
            float t = age / (.48f + .20f * force);
            if (t >= 1) return 0;
            return Mathf.SmoothStep(0, 1, t * 4.85f) *
                (1 - Mathf.SmoothStep(0, 1, (t - .19f) / .48f)) -
                .16f * Mathf.SmoothStep(0, 1, (t - .44f) / .26f) * (1 - Mathf.SmoothStep(0, 1, (t - .7f) / .3f));
        }

        internal static int Discharge(Mount mount) =>
            mount == null || mount.Sequence <= 1 || mount.BeamEnd.HasValue && mount.LastGun?.Barrels <= 1 ? 0 : mount.Sequence - 1;

        internal static bool FiredBarrel(Mount mount, int barrel) =>
            barrel < 0 || mount?.LastGun?.Linked == true ||
            barrel == Discharge(mount) % Mathf.Max(2, mount?.LastGun?.Barrels ?? 1);

        static int LastDischarge(Mount m, int barrel) =>
            FiredBarrel(m, barrel) ? m.Fired :
                m.BarrelTicks != null && (uint)barrel < (uint)m.BarrelTicks.Length ? m.BarrelTicks[barrel] : m.PreviousFired;

        public static float Barrel(Unit unit, int slot, int barrel, int tick, float alpha)
        {
            var m = unit.Mounts[slot];
            var gun = m.LastGun;
            if (gun == null) return 0;
            int fired = LastDischarge(m, barrel);
            if (fired < 0 || tick - fired > 6) return 0;
            float force = Spectacle.Force(gun, unit.Def);
            float age = (tick - 1 - fired + alpha) * World.Dt;
            return Impulse(gun.Kind) * Travel(m, age, force, barrel);
        }

        public static FiringPose Sample(Unit unit, int slot, int tick, float alpha, int barrel = -1)
        {
            var mount = unit.Mounts[slot];
            if (mount == null || (tick - mount.Fired > 11 && tick - mount.Primed > 4 && tick - mount.Heated > 28))
                return default;
            Gun gun = mount.Primed > mount.Fired ? mount.PrimingGun : mount.LastGun;
            if (gun == null || !FiredBarrel(mount, barrel)) return default;
            return new FiringPose(unit, gun, mount, tick - 1, alpha, barrel);
        }

        FiringPose(Unit unit, Gun gun, Mount m, int tick, float alpha, int barrel)
        {
            Kind = gun.Kind;
            OutletIndex = Discharge(m);
            Age = m.Fired >= 0 ? Mathf.Max(0, (tick - m.Fired + alpha) * World.Dt) : 100;
            Force = Spectacle.Force(gun, unit.Def);
            float impulse = Impulse(Kind);
            Kick = impulse * Travel(m, Age, Force, barrel);
            Rock = impulse * Sway(Age, Force);
            if (barrel < 0 && m.PreviousFired >= 0 && Age < .14f)
            {
                float lag = (m.Fired - m.PreviousFired) * World.Dt;
                Rock = Mathf.Lerp(impulse * Sway(Age + lag, Force), Rock, Mathf.SmoothStep(0, 1, Age / .14f));
            }
            Heat = Focus = 0;
            if (Kind == ShotKind.Beam && m.Heated >= 0)
            {
                float hotAge = (tick - m.Heated + alpha) * World.Dt;
                Heat = Mathf.Lerp(m.ResidualHeat, Cooling(m.StoredHeat, hotAge),
                    Mathf.SmoothStep(0, 1, hotAge / .082f));
            }
            if (!unit.Powered || m.Primed <= m.Fired) return;
            float held = (Mathf.Min(tick, m.Primed) - m.PrimeStart + (tick <= m.Primed ? alpha : 1)) * World.Dt;
            float release = Mathf.Max(0, (tick - m.Primed - 1 + alpha) * World.Dt);
            Focus = (.10f + .88f * Mathf.SmoothStep(0, 1, held / m.PrimeDuration)) *
                (1 - Mathf.SmoothStep(0, 1, release / .16f));
        }
    }
}
