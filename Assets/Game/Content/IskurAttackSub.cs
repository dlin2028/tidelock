namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void IskurAttackSub()
            {
                Gun pair = Arm(ShotKind.Torpedo, Water, 55, 700, 3.5f, 39, turn: 155);
                pair.Barrels = 2;
                pair.Linked = true;
                Spec d = Mobile("escort3", "Deep Focus", Role.Submarine, 3, Branch.Naval, Layer.Sub,
                    4.1f, 4900, 5.7f, 960, 8600, 1050,
                    "Wide sonar coverage helps hunt submarines. Twin tubes fire together at ships or subs. A faster center tube tracks only submerged targets.",
                    pair, Arm(ShotKind.Torpedo, Targets.Sub, 55, 420, 2.8f, 48, turn: 190));
                d.ClassName = "Precision attack submarine";
                d.HullLength = 26;
                d.Radius = d.HullLength * .25f;
                d.CanDive = true;
                d.Accel = d.Speed * .58f;
                d.Turn = 66;
                d.Vision = 32;
                d.WaterVision = 52;
                d.Sonar = 96;
            }
        }
    }
}
