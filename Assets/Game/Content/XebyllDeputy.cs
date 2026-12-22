namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void XebyllDeputy()
            {
                Gun spines = Arm(ShotKind.Bolt, Surface, 28, 180, 1.6f, Gun.DirectFireSpeed,
                    splash: 3.4f, salvo: 2);
                spines.Barrels = 2;
                spines.SalvoDelay = .2f;
                spines.Debuff = Debuff.Corrode;
                spines.Duration = 3;

                Spec d = Mobile("deputy3", "Cinder Viceroy", Role.Engineer, 3, Branch.Land, Layer.Amphibious,
                    2.45f, 7500, 4.1f, 1400, 9400, 1360,
                    "Builds, repairs and dives. Paired acid spines corrode groups of enemies. " +
                    "Regrows armor while stopped, five seconds after the last hit.", spines);
                d.ClassName = "Brood support commander";
                d.Power = 44;
                d.Reach = 18;
                d.Slots = 3;
                d.CanDive = true;
                d.Vision = 26;
                d.WaterVision = 24;
                d.Turn = 110;
                d.Regen = 52;
            }
        }
    }
}
