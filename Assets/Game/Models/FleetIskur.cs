using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // Folded ceramic spars bridge the graphite inner frame. The broad face carries
        // a recessed optical strip, with the identification band set back from its tip.
        private static void IskurSpar(Forge b, Finish f, Vector3 root, Vector3 end,
            float width, float tip, float depth, Vector3 normal = default)
        {
            Vector3 axis = (end - root).normalized;
            if (normal == default) normal = Vector3.up;
            if (Vector3.Cross(axis, normal).sqrMagnitude < .001f)
                normal = Mathf.Abs(axis.y) > .9f ? Vector3.forward : Vector3.up;
            Vector3 across = Vector3.Cross(axis, normal).normalized;
            Vector3 up = Vector3.Cross(across, axis);
            Vector3 At(float t, float x, float y) =>
                Vector3.Lerp(root, end, t) + across * (x * Mathf.Lerp(width, tip, t))
                + up * (y * depth * Mathf.Lerp(1, .55f, t));

            void Strip(float a, float c, float x, float y, float u, float v, Alloy paint, Vector3 n) =>
                b.Quad(At(a, x, y), At(c, x, y), At(c, u, v), At(a, u, v), paint, n);

            // Vertical members expose both sides. Keep the return face readable
            // against the darker internal machinery, even on the shaded side.
            bool upright = Mathf.Abs(up.y) < .67f;
            if (upright)
            {
                Strip(0, .65f, -.68f, -1, .68f, -1, f.Plate.Shade(.74f), -up);
                Strip(.65f, .79f, -.68f, -1, .68f, -1, f.Stripe, -up);
                Strip(.79f, 1, -.68f, -1, .68f, -1, f.Plate.Shade(.74f), -up);
            }
            else Strip(0, 1, -.68f, -1, .68f, -1, f.Carbon, -up);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 outboard = across * s;
                Strip(0, 1, s * .68f, -1, s, .1f, upright ? f.Plate.Shade(.62f) : Joint, outboard);
                Strip(0, 1, s, .1f, s * .69f, 1, f.Edge, outboard);
                Strip(0, .72f, s * .69f, 1, s * .12f, 1, f.Plate, up);
                Strip(.72f, .84f, s * .69f, 1, s * .12f, 1, f.Stripe, up);
                Strip(.84f, 1, s * .69f, 1, s * .12f, 1, f.Plate, up);
                Strip(0, 1, s * .12f, 1, s * .064f, .69f, f.Carbon, -outboard);
            }
            Strip(0, 1, -.064f, .69f, .064f, .69f, Glass, up);
            void Cap(float t, Vector3 n, Alloy face)
            {
                b.Quad(At(t, -.68f, -1), At(t, .68f, -1), At(t, 1, .1f), At(t, -1, .1f), Joint, n);
                const float lip = 1 - .31f * .59f / .9f;
                b.Quad(At(t, -1, .1f), At(t, 1, .1f), At(t, lip, .69f), At(t, -lip, .69f), face, n);
                for (int s = -1; s <= 1; s += 2)
                    b.Quad(At(t, lip * s, .69f), At(t, .064f * s, .69f), At(t, .12f * s, 1),
                        At(t, .69f * s, 1), f.Edge, n);
            }
            Cap(0, -axis, f.Carbon);
            Cap(1, axis, f.Stripe);
        }

        // Open-sided triangular frames leave the working space between their roots clear.
        private static void IskurFork(Forge b, Finish f, Vector3 root, Vector3 tip, Vector3 heel,
            float width, Vector3 normal = default)
        {
            IskurSpar(b, f, root, tip, width, width * .49f, width * .6f, normal);
            IskurSpar(b, f, heel, tip, width * .62f, width * .23f, width * .34f, normal);
        }

        // Repeated across the observer, the relay and the director. A short flared
        // housing, broad smoked window and small central return distinguish the optics.
        private static void IskurOptics(Forge b, Finish f, Vector3 basePoint, Vector3 axis, float size)
        {
            Vector3 At(float t) => basePoint + axis * (size * t);
            b.Tube(At(0), At(1.12f), size * .66f, size * 1.14f, f.Plate, 8);
            b.Tube(At(1.08f), At(1.58f), size * 1.17f, size, f.Carbon, 8, Glass);
            b.Tube(At(1.5f), At(1.68f), size * .55f, size * .33f, f.Stripe, 8, f.Core);
        }

        // Access plates stay close to a common world size as the chassis grows.
        // Keep the raised lip and hinge in the close mesh and the seam in the paint.
        private static void IskurHatch(Forge b, Finish f, float x, float z, float y, float width)
        {
            b.Hull(Chamfer, x, z, width, width * 1.26f, y - .014f, y + .004f, Joint, f.Carbon, .04f);
            b.Hull(Chamfer, x, z, width * .87f, width * 1.12f, y + .003f, y + .008f,
                f.Edge, f.Plate.Shade(.85f), .045f);
            b.Box(x, z + width * .74f, width * .28f, width * .079f, y + .007f, y + .012f, Warning);
            for (int s = -1; s <= 1; s += 2)
                b.Box(x + s * width * .54f, z - width * 1.04f, width * .18f, width * .13f,
                    y + .003f, y + .015f, f.Edge);
        }

        private void IskurDesign(Design design, Spec d, int tier, Finish f)
        {
            if (d.Building) IskurSite(design.Hull, d, tier, f);
            else if (!string.IsNullOrEmpty(d.ClassName) || d.Layer == Layer.Air) return;
            else if (d.Layer is Layer.Naval or Layer.Sub || d.Role == Role.Destroyer)
                IskurFleet(design, d, tier, f);
            else IskurGround(design, d, tier, f);
        }

        private void IskurTorso(Forge b, bool walker, Finish f)
        {
            // A pair of sealed survey heads sit above the shoulder joints.
            // Brace the masts back to the torso, clear of both moving arms.
            float span = walker ? .562f : .418f;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = span * s;
                b.Hull(Chamfer, x, -.354f, .11f, .213f, 1.85f, 2.176f, f.Edge, f.Plate);
                var knuckle = V(x, 2.478f, -.514f);
                IskurSpar(b, f, V(x, 2.1f, -.21f), knuckle, .065f, .043f, .041f, Vector3.forward);
                b.Tube(V(x, 2.149f, -.501f), knuckle, .032f, .019f, Joint);
                b.Tube(V(x, 2.36f, -.509f), V(x, 2.181f, -.27f), .013f, .014f, Steel, 6);
                b.Tube(knuckle - Vector3.right * .084f, knuckle + Vector3.right * .084f,
                    .038f, .038f, Joint, 10, Steel);
                b.Loft(x, f.Edge, f.Plate, .46f, (-.687f, 2.495f, .039f, .027f),
                    (-.57f, 2.509f, .077f, .055f), (-.342f, 2.502f, .069f, .042f),
                    (-.288f, 2.49f, .052f, .035f));
                b.Box(x, -.287f, .043f, .008f, 2.46f, 2.52f, f.Carbon);
                b.Tube(V(x, 2.491f, -.28f), V(x, 2.491f, -.269f), .026f, .022f, Steel, 10, Glass);
                b.Box(x, -.548f, .046f, .012f, 2.557f, 2.566f, f.Stripe);
                b.Tube(V(x, 2.543f, -.588f), V(x, s < 0 ? 2.741f : 2.637f, -.632f), .009f, .003f, Steel, 6);
            }
            // The roof carries a single smoked instrument window, with an
            // octagonal pressure frame and accessible dogs on the ceramic rim.
            b.Hull(Circle8, 0, .195f, .374f, .328f, 2.167f, 2.304f, f.Plate, f.Plate, .18f, 22.5f);
            b.Hull(Circle8, 0, .195f, .214f, .186f, 2.299f, 2.321f, Joint, f.Edge, .068f, 22.5f);
            b.Hull(Circle8, 0, .195f, .183f, .157f, 2.318f, 2.326f, f.Carbon, Glass, .043f, 22.5f);
            // Divide the broad window into shallow, separately sealed panes.
            for (int i = 0; i < 8; i++)
            {
                Vector3 Corner(int n) => V(.168f * Mathf.Cos((n + .5f) * Mathf.PI / 4), 2.326f,
                    .195f + .145f * Mathf.Sin((n + .5f) * Mathf.PI / 4));
                Vector3 hub = V(0, 2.342f, .195f);
                Vector3 rim = Corner(i);
                b.Face(hub, rim, Corner(i + 1), Glass, Vector3.up);
                b.Tube(hub, rim, .003f, .004f, Joint, 5);
            }
            b.Hull(Circle8, 0, .195f, .029f, .029f, 2.337f, 2.35f, Joint, f.Edge, .08f, 22.5f);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(.209f * s, .195f, .013f, .052f, 2.303f, 2.314f, f.Edge);
                b.Box(.211f * s, .195f, .011f, .029f, 2.313f, 2.319f, Steel);
                b.Box(.083f * s, .401f, .031f, .007f, 2.302f, 2.308f, Joint);
            }
        }

        private void IskurTurret(Forge b, int tier, bool siege, float size, Finish f)
        {
            // Local to the traversing housing. Keep clear of the elevation joint at +Z.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 At(float x, float y, float z) => V(s * x, y, z) * size;
                if (siege)
                {
                    Vector3 knee = tier == 1 ? At(.47f, 1.34f, -1.57f) : At(1.14f, 1.096f, -1.363f);
                    IskurFork(b, f, At(.68f, .61f, -.46f), knee, At(.05f, .56f, -1.27f), size * .24f);
                }
                else if (tier == 1)
                    IskurSpar(b, f, At(.66f, .5f, -.58f), At(.18f, .48f, -1.91f), size * .29f, size * .11f, size * .13f);
                else if (tier == 2)
                {
                    // Recessed side fairings on the skimmer, external trusses on the heavy.
                    Vector3 end = size < .46f ? At(.48f, .61f, 1.56f) : At(1.54f, .73f, -1.18f);
                    IskurFork(b, f, At(.82f, .41f, .15f), end, At(.56f, .39f, -1.23f), size * .26f);
                }
                else
                    IskurSpar(b, f, At(.83f, .48f, -.34f), At(.43f, .97f, -1.79f),
                        size * .22f, size * .141f, size * .12f);
            }
        }

        private static void IskurGround(Design design, Spec d, int tier, Finish f)
        {
            Forge b = design.Hull;
            GroundFrame frame = GroundFrame.For(d.Role, tier, 2);
            for (int s = -1; s <= 1; s += 2)
            {
                // All fenders sit outside the central traverse circle.
                Vector3 At(float offset, float height, float z) =>
                    V(s * (frame.Axle + offset), frame.Deck + height, frame.Length * z);
                Vector3 side = Vector3.right * s;
                float belt = frame.Belt;
                switch (d.Role)
                {
                    case Role.Ark:
                        IskurFork(b, f, V(s * .81f, .41f, 1.08f), V(s * 1.46f, .46f, -.083f),
                            V(s * .85f, .32f, -.96f), .217f);
                        IskurSpar(b, f, V(s * .96f, .68f, -.61f), V(s * 1.4f, .46f, -.111f),
                            .124f, .081f, .066f);
                        break;
                    case Role.Scout:
                        IskurFork(b, f, At(.09f, .01f, .42f), At(.63f, .045f, -.267f),
                            At(.17f, -.045f, -.55f), .11f);
                        break;
                    case Role.Tank when tier == 1 && d.Layer == Layer.Hover:
                        IskurSpar(b, f, At(.166f, .034f, -.616f), At(.498f, .058f, .416f), .161f, .131f, .088f);
                        IskurSpar(b, f, At(.498f, .058f, .416f), At(.074f, -.108f, 1.296f), .146f, .048f, .075f);
                        IskurSpar(b, f, At(.498f, .058f, .416f), At(.071f, .008f, .609f), .068f, .09f, .035f);
                        break;
                    case Role.Tank when tier == 1:
                        // Single folded prow on the light chassis.
                        IskurSpar(b, f, At(.013f, -.01f, -.88f), At(.249f, .031f, .37f), .156f, .161f, .075f);
                        IskurSpar(b, f, At(.231f, .024f, .329f), At(-.187f, -.096f, 1.27f), .183f, .04f, .086f);
                        break;
                    case Role.Tank:
                        IskurFork(b, f, At(.122f, -.013f, .197f), At(.636f, -.037f, -.976f),
                            At(.167f, -.102f, -.734f), .195f);
                        break;
                    case Role.Heavy when tier == 2:
                        IskurFork(b, f, At(.054f, .02f, -.686f), At(.532f, -.014f, .109f),
                            At(.044f, -.043f, .843f), .21f);
                        IskurSpar(b, f, At(.14f, -.05f, .14f), At(.137f, -.077f, 1.163f), .17f, .073f, .119f);
                        break;
                    case Role.Heavy:
                        for (int i = 0; i < 3; i++)
                        {
                            float z = .877f - i * .557f;
                            IskurSpar(b, f, At(.079f, -.053f, z), At(.515f - .082f * i, -.061f, z - .616f),
                                .197f, .072f, .148f);
                        }
                        IskurSpar(b, f, At(.04f, -.034f, .66f), At(-.14f, -.16f, 1.21f), .259f, .085f, .115f);
                        if (d.Shield > 0)
                        {
                            Vector3 coil = At(.287f, -.077f, -.631f);
                            b.Tube(coil, coil + V(0, .116f, 0), .142f, .192f, f.Edge, 8, Joint);
                            b.Tube(coil + V(0, .113f, 0), coil + V(0, .15f, 0), .136f, .074f, f.Stripe, 8, f.Core);
                        }
                        break;
                    case Role.Artillery:
                        float span = tier == 1 ? .321f : .577f;
                        IskurSpar(b, f, At(.017f, .011f, .98f), At(.033f, -.02f, -.823f),
                            belt * .69f, belt * 1.39f, .075f);
                        IskurFork(b, f, At(.071f, -.072f, .12f), At(span, -.117f, -1.012f),
                            At(.031f, -.104f, -.717f), .142f);
                        if (tier == 2)
                            IskurSpar(b, f, At(.072f, -.017f, .046f), At(.453f, -.156f, .768f), .16f, .092f, .113f);
                        break;
                    case Role.AA:
                        float slant = tier == 1 ? .45f : tier == 2 ? -.35f : .12f;
                        IskurSpar(b, f, At(.016f, -.04f, -.968f), At(.172f, .013f, slant),
                            .088f, .165f, .074f);
                        IskurSpar(b, f, At(.166f, .006f, slant), At(tier == 2 ? .34f : -.067f, -.081f, 1.08f),
                            .208f, .067f, .102f);
                        if (tier == 3)
                            IskurFork(b, f, At(.15f, -.043f, .25f), At(.562f, -.017f, -.78f),
                                At(.075f, -.11f, -.779f), .174f);
                        break;
                    case Role.Radar when tier == 1:
                        Vector3 shoulder = At(.438f, .308f, .286f);
                        IskurFork(b, f, At(.042f, -.038f, -.793f), shoulder, At(.047f, -.051f, .718f), .177f);
                        IskurSpar(b, f, shoulder, At(-.174f, .143f, .045f), .116f, .089f, .061f);
                        IskurOptics(b, f, shoulder, V(.231f * s, .11f, .967f), .191f);
                        break;
                    case Role.Radar:
                        IskurFork(b, f, At(.037f, -.046f, -.63f), At(.477f, .104f, .786f),
                            At(.055f, -.051f, .578f), .15f);
                        IskurSpar(b, f, At(.026f, -.063f, -.799f), At(.07f, .12f, -.37f), .157f, .084f, .09f);
                        break;
                    case Role.Jammer:
                        IskurSpar(b, f, At(.039f, -.081f, .91f), At(.13f, .04f, -.658f), .074f, .171f, .098f);
                        IskurSpar(b, f, At(.114f, -.134f, -.43f), At(.463f, .688f, -.953f),
                            .257f, .077f, .091f, side);
                        break;
                    case Role.Shield:
                        IskurFork(b, f, At(.116f, -.1f, .66f), At(.481f, .58f, -.084f),
                            At(.162f, -.11f, -.81f), .188f, side);
                        break;
                    case Role.Engineer:
                        IskurCaliper(b, d.MadeAt, tier, s, frame, f);
                        break;
                }
            }
        }

        private static void IskurCaliper(Forge b, Branch branch, int tier, int s, GroundFrame frame, Finish f)
        {
            Vector3 At(float x, float y, float z) => V(s * x, frame.Deck + y, frame.Length * z);
            switch (branch)
            {
                case Branch.Naval:
                    // A narrow waterline float seats each stabilizer on the larger vehicles.
                    float z = tier == 1 ? .49f : tier == 2 ? -.21f : -.83f;
                    float span = 1.02f + .092f * tier;
                    IskurFork(b, f, At(.757f, .094f, .64f), At(span, -.061f, z),
                        At(.737f, .11f, -.655f), .156f);
                    if (tier >= 2)
                    {
                        float stern = tier == 3 ? -1.314f : -.738f;
                        b.Loft(s * span, Joint, f.Plate, .735f, (stern, .31f, .056f, .081f),
                            (z * frame.Length, .362f, .105f, .138f), (.246f, .36f, .084f, .124f),
                            (tier == 3 ? .848f : .514f, .243f, .018f, .032f));
                        if (tier == 3)
                            IskurSpar(b, f, At(.831f, .11f, .534f), At(span, -.115f, .229f), .137f, .088f, .092f);
                    }
                    break;
                case Branch.Air:
                    Vector3 tip = tier switch
                    {
                        1 => At(1.286f, .405f, -.17f),
                        2 => At(1.196f, .236f, .526f),
                        _ => At(1.409f, .665f, -.818f)
                    };
                    IskurFork(b, f, At(.648f, .183f, -.463f), tip, At(.617f, .004f, .284f), .18f);
                    break;
                default:
                    if (tier == 1)
                    {
                        IskurSpar(b, f, At(.542f, -.126f, .343f), At(.972f, -.108f, .84f), .193f, .117f, .103f);
                        IskurSpar(b, f, At(.94f, -.115f, .785f), At(.669f, -.199f, 1.275f), .123f, .068f, .107f);
                    }
                    else if (tier == 2)
                        IskurFork(b, f, At(.608f, .01f, -.468f), At(.991f, .337f, -.794f),
                            At(.612f, -.139f, .531f), .169f);
                    else
                    {
                        Vector3 elbow = At(1.285f, .464f, .188f);
                        IskurFork(b, f, At(.647f, -.023f, -.615f), elbow,
                            At(.66f, -.14f, .259f), .216f, Vector3.right * s);
                        IskurSpar(b, f, elbow, At(1.153f, .101f, .793f), .122f, .057f, .127f);
                    }
                    break;
            }
        }
    }
}
