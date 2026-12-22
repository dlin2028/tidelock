using UnityEngine;

namespace Tide
{
    // Shared by live rendering and the guide's playback clock.
    internal static class WeaponTiming
    {
        public const float MaxCharge = .75f;
        public static float ChargeTime(Spec spec, Gun gun)
        {
            float window = ProjectileLook.CueFor(spec, gun) switch
            {
                PayloadCue.MeridianDriver => MaxCharge,
                PayloadCue.Overcharge or PayloadCue.Breakwater => .56f,
                _ => gun.Kind switch
                {
                    ShotKind.Tractor or ShotKind.Nuke => MaxCharge,
                    ShotKind.Disruptor or ShotKind.Tactical => .53f,
                    ShotKind.Beam => .42f,
                    ShotKind.Shell => .27f,
                    ShotKind.Torpedo or ShotKind.Bomb or ShotKind.AntiNuke => .34f,
                    ShotKind.Bolt => .13f,
                    _ => .18f
                }
            };
            return gun.Reload > 0 ? Mathf.Min(window, gun.Reload * .65f) : window;
        }

        // Upper bounds for the last moving particle. The guide uses the same
        // bounds as the live render so a short shot doesn't loop over empty air.
        public static float MuzzleTime(ShotKind kind) => kind switch
        {
            ShotKind.AntiMissile => .34f,
            ShotKind.Bomb => .37f,
            ShotKind.Bolt => .43f,
            ShotKind.Tractor => .5f,
            ShotKind.Disruptor => .59f,
            ShotKind.Beam => .72f,
            ShotKind.Torpedo => .77f,
            ShotKind.Rocket => .84f,
            ShotKind.AntiTorpedo => .86f,
            ShotKind.AntiNuke => 1.15f,
            _ => 1.4f
        };
        public const float TrailTime = .16f;
        public static float ImpactTime(ShotKind kind, bool water = false) => kind switch
        {
            ShotKind.Bolt or ShotKind.Shell or ShotKind.Rocket or ShotKind.Bomb or ShotKind.Tactical when water => 1.49f,
            ShotKind.Bolt => .61f,
            ShotKind.Tractor => .65f,
            ShotKind.AntiMissile => .68f,
            ShotKind.Disruptor => .69f,
            ShotKind.Beam => .97f,
            ShotKind.Rocket => 1.08f,
            ShotKind.AntiTorpedo => 1.2f,
            ShotKind.Bomb => 1.4f,
            ShotKind.Torpedo => 1.49f,
            ShotKind.AntiNuke => 1.58f,
            _ => 1.85f
        };
    }
}
