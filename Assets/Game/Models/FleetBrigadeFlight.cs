using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // Each outer panel ends at its hinge line. Only the trailing edge moves
        // when banking, so the engines and gear stay on a rigid centre section.
        private void BrigadePlane(Design design, Spec d, float beam, Finish f)
        {
            Forge b = design.Hull;
            bool spotter = d.Role == Role.Scout && d.Tier == 1;
            bool array = d.Role == Role.Radar;
            bool relay = d.Role == Role.Scout && !spotter;
            bool maritime = d.Role == Role.TorpedoBomber || d.Id == "1.navalbomber2";
            (float span, float root, float elbow, float sweep, float chord, float aft, float rise) = d.Id switch
            {
                "1.airscout1" => (1.13f, .41f, .23f, .07f, .19f, -.14f, .093f),
                "1.airscout3" => (1.64f, .74f, .23f, -.62f, .24f, -.49f, .064f),
                "1.airradar2" => (1.54f, .15f, .24f, .59f, .31f, -.42f, .055f),
                "1.fighter1" => (1.03f, .84f, .27f, -.32f, .19f, -.51f, .021f),
                "1.torpedobomber2" => (1.43f, .61f, .37f, -.19f, .34f, -.29f, .04f),
                "1.navalbomber2" => (1.27f, .73f, .32f, -.52f, .33f, -.57f, .16f),
                "1.bomber3" => (1.91f, .93f, .43f, -.72f, .28f, -.77f, .048f),
                _ => (1.23f, .48f, .32f, -.02f, .42f, -.42f, .008f)
            };
            design.Width = span;
            float engine = d.Role == Role.Fighter ? .273f : relay ? .219f : .369f;
            float joint = spotter ? .354f : engine + .161f;
            float y = maritime ? -.037f : .048f;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 front = V(s * joint, y, elbow);
                Vector3 rear = V(s * joint, y, aft);
                Vector3 outer = V(s * span, rise, sweep);
                Vector3 tip = outer - Vector3.forward * chord;
                Airfoil(b, V(s * beam * .38f, .04f, root), front, rear,
                    V(s * beam * .38f, .04f, aft), spotter ? .034f : .063f, .034f, f, false);
                Airfoil(b, front, outer, tip, rear, .034f, .012f, f, true);
                Vector3 hinge = (tip - rear) * .93f;
                var flap = new Forge();
                float depth = Mathf.Min(.15f, .24f * (elbow - aft));
                Airfoil(flap, Vector3.zero, hinge, hinge + Vector3.back * (depth * .48f),
                    Vector3.back * depth, .014f, .007f, f, false);
                b.Tube(rear, rear + hinge, .009f, .007f, Joint, 6);
                // Small external fairings at the flap hinges establish a finer
                // rhythm than the continuous team band across the outer wing.
                for (int j = 0; j < 3; j++)
                {
                    float t = .17f + .31f * j;
                    Vector3 bearing = rear + hinge * t;
                    Vector3 leading = Vector3.Lerp(front, outer, t * .93f);
                    b.Tube(Vector3.Lerp(bearing, leading, .26f), bearing,
                        .008f, .016f, f.Plate, 6, Steel);
                }
                Articulate(design, flap, rear, Motion.Aileron, axis: hinge.normalized);

                if (spotter)
                {
                    Airfoil(b, V(0, .046f, -.54f), V(s * .34f, .249f, -.76f),
                        V(s * .34f, .249f, -.87f), V(0, .046f, -.81f), .027f, .01f, f, false);
                    continue;
                }
                float r = relay ? .073f : maritime ? .101f : .104f;
                // Keep the compressor face ahead of the local leading edge.
                // Cricket and Seamripper have their own dorsal inlet trunks.
                float intake = d.Role == Role.Bomber && !maritime ? .164f
                    : Mathf.Lerp(root, elbow, Mathf.InverseLerp(beam * .38f, joint, engine)) + r * .7f;
                FlightPod(b, s * engine, .031f, -.962f, r, .962f + intake, 1, f);
                if (array || maritime)
                {
                    // Receiver housings travel on the tips of the forward swept
                    // array. The maritime wing carries a longer fairing inboard.
                    Vector3 at = array ? outer : Vector3.Lerp(front, outer, .67f);
                    b.Loft(at.x, Joint, f.Plate, .55f, (at.z - .58f, at.y, .033f, .037f),
                        (at.z - .26f, at.y, .058f, .061f), (at.z + .17f, at.y, .048f, .049f),
                        (at.z + .24f, at.y, .036f, .036f));
                    b.Tube(at + Vector3.forward * .229f, at + Vector3.forward * .252f,
                        .038f, .034f, Steel, 8, Glass);
                }
                // The two stealth wings use flush dorsal fairings instead of fins.
                if (d.Stealth || d.Tier == 3)
                    b.Loft(s * beam * .65f, Joint, f.Plate, .44f,
                        (-.971f, .029f, .035f, .026f), (-.386f, .099f, .086f, .042f),
                        (.24f, .099f, .068f, .039f), (.59f, .061f, .022f, .018f));
                else
                    FlightFin(b, s, engine, .072f, -.583f, array ? .254f : .332f, 1, f);
            }
            if (spotter)
            {
                FlightPod(b, 0, .082f, -1.164f, .066f, .947f, 1, f);
                // Keep the optical pod aft of the forward-folding nose gear.
                b.Shell(0, Glass, Steel, .89f, (-.161f, .354f, .049f, .052f),
                    (-.108f, .354f, .079f, .076f), (-.035f, .354f, .071f, .084f));
            }
            else if (array || relay)
            {
                float length = array ? .512f : .347f;
                float baseY = array ? .181f : .114f;
                if (array) b.Hull(Chamfer, 0, -.16f, .064f, .26f, .071f, baseY, Joint, f.Plate);
                b.Loft(0, Joint, f.Edge, .38f, (-.16f - length, baseY, .067f, .029f),
                    (-.16f - length * .79f, baseY, .092f, .052f),
                    (-.16f + length * .79f, baseY, .092f, .052f),
                    (-.16f + length, baseY, .067f, .029f));
                b.Box(0, -.16f, .077f, .71f * length, baseY + .049f, baseY + .058f, f.Plate);
            }
        }

        private void BrigadeVerticalLift(Design design, Spec d, float beam, Finish f)
        {
            Forge b = design.Hull;
            bool freight = d.Role == Role.Transport;
            int rows = d.Id switch { "1.fighter2" => 1, "1.transport2" or "1.fighter3" => 3, _ => 2 };
            float r = rows == 1 ? .487f : rows == 2 ? .369f : .321f;
            float width = rows == 1 ? .804f : freight ? .793f : .724f;
            design.Width = width + r;
            for (int side = -1; side <= 1; side += 2)
            {
                // End each spar inside the casing, leaving a clear rotor disc.
                for (int i = 0; i < rows; i++)
                {
                    float z = (i - (rows - 1) * .5f) * (rows == 2 ? 1.219f : .835f);
                    float x = side * width;
                    float rim = x - side * .89f * r;
                    float chord = rows == 1 ? .294f : .159f;
                    Airfoil(b, V(0, .026f, z * .81f + chord), V(rim, .026f, z + .119f),
                        V(rim, .026f, z - .119f), V(0, .026f, z * .81f - chord), .061f, .046f, f, false);
                    b.Hull(Chamfer, rim, z, .098f * r, .081f, -.047f, .091f, Joint, f.Edge);
                    LiftFan(design, x, z, r, 1, f);
                    // Outboard motor controller with an angled, vented cover
                    // set on the hoop, clear of both the disc and its stators.
                    float edge = x + side * r;
                    b.Loft(edge, Joint, f.Plate, .39f,
                        (z - r * .51f, .025f, r * .032f, .041f),
                        (z - r * .23f, .044f, r * .125f, .075f),
                        (z + r * .26f, .044f, r * .117f, .075f),
                        (z + r * .39f, .011f, r * .038f, .034f));
                    for (int j = -2; j <= 2; j++)
                        b.Box(edge, z + r * j * .088f, r * .08f, r * .023f, .109f, .122f,
                            j == 2 ? f.Badge : f.Carbon, -side * 16);
                }
                if (freight)
                {
                    // One reinforced tie-down per cargo position on either side.
                    float rail = side * (beam + .045f);
                    float step = d.Capacity == 2 ? .53f : .323f;
                    float length = d.Capacity * step * .5f;
                    b.Hull(Chamfer, rail, -.09f, .053f, length, -.235f, .014f, Joint, f.Plate);
                    for (int i = 0; i < d.Capacity; i++)
                    {
                        float z = (i + .5f) * step - length - .09f;
                        b.Box(rail, z, .061f, .034f, -.239f, -.054f, f.Edge);
                        b.Box(rail, z, .07f, .019f, -.186f, -.109f, Dark);
                    }
                    b.Hull(Chamfer, rail, -.09f, .047f, length + .041f, -.265f, -.231f, Steel, Joint);
                }
                else
                {
                    // Keep the heat exchangers below the dorsal mounts.
                    BrigadeCooler(b, f, side, V(beam * .74f, .089f, .601f),
                        V(beam + .036f, .126f, -.831f), .098f);
                }
            }
            if (freight)
            {
                b.Hull(Chamfer, 0, -.109f, beam + .024f, .85f, -.218f, .101f, f.Plate, Joint);
                b.Box(0, -.918f, beam * .83f, .048f, -.186f, .072f, Joint);
                b.Box(0, -.964f, beam * .74f, .012f, -.169f, -.133f, Warning);
            }
        }

        private void BrigadeFlight(Design design, Spec d, int tier, Finish f)
        {
            Forge b = design.Hull;
            bool freight = d.Role == Role.Transport;
            bool spotter = d.Role == Role.Scout && tier == 1;
            float beam = freight ? .282f : d.FixedWing ? .096f + .036f * tier : .228f;
            float nose = spotter ? .964f : d.Role == Role.Fighter ? 1.408f : freight ? 1.373f : d.FixedWing ? 1.213f : 1.153f;
            float h = spotter ? .074f : freight ? .173f : .109f;
            const float tail = 1.127f;
            design.Length = (nose + tail) * .5f;
            b.Loft(0, f.Carbon, f.Plate, .48f, (-tail, .023f, beam * .31f, h * .23f),
                (-.737f, .01f, beam * .79f, h * .76f), (-.31f, 0, beam, h),
                (.39f, 0, beam, h), (nose * .735f, -.009f, beam * .76f, h * .75f),
                (nose, -.03f, beam * (d.FixedWing ? .174f : .378f), h * .29f));
            if (tier < 4) design.Profile = d.FixedWing ? V(.953f, .846f, 1.174f) : V(.936f, .947f, 1.108f);
            AirData(b, f, beam, h, nose, d.FixedWing);
            float glazing = Mathf.Min(beam, .167f / d.Radius);
            FlightCabin(b, d.Role, tier, glazing, h, nose, f);
            b.Chevrons(0, .309f, h + .003f, beam * .268f, f.Edge, tier);
            // On the scout the main wheels fold into slim pods under the
            // wing. The larger aircraft can house the pivots in the wing box.
            if (spotter)
            {
                for (int s = -1; s <= 1; s += 2)
                    b.Loft(s * .32f, Joint, f.Plate, .53f,
                        (-.414f, -.02f, .021f, .016f), (-.283f, -.022f, .064f, .044f),
                        (-.094f, -.016f, .063f, .061f), (.046f, -.013f, .047f, .052f));
            }
            else if (!freight)
                b.Hull(Chamfer, 0, -.34f, .341f, .091f, -.052f, .015f, Joint, f.Plate);
            if (d.FixedWing) BrigadePlane(design, d, beam, f);
            else BrigadeVerticalLift(design, d, beam, f);

            for (int i = 0; i < d.Guns.Length; i++)
            {
                var gun = d.Guns[i];
                if (gun.Kind is ShotKind.Bomb or ShotKind.Torpedo)
                {
                    b.Hull(Chamfer, 0, .021f, .095f * gun.Barrels, .39f, -.178f, -.062f, Joint, f.Plate);
                    BrigadePorts(design, d, i, V(0, -.218f, .021f), Vector3.down, .061f, f);
                }
                else if (d.Role == Role.Fighter)
                    BrigadePorts(design, d, i, V(0, -.052f, nose + .087f), Vector3.forward, .051f, f);
                else
                {
                    // Carry the optics forward of the yaw bearing so the
                    // muzzle can dip over the cabin and lift fan rims.
                    if (d.Id == "1.gunship2")
                        BrigadeRack(design, d, i, V(0, -.226f, i == 0 ? .463f : -.534f),
                            i == 0 ? .056f : .046f, f, -.096f);
                    else if (i == 0)
                    {
                        // Black Stitch's rear pod can point straight up while
                        // the long dorsal arm passes over it on a reverse turn.
                        const float reach = 1.19f;
                        float height = d.Id == "1.fighter2" ? .686f : .546f;
                        // A tapered pylon takes the bending load at the base
                        // of the bearing. Leave the rotating boom above its lip.
                        float collar = height - .118f;
                        b.Shell(0, Joint, f.Plate, .41f,
                            (.079f, -.021f, .147f, .271f),
                            (.155f, -.013f, .136f, .228f),
                            (collar - .079f, 0, .082f, .108f),
                            (collar, 0, .08f, .092f));
                        b.Post(0, 0, collar - .024f, collar + .009f, .094f, Steel);
                        b.Post(0, 0, collar + .009f, collar + .023f, .081f, f.Badge);
                        BrigadeRack(design, d, i, V(0, height, reach), .059f, f, .115f, reach: reach);
                    }
                    else
                        BrigadeRack(design, d, i, V(0, .288f, -.744f), .046f, f, .076f);
                }
            }
        }
    }
}
