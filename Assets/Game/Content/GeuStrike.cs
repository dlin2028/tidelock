namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void GeuStrike()
            {
                Gun bombs = Arm(ShotKind.Bomb, Targets.Surface, 42, 380, 6.8f, 24,
                    splash: 4.6f, spread: .7f, salvo: 2, arc: 160, friendlyFire: true);
                bombs.Barrels = 2;
                bombs.Linked = true;
                bombs.SalvoDelay = .2f;
                Gun missiles = Arm(ShotKind.Rocket, Targets.Air, 25, 72, 1.2f, 92,
                    splash: 1, turn: 190, arc: 130);
                missiles.Barrels = 2;

                Spec d = Airframe("strike2", "Anvil", Role.Bomber, 2, 1.75f, 1050, 26.5f,
                    220, 2640, 245, 220, 13,
                    "Drops two pairs of bombs along a column. Keep allies clear of the pass. Wingtip missiles engage aircraft ahead.",
                    bombs, missiles);
                d.ClassName = "Armored fighter-bomber";
                d.Vision = 32;
                d.Radar = 52;
                d.Accel = 16;
                d.Turn = 80;
            }
        }
    }
}
