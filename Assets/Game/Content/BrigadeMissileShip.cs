namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void BrigadeMissileShip()
            {
                Gun rack = Arm(ShotKind.Rocket, Surface, 156, 320, 6.6f, 105, min: 30,
                    splash: 5.4f, spread: 1.1f, salvo: 8, traverse: 72, friendlyFire: true);
                rack.HighArc = true;
                rack.Barrels = rack.Salvo;
                rack.SalvoDelay = .2f;

                Spec d = Ship("escort3", "Cloudburst", Role.Cruiser, 3, 3.9f, 12500, 4.25f,
                    1000, 8350, 1050,
                    "Lobs eight rockets in succession over coastal defenses. Use a spotter at long range and keep allies clear of the barrage.", rack);
                d.ClassName = "Missile ship";
                d.HullLength = 15.6f;
                d.Radius = d.HullLength * .25f;
                d.Vision = 40;
                d.Radar = 72;
                d.Sonar = 20;
                d.WaterVision = 32;
            }
        }
    }
}
