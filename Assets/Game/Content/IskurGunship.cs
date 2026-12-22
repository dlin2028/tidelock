namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void IskurGunship()
            {
                Gun laser = Arm(ShotKind.Beam, Surface, 29, 350 * World.Dt, World.Dt, 110);
                laser.Sweeping = true;
                laser.BeamTicks = int.MaxValue;

                Spec d = Airframe("gunship3", "Burning Glass", Role.Gunship, 3,
                    2.48f, 3900, 10.2f, 665, 8150, 680, 280, 12,
                    "Holds a continuous beam on a single surface target. Escort it with fighters to keep it over the battle.",
                    laser);
                d.ClassName = "Heavy beam gunship";
                d.Accel = 6.8f;
                d.Turn = 132;
                d.Vision = 36;
            }
        }
    }
}
