using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private static void GeuBase(Forge b, Spec d, int tier, Finish f)
        {
            switch (d.Role)
            {
                case Role.Factory:
                    GeuWorks(b, d, tier, f);
                    break;
                case Role.Extractor:
                case Role.Fabricator:
                case Role.Hydro:
                case Role.Generator:
                case Role.MassStorage:
                case Role.EnergyStorage:
                    GeuIndustry(b, d, tier, f);
                    break;
                case Role.Radar:
                case Role.Jammer:
                case Role.Omni:
                case Role.Sonar:
                case Role.Stealth:
                case Role.Shield:
                    GeuArray(b, d, tier, f);
                    break;
                case Role.Staging:
                    GeuCab(b, f, -.757f, -.664f, .185f, .168f, .181f, tier == 1 ? .284f : .47f, ServiceHeight(d));
                    if (tier == 1)
                        GeuCase(b, f, -.814f, -.115f, .136f, .139f, .252f, .19f);
                    else
                        GeuCase(b, f, .815f, -.076f, .131f, .13f, .368f, .273f);
                    break;
                case Role.Station:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        GeuCase(b, f, s * .736f, .032f, .111f, .181f, .454f, .336f);
                        if (tier == 2) continue;
                        b.Hull(Chamfer, s * .646f, -.622f, .109f, .131f, .118f, 1.17f, Joint, f.Plate);
                        GeuCab(b, f, s * .646f, -.617f, 1.154f, .163f, .137f, .155f, ServiceHeight(d));
                    }
                    if (tier == 2)
                    {
                        GeuCab(b, f, 0, -.586f, .113f, .214f, .152f, .643f, ServiceHeight(d));
                        for (int s = -1; s <= 1; s += 2)
                        {
                            b.Hull(Chamfer, s * .755f, -.63f, .077f, .091f, .046f, 1.115f, Joint, f.Edge);
                            b.Box(s * .755f, -.541f, .026f, .008f, .688f, 1.072f, f.Stripe);
                        }
                        ServiceTruss(b, V(-.838f, 1.089f, -.632f), V(.838f, 1.089f, -.632f), .158f, 11, f);
                        b.Box(-.243f, -.63f, .072f, .057f, 1.065f, 1.251f, Warning);
                    }
                    break;
                default:
                    GeuFort(b, d, tier, f);
                    break;
            }
        }

        private static void GeuWorks(Forge b, Spec d, int tier, Finish f)
        {
            float roof = d.FactoryRoof;
            float glazing = ServiceHeight(d);
            for (int s = -1; s <= 1; s += 2)
            {
                switch (d.Factory)
                {
                    case Branch.Land:
                        float high = roof + (d.HQ ? .116f : .03f);
                        b.Shell(.829f * s, Joint, f.Plate, .264f, (.077f, .024f, .158f, .795f),
                            (.237f, .024f, .158f, .767f), (high, -.136f, .119f, .488f));
                        b.Box(.829f * s, .247f, .094f, .021f, high - .005f, high + .006f, f.Stripe);
                        for (int i = 0; i <= 11; i++)
                        {
                            float bayZ = -.517f + i * .071f;
                            b.Tube(V(.985f * s, .222f, bayZ), V(.947f * s, high, bayZ), .006f, .006f, Steel, 4);
                        }
                        if (tier == 1)
                        {
                            GeuCase(b, f, .822f * s, .72f, .163f, .139f, .154f, .209f);
                            if (s == -1) GeuCab(b, f, -.761f, .064f, high - .03f, .144f, .153f, .202f, glazing);
                        }
                        if (tier == 3)
                        {
                            b.Box(.749f * s, .31f, .121f, .324f, .93f, 1.07f, f.Plate);
                            b.Panel(.749f * s, .333f, .094f, .203f, 1.073f, f);
                            if (d.Support)
                            {
                                b.Box(s * .958f, .031f, .095f, .822f, .895f, 1.086f, f.Plate);
                                b.Box(s * .958f, .031f, .057f, .684f, 1.08f, 1.099f, Dark);
                                b.Box(s * .958f, .741f, .083f, .091f, 1.084f, 1.112f, Warning);
                                b.Hull(Chamfer, s * .958f, .725f, .118f, .106f, .471f, .936f, Steel, f.Plate);
                                b.Hull(Chamfer, s * .938f, -.661f, .119f, .121f, .085f, .936f, Joint, f.Edge);
                            }
                        }
                        break;
                    case Branch.Air:
                        float deck = roof - .045f, canopy = deck + 3 * glazing;
                        b.Box(s * .887f, -.575f, .084f, .245f, deck - .013f, deck, Steel);
                        GeuCatwalk(b, s * .963f, -.81f, -.34f, deck, glazing);
                        b.Box(s * .932f, -.575f, .045f, .249f, canopy, canopy + .009f, f.Plate);
                        b.Box(s * .976f, -.575f, .004f, .249f, canopy - .009f, canopy + .01f, f.Edge);
                        for (int bay = -1; bay <= 1; bay++)
                        {
                            float station = -.575f + .223f * bay;
                            b.Tube(V(s * .82f, deck - .086f, station), V(s * .952f, deck - .009f, station),
                                .009f, .009f, Joint, 4);
                            b.Box(s * .899f, station, .005f, .006f, deck, canopy, Steel);
                            b.Box(s * .931f, station, .04f, .006f, canopy - .008f, canopy + .002f, Steel);
                        }
                        if (tier == 1)
                        {
                            b.Post(s * .871f, .831f, .169f, .349f, .011f, Steel);
                            b.Post(s * .871f, .831f, .347f, .368f, .014f, Hot);
                        }
                        if (tier == 2 && d.Support)
                        {
                            b.Hull(Chamfer, s * 1.034f, .061f, .144f, .383f, .044f, .457f, Joint, f.Plate);
                            b.Hull(Chamfer, s * 1.074f, .114f, .148f, .424f, .391f, .519f, f.Plate, f.Stripe);
                            b.Panel(s * 1.074f, .114f, .111f, .288f, .524f, f);
                        }
                        if (tier == 3)
                        {
                            b.Tube(V(s * .81f, .218f, .811f), V(s * .936f, .775f, .533f), .071f, .08f, Steel);
                            b.Hull(Chamfer, s * .93f, .552f, .11f, .221f, .719f, .858f, f.Plate, f.Edge);
                            if (d.HQ)
                            {
                                b.Panel(s * .93f, .518f, .076f, .119f, .864f, f);
                                b.Box(s * .93f, .692f, .079f, .017f, .857f, .862f, f.Stripe);
                            }
                        }
                        break;
                    case Branch.Naval:
                        float peak = roof + (tier == 1 ? .35f : tier == 2 ? .592f : .85f);
                        float x = s * .97f;
                        b.Hull(Chamfer, x, -.478f, .129f, .286f, -.068f, .432f, Joint, f.Plate);
                        if (d.Support && s < 0)
                        {
                            b.Box(x, -.463f, .121f, .19f, .419f, .518f, f.Stripe);
                            break;
                        }
                        b.Box(x, -.463f, .046f, .084f, .368f, peak, f.Plate);
                        b.Box(x, -.463f, .049f, .087f, peak * .81f, peak * .849f, Warning);
                        float z = tier == 1 ? -.077f : tier == 2 ? .246f : .587f;
                        ServiceTruss(b, V(x, peak, -.696f), V(x, peak, z), .107f, 5 + tier, f);
                        b.Box(x, -.587f, .071f, .126f, peak - .079f, peak + .037f, f.Stripe);
                        b.Post(x, z, peak - .221f, peak, .005f, Steel);
                        b.Box(x, z, .029f, .026f, peak - .242f, peak - .211f, Warning);
                        break;
                }

                if (d.HQ)
                {
                    float zCab = d.Factory == Branch.Naval ? -.222f : -.171f;
                    float baseY = roof + .056f;
                    float offset = tier == 3 ? .576f : .472f;
                    b.Hull(Chamfer, s * offset, zCab, .132f, .133f, roof - .194f, baseY + .073f, Joint, f.Edge);
                    GeuCab(b, f, s * offset, zCab, baseY, .164f, .138f, tier == 3 ? .257f : .178f, glazing);
                    if (d.Factory == Branch.Air) continue;
                    if (tier == 3)
                    {
                        float north = d.Factory == Branch.Naval ? -.107f : .036f;
                        float east = s * .764f;
                        b.Shell(east, Joint, f.Plate, .31f,
                            (.337f, north, .121f, .117f), (roof + .417f, north, .091f, .106f),
                            (roof + .76f, north, .064f, .083f));
                        GeuCab(b, f, east, north, roof + .736f, .154f, .121f, .142f, glazing);
                        b.Box(east, north, .101f, .016f, roof + .879f, roof + .885f, f.Stripe);
                        b.Post(east, north - .092f, roof + .875f, roof + 1.179f, .008f, Steel);
                        b.Post(east, north - .092f, roof + 1.177f, roof + 1.201f, .011f, Lamp);
                    }
                    else if (s == 1)
                    {
                        b.Hull(Chamfer, .639f, -.798f, .087f, .107f, roof, roof + .553f, f.Plate, f.Edge);
                        GeuCab(b, f, .639f, -.798f, roof + .547f, .189f, .128f, .139f, glazing);
                        b.Post(.639f, -.798f, roof + .68f, roof + .983f, .009f, Steel);
                    }
                }
                else if (d.Support)
                {
                    GeuCase(b, f, s * .174f, -.632f, roof + .051f, .168f, .265f, .135f);
                    if (tier == 2 && d.Factory == Branch.Land)
                    {
                        CoolingStack(b, s * .858f, -.698f, 1.386f, .126f, f);
                        b.Tube(V(s * .858f, 1.183f, -.698f), V(s * .858f, 1.24f, -.698f),
                            .098f, .099f, Warning, 8);
                    }
                    if (tier == 3)
                    {
                        GeuCase(b, f, s * .966f, .578f, .109f, .162f, .331f, .376f);
                        b.Box(s * .969f, .574f, .113f, .303f, .49f, .529f, Warning);
                    }
                }
            }
            if (d.Factory == Branch.Land && tier == 3)
            {
                b.Box(0, .548f, .816f, .073f, .991f, 1.087f, Joint);
                b.Box(0, .622f, .382f, .008f, 1.013f, 1.058f, f.Stripe);
            }
        }

        private static void GeuIndustry(Forge b, Spec d, int tier, Finish f)
        {
            Role role = d.Role;
            for (int s = -1; s <= 1; s += 2)
            {
                switch (role)
                {
                    case Role.Extractor:
                        GeuCase(b, f, s * .542f, .524f, .12f, .202f, .212f, .217f);
                        if (tier == 1) continue;
                        float height = tier == 2 ? 1.068f : 1.627f;
                        b.Hull(Chamfer, s * .516f, -.493f, .189f, .193f, .108f, .599f, Joint, f.Plate);
                        b.Box(s * .516f, -.492f, .091f, .094f, .498f, height, f.Plate);
                        b.Box(s * .516f, -.492f, .099f, .101f, height - .175f, height - .088f, Warning);
                        b.Tube(V(s * .72f, .206f, -.241f), V(s * .516f, height - .194f, -.493f), .067f, .052f, Steel);
                        if (tier == 3)
                            ServiceTruss(b, V(s * .516f, height, -.493f), V(0, height, -.493f), .145f, 4, f);
                        break;
                    case Role.Generator:
                        if (tier == 1)
                            GeuCase(b, f, s * .667f, -.413f, .103f, .169f, .25f, .413f);
                        else if (tier == 2)
                        {
                            CoolingStack(b, s * .495f, -.529f, 1.232f, .173f, f);
                            b.Tube(V(s * .244f, .68f, -.174f), V(s * .495f, .87f, -.529f), .107f, .122f, Steel);
                        }
                        else
                        {
                            float x = s * .744f;
                            b.Shell(x, f.Plate, f.Edge, 1, (.102f, -.263f, .241f, .247f),
                                (.351f, -.263f, .267f, .268f), (.92f, -.263f, .161f, .164f),
                                (1.42f, -.263f, .223f, .229f));
                            b.Hull(Circle12, x, -.263f, .24f, .24f, 1.386f, 1.459f, f.Stripe, Joint);
                            b.Hull(Circle12, x, -.263f, .172f, .172f, 1.449f, 1.466f, Steel, Dark);
                        }
                        break;
                    case Role.Fabricator:
                        GeuCase(b, f, s * .546f, .631f, .121f, .196f, .177f, .365f);
                        if (tier == 2) continue;
                        b.Hull(Chamfer, s * .815f, -.081f, .116f, .284f, .087f, 1.017f, Joint, f.Plate);
                        b.Panel(s * .815f, -.081f, .093f, .219f, 1.023f, f);
                        b.Tube(V(s * .521f, 1.117f, .024f), V(s * .82f, .877f, .033f), .057f, .062f, Steel);
                        break;
                    case Role.Hydro:
                        b.Loft(s * .522f, Joint, f.Plate, .82f, (.326f, .307f, .149f, .163f),
                            (.66f, .254f, .189f, .209f), (.911f, .189f, .183f, .169f));
                        b.Box(s * .522f, .913f, .131f, .012f, .098f, .29f, Dark);
                        for (int i = -1; i <= 1; i++)
                            b.Box(s * .522f + i * .065f, .926f, .012f, .013f, .084f, .302f, Steel);
                        break;
                    case Role.MassStorage:
                        GeuCase(b, f, s * .837f, 0, .139f, .11f, .617f, .513f);
                        b.Box(s * .837f, .564f, .056f, .051f, .62f, .866f, Joint);
                        break;
                    case Role.EnergyStorage when tier == 1:
                        CoolingStack(b, s * .667f, -.426f, 1.19f, .088f, f);
                        b.Tube(V(s * .667f, .915f, -.426f), V(s * .277f, .709f, -.215f), .049f, .071f, Steel);
                        break;
                    case Role.EnergyStorage:
                        b.Loft(s * .809f, Joint, f.Plate, .755f, (-.873f, .266f, .098f, .138f),
                            (-.603f, .248f, .166f, .203f), (.528f, .243f, .154f, .194f),
                            (.911f, .244f, .086f, .085f));
                        b.Panel(s * .809f, -.087f, .087f, .259f, .449f, f);
                        break;
                }
            }
            if (role == Role.Extractor && tier == 1)
                GeuCab(b, f, .505f, -.459f, .12f, .139f, .142f, .412f, ServiceHeight(d));
            if (role == Role.MassStorage)
            {
                b.Box(0, .564f, .892f, .057f, .806f, .898f, f.Plate);
                b.Box(0, .564f, .359f, .045f, .893f, .906f, Warning);
            }
        }

        private static void GeuArray(Forge b, Spec d, int tier, Finish f)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                switch (d.Role)
                {
                    case Role.Radar when tier == 1:
                        GeuCase(b, f, s * .612f, -.436f, .12f, .165f, .174f, .33f);
                        b.Tube(V(s * .612f, .446f, -.436f), V(0, 1.545f, 0), .032f, .016f, Steel);
                        break;
                    case Role.Radar:
                        b.Hull(Chamfer, s * .547f, .397f, .195f, .197f, .125f, .631f, Joint, f.Plate);
                        GeuCab(b, f, s * .547f, .397f, .62f, .189f, .174f, .265f, ServiceHeight(d));
                        b.Tube(V(s * .547f, .848f, .397f), V(s * .138f, 1.864f, .1f), .062f, .045f, f.Edge);
                        break;
                    case Role.Jammer:
                        b.Hull(Chamfer, s * .696f, -.238f, .164f, .271f, .127f, .826f, Joint, f.Plate);
                        b.Post(s * .696f, -.244f, .819f, 1.227f, .048f, Steel);
                        b.Tube(V(s * .696f, 1.186f, -.244f), V(s * .865f, 1.956f, -.448f), .033f, .014f, f.Edge);
                        break;
                    case Role.Omni:
                        b.Hull(Chamfer, s * .64f, -.412f, .241f, .244f, .121f, .619f, Joint, f.Plate);
                        b.Shell(s * .64f, f.Plate, f.Edge, 1, (.59f, -.412f, .178f, .178f),
                            (.747f, -.412f, .234f, .234f), (.884f, -.412f, .192f, .192f),
                            (.974f, -.412f, .076f, .076f));
                        break;
                    case Role.Stealth:
                        b.Shell(s * .719f, Joint, f.Plate, .32f, (.134f, .049f, .152f, .471f),
                            (.51f, .049f, .18f, .32f), (1.268f, -.197f, .113f, .245f));
                        b.Panel(s * .719f, -.197f, .082f, .195f, 1.272f, f);
                        break;
                    case Role.Shield:
                        float h = tier == 3 ? 1.179f : .691f;
                        b.Shell(s * .756f, f.Plate, f.Edge, .31f, (.134f, 0, .163f, .421f),
                            (h * .724f, 0, .169f, .396f), (h, 0, .126f, .29f));
                        b.Box(s * .756f, 0, .114f, .21f, h - .003f, h + .009f, f.Stripe);
                        if (tier == 3)
                            GeuCase(b, f, s * .561f, .614f, .152f, .182f, .195f, .485f);
                        break;
                    case Role.Sonar:
                        float span = tier == 1 ? .476f : .759f;
                        b.Hull(Chamfer, s * .868f, 0, .145f, span, .04f, .342f, Joint, f.Plate, .165f);
                        b.Panel(s * .868f, 0, .103f, span * .75f, .346f, f);
                        if (tier == 2)
                            GeuCab(b, f, s * .694f, -.542f, .216f, .162f, .191f, .337f, ServiceHeight(d));
                        break;
                }
            }
        }

        private static void GeuFort(Forge b, Spec d, int tier, Finish f)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                switch (d.Role)
                {
                    case Role.Wall:
                        b.Hull(Chamfer, s * .746f, 0, .207f, .391f, .171f, 1.071f, f.Plate, f.Edge, .138f);
                        b.Box(s * .746f, 0, .136f, .217f, 1.065f, 1.088f, f.Stripe);
                        break;
                    case Role.Turret when tier == 1:
                        GeuCase(b, f, s * .827f, -.284f, .086f, .24f, .452f, .425f);
                        break;
                    case Role.Turret:
                        b.Hull(Chamfer, s * .843f, 0, .164f, .693f, .111f, .601f, Joint, f.Plate, .204f);
                        b.Panel(s * .843f, 0, .117f, .397f, .604f, f);
                        break;
                    case Role.AA when tier == 1:
                        b.Hull(Chamfer, s * .696f, .447f, .182f, .256f, .119f, .454f, Joint, f.Plate, .189f, s * 37);
                        break;
                    case Role.AA when tier == 2:
                        GeuCase(b, f, s * .724f, -.59f, .145f, .246f, .331f, .524f);
                        break;
                    case Role.AA:
                        b.Shell(s * .793f, Joint, f.Plate, .272f, (.098f, 0, .214f, .627f),
                            (.43f, 0, .209f, .612f), (.911f, .079f, .163f, .329f));
                        b.Box(s * .793f, .279f, .139f, .067f, .908f, .92f, f.Stripe);
                        break;
                    case Role.Torpedo:
                        b.Hull(Chamfer, s * .694f, .648f, .224f, .299f, .078f, .315f, Joint, f.Plate);
                        b.Box(s * .694f, .678f, .157f, .069f, .31f, .326f, f.Stripe);
                        if (tier == 2)
                        {
                            GeuCab(b, f, s * .705f, -.627f, .146f, .173f, .193f, .559f, ServiceHeight(d));
                            b.Post(s * .712f, -.709f, .69f, 1.056f, .028f, Joint);
                            b.Post(s * .712f, -.709f, 1.039f, 1.093f, .036f, Lamp);
                        }
                        break;
                    case Role.Artillery:
                        b.Shell(s * .753f, f.Plate.Shade(.8f), f.Plate, .46f,
                            (.091f, -.033f, .226f, .5f), (.226f, -.036f, .211f, .464f),
                            (.458f, -.065f, .142f, .309f), (.517f, -.082f, .106f, .247f));
                        b.Shell(s * 1.017f, Footing, Steel, .48f,
                            (-.074f, 0, .141f, .319f), (.061f, 0, .141f, .315f),
                            (.123f, 0, .094f, .249f));
                        b.Tube(V(s * .899f, .408f, -.212f), V(s * .899f, .408f, .212f), .054f, .054f, Joint, 10);
                        for (int j = -1; j <= 1; j += 2)
                        {
                            Vector3 shoulder = V(s * .899f, .408f, j * .124f);
                            Vector3 foot = V(s * 1.053f, .142f, j * .174f);
                            Vector3 gland = Vector3.Lerp(shoulder, foot, .58f);
                            b.Tube(shoulder, gland, .052f, .044f, f.Plate, 10, Joint);
                            b.Tube(Vector3.Lerp(shoulder, foot, .55f), foot, .026f, .026f, Piston, 8);
                            b.Tube(foot - Vector3.forward * .059f, foot + Vector3.forward * .059f,
                                .043f, .043f, Joint, 10, Steel);
                        }
                        break;
                    case Role.Supergun:
                        // Leave the fan well open between the aft buttress and the accumulator bed.
                        b.Shell(s * .842f, Footing, Steel, .38f,
                            (.047f, -.039f, .267f, .867f), (.183f, -.039f, .25f, .842f),
                            (.422f, -.058f, .193f, .678f));
                        b.Loft(s * .862f, Joint, f.Plate, .38f,
                            (-.861f, .196f, .109f, .055f), (-.612f, .343f, .178f, .191f),
                            (-.344f, .358f, .166f, .176f), (-.211f, .322f, .121f, .106f));
                        b.Loft(s * .862f, Joint, f.Plate, .32f,
                            (.124f, .371f, .152f, .106f), (.19f, .385f, .169f, .169f),
                            (.593f, .367f, .172f, .187f), (.801f, .195f, .118f, .061f));
                        break;
                    case Role.Interceptor:
                        b.Tube(V(s * .691f, .211f, -.419f), V(0, .66f, -1.067f), .112f, .064f, f.Plate);
                        b.Hull(Chamfer, s * .691f, -.437f, .182f, .32f, .139f, .474f, Joint, f.Plate);
                        break;
                    case Role.Silo:
                        b.Hull(Chamfer, s * .803f, 0, .154f, .792f, .121f, .726f, Joint, f.Plate);
                        b.Panel(s * .803f, -.077f, .099f, .437f, .731f, f);
                        break;
                    case Role.AntiNuke:
                        GeuCase(b, f, s * .635f, .495f, .142f, .209f, .349f, .438f);
                        if (s < 0) GeuCab(b, f, -.653f, -.434f, .377f, .16f, .216f, .348f, ServiceHeight(d));
                        break;
                    case Role.Missile:
                        b.Hull(Chamfer, s * .718f, -.327f, .176f, .509f, .105f, .6f, f.Plate, f.Edge, .124f);
                        b.Panel(s * .718f, -.324f, .124f, .332f, .609f, f);
                        b.Hull(Chamfer, s * .941f, .126f, .162f, .687f, -.146f, .341f, Joint, f.Plate, .157f, s * 13);
                        b.Box(s * .956f, .126f, .104f, .46f, .336f, .354f, f.Stripe, s * 13);
                        break;
                }
            }
        }
    }
}
