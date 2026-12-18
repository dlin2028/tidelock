using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private readonly partial struct Beetle
        {
            // Bolt-on hexagonal cooling wells with a gasket and two lifting lugs.
            void Cell(float x, float z, float radius, float top)
            {
                float r = radius * .84f;
                float rim = top - r * .22f;
                b.Hull(Circle6, side * x, z, r, r, .032f, rim, f.Plate, Joint, .068f);
                b.Hull(Circle6, side * x, z, r * .97f, r * .97f, rim, top - .012f, Joint, f.Edge, .067f);
                b.Hull(Circle6, side * x, z, r * .86f, r * .86f, top - .016f, top, Steel, f.Carbon, .052f);
                for (int j = -3; j <= 3; j++)
                {
                    float length = r * (.68f - .077f * Mathf.Abs(j));
                    b.Box(side * x, z + .179f * j * r, length, r * .035f, top - .002f, top + .011f, Steel);
                }
                for (int j = -1; j <= 1; j += 2)
                    b.Box(side * x + j * .735f * r, z, r * .063f, r * .153f, rim, top + .016f, f.Edge);
            }

            void Brace(Vector3 root, Vector3 knee, Vector3 foot, float width)
            {
                Leg(root, knee, foot, width * .69f);
                b.Hull(Chamfer, side * foot.x, foot.z, width * .95f, width * 1.19f, -.12f, foot.y * .67f, Joint, Steel);
                b.Hull(Chamfer, side * foot.x, foot.z, width * .57f, width * .72f, foot.y * .62f, foot.y + .015f, f.Plate, f.Edge);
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
                    // Paired banks of brood wells and folding relay booms.
                    for (int j = 0; j < 3; ++j)
                        Cell(.907f, .658f - .572f * j, .294f, roof + .048f + .094f * j);
                    Case(V(.768f, roof, -.452f), V(1.031f, roof + .299f, -.98f), .205f, .127f);
                    Antenna(V(.805f, roof, -.761f), V(.684f, roof + .332f, -.886f),
                        V(.665f, roof + .537f, -.832f), .039f);
                    return;
                }
                // Keep the cooling plant outboard of the launch lane and gantry rails.
                switch (d.Factory)
                {
                    case Branch.Land:
                        Leg(V(.704f, roof, -.241f), V(.921f, roof + .082f, .313f), V(.784f, .393f, .686f), .105f);
                        Cell(.784f, .811f, .225f, .411f);
                        if (tier == 3)
                            Brace(V(.816f, .537f, -.311f), V(1.196f, .763f, -.028f), V(1.102f, .079f, .627f), .161f);
                        break;
                    case Branch.Air:
                        // A diagonal stay transfers the weight of the intake to the apron sill.
                        Vector3 intake = V(.981f, roof + .114f, .274f + tier * .056f);
                        Case(V(.743f, roof, -.334f), intake, .159f, .098f);
                        b.Tube(Place(V(.848f, .288f, .529f)), Place(intake), .048f, .037f, Steel, 6);
                        Case(V(.814f, .248f, .136f), V(.883f, .238f, .889f), .093f, .066f, false);
                        if (tier == 3) Antenna(intake, intake + V(.056f, .166f, 0), intake + V(.03f, .373f, -.049f), .032f);
                        break;
                    case Branch.Naval:
                        Float(.927f, .321f, tier == 1 ? .941f : .793f, .146f);
                        if (tier == 3)
                            Case(V(.933f, .174f, .063f), V(1.028f, .428f, .908f), .161f, .108f);
                        for (int i = 0; i < tier + 1; ++i)
                        {
                            float z = .667f - i * .337f;
                            Case(V(.881f, .171f, z), V(1.014f, .354f + i * .063f, z + .117f), .123f, .085f);
                        }
                        break;
                }

                if (d.HQ)
                {
                    // Opposed rams hold a louvred roof section above the plant room.
                    float h = roof + (tier == 3 ? .47f : .337f);
                    Vector3 hinge = V(.833f, h, -.708f);
                    Leg(V(.771f, roof - .064f, -.233f), hinge, V(.698f, roof, -.803f), .101f);
                    Case(V(.766f, roof, -.332f), V(.854f, h + .113f, -.828f), .143f, .078f);
                }
                else if (d.Support)
                {
                    for (int j = 0; j < tier; j++)
                        Cell(.912f, -.717f + j * .321f, .186f, roof + .032f + j * .093f);
                    Vector3 root = V(.657f, roof, -.081f);
                    if (tier == 2)
                        Case(root, V(1.043f, roof + .227f, -.887f), .221f, .132f);
                    else
                    {
                        Case(root, V(1.068f, roof + .373f, -.588f), .191f, .123f);
                        Case(V(.751f, roof, -.63f), V(.662f, roof + .351f, -.975f), .174f, .127f);
                    }
                }
                else
                    Case(V(.784f, .342f, .043f), V(.977f, .184f, -.912f), .184f, .146f);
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
                        if (tier == 1) Case(V(.781f, .211f, -.539f), V(.892f, .166f, .848f), .147f, .118f);
                        else Brace(V(.699f, .29f, -.457f), V(.942f, .616f, -.073f), V(.848f, .122f, .789f), .155f);
                        break;
                    case Role.Station:
                        Case(V(.472f, .445f, -.138f), V(.894f, .84f, -.688f), .209f, .149f);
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
                        if (tier == 3) Antenna(V(.759f, 1.081f, -.521f), V(.789f, 1.292f, -.542f), V(.778f, 1.497f, -.604f), .037f);
                        break;
                    case Role.Generator:
                        for (int j = 0; j < tier; j++)
                        {
                            float z = .368f - .43f * j;
                            Case(V(.616f, .157f, z), V(.741f + .067f * j, .645f + j * .248f, z - .154f), .201f, .129f);
                        }
                        Cell(.786f, .29f, .214f, .306f + .111f * tier);
                        break;
                    case Role.Fabricator:
                        Cell(.8f, -.303f, .256f, .793f);
                        Cell(.8f, .161f, .256f, .558f);
                        if (tier == 2) Case(V(.615f, .685f, -.259f), V(.947f, .619f, .649f), .203f, .127f);
                        else
                        {
                            Cell(.8f, .591f, .246f, .393f);
                            Leg(V(.617f, .714f, -.324f), V(.954f, 1.106f, -.543f), V(.898f, 1.202f, -.075f), .163f);
                        }
                        break;
                    case Role.Hydro:
                        Brace(V(.539f, .353f, -.446f), V(.956f, .622f, -.187f), V(.732f, .133f, .859f), .191f);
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
                            Case(V(.768f, .147f, -.308f), V(.696f, .873f, -.519f), .218f, .151f);
                        }
                        break;
                    case Role.Radar:
                        Brace(V(.146f, 1.154f, -.038f), V(.836f, .919f, -.212f), V(.969f, .153f, .428f), .19f);
                        if (tier == 2) Antenna(V(.836f, .919f, -.212f), V(.905f, 1.277f, -.478f), V(.894f, 1.671f, -.517f), .048f);
                        if (d.Id == "1.missile4")
                        {
                            // The two cooling trunks feed the fixed receiver journals above the outriggers.
                            Case(V(.587f, .251f, -.197f), V(.803f, 1.931f, -.195f), .205f, .144f);
                            Case(V(.449f, .421f, .754f), V(.748f, 1.906f, .391f), .156f, .119f, false);
                            b.Tube(Place(V(.746f, 1.858f, .39f)), Place(V(.799f, 1.858f, -.193f)), .057f, .057f, Steel, 8);
                            Cell(.449f, .754f, .27f, .462f);
                        }
                        break;
                    case Role.Jammer:
                        // The central housing also carries the outboard sleeve dipole.
                        for (int j = -1; j <= 1; j++)
                            Case(V(.569f, .188f, .367f * j),
                                j == 0 ? V(1.049f, 1.046f, 0) : V(.891f, .959f, .39f * j), .179f, .143f);
                        break;
                    case Role.Stealth:
                        // StealthOutfit clamps its reference antenna to the housing end.
                        Case(V(.513f, .179f, .468f), V(.969f, 1.532f, -.693f), .204f, .14f);
                        Case(V(.529f, .159f, -.341f), V(.802f, 1.036f, -.267f), .136f, .097f, false);
                        break;
                    case Role.Omni:
                        for (int j = -1; j <= 1; j += 2)
                            Brace(V(.293f, .514f, .176f * j), V(.697f, tier == 4 ? 1.47f : .995f, .49f * j),
                                V(tier == 4 ? .852f : 1.029f, .174f, (tier == 4 ? 1.016f : .706f) * j), .203f);
                        if (tier == 4)
                        {
                            Case(V(.669f, .162f, .089f), V(1.132f, 1.644f, 0), .246f, .174f);
                            b.Tube(Place(V(.697f, 1.47f, -.49f)), Place(V(.697f, 1.47f, .49f)), .071f, .071f, Joint);
                            b.Tube(Place(V(.697f, 1.47f, 0)), Place(V(1.13f, 1.635f, 0)), .103f, .086f, Steel);
                        }
                        break;
                    case Role.Shield:
                        for (int j = 0; j < tier; j++)
                        {
                            float z = .48f - .501f * j;
                            Case(V(.769f, .12f, z), V(.866f, .497f + .174f * tier, z - .189f), .204f, .149f);
                        }
                        break;
                    case Role.Sonar:
                        if (tier == 1) Case(V(.71f, .2f, -.314f), V(.868f, .178f, .644f), .175f, .103f);
                        else Leg(V(.659f, .231f, -.33f), V(.881f, .635f, .057f), V(.817f, .127f, .767f), .134f);
                        break;
                    case Role.Torpedo:
                        Float(1.022f, tier == 2 ? -.16f : .292f, .815f, .176f);
                        if (tier == 2) Case(V(.757f, .216f, -.32f), V(.939f, .541f, -.748f), .171f, .121f);
                        break;
                    case Role.Turret:
                        Case(V(.582f, .299f, -.392f), V(.879f, .129f, .681f), .205f, .136f);
                        if (tier == 2) Brace(V(.608f, .164f, -.061f), V(1.09f, .38f, -.328f), V(.947f, .113f, -.981f), .159f);
                        break;
                    case Role.AA:
                        // Heat exchangers lie fore and aft of the traverse, clear of the barrel sweep.
                        for (int j = -1; j <= 1; j += 2)
                        {
                            float deck = .193f + .058f * tier;
                            Case(V(.672f, deck, .063f * j), V(.869f, deck + .057f, j * (.541f + tier * .079f)), .197f, .139f);
                        }
                        break;
                    case Role.Interceptor:
                        Brace(V(.433f, .291f, -.294f), V(.923f, .576f, .067f), V(.752f, .124f, .814f), .171f);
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
                        Case(V(.794f, .292f, .341f), V(.93f, .921f, -.601f), .187f, .132f);
                        Case(V(.718f, .22f, .26f), V(.874f, .451f, .718f), .172f, .148f);
                        // The hooded inspection lamp is on a separate stanchion above the exhaust.
                        Vector3 light = Place(V(1.081f, 1.317f, -.669f));
                        b.Tube(Place(V(.93f, .906f, -.591f)), light, .068f, .043f, Steel, 8);
                        b.Tube(Place(V(.851f, .729f, -.298f)), light, .027f, .018f, f.Edge, 6);
                        break;
                    case Role.AntiNuke:
                        Brace(V(.718f, .487f, -.11f), V(.9f, .829f, .326f), V(.796f, .107f, .718f), .154f);
                        Antenna(V(.9f, .829f, .326f), V(.95f, 1.016f, .314f), V(.928f, 1.31f, .284f), .036f);
                        break;
                }
            }
        }
    }
}
