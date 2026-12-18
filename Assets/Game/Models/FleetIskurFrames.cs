using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private static void IskurCover(Forge b, Finish f, float x, float z, float w, float l,
            float bottom, float top)
        {
            float seam = Mathf.Lerp(bottom, top, .32f);
            b.Shell(x, f.Carbon, f.Plate, .475f,
                (bottom, z, w * .84f, l * .92f),
                (seam - .009f, z, w * .952f, l * .96f),
                (seam, z, w * .96f, l * .97f),
                (seam + .009f, z, w, l),
                (Mathf.Lerp(seam, top, .72f), z, w * .976f, l * .972f),
                (top, z, w * .78f, l * .828f));
            b.Box(x, z + l * .48f, w * .485f, l * .033f, top, top + .005f, f.Stripe);
            if (w > .12f && l > .2f)
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Box(x + s * w * .59f, z, .006f, l * .46f, top + .002f, top + .002f, f.Edge);
                    b.Box(x + s * w * .59f, z - l * .42f, .015f, .02f, top, top + .009f, Steel);
                }
        }

        private static void IskurPort(Forge b, Finish f, float x, float z, float y, float r)
        {
            Vector3 Up(float h) => V(x, y + h, z);
            b.Tube(Up(-.013f), Up(.024f), r, r * .9f, f.Edge, 16, f.Carbon);
            b.Tube(Up(.02f), Up(.032f), r * .71f, r * .67f, Steel, 12, Glass);
            b.Box(x, z - r * .8f, r * .12f, r * .085f, y + .025f, y + .025f, f.Stripe);
        }

        private void IskurMobile(Design design, Spec d, int tier, Finish f)
        {
            if (tier < 4 && d.Layer is not (Layer.Air or Layer.Naval or Layer.Sub))
                design.Profile = d.Layer == Layer.Hover ? V(.854f, .861f, 1.134f) : V(.858f, .882f, 1.127f);
            if (d.Layer == Layer.Air) IskurAirframe(design, d, tier, f);
            else if (d.Layer is Layer.Naval or Layer.Sub) IskurFlotilla(design, d, f);
            else if (d.Role == Role.Engineer) IskurTender(design, d, tier, f);
            else IskurChassis(design, d, f);
        }

        // The whole yoke slews. The emitter bank pitches about the cross shaft,
        // with one physical opening and one attachment per simulated tube.
        private void IskurBank(Design design, Spec d, int slot, Finish f, Vector3 pivot, float r, float length)
        {
            if (slot >= d.Guns.Length) return;
            Gun gun = d.Guns[slot];
            int count = gun.Barrels;
            bool lens = gun.Kind is ShotKind.Beam or ShotKind.Disruptor;
            bool pod = gun.Kind is ShotKind.Rocket or ShotKind.AntiMissile;
            var yoke = new Forge();
            // Keep the center open at full elevation. Invert only the support
            // under an aircraft so that the port order stays the same.
            r *= .817f;
            bool underside = d.Layer == Layer.Air && pivot.y < 0;
            float rise = underside ? -r : r;
            var axis = V(0, .948f * rise, .122f * r);
            yoke.Hull(Circle12, 0, 0, r * .77f, r * .77f, -.18f * r, .18f * r, Joint, Steel);
            IskurCover(yoke, f, 0, -.38f * r, r * .89f, r * .87f, (underside ? -.305f : .11f) * r,
                (underside ? -.11f : .305f) * r);
            if (!underside) yoke.Panel(0, -.746f * r, .33f * r, .169f * r, .311f * r, f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 across = Vector3.right * (side * r);
                yoke.Loft(.894f * side * r, f.Edge, f.Plate, .4f,
                    (-.938f * r, .323f * rise, .079f * r, .106f * r),
                    (-.32f * r, .528f * rise, .109f * r, .299f * r),
                    (.122f * r, .668f * rise, .101f * r, .429f * r),
                    (.4f * r, .663f * rise, .073f * r, .215f * r));
                yoke.Tube(axis + across * .65f, axis + across * 1.021f, .184f * r, .172f * r, Joint, 12, Steel);
                yoke.Tube(axis + across * 1.015f, axis + across * 1.041f, .109f * r, .091f * r, Steel, 10, f.Stripe);
            }
            yoke.Tube(axis - Vector3.right * (.749f * r), axis + Vector3.right * (.749f * r), .212f * r, .212f * r, f.Edge, 12);
            if (slot == 0 && d.Layer != Layer.Air)
                TurretInstruments(yoke, f, axis + V(-.913f, .139f, 0) * r, axis + V(.913f, .139f, 0) * r,
                    .411f * r, d.Layer != Layer.Naval);
            Articulate(design, yoke, pivot, Motion.Traverse, slot);

            // A ripple moves one sleeve at a time. Keep linked openings on a
            // single carriage, but give each alternating sleeve its own slide
            // and effect origin on the same cross shaft.
            bool separate = count > 1 && !gun.Linked;
            var bank = new Forge();
            var tips = separate ? null : new Vector3[count];
            if (!separate)
                bank.Hull(Chamfer, 0, length * .117f, .74f * r, .129f * length, -.175f * r, .175f * r, Joint, f.Edge);
            float bore = r * (count == 1 ? .126f : .32f / count);
            for (int i = 0; i < count; i++)
            {
                float x = (i - (count - 1) * .5f) * (1.48f * r / count);
                Vector3 At(float t) => V(x, 0, t * length);
                if (separate)
                    bank.Hull(Chamfer, x, length * .117f, .70f * r / count, .129f * length, -.175f * r, .175f * r, Joint, f.Edge);
                else tips[i] = At(1);
                bank.Tube(At(.05f), At(.91f), bore, bore * .77f, f.Carbon, 8);
                bank.Tube(At(.18f), At(pod ? .86f : .48f), bore * 1.1f, bore * .99f, f.Plate, 8);
                bank.Tube(At(.31f), At(.344f), bore * 1.13f, bore * 1.1f, f.Stripe, 8);
                EmitterCollar(bank, At(1), length * .164f, bore, bore, f.Edge, lens ? f.Core : Dark);
                if (lens)
                {
                    bank.Loft(x, f.Edge, f.Plate, .41f,
                        (.08f * length, 0, bore * 2.12f, bore * 1.23f),
                        (.414f * length, 0, bore * 1.74f, bore * 1.25f),
                        (.51f * length, 0, bore * 1.19f, bore * 1.046f),
                        (.68f * length, 0, bore * 1.05f, bore * .92f));
                    bank.Box(x, .325f * length, bore * .6f, .102f * length, bore * 1.204f, bore * 1.277f, Joint);
                    bank.Box(x, .322f * length, bore * .185f, .089f * length, bore * 1.27f, bore * 1.31f, f.Conduit);
                }
                if (!separate) continue;
                Articulate(design, bank, pivot + axis, Motion.Gun, slot, axis: axis, tip: At(1), barrel: i);
                if (i + 1 < count) bank = new Forge();
            }
            if (!separate) Articulate(design, bank, pivot + axis, Motion.Gun, slot, axis: axis, tips: tips);
        }

        // Open annular lift duct. Three swept stators hold the hub below the spinning vanes.
        private void IskurDuct(Design design, Finish f, Vector3 p, float r, Vector3 root, bool illuminatedHub = false)
        {
            var b = design.Hull;
            Vector3 Radial(float i) => Quaternion.AngleAxis(i * 20, Vector3.up) * Vector3.forward;
            Vector3 Rim(float i, float w, float h) => p + (Radial(i) * w + Vector3.up * h) * r;
            // Opposite shafts counter-rotate. Mirror the blade pitch so the
            // raised edge leads on both sides and both fans push air down.
            int shaft = p.x < 0 ? 0 : 1;
            Vector3 Blade(float i) => Radial(shaft == 0 ? i : -i);
            var rotor = new Forge();
            for (int i = 0; i < 18; i++)
            {
                Vector3 outward = Radial(i + .5f);
                void Band(float w0, float y0, float w1, float y1, Alloy paint, Vector3 axis) =>
                    b.Quad(Rim(i, w0, y0), Rim(i + 1, w0, y0), Rim(i + 1, w1, y1), Rim(i, w1, y1), paint, axis);
                Alloy ceramic = i % 9 == 1 ? f.Stripe : i % 3 == 0 ? f.Plate.Shade(.85f) : f.Plate;
                Band(.922f, -.214f, 1, -.074f, f.Edge, outward);
                Band(1, -.074f, .997f, -.038f, f.Carbon, outward);
                Band(.997f, -.038f, .977f, .155f, ceramic, outward);
                Band(.977f, .155f, .852f, .197f, ceramic, Vector3.up);
                Band(.852f, .197f, .806f, .118f, Steel, -outward);
                Band(.806f, .118f, .814f, -.214f, f.Carbon, -outward);
                Band(.814f, -.214f, .922f, -.214f, Joint, Vector3.down);
                if (i % 6 == 0)
                    b.Tube(Rim(i, 0, -.116f), Rim(i + .5f, .867f, -.154f), r * .059f, r * .034f, Joint, 6);
                if (i % 2 == 0)
                    rotor.Quad(Blade(i) * (.122f * r), Blade(i + .37f) * (.779f * r),
                        (Blade(i + 1.095f) * .774f + Vector3.up * .056f) * r, Blade(i + 1.29f) * (.124f * r),
                        i == 0 ? f.Stripe : Steel, Vector3.up);
            }
            rotor.Tube(Vector3.down * (.156f * r), Vector3.up * (.121f * r), .186f * r, .134f * r, f.Edge, 10, Steel);
            // A fixed foreign-object guard sits above the rotating fan.
            for (int j = -3; j <= 3; j++)
            {
                float x = j * .225f;
                float reach = Mathf.Sqrt(.924f * .924f - x * x);
                b.Tube(p + V(x, .193f, -reach) * r, p + V(x, .193f, reach) * r,
                    .011f * r, .011f * r, Joint, 5);
            }
            if (illuminatedHub)
            {
                // Sunline's bearing caps turn with the shaft. The index stroke
                // on the sloping face makes counter-rotation visible at idle.
                rotor.Post(0, 0, .035f, .05f, .029f, Steel);
                rotor.Shell(0, f.Edge, f.Plate, 1,
                    (.047f, 0, .058f, .058f), (.062f, 0, .067f, .067f), (.094f, 0, .037f, .037f));
                rotor.Tube(V(0, .093f, 0), V(0, .101f, 0), .026f, .021f, f.Carbon, 12, f.Core);
                rotor.Tube(V(0, .093f, .039f), V(0, .062f, .066f), .006f, .009f, f.Stripe, 6);
            }
            Articulate(design, rotor, p, Motion.Rotor, shaft);
            IskurSpar(b, f, root, p + (root - p).normalized * (r * .88f), r * .418f, r * .256f, r * .176f);
        }

        // Every axle is paired. Keep the tyre radius tied to the pivot used by Motion.Wheel.
        private void IskurAxles(Design design, GroundFrame frame, int rows, float radius, Finish f)
        {
            var b = design.Hull;
            float span = frame.Axle, width = frame.Belt * .83f;
            float y = radius + .012f;
            design.Contact = (Plume.Tire, span, width);
            for (int row = 0; row < rows; row++)
            {
                float z = Mathf.Lerp(-.68f, .68f, (float)row / (rows - 1)) * frame.Length;
                b.Tube(V(-span, y, z), V(span, y, z), .053f, .053f, Joint);
                for (int s = -1; s <= 1; s += 2)
                {
                    var axle = new Forge();
                    float x = s * span;
                    Vector3 At(float t) => V(t * s * width, 0, 0);
                    axle.Tube(At(-1), At(.79f), radius, radius, Dark, 18);
                    axle.Tube(At(.78f), At(1), radius, .86f * radius, Dark, 18);
                    axle.Tube(At(.97f), At(1.08f), .67f * radius, .61f * radius, Steel, 14, f.Edge);
                    axle.Tube(At(1.07f), At(1.16f), .43f * radius, .367f * radius, Joint, 10, f.Plate);
                    for (int i = 0; i < 16; i++)
                    {
                        float angle = i * Mathf.PI / 8;
                        var normal = V(0, Mathf.Sin(angle), Mathf.Cos(angle));
                        Vector3 tread = normal * (radius - .016f);
                        axle.Tube(At(-.91f) + tread, At(.83f) + tread, .016f, .016f, Joint.Shade(.62f), 4);
                        if (i % 4 == 0)
                            axle.Tube(At(1.06f) + normal * (.51f * radius), At(1.105f) + normal * (.51f * radius),
                                .013f, .013f, Steel, 6);
                    }
                    MountWheel(design, axle, V(x, y, z), s * width * 1.16f, f);
                }
            }
        }

        // Mark the joints between the sloping nose panels. Both surface heights
        // come from the loft stations so the inlay follows each deck's rake.
        private static void IskurNosePanels(Forge b, Finish f, float width, float z0, float y0, float z1, float y1)
        {
            Vector3 At(float t, float across) => V(across * width, Mathf.Lerp(y0, y1, t) + .003f, Mathf.Lerp(z0, z1, t));
            for (int s = -1; s <= 1; s += 2)
            {
                b.Quad(At(.011f, s * .577f), At(.964f, s * .317f), At(.964f, s * .334f), At(.011f, s * .594f),
                    f.Edge, Vector3.up);
                b.Quad(At(.156f, s * .24f), At(.206f, s * .24f), At(.206f, s * .48f), At(.156f, s * .48f),
                    f.Stripe, Vector3.up);
            }
            b.Quad(At(.741f, -.356f), At(.741f, .356f), At(.76f, .356f), At(.76f, -.356f), Joint, Vector3.up);
        }

        // A load-bearing keel under a sloping ceramic deck. The road chassis has a
        // common mudguard over each wheel row. Tracked units carry their own skirts.
        private float IskurRoadDeck(Design design, Spec d, Finish f)
        {
            GroundFrame frame = GroundFrame.For(d.Role, d.Tier, 2);
            var b = design.Hull;
            bool tracks = d.Role is Role.Engineer or Role.Artillery || d.Tier == 3;
            float axle = frame.Axle, length = frame.Length, belt = frame.Belt;
            float y = frame.Deck + (tracks ? .046f : .087f);
            float w = axle - belt * .79f;
            float nose = length * (tracks ? 1.081f : 1.126f);
            design.Width = axle + belt * 1.18f;
            design.Length = nose;
            if (tracks) Treads(design, frame, d, f);
            else
            {
                int rows = d.Role is Role.Heavy or Role.AA ? 3 : 2;
                IskurAxles(design, frame, rows, frame.Deck * .442f, f);
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * axle;
                    b.Loft(x, f.Edge, f.Plate, .36f,
                        (-length, y - .126f, belt * .703f, .023f),
                        (-length * .78f, y - .031f, belt * 1.04f, .053f),
                        (length * .76f, y - .031f, belt * 1.04f, .053f),
                        (length * 1.042f, y - .141f, belt * .612f, .03f));
                    b.Panel(x, -.51f * length, belt * .64f, .142f, y + .023f, f);
                    b.Box(x, .489f * length, belt * .67f, .033f, y + .021f, y + .027f, f.Stripe);
                    for (int end = -1; end <= 1; end += 2)
                    {
                        float rail = x + s * belt * .665f;
                        float z = length * end * .23f;
                        float h = ServiceHeight(d), r = h * .055f;
                        b.Post(rail, z, y, y + h, r, f.Edge);
                        b.Tube(V(rail, y + h - r, z), V(rail, y + h - r, 0), r, r, Steel, 6);
                    }
                }
            }
            b.Loft(0, Joint, f.Edge, .42f,
                (-length * .935f, y * .58f, w * .87f, y * .224f),
                (-length * .67f, y * .54f, w, y * .308f),
                (length * .59f, y * .54f, w, y * .308f),
                (nose * .986f, y * .556f, w * .76f, y * .157f));
            b.Loft(0, f.Edge, f.Plate, .37f,
                (-length * .929f, y * .756f, w * .978f, .062f),
                (-length * .727f, y - .097f, axle * .96f, .097f),
                (length * .513f, y - .097f, axle * .96f, .097f),
                (nose, y * .664f, w * .82f, .044f));
            IskurNosePanels(b, f, w, length * .513f, y, nose, y * .664f + .044f);
            VisionBlocks(b, f, V(-w * .362f, y - .022f, length * .571f), w * .269f);
            RadioWhip(b, V(axle * .601f, y - .031f, -.674f * length), .498f, .221f);
            b.Hull(Chamfer, 0, .045f, w * .86f, length * .471f, y - .066f, y + .016f, Joint, f.Plate);
            b.Box(0, nose, w * .61f, .014f, y * .603f, y * .718f, f.Carbon);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(s * w * .487f, nose + .014f, .027f, .005f, y * .64f, y * .679f, Lamp);
                b.Panel(s * w * .471f, -.599f * length, w * .309f, length * .09f, y + .007f, f);
            }
            if (d.Role is Role.Jammer or Role.Radar or Role.AA || (d.Role == Role.Heavy && !tracks))
                IskurHatch(b, f, 0, -.611f * length, y, Mathf.Min(.065f / d.Radius, w * .148f));
            return y + .016f;
        }

        // The lift ducts sit against the central hull on short, enclosed plenums.
        // Balance light skaters on a forward pair and a single aft fan.
        // Heavier rigs spread their load over two pairs, leaving the deck free.
        private void IskurSkirt(Design design, Finish f, float w, float length, float deck,
            float radius, float front, float rear, bool singleAft)
        {
            var b = design.Hull;
            const float y = .194f;
            float span = w + radius + .022f;
            float stern = singleAft ? rear + radius * .96f : -length;
            design.Width = span + radius;
            design.Length = Mathf.Max(length, -rear + radius, front + radius);
            b.Loft(0, f.Carbon, f.Edge, .43f, (stern, .21f, w * .71f, .091f),
                (stern * .68f, .205f, w, .129f),
                (.43f * length, .205f, w, .129f), (length * .96f, .218f, w * .48f, .048f));
            b.Loft(0, f.Edge, f.Plate, .48f,
                (stern, .279f, w * .72f, .054f),
                (stern * .71f, deck - .113f, w, .113f),
                (.441f * length, deck - .113f, w, .113f),
                (.869f * length, deck - .158f, w * .706f, .079f),
                (length, deck - .182f, w * .402f, .051f));
            IskurNosePanels(b, f, w, .441f * length, deck, .869f * length, deck - .079f);
            if (w > .225f)
            {
                VisionBlocks(b, f, V(.17f * w, deck - .035f, .582f * length), w * .373f);
                RadioWhip(b, V(-w * .69f, deck - .042f, stern * .486f), .448f, .236f);
            }
            else RadioWhip(b, V(-w * .601f, deck - .028f, stern * .467f), .296f);
            IskurOptics(b, f, V(0, deck - .173f, length * .964f), Vector3.forward, .047f);
            if (singleAft)
                IskurDuct(design, f, V(0, y, rear), radius, V(0, .233f, stern * .71f));
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * span;
                void Fan(float z)
                {
                    IskurDuct(design, f, V(x, y, z), radius, V(s * .53f * w, .214f, z * .78f));
                    b.Hull(Chamfer, s * w * .89f, z, radius * .326f, radius * .716f,
                        .143f, .247f, Joint, f.Plate);
                }
                Fan(front);
                if (!singleAft) Fan(rear);
                float rail = s * (w + .064f);
                float back = singleAft ? stern - .086f : rear + radius * .76f;
                float nose = front - radius * .709f;
                b.Loft(rail, f.Edge, f.Plate, .44f,
                    (back, .228f, .074f, .059f),
                    (Mathf.Lerp(back, nose, .285f), .247f, .109f, .089f),
                    (Mathf.Lerp(back, nose, .628f), .247f, .109f, .089f),
                    (nose, .211f, .085f, .046f));
                b.Panel(rail, Mathf.Lerp(back, nose, .457f), .048f, (nose - back) * .13f, .34f, f);
                b.Tube(V(rail, .228f, back + .024f), V(rail, .228f, back - .072f),
                    .063f, .052f, Steel, 10, Dark);
            }
        }

        private void IskurTender(Design design, Spec d, int tier, Finish f)
        {
            var b = design.Hull;
            bool dock = d.Layer == Layer.Amphibious, air = d.MadeAt == Branch.Air;
            float deck = .444f + .037f * tier;
            if (dock) deck = IskurRoadDeck(design, d, f);
            else
            {
                float length = (air ? 1.082f : 1.013f) + tier * .071f;
                float radius = (air ? .264f : .228f) + tier * .026f;
                float front = air ? .289f + .154f * tier : .237f + .106f * tier;
                float rear = tier == 1 ? -.98f : air ? -.729f : -.572f - .047f * tier;
                IskurSkirt(design, f, .307f + tier * .022f, length, deck, radius, front, rear, tier == 1);
            }
            // Dock tenders carry sealed sonar housings. Airfield crews carry
            // longer booms with service tanks behind the turntable.
            float toolZ = air ? .363f : dock && tier == 2 ? .447f : .249f;
            float top = deck + .092f;
            IskurCover(b, f, 0, -.294f, .303f, .404f, deck - .078f, top);
            b.Chevrons(0, -.193f, top + .009f, .046f, f.Badge, tier);
            IskurHatch(b, f, 0, -.457f, top, Mathf.Min(.078f / d.Radius, .086f));
            for (int s = -1; s <= 1; s += 2)
            {
                if (dock)
                {
                    // The T2's short wide sonar array sits on a crossmember.
                    // The heavier T3 carries full-length housings along the tracks.
                    float x = s * (tier == 1 ? .452f : tier == 2 ? .878f : .665f);
                    float z = tier == 2 ? .263f : tier == 3 ? -.038f : .38f;
                    float width = tier == 2 ? .138f : .055f + .049f * tier;
                    float length = tier == 2 ? .297f : tier == 3 ? 1.052f : .524f;
                    if (tier == 2)
                        b.Hull(Chamfer, x * .64f, z, .311f, .117f, deck - .094f, deck + .066f, f.Edge, f.Plate);
                    IskurCover(b, f, x, z, width, length, deck - .127f, deck + .044f);
                    b.Tube(V(x, deck - .061f, z + length * .78f), V(x, deck - .061f, z + length + .058f),
                        width * .773f, width * .683f, f.Edge, 10, Glass);
                    b.Panel(x, z - length * .273f, width * .514f, Mathf.Min(.163f, length * .252f), deck + .048f, f);
                    if (tier == 3)
                        IskurHatch(b, f, x, z - .657f, deck + .044f, .068f / d.Radius);
                    design.Width = Mathf.Max(design.Width, Mathf.Abs(x) + width);
                }
                else if (air)
                {
                    float x = s * (.348f + tier * .049f);
                    float reach = .65f + .158f * tier;
                    b.Hull(Chamfer, x * .52f, -.358f, Mathf.Abs(x) * .563f, .121f, deck - .127f, deck, f.Edge, f.Plate);
                    b.Loft(x, f.Edge, f.Plate, .76f,
                        (-reach, deck, .061f, .059f), (-reach + .131f, deck, .114f, .112f),
                        (-.184f, deck, .114f, .112f), (-.043f, deck, .075f, .071f));
                    b.Box(x, -.33f, .05f, .023f, deck + .098f, deck + .116f, f.Stripe);
                    b.Panel(x, -.527f, .043f, .079f, deck + .114f, f);
                }
                else
                {
                    float x = s * (tier == 3 ? .397f : .281f);
                    float roof = top + (tier == 3 ? .103f : .029f);
                    b.Hull(Chamfer, x, -.217f, tier == 3 ? .168f : .091f, .143f * tier,
                        deck - .096f, roof, f.Edge, f.Plate);
                    b.Panel(x, -.207f, tier == 3 ? .104f : .049f, .103f, roof + .003f, f);
                    if (tier >= 2)
                    {
                        float z = .746f + .137f * tier;
                        IskurSpar(b, f, V(x, deck - .103f, .132f), V(x, .254f, z), .087f, .071f, .064f);
                        b.Box(x, z, .078f, .088f, .182f, .282f, Joint);
                    }
                }
            }
            b.Post(0, toolZ, deck - .066f, top + .009f, .151f, Steel);
            EngineerArm(design, V(0, top, toolZ), (air ? .957f : .77f) + .136f * tier, f);
        }

        private void IskurSurvey(Design design, Finish f, float deck, bool radar)
        {
            var b = design.Hull;
            float top = deck + (radar ? .531f : .241f);
            IskurCover(b, f, 0, -.091f, .323f, .469f, deck - .09f, deck + .109f);
            b.Post(0, -.114f, deck + .089f, top, .061f, Joint);
            for (int s = -1; s <= 1; s += 2)
                b.Tube(V(s * .258f, deck + .054f, -.324f), V(s * .036f, top - .044f, -.114f),
                    .029f, .019f, Steel);
            var head = new Forge();
            head.Hull(Circle8, 0, 0, .187f, .187f, -.059f, .068f, f.Edge, Joint);
            if (radar)
            {
                // One wide, continuous panel with glass beneath the upper lip.
                head.Hull(Chamfer, 0, 0, .683f, .073f, .017f, .241f, f.Edge, f.Plate);
                for (int i = -4; i <= 4; i++)
                {
                    head.Box(i * .137f, .073f, .063f, .009f, .059f, .204f, Glass);
                    head.Box(i * .137f, -.071f, .009f, .016f, .046f, .21f, Steel);
                }
                head.Box(0, .016f, .138f, .023f, .24f, .247f, f.Stripe);
            }
            else
            {
                // The decoy projector sits low on a broad sealed rotating base.
                head.Hull(Chamfer, 0, 0, .45f, .27f, .017f, .208f, f.Edge, f.Plate);
                for (int s = -1; s <= 1; s += 2)
                {
                    head.Hull(Chamfer, .426f * s, 0, .058f, .354f, -.021f, .267f, f.Plate, f.Stripe);
                    head.Box(.481f * s, 0, .009f, .283f, .035f, .215f, f.Carbon);
                    head.Box(.426f * s, .349f, .029f, .014f, .064f, .196f, Glass);
                }
                head.Panel(0, 0, .282f, .154f, .214f, f);
            }
            Articulate(design, head, V(0, top, -.114f), Motion.Sweep);
            IskurOptics(b, f, V(0, deck - .039f, .579f), Vector3.forward, .069f);
        }

        private void IskurSkater(Design design, Spec d, Finish f)
        {
            var b = design.Hull;
            switch (d.Role)
            {
                case Role.Scout:
                    IskurSkirt(design, f, .21f, 1.199f, .397f, .247f, .34f, -.889f, true);
                    b.Loft(0, f.Edge, f.Plate, .69f, (-.489f, .377f, .108f, .054f),
                        (.126f, .397f, .156f, .121f), (.817f, .328f, .079f, .043f));
                    b.Loft(0, f.Carbon, Glass, .74f, (.198f, .461f, .097f, .051f),
                        (.394f, .421f, .123f, .079f), (.731f, .354f, .057f, .039f));
                    // Keep the rotating camera clear of the raised canopy even
                    // when its lens swings over the nose.
                    b.Post(0, -.023f, .454f, .559f, .094f, Joint);
                    var lens = new Forge();
                    lens.Hull(Chamfer, 0, 0, .131f, .097f, -.046f, .091f, f.Edge, f.Plate);
                    IskurOptics(lens, f, V(0, .019f, .067f), Vector3.forward, .065f);
                    Articulate(design, lens, V(0, .598f, -.023f), Motion.Beacon);
                    break;
                case Role.Tank when d.Tier == 1:
                    IskurSkirt(design, f, .301f, 1.167f, .414f, .312f, .388f, -.969f, true);
                    IskurBank(design, d, 0, f, V(0, .415f, .084f), .307f, .874f);
                    break;
                case Role.Tank:
                    IskurSkirt(design, f, .35f, 1.338f, .455f, .309f, .711f, -.779f, false);
                    // The disruptor has its own forward lane between the two
                    // starboard fans, beneath the main lens's traverse circle.
                    IskurCover(b, f, -.106f, .229f, .324f, .336f, .4f, .547f);
                    IskurCover(b, f, .362f, -.129f, .238f, .221f, .314f, .494f);
                    IskurBank(design, d, 0, f, V(-.106f, .546f, .219f), .324f, 1.123f);
                    IskurBank(design, d, 1, f, V(.406f, .494f, -.129f), .192f, .446f);
                    break;
                case Role.Radar:
                    IskurSkirt(design, f, .282f, 1.151f, .438f, .253f, .349f, -.897f, true);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        // Separated cameras give the forward observer a wide baseline.
                        float x = .924f * s;
                        IskurSpar(b, f, V(.17f * s, .369f, -.287f), V(x, .437f, -.083f),
                            .119f, .072f, .056f);
                        IskurOptics(b, f, V(x, .437f, -.136f), Vector3.forward, .099f);
                    }
                    design.Width = 1.042f;
                    IskurCover(b, f, 0, .086f, .242f, .262f, .371f, .59f);
                    IskurBank(design, d, 0, f, V(0, .59f, .086f), .221f, .488f);
                    break;
                case Role.AA:
                    IskurSkirt(design, f, .338f, 1.127f, .427f, .273f, .596f, -.621f, false);
                    IskurBank(design, d, 0, f, V(0, .426f, .023f), .372f, .621f);
                    break;
                case Role.Shield:
                    IskurSkirt(design, f, .395f, 1.255f, .487f, .321f, .691f, -.707f, false);
                    b.Shell(0, f.Edge, f.Plate, .89f, (.384f, 0, .412f, .791f),
                        (.584f, 0, .367f, .666f), (.688f, 0, .296f, .386f), (.731f, 0, .21f, .223f));
                    IskurPort(b, f, 0, 0, .731f, .142f);
                    for (int s = -1; s <= 1; s += 2)
                        IskurSpar(b, f, V(s * .462f, .276f, 0), V(s * .197f, .702f, 0), .112f, .061f, .052f);
                    break;
                default:
                    Ground(design, d, 2, d.Tier, f);
                    break;
            }
        }

        private void IskurChassis(Design design, Spec d, Finish f)
        {
            var b = design.Hull;
            if (d.Role == Role.Ark)
            {
                Crawler(design, d, 2, f);
                for (int s = -1; s <= 1; s += 2)
                {
                    ServiceDecks(design, d, b, f, s, .689f, -.934f, -.773f, .997f, 3);
                    IskurDuct(design, f, V(s * 1.286f, .411f, -.24f), .307f, V(s * .62f, .41f, -.37f));
                    IskurSpar(b, f, V(s * .72f, .381f, .529f), V(s * 1.271f, .416f, .037f), .122f, .061f, .055f);
                }
                IskurBank(design, d, 1, f, V(-.52f, 1.219f, -.837f), .159f, .461f);
                IskurBank(design, d, 2, f, V(.52f, 1.219f, -.837f), .172f, .316f);
                design.Width = 1.593f;
                return;
            }
            if (d.Layer == Layer.Hover)
            {
                IskurSkater(design, d, f);
                return;
            }

            float deck = IskurRoadDeck(design, d, f);
            switch (d.Role)
            {
                case Role.Heavy when d.Tier == 2:
                    IskurCover(b, f, 0, -.017f, .411f, .529f, deck - .103f, deck + .073f);
                    IskurBank(design, d, 0, f, V(0, deck + .072f, .056f), .385f, 1.586f);
                    break;
                case Role.Heavy:
                    // Clockwork's emitter clears the two independent shoulders.
                    // Put the burst battery forward of the shield pack.
                    IskurCover(b, f, 0, .129f, .501f, .542f, deck - .092f, deck + .229f);
                    IskurBank(design, d, 0, f, V(0, deck + .229f, .129f), .442f, 1.437f);
                    IskurCover(b, f, 0, -.731f, .269f, .315f, deck - .097f, deck + .094f);
                    IskurPort(b, f, 0, -.73f, deck + .094f, .174f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float x = .574f * s;
                        IskurCover(b, f, x, -.539f, .244f, .451f, deck - .142f, deck + .051f);
                        b.Panel(x, -.822f, .117f, .077f, deck + .057f, f);
                        b.Hull(Chamfer, x, .444f, .203f, .463f, deck - .12f, deck + .029f, f.Edge, f.Plate);
                        b.Box(x, .599f, .138f, .075f, deck + .029f, deck + .035f, f.Stripe);
                    }
                    IskurCover(b, f, -.659f, .358f, .192f, .236f, deck + .017f, deck + .306f);
                    IskurBank(design, d, 1, f, V(-.676f, deck + .306f, .358f), .166f, .488f);
                    IskurBank(design, d, 2, f, V(.632f, deck + .051f, -.474f), .18f, .339f);
                    break;
                case Role.Artillery:
                    IskurBank(design, d, 0, f, V(0, deck, -.314f), .432f, 1.518f);
                    for (int s = -1; s <= 1; s += 2)
                        IskurCover(b, f, .456f * s, .405f, .134f, .491f, deck - .159f, deck + .058f);
                    break;
                case Role.AA when d.Tier == 2:
                    IskurCover(b, f, -.08f, .229f, .337f, .354f, deck - .044f, deck + .164f);
                    IskurBank(design, d, 0, f, V(-.08f, deck + .164f, .229f), .339f, .787f);
                    IskurCover(b, f, .418f, -.486f, .232f, .267f, deck - .074f, deck + .069f);
                    IskurBank(design, d, 1, f, V(.418f, deck + .069f, -.486f), .197f, .437f);
                    break;
                case Role.AA:
                    IskurCover(b, f, 0, .236f, .457f, .443f, deck - .09f, deck + .14f);
                    IskurBank(design, d, 0, f, V(0, deck + .139f, .252f), .483f, .781f);
                    IskurBank(design, d, 1, f, V(0, deck, -.574f), .228f, .391f);
                    break;
                case Role.Radar:
                case Role.Jammer:
                    IskurSurvey(design, f, deck, d.Role == Role.Radar);
                    break;
            }
        }
    }
}
