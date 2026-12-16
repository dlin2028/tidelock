using UnityEngine;
using UnityEngine.Rendering;

namespace Tide
{
    internal enum ProjectileForm
    {
        Needle, Flechette, Lance, Sabot, Slug, Mortar, Howitzer, Broadside, Siege, Wasp, Arrow, Harpoon,
        Fork, Glider, Booster, Interceptor, Strategic, Counter, Pod, Bomb, Bunker, Torpedo, Decoy, Cage, Manta,
        Crescent, Gyre, Count
    }

    public sealed partial class Fleet
    {
        readonly Batch[] flightBodies = new Batch[(int)ProjectileForm.Count];

        internal void DrawFlightBody(Camera camera, ProjectileForm form, Vector3 head, Vector3 direction,
            float radius, float length, float roll, Color tint)
        {
            if (disposed || (uint)form >= (uint)ProjectileForm.Count || radius <= 0 ||
                length < .002f || direction.sqrMagnitude < .0001f) return;
            var batch = flightBodies[(int)form];
            if (batch == null)
            {
                batch = new Batch(FlightModel(form).Finish(form.ToString()), armorMaterial, ShadowCastingMode.Off);
                batches.Add(batch);
                flightBodies[(int)form] = batch;
            }
            direction.Normalize();
            var rotation = Quaternion.LookRotation(direction, Mathf.Abs(direction.y) > .98f ? Vector3.right : Vector3.up);
            if (roll != 0) rotation *= Quaternion.AngleAxis(roll, Vector3.forward);
            batch.Add(camera, Matrix4x4.TRS(head, rotation, V(radius, radius, length)), tint, new Vector4(1, 0, 1, 1));
        }

        internal void FlushFlightBodies(Camera camera)
        {
            foreach (Batch batch in flightBodies) batch?.Flush(camera);
        }

        static Forge FlightModel(ProjectileForm form)
        {
            var model = new Forge();
            var nickel = new Alloy(.665f, .682f, .675f, 0, 0, .73f, .29f);
            var copper = new Alloy(.715f, .434f, .216f, 0, 0, .71f, .34f);
            var blueSteel = new Alloy(.281f, .351f, .394f, 0, 0, .65f, .32f);
            var enamel = new Alloy(.741f, .721f, .667f, 0, 0, .25f, .46f);
            var olive = new Alloy(.366f, .375f, .284f, 0, 0, .26f, .52f);
            var trim = new Alloy(.526f, .532f, .508f, .56f, 0, .32f, .387f);

            void Body(float tail, params (float z, float radius, Alloy coat)[] rings)
            {
                float z = -1;
                foreach (var ring in rings)
                {
                    model.Tube(V(0, 0, z), V(0, 0, ring.z), tail, ring.radius, ring.coat, 14);
                    z = ring.z;
                    tail = ring.radius;
                }
            }

            void Fins(int count, float phase, float root, float span, float back, float front,
                float sweep, Alloy face)
            {
                for (int i = 0; i < count; i++)
                {
                    Vector3 outboard = Quaternion.AngleAxis(phase + i * 360f / count, Vector3.forward) * Vector3.right;
                    Vector3 normal = Vector3.Cross(Vector3.forward, outboard);
                    Vector3 thick = normal * .086f, thin = normal * .036f;
                    Vector3 a = outboard * root + Vector3.forward * back;
                    Vector3 b = outboard * span + Vector3.forward * (back + .018f);
                    Vector3 c = outboard * span + Vector3.forward * (front - sweep);
                    Vector3 d = outboard * root + Vector3.forward * front;
                    model.Quad(a + thick, b + thin, c + thin, d + thick, face, normal);
                    model.Quad(a - thick, b - thin, c - thin, d - thick, face, -normal);
                    model.Quad(a + thick, a - thick, b - thin, b + thin, Joint, Vector3.back);
                    model.Quad(b + thin, b - thin, c - thin, c + thin, trim, outboard);
                    model.Quad(c + thin, c - thin, d - thick, d + thick, nickel, Vector3.forward);
                }
            }

            void Rails(int count, float offset, float width, float back, float front, Alloy coat)
            {
                for (int i = 0; i < count; i++)
                {
                    var axis = Quaternion.AngleAxis(i * 360f / count, Vector3.forward) * Vector3.right;
                    var mount = axis * offset;
                    model.Tube(mount + Vector3.forward * back, mount + Vector3.forward * front,
                        width, width * .73f, coat, 6, Steel);
                }
            }

            void Pods(float offset, float radius, float back, float front, Alloy body)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * offset;
                    Vector3 basePoint = V(x, 0, back);
                    Vector3 nose = V(x, 0, front);
                    Vector3 lower = Vector3.Lerp(basePoint, nose, .177f);
                    Vector3 upper = Vector3.Lerp(basePoint, nose, .682f);
                    model.Tube(basePoint, lower, radius * .661f, radius, Joint, 10);
                    model.Tube(lower, upper, radius, radius, body, 10);
                    model.Tube(upper, nose, radius, radius * .156f, nickel, 10);
                }
            }

