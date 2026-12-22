namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void GeuHowitzer()
            {
                Spec d = Mobile("arty3", "Triphammer", Role.Artillery, 3, Branch.Land, Layer.Land,
                    2.55f, 2550, 3.5f, 840, 5800, 860,
                    "Stops to lob a heavy shell over cover. Send a spotter ahead and keep friendly troops clear of the blast.",
                    Arm(ShotKind.Shell, Surface, 98, 1800, 9.6f, 62, min: 18, splash: 7.8f,
                        spread: 1.35f, traverse: 36, stationary: true, friendlyFire: true));
                d.ClassName = "Self-propelled howitzer";
                d.Vision = 22;
                d.Accel = 2.2f;
                d.Turn = 65;
            }
        }
    }
}
