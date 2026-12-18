using System.Runtime.CompilerServices;
using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private static readonly Alloy Footing = new Alloy(.338f, .328f, .297f, 0, 0, .04f, .81f);

        sealed class Outage
        {
            public Outage() { }
            public float? Start;
            public float Delay;
        }

        readonly ConditionalWeakTable<Unit, Outage> outages = new();

        // Preserve the phase of each shaft during brownouts. Repeated reads by
        // other parts, cameras and highlights all see the same simulation time.
        internal float MachineryTime(Unit unit, float time)
        {
            if (!unit.Powered)
            {
                var stopped = outages.GetOrCreateValue(unit);
                stopped.Start ??= time;
                return stopped.Start.Value - stopped.Delay;
            }
            if (!outages.TryGetValue(unit, out var clock)) return time;
            if (clock.Start.HasValue)
            {
                clock.Delay += time - clock.Start.Value;
                clock.Start = null;
            }
            return time - clock.Delay;
        }

        private static void SiteBus(Forge b, Finish f, Vector3 from, Vector3 to, Vector3 outward,
            float width, float taper = .64f)
        {
            Vector3 axis = (to - from).normalized;
            Vector3 side = Vector3.Cross(outward, axis).normalized;
            Vector3 normal = Vector3.Cross(axis, side);
            // Leave clearance between adjacent cable trays. Keep the terminal
            // positions intact on short elbows and on articulated assemblies.
            width *= .76f;
            Vector3 Point(float t, float x, float y) =>
                Vector3.Lerp(from, to, t) + (side * x + normal * y) * (width * Mathf.Lerp(1, taper, t));

            void Strip(float x, float y, float u, float v, Alloy alloy, Vector3 facing)
            {
                b.Quad(Point(0, x, y), Point(1, x, y), Point(1, u, v), Point(0, u, v), alloy, facing);
            }
            Strip(-1, -.54f, 1, -.54f, Joint, -normal);
            for (int s = -1; s <= 1; s += 2)
            {
                Strip(s, -.54f, s, .23f, f.Plate, side * s);
                Strip(s, .23f, s * .67f, .51f, f.Edge, normal + side * s);
                float end = s == 1 ? 1 : 0;
                b.Quad(Point(end, -1, -.54f), Point(end, 1, -.54f), Point(end, 1, .23f),
                    Point(end, -1, .23f), f.Carbon, axis * s);
                b.Quad(Point(end, -1, .23f), Point(end, 1, .23f), Point(end, .67f, .51f),
                    Point(end, -.67f, .51f), f.Conduit, axis * s);
            }
            Strip(-.67f, .51f, .67f, .51f, f.Carbon, normal);
            b.Quad(Point(.08f, -.21f, .54f), Point(.08f, .21f, .54f), Point(.88f, .21f, .54f),
                Point(.88f, -.21f, .54f), f.Stripe, normal);
            b.Quad(Point(.90f, -.2f, .54f), Point(.90f, .2f, .54f), Point(.96f, .2f, .54f),
                Point(.96f, -.2f, .54f), f.Core, normal);
            if ((to - from).sqrMagnitude < .16f || width < .05f) return;
            for (int i = 0; i < 2; i++)
            {
                float a = .16f + i * .55f, end = a + .039f;
                b.Quad(Point(a, -.76f, .64f), Point(a, .76f, .64f), Point(end, .76f, .64f),
                    Point(end, -.76f, .64f), Steel, normal);
                for (int s = -1; s <= 1; s += 2)
                {
                    float t = s < 0 ? a : end;
                    b.Quad(Point(t, -.76f, .47f), Point(t, .76f, .47f), Point(t, .76f, .64f),
                        Point(t, -.76f, .64f), Joint, axis * s);
                    b.Quad(Point(a, .76f * s, .64f), Point(end, .76f * s, .64f),
                        Point(end, 1.04f * s, .18f), Point(a, 1.04f * s, .18f), Steel, side * s + normal);
                }
            }
        }

        private void Works(Design design, Spec d, int faction, int tier, Finish f)
        {
            Forge b = design.Hull;
            Vector2[] shell = Armor(faction);
            if (d.Role == Role.Wall)
            {
                design.Width = .92f;
                design.Length = .43f;
                b.Hull(Chamfer, 0, 0, 1.01f, .40f, -.19f, .094f, Joint, Steel, .08f);
                b.Shell(0, f.Plate, Steel, .29f,
                    (.063f, 0, .938f, .316f), (.235f, 0, .934f, .269f),
                    (.623f, 0, .899f, .147f), (.764f, 0, .886f, .134f));
                b.Hull(shell, 0, 0, .74f, .166f, .723f, .84f, Joint, Steel, .12f);
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Hull(shell, s * .73f, 0, .118f, .39f, .07f, .70f, f.Plate, Steel, .16f);
                    b.Box(s * .73f, 0, .07f, .23f, .69f, .74f, Joint);
                    b.Box(0, s * .159f, .544f, .009f, .756f, .781f, f.Stripe);
                    for (int j = -1; j <= 1; j++)
                    {
                        float x = j * .36f;
                        b.Hull(shell, x, s * .24f, .127f, .131f, .071f, .46f, Steel, f.Plate);
                        b.Box(x, s * .373f, .073f, .018f, .091f, .117f, Warning);
                        SiteBus(b, f, V(x, .177f, s * .396f), V(x * .81f, .69f, s * .223f),
                            Vector3.forward * s, .136f, .72f);
                    }
                    float span = faction == 2 ? .13f : faction == 1 ? .94f : .67f;
                    float crest = faction == 2 ? 1.18f : faction == 1 ? 1.089f : .907f;
                    if (faction == 3)
                    {
                        for (int j = 1; j <= 2; j++)
                        {
                            float x = s * .374f * j;
                            float h = .844f + .124f * j;
                            b.Hull(Carapace, x, 0, .171f, .371f, .48f, h, f.Plate, f.Carbon, .124f);
                            b.Box(x, 0, .068f, .247f, h, h + .013f, f.Core);
                        }
                    }
                    else
                    {
                        SiteBus(b, f, V(s * .736f, .647f, .30f), V(s * span, crest, -.019f),
                            Vector3.forward, .165f, faction == 1 ? .32f : .61f);
                        SiteBus(b, f, V(s * .736f, .647f, -.30f), V(s * span, crest, -.019f),
                            Vector3.back, .165f, faction == 1 ? .32f : .61f);
                    }
                }
                // The Iskur braces cross the old rail at mid-height. Bridge
                // their two peaks to leave the full indicator stroke clear.
                float track = faction == 2 ? 1.277f : faction == 3 ? 1.014f : .86f;
                b.Box(0, 0, .458f, .086f, faction == 2 ? 1.144f : .835f, track - .009f, f.Carbon);
                b.Box(0, 0, .449f, .036f, track - .009f, track, f.Conduit);
                var beacon = new Forge();
                beacon.Box(0, 0, .091f, .052f, 0, .021f, f.Core);
                Articulate(design, beacon, V(0, track, 0), Motion.Indicator);
                return;
            }

            if (d.Role == Role.Factory)
            {
                Factory(design, d, faction, tier, f);
                return;
            }

            bool radial = d.Role == Role.Extractor || d.Role == Role.Generator || d.Role == Role.Reactor ||
                d.Role == Role.Sonar || d.Role == Role.Shield || d.Role == Role.Omni;
            SiteFooting(b, d, tier, f, shell, radial);
            if (d.Role == Role.Supergun)
                for (int side = -1; side <= 1; side += 2)
                    ServiceDecks(design, d, b, f, side, .753f, -.114f, .114f, .184f, 4);
            int braces = FoundationSides(shell);
            for (int i = 0; i < braces; i++)
            {
                float a = 360f * i / braces + (faction == 0 ? 45 : 0);
                float x = Mathf.Sin(a * Mathf.Deg2Rad), z = Mathf.Cos(a * Mathf.Deg2Rad);
                float w = faction == 0 ? .161f : .126f;
                b.Hull(shell, x * .824f, z * .824f, w, .184f, -.115f, .146f, Joint, f.Plate, .09f, a);
                b.Box(x * .894f, z * .894f, w * .61f, .019f, .142f, .152f, f.Stripe, a);
                b.Box(x * .946f, z * .946f, w * .32f, .011f, .142f, .156f, Lamp, a);
                if (radial)
                {
                    float high = .24f + tier * .06f;
                    b.Hull(shell, x * .752f, z * .752f, w * .79f, .141f, .13f, high, f.Plate, f.Edge, .14f, a);
                    b.Panel(x * .724f, z * .724f, w * .46f, .08f, high + .004f, f, a);
                }
            }

            if (faction == 0 && d.Role is not (Role.Extractor or Role.Sonar or Role.Shield))
                GeuFoundation(b, tier, d.Role, f);
            switch (d.Role)
            {
                case Role.Radar:
                case Role.Stealth:
                case Role.Jammer:
                case Role.Omni:
                    ArrayTower(design, d, tier, braces, shell, f);
                    break;
                case Role.EnergyStorage:
                case Role.MassStorage:
                    StorageYard(design, d, shell, f);
                    break;
                case Role.Extractor:
                case Role.Fabricator:
                    ResourceWorks(design, shell, f, tier, d);
                    break;
                case Role.Generator:
                case Role.Reactor:
                case Role.Hydro:
                    PowerWorks(design, shell, f, tier, d);
                    break;
                case Role.Staging:
                    LandingPad(design, tier, shell, f);
                    break;
                case Role.Station:
                    RepairStation(design, tier, shell, f);
                    break;
                case Role.Shield:
                case Role.Sonar:
                    ArrayDome(design, d.Role, tier, braces, shell, f);
                    break;
                case Role.Silo:
                case Role.Missile:
                case Role.AntiNuke:
                    Silo(design, shell, f, d.Role, faction, tier);
                    if (tier == 4) Spires(design, shell, f, 4, 1.10f);
                    break;
                default:
                    Emplacement(design, d.Role, tier, faction, shell, f);
                    break;
            }
        }

        private static void SiteSlab(Forge b, Vector2[] bed, float width, float depth, float top)
        {
            // Sink the retaining wall into the terrain, with a recessed seam
            // under the perimeter lip so the deck reads as a thin slab.
            b.Hull(bed, 0, 0, width * .91f, depth * .91f, -.21f, -.01f, Footing, Joint, .04f);
            b.Hull(bed, 0, 0, width * .885f, depth * .885f, -.022f, .023f, Dark, Joint, .015f);
            b.Hull(bed, 0, 0, width, depth, .012f, top, Footing, Steel, .03f);
        }

        private static void SiteFooting(Forge b, Spec d, int tier, Finish f, Vector2[] shell, bool radial)
        {
            // The deck follows the equipment above it. Keep the apron clear,
            // narrow waterline platforms, and leave gaps between pier supports.
            bool water = d.Layer == Layer.Naval;
            bool apron = d.Role == Role.Staging;
            bool storage = d.Role is Role.MassStorage or Role.EnergyStorage;
            bool tower = d.Role is Role.Radar or Role.Omni or Role.Stealth or Role.Jammer;
            float width = water ? .757f : tower ? .789f : radial ? .859f : .95f;
            float depth = apron ? 1.01f : storage ? .801f : water ? .921f : width;
            bool circular = radial || tower || d.Role is Role.Turret or Role.AA or Role.Interceptor;
            Vector2[] bed = apron || !circular ? shell : Circle12;
            if (water || d.Layer == Layer.Sub)
                b.Hull(bed, 0, 0, width, depth, -.21f, .058f, Joint, Steel, .042f);
            else SiteSlab(b, bed, width, depth, .058f);
            b.Hull(bed, 0, 0, width * .94f, depth * .94f, .045f, .13f, f.Plate, Joint, .08f);
            if (water || apron) return;

            int count = f.Faction switch
            {
                1 => tower ? 3 : 6,
                2 => radial ? 3 + tier : 3,
                3 => storage ? 4 : 5 + tier,
                _ => d.Role switch
                {
                    Role.Radar when tier == 1 => 3,
                    Role.AA => tier + 3,
                    Role.Silo or Role.Interceptor => 6,
                    _ => 4
                }
            };
            float bearing = d.Role switch
            {
                Role.Extractor => 180f / count,
                Role.Generator => 0,
                Role.Shield => 90f / count,
                Role.Station or Role.AA => 180f / count,
                _ => storage || tower ? 180f / count : 0
            };
            for (int i = 0; i < count; i++)
            {
                float angle = bearing + i * 360f / count;
                Vector3 axis = V(Mathf.Sin(angle * Mathf.Deg2Rad), 0, Mathf.Cos(angle * Mathf.Deg2Rad));
                Vector3 lateral = V(axis.z, 0, -axis.x);
                Vector3 start = axis * .674f + Vector3.up * .104f;
                Vector3 end = axis * (tower ? 1.122f : .956f + .043f * tier);
                switch (f.Faction)
                {
                    case 1:
                        Vector3 knee = (start + end) * .5f + Vector3.up * .189f;
                        b.Tube(start, knee, .065f, .074f, f.Plate, 6);
                        b.Tube(knee, end, .069f, .046f, f.Edge, 6);
                        b.Hull(Wedge, end.x, end.z, .096f, .14f, -.137f, .069f, Joint, f.Plate, .28f, angle);
                        break;
                    case 2:
                        IskurSpar(b, f, start, end + axis * .103f, .184f, .084f, .086f);
                        b.Hull(Pierced, end.x, end.z, .112f, .212f, -.159f, .014f, Joint, f.Edge, .14f, angle);
                        break;
                    case 3:
                        // The shell lands on a broad shoe over the ground anchor.
                        b.Hull(Chamfer, end.x, end.z, .124f, .156f, -.147f, .068f, Joint, Steel, .13f, angle);
                        b.Rib(start, axis * .868f + Vector3.up * .217f, end + Vector3.up * .11f,
                            .136f, .103f, f, f.Plate, blunt: .76f);
                        b.Post(end.x, end.z, .064f, .124f, .083f, Joint);
                        b.Post(end.x, end.z, .12f, .209f, .046f, Steel);
                        break;
                    default:
                        float w = storage ? .246f : tower ? .099f : d.Role == Role.AA ? .112f : .174f;
                        Vector3 pad = (start + end) * .5f;
                        b.Box(pad.x, pad.z, w, .216f, -.161f, .103f, Footing, angle);
                        b.Box(end.x, end.z, w * .89f, .061f, .091f, .124f, Joint, angle);
                        for (int j = -1; j <= 1; j++)
                        {
                            Vector3 cleat = end + lateral * (j * .51f * w);
                            b.Box(cleat.x, cleat.z, w * .12f, .035f, .121f, .136f, Steel, angle);
                        }
                        break;
                }
            }
        }

        private static void GeuFoundation(Forge b, int tier, Role role, Finish f)
        {
            float h = .38f + .096f * tier;
            if (role == Role.Generator || role == Role.MassStorage || role == Role.EnergyStorage) h *= .58f;
            if (role == Role.Turret || role == Role.Silo) h += .22f;
            if (role == Role.Staging) h -= .11f;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .78f;
                b.Shell(x, Joint, f.Plate, .51f,
                    (-.127f, -.643f, .167f, .256f), (.102f, -.643f, .188f, .287f),
                    (h * .72f, -.676f, .146f, .226f));
                SiteBus(b, f, V(x, h * .72f, -.803f), V(x, h * .84f, -.407f), Vector3.up, .112f);
                SiteBus(b, f, V(x, .173f, -.442f), V(s * .951f, .225f, .465f), Vector3.up, .083f);
                b.Box(x, -.864f, .071f, .016f, h * .72f, h * .72f + .012f, Warning);
            }
        }

        private static int FoundationSides(Vector2[] shell)
            => shell == Wedge ? 3 : shell == Pierced ? 5 : shell == Carapace ? 6 : 4;

        private static void ServiceTruss(Forge b, Vector3 start, Vector3 end, float depth, int bays, Finish f)
        {
            Vector3 upper = V(0, depth, 0);
            b.Tube(start, end, depth * .083f, depth * .083f, Steel, 5);
            b.Tube(start + upper, end + upper, depth * .094f, depth * .094f, f.Edge, 5);
            Vector3 step = (end - start) / bays;
            for (int i = 0; i < bays; i++)
            {
                Vector3 p = start + step * i;
                b.Tube(p + upper * (i % 2), p + step + upper * ((i + 1) % 2), .056f * depth, .056f * depth, f.Plate, 4);
                if (i % 2 == 0)
                    b.Tube(p, p + upper, .042f * depth, .042f * depth, Steel, 4);
            }
        }

        private void VentFan(Design design, Vector3 pos, float radius, Finish f)
        {
            Forge b = design.Hull;
            b.Tube(pos - V(0, .145f, 0), pos, radius * 1.07f, radius * .964f, Joint, 16, Steel);
            b.Tube(pos - V(0, .024f, 0), pos + V(0, .004f, 0), radius, radius, f.Plate, 16, f.Edge);
            b.Tube(pos, pos + V(0, .01f, 0), radius * .91f, radius * .93f, Steel, 16, Dark);
            var wheel = new Forge();
            for (int i = 0; i < 9; i++)
            {
                float a = i * 360f / 9;
                float x = Mathf.Sin(a * Mathf.Deg2Rad), z = Mathf.Cos(a * Mathf.Deg2Rad);
                Vector3 axis = V(x, 0, z) * radius;
                Vector3 sweep = V(z, 0, -x) * radius;
                Vector3 root = axis * .16f;
                Vector3 tip = axis * .829f + sweep * .16f;
                wheel.Quad(root - sweep * .052f, root + sweep * .044f, tip + sweep * .119f,
                    tip - sweep * .103f, i == 0 ? f.Stripe : Steel, Vector3.up);
            }
            wheel.Tube(V(0, -.018f, 0), V(0, .018f, 0), radius * .202f, radius * .16f, f.Carbon, 10, f.Edge);
            Articulate(design, wheel, pos + V(0, .023f, 0), Motion.Fan);
        }

        private static void CoolingStack(Forge b, float x, float z, float high, float radius, Finish f)
        {
            float neck = high - radius * .76f;
            b.Tube(V(x, .074f, z), V(x, neck, z), radius, radius * .60f, f.Plate, 12);
            b.Tube(V(x, neck, z), V(x, high, z), radius * .60f, radius * .69f, Steel, 12, Dark);
            b.Tube(V(x, high - radius * .19f, z), V(x, high + .006f, z), radius * .73f, radius * .77f, Joint, 12, Steel);
            b.Tube(V(x, high, z), V(x, high + .01f, z), radius * .63f, radius * .63f, Dark, 12);
            if (radius > .1f)
                for (int i = -1; i <= 1; i++)
                    b.Box(x + i * radius * .31f, z, .006f, radius * .68f, high + .005f, high + .026f, Joint);
            for (int j = 1; j <= 3; j++)
            {
                float y = Mathf.Lerp(.074f, neck, j * .28f);
                float r = radius * (1.045f - .11f * j);
                b.Tube(V(x, y - .014f, z), V(x, y, z), r, r, j == 3 ? f.Conduit : Joint, 10);
            }
        }

        // One world unit is ten metres. Hull profiles stretch the mesh before instancing.
        const float HandrailMetres = 1.1f, DoorMetres = 2.1f;
        private static float ServiceHeight(Spec d, float vertical = 1) =>
            HandrailMetres * .1f / (ScaleOf(d) * vertical);

        private static void ServiceGallery(Forge b, Spec d, float top, float radius)
        {
            float height = ServiceHeight(d), gauge = height * .055f;
            b.Tube(V(0, top - .014f, 0), V(0, top, 0), radius, radius, Joint, 16, Steel);
            int spans = Mathf.Clamp(Mathf.CeilToInt(Mathf.PI * radius / height), 10, 24);
            Vector3 Rail(float t) => V(Mathf.Sin(t), 0, Mathf.Cos(t)) * (radius * .968f);
            Vector3 sill = Vector3.up * top;
            Vector3 hand = Vector3.up * (top + height - gauge);
            for (int i = 0; i < spans; i++)
            {
                Vector3 a = Rail(i * 2 * Mathf.PI / spans), c = Rail((i + 1) * 2 * Mathf.PI / spans);
                b.Tube(a + sill, a + hand, gauge, gauge, Joint, 4);
                b.Tube(a + hand, c + hand, gauge, gauge, i % 6 == 0 ? Warning : Steel, 4);
            }
        }

        private static void FactoryWindows(Forge b, float x, float z, float y, float width, float height)
        {
            int count = Mathf.Clamp(Mathf.RoundToInt(width * 1.18f / height), 3, 25);
            float step = 2 * width / count;
            b.Box(x, z, width, .006f, y - height * .64f, y + height * .64f, Joint);
            for (int i = 0; i < count; i++)
            {
                float u = x - width + (i + .5f) * step;
                b.Box(u, z + .006f, step * .427f, .003f, y - height * .48f, y + height * .48f,
                    i % 7 == 2 ? Glass.Shade(1.7f) : Glass);
            }
        }

        private static void FactoryHall(Forge b, float rear, float roof, float rail, Finish f)
        {
            b.Shell(0, Joint, f.Plate, .32f,
                (.12f, rear, .882f, .373f), (.212f, rear, .89f, .397f),
                (roof - .13f, rear, .85f, .37f), (roof - .055f, rear, .822f, .368f),
                (roof, rear, .753f, .329f));
            b.Loft(0, Steel, f.Plate, .47f,
                (rear - .334f, roof - .033f, .37f, .043f),
                (rear - .235f, roof - .052f, .488f, .112f),
                (rear + .092f, roof - .043f, .517f, .111f),
                (rear + .291f, roof - .067f, .46f, .099f),
                (rear + .372f, roof - .086f, .392f, .058f));
            float deck = roof - .084f;
            b.Box(0, rear - .398f, .544f, .074f, deck - .012f, deck, Joint);
            for (int i = 1; i <= 2; i++)
            {
                float y = deck + rail * i * .5f;
                b.Box(0, rear - .461f, .544f, .002f, y - .0015f, y + .0015f, Steel);
            }
            for (int i = -10; i <= 10; i++)
            {
                float x = i * .054f;
                b.Box(x, rear - .461f, .002f, .002f, deck - .006f, deck + rail, Steel);
                if (i % 3 == 0)
                    b.Tube(V(x, deck - .128f, rear - .333f), V(x, deck - .008f, rear - .452f), .007f, .007f, Steel, 4);
            }
            b.Box(0, rear + .361f, .516f, .024f, roof - .174f, roof - .084f, f.Plate);
            FactoryWindows(b, 0, rear + .388f, roof - .124f, .498f, rail);
            b.Box(0, rear + .376f, .523f, .034f, roof - .098f, roof - .089f, Steel);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .868f;
                b.Box(x, rear, .028f, .214f, .144f, roof - .148f, Steel);
                float lintel = .14f + rail * 2.04f;
                b.Box(s * .899f, rear + .091f, .007f, rail * .69f, .14f, lintel, Dark);
                b.Box(s * .908f, rear + .091f, .006f, rail * .53f, .142f, lintel - .003f, f.Plate);
                b.Box(s * .916f, rear + .091f, .004f, rail * .38f, lintel - rail * .82f, lintel - rail * .26f, Glass);
                b.Box(s * .901f, rear + .091f, .033f, rail * .85f, lintel, lintel + .005f, f.Stripe);
                for (int i = 0; i < 14; i++)
                    b.Box(s * .903f, rear - .172f + i * .012f, .01f, .003f, .166f, roof - .169f, Joint);
                float conduit = roof - .155f;
                b.Tube(V(s * .914f, conduit, rear - .197f), V(s * .914f, conduit, rear + .194f), .012f, .012f, f.Edge, 6);
                b.Tube(V(s * .914f, conduit, rear + .194f), V(s * .914f, .12f, rear + .194f), .012f, .012f, f.Edge, 6);
            }
        }

        private static void FactoryGantry(Forge b, Finish f)
        {
            b.Box(0, .106f, .59f, .05f, .513f, .581f, Joint);
            b.Box(0, .119f, .598f, .055f, .573f, .588f, Steel);
            b.Box(0, .122f, .598f, .056f, .505f, .518f, f.Plate);
            for (int i = -3; i <= 3; i++)
                b.Box(.161f * i, .16f, .009f, .012f, .518f, .574f, Steel);
            b.Box(-.236f, .154f, .109f, .046f, .497f, .597f, f.Plate);
            b.Box(-.236f, .201f, .096f, .006f, .514f, .581f, Dark);
            for (int i = -1; i <= 1; i++)
            {
                float x = -.236f + i * .056f;
                b.Quad(V(x - .031f, .518f, .209f), V(x - .004f, .518f, .209f),
                    V(x + .031f, .577f, .209f), V(x + .004f, .577f, .209f), Warning, Vector3.forward);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(.421f * s, .165f, .056f, .025f, .511f, .565f, f.Carbon);
                b.Box(.421f * s, .191f, .041f, .006f, .521f, .547f, Lamp);
            }
        }

        private void Factory(Design design, Spec d, int faction, int tier, Finish f)
        {
            Forge b = design.Hull;
            Vector2[] shell = Armor(faction);
            bool air = d.Factory == Branch.Air;
            bool naval = d.Factory == Branch.Naval;
            float roof = d.FactoryRoof;
            float rail = ServiceHeight(d);
            if (naval)
            {
                design.Length = 1.16f;
                b.Hull(Chamfer, 0, -.65f, .93f, .35f, -.25f, .18f, Dark, Steel, .08f);
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * .69f;
                    b.Loft(x, Joint, f.Plate, .37f,
                        (-1.044f, -.04f, .211f, .17f), (-.927f, -.061f, .282f, .242f),
                        (.927f, -.061f, .279f, .242f), (1.082f, -.039f, .246f, .202f),
                        (1.153f, -.011f, .193f, .112f));
                    GeuCatwalk(b, x + s * .177f, .214f, .956f, .179f, rail);
                    b.Box(x, .43f, .173f, .59f, .176f, .192f, Joint);
                    for (int j = 0; j < 7; j++)
                    {
                        float z = -.10f + .176f * j;
                        b.Box(x, z, .15f, .076f, .189f, .214f, j == 6 ? f.Stripe : f.Carbon);
                        b.Box(x, z, .08f, .006f, .214f, .217f, j % 2 == 0 ? f.Stripe : Steel);
                        b.Box(x - s * .201f, z, .014f, .054f, .18f, .212f, j % 2 == 0 ? Warning : Dark);
                        b.Tube(V(x + s * .193f, .16f, z), V(x + s * .193f, .215f, z), .017f, .013f, Joint, 6, f.Edge);
                    }
                    b.Shell(x, Steel, f.Plate, .51f,
                        (.166f, -.047f, .188f, .308f), (.26f, -.027f, .172f, .268f),
                        (roof - .047f, .044f, .122f, .156f), (roof, .042f, .104f, .118f));
                    b.Tube(V(x, roof - .034f, .042f), V(x, roof, .042f), .127f, .121f, f.Stripe, 12, Steel);
                    EngineerArm(design, V(x, roof, .042f), s < 0 ? .75f : .54f, f);
                    b.Hull(Chamfer, x, .81f, .088f, .106f, .20f, .314f, f.Plate, f.Edge);
                    FactoryWindows(b, x, .913f, .282f, .068f, rail);
                    b.Post(x, .81f, .302f, .466f, .006f, Steel);
                    b.Post(x, .81f, .463f, .48f, .009f, Lamp);
                }
                ServiceTruss(b, V(-.78f, roof - .16f, -.22f), V(.78f, roof - .16f, -.22f), .12f, 12, f);
            }
            else
            {
                SiteSlab(b, Chamfer, .99f, .99f, .075f);
                b.Hull(Chamfer, 0, -.02f, .96f, .95f, .06f, .14f, f.Plate, Joint, .063f);
                if (air)
                {
                    Runway(b, 0, .26f, .61f, .69f, .222f, f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        b.Loft(s * .72f, Joint, f.Plate, .51f,
                            (-.65f, .178f, .162f, .081f), (-.352f, .214f, .239f, .131f),
                            (.344f, .21f, .213f, .115f), (.726f, .188f, .17f, .091f),
                            (.882f, .153f, .127f, .049f));
                        GeuCatwalk(b, s * .884f, -.027f, .421f, .291f, rail);
                        b.Hull(shell, s * .72f, .32f, .163f, .313f, .30f, .39f, Joint, f.Edge);
                        VentFan(design, V(s * .672f, .427f, .49f), .129f, f);
                        b.Post(s * .786f, -.19f, .16f, .63f, .014f, f.Edge);
                        b.Post(s * .786f, -.19f, .622f, .65f, .018f, Hot);
                    }
                }
                else
                {
                    b.Hull(Chamfer, 0, .39f, .59f, .59f, .122f, .19f, Steel, Dark, .036f);
                    for (int j = 0; j < 10; j++)
                    {
                        float z = -.04f + .098f * j;
                        b.Box(0, z, .42f, .041f, .19f, .203f, j % 2 == 0 ? Steel : Steel.Shade(.80f));
                        for (int s = -1; s <= 1; s += 2)
                            b.Box(s * .363f, z, .049f, .026f, .202f, .209f, j % 2 == 0 ? Warning : Joint, s * 28);
                    }
                    b.Chevrons(0, .81f, .210f, .084f, Warning, 2);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        b.Box(.245f * i, .432f, .034f, .482f, .2f, .207f, Dark);
                        b.Box(.245f * i, .432f, .014f, .48f, .207f, .217f, Steel);
                        b.Box(.245f * i, .915f, .032f, .015f, .194f, .223f, Warning);
                    }
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float x = s * .67f;
                        float high = .246f + tier * .041f;
                        b.Loft(x, Joint, f.Plate, .44f,
                            (-.326f, .186f, .184f, .081f),
                            (.042f, .149f + high * .19f, .222f, high * .39f),
                            (.528f, .131f + high * .19f, .216f, high * .36f),
                            (.753f, .119f + high * .19f, .186f, high * .316f),
                            (.905f, .163f, .138f, .055f));
                        b.Box(s * .478f, .46f, .02f, .389f, .18f, .242f, Steel);
                        b.Box(s * .464f, .46f, .009f, .384f, .24f, .251f, f.Stripe);
                        GeuCatwalk(b, s * .822f, .128f, .62f, .221f, rail);
                        for (int i = 0; i < 3; i++)
                        {
                            float z = .21f + i * .161f;
                            float y = .147f + high * .58f - i * .012f;
                            b.Panel(x, z, .106f, .064f, y, f);
                            b.Box(x - s * .126f, z, .01f, .023f, y - .027f, y - .009f, i == 0 ? Lamp : f.Stripe);
                        }
                        b.Shell(x, Steel, f.Plate, .39f,
                            (.125f, -.071f, .204f, .231f), (.323f, -.066f, .204f, .229f),
                            (roof - .056f, -.116f, .187f, .184f), (roof + .03f, -.156f, .142f, .163f),
                            (roof + .053f, -.17f, .111f, .119f));
                        b.Box(x, .116f, .119f, .021f, .278f, .413f, Joint);
                        for (int j = 0; j < 5; j++)
                            b.Box(x, .151f - .006f * j, .107f, .014f, .306f + j * .023f, .314f + j * .023f, Steel);
                        b.Box(x, .077f, .131f, .023f, roof - .132f, roof - .059f, f.Plate);
                        FactoryWindows(b, x, .102f, roof - .096f, .114f, rail);
                        b.Box(x, -.166f, .057f, .108f, roof + .039f, roof + .059f, f.Stripe);
                        b.Post(x, -.105f, roof + .056f, roof + .087f, .014f, Hot);
                        var door = new Forge();
                        door.Box(0, 0, .211f, .018f, -.152f, .155f, Joint);
                        for (int i = 0; i < 15; i++)
                            door.Box(0, .018f, .203f, .008f, -.148f + i * .02f, -.131f + i * .02f, i == 0 ? Warning : Steel);
                        door.Box(-s * .197f, .027f, .006f, .004f, -.142f, .141f, f.Stripe);
                        FactoryWindows(door, 0, .028f, .077f, .157f, rail);
                        Articulate(design, door, V(s * .214f, .359f, -.041f), Motion.Door, s);
                    }
                    b.Box(0, -.139f, .478f, .067f, .156f, .568f, Dark);
                    b.Loft(0, Joint, f.Plate, .41f,
                        (-.317f, roof - .014f, .601f, .071f), (-.126f, roof - .008f, .641f, .077f),
                        (.036f, .57f, .566f, .052f), (.113f, .552f, .501f, .028f));
                    FactoryGantry(b, f);
                    ServiceTruss(b, V(-.578f, roof + .036f, -.152f), V(.578f, roof + .036f, -.152f), .062f, 11, f);
                }
            }

            float rear = naval ? -.617f : -.551f;
            FactoryHall(b, rear, roof, rail, f);
            for (int side = -1; side <= 1; side += 2)
                ServiceDecks(design, d, b, f, side, .894f, rear - .188f, rear + .182f, .211f, tier);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .598f;
                b.Shell(x, Joint, f.Plate, .56f,
                    (roof - .126f, rear, .225f, .299f), (roof + .014f, rear, .202f, .268f),
                    (roof + .084f, rear - .024f, .179f, .224f), (roof + .108f, rear - .024f, .152f, .197f));
                if (air || (naval && s == 1)) b.Panel(x, rear, .135f, .175f, roof + .113f, f);
                else VentFan(design, V(x, roof + .133f, rear - .025f), .148f, f);
                for (int i = 0; i < tier; i++)
                {
                    float z = rear - .215f + i * .173f;
                    if (faction == 0 || faction == 3)
                        CoolingStack(b, s * .826f, z, roof + .14f + .076f * i + (faction == 3 ? .17f : 0), .076f, f);
                    else
                        b.Hull(shell, s * .819f, z, .108f, .185f, .29f, roof + .25f + .136f * i,
                            f.Plate, f.Stripe, .42f, s * (faction == 1 ? 32 : -12));
                }
                if (tier >= 2)
                {
                    float height = tier == 3 ? .97f : .773f;
                    b.Hull(shell, s * .837f, .138f, .091f, .131f, .115f, height, Joint, f.Stripe, .16f);
                    b.Hull(shell, s * .837f, .136f, .103f, .096f, height - .039f, height + .033f, f.Plate, f.Edge);
                    b.Box(s * .834f, .18f, .034f, .012f, height + .032f, height + .043f, Lamp);
                    if (tier == 3)
                        ServiceTruss(b, V(s * .837f, height - .025f, .199f), V(s * .67f, .37f, .672f), .086f, 7, f);
                }
            }

            // Iskur's open span and control tower replace the standard gantry.
            if (faction != 2) FactoryFacade(b, d.Factory, faction, tier, roof, rear, rail, f);
            if (d.HQ)
            {
                float cap = roof + .28f + .08f * tier;
                b.Shell(0, f.Plate, Steel, .47f,
                    (roof + .028f, rear, .306f, .241f), (roof + .123f, rear, .235f, .183f),
                    (cap - .159f, rear - .047f, .173f, .128f), (cap - .098f, rear, .267f, .163f));
                b.Hull(Chamfer, 0, rear, .343f, .173f, cap - .135f, cap, Joint, f.Plate, .14f);
                FactoryWindows(b, 0, rear + .173f, cap - .052f, .265f, rail);
                FactoryWindows(b, 0, rear + .172f, cap - .102f, .265f, rail);
                ScannerHead(design, V(0, cap, rear), .347f, f, tier == 3);
            }
            else
            {
                b.Hull(Chamfer, 0, rear, .15f, .204f, roof + .064f, roof + .092f, Steel, Joint, .097f);
                b.Chevrons(0, rear + .119f, roof + .094f, .113f, f.Core, tier);
                for (int side = -1; side <= 1; side += 2)
                    SiteBus(b, f, V(side * .279f, roof + .066f, rear - .183f),
                        V(side * .281f, roof + .156f, rear + .125f), Vector3.up, .093f, .58f);
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Box(s * .189f, rear, .012f, .162f, roof + .067f, roof + .078f, Steel);
                    b.Box(s * .286f, rear + .174f, .062f, .014f, roof + .031f, roof + .051f, f.Stripe);
                }
                if (d.Support)
                    for (int s = -1; s <= 1; s += 2)
                        b.Panel(s * .236f, rear - .03f, .066f, .15f, roof + .072f, f);
            }
        }

        private static void FactoryFacade(Forge b, Branch branch, int faction, int tier, float roof, float rear, float rail, Finish f)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float z = branch == Branch.Naval ? .58f : .41f;
                float horizon = branch == Branch.Naval ? 1.073f : branch == Branch.Air ? .948f : .861f;
                float rim = branch == Branch.Naval ? .914f : .828f;
                if (faction == 0)
                {
                    Vector3 foot = V(s * rim, .181f, horizon);
                    Vector3 knuckle = V(s * .947f, roof + .16f, z - .073f);
                    b.Hull(Chamfer, foot.x, horizon - .02f, .131f, .107f, .086f, .29f, f.Plate, f.Stripe);
                    SiteBus(b, f, foot, knuckle, Vector3.up, .104f, 1.21f);
                    SiteBus(b, f, V(s * .697f, roof + .022f, rear + .177f), knuckle, Vector3.up, .132f, .92f);
                }
                b.Hull(Chamfer, s * .273f, rear - .285f, .182f, .071f, roof - .114f, roof + .027f, Steel, f.Plate);
                b.Box(s * .274f, rear - .292f, .144f, .034f, roof + .021f, roof + .035f, Joint);
                for (int i = 0; i < 5; i++)
                    b.Box(s * (.175f + i * .049f), rear - .29f, .014f, .027f, roof + .03f, roof + .057f, f.Edge);
            }
            if (branch == Branch.Air)
            {
                float top = roof + tier * .154f + .164f;
                b.Shell(-.62f, Steel, f.Plate, .43f,
                    (roof, rear, .115f, .123f), (roof + .114f, rear, .083f, .082f),
                    (top - .103f, rear - .021f, .056f, .064f), (top - .017f, rear, .128f, .107f));
                b.Shell(-.62f, Glass, Glass, .46f,
                    (top - .026f, rear, .13f, .109f), (top + rail, rear, .157f, .125f));
                b.Hull(Chamfer, -.62f, rear, .165f, .136f, top + rail * .85f, top + rail + .017f, Joint, f.Plate);
                b.Box(-.618f, rear + .129f, .109f, .009f, top + rail, top + rail + .009f, f.Stripe);
                b.Post(-.625f, rear, top + rail, top + .296f, .006f, Steel);
                b.Post(-.625f, rear, top + .293f, top + .31f, .008f, Hot);
            }
            if (tier >= 2)
            {
                float lintel = .422f + tier * .161f;
                ServiceTruss(b, V(-.834f, lintel, .141f), V(.834f, lintel, .141f), .11f, 14, f);
                b.Box(0, .141f, .717f, .025f, lintel - .019f, lintel + .011f, f.Plate);
                b.Box(0, .164f, .224f, .016f, lintel + .008f, lintel + .045f, f.Stripe);
                for (int i = -1; i <= 1; i++)
                    b.Box(i * .133f, .182f, .023f, .007f, lintel + .016f, lintel + .034f, f.Core);
                for (int s = -1; s <= 1; s += 2)
                    SiteBus(b, f, V(s * .803f, lintel + .087f, .141f), V(s * .126f, lintel + .171f, .139f),
                        Vector3.up, .071f);
            }
        }

        private void ScannerHead(Design design, Vector3 pivot, float size, Finish f, bool circle)
        {
            var head = new Forge();
            head.Hull(Circle8, 0, 0, .49f * size, .49f * size, -.059f, .059f, Joint, f.Edge, .12f);
            if (circle)
            {
                head.Tube(V(0, .04f, 0), V(0, .123f, 0), .39f * size, .419f * size, f.Plate, 8, f.Carbon);
                head.Tube(V(0, .117f, 0), V(0, .285f, 0), .26f * size, .064f * size, f.Conduit, 8, f.Core);
                int sectors = f.Faction switch { 1 => 4, 2 => 3, 3 => 7, _ => 6 };
                for (int i = 0; i < sectors; i++)
                {
                    float a = i * 360f / sectors, x = Mathf.Sin(a * Mathf.Deg2Rad), z = Mathf.Cos(a * Mathf.Deg2Rad);
                    Vector3 arm = V(x, 0, z) * size;
                    Vector3 tip = arm * .81f + Vector3.up * .188f;
                    if (f.Faction == 2)
                    {
                        Vector3 end = tip + arm * .33f + Vector3.up * .081f;
                        IskurFork(head, f, V(z, 0, -x) * size * .34f, end,
                            V(-z, 0, x) * size * .34f, size * .139f);
                        continue;
                    }
                    if (f.Faction == 3)
                    {
                        // Curved receiver sections meet at dark expansion joints.
                        Vector3 radial = arm * .727f;
                        Vector3 span = V(z, 0, -x) * (.328f * size);
                        Vector3 center = radial + Vector3.up * .177f;
                        head.Tube(arm * .29f + Vector3.up * .073f, center, .088f * size, .057f * size, Joint);
                        head.Rib(center - span, center + arm * .183f, center + span,
                            .122f * size, .096f * size, f, BroodTeal, blunt: .72f);
                        head.Post(center.x - span.x, center.z - span.z, .177f - size * .078f,
                            .177f + size * .078f, .08f * size, f.Carbon);
                        continue;
                    }
                    SiteBus(head, f, arm * .311f + Vector3.up * .093f, tip, Vector3.up, size * .149f, 1.07f);
                    if (f.Faction == 1)
                    {
                        head.Hull(Chamfer, tip.x, tip.z, .342f * size, .131f * size, .123f, .237f, Joint, f.Plate, .12f, a);
                        head.Box(tip.x, tip.z, .273f * size, .036f * size, .236f, .245f, f.Edge, a);
                        continue;
                    }
                    head.Hull(Chamfer, tip.x, tip.z, .31f * size, .143f * size, .144f,
                        i % 2 == 0 ? .233f : .216f, i % 2 == 0 ? f.Edge : f.Stripe, f.Carbon, .145f, a);
                    head.Box(tip.x, tip.z, .226f * size, .056f * size, .212f,
                        i % 2 == 0 ? .244f : .224f, f.Core, a);
                }
            }
            else
            {
                head.Post(0, 0, .04f, .285f, size * .114f, f.Carbon);
                head.Hull(Pierced, 0, 0, .18f * size, .219f * size, .147f, .481f, f.Plate, f.Stripe, .33f);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 inner = V(s * size * .116f, .178f, .034f);
                    Vector3 tip = V(s * size * .958f, .337f, -.106f * size);
                    if (f.Faction == 1)
                    {
                        // A folded backplane carries a row of replaceable antenna panels.
                        Vector3 root = V(s * .144f * size, .417f, 0);
                        Vector3 end = V(s * .97f * size, .417f, -.19f * size);
                        head.Tube(inner, Vector3.Lerp(root, end, .67f), size * .056f, size * .037f, Steel, 6);
                        head.Tube(root, end, .069f * size, .069f * size, Joint, 6, f.Edge);
                        for (int j = 0; j < 5; j++)
                        {
                            Vector3 panel = Vector3.Lerp(root, end, .1f + .2f * j);
                            head.Box(panel.x, panel.z + size * .073f, .081f * size, .041f * size,
                                panel.y - size * .105f, panel.y + size * .105f, j == 4 ? f.Edge : f.Plate, s * 13);
                        }
                        continue;
                    }
                    if (f.Faction == 2)
                    {
                        Vector3 crown = V(0, .46f, 0);
                        IskurFork(head, f, inner, tip + V(.17f * s, .137f, 0) * size, crown, size * .101f, Vector3.forward);
                        continue;
                    }
                    if (f.Faction == 3)
                    {
                        Vector3 root = V(s * size * .091f, .387f, 0);
                        head.Rib(root, (root + tip) * .5f + Vector3.forward * size * .23f, tip,
                            size * .143f, size * .093f, f, BroodTeal, Vector3.forward, .65f);
                        head.Tube(inner, tip, size * .056f, size * .037f, Joint, 8, f.Edge);
                        continue;
                    }
                    SiteBus(head, f, inner, tip, Vector3.forward, .21f * size, .51f);
                    SiteBus(head, f, inner + Vector3.up * .198f, tip + Vector3.up * .157f, Vector3.up, .153f * size, .53f);
                    head.Tube(V(0, .048f, 0), inner, .033f, .021f, f.Edge, 6);
                    head.Tube(tip, tip + Vector3.up * .161f, .062f * size, .051f * size, f.Stripe, 5, f.Core);
                }
            }
            Articulate(design, head, pivot, Motion.Sweep);
        }

        private void ArrayTower(Design design, Spec d, int tier, int braces, Vector2[] shell, Finish f)
        {
            Forge b = design.Hull;
            Role role = d.Role;
            bool omni = role == Role.Omni;
            bool veil = role == Role.Stealth;
            float height = role == Role.Radar ? 1.44f + tier * .35f : 1.03f + tier * .21f;
            b.Shell(0, f.Plate, Steel, .63f,
                (.08f, 0, .591f, .583f), (.183f, 0, .581f, .572f),
                (.331f, 0, .419f, .427f), (.402f, 0, .389f, .386f));
            b.Hull(Circle8, 0, 0, .408f, .408f, .32f, .53f, Steel, Joint, .16f);
            b.Tube(V(0, .43f, 0), V(0, height, 0), .079f, .048f, Steel, 10);
            for (int i = 0; i < braces; i++)
            {
                float a = i * 360f / braces;
                float x = Mathf.Sin(a * Mathf.Deg2Rad), z = Mathf.Cos(a * Mathf.Deg2Rad);
                b.Hull(shell, x * .59f, z * .59f, .128f, .178f, .124f, .42f, Steel, f.Plate, .12f, a);
                Vector3 foot = V(x * .59f, .31f, z * .59f);
                Vector3 cap = V(x * .118f, height - .088f, z * .118f);
                Vector3 breakPoint = Vector3.Lerp(foot, cap, shell == Wedge ? .35f : .59f)
                    + V(x, 0, z) * (shell == Pierced ? .185f : .074f);
                SiteBus(b, f, foot, breakPoint, V(x, 0, z), .084f, .62f);
                SiteBus(b, f, breakPoint, cap, V(x, 0, z), .055f, .82f);
                Vector3 tangent = V(z, 0, -x) * .063f;
                b.Tube(foot + tangent, cap + tangent * .4f, .012f, .008f, f.Stripe, 5);
                // Alternating braces preserve the open lattice between the
                // central column and the outer legs, even at the top tier.
                for (int j = 0; j < 4; j++)
                {
                    Vector3 joint = j <= 2 ? Vector3.Lerp(foot, breakPoint, j * .5f)
                        : Vector3.Lerp(breakPoint, cap, .5f);
                    float y = joint.y + (j % 2 == 0 ? .13f : -.13f);
                    b.Tube(joint, V(0, y, 0), .011f, .012f, Steel, 4);
                }
                if (tier > 1)
                {
                    float high = (veil ? .90f : .36f) + .177f * tier;
                    b.Hull(shell, x * .611f, z * .611f, .077f, .079f, .31f, high, f.Plate, f.Stripe, .27f, a);
                    b.Post(x * .611f, z * .611f, high - .036f, high + .041f, .017f, Hot);
                }
            }
            ServiceGallery(b, d, height - .193f, .306f);
            for (int i = 0; i < tier; i++)
            {
                float h = height - .155f - .168f * i;
                b.Hull(Circle12, 0, 0, .201f + i * .048f, .201f + i * .048f, h, h + .05f, f.Stripe, Steel);
            }
            if (tier == 4) Spires(design, shell, f, 3, 1.535f);
            if (role == Role.Radar || omni)
                ScannerHead(design, V(0, height, 0), .59f + .098f * tier, f, omni);
            else
            {
                var crown = new Forge();
                crown.Hull(Circle8, 0, 0, .28f, .28f, -.07f, .131f, Joint, f.Stripe);
                int blades = veil ? 5 : 3;
                for (int i = 0; i < blades; i++)
                {
                    float a = i * 360f / blades;
                    float x = Mathf.Sin(a * Mathf.Deg2Rad), z = Mathf.Cos(a * Mathf.Deg2Rad);
                    crown.Tube(V(0, 0, 0), V(x * .48f, .23f, z * .48f), .068f, .04f, Steel, 6);
                    crown.Hull(shell, x * .47f, z * .47f, .136f, .147f, -.057f, veil ? .388f : .667f, f.Plate, f.Stripe, .32f, a + 16);
                    SiteBus(crown, f, V(x * .559f, .072f, z * .559f),
                        V(x * .696f - .21f * z, veil ? .39f : .614f, z * .696f + .21f * x),
                        V(x, 0, z), .098f, .71f);
                }
                Articulate(design, crown, V(0, height, 0), Motion.Beacon);
            }
        }

        private void ArrayDome(Design design, Role role, int tier, int braces, Vector2[] shell, Finish f)
        {
            Forge b = design.Hull;
            bool shield = role == Role.Shield;
            float h = shield ? .33f + .21f * tier : .25f + .123f * tier;
            b.Shell(0, Joint, f.Plate, 1,
                (.09f, 0, .694f, .694f), (.202f, 0, .707f, .707f),
                (.284f, 0, .601f, .601f), (h, 0, .43f, .43f),
                (h + .092f, 0, .317f, .317f), (h + .115f, 0, .183f, .183f));
            b.Tube(V(0, h - .059f, 0), V(0, h - .027f, 0), .504f, .479f, f.Stripe, 16, Steel);
            for (int i = 0; i < braces; i++)
            {
                float a = 360f * i / braces;
                float x = Mathf.Sin(a * Mathf.Deg2Rad), z = Mathf.Cos(a * Mathf.Deg2Rad);
                if (tier == 3)
                {
                    b.Hull(shell, x * .80f, z * .80f, .122f, .136f, .182f, h + .258f, f.Plate, f.Stripe, .24f, a);
                    b.Tube(V(x * .797f, h + .227f, z * .797f), V(x * .72f, h + .516f, z * .72f), .057f, .031f, f.Edge, 6, Lamp);
                }
                b.Hull(shell, x * .616f, z * .616f, .154f, .136f, .195f, h + .114f, Steel, f.Plate, .17f, a);
                SiteBus(b, f, V(x * .779f, .24f, z * .779f), V(x * .605f, h + .127f, z * .605f),
                    V(x, 0, z), .109f, .71f);
                if (!shield) continue;
                SiteBus(b, f, V(x * .605f, h + .122f, z * .605f), V(x * .176f, h + .26f, z * .176f),
                    Vector3.up, .082f, .59f);
            }
            if (shield)
            {
                b.Tube(V(0, h, 0), V(0, h + .31f, 0), .259f, .18f, f.Conduit, 12, f.Core);
                ScannerHead(design, V(0, h + .33f, 0), tier == 3 ? .614f : .436f, f, true);
            }
            else
            {
                float mast = tier == 1 ? .384f : .648f;
                b.Post(0, 0, h, h + mast, .091f, Steel);
                b.Hull(shell, 0, 0, .185f, .185f, h + .128f, h + mast - .126f, f.Plate, f.Stripe, .24f);
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = .789f * s;
                    float prow = shell == Wedge ? .967f : shell == Pierced ? .77f : shell == Chamfer ? .628f : .552f;
                    float tail = shell == Carapace ? -.944f : shell == Chamfer ? -.694f : -.53f;
                    b.Loft(x, Joint, f.Plate, .59f,
                        (tail, -.038f, .13f, .19f), (-.396f, -.015f, .22f, .292f),
                        (.11f, -.012f, .204f, .313f), (.418f, -.023f, .162f, .254f),
                        (prow, .014f, .043f, .126f));
                    b.Hull(shell, x, -.103f, .155f, .366f, .189f, .318f, Steel, f.Stripe, .158f, s * 12);
                    SiteBus(b, f, V(x, .311f, -.278f), V(x + s * .077f, .339f, .147f), Vector3.up, .085f);
                }
                ScannerHead(design, V(0, h + mast, 0), .362f + tier * .131f, f, tier == 2);
            }
        }

        private static void Spires(Design design, Vector2[] shell, Finish f, int count, float height)
        {
            Forge b = design.Hull;
            for (int i = 0; i < count; i++)
            {
                float a = 360f * i / count;
                float x = Mathf.Sin(a * Mathf.Deg2Rad), z = Mathf.Cos(a * Mathf.Deg2Rad);
                b.Hull(shell, x * .818f, z * .818f, .149f, .17f, .058f, height, f.Plate, f.Stripe, .24f, a);
                b.Hull(shell, x * .818f, z * .818f, .098f, .109f, height - .037f, height + .258f, f.Carbon, f.Core, .39f, a);
                for (int j = 1; j < 5; j++)
                {
                    float y = height * (.21f + j * .145f);
                    b.Box(x * .965f, z * .965f, .097f, .027f, y, y + .041f, j == 4 ? f.Core : f.Carbon, a);
                }
            }
        }

        private void StorageYard(Design design, Spec d, Vector2[] shell, Finish f)
        {
            Forge b = design.Hull;
            bool mass = d.Role == Role.MassStorage;
            bool tidal = d.Layer == Layer.Sub;
            int count = tidal ? 6 : mass ? 4 : 3;
            for (int i = 0; i < count; i++)
            {
                float a = (i + .5f) * 360 / count;
                float x = Mathf.Sin(a * Mathf.Deg2Rad) * .533f, z = Mathf.Cos(a * Mathf.Deg2Rad) * .533f;
                float w = tidal ? .216f : .301f;
                float h = tidal ? .406f : mass ? .524f : .74f;
                float angle = mass ? 0 : a;
                b.Hull(shell, x, z, w + .026f, w + .026f, .053f, .23f, Steel, f.Plate, .11f, angle);
                b.Shell(x, f.Plate, Steel, mass ? .32f : 1,
                    (.173f, z, .782f * w, .782f * w), (.248f, z, .916f * w, .916f * w),
                    (h - .045f, z, .916f * w, .916f * w), (h + .011f, z, .848f * w, .848f * w),
                    (h + .051f, z, .661f * w, .661f * w), (h + .079f, z, .392f * w, .392f * w));
                for (int j = 0; j < 3; j++)
                {
                    float y = .235f + (h - .26f) * j * .444f;
                    b.Hull(mass ? Chamfer : Circle12, x, z, w, w, y, y + .019f, j == 2 ? f.Stripe : Joint, Steel, .031f, angle);
                }
                if (mass)
                {
                    b.Hull(Chamfer, x, z, .187f, .163f, h + .041f, h + .115f, f.Edge, f.Carbon);
                    b.Chevrons(x, z + .063f, h + .118f, .122f, f.Core);
                }
                else b.Tube(V(x, h + .066f, z), V(x, h + .1f, z), w * .47f, w * .424f, f.Carbon, 10, f.Core);
                Vector3 radial = V(x, 0, z).normalized;
                Vector3 upper = V(x, h + .06f, z) + radial * (.66f * w);
                SiteBus(b, f, V(x, .205f, z) + radial * w, upper, radial, .107f, .79f);
                if (!mass)
                    SiteBus(b, f, upper, V(x, h + .103f, z), Vector3.up, .084f, .61f);
                var elbow = V(x * .364f, h + .101f, z * .364f);
                b.Tube(V(x, h + .088f, z), elbow, .021f, .021f, f.Edge, 6);
                b.Tube(elbow, V(x * .241f, .228f, z * .241f), .021f, .022f, Steel, 6);
            }
            float top = tidal ? .719f : .895f;
            b.Hull(Circle8, 0, 0, .17f, .17f, .11f, top, f.Plate, Steel);
            VentFan(design, V(0, top + .056f, 0), tidal ? .405f : .209f, f);
        }

        private void LandingPad(Design design, int tier, Vector2[] shell, Finish f)
        {
            Forge b = design.Hull;
            if (tier == 1) Runway(b, 0, 0, .713f, .833f, .213f, f);
            else
            {
                b.Shell(0, f.Plate, Steel, .41f,
                    (.12f, -.706f, .254f, .211f), (.289f, -.721f, .221f, .179f),
                    (.667f, -.762f, .131f, .147f), (.807f, -.728f, .279f, .203f));
                b.Shell(0, Glass, f.Plate, .42f,
                    (.788f, -.716f, .264f, .188f), (.935f, -.689f, .344f, .233f),
                    (.963f, -.691f, .366f, .251f), (1.012f, -.706f, .297f, .187f));
                b.Box(0, -.467f, .264f, .033f, .944f, .959f, f.Stripe);
                for (int i = -2; i <= 2; i++)
                    b.Tube(V(i * .084f, .794f, -.527f), V(i * .104f, .952f, -.452f), .008f, .008f, Steel, 4);
                ScannerHead(design, V(0, 1.039f, -.706f), .237f, f, false);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                if (tier == 2) Runway(b, s * .324f, .052f, .321f, .806f, .248f, f);
                b.Hull(shell, s * .697f, -.184f, .182f, .537f, .103f, .397f, f.Plate, f.Stripe);
                Vector3 guide = V(s * .786f, .573f, .168f);
                if (f.Faction == 0)
                {
                    SiteBus(b, f, V(s * .677f, .387f, -.283f), guide, Vector3.up, .133f);
                    SiteBus(b, f, guide, V(s * .802f, .163f, .74f), Vector3.up, .087f, .67f);
                    // A covered service trench alongside the touchdown lane.
                    b.Hull(Chamfer, s * .937f, .371f, .183f, .616f, -.108f, .251f, Joint, f.Plate);
                    b.Panel(s * .954f, .385f, .108f, .375f, .255f, f);
                    if (tier == 2)
                        GeuCase(b, f, s * 1.047f, -.496f, .031f, .208f, .331f, .373f);
                }
                else if (f.Faction == 1 && tier == 1)
                {
                    // Shield the air intakes from wash off the landing deck.
                    b.Hull(Chamfer, s * .929f, 0, .189f, .624f, -.09f, .25f, Joint, f.Plate);
                    BrigadeCooler(b, f, s, V(.894f, .259f, .633f), V(1.018f, .411f, -.591f), .169f);
                }
                else if (f.Faction == 2 && tier == 1)
                {
                    // A low triangular perimeter leaves a gap under each light rail.
                    IskurFork(b, f, V(s * .675f, .124f, .736f), V(s * 1.348f, .093f, .64f),
                        V(s * .794f, .288f, -.32f), .133f);
                    b.Post(s * 1.268f, .63f, -.128f, .092f, .068f, Joint);
                }
                b.Hull(Chamfer, s * .69f, -.495f, .151f, .158f, .354f, .57f, Steel, f.Plate);
                if (s > 0) VentFan(design, V(.69f, .64f, -.495f), .141f, f);
                else
                {
                    b.Post(-.69f, -.495f, .568f, .812f, .036f, f.Edge);
                    b.Post(-.69f, -.495f, .809f, .877f, .048f, Lamp);
                }
            }
        }

        private void RepairStation(Design design, int tier, Vector2[] shell, Finish f)
        {
            Forge b = design.Hull;
            b.Hull(Circle8, 0, 0, .716f, .716f, .10f, .351f, Steel, f.Stripe);
            b.Hull(shell, 0, 0, .529f, .529f, .307f, .59f, f.Plate, Joint, .157f);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Shell(s * .429f, Steel, f.Plate, .51f,
                    (.186f, 0, .218f, .364f), (.407f, 0, .251f, .401f),
                    (.621f, -.052f, .214f, .324f), (.678f, -.058f, .16f, .278f));
                b.Hull(Circle8, s * .429f, 0, .176f, .176f, .64f, .756f, Joint, Steel);
                EngineerArm(design, V(s * .429f, .788f, .004f), .71f + s * .068f, f);
                SiteBus(b, f, V(s * .401f, .137f, .645f), V(s * .395f, .64f, .207f),
                    Vector3.up, .156f);
                SiteBus(b, f, V(s * .395f, .639f, .207f), V(s * .337f, .701f, .123f),
                    Vector3.up, .095f);
                CoolingStack(b, s * .334f, -.526f, tier == 3 ? 1.159f : .864f, .109f, f);
            }
            VentFan(design, V(0, .687f, -.122f), .168f, f);
            if (tier == 3)
            {
                ServiceTruss(b, V(-.362f, .87f, -.529f), V(.362f, .87f, -.529f), .118f, 6, f);
                b.Hull(shell, 0, -.489f, .159f, .117f, .911f, 1.112f, Steel, f.Stripe);
                EngineerArm(design, V(0, 1.136f, -.50f), 1.044f, f);
            }
        }

        private void ResourceWorks(Design design, Vector2[] shell, Finish f, int tier, Spec d)
        {
            Forge b = design.Hull;
            bool fab = d.Role == Role.Fabricator;
            float height = .57f + tier * .214f;
            if (fab)
            {
                b.Hull(shell, 0, 0, .73f, .65f, .10f, .36f, f.Plate, Steel);
                b.Hull(Chamfer, 0, 0, .386f, .486f, .28f, .512f, Joint, f.Conduit);
                b.Hull(Chamfer, 0, 0, .308f, .398f, .509f, .547f, Steel, Joint, .055f);
                for (int i = -3; i <= 3; i++)
                    b.Box(0, .094f * i, .248f, .021f, .546f, .557f, i % 2 == 0 ? f.Core : f.Carbon);
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * .516f;
                    b.Hull(shell, x, 0, .226f, .498f, .131f, height - .22f, Joint, f.Stripe);
                    b.Shell(x, f.Plate, Steel, .481f,
                        (height - .318f, -.036f, .194f, .423f), (height - .188f, -.086f, .186f, .387f),
                        (height - .044f, -.11f, .154f, .307f), (height, -.124f, .123f, .256f));
                    CoolingStack(b, x, -.46f, height + tier * .115f, .102f, f);
                    b.Post(x, .282f, height - .34f, height + .14f, .024f, Steel);
                    b.Post(x, .282f, height + .13f, height + .16f, .022f, Hot);
                    b.Box(x, -.107f, .134f, .24f, height - .012f, height + .009f, Joint);
                    GeuCatwalk(b, x + s * .124f, -.336f, .12f, height + .009f, ServiceHeight(d));
                    SiteBus(b, f, V(x, height - .133f, .242f), V(x, height + .053f, -.269f), Vector3.up, .124f);
                    SiteBus(b, f, V(x, height - .124f, .249f), V(s * .29f, height + .183f, .272f),
                        Vector3.forward, .093f);
                }
                ServiceTruss(b, V(-.513f, height - .148f, -.011f), V(.513f, height - .148f, -.011f), .116f, 8, f);
                // The press bed stays at .557 on both tiers. Extend the piston
                // into the taller housing while keeping the same working stroke.
                const float ram = .557f + .047f + .188f;
                b.Tube(V(0, height - .171f, 0), V(0, height - .039f, 0), .176f, .189f, Steel, 10, Joint);
                var press = new Forge();
                press.Hull(Chamfer, 0, 0, .272f, .269f, -.188f, -.046f, f.Stripe, Steel, .143f);
                press.Box(0, .223f, .178f, .038f, -.181f, -.136f, f.Core);
                press.Tube(V(0, -.094f, 0), V(0, height - ram + .014f, 0), .156f, .125f, Dark, 10, Warning);
                Articulate(design, press, V(0, ram, 0), Motion.Pulse);
                VentFan(design, V(0, height + .097f, -.015f), .203f, f);
                if (tier == 3) Spires(design, shell, f, 2, .617f);
                return;
            }
            b.Shell(0, Joint, f.Plate, 1,
                (.094f, 0, .666f, .666f), (.175f, 0, .635f, .635f),
                (.278f, 0, .434f, .434f), (.404f, 0, .342f, .342f),
                (height - .111f, 0, .316f, .316f));
            for (int i = 0; i < tier + 1; i++)
            {
                float y = .333f + i * .175f;
                b.Tube(V(0, y, 0), V(0, y + .033f, 0), .399f, .392f, i == tier ? f.Core : f.Conduit, 16, Steel);
                b.Tube(V(0, y + .034f, 0), V(0, y + .059f, 0), .36f, .351f, Joint, 16, Joint);
            }
            int legs = FoundationSides(shell);
            for (int i = 0; i < legs; i++)
            {
                float angle = 360f * i / legs;
                float x = Mathf.Sin(angle * Mathf.Deg2Rad), z = Mathf.Cos(angle * Mathf.Deg2Rad);
                float shoulder = .352f + tier * .094f;
                b.Hull(shell, x * .616f, z * .616f, .122f, .188f, .118f, shoulder, Steel, f.Plate, .226f, angle);
                Vector3 service = V(z, 0, -x) * .105f;
                Vector3 outlet = V(x * .615f, shoulder - .082f, z * .615f) - service;
                b.Tube(outlet, outlet + service, .021f, .021f, Warning, 5);
                b.Tube(outlet, V(x * .711f, .152f, z * .711f) - service, .023f, .021f, f.Stripe, 5);
                Vector3 slant = V(z, 0, -x) * (shell == Wedge ? .242f : shell == Pierced ? .105f : .032f);
                Vector3 brace = V(x * .714f, shoulder - .077f, z * .714f);
                Vector3 elbow = V(x * .747f, height - .098f, z * .747f) + slant;
                SiteBus(b, f, brace, elbow, V(x, 0, z), .112f, .811f);
                SiteBus(b, f, elbow, V(x * .448f, height + .147f, z * .448f) + slant, Vector3.up, .093f,
                    shell == Carapace ? 1.04f : .45f);
                Vector3 baseNode = V(x * .588f, shoulder - .09f, z * .588f);
                Vector3 joint = V(x * .336f, height + .025f, z * .336f);
                b.Tube(baseNode, joint, .042f, .037f, f.Edge, 8);
                b.Tube(baseNode, Vector3.Lerp(baseNode, joint, .659f), .074f, .066f, f.Plate, 8, f.Edge);
                b.Tube(Vector3.Lerp(baseNode, joint, .59f), Vector3.Lerp(baseNode, joint, .662f), .076f, .075f, Joint, 8, f.Stripe);
                b.Tube(joint - V(z, 0, -x) * .086f, joint + V(z, 0, -x) * .086f, .055f, .055f, Steel, 8, Warning);
                if (tier >= 2)
                {
                    Vector3 axis = V(z, 0, -x) * .104f;
                    b.Tube(baseNode + axis, joint + axis, .027f, .021f, f.Stripe, 6);
                    b.Tube(joint + axis, joint, .029f, .029f, f.Edge, 6);
                }
            }
            b.Hull(Circle12, 0, 0, .407f, .407f, height - .194f, height, f.Plate, f.Stripe, .074f);
            ServiceGallery(b, d, height - .086f, .459f);
            b.Hull(Circle12, 0, 0, .318f, .318f, height - .037f, height + .041f, Steel, Dark, .053f);
            var drill = new Forge();
            drill.Tube(V(0, -.094f, 0), V(0, .093f, 0), .236f, .228f, Joint, 12, f.Plate);
            drill.Tube(V(0, .082f, 0), V(0, .171f, 0), .131f, .10f, f.Carbon, 8, f.Core);
            drill.Tube(V(0, .152f, 0), V(0, .293f, 0), .076f, .039f, f.Conduit, 6, f.Core);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45;
                drill.Box(Mathf.Sin(a * Mathf.Deg2Rad) * .186f, Mathf.Cos(a * Mathf.Deg2Rad) * .186f,
                    .043f, .067f, .076f, .149f, i % 2 == 0 ? f.Core : f.Carbon, a - 19);
            }
            Articulate(design, drill, V(0, height + .097f, 0), Motion.Fan);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = .462f * s;
                b.Hull(Chamfer, x, .419f, .123f, .125f, .151f, .428f, Steel, Warning);
                b.Tube(V(x, .421f, .419f), V(x, height - .154f, .412f), .048f, .046f, f.Edge, 6);
                b.Tube(V(x, height - .154f, .412f), V(.22f * s, height - .122f, .242f), .045f, .041f, Warning, 6);
                b.Post(x, .419f, height - .184f, height - .107f, .063f, Joint);
            }
            if (tier == 3)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    CoolingStack(b, s * .452f, -.477f, 1.023f, .084f, f);
                    b.Tube(V(s * .456f, .75f, -.477f), V(s * .232f, .85f, -.208f), .066f, .03f, f.Stripe, 8);
                }
            }
        }

        private static void HeatExchanger(Forge b, float angle, float radius, float height, Finish f)
        {
            float dx = Mathf.Sin(angle * Mathf.Deg2Rad), dz = Mathf.Cos(angle * Mathf.Deg2Rad);
            void Bank(float offset, float width, float depth, float bottom, float top, Alloy material)
            {
                float r = radius + offset;
                b.Box(dx * r, dz * r, width, depth, bottom, top, material, angle);
            }

            Bank(0, .133f, .098f, .103f, height, f.Plate);
            Bank(.092f, .112f, .018f, .223f, height - .05f, Dark);
            Bank(0, .137f, .104f, height - .012f, height + .009f, Joint);
            Bank(.074f, .099f, .015f, height + .008f, height + .016f, f.Stripe);
            int fins = Mathf.Clamp(Mathf.RoundToInt((height - .25f) / .048f), 4, 9);
            for (int i = 0; i < fins; i++)
            {
                float y = Mathf.Lerp(.23f, height - .067f, (i + .5f) / fins);
                Bank(.113f, .105f, .025f, y, y + .013f, Steel);
            }
        }

        private void PowerWorks(Design design, Vector2[] shell, Finish f, int tier, Spec d)
        {
            Forge b = design.Hull;
            bool hydro = d.Role == Role.Hydro, reactor = d.Role == Role.Reactor;
            if (hydro)
            {
                b.Hull(shell, 0, 0, .74f, .77f, .108f, .286f, f.Plate, Joint);
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = .435f * s;
                    b.Shell(x, Steel, f.Plate, .68f,
                        (.179f, .14f, .359f, .471f), (.295f, .14f, .371f, .449f),
                        (.524f, .16f, .281f, .313f), (.592f, .162f, .294f, .305f));
                    VentFan(design, V(x, .667f, .16f), .31f, f);
                    CoolingStack(b, x, -.51f, .99f + s * .135f, .142f, f);
                    b.Tube(V(x, .474f, -.415f), V(x, .28f, -.097f), .089f, .071f, f.Edge, 10);
                    HeatExchanger(b, s * 34, .711f, .476f, f);
                }
                ServiceTruss(b, V(-.49f, .657f, -.48f), V(.49f, .657f, -.48f), .122f, 8, f);
                b.Hull(Chamfer, 0, -.43f, .243f, .192f, .194f, .68f, f.Plate, f.Edge);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 bend = V(s * .123f, .886f, -.092f);
                    SiteBus(b, f, V(s * .14f, .625f, -.443f), bend, Vector3.up, .118f);
                    SiteBus(b, f, bend, V(s * .141f, .362f, .592f), Vector3.up, .079f);
                }
                return;
            }
            float h = reactor ? 1.43f : .541f + .205f * tier;
            float core = reactor ? .374f : .241f + tier * .037f;
            b.Hull(Chamfer, 0, 0, .636f, .636f, .102f, .237f, Joint, Steel, .072f);
            b.Hull(Chamfer, 0, 0, .566f, .566f, .229f, .366f, f.Plate, Joint, .154f);
            b.Hull(Circle12, 0, 0, core + .13f, core + .13f, .27f, .437f, Joint, Steel);
            b.Shell(0, Steel, f.Plate, 1,
                (.365f, 0, core * 1.1f, core * 1.1f), (h * .596f, 0, core, core),
                (h * .704f, 0, core * .844f, core * .844f),
                (h * .844f, 0, core * .831f, core * .831f), (h, 0, core * 1.079f, core * 1.079f));
            for (int i = 0; i < tier; i++)
            {
                float y = .421f + i * .177f;
                b.Tube(V(0, y, 0), V(0, y + .057f, 0), core + .037f, core + .021f, Joint, 16, Steel);
                b.Tube(V(0, y + .029f, 0), V(0, y + .044f, 0), core + .039f, core + .037f, f.Core, 16);
            }
            int ribs = FoundationSides(shell);
            for (int i = 0; i < ribs; i++)
            {
                float a = (i + .5f) * 360f / ribs;
                float x = Mathf.Sin(a * Mathf.Deg2Rad), z = Mathf.Cos(a * Mathf.Deg2Rad);
                float fin = .36f + .138f * tier + (shell == Pierced ? .161f : 0);
                b.Hull(shell, x * .53f, z * .53f, .134f, .171f, .14f, .297f, Joint, f.Plate, .18f, a);
                float px = x * .521f, pz = z * .521f;
                HeatExchanger(b, a, .632f, fin, f);
                b.Tube(V(px, .267f, pz), V(px, fin + .03f, pz), .123f, .116f, f.Plate, 10, Steel);
                b.Tube(V(px, fin + .03f, pz), V(px, fin + .082f, pz), .116f, .083f, Steel, 10, Joint);
                b.Tube(V(px, fin + .062f, pz), V(px, fin + .103f, pz), .065f, .058f, f.Stripe, 8, Steel);
                Vector3 knee = V(px, h - .106f, pz);
                float tilt = shell == Wedge ? .27f : shell == Pierced ? -.106f : 0;
                float lift = shell == Pierced ? .428f : shell == Carapace ? .167f : .279f;
                Vector3 bend = V(x * .694f + tilt * z, h + .077f, z * .694f - tilt * x);
                Vector3 peak = V(x * .498f + tilt * z, h + lift, z * .498f - tilt * x);
                SiteBus(b, f, V(px, fin - .023f, pz), bend, V(x, 0, z), .107f, .91f);
                SiteBus(b, f, bend, peak, Vector3.up, .103f, shell == Carapace ? 1.08f : .59f);
                b.Tube(V(px, fin + .088f, pz), knee, .031f, .031f, f.Conduit, 7);
                b.Tube(knee, V(x * core * .74f, h - .016f, z * core * .74f), .031f, .031f, f.Edge, 7);
                for (int j = 1; j <= 2; j++)
                {
                    float y = Mathf.Lerp(.255f, fin, j * .414f);
                    b.Tube(V(px, y, pz), V(px, y + .021f, pz), .129f, .129f, j == 1 ? Joint : f.Stripe, 10);
                }
            }
            float collar = core + .075f;
            ServiceGallery(b, d, h - .109f, collar + .084f);
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30;
                float x = Mathf.Sin(a * Mathf.Deg2Rad), z = Mathf.Cos(a * Mathf.Deg2Rad);
                b.Box(x * collar, z * collar, .047f, .06f, h - .091f, h + .042f, i % 3 == 0 ? f.Stripe : Steel, a);
                if (i % 3 == 0)
                    b.Box(x * collar, z * collar, .029f, .018f, h + .042f, h + .05f, Lamp, a);
            }
            b.Hull(Circle12, 0, 0, core + .036f, core + .036f, h - .05f, h + .041f, f.Edge, f.Carbon, .086f);
            if (!reactor)
            {
                var rotor = new Forge();
                rotor.Tube(Vector3.zero, V(0, .088f, 0), core * .49f, core * .352f, Joint, 8, Steel);
                rotor.Tube(V(0, .084f, 0), V(0, .166f + tier * .041f, 0), core * .266f, core * .127f, f.Plate, 8, f.Core);
                for (int i = 0; i < ribs; i++)
                {
                    float a = i * 360f / ribs;
                    float x = Mathf.Sin(a * Mathf.Deg2Rad), z = Mathf.Cos(a * Mathf.Deg2Rad);
                    SiteBus(rotor, f, V(x * core * .293f, .048f, z * core * .293f),
                        V(x * core * .881f + .063f * z, .124f, z * core * .881f - .063f * x), Vector3.up, .059f);
                }
                Articulate(design, rotor, V(0, h + .041f, 0), Motion.Beacon);
            }
            if (reactor)
            {
                Spires(design, shell, f, 3, 1.376f);
                var cage = new Forge();
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 72;
                    float x = Mathf.Sin(a * Mathf.Deg2Rad), z = Mathf.Cos(a * Mathf.Deg2Rad);
                    cage.Hull(Carapace, x * .313f, z * .313f, .119f, .078f, 0, .433f, f.Plate, f.Core, .29f, a + 37);
                    SiteBus(cage, f, V(0, .042f, 0), V(x * .313f, .072f, z * .313f), Vector3.up, .088f);
                }
                cage.Tube(V(0, -.082f, 0), V(0, .263f, 0), .11f, .171f, f.Conduit, 12, f.Core);
                Articulate(design, cage, V(0, h + .115f, 0), Motion.Beacon);
            }
        }

        private void Silo(Design design, Vector2[] shell, Finish f, Role role, int faction, int tier)
        {
            Forge b = design.Hull;
            bool rack = role == Role.Missile;
            bool relay = role == Role.AntiNuke;
            b.Hull(shell, 0, 0, .787f, .789f, .11f, .39f, f.Plate, Steel, .091f);
            b.Hull(Circle12, 0, 0, .591f, .591f, .324f, .469f, f.Stripe, Joint, .078f);
            b.Hull(Circle12, 0, 0, .462f, .462f, .43f, .514f, Steel, Dark, .047f);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .664f;
                b.Hull(Chamfer, x, 0, .177f, .591f, .159f, .40f, Joint, f.Plate, .084f);
                b.Shell(x, Steel, f.Plate, .47f,
                    (.353f, -.289f, .173f, .321f), (.487f, -.317f, .166f, .307f),
                    (.64f, -.342f, .146f, .273f), (.703f, -.342f, .123f, .216f));
                if (!relay || s < 0)
                    SiteBus(b, f, V(x, .687f, -.54f), V(x, .759f, -.092f), Vector3.up, .107f);
                SiteBus(b, f, V(x, .613f, -.097f), V(s * .76f, .356f, .598f), Vector3.up, .114f);
                for (int j = 0; j < 5; j++)
                {
                    b.Box(x, .034f + j * .091f, .121f, .029f, .39f, .44f, j % 2 == 0 ? Warning : Joint, s * 14);
                    b.Box(.151f * (j - 2), s * .712f, .048f, .02f, .349f, .401f, j == 2 ? Lamp : f.Stripe);
                }
                if (tier == 4)
                {
                    float cheek = s * .714f;
                    b.Hull(Chamfer, cheek, .124f, .141f, .364f, .385f, .722f, Joint, f.Plate);
                    b.Hull(Chamfer, cheek, .148f, .108f, .28f, .713f, .782f, Steel, f.Carbon);
                    for (int i = -2; i <= 2; i++)
                        b.Box(cheek, .147f + i * .083f, .081f, .023f, .761f, .798f, i == 2 ? Warning : Steel);
                }
                if (rack) continue;
                var hatch = new Forge();
                hatch.Hull(Chamfer, 0, 0, .222f, .408f, -.046f, .064f, Steel, f.Plate, .097f);
                hatch.Box(-s * .106f, .01f, .028f, .309f, .064f, .073f, f.Core);
                for (int j = -2; j <= 2; j++)
                {
                    hatch.Box(s * .036f, j * .114f, .088f, .037f, .064f, .087f, Steel);
                    hatch.Box(s * .048f, j * .114f, .066f, .012f, .084f, .097f, j == 0 ? Hot : Dark);
                }
                Articulate(design, hatch, V(s * .223f, .572f, 0), Motion.Door, s);
            }
            if (rack)
            {
                b.Hull(Circle12, 0, .041f, .412f, .412f, .48f, .615f, Joint, Steel);
                SkyMount(design, V(0, .693f, .041f), 0, f, true, 2, faction, tier == 4);
            }
            else Socket(design, 0, V(0, .673f, 0), Vector3.up);
            if (relay)
            {
                b.Hull(shell, .64f, -.306f, .143f, .21f, .646f, 1.147f, Steel, f.Stripe);
                ScannerHead(design, V(.64f, 1.179f, -.306f), .36f, f, false);
            }
            else if (!rack) VentFan(design, V(-.311f, .445f, -.60f), .122f, f);
        }

        private void Emplacement(Design design, Role role, int tier, int faction, Vector2[] shell, Finish f)
        {
            Forge b = design.Hull;
            bool massive = role == Role.Supergun;
            bool shore = role == Role.Torpedo;
            bool high = role == Role.AA;
            bool intercept = role == Role.Interceptor;
            float height = (shore ? .217f : high ? .43f : .316f) + tier * .117f;
            float radius = .376f + tier * .047f;
            b.Shell(0, f.Plate, Steel, .733f,
                (.106f, 0, .763f, .751f), (height * .51f, 0, .742f, .754f),
                (height - .105f, 0, .571f, .57f), (height - .06f, 0, .537f, .527f));
            b.Hull(Circle12, 0, 0, radius + .042f, radius + .042f, height - .131f, height, Joint, f.Stripe, .101f);
            b.Hull(Circle12, 0, 0, radius, radius, height - .024f, height + .118f, Steel, Dark, .094f);
            int fins = intercept ? 3 : high ? 5 : massive ? 8 : 4;
            for (int i = 0; i < fins; i++)
            {
                float a = (i + .5f) * 360f / fins;
                float x = Mathf.Sin(a * Mathf.Deg2Rad), z = Mathf.Cos(a * Mathf.Deg2Rad);
                float crest = height - .047f;
                b.Hull(shell, x * .685f, z * .685f, .181f, .226f, .107f, crest, Steel, f.Stripe, .137f, a);
                b.Hull(shell, x * .643f, z * .643f, .134f, .152f, crest - .026f, crest + .062f, f.Plate, f.Edge, .146f, a);
                SiteBus(b, f, V(x * .921f, .172f, z * .921f), V(x * .708f, crest + .061f, z * .708f),
                    Vector3.up, .131f, .78f);
                b.Box(x * .604f, z * .604f, .068f, .061f, crest + .06f, crest + .073f, f.Carbon, a);
                for (int j = 0; j < tier; j++)
                {
                    float y = .153f + j * .122f;
                    b.Box(x * .885f, z * .885f, .105f, .027f, y, y + .046f, j == tier - 1 ? f.Stripe : Joint, a);
                }
                if (high || shore)
                    b.Tube(V(x * .758f, .187f, z * .758f), V(x * .54f, height + .023f, z * .54f), .064f, .036f, f.Edge, 6);
            }
            if (high && tier >= 2)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * .763f;
                    float peak = height + (tier == 3 ? .119f : .061f);
                    b.Hull(shell, x, -.021f, .165f, .291f, .108f, peak, f.Plate, f.Stripe, .168f, s * 11);
                    SiteBus(b, f, V(x, peak, -.178f), V(x + .045f * s, peak + .032f, .156f), Vector3.up, .107f);
                }
            }
            if (intercept)
            {
                // The independent scanner sits aft of the turning launch table.
                b.Hull(shell, 0, -.85f, .206f, .352f, .08f, height, Joint, f.Plate);
                b.Hull(shell, 0, -1.067f, .143f, .136f, height, height + .84f, Steel, f.Stripe, .224f);
                ScannerHead(design, V(0, height + .856f, -1.067f), .271f, f, true);
            }
            if (shore)
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Loft(s * .741f, Joint, f.Plate, .57f,
                        (-.677f, -.023f, .121f, .179f), (-.461f, -.01f, .192f, .26f),
                        (.321f, -.01f, .206f, .25f), (.686f, -.006f, .067f, .175f));
                    b.Box(s * .746f, .041f, .116f, .218f, .236f, .269f, f.Stripe);
                    if (tier == 2)
                    {
                        b.Hull(shell, s * .741f, 0, .143f, .21f, .211f, .472f, f.Plate, f.Stripe);
                        VentFan(design, V(s * .741f, .529f, 0), .134f, f);
                    }
                }
            if (massive)
            {
                bool precision = shell == Pierced;
                for (int s = -1; s <= 1; s += 2)
                {
                    CoolingStack(b, s * .364f, -.777f, height - .026f, .118f, f);
                    b.Hull(shell, s * .868f, 0, .161f, .421f, .109f, .471f, f.Plate, f.Edge);
                    VentFan(design, V(s * .864f, .54f, -.047f), .141f, f);
                }
                GroundBattery(design, V(0, height + .136f, -.056f), 0, .691f, precision ? 1.97f : 1.654f,
                    .136f, f, !precision, faction, false, tier, supergun: true);
            }
            else if (shore)
            {
                for (int i = 0; i < tier; i++)
                {
                    float side = i == 0 ? -1 : 1;
                    Vector3 lip = V(side * .741f, -.051f, .778f);
                    b.Tube(lip - Vector3.forward * .42f, lip, .113f, .074f, Steel, 12, Dark);
                    Socket(design, i, lip, Vector3.forward);
                }
                b.Hull(Circle12, 0, 0, .317f, .317f, height + .059f, height + .237f, Joint, f.Plate);
                ScannerHead(design, V(0, height + .223f, 0), .479f, f, true);
            }
            else if (high || intercept)
                SkyMount(design, V(0, height + .135f, 0), 0, f, high, tier, faction);
            else
                GroundBattery(design, V(0, height + .126f, -.075f), 0, .359f + tier * .081f,
                    role == Role.Artillery ? 1.341f : .854f + .116f * tier, .063f + tier * .014f, f, tier >= 3, faction, role == Role.Artillery, tier);
        }
        private static void Runway(Forge b, float x, float z, float width, float length, float y, Finish f)
        {
            b.Hull(Chamfer, x, z, width, length, y - .11f, y, f.Plate, Joint, .055f);
            for (int s = -1; s <= 1; s += 2)
            {
                float side = x + s * width * .79f;
                b.Box(side, z, width * .042f, length * .88f, y + .001f, y + .005f, f.Carbon);
                b.Box(side, z, width * .013f, length * .86f, y + .005f, y + .007f, Steel);
                float rail = x + s * width * .425f;
                b.Box(rail, z, width * .017f, length * .762f, y + .004f, y + .004f, f.Stripe);
                for (int j = -4; j <= 4; j++)
                    b.Box(side, z + length * j * .206f, width * .031f, length * .009f, y + .005f, y + .011f, f.Core);
                for (int j = 0; j < 4; j++)
                    b.Box(x + s * width * (.146f + j * .115f), z - length * .85f, width * .032f,
                        length * .063f, y + .003f, y + .003f, f.Badge);
            }
            for (int i = -3; i <= 3; i++)
            {
                float along = z + length * i * .23f;
                b.Box(x, along, width * .686f, length * .004f, y + .002f, y + .002f, Dark);
                for (int s = -1; s <= 1; s += 2)
                    b.Box(x + s * width * .572f, along, width * .046f, length * .009f, y + .004f, y + .004f, Steel);
            }
            for (int j = -4; j <= 4; j++)
            {
                b.Box(x, z + length * j * .151f, width * .019f, length * .042f, y + .005f, y + .005f, f.Badge);
            }
            b.Chevrons(x, z + length * .797f, y + .009f, width * .127f, Warning);
        }
    }
}