            switch (form)
            {
                case ProjectileForm.Gyre:
                    Body(.28f, (-.83f, .61f, nickel), (-.76f, .6f, Lamp), (-.43f, .16f, blueSteel));
                    Vector3 Rim(int n) => Quaternion.AngleAxis(n * 30, Vector3.forward) * Vector3.right * 1.16f
                        + Vector3.back * (n % 2 == 0 ? .11f : .27f);
                    for (int i = 0; i < 12; i++)
                    {
                        model.Tube(Rim(i), Rim(i + 1), .093f, .112f, i % 2 == 0 ? Lamp : nickel, 6);
                        if (i % 3 == 0) model.Tube(Vector3.back * .82f, Rim(i), .17f, .055f, blueSteel, 6);
                    }
                    break;
                case ProjectileForm.Crescent:
                    Body(.37f, (-.84f, .45f, copper), (-.57f, .21f, trim));
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        Vector3 fin = V(1.28f * sign, 0, -.24f);
                        model.Tube(Vector3.back * .79f, fin, .15f, .24f, nickel, 6);
                        model.Tube(fin, V(.93f * sign, 0, .14f), .24f, .026f, trim, 6, Lamp);
                    }
                    break;
                case ProjectileForm.Cage:
                    // The orb fills the opening between three spinning blades.
                    Body(.25f, (-.74f, .37f, blueSteel), (-.60f, .41f, trim), (-.49f, .24f, Joint));
                    for (int i = 0; i < 3; i++)
                    {
                        Vector3 spoke = Quaternion.AngleAxis(i * 120, Vector3.forward) * Vector3.right;
                        Vector3 elbow = spoke * .95f + Vector3.back * .42f;
                        model.Tube(Vector3.back * .76f + spoke * .23f, elbow, .12f, .16f, nickel, 6);
                        model.Tube(elbow, spoke * .84f, .16f, .026f, trim, 6, Lamp);
                    }
                    break;
                case ProjectileForm.Manta:
                    Body(.56f, (-.91f, .88f, Joint), (-.82f, .87f, trim), (-.52f, .78f, blueSteel),
                        (-.31f, .53f, nickel), (-.26f, .56f, trim), (0, .04f, Steel));
                    Pods(.98f, .44f, -.99f, -.19f, blueSteel);
                    Fins(2, 0, .51f, 2.65f, -.94f, -.27f, .47f, trim);
                    Fins(4, 45, .46f, 1.59f, -.99f, -.57f, .23f, nickel);
                    break;
                case ProjectileForm.Needle:
                    Body(.47f, (-.953f, .73f, Joint), (-.866f, .73f, copper), (-.778f, .444f, trim),
                        (-.396f, .407f, nickel), (0, .031f, Steel));
                    break;
                case ProjectileForm.Flechette:
                    Body(.485f, (-.871f, .534f, Steel), (-.822f, .552f, trim), (-.378f, .415f, blueSteel),
                        (-.286f, .551f, copper), (0, .031f, nickel));
                    Fins(3, 30, .326f, 1.241f, -.985f, -.527f, .306f, Steel);
                    break;
                case ProjectileForm.Lance:
                    Body(.568f, (-.922f, .789f, blueSteel), (-.823f, .769f, trim), (-.741f, .504f, Steel),
                        (-.419f, .493f, Joint), (-.352f, .666f, copper), (-.276f, .631f, nickel), (0, .033f, nickel));
                    Rails(4, .523f, .201f, -.801f, -.383f, nickel);
                    break;
                case ProjectileForm.Sabot:
                    Body(.781f, (-.943f, .987f, Steel), (-.847f, .987f, copper), (-.704f, .754f, trim),
                        (-.62f, .364f, Joint), (-.191f, .339f, nickel), (0, .054f, blueSteel));
                    Fins(4, 45, .434f, 1.118f, -.927f, -.687f, .064f, blueSteel);
                    break;
                case ProjectileForm.Slug:
                    Body(.812f, (-.949f, 1, Joint), (-.832f, 1, copper), (-.503f, .966f, Steel),
                        (-.415f, .966f, trim), (-.194f, .875f, nickel), (-.055f, .681f, nickel), (0, .487f, blueSteel));
                    break;
                case ProjectileForm.Mortar:
                    Body(.411f, (-.804f, .413f, Joint), (-.64f, .78f, olive), (-.48f, 1, olive),
                        (-.341f, 1, trim), (-.16f, .824f, olive), (-.07f, .387f, Steel), (0, .291f, copper));
                    Fins(6, 0, .265f, 1.059f, -.992f, -.679f, .145f, Steel);
                    break;
                case ProjectileForm.Howitzer:
                    Body(.624f, (-.879f, .971f, Steel), (-.827f, 1, copper), (-.791f, .942f, Joint),
                        (-.733f, .984f, copper), (-.411f, .939f, olive), (-.353f, .894f, trim),
                        (-.175f, .655f, olive), (-.061f, .269f, Steel), (0, .146f, nickel));
                    break;
                case ProjectileForm.Broadside:
                    Body(.862f, (-.961f, 1, nickel), (-.885f, 1, trim), (-.854f, .913f, Joint),
                        (-.396f, .933f, blueSteel), (-.325f, .934f, copper), (-.193f, .719f, Steel),
                        (-.065f, .324f, nickel), (0, .059f, Steel));
                    Rails(6, .881f, .119f, -.87f, -.347f, Steel);
                    break;
                case ProjectileForm.Siege:
                    Body(.757f, (-.907f, 1, Steel), (-.823f, 1, copper), (-.781f, .802f, Joint),
                        (-.407f, .802f, Joint), (-.342f, .977f, trim), (-.271f, .95f, enamel),
                        (-.111f, .711f, blueSteel), (-.053f, .546f, nickel), (0, .323f, Dark));
                    Rails(4, .778f, .267f, -.856f, -.329f, nickel);
                    break;
                case ProjectileForm.Wasp:
                    Body(.639f, (-.916f, .771f, Joint), (-.84f, .775f, Warning), (-.557f, .795f, blueSteel),
                        (-.47f, .862f, trim), (-.232f, .828f, enamel), (-.124f, .583f, enamel), (0, .102f, Dark));
                    Fins(4, 45, .529f, 1.474f, -.962f, -.683f, .127f, Warning);
                    break;
                case ProjectileForm.Arrow:
                    Body(.517f, (-.962f, .709f, Joint), (-.831f, .694f, nickel), (-.753f, .688f, trim),
                        (-.348f, .686f, enamel), (-.273f, .632f, Steel), (-.152f, .424f, enamel), (0, .028f, nickel));
                    Fins(3, 90, .526f, 1.806f, -.934f, -.352f, .465f, blueSteel);
                    break;
                case ProjectileForm.Harpoon:
                    Body(.699f, (-.908f, .829f, Steel), (-.842f, .825f, trim), (-.478f, .807f, olive),
                        (-.384f, .679f, Joint), (-.267f, .891f, Steel), (-.17f, .797f, olive), (0, .098f, nickel));
                    Fins(4, 0, .557f, 1.335f, -.986f, -.807f, .057f, Steel);
                    Fins(4, 0, .531f, 1.676f, -.396f, -.177f, .143f, nickel);
                    break;
                case ProjectileForm.Fork:
                    Body(.397f, (-.876f, .673f, Steel), (-.501f, .683f, Joint), (-.445f, .87f, trim),
                        (-.259f, .804f, blueSteel), (-.156f, .692f, enamel), (0, .092f, Glass));
                    Pods(.828f, .434f, -.99f, -.27f, enamel);
                    Fins(2, 90, .343f, 1.347f, -.901f, -.538f, .225f, Steel);
                    break;
                case ProjectileForm.Glider:
                    Body(.486f, (-.796f, .7f, Joint), (-.417f, .763f, enamel), (-.339f, .732f, trim),
                        (-.191f, .587f, enamel), (-.07f, .309f, Glass), (0, .085f, Steel));
                    Fins(2, 0, .31f, 1.807f, -.837f, -.218f, .443f, enamel);
                    Fins(2, 90, .335f, 1.069f, -.973f, -.687f, .174f, blueSteel);
                    break;
                case ProjectileForm.Booster:
                    Body(.686f, (-.92f, .866f, Steel), (-.847f, .844f, trim), (-.527f, .859f, enamel),
                        (-.461f, .656f, Joint), (-.29f, .661f, nickel), (-.142f, .507f, blueSteel), (0, .072f, enamel));
                    Pods(1.046f, .561f, -.984f, -.374f, blueSteel);
                    Fins(2, 90, .49f, 1.481f, -.881f, -.636f, .145f, trim);
                    break;
                case ProjectileForm.Interceptor:
                    Body(.477f, (-.928f, .739f, Joint), (-.72f, .701f, enamel), (-.671f, .714f, Warning),
                        (-.36f, .663f, nickel), (-.29f, .661f, trim), (-.103f, .461f, enamel), (0, .126f, Glass));
                    Fins(4, 45, .461f, 1.632f, -.974f, -.606f, .244f, Steel);
                    Fins(4, 0, .421f, 1.112f, -.367f, -.196f, .108f, trim);
                    break;
                case ProjectileForm.Strategic:
                    Body(.628f, (-.976f, .923f, Joint), (-.747f, 1, enamel), (-.703f, 1, trim),
                        (-.66f, .886f, Joint), (-.411f, .872f, enamel), (-.379f, .883f, Warning),
                        (-.331f, .766f, blueSteel), (-.184f, .732f, enamel), (-.087f, .454f, Steel), (0, .084f, nickel));
                    Rails(4, .913f, .149f, -.881f, -.392f, Steel);
                    Fins(4, 45, .688f, 1.791f, -.987f, -.691f, .161f, blueSteel);
                    break;
                case ProjectileForm.Counter:
                    Body(.482f, (-.918f, .594f, Joint), (-.627f, .58f, Steel), (-.486f, .942f, enamel),
                        (-.407f, .941f, trim), (-.177f, .802f, nickel), (-.061f, .582f, Glass), (0, .245f, Glass));
                    Fins(6, 0, .356f, 1.356f, -.947f, -.577f, .231f, blueSteel);
                    break;
                case ProjectileForm.Pod:
                    Body(.584f, (-.937f, .831f, Joint), (-.681f, .853f, olive), (-.569f, .999f, trim),
                        (-.273f, .976f, enamel), (-.117f, .808f, Steel), (0, .471f, Joint));
                    Rails(3, .788f, .142f, -.868f, -.521f, nickel);
                    break;
                case ProjectileForm.Bomb:
                    Body(.367f, (-.824f, .491f, Steel), (-.606f, .899f, olive), (-.397f, 1, olive),
                        (-.274f, .957f, trim), (-.109f, .728f, olive), (-.03f, .372f, nickel), (0, .189f, Steel));
                    Fins(4, 45, .316f, 1.369f, -.991f, -.62f, .174f, blueSteel);
                    break;
                case ProjectileForm.Bunker:
                    Body(.631f, (-.864f, .856f, Joint), (-.774f, .974f, nickel), (-.714f, .974f, trim),
                        (-.349f, .963f, blueSteel), (-.242f, .781f, nickel), (-.117f, .513f, Steel),
                        (-.038f, .264f, copper), (0, .132f, Joint));
                    Rails(4, .906f, .148f, -.847f, -.355f, Steel);
                    Fins(4, 45, .496f, 1.233f, -.973f, -.768f, .089f, olive);
                    break;
                case ProjectileForm.Torpedo:
                    Body(.423f, (-.923f, .52f, copper), (-.786f, .918f, Steel), (-.677f, 1, blueSteel),
                        (-.29f, 1, blueSteel), (-.228f, 1, trim), (-.126f, .947f, Steel),
                        (-.054f, .757f, Glass), (0, .318f, Glass));
                    Fins(4, 0, .366f, 1.398f, -.981f, -.721f, .118f, Steel);
                    break;
                case ProjectileForm.Decoy:
                    Body(.431f, (-.907f, .702f, nickel), (-.801f, .698f, trim), (-.743f, .501f, Joint),
                        (-.417f, .487f, Joint), (-.338f, .871f, copper), (-.182f, .882f, enamel),
                        (-.073f, .731f, nickel), (0, .346f, Steel));
                    Rails(6, .533f, .154f, -.788f, -.369f, nickel);
                    break;
            }
            return model;
        }
    }
}
