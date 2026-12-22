namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void BrigadeStriker()
            {
                Gun repeater = Arm(ShotKind.Bolt, Surface, 25, 112, 1.3f, Gun.DirectFireSpeed,
                    splash: 1.15f, salvo: 4, arc: 210);
                repeater.Barrels = 2;
                repeater.SalvoDelay = .1f;

                Gun snare = Arm(ShotKind.Rocket, Surface, 25, 168, 2.4f, 104, splash: 1.8f, turn: 155);
                snare.Barrels = 2;
                snare.Linked = true;
                snare.Debuff = Debuff.Slow;
                snare.Duration = 1.4f;

                Spec d = Mobile("assault3", "Huntsman", Role.Heavy, 3, Branch.Land, Layer.Land,
                    2.45f, 4250, 7.7f, 790, 5320, 785,
                    "Fast walker. Paired rockets slow fleeing surface targets. Face the target to fire four-shot bursts from the twin cannon.",
                    repeater, snare);
                d.ClassName = "Pursuit walker";
                d.Vision = 27;
                d.Turn = 185;
            }
        }
    }
}
