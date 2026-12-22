namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void BrigadeStrike()
            {
                Gun bomb = Arm(ShotKind.Bomb, Targets.Surface, 42, 720, 7, 30,
                    splash: 4.3f, spread: .55f, arc: 160, friendlyFire: true);
                Gun seekers = Arm(ShotKind.Rocket, Targets.Air, 24, 63, 1.5f, 96, turn: 205);
                seekers.Barrels = 2;

                Spec d = Airframe("strike2", "Slipstitch", Role.Bomber, 2, 1.72f, 790, 35,
                    225, 2630, 246, 215, 13,
                    "Slips past radar to drop a single bomb at speed. A rotating missile rack covers the escape. Keep allies clear of the blast.",
                    bomb, seekers);
                d.ClassName = "Stealth fighter-bomber";
                d.Stealth = true;
                d.Vision = 32;
                d.Radar = 52;
                d.Accel = 24;
                d.Turn = 92;
            }
        }
    }
}
