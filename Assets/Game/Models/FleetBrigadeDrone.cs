using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        private void BrigadeDrone(Design design, Spec d, Finish f)
        {
            Forge b = design.Hull;
            design.Profile = V(.96f, .96f, 1.04f);
            design.Width = 1.08f;
            design.Length = 1.07f;
            b.Loft(0, f.Carbon, f.Plate, .52f,
                (-.455f, .012f, .104f, .056f), (-.224f, .008f, .211f, .107f),
                (.056f, 0, .263f, .142f), (.416f, 0, .246f, .141f),
                (.692f, .008f, .164f, .097f), (.86f, .012f, .084f, .066f));

            // The tail fan sits in the fork between the two rear braces.
            LiftFan(design, 0, -.732f, .354f, d.Faction, f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .72f;
                float rim = side * .402f;
                Airfoil(b, V(side * .14f, .024f, .59f), V(rim, .026f, .421f),
                    V(rim, .026f, .167f), V(side * .14f, .024f, -.087f), .079f, .048f, f, true);
                LiftFan(design, x, .294f, .36f, d.Faction, f);
                b.Hull(Chamfer, rim, .294f, .046f, .101f, -.04f, .098f, Joint, f.Edge);
                b.Tube(V(side * .142f, .012f, -.152f), V(side * .235f, .032f, -.548f),
                    .053f, .036f, Joint, 8, f.Stripe);
                BrigadeCooler(b, f, side, V(.167f, .092f, .539f), V(.203f, .119f, -.276f), .078f);

                Vector3 elbow = V(side * .289f, .061f, .79f);
                Vector3 tip = V(side * .21f, .093f, 1.071f);
                b.Tube(V(side * .134f, .021f, .518f), elbow, .058f, .041f, f.Plate, 8);
                b.Tube(elbow, tip, .039f, .012f, f.Edge, 6, f.Core);
                b.Tube(Vector3.Lerp(elbow, tip, .69f), Vector3.Lerp(elbow, tip, .85f),
                    .024f, .019f, Warning, 6);
            }

            // An exposed pulse cell replaces the cockpit above the chin emitter.
            b.Shell(0, Joint, f.Stripe, .71f,
                (.085f, .202f, .17f, .312f), (.166f, .202f, .16f, .291f),
                (.189f, .202f, .142f, .268f), (.203f, .202f, .133f, .254f));
            b.Shell(0, f.Carbon, f.Core, .88f,
                (.2f, .202f, .12f, .238f), (.225f, .202f, .111f, .225f),
                (.252f, .202f, .086f, .178f), (.263f, .202f, .052f, .133f));
            for (int i = -1; i <= 1; i++)
            {
                float z = .202f + i * .118f;
                b.Hull(Chamfer, 0, z, .134f, .018f, .195f, .27f, Steel, f.Plate);
            }
            b.Tube(V(0, .012f, .838f), V(0, .012f, .886f), .084f, .072f, Steel, 10, Glass);
            b.Tube(V(0, .012f, .882f), V(0, .012f, .896f), .042f, .034f, Joint, 10, f.Core);
            b.Hull(Chamfer, 0, .364f, .147f, .221f, -.163f, -.091f, f.Plate, Joint);
            BrigadeRack(design, d, 0, V(0, -.296f, .364f), .079f, f, -.162f);

            b.BeginCloseUp();
            b.Panel(0, -.174f, .081f, .082f, .139f, f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 1.067f;
                b.Hull(Chamfer, x, .294f, .031f, .084f, -.019f, .124f, f.Plate, f.Carbon);
                b.Box(x, .323f, .018f, .019f, .124f, .132f, f.Badge);
                b.Box(x, .266f, .018f, .019f, .124f, .132f, f.Core);
            }
        }
    }
}
