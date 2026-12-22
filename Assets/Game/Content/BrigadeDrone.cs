namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void BrigadeDrone()
            {
                Spec d = Airframe("specialist2", "Last Sting", Role.Gunship, 2,
                    1.1f, 180, 22, 82, 950, 102, 125, 7.5f,
                    "Closes to short range and burns itself out in one pulse. The blast hits nearby enemy land units and surface ships.",
                    Arm(ShotKind.Beam, Surface, 8, 1300, 12, 110, splash: 4.1f));
                d.ClassName = "Suicide drone";
                d.Vision = 28;
                d.Accel = 30;
                d.Turn = 260;
            }
        }
    }
}
