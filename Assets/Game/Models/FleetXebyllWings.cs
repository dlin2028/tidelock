using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private static void XebyllFlight(Design design, Role role, int tier, Finish f)
        {
            Forge b = design.Hull;
            float span = design.Width;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 P(float x, float y, float z) => V(s * x, y, z);
                Vector3 side = Vector3.right * s;
                // The front spar grows across the fixed part of the wing. Secondary
                // fins branch off ahead of the articulated trailing edge.
                void Spar(float root, float bow, float sweep, float width, float thickness, float rise)
                {
                    b.Rib(P(.087f, .016f, root), P(span * .707f, rise, bow),
                        P(span * 1.046f, -.072f, sweep), width, thickness, f, f.Edge, blunt: .226f);
                    b.Rib(P(.13f, .046f, root + .08f), P(span * .481f, rise * .857f + .074f, bow),
                        P(span * .932f, .016f, sweep + .046f), width * .316f, thickness * .686f, f, f.Stripe);
                }
                switch (role)
                {
                    case Role.Scout when tier == 1:
                        Spar(.256f, .396f, -.095f, .221f, .071f, .194f);
                        b.Rib(P(.873f, .025f, .08f), P(1.38f, -.17f, .099f), P(1.294f, .136f, -.592f),
                            .149f, .067f, f, f.Edge);
                        b.Rib(P(.069f, .063f, -.302f), P(.229f, .196f, -.82f), P(.144f, .242f, -1.17f),
                            .097f, .041f, f, f.Plate, side);
                        break;
                    case Role.Scout:
                        Spar(.686f, .625f, -.921f, .278f, .093f, .168f);
                        b.Rib(P(.069f, .016f, .777f), P(.629f, .229f, .736f), P(.878f, .114f, .306f),
                            .181f, .073f, f, f.Edge);
                        b.Rib(P(.242f, .041f, -.216f), P(.267f, .263f, -.854f), P(.601f, .012f, -1.367f),
                            .115f, .09f, f, f.Stripe);
                        b.Rib(P(1.255f, .011f, -.443f), P(1.861f, .067f, -.765f), P(1.415f, .145f, -1.397f),
                            .167f, .076f, f, f.Edge);
                        break;
                    case Role.Fighter when tier == 1:
                        Spar(.643f, .325f, -.735f, .205f, .091f, .134f);
                        b.Rib(P(.141f, .017f, .954f), P(.529f, .251f, .596f), P(.721f, .135f, -.124f),
                            .171f, .098f, f, f.Plate);
                        b.Rib(P(.324f, .075f, -.302f), P(.574f, .11f, -.889f), P(.955f, .309f, -1.13f),
                            .123f, .06f, f, f.Edge);
                        break;
                    case Role.Fighter when tier == 2:
                        Spar(.757f, .605f, -.395f, .202f, .107f, .147f);
                        b.Rib(P(.202f, .035f, .614f), P(.736f, .147f, .919f), P(.891f, .031f, .763f),
                            .16f, .066f, f, f.Edge);
                        b.Rib(P(.902f, .031f, -.197f), P(1.339f, -.138f, -.098f), P(1.291f, .248f, .262f),
                            .19f, .074f, f, f.Stripe);
                        b.Rib(P(.236f, .117f, -.167f), P(.43f, .256f, -.618f), P(.128f, .123f, -1.432f),
                            .161f, .075f, f, f.Edge);
                        break;
                    case Role.Fighter:
                        Spar(.998f, .544f, -.997f, .323f, .128f, .196f);
                        for (int i = 0; i < 3; i++)
                            b.Rib(P(.208f, .062f, .973f - i * .366f), P(.565f, .277f, .883f - i * .46f),
                                P(.971f + i * .146f, .041f, .088f - i * .463f), .137f, .067f, f, i == 1 ? f.Stripe : f.Edge);
                        b.Rib(P(.307f, .118f, -.266f), P(.451f, .527f, -.72f), P(.736f, .262f, -1.429f),
                            .203f, .096f, f, f.Edge, side);
                        break;
                    case Role.Radar:
                        Spar(.436f, .43f, -.223f, .242f, .086f, .134f);
                        b.Rib(P(.362f, .036f, .298f), P(1.104f, .155f, 1.058f), P(1.567f, .071f, .632f),
                            .163f, .088f, f, f.Edge);
                        b.Rib(P(1.449f, -.044f, -.209f), P(1.9f, -.128f, .269f), P(1.561f, .075f, .638f),
                            .162f, .093f, f, f.Stripe);
                        break;
                    case Role.Bomber when tier == 1:
                        Spar(.631f, .523f, -.46f, .283f, .119f, .178f);
                        b.Rib(P(.079f, .068f, .766f), P(.713f, .204f, .991f), P(1.121f, .028f, -.079f),
                            .252f, .125f, f, f.Edge);
                        b.Rib(P(.213f, .078f, .201f), P(.658f, .26f, -.331f), P(.445f, .282f, -1.157f),
                            .184f, .128f, f, f.Stripe);
                        break;
                    case Role.Bomber when tier == 2:
                        Spar(.486f, .433f, -.313f, .193f, .102f, .014f);
                        b.Rib(P(.329f, .044f, .323f), P(.865f, .116f, .71f), P(1.114f, -.086f, .335f),
                            .188f, .079f, f, f.Edge);
                        b.Rib(P(1.343f, -.06f, -.426f), P(1.879f, -.158f, -.074f), P(1.636f, .113f, .438f),
                            .188f, .09f, f, f.Stripe);
                        b.Rib(P(.383f, .04f, -.351f), P(.28f, .412f, -.835f), P(.869f, .263f, -1.426f),
                            .141f, .083f, f, f.Edge);
                        break;
                    case Role.Bomber:
                        Spar(.808f, .713f, -1.01f, .343f, .156f, .197f);
                        for (int i = 0; i < 3; i++)
                            b.Rib(P(.258f, .031f, .481f - .321f * i), P(.804f, .199f, .577f - .379f * i),
                                P(1.225f + .196f * i, .071f, -.157f - .469f * i), .178f, .124f, f, i == 1 ? f.Stripe : f.Edge);
                        b.Rib(P(.382f, .062f, -.195f), P(.943f, .469f, -.641f), P(.418f, .184f, -1.655f),
                            .285f, .166f, f, f.Edge);
                        break;
                    case Role.TorpedoBomber:
                        Spar(.319f, .191f, .002f, .238f, .106f, -.056f);
                        b.Rib(P(.321f, .021f, .263f), P(.985f, .168f, .162f), P(1.423f, .043f, .956f),
                            .164f, .102f, f, f.Edge);
                        b.Rib(P(1.339f, -.048f, -.165f), P(1.695f, -.127f, .309f), P(1.424f, .041f, .945f),
                            .221f, .107f, f, f.Stripe);
                        break;
                    case Role.Gunship when tier == 4:
                        // Scoriac Crown has a fluted dorsal crest between the ducts.
                        for (int i = 0; i < 4; i++)
                            b.Rib(P(.278f, .128f, .331f - i * .277f), P(.49f, .414f, .169f - i * .292f),
                                P(.396f + i * .109f, .436f + .124f * i, -.061f - i * .391f),
                                .184f, .091f, f, i == 2 ? f.Stripe : f.Edge, side);
                        b.Rib(P(.35f, .075f, .742f), P(.511f, .309f, 1.431f), P(.203f, -.014f, 1.72f),
                            .214f, .146f, f, f.Edge);
                        b.Rib(P(.392f, .028f, .036f), P(1.934f, .114f, .206f), P(1.56f, .087f, -.84f),
                            .165f, .093f, f, f.Stripe);
                        break;
                    case Role.Gunship:
                        b.Rib(P(.213f, .161f, .127f), P(.894f, .142f, .892f), P(.566f, .043f, 1.326f),
                            .173f, .102f, f, f.Edge);
                        b.Rib(P(.357f, .139f, -.431f), P(1.197f, .153f, -.36f), P(1.449f, .088f, -1.264f),
                            .278f, .103f, f, f.Stripe);
                        break;
                    case Role.Transport:
                        bool heavy = tier == 2;
                        b.Rib(P(.206f, .037f, .751f), P(.618f, .337f, .205f), P(.322f, .197f, -1.116f),
                            .156f, .148f, f, f.Edge);
                        for (int i = 0; i < (heavy ? 5 : 3); i++)
                        {
                            float z = .524f - i * (heavy ? .293f : .48f);
                            b.Rib(P(.426f, .041f, z), P(.34f, .352f, z - .147f),
                                P(.016f, .309f, z - .243f), .158f, .101f, f, i == 1 ? f.Stripe : f.Edge, blunt: .462f);
                        }
                        if (heavy)
                            b.Rib(P(.381f, .024f, .047f), P(1.78f, .146f, .187f), P(1.44f, .025f, -.766f),
                                .133f, .08f, f, f.Edge);
                        else
                            b.Rib(P(.404f, .081f, -.447f), P(.866f, .136f, -.344f), P(.724f, .05f, -1.2f),
                                .221f, .092f, f, f.Stripe);
                        break;
                }
            }
        }

        private static void XebyllSea(Design design, Role role, int tier, Finish f)
        {
            Forge b = design.Hull;
            float length = design.Length;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 P(float x, float y, float z) => V(s * x, y, z * length);
                Vector3 side = Vector3.right * s;
                switch (role)
                {
                    case Role.Submarine when tier == 1:
                        // Gutter Eel has a continuous rippling dorsal keel.
                        b.Rib(P(.082f, .096f, .668f), P(.168f, .162f, .236f), P(.469f, .047f, -.178f),
                            .139f, .068f, f, f.Stripe);
                        b.Rib(P(.083f, .074f, -.244f), P(.139f, .464f, -.455f), P(.045f, .205f, -.816f),
                            .092f, .056f, f, f.Edge, side);
                        break;
                    case Role.Submarine:
                        b.Rib(P(.123f, .082f, .603f), P(.492f, .207f, .465f), P(.597f, -.098f, -.183f),
                            .234f, .092f, f, f.Edge);
                        b.Rib(P(.193f, .031f, -.119f), P(.495f, .133f, -.513f), P(.348f, .188f, -.686f),
                            .118f, .071f, f, f.Stripe);
                        break;
                    case Role.MissileSub:
                        b.Rib(P(.208f, .126f, .701f), P(.358f, .296f, .017f), P(.315f, .075f, -.729f),
                            .144f, .126f, f, f.Stripe);
                        b.Rib(P(.157f, .064f, -.524f), P(.494f, .204f, -.695f),
                            P(.412f, .063f, -.981f), .11f, .082f, f, f.Edge);
                        for (int i = 0; i < 5; i++)
                            b.Rib(P(.238f, .17f, .519f - .197f * i), P(.568f, .135f, .468f - .186f * i),
                                P(.443f, -.16f, .307f - .208f * i), .168f, .089f, f, f.Edge, side);
                        break;
                    case Role.Frigate:
                        b.Rib(P(.144f, .083f, .698f), P(.534f, .263f, .437f), P(.486f, .056f, -.306f),
                            .147f, .116f, f, f.Edge);
                        b.Rib(P(.155f, .058f, -.355f), P(.266f, .258f, -.674f), P(.113f, .298f, -1.117f),
                            .113f, .083f, f, f.Stripe);
                        break;
                    case Role.Destroyer:
                        b.Rib(P(.21f, .077f, .264f), P(.556f, .139f, .76f), P(.186f, .252f, 1.168f),
                            .167f, .11f, f, f.Stripe);
                        b.Rib(P(.21f, .072f, .044f), P(.402f, .48f, -.122f), P(.547f, .18f, -.671f),
                            .165f, .147f, f, f.Edge);
                        break;
                    case Role.Cruiser:
                        b.Rib(P(.221f, .113f, .495f), P(.556f, .31f, .074f), P(.404f, .03f, -.616f),
                            .183f, .122f, f, f.Stripe);
                        for (int i = 0; i < 3; i++)
                            b.Rib(P(.239f, .142f, .189f - .176f * i), P(.508f, .311f, .104f - .194f * i),
                                P(.595f, .369f + .131f * i, -.067f - .191f * i), .192f, .097f, f, f.Edge, side);
                        break;
                    case Role.Battleship:
                        b.Rib(P(.28f, .12f, .634f), P(.576f, .224f, -.035f), P(.378f, .109f, -.866f),
                            .215f, .167f, f, f.Plate, blunt: .31f);
                        for (int i = 0; i < 6; i++)
                            b.Rib(P(.334f, .164f, .537f - .187f * i), P(.67f, .391f, .484f - .195f * i),
                                P(.644f, .064f, .25f - .195f * i), .231f, .114f, f, i == 1 ? f.Stripe : f.Edge, side);
                        b.Rib(P(.209f, .159f, -.037f), P(.353f, .841f, -.224f), P(.31f, .588f, -.562f),
                            .209f, .11f, f, f.Stripe, side);
                        break;
                    case Role.Battlecruiser:
                        b.Rib(P(.193f, .071f, .62f), P(.341f, .183f, .059f), P(.512f, .027f, -.756f),
                            .124f, .091f, f, f.Edge);
                        b.Rib(P(.338f, .073f, -.208f), P(.927f, .213f, -.432f), P(.409f, .074f, -1.089f),
                            .134f, .128f, f, f.Stripe);
                        b.Rib(P(.214f, .157f, -.11f), P(.302f, .53f, -.232f), P(.388f, .67f, -.588f),
                            .174f, .081f, f, f.Edge, side);
                        break;
                    case Role.Sonar:
                        b.Rib(P(.158f, .062f, .697f), P(.756f, .246f, .48f), P(.682f, .182f, -.39f),
                            .179f, .101f, f, f.Edge);
                        b.Rib(P(.384f, .074f, -.02f), P(.804f, .074f, -.577f), P(.139f, .21f, -1.132f),
                            .17f, .107f, f, f.Stripe);
                        break;
                    case Role.Carrier:
                        // Flared buoyancy lobes support the deck without crossing the runway.
                        b.Rib(P(.424f, .114f, -.772f), P(.97f, .211f, .224f), P(.261f, .136f, .902f),
                            .192f, .206f, f, f.Stripe, blunt: .273f);
                        for (int i = 0; i < 4; i++)
                            b.Rib(P(.476f, .255f, .404f - .219f * i), P(.881f, .26f, .339f - .227f * i),
                                P(.768f, -.019f, .138f - .249f * i), .231f, .132f, f, f.Edge, side);
                        b.Rib(P(.343f, .1f, -.491f), P(.75f, .218f, -.812f), P(.492f, .377f, -1.126f),
                            .196f, .114f, f, f.Edge);
                        break;
                }
            }
        }
    }
}
