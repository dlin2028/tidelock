using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        void XebyllFlier(Design design, Spec d, int tier, Finish f)
        {
            Forge b = design.Hull;
            bool lift = !d.FixedWing;
            var (w, length) = d.Role switch
            {
                Role.Scout => tier == 1 ? (.132f, 1.084f) : (.162f, 1.348f),
                Role.Radar => (.189f, 1.271f),
                Role.Fighter => tier == 1 ? (.149f, 1.314f) : (.173f, 1.536f),
                Role.Bomber when tier == 3 => (.317f, 1.247f),
                Role.Bomber => tier == 1 ? (.233f, 1.12f) : (.218f, 1.311f),
                Role.TorpedoBomber => (.189f, 1.454f),
                Role.Transport => tier == 1 ? (.308f, 1.314f) : (.385f, 1.603f),
                Role.Gunship when tier == 4 => (.516f, 1.529f),
                _ => d.Id == "3.fighter2" ? (.235f, 1.235f) : (.198f, 1.184f)
            };
            design.Length = length;
            float thickness = d.Role switch
            {
                Role.Transport => .211f,
                Role.Gunship => .143f,
                _ => .147f
            };
            float h = Mathf.Min(thickness, w * .624f);
            float tail = d.Role == Role.Scout && tier == 1 ? -.938f : -length;
            b.Loft(0, Joint, f.Plate, lift ? .56f : .79f,
                (tail, .019f, w * (lift ? .62f : .236f), h * .4f),
                (-length * .58f, 0, w * .91f, h * .87f), (0, 0, w, h),
                (length * .52f, 0, w * .907f, h * .96f),
                (length * .82f, -.013f, w * .54f, h * .62f),
                (length, -.019f, w * (lift ? .243f : .124f), h * .24f));

            // Copper shoulders protect a replaceable culture cell along the spine.
            for (int s = -1; s <= 1; s += 2)
            {
                b.Loft(w * .65f * s, BroodBronze, f.Plate, .72f,
                    (-.73f * length, h * .28f, w * .117f, h * .17f),
                    (-.18f * length, h * .53f, w * .418f, h * .565f),
                    (.41f * length, h * .54f, w * .396f, h * .629f),
                    (.71f * length, h * .27f, w * .103f, h * .25f));
                // The exposed seams of a row of overlapping plates follow the
                // curve of the upper spine. Larger airframes have tighter seams.
                int ribs = tier + 2;
                for (int i = 0; i < ribs; i++)
                {
                    float t = (i + .5f) / ribs;
                    float z = Mathf.Lerp(-.45f, .04f, t) * length;
                    float y = h * Mathf.Lerp(.819f, 1.121f, Mathf.Min(1, t * 1.82f));
                    b.Tube(V(s * .293f * w, y - .012f, z), V(s * .809f * w, y, z - .041f),
                        .005f, .003f, BroodBronze, 5);
                }
                // Taper the wheel fairing back into the keel. The gear folds
                // forwards from the same fixed pivot on every light aircraft.
                if (w < .34f)
                {
                    b.Rib(V(s * .081f, -.019f, -.244f), V(s * .216f, -.031f, -.273f),
                        V(s * .328f, -.024f, -.297f), .127f, .048f, f, f.Plate, blunt: .53f);
                    b.Loft(s * .318f, Joint, f.Plate, .75f,
                        (-.414f, -.021f, .016f, .013f), (-.295f, -.024f, .061f, .038f),
                        (-.08f, -.018f, .057f, .043f), (.032f, -.014f, .032f, .029f));
                }
            }
            if (tier < 4) design.Profile = lift ? V(.973f, .93f, 1.137f) : V(.957f, .826f, 1.154f);
            FlightCabin(b, d.Role, tier, Mathf.Min(w, .158f), h, length, f);
            AirData(b, f, w, h, length, !lift);
            if (lift) XebyllLift(design, d, tier, f, w, h, length);
            else XebyllWing(design, d, tier, f, w, h, length);

            for (int i = 0; i < d.Guns.Length; i++)
            {
                if (d.Role is Role.Bomber or Role.TorpedoBomber)
                {
                    float r = d.Guns[i].Barrels == 3 ? .046f : .058f;
                    b.Hull(Chamfer, 0, .08f, w * .947f, .4f, -h - .036f, -.03f, FieldBronze, Dark);
                    XebyllVents(design, d, f, i, V(0, -h - .075f, .08f), Vector3.down, r);
                }
                else if (d.Role == Role.Fighter && d.Guns[i].Kind is ShotKind.Disruptor or ShotKind.Beam)
                {
                    // The nose socket lets Sun Ash's optic move independently
                    // of the fixed pair of guided ports below it.
                    Vector3 pivot = V(0, .025f, length + .036f);
                    b.Tube(V(0, .011f, length * .872f), pivot, .076f, .053f, f.Plate, 12, Joint);
                    var eye = new Forge();
                    Vector3 tip = Vector3.forward * .156f;
                    BroodOptic(eye, Vector3.back * .053f, tip, .046f);
                    Articulate(design, eye, pivot, Motion.Gun, i, tip: tip);
                }
                else if (d.Role == Role.Fighter)
                    XebyllVents(design, d, f, i, V(0, -.05f, length * .955f), Vector3.forward, .035f);
                else if (i == 0)
                {
                    // Place the chin cup ahead of the retracting nose wheel.
                    float z = length * .52f + .343f;
                    b.Hull(Chamfer, 0, z, .165f, .153f, -.098f, -.036f, Joint, FieldBronze, .14f);
                    XebyllMouth(design, d, f, i, V(0, -.116f, z), .553f);
                }
                else if (d.Guns[i].Kind == ShotKind.Beam)
                    CrownSight(design, f, i, h);
                else if (d.Guns[i].Kind == ShotKind.AntiMissile)
                {
                    // The aft socket stays below the central arm's sweep.
                    float z = -.82f * length;
                    b.Hull(Circle12, 0, z, .123f, .125f, .04f, .161f, Joint, FieldBronze);
                    XebyllMouth(design, d, f, i, V(0, .17f, z), .448f);
                }
                else
                {
                    b.Hull(Circle12, 0, -.21f, .168f, .168f, h * .64f, h + .115f, Joint, FieldBronze);
                    XebyllMouth(design, d, f, i, V(0, h + .122f, -.21f), .84f);
                }
            }
        }

        // The six lift fans surround Scoriac Crown. An optical arm revolves
        // above them so its lens can also follow aircraft crossing below.
        void CrownSight(Design design, Finish f, int slot, float h)
        {
            Vector3 root = V(0, h + .181f, 0);
            Vector3 hinge = V(0, .443f, 1.54f);
            design.Hull.Shell(0, Joint, f.Plate, .62f, (h - .024f, 0, .256f, .25f),
                (h + .126f, 0, .158f, .15f), (root.y, 0, .162f, .162f));
            var arm = new Forge();
            arm.Post(0, 0, -.013f, .139f, .147f, FieldBronze);
            arm.Loft(0, Joint, f.Plate, .71f, (-.466f, .147f, .09f, .064f),
                (-.302f, .154f, .163f, .138f), (.031f, .168f, .14f, .104f),
                (.395f, .317f, .107f, .076f), (1.213f, .434f, .112f, .058f));
            arm.Box(0, -.253f, .1f, .087f, .271f, .294f, f.Stripe);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 cheek = hinge + Vector3.right * (s * .137f);
                Vector3 conduit = V(s * .092f, .411f, 1.192f);
                arm.Tube(V(s * .086f, .197f, .157f), conduit, .044f, .031f, FieldBronze);
                arm.Tube(conduit, cheek, .069f, .055f, f.Plate);
                arm.Tube(cheek, hinge, .05f, .043f, Steel, 10, FieldBronze);
            }
            Articulate(design, arm, root, Motion.Traverse, slot);
            var sight = new Forge();
            Vector3 tip = Vector3.forward * .258f;
            BroodOptic(sight, Vector3.back * .131f, tip, .092f);
            Articulate(design, sight, root + hinge, Motion.Gun, slot, axis: hinge, tip: tip);
        }

        void XebyllWing(Design design, Spec d, int tier, Finish f, float w, float h, float length)
        {
            // The leading section carries the nacelles. Only the thin trailing
            // panels deflect with the bank, leaving the propulsion axis fixed.
            Forge b = design.Hull;
            var (span, root, elbow, tip, chord, trailing) = d.Role switch
            {
                Role.Scout when tier == 1 => (1.44f, .31f, .282f, .13f, .205f, -.24f),
                Role.Scout => (1.81f, .529f, .123f, -.522f, .168f, -.315f),
                Role.Radar => (1.65f, .429f, .327f, -.147f, .252f, -.34f),
                Role.Fighter when tier == 1 => (1.012f, .746f, .204f, -.491f, .182f, -.514f),
                Role.Fighter => (1.182f, 1.043f, .196f, -.748f, .149f, -.705f),
                Role.Bomber when tier == 3 => (1.982f, .744f, .23f, -.692f, .265f, -.783f),
                Role.Bomber when tier == 2 => (1.712f, .401f, .28f, .06f, .328f, -.442f),
                Role.TorpedoBomber => (1.434f, .337f, .113f, -.218f, .204f, -.539f),
                _ => (1.342f, .526f, .384f, -.115f, .296f, -.52f)
            };
            design.Width = span;
            bool scout = d.Role == Role.Scout;
            bool heavy = d.Role == Role.Bomber && tier == 3;
            bool single = scout && tier == 1;
            bool coastal = d.Role == Role.Bomber && tier == 2;
            if (single) FlightPod(b, 0, .077f, -1.039f, .068f, .717f, 3, f);
            // The inspection pane fits between the upper intake shoulders.
            // Bombers have separate culture bays, the radar carries a mast.
            if ((scout && !single) || d.Role == Role.Fighter)
                BroodCell(b, V(0, h + .008f, -.183f * length), w * .465f, length * .241f, .037f, f);
            for (int s = -1; s <= 1; s += 2)
            {
                float rise = coastal ? -.095f : .034f;
                Vector3 shoulder = V(s * w * .47f, 0, root);
                Vector3 bend = V(s * span * .47f, rise, elbow);
                Vector3 corner = V(bend.x, rise, trailing);
                Vector3 outer = V(s * span * .929f, .076f, tip);
                Vector3 hinge = outer - Vector3.forward * chord;
                Vector3 end = V(s * span, coastal ? .221f : .103f, tip - chord * .34f);
                Airfoil(b, shoulder, bend, corner, V(shoulder.x, 0, trailing), h * .64f, .031f, f, false);
                Airfoil(b, bend, outer, hinge, corner, .031f, .012f, f, true);
                Airfoil(b, outer, end, end - Vector3.forward * chord * .72f, hinge, .012f, .006f, f, false);
                Vector3 axis = hinge - corner;
                var tab = new Forge();
                Airfoil(tab, Vector3.zero, axis, axis - Vector3.forward * .072f,
                    Vector3.back * (heavy ? .184f : .12f), .016f, .009f, f, false);
                b.Tube(corner, hinge, .01f, .006f, FieldRubber);
                Articulate(design, tab, corner, Motion.Aileron, axis: axis.normalized);

                float x = d.Role == Role.Fighter ? .247f : scout ? .224f : .387f;
                float radius = scout ? .071f : heavy ? .124f : .094f;
                // Keep each inlet just ahead of the swept leading edge, even
                // where the outer engines sit lower on the maritime wing.
                float Intake(float offset) =>
                    Mathf.Lerp(root, elbow, Mathf.InverseLerp(w * .47f, span * .47f, offset));
                if (!single)
                    FlightPod(b, s * x, coastal ? -.025f : .029f, -.817f * length, radius,
                        .817f * length + Intake(x) + .052f, 3, f);
                if (heavy) FlightPod(b, s * .739f, .064f, -.867f, .087f, .919f + Intake(.739f), 3, f);
                else FlightFin(b, s, single ? .054f : x, single ? .048f : .036f + radius * .54f,
                    -.609f * length, scout ? .202f : .286f, 3, f);
                if (scout || d.Role == Role.Radar || coastal)
                    Airfoil(b, V(s * .049f, .042f, -.627f), V(s * .574f, .106f, -.811f),
                        V(s * .574f, .106f, -.934f), V(s * .049f, .042f, -.947f), .027f, .014f, f, false);
            }
            if (scout || d.Sonar > 0)
            {
                float z = .717f * length;
                b.Tube(V(0, -.045f, z), V(0, -h - .062f, z), .087f, .063f, Joint, 10, Glass);
                b.Tube(V(0, -h, z), V(0, -h, z + .087f), .048f, .041f, FieldBronze, 10, FieldGlass);
            }
            if (d.Role == Role.Radar)
            {
                b.Post(0, -.188f, .087f, .281f, .074f, Joint);
                var array = new Forge();
                array.Shell(0, Joint, f.Plate, .834f, (-.038f, 0, .475f, .114f),
                    (.045f, 0, .54f, .146f), (.093f, 0, .381f, .089f));
                array.Box(0, 0, .284f, .041f, .088f, .099f, f.Stripe);
                Articulate(design, array, V(0, .293f, -.188f), Motion.Sweep);
            }
        }

        void XebyllLift(Design design, Spec d, int tier, Finish f, float w, float h, float length)
        {
            Forge b = design.Hull;
            bool cargo = d.Role == Role.Transport;
            bool salvage = d.Id == "3.fighter2";
            bool nursery = tier == 4;
            var (pairs, radius, reach) = d.Role switch
            {
                Role.Transport when tier == 1 => (1, .459f, .869f),
                Role.Transport => (2, .433f, 1.015f),
                _ when nursery => (3, .395f, 1.109f),
                _ when salvage => (2, .321f, .706f),
                _ => (1, .492f, .887f)
            };
            design.Width = reach + radius;
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < pairs; i++)
                {
                    float row = i - (pairs - 1) * .5f;
                    float z = row * length * (nursery ? .677f : .906f);
                    float x = s * (reach - .132f * Mathf.Abs(row));
                    float joint = x - s * radius * .886f;
                    float root = w * .501f * s;
                    // Keep the web between the spars at strategic distance,
                    // where the small tubing drops out of the simplified mesh.
                    Vector3 Inner(int side) => V(root, .018f, z + side * radius * .491f);
                    Vector3 Outer(int side) => V(joint, .051f, z + side * radius * .204f);
                    b.Quad(Inner(-1), Outer(-1), Outer(1), Inner(1), f.Carbon, Vector3.up);
                    b.Quad(Inner(-1), Outer(-1), Outer(1), Inner(1), Joint, Vector3.down);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 hinge = Inner(side);
                        Vector3 rim = Outer(side);
                        b.Tube(hinge, rim, .052f, .034f, f.Plate, 8, f.Edge);
                        b.Tube(hinge + Vector3.up * .046f, rim, .018f, .012f, FieldBronze, 6);
                    }
                    // A replaceable bundle runs between the hardpoints above
                    // the web. Close the anchors over the two ends.
                    b.Hull(Carapace, s * w * .779f, z, w * .187f, .097f, -.009f, .108f, Joint, f.Plate);
                    for (int strand = -1; strand <= 1; strand++)
                    {
                        float line = z + strand * .039f;
                        Vector3 a = V(s * w * .89f, .087f, line), c = V(joint, .071f, line);
                        b.Tube(a, c, .014f, .011f, BroodMuscle, 6);
                        b.Tube(Vector3.Lerp(a, c, .78f), c, .016f, .013f, BroodBronze, 6);
                    }
                    LiftFan(design, x, z, radius, 3, f);
                }
                if (cargo)
                {
                    // Keep the sling bays directly under the fan centerline.
                    float spacing = length * 1.137f / d.Capacity;
                    for (int i = 0; i < d.Capacity; i++)
                    {
                        float z = spacing * (i - (d.Capacity - 1) * .5f);
                        b.Hull(Chamfer, s * w * .74f, z, w * .234f, .43f * spacing,
                            -.258f, .027f, FieldBronze, f.Plate);
                        b.Box(s * w * .767f, z, w * .231f, .09f * spacing, -.268f, -.208f, f.Stripe);
                    }
                }
                else if (salvage)
                {
                    // Twin reclaim intakes feed the reservoir behind the swivel.
                    float x = s * w * .631f;
                    b.Tube(V(x, -.026f, -.308f), V(x, -.201f, -.48f), .126f, .096f, FieldRubber);
                    b.Tube(V(x, -.194f, -.48f), V(x, -.252f, -.48f), .102f, .117f, Steel, 12, Dark);
                }
                if (pairs == 1) FlightFin(b, s, w * .474f, .034f, -.606f * length, .242f, 3, f);
            }
            if (cargo)
                b.Hull(Chamfer, 0, 0, w * .757f, length * .627f, -.254f, -.074f, Joint, f.Carbon);
            if (nursery)
            {
                // Three parallel growth bays correspond to the three escort craft.
                for (int i = -1; i <= 1; i++)
                    XebyllHatch(b, V(i * .293f, h, -.824f), .114f, .364f, .106f, f);
            }
        }

        // Segmented jackets protect the circulation mains below the weather
        // deck. The inspection chamber stays accessible outside the rails.
        private static void XebyllChannels(Design design, Spec d, Finish f, float beam, float deck)
        {
            bool hatchery = d.Role == Role.Carrier;
            bool gallery = d.Role == Role.Battleship;
            Forge b = design.Hull;
            float offset = hatchery || gallery ? .122f : .051f;
            float span = beam + offset;
            float aft = hatchery ? -1.434f : d.Role == Role.Cruiser ? -.082f : -1.21f;
            float bow = hatchery ? 1.132f : .871f;
            float top = deck + (hatchery ? .028f : .004f);
            int count = hatchery ? 8 : d.Role == Role.Cruiser ? 3 : d.Tier + 3;
            float step = (bow - aft) / count;
            design.Width = span + .055f;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * span;
                float root = hatchery ? .334f : beam - .051f;
                b.Loft(s * (root + span) * .5f, Joint, f.Plate, .69f,
                    (aft, top - .06f, .019f, .036f),
                    (aft + step * .68f, top - .063f, (span - root) * .56f, .054f),
                    (bow - step * .67f, top - .057f, (span - root) * .57f, .05f),
                    (bow, top - .048f, .022f, .019f));
                b.Tube(V(x, top - .05f, aft + .79f * step), V(x, top - .05f, bow - .79f * step),
                    .028f, .022f, BroodMuscle, 8);
                // Turn the end pieces inboard along the narrowing hull.
                for (int end = -1; end <= 1; end += 2)
                {
                    float z = end < 0 ? aft : bow;
                    b.Rib(V(x, top - .048f, z - end * step), V(x, top + .034f, z - end * step * .22f),
                        V(s * root, top - .068f, z), .062f, .057f, f, f.Plate, blunt: .58f);
                }
                for (int i = 1; i < count - 1; i++)
                {
                    float z = aft + (i + .5f) * step;
                    if (i == count - 2 || hatchery && i == 2)
                    {
                        BroodCell(b, V(x, top, z), .045f, step * .396f, .042f, f);
                        continue;
                    }
                    b.Loft(x, FieldBronze, f.Plate, .78f,
                        (z - step * .57f, top - .067f, .024f, .029f),
                        (z - step * .33f, top - .05f, .051f, .046f),
                        (z + step * .25f, top - .037f, .054f, .048f),
                        (z + step * .51f, top - .053f, .042f, .031f));
                }
            }
        }

        private void XebyllSubmersible(Design design, Spec d, int tier, Finish f)
        {
            Forge b = design.Hull;
            bool vault = d.Role == Role.MissileSub;
            design.Profile = vault ? V(.821f, .809f, 1.166f) : V(.881f, .894f, 1.103f);
            float w = vault ? .387f : tier == 2 ? .297f : .206f;
            float h = w * .756f;
            float l = design.Length = vault ? 1.61f : tier == 2 ? 1.516f : 1.419f;
            if (d.HullLength > 0) design.Profile = V(.727f, .781f, 2 / l);
            float span = design.Width = w + .163f;
            float sail = vault ? .532f : .309f;
            var fairing = new Finish(f.Faction, mobile: true, layer: Layer.Naval);

            // The pressure hull continues through the gaps between grown panels.
            b.Loft(0, Joint, f.Plate, .879f,
                (-l + .08f, 0, h * .61f, h * .61f), (-l * .766f, 0, w * .69f, h * .78f),
                (-l * .466f, 0, w * .91f, h * .977f), (0, 0, w, h),
                (l * .518f, 0, w, h), (l * .82f, 0, w * .88f, h * .891f),
                (l * .976f, -.011f, tier == 2 ? .206f : .142f, .085f));
            MarineJet(b, 0, 0, -l, h * .592f, FieldBronze);
            var planes = new Forge();
            for (int s = -1; s <= 1; s += 2)
            {
                b.Hull(Chamfer, s * span * .56f, -.794f * l, span * .448f, .096f,
                    -.016f, .029f, Joint, f.Plate, .103f, s * 16);
                planes.Hull(Chamfer, s * w, 0, .157f, .092f, -.012f, .035f, Joint, fairing.Plate, .085f, s * 12);
                float x = s * w * .819f;
                // Long, flush fairings keep the intake mouths clear of the dive planes.
                b.Loft(x, FieldRubber, fairing.Plate, .74f,
                    (-.817f, h * .31f, w * .069f, h * .13f), (-.569f, h * .41f, w * .235f, h * .351f),
                    (.361f, h * .45f, w * .262f, h * .37f), (.639f, h * .4f, w * .171f, h * .29f),
                    (.756f, h * .34f, w * .07f, h * .137f));
                if (!vault)
                    BroodCell(b, V(x, h * .77f, -.151f), .176f * w, .326f, h * .21f, fairing);
            }
            Articulate(design, planes, V(0, 0, .397f * l), Motion.Flap);
            b.Shell(0, f.Plate, FieldBronze, .723f, (.008f, -.817f * l, .042f, .174f),
                (.224f, -.869f * l, .018f, .077f));
            if (d.Id == "3.submarine1" || d.Id == "3.submarine2")
                XebyllEelSail(design, h, sail, fairing, longSail: d.Id == "3.submarine2");
            else if (d.Id == "3.missilesub3")
            {
                // The raised sail fairing runs aft to the forward lip of the launch vault.
                b.Hull(EelFoil, 0, sail + .023f, .104f, .339f, h - .044f, h + .043f,
                    FieldBronze, f.Plate, .29f);
                XebyllEelSail(design, h + .027f, sail + .045f, fairing, longSail: true);
            }
            else
            {
                b.Shell(0, FieldBronze, f.Plate, .683f, (h * .78f, sail, .081f, .263f),
                    (h + .09f, sail, .063f, .167f), (h + .171f, sail - .04f, .045f, .108f));
                b.Hull(Chamfer, 0, sail, .056f, .108f, h + .124f, h + .147f, Glass, FieldBronze);
                b.Post(0, sail - .085f, h + .14f, h + .231f, .014f, Steel);
                b.Post(0, sail + .013f, h + .148f, h + .252f, .007f, Joint);
                var scope = new Forge();
                scope.Hull(Chamfer, 0, .008f, .053f, .044f, -.009f, .043f, Joint, FieldBronze);
                scope.Box(0, .05f, .042f, .006f, .009f, .032f, FieldGlass);
                scope.Box(0, -.012f, .031f, .007f, .041f, .046f, f.Stripe);
                Articulate(design, scope, V(0, h + .226f, sail - .085f), Motion.Sweep);
            }
            if (vault)
            {
                b.Hull(Chamfer, 0, -.182f, .226f, .409f, h * .83f, h + .064f, FieldBronze, f.Plate);
                b.Hull(Circle12, 0, -.382f, .163f, .163f, h + .057f, h + .074f, Joint, FieldBronze);
                XebyllVents(design, d, f, 0, V(0, h + .072f, .007f), Vector3.up, .149f);
                XebyllHatch(b, V(0, h, -.786f), .131f, .154f, .058f, f);
            }
            else XebyllHatch(b, V(0, h, -.346f), .54f * w, tier == 2 ? .352f : .247f, .047f, f);
            XebyllVents(design, d, f, vault ? 1 : 0, V(0, -.012f, l), Vector3.forward,
                tier == 1 ? .046f : .037f);
        }

        private void XebyllSwimmer(Design design, Spec d, int tier, Finish f)
        {
            if (d.Layer == Layer.Sub)
            {
                XebyllSubmersible(design, d, tier, f);
                return;
            }

            Forge b = design.Hull;
            var (w, length, deck) = d.Role switch
            {
                Role.Frigate => (.29f, 1.352f, .163f),
                Role.Destroyer => (.405f, 1.464f, .194f),
                Role.Cruiser => (.366f, 1.552f, .183f),
                Role.Battlecruiser => (.298f, 1.731f, .167f),
                Role.Battleship => (.487f, 1.658f, .225f),
                Role.Carrier => (.534f, 2.065f, .198f),
                _ => (.288f, 1.047f, .159f)
            };
            design.Length = length;
            design.Width = w * 1.126f;
            bool carrier = d.Role == Role.Carrier;
            // The hatchery has a fixed berth and deck height shared with its
            // aircraft. Give it a longer runway directly in deck coordinates.
            design.Profile = d.Role switch
            {
                Role.Carrier => Vector3.one,
                Role.Battleship => V(.757f, .746f, 1.194f),
                Role.Destroyer or Role.Cruiser => V(.814f, .781f, 1.163f),
                Role.Sonar => V(.829f, .812f, 1.109f),
                _ => V(.852f, .805f, 1.106f)
            };
            ShipLines(b, w, length, deck, 3, carrier, false, f);
            for (int s = -1; s <= 1; s += 2)
            {
                // Segmented fairings cover the longitudinal supply line. Both
                // terminate at a service grille directly above the pump housing.
                float x = w * s;
                float radius = Mathf.Min(w * .285f, .113f);
                MarineJet(b, x * .48f, -.014f, -length - .046f, radius, FieldBronze);
                b.Panel(x * .475f, -.885f * length, w * .22f, .069f, deck + .012f, f);
                b.Tube(V(x * .969f, .083f, -.676f * length), V(x * .922f, .093f, .532f * length),
                    .047f, .038f, FieldRubber);
                int pieces = 3 + tier;
                for (int i = 0; i < pieces; i++)
                {
                    float t = (i + .5f) / pieces;
                    float z = (-.711f + 1.271f * t) * length;
                    BroodScute(b, V(x * (.946f - .068f * t), deck + .029f, z), .17f * w,
                        .603f * length / pieces, deck);
                }
                // The handrail follows the tapered deck edge ahead of the
                // segmented side plates. A fixed height in world space makes
                // the bow read as a much larger space on the largest hulls.
                float rail = ServiceHeight(d, design.Profile.y);
                Vector3 previous = default;
                for (int i = 0; i <= 2 + tier; i++)
                {
                    float t = i / (2f + tier);
                    float rise = Mathf.Max(0, t - .41f) * .23f;
                    Vector3 foot = V(x * Mathf.Lerp(.73f, .436f, t),
                        deck * (1 + rise), length * Mathf.Lerp(.589f, .923f, t));
                    Vector3 top = foot + Vector3.up * (.94f * rail);
                    b.Tube(foot - Vector3.up * .017f, top, .075f * rail, .054f * rail, Joint, 5);
                    if (i > 0) b.Tube(previous, top, .06f * rail, .06f * rail, Steel, 5);
                    previous = top;
                }
            }

            // The sockets use the same slots as the simulation, including the
            // cruiser's third slot below the waterline and the moving air deck.
            void Mount(int slot, float z, float scale, float x = 0, float lift = 0)
            {
                float y = deck + lift;
                b.Hull(Circle12, x, z, .399f * scale, .399f * scale,
                    deck - .013f, y + .046f, Joint, FieldBronze);
                XebyllMouth(design, d, f, slot, V(x, y + .083f * scale, z), scale);
            }
            void Bow(int slot) => XebyllVents(design, d, f, slot, V(0, -.042f, length * .984f),
                Vector3.forward, .037f);
            switch (d.Role)
            {
                case Role.Sonar:
                    // Spaced hydrophone strips hang below the chined side pods.
                    design.Width = .623f;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float x = s * .519f;
                        b.Loft(x, Joint, f.Plate, .69f, (-.694f, 0, .044f, .063f),
                            (-.42f, 0, .104f, .128f), (.366f, 0, .096f, .113f), (.748f, 0, .021f, .043f));
                        b.Box(x, -.055f, .11f, .366f, -.08f, .037f, Glass);
                        for (int j = -1; j <= 1; j += 2)
                            b.Hull(Chamfer, s * .381f, j * .238f, .168f, .073f, .071f, .158f, Joint, FieldBronze);
                        b.Box(x, 0, .037f, .117f, .107f, .132f, f.Stripe);
                    }
                    XebyllFeelers(design, f, deck + .018f, 7, .362f);
                    XebyllHatch(b, V(0, deck, -.537f), .132f, .177f, .069f, f);
                    break;
                case Role.Carrier:
                    float lane = World.AircraftDeckSide(d);
                    float floor = World.AircraftDeckLevel(d);
                    b.Hull(Chamfer, lane, 0, .361f, 1.924f, .109f, floor - .029f, FieldBronze, f.Plate, .069f);
                    Runway(b, lane, 0, .316f, 1.862f, floor, f);
                    // Cultivation chambers alongside the deck feed the existing
                    // fabricators without projecting into their moving rails.
                    for (int i = -2; i <= 2; i++)
                        XebyllHatch(b, V(-.483f, .228f, i * .386f), .058f, .14f, .047f, f);
                    ShipIsland(design, V(.388f, deck, -.37f), .109f, .162f, 3, f, true);
                    Mount(0, .453f, .404f, .388f, .236f);
                    break;
                case Role.Destroyer:
                    Mount(0, .761f, .778f);
                    Bow(1);
                    ShipIsland(design, V(0, deck, .144f), .162f, .236f, 3, f, false);
                    // A stern roller and gantry recover wreckage into the central
                    // processing bed. The two reservoirs flank its working space.
                    b.Hull(Chamfer, 0, -.768f, .161f, .577f, deck - .032f, deck + .014f, Steel, Joint);
                    for (int i = 0; i < 5; i++)
                        b.Box(0, -1.209f + i * .183f, .134f, .035f, deck + .014f, deck + .029f, Steel);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float x = s * .254f;
                        XebyllHatch(b, V(x, deck + .039f, -.499f), .092f, .298f, .071f, f);
                        b.Tube(V(x, deck, -.91f), V(x, .428f, -1.112f), .052f, .041f, FieldBronze);
                        b.Tube(V(x, deck, -1.198f), V(x, .398f, -1.101f), .03f, .026f, Steel);
                    }
                    b.Tube(V(-.284f, .428f, -1.112f), V(.284f, .428f, -1.112f), .047f, .047f, Joint, 10, f.Stripe);
                    // Recovery and transfer use the same fitting on the stern gantry.
                    b.Post(0, -1.112f, .458f, .494f, .059f, FieldBronze);
                    b.Post(0, -1.112f, .492f, .508f, .044f, FieldGlass);
                    Socket(design, -1, V(0, .508f, -1.112f), Vector3.up);
                    break;
                case Role.Battleship:
                    if (d.Guns.Length > 3) Bow(3);
                    Mount(0, .93f, .754f);
                    Mount(1, .355f, .56f, lift: .227f);
                    // The offset bridge opens a clear channel for the aft
                    // air-defense bank to track across the foredeck.
                    Mount(2, -.912f, .562f, -.251f, .237f);
                    ShipIsland(design, V(.128f, deck, -.217f), .158f, .248f, 3, f, true);
                    // Each of the two spawned divers has its own waterline bay.
                    design.Width = .663f;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float x = s * .514f;
                        b.Loft(x, Joint, FieldBronze, .58f, (-1.221f, .021f, .126f, .143f),
                            (-.711f, .037f, .149f, .192f), (.411f, .042f, .136f, .166f),
                            (1.074f, .023f, .041f, .081f));
                        b.Tube(V(x, .024f, -1.166f), V(x, .024f, -1.247f), .124f, .116f, Steel, 12, Dark);
                        XebyllHatch(b, V(x, .237f, -.239f), .103f, .441f, .079f, f);
                        b.Hull(Chamfer, x, .412f, .087f, .063f, .171f, .223f, f.Plate, f.Stripe);
                    }
                    break;
                case Role.Battlecruiser:
                    Mount(0, .834f, .75f);
                    Bow(1);
                    Mount(2, -1.001f, .492f, lift: .273f);
                    ShipIsland(design, V(0, deck, -.042f), .153f, .203f, 3, f, true);
                    XebyllHatch(b, V(0, deck + .03f, -.518f), .178f, .184f, .061f, f);
                    break;
                case Role.Cruiser:
                    Mount(0, .767f, .656f, .094f, .319f);
                    Mount(1, .145f, .439f, -.218f, .058f);
                    Bow(2);
                    Mount(3, -.899f, .539f, -.189f, .145f);
                    ShipIsland(design, V(.172f, deck, -.083f), .133f, .242f, 3, f, true);
                    XebyllHatch(b, V(-.179f, deck + .021f, -.314f), .117f, .233f, .071f, f);
                    break;
                case Role.Frigate:
                    Mount(0, .632f, .589f, -.082f, .139f);
                    Mount(1, -.76f, .457f, -.101f, .22f);
                    ShipIsland(design, V(.126f, deck, -.019f), .11f, .19f, 3, f, true);
                    XebyllHatch(b, V(0, deck + .023f, -.435f), .119f, .129f, .053f, f);
                    break;
            }
        }
    }
}
