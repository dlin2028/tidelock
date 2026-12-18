using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        static void GeneratorOutfit(Spec d, Forge b, Finish f)
        {
            // Place the step-up transformer between the cooling arms, outside the rotor.
            // The third Spindle has a tall feed bushing on the forward apron.
            float side = f.Faction == 2 || (f.Faction == 1 && d.Tier < 3) ? 1f : -1f;
            float z = side * .961f;
            float lid = .322f + d.Tier * .082f;
            float pitch = .108f + d.Tier * .017f;
            float width = pitch + .072f;
            b.Hull(Chamfer, 0, side * .882f, width + .043f, .242f, -.068f, .123f, Joint, Steel);
            b.Hull(Chamfer, 0, z, width, .114f, .117f, lid, f.Plate, Steel);
            b.Hull(Chamfer, 0, z, width + .016f, .126f, lid - .027f, lid, Steel, f.Edge);

            // Oil radiator fins run between two header pipes on the outward face.
            float face = z + side * .126f;
            for (int i = -3 - d.Tier; i <= 3 + d.Tier; i++)
                b.Box(i * .032f, face, .008f, .043f, .173f, lid - .068f, Steel);
            for (int i = 0; i < 2; i++)
            {
                float y = i == 0 ? .183f : lid - .078f;
                b.Tube(V(-width, y, face), V(width, y, face), .023f, .023f, Joint, 8);
            }

            // Three phase leads loop back to the stator through ribbed insulators.
            for (int phase = -1; phase <= 1; phase++)
            {
                float x = phase * pitch;
                float terminal = lid + .132f + d.Tier * .033f;
                b.Post(x, z, lid, terminal, .024f, f.Carbon);
                for (int i = 0; i < 2 + d.Tier; i++)
                {
                    float y = lid + .027f + .033f * i;
                    b.Tube(V(x, y, z), V(x, y + .019f, z), .047f, .031f, f.Edge, 8);
                }
                b.Post(x, z, terminal - .035f, terminal, .033f, f.Stripe);
                Vector3 elbow = V(x, terminal + .076f, side * .842f);
                b.Tube(V(x, terminal - .012f, z), elbow, .016f, .016f, Dark, 6);
                b.Tube(elbow, V(x, terminal - .063f, side * .18f), .016f, .016f, Dark, 6);
            }
        }

        static void HydroOutfit(Forge b, Finish f)
        {
            // Surge vessels on the return lines, behind the fan drives and clear of the intake.
            int sides = f.Faction == 1 ? 6 : 12;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .276f;
                const float z = -.844f;
                float shoulder = f.Faction == 3 ? .649f + s * .093f : .59f;
                Vector3 seat = V(x, .241f, z);
                Vector3 tee = V(s * .435f, .328f, -.51f);
                b.Tube(tee, seat, .068f, .068f, Steel);
                b.Tube(Vector3.Lerp(tee, seat, .55f), Vector3.Lerp(tee, seat, .65f),
                    .085f, .085f, Joint, 8, f.Edge);

                b.Post(x, z, .045f, .177f, .138f, Joint);
                b.Tube(V(x, .171f, z), V(x, shoulder, z), .114f, .114f, f.Plate, sides);
                b.Tube(V(x, shoulder, z), V(x, shoulder + .083f, z), .114f, .051f, f.Edge, sides, Steel);
                b.Post(x, z, shoulder + .078f, shoulder + .114f, .038f, Warning);
                for (int i = 0; i < 2; i++)
                {
                    float y = i == 0 ? .291f : shoulder - .06f;
                    b.Tube(V(x, y, z), V(x, y + .039f, z), .124f, .124f, Steel, sides, Joint);
                }

                // Sight glass with a protective channel and a visible fill line.
                b.Box(x, z - .112f, .039f, .015f, .324f, shoulder - .049f, Dark);
                b.Box(x, z - .13f, .017f, .009f, .336f, shoulder - .123f, f.Core);
            }
        }

        static void ExtractorOutfit(Spec d, Forge b, Finish f)
        {
            // Slurry cyclones flank the forward brace. The wider jaw roots on
            // the Ore Maw leave a narrower gap for the separator bank.
            float spacing = f.Faction switch
            {
                0 => .321f,
                1 => .236f,
                2 => .276f,
                _ => .187f
            };
            float top = .46f + .119f * d.Tier;
            float radius = f.Faction == 3 ? .087f : .106f;
            b.Box(0, .849f, spacing + .076f, .129f, .084f, .178f, Joint);
            b.Post(0, .735f, .171f, top + .118f, .074f, f.Carbon);
            b.Post(0, .735f, top + .049f, top + .134f, .088f, f.Edge);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * spacing;
                Vector3 Bowl(float y) => V(x, y, .926f);
                // Underflow drains into the collection shoe beneath the cone.
                b.Tube(Bowl(.172f), Bowl(.252f), .044f, .044f, Steel);
                b.Tube(Bowl(.238f), Bowl(top - .142f), .042f, radius, f.Plate, 10);
                b.Tube(Bowl(top - .145f), Bowl(top), radius, radius, f.Edge, 10, Joint);
                b.Tube(Bowl(top - .151f), Bowl(top - .116f), radius + .012f, radius + .012f, f.Stripe, 10);
                b.Tube(Bowl(top - .022f), Bowl(top + .012f), radius + .009f, radius + .009f, Steel, 10, Dark);

                // Tangential feed from the leg and a separate overflow return.
                Vector3 inlet = V(x + s * radius * .63f, top - .073f, .885f);
                Vector3 bend = V(inlet.x, inlet.y, .641f);
                b.Tube(V(.062f * s, .28f, .613f), bend, .042f, .042f, Joint);
                b.Tube(bend, inlet, .042f, .042f, f.Conduit);
                b.Tube(Bowl(top), Bowl(top + .091f), .047f, .047f, Steel);
                b.Tube(Bowl(top + .077f), V(.04f * s, top + .077f, .735f), .039f, .039f, f.Conduit);
                if (d.Tier == 3)
                    b.Tube(Bowl(.349f), Bowl(.396f), .073f, .078f, Warning, 10);
            }
        }

        static void FabricatorOutfit(Spec d, Forge b, Finish f)
        {
            // The rear manifolds supply the press without crossing the die or the outfeed.
            bool tandem = d.Tier == 3;
            float crown = tandem ? .946f : .792f;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * (tandem ? .437f : .332f);
                float span = tandem ? .242f : .143f;
                b.Hull(Chamfer, x, -.694f, span, .207f, .104f, .314f, f.Plate, Steel);
                b.Box(x, -.769f, span, .125f, .306f, .377f, Joint);
                for (int i = 0; i < (tandem ? 2 : 1); i++)
                {
                    float tank = s * (.332f + .21f * i);
                    b.Post(tank, -.769f, .364f, crown, .094f, f.Edge);
                    b.Tube(V(tank, crown, -.769f), V(tank, crown + .068f, -.769f),
                        .094f, .039f, f.Edge, 10, Steel);
                    b.Post(tank, -.769f, crown + .065f, crown + .104f, .032f, f.Stripe);
                    for (int j = 0; j < 2; j++)
                    {
                        float y = j == 0 ? .447f : crown - .083f;
                        b.Post(tank, -.769f, y, y + .039f, .101f, j == 0 ? Steel : f.Stripe);
                    }
                }

                // Return line runs beside the exhaust stack. Gauge faces the service aisle.
                Vector3 elbow = V(s * .332f, crown - .167f, -.586f);
                b.Tube(V(s * .332f, .293f, -.586f), elbow, .034f, .034f, Steel);
                b.Tube(elbow, V(s * .419f, elbow.y, -.392f), .034f, .034f, Steel);
                b.Tube(V(x, .327f, -.878f), V(x, .327f, -.938f), .074f, .074f, Dark, 12, Piston);
                b.Tube(V(x, .327f, -.94f), V(x + s * .032f, .366f, -.94f), .011f, .006f, Hot, 5);
            }
        }

        static void MassStorageOutfit(Forge b, Finish f)
        {
            // Each square bin has a removable lid. The lifting jaws seat under
            // the outboard rail, leaving the chevrons and central fan clear.
            for (int side = -1; side <= 1; side += 2)
            for (int row = -1; row <= 1; row += 2)
            {
                float x = side * .377f, z = row * .377f;
                float rail = x + side * .173f;
                b.Tube(V(rail, .662f, z - .125f), V(rail, .662f, z + .125f),
                    .017f, .017f, Steel, 8, f.Edge);
                for (int end = -1; end <= 1; end += 2)
                {
                    float foot = z + end * .101f;
                    b.Box(rail, foot, .029f, .021f, .608f, .673f, f.Plate);
                    b.Box(rail, foot, .021f, .015f, .672f, .681f, f.Stripe);
                }

                // A quarter-turn cam on the opposite lip locks the lid down.
                float pivot = x - side * .165f;
                b.Post(pivot, z, .621f, .658f, .044f, Joint);
                b.Box(pivot - side * .026f, z, .058f, .021f, .653f, .675f, f.Badge);
                b.Post(pivot, z, .674f, .686f, .017f, Steel);
                b.Box(pivot - side * .071f, z, .014f, .024f, .626f, .68f, f.Stripe);
                b.Box(pivot - side * .071f, z, .021f, .036f, .496f, .632f, Joint);
            }
        }

        static void EnergyStorageOutfit(Spec d, Forge b, Finish f)
        {
            bool tidal = d.Layer == Layer.Sub;
            for (int i = 0; i < 3; i++)
            {
                Quaternion turn = Quaternion.Euler(0, (tidal ? 90 : 60) + i * 120, 0);
                Vector3 At(float x, float y, float z) => turn * V(x, y, z);

                if (tidal)
                {
                    // Oil compensators on alternate pressure vessels, clear of the rotor.
                    Vector3 foot = At(-.137f, .358f, .644f);
                    Vector3 cap = At(-.137f, .652f, .644f);
                    b.Tube(foot, cap - Vector3.up * .03f, .062f, .062f, f.Carbon, 8, f.Edge);
                    for (int j = 0; j < 4; j++)
                    {
                        Vector3 ring = foot + Vector3.up * (.107f + j * .038f);
                        b.Tube(ring, ring + Vector3.up * .019f, .079f, .071f, Steel, 8);
                    }
                    b.Tube(cap - Vector3.up * .035f, cap, .084f, .08f, f.Plate, 8, f.Stripe);
                    Vector3 elbow = At(-.137f, .694f, .644f);
                    b.Tube(cap, elbow, .025f, .025f, Piston, 6);
                    b.Tube(elbow, At(-.038f, .466f, .559f), .019f, .019f, FieldRubber, 6);
                    continue;
                }

                // A fused discharge resistor bridges each terminal and its grounded case.
                Vector3 lower = At(.264f, .47f, .649f);
                Vector3 upper = At(.264f, .89f, .649f);
                b.Tube(At(.184f, .47f, .616f), lower, .043f, .043f, Steel, 8);
                b.Tube(lower, upper - Vector3.up * .044f, .035f, .035f, f.Edge, 8);
                for (int j = 0; j < 5; j++)
                {
                    Vector3 fin = lower + Vector3.up * (.045f + j * .045f);
                    b.Tube(fin, fin + Vector3.up * .022f, .067f, .055f, f.Carbon, 8, Steel);
                }
                b.Tube(At(.264f, .759f, .649f), upper, .049f, .049f, Warning, 8, Joint);
                Vector3 bend = At(.163f, .937f, .603f);
                b.Tube(upper, bend, .017f, .017f, Piston, 6);
                b.Tube(bend, At(0, .836f, .533f), .017f, .017f, Piston, 6);
            }
        }

        static void FactoryOutfit(Spec d, Forge b, Finish f)
        {
            // Fit the ends of the fixed decks outside the moving tools and gates.
            for (int side = -1; side <= 1; side += 2)
            {
                switch (d.Factory)
                {
                    case Branch.Land:
                        // Opposing light curtains guard the ramp exit.
                        float post = side * .545f;
                        b.Hull(Chamfer, post, .917f, .062f, .048f, .115f, .229f, Joint, Steel);
                        b.Box(post, .917f, .029f, .026f, .228f, .437f, f.Plate);
                        b.Box(post - side * .028f, .917f, .006f, .021f, .244f, .424f, Dark);
                        for (int i = 0; i < 4; ++i)
                        {
                            float y = .256f + i * .05f;
                            b.Box(post - side * .035f, .917f, .004f, .012f, y, y + .012f, f.Core);
                            b.Box(post, .944f, .026f, .003f, y, y + .018f, Warning);
                        }
                        b.Post(post, .917f, .436f, .45f, .034f, Joint);
                        b.Post(post, .917f, .45f, .484f, .023f, Hot);
                        break;

                    case Branch.Air:
                        // Hooded threshold lamps face approaching aircraft.
                        float bank = side * .475f;
                        b.Box(bank, .905f, .107f, .032f, .179f, .236f, Steel);
                        for (int i = 0; i < 3; ++i)
                        {
                            float x = bank + side * (i - 1) * .071f;
                            b.Post(x, .905f, .235f, .277f, .012f, Joint);
                            b.Box(x, .905f, .031f, .033f, .266f, .307f, Warning);
                            b.Box(x, .939f, .028f, .004f, .269f, .306f, Dark);
                            b.Box(x, .944f, .021f, .002f, .276f, .294f, Lamp);
                            b.Box(x, .919f, .033f, .04f, .306f, .313f, f.Edge);
                        }
                        break;

                    case Branch.Naval:
                        // Twin mooring bitts and a rubber fender on each pier nose.
                        float pier = side * .69f;
                        b.Hull(Chamfer, pier, 1.029f, .119f, .064f, .091f, .219f, Joint, Steel);
                        for (int i = -1; i <= 1; i += 2)
                        {
                            float x = pier + i * .059f;
                            b.Post(x, 1.029f, .218f, .233f, .047f, Dark);
                            b.Post(x, 1.029f, .232f, .303f, .032f, Joint);
                            b.Post(x, 1.029f, .302f, .32f, .044f, Warning);
                            b.Box(x, 1.143f, .018f, .049f, .012f, .121f, Steel);
                        }
                        b.Tube(V(pier - .106f, .066f, 1.18f), V(pier + .106f, .066f, 1.18f),
                            .047f, .047f, Dark, 10, Joint);
                        break;
                }
            }
        }

        static void StationOutfit(Spec d, Forge b, Finish f)
        {
            // Front-loading welding wire reels sit between the two arm supply ducts.
            // The third arm gets its own feed on the same spindle.
            const float y = .464f, z = .717f;
            Vector3 Axle(float x) => V(x, y, z);
            b.Hull(Chamfer, 0, .662f, .265f, .151f, .114f, .237f, Joint, f.Plate);
            b.Tube(Axle(-.266f), Axle(.266f), .033f, .033f, Steel, 8, Warning);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .224f;
                b.Tube(V(x, .22f, .593f), Axle(x), .041f, .03f, f.Edge, 6);
                b.Tube(V(x, .22f, .776f), Axle(x), .036f, .03f, Steel, 6);
                b.Tube(Axle(x - .029f), Axle(x + .029f), .061f, .061f, Joint, 10);
            }

            float pitch = .378f / d.Tier;
            for (int i = 0; i < d.Tier; i++)
            {
                float x = (i - (d.Tier - 1) * .5f) * pitch;
                float half = pitch * .5f - .013f;
                b.Tube(Axle(x - half), Axle(x + half), .099f, .099f, Warning, 12);
                for (int s = -1; s <= 1; s += 2)
                {
                    float rim = x + s * half;
                    b.Tube(Axle(rim - .009f), Axle(rim + .009f), .126f, .126f, f.Edge, 12, f.Plate);
                }
                b.Tube(V(x, y + .096f, z), V(x, .562f, .482f), .012f, .012f, Steel, 6);
                b.Box(x, .493f, .041f, .078f, .341f, .578f, Joint);
                b.Box(x, .541f, .026f, .013f, .577f, .585f, f.Stripe);
            }
        }

        static void StagingOutfit(Spec d, Forge b, Finish f)
        {
            // The windsock sits on a swivel bracket behind the port obstruction light.
            bool twin = d.Tier == 2;
            float height = twin ? 1.246f : 1.024f;
            const float x = -.724f;
            const float z = -.593f;
            b.Post(x, z, .55f, .626f, .039f, Joint);
            b.Post(x, z, .621f, height, .014f, Steel);
            b.Post(x, z, height - .057f, height + .024f, .024f, f.Edge);
            Vector3 pivot = V(x, height, z);
            Vector3 Sleeve(float t) => pivot + V(-.076f * t, -.124f * t * t, .107f + .434f * t);
            for (int s = -1; s <= 1; s += 2)
                b.Tube(pivot, Sleeve(0) + Vector3.up * (.071f * s), .007f, .007f, Steel, 5);
            for (int i = 0; i < 5; i++)
            {
                float radius = .076f - i * .009f;
                b.Tube(Sleeve(i * .2f), Sleeve((i + 1) * .2f), radius, radius - .009f,
                    i % 2 == 0 ? Warning : f.Badge, 10, Dark);
            }

            // Recessed lashing bars sit between the wheel guides and edge lights.
            float deck = twin ? .248f : .213f;
            for (int lane = 0; lane < (twin ? 2 : 1); lane++)
            {
                float center = twin ? (lane == 0 ? -.324f : .324f) : 0;
                for (int side = -1; side <= 1; side += 2)
                for (int j = -2; j < 2; j++)
                {
                    float px = center + side * (twin ? .184f : .408f);
                    float pz = twin ? .052f + (j + .5f) * .185f : (j + .5f) * .192f;
                    b.Post(px, pz, deck - .004f, deck + .005f, .031f, Steel);
                    b.Post(px, pz, deck + .004f, deck + .006f, .023f, Dark);
                    b.Box(px, pz, .024f, .005f, deck + .005f, deck + .01f, f.Edge);
                }
            }
        }
    }
}
