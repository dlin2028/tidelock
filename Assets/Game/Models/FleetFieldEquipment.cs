using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // Hooded periscopes sit in a sloping armored collar. The glass is split
        // into replaceable blocks with a protected washer rail above the frame.
        static void VisionBlocks(Forge b, Finish f, Vector3 foot, float width)
        {
            float x = foot.x, y = foot.y, z = foot.z;
            b.Shell(x, f.Plate, f.Edge, .304f, (y - .069f, z, width * 1.19f, .158f),
                (y + .036f, z, width, .129f), (y + .088f, z - .036f, width * .882f, .085f));
            b.Box(x, z + .088f, width * .891f, .029f, y + .036f, y + .081f, Joint);
            for (int i = -1; i <= 1; i++)
                b.Box(x + width * .562f * i, z + .117f, width * .244f, .005f, y + .045f, y + .072f, Glass);
            b.Box(x, z + .084f, width * .919f, .055f, y + .077f, y + .087f, f.Plate);
            b.Box(x, z - .031f, width * .699f, .043f, y + .086f, y + .096f, Steel);
        }

        static void EquipmentRack(Forge b, Finish f, float x, float z, float y, float w, float l)
        {
            b.Hull(Chamfer, x, z, w, l, y - .056f, y + .071f, Joint, f.Plate);
            b.Box(x, z, .776f * w, .806f * l, y + .069f, y + .079f, Dark);
            for (int i = -4; i <= 4; i++)
                b.Box(x, z + l * .173f * i, .713f * w, .049f * l, y + .078f, y + .094f, f.Plate);
            for (int side = -1; side <= 1; side += 2)
            {
                float edge = x + side * .864f * w;
                b.Tube(V(edge, y + .081f, z - .75f * l), V(edge, y + .081f, z + .75f * l), .007f, .007f, Steel, 5);
                for (int j = -1; j <= 1; j += 2)
                    b.Post(edge, z + .733f * j * l, y + .051f, y + .087f, .012f, Steel);
            }
        }

        static void BrigadeFenders(Forge b, Spec d, Finish f, GroundFrame frame, float deck)
        {
            float w = frame.Belt, l = frame.Length;
            bool battery = d.Role == Role.Artillery;
            // End the ducts forward of Tripwire's folding arrays. The flat
            // pack runner has room to rake its intakes over the rear wheels.
            bool radar = d.Role == Role.AA && d.Tier == 3;
            float end = radar ? .65f : .963f;
            float rise = d.Role switch
            {
                Role.Tank when d.Tier == 1 => .245f,
                Role.Tank => .161f,
                Role.Artillery => .202f,
                _ => .185f
            };
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * frame.Axle;
                b.Loft(x, Joint, f.Plate, .274f,
                    (-.979f * l, deck - .041f, .91f * w, .067f),
                    (-.724f * l, deck - .036f, 1.228f * w, .092f),
                    (-.221f * l, deck - .027f, 1.204f * w, .098f),
                    (.204f * l, deck - .077f, 1.135f * w, .056f),
                    (.479f * l, deck - .072f, 1.135f * w, .069f),
                    (.859f * l, deck - .126f, .892f * w, .048f));
                // A raked saddle carries the radiator above the power train.
                // Leave the centre bay open for magazines, optics and jacks.
                float root = frame.Axle - .29f * w;
                Vector3 front = V(root, deck + .101f, -.218f * l);
                Vector3 rear = V(frame.Axle + .88f * w, deck + rise, -end * l);
                b.Hull(Chamfer, x, -.515f * l, w * .862f, .243f * l,
                    deck - .03f, deck + .119f, Joint, f.Plate, .14f, -s * 7);
                BrigadeRadiator(b, f, s, front, rear, w * 1.23f);
                Vector3 lug = Vector3.Lerp(front, rear, .69f);
                b.Tube(V(x + s * .72f * w, deck, -.791f * l), V(lug.x * s, lug.y - w * .86f, lug.z),
                    .031f, .018f, Steel, 6);
                b.Tube(V(x, deck + .03f, -.766f * l), V(x, deck + .024f, -1.024f * l), .041f, .035f, Steel, 8, Dark);
                b.Box(x, .82f * l, w * .647f, .043f, deck - .105f, deck - .061f, Joint);
                b.Box(x, .863f * l, w * .436f, .007f, deck - .096f, deck - .069f, Lamp);
                if (battery)
                {
                    Vector3 outer = V(x + s * w * .812f, deck - .128f, -.994f * l);
                    b.Tube(V(x, deck, -.721f * l), outer, .059f, .048f, f.Plate, 8);
                    b.Box(outer.x, outer.z, .067f, .038f, outer.y - .148f, outer.y + .181f, Steel);
                }
            }
            RadioWhip(b, V(-frame.Axle + .73f * w, deck + .033f, -.857f * l), Mathf.Min(.52f, .389f / ScaleOf(d)));
        }

        static void AirData(Forge b, Finish f, float halfWidth, float height, float nose, bool fixedWing)
        {
            // Paired pressure probes with short doglegs clear of the nose gear.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 basePoint = V(s * halfWidth * .38f, -.019f, nose * .747f);
                Vector3 elbow = V(s * (halfWidth * .734f + .032f), -.037f, nose * .813f);
                b.Tube(basePoint, elbow, .014f, .008f, f.Plate, 6);
                b.Tube(elbow, elbow + Vector3.forward * (fixedWing ? .169f : .098f), .006f, .003f, Piston, 5);
            }
            // Xebyll's centreline is occupied by culture windows. Recess the
            // aerials into the shoulders ahead of the pressure vessels.
            if (f.Faction == 3)
            {
                for (int s = -1; s <= 1; s += 2)
                    b.Loft(s * .646f * halfWidth, Joint, BroodBronze, .71f,
                        (.19f * nose, .93f * height, .012f, .01f),
                        (.283f * nose, 1.083f * height, .024f, .024f),
                        (.352f * nose, .962f * height, .016f, .016f));
            }
            else
                b.Shell(0, f.Plate, Joint, .367f, (.844f * height, .127f, .011f, .063f),
                    (height + .137f, .049f, .005f, .016f));
            if (fixedWing && f.Faction != 3)
                b.Shell(0, Joint, Steel, .33f, (.741f * height, -.303f, .009f, .054f),
                    (height + .092f, -.373f, .004f, .017f));
            if (!fixedWing)
                b.Tube(V(0, -.63f * height, .639f * nose), V(0, -height - .056f, .698f * nose),
                    .046f, .039f, Steel, 8, Glass);
        }
    }
}
