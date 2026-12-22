namespace Tide
{
    public partial class World
    {
        enum ReservePolicy { Fixed, DefenseFirst, Percentage }

        // Difficulty changes how quickly the planner reacts, how much it
        // remembers and how many operations it coordinates. Times are in ticks.
        readonly struct StrategySkill
        {
            public readonly int Level;
            public int DecisionTicks => Level switch { 0 => 18, 1 => 14, 2 => 11, _ => 9 };
            public int OpeningTicks => 270 - 50 * Level;
            public int MinimumLine => Level switch { 0 => 6, 1 => 4, 2 => 3, _ => 2 };
            public int DetachmentLimit => Level switch { 0 => 0, 1 => 1, 2 => 3, _ => 5 };
            public int ReservePercent => 5 * (Level + 1);
            public int ExpansionLimit => 2 + Level;
            public int RouteTicks => 65 + 35 * (3 - Level);
            public bool Flank => Level >= 2;
            public bool CommanderPush => Level >= 2;
            public bool Snipe => Level == 3;

            public StrategySkill(int level) => Level = level;

            public int MemoryTicks(Spec target)
            {
                int full = target.Building ? 1800 : target.Role == Role.Commander ? 450 : 180;
                return full * (1 + Level) / 4;
            }
        }
    }
}
