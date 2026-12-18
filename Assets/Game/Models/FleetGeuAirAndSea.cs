using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // GEU airframes have closed, load-bearing wings. The inner flap line stays
        // straight while each aileron's pivot follows the outboard trailing edge.
        private void GeuWing(Design design, Role role, int tier, float beam, float nose, Finish f, bool tanker = false)
        {
            (float span, float elbow, float root, float shoulder, float tip, float chord, float aft, float rise) =
                (role, tier) switch
                {
                    (Role.Scout, 1) => (1.462f, .688f, .264f, .129f, .015f, .148f, -.182f, .119f),
                    (Role.Scout, _) when tanker => (2.032f, .971f, .583f, .297f, -.243f, .194f, -.397f, .101f),
                    (Role.Scout, _) => (1.473f, .814f, .817f, .25f, -.824f, .146f, -.516f, .067f),
                    (Role.Radar, _) => (1.802f, .762f, .447f, .258f, -.041f, .212f, -.331f, .083f),
                    (Role.Fighter, 1) => (.926f, .53f, .781f, .23f, -.309f, .154f, -.396f, .056f),
                    (Role.Fighter, 2) => (1.142f, .593f, .601f, .279f, -.019f, .263f, -.413f, .118f),
                    (Role.Fighter, _) => (1.056f, .622f, .989f, .279f, -.457f, .196f, -.685f, .039f),
                    (Role.TorpedoBomber, _) => (1.542f, .818f, .541f, .267f, .109f, .213f, -.292f, -.085f),
                    (Role.Bomber, 1) => (1.423f, .674f, .519f, .253f, .081f, .29f, -.398f, -.049f),
                    (Role.Bomber, 2) => (1.766f, .852f, .423f, .201f, -.116f, .157f, -.372f, .128f),
                    (Role.Bomber, 3) => (2.094f, .983f, .984f, .371f, -.683f, .165f, -.673f, .047f),
                    _ => (2.171f, 1.131f, .979f, .413f, -.322f, .356f, -.832f, .127f)
                };

            Forge b = design.Hull;
            design.Width = span;
            bool observer = role == Role.Scout, fighter = role == Role.Fighter;
            bool large = role == Role.Bomber && tier >= 3;
            float thickness = tanker ? .076f : observer ? .032f : large ? .086f : .057f;
            float axis = role == Role.Bomber && tier == 2 ? -.053f : .026f;
            // The outboard-engine variants need a bridge between the main
            // wheel sockets and the fuselage at the trailing edge.
            if (tanker || role == Role.Radar || (role == Role.Bomber && tier == 1))
                b.Hull(Chamfer, 0, -.34f, .349f, .089f, -.061f, axis, Joint, f.Plate);
            var flaps = new Forge();
            Vector3 pivot = V(0, axis, aft);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 foot = V(s * beam * .47f, axis, aft);
                Vector3 kink = V(s * elbow, axis, aft);
                Vector3 lead = V(s * elbow, axis, shoulder);
                Vector3 tipFront = V(s * span, rise, tip);
                Vector3 tipBack = tipFront - Vector3.forward * chord;
                // Static dischargers on the fixed tip, clear of the aileron.
                for (int i = 0; i < 2; i++)
                {
                    Vector3 wick = Vector3.Lerp(tipBack, kink, .033f + .041f * i);
                    b.Tube(wick + .019f * Vector3.forward, wick - .088f * Vector3.forward,
                        .004f, .002f, Joint, 5);
                }
                Airfoil(b, V(foot.x, .016f, root), lead, kink, foot, thickness, thickness * .641f, f, false);
                Airfoil(b, lead, tipFront, tipBack, kink, thickness * .641f, .014f, f, true);
                float y = axis + thickness * .32f;
                // The maritime patrol plane exhausts between the twin tail booms.
                float engine = observer ? .237f : fighter ? .245f : large ? .43f :
                    role == Role.TorpedoBomber ? .224f : .372f;
                if (observer && tier == 1)
                    b.Loft(s * .313f, Joint, f.Plate, .51f, (-.958f, .037f, .024f, .02f),
                        (-.658f, .031f, .047f, .055f), (.116f, .029f, .041f, .047f));
                else if (!tanker && role != Role.Radar && !(role == Role.Bomber && tier == 1))
                    FlightPod(b, s * engine, y, -.978f, observer ? .066f : large ? .113f : .095f, 1.183f, 0, f);
                if (fighter || (role == Role.Bomber && tier == 2))
                    FlightFin(b, s, engine, y + .048f, -.569f, tier == 3 ? .272f : .361f, 0, f);
                if ((fighter && tier != 3) || role == Role.Radar || (role == Role.Bomber && tier <= 2))
                    Airfoil(b, V(s * .063f, .054f, -.593f), V(s * .613f, .148f, -.847f),
                        V(s * .613f, .148f, -.966f), V(s * .061f, .028f, -.988f), .036f, .013f, f, false);

                float depth = observer ? .101f : large ? .168f : .124f;
                Vector3 a = V(s * (observer ? .37f : large ? .61f : .43f), 0, 0);
                if (role == Role.TorpedoBomber || (role == Role.Bomber && tier == 2)) a.x = s * .536f;
                Vector3 c = V(s * (elbow - .015f), 0, 0);
                b.Tube(a + pivot, c + pivot, .012f, .009f, Joint, 5);
                Airfoil(flaps, a, c, c - Vector3.forward * depth * .69f,
                    a - Vector3.forward * depth, .021f, .012f, f, false);
                var aileron = new Forge();
                Vector3 hinge = (tipBack - kink) * .903f;
                b.Tube(kink, kink + hinge, .01f, .008f, Joint, 5);
                Airfoil(aileron, Vector3.zero, hinge, hinge - Vector3.forward * depth * .491f,
                    -Vector3.forward * depth * .81f, .018f, .011f, f, false);
                Articulate(design, aileron, kink, Motion.Aileron, axis: hinge.normalized);
            }
            Articulate(design, flaps, pivot, Motion.Flap);
            if (observer && !tanker)
            {
                if (tier == 1) FlightPod(b, 0, .018f, -1.166f, .087f, .708f, 0, f);
                float z = nose * .784f;
                b.Shell(0, Joint, f.Plate, .92f, (-.184f, z, .051f, .047f),
                    (-.124f, z, .093f, .097f), (-.033f, z, .079f, .082f));
                b.Tube(V(0, -.135f, z + .06f), V(0, -.174f, z + .107f), .052f, .042f, f.Edge, 8, Glass);
            }
            if (role == Role.Radar || (role == Role.Bomber && tier == 1))
                b.Shell(0, f.Plate, f.Stripe, .34f, (.018f, -.688f, .049f, .276f), (.141f, -.759f, .041f, .243f),
                    (.457f, -.989f, .016f, .119f));
            if (role == Role.Radar)
            {
                for (int s = -1; s <= 1; s += 2)
                    b.Tube(V(.084f * s, .082f, -.087f), V(.156f * s, .311f, -.184f), .029f, .022f, Joint);
                var disc = new Forge();
                disc.Shell(0, Joint, f.Plate, 1, (-.037f, 0, .162f, .162f),
                    (-.016f, 0, .364f, .364f), (.018f, 0, .383f, .383f), (.05f, 0, .227f, .227f));
                disc.Box(0, 0, .205f, .021f, .048f, .055f, f.Stripe);
                Articulate(design, disc, V(0, .336f, -.168f), Motion.Sweep);
            }
        }

        private static void GeuAircraft(Forge b, Role role, int tier, Finish f)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                // Local wing coordinates are measured out from the centreline.
                void Wing(Vector3 root, Vector3 tip, Vector3 outer, Vector3 inner, float depth)
                {
                    Vector3 Flip(Vector3 v) => V(s * v.x, v.y, v.z);
                    Airfoil(b, Flip(root), Flip(tip), Flip(outer), Flip(inner), depth, depth * .44f, f, true);
                }
                switch (role)
                {
                    case Role.Scout when tier == 1:
                        // A short-span observer with a raised box tail.
                        b.Box(s * .313f, -.821f, .018f, .084f, .036f, .254f, f.Plate);
                        Wing(V(0, .246f, -.756f), V(.462f, .25f, -.845f),
                            V(.462f, .25f, -.931f), V(0, .246f, -1.026f), .022f);
                        break;
                    case Role.Scout:
                        // A very fine centrebody flanked by outboard sensor canoes.
                        b.Loft(s * .674f, Joint, f.Plate, .63f,
                            (-.437f, .038f, .026f, .021f), (.118f, .046f, .107f, .086f),
                            (.576f, .033f, .079f, .061f), (.897f, .012f, .044f, .043f));
                        b.Tube(V(s * .674f, .012f, .89f), V(s * .674f, .012f, .951f),
                            .043f, .023f, Glass, 8);
                        break;
                    case Role.Radar:
                        // Long-range patrol engines and a broad dorsal fairing under the rotating array.
                        FlightPod(b, s * .834f, -.068f, -.191f, .113f, .691f, 0, f);
                        b.Box(s * .834f, -.012f, .049f, .111f, -.081f, .05f, Joint);
                        break;
                    case Role.Fighter when tier == 1:
                        b.Loft(s * .207f, Joint, f.Plate, .295f, (-.476f, -.008f, .064f, .063f),
                            (.21f, -.031f, .113f, .083f), (.579f, -.048f, .094f, .061f));
                        b.Box(s * .207f, .583f, .071f, .005f, -.087f, -.009f, Dark);
                        break;
                    case Role.Fighter when tier == 2:
                        // The escort's outboard receivers follow the wingtip.
                        b.Loft(s * 1.13f, Joint, f.Plate, .67f, (-.36f, .123f, .032f, .031f),
                            (-.233f, .123f, .068f, .067f), (.156f, .123f, .068f, .067f),
                            (.217f, .123f, .036f, .039f));
                        b.Box(s * 1.13f, .052f, .049f, .032f, .182f, .195f, f.Stripe);
                        b.Tube(V(s * 1.13f, .123f, .185f), V(s * 1.13f, .123f, .239f), .052f, .028f, Joint, 10, Glass);
                        break;
                    case Role.Fighter:
                        b.Loft(s * .25f, f.Plate, f.Edge, .382f, (-.811f, .091f, .102f, .047f),
                            (-.32f, .107f, .125f, .071f), (.342f, .081f, .108f, .067f),
                            (.836f, .04f, .025f, .019f));
                        break;
                    case Role.Bomber when tier == 1:
                        FlightPod(b, s * .794f, -.09f, -.328f, .119f, .849f, 0, f);
                        b.Hull(Chamfer, .794f * s, .007f, .063f, .179f, -.023f, .087f, Joint, f.Stripe);
                        break;
                    case Role.Bomber when tier == 2:
                        // Gull-wing coastal patrol hull with spray rails and stabilising floats.
                        b.Tube(V(s * 1.158f, -.006f, -.135f), V(s * 1.158f, -.221f, .046f),
                            .038f, .048f, Joint, 6);
                        b.Loft(s * 1.158f, Joint, f.Plate, .59f, (-.519f, -.208f, .038f, .051f),
                            (-.25f, -.243f, .079f, .077f), (.227f, -.22f, .097f, .085f),
                            (.713f, -.142f, .017f, .024f));
                        b.Loft(s * .157f, Steel, f.Plate, .33f, (-.533f, -.116f, .05f, .013f),
                            (.398f, -.146f, .094f, .067f), (1.123f, -.058f, .023f, .036f));
                        break;
                    case Role.Bomber when tier == 3:
                        b.Loft(s * .739f, f.Plate, f.Plate, .419f, (-.672f, .065f, .117f, .061f),
                            (.021f, .094f, .211f, .069f), (.462f, .077f, .043f, .036f));
                        break;
                    case Role.Bomber:
                        // Kingspan carries two outboard paired nacelles on a broad high wing.
                        b.Hull(Chamfer, s * 1.298f, -.193f, .155f, .316f, -.123f, .148f, Joint, f.Plate);
                        for (int i = 0; i < 2; i++)
                            FlightPod(b, s * (1.184f + i * .254f), -.102f, -.592f, .117f, .884f, 0, f);
                        break;
                    case Role.TorpedoBomber:
                        // Twin booms carry the high tail clear of the centreline bay.
                        b.Loft(s * .424f, Joint, f.Plate, .491f,
                            (-1.361f, .173f, .049f, .051f), (-.94f, .104f, .082f, .074f),
                            (-.261f, .073f, .106f, .082f), (.213f, .027f, .041f, .042f));
                        b.Shell(s * .424f, f.Plate, f.Edge, .457f, (.136f, -1.118f, .044f, .226f),
                            (.448f, -1.308f, .026f, .128f));
                        Wing(V(0, .432f, -1.214f), V(.511f, .431f, -1.232f),
                            V(.511f, .431f, -1.419f), V(0, .432f, -1.443f), .031f);
                        break;
                    case Role.Gunship:
                        Wing(V(.102f, .026f, .389f), V(.729f, -.053f, .253f),
                            V(.729f, -.053f, .059f), V(.102f, .027f, -.102f), .071f);
                        b.Loft(s * .691f, Joint, f.Plate, .55f, (-.182f, -.071f, .067f, .059f),
                            (.22f, -.059f, .104f, .099f), (.488f, -.051f, .066f, .068f));
                        b.Tube(V(s * .691f, -.051f, .473f), V(s * .691f, -.051f, .515f),
                            .056f, .044f, Steel, 8, Glass);
                        break;
                    case Role.Transport when tier == 1:
                        // Raised tail on twin tapered booms, behind the lift fan discs.
                        b.Loft(s * .37f, Joint, f.Plate, .413f, (-1.364f, .262f, .065f, .048f),
                            (-1.106f, .235f, .083f, .079f), (-.511f, .087f, .114f, .092f));
                        Wing(V(0, .269f, -.996f), V(.912f, .246f, -1.21f),
                            V(.899f, .238f, -1.398f), V(0, .269f, -1.376f), .058f);
                        break;
                    case Role.Transport when tier == 4:
                        // A raised twin tail leaves room for the broad drive-through cargo bay.
                        b.Loft(s * .332f, Joint, f.Plate, .364f, (-1.535f, .241f, .057f, .077f),
                            (-1.324f, .263f, .098f, .106f), (-.966f, .179f, .104f, .106f),
                            (-.533f, .113f, .061f, .058f));
                        b.Shell(s * .332f, f.Plate, f.Edge, .353f, (.248f, -1.29f, .074f, .224f),
                            (.533f, -1.449f, .043f, .145f));
                        Wing(V(0, .496f, -1.249f), V(.887f, .471f, -1.392f),
                            V(.913f, .465f, -1.532f), V(0, .509f, -1.573f), .062f);
                        b.Box(s * .192f, -1.151f, .181f, .236f, -.243f, -.042f, Steel);
                        b.Box(s * .192f, -1.346f, .166f, .022f, -.041f, -.038f, Warning);
                        // Ten recessed doors share the centre cargo floor.
                        for (int i = 0; i < 5; i++)
                        {
                            float z = .447f - i * .334f;
                            b.Hull(Chamfer, s * .18f, z, .168f, .158f, .129f, .235f, Joint, f.Plate);
                            b.Box(s * .289f, z, .019f, .071f, .234f, .24f, i == 0 ? f.Stripe : f.Edge);
                        }
                        break;
                    case Role.Transport:
                        // Broad, stepped loading ramp fairings aft of the paired fans.
                        b.Hull(Chamfer, s * .246f, -1.069f, .209f, .214f, -.124f, .116f, Joint, f.Plate);
                        b.Box(s * .232f, -1.237f, .134f, .028f, .111f, .123f, Warning);
                        b.Box(s * .292f, -.566f, .045f, .552f, .146f, .291f, Joint);
                        for (int i = 0; i < 3; i++)
                            b.Box(s * .306f, -.214f - i * .369f, .041f, .035f, .286f, .303f, Warning);
                        break;
                }
            }
            if (role == Role.Transport && tier == 2)
                GeuCase(b, f, 0, -.603f, .133f, .28f, .555f, .191f);
        }

        private static void FleetTenderBridge(Forge b, Finish f)
        {
            // Set the wheelhouse abaft the launcher, with wide wings overlooking both hulls.
            Deckhouse(b, f.Plate, Steel, (.312f, .963f, .313f, .392f),
                (.476f, .935f, .268f, .367f));
            Deckhouse(b, f.Plate, f.Edge, (.473f, 1.116f, .196f, .221f),
                (.616f, 1.133f, .167f, .192f));
            b.Hull(Chamfer, 0, .772f, .365f, .201f, .465f, .491f, Joint, f.Edge);
            Deckhouse(b, f.Plate, Steel, (.489f, .766f, .263f, .179f),
                (.575f, .766f, .253f, .169f));
            Deckhouse(b, Glass, Joint, (.575f, .766f, .253f, .169f),
                (.651f, .766f, .272f, .182f));
            b.Hull(Chamfer, 0, .766f, .291f, .201f, .65f, .673f, f.Plate, f.Edge);
            b.Hull(Chamfer, 0, .746f, .083f, .095f, .67f, .702f, Steel, Joint);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = -3; i <= 3; i++)
                    b.Tube(V(i * .064f, .574f, .766f + s * .169f),
                        V(i * .069f, .652f, .766f + s * .182f), .005f, .005f, f.Edge, 4);
                b.Box(s * .354f, .772f, .009f, .155f, .489f, .54f, f.Plate);
                b.Box(s * .354f, .898f, .01f, .021f, .54f, .553f, Lamp);
                RadioWhip(b, V(s * .215f, .671f, .865f), .168f, 0);
            }
        }

        private static void GeuTender(Forge b, Finish f, float rail, bool fleetTender = false)
        {
            // The aft slip stays open between the two service catwalks.
            b.Hull(Chamfer, -.063f, .573f, .194f, .805f, .302f, .342f, Steel, f.Plate);
            if (fleetTender) FleetTenderBridge(b, f);
            else
            {
                GeuCab(b, f, -.058f, 1.125f, .337f, .169f, .197f, .283f, glazing: .032f);
                b.Post(-.049f, 1.099f, .595f, .838f, .018f, Steel);
            }
            for (int i = 0; i < 2; i++)
                GeuCase(b, f, -.075f, -.005f + i * .392f, .339f, .156f, .18f, .181f);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .417f, z = s < 0 ? .531f : -.821f;
                b.Hull(Chamfer, x, -.491f, .18f, 1.148f, .132f, .323f, Joint, f.Plate);
                b.Box(x - s * .128f, -.941f, .009f, .593f, .322f, .328f, Warning);
                GeuCatwalk(b, x + s * .145f, -1.419f, .405f, .321f, rail);
                for (int j = 0; j < 3; j++)
                    b.Box(s * .228f, -.493f - j * .457f, .031f, .146f, .057f, .259f, Dark);
                if (fleetTender)
                {
                    b.Hull(Chamfer, x, z, .121f, .114f, .317f, .39f, Joint, f.Edge);
                    for (int leg = -1; leg <= 1; leg += 2)
                        b.Tube(V(x + leg * .084f, .384f, z), V(x + leg * .029f, .73f, z),
                            .033f, .024f, f.Plate, 4);
                    b.Box(x, z, .064f, .043f, .543f, .563f, Steel);
                    b.Post(x, z, .699f, .764f, .063f, Joint);
                }
                else
                {
                    b.Hull(Circle8, x, z, .143f, .143f, .297f, .425f, Joint, f.Edge);
                    b.Post(x, z, .412f, .795f, .054f, f.Plate);
                }
                b.Box(x, z, .078f, .062f, .754f, .811f, Warning);
                ServiceTruss(b, V(s * .179f, .735f, z), V(s * .868f, .732f, z), .061f, 7, f);
                b.Tube(V(x, .47f, z), V(s * .688f, .734f, z), .027f, .016f, Steel, 6);
                b.Tube(V(s * .856f, .747f, z), V(s * .856f, .351f, z), .007f, .007f, Joint, 5);
                b.Box(s * .856f, z, .032f, .033f, .332f, .382f, Warning);
                GeuCase(b, f, x, -1.311f, .322f, .096f, .206f, .103f);
            }
        }

        private static void GeuShip(Forge b, Role role, int tier, Finish f)
        {
            switch (role)
            {
                case Role.Frigate:
                    // The cutter carries one field engineer. Keep the stern ramp clear.
                    b.Box(0, -.872f, .203f, .548f, .152f, .177f, Joint);
                    b.Box(0, -1.298f, .185f, .181f, .174f, .202f, Steel);
                    b.Box(0, -1.452f, .18f, .019f, .202f, .207f, Warning);
                    b.Chevrons(0, -.683f, .18f, .103f, f.Badge);
                    break;
                case Role.Destroyer:
                    // A raked funnel casing feeds two separately vented uptakes.
                    Deckhouse(b, Joint, f.Plate, (.151f, -.603f, .212f, .215f),
                        (.296f, -.597f, .194f, .183f));
                    Deckhouse(b, f.Plate, f.Edge, (.294f, -.585f, .181f, .147f),
                        (.463f, -.656f, .17f, .113f));
                    break;
                case Role.Carrier:
                    // External elevator and second island leave the flight path clear.
                    b.Hull(Chamfer, -.529f, -.638f, .186f, .235f, .133f, .293f, f.Plate, Joint);
                    b.Box(-.612f, -.627f, .069f, .162f, .291f, .297f, Steel);
                    b.Box(-.646f, -.627f, .009f, .16f, .298f, .298f, Warning);
                    GeuCab(b, f, .329f, -.808f, .276f, .113f, .182f, .245f);
                    b.Post(.349f, -.811f, .515f, .849f, .026f, Joint);
                    b.Box(.349f, -.811f, .132f, .022f, .738f, .771f, f.Edge);
                    break;
                case Role.Battleship:
                    // A stepped conning tower and a massive, sloped aft funnel.
                    GeuCab(b, f, 0, -.024f, .292f, .32f, .163f, .224f);
                    b.Shell(0, f.Plate, f.Edge, .279f, (.176f, -.774f, .268f, .192f),
                        (.428f, -.799f, .237f, .148f), (.716f, -.854f, .157f, .105f));
                    b.Hull(Chamfer, 0, -.854f, .179f, .118f, .702f, .75f, Joint, Dark);
                    b.Panel(0, -.854f, .138f, .087f, .755f, f);
                    break;
                case Role.Sonar:
                    b.Tube(V(-.175f, .337f, -.423f), V(.175f, .337f, -.423f), .106f, .106f, Joint, 12);
                    b.Box(0, -1.012f, .452f, .076f, .104f, .207f, f.Plate);
                    b.Tube(V(-.292f, .343f, -1.012f), V(.292f, .343f, -1.012f), .05f, .05f, Steel);
                    b.Tube(V(0, .331f, -1.012f), V(0, .193f, -1.277f), .107f, .128f, Joint, 8, f.Stripe);
                    break;
            }

            for (int s = -1; s <= 1; s += 2)
            {
                switch (role)
                {
                    case Role.Frigate:
                        b.Hull(Chamfer, s * .248f, -.826f, .072f, .551f, .131f, .244f, f.Plate, f.Edge);
                        b.Box(s * .19f, -.874f, .013f, .5f, .179f, .184f, Warning);
                        b.Hull(Chamfer, s * .237f, -.462f, .103f, .162f, .208f, .303f, Joint, f.Plate);
                        if (s < 0) b.Panel(s * .237f, -.462f, .067f, .119f, .311f, f);
                        break;
                    case Role.Cruiser:
                        b.Hull(Chamfer, s * .244f, .148f, .134f, .237f, .127f, .271f, f.Plate, f.Edge);
                        b.Shell(s * .264f, Joint, f.Plate, .41f, (.261f, .148f, .109f, .162f),
                            (.394f, .148f, .082f, .093f));
                        b.Tube(V(s * .264f, .382f, .148f), V(s * .264f, .428f, .148f), .121f, .111f, Steel, 12);
                        b.Shell(s * .264f, f.Plate, f.Edge, 1, (.422f, .148f, .104f, .104f),
                            (.495f, .148f, .121f, .121f), (.567f, .148f, .091f, .091f), (.599f, .148f, .042f, .042f));
                        break;
                    case Role.Battleship:
                        b.Hull(Chamfer, s * .31f, -.221f, .119f, .659f, .091f, .291f, f.Plate, f.Plate, .106f);
                        for (int i = 0; i < 3; i++)
                            GeuCase(b, f, s * .318f, .177f - .374f * i, .29f, .077f, .159f, .075f);
                        b.Post(s * .295f, -.748f, .254f, .456f, .043f, Steel);
                        break;
                    case Role.Battlecruiser:
                        b.Loft(s * .242f, Joint, f.Plate, .442f, (-1.531f, .041f, .084f, .121f),
                            (-1.143f, .065f, .112f, .168f), (-.572f, .083f, .094f, .152f),
                            (-.251f, .084f, .041f, .064f));
                        b.Tube(V(s * .242f, .018f, -1.427f), V(s * .242f, .018f, -1.616f), .09f, .083f, Steel, 10, Dark);
                        b.Panel(s * .242f, -.884f, .064f, .204f, .241f, f);
                        break;
                    case Role.Sonar:
                        b.Post(s * .286f, -1.012f, .176f, .379f, .046f, Warning);
                        b.Hull(Chamfer, s * .174f, -.423f, .042f, .134f, .185f, .358f, f.Plate, Warning);
                        b.Tube(V(s * .112f, .337f, -.423f), V(s * .151f, .337f, -.423f), .144f, .144f, Warning, 12, Steel);
                        break;
                    case Role.Submarine when tier == 1:
                        b.Hull(Wedge, s * .172f, .107f, .189f, .089f, .246f, .283f, Joint, f.Plate, .185f, s * 18);
                        b.Post(s * .044f, .042f, .33f, .533f, .016f, Joint);
                        break;
                    case Role.Submarine:
                        b.Loft(s * .251f, Joint, f.Plate, .755f, (-.238f, .027f, .064f, .097f),
                            (.241f, .026f, .11f, .127f), (.722f, .048f, .051f, .079f));
                        b.Hull(Chamfer, s * .203f, .051f, .116f, .183f, .074f, .19f, Joint, f.Plate);
                        b.Box(s * .203f, .05f, .062f, .039f, .189f, .195f, f.Stripe);
                        break;
                    case Role.MissileSub:
                        b.Loft(s * .204f, Joint, f.Plate, .554f, (-1.393f, .017f, .057f, .063f),
                            (-.928f, .038f, .112f, .136f), (-.373f, .057f, .111f, .121f),
                            (.332f, .093f, .046f, .07f));
                        b.Tube(V(s * .204f, .017f, -1.311f), V(s * .204f, .017f, -1.457f), .083f, .068f, Steel, 8, Dark);
                        b.Post(s * .068f, -.614f, .451f, .664f, .017f, Joint);
                        break;
                }
            }
        }
    }
}
