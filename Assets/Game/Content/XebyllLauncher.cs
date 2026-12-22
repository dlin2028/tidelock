namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void XebyllLauncher()
            {
                Gun spores = Arm(ShotKind.Rocket, Surface, 91, 350, 5.4f, 60,
                    min: 17, splash: 6.7f, spread: 2.2f, salvo: 3);
                spores.Barrels = 3;
                spores.SalvoDelay = .3f;
                spores.Debuff = Debuff.Corrode;
                spores.Duration = 3;

                Spec d = Mobile("arty3", "Fumarole", Role.Artillery, 3, Branch.Land, Layer.Land,
                    2.5f, 2250, 3.6f, 805, 5750, 820,
                    "Lobs three spore rockets on the move. Their bursts corrode groups of enemies and spare allies.", spores);
                d.ClassName = "Spore launcher";
                d.Vision = 21;
                d.Turn = 90;
            }
        }
    }
}
