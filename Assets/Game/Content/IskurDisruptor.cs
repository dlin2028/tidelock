namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void IskurDisruptor()
            {
                Spec d = Mobile("specialist2", "Dark Fringe", Role.Tank, 2, Branch.Land, Layer.Hover,
                    1.75f, 800, 5.9f, 195, 1620, 214,
                    "Crosses water and deals 2.8 times normal damage to shields. Send raiders to finish exposed targets.",
                    Arm(ShotKind.Disruptor, Surface, 28, 90, 1.5f, 110));
                d.ClassName = "Shield disruptor";
                d.Vision = 22;
            }
        }
    }
}
