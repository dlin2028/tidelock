using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // Cinder Hook
        static void XebyllCinderHookDetails(Forge b, Finish f)
        {
            // Seat a skyward eye on the dark pad at the crest of each cable run.
            for (int i = 0; i < 5; i++)
            {
                float a = (36f + 72f * i) * Mathf.Deg2Rad;
                Vector3 ray = V(Mathf.Sin(a), 0, Mathf.Cos(a));
                Vector3 axis = ray * .5f + Vector3.up * .866f;
                Vector3 eye = ray * .636f + Vector3.up * .629f;
                b.Tube(eye - axis * .108f, eye - axis * .023f, .098f, .089f, f.Carbon);
                b.Tube(eye - axis * .028f, eye, .091f, .072f, f.Edge, 12, Glass);
                b.Tube(eye - axis * .004f, eye + axis * .011f, .034f, .024f, Glass, 10, f.Core);
            }
        }

        // Ash Catcher
        static void XebyllAshCatcherDetails(Forge b, Finish f)
        {
            // Five skyward eyes nest in the tips of the Ash Catcher's radial buttresses.
            for (int i = 0; i < 5; i++)
            {
                float a = (i + .5f) * 2 * Mathf.PI / 5;
                Vector3 radial = V(Mathf.Sin(a), 0, Mathf.Cos(a));
                Vector3 Eye(float t) => radial * (.744f + .8f * t) + Vector3.up * (.646f + .6f * t);
                b.Tube(Eye(-.116f), Eye(.039f), .129f, .114f, BroodBronze, 12, f.Carbon);
                b.Tube(Eye(.034f), Eye(.077f), .091f, .064f, BroodTeal, 12, BroodVein);
                b.Tube(Eye(.073f), Eye(.087f), .038f, .024f, Glass, 10, f.Core);
            }
        }

        // Burning Halo
        static void XebyllBurningHaloDetails(Forge b, Finish f)
        {
            // A skyward eye between the forward fins, under a split chitin brow.
            Vector3 eye = V(0, .495f, .821f), sight = V(0, .6f, .8f);
            b.Tube(eye - sight * .231f, eye, .216f, .172f, f.Carbon, 16);
            b.Tube(eye - sight * .028f, eye + sight * .033f, .184f, .163f, f.Edge, 16, f.Badge);
            b.Tube(eye + sight * .029f, eye + sight * .073f, .136f, .108f, Dark, 16, Glass);
            b.Tube(eye + sight * .071f, eye + sight * .085f, .044f, .032f, f.Conduit, 10, f.Core);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Rib(V(s * .361f, .601f, .614f), V(s * .172f, .786f, .803f), V(s * .008f, .653f, .752f),
                    .082f, .069f, f, f.Edge, Vector3.forward, .24f);
                b.Rib(V(s * .156f, .451f, .784f), V(s * .146f, .257f, .899f), V(s * .028f, .145f, .854f),
                    .069f, .058f, f, f.Stripe, Vector3.forward);
            }
        }

        // Afar Hatch I
        static void XebyllAfarHatchIDetails(Spec d, Forge b, Finish f)
        {
            // Swept flight-control windows set between the hatch's two shoulder ribs.
            float roof = d.FactoryRoof;
            (Vector3 foot, Vector3 sill, Vector3 brow, Vector3 ridge) Frame(int i)
            {
                float x = i * .201f, sweep = i * i / 9f;
                return (V(x, roof - .045f, -.373f), V(x, roof + .033f - .049f * sweep, -.029f - .188f * sweep),
                    V(x, roof + .193f - .092f * sweep, -.115f - .145f * sweep),
                    V(x, roof + .218f - .116f * sweep, -.256f - .078f * sweep));
            }
            for (int i = -3; i <= 3; i++)
            {
                var a = Frame(i);
                b.Tube(a.sill, a.brow, .009f, .015f, f.Edge);
                if (Mathf.Abs(i) == 2) b.Tube(a.sill, a.sill + Vector3.forward * .034f, .028f, .017f, f.Carbon, 8, f.Core);
                if (Mathf.Abs(i) == 3) b.Quad(a.foot, a.sill, a.brow, a.ridge, f.Plate, Vector3.right * i);
                if (i == 3) break;
                var c = Frame(i + 1);
                b.Quad(a.foot, c.foot, c.sill, a.sill, f.Carbon, Vector3.down);
                b.Quad(a.sill, c.sill, c.brow, a.brow, Glass, Vector3.forward);
                b.Quad(a.brow, c.brow, c.ridge, a.ridge, f.Plate, Vector3.up);
                b.Quad(a.ridge, c.ridge, c.foot, a.foot, f.Carbon, Vector3.back);
                b.Tube(a.brow, c.brow, .017f, .017f, f.Edge);
            }
            b.Rib(V(0, roof + .062f, -.442f), V(0, roof + .45f, -.155f), V(0, roof + .029f, -.011f), .089f, .058f, f, f.Stripe);
        }

        // Afar Hatch HQ II
        static void XebyllAfarHatchHQIIDetails(Forge b, Finish f)
        {
            // Two folded glass wings fan from the gantry posts to the corners of flight control.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 hub = V(s * .827f, .824f, .142f);
                b.Hull(Carapace, hub.x, hub.z, .102f, .109f, .781f, .875f, f.Carbon, f.Edge);
                Vector3 rim = V(s * .302f, .906f, -.397f);
                b.Rib(hub, V(s * .552f, .929f, -.154f), rim, .061f, .051f, f, f.Edge, Vector3.up, .53f);
                for (int i = 1; i <= 4; i++)
                {
                    Vector3 next = i switch
                    {
                        1 => V(s * .154f, .946f, -.214f),
                        2 => V(s * .096f, 1.003f, .018f),
                        3 => V(s * .163f, .973f, .214f),
                        _ => V(s * .354f, 1.047f, .357f)
                    };
                    b.Face(hub, rim, next, i == 4 ? f.Stripe : Glass, Vector3.up);
                    b.Face(hub, next, rim, f.Carbon, Vector3.down);
                    b.Tube(rim, next, .022f, .023f, f.Edge);
                    float r = i == 4 ? .054f : .024f;
                    b.Rib(hub, (hub + next) * .5f, next, r, r * .82f, f, f.Badge, Vector3.up, .58f);
                    rim = next;
                }
                b.Tube(rim - Vector3.forward * .039f, rim + Vector3.forward * .021f, .059f, .045f, f.Edge, 10, f.Carbon);
                b.Tube(rim, rim + Vector3.forward * .032f, .033f, .026f, Glass, 10, f.Core);
            }
        }

        // Afar Hatch Annex II
        static void XebyllAfarHatchAnnexIIDetails(Forge b, Finish f)
        {
            // The arched flight canopy bears on the rear hall and both launch gantry posts.
            b.Loft(0, f.Carbon, Glass, .97f,
                (-.348f, .646f, .264f, .071f), (-.198f, .773f, .34f, .117f),
                (-.054f, .848f, .415f, .119f), (.09f, .888f, .376f, .119f), (.213f, .881f, .295f, .08f));
            b.Rib(V(0, .703f, -.345f), V(0, 1.112f, -.151f), V(0, .949f, .227f), .058f, .04f, f, f.Stripe, Vector3.up, .48f);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Rib(V(s * .298f, .88f, .077f), V(s * .572f, 1.02f, .012f), V(s * .837f, .793f, .142f),
                    .109f, .067f, f, f.Edge, Vector3.up, .63f);
                void Arch(float z, float y, float w) =>
                    b.Rib(V(0, y + .119f, z), V(s * w * .78f, y + .138f, z), V(s * w, y - .024f, z),
                        .035f, .028f, f, f.Badge, Vector3.up, .61f);
                Arch(-.198f, .773f, .34f);
                Arch(-.054f, .848f, .415f);
                Arch(.09f, .888f, .376f);
                float x = s * .135f;
                b.Tube(V(x, .881f, .19f), V(x, .881f, .231f), .072f, .064f, f.Edge, 12, f.Carbon);
                b.Tube(V(x, .881f, .23f), V(x, .881f, .245f), .046f, .034f, Glass, 10, f.Core);
            }
        }

        // Afar Hatch HQ III
        static void XebyllAfarHatchHQIIIDetails(Forge b, Finish f)
        {
            b.Hull(Carapace, 0, .143f, .148f, .076f, .941f, 1.062f, f.Carbon, f.Edge);
            b.Loft(0, f.Carbon, f.Plate, .81f,
                (-.038f, 1.103f, .076f, .054f), (.082f, 1.073f, .177f, .137f), (.209f, 1.083f, .134f, .118f));
            Vector3 Lens(float t) => V(0, 1.083f + .4f * t, .209f + .9165f * t);
            b.Tube(Lens(-.055f), Lens(.028f), .128f, .119f, f.Edge, 16, f.Carbon);
            b.Tube(Lens(.023f), Lens(.046f), .105f, .098f, Joint, 16, f.Badge);
            b.Tube(Lens(.043f), Lens(.066f), .083f, .076f, Glass, 16, Glass);
            b.Tube(Lens(.064f), Lens(.079f), .039f, .033f, f.Conduit, 12, Dark);
            b.Tube(Lens(.077f), Lens(.087f), .019f, .013f, Glass, 10, f.Core);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 Wing(float x, float y, float z) => V(s * x, y, z);
                for (int i = 0; i < 3; i++)
                    b.Rib(Wing(.1f, 1.06f + .043f * i, .193f - .067f * i),
                        Wing(.38f + .084f * i, 1.105f + .08f * i, .206f - .078f * i),
                        Wing(.596f + .167f * i, 1.037f + .108f * i, .197f - .212f * i),
                        .087f, .043f, f, i == 1 ? f.Stripe : f.Edge);
                b.Rib(Wing(.829f, .982f, .12f), Wing(.682f, 1.132f, .032f), Wing(.614f, 1.242f, -.048f),
                    .047f, .038f, f, f.Edge, Vector3.forward, .43f);
                b.Tube(Wing(.314f, 1.078f, .2f), Wing(.381f, 1.149f, .104f), .018f, .015f, f.Edge);
                b.Tube(Wing(.381f, 1.149f, .104f), Wing(.448f, 1.22f, .009f), .015f, .009f, f.Edge);
                b.Rib(Wing(.132f, 1.079f, .219f), Wing(.137f, 1.206f, .207f), Wing(.002f, 1.207f, .185f),
                    .04f, .032f, f, f.Badge, Vector3.forward, .32f);
            }
        }

        // Afar Hatch Annex III
        static void XebyllAfarHatchAnnexIIIDetails(Forge b, Finish f)
        {
            // Paired louvered windbreaks leave a skylight above the launch chevrons.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 root = V(s * .344f, 1.134f, -.588f), crest = V(s * .071f, 1.432f, -.151f), tip = V(s * .199f, 1.123f, .286f);
                Vector3 hip = V(s * .435f, 1.056f, -.486f), bow = V(s * .775f, 1.215f, -.176f), post = V(s * .829f, .988f, .133f);
                b.Rib(root, crest, tip, .062f, .058f, f, f.Badge, Vector3.up, .64f);
                b.Rib(hip, bow, post, .086f, .064f, f, f.Edge, Vector3.up, .83f);
                Vector3 p = root, q = hip;
                for (int i = 0; i <= 4; i++)
                {
                    float t = i * .25f, u = 1 - t;
                    Vector3 a = u * u * root + 2 * u * t * crest + t * t * tip;
                    Vector3 c = u * u * hip + 2 * u * t * bow + t * t * post;
                    b.Rib(c, (a + c) * .5f + V(0, .069f, .092f), a, i == 4 ? .107f : .061f,
                        .044f, f, i == 3 ? f.Stripe : f.Edge, Vector3.up, .61f);
                    if (i == 0) continue;
                    b.Quad(q, c, a, p, Glass, Vector3.up);
                    b.Quad(q, p, a, c, f.Carbon, Vector3.down);
                    p = a;
                    q = c;
                }
                b.Tube(tip - Vector3.forward * .019f, tip + Vector3.forward * .045f, .067f, .049f, f.Edge, 10, f.Carbon);
                b.Tube(tip + Vector3.forward * .043f, tip + Vector3.forward * .059f, .031f, .025f, Glass, 10, f.Core);
            }
        }

        // Bright Gill
        static void XebyllBrightGillDetails(Forge b, Finish f)
        {
            // Bright Gill's skyward eye sits in the prow, ahead of the sliding hatch.
            b.Hull(Carapace, 0, .71f, .245f, .202f, .127f, .421f, f.Carbon, f.Plate, .19f);
            Vector3 eye = V(0, .331f, .693f), axis = V(0, .8f, .6f);
            Vector3 Lens(float t) => eye + axis * t;
            b.Tube(eye, Lens(.152f), .217f, .184f, f.Plate, 16, f.Carbon);
            b.Tube(Lens(.126f), Lens(.179f), .194f, .172f, f.Edge, 16, f.Badge);
            b.Tube(Lens(.174f), Lens(.198f), .149f, .141f, f.Carbon, 16, Glass);
            b.Tube(Lens(.196f), Lens(.211f), .073f, .054f, f.Edge, 12, f.Core);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    Vector3 root = V(s * .124f, .444f - i * .095f, .795f + i * .024f);
                    Vector3 bow = V(s * .403f, .402f - i * .092f, .928f + i * .026f);
                    Vector3 tip = V(s * (.624f - i * .058f), .56f - i * .116f, .515f + i * .055f);
                    b.Rib(root, bow, tip, .087f, .077f, f, i == 1 ? f.Stripe : f.Edge, V(0, .48f, .88f));
                    Vector3 port = .25f * (root + 2 * bow + tip);
                    b.Tube(port, port + axis * .075f, .056f, .046f, f.Carbon, 8, f.Edge);
                    b.Tube(port + axis * .073f, port + axis * .088f, .033f, .026f, Glass, 8, f.Conduit);
                }
            }
        }

        // Coal Cell
        static void XebyllCoalCellDetails(Forge b, Finish f)
        {
            // The three claws carry an arched collector around the cooling fan.
            for (int i = 0; i < 3; i++)
            {
                Quaternion turn = Quaternion.Euler(0, 60 + i * 120, 0);
                Vector3 tip = turn * V(.064f, 1.137f, .381f);
                Vector3 next = Quaternion.Euler(0, 120, 0) * tip;
                b.Rib(tip, turn * V(.585f, 1.454f, .214f), next, .063f, .054f, f, BroodVein, Vector3.up, .76f);
                b.Tube(turn * V(0, .81f, .533f), tip, .084f, .042f, BroodTeal, 10);
                b.Tube(tip - Vector3.up * .065f, tip + Vector3.up * .068f, .105f, .081f, f.Carbon, 10, f.Edge);
                b.Tube(tip + Vector3.up * .064f, tip + Vector3.up * .101f, .066f, .042f, BroodBronze, 10, f.Core);
            }
        }

        // Coal Bloom
        static void XebyllCoalBloomDetails(Forge b, Finish f)
        {
            // The die feeds a jade seed into a split bronze cradle below the press.
            b.Hull(Carapace, 0, .657f, .242f, .243f, .113f, .411f, f.Carbon, BroodBronze, .084f);
            b.Shell(0, Glass, BroodTeal, .97f,
                (.394f, .666f, .144f, .174f), (.467f, .654f, .155f, .185f),
                (.548f, .637f, .103f, .136f), (.577f, .629f, .039f, .064f));
            for (int s = -1; s <= 1; s += 2)
            {
                b.Rib(V(s * .422f, .463f, .332f), V(s * .258f, .574f, .824f),
                    V(s * .044f, .397f, .897f), .096f, .071f, f, f.Badge, Vector3.up, .21f);
                b.Rib(V(s * .185f, .375f, .66f), V(s * .183f, .585f, .713f),
                    V(s * .052f, .566f, .656f), .045f, .027f, f, BroodVein, Vector3.right * s, .37f);
            }
        }

        // Pitch Bloom
        static void XebyllPitchBloomDetails(Forge b, Finish f)
        {
            // The rear spire feeds a pitch bulb cupped between the two high shell tips.
            b.Shell(0, f.Carbon, BroodBronze, .91f,
                (.802f, -.818f, .078f, .082f), (1.14f, -.729f, .071f, .078f),
                (1.354f, -.624f, .107f, .109f), (1.443f, -.603f, .164f, .155f));
            b.Shell(0, Glass, BroodTeal, 1,
                (1.411f, -.605f, .137f, .135f), (1.534f, -.579f, .204f, .199f),
                (1.63f, -.56f, .199f, .189f), (1.736f, -.542f, .131f, .123f),
                (1.774f, -.536f, .073f, .07f));
            for (int i = 0; i < 6; i++)
            {
                float a = (i + .5f) * Mathf.PI / 3;
                Vector3 ray = V(Mathf.Sin(a), 0, Mathf.Cos(a));
                b.Rib(V(0, 1.362f, -.624f) + ray * .096f, V(0, 1.58f, -.562f) + ray * .349f,
                    V(0, 1.76f, -.538f) + ray * .082f, .061f, .039f, f, f.Badge, ray, .32f);
            }
            b.Tube(V(0, 1.75f, -.538f), V(0, 1.787f, -.538f), .107f, .083f, BroodBronze, 12, f.Edge);
            b.Tube(V(0, 1.783f, -.538f), V(0, 1.812f, -.538f), .061f, .036f, BroodVein, 10, f.Core);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 elbow = V(s * .254f, 1.268f, -.447f);
                b.Tube(V(s * .516f, 1.166f, -.331f), elbow, .05f, .038f, BroodMuscle);
                b.Tube(elbow, V(s * .078f, 1.415f, -.562f), .039f, .051f, BroodMuscle);
                b.Tube(elbow + V(s * .042f, -.017f, .018f), elbow + V(-s * .024f, .02f, -.016f),
                    .055f, .053f, f.Edge, 8, BroodBronze);
            }
        }

        // Bloom Kiln I
        static void XebyllBloomKilnIDetails(Forge b, Finish f)
        {
            // Three flared kiln vents follow the twist of alternate shell ribs.
            for (int i = 0; i < 3; i++)
            {
                Quaternion turn = Quaternion.Euler(0, 30 + i * 120, 0);
                Vector3 neck = turn * V(-.146f, .992f, .679f);
                Vector3 up = turn * V(-.28f, .94f, .19f);
                b.Rib(turn * V(0, .852f, .62f), turn * V(-.074f, .92f, .812f), neck,
                    .124f, .096f, f, f.Badge, turn * Vector3.forward, .71f);
                b.Tube(neck - up * .034f, neck + up * .054f, .081f, .117f, f.Carbon, 14, f.Edge);
                b.Tube(neck + up * .05f, neck + up * .06f, .092f, .086f, f.Badge, 12, Dark);
                b.Tube(neck + up * .057f, neck + up * .065f, .048f, .042f, f.Carbon, 10, f.Core);
            }
        }

        // Bloom Kiln II
        static void XebyllBloomKilnIIDetails(Forge b, Finish f)
        {
            // Each petal curls inward to carry an amber induction drum clear of the rotor.
            for (int i = 0; i < 5; i++)
            {
                Quaternion turn = Quaternion.Euler(0, i * 72, 0);
                Vector3 seat = turn * V(.113f, 1.156f, .927f);
                Vector3 drum = turn * V(.202f, 1.331f, .457f);
                Vector3 axle = (turn * Vector3.right) * .098f;
                b.Rib(seat, turn * V(.069f, 1.533f, .731f), drum, .114f, .068f, f, f.Badge, Vector3.up, .42f);
                b.Tube(drum - axle, drum + axle, .064f, .08f, f.Edge, 10, f.Carbon);
                b.Tube(drum - axle * .41f, drum + axle * .41f, .078f, .084f, f.Conduit, 10, f.Badge);
            }
        }

        // Bloom Kiln III
        static void XebyllBloomKilnIIIDetails(Forge b, Finish f)
        {
            // Six swept braces carry the flared kiln throat above the spinning vanes.
            for (int i = 0; i < 6; i++)
            {
                float a = (i * 60 + 30) * Mathf.Deg2Rad;
                Vector3 ray = V(Mathf.Sin(a), 0, Mathf.Cos(a));
                Vector3 side = V(ray.z, 0, -ray.x);
                Vector3 Rim(float radius, float height, int sign) =>
                    ray * (.8660254f * radius) + side * (.5f * sign * radius) + Vector3.up * height;
                void Band(float r0, float y0, float r1, float y1, Alloy surface, Vector3 normal) =>
                    b.Quad(Rim(r0, y0, -1), Rim(r0, y0, 1), Rim(r1, y1, 1), Rim(r1, y1, -1), surface, normal);
                Band(.307f, 1.447f, .36f, 1.447f, f.Carbon, Vector3.down);
                Band(.36f, 1.447f, .423f, 1.573f, f.Conduit, ray);
                Band(.423f, 1.573f, .351f, 1.592f, f.Edge, Vector3.up);
                Band(.351f, 1.592f, .307f, 1.447f, Dark, -ray);
                b.Tube(Rim(.351f, 1.591f, -1), Rim(.351f, 1.591f, 1), .012f, .012f, f.Conduit);
                b.Rib(ray * .523f + Vector3.up * 1.312f, ray * .5f + side * .061f + Vector3.up * 1.54f,
                    Rim(.387f, 1.588f, 1), .102f, .064f, f, f.Badge, ray, .32f);
            }
        }

        // Ash Mortar
        static void XebyllAshMortarDetails(Forge b, Finish f)
        {
            // A bank of cooling gills fills the gap between the Ash Mortar's foreclaws.
            b.Shell(0, f.Carbon, Dark, .68f,
                (.186f, .741f, .268f, .151f), (.294f, .758f, .378f, .210f),
                (.430f, .694f, .378f, .210f), (.546f, .618f, .318f, .161f));
            for (int i = -3; i <= 3; i++)
            {
                float x = .096f * i, recess = .003f * i * i;
                b.Tube(V(x, .294f, .968f - recess), V(x, .430f, .904f - recess), .015f, .011f, f.Conduit);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 Gill(float x, float y, float z) => V(s * x, y, z);
                b.Rib(Gill(.472f, .511f, .501f), Gill(.459f, .576f, 1.065f), Gill(.172f, .194f, .893f),
                    .096f, .074f, f, f.Stripe, Vector3.forward, .36f);
                b.Rib(Gill(.406f, .491f, .624f), Gill(.207f, .653f, .929f), Gill(0, .525f, .828f),
                    .069f, .059f, f, f.Edge, Vector3.up, .53f);
                b.Rib(Gill(.296f, .267f, .830f), Gill(.167f, .210f, 1.012f), Gill(.023f, .139f, .917f),
                    .064f, .055f, f, f.Edge, Vector3.forward, .42f);
                for (int j = 0; j < 3; j++)
                {
                    float x = .048f + .096f * j;
                    b.Rib(Gill(x * 1.10f, .527f, .778f - .008f * j), Gill(x, .379f, 1.110f - .005f * j),
                        Gill(x * .77f, .201f, .889f), .038f, .042f, f, f.Badge, Vector3.forward, .28f);
                }
            }
        }

        // Hot Spring
        static void XebyllHotSpringDetails(Forge b, Finish f)
        {
            // Curved gill guards span the cooling fans between the spine and the sloping outer horns.
            for (int s = -1; s <= 1; s += 2)
                for (int i = -1; i <= 1; i++)
                {
                    float z = .155f + .145f * i;
                    Vector3 root = V(.153f * s, .86f - .053f * i, z);
                    Vector3 crest = V(.596f * s, 1f - .035f * i, z + .144f);
                    Vector3 seat = V(.831f * s, .682f - .09f * i + .045f * s, z);
                    b.Rib(root, crest, seat, .037f, .029f, f, i == 0 ? f.Stripe : f.Badge, Vector3.up, .58f);
                }
        }

        // Snip Nest
        static void XebyllSnipNestDetails(Forge b, Finish f)
        {
            // Paired tracking eyes cradled in open loops below the scanner crown.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 eye = V(s * .344f, 1.008f, -1.107f);
                Vector3 gaze = V(s * .66f, .46f, .594f);
                b.Rib(V(s * .087f, .512f, -1.056f), V(s * .374f, .676f, -1.152f), eye,
                    .103f, .084f, f, f.Edge, Vector3.forward, .74f);
                b.Rib(V(s * .073f, 1.288f, -1.068f), V(s * .355f, 1.263f, -1.095f), eye,
                    .074f, .062f, f, f.Badge, Vector3.forward, .68f);
                b.Tube(eye - gaze * .087f, eye + gaze * .049f, .082f, .113f, f.Plate, 14, f.Edge);
                b.Tube(eye + gaze * .045f, eye + gaze * .08f, .091f, .075f, f.Carbon, 14, Glass);
                b.Tube(eye + gaze * .078f, eye + gaze * .091f, .035f, .026f, Glass, 10, f.Core);
            }
        }

        // Crow Caller
        static void XebyllCrowCallerDetails(Forge b, Finish f)
        {
            // A flared calling horn cradled between the first pair of chitin spines.
            Vector3 throat = V(0, .615f, .805f), axis = V(0, .6f, .8f);
            for (int s = -1; s <= 1; s += 2)
                b.Rib(V(s * .967f, .539f, .429f), V(s * .438f, .263f, .941f), throat - axis * .061f,
                    .137f, .119f, f, f.Badge, Vector3.up, .84f);
            b.Tube(throat - axis * .164f, throat, .137f, .125f, f.Carbon, 10, Glass);
            b.Tube(throat - axis * .01f, throat + axis * .068f, .064f, .029f, BroodVein, 8, f.Core);
            Vector3 Ray(float a) => Vector3.right * Mathf.Cos(a) + V(0, .8f, -.6f) * Mathf.Sin(a);
            Vector3 lip = throat + axis * .261f;
            for (int i = 0; i < 10; i++)
            {
                Vector3 p = Ray(i * Mathf.PI / 5), q = Ray((i + 1) * Mathf.PI / 5);
                b.Quad(throat + p * .121f, throat + q * .121f, lip + q * .259f, lip + p * .259f, f.Plate, p);
                b.Quad(lip + p * .259f, lip + q * .259f, lip + q * .212f, lip + p * .212f, f.Badge, axis);
                b.Quad(throat + p * .089f, throat + q * .089f, lip + q * .212f, lip + p * .212f, BroodTeal, -p);
            }
        }

        // Scoriary I
        static void XebyllScoriaryIDetails(Spec d, Forge b, Finish f)
        {
            // A bank of kiln vents under overlapping scales above the assembly gate.
            float y = d.FactoryRoof;
            b.Loft(0, f.Carbon, f.Carbon, .81f,
                (-.261f, y + .036f, .306f, .041f), (-.109f, y + .082f, .455f, .102f),
                (.035f, y + .073f, .404f, .099f), (.129f, y + .066f, .318f, .079f));
            for (int i = -3; i <= 3; i++)
            {
                float x = i * .076f, inset = i * i * .002f;
                Vector3 foot = V(x, y + .016f + inset, .127f);
                Vector3 lip = V(.90f * x, y + .118f - inset, .127f);
                b.Tube(foot, lip, .024f, .031f, Dark);
                Vector3 face = Vector3.forward * .023f;
                b.Tube(foot + face + Vector3.up * .01f, lip + face, .008f, .013f, f.Conduit);
            }
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 3; i++)
                {
                    float x = s * (.085f + i * .165f);
                    b.Rib(V(x, y + .026f, -.238f), V(x * 1.17f, y + .374f - .061f * i, -.014f),
                        V(s * (.042f + .15f * i), y + .139f - .024f * i * i, .188f - .016f * i),
                        .126f, .065f, f, i == 1 ? f.Stripe : f.Edge, Vector3.up, .27f);
                }
        }

        // Scoriary HQ II
        static void XebyllScoriaryHQIIDetails(Spec d, Forge b, Finish f)
        {
            // A spiral iris watches the assembly lane from a socket on the lintel.
            float y = d.FactoryRoof;
            Vector3 eye = V(0, y + .294f, .254f), face = V(0, .6f, .8f), brow = V(0, .8f, -.6f);
            b.Loft(0, f.Carbon, f.Plate, .72f,
                (-.283f, y + .037f, .156f, .055f), (-.122f, y + .119f, .247f, .146f),
                (.061f, y + .204f, .23f, .158f), (.185f, y + .226f, .161f, .112f));
            b.Tube(eye - face * .163f, eye, .196f, .171f, f.Edge, 24, f.Carbon);
            b.Tube(eye - face * .004f, eye + face * .019f, .092f, .077f, f.Badge, 16, Glass);
            b.Tube(eye + face * .016f - brow * .058f, eye + face * .016f, .004f, .016f, f.Conduit);
            b.Tube(eye + face * .016f, eye + face * .016f + brow * .058f, .016f, .004f, f.Conduit);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6;
                Vector3 ray = Vector3.right * Mathf.Cos(a) + brow * Mathf.Sin(a);
                Vector3 curl = Vector3.Cross(face, ray);
                b.Rib(eye + ray * .151f, eye + ray * .139f + curl * .026f + face * .056f,
                    eye + ray * .079f + curl * .047f + face * .013f, .045f, .022f, f, i % 3 == 0 ? f.Badge : f.Edge, face, .29f);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                b.Rib(V(s * .665f, y, -.172f), V(s * .536f, y + .471f, -.087f),
                    V(s * .102f, y + .32f, .102f), .156f, .098f, f, f.Stripe, Vector3.up, .44f);
                b.Rib(V(s * .825f, .778f, .141f), V(s * .482f, .998f, .348f),
                    V(s * .1f, .863f, .261f), .093f, .069f, f, f.Edge, Vector3.up, .39f);
            }
        }

        // Scoriary Annex II
        static void XebyllScoriaryAnnexIIDetails(Spec d, Forge b, Finish f)
        {
            // The inspection cell bridges the gate on four pairs of arched shell ribs.
            float y = d.FactoryRoof;
            b.Loft(0, f.Carbon, f.Plate, .63f,
                (-.313f, y + .055f, .097f, .048f), (-.189f, y + .163f, .167f, .155f),
                (.085f, y + .211f, .204f, .109f), (.211f, y + .236f, .136f, .069f));
            BroodCell(b, V(0, y + .359f, -.039f), .186f, .209f, .103f, f);
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 4; i++)
                {
                    float z = -.246f + .128f * i;
                    Vector3 foot = i == 3 ? V(s * .815f, .788f, z) : V(s * .541f, y + .022f - .021f * i * i, z);
                    Vector3 bend = V(s * (.447f + .052f * i), y + .351f + .038f * i, z + .045f);
                    b.Rib(foot, bend, V(s * .093f, y + .291f, z * .83f),
                        .073f, .064f, f, i == 2 ? f.Stripe : f.Edge, Vector3.up, .52f);
                }
            for (int i = -1; i <= 1; i++)
            {
                Vector3 seat = V(.081f * i, y + .234f, .193f);
                b.Tube(seat, seat + Vector3.forward * .035f, .041f, .035f, f.Edge, 10, Dark);
                b.Tube(seat + Vector3.forward * .034f, seat + Vector3.forward * .048f, .026f, .018f, Glass, 10, f.Core);
            }
        }

        // Scoriary HQ III
        static void XebyllScoriaryHQIIIDetails(Forge b, Finish f)
        {
            // A fluted canopy spans the assembly gate. Three amber slits mark the HQ tier.
            b.Loft(0, f.Carbon, f.Plate, .68f,
                (-.216f, .797f, .128f, .068f), (-.054f, 1.007f, .215f, .137f),
                (.128f, 1.069f, .254f, .165f), (.263f, 1.046f, .173f, .112f));
            b.Rib(V(0, .846f, -.187f), V(0, 1.397f, -.028f), V(0, 1.157f, .287f),
                .092f, .058f, f, f.Stripe, Vector3.up, .28f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 seat = V(s * .664f, .794f, -.155f);
                Vector3 pier = V(s * .818f, .974f, .147f);
                b.Rib(seat, V(s * .761f, .899f, -.016f), pier, .104f, .086f, f, f.Edge, Vector3.up, .62f);
                for (int i = 0; i < 3; i++)
                {
                    Vector3 root = Vector3.Lerp(pier, seat, .5f * i);
                    Vector3 arch = V(s * .457f, 1.154f + .136f * i, .346f - .191f * i);
                    Vector3 end = V(s * .131f, 1.091f - .024f * i, .224f - .127f * i);
                    b.Rib(root, arch, end, .104f, .077f, f, i == 1 ? f.Stripe : f.Badge, Vector3.up, .52f);
                }
            }
            for (int i = -1; i <= 1; i++)
            {
                float x = .092f * i;
                b.Tube(V(x, .986f, .262f), V(x, 1.106f, .262f), .026f, .035f, f.Edge);
                b.Tube(V(x, .992f, .284f), V(x, 1.099f, .291f), .017f, .023f, Joint);
                b.Tube(V(x, .999f, .299f), V(x, 1.092f, .309f), .009f, .012f, f.Conduit, 6, f.Core);
            }
        }

        // Scoriary Annex III
        static void XebyllScoriaryAnnexIIIDetails(Forge b, Finish f)
        {
            // A glazed foreman's gallery bridges the gate, cradled by the two outer piers.
            b.Shell(0, f.Carbon, f.Plate, .72f,
                (.772f, -.162f, .277f, .136f), (.918f, -.104f, .278f, .145f),
                (1.052f, .006f, .376f, .219f), (1.094f, .012f, .409f, .244f));
            b.Shell(0, Glass, Glass, 1f, (1.088f, .012f, .372f, .226f), (1.184f, .022f, .418f, .254f));
            b.Shell(0, f.Edge, f.Plate, .78f,
                (1.178f, .022f, .449f, .283f), (1.204f, .019f, .443f, .276f),
                (1.249f, -.026f, .305f, .179f), (1.263f, -.049f, .187f, .113f));
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8, x = Mathf.Sin(a), z = Mathf.Cos(a);
                b.Tube(V(.372f * x, 1.091f, .012f + .226f * z), V(.418f * x, 1.182f, .022f + .254f * z),
                    .011f, .014f, i % 4 == 0 ? f.Edge : Joint, 6);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                b.Rib(V(s * .817f, .976f, .139f), V(s * .515f, 1.145f, .314f),
                    V(s * .212f, 1.063f, .113f), .108f, .073f, f, f.Edge, Vector3.up, .37f);
                b.Rib(V(s * .663f, .782f, -.173f), V(s * .571f, 1.236f, -.266f),
                    V(s * .116f, 1.245f, -.087f), .103f, .089f, f, f.Stripe, Vector3.up, .24f);
            }
            b.Hull(Carapace, 0, -.041f, .133f, .098f, 1.258f, 1.278f, f.Edge, f.Carbon);
            for (int i = -1; i <= 1; i++)
                b.Box(i * .05f, -.041f, .012f, .055f - .017f * Mathf.Abs(i), 1.276f, 1.284f, f.Conduit);
        }

        // Ore Node
        static void XebyllOreNodeDetails(Forge b, Finish f)
        {
            // The saddle crests carry two jade ore pods under curved retaining bands.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .916f;
                b.Shell(x, f.Carbon, BroodBronze, .94f, (.636f, -.03f, .127f, .245f),
                    (.756f, -.03f, .175f, .293f), (.798f, -.03f, .149f, .26f));
                b.Shell(x, BroodTeal, BroodVein, 1f, (.788f, -.03f, .125f, .233f),
                    (.857f, -.03f, .109f, .207f), (.897f, -.03f, .072f, .14f), (.912f, -.03f, .025f, .051f));
                for (int j = -1; j <= 1; j += 2)
                    b.Rib(V(.758f * s, .706f, -.03f + j * .149f), V(x, 1.103f, -.03f + j * .089f),
                        V(1.063f * s, .685f, -.03f + j * .149f), .047f, .032f, f, f.Edge, Vector3.up, .72f);
            }
        }

        // Ore Maw I
        static void XebyllOreMawIDetails(Forge b, Finish f)
        {
            // Amber sight glasses seat in the broad bend of each fixed jaw.
            for (int i = 0; i < 4; i++)
            {
                float a = (i + .5f) * Mathf.PI * .5f;
                Vector3 ray = V(Mathf.Sin(a), 0, Mathf.Cos(a));
                Vector3 seat = ray * .893f + V(ray.z * .014f, .566f, -ray.x * .014f);
                Vector3 normal = ray * .81f + Vector3.up * .586f;
                b.Tube(seat, seat + normal * .122f, .143f, .111f, f.Carbon, 10, f.Edge);
                b.Tube(seat + normal * .118f, seat + normal * .143f, .093f, .082f, f.Badge, 10, Dark);
                b.Tube(seat + normal * .14f, seat + normal * .155f, .057f, .045f, Glass, 10, f.Conduit);
            }
        }

        // Ore Maw II
        static void XebyllOreMawIIDetails(Forge b, Finish f)
        {
            // Six intake vanes curl inward from the stationary collar between the drill braces.
            for (int i = 0; i < 6; i++)
            {
                float angle = (i + .5f) * Mathf.PI / 3;
                Vector3 ray = V(Mathf.Sin(angle), 0, Mathf.Cos(angle)), tangent = V(ray.z, 0, -ray.x);
                Vector3 root = ray * .346f + Vector3.up * .934f;
                Vector3 bow = ray * .566f - tangent * .015f + Vector3.up * 1.148f;
                Vector3 tip = ray * .279f + tangent * .165f + Vector3.up * 1.275f;
                b.Rib(root, bow, tip, .133f, .074f, f, f.Badge, ray, .26f);
                Vector3 port = (root + 4 * bow + 4 * tip) / 9;
                b.Tube(port, port + ray * .087f + Vector3.up * .045f, .052f, .033f, f.Carbon, 8, f.Conduit);
            }
        }

        // Ore Maw III
        static void XebyllOreMawIIIDetails(Forge b, Finish f)
        {
            // Five flared dust vents follow the shorter teeth around the drill collar.
            for (int i = 0; i < 5; i++)
            {
                float angle = (47.5f + 72f * i) * Mathf.Deg2Rad;
                Vector3 ray = V(Mathf.Sin(angle), 0, Mathf.Cos(angle)), sweep = V(ray.z, 0, -ray.x);
                Vector3 root = ray * .371f + Vector3.up * 1.172f;
                Vector3 bend = ray * .457f - sweep * .029f + Vector3.up * 1.452f;
                Vector3 neck = ray * .492f + sweep * .167f + Vector3.up * 1.504f;
                Vector3 axis = (ray * .31f + sweep * .61f + Vector3.up * .73f).normalized;
                b.Rib(root, bend, neck, .137f, .102f, f, f.Badge, ray, .56f);
                Vector3 lip = neck + axis * .114f;
                b.Tube(neck - axis * .045f, lip, .077f, .133f, f.Edge);
                b.Tube(lip - axis * .027f, lip + axis * .008f, .137f, .128f, f.Badge);
                b.Tube(lip, lip + axis * .013f, .105f, .101f, f.Carbon, 12, Dark);
                b.Tube(lip + axis * .011f, lip + axis * .024f, .068f, .054f, f.Conduit, 10, Dark);
            }
        }

        // Spore Lance
        static void XebyllSporeLanceDetails(Forge b, Finish f)
        {
            // Three spore cells fan out beneath the front lip of the turntable.
            b.Loft(0, f.Carbon, f.Plate, .77f, (.562f, .358f, .265f, .086f),
                (.751f, .339f, .381f, .147f), (.851f, .325f, .302f, .115f));
            for (int i = -1; i <= 1; i++)
            {
                Vector3 Cell(float t) => V(i * (.207f + .19f * t), .414f - .037f * i * i + .62f * t, .89f - .026f * i * i + .76f * t);
                b.Tube(Cell(-.154f), Cell(0), .094f, .107f, f.Carbon, 12, f.Edge);
                b.Tube(Cell(-.006f), Cell(.048f), .085f, .071f, Glass, 12, BroodTeal);
                b.Tube(Cell(.046f), Cell(.071f), .063f, .023f, BroodVein, 10, f.Core);
            }
            for (int i = -3; i <= 3; i += 2)
                b.Rib(V(.095f * i, .37f, .608f), V(.125f * i, .72f - .014f * i * i, .846f),
                    V(.109f * i, .319f, .973f - .008f * i * i), .053f, .052f, f, f.Badge, Vector3.up, .29f);
        }

        // Brine Forge I
        static void XebyllBrineForgeIDetails(Spec d, Forge b, Finish f)
        {
            // The dockmaster's glazed shell looks down the slip between the two crane pivots.
            float y = d.FactoryRoof;
            b.Shell(0, f.Carbon, f.Edge, .86f,
                (y - .061f, -.327f, .208f, .101f), (y + .072f, -.271f, .218f, .113f),
                (y + .112f, -.258f, .268f, .151f), (y + .122f, -.258f, .261f, .148f));
            b.Shell(0, Glass.Shade(1.68f), Glass.Shade(2.4f), 1,
                (y + .119f, -.258f, .246f, .133f), (y + .216f, -.249f, .297f, .154f));
            b.Shell(0, f.Carbon, f.Plate, .91f,
                (y + .209f, -.249f, .321f, .173f), (y + .232f, -.249f, .322f, .175f),
                (y + .267f, -.277f, .228f, .117f), (y + .278f, -.294f, .111f, .074f));
            for (int i = -4; i <= 4; i++)
            {
                float a = i * Mathf.PI / 8, x = Mathf.Sin(a), z = Mathf.Cos(a);
                b.Tube(V(.246f * x, y + .113f, -.258f + .133f * z),
                    V(.297f * x, y + .218f, -.249f + .154f * z), .009f, .014f, f.Edge, 6);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                b.Rib(V(.253f * s, y + .222f, -.291f), V(.41f * s, y + .262f, -.351f),
                    V(.499f * s, y + .148f, -.487f), .076f, .051f, f, f.Badge, Vector3.up, .42f);
                b.Tube(V(.238f * s, y + .226f, -.147f), V(.249f * s, y + .226f, -.121f), .024f, .015f, f.Carbon, 8, f.Core);
            }
            b.Rib(V(0, y + .229f, -.105f), V(0, y + .371f, -.247f), V(0, y + .221f, -.417f),
                .082f, .039f, f, f.Stripe, Vector3.up, .29f);
        }

        // Brine Forge HQ II
        static void XebyllBrineForgeHQIIDetails(Forge b, Finish f)
        {
            // The scalloped signal hood sits beneath the bridge, aft of the slewing cranes.
            b.Loft(0, f.Carbon, f.Plate, .67f,
                (-.54f, .762f, .246f, .060f), (-.402f, .754f, .335f, .069f),
                (-.288f, .738f, .414f, .068f), (-.194f, .71f, .343f, .063f),
                (-.108f, .678f, .12f, .05f));
            for (int s = -1; s <= 1; s += 2)
            {
                b.Hull(Carapace, s * .356f, -.384f, .079f, .093f, .493f, .607f, f.Carbon, f.Edge);
                b.Rib(V(s * .356f, .57f, -.384f), V(s * .437f, .637f, -.224f),
                    V(s * .292f, .733f, -.207f), .077f, .068f, f, f.Edge, Vector3.forward, .54f);
                for (int i = 0; i < 4; i++)
                    b.Rib(V(s * (.042f + .053f * i), .794f, -.477f),
                        V(s * (.108f + .112f * i), .89f - .008f * i, -.267f - .03f * i),
                        V(s * (.136f + .12f * i), .689f + .01f * i, -.077f - .063f * i),
                        .067f, .055f, f, i == 2 ? f.Stripe : f.Edge, Vector3.up, .28f);
            }
            Vector3 Lens(float t) => V(0, .742f + .74f * t, -.24f + .673f * t);
            b.Tube(Lens(0), Lens(.105f), .136f, .109f, f.Carbon, 12);
            b.Tube(Lens(.095f), Lens(.124f), .118f, .112f, f.Edge, 12, f.Badge);
            b.Tube(Lens(.123f), Lens(.14f), .091f, .085f, Joint, 12, Glass);
            b.Tube(Lens(.139f), Lens(.162f), .075f, .049f, Glass, 12, f.Conduit);
            b.Tube(Lens(.161f), Lens(.17f), .037f, .022f, f.Conduit, 8, f.Core);
        }

        // Brine Forge Annex II
        static void XebyllBrineForgeAnnexIIDetails(Spec d, Forge b, Finish f)
        {
            // A transverse brine tank feeds both horns from saddles behind the launch marks.
            float y = d.FactoryRoof + .292f;
            const float z = -.969f;
            Vector3 Tank(float x) => V(x, y, z);
            b.Tube(Tank(-.18f), Tank(.18f), .128f, .128f, Glass.Shade(2.35f), 16);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Shell(s * .197f, f.Carbon, f.Plate, .74f,
                    (y - .371f, z + .043f, .085f, .106f), (y - .222f, z, .064f, .091f),
                    (y - .146f, z, .047f, .103f), (y - .077f, z, .057f, .129f));
                b.Tube(Tank(s * .059f), Tank(s * .073f), .135f, .135f, f.Edge, 16);
                b.Tube(Tank(s * .152f), Tank(s * .238f), .156f, .145f, f.Carbon, 16);
                b.Tube(Tank(s * .161f), Tank(s * .188f), .164f, .164f, f.Badge, 16);
                b.Tube(Tank(s * .229f), Tank(s * .292f), .151f, .086f, f.Plate, 16, f.Edge);
                for (int i = -1; i <= 1; i += 2)
                    b.Rib(Tank(s * .27f) + Vector3.forward * (.045f * i),
                        V(s * .382f, y + .116f, z + .103f * i), V(s * .545f, y - .052f, z + .078f * i),
                        .048f, .044f, f, i > 0 ? f.Edge : f.Stripe, Vector3.up, .61f);
            }
            b.Box(0, z, .047f, .029f, y + .118f, y + .142f, Joint);
            b.Box(0, z, .032f, .012f, y + .141f, y + .146f, f.Core);
        }

        // Brine Forge HQ III
        static void XebyllBrineForgeHQIIIDetails(Forge b, Finish f)
        {
            b.Loft(0, f.Carbon, f.Edge, .84f,
                (-.012f, 1.106f, .079f, .083f), (.133f, 1.13f, .166f, .153f),
                (.216f, 1.13f, .137f, .134f));
            Vector3 eye = V(0, 1.13f, .211f);
            b.Tube(eye, eye + Vector3.forward * .032f, .126f, .115f, f.Badge, 16, f.Carbon);
            b.Tube(eye, eye + Vector3.forward * .043f, .094f, .092f, Joint, 16, f.Edge);
            b.Tube(eye + Vector3.forward * .04f, eye + Vector3.forward * .069f, .08f, .056f, Glass, 16, Warning);
            b.Tube(eye + Vector3.forward * .067f, eye + Vector3.forward * .079f, .041f, .033f, f.Carbon, 12, f.Core);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 root = V(s * .813f, 1.004f, .136f);
                Vector3 bend = V(s * .519f, 1.31f, .123f);
                Vector3 tip = V(s * .106f, 1.198f, .154f);
                b.Rib(root, bend, tip, .078f, .059f, f, f.Badge, Vector3.up, .55f);
                for (int i = 0; i < 4; i++)
                {
                    float t = .3f + i * .18f, u = 1 - t;
                    Vector3 high = root * (u * u) + bend * (2 * u * t) + tip * (t * t);
                    float x = s * high.x + .068f;
                    Vector3 low = V(s * x, 1.091f - .124f * x, .14f);
                    b.Tube(low, high, .014f, .034f, f.Edge, 6);
                    b.Tube(low, Vector3.Lerp(low, high, .31f), .026f, .024f, f.Carbon, 8, f.Stripe);
                }
            }
        }

        // Brine Forge Annex III
        static void XebyllBrineForgeAnnexIIIDetails(Spec d, Forge b, Finish f)
        {
            // A ribbed brine reservoir sits behind the three launch chevrons.
            float roof = d.FactoryRoof;
            const float z = -1.008f;
            b.Shell(0, f.Carbon, f.Plate, .82f,
                (roof - .135f, z + .069f, .165f, .126f), (roof + .012f, z, .209f, .145f),
                (roof + .128f, z, .13f, .109f), (roof + .19f, z, .151f, .134f));
            b.Tube(V(0, roof + .171f, z), V(0, roof + .207f, z), .153f, .149f, f.Edge, 16);
            b.Shell(0, Glass.Shade(1.6f), Glass.Shade(2.65f), 1,
                (roof + .198f, z, .126f, .126f), (roof + .312f, z, .171f, .171f),
                (roof + .458f, z, .179f, .179f), (roof + .586f, z, .153f, .153f),
                (roof + .682f, z, .084f, .084f));
            for (int i = 0; i < 8; i++)
            {
                float a = (i + .5f) * Mathf.PI / 4;
                Vector3 radial = V(Mathf.Sin(a), 0, Mathf.Cos(a));
                b.Rib(V(0, roof + .19f, z) + radial * .122f, V(0, roof + .456f, z) + radial * .28f,
                    V(0, roof + .68f, z) + radial * .076f, .032f, .026f, f, f.Badge, radial, .46f);
            }
            b.Tube(V(0, roof + .66f, z), V(0, roof + .713f, z), .115f, .089f, f.Edge, 16, f.Carbon);
            b.Tube(V(0, roof + .708f, z), V(0, roof + .731f, z), .051f, .032f, f.Stripe, 10, f.Core);
            for (int s = -1; s <= 1; s += 2)
                b.Rib(V(.39f * s, roof, -.928f), V(.217f * s, roof + .063f, -1.202f),
                    V(.116f * s, roof + .184f, z), .06f, .038f, f, f.Edge, Vector3.back, .51f);
        }

        // Ternary Eye
        static void XebyllTernaryEyeDetails(Forge b, Finish f)
        {
            // Each outer spine carries a horizon eye between two swept chitin lids.
            for (int i = 0; i < 3; i++)
            {
                Quaternion turn = Quaternion.Euler(0, 120f * i, 0);
                Vector3 At(float x, float y, float z) => turn * V(x, y, z);
                Vector3 gaze = At(0, .47f, .883f);
                Vector3 iris = At(.067f, 1.119f, 1.102f);
                Vector3 Lens(float depth) => iris + gaze * depth;
                b.Tube(Lens(-.182f), iris, .092f, .177f, f.Carbon, 12);
                b.Tube(Lens(-.014f), Lens(.023f), .179f, .152f, f.Edge, 12, Glass);
                b.Tube(Lens(.021f), Lens(.057f), .13f, .096f, BroodTeal, 12, BroodVein);
                b.Tube(Lens(.055f), Lens(.069f), .066f, .054f, Glass, 10);
                b.Tube(Lens(.068f), Lens(.076f), .031f, .025f, f.Conduit, 8, f.Core);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 bow = At(.066f + s * .423f, 1.168f, 1.242f);
                    b.Rib(At(.019f, .656f, .977f), bow, At(.122f, 1.462f, 1.004f),
                        .087f, .079f, f, f.Badge, gaze, .32f);
                }
            }
        }

        // Spore Eye
        static void XebyllSporeEyeDetails(Forge b, Finish f)
        {
            // Each arch cups a fixed amber eye below the rotating antlers.
            for (int i = 0; i < 3; i++)
            {
                float angle = 2 * Mathf.PI * i / 3;
                Vector3 ray = V(Mathf.Sin(angle), 0, Mathf.Cos(angle)), tangent = V(ray.z, 0, -ray.x);
                Vector3 Arch(float r, float y, float twist) => ray * r + Vector3.up * y - tangent * twist;
                b.Rib(Arch(.851f, .598f, .014f), Arch(.91f, .914f, .028f), Arch(.587f, 1.072f, .056f),
                    .188f, .156f, f, f.Stripe, ray, .32f);
                Vector3 Eye(float t) => Arch(.8145f + .87f * t, .8745f + .49f * t, .0315f);
                b.Tube(Eye(.02f), Eye(.126f), .14f, .122f, f.Carbon, 12, f.Edge);
                b.Tube(Eye(.123f), Eye(.157f), .101f, .079f, f.Badge, 12, Glass);
                b.Tube(Eye(.153f), Eye(.169f), .04f, .032f, f.Stripe, 8, f.Core);
            }
        }

        // Brittle Eye
        static void XebyllBrittleEyeDetails(Forge b, Finish f)
        {
            // The four horizon receivers share a ring of eyelids anchored to the twisting outer ribs.
            for (int i = 0; i < 4; i++)
            {
                Quaternion turn = Quaternion.Euler(0, 90f * i + 4.76f, 0);
                Vector3 At(float x, float y, float z) => turn * V(x, y, z);
                Vector3 left = At(-.515f, 1.308f, .515f), right = At(.515f, 1.308f, .515f);
                Vector3 gaze = At(0, .262f, .965f), eye = At(0, 1.308f, .738f);
                b.Rib(left, At(0, 1.591f, .883f), right, .076f, .069f, f, f.Badge, gaze, .61f);
                b.Rib(right, At(0, 1.025f, 1.039f), left, .058f, .057f, f, f.Stripe, gaze, .61f);
                b.Tube(eye - gaze * .133f, eye, .096f, .151f, f.Edge, 14, Glass);
                b.Tube(eye - gaze * .008f, eye + gaze * .036f, .075f, .039f, f.Badge, 10, f.Core);
            }
        }

        // Cloister
        static void XebyllCloisterDetails(Forge b, Finish f)
        {
            // Five shield lenses nest on the sloping shoulders of the Cloister's outer petals.
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72f * Mathf.Deg2Rad;
                Vector3 ray = V(Mathf.Sin(a), 0, Mathf.Cos(a)), sweep = V(ray.z, 0, -ray.x);
                Vector3 seat = ray * .991f + sweep * .065f + Vector3.up * .726f;
                Vector3 axis = ray * .775f + sweep * .105f + Vector3.up * .623f;
                b.Tube(seat - axis * .071f, seat + axis * .021f, .137f, .114f, f.Edge, 12, f.Carbon);
                b.Tube(seat + axis * .018f, seat + axis * .056f, .093f, .068f, BroodTeal, 12, Glass);
                b.Tube(seat + axis * .053f, seat + axis * .068f, .037f, .026f, BroodVein, 10, f.Core);
            }
        }

        // Halo Root
        static void XebyllHaloRootDetails(Forge b, Finish f)
        {
            // Six paired arches grow from the tall whorl, clear of the rotating petals.
            Vector3 CrownRay(float degrees)
            {
                float angle = degrees * Mathf.Deg2Rad;
                return V(Mathf.Sin(angle), 0, Mathf.Cos(angle));
            }
            for (int i = 0; i < 6; i++)
            {
                float bearing = i * 60f;
                Vector3 stem = CrownRay(bearing), tangent = V(stem.z, 0, -stem.x);
                Vector3 root = stem * .891f + tangent * .19f + Vector3.up * 1.557f;
                Vector3 bend = stem * .759f + tangent * .25f + Vector3.up * 1.78f;
                Vector3 ray = CrownRay(bearing + 25f), mid = CrownRay(bearing + 55f);
                Vector3 seat = ray * .72f + Vector3.up * 1.879f;
                Vector3 next = CrownRay(bearing + 85f) * .72f + Vector3.up * 1.879f;
                b.Rib(root, bend, seat, .112f, .073f, f, f.Edge, ray, .69f);
                b.Rib(seat, mid * .817f + Vector3.up * 1.978f, next, .081f, .054f, f, f.Conduit, Vector3.up, .66f);
                b.Rib(next, mid * .914f + Vector3.up * 1.54f, seat, .042f, .036f, f, f.Badge, mid, .61f);
                Vector3 axis = ray * .6f + Vector3.up * .8f;
                b.Tube(seat - axis * .057f, seat + axis * .069f, .086f, .073f, f.Edge, 10, f.Carbon);
                b.Tube(seat + axis * .064f, seat + axis * .096f, .055f, .04f, Glass, 10, f.Core);
            }
        }

        // Red Berth
        static void XebyllRedBerthDetails(Forge b, Finish f)
        {
            // The collar hangs from the six shell ribs, above the sliding doors.
            static Vector3 Rim(float angle, float radius, float height) =>
                V(Mathf.Sin(angle * Mathf.Deg2Rad) * radius, height, Mathf.Cos(angle * Mathf.Deg2Rad) * radius);
            for (int i = 0; i < 6; i++)
            {
                float a = 5 + i * 60;
                Vector3 seat = Rim(a, .79f, .86f);
                b.Rib(Rim(a, 1.062f, .86f), Rim(a, .933f, .932f), seat, .112f, .068f, f, f.Edge, Vector3.up, .68f);
                b.Rib(seat, Rim(a + 30, .9f, .815f), Rim(a + 60, .79f, .86f), .062f, .044f, f, f.Stripe, Vector3.up, .72f);
                Vector3 elbow = Rim(a + 30, .796f, .863f);
                b.Tube(Rim(a, .8f, .884f), elbow, .022f, .016f, f.Badge);
                b.Tube(elbow, Rim(a + 60, .8f, .884f), .016f, .022f, f.Badge);
                b.Hull(Carapace, seat.x, seat.z, .108f, .122f, .808f, .938f, f.Carbon, f.Edge, .17f, a);
                b.Tube(Rim(a, .779f, .931f), Rim(a, .779f, .955f), .066f, .052f, Joint, 10, Glass);
                b.Tube(Rim(a, .779f, .953f), Rim(a, .779f, .963f), .029f, .023f, f.Carbon, 8, f.Core);
            }
        }

        // Gill Disc
        static void XebyllGillDiscDetails(Forge b, Finish f)
        {
            // Six swept gills carry the signal from the rim to the fixed mast collar.
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                Vector3 ray = V(Mathf.Sin(a), 0, Mathf.Cos(a));
                Vector3 tangent = V(ray.z, 0, -ray.x);
                Vector3 seat = ray * .584f + Vector3.up * .451f;
                b.Rib(seat, ray * .428f + tangent * .214f + Vector3.up * .672f,
                    ray * .124f + Vector3.up * .557f, .132f, .069f, f, f.Badge, Vector3.up, .28f);
                b.Tube(seat, seat + ray * .044f + Vector3.up * .109f, .093f, .066f, BroodTeal, 12, BroodVein);
            }
        }

        // Gilt Gills
        static void XebyllGiltGillsDetails(Forge b, Finish f)
        {
            // Six flared hydrophones sit on the dome braces below the spinning crown.
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                Vector3 ray = V(Mathf.Sin(a), 0, Mathf.Cos(a));
                Vector3 seat = ray * .568f + Vector3.up * .542f;
                Vector3 axis = ray * .6f + Vector3.up * .8f;
                b.Tube(seat, seat + axis * .211f, .088f, .149f, f.Plate, 16, f.Badge);
                b.Tube(seat + axis * .207f, seat + axis * .231f, .119f, .101f, f.Carbon, 16, Glass);
                b.Tube(seat + axis * .228f, seat + axis * .251f, .038f, .025f, f.Edge, 8, f.Core);
            }
        }

        // Nectar Pool I
        static void XebyllNectarPoolIDetails(Forge b, Finish f)
        {
            // Each feed line branches into three nectar bladders along the landing ledge.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .694f;
                b.Tube(V(x, .415f, -.36f), V(x, .404f, .16f), .034f, .017f, BroodVein);
                for (int i = 0; i < 3; i++)
                {
                    float z = -.213f + i * .179f, r = .094f - i * .013f;
                    b.Hull(Circle12, x, z, r, r, .381f, .439f, BroodBronze, f.Edge, .06f);
                    b.Shell(x, BroodTeal, BroodVein, 1f, (.431f, z, .71f * r, .71f * r),
                        (.461f, z, .77f * r, .77f * r), (.438f + r, z + .015f, .31f * r, .34f * r));
                }
            }
        }

        // Nectar Pool II
        static void XebyllNectarPoolIIDetails(Forge b, Finish f)
        {
            // Chitin hoops hold a tapered nectar sac on the outer ledge of each berth.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = .731f * s;
                b.Loft(x, Glass, BroodTeal, 1f,
                    (-.355f, .449f, .051f, .049f), (-.192f, .462f, .081f, .099f),
                    (-.042f, .468f, .086f, .108f), (.091f, .459f, .078f, .091f), (.183f, .444f, .044f, .043f));
                for (int i = -1; i <= 1; i++)
                {
                    float z = -.049f + i * .118f;
                    b.Rib(V(.652f * s, .381f, z), V(x, .785f - .032f * i * i, z + .067f),
                        V(.817f * s, .379f, z), .029f, .021f, f, i == 0 ? f.Stripe : f.Badge, Vector3.up, .72f);
                }
                b.Tube(V(x, .444f, .167f), V(x, .444f, .209f), .061f, .047f, f.Edge, 10, Joint);
                b.Tube(V(x, .444f, .208f), V(x, .444f, .218f), .029f, .022f, BroodVein, 8, f.Core);
            }
        }

        // Handroot
        static void XebyllHandrootDetails(Forge b, Finish f)
        {
            // The two arm saddles cradle a shared inspection eye above the work apron.
            Vector3 Eye(float t) => V(0, .496f + .6f * t, .602f + .8f * t);
            b.Tube(Eye(-.231f), Eye(0), .196f, .159f, f.Carbon, 16);
            b.Tube(Eye(-.025f), Eye(.031f), .17f, .153f, f.Edge, 16, f.Badge);
            b.Tube(Eye(.028f), Eye(.047f), .131f, .122f, Joint, 16, Dark);
            b.Tube(Eye(.044f), Eye(.08f), .108f, .083f, Glass, 16, Glass);
            b.Tube(Eye(.078f), Eye(.093f), .044f, .032f, f.Edge, 12, f.Core);
            for (int s = -1; s <= 1; s += 2)
                b.Rib(V(s * .327f, .561f, .236f), V(s * .265f, .633f, .561f),
                    V(s * .144f, .529f, .596f), .074f, .056f, f, f.Badge, Vector3.up, .58f);
        }

        // Manyhand Root
        static void XebyllManyhandRootDetails(Forge b, Finish f)
        {
            // Each arm draws from a resin cartridge, with a longer feed for the central boom.
            b.Hull(Carapace, 0, .775f, .284f, .139f, .094f, .226f, f.Carbon, f.Stripe);
            b.Hull(Carapace, 0, .464f, .276f, .146f, .462f, .603f, f.Carbon, f.Edge);
            for (int i = -1; i <= 1; i++)
            {
                float x = i * .163f;
                Vector3 foot = V(x, .198f, .831f);
                Vector3 neck = V(x, i == 0 ? .572f : .511f, .622f);
                Vector3 shoulder = Vector3.Lerp(foot, neck, .78f);
                b.Tube(foot, Vector3.Lerp(foot, neck, .21f), .053f, .077f, f.Carbon);
                b.Tube(Vector3.Lerp(foot, neck, .19f), shoulder, .068f, .075f, f.Edge, 12);
                b.Tube(shoulder, neck, .075f, .042f, f.Badge, 12);
                b.Tube(neck, V(x, neck.y, .448f), .043f, .044f, f.Stripe);
                b.Tube(shoulder, shoulder + V(0, .05f, .073f), .051f, .045f, f.Carbon, 10, f.Core);
            }
        }

        // Soot Screen
        static void XebyllSootScreenDetails(Forge b, Finish f)
        {
            // Smoked vanes span the fourth rib section and the next spine's fifth section and tip.
            for (int i = 0; i < 7; i++)
            {
                float a = 2 * Mathf.PI * i / 7;
                Vector3 ray = V(Mathf.Sin(a), 0, Mathf.Cos(a)), tangent = V(ray.z, 0, -ray.x);
                Vector3 foot = ray * .907f - tangent * .275f + Vector3.up * 1.035f;
                Vector3 heel = ray * .834f + tangent * .358f + Vector3.up * 1.241f;
                Vector3 tip = ray * .884f + tangent * .117f + Vector3.up * 1.434f;
                b.Face(foot, heel, tip, Glass, ray);
                b.Face(foot, tip, heel, f.Carbon, -ray);
                b.Rib(foot, (foot + tip) * .5f + ray * .027f, tip, .046f, .037f, f, f.Badge, ray, .62f);
                b.Tube(foot, heel, .025f, .014f, f.Edge, 6);
                Vector3 axis = ray * .8f + Vector3.up * .6f;
                b.Tube(tip - axis * .039f, tip + axis * .052f, .074f, .063f, f.Edge, 10, f.Carbon);
                b.Tube(tip + axis * .045f, tip + axis * .071f, .043f, .032f, Glass, 10, f.Core);
            }
        }

        // Brine Heart
        static void XebyllBrineHeartDetails(Forge b, Finish f)
        {
            // Three swept ribs carry the pressure lens above the turbine.
            for (int i = 0; i < 3; i++)
            {
                float a = (30 + 120 * i) * Mathf.Deg2Rad;
                Vector3 ray = V(Mathf.Sin(a), 0, Mathf.Cos(a));
                Vector3 bend = ray * .647f + V(ray.z * .266f, 1.087f, -ray.x * .266f);
                b.Rib(ray * .533f + V(0, .469f, 0), bend, ray * .072f + V(0, .963f, 0),
                    .077f, .049f, f, f.Badge, Vector3.up, .55f);
            }
            b.Shell(0, f.Carbon, f.Edge, 1, (.905f, 0, .063f, .063f), (.953f, 0, .126f, .126f),
                (.991f, 0, .118f, .118f), (1.013f, 0, .088f, .088f));
            b.Tube(V(0, 1.008f, 0), V(0, 1.039f, 0), .077f, .042f, Glass, 12, f.Core);
        }

        // Brine Hook
        static void XebyllBrineHookDetails(Forge b, Finish f)
        {
            // Arched gill covers bridge the two buoyancy chambers beneath the hooks.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .746f;
                b.Hull(Carapace, x, .041f, .106f, .212f, .252f, .296f, f.Plate, f.Carbon, .12f);
                for (int i = -1; i <= 1; i++)
                {
                    float z = .024f + i * .098f;
                    b.Rib(V(s * .65f, .265f, z), V(s * .729f, .461f - i * i * .034f, z - .062f),
                        V(s * .85f, .264f, z + .029f), .052f, .037f, f, i == 0 ? f.Stripe : f.Badge, Vector3.up, .56f);
                }
                b.Tube(V(x, .284f, .188f), V(x, .311f, .206f), .036f, .019f, Glass, 8, f.Core);
            }
        }

        // Fang Shoal
        static void XebyllFangShoalDetails(Forge b, Finish f)
        {
            // A ribbed hydrophone fairing between the two launch channels.
            b.Loft(0, f.Carbon, Glass, .78f,
                (.46f, .34f, .16f, .057f), (.574f, .353f, .266f, .112f),
                (.704f, .302f, .219f, .098f), (.844f, .224f, .108f, .056f));
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 3; i++)
                {
                    float z = .57f + .078f * i, y = .46f - .038f * i, w = .258f - .03f * i;
                    b.Rib(V(s * .014f, y, z), V(s * w * .84f, y + .006f, z - .039f),
                        V(s * w, y - .126f, z + .023f), .029f, .024f, f, f.Badge, Vector3.up, .48f);
                }
            b.Rib(V(0, .413f, .46f), V(0, .565f, .663f), V(0, .205f, .88f), .053f, .039f, f, f.Edge);
        }

        // Burn Pit
        static void XebyllBurnPitDetails(Forge b, Finish f)
        {
            // Four sloping cooling vents between the Burn Pit's diagonal supports.
            for (int i = 0; i < 4; i++)
            {
                Vector3 ray = Quaternion.AngleAxis(90 * i, Vector3.up) * Vector3.forward;
                Vector3 normal = ray * .6f + Vector3.up * .8f, rim = V(ray.z, 0, -ray.x) * .125f;
                Vector3 mouth = ray * .674f + Vector3.up * .301f;
                b.Tube(mouth - normal * .124f, mouth, .157f, .137f, f.Edge, 16, f.Carbon);
                b.Tube(mouth - normal * .012f, mouth + normal * .009f, .114f, .103f, Dark, 16, BroodTeal);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 lip = mouth + (Vector3.up * .6f - ray * .8f) * (.035f * s) - normal * .006f;
                    b.Rib(lip - rim, lip + normal * .063f, lip + rim, .026f, .018f, f, f.Edge, normal, .54f);
                }
            }
        }

        // Fire Vent
        static void XebyllFireVentDetails(Forge b, Finish f)
        {
            // Split exhaust throats on the four fixed buttresses below the turntable.
            for (int i = 0; i < 4; i++)
            {
                float angle = (45 + i * 90) * Mathf.Deg2Rad;
                Vector3 ray = V(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                Vector3 axis = ray * .6f + Vector3.up * .8f;
                Vector3 lip = ray * .915f + Vector3.up * .496f;
                Vector3 bar = V(ray.z, 0, -ray.x) * .118f;
                b.Tube(lip - axis * .216f, lip, .166f, .142f, f.Plate, 14, f.Edge);
                b.Tube(lip - axis * .014f, lip + axis * .009f, .119f, .113f, f.Carbon, 14, Dark);
                b.Tube(lip, lip + axis * .014f, .071f, .063f, f.Conduit, 10);
                b.Tube(lip + axis * .018f - bar, lip + axis * .018f + bar, .022f, .022f, f.Stripe);
            }
        }

        // Cinderwall
        static void XebyllCinderwallDetails(Forge b, Finish f)
        {
            // Three bowed scutes guard each end grille, leaving the beacon rail open.
            for (int s = -1; s <= 1; s += 2)
                for (int i = -1; i <= 1; i++)
                {
                    float z = i * .154f;
                    b.Rib(V(.642f * s, 1.069f, z), V(.771f * s, i == 0 ? 1.337f : 1.271f, z - .048f),
                        V(.854f * s, 1.069f, z), .049f, .032f, f, i == 0 ? BroodVein : f.Edge, Vector3.up, .69f);
                }
        }
    }
}
