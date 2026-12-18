using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private readonly partial struct Beetle
        {
            // Hexagonal equipment wells recur in the Brigade's industrial sites.
            // Dark recessed faces keep the individual cells readable from above.
            void Cell(float x, float z, float radius, float top)
            {
                float r = radius * .84f;
                b.Hull(Circle6, side * x, z, r, r, .032f, top, Joint, f.Edge, .068f);
                b.Hull(Circle6, side * x, z, r * .87f, r * .87f, top - .024f, top + .009f, f.Edge, f.Carbon, .067f);
                for (int j = -2; j <= 2; j++)
                {
                    float length = r * (.775f - .103f * Mathf.Abs(j));
                    b.Box(side * x, z + .237f * j * r, length, r * .037f, top + .006f, top + .017f, Steel);
                }
                b.Tube(V(side * x, top, z), V(side * x, top + .023f, z), .223f * r, .196f * r, Joint, 6, f.Stripe);
            }

            void Brace(Vector3 root, Vector3 knee, Vector3 foot, float width)
            {
                Leg(root, knee, foot, width * .69f);
                b.Hull(Wedge, side * foot.x, foot.z, width * .7f, width * .83f, -.12f, foot.y + .019f, Joint, f.Edge, .17f);
                Vector3 pin = Place(knee + Vector3.right * (.467f * width));
                Vector3 heel = Place(foot + Vector3.right * (.373f * width));
                Vector3 sleeve = Vector3.Lerp(heel, pin, .44f);
                b.Tube(heel, pin, width * .063f, width * .061f, Steel, 5);
                b.Tube(heel, sleeve, width * .132f, width * .117f, f.Plate, 6, f.Edge);
            }

            void Factory(Spec d, int tier)
            {
                float roof = d.FactoryRoof;
                if (d.Id == "1.cell")
                {
                    // Paired banks of exposed brood wells and folding relay booms.
                    for (int j = 0; j < 3; ++j)
                        Cell(.907f, .658f - .572f * j, .294f, roof + .048f + .094f * j);
                    Case(V(.676f, roof, -.604f), V(1.162f, roof + .512f, -1.085f), .221f, .147f);
                    Antenna(V(.805f, roof, -.761f), V(.684f, roof + .524f, -.992f),
                        V(.486f, roof + .826f, -.632f), .069f);
                    return;
                }
                // The launch lane and both gantry rails remain open. Folded
                // shells guard support annexes and HQs expose a raised array.
                switch (d.Factory)
                {
                    case Branch.Land:
                        Leg(V(.704f, roof, -.241f), V(.989f, roof + .179f, .403f), V(.749f, .191f, 1.035f), .105f);
                        Cell(.784f, .811f, .225f, .411f);
                        if (tier == 3)
                            Brace(V(.816f, .537f, -.311f), V(1.196f, .763f, -.028f), V(1.102f, .079f, .627f), .161f);
                        break;
                    case Branch.Air:
                        Case(V(.743f, roof, -.334f), V(tier == 1 ? 1.31f : 1.09f, roof + .358f, tier == 1 ? .414f : .869f), .159f, .083f);
                        Case(V(.814f, .248f, .136f), V(.968f, .384f, 1.126f), .093f, .066f, false);
                        if (tier == 3)
                        {
                            Case(V(.845f, .758f, .083f), V(1.34f, 1.379f, .37f), .182f, .103f);
                            Antenna(V(.883f, .87f, .095f), V(1.121f, 1.273f, .328f), V(1.172f, 1.817f, .203f), .064f);
                        }
                        break;
                    case Branch.Naval:
                        Float(.927f, .321f, tier == 1 ? .941f : .793f, .146f);
                        if (tier == 3)
                            Case(V(.901f, .214f, .186f), V(1.114f, .882f, 1.15f), .198f, .163f);
                        for (int i = 0; i < tier + 1; ++i)
                        {
                            float z = .667f - i * .337f;
                            Case(V(.693f, .216f, z), V(.989f, .573f + i * .105f, z + .233f), .126f, .093f);
                        }
                        break;
                }

                if (d.HQ)
                {
                    float h = tier == 3 ? 1.69f : 1.386f;
                    float span = d.Factory == Branch.Air ? 1.158f : d.Factory == Branch.Land ? .866f : .683f;
                    Leg(V(.771f, .497f, -.553f), V(span, h - .208f, -.347f), V(.603f, h, -1.114f), .108f);
                    b.Tube(Place(V(.673f, roof, -.733f)), Place(V(.603f, h, -1.114f)), .018f, .009f, f.Edge, 5);
                    if (tier == 3)
                        Case(V(.716f, .819f, -.617f), V(.512f, 1.816f, -.131f), .162f, .11f, false);
                }
                else if (d.Support)
                {
                    for (int j = 0; j < tier; j++)
                        Cell(.912f, -.717f + j * .321f, .186f, roof + .032f + j * .093f);
                    Vector3 root = V(.657f, roof, -.081f);
                    if (tier == 2)
                        Case(root, V(1.24f, roof + .227f, -1.086f), .243f, .158f);
                    else
                    {
                        Case(root, V(1.27f, roof + .571f, -.418f), .24f, .149f);
                        Case(V(.751f, roof, -.63f), V(.528f, 1.319f, -1.179f), .181f, .153f, false);
                    }
                }
                else
                    Case(V(.731f, .342f, .043f), V(.986f, .161f, -.971f), .232f, .146f);
            }

            public void Structure(Spec d, int tier)
            {
                switch (d.Role)
                {
                    case Role.Factory:
                        Factory(d, tier);
                        break;
                    case Role.Wall:
                        for (int j = -1; j <= 1; j += 2)
                            Brace(V(.271f, .511f, .207f * j), V(.719f, .898f, .284f * j), V(.874f, .107f, .493f * j), .152f);
                        break;
                    case Role.Staging:
                        if (tier == 1) Case(V(.785f, .111f, -.539f), V(.967f, .427f, .972f), .177f, .118f);
                        else Leg(V(.583f, .29f, -.457f), V(1.049f, .785f, -.073f), V(.879f, .114f, .977f), .169f);
                        break;
                    case Role.Station:
                        Case(V(.472f, .445f, -.138f), V(1.113f, 1.122f, -.783f), .263f, .169f);
                        if (tier == 3)
                            Brace(V(.531f, .268f, .147f), V(1.052f, .748f, .303f), V(.933f, .136f, 1.033f), .153f);
                        else Cell(.77f, .38f, .243f, .409f);
                        break;
                    case Role.Extractor:
                        // Multiple anchor legs brace the central rotating drill.
                        for (int j = 0; j < tier; ++j)
                        {
                            float z = (j - .5f * (tier - 1)) * .521f;
                            Brace(V(.436f, .364f, z * .61f), V(.759f, .658f + tier * .141f, z),
                                V(tier == 1 ? .941f : 1.076f, .138f, tier == 1 ? .531f : z * 1.71f), .167f);
                        }
                        if (tier == 3) Antenna(V(.641f, .722f, -.304f), V(.759f, 1.367f, -.434f), V(.645f, 1.722f, -.543f), .071f);
                        break;
                    case Role.Generator:
                        for (int j = 0; j < tier; j++)
                        {
                            float z = .368f - .43f * j;
                            Case(V(.574f, .157f, z), V(.732f + .178f * j, .753f + j * .365f, .912f - .984f * j), .158f, .098f);
                        }
                        Cell(.786f, .29f, .214f, .306f + .111f * tier);
                        break;
                    case Role.Fabricator:
                        Cell(.8f, -.303f, .256f, .793f);
                        Cell(.8f, .161f, .256f, .558f);
                        if (tier == 2) Case(V(.546f, .685f, -.259f), V(1.152f, .806f, .754f), .239f, .141f);
                        else
                        {
                            Cell(.8f, .591f, .246f, .393f);
                            Leg(V(.617f, .714f, -.324f), V(1.034f, 1.051f, -.679f), V(.747f, 1.525f, -.326f), .209f);
                        }
                        break;
                    case Role.Hydro:
                        Leg(V(.539f, .353f, -.446f), V(1.042f, .688f, -.187f), V(.732f, .165f, .859f), .189f);
                        Cell(.685f, -.691f, .241f, .469f);
                        break;
                    case Role.MassStorage:
                        for (int j = -1; j <= 1; j++)
                            Cell(.821f, .491f * j, .253f, .401f);
                        break;
                    case Role.EnergyStorage:
                        if (d.Layer == Layer.Sub)
                        {
                            Float(.88f, .012f, .957f, .192f);
                            Case(V(.589f, .293f, -.454f), V(.929f, .687f, .277f), .191f, .128f);
                        }
                        else
                        {
                            Cell(.687f, .423f, .255f, .554f);
                            Case(V(.768f, .147f, -.308f), V(.543f, 1.128f, -.797f), .344f, .153f);
                        }
                        break;
                    case Role.Radar:
                        Brace(V(.146f, 1.154f, -.038f), V(.836f, .919f, -.212f), V(.969f, .153f, .428f), .19f);
                        if (tier == 2) Antenna(V(.713f, .744f, -.193f), V(1.026f, 1.316f, -.696f), V(.851f, 1.864f, -.878f), .089f);
                        if (d.Id == "1.missile4")
                        {
                            Case(V(.592f, .579f, -.119f), V(1.189f, 1.89f, -.991f), .276f, .153f);
                            Case(V(.598f, .53f, .048f), V(1.021f, 1.32f, 1.083f), .216f, .14f, false);
                            Antenna(V(.812f, .928f, -.411f), V(.931f, 1.792f, -.784f), V(.611f, 2.343f, -.936f), .098f);
                            Cell(.449f, .754f, .27f, .462f);
                        }
                        break;
                    case Role.Jammer:
                        for (int j = -1; j <= 1; j++)
                            Case(V(.483f, .188f, .367f * j), V(1.164f, 1.218f - .176f * Mathf.Abs(j), .528f * j), .166f, .143f);
                        break;
                    case Role.Stealth:
                        Case(V(.513f, .179f, .468f), V(.969f, 1.532f, -.693f), .237f, .14f);
                        Case(V(.529f, .159f, -.341f), V(.994f, 1.193f, .668f), .136f, .097f, false);
                        break;
                    case Role.Omni:
                        for (int j = -1; j <= 1; j += 2)
                            Brace(V(.293f, .514f, .176f * j), V(.697f, tier == 4 ? 1.47f : .995f, .49f * j),
                                V(tier == 4 ? .852f : 1.029f, .174f, (tier == 4 ? 1.016f : .706f) * j), .203f);
                        if (tier == 4)
                        {
                            Case(V(.787f, .234f, .16f), V(1.219f, 2.225f, -.045f), .228f, .173f);
                            Antenna(V(.99f, 1.206f, .056f), V(1.176f, 1.931f, .425f), V(1.147f, 2.404f, .603f), .069f);
                        }
                        break;
                    case Role.Shield:
                        for (int j = 0; j < tier; j++)
                        {
                            float z = .48f - .501f * j;
                            Case(V(.875f, .12f, z), V(tier == 2 ? .913f : .535f, .64f + .201f * tier, z * .63f - .398f), .174f, .136f);
                        }
                        break;
                    case Role.Sonar:
                        if (tier == 1) Case(V(.67f, .2f, -.314f), V(1.129f, .419f, .689f), .187f, .112f);
                        else Leg(V(.659f, .231f, -.33f), V(1.014f, .809f, .057f), V(.847f, .127f, .919f), .134f);
                        break;
                    case Role.Torpedo:
                        Float(1.022f, tier == 2 ? -.16f : .292f, .815f, .176f);
                        if (tier == 2) Case(V(.757f, .216f, -.32f), V(.969f, .752f, -.926f), .171f, .121f);
                        break;
                    case Role.Turret:
                        Case(V(.527f, .299f, -.392f), V(.991f, .069f, .81f), .205f, .136f);
                        if (tier == 2) Brace(V(.608f, .164f, -.061f), V(1.09f, .38f, -.328f), V(.947f, .113f, -.981f), .159f);
                        break;
                    case Role.AA:
                        for (int j = 0; j <= tier; j++)
                        {
                            float z = 1.15f * j / tier - .575f;
                            Case(V(.548f, .232f, z * .68f), V(1.156f - .192f * Mathf.Abs(z), .17f * tier, 1.637f * z), .205f, .167f);
                        }
                        break;
                    case Role.Interceptor:
                        Leg(V(.433f, .291f, -.294f), V(.968f, .576f, .067f), V(.76f, .124f, .946f), .19f);
                        break;
                    case Role.Artillery:
                        for (int j = -1; j <= 1; j += 2)
                            Brace(V(.498f, .39f, .286f * j), V(.979f, .563f, .639f * j), V(.73f, .101f, .964f * j), .176f);
                        break;
                    case Role.Missile:
                        for (int j = 0; j < (tier == 4 ? 3 : 2); j++)
                            Cell(.852f, -.478f + j * .491f, .251f, tier == 4 ? .634f : .381f);
                        if (tier == 4)
                            Case(V(.73f, .529f, -.503f), V(1.182f, 1.48f, -.871f), .279f, .183f);
                        else Case(V(.726f, .237f, -.577f), V(1.111f, .553f, -1.137f), .197f, .128f);
                        break;
                    case Role.Silo:
                        Case(V(.707f, .351f, .492f), V(1.081f, 1.317f, -.669f), .214f, .123f);
                        Case(V(.718f, .22f, .26f), V(1.026f, .761f, .827f), .231f, .184f);
                        break;
                    case Role.AntiNuke:
                        Leg(V(.718f, .487f, -.11f), V(1.091f, 1.023f, .461f), V(.906f, .337f, .948f), .158f);
                        Antenna(V(.996f, .887f, .341f), V(1.139f, 1.477f, .28f), V(1.031f, 1.776f, -.088f), .069f);
                        break;
                }
            }
        }
    }
}
