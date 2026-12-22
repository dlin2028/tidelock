namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void XebyllAmbusher()
            {
                Gun spines = Arm(ShotKind.Bolt, Surface, 15, 495, 5.6f, Gun.DirectFireSpeed, splash: 1.9f);
                spines.Barrels = 3;
                spines.Linked = true;
                spines.Debuff = Debuff.Suppress;
                spines.Duration = 2.5f;

                Spec d = Mobile("specialist2", "Pitfang", Role.Tank, 2, Branch.Land, Layer.Land,
                    1.55f, 980, 4.9f, 198, 1420, 205,
                    "Stop out of combat to burrow. Emerges to fire three spines at close range, slowing enemy reloads.",
                    spines);
                d.ClassName = "Burrowing ambusher";
                d.Vision = 20;
                d.Regen = 2.5f;
            }
        }
    }
}
