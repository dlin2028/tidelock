using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void GeuStrike(Design design, Spec d, Finish f)
        {
            Forge b = design.Hull;
            const float nose = 1.34f, beam = .197f, height = .144f;
            design.Length = 1.34f;
            design.Width = 1.44f;
            FlightBody(b, beam, height, nose, false, d.Faction, f);
            FlightCabin(b, d.Role, d.Tier, beam, height, nose, f);
            b.Loft(0, f.Carbon, f.Plate, .72f,
                (.789f, -.05f, .128f, .084f), (.95f, -.037f, .143f, .103f),
                (1.14f, -.043f, .112f, .092f), (1.26f, -.044f, .083f, .068f),
                (nose, -.048f, .052f, .042f));
            Vector3 eye = V(0, -.048f, nose);
            b.Tube(eye, eye + Vector3.forward * .022f, .042f, .036f, Steel, 12, Glass);
            b.Tube(eye + Vector3.forward * .021f, eye + Vector3.forward * .027f,
                .023f, .021f, Glass, 12, f.Core);

            // The raised engines exhaust above the tailplane, between the two rudders.
            var flaps = new Forge();
            var bombs = new Vector3[d.Guns[0].Barrels];
            var missiles = new Vector3[d.Guns[1].Barrels];
            Vector3 hinge = V(0, 0, -.338f);
            for (int i = 0; i < 2; i++)
            {
                int side = 2 * i - 1;
                float tail = side * .576f;
                Airfoil(b, V(0, .052f, -.79f), V(tail, .05f, -.962f),
                    V(tail, .05f, -1.224f), V(0, .052f, -1.138f), .036f, .019f, f, false);
                b.Shell(tail, f.Plate.Shade(.86f), f.Plate, .66f,
                    (-.048f, -1.134f, .012f, .074f), (.044f, -1.075f, .035f, .196f),
                    (.127f, -1.105f, .031f, .163f), (.356f, -1.23f, .016f, .098f));
                b.Shell(tail, f.Stripe, f.Edge, .66f,
                    (.355f, -1.23f, .016f, .098f), (.393f, -1.243f, .012f, .091f));
                GeuStrikeEngine(b, f, side * .308f);

                // A square inboard flap and a rising outer panel share the wing break.
                Vector3 elbow = V(side * .754f, 0, .316f);
                Vector3 pivot = V(elbow.x, 0, hinge.z);
                Vector3 tip = V(side * 1.364f, .096f, .372f);
                Vector3 aft = V(tip.x, tip.y, -.067f);
                Airfoil(b, V(side * .099f, 0, .686f), elbow, pivot,
                    V(side * .099f, 0, hinge.z), .072f, .041f, f, false);
                Airfoil(b, elbow, tip, aft, pivot, .041f, .019f, f, true);
                Vector3 inner = V(side * .481f, 0, 0);
                Vector3 outer = V(side * .741f, 0, 0);
                b.Tube(hinge + inner, hinge + outer, .012f, .01f, Joint, 8);
                Airfoil(flaps, inner, outer, outer - Vector3.forward * .103f,
                    inner - Vector3.forward * .127f, .018f, .014f, f, false);
                var aileron = new Forge();
                Vector3 axis = (aft - pivot) * .912f;
                b.Tube(pivot, pivot + axis, .009f, .007f, Joint, 8);
                Airfoil(aileron, Vector3.zero, axis, axis - Vector3.forward * .061f,
                    Vector3.back * .103f, .015f, .009f, f, false);
                Articulate(design, aileron, pivot, Motion.Aileron, axis: axis.normalized);

                // Recessed ejector under each wing, clear of the main landing gear.
                float rack = side * .58f;
                b.Shell(rack, f.Carbon, Steel, .56f, (-.137f, .112f, .041f, .155f),
                    (-.076f, .088f, .026f, .174f), (.006f, .059f, .044f, .212f));
                b.Loft(rack, Joint, f.Plate, .57f,
                    (-.14f, -.145f, .041f, .032f), (-.058f, -.148f, .081f, .062f),
                    (.253f, -.148f, .081f, .062f), (.334f, -.142f, .053f, .042f),
                    (.383f, -.137f, .014f, .013f));
                bombs[i] = V(rack, -.223f, .092f);
                b.Tube(bombs[i] + Vector3.up * .033f, bombs[i], .071f, .064f, Steel, 12, Dark);

                float rail = side * 1.387f;
                Vector3 Rail(float z) => V(rail, tip.y, z);
                b.Loft(rail, f.Carbon, f.Plate, .64f,
                    (-.256f, tip.y, .029f, .033f), (-.139f, tip.y, .056f, .061f),
                    (.369f, tip.y, .056f, .061f), (.481f, tip.y, .044f, .043f));
                b.Tube(Rail(.395f), Rail(.422f), .057f, .055f, f.Stripe, 12);
                b.Tube(Rail(-.253f), Rail(-.273f), .03f, .027f, Joint, 10, Dark);
                missiles[i] = Rail(.509f);
                b.Tube(Rail(.478f), missiles[i], .043f, .037f, Steel, 12, Dark);
                b.Tube(Rail(.199f), Rail(.199f) + Vector3.right * (side * .065f),
                    .018f, .013f, Joint, 8, side < 0 ? Hot : Lamp);
            }
            Articulate(design, flaps, hinge, Motion.Flap);
            Socket(design, 0, bombs, Vector3.down);
            Socket(design, 1, missiles, Vector3.forward);
        }

        private static void GeuStrikeEngine(Forge b, Finish f, float x)
        {
            b.Loft(x, Joint, f.Plate, .63f,
                (-.591f, .09f, .036f, .039f), (-.354f, .024f, .079f, .104f),
                (-.145f, .021f, .096f, .106f), (.054f, .013f, .086f, .067f),
                (.32f, .014f, .023f, .018f));
            const float y = .186f;
            Vector3 Axis(float z) => V(x, y, z);
            b.Loft(x, f.Plate.Shade(.73f), f.Plate, 1,
                (-.715f, y, .094f, .094f), (-.59f, y, .115f, .115f),
                (-.362f, y, .134f, .134f), (-.128f, y, .145f, .145f),
                (.03f, y, .137f, .137f), (.094f, y, .129f, .129f));
            b.Tube(Axis(-.711f), Axis(-.767f), .095f, .08f, Joint, 16, Dark);
            b.Exhaust(Axis(-.768f), .08f);
            b.Tube(Axis(.039f), Axis(.067f), .137f, .134f, f.Stripe, 16);
            b.Tube(Axis(.09f), Axis(.116f), .13f, .124f, Steel, 16, Dark);
            for (int i = 0; i < 12; i++)
            {
                Vector3 Blade(float offset, float radius)
                {
                    float angle = (30 * i + offset) * Mathf.Deg2Rad;
                    return Axis(.118f) + V(Mathf.Cos(angle), Mathf.Sin(angle), 0) * radius;
                }
                b.Quad(Blade(0, .024f), Blade(15, .108f), Blade(32, .108f), Blade(23, .024f),
                    Steel.Shade(.72f), Vector3.forward);
            }
            b.Tube(Axis(.115f), Axis(.156f), .033f, .009f, Joint, 12, Steel);
        }
    }
}
