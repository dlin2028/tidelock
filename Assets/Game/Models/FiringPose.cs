using UnityEngine;

namespace Tide
{
    internal readonly struct FiringPose
    {
        public readonly ShotKind Kind;
        public readonly float Force, Age, Kick, Rock, Heat, Charge, Focus;
        public readonly int OutletIndex;
        public bool Visible => Heat > .008f || Charge > .008f || Kick > .008f || Mathf.Abs(Rock) > .008f;

        static bool Electrical(ShotKind kind) =>
            kind is ShotKind.Disruptor or ShotKind.Tractor or ShotKind.Bolt;

        internal static void Prime(Mount mount, Gun gun, int tick, float wait = 0)
        {
            if (!Electrical(gun.Kind) && gun.Kind != ShotKind.Beam) return;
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
            return Mathf.Clamp(gun.Reload * .74f, .28f, seconds);
        }

        internal static float BeamIntensity(float age, float duration)
        {
            float t = Mathf.Clamp01(age / duration);
            float ignition = .56f + .44f * Mathf.SmoothStep(0, 1, age / .073f);
            float hold = ignition * (1 - .18f * t + .042f * Mathf.Sin(age * 54) * t);
            return hold * (1 - Mathf.SmoothStep(0, 1, (t - .57f) / .43f));
        }

        internal static void Fire(Mount mount, Gun gun, int tick, Vector3 velocity)
        {
            mount.TwoShotsAgo = mount.PreviousFired;
            mount.PreviousFired = mount.Fired;
            mount.Fired = tick;
            mount.Sequence++;
            mount.LastGun = gun;
            mount.BeamEnd = null;
            mount.FiredDirection = Impulse(gun.Kind) > 0 ? velocity.normalized : Vector3.zero;
            if (gun.Kind == ShotKind.Beam) HeatBeam(mount, gun, tick);
        }

        internal static void HeatBeam(Mount mount, Gun gun, int tick)
        {
            float age = (tick - mount.Heated) * World.Dt;
            mount.ResidualHeat = mount.Heated < 0 ? 0 : Cooling(mount.StoredHeat, age);
            mount.StoredHeat = Mathf.Min(1, mount.ResidualHeat + .69f + .14f * Mathf.Clamp01(gun.Damage / 280));
            if (mount.Primed == tick && mount.PrimeStart < tick)
                mount.ResidualHeat = Mathf.Max(.41f, mount.ResidualHeat);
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
            float kick = Stroke(age, force);
            // When a barrel fires again mid-return, continue from its own stroke.
            int previous = barrel < 0 ? mount.PreviousFired : mount.TwoShotsAgo;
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
            mount == null || mount.Sequence <= 1 || mount.BeamEnd.HasValue ? 0 : mount.Sequence - 1;

        internal static bool FiredBarrel(Mount mount, int barrel) =>
            barrel < 0 || barrel == Discharge(mount) % 2;

        public static float Barrel(Unit unit, int slot, int barrel, int tick, float alpha)
        {
            var m = unit.Mounts[slot];
            var gun = m.LastGun;
            if (gun == null) return 0;
            int fired = FiredBarrel(m, barrel) ? m.Fired : m.PreviousFired;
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
            if (gun == null || gun.Kind != ShotKind.Bolt && !FiredBarrel(mount, barrel)) return default;
            return new FiringPose(unit, gun, mount, tick - 1, alpha, barrel);
        }

        FiringPose(Unit unit, Gun gun, Mount m, int tick, float alpha, int barrel)
        {
            Kind = gun.Kind;
            bool current = FiredBarrel(m, barrel);
            int fired = current ? m.Fired : m.PreviousFired;
            OutletIndex = current ? Discharge(m) : Mathf.Max(0, m.Sequence - 2);
            Age = fired >= 0 ? Mathf.Max(0, (tick - fired + alpha) * World.Dt) : 100;
            Force = Spectacle.Force(gun, unit.Def);
            // A lingering glow on the other barrel must not emit a second launch gust.
            float impulse = current ? Impulse(Kind) : 0;
            Kick = impulse * Travel(m, Age, Force, barrel);
            Rock = impulse * Sway(Age, Force);
            if (barrel < 0 && m.PreviousFired >= 0 && Age < .14f)
            {
                float lag = (m.Fired - m.PreviousFired) * World.Dt;
                Rock = Mathf.Lerp(impulse * Sway(Age + lag, Force), Rock, Mathf.SmoothStep(0, 1, Age / .14f));
            }
            float hotAge = (tick - m.Heated + alpha) * World.Dt;
            Heat = m.Heated < 0 ? 0 : Mathf.Lerp(m.ResidualHeat, Cooling(m.StoredHeat, hotAge),
                Mathf.SmoothStep(0, 1, hotAge / .082f));

            Charge = Focus = 0;
            if (!unit.Powered || (!Electrical(Kind) && Kind != ShotKind.Beam)) return;
            // The next bolt can build on one barrel while the last one fades on its own.
            bool priming = m.Primed > m.Fired && (barrel < 0 || Kind != ShotKind.Bolt || barrel == m.Sequence % 2);
            if (priming)
            {
                float held = (Mathf.Min(tick, m.Primed) - m.PrimeStart + (tick <= m.Primed ? alpha : 1)) * World.Dt;
                float release = Mathf.Max(0, (tick - m.Primed - 1 + alpha) * World.Dt);
                Focus = (.10f + .88f * Mathf.SmoothStep(0, 1, held / m.PrimeDuration)) *
                    (1 - Mathf.SmoothStep(0, 1, release / .16f));
            }
            if (Kind == ShotKind.Beam)
            {
                Heat = Mathf.Max(Heat, Focus * .42f);
                return;
            }
            float fade = Kind == ShotKind.Bolt ? (priming && barrel < 0 ? .18f : .42f) : Sustain(gun) + .09f;
            float discharge = Age >= fade ? 0 : 1 - Mathf.SmoothStep(0, 1, (Age - fade * .24f) / (fade * .76f));
            if (m.PrimeStart == fired && Age < .046f)
                discharge *= .56f + .44f * Mathf.SmoothStep(0, 1, Age / .046f);
            if (Kind == ShotKind.Bolt && Focus > discharge) OutletIndex = m.Sequence;
            Charge = Mathf.Max(Focus, discharge);
        }
    }
}
