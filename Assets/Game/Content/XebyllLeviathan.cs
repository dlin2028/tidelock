namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void XebyllLeviathan()
            {
                Gun fangs = Arm(ShotKind.Torpedo, Water, 26, 1008, 2.4f, 38, splash: 2.3f, turn: 155);
                fangs.Barrels = 2;
                fangs.Linked = true;
                fangs.Debuff = Debuff.Corrode;
                fangs.Duration = 2.5f;

                Spec d = Mobile("escort3", "Trenchmaw", Role.Submarine, 3, Branch.Naval, Layer.Sub,
                    4.8f, 8900, 5.9f, 1060, 8800, 1170,
                    "Fires paired corrosive torpedoes at ships and submarines up close. " +
                    "Regrows armor while stationary, starting five seconds after the last hit.", fangs);
                d.ClassName = "Abyssal leviathan";
                d.HullLength = 26;
                d.Radius = d.HullLength * .25f;
                d.CanDive = true;
                d.Accel = d.Speed * .58f;
                d.Turn = 58;
                d.Vision = 32;
                d.WaterVision = 40;
                d.Sonar = 64;
                d.Regen = 95;
            }
        }
    }
}
