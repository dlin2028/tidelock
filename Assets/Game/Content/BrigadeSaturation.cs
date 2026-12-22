namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void BrigadeSaturation()
            {
                Gun rack = Arm(ShotKind.Rocket, Surface, 94, 145, 5.3f, 66, min: 18,
                    splash: 4.6f, spread: 1.1f, salvo: 8, stationary: true, friendlyFire: true);
                rack.Barrels = rack.Salvo;
                rack.SalvoDelay = .1f;

                Spec d = Mobile("arty3", "Rattleback", Role.Artillery, 3, Branch.Land, Layer.Land,
                    2.55f, 2150, 3.9f, 810, 5600, 830,
                    "Stops to fire eight rockets in rapid succession to overwhelm interceptors. Keep allies clear of the barrage.", rack);
                d.ClassName = "Saturation rocket battery";
                d.Vision = 22;
                d.Turn = 95;
            }
        }
    }
}
