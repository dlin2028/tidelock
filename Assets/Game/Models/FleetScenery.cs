using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private static readonly Alloy Bark = new Alloy(.27f, .213f, .148f, -2);
        private static readonly Alloy Basalt = new Alloy(.354f, .372f, .375f, -3);
        private static readonly Alloy Lichen = new Alloy(.414f, .439f, .304f, -3);
        private static readonly Alloy OldSteel = new Alloy(.33f, .355f, .34f);
        private static readonly Alloy Rust = new Alloy(.49f, .244f, .126f);

        private void Scenery(Design design, Role role, int seed)
        {
            if (role == Role.Tree && world.Map.Climate == Biome.Tropical && seed % 3 != 0) Palm(design, seed);
            else if (role == Role.Tree) Saltwood(design, seed);
            else if (role == Role.Rock) Outcrop(design, seed);
            else SalvageHeap(design, seed);

            // The understory shares its parent tree's visibility and disappears with reclamation.
            if (role == Role.Tree && (world.Map.Climate is Biome.Temperate or Biome.Tropical))
            {
                // A few younger stems share the tree mesh, visibility and reclaim
                // lifetime without adding neutral units, collision or salvage.
                for (int i = 0; i < 1 + seed % 2; i++)
                {
                    Vector3 root = SceneryDirection(seed * 1.8f + i * 3.1f) * (1.08f + .26f * i);
                    float height = 1.35f + .19f * ((seed + i) % 5);
                    Vector3 tip = root * 1.17f + Vector3.up * height;
                    design.Hull.Tube(root - Vector3.up * .45f, tip, .085f, .027f, Bark, 5);
                    var leaf = new Alloy(.194f + .022f * (seed % 5), .38f, .178f, -1);
                    for (int j = 0; j < 8; j++)
                    {
                        Vector3 axis = SceneryDirection(j * 2.4f + seed) * (.58f - j * .044f);
                        Vector3 crown = tip - Vector3.up * (.83f - j * .13f) + axis * .46f;
                        Bough(design.Hull, crown, axis, .24f, leaf.Shade(.7f + .072f * j), seed + j);
                    }
                }
                for (int i = 0; i <= seed % 3; i++)
                {
                    float angle = seed * 2.13f + i * 2.4f;
                    Vector3 root = SceneryDirection(angle) * (.71f + .26f * i);
                    float height = .46f + .17f * ((seed + i) % 5);
                    design.Hull.Tube(root - Vector3.up * .29f, root + Vector3.up * height, .058f, .019f, Bark, 4);
                    for (int j = 0; j < 9; j++)
                    {
                        Vector3 axis = SceneryDirection(angle + j * 2.4f) * (.37f - j * .023f);
                        Vector3 bud = root + Vector3.up * (height * (.41f + j * .079f)) + axis * .64f;
                        Alloy leaf = new Alloy(.28f, .387f, .148f, -1);
                        Bough(design.Hull, bud, axis, .17f, leaf.Shade(.72f + .081f * j), seed + j);
                    }
                }
            }
        }

        private static Vector3 SceneryDirection(float angle) => V(Mathf.Cos(angle), 0, Mathf.Sin(angle));

        Batch massOutcrop, hydroOutcrop;

        internal void QueueDepositModel(Camera camera, Deposit deposit, float height, float opacity)
        {
            bool hydro = deposit.Kind == DepositKind.Hydro;
            Batch batch = hydro ? hydroOutcrop ??= DepositOutcrop(true) : massOutcrop ??= DepositOutcrop(false);
            Vector2 p = deposit.Pos;
            float radius = BuildingGrid.DepositRadius(deposit.Kind);
            float spin = 360 * FinishSeed((uint)p.x + (uint)p.y * 65536u);
            Quaternion rotation = SurfaceTilt(p, radius * .55f) * Quaternion.Euler(0, spin, 0);
            Vector3 center = V(p.x, height, p.y);
            signalModels.Add(batch);
            batch.Add(camera, Matrix4x4.TRS(center, rotation, Vector3.one * radius),
                Vector4.zero, new Vector4(opacity, 0, 1, 0));
        }

        Batch DepositOutcrop(bool hydro)
        {
            var b = new Forge();
            Alloy ore = hydro ? new Alloy(.86f, .47f, .18f, -3) : new Alloy(.58f, .72f, .68f, -3);
            float crown = hydro ? .24f : .41f;
            Slab(b, V(-.12f, 0, .05f), .37f, .42f, crown, .23f, 7, ore);
            Slab(b, V(.20f, 0, -.04f), .29f, .33f, crown * .73f, -.31f, 1, ore);
            Slab(b, V(.02f, 0, -.26f), .26f, .18f, crown * .51f, .17f, 3, ore);
            for (int i = 0; i < 9; i++)
            {
                Vector3 p = SceneryDirection(i * 2.4f) * (.46f + i % 3 * .044f);
                float size = .047f + (i * 3 % 5) * .021f;
                Slab(b, p, size, size * .83f, size * 1.17f, -.25f, i, ore);
            }
            return Register(b, hydro ? "Hydro deposit" : "Mass deposit");
        }

        private static void Palm(Design design, int seed)
        {
            Forge b = design.Hull;
            float height = 2.4f + seed * .14f;
            Vector3 bend = SceneryDirection(seed * 2.4f) * (.24f + .045f * seed);
            Vector3 elbow = bend + Vector3.up * (.48f * height);
            Vector3 crown = bend * 1.24f + Vector3.up * height;
            b.Tube(Vector3.down * .2f, elbow, .14f, .082f, Bark, 6);
            b.Tube(elbow, crown, .084f, .058f, Bark.Shade(1.3f), 6);

            // Older fronds hang below the newer, shorter leaves at the crown.
            for (int j = 0; j < 12; j++)
            {
                float age = j / 11f;
                Vector3 axis = SceneryDirection(seed + j * 2.4f) * (.72f + .78f * age);
                Vector3 across = Vector3.Cross(axis, Vector3.up).normalized;
                Alloy leaf = new Alloy(.34f - .17f * age, .54f - .21f * age, .18f, -1);
                Vector3 Rib(float t) => crown + axis * t + Vector3.up * (1.6f * t - (1 + age * 1.46f) * t * t);
                for (int i = 0; i < 7; i++)
                {
                    float t = i / 7f;
                    Vector3 a = Rib(t), end = Rib(t + .14f);
                    Vector3 tip = Rib(t + .24f) - Vector3.up * (.08f + age * .06f);
                    Vector3 span = across * (.055f + .22f * Mathf.Sin(t * Mathf.PI));
                    b.Face(a, end, tip + span, leaf, Vector3.up);
                    b.Face(a, end, tip - span, leaf.Shade(.84f), Vector3.up);
                }
            }
            design.Width = design.Length = 1.5f;
        }

        private static void Saltwood(Design design, int seed)
        {
            Forge b = design.Hull;
            bool tall = seed == 1 || seed == 4 || seed == 7;
            float height = (tall ? 2.82f : 2.18f) + seed * .065f;
            float breadth = tall ? .94f : 1.12f + (seed % 3) * .067f;
            var leaves = tall ? new Alloy(.226f, .356f, .262f, -1) :
                new Alloy(.253f + (seed % 4) * .026f, .392f + (seed % 3) * .012f, .231f, -1);
            Vector3 lean = SceneryDirection(seed * 2.32f) * (.062f + (seed % 3) * .054f);
            Vector3 fork = lean + Vector3.up * height * .38f;
            Vector3 tip = lean * 1.33f + Vector3.up * height;
            b.Tube(V(0, -.22f, 0), fork, .122f, .074f, Bark, 6);
            b.Tube(fork, tip, .078f, .017f, Bark, 5);

            for (int j = 0; j < 4; j++)
            {
                Vector3 root = SceneryDirection(j * 1.62f + seed) * (.28f + j * .052f);
                b.Tube(fork * .31f, root + Vector3.down * .095f, .074f, .028f, Bark, 4);
            }

            int branches = tall ? 14 : 11;
            for (int j = 0; j < branches; j++)
            {
                float t = (float)j / branches;
                float length = breadth * (1 - t * (tall ? .70f : .36f)) * (.80f + (j + seed) % 4 * .08f);
                Vector3 axis = SceneryDirection(j * 2.397f + seed * 1.52f);
                Vector3 right = Vector3.Cross(axis, Vector3.up);
                Vector3 start = Vector3.Lerp(fork, tip, t * .96f);
                Vector3 end = start + axis * length * .74f + Vector3.up * (tall ? -.13f : .33f - t * .17f);
                b.Tube(start, end, .047f * (1 - t * .58f), .012f, Bark, 4);
                Alloy leaf = leaves.Shade(.71f + t * .36f + ((j * 3 + seed) % 5) * .046f);
                Vector3 crown = Vector3.Lerp(start, end, .67f) + Vector3.up * .13f;
                int tufts = tall ? 5 : 7;
                for (int tuft = 0; tuft < tufts; tuft++)
                {
                    float angle = tuft * 2.4f + j * .47f;
                    Vector3 spread = axis * Mathf.Cos(angle) + right * Mathf.Sin(angle);
                    Vector3 center = crown + spread * (length * .42f * (1 - (float)tuft / tufts))
                        + Vector3.up * (tuft * .046f);
                    float reach = .11f + length * .24f;
                    Bough(b, center, (axis + spread * .62f).normalized * reach,
                        tall ? .19f : .123f, leaf.Shade(.88f + tuft * .041f), j * 7 + tuft + seed);
                }
            }
            Bough(b, tip, Vector3.right * .20f, tall ? .32f : .17f, leaves.Shade(1.19f), seed);
            design.Width = design.Length = breadth;
        }

        private static void Bough(Forge b, Vector3 center, Vector3 axis, float height, Alloy leaf, int seed)
        {
            Vector3 across = Vector3.Cross(axis, Vector3.up) * .78f;
            Vector3 high = center + Vector3.up * height;
            Vector3 low = center - Vector3.up * height * .64f;
            Vector3 Edge(int i)
            {
                float a = i * Mathf.PI * .25f + seed * .71f;
                float u = Mathf.Cos(a);
                float reach = (i & 1) == 0 ? .98f + (i + seed) % 3 * .156f : .54f;
                Vector3 span = (u * axis + Mathf.Sin(a) * across) * reach;
                float drop = (.81f - reach) * height - u * height * .36f;
                return center + span + Vector3.up * drop;
            }
            Vector3 a = Edge(7);
            Vector3 last = a;
            for (int i = 0; i < 8; i++)
            {
                Vector3 c = Edge(i);
                float tint = .77f + ((seed + i * 3) % 7) * .072f;
                b.Face(high, a, c, leaf.Shade(tint), Vector3.up);
                if ((i & 1) == 0)
                {
                    // Stagger lighter sprays beyond the solid core of the branch.
                    Vector3 stem = Vector3.Lerp(high, c, .56f);
                    Vector3 spray = c + (c - center) * .34f + Vector3.up * (height * (.52f + tint * .31f));
                    b.Face(stem, c + across * .26f, spray, leaf.Shade(tint * 1.23f), Vector3.up);
                    b.Face(stem, c - across * .19f, spray, leaf.Shade(tint), Vector3.up);
                }
                if ((i & 1) == 1)
                {
                    b.Face(low, last, c, leaf.Shade(tint * .61f), Vector3.down);
                    last = c;
                }
                a = c;
            }
        }

        private static void Outcrop(Design design, int seed)
        {
            Forge b = design.Hull;
            float height = .64f + (seed % 4) * .149f;
            float slant = seed % 2 == 0 ? .31f : -.24f;
            Slab(b, V(-.19f, 0, .06f), .59f, .55f, height, slant, seed);
            Slab(b, V(.41f, 0, -.085f), .39f, .46f, height * .74f, slant, seed + 3);
            Slab(b, V(-.29f, 0, -.44f), .43f, .28f, height * .42f, slant, seed + 5);
            for (int j = 0; j < 10; j++)
            {
                float size = .067f + ((seed + j * 7) % 9) * .026f;
                Vector3 center = SceneryDirection(j * 2.39f + seed) * (.72f + j % 4 * .077f);
                Slab(b, center, size, size * .84f, size * (1 + j % 3 * .39f), slant, seed + j);
            }
            design.Width = .98f;
            design.Length = .89f;
        }

        private static void Slab(Forge b, Vector3 center, float width, float length, float height, float slant, int seed,
            Alloy? mineral = null)
        {
            const int sides = 6;
            Vector3 drift = V(.14f, 0, .05f) * height;
            Vector3 peak = center + Vector3.up * height + drift;
            Vector3 Ring(int i)
            {
                float angle = (i + seed * .24f) * (Mathf.PI * 2 / sides);
                float r = .82f + (i * 3 + seed) % 7 * .057f;
                return V(width * Mathf.Sin(angle), 0, length * Mathf.Cos(angle)) * r;
            }

            Vector3 Top(Vector3 radius) => peak + radius * .71f + Vector3.up * (slant * radius.x - .18f * radius.z);
            Vector3 Rim(Vector3 radius) => Top(radius) + radius * .19f
                - Vector3.up * (.14f * height + .13f * radius.x);
            Vector3 Bottom(Vector3 radius) => center + radius - Vector3.up * (.12f + height * .27f);
            Vector3 a = Ring(sides - 1);
            for (int i = 0; i < sides; i++)
            {
                Vector3 c = Ring(i);
                Vector3 side = a + c;
                Alloy wall = Basalt.Shade(.74f + (seed + i * 3) % 5 * .073f);
                Alloy cap = mineral ?? (seed % 5 == 0 ? Lichen.Shade(.95f) : Basalt.Shade(1.18f));
                b.Face(Bottom(a), Bottom(c), Rim(a), wall.Shade(.77f), side);
                b.Face(Rim(a), Bottom(c), Rim(c), wall, side);
                b.Face(Rim(a), Rim(c), Top(a), wall.Shade(1.15f), side);
                b.Face(Top(a), Rim(c), Top(c), (seed + i) % 5 == 0 ? mineral ?? Lichen : cap.Shade(.94f), side);
                b.Face(Top(a), Top(c), peak, cap, Vector3.up);
                a = c;
            }
        }

        private static void SalvageHeap(Design design, int seed)
        {
            Forge b = design.Hull;
            float skew = -32 + seed * 8;
            b.Hull(Chamfer, -.07f, .02f, .66f, .73f, -.18f, .18f, Dark, Joint, .21f, skew);
            b.Hull(Wedge, -.24f, .04f, .43f, .62f, .04f, .29f, OldSteel, Dark, .18f, skew - 17);
            b.Hull(Pierced, .38f, -.09f, .25f, .58f, .06f, .392f, Rust, OldSteel, .14f, 17 - skew);
            b.Box(.38f, -.09f, .124f, .27f, .386f, .41f, Joint, 17 - skew);
            b.Box(.38f, -.09f, .034f, .26f, .404f, .417f, Warning.Shade(.74f), 17 - skew);

            int ribs = 3 + seed % 3;
            for (int j = 0; j < ribs; j++)
            {
                float z = -.24f + j * .123f;
                float y = .34f + .057f * ((j * 3 + seed) % 4);
                b.Tube(V(-.49f, .21f, z), V(-.37f, y, z + .024f), .038f, .031f, Rust, 5);
                b.Tube(V(-.37f, y, z + .024f), V(-.026f, y + .048f, z), .035f, .024f, OldSteel, 5);
            }
            Vector3 axle = V(-.25f, .31f, .4f);
            Vector3 dir = V(-.38f + seed * .052f, seed % 2 == 0 ? .11f : .31f, .33f);
            b.Tube(axle, axle + dir, .228f, .224f, Dark, 12, OldSteel);
            b.Tube(axle + dir, axle + dir * 1.06f, .16f, .153f, Steel, 10, Joint);
            b.Tube(axle + dir, axle + dir * 1.13f, .086f, .079f, Rust, 8, Dark);
            for (int j = 0; j < 3; j++)
            {
                float t = .23f + .29f * j;
                b.Tube(axle + dir * t, axle + dir * (t + .08f), .238f, .238f, j == 0 ? Rust : OldSteel, 12);
            }
            b.Hull(Chamfer, -.17f, -.44f, .32f, .16f, .14f, .34f, Dark, Rust, .11f, skew);
            b.Panel(-.17f, -.44f, .21f, .116f, .351f, new Finish(3), skew);
            for (int j = 0; j < 13; j++)
            {
                Vector3 ray = SceneryDirection(j * 2.39f + seed);
                Vector3 p = ray * (.66f + (j % 4) * .102f);
                Alloy stain = j % 3 == 0 ? Rust : j % 3 == 1 ? OldSteel : Joint;
                if ((j & 1) == 0)
                {
                    float width = .073f + j % 3 * .029f;
                    b.Hull(Pierced, p.x, p.z, width, .19f, -.13f, .083f + (j % 5) * .028f,
                        Dark, stain, .21f, j * 31 + seed * 23);
                }
                else
                {
                    Vector3 broken = p + ray * .15f + Vector3.up * (.12f + .053f * (j % 4));
                    b.Tube(p - ray * .26f, broken, .062f, .049f, stain, 6, Dark);
                }
            }
            design.Width = design.Length = .89f;
        }
    }
}
