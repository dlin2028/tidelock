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
