namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void BrigadeDeputy()
            {
                Gun launcher = Arm(ShotKind.Rocket, Surface, 29, 126, 1.5f, 86,
                    splash: 2.1f, turn: 130, salvo: 3);
                launcher.Barrels = 3;
                launcher.SalvoDelay = .2f;

                Spec d = Mobile("deputy3", "Veil Warden", Role.Engineer, 3, Branch.Land, Layer.Amphibious,
                    2.25f, 6300, 5.1f, 1400, 10000, 1400,
                    "Builds and dives. A powered field hides nearby allies from radar and sonar. " +
                    "Fires three tracking rockets at surface targets.", launcher);
                d.ClassName = "Recon support commander";
                d.Power = 44;
                d.Reach = 18;
                d.Slots = 3;
                d.CanDive = true;
                d.Turn = 120;
                d.Vision = 32;
                d.WaterVision = 24;
                d.Radar = 64;
                d.Sonar = 48;
                d.Stealth = true;
                d.Veil = 16;
                d.Drain = 26;
            }
        }
    }
}
