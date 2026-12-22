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
            design.Profile = d.Role switch
            {
                Role.Fighter when d.Layer == Layer.Air => V(.955f, .86f, 1.076f),
                Role.Gunship or Role.Transport when d.Layer == Layer.Air => V(.958f, .944f, 1.063f),
                _ when d.Layer == Layer.Air => V(1.042f, .924f, 1.03f),
                _ when d.Layer == Layer.Sub => V(.87f, .87f, 1.09f),
                Role.Carrier or Role.Battleship => V(.642f, .597f, 1.196f),
                Role.Sonar => V(.81f, .77f, 1.075f),
                _ when d.Layer == Layer.Naval => V(.718f, .654f, 1.157f),
                Role.Ark or Role.Behemoth => FactoryRamp.FoundryProfile,
                Role.Scout => V(.849f, .874f, 1.083f),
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
                    if (d.Guns.Length > 3)
                    {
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

        private static float GeuCabHeight(Design design, Spec d) =>
            Mathf.Clamp(.137f / (d.Radius * design.Profile.y), .075f, .26f);

        private void GeuMount(Design design, Spec d, Finish f, int slot, Vector3 root, float size,
            float length, bool inverted = false, float rise = 0)
        {
            if (slot >= d.Guns.Length) return;
            Gun gun = d.Guns[slot];
            int count = Mathf.Max(1, gun.Barrels);
            // Surface combatants from all four factions use this mount.
            bool geu = f.Faction == 0;
            bool rack = gun.Kind is ShotKind.Rocket or ShotKind.AntiMissile;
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
            float y = size * (inverted ? -.78f : rack ? .91f : .632f);
            float w = size * (rack ? 1.28f : .91f);
            float spacing = w * (rack ? 1.72f : 1.21f) / count;
            length *= inverted ? .88f : rack ? 1.02f : ship ? 1.17f : 1.235f;
            float r = Mathf.Min(spacing * .267f, size * (geu && gun.Battery ? .125f : rack ? .159f : .073f));
            var cradle = new Forge();
            cradle.Hull(Circle12, 0, 0, size * .81f, size * .81f, -size * .21f, size * .18f, Joint, Steel);
            if (!inverted && !rack)
            {
                GeuFoldedDeck(cradle, f, 0, .04f * size, y * .41f, y * .66f, w, -size,
                    size * .27f, w * .84f, -size * .74f, -size * .08f);
                if (geu)
                {
                    cradle.Box(0, -size * .28f, w * .39f, size * .027f, y * .65f, y * .69f, f.Stripe);
                    cradle.Shell(-w * .58f, Joint, f.Plate, .53f, (y * .53f, -size * .63f, w * .26f, size * .24f),
                        (y * .97f, -size * .61f, w * .19f, size * .206f),
                        (y * 1.14f, -size * .643f, w * .146f, size * .152f));
                }
                else
                {
                    cradle.Box(0, -size * .28f, w * .59f, size * .055f, y * .65f, y * .69f, f.Stripe);
                    cradle.Hull(Chamfer, -w * .58f, -size * .63f, w * .23f, size * .21f, y * .59f, y * 1.14f, Joint, f.Plate);
                }
                cradle.Box(-w * .58f, -size * .412f, w * .139f, size * .019f, y * .91f, y * 1.07f, Glass);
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
                        float rail = s * w * .924f;
                        cradle.Loft(rail, f.Plate.Shade(.81f), f.Plate, .37f,
                            (-1.11f * size, .515f * y, .084f * size, .158f * y),
                            (-.792f * size, .568f * y, .216f * size, .381f * y),
                            (-.184f * size, .539f * y, .253f * size, .437f * y),
                            (.347f * size, .461f * y, .162f * size, .257f * y),
                            (.633f * size, .448f * y, .048f * size, .101f * y));
                        cradle.Box(rail, -.26f * size, size * .139f, size * .036f, .966f * y, .995f * y, f.Stripe);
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
                    cradle.Tube(V(s * size * .51f, .07f * size, 0), V(s * fork, .32f * size, axis.z),
                        size * .21f, size * .14f, f.Plate, 6);
                    if (geu)
                        cradle.Shell(s * fork, f.Plate, f.Plate, .46f,
                            (.267f * size, axis.z, .14f * size, .285f * size),
                            (y, axis.z, .093f * size, .139f * size));
                    else cradle.Box(s * fork, axis.z, .105f * size, .184f * size, .267f * size, y, f.Plate);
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
                SightHead(cradle, f, axis + axle + Vector3.up * (.145f * size), (geu ? .224f : .326f) * size);
                if (!ship)
                {
                    Vector3 radio = rack ? axis - axle + Vector3.up * (.141f * size)
                        : V(-w * .58f, y * 1.124f, -size * .63f);
                    RadioWhip(cradle, radio, Mathf.Min(.692f, 1.665f * size));
                    if (!rack)
                        RadioWhip(cradle, V(w * .69f, y * .857f, -size * .655f), 1.013f * size, .225f);
                    if (!rack && d.Role is (Role.Tank or Role.Heavy))
                    {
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
            if (rack && geu)
            {
                float half = (count - 1) * spacing * .5f + r;
                foreach (float z in new[] { .095f, .641f })
                    head.Tube(V(-half, -r, length * z), V(half, -r, length * z), r * .37f, r * .37f, Joint, 8);
            }
            for (int i = 0; i < count; i++)
            {
                int lane = i % 2 == 0 ? count - 1 - i / 2 : i / 2;
                float x = (lane - (count - 1) * .5f) * spacing;
                Vector3 At(float t) => V(x, 0, length * t);
                tips[i] = At(1);
                if (rack && geu)
                {
                    float back = Mathf.Min(size * .48f, length * .3f);
                    head.Tube(V(x, 0, -back), At(.945f), r * 1.24f, r * 1.17f, f.Plate, 12);
                    head.Tube(V(x, 0, -.83f * back), V(x, 0, -back * 1.06f), r * 1.27f, r * 1.12f, Joint, 12, Dark);
                    head.Tube(At(.617f), At(.665f), r * 1.26f, r * 1.26f, Steel, 12);
                    head.Tube(At(.842f), At(.864f), r * 1.24f, r * 1.24f, f.Stripe, 12);
                    head.Tube(At(.925f), At(.992f), r * 1.21f, r * 1.09f, Joint, 12, Steel);
                    head.Tube(At(.976f), At(1), r * .854f, r * .854f, Steel, 12, Dark);
                }
                else if (rack)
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
                    housing.Tube(At(-.08f), At(.19f), r * 1.68f, r * 1.48f, f.Plate, 10, Steel);
                    housing.Tube(At(.17f), At(.216f), r * 1.54f, r * 1.48f, Joint, 10, Steel);
                    head.Tube(At(.08f), At(.41f), r * 1.17f, r, Steel, 10, Joint);
                    head.Tube(At(.4f), At(.96f), r * .82f, r * .69f, Steel, 10);
                    head.Tube(At(.44f), At(.472f), r, r, f.Stripe, 10);
                    head.Tube(At(.917f), At(.975f), r * .93f, r * .86f, Joint, 10, Steel);
                    head.Tube(At(.97f), At(1), r * .68f, r * .68f, Joint, 10, Dark);
                }
                if (!separate && i < count - 1) continue;
                Articulate(design, head, root + axis, Motion.Gun, slot, axis: axis, tips: tips, barrel: separate ? i : -1);
                if (i < count - 1) head = new Forge();
            }
            if (gun.Battery)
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

        private void GeuScout(Design design, Finish f)
        {
            var b = design.Hull;
            design.Width = .662f;
            GeuAxles(design, f, .447f, .229f, -.622f, .622f);
            b.Loft(0, f.Plate.Shade(.84f), f.Plate, .47f,
                (-.972f, .346f, .269f, .086f), (-.834f, .359f, .347f, .167f),
                (-.459f, .348f, .351f, .178f), (-.268f, .354f, .397f, .194f),
                (.287f, .354f, .397f, .194f), (.548f, .35f, .348f, .172f),
                (.873f, .353f, .32f, .096f), (.987f, .349f, .256f, .045f));
            b.Panel(0, -.667f, .149f, .148f, .534f, f);

            // The windscreen follows the front roll hoop back from the bonnet.
            b.Shell(0, Glass, Glass, .4f, (.505f, 0, .348f, .509f), (.717f, -.052f, .261f, .321f));
            b.Shell(0, Joint, f.Plate, .465f, (.704f, -.052f, .276f, .34f),
                (.731f, -.052f, .281f, .344f), (.762f, -.067f, .235f, .288f));
            b.Tube(V(0, .517f, .495f), V(0, .724f, .264f), .011f, .009f, f.Plate, 6);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Tube(V(s * .324f, .492f, .479f), V(s * .238f, .717f, .239f), .025f, .018f, f.Plate, 6);
                b.Tube(V(s * .349f, .51f, -.122f), V(s * .261f, .717f, -.122f), .02f, .016f, Joint, 6);
                b.Tube(V(s * .329f, .475f, -.5f), V(s * .238f, .722f, -.34f), .044f, .03f, f.Plate, 6);
                b.Loft(s * .374f, Joint, f.Plate, .53f, (-.39f, .349f, .036f, .083f),
                    (-.292f, .349f, .087f, .13f), (.282f, .349f, .087f, .13f),
                    (.395f, .349f, .039f, .082f));
                for (int end = -1; end <= 1; end += 2)
                    b.Tube(V(s * .264f, .464f, end * .622f), V(s * .415f, .504f, end * .622f),
                        .027f, .015f, Joint, 6);
                b.Tube(V(s * .219f, .351f, .956f), V(s * .219f, .351f, .994f), .036f, .026f, Joint, 8, Lamp);
                b.Box(s * .149f, .009f, .035f, .149f, .76f, .764f, f.Stripe);
            }
            RadioWhip(b, V(-.236f, .516f, -.682f), .74f, .24f);
            RadioWhip(b, V(.236f, .516f, -.682f), .413f);
            const float mast = -.214f;
            b.Post(0, mast, .746f, .801f, .081f, Joint);
            b.Post(0, mast, .797f, .908f, .032f, Steel);
            var optics = new Forge();
            optics.Loft(0, Joint, f.Plate, .79f, (-.111f, 0, .048f, .04f),
                (-.047f, 0, .108f, .075f), (.05f, 0, .108f, .075f), (.085f, 0, .089f, .058f));
            optics.Tube(V(-.033f, 0, .081f), V(-.033f, 0, .109f), .05f, .041f, Dark, 12, Glass);
            optics.Tube(V(.049f, .011f, .082f), V(.049f, .011f, .099f), .022f, .02f, Steel, 8, Glass);
            Articulate(design, optics, V(0, .969f, mast), Motion.Beacon);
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
            var b = design.Hull;
            GeuBogies(design, f, .619f, .563f, -.589f, .589f);

            // A rising keel meets the glacis at a narrow spray rail.
            b.Loft(0, f.Plate.Shade(.74f), f.Plate, .48f,
                (-1.169f, .327f, .414f, .157f), (-.963f, .307f, .475f, .189f),
                (.617f, .303f, .47f, .185f), (.981f, .354f, .453f, .133f),
                (1.221f, .423f, .355f, .029f));
            b.Shell(0, f.Plate.Shade(.86f), f.Plate, .32f,
                (.328f, -.054f, .475f, 1.105f), (.435f, .026f, .581f, 1.194f),
                (.472f, .008f, .574f, 1.171f), (.609f, -.173f, .443f, .956f),
                (.645f, -.213f, .395f, .878f));
            b.Hull(Circle12, 0, .375f, .289f, .213f, .61f, .667f, f.Plate, Steel);
            b.Loft(0, Steel, f.Plate, .25f, (1.123f, .464f, .412f, .03f),
                (1.222f, .448f, .369f, .014f), (1.247f, .453f, .337f, .008f));

            // The full-width rear ramp sits between the track runs.
            b.Loft(0, Joint, Steel, .24f, (-1.188f, .382f, .353f, .211f),
                (-1.144f, .382f, .377f, .235f), (-1.066f, .382f, .366f, .232f));
            b.Loft(0, f.Plate, f.Plate, .26f, (-1.204f, .38f, .331f, .19f),
                (-1.184f, .38f, .342f, .201f));
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .612f;
                b.Loft(x, f.Plate.Shade(.79f), f.Plate, .49f,
                    (-1.159f, .409f, .139f, .061f), (-.993f, .439f, .191f, .106f),
                    (.466f, .439f, .191f, .106f), (.846f, .433f, .186f, .086f),
                    (1.088f, .41f, .167f, .064f), (1.163f, .42f, .097f, .023f));
                b.Box(x, .603f, .116f, .025f, .517f, .54f, f.Stripe);
                b.Tube(V(s * .137f, .186f, -1.195f), V(s * .313f, .186f, -1.195f),
                    .032f, .032f, Steel, 8, Joint);
                float door = s * .163f;
                b.Hull(Chamfer, door, -.574f, .162f, .398f, .622f, .655f, Joint, Joint);
                b.Hull(Chamfer, door, -.574f, .155f, .388f, .652f, .67f, Steel, f.Plate);
            }
            GeuMount(design, d, f, 0, V(0, .666f, .375f), .289f, .855f);
        }

        private void GeuWorkshop(Design design, Spec d, int tier, Finish f)
        {
            var b = design.Hull;
            const float deck = .526f, span = .511f;
            design.Width = .842f;
            if (tier >= 2)
                GeuBogies(design, f, span, .517f, -.553f, .553f);
            else GeuAxles(design, f, span, .224f, -.73f, -.1f, .641f);

            b.Loft(0, Joint, f.Plate, .43f,
                (-1.069f, .325f, .299f, .104f), (-.919f, .348f, .389f, .178f),
                (.68f, .341f, .407f, .185f), (.89f, .353f, .356f, .174f),
                (1.05f, .318f, .302f, .063f));
            float cab = Mathf.Max(.187f, GeuCabHeight(design, d));
            float width = .222f + .19f * cab;
            float sill = deck + cab * .36f, lintel = deck + cab * .866f;
            b.Shell(0, f.Plate, f.Plate, .43f, (deck - .019f, .447f, width * 1.23f, .336f),
                (sill, .42f, width * 1.09f, .27f));
            b.Shell(0, Glass, Glass, .35f, (sill, .42f, width * 1.047f, .263f),
                (lintel, .382f, width * .912f, .195f));
            b.Shell(0, f.Plate, f.Plate, .41f, (lintel, .386f, width, .217f),
                (deck + cab, .38f, width * .871f, .19f));
            b.Tube(V(0, sill, .686f), V(0, lintel, .581f), .013f, .009f, f.Plate, 6);
            SightHead(b, f, V(-width * .46f, deck + cab - .01f, .354f), .113f);
            RadioWhip(b, V(width * .644f, deck + cab - .013f, .317f), .533f);
            b.Panel(0, .843f, .19f, .071f, deck + .005f, f);
            b.Shell(0, Joint, f.Plate, .41f, (deck - .021f, -.7f, .351f, .335f),
                (deck + .12f, -.716f, .27f, .247f));
            b.Panel(0, -.719f, .216f, .175f, deck + .128f, f);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .523f;
                float rail = s * span;
                b.Tube(V(s * width, sill, .571f), V(s * width * .87f, lintel, .489f), .021f, .016f, f.Plate, 6);
                b.Loft(rail, Joint, f.Plate, .31f, (-1.08f, .469f, .128f, .02f),
                    (-.926f, .505f, .174f, .03f), (.741f, .505f, .174f, .03f),
                    (.98f, .487f, .129f, .03f));
                b.Box(rail, .702f, .108f, .021f, deck + .008f, deck + .015f, f.Stripe);
                GeuCatwalk(b, rail + s * .136f, .155f, .53f, deck + .007f, ServiceHeight(d, design.Profile.y));
                GeuLightGuard(b, f, rail, .961f, deck - .014f);
                b.Tube(V(x, deck, -.16f), V(x, deck + .157f, -.16f), .178f, .136f, f.Plate, 12, Joint);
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
            GeuEngineer(b, tier, deck, f);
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
                GeuScout(design, f);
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
                    b.Shell(0, f.Plate.Shade(.76f), f.Plate, .32f,
                        (.154f, -.018f, .337f, .997f), (.323f, .063f, .439f, 1.171f),
                        (.381f, .057f, .442f, 1.169f), (.557f, -.114f, .449f, .946f),
                        (.614f, -.203f, .388f, .798f));
                    b.Hull(Circle12, -.191f, .354f, .142f, .112f, .594f, .629f, Joint, f.Plate);
                    b.Panel(.178f, .365f, .112f, .129f, .62f, f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        // Continuous shoulders tuck into the prow ahead of the first axle.
                        b.Loft(s * .494f, f.Plate.Shade(.74f), f.Plate, .39f,
                            (-1.073f, .455f, .112f, .042f), (-.919f, .517f, .181f, .049f),
                            (-.64f, .531f, .183f, .055f), (.441f, .53f, .183f, .056f),
                            (.807f, .517f, .174f, .041f), (.968f, .451f, .118f, .049f),
                            (1.066f, .413f, .038f, .021f));
                        b.Shell(s * .499f, f.Plate.Shade(.81f), f.Plate, .36f,
                            (.214f, -.036f, .072f, .084f), (.39f, -.036f, .144f, .108f),
                            (.525f, -.036f, .131f, .132f));
                        b.Panel(s * .162f, -.748f, .134f, .147f, .618f, f);
                        b.Tube(V(s * .202f, .296f, 1.085f), V(s * .202f, .218f, 1.249f),
                            .059f, .04f, Joint, 8);
                    }
                    b.Tube(V(0, .608f, -.135f), V(0, .645f, -.135f), .36f, .305f, f.Plate, 16, Joint);
                    GeuMount(design, d, f, 0, V(0, .645f, -.135f), .35f, 1.147f, rise: .019f);
                    break;
                case "0.tank2":
                    GeuCarrier(design, d, f);
                    break;
                case "0.heavy2":
                {
                    GeuBogies(design, f, .655f, .517f, -.613f, .613f);
                    b.Loft(0, Joint, f.Plate, .38f,
                        (-1.11f, .274f, .394f, .119f), (-.835f, .241f, .475f, .163f),
                        (.728f, .243f, .482f, .161f), (1.148f, .255f, .337f, .043f));
                    b.Loft(0, f.Plate.Shade(.78f), f.Plate, .31f,
                        (-1.099f, .345f, .421f, .085f), (-.966f, .36f, .507f, .114f),
                        (-.501f, .363f, .584f, .111f), (.436f, .369f, .596f, .126f),
                        (.651f, .373f, .559f, .107f), (1.154f, .281f, .346f, .038f));
                    b.Shell(0, Joint, f.Plate, .77f, (.414f, .106f, .481f, .48f),
                        (.486f, .117f, .425f, .428f), (.516f, .124f, .372f, .374f));
                    GroundVent(design, V(-.193f, .431f, -.782f), .156f, f);

                    // Both wings follow the same rolled section, swept back from the cutting point.
                    var section = new (float height, float offset)[] {
                        (.061f, .123f), (.14f, .046f), (.26f, 0), (.385f, -.003f), (.482f, .034f)
                    };
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float x = s * .652f;
                        b.Loft(x, f.Plate.Shade(.8f), f.Plate, .41f,
                            (-1.096f, .365f, .121f, .035f), (-.902f, .39f, .177f, .094f),
                            (-.537f, .39f, .18f, .098f), (.556f, .371f, .179f, .08f),
                            (.838f, .354f, .164f, .069f), (1.093f, .33f, .123f, .02f));
                        b.Tube(V(x, .406f, -.881f), V(x, .462f, -1.128f), .066f, .05f, Steel, 10, Dark);
                        b.Tube(V(s * .38f, .237f, .795f), V(s * .458f, .179f, 1.396f), .063f, .052f, Joint, 8);
                        StriderPiston(b, V(x, .426f, .71f), V(s * .612f, .359f, 1.318f), .038f);
                        b.Tube(V(s * .544f, .359f, 1.316f), V(s * .68f, .359f, 1.279f), .051f, .051f, Joint, 8, Steel);

                        Vector3 Blade(int row, float span, float depth = 0) =>
                            V(s * span, section[row].height, 1.496f - .25f * span + section[row].offset + depth);
                        const float tip = .966f, back = -.047f;
                        for (int i = 0; i < section.Length - 1; i++)
                        {
                            b.Quad(Blade(i, 0), Blade(i, tip), Blade(i + 1, tip), Blade(i + 1, 0),
                                i == 0 ? Steel : f.Plate, Vector3.forward);
                            b.Quad(Blade(i, 0, back), Blade(i, tip, back), Blade(i + 1, tip, back),
                                Blade(i + 1, 0, back), f.Plate.Shade(.74f), Vector3.back);
                            b.Quad(Blade(i, tip), Blade(i, tip, back), Blade(i + 1, tip, back),
                                Blade(i + 1, tip), Joint, Vector3.right * s);
                        }
                        int top = section.Length - 1;
                        b.Quad(Blade(top, 0), Blade(top, tip), Blade(top, tip, back), Blade(top, 0, back), Steel, Vector3.up);
                        b.Quad(Blade(0, 0), Blade(0, tip), Blade(0, tip, back), Blade(0, 0, back), Joint, Vector3.down);
                        for (int tooth = 0; tooth < 4; tooth++)
                        {
                            Vector3 foot = Blade(0, (tooth + .5f) * tip / 4);
                            b.Loft(foot.x, Joint, Steel, .27f,
                                (foot.z - .091f, .099f, .046f, .034f), (foot.z, .067f, .05f, .024f),
                                (foot.z + .077f, .041f, .039f, .01f));
                        }
                    }
                    GeuMount(design, d, f, 0, V(0, .51f, .124f), .49f, 1.57f);
                    GeuMount(design, d, f, 1, V(0, .646f, .124f), .154f, .426f, rise: .344f);
                    break;
                }
                case "0.heavy3":
                    GeuBogies(design, f, .63f, .383f, -.861f, 0, .861f);
                    b.Loft(0, Dark, Joint, .32f, (-1.212f, .283f, .427f, .084f),
                        (-.958f, .241f, .476f, .143f), (.875f, .242f, .474f, .147f),
                        (1.32f, .314f, .355f, .031f));
                    b.Shell(0, f.Plate.Shade(.78f), f.Plate, .31f,
                        (.23f, .004f, .452f, 1.094f), (.309f, .054f, .544f, 1.291f),
                        (.366f, .036f, .593f, 1.278f), (deck, -.157f, .52f, 1.066f),
                        (.536f, .064f, .461f, .645f));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float x = frame.Axle * s;
                        b.Loft(x, f.Plate.Shade(.76f), f.Plate, .38f,
                            (-1.253f, .396f, .137f, .06f), (-1.107f, .472f, .221f, .142f),
                            (-.886f, .477f, .226f, .137f), (-.568f, .418f, .217f, .086f),
                            (.536f, .412f, .216f, .092f), (.951f, .404f, .202f, .067f),
                            (1.206f, .374f, .18f, .036f), (1.29f, .348f, .126f, .017f));
                        for (int i = -1; i <= 1; i++)
                        {
                            float z = .754f * i;
                            b.Shell(.796f * s, f.Plate.Shade(.83f), f.Plate, .29f,
                                (.215f, z, .041f, .316f), (.298f, z, .066f, .372f),
                                (.39f, z, .056f, .371f), (.449f, z - .046f, .027f, .316f));
                        }
                        b.Tube(V(s * .367f, .419f, -1.16f), V(s * .398f, .441f, -1.286f),
                            .052f, .041f, Steel, 10, Dark);
                    }
                    GroundVent(design, V(-.15f, .469f, -.962f), .133f, f);
                    b.Panel(.162f, -.963f, .132f, .147f, .524f, f);
                    // Low radar fairing opposite the independent air-defense launcher.
                    b.Shell(frame.Axle, Joint, f.Plate, .79f, (.591f, -.987f, .161f, .116f),
                        (.64f, -.987f, .171f, .123f), (.75f, -.987f, .148f, .102f),
                        (.797f, -.987f, .107f, .073f), (.811f, -.987f, .048f, .032f));
                    b.Shell(frame.Axle, f.Carbon, f.Carbon, .79f, (.642f, -.987f, .173f, .125f),
                        (.706f, -.987f, .161f, .113f));
                    GeuMount(design, d, f, 0, V(0, deck + .067f, .056f), .597f, 1.807f);
                    GeuMount(design, d, f, 1, V(-frame.Axle, deck + .119f, -.987f), .167f, .417f, rise: .221f);
                    break;
                case "0.aa1": GeuClearspanBody(design, d, frame, f); break;
                case "0.aa2": GeuAirgapBody(design, d, frame, f); break;
                case "0.aa3": GeuSkyblockBody(design, d, frame, f); break;
                case "0.mobileradar2": GeuFarwatchBody(design, frame, f); break;
                case "0.mobilejammer2": GeuCrosswireBody(design, d, f); break;
                case "0.arty1": GeuBarrowBody(design, f); break;
                case "0.arty2": GeuRailCartBody(design, d, f); break;
                case "0.mobileshield2":
                    GeuAxles(design, f, .543f, .174f, -.91f, -.532f, -.15f, .395f, .82f);
                    GeuFoldedDeck(b, f, 0, .175f, .338f, .456f, .466f, -frame.Length, frame.Length,
                        .414f, -1.025f, .925f);
                    GeuRecovery(b, .456f, f);
                    break;
            }
        }

        private const float CrosswireHeadOffset = .483f;

        private void GeuCrosswireBody(Design design, Spec d, Finish f)
        {
            var b = design.Hull;
            design.Length = 1.472f;
            design.Width = CrosswireHeadOffset + .093f;
            GeuAxles(design, f, .385f, .177f, -1.134f, -.727f, .686f, 1.102f);
            b.Loft(0, Joint, Steel, .42f, (-1.386f, .298f, .217f, .085f),
                (-1.164f, .26f, .264f, .126f), (1.087f, .26f, .264f, .126f),
                (1.428f, .337f, .295f, .066f));
            b.Loft(0, Joint, f.Plate, .28f, (-1.445f, .381f, .352f, .049f),
                (-1.31f, .404f, .476f, .043f), (-.578f, .404f, .476f, .043f),
                (-.348f, .378f, .306f, .038f));
            GeuMount(design, d, f, 0, V(0, .447f, -.94f), .432f, 1.095f, rise: .272f);

            b.Loft(0, Joint, f.Plate, .31f, (.415f, .377f, .301f, .047f),
                (.515f, .407f, .472f, .046f), (1.241f, .405f, .475f, .048f),
                (1.449f, .367f, .359f, .057f));
            b.Shell(0, f.Plate, f.Plate.Shade(1.05f), .24f, (.408f, 1.01f, .371f, .405f),
                (.485f, 1.002f, .395f, .384f), (.51f, .994f, .365f, .356f),
                (.61f, .914f, .322f, .301f), (.642f, .912f, .296f, .265f));
            b.Box(0, 1.449f, .184f, .007f, .335f, .404f, Dark);

            // The optical baseline clears the cab and sits below the launcher sweep.
            b.Tube(V(0, .341f, .348f), V(0, .713f, .348f), .097f, .046f, Joint);
            b.Shell(0, f.Plate, f.Plate, .33f, (.664f, .354f, .419f, .053f),
                (.714f, .353f, CrosswireHeadOffset, .076f), (.76f, .34f, .432f, .046f));
            for (int s = -1; s <= 1; s += 2)
            {
                b.Quad(V(s * .01f, .51f, 1.352f), V(s * .286f, .51f, 1.348f),
                    V(s * .25f, .61f, 1.213f), V(s * .01f, .61f, 1.217f), Glass, Vector3.forward);
                b.Quad(V(s * .366f, .51f, 1.27f), V(s * .366f, .51f, .904f),
                    V(s * .323f, .61f, .889f), V(s * .323f, .61f, 1.144f), Glass, Vector3.right * s);
                b.Box(s * .274f, 1.445f, .055f, .011f, .351f, .393f, Joint);
                b.Box(s * .274f, 1.457f, .037f, .004f, .363f, .382f, Lamp);
                b.Tube(V(s * .337f, .315f, -.385f), V(s * .337f, .315f, .446f),
                    .121f, .121f, f.Plate.Shade(.86f), 12, Joint);
                float x = s * CrosswireHeadOffset;
                b.Tube(V(s * .049f, .429f, .348f), V(s * .401f, .682f, .353f), .028f, .019f, Steel, 6);
                b.Tube(V(x, .714f, .229f), V(x, .714f, .398f), .055f, .075f, f.Plate, 12);
                b.Tube(V(x, .714f, .397f), V(x, .714f, .451f), .073f, .058f, Joint, 12);
                b.Tube(V(x, .714f, .449f), V(x, .714f, .462f), .048f, .046f, Dark, 12, Glass);
                b.Tube(V(x, .714f, .334f), V(x + s * .093f, .714f, .334f), .046f, .033f, f.Plate, 8, Steel);
            }
        }

        private void GeuBarrowBody(Design design, Finish f)
        {
            var b = design.Hull;
            design.Width = 1.031f;
            design.Length = 1.211f;
            GeuAxles(design, f, .498f, .226f, .726f);
            GeuBogies(design, f, .723f, .484f, -.344f);
            b.Loft(0, Joint, f.Plate, .48f, (-.875f, .331f, .481f, .109f),
                (-.694f, .333f, .597f, .162f), (-.085f, .337f, .594f, .158f),
                (.346f, .328f, .392f, .184f), (.801f, .326f, .378f, .169f),
                (1.021f, .346f, .331f, .094f), (1.122f, .324f, .271f, .045f));
            b.Tube(V(0, .451f, -.391f), V(0, .511f, -.391f), .391f, .349f, Steel, 16);
            FieldHowitzer(design, V(0, .511f, -.391f), f);

            b.Shell(0, f.Plate, f.Plate, .45f, (.387f, .586f, .387f, .513f),
                (.513f, .557f, .402f, .434f), (.554f, .519f, .367f, .375f));
            b.Shell(0, Glass, Glass, .45f, (.554f, .519f, .358f, .37f),
                (.636f, .473f, .296f, .269f));
            b.Shell(0, f.Plate, f.Edge, .45f, (.636f, .473f, .308f, .279f),
                (.674f, .46f, .264f, .223f));
            b.Tube(V(0, .548f, .898f), V(0, .644f, .737f), .014f, .012f, f.Plate, 5);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Tube(V(s * .325f, .549f, .854f), V(s * .268f, .64f, .717f),
                    .019f, .016f, f.Plate, 6);
                b.Loft(s * .472f, f.Plate, f.Plate, .5f, (.321f, .44f, .067f, .026f),
                    (.611f, .502f, .147f, .037f), (.786f, .506f, .149f, .035f),
                    (1.044f, .396f, .101f, .032f));
                float locker = s * .679f;
                b.Loft(locker, f.Plate.Shade(.86f), f.Plate, .46f, (-.788f, .399f, .118f, .046f),
                    (-.613f, .452f, .171f, .101f), (-.168f, .45f, .172f, .103f),
                    (.092f, .396f, .126f, .031f));
                b.Box(locker, -.227f, .109f, .019f, .546f, .556f, f.Stripe);

                Vector3 hinge = V(s * .462f, .324f, -.818f);
                Vector3 foot = V(s * .863f, .209f, -1.053f);
                b.Tube(hinge, foot, .063f, .04f, Joint, 8);
                b.Shell(foot.x, Steel, f.Plate, .46f, (.078f, -1.086f, .152f, .032f),
                    (.169f, -1.061f, .139f, .048f), (.279f, -1.041f, .082f, .04f));
            }
        }

        private void GeuRailCartBody(Design design, Spec d, Finish f)
        {
            var b = design.Hull;
            design.Length = 1.565f;
            GeuAxles(design, f, .492f, .18f, .564f, 1.208f);
            GeuBogies(design, f, .524f, .416f, -.383f, -1.265f);
            b.Loft(0, Joint, f.Plate, .39f, (-1.55f, .323f, .325f, .103f),
                (-1.346f, .329f, .455f, .144f), (-.514f, .329f, .458f, .144f),
                (-.19f, .315f, .413f, .124f), (.06f, .297f, .231f, .069f));
            b.Hull(Circle12, 0, -.896f, .478f, .478f, .407f, .503f, Joint, f.Plate);
            b.Loft(0, Joint, Steel, .34f, (-.055f, .265f, .171f, .069f),
                (.185f, .269f, .088f, .047f), (.444f, .268f, .161f, .068f));
            b.Post(0, .185f, .181f, .345f, .108f, Steel);

            b.Loft(0, Joint, f.Plate, .38f, (.307f, .296f, .268f, .087f),
                (.447f, .322f, .388f, .142f), (.718f, .322f, .401f, .142f),
                (1.259f, .316f, .408f, .14f), (1.525f, .344f, .343f, .064f));
            b.Shell(0, f.Plate, f.Plate, .3f, (.358f, 1.096f, .393f, .413f),
                (.434f, 1.074f, .411f, .419f), (.529f, 1.036f, .358f, .341f));
            b.Shell(0, Glass, Glass, .26f, (.523f, 1.036f, .354f, .34f),
                (.635f, .977f, .312f, .259f));
            b.Shell(0, f.Plate, f.Plate, .29f, (.517f, .808f, .362f, .121f),
                (.635f, .823f, .321f, .118f));
            b.Shell(0, f.Plate, f.Plate, .31f, (.628f, .978f, .332f, .279f),
                (.652f, .973f, .326f, .271f), (.68f, .949f, .276f, .213f));
            b.Tube(V(0, .518f, 1.381f), V(0, .636f, 1.236f), .014f, .01f, f.Plate, 6);
            RadioWhip(b, V(-.209f, .674f, .825f), .406f);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Tube(V(s * .299f, .518f, 1.371f), V(s * .263f, .636f, 1.231f),
                    .023f, .018f, f.Plate, 6);
                b.Tube(V(s * .351f, .515f, .929f), V(s * .312f, .637f, .926f),
                    .024f, .017f, f.Plate, 6);
                b.Loft(s * .471f, Joint, f.Plate, .36f, (.341f, .37f, .074f, .025f),
                    (.496f, .423f, .143f, .037f), (1.24f, .418f, .141f, .032f),
                    (1.432f, .366f, .09f, .045f));
                b.Box(s * .471f, 1.435f, .068f, .008f, .353f, .392f, Dark);
                b.Box(s * .471f, 1.445f, .043f, .005f, .364f, .381f, Lamp);
            }
            GeuMount(design, d, f, 0, V(0, .503f, -.896f), .579f, 1.162f);
        }
    }
}
