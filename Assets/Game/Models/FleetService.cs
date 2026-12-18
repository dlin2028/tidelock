using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // The mounting face follows the hull. The equipment attached to it
        // uses metre dimensions even on a widened, flattened or lengthened hull.
        static void ServiceDecks(Design design, Spec d, Forge b, Finish f, int side, float wall,
            float aft, float fore, float bottom, int levels)
        {
            float metre = .1f / ScaleOf(d);
            float x = metre / design.Profile.x, y = metre / design.Profile.y, z = metre / design.Profile.z;
            float X(float depth) => side * (wall + depth * x);
            float half = (fore - aft) * .5f, mid = aft + half;
            float storey = 3.35f * y, roof = bottom + storey * levels;
            float h = HandrailMetres * y;
            int bays = Mathf.Clamp(Mathf.FloorToInt(2 * half / (10 * z)), 1, 6);
            float pitch = 2 * half / bays;

            // Inset pressure wall, floor beams, and the connecting spine that
            // carries the load back into the armored hull behind the wall.
            b.Box(X(-1.12f), mid, 1.18f * x, half, bottom - .62f * y, roof, Joint);
            b.Box(X(-.87f), mid, 1.33f * x, half, roof - .27f * y, roof, f.Plate);
            for (int i = 0; i <= bays; ++i)
                b.Box(X(.21f), aft + i * pitch, .2f * x, .16f * z, bottom - .32f * y, roof, f.Edge);
            for (int floor = 0; floor < levels; ++floor)
            {
                float deck = bottom + floor * storey;
                b.Box(X(.68f), mid, 1.16f * x, half, deck - .29f * y, deck, Steel);
                b.Box(X(1.83f), mid, .05f * x, half, deck, deck + .15f * y, floor == 0 ? Warning : f.Edge);
                GeuCatwalk(b, X(1.77f), aft, fore, deck, h);
                for (int i = 0; i < bays; ++i)
                {
                    float center = aft + (i + .5f) * pitch;
                    bool entry = i == 0 || i == bays - 1 || (floor + i) % 3 == 0;
                    if (entry)
                    {
                        float door = center - Mathf.Min(pitch * .24f, 1.86f * z);
                        float top = deck + DoorMetres * y;
                        b.Box(X(.14f), door, .095f * x, .68f * z, deck, top + .16f * y, Dark);
                        b.Box(X(.25f), door, .074f * x, .54f * z, deck, top, f.Plate);
                        b.Box(X(.33f), door, .031f * x, .33f * z, top - .83f * y, top - .32f * y, Glass);
                        b.Box(X(.4f), door, .083f * x, .62f * z, top + .12f * y, top + .26f * y, Warning);
                        b.Box(X(.25f), center + pitch * .165f, .083f * x, .155f * pitch,
                            deck + y, deck + 2.16f * y, Glass);
                        b.Box(X(.16f), center + pitch * .165f, .068f * x, .17f * pitch,
                            deck + .85f * y, deck + 2.29f * y, f.Edge);
                        continue;
                    }

                    // Exposed coolant manifolds between the armored uprights.
                    for (int line = 0; line < 3; ++line)
                    {
                        float level = deck + y * (1.52f + line * .47f);
                        b.Tube(V(X(.21f), level, center - pitch * .5f),
                            V(X(.21f), level, center + pitch * .5f), .14f * y, .14f * y,
                            line == 1 ? f.Conduit : Steel, 6);
                    }
                    for (int j = -1; j <= 1; j += 2)
                    {
                        float pipe = center + j * pitch * .29f;
                        b.Post(X(.35f), pipe, deck, deck + 2.82f * y, .31f * y, f.Edge);
                        b.Box(X(.39f), pipe, .31f * x, .38f * z, deck + 2 * y, deck + 2.36f * y, f.Stripe);
                    }
                }
            }

            // Ladder runs on the outside of the deck edge up to a gasketed hatch.
            float at = aft + 1.14f * z;
            for (int s = -1; s <= 1; s += 2)
                b.Box(X(2.06f), at + s * .34f * z, .055f * x, .055f * z,
                    bottom - .28f * y, roof + h, Warning);
            int steps = Mathf.CeilToInt((roof - bottom) / (.32f * y));
            for (int i = 0; i <= steps; ++i)
            {
                float level = Mathf.Lerp(bottom, roof, (float)i / steps);
                b.Box(X(2.06f), at, .044f * x, .34f * z, level - .04f * y, level + .04f * y, Steel);
            }
            for (int i = 0; i <= levels; ++i)
            {
                float level = bottom + i * storey;
                b.Box(X(1.11f), at, 1.01f * x, .61f * z, level - .23f * y, level - .08f * y, Joint);
            }
            b.Box(X(-.56f), at, .71f * x, .64f * z, roof, roof + .12f * y, Dark);
            b.Box(X(-.56f), at, .62f * x, .57f * z, roof + .12f * y, roof + .21f * y, f.Edge);
            b.Box(X(-.56f), at, .22f * x, .063f * z, roof + .21f * y, roof + .32f * y, Steel);
        }
    }
}
