using UnityEngine;

namespace Tide
{
    internal readonly struct GroundFrame
    {
        public readonly float Axle, Belt, Length, Deck;

        private GroundFrame(float axle, float belt, float length, float deck)
        {
            Axle = axle;
            Belt = belt;
            Length = length;
            Deck = deck;
        }

        public static GroundFrame For(Role role, int tier, int faction)
        {
            // Xebyll's repair and incubation equipment need very different beds.
            // Keep impacts on the same wheelbase and deck as the rendered hull.
            if (faction == 3)
            {
                switch (role)
                {
                    case Role.Engineer: return tier switch
                    {
                        1 => new GroundFrame(.438f, .111f, 1.01f, .43f),
                        2 => new GroundFrame(.561f, .133f, 1.037f, .49f),
                        _ => new GroundFrame(.604f, .162f, 1.303f, .556f)
                    };
                    case Role.AA: return tier switch
                    {
                        1 => new GroundFrame(.461f, .12f, .952f, .412f),
                        2 => new GroundFrame(.576f, .171f, .97f, .468f),
                        _ => new GroundFrame(.565f, .177f, 1.37f, .514f)
                    };
                    case Role.Artillery: return tier == 1
                        ? new GroundFrame(.408f, .117f, 1.127f, .395f)
                        : new GroundFrame(.591f, .182f, 1.268f, .511f);
                    case Role.Shield: return new GroundFrame(.519f, .129f, 1.106f, .512f);
                    case Role.Jammer: return new GroundFrame(.603f, .164f, 1.078f, .466f);
                    case Role.Tank when tier == 2: return new GroundFrame(.554f, .174f, 1.335f, .483f);
                }
            }
            GroundFrame Frame(float axle, float belt, float length, float deck)
            {
                switch (faction)
                {
                    case 1: return new GroundFrame(axle * .94f, belt * .93f, length * 1.056f, deck * .95f);
                    case 2: return new GroundFrame(axle, belt, length * 1.028f, deck * 1.03f);
                    case 3: return new GroundFrame(axle * 1.052f, belt * 1.043f, length * .958f, deck * 1.084f);
                    default: return new GroundFrame(axle, belt, length, deck);
                }
            }

            switch (role)
            {
                case Role.Scout: return Frame(.429f, .111f, 1.008f, .358f);
                case Role.Engineer: return Frame(.45f + tier * .031f, .138f, 1.03f + tier * .047f, .424f + tier * .022f);
                case Role.Heavy: return tier == 3 ? Frame(.601f, .194f, 1.31f, .492f) : Frame(.543f, .172f, 1.243f, .438f);
                case Role.Artillery: return tier == 1
                    ? Frame(.421f, .126f, 1.115f, .36f)
                    : Frame(.498f, .149f, 1.291f, .431f);
                case Role.AA: return Frame(.431f + tier * .037f, .124f + tier * .016f, 1.01f + .071f * tier, .354f + .027f * tier);
                case Role.Tank: return tier == 2 ? Frame(.491f, .15f, 1.22f, .416f) : Frame(.47f, .144f, 1.135f, .392f);
                default: return Frame(.463f, .14f, 1.076f, .4f);
            }
        }

        public Vector3 Contact(Vector3 local)
        {
            float halfWidth = Axle + Belt * 1.12f;
            float halfLength = Length * .90f;
            float edge = Mathf.Max(Mathf.Abs(local.x) / halfWidth, Mathf.Abs(local.z) / halfLength);
            if (local.y > .93f || edge < .1f)
                return new Vector3(local.x * .67f, Deck + .23f, local.z * .67f);
            return new Vector3(local.x / edge, Deck + .018f, local.z / edge);
        }
    }
}
