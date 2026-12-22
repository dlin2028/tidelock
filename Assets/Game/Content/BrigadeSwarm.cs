namespace Tide
{
    public static partial class Catalog
    {
        private sealed partial class Roster
        {
            private void BrigadeSwarm()
            {
                Spec d = Mobile("raider1", "Springtail", Role.Tank, 1, Branch.Land, Layer.Land,
                    .76f, 90, 8.5f, 27, 125, 33,
                    "Cheap, fragile assault bot. Send a pack past the front line to hunt builders with short-range tracking rockets.",
                    Arm(ShotKind.Rocket, Surface, 13, 12, .8f, 54, turn: 185));
                d.ClassName = "Swarm assault bot";
                d.Vision = 18;
                d.Accel = 23;
                d.Turn = 250;
            }
        }
    }
}
