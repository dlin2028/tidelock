namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void GeuGunship()
            {
                Gun cannon = Arm(ShotKind.Shell, Surface, 27, 68, .5f, Gun.DirectFireSpeed,
                    splash: 1.4f, arc: 150, traverse: 105);
                cannon.Barrels = 2;
                Spec d = Airframe("gunship3", "Hammerhead", Role.Gunship, 3, 2.45f, 4600, 8.8f,
                    680, 8400, 720, 265, 11,
                    "Two heavy turrets keep up fire on surface targets ahead. A swiveling chin gun covers the flanks. Bring fighter cover.",
                    Arm(ShotKind.Bolt, Surface, 23, 25, .3f, Gun.DirectFireSpeed), cannon, cannon.Copy());
                d.ClassName = "Armored heavy gunship";
                d.Vision = 32;
                d.Accel = 5.6f;
                d.Turn = 115;
            }
        }
    }
}
