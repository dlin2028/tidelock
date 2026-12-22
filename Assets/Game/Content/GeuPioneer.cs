namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void GeuPioneer()
            {
                Gun repeater = Arm(ShotKind.Bolt, Surface, 16, 15, 1.3f, Gun.DirectFireSpeed, salvo: 3);
                repeater.SalvoDelay = .1f;
                Spec d = Mobile("specialist2", "Pioneer", Role.Engineer, 2, Branch.Land, Layer.Land,
                    1.65f, 1050, 4, 210, 1200, 240,
                    "Builds defenses from behind the line and automatically repairs nearby armor. A burst gun covers close approaches. Land only.",
                    repeater);
                d.ClassName = "Combat engineer";
                d.Power = 18;
                d.Reach = 18;
                d.Vision = 20;
                d.Turn = 105;
            }
        }
    }
}
