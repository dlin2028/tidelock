namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void GeuSiegeTank()
            {
                Spec d = Mobile("assault3", "Gatecrasher", Role.Heavy, 3, Branch.Land, Layer.Land,
                    2.85f, 7800, 3.1f, 1020, 6650, 1000,
                    "Stops to fire a heavy shell straight at fortifications. Keep escorts inside the cannon's minimum range.",
                    Arm(ShotKind.Shell, Surface, 42, 2400, 6, Gun.DirectFireSpeed,
                        min: 6, splash: 4.5f, traverse: 42, stationary: true));
                d.ClassName = "Heavy siege tank";
                d.Vision = 24;
                d.Accel = 2.7f;
                d.Turn = 58;
            }
        }
    }
}
