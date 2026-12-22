namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void IskurStrike()
            {
                Spec d = Airframe("strike2", "Reticle", Role.Bomber, 2,
                    1.78f, 880, 30.5f, 225, 2860, 250, 215, 14,
                    "Drops one precision bomb per pass. Aim for stationary targets and keep allies clear of the blast. A nose laser engages aircraft ahead.",
                    Arm(ShotKind.Bomb, Surface, 42, 760, 7, 26, splash: 3.2f, arc: 160, friendlyFire: true),
                    Arm(ShotKind.Beam, Targets.Air, 26, 90, 1.2f, 110, arc: 160));
                d.ClassName = "Precision fighter-bomber";
                d.Accel = 20;
                d.Turn = 88;
                d.Vision = 36;
                d.Radar = 52;
            }
        }
    }
}
