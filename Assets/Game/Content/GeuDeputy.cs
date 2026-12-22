namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void GeuDeputy()
            {
                Gun repeater = Arm(ShotKind.Bolt, Surface, 26, 105, 1.2f, Gun.DirectFireSpeed,
                    splash: 1.5f, salvo: 2);
                repeater.Barrels = 2;
                repeater.SalvoDelay = .2f;
                Gun missiles = Arm(ShotKind.Rocket, Targets.Air, 32, 55, 2, 105, turn: 155, salvo: 2);
                missiles.Barrels = 2;
                missiles.SalvoDelay = .2f;

                Spec d = Mobile("deputy3", "Stevedore", Role.Engineer, 3, Branch.Land, Layer.Amphibious,
                    2.25f, 8200, 4.1f, 1400, 9600, 1380,
                    "Builds under fire and dives to cross water. Automatically repairs nearby armor on land and ships at sea. Shoulder missiles deter aircraft.",
                    repeater, missiles);
                d.ClassName = "Armored support commander";
                d.Power = 52;
                d.Reach = 19;
                d.Vision = 26;
                d.WaterVision = 24;
                d.Turn = 110;
                d.CanDive = true;
                d.Slots = 3;
            }
        }
    }
}
