using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // A curved pressure jacket with two titanium sockets and an inspection
        // strip between ceramic cheeks. Parallel sections keep the inside of
        // the bend open even where the jacket returns sharply to the housing.
        private static void XebyllJacket(Forge b, Finish f, Vector3 root, Vector3 bend, Vector3 end,
            float width, float depth, Vector3 outward, bool glazed = false)
        {
            Vector3 span = end - root, axis = span.normalized;
            Vector3 across = Vector3.Cross(outward, axis).normalized;
            Vector3 normal = Vector3.Cross(axis, across);
            float along = Vector3.Dot(bend - root, span) / span.sqrMagnitude;
            bend += span * (Mathf.Clamp(along, .18f, .82f) - along);
            Vector3 Center(float t) => Vector3.Lerp(root, end, t) + (bend - (root + end) * .5f) * (2 * t * (1 - t));

            // Shared edge positions keep the glazing flush with the casing.
            Vector3 Point(float t, float x, float y)
            {
                float radius = .76f + .94f * t * (1 - t);
                return Center(t) + (across * (width * x) + normal * (depth * y)) * radius;
            }

            float start = 0;
            for (int k = 0; k < 6; k++)
            {
                float stop = k switch { 0 => .08f, 1 => .26f, 2 => .5f, 3 => .74f, 4 => .92f, _ => 1 };
                bool socket = k == 0 || k == 5;
                Alloy skin = socket ? Joint : f.Plate;
                void Strip(float x, float y, float u, float v, Alloy metal)
                {
                    Vector3 facing = across * (v - y) + normal * (x - u);
                    b.Quad(Point(start, x, y), Point(start, u, v), Point(stop, u, v), Point(stop, x, y), metal, facing);
                }
                Strip(.68f, -.8f, 1, .19f, socket ? Joint : f.Carbon);
                Strip(1, .19f, .71f, .78f, skin);
                Strip(.71f, .78f, .32f, .96f, skin);
                if (glazed && (k == 2 || k == 3))
                {
                    Strip(.32f, .96f, .235f, .84f, Joint);
                    Strip(.235f, .84f, -.235f, .84f, BroodTeal);
                    Strip(-.235f, .84f, -.32f, .96f, Joint);
                }
                else Strip(.32f, .96f, -.32f, .96f, socket ? BroodBronze : f.Plate);
                Strip(-.32f, .96f, -.71f, .78f, skin);
                Strip(-.71f, .78f, -1, .19f, skin);
                Strip(-1, .19f, -.68f, -.8f, socket ? Joint : f.Carbon);
                Strip(-.68f, -.8f, .68f, -.8f, Joint);
                start = stop;
            }
            for (int s = -1; s <= 1; s += 2)
            {
                if (glazed)
                {
                    float lip = s < 0 ? .26f : .74f;
                    b.Quad(Point(lip, -.32f, .96f), Point(lip, .32f, .96f), Point(lip, .235f, .84f),
                        Point(lip, -.235f, .84f), BroodBronze, axis * -s);
                }
                float t = s < 0 ? 0 : 1;
                void Seal(float x, float y, float u, float v) =>
                    b.Quad(Point(t, -x, y), Point(t, x, y), Point(t, u, v), Point(t, -u, v), Joint, axis * s);
                Seal(.68f, -.8f, 1, .19f);
                Seal(1, .19f, .71f, .78f);
                Seal(.71f, .78f, .32f, .96f);
            }
        }

        private static void XebyllManifold(Forge b, Finish f, int count, float radius, float bulge,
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
                XebyllJacket(b, f, root, bend, end, width * .63f, depth * .66f, ray, i % 3 == 0);
            }
        }

        private static void XebyllSite(Forge b, Spec d, int tier, Finish f)
        {
            switch (d.Role)
            {
                case Role.Factory:
                    XebyllWorks(b, d, tier, f);
                    return;
                case Role.Extractor:
                    // Pressure lines return to the stationary collar outside the rotary head.
                    if (tier == 1) XebyllManifold(b, f, 4, .92f, 1.126f, .398f, .982f, .055f, .354f, .19f, .5f);
                    else if (tier == 2) XebyllManifold(b, f, 6, .746f, 1.252f, .447f, 1.099f, .181f, .286f, .196f);
                    else
                    {
                        XebyllManifold(b, f, 5, .891f, 1.079f, .552f, 1.21f, -.182f, .294f, .22f);
                        XebyllManifold(b, f, 5, .881f, 1.169f, .452f, 1.438f, .092f, .19f, .117f, .5f);
                    }
                    return;
                case Role.Generator:
                    if (tier == 1) XebyllManifold(b, f, 6, .703f, 1.141f, .485f, .832f, -.347f, .329f, .228f);
                    else if (tier == 2) XebyllManifold(b, f, 5, .741f, 1.127f, .842f, 1.196f, .121f, .408f, .184f);
                    else
                    {
                        XebyllManifold(b, f, 4, .902f, 1.35f, .391f, 1.524f, .094f, .405f, .23f, .5f);
                        XebyllManifold(b, f, 4, .886f, .893f, .493f, 1.274f, -.041f, .242f, .142f);
                    }
                    return;
                case Role.Reactor:
                    // The Living Hearth's three tall flutes bracket the turning core.
                    XebyllManifold(b, f, 3, .697f, 1.468f, .682f, 2.38f, .267f, .456f, .249f);
                    XebyllManifold(b, f, 6, .908f, 1.001f, .512f, 1.561f, -.432f, .287f, .14f, .5f);
                    return;
                case Role.EnergyStorage when d.Layer == Layer.Sub:
                    XebyllManifold(b, f, 6, .779f, 1.224f, .547f, .431f, .048f, .281f, .196f, .5f);
                    return;
                case Role.EnergyStorage:
                    XebyllManifold(b, f, 3, .893f, 1.296f, .381f, 1.137f, .064f, .391f, .221f, .5f);
                    XebyllManifold(b, f, 3, .827f, .937f, .328f, .762f, .486f, .267f, .163f);
                    return;
                case Role.MassStorage:
                    // Broad paired saddles enclose the four square storage bins.
                    for (int s = -1; s <= 1; s += 2)
                    {
                        XebyllJacket(b, f, V(.526f * s, .216f, -.664f), V(1.264f * s, 1.094f, -.124f),
                            V(.548f * s, .176f, .67f), .187f, .144f, Vector3.up);
                        XebyllJacket(b, f, V(.289f * s, .144f, .849f), V(.466f * s, .659f, 1.017f),
                            V(.483f * s, .59f, .412f), .123f, .087f, Vector3.forward, true);
                    }
                    return;
                case Role.Radar:
                    if (tier == 1) XebyllManifold(b, f, 3, .939f, .94f, .147f, 1.47f, -.126f, .18f, .166f);
                    else
                    {
                        XebyllManifold(b, f, 4, .891f, 1.172f, .237f, 1.815f, .136f, .194f, .156f, .5f);
                        XebyllManifold(b, f, 4, .853f, .817f, .626f, .694f, -.354f, .233f, .113f);
                    }
                    return;
                case Role.Omni:
                    XebyllManifold(b, f, 3, .811f, 1.329f, .465f, 1.388f, .202f, .367f, .197f, .5f);
                    XebyllManifold(b, f, 3, .957f, 1.119f, .908f, 1.464f, .127f, .204f, .146f);
                    return;
                case Role.Stealth:
                    XebyllManifold(b, f, 7, .841f, 1.187f, .643f, 1.434f, -.618f, .31f, .137f);
                    return;
                case Role.Shield:
                    if (tier == 2) XebyllManifold(b, f, 5, .941f, 1.218f, .507f, 1.039f, .161f, .417f, .206f);
                    else
                    {
                        XebyllManifold(b, f, 6, .837f, 1.35f, .761f, 1.73f, .248f, .33f, .161f);
                        XebyllManifold(b, f, 6, .929f, .967f, .688f, 1.129f, -.455f, .234f, .112f, .5f);
                    }
                    return;
                case Role.Turret:
                    if (tier == 1) XebyllManifold(b, f, 4, .917f, 1.048f, .636f, .316f, .116f, .31f, .172f, .5f);
                    else XebyllManifold(b, f, 7, .893f, 1.303f, .716f, .486f, -.307f, .29f, .145f);
                    return;
                case Role.AA:
                    if (tier == 1) XebyllManifold(b, f, 3, .58f, 1.17f, .877f, .46f, -.514f, .414f, .194f);
                    else if (tier == 2) XebyllManifold(b, f, 5, .89f, 1.381f, .727f, .577f, .37f, .31f, .17f);
                    else
                    {
                        XebyllManifold(b, f, 4, .792f, 1.106f, .768f, .648f, .215f, .284f, .197f, .5f);
                        for (int s = -1; s <= 1; s += 2)
                            XebyllJacket(b, f, V(.732f * s, .148f, -.163f), V(1.168f * s, .753f, -.568f),
                                V(.523f * s, .506f, -.679f), .156f, .092f, Vector3.right * s);
                    }
                    return;
                case Role.Interceptor:
                    XebyllManifold(b, f, 6, .832f, 1.193f, .684f, .556f, -.289f, .384f, .179f);
                    return;
                case Role.Missile:
                    XebyllManifold(b, f, 4, .83f, 1.252f, .656f, .405f, -.137f, .336f, .199f, .5f);
                    return;
                case Role.Silo:
                    XebyllManifold(b, f, 6, .759f, 1.246f, .793f, .864f, .072f, .327f, .217f);
                    return;
            }

            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 P(float x, float y, float z) => V(x * s, y, z);
                Vector3 side = Vector3.right * s;
                switch (d.Role)
                {
                    case Role.Wall:
                        for (int i = 0; i < 2; i++)
                        {
                            float x = .245f + .438f * i;
                            XebyllJacket(b, f, P(x, .107f, .316f), P(x + .095f, .641f, .447f),
                                P(x + .064f, .849f + .17f * i, .112f), .116f, .081f, Vector3.forward, i == 1);
                        }
                        break;
                    case Role.Hydro:
                        XebyllJacket(b, f, P(.416f, .213f, .658f), P(1.293f, .414f, .471f),
                            P(.463f, .921f + s * .134f, -.516f), .173f, .141f, side, true);
                        b.Rib(P(.091f, .231f, .821f), P(.128f, .872f, .594f), P(.172f, .976f, -.38f),
                            .079f, .083f, f, BroodBronze, blunt: .74f);
                        break;
                    case Role.Fabricator:
                        for (int i = 0; i < tier; i++)
                        {
                            float z = .472f - i * .354f;
                            XebyllJacket(b, f, P(.719f, .174f, z), P(1.235f, .861f, z - .087f),
                                P(.547f, .819f + .241f * i, .046f - .251f * i),
                                .122f, .091f, side, i == 0);
                        }
                        if (tier == 3)
                            XebyllJacket(b, f, P(.443f, .467f, -.461f), P(.471f, 1.557f, -.48f),
                                P(.094f, 1.528f, -.647f), .127f, .084f, Vector3.forward);
                        break;
                    case Role.Jammer:
                        // The sleeve dipoles bolt to the outer return pipes.
                        b.Tube(P(.816f, .64f, -.356f), P(.989f, .718f, -.567f), .048f, .039f, Joint, 8, BroodBronze);
                        for (int i = 0; i < 3; i++)
                            XebyllJacket(b, f, P(.566f, .105f, .564f - .435f * i), P(1.196f, .54f, .49f - .47f * i),
                                P(.452f, .611f + .172f * i, .168f - .298f * i), .117f, .091f, side, i == 1);
                        break;
                    case Role.Sonar:
                        XebyllJacket(b, f, P(.646f, .045f, -.801f), P(1.114f, .327f, .032f),
                            P(.46f, .187f, .91f), .186f, .116f, Vector3.up, true);
                        for (int i = 0; i <= tier; i++)
                            b.Rib(P(.871f, .121f, .456f - .364f * i), P(1.127f, .418f, .314f - .389f * i),
                                P(.489f, .41f + .033f * i, .074f - .311f * i),
                                .082f, .067f, f, BroodBronze, side, .78f);
                        break;
                    case Role.Station:
                        XebyllJacket(b, f, P(.496f, .118f, .628f), P(1.276f, .424f, .018f),
                            P(.379f, tier == 3 ? 1.014f : .741f, -.53f), .174f, .162f, side, true);
                        for (int i = 0; i < tier; i++)
                            b.Rib(P(.267f, .582f, .181f - i * .173f), P(1.086f, .666f, .648f - i * .264f),
                                P(.816f, .117f, .518f - i * .286f), .092f, .074f, f, BroodBronze, side, .78f);
                        break;
                    case Role.Staging:
                        b.Hull(Chamfer, .781f * s, .689f, .081f, .133f, -.086f, .147f, Joint, f.Plate);
                        XebyllJacket(b, f, P(.778f, .102f, .702f), P(1.027f, .497f, .265f),
                            P(.713f, .387f, -.594f), .099f, .103f, side, true);
                        if (tier == 2)
                            XebyllJacket(b, f, P(.73f, .221f, -.473f), P(.978f, .768f, -.886f),
                                P(.159f, .715f, -.796f), .111f, .092f, Vector3.back);
                        break;
                    case Role.AntiNuke:
                        for (int i = 0; i < 3; i++)
                            XebyllJacket(b, f, P(.693f, .147f, .677f - .487f * i), P(1.158f, .734f, .476f - .45f * i),
                                P(.691f, .408f + .097f * i, .268f - .335f * i), .158f, .107f, side, i == 1);
                        break;
                    case Role.Torpedo:
                        XebyllJacket(b, f, P(.659f, .114f, -.644f), P(1.24f, .353f, .044f),
                            P(.662f, .128f, .618f), .138f, .089f, Vector3.up, true);
                        if (tier == 2)
                            XebyllJacket(b, f, P(.66f, .188f, -.057f), P(.991f, .521f, -.57f),
                                P(.59f, .206f, -.804f), .124f, .091f, side);
                        break;
                    case Role.Artillery:
                        XebyllJacket(b, f, P(.61f, .223f, .718f), P(1.197f, .673f, .106f),
                            P(.69f, .197f, -.781f), .157f, .136f, Vector3.up, true);
                        for (int i = -1; i <= 1; i += 2)
                        {
                            b.Hull(Carapace, .811f * s, .78f * i, .164f, .193f, -.064f, .174f, Joint, f.Plate);
                            b.Tube(P(.88f, .33f, .597f * i), P(.811f, .157f, .78f * i), .075f, .064f, Joint, 8, BroodBronze);
                        }
                        break;
                }
            }
        }

        private static void XebyllWorks(Forge b, Spec d, int tier, Finish f)
        {
            float roof = d.FactoryRoof, rail = ServiceHeight(d);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 P(float x, float y, float z) => V(s * x, y, z);
                Vector3 side = Vector3.right * s;
                // Keep the pressure lines outside the launch mechanisms and
                // terminate both ends on the plant or the foundation slab.
                switch (d.Factory)
                {
                    case Branch.Land:
                        XebyllJacket(b, f, P(.748f, .183f, .827f), P(1.096f, .446f, .27f),
                            P(.721f, roof + .046f, -.185f), .118f, .088f, side, true);
                        break;
                    case Branch.Air:
                        XebyllJacket(b, f, P(.86f, .207f, .714f), P(1.082f, .246f, .121f),
                            P(.831f, .441f, -.339f), .085f, .082f, Vector3.up, true);
                        break;
                    case Branch.Naval:
                        XebyllJacket(b, f, P(.867f, .074f, -.834f), P(1.154f, .121f, .092f),
                            P(.816f, .073f, 1.032f), .103f, .097f, side, true);
                        break;
                }

                // The rear return curves around the service access to the roof fans.
                float rear = d.Factory == Branch.Naval ? -.617f : -.551f;
                Vector3 outlet = P(.396f, roof + .068f, rear - .134f);
                Vector3 foot = P(.717f, roof + .041f, rear - .225f);
                float rise = d.Support ? .217f + tier * .078f : .217f;
                XebyllJacket(b, f, foot, P(.496f, roof + rise, rear - .412f), outlet,
                    .084f, .068f, Vector3.up, d.Support);
                if (tier == 1) continue;

                // A ceramic bow and two tension lines brace each end of the
                // front gantry back to its own post, outboard of the fans.
                Vector3 hub = P(.857f, roof - .121f, -.245f);
                Vector3 pin = P(.851f, tier == 3 ? .974f : .786f, .141f);
                XebyllJacket(b, f, hub, P(1.164f, pin.y + .173f, -.133f), pin,
                    .084f, .062f, side, d.HQ);
                Vector3 offset = side * (rail * .58f);
                b.Tube(hub - side * .146f, hub + side * .065f, rail * 1.22f, rail * 1.22f, Joint, 10, BroodBronze);
                for (int i = -1; i <= 1; i += 2)
                {
                    Vector3 delta = offset * i;
                    b.Tube(hub + delta, pin + delta, .28f * rail, .28f * rail, BroodMuscle, 6);
                }
            }
        }
    }
}
