namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void GeuBuggy()
            {
                Gun repeater = Arm(ShotKind.Bolt, Surface, 14, 6, 1, 60, salvo: 3);
                repeater.SalvoDelay = .1f;
                Spec d = Mobile("raider1", "Switchback", Role.Tank, 1, Branch.Land, Layer.Land,
                    1, 105, 8.2f, 32, 140, 38,
                    "Fires three-round bursts on the move. Raid exposed engineers and pull back before armor arrives.",
                    repeater);
                d.ClassName = "4×4 assault buggy";
                d.Vision = 20;
                d.Accel = 16;
                d.Turn = 180;
            }
        }
    }
}
