namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void IskurDeputy()
            {
                Spec d = Mobile("deputy3", "Parhelion", Role.Engineer, 3, Branch.Land, Layer.Amphibious,
                    2.2f, 5300, 4.2f, 1400, 10500, 1420,
                    "Shields nearby allies and fires a beam at surface targets. Can dive and build or repair from a distance.",
                    Arm(ShotKind.Beam, Surface, 34, 216, 1.2f, 110));
                d.ClassName = "Shield support commander";
                d.Power = 44;
                d.Reach = 26;
                d.Slots = 3;
                d.CanDive = true;
                d.Vision = 28;
                d.WaterVision = 24;
                d.Turn = 110;
                d.Shield = 3800;
                d.Bubble = 13;
                d.Recharge = 64;
                d.Drain = 55;
            }
        }
    }
}
