namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void IskurLance()
            {
                Gun lance = Arm(ShotKind.Beam, Surface, 98, 180, 4.5f, 110,
                    min: 24, splash: 4.2f, salvo: 6, traverse: 48, stationary: true);
                lance.Sweeping = true;
                lance.SalvoDelay = 3 * World.Dt;
                lance.BeamTicks = 3 * lance.Salvo;

                Spec d = Mobile("arty3", "Heliostat", Role.Artillery, 3, Branch.Land, Layer.Land,
                    2.55f, 2100, 3.4f, 820, 5900, 840,
                    "Stop to fire a sweeping beam across open ground. Scouts extend its reach. Escorts cover its blind spot up close.",
                    lance);
                d.ClassName = "Siege laser";
                d.Vision = 28;
            }
        }
    }
}
