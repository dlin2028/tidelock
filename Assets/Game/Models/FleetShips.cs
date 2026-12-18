using System.Runtime.CompilerServices;
using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        sealed class Ballast
        {
            public Ballast() { }
            public float Clock = float.NegativeInfinity, Height, Trim;
        }

        readonly ConditionalWeakTable<Unit, Ballast> ballast = new();

        float DivePlanePitch(Unit u, float movement) =>
            u != null && ballast.TryGetValue(u, out var tank) ? tank.Trim * movement : 0;

        void PoseVessel(Unit u, Design design, Vector2 p, float scale, float time, float movement, float launch,
            ref float y, ref float pitch, ref float roll)
        {
            // The simulation tracks a point above the surface. Hulls are built
            // around their waterline, except landing craft whose origin is the tread.
            bool landing = u.Def.Layer == Layer.Amphibious;
            float bed = landing || u.Def.CanDive ? world.Map.Height(p) : 0;
            float draft = design.Draft * scale;
            float surface = landing ? Mathf.Max(bed, -draft) : 0;
            float free = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.4f, .88f, launch));
            float afloat = landing ? Mathf.Clamp01(-bed / Mathf.Max(.1f, draft)) : 1;
            float target = surface;
            float trim = 0;
            if (u.Def.CanDive)
            {
                // A change of layer is instantaneous. Ease the hull through the
                // water even for Cutwater, whose simulation returns straight to the bed.
                float bottom = Mathf.Min(surface, bed + .06f - Mathf.Min(0, design.Body.Bounds.min.y) * scale);
                if (u.Diving) target = Mathf.Max(bottom, Mathf.Min(y, -design.Height * scale - .31f));
                var tank = ballast.GetOrCreateValue(u);
                float dt = time - tank.Clock;
                if (dt < 0 || dt > .4f || u.Launch != null)
                {
                    tank.Height = target;
                    tank.Trim = 0;
                }
                else if (dt > 0)
                {
                    float rate = Mathf.Max(1.7f, design.Height * scale * .57f);
                    float next = Mathf.MoveTowards(tank.Height, target, rate * dt);
                    float dive = (tank.Height - next) / (rate * dt);
                    tank.Trim = Mathf.Lerp(tank.Trim, 12 * dive, 1 - Mathf.Exp(-dt * 6));
                    tank.Height = Mathf.Clamp(next, bottom, surface);
                }
                tank.Clock = time;
                target = tank.Height;
                trim = tank.Trim * movement;
            }
            y = Mathf.Lerp(y, target, free);
            float depth = Mathf.Max(0, surface - y);
            float swell = Mathf.Clamp(2.2f / scale, .32f, 1);
            float waveTime = time * (.48f + .52f * swell);
            float waves = swell * swell * Mathf.SmoothStep(1, 0, depth / scale);
            y += Mathf.Sin(waveTime + u.Id) * (.014f * scale * waves * afloat * free);
            pitch = Mathf.Lerp(pitch, Mathf.Sin(waveTime * 1.3f + u.Id) * (.62f * waves) + trim * .28f, afloat);
            roll = Mathf.Lerp(roll, Mathf.Cos(waveTime * 1.2f + u.Id) * (.93f * waves), afloat);
        }

        private void Ship(Design design, Spec d, int faction, int tier, int mounts, Finish f)
        {
            if (d.Layer == Layer.Sub || d.Role == Role.Submarine || d.Role == Role.MissileSub)
            {
                Diver(design, d.Role == Role.MissileSub, faction, tier, f);
                return;
            }

            (float beam, float length, float deck) = d.Role switch
            {
                Role.Sonar => (.211f, 1.18f, .141f),
                Role.Carrier when tier == 4 => (.422f, 1.79f, .152f),
                Role.Carrier => (.337f, 1.72f, .159f),
                Role.Battleship => (.343f, 1.74f, .189f),
                Role.Battlecruiser => (.228f, 1.75f, .137f),
                Role.Cruiser => (.288f, 1.55f, .158f),
                Role.Destroyer => (.251f, 1.64f, .148f),
                _ => (.221f, 1.42f, .121f)
            };
            beam *= faction switch { 1 => .88f, 2 => .96f, 3 => 1.10f, _ => 1 };
            bool carrier = d.Role == Role.Carrier;
            bool fast = d.Role == Role.Battlecruiser || d.Layer == Layer.Amphibious;
            bool heavy = d.Role == Role.Battleship;
            bool escort = d.Role == Role.Cruiser;
            bool listener = d.Role == Role.Sonar;
            bool patrol = d.Role == Role.Frigate;
            bool floats = listener || fast || faction == 2;
            design.Length = length;
            design.Width = beam * (listener ? 2.45f : faction switch
            {
                1 => 1.89f, 2 => 1.76f, _ => 1.55f
            });
            Forge b = design.Hull;
            ShipLines(b, beam, length, deck, faction, carrier, d.Layer == Layer.Amphibious, f);
            if (carrier)
            {
                FlightDeck(design, beam, length, deck, faction, tier, d, mounts, f);
                return;
            }

            ShipProws(b, beam, length, deck, faction, f, d.Role);
            float bridge = heavy ? .358f : fast ? .22f : listener || patrol ? .191f : escort ? .28f : .246f;
            float center = (listener ? -.32f : heavy ? -.13f : escort ? .068f : -.014f) * length;
            center += faction switch { 1 => -.078f, 2 => .082f, 3 => -.027f, _ => 0 };
            float house = beam * (patrol ? .6f : .675f);
            ShipIsland(design, V(0, deck, center), house, bridge, faction, f, patrol);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * beam;
                if (floats)
                {
                    float span = listener ? 2.06f : fast ? 1.35f : 1.49f;
                    float radius = beam * (listener ? .39f : fast ? .31f : .203f);
                    float extent = length * (listener ? .84f : fast ? .51f : .42f);
                    float offset = length * (listener ? faction switch { 1 => -.185f, 2 => .105f, 3 => -.138f, _ => -.081f } : fast ? -.452f : -.414f);
                    ShipFloat(b, x * span, offset, radius, extent, deck, faction, f);
                    for (int j = -1; j <= 1; j++)
                    {
                        float z = offset + j * extent * .49f;
                        b.Hull(Wedge, x * (span + .67f) * .5f, z, beam * (span - .63f) * .56f,
                            .066f, deck * .48f, deck * .91f, Joint, f.Plate, .09f, -side * 18);
                    }
                }
                if (heavy || d.Role == Role.Destroyer || d.Role == Role.Battlecruiser)
                {
                    float z = center - house * 1.23f - .125f;
                    float h = (heavy ? .27f : d.Role == Role.Destroyer ? .208f : .146f) * (faction == 3 ? 1.17f : 1);
                    ShipRadiator(b, x * .401f, z, deck, beam * .198f, h, f);
                }
                if (escort)
                {
                    b.Loft(x * .876f, Joint, f.Plate, .62f,
                        (-.64f, deck * .78f, .013f, .018f), (-.47f, deck * .86f, .098f, .102f),
                        (-.266f, deck * .86f, .117f, .109f), (-.116f, deck * .81f, .099f, .086f),
                        (.066f, deck * .7f, .007f, .008f));
                }
                if (patrol || listener)
                {
                    b.Hull(Chamfer, x * .51f, -length * .735f, beam * .248f, .123f, deck - .006f, deck + .031f, Joint, f.Plate);
                    b.Panel(x * .51f, -length * .735f, beam * .166f, .084f, deck + .036f, f);
                }
                if (heavy || escort)
                {
                    for (int j = 0; j < 4; j++)
                    {
                        float z = length * (.162f + j * .073f);
                        b.Hull(Chamfer, x * .691f, z, .051f, .051f, deck - .006f, deck + .02f, Joint, Steel, .111f);
                        b.Box(x * .691f, z, .043f, .039f, deck + .019f, deck + .025f, j == 0 ? f.Stripe : f.Plate);
                        b.Box(x * .691f, z, .026f, .003f, deck + .025f, deck + .027f, Dark);
                    }
                }

                float vent = center + house * .29f;
                float socket = x * .795f;
                b.Hull(Armor(faction), socket, vent, beam * .17f, house * 1.58f,
                    deck - .006f, deck + .051f, f.Plate, f.Carbon, .18f);
                b.Box(socket, vent, beam * .059f, house * .82f, deck + .051f, deck + .054f, f.Conduit);
                for (int j = 0; j < tier; j++)
                    b.Box(socket, vent + (.63f - j * .55f) * house, beam * .106f, house * .067f,
                        deck + .054f, deck + .062f, f.Edge, 21 * side);
            }
            if (listener)
            {
                b.Shell(0, f.Plate, Joint, .88f, (deck - .013f, .361f, .188f, .275f),
                    (deck + .063f, .361f, .172f, .196f), (deck + .091f, .361f, .146f, .146f));
                ScannerHead(design, V(0, deck + .086f, .361f), .305f, f, true);
                return;
            }

            b.Chevrons(0, length * .728f, deck + .006f, beam * .147f, f.Badge, tier);
            for (int i = 0; i < mounts; i++)
            {
                if (WaterOutlet(design, d, i, beam, length)) continue;
                float x = 0;
                float z = length * (i == 0 ? .493f : -.656f);
                float lift = .036f;
                float size = beam * (i == 0 ? .56f : .377f);
                if (heavy && i == 1)
                {
                    z = length * .239f;
                    size = .145f;
                    lift = .159f;
                }
                if (escort && i > 0 && i < 3)
                {
                    x = (i == 1 ? -1 : 1) * beam * .945f;
                    z = -.297f;
                    lift = .095f;
                    size = .083f;
                }
                if (fast && i == 2)
                {
                    z = -length * .412f;
                    size = .088f;
                    lift = .077f;
                }
                DeckMount seat = d.Guns[i].Deck;
                if (seat.Active)
                {
                    x = 0;
                    z = seat.Z * length * .5f;
                    size = seat.Size;
                    lift = Mathf.Max(.02f, seat.Height - deck - size * .65f);
                }
                b.Shell(x, Steel, Joint, .85f,
                    (deck - .018f, z, size * 1.09f, size * 1.15f),
                    (deck + lift * .8f, z, size * .911f, size * .96f),
                    (deck + lift, z, size * .827f, size * .845f));
                var pivot = V(x, deck + lift + .015f, z);
                if (d.Guns[i].Kind == ShotKind.Rocket || d.Guns[i].Kind == ShotKind.AntiMissile)
                    ShipPod(design, pivot, i, size, f, tier);
                else
                    Cannon(design, pivot, i, size, size * (heavy ? 3.38f : fast && i == 0 ? 3.113f : 2.81f),
                        size * .112f, f, tier, heavy || fast);
            }
        }

        private readonly struct HullSection
        {
            public readonly float Z, Center, Width, Top, Depth;
            public HullSection(float z, float center, float width, float top, float depth)
            {
                Z = z;
                Center = center;
                Width = width;
                Top = top;
                Depth = depth;
            }
        }

        private static void ShipFoils(Forge b, float beam, float length, float deck, Finish f, int faction,
            params HullSection[] path)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(int i, float x, float y)
                {
                    HullSection s = path[i];
                    return V(side * beam * (s.Center + x * s.Width), deck * (s.Top - y * s.Depth), length * s.Z);
                }

                for (int i = 0; i < path.Length - 1; i++)
                {
                    void Strip(float a, float h, float c, float k, Alloy paint, Vector3 axis)
                    {
                        b.Quad(At(i, a, h), At(i + 1, a, h), At(i + 1, c, k), At(i, c, k), paint, axis);
                        if (i == 0)
                            b.Face(At(i, 0, .5f), At(i, a, h), At(i, c, k), h < .3f ? f.Conduit : f.Carbon, Vector3.back);
                        if (i == path.Length - 2)
                            b.Face(At(i + 1, 0, .5f), At(i + 1, a, h), At(i + 1, c, k), h < .3f ? f.Edge : Joint, Vector3.forward);
                    }
                    var outboard = Vector3.right * side;
                    bool end = i == 0 || i == path.Length - 2;
                    bool rib = faction == 3 && i % 2 == 0;
                    Strip(-.64f, 1, -.91f, .34f, Joint, -outboard);
                    Strip(-.91f, .34f, -.58f, 0, f.Plate, -outboard);
                    Strip(-.58f, 0, -.44f, .084f, Steel, Vector3.up);
                    Strip(-.44f, .084f, -.32f, .084f, f.Carbon, Vector3.up);
                    Strip(-.32f, .084f, .12f, .084f, rib ? f.Carbon : end ? f.Conduit : f.Core, Vector3.up);
                    Strip(.12f, .084f, .25f, .084f, f.Carbon, Vector3.up);
                    Strip(.25f, .084f, .36f, 0, Joint, Vector3.up);
                    Strip(.36f, 0, .68f, 0, i == 1 ? f.Stripe : f.Plate, Vector3.up);
                    Strip(.68f, 0, 1, .29f, rib ? f.Edge : f.Plate, outboard);
                    Strip(1, .29f, .91f, .54f, f.Carbon, outboard);
                    Strip(.91f, .54f, .6f, 1, Steel, outboard);
                    Strip(.6f, 1, -.64f, 1, Dark, Vector3.down);
                }
            }
        }

        private static void ShipProws(Forge b, float w, float l, float h, int faction, Finish f, Role role)
        {
            float extent = role switch
            {
                Role.Sonar => .79f,
                Role.Destroyer => .855f,
                Role.Cruiser => .91f,
                Role.Battlecruiser => 1.035f,
                _ => 1
            };
            switch (faction)
            {
                case 1:
                    ShipFoils(b, w, l * extent, h, f, faction,
                        new HullSection(-.14f, 1.85f, .035f, 1.33f, .28f),
                        new HullSection(.11f, 1.23f, .6f, 1.22f, .97f),
                        new HullSection(.31f, 1.02f, .42f, 1.13f, 1.44f),
                        new HullSection(.52f, 1.18f, .291f, 1.08f, 1.22f),
                        new HullSection(.79f, 1.19f, .145f, 1.16f, .77f),
                        new HullSection(1, 1.12f, .016f, 1.34f, .21f));
                    break;
                case 2:
                    ShipFoils(b, w, l * extent, h, f, faction,
                        new HullSection(.015f, .872f, .22f, .75f, .47f),
                        new HullSection(.16f, 1.22f, .54f, 1.17f, 1.18f),
                        new HullSection(.327f, 1.411f, .348f, 1.32f, 1.26f),
                        new HullSection(.56f, 1.438f, .26f, 1.19f, 1.38f),
                        new HullSection(.81f, 1.18f, .19f, .92f, .91f),
                        new HullSection(.954f, .914f, .111f, .976f, .513f),
                        new HullSection(1.035f, .71f, .014f, 1.32f, .15f));
                    break;
                case 3:
                    ShipFoils(b, w, l * extent, h, f, faction,
                        new HullSection(-.04f, .92f, .16f, .901f, .783f),
                        new HullSection(.156f, 1.13f, .346f, 1.27f, 1.58f),
                        new HullSection(.32f, 1.18f, .348f, 1.27f, 1.58f),
                        new HullSection(.364f, 1.155f, .309f, 1.14f, 1.41f),
                        new HullSection(.58f, 1.165f, .303f, 1.14f, 1.51f),
                        new HullSection(.633f, 1.154f, .276f, 1.09f, 1.45f),
                        new HullSection(.75f, 1.135f, .254f, 1.09f, 1.24f),
                        new HullSection(.802f, 1.099f, .124f, .913f, .78f));
                    break;
                default:
                    ShipFoils(b, w, l * extent, h, f, faction,
                        new HullSection(-.155f, 1.03f, .247f, .97f, .81f),
                        new HullSection(.062f, 1.116f, .431f, 1.224f, 1.402f),
                        new HullSection(.281f, 1.125f, .388f, 1.224f, 1.53f),
                        new HullSection(.44f, 1.21f, .267f, 1.08f, 1.25f),
                        new HullSection(.82f, 1.158f, .205f, 1.132f, 1.18f),
                        new HullSection(.94f, 1.036f, .122f, 1.04f, .75f));
                    break;
            }
        }

        private static void ShipLines(Forge b, float beam, float length, float deck, int faction,
            bool carrier, bool amphibious, Finish f)
        {
            float stern = faction switch { 1 => .51f, 2 => .64f, 3 => .87f, _ => .74f };
            float bow = faction switch { 1 => .413f, 2 => .558f, 3 => .698f, _ => .612f };
            float tip = faction switch { 1 => .876f, 2 => .927f, 3 => .988f, _ => .902f };
            float nose = faction switch { 1 => .10f, 2 => .105f, 3 => .394f, _ => .285f };
            float rake = faction == 1 ? -.041f : .055f;
            float draft = amphibious ? .047f : beam * .59f;
            var lines = new (float z, float width, float rise)[]
            {
                (-1, stern, 0), (-.948f, stern + .103f, 0), (-.79f, .91f, 0), (-.615f, .989f, 0),
                (-.41f, 1, 0), (-.216f, 1, 0), (0, 1, 0), (.22f, .993f, 0), (.39f, .937f, 0),
                (.565f, (bow + 1.04f) * .5f, 0), (.715f, bow, 0), (.792f, bow * .828f, .053f),
                (tip - .048f, nose + .092f, .158f), (tip, nose, .117f)
            };

            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 Keel(int i, int layer)
                {
                    var section = lines[i];
                    float x = side * beam * section.width;
                    float y = deck * (1 + section.rise);
                    float z = length * section.z;
                    float end = Mathf.InverseLerp(.71f, 1, Mathf.Abs(section.z));
                    float lean = length * end * (z < 0 ? .069f : -rake);
                    return layer switch
                    {
                        0 => V(0, -draft * (1 - end * .083f), z + lean),
                        1 => V(.68f * x, -draft * .836f, z + lean),
                        2 => V(.958f * x, -.016f, z + lean * .687f),
                        3 => V(.971f * x, deck * .17f, z + lean * .586f),
                        4 => V(x, y * .79f, z + lean * .124f),
                        5 => V(x * .975f, y * .94f, z),
                        6 => V(x * .956f, y, z),
                        7 => V(x * .876f, y, z),
                        _ => V(0, y, z)
                    };
                }
                Vector3 outward = Vector3.right * side;
                for (int i = 0; i < lines.Length - 1; i++)
                {
                    for (int level = 0; level < 8; level++)
                    {
                        Alloy paint = level switch
                        {
                            0 => Dark,
                            1 => Joint,
                            2 => Dark,
                            3 => i == 10 || i == 2 ? f.Stripe : f.Plate,
                            4 => i < 2 || i > 9 ? f.Conduit : f.Carbon,
                            5 => f.Edge,
                            6 => (i >= 8 && i <= 10) || i == 1 ? f.Stripe : f.Plate,
                            _ => f.Plate.Shade(.643f)
                        };
                        b.Quad(Keel(i,level), Keel(i+1,level), Keel(i+1,level+1), Keel(i,level+1),
                            paint, level > 5 ? Vector3.up : level == 0 ? Vector3.down : outward);
                    }
                    if (carrier || i < 1 || i == lines.Length - 2) continue;
                    var lift = Vector3.up * .002f;
                    b.Quad(Keel(i, 7) + lift, Keel(i+1, 7) + lift,
                        Keel(i+1, 7) - outward * .028f + lift, Keel(i, 7) - outward * .028f + lift,
                        i == 7 || i == 4 ? f.Stripe : f.Carbon, Vector3.up);
                    if (i != 4 && i != 7)
                        b.Quad(Keel(i, 7) + lift * 2, Keel(i+1, 7) + lift * 2,
                            Keel(i+1, 7) - outward * .013f + lift * 2, Keel(i, 7) - outward * .013f + lift * 2,
                            i > 9 ? f.Core : f.Conduit, Vector3.up);
                }

                foreach (int end in new[] { 0, lines.Length - 1 })
                {
                    Vector3 facing = end == 0 ? Vector3.back : Vector3.forward;
                    for (int level = 1; level < 6; level++)
                    {
                        Vector3 a = Keel(end, level), c = Keel(end, level + 1);
                        b.Quad(V(0, a.y, a.z), a, c, V(0, c.y, c.z), level <= 2 ? Dark : f.Plate, facing);
                    }
                    Vector3 chine = Keel(end, 1);
                    b.Face(Keel(end, 0), chine, V(0, chine.y, chine.z), Dark, facing);
                }
            }
        }

        private static void ShipFloat(Forge b, float x, float z, float w, float l, float deck, int faction, Finish f)
        {
            float start = z - l;
            float tip = z + l;
            float shoulder = faction switch { 1 => .08f, 2 => .51f, 3 => .64f, _ => .36f };
            b.Loft(x, Joint, f.Plate, .644f,
                (start, .006f, w * .398f, deck * .453f),
                (start + .214f * l, .006f, w * .832f, deck * .662f),
                (z - .387f * l, .005f, w, deck * .815f),
                (z + shoulder * l, .006f, w * .88f, deck * .744f),
                (tip - .115f * l, .029f, w * .323f, deck * .522f),
                (tip, .051f, .002f, .018f));
            b.Hull(Wedge, x, z - .163f * l, w * .544f, l * .509f, deck * .602f, deck * .879f, Steel, f.Stripe, .087f);
            b.Hull(Wedge, x, z - .155f * l, w * .372f, l * .45f, deck * .875f, deck * .932f, Joint, f.Carbon);
            b.Box(x, z - .2f * l, w * .209f, l * .302f, deck * .932f, deck * .953f, f.Core);
        }

        private static void ShipRadiator(Forge b, float x, float z, float y, float w, float h, Finish f)
        {
            float aft = z - .47f * h;
            b.Shell(x, f.Plate, Steel, .56f,
                (y - .011f, z, w * 1.33f, w * 1.84f),
                (y + h * .42f, z - h * .153f, w * 1.155f, w * 1.46f),
                (y + h * .91f, aft, w * .84f, w * 1.112f),
                (y + h, aft, w * .87f, w * 1.10f));
            b.Hull(Chamfer, x, aft, w * .71f, w * .971f, y + h - .004f, y + h + .01f, f.Carbon, f.Core, .018f);
            for (int j = -1; j <= 1; j++)
                b.Box(x, aft + j * w * .47f, w * .69f, .005f, y + h + .009f, y + h + .017f, Steel);
        }

        private void ShipIsland(Design design, Vector3 p, float width, float h, int faction, Finish f, bool low)
        {
            Forge b = design.Hull;
            float x = p.x, y = p.y, z = p.z;
            float top = y + h;
            float lean = faction switch { 1 => -.38f, 2 => .197f, 3 => -.176f, _ => -.058f };
            float cabin = z + width * lean;
            float roof = cabin + width * .316f;
            float profile = faction switch { 1 => .39f, 2 => .734f, 3 => .82f, _ => .485f };
            b.Shell(x, f.Plate, Steel, profile,
                (y - .009f, z, width, width * 1.72f),
                (y + .28f * h, z, width * .944f, width * 1.53f),
                (y + .51f * h, cabin, width * .739f, width * 1.218f),
                (y + .77f * h, cabin, width * .653f, width * .886f));
            b.Hull(Armor(faction), x, cabin, width * .857f, width * 1.194f, y + .478f * h, y + .537f * h, Joint, f.Edge, .05f);
            var plan = Armor(faction);
            b.Hull(plan, x, roof, width * 1.06f, width * .858f, top - .31f * h, top - .23f * h, f.Edge, f.Carbon, .046f);
            b.Hull(plan, x, roof, width * .996f, width * .814f, top - .242f * h, top - .038f * h, f.Plate, f.Carbon, .042f);
            float sill = top - .178f * h;
            b.Hull(plan, x, roof, width * 1.004f, width * .822f, sill, top - .086f * h, Glass, f.Carbon, .011f);
            // The bridge follows the deck outline. Use the actual polygon so
            // the mullions meet the glass on the curved as well as tapered bows.
            for (int i = 0; i < plan.Length; i++)
            {
                Vector2 a = plan[i], c = plan[(i + 1) % plan.Length];
                int panes = Mathf.Max(1, Mathf.CeilToInt((c - a).magnitude * width / .043f));
                for (int pane = 0; pane < panes; pane++)
                {
                    Vector2 mullion = Vector2.Lerp(a, c, (float)pane / panes);
                    b.Box(x + mullion.x * width, roof + mullion.y * width * .82f, .0035f, .0035f,
                        sill - .002f, top - .075f * h, Steel);
                }
            }
            b.Hull(plan, x, roof, width * 1.031f, width * .873f, top - .082f * h, top, f.Plate, f.Edge, .119f);
            b.Box(x, roof + width * .43f, width * .295f, width * .112f, top, top + .004f, f.Stripe);

            float mast = (low ? .152f : .221f) * (faction == 2 ? 1.18f : faction == 3 ? .89f : 1);
            float post = cabin - width * .39f;
            float cap = post + lean * mast * .76f;
            float sweep = faction switch { 1 => 1.04f, 2 => -.39f, 3 => .24f, _ => .42f };
            b.Shell(x, f.Carbon, f.Edge, profile,
                (top - .25f * h, post, width * .42f, width * .59f),
                (top + mast * .35f, post, width * .322f, width * .41f),
                (top + mast * .8f, cap, width * .154f, width * .208f),
                (top + mast, cap, width * .186f, width * .225f));
            for (int side = -1; side <= 1; side += 2)
            {
                float dx = x + side * width * .676f;
                float high = top + mast * (faction == 3 ? .72f : .89f);
                float tip = post - sweep * mast;
                b.Shell(dx, f.Plate, f.Edge, profile,
                    (top - .114f * h, post + .13f * width, width * .326f, .618f * width),
                    (top + .16f * mast, post, width * .28f, .506f * width),
                    (high - .029f, tip + .183f * width, width * .14f, .348f * width),
                    (high, tip, width * .128f, .218f * width));
                float channel = post + .292f * width;
                b.Tube(V(dx, top + .029f, channel), V(dx, high - .015f, tip + .222f * width),
                    width * .116f, width * .07f, f.Core, 6);
                b.Hull(plan, dx, tip, width * .116f, width * .213f, high - .001f, high + .007f, f.Carbon, f.Conduit);
            }

            var scope = new Forge();
            scope.Post(0, 0, -.016f, .033f, .019f, Steel);
            scope.Hull(plan, 0, 0, width * .84f, .019f, .017f, .044f, f.Carbon, f.Plate, .159f);
            scope.Box(0, .016f, width * .544f, .004f, .024f, .031f, f.Core);
            scope.Box(0, 0, width * .27f, .008f, .043f, .047f, f.Stripe);
            Articulate(design, scope, V(x, top + mast, cap), Motion.Sweep);
        }

        static bool WaterOutlet(Design design, Spec d, int slot, float beam, float length)
        {
            ShotKind kind = d.Guns[slot].Kind;
            if (kind != ShotKind.Torpedo && kind != ShotKind.AntiTorpedo) return false;
            float side = kind == ShotKind.Torpedo ? -1 : 1;
            Vector3 lip = V(beam * side * .583f, -.027f, length * .843f);
            design.Hull.Tube(lip - Vector3.forward * .283f, lip, .063f, .044f, Steel, 10, Joint);
            design.Hull.Tube(lip - Vector3.forward * .01f, lip + Vector3.forward * .009f, .038f, .039f, Joint, 10, Dark);
            Socket(design, slot, lip + Vector3.forward * .009f, Vector3.forward);
            return true;
        }

        private void ShipPod(Design design, Vector3 pivot, int slot, float size, Finish f, int tier)
        {
            var pod = design.Hull;
            var tips = new Vector3[6];
            pod.Shell(pivot.x, Steel, f.Plate, .561f,
                (pivot.y - .027f, pivot.z, size * .741f, size * .762f),
                (pivot.y + .009f, pivot.z, size, size * .954f),
                (pivot.y + .013f + size * .492f, pivot.z - size * .186f, size * .782f, size * .811f),
                (pivot.y + .016f + size * .562f, pivot.z - size * .192f, size * .684f, size * .653f));
            for (int side = -1; side <= 1; side += 2)
            {
                float x = pivot.x + size * .331f * side;
                float h = pivot.y + .016f + size * .562f;
                if (tier >= 3)
                {
                    float cheek = pivot.x + side * size * .79f;
                    float crest = h + size * (tier == 4 ? .476f : .193f);
                    pod.Hull(Chamfer, cheek, pivot.z - size * .163f, size * .166f, size * .812f,
                        pivot.y, crest, f.Plate, f.Stripe);
                    pod.Box(cheek, pivot.z - size * .287f, size * .094f, size * .372f,
                        crest - size * .062f, crest + size * .031f, Joint);
                    float ridge = cheek + side * size * .53f;
                    StriderArch(pod, V(cheek, h, pivot.z + size * .56f), V(cheek, h, pivot.z - size * .72f),
                        V(ridge, crest + size * .84f, pivot.z - size * .34f),
                        V(ridge, crest + size * .58f, pivot.z - size * 1.46f), size * .196f, f);
                    if (tier == 4)
                        for (int i = -1; i <= 1; i++)
                            pod.Box(cheek, pivot.z + size * (.23f * i - .287f), size * .111f, size * .048f,
                                crest + size * .022f, crest + size * .085f, Steel);
                }
                pod.Box(x, pivot.z - size * .226f, size * .261f, size * .445f, h - .009f, h + .003f, Steel);
                for (int j = -1; j <= 1; j++)
                {
                    float z = pivot.z + size * (j * .298f - .226f);
                    pod.Box(x, z, size * .186f, size * .097f, h + .002f, h + .009f, j == 1 ? f.Stripe : f.Carbon);
                    tips[(1 - j) * 2 + (side < 0 ? 1 : 0)] = V(x, h + .009f, z);
                }
            }
            Socket(design, slot, tips, Vector3.up);
        }

        private void FlightDeck(Design design, float beam, float length, float deck, int faction, int tier, Spec d, int mounts, Finish f)
        {
            Forge b = design.Hull;
            bool twin = tier == 4;
            float floor = deck + .146f;
            float width = beam * (twin ? 1.61f : 1.384f);
            design.Width = width * (twin ? 1.14f : 1.39f);
            float span = twin ? 1.08f : faction switch { 1 => 1.354f, 2 => 1.295f, 3 => 1.118f, _ => 1.16f };
            float reach = faction switch { 1 => .91f, 2 => 1.02f, 3 => .756f, _ => .84f };
            ShipFoils(b, width, length, floor, f, faction,
                new HullSection(-.48f, .821f, .202f, .873f, .774f),
                new HullSection(-.236f, .994f, .252f, twin ? .953f : 1.121f, .863f),
                new HullSection(.04f, span - .152f, .19f, twin ? .913f : 1.112f, .93f),
                new HullSection(.36f, span - .12f, .189f, twin ? .95f : .974f, 1.083f),
                new HullSection(.6f, span - .148f, .162f, .871f, .922f),
                new HullSection(reach, span - (faction == 2 ? .36f : .17f), faction == 3 ? .12f : .046f, .707f, .545f));
            float apron = faction switch { 1 => .975f, 2 => 1.22f, 3 => 1.382f, _ => 1.132f };
            var outline = twin
                ? Outline(-.77f,-1, .77f,-1, 1,-.86f, 1,.45f, .84f,.956f, .69f,1, -.69f,1, -.84f,.956f, -1,.45f, -1,-.86f)
                : Outline(-.91f,-1, .558f,-1, 1,-.663f, 1,.417f, .449f,.739f, .363f,1,
                    -.606f,1, -.711f,.568f, -apron,.383f, -apron,-.278f, -.91f,-.615f);
            b.Hull(outline, 0, 0, width * .896f, length * .935f, deck - .079f, floor - .022f, Steel, Joint, .032f);
            b.Hull(outline, 0, 0, width, length, floor - .069f, floor - .014f, f.Plate, f.Edge, .018f);
            b.Hull(outline, 0, 0, width * .986f, length * .992f, floor - .024f, floor, Steel, f.Plate.Shade(.72f), .008f);
            float house = twin ? .113f : .127f;
            ShipIsland(design, V(twin ? 0 : width * .694f, floor, faction == 2 ? .133f : -.341f),
                house, twin ? .202f : .232f, faction, f, twin);
            float strip = width * (twin ? .291f : .382f);
            for (int lane = 0; lane < (twin ? 2 : 1); lane++)
            {
                float x = width * (twin ? (lane * 2 - 1) * .473f : -.112f);
                b.Box(x, 0, strip, length * .936f, floor, floor + .003f, Dark);
                for (int side = -1; side <= 1; side += 2)
                {
                    float edge = x + side * strip * .887f;
                    b.Box(edge, 0, .012f, length * .918f, floor + .004f, floor + .004f, f.Conduit);
                    b.Box(edge + side * .023f, length * .18f, .007f, length * .736f, floor + .004f, floor + .004f, f.Stripe);
                    for (int j = -4; j <= 4; j++)
                        b.Box(edge - side * .024f, j * .327f, .009f, .051f, floor + .005f, floor + .007f, f.Core, 38 * side);
                }
                for (int i = -7; i <= 7; i++)
                    b.Box(x, i * .171f, .008f, .049f, floor + .004f, floor + .004f, f.Badge);
                for (int i = -3; i <= 3; i++)
                    b.Box(x + i * strip * .191f, -length * .818f, strip * .043f, .083f, floor + .004f, floor + .004f, f.Badge);
                for (int j = 0; j < 4; j++)
                    b.Box(x, -.586f - j * .066f, strip * .77f, .005f, floor + .005f, floor + .005f, Steel);
            }
            if (!twin)
            {
                b.Box(-width * .548f, -.23f, .004f, length * .464f, floor + .006f, floor + .006f, Warning, -12);
                for (int i = -1; i <= 1; i++)
                {
                    float x = -width * (apron - .196f), z = .287f * i + .092f;
                    b.Box(x, z, .078f, .123f, floor, floor + .003f, Dark);
                    b.Box(x, z, .071f, .117f, floor + .003f, floor + .005f, Steel);
                    b.Hull(Wedge, x, z, .039f, .108f, floor + .005f, floor + .027f, Joint, f.Edge);
                    b.Hull(Pierced, x, z - .032f, .066f, .048f, floor + .012f, floor + .021f, Steel, f.Plate);
                }
            }

            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * width;
                if (twin) ShipFloat(b, x * .936f, 0, .114f, length * .971f, deck, faction, f);
                for (int j = -2; j <= 2; j++)
                {
                    float z = j * .324f;
                    float px = x * (side < 0 && !twin ? apron * .88f : .949f);
                    b.Hull(Chamfer, px, z, .068f, .139f, deck * .56f, floor - .031f, f.Plate, Joint, .21f);
                    b.Box(px + side * .064f, z, .005f, .092f, deck, floor - .064f, Dark);
                    for (int k = 0; k < 3; k++)
                        b.Box(px + side * .071f, z, .003f, .086f, deck + .012f + k * .023f, deck + .019f + k * .023f, k == 1 ? f.Core : f.Carbon);
                    b.Tube(V(side * beam * .771f, .051f, z), V(px, floor - .049f, z), .019f, .013f, Joint, 5);
                }
            }
            for (int i = 0; i < mounts; i++)
            {
                if (WaterOutlet(design, d, i, beam, length)) continue;
                float x = twin ? 0 : width * .621f;
                float z = twin ? .72f : .481f;
                b.Hull(Circle8, x, z, .095f, .095f, floor - .026f, floor + .028f, Steel, f.Plate, .09f);
                ShipPod(design, V(x, floor + .042f, z), i, twin ? .157f : tier == 3 ? .119f : .084f, f, tier);
            }
        }

        private void Diver(Design design, bool strategic, int faction, int tier, Finish f)
        {
            Forge b = design.Hull;
            float length = strategic ? 1.682f : tier == 2 ? 1.529f : 1.371f;
            float beam = (strategic ? .257f : tier == 2 ? .204f : .174f)
                * (faction switch { 1 => .864f, 2 => .971f, 3 => 1.128f, _ => 1 });
            float h = beam * (strategic ? .886f : .938f);
            float aft = -length * .771f;
            float nose = length * (faction switch { 1 => .54f, 2 => .414f, 3 => .616f, _ => .477f });
            float sail = length * (strategic ? -.36f : tier == 2 ? .197f : .076f)
                + (faction switch { 1 => -.164f, 2 => .16f, 3 => -.062f, _ => 0 });
            float deck = h * (strategic ? 1.192f : 1.056f);
            float top = deck + (faction == 1 ? .151f : faction == 3 ? .257f : .213f);
            float span = beam * (faction switch { 1 => 2.26f, 2 => 2.09f, 3 => 1.53f, _ => 1.833f });
            float sweep = faction switch { 1 => .186f, 2 => -.117f, 3 => .079f, _ => .012f };
            design.Width = span;
            design.Length = length;
            float flare = faction switch { 1 => 2.08f, 2 => 1.788f, 3 => 1.276f, _ => 1.502f };
            float sweepBack = faction switch { 1 => -.867f, 2 => -.603f, 3 => -.569f, _ => -.727f };
            float edgeWidth = faction switch { 1 => .032f, 2 => .091f, 3 => .235f, _ => .172f };
            float shoulder = strategic ? .951f : tier == 2 ? 1.057f : .867f;
            ShipFoils(b, beam, length, h, f, faction,
                new HullSection(sweepBack, flare, edgeWidth, .63f, .472f),
                new HullSection(-.48f, flare - .116f, .333f, .844f, .918f),
                new HullSection(-.301f, 1.072f, .528f, .992f, 1.084f),
                new HullSection(-.063f, shoulder, .396f, .858f, 1.16f),
                new HullSection(.138f, shoulder, .354f, .826f, 1.04f),
                new HullSection(.276f, .865f, .156f, .596f, .596f));
            b.Loft(0, f.Carbon, f.Plate.Shade(.747f), faction == 2 ? .892f : .635f,
                (-length, 0, beam * .227f, h * .227f),
                (aft, 0, beam * .544f, h * .506f),
                (-length * .592f, 0, beam * .869f, h * .829f),
                (-length * .387f, 0, beam * .982f, h * .963f),
                (-length * .154f, 0, beam, h),
                (length * .31f, 0, beam, h),
                (length * .622f, 0, beam * .964f, h * .955f),
                (length * .795f, 0, beam * .836f, h * .81f),
                (length * .907f, 0, beam * .58f, h * .561f),
                (length * .976f, 0, beam * .291f, h * .269f),
                (length, 0, .004f, .004f));
            b.Loft(0, Steel, f.Plate, .53f,
                (-length * .717f, h * .511f, .012f, .036f),
                (-length * .529f, h * .722f, beam * .599f, deck - h * .722f),
                (length * .554f, h * .722f, beam * .599f, deck - h * .722f),
                (length * .759f, h * .526f, .013f, .053f));
            b.Tube(V(0, 0, -length + .049f), V(0, 0, -length - .047f), beam * .278f, beam * .36f, Steel, 14, Dark);
            b.Tube(V(0, 0, -length - .045f), V(0, 0, -length - .058f), beam * .267f, beam * .257f, Joint, 14, f.Core);
            b.Shell(0, f.Plate, Steel, .7f,
                (deck - .042f, sail, beam * .428f, .261f),
                (deck + .039f, sail, beam * .338f, .18f),
                (top - .033f, sail - sweep * .276f, beam * .244f, .116f),
                (top, sail - sweep * .276f, beam * .233f, .099f));
            float bridge = sail - sweep * .276f;
            b.Hull(Armor(faction), 0, bridge, beam * .378f, .127f, top - .067f, top - .021f, f.Carbon, f.Plate, .096f);
            b.Hull(Armor(faction), 0, bridge, beam * .326f, .118f, top - .038f, top - .008f, f.Core, f.Conduit, .064f);
            b.Hull(Armor(faction), 0, bridge, beam * .351f, .121f, top - .011f, top + .019f, f.Plate, f.Edge, .071f);
            var eye = new Forge();
            eye.Post(0, 0, .006f, .064f, .023f, f.Carbon);
            eye.Hull(Wedge, 0, 0, .056f, .116f, .047f, .104f, f.Plate, f.Carbon, .144f);
            eye.Box(0, .017f, .016f, .057f, .103f, .108f, f.Core);
            eye.Box(0, .111f, .013f, .009f, .069f, .092f, f.Conduit);
            Articulate(design, eye, V(-.011f, top, bridge + .031f), Motion.Sweep);
            b.Shell(0, f.Plate, f.Stripe, .75f,
                (0, aft, .037f, .196f), (.187f, aft - .054f, .021f, .099f),
                (h + .151f, aft - .122f, .014f, .061f));
            var fins = new Forge();
            var tips = strategic ? new Vector3[12] : null;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = span * side;
                b.Hull(Pierced, x * .515f, aft, span * .567f, .108f, -.018f, .021f, Steel, f.Plate, .129f, side * 12);
                fins.Loft(x * .68f, Joint, f.Plate, .519f,
                    (-.114f, 0, span * .277f, .004f), (-.071f, 0, span * .384f, .017f),
                    (.011f, 0, span * .316f, .019f), (.063f, 0, span * .253f, .003f));
                fins.Hull(Wedge, x * .904f, -.029f - sweep * .156f, span * .132f, .091f,
                    -.012f, .021f, Steel, f.Stripe, .123f, side * 17);
                float edge = side * beam;
                if (tier == 2)
                {
                    float pod = edge * 1.038f;
                    b.Loft(pod, Steel, f.Plate, .75f,
                        (-1.012f, 0, .035f, .031f), (-.818f, 0, .074f, .091f),
                        (-.368f, 0, .093f, .109f), (.123f, 0, .077f, .084f), (.376f, 0, .006f, .014f));
                    b.Hull(Pierced, pod, -.346f, .035f, .452f, .06f, .115f, Joint, f.Stripe, .155f);
                    b.Hull(Wedge, pod * 1.183f, -.741f, beam * .87f, .236f, -.016f, .026f,
                        Steel, f.Plate, .17f, side * (faction == 1 ? 51 : 31));
                }
                if (strategic)
                {
                    if (tier >= 3)
                        FlightRail(b, V(edge * .77f, h * .65f, -.64f), V(edge * 1.11f, h, .147f),
                            V(edge * .78f, h * .64f, 1.221f), beam * .39f, h * .45f, faction, f);
                    for (int j = 0; j < 6; j++)
                    {
                        float z = -.174f + j * .173f;
                        b.Hull(Circle12, edge * .288f, z, .055f, .061f, deck - .025f, deck + .013f, Steel, f.Plate, .11f);
                        b.Box(edge * .288f, z, .023f, .004f, deck + .013f, deck + .016f, j == 5 ? Warning : Joint);
                        tips[(5 - j) * 2 + (side < 0 ? 1 : 0)] = V(edge * .288f, deck + .016f, z);
                    }
                }
                else
                {
                    b.Hull(Wedge, edge * .281f, -.577f, beam * .174f, .142f, deck - .041f, deck + .011f, Steel, f.Plate);
                    b.Panel(edge * .281f, -.563f, beam * .121f, .092f, deck + .018f, f);
                }
                float dome = edge * .378f;
                b.Hull(Armor(faction), dome, length * .738f, beam * .227f, length * .169f,
                    h * .414f, h * .916f, f.Plate, f.Carbon, .118f, -side * 6);
                b.Box(dome, length * .738f, beam * .092f, length * .113f, h * .914f, h * .949f, f.Core, -side * 6);
                b.Box(edge * .62f, -.17f, .02f, strategic ? .724f : .486f, h * .638f, h * .933f, f.Stripe);
            }
            Vector3 bow = V(0, 0, length + .024f);
            b.Tube(bow - Vector3.forward * .14f, bow, beam * .295f, beam * .164f, Steel, 10, Joint);
            Socket(design, strategic ? 1 : 0, bow, Vector3.forward);
            if (strategic) Socket(design, 0, tips, Vector3.up);
            Articulate(design, fins, V(0, 0, nose), Motion.Flap);
        }
    }
}
