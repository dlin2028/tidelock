namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void XebyllGunship()
            {
                Gun quills = Arm(ShotKind.Bolt, Surface, 19, 112, 1.3f, 84, splash: 1.6f, salvo: 4);
                quills.Barrels = 2;
                quills.SalvoDelay = .1f;

                Gun snare = Arm(ShotKind.Beam, Surface, 19, 132, 2, 120);
                snare.Debuff = Debuff.Slow;
                snare.Duration = 1.6f;

                Spec d = Airframe("gunship3", "Basalt Mantis", Role.Gunship, 3,
                    2.45f, 4350, 11.4f, 665, 7800, 665, 260, 9,
                    "Slows surface prey with a beam and fires four quills at close range. Hover clear of fire to regrow armor.",
                    quills, snare);
                d.ClassName = "Armored gunship";
                d.Accel = 8.5f;
                d.Turn = 155;
                d.Vision = 32;
                d.Regen = 17;
            }
        }
    }
}
