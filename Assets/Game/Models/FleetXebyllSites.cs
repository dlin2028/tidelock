using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // Ribbed vaults surround moving machinery. Each ring has an independent
        // footprint, inclination and twist, from low root fans to cooling flutes.
        private static void XebyllWhorl(Forge b, Finish f, int count, float radius, float bulge,
            float throat, float height, float twist, float width, float depth, float phase = 0)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = 2 * Mathf.PI * (i + phase) / count;
                Vector3 ray = V(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                Vector3 tangent = V(ray.z, 0, -ray.x);
                Vector3 root = ray * radius + Vector3.up * .084f;
                Vector3 bend = ray * bulge + Vector3.up * (.61f * height);
                Vector3 end = ray * throat + tangent * twist + Vector3.up * height;
                b.Rib(root, bend, end, width * .702f, depth * .68f, f, i % 3 == 1 ? f.Stripe : f.Edge, ray, .141f);
                // The larger shells grow a separate, finer rib along one
                // side. Vary the spacing with the curvature of each vault.
                if (width > .24f && height > .72f)
                    b.Rib(root + tangent * (.24f * width), bend + tangent * (1.25f * width) + ray * (.45f * depth),
                        end, width * .093f, depth * .132f, f, f.Edge, ray, .124f);
            }
        }

        private static void XebyllSite(Forge b, Spec d, int tier, Finish f)
        {
            switch (d.Role)
            {
                case Role.Factory:
                    XebyllHatch(b, d, tier, f);
                    return;
                case Role.Extractor:
                    // Ore Maw grows a set of interleaved teeth around the rotary head.
                    if (tier == 1) XebyllWhorl(b, f, 4, .92f, 1.126f, .398f, .982f, .055f, .354f, .19f, .5f);
                    else if (tier == 2) XebyllWhorl(b, f, 6, .746f, 1.252f, .52f, 1.249f, .45f, .286f, .196f);
                    else
                    {
                        XebyllWhorl(b, f, 5, .891f, 1.079f, .849f, 1.625f, -.384f, .294f, .22f);
                        XebyllWhorl(b, f, 5, .881f, 1.169f, .452f, 1.438f, .092f, .19f, .117f, .5f);
                    }
                    return;
                case Role.Generator:
                    if (tier == 1) XebyllWhorl(b, f, 6, .703f, 1.141f, .485f, .832f, -.347f, .329f, .228f);
                    else if (tier == 2) XebyllWhorl(b, f, 5, .741f, 1.127f, .854f, 1.339f, .162f, .408f, .184f);
                    else
                    {
                        XebyllWhorl(b, f, 4, .902f, 1.35f, .446f, 1.657f, .336f, .405f, .23f, .5f);
                        XebyllWhorl(b, f, 4, .886f, .893f, .61f, 1.337f, -.424f, .242f, .142f);
                    }
                    return;
                case Role.Reactor:
                    // The Living Hearth's three tall flutes bracket the turning core.
                    XebyllWhorl(b, f, 3, .697f, 1.468f, .682f, 2.38f, .267f, .456f, .249f);
                    XebyllWhorl(b, f, 6, .908f, 1.001f, .512f, 1.561f, -.432f, .287f, .14f, .5f);
                    XebyllWhorl(b, f, 6, .841f, 1.292f, .917f, .732f, .281f, .246f, .193f, .5f);
                    return;
                case Role.EnergyStorage when d.Layer == Layer.Sub:
                    XebyllWhorl(b, f, 8, .779f, 1.224f, .773f, .69f, .46f, .281f, .196f);
                    return;
                case Role.EnergyStorage:
                    XebyllWhorl(b, f, 3, .893f, 1.296f, .381f, 1.137f, .064f, .391f, .221f, .5f);
                    XebyllWhorl(b, f, 3, .827f, .937f, .328f, .762f, .486f, .267f, .163f);
                    return;
                case Role.MassStorage:
                    // Broad paired saddles enclose the four square storage bins.
                    for (int s = -1; s <= 1; s += 2)
                    {
                        b.Rib(V(.526f * s, .216f, -.664f), V(1.264f * s, 1.094f, -.124f), V(.618f * s, .205f, .836f),
                            .284f, .179f, f, f.Stripe, blunt: .293f);
                        b.Rib(V(.372f * s, .244f, -.284f), V(.626f * s, .604f, -1.043f), V(.416f * s, 1.006f, -.973f),
                            .251f, .142f, f, f.Edge, Vector3.back, .274f);
                        b.Rib(V(.289f * s, .571f, .237f), V(.427f * s, .687f, .807f), V(.217f * s, .156f, 1.097f),
                            .241f, .15f, f, f.Edge, Vector3.forward);
                    }
                    return;
                case Role.Radar:
                    if (tier == 1) XebyllWhorl(b, f, 3, .939f, .94f, .147f, 1.47f, -.126f, .18f, .166f);
                    else
                    {
                        XebyllWhorl(b, f, 4, .891f, 1.172f, .237f, 1.815f, .136f, .194f, .156f, .5f);
                        XebyllWhorl(b, f, 4, .853f, .637f, .877f, .949f, -.563f, .233f, .113f);
                    }
                    return;
                case Role.Omni:
                    XebyllWhorl(b, f, 3, .811f, 1.329f, .465f, 1.388f, .202f, .367f, .197f, .5f);
                    XebyllWhorl(b, f, 3, .957f, .978f, 1.023f, 1.876f, .227f, .204f, .146f);
                    return;
                case Role.Stealth:
                    XebyllWhorl(b, f, 7, .841f, 1.187f, .643f, 1.434f, -.618f, .31f, .137f);
                    return;
                case Role.Shield:
                    if (tier == 2) XebyllWhorl(b, f, 5, .941f, 1.218f, .507f, 1.039f, .161f, .417f, .206f);
                    else
                    {
                        XebyllWhorl(b, f, 6, .837f, 1.35f, .761f, 1.73f, .248f, .33f, .161f);
                        XebyllWhorl(b, f, 6, .929f, .967f, .688f, 1.129f, -.455f, .234f, .112f, .5f);
                    }
                    return;
                case Role.Turret:
                    if (tier == 1) XebyllWhorl(b, f, 4, .604f, 1.088f, 1.031f, .165f, .176f, .31f, .172f, .5f);
                    else XebyllWhorl(b, f, 7, .893f, 1.303f, .716f, .486f, -.307f, .29f, .145f);
                    return;
                case Role.AA:
                    if (tier == 1) XebyllWhorl(b, f, 3, .58f, 1.17f, .877f, .46f, -.514f, .414f, .194f);
                    else if (tier == 2) XebyllWhorl(b, f, 5, .89f, 1.381f, .727f, .577f, .37f, .31f, .17f);
                    else
                    {
                        XebyllWhorl(b, f, 4, .762f, .973f, 1.186f, .716f, .215f, .284f, .197f, .5f);
                        for (int s = -1; s <= 1; s += 2)
                            b.Rib(V(.732f * s, .148f, -.163f), V(1.314f * s, .771f, -.568f),
                                V(.847f * s, 1.317f, -.947f), .225f, .156f, f, f.Edge, Vector3.right * s);
                    }
                    return;
                case Role.Interceptor:
                    XebyllWhorl(b, f, 6, .832f, 1.193f, .684f, .556f, -.289f, .384f, .179f);
                    return;
                case Role.Missile:
                    XebyllWhorl(b, f, 4, .883f, 1.436f, .914f, .936f, -.391f, .336f, .199f, .5f);
                    return;
                case Role.Silo:
                    XebyllWhorl(b, f, 6, .759f, 1.35f, .85f, 1.19f, .209f, .327f, .217f);
                    return;
            }

            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 P(float x, float y, float z) => V(x * s, y, z);
                Vector3 side = Vector3.right * s;
                switch (d.Role)
                {
                    case Role.Wall:
                        for (int i = 0; i < 3; i++)
                            b.Rib(P(.196f + .281f * i, .084f, .176f), P(.172f + .36f * i, .657f, 1.196f - .249f * i),
                                P(.225f + .37f * i, 1.196f - .114f * i, -.177f), .163f, .106f, f,
                                i == 1 ? f.Stripe : f.Edge, Vector3.forward);
                        b.Rib(P(.72f, .066f, -.346f), P(.761f, .716f, -.499f),
                            P(.246f, .893f, -.062f), .252f, .141f, f, f.Edge, Vector3.back);
                        break;
                    case Role.Hydro:
                        b.Rib(P(.416f, .213f, .658f), P(1.293f, .414f, .471f),
                            P(.48f, 1.102f + s * .134f, -.61f), .258f, .244f, f, f.Edge, side);
                        b.Rib(P(.091f, .231f, .821f), P(.128f, .872f, .594f), P(.172f, .976f, -.38f),
                            .129f, .126f, f, f.Stripe);
                        break;
                    case Role.Fabricator:
                        for (int i = 0; i < tier; i++)
                        {
                            float z = .472f - i * .354f;
                            b.Rib(P(.719f, .174f, z), P(1.321f, .861f, z - .087f),
                                P(tier == 3 ? .712f : .386f, .919f + .214f * i, z - .421f),
                                .214f, .129f, f, i == 1 ? f.Stripe : f.Edge, side);
                        }
                        if (tier == 3)
                            b.Rib(P(.443f, .467f, -.461f), P(.471f, 1.851f, -.48f),
                                P(.094f, 1.528f, -.647f), .234f, .191f, f, f.Edge, Vector3.forward);
                        else
                            b.Rib(P(.412f, .472f, -.374f), P(.882f, .971f, -.971f),
                                P(.351f, .792f, -1.184f), .234f, .149f, f, f.Edge);
                        break;
                    case Role.Jammer:
                        for (int i = 0; i < 4; i++)
                            b.Rib(P(.566f, .105f, .564f - .316f * i), P(1.257f, .541f, .49f - .335f * i),
                                P(.795f, .968f + .239f * i, .172f - .342f * i), .223f, .166f, f, i == 1 ? f.Stripe : f.Edge, side);
                        break;
                    case Role.Sonar:
                        b.Rib(P(.646f, .045f, -.801f), P(1.186f, .346f, .032f),
                            P(.46f, .227f, 1.009f), .32f, .222f, f, f.Stripe);
                        for (int i = 0; i <= tier; i++)
                            b.Rib(P(.744f, .174f, .516f - .364f * i), P(1.191f, .427f, .314f - .389f * i),
                                P(tier == 2 ? .91f : .58f, .494f + .173f * i, .074f - .411f * i),
                                .265f, .151f, f, f.Edge, side);
                        if (tier == 2)
                            b.Rib(P(.681f, .103f, -.312f), P(1.423f, .195f, -.779f),
                                P(.414f, .217f, -1.243f), .226f, .16f, f, f.Stripe);
                        break;
                    case Role.Station:
                        b.Rib(P(.416f, .118f, .628f), P(1.367f, .374f, .018f),
                            P(.396f, tier == 3 ? 1.18f : .871f, -.659f), .306f, .249f, f, f.Edge, side);
                        for (int i = 0; i < tier; i++)
                            b.Rib(P(.267f, .582f, .181f - i * .173f), P(1.086f, .666f, .648f - i * .264f),
                                P(1.053f, .098f, .778f - i * .306f), .172f, .131f, f, i == 0 ? f.Stripe : f.Edge, side);
                        break;
                    case Role.Staging:
                        b.Rib(P(.821f, .135f, .799f), P(1.146f, .771f, .265f),
                            P(.75f, .41f, -.868f), .191f, .16f, f, f.Edge, side);
                        if (tier == 2)
                            b.Rib(P(.829f, .151f, -.611f), P(1.24f, .944f, -.669f),
                                P(.729f, 1.346f, -.991f), .293f, .188f, f, f.Stripe, side);
                        else
                            b.Rib(P(.779f, .216f, -.376f), P(.788f, .889f, -.962f),
                                P(.336f, .367f, -1.078f), .218f, .113f, f, f.Stripe, Vector3.back);
                        break;
                    case Role.AntiNuke:
                        for (int i = 0; i < 4; i++)
                            b.Rib(P(.693f, .147f, .677f - .412f * i), P(1.27f, .864f, .476f - .389f * i),
                                P(1.003f, .687f + .168f * i, .229f - .391f * i), .301f, .176f, f, i == 2 ? f.Stripe : f.Edge, side);
                        break;
                    case Role.Torpedo:
                        b.Rib(P(.659f, .059f, -.644f), P(1.262f, .52f, .044f),
                            P(1.003f, .011f, .964f), .224f, .194f, f, f.Edge);
                        if (tier == 2)
                            b.Rib(P(.494f, .188f, -.057f), P(.879f, .648f, -.594f),
                                P(.926f, .867f, -1.193f), .189f, .16f, f, f.Stripe, side);
                        break;
                    case Role.Artillery:
                        b.Rib(P(.584f, .284f, .626f), P(1.209f, .69f, .36f),
                            P(.911f, .219f, -.816f), .253f, .211f, f, f.Stripe);
                        b.Rib(P(.678f, .127f, .062f), P(1.488f, .238f, .656f),
                            P(.877f, .093f, 1.287f), .312f, .167f, f, f.Edge, blunt: .367f);
                        b.Rib(P(.667f, .231f, -.441f), P(1.328f, .428f, -.722f),
                            P(1.123f, .101f, -1.063f), .292f, .174f, f, f.Edge);
                        break;
                }
            }
        }

        private static void XebyllHatch(Forge b, Spec d, int tier, Finish f)
        {
            float roof = d.FactoryRoof;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 P(float x, float y, float z) => V(s * x, y, z);
                Vector3 side = Vector3.right * s;
                // Keep the spine behind the assembly bay. The hatches have a
                // common rear wall but distinct silhouettes along the launch lane.
                switch (d.Factory)
                {
                    case Branch.Land:
                        b.Rib(P(.714f, .136f, .907f), P(1.238f, .75f, .292f),
                            P(.652f, roof + .164f, -.579f), .178f, .13f, f, f.Edge, side, .242f);
                        if (tier == 1)
                            b.Rib(P(.711f, .218f, .142f), P(1.494f, .72f, .825f),
                                P(.791f, .295f, 1.328f), .239f, .183f, f, f.Stripe);
                        else if (d.Support)
                            b.Rib(P(.717f, .209f, .539f), P(1.385f, .483f, .321f),
                                P(1.176f, roof + .317f, -.237f), .283f, .147f, f, f.Edge, side);
                        for (int i = 0; i <= tier; i++)
                            b.Rib(P(.856f, .211f, .794f - .27f * i), P(1.167f, .51f, .63f - .271f * i),
                                P(.811f, .52f + .144f * i, .389f - .262f * i), .124f, .076f, f, i == 1 ? f.Stripe : f.Edge, side);
                        break;
                    case Branch.Air:
                        b.Rib(P(.787f, .244f, .143f), P(1.444f, roof + .391f, -.147f),
                            P(.869f, roof + .361f, -.996f), .176f, .112f, f, f.Stripe, side);
                        if (tier == 1)
                            b.Rib(P(.84f, .208f, .226f), P(1.142f, .255f, .948f),
                                P(.633f, .211f, 1.194f), .185f, .147f, f, f.Edge);
                        else
                            b.Rib(P(.84f, .132f, .814f), P(1.473f, .297f, .357f),
                                P(.883f, .295f, -.17f), .17f, .14f, f, f.Edge);
                        for (int i = 0; i < tier; i++)
                            b.Rib(P(.778f, .228f, -.13f - .218f * i), P(1.069f, .76f, -.29f - .231f * i),
                                P(1.276f, roof + .09f + .133f * i, -.502f - .257f * i), .161f, .108f, f, f.Edge, side);
                        break;
                    case Branch.Naval:
                        b.Rib(P(.661f, .102f, -.811f), P(1.339f, .428f, .09f),
                            P(.753f, .168f, 1.363f), .181f, .143f, f, f.Edge);
                        for (int i = 0; i < tier; i++)
                            b.Rib(P(.807f, .121f, .953f - .264f * i), P(1.347f, .301f, .649f - .312f * i),
                                P(1.051f, .359f + .174f * i, .433f - .347f * i), .145f, .082f, f, i == 0 ? f.Stripe : f.Edge, side);
                        break;
                }
                if (d.HQ)
                {
                    float spread = d.Factory == Branch.Air ? 1.33f : tier == 2 ? .713f : 1.074f;
                    float aft = d.Factory == Branch.Naval ? -1.372f : -.973f;
                    b.Rib(P(.76f, .314f, -.587f), P(1.228f, roof + .542f, -.526f),
                        P(spread, roof + (tier == 2 ? .812f : 1.018f), aft),
                        .179f, .128f, f, f.Edge, side);
                    if (tier == 3)
                        b.Rib(P(.509f, roof, -.758f), P(.636f, roof + .873f, -1.298f),
                            P(.294f, roof + .793f, -1.117f), .193f, .143f, f, f.Stripe, Vector3.back);
                }
                else if (d.Support)
                {
                    b.Rib(P(.283f, roof - .065f, -.786f), P(.66f, roof + .507f, -1.219f),
                        P(1.115f, roof + .058f, -.582f), .265f, .188f, f, f.Edge);
                    if (tier == 3)
                    {
                        b.Rib(P(.381f, roof - .018f, -.596f), P(.651f, roof + .799f, -.677f),
                            P(.125f, roof + .548f, -.883f), .265f, .151f, f, f.Stripe, Vector3.forward);
                        b.Rib(P(.533f, roof - .065f, -.786f), P(.47f, roof + .439f, -1.474f),
                            P(.317f, roof + .388f, -1.231f), .217f, .188f, f, f.Edge, Vector3.back);
                    }
                }
                else
                    b.Rib(P(.083f, roof - .007f, -.386f), P(.712f, roof + .412f, -.511f),
                        P(.924f, .44f, -.852f), .226f, .176f, f, f.Edge);
            }
        }
    }
}
