using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        static void FighterOutfit(Spec d, Forge b, Finish f)
        {
            // Leading-edge missile warning receivers sit inboard of the tip
            // equipment. Keep the dispenser behind each eye ahead of the hinge.
            Vector3 seat = (d.Faction, d.Tier) switch
            {
                (0, 1) => V(.678f, .037f, .029f),
                (0, 2) => V(.843f, .068f, .143f),
                (0, _) => V(.791f, .031f, -.008f),
                (1, 1) => V(.726f, .035f, -.019f),
                (1, _) => V(.874f, .026f, .132f),
                (2, 1) => V(.714f, .027f, -.069f),
                (2, 2) => V(.891f, .039f, .144f),
                (2, _) => V(.834f, .014f, -.132f),
                (3, 1) => V(.709f, .055f, -.145f),
                _ => V(.832f, .055f, -.285f)
            };
            Alloy rim = d.Faction == 3 ? FieldBronze : Steel;
            int rows = d.Tier + 1;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * seat.x, y = seat.y + .035f, z = seat.z;
                float tail = z - .128f - rows * .034f;
                b.Loft(x, f.Carbon, f.Plate, .6f,
                    (tail, seat.y, .009f, .01f),
                    (tail + .082f, y, .054f, .05f),
                    (z + .038f, y, .057f, .051f),
                    (z + .11f, y, .038f, .036f));
                Vector3 eye = V(x, y, z + .103f);
                Vector3 axis = V(side * .31f, .12f, .94f);
                b.Tube(eye, eye + axis * .023f, .04f, .034f, rim, 10, Dark);
                b.Tube(eye + axis * .022f, eye + axis * .039f, .028f, .019f, Glass, 10, FieldGlass);
                b.Box(x, z + .016f, .039f, .012f, y + .041f, y + .054f, f.Stripe);

                // Replaceable twin-column flare magazine with dark cartridge caps.
                float half = rows * .017f;
                b.Box(x, z - .035f - half, .039f, half + .005f, y + .032f, y + .055f, rim);
                for (int row = 0; row < rows; row++)
                for (int col = -1; col <= 1; col += 2)
                    b.Box(x + col * .017f, z - .052f - row * .034f, .013f, .013f,
                        y + .053f, y + .057f, Dark);
            }
        }

        static void BomberOutfit(Spec d, Forge b, Finish f)
        {
            // Midpoint of each fixed outer panel's leading edge, clear of the
            // engine pylons, floats and the Black Skimmer's outboard receivers.
            Vector3 station = d.Id switch
            {
                "0.bomber1" => V(1.049f, -.012f, .167f),
                "0.navalbomber2" => V(1.309f, .038f, .043f),
                "0.bomber3" => V(1.539f, .037f, -.156f),
                "0.bomber4" => V(1.651f, .077f, .046f),
                "1.bomber1" => V(.88f, .028f, .15f),
                "1.navalbomber2" => V(.9f, .062f, -.1f),
                "1.bomber3" => V(1.22f, .048f, -.145f),
                "2.bomber1" => V(1.004f, .009f, .088f),
                "2.navalbomber2" => V(1.131f, .074f, -.122f),
                "2.bomber3" => V(1.537f, .012f, -.159f),
                "3.bomber1" => V(.939f, .055f, .135f),
                "3.navalbomber2" => V(1.198f, -.01f, .17f),
                "3.bomber3" => V(1.386f, .055f, -.231f),
                _ => Vector3.zero
            };
            if (station == Vector3.zero) return;

            // Paired warning receivers with removable dielectric nose caps.
            bool maritime = d.Tier == 2;
            float radius = d.Tier >= 3 ? .054f : .041f;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * station.x, y = station.y, z = station.z;
                Vector3 At(float offset) => V(x, y, z + offset * radius);
                b.Loft(x, f.Edge, f.Plate, d.Stealth ? .41f : .82f,
                    (z - radius * 5, y, .009f, .009f),
                    (z - radius * 2, y, radius, radius),
                    (z + radius * 1.6f, y, radius, radius));
                b.Tube(At(1.55f), At(1.86f), radius, radius, Steel, 10);
                b.Tube(At(1.86f), At(2.7f), radius, radius * .71f, Dark, 10, Joint);
                if (maritime)
                {
                    // Glazed forward searchlight inside a projecting bezel.
                    b.Tube(At(2.68f), At(2.89f), radius * .73f, radius * .68f, Steel, 10, Glass);
                    b.Tube(At(2.88f), At(2.98f), radius * .48f, radius * .32f, Glass, 10, f.Core);
                }
                else
                    b.Tube(At(2.69f), At(3.02f), radius * .71f, radius * .32f, Dark, 10);

                // Outboard access cover and its two captive fasteners.
                float edge = x + side * radius;
                b.Box(edge, z + .023f, .004f, .036f, y - .014f, y + .014f, Joint);
                for (int end = -1; end <= 1; end += 2)
                {
                    Vector3 screw = V(edge, y, z + .023f + end * .022f);
                    b.Tube(screw, screw + Vector3.right * (side * .006f), .005f, .005f, Steel, 6);
                }
            }
        }

        static void GunshipOutfit(Spec d, Forge b, Finish f)
        {
            // Forward missile-warning receivers sit on the cheeks below the glazing.
            // Black Stitch and Splinterwing share Needle Rain's nose section.
            (float beam, float station, float size) = d.Id switch
            {
                "0.gunship2" => (.143f, .911f, .89f),
                "2.gunship2" => (.184f, .896f, 1f),
                "3.fighter2" => (.161f, .874f, .91f),
                "3.gunship2" => (.137f, .834f, .86f),
                "3.gunship4" => (.352f, 1.074f, 1.39f),
                _ => (.177f, .813f, .94f)
            };

            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * beam;
                Vector3 origin = V(x, -.017f, station);
                Vector3 At(float outboard, float height, float forward) =>
                    origin + size * V(side * outboard, height, forward);

                b.Loft(x, Joint, f.Plate, f.Faction == 3 ? .78f : .43f,
                    (station - .207f * size, -.012f, .027f * size, .019f * size),
                    (station - .064f * size, -.017f, .084f * size, .063f * size),
                    (station + .035f * size, -.017f, .079f * size, .064f * size),
                    (station + .092f * size, -.021f, .037f * size, .039f * size));

                // Splay the optical axes outboard to cover both forward quarters.
                Vector3 axis = size * V(side * .707f, 0, .707f);
                Vector3 seat = At(.047f, 0, .045f);
                Vector3 Ring(float distance) => seat + axis * distance;
                b.Tube(seat, Ring(.041f), .057f * size, .05f * size, f.Edge, 10, Dark);
                b.Tube(Ring(.04f), Ring(.053f), .044f * size, .042f * size,
                    f.Faction == 3 ? FieldBronze : Steel, 10, Joint);
                b.Tube(Ring(.052f), Ring(.066f), .035f * size, .028f * size, Glass, 10, FieldGlass);

                // Removable upper cover with two captive screws.
                b.Hull(Chamfer, x, station - .013f * size, .049f * size, .061f * size,
                    origin.y + .044f * size, origin.y + .069f * size, Joint, f.Edge);
                for (int end = -1; end <= 1; end += 2)
                    b.Tube(At(.024f, .068f, -.013f + end * .037f),
                        At(.024f, .075f, -.013f + end * .037f), .009f * size, .008f * size, Steel, 6, Dark);
            }
        }

        static void TorpedoBomberOutfit(Spec d, Forge b, Finish f)
        {
            // A single Leigh light under the starboard wing for night patrol.
            // Stations follow each outer panel's sweep and dihedral, inboard of
            // the receiver pods and forward of the aileron hinges.
            Vector3 station = d.Faction switch
            {
                0 => V(1.06f, -.011f, .069f),
                1 => V(.82f, -.012f, .032f),
                2 => V(1.16f, .029f, .125f),
                _ => V(1.08f, .06f, -.217f)
            };
            Alloy rim = d.Faction == 3 ? FieldBronze : Steel;
            Vector3 center = station - Vector3.up * .128f;
            Vector3 At(float z) => center + Vector3.forward * z;
            b.Hull(Chamfer, station.x, station.z, .026f, .096f,
                station.y - .096f, station.y + .004f, Joint, f.Edge);
            b.Loft(station.x, f.Carbon, f.Plate, .71f,
                (At(-.21f).z, center.y, .018f, .017f),
                (At(-.085f).z, center.y, .058f, .054f),
                (At(.15f).z, center.y, .066f, .063f),
                (At(.23f).z, center.y, .073f, .071f));
            b.Tube(At(-.068f), At(-.046f), .061f, .062f, rim, 12);
            b.Tube(At(.115f), At(.145f), .067f, .069f, f.Stripe, 12);

            // The reflector looks slightly down past the leading edge.
            Vector3 axis = V(0, -.2f, .98f);
            Vector3 face = At(.23f) + axis * .053f;
            b.Tube(At(.209f), face, .074f, .081f, rim, 12, Joint);
            b.Tube(face, face + axis * .015f, .068f, .064f, Glass, 12, FieldGlass);
            b.Tube(face + axis * .014f, face + axis * .024f, .032f, .019f, FieldGlass, 8, f.Core);
        }

        static void TransportOutfit(Design design, Spec d, Forge b, Finish f)
        {
            // Mount the landing lights forward of the sling rails, below the cockpit sill.
            // The Kingspan's cargo box extends almost to the nose.
            var (beam, station) = d.Faction switch
            {
                0 when d.Tier == 4 => (.329f, 1.093f),
                0 when d.Tier == 2 => (.246f, .974f),
                0 => (.181f, .974f),
                1 => (.204f, 1.036f),
                2 => (d.Tier == 1 ? .206f : .265f, .966f),
                _ => (d.Tier == 1 ? .198f : .247f, design.Length * .746f)
            };
            Alloy rim = d.Faction == 3 ? FieldBronze : Steel;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * (beam + x), y, station + z);
                float x = side * (beam + .048f);
                b.Hull(d.Faction == 3 ? Carapace : Chamfer, x, station,
                    .116f, .103f, -.093f, .037f, Joint, f.Plate);
                b.Box(x, station, .018f, .079f, .035f, .043f, f.Stripe);

                // A fork carries the lamp on a transverse pin. Aim the beam down
                // and out toward the edges of the landing zone.
                for (int end = -1; end <= 1; end += 2)
                    b.Box(side * (beam + .103f + end * .052f), station + .062f,
                        .011f, .036f, -.158f, -.076f, rim);
                b.Tube(At(.033f, -.133f, .066f), At(.174f, -.133f, .066f),
                    .019f, .019f, Joint, 8, Warning);
                Vector3 pivot = At(.103f, -.133f, .066f);
                Vector3 axis = V(side * .19f, -.65f, .736f);
                b.Tube(pivot - axis * .046f, pivot + axis * .031f, .031f, .046f, Dark, 10);
                b.Tube(pivot + axis * .03f, pivot + axis * .052f, .049f, .049f, rim, 10, Joint);
                b.Tube(pivot + axis * .051f, pivot + axis * .056f, .037f, .034f, Glass, 10, Lamp);

                // Aft-facing load camera on the larger lifters.
                if (d.Tier < 2) continue;
                Vector3 eye = At(.093f, -.092f, -.063f);
                Vector3 view = V(side * .25f, -.6f, -.76f);
                b.Tube(eye - view * .029f, eye + view * .032f, .041f, .038f, f.Edge, 10);
                b.Tube(eye + view * .031f, eye + view * .048f, .029f, .024f, Dark, 10, Glass);
            }
        }

        static void FlyingCarrierOutfit(Spec d, Forge b, Finish f)
        {
            float deck = World.AircraftDeckLevel(d);
            // A fueling station just forward of each berth on the starboard girder.
            // Stow the couplings inboard, clear of the fan intakes.
            for (int berth = -1; berth <= 1; berth++)
            {
                float z = .94f * berth + .126f;
                const float x = .482f;
                float y = deck + .019f;
                Vector3 Axle(float offset) => V(x, y, z + offset);
                b.Hull(Chamfer, x, z, .089f, .086f, .166f, y - .055f, f.Edge, Steel);
                b.Tube(Axle(-.052f), Axle(.052f), .038f, .038f, Joint, 12);
                for (int i = -2; i <= 2; i++)
                    b.Tube(Axle(i * .019f - .008f), Axle(i * .019f + .008f), .042f, .042f, Dark, 12);
                for (int end = -1; end <= 1; end += 2)
                {
                    b.Tube(Axle(end * .049f), Axle(end * .057f), .053f, .053f, Warning, 12);
                    b.Box(x, z + end * .066f, .024f, .008f, y - .056f, y + .009f, f.Plate);
                    b.Tube(Axle(end * .057f), Axle(end * .08f), .014f, .014f, Steel, 8, Joint);
                }
                Vector3 elbow = V(x - .067f, y - .012f, z - .045f);
                Vector3 nozzle = V(elbow.x, elbow.y, z + .031f);
                b.Tube(Axle(-.038f), elbow, .01f, .01f, Dark, 6);
                b.Tube(elbow, nozzle, .01f, .01f, Dark, 6);
                b.Tube(nozzle, nozzle + Vector3.forward * .039f, .016f, .013f, Steel, 8, Warning);
                b.Box(elbow.x, z + .054f, .019f, .009f, y - .056f, y - .018f, Joint);
            }

            // Aft-facing optical landing aid with a vertical lens stack and datum lights.
            const float port = -.506f;
            b.Hull(Chamfer, port, -1.238f, .066f, .055f, .156f, deck, f.Edge, f.Plate);
            b.Box(port, -1.265f, .119f, .017f, deck, deck + .038f, Joint);
            b.Box(port, -1.278f, .026f, .015f, deck - .022f, deck + .064f, Steel);
            for (int i = -2; i <= 2; i++)
                b.Box(port, -1.295f, .018f, .004f, deck + .013f + i * .016f,
                    deck + .025f + i * .016f, i == 0 ? Warning : Glass);
            for (int side = -1; side <= 1; side += 2)
            for (int lamp = 0; lamp < 3; lamp++)
                b.Box(port + side * (.044f + lamp * .028f), -1.284f, .01f, .004f,
                    deck + .012f, deck + .026f, f.Core);
        }
    }
}
