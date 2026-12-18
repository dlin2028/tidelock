using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        static void ScoutOutfit(Spec d, Forge b, Finish f)
        {
            // Mount on the fixed survey fairings so the moving optics stay clear.
            Alloy trim = d.Faction == 3 ? FieldBronze : Steel;
            if (d.Layer != Layer.Air)
            {
                // Spaced navigation antennas resolve heading even while stationary.
                Vector3 seat = d.Faction switch
                {
                    0 => V(.432f, .602f, .535f),
                    1 => V(.392f, .554f, -.091f),
                    2 => V(.492f, .582f, -.754f),
                    _ => V(.411f, .599f, -.119f)
                };
                for (int side = -1; side <= 1; side += 2)
                {
                    var foot = V(side * seat.x, seat.y, seat.z);
                    var neck = foot + Vector3.up * .047f;
                    var rim = neck + Vector3.up * .021f;
                    b.Tube(foot - Vector3.up * .034f, neck, .048f, .023f, Joint, 8);
                    b.Tube(neck, rim, .031f, .068f, trim, 10);
                    b.Tube(rim, rim + Vector3.up * .013f, .068f, .068f, f.Carbon, 10);
                    b.Tube(rim + Vector3.up * .013f, rim + Vector3.up * .041f,
                        .068f, .049f, f.Plate, 10, f.Badge);
                }
                return;
            }

            // Side-looking mapping arrays hang below the fixed wing, each with
            // a dielectric window outboard and a cooling inlet at the nose.
            bool light = d.Tier == 1;
            Vector3 mount = d.Faction switch
            {
                0 => light ? V(.313f, .022f, .183f) : V(2.014f, .101f, -.318f),
                1 => light ? V(.354f, .061f, .148f) : V(1.612f, .066f, -.721f),
                2 => light ? V(1.497f, .101f, -.062f) : V(.708f, .022f, .144f),
                _ => light ? V(1.405f, .102f, .123f) : V(.462f, .091f, .352f)
            };
            float length = light ? .184f : .259f;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * mount.x, z = mount.z, y = mount.y - .121f;
                b.Hull(Chamfer, x, z, .026f, .081f, y + .021f, mount.y + .009f, Joint, trim);
                b.Loft(x, f.Carbon, f.Plate, .42f,
                    (z - length, y, .013f, .012f),
                    (z - length * .66f, y, .052f, .047f),
                    (z + length * .66f, y, .052f, .047f),
                    (z + length, y, .029f, .026f));
                b.Box(x + side * .051f, z, .006f, length * .59f, y - .025f, y + .025f, FieldGlass);
                b.Box(x + side * .052f, z, .007f, length * .62f, y + .025f, y + .032f, trim);
                var inlet = V(x, y, z + length);
                b.Tube(inlet - Vector3.forward * .009f, inlet + Vector3.forward * .011f,
                    .024f, .018f, trim, 8, Dark);
            }
        }

        static void TankOutfit(Spec d, Forge b, Finish f)
        {
            bool light = d.Tier == 1;
            for (int side = -1; side <= 1; side += 2)
            {
                if (d.Faction == 0 && light)
                {
                    // Drop shackles pinned through the recovery roller brackets.
                    float x = side * .202f;
                    b.Tube(V(x - .068f, .218f, 1.249f), V(x + .068f, .218f, 1.249f), .024f, .024f, Steel, 8, Warning);
                    for (int arm = -1; arm <= 1; arm += 2)
                    {
                        var knee = V(x + arm * .047f, .132f, 1.292f);
                        b.Tube(V(x + arm * .054f, .218f, 1.249f), knee, .019f, .019f, Piston);
                        b.Tube(knee, V(x, .112f, 1.303f), .019f, .02f, Piston);
                    }
                }
                else if (d.Faction == 0)
                {
                    // Return plumbing from the ballast end caps to the flotation cells.
                    float x = side * .643f;
                    var elbow = V(x, .638f, -1.119f);
                    b.Tube(V(x, .638f, -1.025f), V(x, .638f, -1.066f), .068f, .061f, Steel, 10, Joint);
                    b.Tube(V(x, .638f, -1.06f), elbow, .033f, .035f, FieldBronze);
                    var bend = V(side * .574f, .551f, -1.154f);
                    b.Tube(elbow, bend, .036f, .036f, FieldBronze);
                    b.Tube(bend, V(side * .574f, .351f, -1.154f), .036f, .036f, Joint);
                    b.Tube(bend, bend + V(0, -.042f, 0), .043f, .043f, Steel);
                }
                else if (d.Faction == 1)
                {
                    // Smoke dischargers on the flank fairings or the spray guard hinges.
                    float x = side * (light ? .412f : .494f);
                    float z = light ? .157f : 1.218f;
                    float y = light ? .5f : .483f;
                    b.Box(x, z, .067f, .07f, y - .056f, y + .019f, Joint);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        var foot = V(x + side * i * .032f, y, z - i * .027f);
                        var axis = V(side * (.074f + i * .016f), .102f, .059f - i * .015f);
                        b.Tube(foot, foot + axis, .036f, .031f, f.Edge, 8);
                        b.Tube(foot + axis * .88f, foot + axis * 1.04f, .035f, .035f, Steel, 8, Dark);
                    }
                }
                else if (d.Faction == 2)
                {
                    // Lift duct probes on Vane, hydraulic trim links on Foil.
                    var root = light ? V(side * .843f, .224f, .144f) : V(side * .235f, .413f, -.779f);
                    var tip = light ? V(side * .886f, .228f, .395f) : V(side * .419f, .551f, -1.08f);
                    var axis = tip - root;
                    b.Tube(root, tip, .017f, .013f, Piston, 8, Dark);
                    b.Tube(root, root + axis * .55f, .037f, .028f, f.Edge, 8, Steel);
                    b.Tube(root + axis * .45f, root + axis * .53f, .033f, .033f, f.Badge);
                    if (!light)
                        b.Tube(tip - V(.046f, 0, 0), tip + V(.046f, 0, 0), .03f, .03f, Steel, 8, Joint);
                }
                else
                {
                    // Sealed bearing housings on the bow roller, with external grease caps.
                    var frame = GroundFrame.For(d.Role, d.Tier, d.Faction);
                    float z = 1.037f * frame.Length + (light ? .233f : 0);
                    float x = side * frame.Axle * 1.03f * (light ? .756f : .567f);
                    var hub = V(x, .153f, z);
                    var axis = V(side, 0, 0);
                    b.Tube(hub, hub + axis * .119f, .108f, .091f, FieldBronze, 12, Joint);
                    b.Tube(hub + axis * .118f, hub + axis * .144f, .055f, .041f, Steel, 6, f.Badge);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        var bolt = hub + V(side * .115f, i * .069f, 0);
                        b.Tube(bolt, bolt + axis * .016f, .012f, .012f, Piston, 6);
                    }
                }
            }
        }

        static void HeavyOutfit(Spec d, Forge b, Finish f)
        {
            var frame = GroundFrame.For(d.Role, d.Tier, d.Faction);
            bool large = d.Tier == 3;
            float deck = frame.Deck, length = frame.Length;
            switch (d.Faction)
            {
                case 0:
                {
                    // A transverse recovery winch sits between the rear bogies.
                    float z = -.962f * length, y = deck - .084f;
                    float span = large ? .256f : .201f;
                    b.Box(0, z + .083f, span + .056f, .068f, y - .109f, y + .035f, Joint);
                    b.Tube(V(-span, y, z), V(span, y, z), .077f, .077f, Steel, 12);
                    for (int i = -4; i <= 4; i++)
                    {
                        float x = i * span * .2f;
                        b.Tube(V(x - .009f, y, z), V(x + .009f, y, z), .082f, .082f, Joint, 12);
                    }
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float x = s * span;
                        b.Box(x, z + .038f, .029f, .098f, y - .105f, y + .064f, f.Plate);
                        b.Tube(V(x, y, z), V(x * .85f, y, z), .108f, .108f, f.Edge, 12, Joint);
                        b.Tube(V(x, y, z), V(x + s * .049f, y, z), .056f, .049f, Steel, 8, Dark);
                    }
                    break;
                }
                case 1:
                {
                    // Recessed anti-slip steps and folding grab rails for the rear deck.
                    float z = -.989f * length, y = deck - .041f;
                    float span = large ? .253f : .174f;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float x = s * span;
                        b.Box(x, z, .024f, .048f, y - .151f, y + .081f, f.Plate);
                        b.Tube(V(x, y + .069f, z), V(x, y + .125f, z + .052f), .017f, .017f, Steel, 6);
                        b.Tube(V(x, y + .125f, z + .052f), V(x, y + .099f, z + .233f), .017f, .017f, Steel, 6);
                        b.Post(x, z + .233f, y + .033f, y + .1f, .022f, Joint);
                    }
                    for (int i = 0; i < (large ? 3 : 2); i++)
                    {
                        float h = y + .023f - i * .079f;
                        b.Box(0, z - .037f, span, .043f, h - .021f, h, Joint);
                        b.Box(0, z - .069f, span * .87f, .009f, h, h + .006f, Steel);
                    }
                    break;
                }
                case 2:
                {
                    // Coolant return pipes wrap around the rear heat exchanger.
                    float z = -.935f * length, y = deck - .062f;
                    float span = large ? .302f : .244f;
                    b.Hull(Chamfer, 0, z, span, .092f, y - .123f, y + .048f, Joint, f.Plate);
                    for (int i = -4; i <= 4; i++)
                        b.Box(i * span * .172f, z - .085f, .013f, .029f, y - .099f, y + .026f, Steel);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float x = s * span;
                        var bend = V(x, y + .081f, z - .034f);
                        b.Tube(V(x * .89f, y, z - .074f), bend, .033f, .033f, FieldBronze, 8);
                        b.Tube(bend, V(x * 1.19f, y + .086f, z + .221f), .033f, .033f, FieldBronze, 8);
                        b.Tube(V(x * 1.16f, y + .085f, z + .185f), V(x * 1.21f, y + .086f, z + .247f),
                            .048f, .048f, f.Edge, 8);
                    }
                    break;
                }
                case 3:
                {
                    // Replaceable filters with a shared feed line below the dorsal hatches.
                    float z = -.949f * length, y = deck - .093f;
                    int count = large ? 3 : 2;
                    b.Box(0, z + .022f, .121f * count, .053f, y - .11f, y + .072f, Joint);
                    for (int i = 0; i < count; i++)
                    {
                        float x = (i - (count - 1) * .5f) * .228f;
                        var seat = V(x, y, z);
                        var axis = V(0, .06f, -.172f);
                        b.Tube(seat, seat + axis * .88f, .109f, .085f, f.Plate, 10);
                        b.Tube(seat + axis * .72f, seat + axis, .098f, .094f, FieldBronze, 10, Joint);
                        b.Tube(seat + axis, seat + axis * 1.08f, .062f, .053f, Steel, 8, Dark);
                    }
                    float end = (count - 1) * .114f;
                    b.Tube(V(-end, y - .066f, z - .064f), V(end, y - .066f, z - .064f),
                        .026f, .026f, FieldRubber, 8);
                    break;
                }
            }
        }

        static void EngineerOutfit(Design design, Spec d, Forge b, Finish f)
        {
            // The registered booms already have their profile scale. Build the
            // stationary hydraulic manifolds in the hull's unscaled coordinates.
            Vector3 scale = design.Profile;
            foreach (var part in design.Parts)
            {
                if (part.Motion != Motion.Tool) continue;
                float x = part.Pivot.x / scale.x;
                float y = part.Pivot.y / scale.y;
                float z = part.Pivot.z / scale.z - .192f;
                b.Box(x, z + .047f, .117f, .073f, y - .093f, y - .046f, Joint);
                b.Hull(Chamfer, x, z, .124f, .053f, y - .051f, y + .011f, Steel, f.Edge);

                // Paired pressure and return lines feed the fixed swivel base.
                for (int side = -1; side <= 1; side += 2)
                {
                    float port = x + side * .082f;
                    Vector3 bend = V(x + side * .157f, y - .024f, z + .018f);
                    b.Tube(V(port, y - .024f, z), bend, .017f, .017f, Dark, 6);
                    b.Tube(bend, V(x + side * .089f, y - .056f, z + .146f), .017f, .017f, Dark, 6);
                    b.Post(port, z, y + .009f, y + .03f, .028f, Joint);
                    b.Post(port, z, y + .03f, y + .042f, .023f, side < 0 ? Warning : f.Conduit);
                }

                if (d.MadeAt == Branch.Naval)
                {
                    // Sealed cover with a raised centre latch.
                    b.Hull(Chamfer, x, z, .133f, .061f, y + .007f, y + .061f, Joint, f.Plate);
                    b.Box(x, z - .054f, .024f, .012f, y - .014f, y + .065f, Warning);
                }
                else if (d.MadeAt == Branch.Air)
                {
                    // Bonding lead on a flanged reel for airfield servicing.
                    b.Post(x, z, y + .01f, y + .023f, .049f, Steel);
                    b.Post(x, z, y + .023f, y + .066f, .038f, Dark);
                    b.Post(x, z, y + .066f, y + .076f, .049f, f.Plate);
                    b.Post(x + .027f, z, y + .076f, y + .098f, .009f, Warning);
                }
                else
                {
                    // Guard hoop protects the exposed couplings from debris.
                    for (int side = -1; side <= 1; side += 2)
                        b.Post(x + side * .106f, z - .024f, y, y + .074f, .011f, Steel);
                    b.Tube(V(x - .112f, y + .074f, z - .024f), V(x + .112f, y + .074f, z - .024f),
                        .012f, .012f, Warning, 6);
                }
            }
        }

        static void ArtilleryOutfit(Spec d, Forge b, Finish f)
        {
            if (d.Building)
            {
                // Ready rounds stand in individual sockets behind the turntable.
                // The open back of the cradle leaves the retaining bar accessible.
                int count = f.Faction switch { 0 => 4, 1 => 2, _ => 3 };
                float spacing = count == 2 ? .254f : .191f;
                float width = count * spacing * .5f;
                float z = f.Faction == 3 ? -1.17f : -1.086f;
                b.Hull(Chamfer, 0, z + .136f, width + .076f, .309f, -.047f, .138f, Joint, f.Edge);
                b.Box(0, z + .12f, width, .04f, .134f, .339f, f.Plate);
                for (int i = 0; i < count; i++)
                {
                    float x = (i - (count - 1) * .5f) * spacing;
                    float r = spacing * .38f;
                    Vector3 At(float y) => V(x, y, z);
                    b.Post(x, z, .134f, .208f, r * 1.21f, Steel);
                    b.Tube(At(.206f), At(.39f), r, r, f.Carbon, 10);
                    b.Tube(At(.222f), At(.25f), r * 1.04f, r * 1.04f, FieldBronze, 10);
                    b.Tube(At(.385f), At(.422f), r, r * .91f, f.Stripe, 10);
                    b.Tube(At(.422f), At(.501f), r * .91f, r * .36f, f.Plate, 10);
                    b.Tube(At(.501f), At(.528f), r * .36f, r * .23f, Steel, 8);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * (width + .016f);
                    b.Box(x, z, .028f, .135f, .135f, .362f, f.Edge);
                    b.Box(x, z - .134f, .021f, .023f, .283f, .35f, Warning);
                }
                b.Tube(V(-width, .313f, z - .103f), V(width, .313f, z - .103f), .021f, .021f, Steel);
                return;
            }

            // Two sectional aiming stakes clipped across the stern. The Barrow's
            // spades extend well past its hull and the Rail Cart has a separate bed.
            var frame = GroundFrame.For(d.Role, d.Tier, f.Faction);
            float rear = f.Faction switch
            {
                0 => d.Tier == 1 ? -.875f : -1.539f,
                1 => -.989f * frame.Length,
                2 => -.935f * frame.Length,
                _ => -frame.Length
            };
            float height = f.Faction == 0 ? .332f : frame.Deck * .79f;
            float span = frame.Axle * .81f;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * span * .51f;
                b.Box(x, rear + .023f, .034f, .154f, height - .086f, height + .086f, Joint);
                b.Box(x, rear - .13f, .026f, .014f, height - .084f, height + .084f, f.Edge);
                b.Post(x, rear - .108f, height + .083f, height + .099f, .018f, Steel);

                Vector3 Stake(float u) => V(s * span * u, height + s * .04f, rear - .088f);
                b.Tube(Stake(-1), Stake(1), .028f, .028f, f.Edge, 8);
                b.Tube(Stake(-1.19f), Stake(-1), .004f, .028f, Steel, 8);
                for (int i = -2; i <= 2; i++)
                    b.Tube(Stake(i * .4f - .088f), Stake(i * .4f + .088f), .03f, .03f, Warning, 8);
                b.Tube(Stake(1), Stake(1.088f), .034f, .034f, Joint, 8, Piston);
            }
        }

        static void AAOutfit(Design design, Spec d, Forge b, Finish f)
        {
            int tier = d.Tier;
            if (d.Building)
            {
                // Weatherproof power cabinets with flexible feeds into the rear of the plinth.
                float spacing = f.Faction switch { 1 => .49f, 2 => .41f, 3 => .55f, _ => .35f };
                float height = .248f + .038f * tier;
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = spacing * s;
                    float z = -Mathf.Sqrt(.834f - x * x);
                    b.Box(x, z, .156f, .143f, .041f, .152f, Joint);
                    b.Hull(Chamfer, x, z, .14f, .115f, .146f, height, f.Plate, f.Edge);
                    b.Box(x, z, .127f, .103f, height, height + .016f, Steel);
                    b.Box(x, z, .109f, .088f, height + .016f, height + .024f, f.Plate);
                    b.Box(x, z - .054f, .077f, .013f, height + .024f, height + .029f, Warning);
                    for (int i = 0; i < tier; i++)
                    {
                        float y = height - .033f - .039f * i;
                        b.Box(x, z - .116f, .091f, .009f, y - .012f, y, Dark);
                        b.Box(x, z - .122f, .098f, .015f, y, y + .011f, Steel);
                    }
                    Vector3 socket = V(x + s * .126f, .201f, z);
                    Vector3 elbow = socket + V(s * .133f, -.047f, .043f);
                    b.Tube(socket, elbow, .027f, .026f, Dark, 7);
                    b.Tube(elbow, V(x, .133f, z + .308f), .027f, .027f, Dark, 7);
                    b.Tube(socket, Vector3.Lerp(socket, elbow, .4f), .043f, .038f, Steel, 8);
                }
                return;
            }

            // Paired passive warning receivers. The drone carries its pair below
            // the transponder sweep, at the narrowing shoulders of the nose.
            bool drone = d.Layer == Layer.Air;
            GroundFrame frame = GroundFrame.For(d.Role, tier, f.Faction);
            Vector3 foot = f.Faction switch
            {
                0 => V(.502f, tier == 2 ? .58f : tier == 3 ? .481f : .52f, .885f),
                1 => V((frame.Axle - (tier < 3 ? frame.Belt * .85f : .046f)) * .747f,
                    frame.Deck + (tier < 3 ? .113f : .074f), frame.Length * .78f),
                2 when drone => V(.116f, .009f, .793f),
                2 when d.Layer == Layer.Hover => V(.151f, .298f, .753f),
                2 => V(.201f, frame.Deck + (tier == 3 ? .046f : .087f), design.Length * .81f),
                _ => V(frame.Axle * .56f, frame.Deck + .042f, frame.Length * .74f)
            };
            float r = drone ? .048f : (.063f + tier * .009f) * (f.Faction == 1 ? .58f : 1);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 root = V(s * foot.x, foot.y, foot.z);
                Vector3 head = root + V(s * 1.24f, drone ? .54f : 1.05f, .47f) * r;
                Vector3 axis = V(s * .63f, .59f, .506f).normalized;
                Vector3 Face(float depth) => head + axis * (depth * r);
                b.Tube(root - Vector3.up * r, head, r * .84f, r * .54f, f.Plate, 6);
                b.Tube(root - Vector3.forward * (r * 1.64f), head, r * .31f, r * .25f, Steel, 6);
                int facets = f.Faction == 3 ? 6 : 10;
                b.Tube(Face(-.57f), Face(.31f), r * .72f, r, Joint, facets);
                b.Tube(Face(.3f), Face(.61f), r * 1.03f, r, f.Faction == 3 ? FieldBronze : f.Edge, facets);
                b.Tube(Face(.6f), Face(.72f), r * .83f, r * .76f, Dark, facets, Glass);
                b.Tube(Face(.71f), Face(.79f), r * .44f, r * .36f, Glass, facets, f.Core);
            }
        }

        static void ShieldOutfit(Spec d, Forge b, Finish f)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                if (d.Building)
                {
                    // Oil-cooled transformers on the rear foundation, below the moving crown.
                    float yaw = side * (f.Faction switch { 0 => 135f, 1 => 120f, 2 => 144f, _ => 150f });
                    Quaternion turn = Quaternion.Euler(0, yaw, 0);
                    Vector3 At(float x, float y, float z) => turn * V(x, y, z);
                    bool heavy = d.Tier == 3;
                    float lid = heavy ? .534f : .394f;
                    Vector3 basePoint = At(0, 0, .983f);
                    b.Hull(Chamfer, basePoint.x, basePoint.z, .192f, .214f, -.054f, .124f, Joint, Steel, .08f, yaw);
                    b.Hull(Chamfer, basePoint.x, basePoint.z, .15f, .121f, .12f, lid, f.Plate, f.Edge, .03f, yaw);
                    for (int j = -3; j <= 3; j++)
                    {
                        Vector3 fin = At(j * .04f, 0, 1.126f);
                        b.Box(fin.x, fin.z, .009f, .046f, .157f, lid - .027f, Steel, yaw);
                    }
                    int phases = heavy ? 3 : 2;
                    for (int i = 0; i < phases; i++)
                    {
                        float x = (i - .5f * (phases - 1)) * .096f;
                        Vector3 pin = At(x, lid + .142f, .995f);
                        b.Post(pin.x, pin.z, lid, pin.y, .022f, Joint);
                        for (int j = 1; j <= 3; j++)
                        {
                            float y = lid + j * .032f;
                            b.Post(pin.x, pin.z, y, y + .014f, .039f, f.Edge);
                        }
                        Vector3 bend = At(x, pin.y + .051f, .871f);
                        b.Tube(pin, bend, .015f, .015f, Piston, 6);
                        b.Tube(bend, At(x, lid - .122f, .497f), .015f, .015f, Piston, 6);
                    }
                    continue;
                }

                if (f.Faction == 0)
                {
                    // Quartermaster's twin winch falls and clevis pins.
                    float x = side * .221f;
                    b.Tube(V(x, 1.153f, -1.254f), V(x, .869f, -1.254f), .017f, .017f, Steel, 6);
                    b.Post(x, -1.254f, .846f, .921f, .038f, Warning);
                    for (int lug = -1; lug <= 1; lug += 2)
                        b.Box(x + lug * .031f, -1.254f, .012f, .031f, .776f, .864f, Warning);
                    b.Tube(V(x - .055f, .798f, -1.254f), V(x + .055f, .798f, -1.254f), .017f, .017f, Piston, 8);
                    continue;
                }

                if (f.Faction == 3)
                {
                    // Feed the nurse's two reciprocating pumps from the rear rack.
                    float deck = GroundFrame.For(d.Role, d.Tier, d.Faction).Deck + .08f;
                    float x = side * .087f;
                    b.Post(x, -.414f, deck + .196f, deck + .431f, .068f, FieldGlass);
                    b.Post(x, -.414f, deck + .211f, deck + .247f, .075f, FieldBronze);
                    b.Post(x, -.414f, deck + .409f, deck + .445f, .075f, FieldBronze);
                    Vector3 valve = V(x, deck + .438f, -.414f);
                    Vector3 elbow = V(side * .237f, deck + .343f, -.209f);
                    b.Tube(valve, elbow, .023f, .023f, FieldRubber, 6);
                    b.Tube(elbow, V(elbow.x, deck + .136f, .246f), .023f, .023f, FieldRubber, 6);
                    continue;
                }

                // Paired coolant lines loop below the Silkdome and Facet coil bearings.
                bool silk = f.Faction == 1;
                float hub = silk ? GroundFrame.For(d.Role, d.Tier, d.Faction).Deck + .713f : .852f;
                float reach = silk ? .802f : .511f;
                for (int end = -1; end <= 1; end += 2)
                {
                    Vector3 port = V(side * reach, hub - .064f, end * .048f);
                    Vector3 elbow = V(side * (reach + .036f), hub - .233f, end * .136f);
                    Vector3 inlet = silk ? V(side * .676f, hub - .276f, end * .377f) : V(side * .298f, .522f, end * .309f);
                    b.Tube(port, elbow, .021f, .021f, Dark, 6);
                    b.Tube(elbow, inlet, .021f, .021f, Dark, 6);
                    b.Tube(port, Vector3.Lerp(port, elbow, .47f), .033f, .033f, Steel, 8, f.Stripe);
                    b.Tube(elbow, Vector3.Lerp(elbow, inlet, .21f), .028f, .028f, f.Edge, 8);
                }
            }
        }
    }
}
