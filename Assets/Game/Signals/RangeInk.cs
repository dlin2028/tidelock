using UnityEngine;

namespace Tide
{
    internal static class RangeInk
    {
        internal static readonly Color Direct = new Color32(255, 55, 55, 255);
        internal static readonly Color Indirect = new Color32(255, 235, 36, 255);
        internal static readonly Color Torpedo = new Color32(54, 242, 82, 255);
        internal static readonly Color AntiAir = new Color32(132, 187, 255, 255);
        internal static readonly Color Interception = new Color32(255, 130, 173, 255);
        internal static readonly Color Construction = new Color32(255, 151, 48, 255);
        internal static readonly Color Shield = new Color32(187, 148, 255, 255);
        internal static readonly Color Xebyll = new Color32(193, 239, 76, 255);

        internal static readonly Color Radar = new Color32(0, 249, 255, 255);
        internal static readonly Color Omni = new Color32(191, 121, 68, 255);
        internal static readonly Color Sonar = new Color32(42, 219, 163, 255);
        internal static readonly Color Vision = new Color32(247, 250, 255, 255);
        internal static readonly Color Jamming = new Color32(247, 81, 232, 255);
        internal static readonly Color Stealth = new Color32(108, 118, 255, 255);

        internal static Color Weapon(Gun gun)
        {
            if (gun.Kind is ShotKind.AntiMissile or ShotKind.AntiTorpedo or ShotKind.AntiNuke) return Interception;
            if (gun.Kind == ShotKind.Torpedo || gun.Hits is Targets.Sub or (Targets.Sea | Targets.Sub)) return Torpedo;
            if (gun.Hits == Targets.Air) return AntiAir;
            // Ordinary tanks and turrets also use shells. Siege batteries have a high arc or a minimum range.
            if (gun.HighArc || gun.Kind is ShotKind.Tactical or ShotKind.Nuke or ShotKind.Bomb ||
                (gun.Kind is ShotKind.Shell or ShotKind.Rocket && gun.Min > 0)) return Indirect;
            return Direct;
        }
    }
}
