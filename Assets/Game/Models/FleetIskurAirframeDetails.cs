using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // Farpoint
        static void IskurFarpointDetails(Forge b, Finish f)
        {
            // The wingtip forks carry a wide-baseline optical pair clear of the ailerons.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(x * side, y, z);
                b.Loft(side * 1.706f, f.Badge, f.Plate, .58f,
                    (-.204f, .108f, .011f, .009f), (-.152f, .109f, .033f, .021f),
                    (.004f, .109f, .034f, .023f), (.058f, .11f, .013f, .01f));
                IskurFork(b, f, At(1.706f, .118f, 0), At(1.795f, .245f, -.119f),
                    At(1.706f, .118f, -.151f), .038f, V(-side, .7f, 0));
                float podX = side * 1.795f;
                b.Loft(podX, f.Edge, f.Plate, .53f,
                    (-.333f, .268f, .012f, .013f), (-.216f, .264f, .051f, .041f),
                    (.049f, .264f, .051f, .041f), (.093f, .262f, .038f, .035f));
                b.Hull(Pierced, podX, -.084f, .033f, .127f, .296f, .313f, f.Edge, f.Badge);
                b.Box(podX, -.158f, .018f, .021f, .308f, .315f, f.Stripe);
                b.Box(podX, -.034f, .007f, .046f, .311f, .316f, f.Conduit);
                b.Box(podX, -.001f, .0075f, .012f, .314f, .318f, f.Core);
                b.Box(side * 1.844f, -.083f, .004f, .119f, .248f, .278f, f.Carbon);
                b.Box(side * 1.848f, -.083f, .002f, .108f, .253f, .273f, Glass);
                IskurOptics(b, f, At(1.795f, .262f, .075f), At(.132f, -.155f, .979f), .037f);
            }
        }

        // Lensbird
        static void IskurLensbirdDetails(Forge b, Finish f)
        {
            // Inward-canted relay fins share the survey cameras' fixed wingtip fairings.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                float tip = side * 1.497f;
                b.Loft(tip, f.Badge, f.Plate, .71f,
                    (-.205f, .102f, .012f, .01f), (-.136f, .102f, .039f, .032f),
                    (-.031f, .101f, .054f, .043f), (.034f, .097f, .049f, .036f),
                    (.061f, .091f, .033f, .026f));
                IskurSpar(b, f, At(1.497f, .101f, -.079f), At(1.395f, .271f, -.23f),
                    .056f, .032f, .015f, At(1, .6f, 0));
                b.Loft(tip, f.Carbon, f.Conduit, .68f,
                    (.016f, .098f, .054f, .041f), (.033f, .097f, .052f, .039f));
                IskurOptics(b, f, At(1.508f, .084f, .042f), At(.35f, -.51f, .785f), .036f);
                b.Tube(At(1.497f, .102f, -.193f), At(1.497f, .102f, -.211f), .018f, .012f, f.Edge, 8, Lamp);
            }
        }

        // Needleglass
        static void IskurNeedleglassDetails(Forge b, Finish f)
        {
            // A stereo survey camera rides each wing bend. The closed tips return to the fixed skin ahead of the ailerons.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                float camera = side * .708f;
                b.Loft(camera, f.Edge, f.Plate, .58f,
                    (-.252f, .011f, .018f, .011f), (.062f, .022f, .104f, .071f),
                    (.275f, .017f, .132f, .076f), (.407f, .009f, .097f, .052f),
                    (.435f, .004f, .084f, .042f));
                b.Loft(camera, f.Carbon, Glass, .48f,
                    (.428f, .003f, .083f, .041f), (.467f, -.005f, .071f, .033f));
                for (int lens = -1; lens <= 1; lens += 2)
                {
                    float x = .708f + lens * .032f;
                    float r = lens < 0 ? .025f : .017f;
                    b.Tube(At(x, -.005f, .465f), At(x, -.005f, .471f), r, r, Steel, 10, f.Conduit);
                    b.Tube(At(x, -.005f, .47f), At(x, -.006f, .475f), r * .81f, r * .7f,
                        f.Badge, 10, lens < 0 ? Glass : f.Core);
                }
                b.Hull(Pierced, camera, .169f, .065f, .091f, .084f, .097f, f.Edge, f.Badge);
                for (int slot = 0; slot < 3; slot++)
                    b.Box(camera, .114f + slot * .033f, .049f - slot * .006f, .008f, .096f, .101f, Steel);
                b.Box(camera, .223f, .018f, .006f, .096f, .1f, f.Conduit);
                b.Box(camera, .283f, .068f, .018f, .081f, .095f, f.Stripe);

                Vector3 crest = At(1.844f, .189f, -.965f);
                void Fold(Vector3 root, float chord, Vector3 thickness, bool outer)
                {
                    Vector3 Skin(float t, float depth, float lift) =>
                        Vector3.Lerp(root, crest, t) - Vector3.forward * (Mathf.Lerp(chord, .106f, t) * depth)
                        + Vector3.Lerp(thickness, At(.009f, .009f, 0), t) * lift;
                    Vector3 normal = outer ? At(1, .3f, 0) : At(-.39f, 1, 0);
                    void Band(float a, float c, float front, float high, float back, float low, Alloy paint, Vector3 n) =>
                        b.Quad(Skin(a, front, high), Skin(c, front, high), Skin(c, back, low), Skin(a, back, low), paint, n);

                    Band(0, 1, 0, 0, .17f, .85f, f.Edge, normal);
                    Band(0, 1, .17f, .85f, .26f, 1, f.Badge, normal);
                    Band(0, .29f, .26f, 1, .77f, .64f, f.Plate, normal);
                    Band(.29f, .73f, .26f, 1, .77f, .64f, outer ? f.Conduit : f.Stripe, normal);
                    Band(.73f, 1, .26f, 1, .77f, .64f, f.Plate, normal);
                    Band(0, 1, .77f, .64f, 1, 0, f.Plate.Shade(.72f), normal);
                    Band(0, 1, 1, 0, .34f, -.65f, f.Edge, -normal);
                    Band(0, 1, .34f, -.65f, 0, 0, f.Badge, -normal);
                }
                Fold(At(1.424f, .029f, -.434f), .203f, Vector3.up * .0125f, false);
                Fold(At(1.877f, .048f, -.781f), .106f, At(.012f, 0, 0), true);
                b.Tube(crest + Vector3.back * .028f, crest + Vector3.back * .065f, .014f, .012f, f.Edge, 8);
                b.Tube(crest + Vector3.back * .032f, crest + Vector3.back * .041f, .0145f, .0145f, Lamp, 8);
            }
        }

        // Parallax
        static void IskurParallaxDetails(Forge b, Finish f)
        {
            // Open ceramic frames carry the paired marking lenses ahead of the wing.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                IskurSpar(b, f, At(.585f, .013f, .292f), At(.901f, .079f, .432f), .084f, .033f, .029f);
                IskurSpar(b, f, At(1.181f, .017f, -.168f), At(.901f, .082f, .358f), .071f, .029f, .023f);
                float eye = side * .901f;
                b.Loft(eye, f.Badge, f.Plate, .61f,
                    (.257f, .083f, .016f, .014f), (.352f, .082f, .066f, .046f),
                    (.477f, .079f, .077f, .053f), (.53f, .067f, .054f, .041f));
                IskurOptics(b, f, At(.901f, .075f, .512f), V(0, -.589f, .808f), .043f);
                b.Hull(Pierced, eye, .398f, .046f, .072f, .102f, .138f, f.Edge, f.Badge);
                b.Box(eye, .381f, .032f, .012f, .135f, .141f, f.Stripe);
                b.Box(eye, .425f, .014f, .005f, .136f, .142f, f.Core);
            }
        }

        // Narrowcast
        static void IskurNarrowcastDetails(Forge b, Finish f)
        {
            // Folded stabilizers bridge the inner jets from the tail cone to the outer cowls.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                void Foil(Vector3 root, float chord, Vector3 tip, float endChord, bool bridge)
                {
                    Vector3 Skin(float t, float depth, float lift) =>
                        Vector3.Lerp(root, tip, t) + V(0, lift, -depth) * Mathf.Lerp(chord, endChord, t);
                    void Strip(float start, float stop, float front, float high, float aft, float low, Alloy paint, Vector3 n) =>
                        b.Quad(Skin(start, front, high), Skin(stop, front, high),
                            Skin(stop, aft, low), Skin(start, aft, low), paint, n);

                    Strip(0, 1, 0, 0, .14f, .08f, f.Edge, Vector3.up);
                    if (bridge)
                        Strip(0, 1, .14f, .08f, .73f, .08f, f.Badge, Vector3.up);
                    else
                    {
                        Strip(0, .6f, .14f, .08f, .73f, .08f, f.Plate, Vector3.up);
                        Strip(.6f, .79f, .14f, .08f, .73f, .08f, f.Stripe, Vector3.up);
                        Strip(.79f, 1, .14f, .08f, .73f, .08f, f.Plate, Vector3.up);
                    }
                    Strip(0, 1, .73f, .08f, 1, 0, bridge ? f.Conduit : f.Plate.Shade(.74f), Vector3.up);
                    Strip(0, 1, 1, 0, .33f, -.075f, f.Plate.Shade(.68f), Vector3.down);
                    Strip(0, 1, .33f, -.075f, 0, 0, f.Badge, Vector3.down);
                }

                var inner = At(.367f, .306f, -.904f);
                var outer = At(.479f, .306f, -.904f);
                Foil(At(.088f, .044f, -.298f), .382f, inner, .235f, false);
                Foil(inner, .235f, outer, .235f, true);
                Foil(At(.739f, .032f, -.297f), .262f, outer, .235f, false);
                b.Hull(Chamfer, side * .423f, -1.006f, .041f, .059f, .321f, .332f, Steel, Glass);
                b.Box(side * .423f, -1.038f, .025f, .007f, .324f, .334f, f.Core);

                void Turbine(float x, float y, float inlet, float outlet, float radius)
                {
                    for (int vane = 0; vane < 6; vane++)
                    {
                        float angle = vane * Mathf.PI / 3;
                        Vector3 Blade(float phase, float r, float dz) =>
                            At(x + Mathf.Cos(angle + phase) * radius * r, y + Mathf.Sin(angle + phase) * radius * r, inlet + dz);
                        b.Quad(Blade(0, .19f, .012f), Blade(.39f, .685f, .011f),
                            Blade(.66f, .685f, .006f), Blade(.48f, .19f, .006f), Steel, Vector3.forward);
                    }
                    Vector3 Tail(float z) => At(x, y, outlet - z);
                    b.Tube(Tail(-.003f), Tail(.003f), radius * .55f, radius * .51f, f.Edge, 12, f.Core);
                    b.Tube(Tail(.002f), Tail(.007f), radius * .41f, radius * .365f, f.Conduit, 12, f.Carbon);
                }
                Turbine(.419f, .014f, .76748f, -.906f, .116f);
                Turbine(.739f, .011f, .50020f, -.742f, .085f);
            }
        }

        // Isocline
        static void IskurIsoclineDetails(Forge b, Finish f)
        {
            // Open foreplanes brace the tracking lenses above the launch rails, clear of the intakes.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                float rail = side * .486f;
                IskurSpar(b, f, At(.046f, .006f, .935f), At(.482f, .086f, .562f), .069f, .042f, .024f);
                IskurSpar(b, f, At(.082f, .021f, .667f), At(.482f, .079f, .502f), .042f, .027f, .016f);
                b.Shell(rail, f.Badge, f.Edge, .57f, (-.043f, .376f, .026f, .074f),
                    (.016f, .431f, .018f, .054f), (.069f, .515f, .022f, .058f));
                b.Loft(rail, f.Badge, f.Plate, .61f, (.407f, .077f, .012f, .01f),
                    (.501f, .084f, .049f, .035f), (.573f, .084f, .05f, .035f), (.611f, .081f, .038f, .029f));
                b.Box(rail, .527f, .032f, .014f, .107f, .121f, f.Stripe);
                b.Tube(At(.486f, .081f, .608f), At(.486f, .081f, .627f), .031f, .026f, f.Edge, 10, Glass);
                b.Tube(At(.486f, .081f, .626f), At(.486f, .081f, .632f), .014f, .011f, f.Conduit, 8, f.Core);
            }
        }

        // Isofoil
        static void IskurIsofoilDetails(Forge b, Finish f)
        {
            // Paired decoy arrays look out between the lift ducts, beyond the sweeping antenna.
            b.Hull(Pierced, 0, .119f, .217f, .191f, .134f, .178f, f.Edge, f.Badge, .08f);
            b.Hull(Pierced, 0, .12f, .186f, .163f, .176f, .188f, f.Conduit, f.Plate, .09f);
            b.Chevrons(0, .159f, .189f, .076f, f.Stripe);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(x * side, y, z);
                Vector3 mount = At(.798f, .106f, -.02f);
                IskurFork(b, f, At(.191f, .124f, .222f), mount, At(.196f, .119f, -.184f), .079f);

                Vector3 axis = At(.576f, .78f, .248f).normalized;
                Vector3 AxisPoint(float distance) => mount + axis * distance;
                b.Tube(AxisPoint(-.057f), AxisPoint(.024f), .082f, .167f, f.Edge, 16);
                b.Tube(AxisPoint(.023f), AxisPoint(.046f), .166f, .174f, f.Stripe, 16);
                b.Tube(AxisPoint(.045f), AxisPoint(.089f), .174f, .156f, f.Plate, 16);
                b.Tube(AxisPoint(.087f), AxisPoint(.097f), .128f, .123f, f.Badge, 16, Glass);
                b.Tube(AxisPoint(.096f), AxisPoint(.102f), .094f, .09f, f.Conduit, 16, f.Badge);

                Vector3 across = Vector3.Cross(axis, Vector3.forward).normalized;
                Vector3 fore = Vector3.Cross(across, axis);
                for (int i = 0; i < 3; i++)
                {
                    float angle = i * (2 * Mathf.PI / 3);
                    Vector3 cell = AxisPoint(.101f) + .046f * (fore * Mathf.Cos(angle) + across * Mathf.Sin(angle));
                    b.Tube(cell, cell + axis * .012f, .034f, .027f, Steel, 6, i == 0 ? Lamp : f.Core);
                }
            }
        }

        // Caustic Ray
        static void IskurCausticRayDetails(Forge b, Finish f)
        {
            // The cranked foreplanes lift the paired tracking windows above the engine intakes.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                void Foreplane(Vector3 root, Vector3 tip, float rootChord, float tipChord, bool outer)
                {
                    Vector3 Skin(float span, float chord, float height) =>
                        Vector3.Lerp(root, tip, span) + V(0, height, -chord) * Mathf.Lerp(rootChord, tipChord, span);
                    void Strip(float a, float c, float front, float high, float aft, float low, Alloy paint, Vector3 normal) =>
                        b.Quad(Skin(a, front, high), Skin(c, front, high), Skin(c, aft, low), Skin(a, aft, low), paint, normal);

                    Strip(0, 1, 0, 0, .1f, .066f, f.Edge, Vector3.up);
                    Strip(0, 1, .1f, .066f, .23f, .092f, f.Plate, Vector3.up);
                    Strip(0, 1, .23f, .092f, .32f, .073f, f.Badge, Vector3.up);
                    if (outer)
                    {
                        Strip(0, .37f, .32f, .073f, .82f, .042f, f.Plate, Vector3.up);
                        Strip(.37f, .69f, .32f, .073f, .82f, .042f, f.Stripe, Vector3.up);
                        Strip(.69f, 1, .32f, .073f, .82f, .042f, f.Plate, Vector3.up);
                    }
                    else Strip(0, 1, .32f, .073f, .82f, .042f, f.Plate, Vector3.up);
                    Strip(0, 1, .82f, .042f, 1, 0, f.Conduit, Vector3.up);
                    Strip(0, 1, 1, 0, .31f, -.062f, f.Plate.Shade(.72f), Vector3.down);
                    Strip(0, 1, .31f, -.062f, 0, 0, f.Badge, Vector3.down);
                }

                var elbow = At(.306f, .149f, 1.135f);
                Foreplane(At(.068f, .009f, 1.369f), elbow, .336f, .214f, false);
                Foreplane(elbow, At(.536f, .166f, .934f), .214f, .119f, true);
                float window = side * .536f;
                b.Loft(window, f.Badge, f.Plate, .57f,
                    (.757f, .164f, .008f, .007f), (.829f, .166f, .041f, .026f),
                    (.919f, .166f, .046f, .029f), (.953f, .162f, .039f, .022f));
                b.Loft(window, f.Carbon, Glass, .52f,
                    (.951f, .162f, .038f, .021f), (.979f, .157f, .029f, .015f));
                b.Tube(At(.536f, .157f, .978f), At(.536f, .157f, .982f), .012f, .009f, Steel, 8, f.Core);
                b.Box(window, .865f, .024f, .013f, .187f, .196f, f.Stripe);
                b.Box(window, .894f, .011f, .005f, .192f, .197f, Lamp);

                for (int vane = 0; vane < 8; vane++)
                {
                    float angle = vane * Mathf.PI * .25f;
                    Vector3 Blade(float phase, float radius, float depth) =>
                        At(.308f + radius * Mathf.Cos(angle + phase), .014f + radius * Mathf.Sin(angle + phase), .7878f + depth);
                    b.Quad(Blade(0, .019f, .014f), Blade(.35f, .064f, .012f),
                        Blade(.61f, .064f, .008f), Blade(.48f, .019f, .008f), Steel, Vector3.forward);
                }
                Vector3 Jet(float z) => At(.308f, .014f, z);
                b.Tube(Jet(-.904f), Jet(-.911f), .052f, .049f, f.Edge, 12, f.Core);
                b.Tube(Jet(-.91f), Jet(-.916f), .041f, .037f, f.Conduit, 12, f.Carbon);
            }
        }

        // Prism Dart
        static void IskurPrismDartDetails(Forge b, Finish f)
        {
            // Swept shoulder braces carry the upper fan bearings and paired landing lights.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                Vector3 hub = At(.757f, .194f, .141f);
                IskurSpar(b, f, At(.126f, .052f, .817f), hub, .099f, .055f, .042f);
                IskurSpar(b, f, At(1.106f, .116f, .014f), hub, .049f, .033f, .026f);
                IskurSpar(b, f, At(.63f, .116f, -.208f), hub, .038f, .027f, .023f);

                float x = hub.x;
                b.Tube(At(.757f, .104f, .141f), hub, .044f, .067f, Steel, 10);
                b.Tube(At(.757f, .118f, .141f), At(.757f, .139f, .141f), .061f, .064f, f.Conduit, 10);
                b.Loft(x, f.Badge, f.Plate, .69f,
                    (-.039f, .178f, .012f, .013f), (.089f, .194f, .077f, .056f),
                    (.185f, .194f, .083f, .056f), (.229f, .184f, .065f, .039f));
                b.Loft(x, f.Carbon, Glass, .54f,
                    (.227f, .184f, .064f, .038f), (.256f, .175f, .048f, .025f));
                b.Loft(x, Lamp, f.Core, .56f,
                    (.254f, .175f, .036f, .011f), (.261f, .172f, .029f, .007f));
                b.Hull(Pierced, x, .136f, .051f, .071f, .238f, .255f, f.Edge, f.Stripe);
                for (int slot = 0; slot < 3; slot++)
                    b.Box(x, .102f + slot * .019f, .027f - slot * .004f, .005f, .254f, .259f, f.Badge);
            }
        }

        // Crest Diver
        static void IskurCrestDiverDetails(Forge b, Finish f)
        {
            // Swept canards carry paired sea-ranging optics ahead of the intakes.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);
                b.Loft(side * .102f, f.Edge, f.Plate, .68f,
                    (.681f, .003f, .035f, .029f), (.8f, .004f, .064f, .046f),
                    (.927f, -.009f, .052f, .04f), (1.002f, -.026f, .017f, .016f));

                Vector3 Skin(float span, float chord, float lift) =>
                    Vector3.Lerp(At(.102f, -.009f, .987f), At(.551f, .141f, .736f), span)
                    + V(0, lift * Mathf.Lerp(.03f, .013f, span), -chord * Mathf.Lerp(.246f, .132f, span));
                void Band(float start, float end, float front, float high, float back, float low, Alloy paint) =>
                    b.Quad(Skin(start, front, high), Skin(end, front, high), Skin(end, back, low),
                        Skin(start, back, low), paint, front < back ? Vector3.up : Vector3.down);

                Band(0, 1, 0, 0, .16f, .86f, f.Edge);
                Band(0, .58f, .16f, .86f, .74f, .61f, f.Plate);
                Band(.58f, .78f, .16f, .86f, .74f, .61f, f.Stripe);
                Band(.78f, 1, .16f, .86f, .74f, .61f, f.Badge);
                Band(0, 1, .74f, .61f, 1, 0, f.Plate.Shade(.78f));
                Band(0, 1, 1, 0, .35f, -.64f, f.Edge);
                Band(0, 1, .35f, -.64f, 0, 0, f.Badge);

                float tipX = side * .551f;
                b.Loft(tipX, f.Badge, f.Plate, .61f,
                    (.549f, .142f, .011f, .013f), (.621f, .141f, .037f, .031f),
                    (.71f, .138f, .046f, .038f), (.747f, .132f, .033f, .031f));
                IskurOptics(b, f, At(.551f, .136f, .733f), At(.06f, -.39f, .919f), .028f);
                b.Box(tipX, .68f, .025f, .032f, .164f, .178f, f.Badge);
                b.Box(tipX, .66f, .018f, .005f, .176f, .18f, f.Core);
            }
        }

        // Meniscus
        static void IskurMeniscusDetails(Design design, Forge b, Finish f)
        {
            // The tip tanks carry swept, downturned receiver vanes outside the ailerons.
            for (int side = -1; side <= 1; side += 2)
            {
                float tank = side * design.Width;
                b.Loft(tank, f.Badge, f.Stripe, .68f,
                    (.126f, .076f, .07f, .065f), (.157f, .076f, .083f, .076f), (.208f, .076f, .083f, .076f));
                b.Loft(tank, f.Edge, f.Plate, .68f,
                    (.208f, .076f, .083f, .076f), (.286f, .071f, .081f, .067f), (.326f, .064f, .073f, .053f));
                b.Loft(tank, f.Carbon, Glass, .68f,
                    (.326f, .064f, .073f, .053f), (.365f, .055f, .062f, .041f), (.39f, .047f, .039f, .023f));
                b.Loft(tank, f.Core, f.Core, .54f,
                    (.386f, .05f, .029f, .006f), (.394f, .048f, .022f, .004f));

                Vector3 normal = V(side * .663f, .749f, 0);
                Vector3 Blade(float span, float chord, float lift) =>
                    V(tank + side * (.036f + .21f * span), .079f - .186f * span,
                        .141f - .37f * span - (.331f - .176f * span) * chord)
                    + normal * ((.024f - .014f * span) * lift);
                void Band(float a, float c, float front, float high, float back, float low, Alloy paint) =>
                    b.Quad(Blade(a, front, high), Blade(c, front, high), Blade(c, back, low), Blade(a, back, low),
                        paint, high + low > 0 ? normal : -normal);

                Band(0, 1, 0, 0, .16f, 1, f.Edge);
                Band(0, .47f, .16f, 1, .72f, 1, f.Plate);
                Band(.47f, .68f, .16f, 1, .72f, 1, f.Stripe);
                Band(.68f, .79f, .16f, 1, .72f, 1, f.Plate);
                Band(.79f, 1, .16f, 1, .72f, 1, f.Badge);
                Band(0, 1, .72f, 1, 1, 0, f.Plate.Shade(.74f));
                Band(0, 1, 0, 0, .16f, -1, Joint);
                Band(0, 1, .16f, -1, .72f, -1, Glass);
                Band(0, 1, .72f, -1, 1, 0, f.Edge);
                Vector3 outboard = Vector3.right * side;
                b.Face(Blade(1, 0, 0), Blade(1, .16f, 1), Blade(1, .16f, -1), f.Edge, outboard);
                b.Quad(Blade(1, .16f, 1), Blade(1, .72f, 1), Blade(1, .72f, -1), Blade(1, .16f, -1), f.Conduit, outboard);
                b.Face(Blade(1, 1, 0), Blade(1, .72f, 1), Blade(1, .72f, -1), f.Edge, outboard);
            }
        }

        // Lifter
        static void IskurLifterDetails(Forge b, Finish f)
        {
            // Swept intake guards carry the upper bearings above the counter-rotating fans.
            void Guard(Vector3 hub, float radius, int side)
            {
                Vector3 Axis(float height) => hub + Vector3.up * (radius * height);
                for (int arm = 0; arm < 3; arm++)
                {
                    float angle = (arm * 120 + (side == 0 ? 0 : 30)) * Mathf.Deg2Rad;
                    float hand = side < 0 ? -1 : 1;
                    Vector3 radial = V(hand * Mathf.Sin(angle), 0, Mathf.Cos(angle));
                    Vector3 tangent = V(hand * Mathf.Cos(angle), 0, -Mathf.Sin(angle));
                    IskurSpar(b, f, Axis(.304f) + (radial * .075f + tangent * .144f) * radius,
                        Axis(.149f) + radial * (.909f * radius), .076f * radius, .041f * radius, .042f * radius);
                }
                b.Shell(hub.x, f.Badge, f.Plate, 1,
                    (Axis(.16f).y, hub.z, .14f * radius, .14f * radius),
                    (Axis(.244f).y, hub.z, .24f * radius, .24f * radius),
                    (Axis(.327f).y, hub.z, .25f * radius, .25f * radius),
                    (Axis(.43f).y, hub.z, .17f * radius, .17f * radius));
                b.Tube(Axis(.428f), Axis(.458f), .15f * radius, .123f * radius, f.Stripe, 10, f.Carbon);
                b.Tube(Axis(.456f), Axis(.474f), .089f * radius, .067f * radius, Steel, 10, f.Core);
            }
            Guard(V(0, .029f, -1.098f), .309f, 0);
            for (int side = -1; side <= 1; side += 2)
                Guard(V(.764f * side, .058f, .512f), .352f, side);
        }

        // Hexframe
        static void IskurHexframeDetails(Forge b, Finish f)
        {
            // Six shield segments surround the roof lens and brace the fixed lift ducts.
            const float portZ = -.142f;
            var segment = Outline(-.5f,-1, .5f,-1, .67f,-.72f, 1,.68f, .89f,1, -.89f,1, -1,.68f, -.67f,-.72f);
            for (int i = 0; i < 6; i++)
            {
                float angle = 30 + i * 60;
                float dx = Mathf.Sin(angle * Mathf.Deg2Rad), dz = Mathf.Cos(angle * Mathf.Deg2Rad);
                float x = dx * .212f, z = portZ + dz * .212f;
                bool lateral = i == 1 || i == 4;
                float cap = lateral ? .317f : .302f;
                b.Hull(segment, x, z, .138f, .054f, .148f, .257f, f.Badge, f.Conduit, .08f, angle);
                b.Hull(segment, x, z, .131f, .048f, .252f, cap, lateral ? f.Stripe : f.Edge, f.Plate, .14f, angle);
                float lightX = dx * .193f, lightZ = portZ + dz * .193f;
                b.Box(lightX, lightZ, .066f, .012f, cap - .004f, cap + .002f, f.Carbon, angle);
                b.Box(lightX, lightZ, .052f, .006f, cap + .001f, cap + .004f, f.Core, angle);
            }
            b.Hull(Circle6, 0, portZ, .057f, .057f, .229f, .246f, f.Conduit, Glass, .2f);
            b.Hull(Circle6, 0, portZ, .023f, .023f, .245f, .25f, Steel, f.Core);
            for (int side = -1; side <= 1; side += 2)
            {
                IskurSpar(b, f, V(side * .2f, .234f, portZ + .103f), V(side * .563f, .108f, .429f),
                    .056f, .037f, .028f);
                IskurSpar(b, f, V(side * .2f, .234f, portZ - .103f), V(side * .525f, .108f, -.517f),
                    .056f, .037f, .028f);
            }
        }
    }
}
