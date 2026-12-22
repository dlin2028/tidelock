namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void XebyllHunter()
            {
                Gun spines = Arm(ShotKind.Bolt, Surface, 13, 7, 1.2f, 72, salvo: 3);
                spines.SalvoDelay = .1f;
                Spec d = Mobile("raider1", "Slag Mite", Role.Tank, 1, Branch.Land, Layer.Land,
                    .97f, 100, 8.3f, 31, 145, 38,
                    "Fast raider. Fires three spines at close range. Regrows armor while stopped, five seconds after the last hit.",
                    spines);
                d.ClassName = "Pack hunter";
                d.Accel = 18;
                d.Turn = 215;
                d.Vision = 20;
                d.Regen = 3.5f;
            }
        }
    }
}
