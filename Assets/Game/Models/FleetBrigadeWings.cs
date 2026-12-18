using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private readonly partial struct Beetle
        {
            // Unclassified frames already have wings or lift fans. Fit the
            // same vented service panels as the fleet's purpose-built craft.
            public void Air(Role role, int tier)
            {
                bool lift = role is Role.Transport or Role.Gunship or Role.FlyingCarrier;
                float x = lift ? .219f : role == Role.Scout ? .073f : .139f;
                float y = lift ? .205f : role == Role.Scout ? .086f : .137f;
                float w = lift ? .106f : role == Role.Scout ? .042f : .068f;
                BrigadeCooler(b, f, side, V(x, y, .243f), V(x + w, y + .019f * tier, -.692f), w);
            }

            // Side floats for stationary infrastructure.
            void Float(float x, float z, float reach, float width)
            {
                b.Loft(x * side, f.Carbon, f.Plate, .64f,
                    (z - reach, .034f, width * .37f, .067f), (z - .47f * reach, .032f, width, .116f),
                    (z + .34f * reach, .024f, .93f * width, .101f), (z + reach, .067f, .085f * width, .027f));
                Case(V(x, .153f, z - reach * .76f), V(x, .087f, z + .97f * reach), width, .076f);
            }

            // Legacy and unclassified vessels already have complete hulls,
            // working decks and control surfaces from Ship or Diver.
            public void Sea(Role role, int tier, float length)
            {
                if (role is Role.Submarine or Role.MissileSub)
                {
                    float x = .096f + .033f * tier;
                    b.Loft(side * x, Joint, f.Plate, .69f,
                        (-.693f, 0, .011f, .018f), (-.48f, 0, .064f, .069f),
                        (.416f, 0, .064f, .069f), (.696f, 0, .011f, .018f));
                    return;
                }
                BrigadeWaterjet(b, side * .084f, -.012f, -length, .071f);
            }
        }
    }
}
