using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        static void KiteDetail(Forge body, Forge mount, Forge cradle, Forge barrel, Finish f, float length, float r)
        {
            KiteRunningGear(body, f);
            KiteElevationDrive(mount, f);
            KiteRecuperator(cradle, f, length);
            KiteJacket(barrel, f, length, r);
        }

        static void KiteRunningGear(Forge b, Finish f)
        {
            var frame = GroundFrame.For(Role.Artillery, 1, 1);
            float deck = frame.Deck + .113f, axle = frame.Axle, w = frame.Belt, l = frame.Length;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => V(side * x, y, z);

                // A folded guard runs along the outboard shoulder of each swept radiator.
                Vector3 root = At(axle - .29f * w, deck + .101f, -.218f * l);
                Vector3 tip = At(axle + 2.77f * w, deck + .202f, -.963f * l);
                Vector3 Rail(float t) => Vector3.Lerp(root, tip, t) + At(w * 1.16f * (1 - .31f * t), .028f, 0);
                for (int i = 0; i < 3; i++)
                {
                    float t = .13f + .348f * i;
                    Vector3 stud = Rail(t);
                    if (i > 0) b.Tube(Rail(t - .348f), stud, .014f, .014f, Steel, 6);
                    b.Tube(stud - Vector3.up * .079f, stud, .026f, .019f, f.Plate, 6, f.Edge);
                }

                // The jack stays retracted, clear of the road and of the wheels.
                float x = tip.x, z = -.994f * l, y = deck - .128f;
                b.Hull(Chamfer, x, z, .089f, .066f, y - .161f, y - .119f, Joint, f.Edge);
                b.Box(x, z - .039f, .047f, .009f, y - .115f, y + .069f, Dark);
                b.Box(x, z - .049f, .019f, .006f, y - .105f, y + .058f, Piston);
                b.Tube(V(x, y + .11f, z), V(x, y + .11f, z - .064f), .055f, .044f, Joint, 8, Steel);
                b.Tube(V(x, y + .11f, z - .059f), V(x, y + .11f, z - .077f), .024f, .019f, f.Edge, 6);

                // Exposed diagonal dampers span the open sill between the two wheel arches.
                float lip = axle + 1.09f * w;
                b.Hull(Chamfer, side * lip, -.022f, .025f, .428f, .196f, .239f, Joint, Steel, .042f);
                for (int end = -1; end <= 1; end += 2)
                {
                    // Tie both ends of the step back into the floor beneath the fender.
                    Vector3 toe = At(lip, .216f, -.022f + end * .375f);
                    b.Tube(At(.242f, .258f, toe.z), toe, .037f, .023f, Joint, 6, Steel);
                    b.Tube(toe - At(.015f, 0, 0), toe + At(.033f, 0, 0), .028f, .022f, Steel, 6, f.Edge);
                    Vector3 shoe = At(lip, .226f, -.022f + end * .09f);
                    Vector3 lug = At(lip, .368f, -.022f + end * .387f);
                    b.Tube(shoe, lug, .016f, .017f, Piston, 6);
                    b.Tube(Vector3.Lerp(shoe, lug, .46f), lug, .028f, .031f, f.Edge, 8, Steel);
                    b.Tube(shoe - At(.119f, 0, 0), shoe + At(.038f, 0, 0), .035f, .029f, f.Plate, 6, Steel);
                    b.Tube(lug - At(.097f, 0, 0), lug + At(.034f, 0, 0), .037f, .034f, Joint, 8, Steel);
                }
            }
        }

        static void KiteElevationDrive(Forge b, Finish f)
        {
            // The reduction hub sits opposite the shield with a keyed axle and six locking studs.
            Vector3 Hub(float x) => V(x, .339f, .033f);
            b.Tube(Hub(.315f), Hub(.328f), .068f, .062f, Steel, 12, Joint);
            b.Tube(Hub(.324f), Hub(.343f), .039f, .034f, f.Plate, 8, Piston);
            b.Box(.344f, .033f, .003f, .022f, .331f, .347f, Joint);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3;
                Vector3 stud = Hub(.314f) + V(0, .077f * Mathf.Sin(a), .077f * Mathf.Cos(a));
                b.Tube(stud, stud + Vector3.right * .012f, .011f, .009f, Joint, 6, Steel);
            }

            // Recessed observation slit with an armored brow on the port shield.
            b.Box(-.257f, .202f, .092f, .024f, .353f, .435f, Joint);
            b.Box(-.257f, .226f, .079f, .006f, .377f, .414f, Glass.Shade(1.35f));
            b.Tube(V(-.309f, .394f, .229f), V(-.309f, .394f, .236f), .015f, .011f, Steel, 8, f.Core);
            b.Box(-.257f, .217f, .097f, .033f, .412f, .429f, f.Plate);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = -.257f + side * .088f;
                b.Tube(V(x, .266f, .204f), V(x, .266f, .249f), .019f, .015f, Steel, 6, f.Edge);
                b.Tube(V(x, .473f, .161f), V(x, .473f, .197f), .013f, .011f, Steel, 6);
            }
        }

        static void KiteRecuperator(Forge b, Finish f, float length)
        {
            // The fixed cylinder and its closed return line elevate with the recoil cradle.
            Vector3 Top(float t) => V(0, .131f, t * length);
            b.Tube(Top(-.026f), Top(.094f), .048f, .043f, f.Plate, 10, Steel);
            b.Tube(Top(.092f), Top(.157f), .021f, .021f, Piston, 8);
            b.Tube(Top(.15f), V(0, .049f, .166f * length), .029f, .033f, Joint, 8);
            b.BeginCloseUp();
            b.Tube(Top(-.023f), Top(-.037f), .051f, .039f, Steel, 10, Joint);
            for (int i = 0; i < 2; i++)
            {
                float t = -.009f + i * .088f;
                b.Box(0, t * length, .042f, .019f, .058f, .129f, Steel);
                b.Tube(Top(t - .006f), Top(t + .006f), .053f, .053f, i == 0 ? Joint : f.Edge, 10);
            }
            Vector3 elbow = V(.084f, .117f, .022f);
            Vector3 bend = V(.126f, .063f, .248f);
            b.Tube(Top(.006f), elbow, .018f, .012f, f.Conduit, 6);
            b.Tube(elbow, bend, .013f, .013f, f.Carbon, 6);
            b.Tube(bend, V(.113f, -.016f, .101f * length), .013f, .022f, f.Conduit, 6, Steel);
        }

        static void KiteJacket(Forge b, Finish f, float length, float r)
        {
            Vector3 At(float t) => Vector3.forward * (t * length);
            b.Tube(At(.602f), At(.632f), r * 1.33f, r * .951f, Joint, 12, Steel);
            b.Tube(At(.841f), At(.869f), r * .84f, r * 1.13f, Steel, 12, f.Edge);
            // Tie pins pass through the five stamped ribs, leaving the side openings clear.
            for (int i = 0; i < 5; i++)
            {
                float t = .28f + .077f * i;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 outboard = Vector3.right * (side * r);
                    b.Tube(At(t) + outboard * 1.62f, At(t) + outboard * 1.91f,
                        r * .41f, r * .318f, Joint, 6, i % 4 == 0 ? Piston : f.Edge);
                }
                b.Box(0, t * length, r * .68f, r * .42f, r * 1.71f, r * 1.85f, Steel);
            }
            // A split clamp secures the raked brake to the exposed tube.
            b.Tube(At(.852f), At(.861f), r * 1.13f, r * 1.13f, f.Edge, 12);
            b.Box(0, .857f * length, r * .47f, r * .382f, r * .79f, r * 1.49f, f.Plate);
            b.Tube(At(.857f) + V(-.68f * r, 1.27f * r, 0), At(.857f) + V(.68f * r, 1.27f * r, 0),
                r * .197f, r * .197f, Piston, 6);
            b.Tube(At(.979f), At(.986f), r * 1.403f, r * 1.403f, f.Edge, 12);
        }
    }
}
