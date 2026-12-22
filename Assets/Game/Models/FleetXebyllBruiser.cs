using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void XebyllBruiser(Design design, Spec d, Finish f)
        {
            GroundFrame frame = GroundFrame.For(d.Role, d.Tier, d.Faction);
            design.Profile = V(.97f, .92f, 1.04f);
            design.Width = frame.Axle + frame.Belt;
            design.Length = frame.Length;
            Treads(design, frame, d, f);

            Forge b = design.Hull;
            b.Loft(0, Dark, Joint, .49f,
                (-1.21f, .38f, .36f, .15f), (-.88f, .35f, .57f, .23f),
                (.76f, .35f, .58f, .24f), (1.23f, .34f, .41f, .14f));
            b.Loft(0, f.Carbon, f.Plate, .66f,
                (-1.35f, .57f, .23f, .09f), (-1.11f, .59f, .53f, .23f),
                (-.62f, .62f, .66f, .31f), (-.12f, .58f, .65f, .25f),
                (.38f, .5f, .58f, .16f), (.94f, .48f, .51f, .14f),
                (1.27f, .39f, .32f, .077f));
            XebyllSideSkirts(b, f, frame, d);

            // A single breathing chamber under the overlapping dorsal ribs.
            b.Hull(Carapace, 0, -.62f, .38f, .55f, .74f, .916f, Joint, BroodMuscle);
            var chamber = new Forge();
            BroodCell(chamber, Vector3.zero, .28f, .432f, .164f, f);
            Articulate(design, chamber, V(0, .974f, -.62f), Motion.Pulse);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 P(float x, float y, float z) => V(s * x, y, z);
                float rail = frame.Axle * s;
                b.Loft(rail, Joint, f.Plate, .73f,
                    (-1.18f, .58f, .11f, .07f), (-.79f, .62f, .215f, .166f),
                    (-.32f, .6f, .207f, .13f), (.1f, .56f, .16f, .082f));
                XebyllHatch(b, V(rail, .786f, -.76f), .119f, .225f, .084f, f);
                XebyllBundle(b, P(.56f, .65f, -.93f), P(.31f, .51f, -1.21f), .027f);
                b.Tube(P(.29f, .46f, -1.04f), P(.28f, .46f, -1.31f), .103f, .082f, BroodBronze, 10, Dark);
                for (int i = 0; i < 3; i++)
                {
                    float z = .21f - .33f * i;
                    b.Rib(P(.61f, .61f, z), P(.44f, 1.14f, z - .21f),
                        P(.32f, .91f, z - .63f), .145f, .09f, f, i == 1 ? f.Stripe : f.Edge, blunt: .32f);
                }
                b.Rib(P(.62f, .516f, .37f), P(.83f, .662f, 1.01f),
                    P(.48f, .26f, 1.49f), .196f, .137f, f, BroodBronze);
                b.Tube(P(.41f, .423f, 1.087f), P(.42f, .42f, 1.229f), .06f, .046f, Joint, 8, Lamp);
            }
            XebyllBruiserJaws(design, f);
        }

        private void XebyllBruiserJaws(Design design, Finish f)
        {
            Vector3 root = V(0, .702f, .733f);
            Vector3 hinge = V(0, .249f, .139f);
            design.Hull.Tube(root - Vector3.up * .178f, root, .423f, .355f, Joint, 16, BroodBronze);
            var jaws = new Forge();
            jaws.Shell(0, f.Plate, f.Carbon, .66f,
                (-.017f, 0, .344f, .31f), (.09f, .042f, .494f, .354f),
                (.159f, -.047f, .414f, .253f));
            jaws.Tube(hinge - Vector3.right * .39f, hinge + Vector3.right * .39f, .075f, .075f, Joint);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 P(float x, float y, float z) => V(s * x, y, z);
                jaws.Loft(s * .335f, f.Carbon, f.Plate, .72f,
                    (-.29f, .12f, .098f, .072f), (-.048f, .2f, .17f, .181f),
                    (.17f, .219f, .154f, .162f), (.39f, .182f, .09f, .097f));
                jaws.Tube(P(.362f, .249f, .139f), P(.525f, .249f, .139f), .138f, .102f, Joint, 12, BroodBronze);
                jaws.Tube(P(.519f, .249f, .139f), P(.54f, .249f, .139f), .068f, .059f, Steel, 10, f.Core);
                XebyllBundle(jaws, P(.293f, .335f, -.1f), P(.57f, .25f, .432f), .022f);

                Vector3 socket = P(.38f, .17f, .162f);
                Vector3 bend = P(1.29f, .22f, .95f);
                Vector3 fang = P(.212f, .071f, 1.432f);
                jaws.Rib(socket, bend, fang, .215f, .152f, f, f.Stripe);
                jaws.Rib(P(.397f, .243f, .222f), P(1.437f, .349f, .981f),
                    P(.223f, .081f, 1.43f), .062f, .061f, f, f.Edge);
                for (int i = 0; i < 3; i++)
                {
                    float t = .34f + i * .145f;
                    Vector3 tooth = Vector3.Lerp(Vector3.Lerp(socket, bend, t), Vector3.Lerp(bend, fang, t), t);
                    jaws.Rib(tooth, tooth + P(-.24f, -.025f, .13f),
                        tooth + P(-.37f, 0, .036f), .094f, .063f, f, f.Badge);
                }
            }
            Articulate(design, jaws, root, Motion.Traverse);

            var eye = new Forge();
            eye.Loft(0, Joint, f.Plate, .81f,
                (-.315f, 0, .114f, .083f), (-.132f, .027f, .191f, .15f),
                (.081f, .013f, .19f, .167f), (.224f, 0, .151f, .146f));
            Vector3 tip = V(0, 0, .482f);
            BroodOptic(eye, V(0, 0, .145f), tip, .128f);
            Articulate(design, eye, root + hinge, Motion.Gun, axis: hinge, tip: tip);
        }
    }
}
