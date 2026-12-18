using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        static readonly Vector3 IskurLiftProfile = V(.941f, .913f, 1.134f);

        private void IskurAirframe(Design design, Spec d, int tier, Finish f)
        {
            Forge b = design.Hull;
            if (tier < 4) design.Profile = d.FixedWing ? V(1, .864f, 1.128f) : IskurLiftProfile;
            if (!d.FixedWing)
            {
                IskurFlightDeck(design, d, tier, f);
                return;
            }

            (float w, float h, float nose) = d.Role switch
            {
                Role.Fighter when tier == 1 => (.128f, .083f, 1.297f),
                Role.Fighter => (.172f, .129f, 1.713f),
                Role.Scout when tier == 1 => (.088f, .077f, 1.012f),
                Role.Scout => (.106f, .073f, 1.246f),
                Role.Radar => (.144f, .116f, 1.189f),
                Role.TorpedoBomber => (.168f, .131f, 1.419f),
                _ when tier == 3 => (.232f, .124f, 1.401f),
                _ => (.17f, .117f, 1.266f)
            };
            // The survey drone houses its single engine in the tail. Larger
            // aircraft blend paired intakes into the shoulders of the wing.
            bool survey = d.Role == Role.Scout && tier == 1;
            float tail = survey ? -.826f : d.Role == Role.Radar ? -1.28f : -1.115f;
            bool chinLaser = d.Role == Role.Fighter && d.Guns.Length > 0 && d.Guns[0].Kind == ShotKind.Beam;
            design.Length = (nose - tail) * .5f;
            AirData(b, f, w, h, nose, true);
            b.Loft(0, f.Plate.Shade(.67f), f.Plate, .72f,
                (tail, .028f, w * (survey ? .72f : .22f), h * .32f),
                (-.58f, .022f, w * .88f, h * .77f),
                (-.21f, .006f, w, h),
                (nose * .32f, 0, w, h),
                (nose * .65f, -.012f, w * .78f, h * .87f),
                (nose * .86f, -.029f, w * .39f, h * .45f),
                chinLaser ? (nose - .168f, -.045f, .078f, .061f) : (nose, -.049f, w * .14f, h * .16f));
            if (d.Role == Role.Scout || tier == 1)
                b.Loft(0, f.Carbon, Glass, .76f, (nose * .462f, h * .72f, w * .263f, h * .34f),
                    (nose * .564f, h * .741f, w * .448f, h * .399f), (nose * .736f, h * .41f, w * .213f, h * .21f));
            else FlightCabin(b, d.Role, tier, w, h, nose, f);
            if (d.Role != Role.Radar)
                IskurHatch(b, f, 0, .106f, h + .004f, Mathf.Min(.052f / d.Radius, .43f * w));
            IskurWing(design, d.Role, tier, w, nose, f);

            if (d.Guns.Length == 0) return;
            if (chinLaser)
            {
                IskurNoseLens(design, f, nose);
                return;
            }
            Gun gun = d.Guns[0];
            var tips = new Vector3[gun.Barrels];
            bool forward = d.Role == Role.Fighter;
            for (int i = 0; i < tips.Length; i++)
            {
                float side = 2 * i - (tips.Length - 1);
                if (forward)
                {
                    float x = side * .486f;
                    var tip = V(x, -.069f, .692f);
                    tips[i] = tip;
                    var heel = V(x, -.069f, -.364f);
                    b.Tube(heel, tip - Vector3.forward * .038f, .047f, .033f, f.Edge, 10);
                    EmitterCollar(b, tip, .099f, .037f, .036f, f.Plate, Dark);
                    if (tier == 1)
                        b.Loft(x, Joint, f.Plate, .59f, (-.317f, -.03f, .035f, .044f),
                            (.162f, -.025f, .057f, .061f), (.506f, -.056f, .031f, .037f));
                }
                else
                {
                    float x = side * .536f;
                    float y = side == 0 ? -h : -.042f;
                    tips[i] = V(x, y - .101f, .096f);
                    b.Loft(x, f.Edge, f.Plate, .65f, (-.569f, y, .039f, .04f),
                        (-.218f, y, .114f, .081f), (.286f, y, .123f, .094f), (.59f, y, .032f, .042f));
                    b.Box(x, .096f, .068f, .254f, y - .097f, y - .049f, f.Carbon);
                    for (int s = -1; s <= 1; s += 2)
                        b.Box(x + s * .075f, .096f, .01f, .182f, y - .103f, y - .083f, Warning);
                }
            }
            Socket(design, 0, tips, forward ? Vector3.forward : Vector3.down);
        }

        // The turning cheek plates sit beyond the nose taper so the focusing head
        // can follow aircraft below the wing while the interceptor is banking.
        private void IskurNoseLens(Design design, Finish f, float nose)
        {
            Vector3 pivot = V(0, -.045f, nose - .111f);
            Vector3 hinge = V(0, 0, .084f);
            design.Hull.Tube(pivot - .082f * Vector3.forward, pivot, .078f, .064f, f.Edge, 12);
            var jaw = new Forge();
            jaw.Hull(Circle12, 0, 0, .069f, .069f, -.063f, .063f, Joint, Steel);
            for (int s = -1; s <= 1; s += 2)
            {
                jaw.Loft(.073f * s, f.Edge, f.Plate, .44f,
                    (-.023f, 0, .029f, .054f), (.053f, 0, .017f, .056f), (.114f, 0, .014f, .027f));
                jaw.Tube(hinge, hinge + .098f * s * Vector3.right, .036f, .031f, Steel, 10, f.Stripe);
            }
            Articulate(design, jaw, pivot, Motion.Traverse);
            var optic = new Forge();
            optic.Tube(Vector3.back * .023f, Vector3.forward * .086f, .044f, .053f, f.Plate, 12);
            var tip = Vector3.forward * .142f;
            EmitterCollar(optic, tip, .071f, .052f, .052f, f.Edge, f.Core);
            Articulate(design, optic, pivot + hinge, Motion.Gun, axis: hinge, tip: tip);
        }

        // Flush intake lip, removable ceramic cowling and a dark, recessed exit.
        private static void IskurNacelle(Forge b, Finish f, float x, float y, float tail, float front, float r)
        {
            Vector3 At(float z) => V(x, y, z);
            b.Exhaust(At(tail), r);
            float length = front - tail;
            b.Loft(x, f.Edge, f.Plate, .74f,
                (tail + .122f * length, y, .69f * r, .61f * r),
                (tail + .36f * length, y, 1.01f * r, .99f * r),
                (tail + .67f * length, y, 1.09f * r, r),
                (front, y - .046f * r, .924f * r, .808f * r));
            b.Tube(At(tail + .158f * length), At(tail), .748f * r, .616f * r, Steel, 12, f.Carbon);
            b.Tube(At(tail + .102f * length), At(tail + .084f * length), .726f * r, .719f * r, Joint, 12);
            // Seat the stators inside the ceramic lip. Every blade is located
            // from the actual intake, including the smaller outboard engines.
            b.Tube(At(front - .18f * r), At(front + .03f * r), .84f * r, .79f * r, Joint, 16, Dark);
            b.Tube(At(front), At(front + r * .24f), .24f * r, .11f * r, Steel, 10);
            for (int vane = 0; vane < 10; vane++)
            {
                float angle = vane * Mathf.PI * .2f;
                Vector3 Blade(float phase, float radius, float depth) => At(front)
                    + r * V(Mathf.Cos(angle + phase) * radius, Mathf.Sin(angle + phase) * radius, depth);
                b.Quad(Blade(0, .19f, .10f), Blade(.29f, .732f, .084f),
                    Blade(.47f, .732f, .041f), Blade(.36f, .19f, .046f), Steel, Vector3.forward);
            }
            b.Box(x, front - length * .31f, .55f * r, .022f * length, y + .73f * r, y + 1.014f * r, f.Stripe);
            for (int i = 0; i < 4; ++i)
                b.Box(x, tail + (.399f + i * .046f) * length, .401f * r, .009f * length,
                    y + .867f * r, y + 1.021f * r, Joint);
        }

        private void IskurFlightDeck(Design design, Spec d, int tier, Finish f)
        {
            Forge b = design.Hull;
            bool carrier = d.Role == Role.FlyingCarrier;
            bool cargo = d.Role == Role.Transport;
            bool light = cargo && tier == 1;
            bool decoy = d.Role == Role.AA;
            design.Width = carrier ? 1.292f : decoy ? .961f : cargo ? 1.116f : 1.168f;
            design.Length = carrier ? 1.738f : light ? 1.407f : decoy ? 1.079f : cargo ? 1.328f : 1.26f;
            if (carrier)
            {
                // The two side girders carry all six lift units. The deck stays
                // clear at the centerline used by the factory and refueling slots.
                b.Loft(0, f.Edge, f.Plate, .52f, (-1.707f, .107f, .248f, .099f),
                    (-1.263f, .058f, .304f, .191f), (-.519f, .02f, .468f, .229f),
                    (.771f, .02f, .461f, .228f), (1.738f, .157f, .26f, .077f));
                Runway(b, 0, 0, .321f, 1.628f, World.AircraftDeckLevel(d), f);
                ShipIsland(design, V(-.51f, .191f, -.22f), .111f, .164f, 2, f, true);
                VentralMount(design, V(0, -.208f, .583f), .189f, false, f, tier, 2);
                // At altitude the air screen frequently tracks below deck.
                // The keel puts the launcher below the six fans and forward laser.
                b.Shell(0, f.Edge, f.Plate, .58f, (-.605f, -.078f, .15f, .162f),
                    (-.458f, -.098f, .201f, .239f), (-.165f, -.13f, .234f, .351f));
                IskurBank(design, d, 1, f, V(0, -.605f, -.078f), .155f, .305f);
            }
            else if (decoy)
            {
                // Isofoil hovers. The two moving false contacts are represented
                // by a double-ended transponder above the launch cradle.
                b.Loft(0, f.Edge, f.Plate, .62f, (-.991f, .017f, .141f, .083f),
                    (-.543f, .006f, .332f, .151f), (.31f, 0, .349f, .17f),
                    (.792f, -.03f, .198f, .093f), (1.079f, -.036f, .089f, .046f));
                IskurBank(design, d, 0, f, V(0, -.171f, .033f), .241f, .481f);
                IskurBank(design, d, 1, f, V(0, .136f, -.423f), .128f, .284f);
                // The transponder's full sweep must clear the rear mount even
                // when that mount tracks straight ahead.
                const float mastZ = .53f;
                b.Post(0, mastZ, .084f, .271f, .054f, Steel);
                var array = new Forge();
                array.Hull(Chamfer, 0, 0, .559f, .057f, -.028f, .032f, f.Edge, f.Plate);
                for (int s = -1; s <= 1; s += 2)
                    IskurOptics(array, f, V(s * .536f, 0, 0), s * Vector3.right, .046f);
                Articulate(design, array, V(0, .266f, mastZ), Motion.Sweep);
            }
            else if (cargo)
            {
                design.Skids = true;
                // Stop the light ferry's cabin ahead of the tail fan. The heavy
                // crane stretches the hold between the fore and aft lift beams.
                float width = light ? .251f : .323f;
                float tail = light ? -.801f : -1.248f;
                b.Loft(0, f.Edge, f.Plate, .52f, (tail, -.013f, width * .77f, .132f),
                    (tail + .17f, 0, width, .179f), (.526f, 0, width, .206f),
                    (.982f, -.019f, width * .82f, .163f), (1.328f, -.046f, width * .446f, .081f));
                FlightCabin(b, d.Role, tier, width * .776f, .198f, 1.318f, f);
                IskurHatch(b, f, 0, .294f, .202f, .071f / d.Radius);
                if (light)
                {
                    IskurDuct(design, f, V(0, .029f, -1.098f), .309f, V(0, .013f, -.45f));
                    IskurOptics(b, f, V(0, -.083f, 1.297f), Vector3.forward, .044f);
                }
                else IskurPort(b, f, 0, -.142f, .2f, .155f);
                float hold = light ? .585f : .79f;
                for (int i = 0; i < d.Capacity; i++)
                {
                    float z = hold * ((2f * i + 1) / d.Capacity - 1);
                    b.Hull(Chamfer, 0, z, width * .91f, hold * .96f / d.Capacity, -.287f, -.113f, Joint, Steel);
                }
            }
            else
            {
                FlightBody(b, .216f, .181f, 1.26f, true, 2, f);
                FlightCabin(b, d.Role, tier, .189f, .181f, 1.26f, f);
                VentralMount(design, V(0, -.18f, .623f), .181f, false, f, tier, 2);
                IskurBank(design, d, 1, f, V(0, .182f, -.189f), .169f, .293f);
            }

            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 At(float x, float y, float z) => V(x * s, y, z);
                if (carrier)
                {
                    ServiceDecks(design, d, b, f, s, .664f, -.527f, .529f, .093f, 2);
                    b.Loft(s * .51f, Joint, f.Plate, .49f, (-1.33f, .132f, .061f, .069f),
                        (-.904f, .114f, .104f, .109f), (-.518f, .066f, .158f, .157f), (.82f, .066f, .158f, .157f),
                        (1.332f, .093f, .058f, .093f));
                    for (int row = -1; row <= 1; row++)
                    {
                        float z = .942f * row;
                        IskurDuct(design, f, At(.961f, .033f, z), .331f, At(.46f, .045f, z), illuminatedHub: true);
                        b.Box(s * .534f, z, .059f, .038f, .197f, .227f, f.Stripe);
                    }
                    // Split the ferry hold around the ventral turret.
                    int bays = (d.Capacity + (s > 0 ? 1 : 0)) / 2;
                    for (int i = 0; i < bays; i++)
                    {
                        float z = .68f * ((2f * i + 1) / bays - 1);
                        b.Box(s * .394f, z, .131f, .636f / bays, -.228f, -.08f, f.Edge);
                    }
                }
                else if (decoy)
                {
                    for (int row = -1; row <= 1; row += 2)
                        IskurDuct(design, f, At(.677f, .036f, row * .492f), .284f, At(.213f, 0, row * .325f));
                }
                else if (cargo)
                {
                    IskurDuct(design, f, At(.764f, .058f, light ? .512f : .679f), .352f, At(.152f, .018f, .361f));
                    if (!light)
                        IskurDuct(design, f, At(.764f, .058f, -.737f), .352f, At(.152f, .018f, -.481f));
                    float rail = light ? .298f : .367f;
                    float length = light ? .566f : .746f;
                    const float skid = -.32f + .025f;
                    for (int end = -1; end <= 1; end += 2)
                        b.Tube(At(rail * .72f, .061f, end * length), At(rail, skid, end * length), .031f, .021f, Steel, 8, Warning);
                    b.Tube(At(rail, skid, -length - .082f), At(rail, skid, length + .082f), .025f, .025f, Joint);
                    b.Hull(Chamfer, rail * s, -.04f, .089f, length * .92f, -.012f, .135f, f.Edge, f.Plate);
                    b.Panel(rail * s, -.211f, .043f, .136f, .139f, f);
                }
                else
                {
                    IskurDuct(design, f, At(.757f, .053f, .141f), .411f, At(.121f, .038f, .071f));
                    Airfoil(b, At(.131f, .016f, -.105f), At(.433f, .017f, -.221f),
                        At(.433f, .017f, -.773f), At(.104f, .016f, -.902f), .066f, .042f, f, false);
                    FlightFin(b, s, .39f, .077f, -.726f, .244f, 2, f);
                }
                if (carrier)
                    IskurNacelle(b, f, s * .51f, .027f, -1.491f, -.734f, .123f);
                else
                    IskurNacelle(b, f, s * (decoy ? .313f : cargo && !light ? .32f : .39f), .015f,
                        decoy ? -.947f : -1.043f, -.253f, .091f);
            }
        }

        private void IskurWing(Design design, Role role, int tier, float beam, float nose, Finish f)
        {
            // Long, lightly tapered wings for the observers, clipped deltas for
            // the interceptors, and a deep center section over the strike bays.
            (float span, float kink, float root, float elbow, float aft, float sweep, float chord, float rise) =
                (role, tier) switch
                {
                    (Role.Scout, 1) => (1.53f, .517f, .255f, .173f, -.326f, .009f, .148f, .104f),
                    (Role.Scout, _) => (1.892f, .734f, .831f, .274f, -.468f, -.771f, .139f, .049f),
                    (Role.Fighter, 1) => (.91f, .561f, .718f, .123f, -.516f, -.314f, .203f, .061f),
                    (Role.Fighter, 2) => (1.19f, .682f, .795f, .351f, -.455f, -.153f, .301f, .094f),
                    (Role.Fighter, _) => (1.083f, .676f, 1.15f, .173f, -.672f, -.612f, .165f, .037f),
                    (Role.Radar, _) => (1.741f, .836f, .397f, .304f, -.316f, .027f, .211f, .113f),
                    (Role.TorpedoBomber, _) => (1.548f, .917f, .476f, .368f, -.344f, .174f, .383f, .076f),
                    (Role.Bomber, 1) => (1.253f, .754f, .571f, .297f, -.469f, -.122f, .313f, .018f),
                    (Role.Bomber, 2) => (1.442f, .819f, .804f, .118f, -.562f, -.362f, .234f, .147f),
                    _ => (1.966f, 1.108f, 1.017f, .171f, -.729f, -.488f, .264f, .023f)
                };
            design.Width = span;
            Forge b = design.Hull;
            var flap = new Forge();
            Vector3 flapAxis = V(0, 0, aft);
            bool scout = role == Role.Scout;
            bool single = scout && tier == 1;
            bool heavy = role == Role.Bomber && tier >= 3;
            bool marine = role == Role.TorpedoBomber || (role == Role.Bomber && tier == 2);
            float jet = role == Role.Fighter ? .308f : scout ? .24f : .419f;
            float radius = scout ? .062f : heavy ? .116f : .093f;
            float flapStart = single ? .366f : heavy ? .875f : marine ? .677f : jet + 1.19f * radius;
            float depth = scout ? .108f : .157f;
            float Intake(float x) => Mathf.Lerp(root, elbow, Mathf.InverseLerp(beam * .41f, kink, x)) + .021f;

            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 At(float x, float y, float z) => V(x * s, y, z);
                Vector3 a = At(beam * .41f, 0, root);
                Vector3 mid = At(kink, 0, elbow);
                Vector3 end = At(span, rise, sweep);
                Vector3 last = end - Vector3.forward * chord;
                Vector3 corner = At(kink, 0, aft);
                Vector3 foot = At(beam * .54f, 0, aft);
                Airfoil(b, a, mid, corner, foot, scout ? .04f : heavy ? .087f : .062f, .032f, f, false);
                Airfoil(b, mid, end, last, corner, .032f, .009f, f, true);

                // The flap clears both the nacelles and the paired underside
                // bays. Ailerons rotate about the swept outer panel's hinge.
                Vector3 start = At(flapStart, 0, aft);
                Vector3 tab = At(kink - .013f, 0, aft);
                Airfoil(flap, start - flapAxis, tab - flapAxis,
                    tab - flapAxis - Vector3.forward * (depth * .69f),
                    start - flapAxis - Vector3.forward * depth, .017f, .012f, f, false);
                b.Tube(start, tab, .012f, .009f, Joint, 6);
                Vector3 hinge = (last - corner) * .91f;
                var aileron = new Forge();
                Airfoil(aileron, Vector3.zero, hinge, hinge - Vector3.forward * (depth * .37f),
                    -Vector3.forward * (depth * .73f), .015f, .009f, f, false);
                b.Tube(corner, corner + hinge, .011f, .006f, Joint, 6);
                Articulate(design, aileron, corner, Motion.Aileron, axis: hinge.normalized);

                if (!single)
                    IskurNacelle(b, f, s * jet, .014f, -.906f, Intake(jet), radius);
                if (heavy)
                    IskurNacelle(b, f, s * .739f, .011f, -.742f, Intake(.739f), .085f);
                else if (single)
                    FlightFin(b, s, .043f, .044f, -.654f, .249f, 2, f);
                else if (!scout)
                    FlightFin(b, s, jet, .061f, -.671f, role == Role.Fighter ? .31f : .254f, 2, f);

                // Bridge the thin wing skin to the main gear pivots on approach.
                if (single || role == Role.Radar || role == Role.TorpedoBomber)
                    b.Loft(s * .308f, Joint, f.Plate, .56f, (-.416f, -.009f, .027f, .022f),
                        (-.34f, -.016f, .049f, .043f), (-.146f, -.004f, .036f, .022f));

                if (role == Role.TorpedoBomber)
                {
                    // Endurance pods on the outer panels, away from the bays.
                    b.Loft(s * span, f.Edge, f.Plate, .72f, (last.z - .117f, rise, .017f, .027f),
                        (last.z, rise, .073f, .067f), (end.z, rise, .073f, .068f),
                        (end.z + .153f, rise, .026f, .028f));
                }
                if (role == Role.Radar || role == Role.TorpedoBomber || (role == Role.Bomber && tier == 1))
                    Airfoil(b, At(.06f, .055f, -.669f), At(.499f, .104f, -.891f),
                        At(.499f, .104f, -1.012f), At(.039f, .042f, -.966f), .028f, .011f, f, false);
            }
            Articulate(design, flap, flapAxis, Motion.Flap);
            // A dorsal intake clears the narrow survey fuselage.
            if (single) IskurNacelle(b, f, 0, .081f, -.917f, -.243f, .071f);
            if (scout || role == Role.Radar)
            {
                float z = nose * .65f;
                float r = role == Role.Radar ? .089f : .053f;
                b.Shell(0, Steel, f.Plate, 1, (-.092f - r, z, .52f * r, .56f * r),
                    (-.112f, z, r, r), (-.031f, z, .73f * r, .81f * r));
                b.Tube(V(0, -.117f, z), V(0, -.136f, z + r), .58f * r, .49f * r, Joint, 10, Glass);
            }
            if (role == Role.Radar)
            {
                // The sweeping antenna is enclosed in a low-profile radome.
                b.Shell(0, f.Edge, f.Plate, .64f, (.073f, -.154f, .11f, .27f),
                    (.243f, -.185f, .056f, .156f), (.32f, -.192f, .059f, .11f));
                var array = new Forge();
                array.Shell(0, f.Edge, f.Plate, .79f, (-.067f, 0, .264f, .099f),
                    (-.029f, 0, .538f, .155f), (.027f, 0, .532f, .151f), (.061f, 0, .445f, .108f));
                array.Box(0, 0, .072f, .103f, .061f, .064f, f.Stripe);
                Articulate(design, array, V(0, .362f, -.192f), Motion.Sweep);
            }
        }
    }
}
