using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tide
{
    public sealed partial class Fleet : IDisposable
    {
        private enum Motion { Gun, Stride, Rotor, Sweep, Tool, Door, Wheel, Fan, Pulse, Flap, Aileron, Drive, Beacon, Indicator, Shin, Foot, Traverse, Torso }

        private readonly struct Part
        {
            public readonly Batch Batch;
            public readonly Vector3 Pivot, Axis, Tip;
            public readonly Vector3[] Tips;
            public readonly Motion Motion;
            public readonly int Index, Barrel;

            public Part(Batch batch, Vector3 pivot, Motion motion, int index, Vector3 axis, Vector3 tip, Vector3[] tips, int barrel)
            {
                Batch = batch;
                Pivot = pivot;
                Motion = motion;
                Index = index;
                Axis = axis;
                Tip = tips == null ? tip : tips[0];
                Tips = tips;
                Barrel = barrel;
            }
        }

        private readonly struct Gait
        {
            public readonly float Cadence, Length, Lift, Swing, Heave, Roll;

            public Gait(float cadence, float length, float lift, float swing, float heave, float roll)
            {
                Cadence = cadence;
                Length = length;
                Lift = lift;
                Swing = swing;
                Heave = heave;
                Roll = roll;
            }
        }

        private static Gait StriderGait(int faction)
        {
            switch (faction)
            {
                case 1: return new Gait(1.26f, .448f, .285f, 21, .069f, 2.65f);
                case 2: return new Gait(1.08f, .395f, .204f, 14, .043f, 1.45f);
                case 3: return new Gait(.83f, .465f, .245f, 16, .081f, 3.35f);
                default: return new Gait(.97f, .421f, .226f, 18, .061f, 2.15f);
            }
        }

        private static void StrideBody(Gait gait, float phase, float movement, float scale, out float rise, out float roll)
        {
            float transfer = Mathf.Cos(phase * gait.Cadence);
            rise = (transfer * transfer * gait.Heave - .053f) * scale * movement;
            roll = -transfer * gait.Roll * movement;
        }

        private static Vector3 StrideLeg(Gait gait, float phase, float movement, int foot, out float pitch)
        {
            float step = Mathf.Repeat(phase * gait.Cadence / Mathf.PI + .5f + foot, 2);
            float swing = Mathf.Clamp01(step);
            float arc = Mathf.Sin(swing * Mathf.PI) * movement;
            pitch = gait.Swing * arc * Mathf.Cos(swing * Mathf.PI) * 1.75f;
            float stride = 4 * Mathf.SmoothStep(0, 1, swing) - 1 - 2 * step;
            return V(0, gait.Lift * arc, gait.Length * stride * movement);
        }

        private sealed class Design
        {
            public Forge Hull = new Forge();
            public readonly List<Part> Parts = new List<Part>(4);
            public Batch Body;
            public Bounds SelectionBounds;
            public readonly List<(int Slot, Vector3[] Tips, Vector3 Direction)> Fixed = new List<(int, Vector3[], Vector3)>();
            public float Height;
            public float Width = .90f, Length = .93f;
        }

        private sealed class Batch
        {
            private const int Capacity = 127;
            private static readonly int LiveryId = Shader.PropertyToID("_FleetLivery");
            private static readonly int StateId = Shader.PropertyToID("_FleetState");
            private static readonly int PulseId = Shader.PropertyToID("_FleetPulse");

            private readonly Mesh mesh;
            private readonly Material material;
            private readonly ShadowCastingMode cast;
            private readonly bool usesLivery;
            private readonly Matrix4x4[] matrices = new Matrix4x4[Capacity];
            private readonly Vector4[] liveries = new Vector4[Capacity];
            private readonly Vector4[] states = new Vector4[Capacity];
            private Vector4[] pulses;
            private readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
            private readonly int distant;
            private int count, submesh;

            public Batch(Mesh mesh, Material material, ShadowCastingMode cast)
            {
                this.mesh = mesh;
                distant = mesh.subMeshCount - 1;
                this.material = material;
                this.cast = cast;
                usesLivery = material.HasProperty(LiveryId);
            }

            public Mesh Mesh => mesh;
            public Bounds Bounds => mesh.bounds;

            public void Add(Camera camera, Matrix4x4 matrix, Vector4 livery, Vector4 state, bool small = false, Vector4 pulse = default)
            {
                int level = small ? distant : 0;
                if (count == Capacity || level != submesh) Flush(camera);
                submesh = level;
                matrices[count] = matrix;
                liveries[count] = livery;
                if (pulses == null && pulse.w != 0) pulses = new Vector4[Capacity];
                if (pulses != null) pulses[count] = pulse;
                states[count++] = state;
            }

            public void Flush(Camera camera)
            {
                if (count == 0) return;
                if (SystemInfo.supportsInstancing)
                {
                    if (usesLivery) properties.SetVectorArray(LiveryId, liveries);
                    properties.SetVectorArray(StateId, states);
                    if (pulses != null) properties.SetVectorArray(PulseId, pulses);
                    Graphics.DrawMeshInstanced(mesh, submesh, material, matrices, count, properties, cast, true, 0, camera,
                        LightProbeUsage.Off);
                }
                else
                {
                    for (int i = 0; i < count; i++)
                    {
                        if (usesLivery) properties.SetVector(LiveryId, liveries[i]);
                        properties.SetVector(StateId, states[i]);
                        if (pulses != null) properties.SetVector(PulseId, pulses[i]);
                        Graphics.DrawMesh(mesh, matrices[i], material, 0, camera, submesh, properties, cast, true);
                    }
                }
                count = 0;
            }

            public void Dispose() => UnityEngine.Object.Destroy(mesh);
        }

        private readonly World world;
        private readonly Material armorMaterial;
        private readonly Material shadowMaterial;
        private readonly Batch groundShadow;
        private readonly Plane[] view = new Plane[6];
        private readonly Dictionary<(Spec, int), Design> designs = new Dictionary<(Spec, int), Design>();
        private readonly Dictionary<int, UnityEngine.Pose?> selectionPoses = new();
        private readonly Texture2D weather;
        private readonly List<Batch> batches = new List<Batch>(192);
        private bool disposed;

        public Fleet(World w)
        {
            world = w;
            Shader armor = Resources.Load<Shader>("TideFleet/Armor");
            Shader shadow = Resources.Load<Shader>("TideFleet/Contact");
            armorMaterial = MakeMaterial(armor ?? throw new InvalidOperationException("Missing TideFleet/Armor shader"), "Fleet armor");
            brokenPlate = MakeBrokenPlate();
            weather = FinishGrain();
            armorMaterial.SetTexture("_Weather", weather);
            armorMaterial.SetTexture("_Stone", Resources.Load<Texture2D>("TidelockLandscape/aerial_rocks_02_diff_1k"));
            if (shadow != null)
            {
                shadowMaterial = MakeMaterial(shadow, "Fleet contact");
                shadowMaterial.SetTexture("_Weather", weather);
                var patch = new Forge();
                patch.Box(0, 0, 1, 1, 0, 0, Dark);
                Mesh mesh = patch.Finish("Contact projection");
                mesh.bounds = new Bounds(Vector3.zero, V(2, .08f, 2));
                groundShadow = new Batch(mesh, shadowMaterial, ShadowCastingMode.Off);
                batches.Add(groundShadow);
            }
        }

        private static Texture2D FinishGrain()
        {
            const int side = 512;
            var tex = new Texture2D(side, side, TextureFormat.RGBA32, true, true)
            {
                name = "Abrasion", anisoLevel = 4, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Repeat,
                hideFlags = HideFlags.DontSave
            };
            var rng = new System.Random(1873);
            var pixels = new Color32[side * side];
            float Noise(int x, int y, int cell)
            {
                int left = x / cell, bottom = y / cell, mask = side / cell - 1;
                float a = Mathf.SmoothStep(0, 1, (x % cell) / (float)cell);
                float b = Mathf.SmoothStep(0, 1, (y % cell) / (float)cell);
                float Sample(int u, int v)
                {
                    uint hash = unchecked((uint)((u & mask) * 1988717 ^ (v & mask) * 1896227 ^ cell * 10391));
                    hash = unchecked((hash ^ (hash >> 13)) * 0x85ebca6bu);
                    return (hash >> 16) / 65535f;
                }
                return Mathf.Lerp(Mathf.Lerp(Sample(left,bottom), Sample(left+1,bottom), a),
                    Mathf.Lerp(Sample(left,bottom+1), Sample(left+1,bottom+1), a), b);
            }
            for (int y = 0; y < side; y++)
            {
                int grain = rng.Next(0, 30);
                for (int x = 0; x < side; x++)
                {
                    float fleck = Noise(x, y, 4) * 85 + rng.Next(0, 86);
                    float stain = Noise(x, y, 128) * 88 + Noise(x, y, 32) * 85 + Noise(x, y, 8) * 50;
                    pixels[y * side + x] = new Color32((byte)(Noise(x, y, 8) * 82 + fleck),
                        (byte)rng.Next(64, 144), (byte)(grain + stain), 255);
                }
            }
            int[] courses = { 0, 74, 168, 205, 331, 416, side };
            for (int row = 1; row < courses.Length; row++)
            {
                int low = courses[row - 1], high = courses[row];
                int right;
                for (int left = 0; left < side; left = right)
                {
                    right = left + rng.Next(72, 177);
                    if (right > side - 49) right = side;
                    int plate = rng.Next(132, 179);
                    int type = rng.Next(7);
                    int chamfer = rng.Next(0, 9);
                    for (int y = low; y < high; y++)
                    for (int x = left; x < right; x++)
                    {
                        int dx = Mathf.Min(x - left, right - x - 1);
                        int dy = Mathf.Min(y - low, high - y - 1);
                        int rim = Mathf.Min(Mathf.Min(dx, dy), dx + dy - chamfer);
                        int level = rim <= 0 ? 22 : rim == 1 ? 74 : rim == 2 ? 223 : plate;
                        ref Color32 pixel = ref pixels[y * side + x];
                        if (rim < 6)
                        {
                            pixel.b = (byte)(pixel.b * (.56f + Mathf.Max(0, rim) * .073f));
                            if (rim >= 2 && pixel.r > 135 + rim * 6) pixel.g = 236;
                        }
                        int bolt = (dx - 8) * (dx - 8) + (dy - 8) * (dy - 8);
                        if (bolt < 11) level = bolt < 5 ? 197 : 38;
                        int u = x - left, v = y - low;
                        if (type == 1 && u > 17 && u < 46 && dy > 10)
                            level = v % 6 < 3 ? 18 : v % 6 == 3 ? 237 : 128;
                        if (type == 2 && u > 16 && dx > 12 && v > 9 && v < 19)
                        {
                            int stripe = (u + v) % 18;
                            if (stripe < 9 && pixel.r > 82) pixel.g = 4;
                            else pixel.b = (byte)(pixel.b / 2);
                        }
                        if (type == 3 && u > 14 && u < 49 && v > 10 && v < 23)
                        {
                            if (v == 11 || v == 22 || u == 15 || u == 48) level = 51;
                            else if (v > 13 && v < 20 && u > 17 && u < 46 && u % 5 != 0) pixel.g = 248;
                        }
                        pixel.a = (byte)level;
                    }
                }
            }
            for (int i = 0; i < 890; i++)
            {
                int x = rng.Next(side), y = rng.Next(side), len = rng.Next(3, 41);
                float rise = (float)rng.NextDouble() * 1.5f - .75f;
                for (int j = 0; j < len; j++)
                {
                    int index = ((int)(y + j * rise) & (side - 1)) * side + ((x + j) & (side - 1));
                    if (pixels[index].b > 72) pixels[index].g = (byte)rng.Next(155, 247);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            return tex;
        }

        private static Material MakeMaterial(Shader shader, string name)
        {
            return new Material(shader) { name = name, enableInstancing = true, hideFlags = HideFlags.DontSave };
        }

        internal UnityEngine.Pose? SelectionPose(int id) =>
            selectionPoses.TryGetValue(id, out var pose) ? pose : null;

        public void Draw(Game game, Camera cam, float detail)
        {
            if (disposed || cam == null) return;
            BeginTrails(cam, game);
            outlets.Clear();
            Responses.Clear();
            ExpirePoses();
            PoseAlpha = game.Alpha;
            GeometryUtility.CalculateFrustumPlanes(cam, view);
            float radiusThreshold = cam.orthographic ? Mathf.Clamp(cam.orthographicSize * .0019f, .12f, .68f) : .12f;
            float visualTime = (world.Tick - 1 + game.Alpha) * World.Dt;
            float unitAlpha = 1 - Mathf.Clamp01((1 - detail) * 1.45f);
            // Signals draws immediately after this camera. Only retain poses for its selected models.
            selectionPoses.Clear();
            if (unitAlpha > .015f)
                foreach (int id in game.Selected) selectionPoses[id] = null;
            foreach (Unit u in world.Units)
            {
                if (u.Dead || u.Carrier != 0 || u.Def == null || u.Def.Radius < radiusThreshold) continue;
                Spec d = u.Def;
                float alpha = d.Debris ? Mathf.Lerp(.55f, 1, detail) : unitAlpha;
                if (alpha <= .015f) continue;
                Vector2 p = Vector2.Lerp(u.Prev, u.Pos, game.Alpha);
                if (u.Ruin != null)
                {
                    DrawRuin(game, cam, u, alpha, game.VisualTime);
                    continue;
                }
                float scale = ScaleOf(u);
                var center = V(p.x, u.Y + scale * .42f, p.y);
                if (d.Debris && scale * cam.pixelHeight < 1.5f * cam.orthographicSize) continue;
                if (!InsideView(center, scale * 2.9f)) continue;
                if (world.Seen(game.Viewer, u) != Visibility.Visible) continue;
                Design design = GetDesign(d, u.Id);
                DrawUnit(game, cam, u, design, p, scale, alpha, visualTime);
                if (world.FactoryLaunches && u.Ready && d.Factory != Branch.None && u.Project > 0 &&
                    u.Upgrade.Length == 0 && u.Enhancing == Enhancement.None && u.Queue.Count > 0 &&
                    world.Specs.TryGetValue(u.Queue[0], out var product) && product.MadeAt == d.Factory)
                    DrawFactoryProject(cam, u, product, game.Team(u.Owner), alpha);
            }
            game.QueueConstructionModels(this, cam);
            foreach (Batch batch in batches) batch.Flush(cam);
            FlushTrails(cam);
        }

        private void DrawFactoryProject(Camera camera, Unit factory, Spec product, Color tint, float alpha)
        {
            var bay = new World.FactoryBay(factory, product, PoseAlpha);
            Design design = GetDesign(product, 0);
            Vector3 position = V(bay.Position.x, bay.Height, bay.Position.y);
            Quaternion rotation = Quaternion.Euler(0, bay.Facing, 0);
            Vector3 size = Vector3.one * bay.Scale;
            Bounds bounds = design.SelectionBounds;
            float cut = bay.Height + bay.Scale * Mathf.Lerp(bounds.min.y, bounds.max.y, factory.Project);
            var state = new Vector4(alpha, cut, factory.Project, factory.Powered ? 1 : .57f);
            tint.a = factory.Power > 0 ? 1 : 0;
            bool small = bay.Scale * camera.pixelHeight < 27 * camera.orthographicSize;
            DrawConstruction(camera, design, Matrix4x4.TRS(position, rotation, size), tint, state, small);
            if (!small && product.Layer == Layer.Air) DrawGear(camera, position, rotation, size, tint, state, 1);
        }

        internal void QueueConstructionModel(Camera camera, Spec spec, Vector2 point, Color tint)
        {
            float scale = spec.Radius;
            float y = world.Map.BuildsAircraftOnGround(spec) ? world.Map.AircraftBuildHeight(point, spec)
                : Mathf.Max(0, world.Map.Height(point)) + .08f;
            Vector3 position = V(point.x, y, point.y);
            if (!InsideView(position, scale * 3)) return;

            Design design = GetDesign(spec, 0);
            var rotation = Quaternion.Euler(0, world.FactoryFacing(spec, point), 0);
            Matrix4x4 frame = Matrix4x4.TRS(position, rotation, Vector3.one * scale);
            bool small = scale * camera.pixelHeight < 27 * camera.orthographicSize;
            // Completion 2 selects the dithered, shadowless preview in the armor shader.
            var state = new Vector4(.78f, 0, 2, 0);
            DrawConstruction(camera, design, frame, tint, state, small);
        }

        private static void DrawConstruction(Camera camera, Design design, Matrix4x4 frame, Color tint, Vector4 state, bool small)
        {
            design.Body.Add(camera, frame, tint, state, small);
            foreach (Part part in design.Parts)
                part.Batch.Add(camera, frame * Matrix4x4.Translate(part.Pivot), tint, state, small);
        }

        private bool InsideView(Vector3 position, float radius)
        {
            for (int i = 0; i < view.Length; i++)
                if (view[i].GetDistanceToPoint(position) < -radius) return false;
            return true;
        }

        private Design GetDesign(Spec d, int id)
        {
            int faction = Mathf.Clamp(d.Faction, 0, 3);
            int tier = Mathf.Clamp(d.Tier, 1, 4);
            int mounts = Mathf.Min(d.Guns?.Length ?? 0, 4);
            int seed = d.Debris ? (int)(((uint)id * 2654435761u) >> 29) : 0;
            var key = (d, seed);
            if (designs.TryGetValue(key, out Design design)) return design;
            design = new Design();
            var finish = new Finish(faction);
            if (d.Debris) Scenery(design, d.Role, seed);
            else if (d.Building) Works(design, d, faction, tier, finish);
            else if (d.Layer == Layer.Air) Aircraft(design, d, faction, tier, finish);
            else if (d.Layer == Layer.Naval || d.Layer == Layer.Sub || d.Role == Role.Destroyer) Ship(design, d, faction, tier, mounts, finish);
            else
            {
                Ground(design, d, faction, tier, finish);
                if (mounts > 1) AuxiliaryMounts(design, d, mounts, finish);
            }
            design.Body = Register(design.Hull, d.Role + " hull");
            design.Hull = null;
            design.Height = Mathf.Max(design.Height, design.Body.Bounds.max.y);
            design.SelectionBounds = design.Body.Bounds;
            foreach (Part part in design.Parts)
            {
                Bounds bounds = part.Batch.Bounds;
                bounds.center += part.Pivot;
                design.SelectionBounds.Encapsulate(bounds);
            }
            designs.Add(key, design);
            return design;
        }

        internal bool HitModel(Unit unit, float alpha, Ray ray, out float distance)
        {
            distance = 0;
            if (!designs.TryGetValue((unit.Def, 0), out Design design)) return false;
            Vector2 p = Vector2.Lerp(unit.Prev, unit.Pos, alpha);
            float y = Mathf.Lerp(unit.PrevHeight, unit.Y, alpha);
            Quaternion rotation = Quaternion.Euler(0, Mathf.LerpAngle(unit.PrevFacing, unit.Facing, alpha), 0);
            if (poses.TryGetValue(unit.Id, out var pose) && pose.Tick == world.Tick && pose.Design == design)
            {
                y = pose.Y;
                rotation = pose.Rotation;
            }

            // Rotate the ray into the model's frame so long hulls stay narrow when turned.
            Quaternion inverse = Quaternion.Inverse(rotation);
            Ray local = new Ray(inverse * (ray.origin - V(p.x, y, p.y)), inverse * ray.direction);
            Bounds bounds = design.SelectionBounds;
            float scale = ScaleOf(unit);
            bounds.center *= scale;
            bounds.size *= scale;
            return bounds.IntersectRay(local, out distance);
        }

        private Batch Register(Forge geometry, string name)
        {
            var batch = new Batch(geometry.Finish(name), armorMaterial, ShadowCastingMode.On);
            batches.Add(batch);
            return batch;
        }

        private void Articulate(Design design, Forge geometry, Vector3 pivot, Motion motion, int index = 0,
            Vector3 axis = default, Vector3 tip = default, Vector3[] tips = null, int barrel = -1)
        {
            Batch batch = Register(geometry, motion.ToString());
            design.Parts.Add(new Part(batch, pivot, motion, index, axis, tip, tips, barrel));
            design.Height = Mathf.Max(design.Height, pivot.y + batch.Bounds.max.y + .08f);
        }

        sealed class Odometer
        {
            public Odometer() { }
            public float Last = float.NegativeInfinity, Distance, Heading;
            public Vector2 Position;
            public Stride Stride;
        }

        readonly ConditionalWeakTable<Unit, Odometer> tracks = new ConditionalWeakTable<Unit, Odometer>();

        float Travel(Unit u, Vector2 position, float scale, float time, ref float heading, ref float movement, out Stride stride)
        {
            stride = null;
            if (u.Def.Building || u.Def.Debris || u.Layer == Layer.Air || u.Layer == Layer.Naval || u.Layer == Layer.Sub)
                return 0;
            Odometer wheel = tracks.GetOrCreateValue(u);
            float elapsed = time - wheel.Last;
            float distance = Vector2.Distance(wheel.Position, position);
            bool continuous = elapsed >= 0 && elapsed <= .4f && distance <= scale + u.Def.Speed * elapsed * 2;
            if (u.Role == Role.Commander || u.Role == Role.Walker)
            {
                stride = wheel.Stride ??= new Stride();
                if (!continuous)
                    stride.Reset(u, position, heading, scale);
                else if (elapsed > 0)
                {
                    heading = Mathf.MoveTowardsAngle(wheel.Heading, heading, elapsed * 235);
                    stride.Advance(u, wheel, position, heading, scale, elapsed, distance, trailClock);
                }
                else heading = wheel.Heading;
                movement = stride.Weight;
                wheel.Distance = (stride.Step - .5f) * 2 * StriderGait(u.Def.Faction).Length;
            }
            else if (continuous) wheel.Distance += distance / scale;
            wheel.Heading = heading;
            wheel.Position = position;
            wheel.Last = time;
            return wheel.Distance;
        }

        static float GaitPhase(Spec spec, float time, float travel)
        {
            if (spec.Role != Role.Walker && spec.Role != Role.Commander) return time * 7.5f;
            Gait gait = StriderGait(spec.Faction);
            return travel * Mathf.PI / (2 * gait.Length * gait.Cadence);
        }

        private void Pose(Part part, Spec d, Unit u, Quaternion orientation, float time, float phase, float movement,
            float travel, out Vector3 pivot, out Quaternion local, Vector3 position = default, float gear = 0, Stride stride = null)
        {
            pivot = part.Pivot;
            local = Quaternion.identity;
            if (u != null && !u.Powered) return;
            if (gear >= 1 && movement == 0 && part.Motion is Motion.Aileron or Motion.Flap or Motion.Rotor) return;
            float cycle = time * 7.5f;
            bool upper = (d.Role == Role.Commander || d.Role == Role.Walker)
                && part.Motion != Motion.Stride && part.Motion != Motion.Shin && part.Motion != Motion.Foot;
            Quaternion torso = upper ? WaistRotation(u, orientation, time, phase, movement) : Quaternion.identity;
            if (upper)
            {
                if (u != null) position += orientation * ((Vector3.up * Hip - torso * (Vector3.up * Hip)) * ScaleOf(u));
                orientation *= torso;
            }
            switch (part.Motion)
            {
                case Motion.Traverse:
                case Motion.Gun:
                    if (upper && part.Motion == Motion.Gun && part.Index == 0)
                        local = ForearmRotation(u, orientation, pivot, time, phase, movement, position, part.Tip.x);
                    else
                        PoseMount(part, d, u, orientation, time, position, ref pivot, out local);
                    break;
                case Motion.Stride:
                case Motion.Shin:
                case Motion.Foot:
                    PoseStrider(part, stride, phase, movement, d.Faction, ref pivot, out local);
                    break;
                case Motion.Fan:
                    local = Quaternion.Euler(0, cycle * (part.Index > 0 ? 36 : -36), 0);
                    break;
                case Motion.Wheel:
                    local = Quaternion.Euler(travel * Mathf.Rad2Deg / (pivot.y - .012f), 0, 0);
                    break;
                case Motion.Drive:
                    pivot.z += .05f - Mathf.Repeat(travel, .10f);
                    break;
                case Motion.Pulse:
                    pivot.y += .047f * Mathf.Sin(cycle * .47f + part.Index * Mathf.PI);
                    break;
                case Motion.Aileron:
                    float angle = u != null && (u.Role == Role.Fighter || world.UsesBankedFlight(u))
                        ? -(orientation * Vector3.right).y * 18
                        : Mathf.Sin(time * 2.3f + .1f) * (6 + movement * 17);
                    local = Quaternion.AngleAxis(angle, part.Axis);
                    break;
                case Motion.Flap:
                    float flap = u != null && (u.Role == Role.Fighter || world.UsesBankedFlight(u))
                        ? -gear * movement * 24
                        : Mathf.Sin(cycle * .5f + part.Index) * (3 + movement * 9);
                    local = Quaternion.Euler(flap, 0, 0);
                    break;
                case Motion.Indicator:
                    pivot.x += .34f * Mathf.Sin(time * 2.2f);
                    break;
                case Motion.Beacon:
                    local = Quaternion.Euler(0, 52 * time + part.Index * 90, 0);
                    break;
                case Motion.Rotor:
                    local = Quaternion.Euler(0, cycle * (part.Index == 0 ? 62 : -62), 0);
                    break;
                case Motion.Sweep:
                    local = Quaternion.Euler(0, time * 42 + (u?.Id ?? 0) * 37, 0);
                    break;
                case Motion.Tool:
                    local = ToolRotation(part, u, orientation, time, upper);
                    break;
                case Motion.Door:
                    float aperture = u == null ? .5f - .5f * Mathf.Cos(time * 1.65f)
                        : u.Project > .001f ? Mathf.Clamp01(u.Project * 7) : .13f;
                    if (u != null && u.DoorOpenUntil > world.Tick)
                        aperture = Mathf.Max(aperture, Mathf.Clamp01((u.DoorOpenUntil - world.Tick + 1 - PoseAlpha) / 4));
                    pivot.x += part.Index * aperture * .32f;
                    break;
            }
            if (upper)
            {
                pivot = Vector3.up * Hip + torso * (pivot - Vector3.up * Hip);
                local = torso * local;
            }
        }

        private void DrawUnit(Game game, Camera cam, Unit u, Design design, Vector2 p, float scale, float alpha, float time)
        {
            bool neutral = u.Def.Debris;
            float launch = u.Launch == null ? 1 : Mathf.Clamp01((world.Tick - 1 - u.Birth + PoseAlpha) / u.Launch.Ticks);
            if (u.Launch != null) scale = Mathf.SmoothStep(u.Launch.Scale, scale, launch);
            float facing = neutral ? (u.Id * 137.5078f) % 360 : Mathf.LerpAngle(u.PrevFacing, u.Facing, PoseAlpha);
            bool strider = u.Role == Role.Commander || u.Role == Role.Walker;
            if (strider) facing = StriderFacing(u, facing);
            Vector2 velocity = Vector2.Lerp(u.PrevVelocity, u.Velocity, PoseAlpha);
            float movement = neutral ? 0 : Mathf.Clamp01(velocity.magnitude / Mathf.Max(.1f, u.Def.Speed));
            float travel = Travel(u, p, scale, time, ref facing, ref movement, out Stride stride);
            time += u.Id * .1564f;
            float phase = GaitPhase(u.Def, time, travel);
            Gait gait = StriderGait(u.Def.Faction);
            float yaw = facing;
            float pitch = 0, roll = 0, y = neutral || u.Def.Building ? u.Y : Mathf.Lerp(u.PrevHeight, u.Y, PoseAlpha);
            if (u.Launch == null && !neutral && !u.Def.Building && (u.Layer == Layer.Land || u.Layer == Layer.Amphibious))
                y = world.Map.Height(p);
            if (u.Role == Role.Destroyer && u.Layer != Layer.Sub) y = Mathf.Max(0, y);
            if (u.Launch == null && u.Layer == Layer.Sub && !u.Def.Building && y < 0)
            {
                float keel = world.Map.Height(p) + .2f;
                float belowWater = Mathf.Max(keel, -design.Height * scale - .31f);
                y = Mathf.Min(y, belowWater);
            }
            float gear = 0;
            if (u.Role == Role.Fighter || u.Layer == Layer.Air &&
                (world.UsesBankedFlight(u) || world.FlightPhase(u) != World.FlightMode.Cruise))
            {
                gear = PoseAircraft(u, time, ref movement, out pitch, out roll);
            }
            else if (u.Def.Layer == Layer.Air && (u.Ready || !world.Map.BuildsAircraftOnGround(u.Def)))
            {
                float bank = Vector2.Dot(velocity, P(Mathf.Cos(facing * Mathf.Deg2Rad), -Mathf.Sin(facing * Mathf.Deg2Rad)));
                y += Mathf.Sin(phase * .21f) * .034f * scale;
                pitch = movement * 3;
                roll = Mathf.Clamp(-bank - Mathf.DeltaAngle(u.PrevFacing, u.Facing) * movement, -22, 22) + Mathf.Sin(phase * .16f) * 2;
            }
            else if (!u.Def.Building && (u.Layer == Layer.Naval || u.Role == Role.Destroyer && u.Layer == Layer.Amphibious && y <= 0))
            {
                float swell = Mathf.Clamp(2.2f / scale, .32f, 1);
                float waveTime = time * (.48f + .52f * swell);
                pitch = Mathf.Sin(waveTime * 1.3f + u.Id) * (.89f * swell * swell);
                roll = Mathf.Cos(waveTime * 1.2f + u.Id) * (1.24f * swell * swell);
            }
            else if (u.Def.Layer == Layer.Hover)
            {
                y += .13f * scale + Mathf.Sin(phase * .25f) * .03f * scale;
                pitch = movement * 4;
            }
            else if (strider)
            {
                StrideBody(gait, phase, movement, scale, out float rise, out float sway);
                y += rise;
                roll += sway;
            }

            if (u.Launch != null && u.Layer == Layer.Air)
                gear = 1 - Mathf.InverseLerp(.5f, .95f, launch);
            var position = V(p.x, y, p.y);
            Quaternion orientation = Quaternion.Euler(pitch, yaw, roll);
            if (u.Launch == null && !neutral && !u.Def.Building && (u.Layer == Layer.Land || u.Layer == Layer.Amphibious)
                && y > .02f)
            {
                var slope = SurfaceTilt(p, Mathf.Max(.42f, scale * .65f));
                orientation = (strider ? Quaternion.RotateTowards(Quaternion.identity, slope, 11) : slope) * orientation;
            }
            if (gear > 0)
            {
                float gap = (y - world.Map.Height(p)) / scale;
                if (gap < .65f)
                {
                    Quaternion slope = SurfaceTilt(p, scale * .65f);
                    float settle = Mathf.InverseLerp(.65f, .32f, gap);
                    orientation = Quaternion.RotateTowards(Quaternion.identity, slope, 12 * settle) * orientation;
                }
            }
            if (!neutral) ReactToFire(u, scale, ref position, ref orientation);
            if (stride != null) stride.Solve(game, u, facing, phase, scale, orientation, ref position);
            if (selectionPoses.ContainsKey(u.Id)) selectionPoses[u.Id] = new UnityEngine.Pose(position, orientation);
            Vector3 size = Vector3.one * scale;
            Color livery = neutral ? Color.white : game.Team(u.Owner);
            if (!neutral)
            {
                float load = u.Power > 0 || u.Project > 0 || u.Queue.Count > 0 || u.Enhancing != Enhancement.None ? 1 : movement;
                foreach (var mount in u.Mounts)
                    if (mount.Fired >= 0)
                        load = Mathf.Max(load, 1 - (world.Tick - 1 + PoseAlpha - mount.Fired) * World.Dt * 2.4f);
                livery.a = Mathf.Clamp01(load);
            }
            float progress = Mathf.Clamp01(u.Progress);
            if (u.Cloaked) alpha *= .60f;
            var state = new Vector4(alpha, y + design.Height * scale * Mathf.Lerp(.10f, 1, progress), progress,
                u.Off ? .15f : u.Powered ? 1 : .57f);
            bool small = scale * cam.pixelHeight < 27 * cam.orthographicSize;
            bool close = !neutral && u.Ready && cam.orthographicSize < 59;
            Vector4 bodyPulse = default;
            foreach (var outlet in design.Fixed)
            {
                Attach(u.Id, outlet.Slot, position, orientation, scale,
                    ActiveTip(u, outlet.Slot, outlet.Tips[0], outlet.Tips), outlet.Direction);
                if (!close) continue;
                Vector4 pulse = Respond(u, outlet.Slot, -1, outlet.Tips[0], outlet.Tips, outlet.Direction,
                    position, orientation, scale);
                if (Mathf.Abs(pulse.w) > Mathf.Abs(bodyPulse.w)) bodyPulse = pulse;
            }
            design.Body.Add(cam, Matrix4x4.TRS(position, orientation, size), livery, state, small, bodyPulse);
            if (gear > 0 && !small) DrawGear(cam, position, orientation, size, livery, state, gear);
            HullPose last = close && !small && !u.Def.Building
                ? RememberPose(u.Id, design, orientation, position.y, gear) : null;
            int index = 0;
            foreach (Part part in design.Parts)
            {
                Pose(part, u.Def, u, orientation, time, phase, movement, travel,
                    out Vector3 pivot, out Quaternion local, position, gear, stride);
                if (last != null) last.Parts[index++] = new UnityEngine.Pose(pivot, local);
                Vector3 localPosition = position + orientation * (pivot * scale);
                Quaternion rotation = orientation * local;
                Vector4 pulse = close && part.Motion == Motion.Gun
                    ? Respond(u, part.Index, part.Barrel, part.Tip, part.Tips, Vector3.forward, localPosition, rotation, scale)
                    : default;
                part.Batch.Add(cam, Matrix4x4.TRS(localPosition, rotation, size), livery, state, small, pulse);
                if (part.Motion == Motion.Tool || part.Motion == Motion.Gun && FiredBarrel(u, part))
                    Attach(u.Id, part.Motion == Motion.Tool ? -1 : part.Index, localPosition, rotation, scale,
                        ActiveTip(u, part.Index, part.Tip, part.Tips), Vector3.forward);
            }

            if (!neutral && trailVisibility > 0 && !u.Def.Building && u.Ready && (stride != null || movement >= .035f))
                Trail(game, cam, u, design, V(p.x, y, p.y), orientation, yaw, scale, movement, alpha, stride);
            if (groundShadow != null && u.Def.Layer != Layer.Naval && u.Def.Layer != Layer.Sub)
                DrawContact(cam, u, design, p, scale, yaw, alpha);
        }

        Quaternion SurfaceTilt(Vector2 p, float radius)
        {
            var field = world.Map;
            float dx = field.Height(p + P(radius, 0)) - field.Height(p - P(radius, 0));
            float dz = field.Height(p + P(0, radius)) - field.Height(p - P(0, radius));
            return Quaternion.FromToRotation(Vector3.up, V(-dx, 2 * radius, -dz));
        }

        private void DrawContact(Camera cam, Unit u, Design design, Vector2 p, float scale, float yaw, float alpha)
        {
            Field field = world.Map;
            float ground = field.Height(p);
            if (ground < -.2f) return;
            float gap = Mathf.Max(0, u.Y - ground);
            float opacity = Mathf.Lerp(.62f, .22f, Mathf.Clamp01(gap / 18)) * alpha;
            if (u.Role == Role.Tree) opacity *= .80f;
            bool wreck = u.Role == Role.Wreck;
            bool works = u.Def.Building && !u.Def.Debris;
            float spread = wreck ? 1.56f : works ? 1.35f : 1;
            float radius = scale * (1.27f + gap * .011f) * spread;
            Vector3 size = V(radius * design.Width, 1, radius * design.Length);
            Vector3 pos = V(p.x, ground + .060f + scale * .021f, p.y);
            Quaternion rotation = SurfaceTilt(p, spread > 1 ? Mathf.Max(.46f, scale) : .46f) * Quaternion.Euler(0, yaw, 0);
            float stain = wreck ? -1 : works ? Mathf.Clamp01(u.Progress * 3) : 0;
            Vector4 contact = new Vector4(opacity, spread, stain, (u.Id % 29) * .047f);
            groundShadow.Add(cam, Matrix4x4.TRS(pos, rotation, size), Vector4.zero, contact);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            DisposeTrails();
            DisposePortraits();
            foreach (Batch batch in batches) batch.Dispose();
            batches.Clear();
            designs.Clear();
            UnityEngine.Object.Destroy(armorMaterial);
            UnityEngine.Object.Destroy(weather);
            if (shadowMaterial != null) UnityEngine.Object.Destroy(shadowMaterial);
        }
    }
}
