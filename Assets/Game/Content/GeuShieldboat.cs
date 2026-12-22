namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void GeuShieldboat()
            {
                Spec d = Ship("escort3", "Leeward", Role.Shield, 3, 3.8f, 6200, 4.9f, 740, 7200, 940,
                    "Shields nearby ships while powered. Twin bow guns engage surface threats and the stern launcher targets aircraft.",
                    Arm(ShotKind.Bolt, Surface, 38, 44, .8f, Gun.DirectFireSpeed, splash: .9f),
                    Arm(ShotKind.Rocket, Targets.Air, 44, 78, 1.8f, 108, splash: 1.6f, turn: 160, salvo: 2));
                d.ClassName = "Fleet shield catamaran";
                d.HullLength = 11;
                d.Radius = d.HullLength * .25f;
                d.Vision = 40;
                d.WaterVision = 24;
                d.Radar = 58;
                d.Sonar = 24;
                d.Shield = 11000;
                d.Bubble = 19;
                d.Recharge = 116;
                d.Drain = 115;
                d.Guns[0].Barrels = 2;
                d.Guns[1].Barrels = 2;
                d.Guns[1].Bearing = 180;
            }
        }
    }
}
