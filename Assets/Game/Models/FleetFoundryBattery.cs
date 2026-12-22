using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        void FoundryBattery(Design design, Finish f)
        {
            // The bridge aft of this bearing needs a short tail, so the return system
            // and the loading slide sit forward of the trunnions.
            var pivot = V(0, .729f, .472f);
            var hinge = V(0, .2052f, .03648f);
            FoundryGunRace(design.Hull, pivot, f);

            var mount = new Forge();
            FoundryGunSaddle(mount, hinge, f);
            Articulate(design, mount, pivot, Motion.Traverse);

            var cradle = new Forge();
            var slide = new Forge();
            FoundryRecoilPack(cradle, slide, f);
            Articulate(design, slide, pivot + hinge, Motion.Rammer, axis: hinge, tip: .106f * Vector3.forward);
            Articulate(design, cradle, pivot + hinge, Motion.Housing, axis: hinge);

            var barrel = new Forge();
            const float length = 2.86f;
            FoundryGunTube(barrel, f, length);
            Articulate(design, barrel, pivot + hinge, Motion.Gun, axis: hinge, tip: length * Vector3.forward);
        }

        static void FoundryGunRace(Forge b, Vector3 pivot, Finish f)
        {
            // The foredeck stretches with the vehicle. The turntable stays circular.
            float ratio = FactoryRamp.FoundryProfile.x / FactoryRamp.FoundryProfile.z;
            b.Hull(Circle12, 0, pivot.z, .317f, .317f * ratio, .714f, .735f, Joint, Steel, .065f);
            b.Hull(Circle12, 0, pivot.z, .287f, .287f * ratio, .73f, .742f, Steel, Joint, .031f);
            for (int i = 0; i < 12; i++)
            {
                float a = (i + .5f) * Mathf.PI / 6;
                float x = Mathf.Sin(a), z = Mathf.Cos(a);
                b.Post(.289f * x, pivot.z + .289f * ratio * z, .73f, .741f, .012f, f.Edge);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                float x = .264f * s;
                b.Loft(x, Joint, f.Plate, .24f, (.541f, .664f, .038f, .024f),
                    (.622f, .665f, .075f, .048f), (.73f, .647f, .067f, .054f),
                    (.814f, .617f, .036f, .022f));
                b.Panel(x, .68f, .045f, .051f, .712f, f);
                b.Tube(V(.193f * s, .699f, .68f), V(.19f * s, .655f, .804f), .022f, .015f, Steel, 8);
                b.Tube(V(.19f * s, .655f, .804f), V(.216f * s, .612f, .879f), .016f, .026f, f.Carbon, 8);
            }
        }

        static void FoundryGunSaddle(Forge b, Vector3 hinge, Finish f)
        {
            b.Hull(Circle12, 0, 0, .264f, .264f, .009f, .038f, Steel, Joint, .055f);
            b.Hull(Chamfer, 0, -.01f, .225f, .187f, .033f, .059f, Joint, f.Plate, .116f);
            b.Tube(hinge - Vector3.right * .231f, hinge + Vector3.right * .231f, .049f, .049f, Joint, 12);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = .204f * s;
                Vector3 pin = hinge + Vector3.right * x;
                Vector3 outboard = Vector3.right * s;
                // Tapered cast cheeks over the bolt-on bearing blocks.
                b.Loft(x, f.Plate.Shade(.71f), f.Plate, .285f,
                    (-.226f, .095f, .036f, .033f), (-.151f, .143f, .059f, .101f),
                    (.016f, .162f, .057f, .136f), (.096f, .153f, .052f, .128f),
                    (.239f, .099f, .036f, .046f));
                b.Tube(pin + .045f * outboard, pin + .078f * outboard, .089f, .08f, Joint, 12, Steel, structural: true);
                b.Tube(pin + .075f * outboard, pin + .095f * outboard, .066f, .06f, f.Plate, 12, f.Stripe, structural: true);
                b.Shell(.209f * s, f.Plate.Shade(.87f), f.Edge, .212f,
                    (.073f, .217f, .053f, .026f), (.163f, .194f, .081f, .035f),
                    (.258f, .133f, .066f, .026f), (.299f, .094f, .049f, .017f));
                b.Tube(V(s * .17f, .082f, -.177f), V(s * .16f, .064f, -.226f),
                    .061f, .052f, f.Carbon, 10, Steel);
            }

            // Separate optical periscope and oil cooler keep the central breech channel clear.
            b.Shell(-.216f, f.Carbon, f.Plate, .25f, (.151f, -.128f, .065f, .088f),
                (.258f, -.129f, .06f, .067f), (.298f, -.111f, .044f, .048f));
            b.Loft(-.22f, f.Plate, f.Edge, .308f, (-.216f, .307f, .055f, .027f),
                (-.155f, .326f, .073f, .053f), (-.058f, .338f, .064f, .041f));
            b.Hull(Chamfer, .202f, -.13f, .074f, .097f, .179f, .277f, f.Plate, f.Edge, .14f);
            b.BeginCloseUp();
            b.Box(-.22f, -.058f, .057f, .008f, .309f, .364f, Joint);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = -.22f + s * .027f;
                float r = s > 0 ? .016f : .023f;
                b.Tube(V(x, .336f, -.064f), V(x, .336f, -.039f), r, r, Steel, 10, Glass);
                b.Tube(V(x, .336f, -.046f), V(x, .336f, -.037f), r * .76f, r * .74f, Glass, 10, s > 0 ? f.Core : FieldGlass);
                Vector3 pin = hinge + Vector3.right * (.293f * s);
                b.Tube(pin, pin + Vector3.right * (.015f * s), .033f, .027f, f.Edge, 8, Joint);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3;
                    Vector3 fastener = pin + V(0, .048f * Mathf.Cos(a), .048f * Mathf.Sin(a));
                    b.Tube(fastener, fastener + Vector3.right * (s * .012f), .008f, .007f, Steel, 6);
                }
                // The return line loops beneath the bearing and terminates at the shield.
                Vector3 elbow = V(.28f * s, .093f, -.044f);
                Vector3 returnPort = V(.242f * s, .124f, .201f);
                b.Tube(V(.252f * s, .154f, -.153f), elbow, .017f, .012f, f.Carbon, 7);
                b.Tube(elbow, returnPort, .012f, .012f, Joint, 7);
                b.Tube(Vector3.Lerp(elbow, returnPort, .78f), returnPort, .017f, .022f, Steel, 8);
                b.Box(.219f * s, .204f, .043f, .009f, .174f, .196f, f.Stripe);
            }
            b.Panel(.202f, -.13f, .047f, .071f, .281f, f);
        }

        static void FoundryRecoilPack(Forge b, Forge slide, Finish f)
        {
            b.Loft(0, Joint, f.Plate, .33f,
                (-.116f, .013f, .056f, .052f), (-.066f, .006f, .105f, .097f),
                (.15f, -.005f, .101f, .099f), (.336f, -.016f, .082f, .085f),
                (.485f, -.003f, .063f, .066f));
            b.Tube(V(0, 0, .337f), V(0, 0, .508f), .084f, .073f, f.Plate, 16, Joint, structural: true);
            b.Tube(V(0, 0, .49f), V(0, 0, .534f), .081f, .075f, Steel, 16, Joint, structural: true);
            // A long buffer on the right, a shorter accumulator and pressure hose on the left.
            for (int s = -1; s <= 1; s += 2)
            {
                float stop = s > 0 ? .429f : .293f;
                Vector3 Axis(float z) => V(s * .098f, .061f, z);
                b.Tube(Axis(-.095f), Axis(stop), .048f, .042f, f.Plate, 12, Steel, structural: true);
                b.Tube(Axis(stop), Axis(.559f), .019f, .019f, Piston, 10, structural: true);
                b.Tube(Axis(.558f), V(s * .036f, .014f, .52f), .033f, .033f, Steel, 10, structural: true);
                b.Tube(Axis(-.11f), Axis(-.087f), .037f, .048f, Joint, 10);
                b.Tube(Axis(stop - .031f), Axis(stop + .015f), .05f, .046f, Steel, 10, Joint);

                float rail = .042f * s;
                Vector3 Guide(float z) => V(rail, .133f, z);
                b.Tube(Guide(.021f), Guide(.493f), .014f, .014f, Steel, 8, structural: true);
                b.Box(rail, .062f, .021f, .039f, .069f, .148f, f.Plate, structural: true);
                b.Tube(Guide(.461f), V(rail, .053f, .485f), .021f, .024f, f.Edge, 8, structural: true);
                slide.Tube(Guide(.219f), Guide(.31f), .026f, .026f, f.Carbon, 10, Steel, structural: true);
            }
            slide.Hull(Chamfer, 0, .264f, .063f, .041f, .128f, .177f, f.Plate, f.Edge, structural: true);
            slide.Box(0, .267f, .04f, .01f, .176f, .181f, Warning);
            b.BeginCloseUp();
            b.Box(0, -.113f, .044f, .014f, -.025f, .046f, Joint);
            b.Tube(V(0, 0, -.122f), V(0, 0, -.14f), .026f, .024f, Steel, 8, Dark);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = .098f * s;
                b.Tube(V(x, .061f, .132f), V(x, .061f, .151f), .051f, .051f, f.Edge, 10);
                b.Tube(V(x, .071f, .133f), V(x, .11f, .133f), .014f, .014f, Steel, 6);
            }
            b.Tube(V(-.098f, .102f, .138f), V(-.102f, .121f, .247f), .013f, .011f, f.Carbon, 7);
            b.Tube(V(-.102f, .121f, .247f), V(-.098f, .095f, .288f), .011f, .015f, Joint, 7);
        }

        static void FoundryGunTube(Forge b, Finish f, float length)
        {
            Vector3 At(float z) => V(0, 0, z);
            // Leave the polished section bare for the full travel of the hydraulic slide.
            b.Tube(At(.335f), At(.812f), .062f, .054f, Piston, 16, structural: true);
            b.Tube(At(.78f), At(1.79f), .057f, .046f, f.Carbon, 16);
            b.Loft(0, Joint, f.Plate, .53f, (.766f, 0, .069f, .069f), (.816f, 0, .106f, .101f),
                (.89f, 0, .103f, .098f));
            FoundryVentJacket(b, f);
            b.Loft(0, Steel, f.Edge, .52f, (1.721f, 0, .075f, .072f), (1.759f, 0, .074f, .071f),
                (1.835f, 0, .05f, .05f));
            b.Tube(At(1.76f), At(2.65f), .05f, .037f, Steel, 16);
            b.Tube(At(1.91f), At(2.365f), .052f, .045f, f.Plate, 16);
            b.Tube(At(2.335f), At(2.389f), .046f, .043f, Joint, 16, structural: true);
            b.Tube(At(2.548f), At(2.64f), .041f, .05f, f.Carbon, 16, structural: true);

            // A flattened heat shield flares over the last section, ending at a round crown.
            b.Loft(0, Joint, f.Plate, .36f, (2.608f, 0, .046f, .045f), (2.657f, 0, .071f, .055f),
                (2.78f, 0, .069f, .054f), (length - .034f, 0, .05f, .05f));
            MuzzleCrown(b, At(length), .051f, .0285f, .034f, f.Carbon, Steel);
            b.Tube(At(.717f), At(.771f), .061f, .064f, Joint, 12);
            b.Tube(At(.737f), At(.753f), .064f, .065f, Warning, 12);
            b.Tube(At(1.907f), At(1.943f), .054f, .054f, f.Stripe, 16);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(.069f * s, 2.716f, .004f, .059f, -.025f, .025f, Dark);
                for (int i = 0; i < 4; i++)
                    b.Box(.072f * s, 2.677f + i * .026f, .007f, .006f, -.025f, .025f, Steel, s * 23);
                for (int i = 0; i < 5; i++)
                {
                    float z = .97f + i * .155f;
                    float y = .09f - .03f * (z - .88f);
                    b.Post(s * .39f * y, z, y - .009f, y + .007f, .009f, Steel);
                }
            }
        }

        // The armor jacket is open on both sides. Each sloping web has a thick inner edge
        // visible against the dark liner through the next vent.
        static void FoundryVentJacket(Forge b, Finish f)
        {
            const float back = .88f, front = 1.73f;
            Vector3 Skin(float x, float y, float z)
            {
                float height = .09f - .03f * (z - back);
                return V(x * (height + .004f), y * height, z);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                void Strip(float x1, float y1, float x2, float y2, Vector3 normal, Alloy finish)
                {
                    b.Quad(Skin(x1, y1, back), Skin(x2, y2, back),
                        Skin(x2, y2, front), Skin(x1, y1, front), finish, normal);
                }
                var side = Vector3.right * s;
                var up = Vector3.up * s;
                Strip(-.63f, s, .63f, s, up, f.Plate);
                Strip(-.14f, 1.012f * s, .14f, 1.012f * s, up, f.Stripe);
                for (int t = -1; t <= 1; t += 2)
                {
                    Strip(.63f * s, t, s, .64f * t, side + Vector3.up * t, f.Edge);
                    Strip(s, .64f * t, s, .4f * t, side, f.Plate);
                    Strip(s, .4f * t, .82f * s, .4f * t, -Vector3.up * t, Steel);
                    Strip(.82f * s, .4f * t, 0, .74f * t, -Vector3.up * t, Joint);
                }

                Vector3 Web(float z, float y, float r = 1) => Skin(s * r, y, z + .044f * y);
                for (int i = 0; i < 6; i++)
                {
                    float a = back + i * .155f, c = a + .068f;
                    b.Quad(Web(a, -.4f), Web(a, .4f), Web(c, .4f), Web(c, -.4f), f.Plate, side);
                    b.Quad(Web(a, -.4f, .82f), Web(a, .4f, .82f), Web(c, .4f, .82f), Web(c, -.4f, .82f), Joint, -side);
                    for (int t = -1; t <= 1; t += 2)
                    {
                        float edge = t < 0 ? a : c;
                        b.Quad(Web(edge, -.4f), Web(edge, .4f), Web(edge, .4f, .82f), Web(edge, -.4f, .82f),
                            Steel, Vector3.forward * t);
                    }
                }
            }
        }
    }
}
