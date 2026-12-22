namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void XebyllStrike()
            {
                var cyst = Arm(ShotKind.Bomb, Targets.Surface, 42, 690, 7, 27,
                    splash: 4.2f, spread: .45f, arc: 160);
                cyst.Debuff = Debuff.Corrode;
                cyst.Duration = 3;

                var spines = Arm(ShotKind.Rocket, Targets.Air, 26, 40, 1.5f, 96,
                    splash: .65f, turn: 200, salvo: 2);
                spines.Barrels = 2;
                spines.SalvoDelay = .1f;

                var d = Airframe("strike2", "Gall Shrike", Role.Bomber, 2,
                    1.85f, 890, 25, 215, 2520, 245, 210, 15,
                    "Dives to drop an acid cyst that corrodes enemies for three seconds. A dorsal turret fires paired homing spines at aircraft.",
                    cyst, spines);
                d.ClassName = "Corrosive dive bomber";
                d.Accel = 15.5f;
                d.Turn = 86;
                d.Vision = 32;
                d.Radar = 50;
            }
        }
    }
}
