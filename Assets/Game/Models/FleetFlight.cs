using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tide
{
    internal enum FlightShape : byte
    {
        Pin, Sleeve, Shank, Core, Case, Collar, Barrel, Drum,
        Pod, Slim, Rack, Guard, LongMotor, Skimmer, Glider, Booster, Counter,
        Strategic, SubLaunch, Experimental, Drop, Strike, Spindle, Dive, Duct, Tube, Decoy,
        Capacitor, Copper, Driver, Siege, Ram, Salvo, Screen, Furnace, Caldera, Brood,
        Seed, Dart, Cyst, Spine, Breach, Snare, Prism, Quill, Swimmer
    }

    internal enum FlightCap : byte
    {
        Flat, Point, Spike, Bevel, Dome, Visor, Button,
        Ogive, Chisel, Piston, Crown, Lens, Ampoule
    }

    // A key describes the actual surface, independent of launcher identity,
    // player color and world dimensions. Modded mounts can share a batch.
    internal readonly struct ProjectileForm : IEquatable<ProjectileForm>
    {
        public readonly FlightShape Shape;
        public readonly FlightCap Cap;
        public readonly byte Faction;
        public readonly float RadiusPerLength;

        public ProjectileForm(FlightShape shape, FlightCap cap, int faction, float radiusPerLength)
        {
            Shape = shape;
            Cap = cap;
            Faction = (byte)faction;
            RadiusPerLength = radiusPerLength;
        }

        public bool Equals(ProjectileForm other) => Shape == other.Shape && Cap == other.Cap &&
            Faction == other.Faction && RadiusPerLength == other.RadiusPerLength;
        public override bool Equals(object obj) => obj is ProjectileForm other && Equals(other);
        public override int GetHashCode() => ((int)Shape | (int)Cap << 8 | Faction << 16)
            ^ RadiusPerLength.GetHashCode();
    }

    public sealed partial class Fleet
    {
        readonly Dictionary<ProjectileForm, Batch> flightBodies = new();
        readonly HashSet<Batch> activeFlightBodies = new();

        // The model builders have already applied the chassis profile. Sample
        // each opening now, before Finish releases the mesh's CPU-side data.
        static void MeasureFixedOutlets(Design design)
        {
            foreach (var socket in design.Fixed)
                MeasureOutlet(design, design.Hull, socket.Slot, default, socket.Tips, socket.Direction);
        }

        static void MeasureOutlet(Design design, Forge geometry, int slot, Vector3 tip, Vector3[] tips, Vector3 axis)
        {
            if (slot < 0) return;
            if (design.OutletRadii == null || slot >= design.OutletRadii.Length)
                Array.Resize(ref design.OutletRadii, Mathf.Max(4, slot + 1));
            // Independently animated parts can share an unfinished tip array.
            // Keep the smallest opening actually found on any part of this bank.
            float radius = design.OutletRadii[slot];
            for (int i = 0; i < (tips?.Length ?? 1); i++)
            {
                Vector3 center = tips == null ? tip : tips[i];
                if (center == Vector3.zero) continue;
                float opening = geometry.OpeningRadius(center, axis);
                if (opening <= 0) continue;
                if (tips != null)
                    for (int j = 0; j < i; j++)
                    {
                        if (tips[j] == Vector3.zero) continue;
                        float gap = Vector3.Cross(center - tips[j], axis).magnitude;
                        if (gap > .001f) opening = Mathf.Min(opening, gap * .5f);
                    }
                if (radius <= 0 || opening < radius) radius = opening;
            }
            design.OutletRadii[slot] = radius;
        }

        internal float OutletRadius(Spec spec, int slot)
        {
            if (disposed || spec == null || spec.Debris || slot < 0 || spec.Guns == null) return 0;
            if (slot >= spec.Guns.Length)
            {
                if (spec.Role != Role.Commander) return 0;
                float radius = (slot - spec.Guns.Length) switch
                {
                    0 or 1 => ShoulderPortRadius,
                    2 when spec.Faction == 3 => ChestPortRadius,
                    _ => 0
                };
                // Fit inside the narrowest edge of the profiled torso socket.
                return radius * Mathf.Cos(Mathf.PI / CommanderPortSides) * StriderWidth(false) * ScaleOf(spec);
            }
            var radii = GetDesign(spec, 0).OutletRadii;
            return radii != null && slot < radii.Length ? radii[slot] * ScaleOf(spec) : 0;
        }

        internal bool CheckProjectileFit(Spec[] roster)
        {
            // Check the outermost vertex, including any fins outside the main
            // body. Run in the art review, independent of camera visibility.
            var forms = new Dictionary<ProjectileForm, float>();
            int count = 0, rays = 0, errors = 0;
            foreach (var spec in roster)
            for (int slot = 0; slot < spec.Guns.Length; slot++)
            {
                var gun = spec.Guns[slot];
                float opening = OutletRadius(spec, slot);
                float outer;
                if (gun.Kind is ShotKind.Beam or ShotKind.Tractor or ShotKind.Disruptor)
                {
                    outer = RayLook.For(spec, gun, opening).Width;
                    rays++;
                }
                else
                {
                    var look = ProjectileLook.For(spec, gun, slot, opening);
                    if (!forms.TryGetValue(look.Form, out var radius))
                        forms.Add(look.Form, radius = FlightModel(look.Form).FlightRadius());
                    outer = look.Length * radius;
                    count++;
                }
                if (outer > 0 && outer <= opening) continue;
                Debug.LogError($"TIDE {spec.Id} slot {slot} {gun.Kind} visual radius {outer:F4}, opening {opening:F4}");
                errors++;
            }
            Debug.Log($"TIDE checked {count} projectiles ({forms.Count} meshes) and {rays} beam cores against their model openings, {errors} errors");
            return errors == 0;
        }

        internal void DrawFlightBody(Camera camera, ProjectileForm form, Vector3 head, Vector3 direction,
            float length, float visibleLength, Color tint)
        {
            if (disposed || form.RadiusPerLength <= 0 || visibleLength < .002f || direction.sqrMagnitude < .0001f) return;
            if (!flightBodies.TryGetValue(form, out var batch))
            {
                var mesh = FlightModel(form).Finish($"{form.Faction} {form.Shape} {form.Cap}");
                batch = new Batch(mesh, armorMaterial, ShadowCastingMode.Off);
                flightBodies.Add(form, batch);
            }
            activeFlightBodies.Add(batch);
            direction.Normalize();
            var rotation = Quaternion.LookRotation(direction, Mathf.Abs(direction.y) > .98f ? Vector3.right : Vector3.up);
            // Reveal the full-sized mesh at the release plane. Uniformly
            // scaling it by the distance travelled made it inflate in flight.
            Vector4 state = new Vector4(1, 0, 1, 1);
            Vector4 plane = default;
            if (visibleLength < length)
            {
                plane = new Vector4(-direction.x, -direction.y, -direction.z, 1);
                state = new Vector4(1, visibleLength - Vector3.Dot(direction, head), -2, 1);
            }
            batch.Add(camera, Matrix4x4.TRS(head, rotation, Vector3.one * length), tint, state, pulse: plane);
        }

        internal void FlushFlightBodies(Camera camera)
        {
            foreach (var batch in activeFlightBodies) batch.Flush(camera);
            activeFlightBodies.Clear();
        }

        void DisposeFlightBodies()
        {
            foreach (var batch in flightBodies.Values) batch.Dispose();
            activeFlightBodies.Clear();
            flightBodies.Clear();
        }

        // Each section has a different plan view. The broad flats of Brigade
        // housings and the fluted Xebyll skin survive the loss of surface color.
        static readonly Vector2[] BrigadeSection = Outline(1,0, .62f,.68f, -.62f,.68f, -1,0, -.62f,-.68f, .62f,-.68f);
        static readonly Vector2[] IskurSection = Outline(1,0, .88f,.38f, .45f,.71f, 0,.8f, -.45f,.71f, -.88f,.38f,
            -1,0, -.88f,-.38f, -.45f,-.71f, 0,-.8f, .45f,-.71f, .88f,-.38f);
        static readonly Vector2[] XebyllSection = Outline(1,0, .72f,.41f, .48f,.83f, 0,.77f, -.48f,.83f, -.72f,.41f,
            -1,0, -.72f,-.41f, -.48f,-.83f, 0,-.77f, .48f,-.83f, .72f,-.41f);
        // The driver and Caldera have tall, narrow sockets.
        static readonly Vector2[] DriverSection = Outline(.72f,0, .39f,1.17f, 0,1.38f, -.39f,1.17f,
            -.72f,0, -.39f,-1.17f, 0,-1.38f, .39f,-1.17f);
        static readonly Vector2[] CalderaSection = Outline(1,0, .79f,.54f, .6f,1.17f, 0,1.42f, -.6f,1.17f,
            -.79f,.54f, -1,0, -.79f,-.54f, -.6f,-1.17f, 0,-1.42f, .6f,-1.17f, .79f,-.54f);

        private sealed partial class Forge
        {
            // Tube, Hull and the faceted collars all end in triangle fans.
            // Measure the distance from the centre to their closest rim edge.
            // On flat bay doors a pair of triangles spans a centred rectangle.
            public float OpeningRadius(Vector3 center, Vector3 axis)
            {
                float depth = .25f, radius = 0, bay = 0;
                for (int i = 0; i < indices.Count; i += 3)
                {
                    int first = indices[i];
                    if (Vector3.Dot(normals[first], axis) < .99f) continue;
                    Vector3 a = vertices[first] - center;
                    float z = Vector3.Dot(a, axis);
                    float distance = Mathf.Abs(z);
                    if (z > .015f || distance > depth + .0001f) continue;
                    Vector3 offset = center + axis * z;
                    Vector3 c = vertices[indices[i + 2]] - offset;
                    a -= axis * z;
                    if (a.sqrMagnitude > .0000001f)
                    {
                        if (distance < .015f && (a + c).sqrMagnitude < .0000001f)
                        {
                            Vector3 corner = vertices[indices[i + 1]] - offset;
                            bay = Mathf.Max(bay, .5f * Mathf.Min((corner - a).magnitude, (corner - c).magnitude));
                        }
                        continue;
                    }
                    Vector3 b = vertices[indices[i + 1]] - offset;
                    float edge = (c - b).magnitude;
                    if (edge < .0001f) continue;
                    float r = Vector3.Cross(b, c).magnitude / edge;
                    if (r < .001f) continue;
                    if (distance < depth - .0001f || radius <= 0 || r < radius) radius = r;
                    depth = distance;
                }
                return radius > 0 ? radius : bay;
            }

            public float FlightRadius()
            {
                float outer = 0;
                foreach (var p in vertices) outer = Mathf.Max(outer, p.x * p.x + p.y * p.y);
                return Mathf.Sqrt(outer);
            }

            // Armor instances assume uniform scaling. Bake the proportions and
            // inverse-transpose normals once, including any swept surfaces.
            public void FlightProportions(float radius)
            {
                // Include projecting fins, crowns and flutes in the fitted
                // diameter, even if the round rotates as it leaves the port.
                radius /= FlightRadius();
                for (int i = 0; i < vertices.Count; i++)
                {
                    var p = vertices[i];
                    var n = normals[i];
                    vertices[i] = V(p.x * radius, p.y * radius, p.z);
                    normals[i] = V(n.x, n.y, n.z * radius).normalized;
                    // The sign tags a casing for Armor.shader. Keep the paint
                    // and AO channels available for the normal mesh bake.
                    var surface = marks[i];
                    surface.w = -Mathf.Min(surface.w, .197f);
                    marks[i] = surface;
                }
            }

            // Only the ends are capped. Adjacent sections meet at the same ring
            // but keep separate normals and materials at machined edges.
            public void FlightSection(Vector2[] section, float back, float front, float r0, float r1, Alloy coat)
            {
                int start = vertices.Count;
                for (int i = 0; i < section.Length; i++)
                {
                    var p = section[i];
                    var edge = section[(i + 1) % section.Length] - section[(i + section.Length - 1) % section.Length];
                    var n = V(edge.y, -edge.x, (r0 - r1) * (p.x * edge.y - p.y * edge.x) / (front - back)).normalized;
                    SmoothVertex(V(p.x * r0, p.y * r0, back), n, coat);
                    SmoothVertex(V(p.x * r1, p.y * r1, front), n, coat);
                    int a = start + i * 2, b = start + ((i + 1) % section.Length) * 2;
                    Triangle(a, b, b + 1);
                    Triangle(a, b + 1, a + 1);
                }
            }

            public void FlightEnd(Vector2[] section, float z, float r, Alloy coat, bool rear)
            {
                int start = vertices.Count;
                Vector3 n = rear ? Vector3.back : Vector3.forward;
                SmoothVertex(V(0, 0, z), n, coat);
                for (int i = 0; i < section.Length; i++)
                {
                    var p = section[i];
                    SmoothVertex(V(p.x * r, p.y * r, z), n, coat);
                    int a = start + 1 + i, b = start + 1 + (i + 1) % section.Length;
                    Triangle(start, rear ? b : a, rear ? a : b);
                }
            }

            // A recessed root at each end keeps the shoulder attached to the
            // central body. The exposed ridge can be a casing rail or a scute.
            public void FlightPlates(int count, float back, float lift, float shoulder, float front,
                float r, float width, Alloy outer, Alloy bevel, float height = 1)
            {
                for (int i = 0; i < count; i++)
                {
                    float angle = i * 2 * Mathf.PI / count;
                    Vector3 axis = V(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                    Vector3 side = V(-axis.y, axis.x, 0) * width;
                    axis.y *= height;
                    side.y *= height;
                    Vector3 a = axis * .24f + Vector3.forward * back;
                    Vector3 b = axis * (r * .93f) + Vector3.forward * lift;
                    Vector3 c = axis * r + Vector3.forward * shoulder;
                    Vector3 d = axis * .24f + Vector3.forward * front;
                    Vector3 end = side * .42f;
                    Quad(a - end, b - side, b + side, a + end, bevel, Vector3.back);
                    Quad(b - side, c - side, c + side, b + side, outer, axis);
                    Quad(c - side, d - end, d + end, c + side, bevel, Vector3.forward);
                    Quad(a + end, b + side, c + side, d + end, outer, side);
                    Quad(a - end, b - side, c - side, d - end, outer, -side);
                }
            }
        }

        static Forge FlightModel(ProjectileForm form)
        {
            var model = new Forge();
            var finish = new Finish(form.Faction, true);
            var section = form.Faction switch
            {
                1 => BrigadeSection, 2 => IskurSection, 3 => XebyllSection, _ => Circle8
            };
            if (form.Shape == FlightShape.Driver) section = DriverSection;
            if (form.Shape == FlightShape.Caldera) section = CalderaSection;
            if (form.Shape == FlightShape.Capacitor && form.Faction == 0) section = Chamfer;
            var plate = finish.Plate;
            var edge = finish.Edge;
            var mark = new Alloy(.693f, .653f, .531f, .63f, metal: .39f, roughness: .38f);
            if (form.Faction == 0)
            {
                // Smooth gunmetal and a narrow olive band replace the full
                // size field camouflage pattern on small machined surfaces.
                plate = new Alloy(.455f, .459f, .427f, metal: .74f, roughness: .24f);
                mark = new Alloy(.304f, .395f, .222f, metal: .24f, roughness: .31f);
            }
            var copper = new Alloy(.923f, .463f, .2f, .08f, .08f, .82f, .27f);
            var ceramic = new Alloy(.94f, .89f, .74f, metal: .15f, roughness: .36f);
            var energy = new Alloy(.88f, .9f, .93f, .91f, .93f, .11f, .22f);
            var culture = new Alloy(.57f, .72f, .29f, .54f, .46f, .1f, .18f, Coating.Grown);
            bool jet = form.Shape is FlightShape.Pod or FlightShape.Slim or FlightShape.Rack or FlightShape.Guard
                or FlightShape.LongMotor or FlightShape.Skimmer or FlightShape.Glider or FlightShape.Booster
                or FlightShape.Counter or FlightShape.Strategic or FlightShape.SubLaunch or FlightShape.Experimental
                or FlightShape.Salvo or FlightShape.Dart or FlightShape.Quill
                || form.Shape == FlightShape.Brood && form.Cap == FlightCap.Crown;
            bool marine = form.Shape is FlightShape.Duct or FlightShape.Spindle or FlightShape.Tube
                or FlightShape.Dive or FlightShape.Decoy or FlightShape.Screen or FlightShape.Swimmer;

            // The origin is always the contact point. The silhouette behind it
            // runs from the tail face to a shoulder, then the load marking and cap.
            float z = -1, radius = 0;
            Alloy face = edge;
            void Tail(float r, Alloy coat)
            {
                radius = r;
                if (!jet && !marine)
                {
                    model.FlightEnd(section, z, radius, coat, true);
                    return;
                }
                // Hollow-looking rear face, matching the coloured centre and
                // dark rim visible on the parent pod. Swimmers have no flame.
                var core = marine ? (form.Faction == 3 ? BroodTeal : Steel)
                    : form.Faction == 0 ? Hot : form.Faction == 3 ? BroodVein : finish.Core;
                model.FlightEnd(section, z, radius * .51f, core, true);
                model.FlightSection(section, z, z + .013f, radius * .51f, radius * .84f, Joint);
                model.FlightSection(section, z + .013f, z + .028f, radius * .84f, radius, coat);
                z += .028f;
            }
            void To(float end, float r, Alloy coat)
            {
                model.FlightSection(section, z, end, radius, r, coat);
                z = end;
                radius = r;
                face = coat;
            }
            void Body(float tail, float lip, float joint, float waist, float depth, Alloy rear)
            {
                Tail(tail, finish.Carbon);
                To(-.94f, lip, rear);
                To(depth, joint, edge);
                // Echo the originating housing in the body, even for common
                // shapes such as the short-range interceptor and water decoy.
                switch (form.Faction)
                {
                    case 1:
                        // Brigade's short stepped pods and opposing hinged cheeks.
                        To(-.68f, waist * .82f, plate); To(-.65f, waist, edge);
                        To(-.58f, waist, copper); To(-.54f, waist * .74f, Joint);
                        To(-.42f, waist * .82f, plate);
                        model.FlightPlates(2, -.94f, -.84f, -.63f, -.31f, 1.12f, .25f, plate, edge);
                        break;
                    case 2:
                        // Two ceramic leaves over a narrow glowing violet channel.
                        To(-.71f, waist * .72f, plate); To(-.64f, waist * .6f, Joint);
                        To(-.57f, waist * .58f, finish.Core); To(-.42f, waist * .81f, plate);
                        model.FlightPlates(2, -.92f, -.67f, -.47f, -.23f, 1.18f, .18f, plate, Steel);
                        break;
                    case 3:
                        // Sockets grown into the carapace have overlapping bronze
                        // lips and a soft green seam beneath the top layer.
                        To(-.68f, waist, BroodBronze); To(-.63f, waist * .73f, BroodMuscle);
                        To(-.56f, waist * .81f, BroodTeal); To(-.42f, waist, plate);
                        model.FlightPlates(3, -.94f, -.81f, -.65f, -.49f, 1.12f, .29f, plate, BroodBronze);
                        break;
                    default:
                        // GEU's rolled sleeves and thin identification band.
                        To(-.66f, waist, plate); To(-.64f, waist * .96f, Steel);
                        To(-.61f, waist * .96f, mark); To(-.42f, waist, plate);
                        if (jet || marine)
                            model.FlightPlates(4, -.98f, -.94f, -.86f, -.67f, 1.21f, .086f, edge, Steel);
                        break;
                }
            }

            switch (form.Shape)
            {
                // The plough's coupled emitters throw matching short, broad
                // slugs. The smaller independent station keeps a fine pin.
                case FlightShape.Breach:
                    Tail(.84f, Steel);
                    To(-.93f, .98f, copper); To(-.81f, .98f, plate); To(-.78f, .73f, Joint);
                    To(-.58f, .73f, Steel); To(-.53f, 1, copper); To(-.46f, 1, mark);
                    To(-.39f, .85f, Joint);
                    model.FlightPlates(4, -.89f, -.76f, -.58f, -.42f, .96f, .16f, edge, Steel);
                    break;
                // Amber cage on the Brigade snare and dust-drop pods.
                case FlightShape.Snare:
                    Tail(.36f, Joint);
                    To(-.82f, .57f, plate); To(-.76f, .76f, edge); To(-.69f, .75f, copper);
                    To(-.63f, .61f, Joint); To(-.46f, .72f, finish.Core); To(-.4f, .9f, plate);
                    model.FlightPlates(6, -.91f, -.68f, -.46f, -.22f, 1, .14f, edge, plate, .73f);
                    break;
                // ISKUR supplies its smaller faceted batteries with a floating
                // violet core between two halves of a long ceramic shoe.
                case FlightShape.Prism:
                    Tail(.49f, finish.Core);
                    To(-.86f, .76f, Steel); To(-.77f, .74f, plate); To(-.68f, .43f, edge);
                    To(-.46f, .39f, finish.Core); To(-.41f, .71f, plate);
                    model.FlightPlates(2, -.97f, -.84f, -.47f, -.18f, 1, .23f, plate, edge);
                    break;
                // A hooked chitin barb and a broad, ribbed sea creature share
                // the characteristic teal channel of the Xebyll vents.
                case FlightShape.Quill:
                    Tail(.29f, BroodTeal);
                    To(-.81f, .42f, BroodBronze); To(-.63f, .68f, plate); To(-.55f, .73f, BroodVein);
                    To(-.46f, .71f, BroodTeal); To(-.38f, .68f, BroodBronze);
                    model.FlightPlates(3, -.96f, -.87f, -.52f, -.28f, 1, .17f, plate, edge);
                    break;
                case FlightShape.Swimmer:
                    Tail(.32f, BroodTeal);
                    To(-.76f, .46f, BroodMuscle); To(-.57f, .69f, BroodTeal);
                    To(-.42f, .83f, BroodBronze);
                    model.FlightPlates(2, -1, -.95f, -.87f, -.68f, .99f, .11f, edge, BroodTeal);
                    for (int i = 0; i < 3; i++)
                    {
                        float v = -.76f + .123f * i;
                        model.FlightPlates(4, v, v + .057f, v + .144f, v + .29f,
                            .85f + .11f * i, .264f, plate, BroodVein, .82f);
                    }
                    break;
                // Paired copper jackets on a broad drum, versus the Driver's
                // long, exposed lattice between two white ceramic shoes.
                case FlightShape.Copper:
                    Tail(.77f, Hot);
                    To(-.91f, 1, Steel); To(-.82f, 1, copper); To(-.8f, .91f, Joint);
                    To(-.65f, .91f, finish.Carbon); To(-.62f, 1, Steel);
                    To(-.53f, 1, copper); To(-.5f, .93f, Hot); To(-.42f, .93f, Joint);
                    model.FlightPlates(6, -.83f, -.79f, -.68f, -.6f, 1, .19f, Steel, Joint);
                    break;
                case FlightShape.Driver:
                    Tail(.35f, energy);
                    To(-.93f, .64f, edge); To(-.86f, .94f, plate); To(-.81f, .94f, mark);
                    To(-.74f, .47f, edge); To(-.39f, .39f, energy); To(-.33f, .62f, edge);
                    model.FlightPlates(2, -.97f, -.84f, -.59f, -.22f, 1, .357f, plate, edge);
                    break;
                case FlightShape.Siege:
                    Tail(.67f, Joint);
                    To(-.88f, .92f, Steel); To(-.79f, .92f, Warning);
                    To(-.73f, .77f, Joint); To(-.48f, .77f, finish.Carbon);
                    To(-.41f, 1, Steel); To(-.36f, 1, mark);
                    model.FlightPlates(6, -.87f, -.74f, -.49f, -.39f, 1, .31f, plate, edge);
                    break;
                case FlightShape.Capacitor:
                    Tail(.72f, energy);
                    To(-.84f, .94f, Joint); To(-.8f, .88f, edge); To(-.69f, .56f, plate);
                    To(-.49f, .55f, finish.Core); To(-.43f, .89f, finish.Conduit);
                    model.FlightPlates(4, -.88f, -.75f, -.63f, -.35f, 1, .245f, edge, plate);
                    break;
                case FlightShape.Ram:
                    Tail(.65f, energy);
                    To(-.93f, 1, Steel); To(-.88f, 1, Joint);
                    To(-.81f, .6f, edge); To(-.52f, .61f, finish.Conduit); To(-.4f, .94f, energy);
                    model.FlightPlates(4, -.91f, -.74f, -.46f, -.31f, .96f, .19f, plate, Steel);
                    break;

                // A low, wide salvo body fits the stacked cells. Its swept
                // shoulders expose the hot central motor between the cheek plates.
                case FlightShape.Salvo:
                    Tail(.54f, Hot);
                    To(-.92f, .63f, Joint); To(-.84f, .53f, copper); To(-.58f, .61f, plate);
                    To(-.46f, .7f, edge); To(-.4f, .72f, mark);
                    model.FlightPlates(2, -.99f, -.89f, -.69f, -.24f, 1, .355f, plate, edge);
                    break;
                case FlightShape.Screen:
                    Tail(.88f, Joint);
                    To(-.88f, 1, edge); To(-.82f, .58f, Joint); To(-.57f, .56f, Steel);
                    To(-.45f, .95f, plate); To(-.39f, .98f, mark);
                    model.FlightPlates(2, -.77f, -.54f, -.41f, -.23f, 1.16f, .21f, edge, Steel);
                    break;
                case FlightShape.Dart:
                    Tail(.5f, Lamp);
                    To(-.91f, .88f, Joint); To(-.78f, .92f, plate); To(-.72f, .71f, mark);
                    To(-.43f, .48f, edge);
                    break;

                // The Caldera's tall twin ports carry overlapping layers of
                // grown armor. Furnace launches shorter, open-sided hot spines.
                case FlightShape.Caldera:
                    Tail(.4f, Hot);
                    To(-.89f, .73f, BroodBronze); To(-.71f, .78f, energy);
                    To(-.62f, .63f, finish.Carbon); To(-.49f, .71f, Hot);
                    To(-.38f, .83f, BroodTeal);
                    model.FlightPlates(4, -.96f, -.83f, -.78f, -.55f, .94f, .32f, BroodBronze, plate, 1.42f);
                    model.FlightPlates(4, -.69f, -.56f, -.46f, -.21f, 1, .39f, plate, ceramic, 1.42f);
                    break;
                case FlightShape.Furnace:
                    Tail(.41f, energy);
                    To(-.84f, .52f, finish.Carbon); To(-.69f, .67f, BroodBronze);
                    To(-.43f, .77f, energy); To(-.38f, .72f, finish.Carbon);
                    model.FlightPlates(3, -.99f, -.84f, -.72f, -.22f, 1, .33f, plate, BroodBronze);
                    break;
                case FlightShape.Brood:
                    Tail(.43f, BroodTeal);
                    To(-.87f, .53f, BroodBronze); To(-.7f, .47f, finish.Carbon);
                    To(-.52f, .73f, BroodTeal); To(-.39f, .76f, energy);
                    model.FlightPlates(3, -.94f, -.66f, -.43f, -.19f, 1, .38f, plate, ceramic);
                    break;
                case FlightShape.Seed:
                    Tail(.36f, BroodTeal);
                    To(-.77f, .49f, plate); To(-.59f, .83f, BroodTeal); To(-.43f, .88f, culture);
                    model.FlightPlates(4, -.91f, -.58f, -.38f, -.13f, 1, .29f, BroodBronze, plate);
                    break;
                case FlightShape.Cyst:
                    Tail(.64f, BroodBronze);
                    To(-.94f, .84f, BroodTeal); To(-.79f, .92f, plate);
                    To(-.66f, .87f, BroodBronze); To(-.59f, .67f, finish.Carbon);
                    To(-.41f, .69f, BroodTeal);
                    break;
                case FlightShape.Spine:
                    Tail(.27f, BroodTeal);
                    To(-.89f, .59f, finish.Carbon); To(-.79f, .92f, plate);
                    To(-.74f, .94f, BroodTeal); To(-.51f, .77f, BroodBronze); To(-.42f, .74f, plate);
                    model.FlightPlates(3, -.98f, -.83f, -.76f, -.59f, 1.1f, .17f, edge, BroodVein);
                    break;
                case FlightShape.Pin: Body(.56f, .74f, .73f, .85f, -.87f, Steel); break;
                case FlightShape.Sleeve: Body(.75f, .97f, 1, .95f, -.78f, edge); break;
                case FlightShape.Shank: Body(.91f, .93f, .68f, .76f, -.9f, Steel); break;
                case FlightShape.Core: Body(.73f, 1, .98f, .72f, -.85f, Joint); break;
                case FlightShape.Case: Body(.8f, .93f, .9f, .91f, -.89f, Steel); break;
                case FlightShape.Collar: Body(.63f, .7f, 1, .98f, -.79f, Joint); break;
                case FlightShape.Barrel: Body(.69f, .75f, .95f, .96f, -.72f, Steel); break;
                case FlightShape.Drum: Body(.92f, 1, .99f, 1, -.76f, Joint); break;

                case FlightShape.Pod: Body(.66f, .55f, .89f, .96f, -.9f, Joint); break;
                case FlightShape.Slim: Body(.61f, .68f, .81f, .83f, -.84f, Steel); break;
                case FlightShape.Rack: Body(.69f, .69f, .96f, .97f, -.88f, finish.Carbon); break;
                case FlightShape.Guard: Body(.87f, .76f, .83f, .74f, -.91f, Joint); break;
                case FlightShape.LongMotor: Body(.65f, .84f, .87f, .89f, -.73f, Joint); break;
                case FlightShape.Skimmer: Body(.54f, .63f, .97f, .94f, -.76f, Steel); break;
                case FlightShape.Glider: Body(.64f, .85f, .92f, 1, -.88f, Joint); break;
                case FlightShape.Booster: Body(.83f, .74f, 1, 1, -.89f, Steel); break;
                case FlightShape.Counter: Body(.82f, .97f, .96f, .69f, -.8f, finish.Carbon); break;
                // A silo has room for a stepped carrier and its outer fairings.
                // Underwater magazines use a flush, sealed cylinder instead.
                case FlightShape.Strategic:
                    Tail(.52f, Hot);
                    To(-.93f, .6f, Joint); To(-.88f, .89f, Steel); To(-.79f, .89f, plate);
                    To(-.75f, .83f, edge); To(-.57f, .83f, plate); To(-.53f, .83f, mark);
                    To(-.51f, .68f, Joint); To(-.47f, .68f, Warning); To(-.39f, .93f, edge);
                    model.FlightPlates(4, -.98f, -.87f, -.66f, -.52f, 1, .26f, plate, edge);
                    break;
                case FlightShape.SubLaunch:
                    Tail(.78f, Hot);
                    To(-.96f, 1, Joint); To(-.9f, 1, edge); To(-.87f, .97f, finish.Carbon);
                    To(-.58f, .97f, plate); To(-.53f, .97f, mark); To(-.49f, .97f, Steel);
                    To(-.42f, .94f, finish.Carbon);
                    break;
                case FlightShape.Experimental: Body(.74f, .94f, 1.08f, .91f, -.84f, Steel); break;

                case FlightShape.Drop: Body(.52f, .5f, .64f, .94f, -.84f, Joint); break;
                case FlightShape.Strike: Body(.41f, .47f, .92f, 1, -.71f, Steel); break;
                case FlightShape.Spindle: Body(.35f, .49f, .84f, .97f, -.77f, Joint); break;
                case FlightShape.Dive: Body(.41f, .49f, .86f, .91f, -.85f, Steel); break;
                case FlightShape.Duct: Body(.82f, .83f, .67f, .98f, -.86f, Joint); break;
                case FlightShape.Tube: Body(.51f, .61f, .92f, .93f, -.82f, Steel); break;
                case FlightShape.Decoy: Body(.59f, .63f, .95f, .85f, -.91f, finish.Carbon); break;
            }
            // The slow-effect pair on Stitch and Black Stitch share an
            // amber cage, distinct from the single utility pods behind them.
            if (form.Faction == 1 && form.Shape == FlightShape.Rack && form.Cap == FlightCap.Lens)
                model.FlightPlates(6, -.82f, -.73f, -.41f, -.21f, 1.04f, .113f, copper, edge, .77f);
            if (form.Faction == 3 && form.Shape is FlightShape.Strategic or FlightShape.SubLaunch)
            {
                model.FlightPlates(4, -.97f, -.83f, -.65f, -.46f, 1.12f, .16f, BroodTeal, edge);
                model.FlightPlates(4, -.66f, -.59f, -.42f, -.16f, 1.15f, .21f, BroodBronze, BroodVein);
            }

            switch (form.Cap)
            {
                case FlightCap.Ogive:
                    To(-.29f, .84f, copper); To(-.13f, .55f, copper); To(0, .12f, Steel);
                    break;
                case FlightCap.Chisel:
                    To(-.25f, .56f, plate); To(-.12f, .36f, plate); To(0, .06f, energy);
                    break;
                case FlightCap.Piston:
                    To(-.23f, .99f, plate); To(-.15f, .59f, Steel);
                    To(-.06f, .6f, Joint); To(0, .47f, Warning);
                    break;
                case FlightCap.Crown:
                    To(-.23f, .97f, plate); To(-.18f, .89f, BroodBronze);
                    To(-.12f, .71f, BroodTeal); To(0, .36f, ceramic);
                    break;
                case FlightCap.Lens:
                    Alloy lens = form.Faction == 3 ? BroodVein : finish.Core;
                    To(-.25f, .91f, plate); To(-.22f, .92f, lens); To(-.16f, .68f, edge);
                    To(-.07f, .6f, Glass); To(0, .15f, lens);
                    break;
                case FlightCap.Ampoule:
                    To(-.31f, .96f, Joint); To(-.17f, 1, culture);
                    To(-.08f, .78f, culture); To(0, .41f, edge);
                    if (form.Faction == 1)
                        model.FlightPlates(4, -.4f, -.31f, -.12f, -.05f, 1.08f, .092f, edge, Steel, .7f);
                    break;
                case FlightCap.Spike: To(-.31f, .51f, edge); To(0, .045f, Steel); break;
                case FlightCap.Point: To(-.25f, .73f, plate); To(0, .09f, edge); break;
                case FlightCap.Bevel: To(-.16f, .82f, plate); To(0, .32f, Steel); break;
                case FlightCap.Dome: To(-.19f, .95f, plate); To(-.06f, .72f, edge); To(0, .31f, edge); break;
                case FlightCap.Visor: To(-.16f, .79f, edge); To(-.08f, .65f, Glass); To(0, .24f, Glass); break;
                case FlightCap.Button: To(-.1f, .85f, plate); To(-.06f, .45f, edge); To(0, .38f, Steel); break;
                case FlightCap.Flat: To(-.08f, .86f, plate); To(0, .68f, edge); break;
            }
            model.FlightEnd(section, 0, radius, face, false);

            // Fixed, swept shoulders distinguish the long gliding rounds.
            // Dropped payloads have a much shorter pair at the tail.
            bool glide = form.Shape == FlightShape.Glider;
            if (glide || form.Shape is FlightShape.Drop or FlightShape.Strike)
            {
                float span = glide ? 1.54f : 1.13f;
                for (int side = -1; side <= 1; side += 2)
                {
                    var a = V(.33f * side, 0, glide ? -.78f : -.99f);
                    var b = V(span * side, 0, glide ? -.86f : -.98f);
                    var c = V(span * side, 0, glide ? -.72f : -.9f);
                    var d = V(.33f * side, 0, glide ? -.4f : -.68f);
                    var h = Vector3.up * .095f;
                    var t = Vector3.up * .046f;
                    model.Quad(a + h, b + t, c + t, d + h, plate, Vector3.up);
                    model.Quad(a - h, b - t, c - t, d - h, plate, Vector3.down);
                    model.Quad(a + h, b + t, b - t, a - h, Joint, Vector3.back);
                    model.Quad(b + t, c + t, c - t, b - t, edge, Vector3.right * side);
                    model.Quad(c + t, d + h, d - h, c - t, edge, Vector3.forward);
                }
            }
            model.FlightProportions(form.RadiusPerLength);
            return model;
        }
    }
}
