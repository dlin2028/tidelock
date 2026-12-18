using UnityEngine;

namespace Tide
{
    public sealed partial class Field
    {
        // Coordinates are fractions of the chart before rotation. The opposite
        // crew gets the same positions turned through 180 degrees.
        static readonly Vector2[] NerisStarts =
        {
            new(.15f, .36f), new(.34f, .31f), new(.11f, .15f), new(.30f, .11f),
            new(.15f, .64f), new(.34f, .69f), new(.11f, .85f), new(.30f, .89f)
        };
        static readonly Vector2[] VelaStarts =
        {
            new(.38f, .375f), new(.285f, .245f), new(.145f, .25f), new(.08f, .38f),
            new(.38f, .625f), new(.285f, .755f), new(.145f, .75f), new(.08f, .62f)
        };
        static readonly Vector2[] KestrelStarts =
        {
            new(.30f, .48f), new(.18f, .29f), new(.18f, .71f), new(.10f, .50f),
            new(.11f, .12f), new(.255f, .12f), new(.11f, .88f), new(.255f, .88f)
        };
        static readonly Vector2[] BastionStarts =
        {
            new(.18f, .32f), new(.18f, .68f), new(.225f, .15f), new(.225f, .85f),
            new(.075f, .245f), new(.075f, .755f), new(.08f, .10f), new(.08f, .90f)
        };
        Vector2[] NavalStarts => kind switch
        {
            MapKind.Neris => NerisStarts,
            MapKind.Vela => VelaStarts,
            MapKind.Kestrel => KestrelStarts,
            _ => BastionStarts
        };

        static readonly Vector2[] NerisCays =
        {
            new(.47f, .14f), new(.53f, .32f), new(.44f, .49f), new(.26f, .50f)
        };
        static readonly Vector2[] VelaCays =
        {
            new(.17f, .075f), new(.48f, .14f), new(.51f, .36f)
        };
        static readonly Vector2[] KestrelCays = { new(.45f, .13f), new(.57f, .30f) };
        static readonly Vector2[] BastionCays = { new(.44f, .49f), new(.36f, .29f) };
        Vector2[] NavalCays => kind switch
        {
            MapKind.Neris => NerisCays,
            MapKind.Vela => VelaCays,
            MapKind.Kestrel => KestrelCays,
            _ => BastionCays
        };

        float NavalTerrain(float dx, float dz, float n, float rough, float plain, float relief)
        {
            float u = Mathf.Abs(dx), v = Mathf.Abs(dz);
            float coast = .035f * n + .012f * rough;
            float bank, ridge = 0;
            switch (kind)
            {
                case MapKind.Neris:
                {
                    // Four small home islands per quadrant, separated by open channels.
                    var p = new Vector2(.5f - u, .5f - v);
                    bank = -1;
                    for (int i = 0; i < 4; i++)
                    {
                        Vector2 delta = p - NerisStarts[i];
                        delta.x *= 1.08f;
                        bank = Mathf.Max(bank, .079f - delta.magnitude);
                    }
                    break;
                }
                case MapKind.Vela:
                {
                    // The breaks in both sides of each ring open its lagoon to the sea.
                    float radius = new Vector2(u - .27f, v * .59f).magnitude;
                    bank = Mathf.Min(.061f - Mathf.Abs(radius - .161f), v - .064f);
                    break;
                }
                case MapKind.Kestrel:
                {
                    // The approach widens inland, leaving one winding dry neck
                    // between two disconnected seas with separate island objectives.
                    float beach = u - .206f + .042f * Mathf.Cos(15 * v);
                    float neck = Mathf.Max(.032f, 10 / Size) + .19f * u
                        - Mathf.Abs(dz - .023f * Mathf.Sin(19 * dx));
                    bank = Mathf.Max(beach, neck);
                    ridge = 17 * Smooth(.32f, .47f, v + n * .06f) * Smooth(.23f, .34f, u);
                    break;
                }
                default: // Bastion
                {
                    // Each sea wall shields a recessed harbor. The only dry
                    // crossings run through the gates at the ends of the wall.
                    float gate = Mathf.Abs(v - .345f);
                    float harbor = 1 - Smooth(.06f, .16f, v);
                    float mainland = u - .185f - .126f * harbor;
                    float road = Mathf.Max(.042f, 11 / Size) - gate;
                    bank = Mathf.Max(mainland, road);
                    float wall = Mathf.Abs(u - .237f + .014f * Mathf.Cos(31 * v) + .024f * n);
                    ridge = 48 * (1 - Smooth(.009f, .052f, wall))
                        * Smooth(.042f, .097f, gate) * Smooth(.09f, .16f, v);
                    break;
                }
            }

            var offset = new Vector2(dx, dz);
            foreach (Vector2 site in NavalCays)
            {
                Vector2 center = site - Vector2.one * .5f;
                float distance = Mathf.Min((offset - center).magnitude, (offset + center).magnitude);
                bank = Mathf.Max(bank, .049f - distance);
            }
            return Shore(bank + coast, -25 + 6 * n, plain + ridge * relief);
        }

        void NavalExpansions(Spec extractor)
        {
            foreach (Vector2 site in NavalCays)
                PlaceLocalDeposit(PlanetPoint(site), 0, 0, DepositKind.Mass, extractor, true);

            // Put resources at both approaches to the contested land crossings.
            if (kind == MapKind.Kestrel)
                PlaceLocalDeposit(PlanetPoint(new Vector2(.425f, .477f)), 0, 0, DepositKind.Mass, extractor, true);
            if (kind == MapKind.Bastion)
            {
                PlaceLocalDeposit(PlanetPoint(new Vector2(.35f, .155f)), 0, 0, DepositKind.Mass, extractor, true);
                PlaceLocalDeposit(PlanetPoint(new Vector2(.35f, .845f)), 0, 0, DepositKind.Mass, extractor, true);
            }
        }
    }
}
