namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void XebyllBruiser()
            {
                Gun bite = Arm(ShotKind.Tractor, Surface, 5.25f, 684, 1.2f, 100, arc: 100);
                bite.Debuff = Debuff.Slow;
                bite.Duration = 1;

                Spec d = Mobile("assault3", "Riftjaw", Role.Heavy, 3, Branch.Land, Layer.Land,
                    2.65f, 7000, 6.7f, 920, 5900, 900,
                    "Rushes into close range. Its tractor pulse slows prey and pulls lighter units into its jaws. " +
                    "Stop clear of fire for five seconds to regrow armor.", bite);
                d.ClassName = "Melee predator";
                d.Vision = 22;
                d.Turn = 175;
                d.Regen = 68;
            }
        }
    }
}
