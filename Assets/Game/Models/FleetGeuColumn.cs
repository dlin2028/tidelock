using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private static void GeuFoldedDeck(Forge b, Finish f, float x, float floor, float seam, float roof,
            float w, float rear, float nose, float crown, float aft, float front)
        {
            float center = (rear + nose) * .5f, length = (nose - rear) * .5f;
            b.Shell(x, f.Plate, f.Edge, .32f, (floor, center, w * .89f, length * .94f),
                (seam, center, w, length), (roof, (aft + front) * .5f, crown, (front - aft) * .5f));
        }

        private void GeuMobile(Design design, Spec d, int tier, Finish f)
        {
            // Planforms are local to the model. A long deck or a narrower track
            // stance must not change navigation, selection radius or construction cost.
            design.Profile = d.Role switch
            {
                Role.Fighter when d.Layer == Layer.Air => V(.955f, .86f, 1.076f),
                Role.Gunship or Role.Transport when d.Layer == Layer.Air => V(.958f, .944f, 1.063f),
                _ when d.Layer == Layer.Air => V(1.042f, .924f, 1.03f),
                _ when d.Layer == Layer.Sub => V(.87f, .87f, 1.09f),
                Role.Carrier or Role.Battleship => V(.642f, .597f, 1.196f),
                Role.Sonar => V(.81f, .77f, 1.075f),
                _ when d.Layer == Layer.Naval => V(.718f, .654f, 1.157f),
                Role.Ark or Role.Behemoth => V(.834f, 1, 1.091f),
                Role.Scout => V(.849f, .874f, 1.083f),
                Role.Engineer when d.MadeAt == Branch.Naval => V(.788f, .826f, 1.151f),
                Role.Engineer => V(.793f, .831f, 1.12f),
                Role.Heavy => V(.778f, .701f, 1.132f),
                Role.Tank => V(.784f, .807f, 1.132f),
                Role.Artillery when tier == 1 => V(.758f, .801f, 1.153f),
                Role.Artillery or Role.Jammer => V(.876f, .809f, 1.045f),
                _ => V(.812f, .834f, 1.099f)
            };
            if (d.Layer == Layer.Air) GeuAirGroup(design, d, tier, f);
            else if (d.Layer is Layer.Naval or Layer.Sub) GeuFlotilla(design, d, tier, f);
            else if (d.Role is Role.Behemoth or Role.Ark)
            {
                Crawler(design, d, 0, f);
                if (d.Role == Role.Behemoth)
                {
                    // The side towers overlook the factory equipment and central siege mount.
                    if (d.Guns.Length > 3)
                    {
                        // Reuse the patrol gun at its actual size above each track sponson.
                        float ratio = .936f / ScaleOf(d);
                        for (int side = -1; side <= 1; side += 2)
                            GeuMount(design, d, f, side < 0 ? 1 : 3, V(side * .96f, .68f, -.67f),
                                .35f * ratio, 1.147f * ratio, rise: .24f);
                    }
                    else GeuMount(design, d, f, 1, V(-.52f, .91f, -.54f), .194f, .539f, rise: .554f);
                    GeuMount(design, d, f, 2, V(.52f, .91f, -.54f), .168f, .396f, rise: .112f);
                }
                else AuxiliaryMounts(design, d, d.Guns.Length, f);
                GeuFoundry(design, d, f);
            }
            else GeuColumn(design, d, tier, f);
        }

        // The same exposed driver station sits in the buggy, patrol vehicle
        // and heavy crawler. Keep its world height when changing chassis scale.
        private static float GeuCabHeight(Design design, Spec d) =>
            Mathf.Clamp(.137f / (d.Radius * design.Profile.y), .075f, .26f);

        // The stepped seat is fixed to the deck. The fork turns on the seat and
        // the open space between its arms lets the rack pitch on its cross shaft.
        private void GeuMount(Design design, Spec d, Finish f, int slot, Vector3 root, float size,
            float length, bool inverted = false, float rise = 0)
        {
            if (slot >= d.Guns.Length) return;
            Gun gun = d.Guns[slot];
            int count = Mathf.Max(1, gun.Barrels);
            bool rack = gun.Kind is ShotKind.Rocket or ShotKind.AntiMissile;
            bool mortar = gun.Kind == ShotKind.Shell && d.Role == Role.Artillery;
            bool ship = d.Layer == Layer.Naval || d.HullLength > 0;
            size *= inverted ? .71f : ship ? .72f : rack ? .78f : .9f;
            if (rise > 0 && (d.Id == "0.battleship3" || d.Id == "1.battleship3" || d.Id == "2.battleship3" || d.Id == "3.battleship3") && d.HullLength > 0 && gun.Deck.Active)
            {
                HinterlandFoundation(design.Hull, f, root, rise, size, gun.Deck.Main);
                root.y += rise;
            }
            else if (rise > 0 && (d.Id == "1.battlecruiser3" || d.Id == "2.battlecruiser3" || d.Id == "3.battlecruiser3") && gun.Deck.Active)
            {
                if (gun.Deck.Main) HinterlandFoundation(design.Hull, f, root, rise, size, true);
                else BreakPulseLauncher(design.Hull, f, root, rise, size);
                root.y += rise;
            }
            else if (rise > 0 && d.Id == "0.battlecruiser3" && gun.Deck.Active)
            {
                FortyFathomsFoundation(design.Hull, f, root, rise, size, gun.Deck.Main);
                root.y += rise;
            }
            else if (rise > 0)
            {
                design.Hull.Tube(root - Vector3.up * .015f, root + Vector3.up * (rise * .78f),
                    size * .98f, size * .78f, f.Plate, 10);
                root.y += rise;
                design.Hull.Tube(root - Vector3.up * (rise * .25f), root, size * .76f, size * .78f, Steel, 10);
            }
            float y = size * (inverted ? -.78f : rack ? .91f : mortar ? .885f : .632f);
            float w = size * (rack ? 1.28f : .91f);
            float spacing = w * (rack ? 1.72f : 1.21f) / count;
            // Keep the articulated assemblies compact, with a long tapered silhouette.
            length *= inverted ? .88f : rack ? 1.02f : mortar ? 1.26f : ship ? 1.17f : 1.235f;
            float r = Mathf.Min(spacing * .267f, size * (mortar ? .105f : rack ? .159f : .073f));
            var cradle = new Forge();
            cradle.Hull(Circle12, 0, 0, size * .81f, size * .81f, -size * .21f, size * .18f, Joint, Steel);
            if (!inverted && !rack)
            {
                GeuFoldedDeck(cradle, f, 0, .04f * size, y * .41f, y * .66f, w, -size,
                    size * .27f, w * .84f, -size * .74f, -size * .08f);
                cradle.Box(0, -size * .28f, w * .59f, size * .055f, y * .65f, y * .69f, f.Stripe);
                cradle.Hull(Chamfer, -w * .58f, -size * .63f, w * .23f, size * .21f, y * .59f, y * 1.14f, Joint, f.Plate);
                cradle.Box(-w * .58f, -size * .412f, w * .139f, size * .019f, y * .91f, y * 1.07f, Glass);
                // The armored cheeks flank a central opening for the elevating
                // mantlet. A low rear bustle carries the radio and sight drives.
                float halfBreech = (count - 1) * .5f * spacing + r * 1.84f;
                float cheek = (w - halfBreech) * .5f;
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * (halfBreech + cheek);
                    cradle.Loft(x, f.Plate.Shade(.84f), f.Plate, .32f,
                        (-.85f * size, .58f * y, .69f * cheek, .287f * y),
                        (-.396f * size, .69f * y, cheek, .492f * y),
                        (.141f * size, .743f * y, cheek, .476f * y),
                        (.643f * size, .83f * y, .703f * cheek, .225f * y),
                        (.799f * size, .842f * y, .526f * cheek, .096f * y));
                }
                if (d.Role == Role.Heavy && slot == 0)
                {
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float rail = s * w;
                        cradle.Hull(Chamfer, rail, -.28f * size, size * .228f, size * .659f,
                            .08f * size, .91f * y, f.Plate, f.Edge);
                        cradle.Box(rail, -.166f * size, size * .198f, size * .055f, .91f * y, .935f * y, f.Stripe);
                        cradle.Panel(rail, -.604f * size, size * .161f, size * .188f, .925f * y, f);
                    }
                    if (d.Tier == 3)
                        GeuCase(cradle, f, .26f * size, -.7f * size, y * .59f, .348f * size, .26f * size, .18f * size);
                }
            }
            Vector3 axis = V(0, y, (rack ? -.08f : .36f) * size);
            float fork = w * (rack ? .98f : .865f);
            Vector3 axle = Vector3.right * fork;
            cradle.Tube(axis - axle, axis + axle, size * .136f, size * .136f, Joint, 10);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 joint = axis + s * axle;
                if (rack)
                {
                    // Avoid the swept volume below the pitching tail.
                    cradle.Tube(V(s * size * .51f, .07f * size, 0), V(s * fork, .32f * size, axis.z),
                        size * .21f, size * .14f, f.Plate, 6);
                    cradle.Box(s * fork, axis.z, .105f * size, .184f * size, .267f * size, y, f.Plate);
                    cradle.Tube(V(.566f * s, .114f, -.571f) * size, joint,
                        .124f * size, .069f * size, Steel, 6);
                }
                else cradle.Tube(s * axle * .71f, joint, size * .19f, size * .122f, f.Plate, 6);
                Vector3 pin = s * Vector3.right * size;
                cradle.Tube(joint - pin * .11f, joint + pin * .11f, size * .191f, size * .177f, f.Plate, 10, Steel);
                cradle.Tube(joint + pin * .1f, joint + pin * .149f, size * .111f, size * .086f, Joint, 8, f.Edge);
            }
            if (!inverted && slot == 0)
            {
                cradle.BeginCloseUp();
                SightHead(cradle, f, axis + axle + Vector3.up * (.145f * size), .326f * size);
                if (!ship)
                {
                    Vector3 radio = rack ? axis - axle + Vector3.up * (.141f * size)
                        : V(-w * .58f, y * 1.124f, -size * .63f);
                    RadioWhip(cradle, radio, Mathf.Min(.692f, 1.665f * size));
                    if (!rack)
                        RadioWhip(cradle, V(w * .69f, y * .857f, -size * .655f), 1.013f * size, .225f);
                    if (!rack && d.Role is (Role.Tank or Role.Heavy))
                    {
                        // A small bank of outward-canted smoke dischargers on each flank.
                        for (int s = -1; s <= 1; s += 2)
                        for (int j = 0; j < 3; j++)
                        {
                            Vector3 start = V(s * w * .954f, .643f * y, size * (.147f - .146f * j));
                            Vector3 lip = start + V(s * .24f, .214f, .12f - .041f * j) * size;
                            cradle.Tube(start, lip, size * .069f, size * .056f, Joint, 6, Dark);
                        }
                    }
                }
            }
            Articulate(design, cradle, root, Motion.Traverse, slot);
            var head = new Forge();
            var housing = rack ? null : new Forge();
            if (!inverted && !rack)
            {
                float width = (count - 1) * spacing * .5f + r * 1.79f;
                housing.Hull(Chamfer, 0, .073f * size, width, .233f * size,
                    -.203f * size, .179f * size, f.Plate, f.Plate, .28f);
            }
            var tips = new Vector3[count];
            bool separate = !rack && count > 1 && !gun.Linked;
            for (int i = 0; i < count; i++)
            {
                int lane = i % 2 == 0 ? count - 1 - i / 2 : i / 2;
                float x = (lane - (count - 1) * .5f) * spacing;
                Vector3 At(float t) => V(x, 0, length * t);
                tips[i] = At(1);
                if (rack)
                {
                    float box = Mathf.Min(r * 1.31f, spacing * .476f);
                    float back = Mathf.Min(size * .48f, length * .3f);
                    head.Box(x, (length * .92f - back) * .5f, box, (length * .92f + back) * .5f, -box, box, f.Plate);
                    head.Box(x, length * .76f, box * 1.03f, length * .029f, -box * 1.04f, box * 1.04f, f.Stripe);
                    head.Tube(At(.90f), At(1), r, r, Steel, 10, Dark);
                    head.Tube(V(x, 0, -.96f * back), V(x, 0, -back * 1.17f), r, r, Joint, 10, Dark);
                }
                else
                {
                    // The collar elevates on the cross shaft. Only the inner tube slides.
                    // Keep its heel inside the collar throughout the recoil stroke.
                    housing.Tube(At(-.08f), At(.19f), r * 1.68f, r * 1.48f, f.Plate, 10, Steel);
                    housing.Tube(At(.17f), At(.216f), r * 1.54f, r * 1.48f, Joint, 10, Steel);
                    head.Tube(At(.08f), At(.41f), r * 1.17f, r, Steel, 10, Joint);
                    head.Tube(At(.4f), At(.96f), r * .82f, r * .69f, mortar ? f.Plate : Steel, 10);
                    head.Tube(At(.44f), At(.472f), r, r, f.Stripe, 10);
                    head.Tube(At(.917f), At(.975f), r * .93f, r * .86f, Joint, 10, Steel);
                    head.Tube(At(.97f), At(1), r * .68f, r * .68f, Joint, 10, Dark);
                }
                if (!separate && i < count - 1) continue;
                Articulate(design, head, root + axis, Motion.Gun, slot, axis: axis, tips: tips, barrel: separate ? i : -1);
                if (i < count - 1) head = new Forge();
            }
            if (gun.Battery && world.SiegeRules)
                BatteryLoader(design, housing, f, root, axis, slot, count, spacing, length, r, r * 1.74f);
            if (housing != null) Articulate(design, housing, root + axis, Motion.Housing, slot, axis: axis);
        }

        private void GeuAxles(Design design, Finish f, float span, float radius, params float[] rows)
        {
            var b = design.Hull;
            float h = radius + .012f, width = radius * .411f;
            float along = radius * design.Profile.y / design.Profile.z;
            design.Contact = (Plume.Tire, span, width);
            foreach (float z in rows)
            {
                b.Tube(V(-span, h, z), V(span, h, z), .059f, .059f, Joint, 8);
                for (int s = -1; s <= 1; s += 2)
                {
                    var axle = new Forge();
                    float x = s * span, edge = width * s;
                    // Keep the tire circular after the hull is profiled. The fixed
                    // flare follows the same radius with room for suspension travel.
                    Vector3 Arch(int i, float scale, float lateral)
                    {
                        float a = i * Mathf.PI / 8;
                        return V(x + edge * lateral, h + radius * scale * Mathf.Sin(a),
                            z + along * scale * Mathf.Cos(a));
                    }
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 a = Arch(i, 1.21f, 1.39f), c = Arch(i + 1, 1.21f, 1.39f);
                        b.Quad(a, c, Arch(i + 1, 1.077f, 1.39f), Arch(i, 1.077f, 1.39f), f.Plate, Vector3.right * s);
                        b.Quad(a, Arch(i, 1.21f, -1), Arch(i + 1, 1.21f, -1), c, f.Plate,
                            a - V(a.x, h, z));
                    }
                    b.Box(x, z - along * 1.18f, width * 1.19f, radius * .039f, h * .387f, h * 1.203f, Dark);
                    Vector3 At(float k) => V(edge * k, 0, 0);
                    // Keep the tread crests at the rolling radius used by Motion.Wheel.
                    axle.Tube(At(-1), At(.86f), radius * .97f, radius * .97f, Dark, 16);
                    axle.Tube(At(.85f), At(1.05f), radius * .97f, radius * .86f, Dark, 16);
                    for (int i = 0; i < 18; i++)
                    {
                        float a = Mathf.PI * i / 9;
                        Vector3 radial = V(0, Mathf.Sin(a), Mathf.Cos(a)) * radius;
                        Vector3 tread = radial * (1 - .011f / radius);
                        Vector3 skew = V(0, -tread.z, tread.y) * .095f;
                        axle.Tube(At(-1.01f) + tread - skew, At(.958f) + tread + skew, .011f, .011f, Dark.Shade(1.29f), 4);
                        if (i % 3 == 0)
                            axle.Tube(At(1.12f) + radial * .433f, At(1.21f) + radial * .433f, .009f, .009f, Steel, 5);
                    }
                    axle.Tube(At(1.03f), At(1.15f), radius * .664f, radius * .596f, Steel, 12, f.Plate);
                    axle.Tube(At(1.14f), At(1.26f), radius * .314f, radius * .27f, Joint, 8, Steel);
                    b.Tube(V(x * .6f, .31f, z - .13f), V(x - edge, h, z), .036f, .038f, Steel, 6);
                    MountWheel(design, axle, V(x, h, z), edge * 1.26f, f);
                }
            }
        }

        // Separate sprung bogies leave a visible break between the moving belts.
        private void GeuBogies(Design design, Finish f, float span, float length, params float[] rows)
        {
            var b = design.Hull;
            var left = new Forge();
            var right = new Forge();
            float w = .158f;
            design.Contact = (Plume.Tread, span, w);
            foreach (float z in rows)
            for (int s = -1; s <= 1; s += 2)
            {
                var belt = s < 0 ? left : right;
                float x = span * s;
                b.Tube(V(x * .42f, .285f, z + .07f), V(x, .18f, z), .119f, .073f, Steel, 8);
                b.Loft(x, Dark, Joint, .29f, (z - length, .196f, w, .064f),
                    (z - length * .92f, .176f, w, .106f), (z - length * .67f, .168f, w, .141f),
                    (z + length * .67f, .168f, w, .141f), (z + length * .92f, .176f, w, .099f),
                    (z + length, .201f, w, .05f));
                for (int end = -1; end <= 1; end += 2)
                for (int link = 0; link < 4; link++)
                {
                    float at = z + end * length * (1 - .055f * Mathf.Abs(2 - link));
                    b.Box(x, at, w + .012f, .016f, .055f + link * .057f, .094f + link * .057f, Joint);
                }
                int rollers = length >= .49f ? 5 : 4;
                float pitch = length * 1.43f / (rollers - 1);
                for (int j = 0; j < rollers; j++)
                {
                    Vector3 hub = V(x + s * w, .158f, z + (j - (rollers - 1) * .5f) * pitch);
                    float r = Mathf.Min(pitch * .448f * design.Profile.z / design.Profile.y, .116f);
                    var axis = Vector3.right * s;
                    b.Roller(design.Profile, hub - axis * .074f, hub + axis * .013f, r, r, Dark, 12, Steel);
                    b.Roller(design.Profile, hub + axis * .011f, hub + axis * .031f, r * .566f, r * .429f, Joint, 8, f.Plate);
                }
                int links = Mathf.FloorToInt(length * 7);
                for (int j = -links; j <= links; j++)
                    belt.Box(x, z + .1f * j, w + .012f, .037f, .002f, .043f, Joint);
                b.Hull(Chamfer, x, z, w * 1.1f, length * .93f, .29f, .38f, f.Plate, f.Edge);
                b.Box(x, z + length * .32f, w * .82f, length * .074f, .38f, .388f, f.Stripe);
            }
            Articulate(design, left, Vector3.zero, Motion.Drive, -1);
            Articulate(design, right, Vector3.zero, Motion.Drive, 1);
        }

        private void GeuAugers(Design design, Finish f, float span)
        {
            var b = design.Hull;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * span;
                var screw = new Forge();
                screw.Tube(V(0, 0, -1.02f), V(0, 0, 1.02f), .167f, .167f, Joint, 16);
                Vector3 Edge(int i, float radius)
                {
                    // Five radians per unit, matching the odometer in Motion.Auger.
                    float theta = i * (5f / 24f) * s;
                    return V(Mathf.Cos(theta) * radius, Mathf.Sin(theta) * radius, i / 24f);
                }
                for (int i = -24; i < 24; i++)
                {
                    Vector3 foot = Edge(i, .16f), tip = Edge(i, .225f);
                    Vector3 next = Edge(i + 1, .225f), bottom = Edge(i + 1, .16f);
                    screw.Quad(foot, tip, next, bottom, Steel, Vector3.forward);
                    screw.Quad(bottom, next, tip, foot, f.Edge, Vector3.back);
                }
                Articulate(design, screw, V(x, .227f, 0), Motion.Auger, s);
                for (int end = -1; end <= 1; end += 2)
                {
                    b.Tube(V(x, .227f, end), V(x, .227f, end * 1.19f), .171f, .05f, Steel, 12, f.Stripe);
                    b.Tube(V(x * .45f, .328f, end * .804f), V(x, .227f, end * 1.071f), .078f, .073f, Joint, 6);
                }
                b.Hull(Chamfer, x, 0, .172f, .97f, .453f, .493f, Joint, f.Plate);
                b.Box(x, .742f, .155f, .064f, .49f, .505f, f.Stripe);
            }
        }

        // A short wheelbase leaves enough clearance for the Waymark's tight turns.
        // The mast slews above the protective frame and the rear power pack.
        private void GeuScout(Design design, Spec d, Finish f)
        {
            var b = design.Hull;
            design.Width = .662f;
            GeuAxles(design, f, .447f, .229f, -.622f, .622f);
            GeuFoldedDeck(b, f, 0, .169f, .35f, .511f, .34f, -.923f, .936f, .284f, -.861f, .652f);
            GeuCab(b, f, 0, .113f, .49f, .25f, .276f, GeuCabHeight(design, d));
            b.Panel(0, -.568f, .203f, .193f, .523f, f);
            b.Box(0, .928f, .265f, .049f, .242f, .343f, Joint);
            b.Box(0, .973f, .135f, .011f, .259f, .314f, Dark);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .307f;
                b.Tube(V(x, .459f, .56f), V(x, .777f, .219f), .026f, .026f, Steel, 6);
                b.Tube(V(x, .777f, .219f), V(x, .777f, -.269f), .026f, .026f, Joint, 6);
                b.Tube(V(x, .777f, -.269f), V(x, .462f, -.679f), .026f, .026f, Steel, 6);
                GeuCase(b, f, s * .411f, 0, .248f, .113f, .227f, .193f);
                b.Box(s * .202f, .977f, .042f, .007f, .264f, .314f, Lamp);
                b.Hull(Chamfer, s * .371f, -.53f, .114f, .302f, .539f, .587f, Joint, f.Plate);
                b.Box(s * .371f, -.658f, .099f, .06f, .587f, .595f, f.Stripe);
            }
            RadioWhip(b, V(-.358f, .586f, -.747f), .877f, .19f);
            RadioWhip(b, V(.358f, .586f, -.532f), .533f);
            b.Box(0, -.269f, .323f, .06f, .753f, .801f, Joint);
            b.Post(0, -.269f, .791f, .956f, .022f, Steel);
            var optics = new Forge();
            optics.Hull(Chamfer, 0, 0, .134f, .081f, -.048f, .042f, f.Plate, f.Edge);
            optics.Box(0, .078f, .117f, .012f, -.029f, .038f, Glass);
            optics.Tube(V(-.059f, .01f, .081f), V(-.059f, .01f, .116f), .035f, .031f, Steel, 10, Glass);
            optics.Box(.074f, .092f, .021f, .005f, -.008f, .019f, Lamp);
            Articulate(design, optics, V(0, .993f, -.269f), Motion.Beacon);
        }

        private static void GeuLightGuard(Forge b, Finish f, float x, float z, float y)
        {
            b.Box(x, z, .099f, .042f, y - .037f, y + .018f, Joint);
            b.Box(x, z, .108f, .053f, y + .012f, y + .028f, f.Plate);
            for (int i = -1; i <= 1; i += 2)
                b.Box(x + .036f * i, z + .043f, .022f, .007f, y - .024f, y + .003f, Lamp);
        }

        private void GeuCarrier(Design design, Spec d, Finish f)
        {
            // Marshline runs on the seabed. The low side rails leave the load bay clear.
            var b = design.Hull;
            GeuBogies(design, f, .619f, .563f, -.589f, .589f);
            GeuFoldedDeck(b, f, 0, .126f, .44f, .651f, .493f, -1.19f, 1.196f, .419f, -1.139f, .796f);
            b.Hull(Chamfer, 0, -.645f, .395f, .455f, .618f, .683f, Joint, Dark);
            b.Box(0, -1.164f, .353f, .038f, .169f, .574f, Joint);
            b.Tube(V(-.317f, .164f, -1.208f), V(.317f, .164f, -1.208f), .045f, .045f, Steel, 8);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .593f;
                b.Hull(Chamfer, x, -.004f, .18f, 1.063f, .365f, .499f, f.Plate, f.Edge);
                b.Panel(x, .075f, .116f, .228f, .504f, f);
                b.Box(x, .736f, .155f, .079f, .498f, .512f, f.Stripe);
                GeuLightGuard(b, f, x, 1.044f, .46f);
                b.Hull(Chamfer, s * .181f, -.637f, .172f, .406f, .677f, .724f, Steel, f.Plate);
                b.Box(s * .181f, -.831f, .159f, .042f, .723f, .733f, f.Stripe);
                for (int hinge = -1; hinge <= 1; hinge += 2)
                    b.Box(s * .349f, -.648f + .257f * hinge, .034f, .068f, .663f, .733f, Steel);
                b.Box(.165f * s, -1.204f, .157f, .012f, .205f, .553f, f.Plate);
                b.Box(.165f * s, -1.219f, .114f, .008f, .391f, .431f, Warning);
            }
            GeuMount(design, d, f, 0, V(0, .666f, .375f), .289f, .855f);
        }

        // The Rivet family shares a sealed cab and tool pivots. Airworks delivers a
        // land vehicle too, so the distinguishing gear lives on the load deck.
        private void GeuWorkshop(Design design, Spec d, int tier, Finish f)
        {
            var b = design.Hull;
            bool shore = d.MadeAt == Branch.Naval;
            float deck = shore ? .564f : .526f;
            float span = shore ? .701f : .511f;
            design.Width = shore ? 1.079f : .842f;
            if (shore) GeuAugers(design, f, span);
            else if (d.MadeAt == Branch.Land && tier >= 2)
                GeuBogies(design, f, span, .517f, -.553f, .553f);
            else if (d.MadeAt == Branch.Air)
                GeuAxles(design, f, span, .195f, -.84f, -.421f, .277f, .704f);
            else GeuAxles(design, f, span, .224f, -.73f, -.1f, .641f);

            GeuFoldedDeck(b, f, 0, .157f, .324f, deck, shore ? .472f : .389f, -1.06f, 1.043f,
                .374f, -1.004f, .926f);
            float cab = Mathf.Max(.187f, GeuCabHeight(design, d));
            float width = .222f + .19f * cab;
            GeuCab(b, f, 0, .421f, deck - .008f, width, .243f, cab);
            SightHead(b, f, V(-width * .46f, deck + cab - .017f, .354f), .151f);
            RadioWhip(b, V(width * .644f, deck + cab - .02f, .317f), .681f);
            b.Box(0, .566f, width * .56f, .024f, deck + cab - .004f, deck + cab + .003f, f.Stripe);
            b.Panel(0, .843f, .19f, .071f, deck + .005f, f);
            b.Hull(Chamfer, 0, -.708f, .313f, .29f, deck - .021f, deck + .119f, Joint, f.Plate);
            b.Panel(0, -.719f, .216f, .175f, deck + .128f, f);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .523f;
                float half = shore ? .267f : .179f;
                float rail = s * (shore ? .617f : span);
                b.Hull(Chamfer, rail, -.021f, half, 1.018f, deck - .047f, deck + .009f, Joint, f.Plate);
                b.Box(rail, .702f, half * .751f, .034f, deck + .008f, deck + .018f, f.Stripe);
                GeuCatwalk(b, rail + s * (half - .035f), .155f, .53f, deck + .007f, ServiceHeight(d, design.Profile.y));
                GeuLightGuard(b, f, rail, .961f, deck - .014f);
                b.Hull(Chamfer, x, -.16f, .168f, .224f, deck, deck + .157f, Joint, f.Plate);
                if (s > 0 || tier >= 2)
                {
                    b.Post(x, -.16f, deck + .121f, deck + .221f, .121f, Steel);
                    EngineerArm(design, V(x, deck + .219f, -.16f), .811f + tier * .094f, f);
                }
                else
                {
                    b.Post(x, -.16f, deck + .146f, deck + .417f, .05f, Steel);
                    GeuLightGuard(b, f, x, -.16f, deck + .421f);
                }
            }
            GeuEngineer(b, d.MadeAt, tier, deck, f);
        }

        private void GeuColumn(Design design, Spec d, int tier, Finish f)
        {
            var b = design.Hull;
            GroundFrame frame = GroundFrame.For(d.Role, tier, 0);
            design.Length = frame.Length;
            design.Width = .81f;
            float deck = frame.Deck;
            if (d.Role == Role.Scout)
            {
                GeuScout(design, d, f);
                return;
            }
            if (d.Role == Role.Engineer)
            {
                GeuWorkshop(design, d, tier, f);
                return;
            }

            switch (d.Id)
            {
                case "0.tank1":
                    GeuAxles(design, f, .541f, .231f, -.824f, -.343f, .271f, .765f);
                    GeuFoldedDeck(b, f, 0, .156f, .343f, .557f, .438f, -1.062f, 1.096f, .384f, -.966f, .714f);
                    // The crew cell continues the slope of the glacis up to
                    // the driver's vision blocks, below the line of the guns.
                    b.Loft(0, f.Plate.Shade(.91f), f.Plate, .29f,
                        (.132f, .541f, .361f, .038f), (.314f, .597f, .368f, .081f),
                        (.552f, .585f, .342f, .075f), (.967f, .462f, .337f, .019f));
                    GeuCab(b, f, -.162f, .471f, .633f, .143f, .137f, .101f);
                    b.Hull(Chamfer, .163f, .444f, .114f, .136f, .641f, .686f, Steel, f.Plate);
                    b.Panel(.163f, .444f, .105f, .124f, .693f, f);
                    for (int i = 0; i < 3; i++)
                        b.Box(-.262f + i * .096f, .617f, .039f, .014f, .681f, .712f, Glass);
                    b.Panel(0, -.756f, .193f, .133f, .563f, f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float x = s * .534f;
                        b.Hull(Chamfer, x, -.017f, .174f, 1.032f, .467f, .539f, Joint, f.Plate);
                        GeuCase(b, f, s * .492f, -.756f, .535f, .136f, .207f, .119f);
                        // Armored stowage and a recessed crew step between the axle pairs.
                        b.Hull(Chamfer, s * .522f, -.036f, .127f, .116f, .196f, .478f, Joint, f.Plate);
                        b.Box(.651f * s, -.036f, .008f, .103f, .255f, .415f, f.Plate);
                        b.Box(.657f * s, -.036f, .008f, .081f, .285f, .312f, Dark);
                        b.Box(.653f * s, -.036f, .043f, .121f, .185f, .208f, Steel);
                        GeuCatwalk(b, s * .666f, -.524f, .426f, .536f, ServiceHeight(d, design.Profile.y) * .644f);
                        b.Box(x, .687f, .139f, .039f, .538f, .548f, f.Stripe);
                        b.Panel(x, .236f, .093f, .198f, .544f, f);
                        GeuLightGuard(b, f, x, .982f, .496f);
                        b.Tube(V(.232f * s, .257f, .977f), V(.232f * s, .257f, 1.12f), .049f, .047f, Joint, 8, Steel);
                    }
                    // Clear the driver's hatch as the bank traverses over the bow.
                    b.Shell(0, f.Plate, Joint, .36f, (.493f, -.13f, .414f, .464f),
                        (.608f, -.155f, .347f, .365f), (.645f, -.135f, .281f, .282f));
                    GeuMount(design, d, f, 0, V(0, .645f, -.135f), .35f, 1.147f, rise: .019f);
                    break;
                case "0.tank2":
                    GeuCarrier(design, d, f);
                    break;
                case "0.heavy2":
                    GeuBogies(design, f, .655f, .517f, -.613f, .613f);
                    GroundDeck(design, frame, d, f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float x = s * .489f;
                        b.Tube(V(x, .32f, .638f), V(x, .193f, 1.249f), .095f, .076f, Steel, 8);
                        StriderPiston(b, V(s * .651f, .419f, .738f), V(s * .716f, .397f, 1.202f), .044f);
                        b.Hull(Chamfer, x, 1.243f, .522f, .102f, .064f, .531f, f.Plate, f.Edge, .067f, s * -17);
                        b.Box(x, 1.261f, .495f, .115f, .059f, .13f, Steel, s * -17);
                        b.Box(x, 1.243f, .433f, .037f, .531f, .546f, Warning, s * -17);
                    }
                    GeuMount(design, d, f, 0, V(0, .51f, .124f), .49f, 1.57f);
                    // Independent cupola concentric with the main turret. The old
                    // rear seat fired into the plow or engine deck when traversing.
                    GeuMount(design, d, f, 1, V(0, .646f, .124f), .154f, .426f, rise: .344f);
                    break;
                case "0.heavy3":
                    GeuBogies(design, f, .63f, .383f, -.861f, 0, .861f);
                    GroundDeck(design, frame, d, f);
                    GeuVehicle(b, d.Role, tier, frame, f);
                    GeuMount(design, d, f, 0, V(0, deck + .067f, .056f), .597f, 1.807f);
                    GeuMount(design, d, f, 1, V(-frame.Axle, deck + .119f, -.987f), .167f, .417f, rise: .221f);
                    GeuCab(b, f, .571f, -.916f, .63f, .108f, .117f, GeuCabHeight(design, d));
                    for (int s = -1; s <= 1; s += 2)
                        GeuCatwalk(b, s * .859f, -.502f, .518f, deck + .061f, ServiceHeight(d, design.Profile.y));
                    break;
                default:
                    GeuSupport(design, d, tier, frame, f);
                    break;
            }
        }

        private const float CrosswireHeadOffset = .483f;

        private void GeuSupport(Design design, Spec d, int tier, GroundFrame frame, Finish f)
        {
            var b = design.Hull;
            bool train = d.Role == Role.Artillery && tier == 2;
            bool battery = d.Role == Role.AA && tier == 3;
            bool halfTrack = d.Role == Role.AA && tier == 2;
            if (d.Role == Role.Jammer)
            {
                // Keep the tracking heads over the fenders and below the
                // interceptor's traverse, with a clear view over the cab.
                design.Length = 1.472f;
                design.Width = CrosswireHeadOffset + .093f;
                GeuAxles(design, f, .385f, .177f, -1.134f, -.727f, .686f, 1.102f);
                b.Hull(Chamfer, 0, -.081f, .286f, 1.303f, .138f, .391f, Joint, Steel);
                b.Hull(Chamfer, 0, -.901f, .475f, .544f, .377f, .447f, Joint, f.Plate);
                b.Hull(Chamfer, 0, .945f, .489f, .487f, .361f, .417f, Joint, f.Plate);
                GeuCab(b, f, -.067f, 1.048f, .407f, .279f, .251f, .241f);
                GeuCase(b, f, .374f, .737f, .415f, .084f, .183f, .236f);
                GeuMount(design, d, f, 0, V(0, .447f, -.94f), .432f, 1.095f, rise: .272f);
                b.Post(0, .375f, .272f, .739f, .071f, Joint);
                b.Hull(Chamfer, 0, .375f, CrosswireHeadOffset, .081f, .663f, .764f, f.Plate, f.Edge);
                for (int s = -1; s <= 1; s += 2)
                {
                    GeuCase(b, f, s * .329f, .06f, .221f, .127f, .34f, .226f);
                    GeuLightGuard(b, f, s * .297f, 1.396f, .383f);
                    float x = s * CrosswireHeadOffset;
                    b.Tube(V(s * .055f, .457f, .375f), V(x, .664f, .375f), .032f, .025f, Steel, 6);
                    b.Box(s * .24f, .454f, .155f, .009f, .683f, .739f, Glass);
                    b.Shell(x, f.Plate, f.Edge, .28f, (.614f, .371f, .061f, .072f),
                        (.663f, .375f, .093f, .116f), (.766f, .375f, .093f, .116f),
                        (.81f, .36f, .064f, .078f));
                    b.Box(x, .491f, .065f, .009f, .677f, .751f, Joint);
                    b.Box(x, .501f, .048f, .006f, .692f, .735f, Glass);
                    b.Box(x, .365f, .057f, .018f, .809f, .816f, f.Stripe);
                }
                b.Post(0, .375f, .757f, .793f, .034f, Warning);
                return;
            }
            if (d.Role == Role.Artillery && !train)
            {
                // The Barrow's wide rear cradle tapers down to a single-seat
                // driving pod. Folded spades trail the two separate bogies.
                design.Width = 1.031f;
                design.Length = 1.211f;
                GeuAxles(design, f, .498f, .226f, .726f);
                GeuBogies(design, f, .723f, .484f, -.344f);
                b.Loft(0, Joint, f.Plate, .324f, (-.875f, .331f, .433f, .109f),
                    (-.635f, .332f, .587f, .166f), (-.134f, .346f, .572f, .137f),
                    (.418f, .309f, .381f, .169f), (1.013f, .316f, .322f, .149f));
                GeuCab(b, f, 0, .741f, .459f, .244f, .241f, .223f);
                GeuMount(design, d, f, 0, V(0, .511f, -.391f), .425f, .756f);
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Hull(Chamfer, s * .443f, .718f, .174f, .304f, .481f, .537f, Joint, f.Plate);
                    b.Box(s * .443f, .861f, .14f, .058f, .536f, .545f, f.Stripe);
                    GeuCase(b, f, s * .682f, -.317f, .382f, .163f, .353f, .214f);
                    b.Tube(V(s * .363f, .355f, -.662f), V(s * .907f, .225f, -1.053f), .076f, .06f, Joint, 6);
                    b.Hull(Chamfer, s * .907f, -1.053f, .16f, .088f, .077f, .342f, Steel, f.Plate, .115f, s * 36);
                    b.Box(s * .907f, -1.053f, .134f, .039f, .341f, .356f, Warning, s * 36);
                }
                return;
            }
            if (train)
            {
                design.Length = 1.565f;
                GeuAxles(design, f, .492f, .18f, .564f, 1.208f);
                GeuBogies(design, f, .524f, .416f, -.383f, -1.265f);
                b.Hull(Chamfer, 0, -.736f, .508f, .803f, .192f, .481f, Joint, f.Plate);
                b.Hull(Chamfer, 0, .93f, .49f, .594f, .17f, .439f, Joint, f.Plate);
                b.Post(0, .202f, .16f, .32f, .166f, Steel);
                b.Box(0, .202f, .136f, .425f, .21f, .297f, Steel);
                GeuCab(b, f, 0, 1.06f, .426f, .344f, .285f, .269f);
                RadioWhip(b, V(-.261f, .685f, .873f), .459f);
                b.Panel(0, .608f, .186f, .111f, .447f, f);
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Box(s * .496f, .906f, .124f, .565f, .389f, .451f, f.Plate);
                    GeuLightGuard(b, f, s * .412f, 1.473f, .411f);
                }
                GeuMount(design, d, f, 0, V(0, .503f, -.896f), .579f, 1.162f);
                return;
            }
            if (halfTrack)
            {
                GeuAxles(design, f, .479f, .246f, .718f);
                GeuBogies(design, f, .524f, .65f, -.427f);
            }
            else if (battery || d.Role == Role.Shield)
                GeuAxles(design, f, .543f, .174f, -.91f, -.532f, -.15f, .395f, .82f);
            else if (d.Role == Role.Radar)
                GeuBogies(design, f, .553f, .487f, -.52f, .52f);
            else GeuAxles(design, f, .502f, .222f, -.764f, -.194f, .68f);
            float y = halfTrack ? .531f : d.Role == Role.AA && tier == 1 ? .473f : .456f;
            b.Hull(Chamfer, 0, 0, .466f, frame.Length, .175f, y, Joint, f.Plate);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(s * .506f, .697f, .159f, .354f, y, y + .059f, f.Plate);
                b.Box(s * .506f, .735f, .14f, .055f, y + .055f, y + .067f, f.Stripe);
                if (d.Role == Role.AA)
                {
                    GeuLightGuard(b, f, s * .506f, 1.03f, y + .034f);
                    b.Hull(Chamfer, s * .484f, -.383f, .162f, .695f, y - .003f, y + .042f, Joint, f.Plate);
                }
            }
            if (d.Role == Role.Shield) GeuRecovery(b, y, f);
            else if (d.Role == Role.Radar)
            {
                RelayRig(design, d, y, f);
                GeuVehicle(b, d.Role, tier, frame, f);
            }
            else
            {
                float offset = battery ? -.22f : 0;
                GeuCab(b, f, offset, .735f, y - .008f, battery ? .159f : .221f, .19f, GeuCabHeight(design, d));
                float size = battery ? .55f : tier == 1 ? .374f : .447f;
                GeuMount(design, d, f, 0, V(0, y, -.412f), size, tier == 1 ? .674f : .95f, rise: .154f);
                if (battery)
                {
                    GeuMount(design, d, f, 1, V(.259f, y, .766f), .21f, .521f, rise: .379f);
                    // A low two-sided scanner clears the rails on an aft shot.
                    b.Post(0, -1.068f, y, .661f, .065f, Joint);
                    var scanner = new Forge();
                    scanner.Hull(Chamfer, 0, 0, .389f, .07f, -.065f, .096f, f.Plate, f.Edge);
                    for (int side = -1; side <= 1; side += 2)
                        scanner.Box(0, side * .069f, .323f, .01f, -.026f, .06f, Glass);
                    scanner.Box(0, 0, .121f, .044f, .094f, .104f, f.Stripe);
                    Articulate(design, scanner, V(0, .672f, -1.068f), Motion.Sweep);
                }
                else GeuCase(b, f, -.451f, -.773f, y, .159f, .214f, .196f);
            }
        }
    }
}
