namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void BrigadeGunship()
            {
                Gun cannon = Arm(ShotKind.Bolt, Surface, 28, 138, 1.5f, Gun.DirectFireSpeed, splash: 1.5f);
                cannon.Debuff = Debuff.Suppress;
                cannon.Duration = 1.2f;

                Gun pod = Arm(ShotKind.Rocket, Surface, 28, 96, 2, 94,
                    splash: 1.9f, turn: 145, salvo: 3);
                pod.Barrels = pod.Salvo;
                pod.SalvoDelay = .2f;

                Spec d = Airframe("gunship3", "Dusk Shears", Role.Gunship, 3,
                    2.45f, 3750, 14.5f, 675, 8300, 720, 270, 11,
                    "Evades radar. Its chin cannon slows enemy reloads while two independent pods fire three-rocket bursts at surface targets.",
                    cannon, pod, pod.Copy());
                d.ClassName = "Stealth assault gunship";
                d.Stealth = true;
                d.Vision = 34;
                d.Accel = 10;
                d.Turn = 155;
            }
        }
    }
}
