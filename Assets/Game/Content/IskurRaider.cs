namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void IskurRaider()
            {
                Spec d = Mobile("raider1", "Strobe", Role.Tank, 1, Branch.Land, Layer.Hover,
                    1, 90, 8.3f, 30, 175, 35,
                    "Skims across water to hunt exposed engineers with rapid, short-range laser pulses. Avoid tank fire.",
                    Arm(ShotKind.Beam, Surface, 14, 6, .4f, 110));
                d.ClassName = "Laser raider";
                d.Vision = 19;
            }
        }
    }
}
