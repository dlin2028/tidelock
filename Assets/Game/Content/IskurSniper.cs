namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void IskurSniper()
            {
                Spec d = Mobile("assault3", "Aperture", Role.Heavy, 3, Branch.Land, Layer.Land,
                    2.45f, 1600, 4.3f, 780, 5600, 790,
                    "Visual contact gives the beam its full range. Guard this fragile walker during its six-second reload.",
                    Arm(ShotKind.Beam, Surface, 65, 1200, 6, 110, min: 5, traverse: 56));
                d.ClassName = "Precision sniper walker";
                d.Vision = 26;
            }
        }
    }
}
