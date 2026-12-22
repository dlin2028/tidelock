using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void GeuWing(Design design, Role role, int tier, float beam, float nose, Finish f, bool tanker = false)
        {
            (float span, float elbow, float root, float shoulder, float tip, float chord, float aft, float rise) =
                (role, tier) switch
                {
                    (Role.Scout, 1) => (1.716f, .772f, .317f, .141f, -.129f, .101f, -.163f, .15f),
                    (Role.Scout, _) when tanker => (2.032f, .794f, .514f, .216f, -.256f, .167f, -.357f, .101f),
                    (Role.Scout, _) => (1.473f, .814f, .817f, .25f, -.824f, .146f, -.516f, .067f),
                    (Role.Radar, _) => (1.836f, .785f, .414f, .192f, -.235f, .137f, -.319f, .118f),
                    (Role.Fighter, 1) => (1.006f, .589f, .879f, .188f, -.205f, .166f, -.371f, .046f),
                    (Role.Fighter, 2) => (1.112f, .636f, .854f, .323f, -.173f, .151f, -.461f, .077f),
                    (Role.Fighter, _) => (1.011f, .573f, 1.108f, .223f, -.323f, .131f, -.742f, .042f),
                    (Role.TorpedoBomber, _) => (1.693f, .884f, .431f, .296f, -.017f, .139f, -.265f, -.069f),
                    (Role.Bomber, 1) => (1.564f, .742f, .55f, .312f, -.123f, .152f, -.369f, .031f),
                    (Role.Bomber, 2) => (1.808f, .854f, .604f, .285f, -.172f, .143f, -.278f, .113f),
                    (Role.Bomber, 3) => (2.262f, .968f, 1.015f, .327f, -.831f, .143f, -.487f, .056f),
                    _ => (2.171f, 1.131f, .979f, .413f, -.322f, .356f, -.832f, .127f)
                };

            Forge b = design.Hull;
            design.Width = span;
            bool observer = role == Role.Scout, fighter = role == Role.Fighter;
            bool large = role == Role.Bomber && tier >= 3;
            float thickness = tanker ? .076f : observer ? .032f : large ? .086f : .057f;
            float axis = role == Role.Bomber && tier == 2 ? -.053f : .026f;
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
                for (int i = 0; i < 2; i++)
                {
                    Vector3 wick = Vector3.Lerp(tipBack, kink, .033f + .041f * i);
                    b.Tube(wick + .019f * Vector3.forward, wick - .088f * Vector3.forward,
                        .004f, .002f, Joint, 5);
                }
                Airfoil(b, V(foot.x, .016f, root), lead, kink, foot, thickness, thickness * .641f, f, false);
                Airfoil(b, lead, tipFront, tipBack, kink, thickness * .641f, .014f, f, true);
                float y = axis + thickness * .32f;
                float engine = observer ? .237f : fighter ? .245f : large ? .43f :
                    role == Role.TorpedoBomber ? .224f : .372f;
                if (observer && tier == 1)
                    b.Loft(s * .313f, f.Plate.Shade(.76f), f.Plate, .95f,
                        (-1.206f, .061f, .009f, .013f), (-1.048f, .055f, .024f, .033f),
                        (-.854f, .044f, .027f, .03f), (-.319f, .027f, .034f, .035f),
                        (-.079f, .025f, .046f, .044f), (.153f, .023f, .054f, .052f),
                        (.226f, .022f, .046f, .043f), (.29f, .019f, .015f, .014f));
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
                const float station = -.217f;
                for (int s = -1; s <= 1; s += 2)
                    b.Shell(s * .074f, f.Plate, Steel, .83f,
                        (.087f, -.103f, .029f, .153f), (.156f, -.153f, .018f, .105f),
                        (.258f, station, .013f, .066f));
                b.Shell(0, Steel, Joint, 1, (.245f, station, .106f, .106f),
                    (.261f, station, .121f, .121f), (.279f, station, .112f, .112f));
                var disc = new Forge();
                disc.Shell(0, f.Carbon, f.Plate, 1, (-.036f, 0, .134f, .134f),
                    (-.023f, 0, .288f, .288f), (-.008f, 0, .362f, .362f),
                    (0, 0, .374f, .374f), (.009f, 0, .365f, .365f),
                    (.026f, 0, .275f, .275f), (.035f, 0, .121f, .121f));
                void Band(float x0, float y0, float x1, float y1, Alloy paint) =>
                    disc.Quad(V(x0, y0, -.024f), V(x1, y1, -.024f),
                        V(x1, y1, .024f), V(x0, y0, .024f), paint, Vector3.up);
                Band(-.119f, .036f, .119f, .036f, f.Carbon);
                for (int s = -1; s <= 1; s += 2)
                {
                    Band(s * .119f, .036f, s * .273f, .027f, f.Carbon);
                    Band(s * .273f, .027f, s * .351f, .013f, f.Stripe);
                }
                Articulate(design, disc, V(0, .311f, station), Motion.Sweep);
            }
        }

        private static void GeuAircraft(Forge b, Role role, int tier, Finish f)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                void Wing(Vector3 root, Vector3 tip, Vector3 outer, Vector3 inner, float depth)
                {
                    Vector3 Flip(Vector3 v) => V(s * v.x, v.y, v.z);
                    Airfoil(b, Flip(root), Flip(tip), Flip(outer), Flip(inner), depth, depth * .44f, f, true);
                }
                switch (role)
                {
                    case Role.Scout when tier == 1:
                        b.Shell(s * .313f, f.Plate, f.Plate.Shade(.91f), .96f,
                            (.045f, -.982f, .023f, .207f), (.091f, -1.041f, .016f, .151f),
                            (.217f, -1.119f, .011f, .087f), (.26f, -1.143f, .008f, .066f));
                        Airfoil(b, V(0, .248f, -.934f), V(s * .44f, .261f, -1.119f),
                            V(s * .44f, .261f, -1.216f), V(0, .248f, -1.231f), .02f, .008f, f, false);
                        break;
                    case Role.Scout:
                        b.Loft(s * .674f, Joint, f.Plate, .63f,
                            (-.437f, .038f, .026f, .021f), (.118f, .046f, .107f, .086f),
                            (.576f, .033f, .079f, .061f), (.897f, .012f, .044f, .043f));
                        b.Tube(V(s * .674f, .012f, .89f), V(s * .674f, .012f, .951f),
                            .043f, .023f, Glass, 8);
                        break;
                    case Role.Radar:
                    {
                        float x = s * .703f;
                        b.Shell(x, f.Plate, Steel, .81f, (-.094f, .134f, .032f, .171f),
                            (-.027f, .083f, .021f, .161f), (.032f, .009f, .016f, .152f));
                        b.Loft(x, Joint, f.Plate, .96f, (-.162f, -.132f, .057f, .057f),
                            (-.061f, -.133f, .074f, .074f), (.132f, -.133f, .102f, .102f),
                            (.283f, -.133f, .108f, .108f), (.385f, -.133f, .099f, .099f));
                        Vector3 Engine(float z) => V(x, -.133f, z);
                        b.Tube(Engine(.384f), Engine(.403f), .1f, .095f, Steel, 16, Joint);
                        b.Tube(Engine(.402f), Engine(.405f), .083f, .083f, Joint, 16, Dark);
                        b.Tube(Engine(-.139f), Engine(-.198f), .061f, .049f, Steel, 12, Dark);
                        b.Exhaust(Engine(-.198f), .049f);
                        break;
                    }
                    case Role.Fighter when tier == 1:
                        b.Loft(s * .237f, f.Plate.Shade(.73f), f.Plate, .84f,
                            (-.318f, .036f, .094f, .091f), (.054f, .034f, .117f, .106f),
                            (.225f, .022f, .112f, .098f), (.397f, -.003f, .092f, .078f),
                            (.528f, -.024f, .073f, .059f));
                        b.Loft(s * .237f, Steel, f.Edge, .72f,
                            (.512f, -.022f, .076f, .061f), (.544f, -.025f, .069f, .055f));
                        b.Loft(s * .237f, Dark, f.Carbon, .72f,
                            (.543f, -.025f, .062f, .048f), (.547f, -.025f, .059f, .045f));
                        Airfoil(b, V(s * .094f, .004f, 1.037f), V(s * .366f, .033f, .362f),
                            V(s * .339f, .036f, .181f), V(s * .105f, .041f, .311f),
                            .029f, .014f, f, false);
                        break;
                    case Role.Fighter when tier == 2:
                        // Swept intake shoulders blend the engine cases into the wing roots.
                        b.Loft(s * .237f, f.Plate.Shade(.78f), f.Plate, .77f,
                            (-.194f, .046f, .098f, .077f), (.046f, .031f, .126f, .104f),
                            (.227f, .018f, .114f, .093f), (.361f, -.006f, .092f, .073f),
                            (.448f, -.024f, .081f, .053f));
                        b.Loft(s * .237f, f.Carbon, Joint, .68f,
                            (.445f, -.024f, .071f, .044f), (.454f, -.024f, .067f, .04f));
                        // Slim wingtip receiver with a dielectric nose and tapered aft cone.
                        b.Loft(s * 1.13f, Steel, f.Plate, .97f,
                            (-.591f, .077f, .01f, .01f), (-.506f, .077f, .032f, .033f),
                            (-.402f, .077f, .042f, .043f), (-.018f, .077f, .042f, .043f),
                            (.067f, .077f, .038f, .038f));
                        b.Loft(s * 1.13f, Joint, f.Plate.Shade(.72f), 1,
                            (.066f, .077f, .038f, .038f), (.122f, .077f, .029f, .03f),
                            (.158f, .077f, .014f, .015f), (.165f, .077f, .004f, .004f));
                        break;
                    case Role.Fighter:
                        b.Loft(s * .217f, f.Plate.Shade(.88f), f.Plate, .82f,
                            (-.854f, .081f, .057f, .028f), (-.587f, .086f, .122f, .056f),
                            (-.274f, .078f, .163f, .074f), (.038f, .072f, .177f, .078f),
                            (.341f, .063f, .142f, .061f), (.628f, .051f, .091f, .042f),
                            (.83f, .037f, .028f, .014f));
                        b.Loft(s * .252f, Joint, f.Plate, .63f,
                            (-.436f, .02f, .082f, .064f), (-.068f, .019f, .113f, .091f),
                            (.204f, .003f, .102f, .086f), (.394f, -.034f, .091f, .064f),
                            (.488f, -.038f, .084f, .053f));
                        b.Loft(s * .252f, f.Carbon, Dark, .59f,
                            (.486f, -.038f, .075f, .043f), (.496f, -.038f, .074f, .042f));
                        Airfoil(b, V(s * .093f, .041f, .972f), V(s * .484f, .079f, .583f),
                            V(s * .484f, .079f, .519f), V(s * .093f, .058f, .668f), .022f, .007f, f, false);
                        break;
                    case Role.Bomber when tier == 1:
                    {
                        float x = s * .622f;
                        Vector3 Axis(float z) => V(x, -.138f, z);
                        b.Loft(x, Joint, f.Plate, .86f,
                            (-.261f, .008f, .009f, .018f), (-.057f, -.018f, .032f, .058f),
                            (.164f, -.031f, .029f, .071f), (.31f, -.059f, .012f, .032f));
                        b.Loft(x, f.Plate.Shade(.73f), f.Plate, 1,
                            (-.302f, -.138f, .064f, .063f), (-.226f, -.138f, .078f, .077f),
                            (.035f, -.138f, .101f, .102f), (.281f, -.138f, .116f, .117f),
                            (.448f, -.138f, .113f, .114f), (.51f, -.138f, .105f, .105f));
                        b.Tube(Axis(.505f), Axis(.525f), .106f, .1f, Steel, 16, Dark);
                        b.Tube(Axis(-.296f), Axis(-.373f), .066f, .053f, Joint, 12, Dark);
                        b.Exhaust(Axis(-.374f), .053f);
                        break;
                    }
                    case Role.Bomber when tier == 2:
                    {
                        float x = s * 1.046f;
                        b.Shell(x, f.Plate.Shade(.84f), f.Plate, .92f,
                            (-.171f, .064f, .028f, .107f), (-.122f, .043f, .017f, .089f),
                            (-.055f, .013f, .021f, .104f), (-.016f, .003f, .034f, .141f));
                        b.Loft(x, f.Plate.Shade(.74f), f.Plate, .91f,
                            (-.499f, -.179f, .012f, .018f), (-.31f, -.196f, .047f, .038f),
                            (-.094f, -.211f, .074f, .055f), (-.081f, -.219f, .076f, .066f),
                            (.153f, -.214f, .081f, .067f), (.383f, -.197f, .065f, .054f),
                            (.521f, -.17f, .036f, .034f), (.587f, -.151f, .007f, .012f));
                        b.Loft(s * .144f, f.Plate.Shade(.78f), f.Plate, .89f,
                            (-.479f, -.038f, .012f, .014f), (-.232f, -.083f, .043f, .065f),
                            (.261f, -.081f, .047f, .066f), (.587f, -.067f, .036f, .055f),
                            (.707f, -.029f, .012f, .012f));
                        break;
                    }
                    case Role.Bomber when tier == 3:
                        // The nacelle tapers inside the elevon hinge at the trailing edge.
                        b.Loft(s * .43f, f.Plate.Shade(.84f), f.Plate, .93f,
                            (-.939f, .054f, .092f, .052f), (-.716f, .058f, .131f, .083f),
                            (-.493f, .064f, .172f, .108f), (-.181f, .068f, .277f, .127f),
                            (.095f, .073f, .252f, .116f), (.259f, .091f, .207f, .082f),
                            (.373f, .099f, .137f, .051f));
                        b.Loft(s * .43f, Joint, f.Carbon, .59f, (.372f, .111f, .122f, .034f),
                            (.383f, .111f, .112f, .03f));
                        b.Loft(s * .43f, Dark, Dark, .59f, (.382f, .111f, .101f, .023f),
                            (.386f, .111f, .099f, .022f));
                        b.Loft(s * .43f, Steel, f.Plate, .72f, (.252f, .163f, .114f, .011f),
                            (.359f, .15f, .14f, .009f), (.416f, .137f, .119f, .004f));
                        break;
                    case Role.Bomber:
                        b.Hull(Chamfer, s * 1.298f, -.193f, .155f, .316f, -.123f, .148f, Joint, f.Plate);
                        for (int i = 0; i < 2; i++)
                            FlightPod(b, s * (1.184f + i * .254f), -.102f, -.592f, .117f, .884f, 0, f);
                        break;
                    case Role.TorpedoBomber:
                        b.Loft(s * .424f, f.Plate.Shade(.78f), f.Plate, .94f,
                            (-1.367f, .119f, .016f, .019f), (-1.275f, .113f, .032f, .034f),
                            (-.961f, .085f, .042f, .048f), (-.462f, .044f, .055f, .061f),
                            (-.155f, .026f, .077f, .079f), (.146f, .013f, .077f, .081f),
                            (.343f, .005f, .064f, .066f), (.445f, .003f, .052f, .054f));
                        b.Loft(s * .424f, Joint, f.Plate.Shade(.64f), 1,
                            (.444f, .003f, .052f, .054f), (.495f, .002f, .043f, .045f),
                            (.537f, .002f, .025f, .026f), (.549f, .002f, .006f, .006f));
                        b.Shell(s * .424f, f.Plate, f.Edge, .92f,
                            (.097f, -1.082f, .027f, .266f), (.168f, -1.141f, .023f, .198f),
                            (.362f, -1.299f, .011f, .083f), (.381f, -1.327f, .007f, .056f));
                        Airfoil(b, V(0, .309f, -1.119f), V(s * .596f, .326f, -1.279f),
                            V(s * .596f, .326f, -1.362f), V(0, .309f, -1.329f), .021f, .008f, f, false);
                        break;
                    case Role.Gunship:
                        Airfoil(b, V(s * .127f, .016f, .337f), V(s * .708f, -.031f, .127f),
                            V(s * .708f, -.031f, .008f), V(s * .127f, .016f, -.056f), .034f, .009f, f, false);
                        b.Loft(s * .702f, Joint, f.Plate, .87f, (-.068f, -.031f, .007f, .006f),
                            (.028f, -.031f, .018f, .016f), (.124f, -.031f, .018f, .016f),
                            (.165f, -.031f, .008f, .007f));
                        // Underslung tanks on swept, faired hardpoints.
                        b.Shell(s * .523f, Joint, f.Plate, .72f, (-.095f, .067f, .019f, .076f),
                            (-.041f, .086f, .014f, .063f), (-.009f, .098f, .024f, .081f));
                        b.Loft(s * .523f, f.Plate.Shade(.76f), f.Plate, 1,
                            (-.238f, -.125f, .012f, .012f), (-.113f, -.125f, .043f, .043f),
                            (.005f, -.125f, .056f, .056f), (.202f, -.125f, .056f, .056f),
                            (.287f, -.125f, .046f, .046f), (.338f, -.125f, .024f, .024f),
                            (.351f, -.125f, .008f, .008f));
                        break;
                    case Role.Transport when tier == 1:
                        b.Loft(s * .37f, Joint, f.Plate, .413f, (-1.364f, .262f, .065f, .048f),
                            (-1.106f, .235f, .083f, .079f), (-.511f, .087f, .114f, .092f));
                        Wing(V(0, .269f, -.996f), V(.912f, .246f, -1.21f),
                            V(.899f, .238f, -1.398f), V(0, .269f, -1.376f), .058f);
                        break;
                    case Role.Transport when tier == 4:
                        b.Loft(s * .261f, f.Plate.Shade(.8f), f.Plate, .92f,
                            (-1.49f, .172f, .021f, .022f), (-1.308f, .139f, .059f, .066f),
                            (-1.061f, .11f, .083f, .073f), (-.792f, .103f, .08f, .066f),
                            (-.471f, .086f, .034f, .03f));
                        b.Shell(s * .261f, f.Plate, f.Plate, .82f,
                            (.122f, -1.185f, .054f, .288f), (.201f, -1.249f, .036f, .239f),
                            (.412f, -1.403f, .015f, .131f), (.468f, -1.429f, .011f, .102f));
                        Wing(V(0, .425f, -1.202f), V(.794f, .451f, -1.456f),
                            V(.763f, .451f, -1.564f), V(0, .425f, -1.533f), .034f);
                        break;
                    case Role.Transport:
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
            // A continuous deckhouse carries the bridge and the forward weapon pedestal.
            b.Shell(0, f.Plate, f.Edge, .48f, (.31f, .864f, .335f, .498f),
                (.386f, .858f, .316f, .486f), (.462f, .85f, .268f, .464f));
            b.Shell(0, f.Plate, Steel, .84f, (.459f, 1.15f, .191f, .188f),
                (.558f, 1.182f, .132f, .13f), (.616f, 1.183f, .119f, .119f));
            b.Shell(0, f.Plate, f.Edge, .41f, (.457f, .723f, .252f, .266f),
                (.568f, .716f, .189f, .191f), (.593f, .713f, .214f, .177f));
            Deckhouse(b, Glass, Joint, (.593f, .713f, .214f, .177f),
                (.646f, .719f, .242f, .188f));
            b.Shell(0, f.Plate, f.Edge, .36f, (.645f, .719f, .266f, .213f),
                (.664f, .716f, .237f, .193f), (.673f, .711f, .155f, .138f));
            b.Tube(V(0, .663f, .746f), V(0, .702f, .746f), .086f, .055f, Steel, 10, Joint);
            b.Loft(0, Joint, f.Plate, .47f, (-.203f, .342f, .13f, .021f),
                (-.105f, .369f, .204f, .062f), (.347f, .369f, .214f, .062f),
                (.577f, .353f, .213f, .047f));
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = -3; i <= 3; i++)
                    b.Tube(V(i * .052f, .592f, .713f + s * .177f),
                        V(i * .059f, .648f, .719f + s * .188f), .003f, .003f, f.Edge, 4);
                RadioWhip(b, V(s * .178f, .659f, .818f), .123f, 0);
                float stack = s * .133f;
                b.Shell(stack, f.Plate, Steel, .57f, (.38f, .249f, .084f, .149f),
                    (.524f, .219f, .059f, .101f), (.57f, .196f, .054f, .079f));
                b.Tube(V(stack, .569f, .196f), V(stack, .598f, .18f), .046f, .045f, Joint, 10, Dark);
            }
        }

        private static void GeuTender(Forge b, Finish f, float rail, bool fleetTender = false)
        {
            if (fleetTender)
            {
                FleetTenderBridge(b, f);
                FleetTenderGantry(b, f);
            }
            else
            {
                b.Hull(Chamfer, -.063f, .573f, .194f, .805f, .302f, .342f, Steel, f.Plate);
                GeuCab(b, f, -.058f, 1.125f, .337f, .169f, .197f, .283f, glazing: .032f);
                b.Post(-.049f, 1.099f, .595f, .838f, .018f, Steel);
                for (int i = 0; i < 2; i++)
                    GeuCase(b, f, -.075f, -.005f + i * .392f, .339f, .156f, .18f, .181f);
            }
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
                    b.Tube(V(x, .316f, z), V(x, .375f, z), .11f, .087f, Joint, 12, Steel);
                    b.Tube(V(x, .371f, z), V(x, .719f, z), .074f, .042f, f.Plate, 10);
                    b.Post(x, z, .699f, .764f, .06f, Joint);
                    b.Shell(x, Steel, f.Plate, .48f, (.752f, z, .083f, .058f),
                        (.793f, z, .077f, .05f), (.812f, z, .065f, .034f));
                    b.Shell(x, Joint, f.Plate, .39f, (.315f, -1.311f, .115f, .189f),
                        (.425f, -1.311f, .1f, .109f));
                }
                else
                {
                    b.Hull(Circle8, x, z, .143f, .143f, .297f, .425f, Joint, f.Edge);
                    b.Post(x, z, .412f, .795f, .054f, f.Plate);
                    b.Box(x, z, .078f, .062f, .754f, .811f, Warning);
                    GeuCase(b, f, x, -1.311f, .322f, .096f, .206f, .103f);
                }
                ServiceTruss(b, V(s * .179f, .735f, z), V(s * .868f, .732f, z), .061f, 7, f);
                b.Tube(V(x, .47f, z), V(s * .688f, .734f, z), .027f, .016f, Steel, 6);
                b.Tube(V(s * .856f, .747f, z), V(s * .856f, .351f, z), .007f, .007f, Joint, 5);
                b.Box(s * .856f, z, .032f, .033f, .332f, .382f, Warning);
            }
        }

        private static void GeuShip(Forge b, Role role, int tier, Finish f)
        {
            switch (role)
            {
                case Role.Frigate:
                    b.Box(0, -.872f, .203f, .548f, .152f, .177f, Joint);
                    b.Box(0, -1.298f, .185f, .181f, .174f, .202f, Steel);
                    b.Box(0, -1.452f, .18f, .019f, .202f, .207f, Warning);
                    b.Chevrons(0, -.683f, .18f, .103f, f.Badge);
                    break;
                case Role.Destroyer:
                    Deckhouse(b, Joint, f.Plate, (.151f, -.603f, .212f, .215f),
                        (.296f, -.597f, .194f, .183f));
                    Deckhouse(b, f.Plate, f.Edge, (.294f, -.585f, .181f, .147f),
                        (.463f, -.656f, .17f, .113f));
                    break;
                case Role.Carrier:
                    b.Hull(Chamfer, -.529f, -.638f, .186f, .235f, .133f, .293f, f.Plate, Joint);
                    b.Box(-.612f, -.627f, .069f, .162f, .291f, .297f, Steel);
                    b.Box(-.646f, -.627f, .009f, .16f, .298f, .298f, Warning);
                    GeuCab(b, f, .329f, -.808f, .276f, .113f, .182f, .245f);
                    b.Post(.349f, -.811f, .515f, .849f, .026f, Joint);
                    b.Box(.349f, -.811f, .132f, .022f, .738f, .771f, f.Edge);
                    break;
                case Role.Battleship:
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
