using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tide
{
    public sealed partial class Fleet : IDisposable
    {
        private enum Motion { Gun, Stride, Rotor, Sweep, Tool, Door, Wheel, Fan, Pulse, Flap, Aileron, Drive, Beacon, Indicator, Shin, Foot, Traverse, Torso,
            Fabricator, Ramp, DockGate, Deflector, BrigadeLeg, Auger, Housing, Rammer, Hoist }

        private readonly struct Part
        {
            public readonly Batch Batch;
            public readonly Vector3 Pivot, Axis, Tip;
            public readonly Vector3[] Tips;
            public readonly Motion Motion;
            public readonly int Index, Barrel;
            public readonly Gimbal Gimbal;
            public readonly float TravelScale;

            public Part(Batch batch, Vector3 pivot, Motion motion, int index, Vector3 axis, Vector3 tip,
                Vector3[] tips, int barrel, Gimbal gimbal, float travelScale)
            {
                Batch = batch;
                Gimbal = gimbal;
                Pivot = pivot;
                Motion = motion;
                Index = index;
                Axis = axis;
                Tip = tips == null ? tip : tips[0];
                Tips = tips;
                Barrel = barrel;
                TravelScale = travelScale;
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
            float height = Mathf.Sin(swing * Mathf.PI);
            float arc = height * height * movement;
            pitch = gait.Swing * arc * Mathf.Cos(swing * Mathf.PI) * 1.4f;
            float stride = 4 * Mathf.SmoothStep(0, 1, swing) - 1 - 2 * step;
            return V(0, gait.Lift * .85f * arc, gait.Length * stride * movement);
        }

        // Stable across runs and draw order. Use the upper 24 bits so every
        // resulting seed is exactly representable by a shader float.
        private static float FinishSeed(uint bits)
        {
            unchecked
            {
                bits = (bits ^ (bits >> 16)) * 0x7feb352du;
                bits = (bits ^ (bits >> 15)) * 0x846ca68bu;
                bits ^= bits >> 16;
                return (bits >> 8) * (1f / 16777216f);
            }
        }

        private sealed class Design
        {
            public readonly Vector4 Surface;

            public Design(Spec spec)
            {
                if (spec.Debris) return;
                uint hash = 2166136261u;
                foreach (char c in spec.Id ?? "") hash = unchecked((hash ^ c) * 16777619u);
                // Deck launches and studio previews rescale the display mesh.
                // Hold material coordinates at the blueprint's physical scale.
                // Mobile equipment wears conventional sheet metal. Factories
                // and fortifications keep their original surface maps.
                int plates = spec.Building ? 1 + Mathf.Clamp(spec.Faction, 0, 3) : 1;
                Surface = new Vector4(FinishSeed(hash), 0, ScaleOf(spec), plates);
            }

            public Forge Hull = new Forge();
            public Vector3 Profile = Vector3.one;
            public float[] OutletRadii;
            public readonly List<Part> Parts = new List<Part>(4);
            public Batch Body;
            public Bounds SelectionBounds;
            public readonly List<(int Slot, Vector3[] Tips, Vector3 Direction)> Fixed = new List<(int, Vector3[], Vector3)>();
            public float Height;
            public float Width = .90f, Length = .93f;
            // Running gear supplies its own footprint. Skirts and screws only kick up dust.
            public (Plume Kind, float Axle, float Belt) Contact = (Plume.Dust, 0, 0);
            public float Draft;
            public Vector2 TwinKeels;
            public List<Vector3> Hubs;
            public bool Skids;
            public List<(Vector3 Point, float Radius)> Exhausts;
        }

        private sealed class Batch
        {
            private const int Capacity = 127;
            private static readonly int LiveryId = Shader.PropertyToID("_FleetLivery");
            private static readonly int StateId = Shader.PropertyToID("_FleetState");
            private static readonly int PulseId = Shader.PropertyToID("_FleetPulse");
            public static readonly int FinishId = Shader.PropertyToID("_FleetFinish");

            private readonly Mesh mesh;
            private readonly Material material;
            private readonly ShadowCastingMode cast;
            private readonly bool usesLivery;
            private readonly Matrix4x4[] matrices = new Matrix4x4[Capacity];
            private readonly Vector4[] liveries = new Vector4[Capacity];
            private readonly Vector4[] states = new Vector4[Capacity];
            private Vector4[] pulses;
            private readonly Vector4 surface;
            private readonly uint componentSeed;
            private readonly Vector4[] finishes;
            private readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
            private readonly int distant;
            private int count, submesh;

            public Batch(Mesh mesh, Material material, ShadowCastingMode cast, Vector4 surface = default, int component = 0)
            {
                this.mesh = mesh;
                distant = mesh.subMeshCount - 1;
                this.material = material;
                this.cast = cast;
                usesLivery = material.HasProperty(LiveryId);
                if (surface.w > 0)
                {
                    this.surface = surface;
                    componentSeed = unchecked((uint)(component + 1) * 0x85ebca6bu);
                    finishes = new Vector4[Capacity];
                }
            }

            public Mesh Mesh => mesh;
            public Bounds Bounds => mesh.bounds;

            public Vector4 SurfaceFor(int unitId)
            {
                Vector4 result = surface;
                if (finishes != null) result.y = FinishSeed(unchecked(componentSeed + (uint)unitId * 0x9e3779b9u));
                return result;
            }

            public void Add(Camera camera, Matrix4x4 matrix, Vector4 livery, Vector4 state, bool small = false,
                Vector4 pulse = default, int unitId = 0, bool medium = false)
            {
                int level = small ? distant : medium && distant == 2 ? 1 : 0;
                if (count == Capacity || level != submesh) Flush(camera);
                submesh = level;
                matrices[count] = matrix;
                liveries[count] = livery;
                if (pulses == null && pulse.w != 0) pulses = new Vector4[Capacity];
                if (pulses != null) pulses[count] = pulse;
                if (finishes != null) finishes[count] = SurfaceFor(unitId);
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
                    if (finishes != null) properties.SetVectorArray(FinishId, finishes);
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
                        if (finishes != null) properties.SetVector(FinishId, finishes[i]);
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
        private Batch sling;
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
            // Packed, linear material masks shared by all models and studio cameras.
            weather = SurfaceMap("Abrasion");
            armorMaterial.SetTexture("_FieldPlates", SurfaceMap("Field"));
            armorMaterial.SetTexture("_CarapacePlates", SurfaceMap("Carapace"));
            armorMaterial.SetTexture("_CeramicPlates", SurfaceMap("Ceramic"));
            armorMaterial.SetTexture("_GrownPlates", SurfaceMap("Grown"));
            armorMaterial.SetTexture("_Machinery", SurfaceMap("Machinery"));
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

        private static Texture2D SurfaceMap(string name)
        {
            Texture2D map = Resources.Load<Texture2D>("TideFleet/" + name);
            if (!map) throw new InvalidOperationException("Missing fleet surface " + name);
            return map;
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
            linkedOutlets.Clear();
            deckPoses.Clear();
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
                    DrawRuin(game, cam, u.Ruin, u, alpha, game.VisualTime);
                    continue;
                }
                float scale = ScaleOf(u);
                var center = V(p.x, u.Y + scale * .42f, p.y);
                if (d.Debris && scale * cam.pixelHeight < 1.5f * cam.orthographicSize) continue;
                if (!InsideView(center, scale * 2.9f)) continue;
                if (world.Seen(game.Viewer, u) != Visibility.Visible) continue;
                Design design = GetDesign(d, u.Id);
                DrawUnit(game, cam, u, design, p, scale, alpha, visualTime);
            }
            DrawBreakingHulls(game, cam, detail);
            DrawInfrastructure(game, cam, detail);
            game.QueueConstructionModels(this, cam);
            foreach (Batch batch in batches) batch.Flush(cam);
            FlushTrails(cam);
        }

        // The transport owns the pose. Passengers stay inert and are only drawn
        // after the carrier passes the visibility and camera checks.
        void DrawSling(Game game, Camera camera, Unit lift, Vector3 origin, Quaternion rotation,
            float scale, float alpha, bool small)
        {
            if (sling == null)
            {
                var bar = new Forge();
                bar.Box(0, 0, .055f, .055f, 0, 1, Dark);
                sling = Register(bar, "Cargo sling");
            }
            int count = lift.Cargo.Count;
            int columns = Mathf.CeilToInt(Mathf.Sqrt(count));
            int rows = (count + columns - 1) / columns;
            float pitch = scale * 1.95f / columns;
            foreach (int id in lift.Cargo)
                if (world.Get(id) is Unit load) pitch = Mathf.Max(pitch, 2.05f * ScaleOf(load));
            for (int i = 0; i < count; i++)
            {
                var passenger = world.Get(lift.Cargo[i]);
                if (passenger == null || passenger.Carrier != lift.Id) continue;
                var design = GetDesign(passenger.Def, passenger.Id);
                var tint = game.Team(passenger.Owner);
                int row = i / columns;
                int across = Mathf.Min(columns, count - row * columns);
                float x = (i % columns - (across - 1) * .5f) * pitch;
                float z = (row - (rows - 1) * .5f) * pitch;
                float size = ScaleOf(passenger);
                Vector3 anchor = origin + rotation * V(Mathf.Clamp(x, -.65f * scale, .65f * scale), 0, Mathf.Clamp(z, -.65f * scale, .65f * scale));
                Vector3 basePoint = origin + rotation * V(x, 0, z) - Vector3.up * (size * design.Height + .46f);
                basePoint.y = Mathf.Max(basePoint.y, world.Map.Height(new Vector2(basePoint.x, basePoint.z)));
                var state = new Vector4(alpha, basePoint.y + size * design.Height, 1, 0);
                DrawConstruction(camera, design, Matrix4x4.TRS(basePoint, rotation, Vector3.one * size), tint, state, small,
                    unitId: passenger.Id);
                if (small) continue;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 foot = basePoint + rotation * V(side * .4f * size, .25f * size, 0);
                    Vector3 cable = anchor - foot;
                    if (cable.y <= .01f) continue;
                    sling.Add(camera, Matrix4x4.TRS(foot, Quaternion.FromToRotation(Vector3.up, cable),
                        V(1, cable.magnitude, 1)), tint, state);
                }
            }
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

        private static void DrawConstruction(Camera camera, Design design, Matrix4x4 frame, Color tint, Vector4 state, bool small,
            Vector4 plane = default, int unitId = 0)
        {
            design.Body.Add(camera, frame, tint, state, small, plane, unitId);
            foreach (Part part in design.Parts)
                part.Batch.Add(camera, frame * Matrix4x4.Translate(part.Pivot), tint, state, small, plane, unitId);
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
            int mounts = d.MainBattery != null ? d.Guns.Length : Mathf.Min(d.Guns?.Length ?? 0, 4);
            int seed = d.Debris ? (int)(((uint)id * 2654435761u) >> 29) : 0;
            var key = (d, seed);
            if (designs.TryGetValue(key, out Design design)) return design;
            design = new Design(d);
            var finish = new Finish(faction, mobile: !d.Debris && !d.Building,
                layer: d.HullLength > 0 && d.Layer != Layer.Sub ? Layer.Naval : d.Layer);
            bool surfaceShip = d.HullLength > 0 && faction != 0 && d.Layer != Layer.Sub && tier <= 3;
            if (d.Debris) Scenery(design, d.Role, seed);
            else if (d.Building) Works(design, d, faction, tier, finish);
            else if (surfaceShip) SurfaceCombatant(design, d, finish);
            else if (Biped(d))
            {
                Strider(design, d, faction, finish, mounts == 0 ? 1 : d.Guns[0].Barrels);
                if (mounts > 1) AuxiliaryMounts(design, d, mounts, finish);
            }
            else if (!string.IsNullOrEmpty(d.ClassName))
            {
                switch (faction)
                {
                    case 0: GeuMobile(design, d, tier, finish); break;
                    case 1: BrigadeMobile(design, d, tier, finish); break;
                    case 2: IskurMobile(design, d, tier, finish); break;
                    case 3: XebyllMobile(design, d, tier, finish); break;
                }
            }
            else if (d.Layer == Layer.Air) Aircraft(design, d, faction, tier, finish);
            else if (d.Layer == Layer.Naval || d.Layer == Layer.Sub || d.Role == Role.Destroyer) Ship(design, d, faction, tier, mounts, finish);
            else
            {
                Ground(design, d, faction, tier, finish);
                if (mounts > 1) AuxiliaryMounts(design, d, mounts, finish);
            }
            // Walkers carry their faction armor on the independently moving torso.
            if (!d.Debris && d.Role is not (Role.Commander or Role.Walker))
            {
                switch (faction)
                {
                    case 0: GeuDesign(design, d, tier, finish); break;
                    case 1: BrigadeDesign(design, d, tier, finish); break;
                    case 2: IskurDesign(design, d, tier, finish); break;
                    case 3: XebyllDesign(design, d, tier, finish); break;
                }
            }
            if (world.FactoryLaunches && d.Factory != Branch.None) FactoryEquipment(design, d, finish);
            if (!d.Debris && !surfaceShip && d.Role is not (Role.Commander or Role.Walker))
                ModelDetails(design, d, design.Hull, finish);
            ApplyHullProfile(design);
            MeasureFixedOutlets(design);
            design.Body = Register(design.Hull, d.Role + " hull", design.Surface);
            design.Exhausts = design.Hull.Exhausts;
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

        internal bool HitModel(Unit unit, float alpha, Ray ray, float padding, out float distance, out bool nearModel)
        {
            distance = 0;
            nearModel = false;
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
            // Only check the original hull for depth ordering if the padded box was hit.
            Bounds padded = bounds;
            padded.Expand(2 * padding);
            nearModel = padded.IntersectRay(local);
            return nearModel && bounds.IntersectRay(local, out distance);
        }

        private Batch Register(Forge geometry, string name, Vector4 surface = default, int component = 0)
        {
            var batch = new Batch(geometry.Finish(name), armorMaterial, ShadowCastingMode.On, surface, component);
            batches.Add(batch);
            return batch;
        }

        private void Articulate(Design design, Forge geometry, Vector3 pivot, Motion motion, int index = 0,
            Vector3 axis = default, Vector3 tip = default, Vector3[] tips = null, int barrel = -1)
        {
            Vector3 profile = design.Profile;
            if (profile != Vector3.one)
                ApplyPartProfile(geometry, motion, profile, ref pivot, ref axis, ref tip, tips, barrel);
            if (motion == Motion.Gun) MeasureOutlet(design, geometry, index, tip, tips, Vector3.forward);
            Batch batch = Register(geometry, motion.ToString(), design.Surface, design.Parts.Count + 1);
            Gimbal gimbal = motion is Motion.Traverse or Motion.Housing or Motion.Gun or Motion.Rammer ? Gimbal.For(design, index, pivot - axis) : null;
            if (motion == Motion.Gun) gimbal.Add(axis, tip, tips, barrel);
            float travelScale = motion == Motion.Wheel ? profile.y : motion == Motion.Door ? profile.x : profile.z;
            design.Parts.Add(new Part(batch, pivot, motion, index, axis, tip, tips, barrel, gimbal, travelScale));
            design.Height = Mathf.Max(design.Height, pivot.y + batch.Bounds.max.y + .08f);
        }

        sealed class Odometer
        {
            public Odometer() { }
            public float Last = float.NegativeInfinity, Distance, Heading;
            public Vector2 Position;
            public float Speed, Pitch, Roll, Compression, Burrow;
            public Vector3 SpringVelocity;
            public Stride Stride;
            public EstuaryGait Estuary;
            public float Turn;
            public TirePose[] Tires;
        }

        readonly ConditionalWeakTable<Unit, Odometer> tracks = new ConditionalWeakTable<Unit, Odometer>();

        float Travel(Unit u, Design design, Vector2 position, float scale, float time, ref float heading, ref float movement,
            out Stride stride, out Vector2 suspension, out Odometer wheel)
        {
            wheel = null;
            suspension = default;
            stride = null;
            if (u.Def.Building || u.Def.Debris || u.Layer == Layer.Air || u.Layer == Layer.Naval ||
                u.Layer == Layer.Sub && u.Def.Layer != Layer.Amphibious)
                return 0;
            wheel = tracks.GetOrCreateValue(u);
            float elapsed = time - wheel.Last;
            float distance = Vector2.Distance(wheel.Position, position);
            bool continuous = elapsed >= 0 && elapsed <= .4f && distance <= scale + u.Def.Speed * elapsed * 2;
            if (continuous && CentralRack(u.Def))
                heading = Mathf.MoveTowardsAngle(wheel.Heading, heading, elapsed * 46);
            if (Biped(u.Def))
            {
                stride = wheel.Stride ??= new Stride();
                if (!continuous)
                    stride.Reset(u, position, heading, scale);
                else if (elapsed > 0)
                {
                    heading = Mathf.MoveTowardsAngle(wheel.Heading, heading, elapsed * (u.Role == Role.Walker ? 85 : 145));
                    stride.Advance(u, wheel, position, heading, scale, elapsed, trailClock);
                }
                else heading = wheel.Heading;
                movement = stride.Weight;
                wheel.Distance = (stride.Step - .5f) * 2 * StriderGait(u.Def.Faction).Length;
            }
            else
            {
                if (continuous && elapsed > 0 && u.Ready && u.Layer != Layer.Hover &&
                    !(u.Role == Role.Destroyer && world.Map.Height(position) < -design.Draft * scale))
                    RollChassis(design, wheel, (position - wheel.Position) / scale, heading, elapsed);
                if (!continuous || u.Launch != null || u.Layer == Layer.Hover)
                {
                    wheel.Pitch = wheel.Roll = wheel.Compression = 0;
                    wheel.SpringVelocity = default;
                }
                else if (elapsed > 0)
                {
                    SpringChassis(wheel, u.Def, design, scale, heading, movement, elapsed);
                }
                if (u.Burrowed || wheel.Burrow > 0)
                {
                    float target = u.Burrowed ? .26f : 0;
                    wheel.Burrow = !continuous ? target : Mathf.MoveTowards(wheel.Burrow, target, elapsed * (u.Burrowed ? .52f : 1.3f));
                }
                wheel.Speed = movement;
                suspension = new Vector2(wheel.Pitch, wheel.Roll);
            }
            wheel.Heading = heading;
            wheel.Position = position;
            wheel.Last = time;
            return wheel.Distance;
        }

        static float GaitPhase(Spec spec, float time, float travel)
        {
            if (!Biped(spec)) return time * 7.5f;
            Gait gait = StriderGait(spec.Faction);
            return travel * Mathf.PI / (2 * gait.Length * gait.Cadence);
        }

        // The colony walker aims a central rack, not a shoulder on the right arm.
        static bool CentralRack(Spec d) => d.Id == "1.walker4" && !string.IsNullOrEmpty(d.ClassName);
        internal static bool Biped(Spec d) => d.Role == Role.Commander || d.Role == Role.Walker && !CentralRack(d);

        private void Pose(Part part, Spec d, Unit u, Quaternion orientation, float time, float phase, float movement,
            float travel, out Vector3 pivot, out Quaternion local, Vector3 position = default, float gear = 0, Stride stride = null,
            FactoryCycle factoryCycle = default, Span<Vector2?> sights = default, Odometer drive = null)
        {
            pivot = part.Pivot;
            local = Quaternion.identity;
            if (d.Factory != Branch.None && world.FactoryLaunches)
            {
                if (u == null) factoryCycle = FactoryCycle.Preview(time);
                if (PoseFactory(part, factoryCycle, ref pivot, ref local)) return;
            }
            if (u != null && d.Building && u.Ready &&
                part.Motion is Motion.Fan or Motion.Pulse or Motion.Sweep or Motion.Beacon or Motion.Indicator)
                time = MachineryTime(u, time);
            else if (u != null && !u.Powered)
            {
                // Economy stalls disable equipment but moving chassis still need propulsion.
                if (!u.Ready || d.Building || part.Motion is not (Motion.Wheel or Motion.Drive or Motion.Auger
                    or Motion.BrigadeLeg or Motion.Stride or Motion.Shin or Motion.Foot or Motion.Flap
                    or Motion.Aileron or Motion.Rotor or Motion.Fan)) return;
            }
            if (gear >= 1 && movement == 0 && part.Motion is Motion.Aileron or Motion.Flap
                && u != null && world.AircraftGrounded(u)) return;
            float cycle = time * 7.5f;
            bool upper = (d.Role == Role.Commander || d.Role == Role.Walker)
                && part.Motion != Motion.BrigadeLeg && part.Motion != Motion.Stride && part.Motion != Motion.Shin && part.Motion != Motion.Foot;
            if (upper && u == null && Biped(d)) time = phase * StriderGait(d.Faction).Cadence;
            Quaternion torso = upper ? WaistRotation(u, orientation, time, phase, movement) : Quaternion.identity;
            if (upper)
            {
                if (u != null) position += orientation * ((Vector3.up * Hip - torso * (Vector3.up * Hip)) * ScaleOf(u));
                orientation *= torso;
            }
            switch (part.Motion)
            {
                case Motion.Traverse:
                case Motion.Housing:
                case Motion.Rammer:
                case Motion.Gun:
                    if (upper && part.Motion == Motion.Gun && !CentralRack(d) &&
                        (part.Index == 0 || d.Guns[part.Index].OffHand))
                        local = ForearmRotation(u, orientation, time, phase, movement, position, part, ref pivot);
                    else
                        PoseMount(part, d, u, orientation, time, position, ref pivot, out local, sights);
                    break;
                case Motion.BrigadeLeg:
                    PoseBrigadeLeg(part, u, movement, travel, ref pivot, ref local);
                    break;
                case Motion.Stride:
                case Motion.Shin:
                case Motion.Foot:
                    PoseStrider(part, stride, phase, movement, d.Faction, ref pivot, out local);
                    break;
                case Motion.Fan:
                    local = Quaternion.Euler(0, cycle * (part.Index > 0 ? 36 : -36), 0);
                    break;
                case Motion.Auger:
                    travel -= pivot.x * (drive?.Turn ?? 0);
                    local = Quaternion.Euler(0, 0, travel * Mathf.Rad2Deg * part.Index * 5 / part.TravelScale);
                    break;
                case Motion.Wheel:
                    local = WheelPose(part, drive, travel, ref pivot);
                    break;
                case Motion.Drive:
                    if (drive != null)
                    {
                        travel -= part.Batch.Bounds.center.x * drive.Turn;
                        // Belt shoes stay on the ground plane as the hull rocks above them.
                        pivot.y += drive.Compression;
                        local = Quaternion.Inverse(Quaternion.Euler(drive.Pitch, 0, drive.Roll));
                    }
                    float linkPitch = .10f * part.TravelScale;
                    pivot.z += linkPitch * .5f - Mathf.Repeat(travel + linkPitch * .5f, linkPitch);
                    break;
                case Motion.Pulse:
                    bool idlePump = world.FieldSupport && u != null && !d.Building && d.Faction == 3 &&
                        d.Role is Role.Shield or Role.Jammer && u.ServiceTarget == 0;
                    pivot.y += (idlePump ? .009f : .047f) * Mathf.Sin(cycle * .47f + part.Index * Mathf.PI);
                    break;
                case Motion.Aileron:
                    float angle = u != null && (u.Role == Role.Fighter || world.UsesBankedFlight(u))
                        ? -(orientation * Vector3.right).y * 18
                        : Mathf.Sin(time * 2.3f + .1f) * (6 + movement * 17);
                    local = Quaternion.AngleAxis(angle, part.Axis);
                    break;
                case Motion.Flap:
                    if (d.Layer == Layer.Sub)
                    {
                        float trim = u == null ? 12 * Mathf.Cos(time * Mathf.PI) : DivePlanePitch(u, movement);
                        local = Quaternion.Euler(trim, 0, 0);
                        break;
                    }
                    if (upper && Biped(d))
                    {
                        local = Quaternion.AngleAxis(8 * movement * Mathf.Sin(phase * StriderGait(d.Faction).Cadence), Vector3.right);
                        break;
                    }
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
                    local = RotorRotation(part, d, u, time);
                    break;
                case Motion.Sweep:
                    local = Quaternion.Euler(0, time * 42 + (u?.Id ?? 0) * 37, 0);
                    break;
                case Motion.Tool:
                    local = ToolRotation(part, u, orientation, time, upper, d);
                    if (upper && u != null && u.Power <= .01f)
                        local *= Quaternion.AngleAxis(8 * movement * Mathf.Sin(phase * StriderGait(d.Faction).Cadence), Vector3.right);
                    break;
                case Motion.Door:
                    float aperture;
                    if (u == null) aperture = .5f - .5f * Mathf.Cos(time * 1.65f);
                    else if (d.Role is Role.Silo or Role.AntiNuke)
                    {
                        // Clear the well as the first round finishes, then keep
                        // the hatch open until the last launch is clear.
                        aperture = u.Ammo > 0 ? 1 : Mathf.SmoothStep(0, 1, (u.Project - .95f) / .05f);
                        int fired = u.Mounts[0].Fired;
                        if (fired >= 0)
                        {
                            float age = (world.Tick - 1 + PoseAlpha - fired) * World.Dt;
                            aperture = Mathf.Max(aperture, Mathf.SmoothStep(1, 0, (age - .45f) / .42f));
                        }
                    }
                    else aperture = u.Project > .001f ? Mathf.Clamp01(u.Project * 7) : .13f;
                    pivot.x += part.Index * aperture * .32f * part.TravelScale;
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
            poseViewer = game.Viewer;
            bool neutral = u.Def.Debris;
            float launch = u.Launch == null ? 1 : Mathf.Clamp01((world.Tick - 1 - u.Birth + PoseAlpha) / u.Launch.Ticks);
            if (u.Launch != null) scale = Mathf.SmoothStep(u.Launch.Scale, scale, launch);
            float facing = neutral ? (u.Id * 137.5078f) % 360 : Mathf.LerpAngle(u.PrevFacing, u.Facing, PoseAlpha);
            bool strider = u.Role == Role.Commander || u.Role == Role.Walker;
            if (strider) facing = StriderFacing(u, facing);
            Vector2 velocity = Vector2.Lerp(u.PrevVelocity, u.Velocity, PoseAlpha);
            float movement = neutral ? 0 : Mathf.Clamp01(velocity.magnitude / Mathf.Max(.1f, u.Def.Speed));
            float travel = Travel(u, design, p, scale, time, ref facing, ref movement,
                out Stride stride, out Vector2 suspension, out Odometer drive);
            time += u.Id * .1564f;
            float phase = GaitPhase(u.Def, time, travel);
            Gait gait = StriderGait(u.Def.Faction);
            float yaw = facing;
            float pitch = suspension.x, roll = suspension.y, y = neutral || u.Def.Building ? u.Y : Mathf.Lerp(u.PrevHeight, u.Y, PoseAlpha);
            if (u.Launch == null && !neutral && !u.Def.Building &&
                (u.Layer is Layer.Land or Layer.Amphibious || stride != null))
                y = world.Map.Height(p);
            if (u.Launch == null && CentralRack(u.Def) && u.Layer == Layer.Sub && y < 0)
                y = Mathf.Min(y, Mathf.Max(world.Map.Height(p) + .2f, -design.Height * scale - .31f));
            float gear = 0;
            if (u.Layer == Layer.Air)
                gear = PoseAircraft(u, time, scale, ref y, ref movement, out pitch, out roll);
            else if (!u.Def.Building && (u.Def.Layer is Layer.Naval or Layer.Sub || u.Role == Role.Destroyer))
                PoseVessel(u, design, p, scale, time, movement, launch, ref y, ref pitch, ref roll);
            else if (u.Def.Layer == Layer.Hover)
            {
                if (u.Ready) y += .13f * scale + Mathf.Sin(phase * .25f) * .016f * scale;
                pitch = movement * 4;
            }
            else if (stride != null)
            {
                StrideBody(gait, phase, movement, scale, out float rise, out float sway);
                y += rise;
                roll += sway;
            }

            if (drive != null && u.Launch == null && y > .02f)
                y -= drive.Compression * scale;
            if (u.Launch != null) DepartureAttitude(u, launch, ref y, ref pitch, ref roll, ref gear);
            var position = V(p.x, y, p.y);
            Quaternion orientation = Quaternion.Euler(pitch, yaw, roll);
            if (u.Launch == null && !neutral && !u.Def.Building && (u.Layer == Layer.Land || u.Layer == Layer.Amphibious)
                && y > .02f)
            {
                var slope = SurfaceTilt(p, Mathf.Max(.42f, scale * .65f));
                orientation = (strider ? Quaternion.RotateTowards(Quaternion.identity, slope, 11) : slope) * orientation;
            }
            if (u.Launch == null && u.Layer == Layer.Hover && u.Ready)
            {
                Quaternion slope = SurfaceTilt(p, scale * .75f, true);
                orientation = Quaternion.RotateTowards(Quaternion.identity, slope, 14) * orientation;
            }
            if (u.Role == Role.Scout && u.Def.Faction == 3 && tracks.TryGetValue(u, out var wheel))
                position -= orientation * (Vector3.up * (wheel.Burrow * scale));
            if (u.Launch != null) LeaveDeck(u, launch, ref position, ref orientation);
            if (gear > 0) SettleAircraft(u, p, scale, gear, ref position, ref orientation);
            if (!neutral) ReactToFire(u, scale, ref position, ref orientation);
            if (stride != null)
            {
                // Transfer weight over the planted leg without moving either ground contact.
                float shift = Mathf.Cos(phase * gait.Cadence) * movement * scale * (u.Role == Role.Walker ? .087f : .055f);
                position += orientation * (Vector3.right * shift);
                stride.Solve(game, u, scale, orientation, ref position);
            }
            else if (CentralRack(u.Def)) PoseEstuary(game, u, scale, orientation, ref position, ref movement);
            if (selectionPoses.ContainsKey(u.Id)) selectionPoses[u.Id] = new UnityEngine.Pose(position, orientation);
            Vector3 size = Vector3.one * scale;
            Color livery = neutral ? Color.white : game.Team(u.Owner);
            if (!neutral)
            {
                float load = u.Power > 0 || u.ServiceTarget != 0 || u.Project > 0 || u.Queue.Count > 0 || u.Enhancing != Enhancement.None ? 1 : movement;
                livery.a = Mathf.Clamp01(load);
            }
            float progress = Mathf.Clamp01(u.Progress);
            if (u.Cloaked) alpha *= .60f;
            var state = new Vector4(alpha, position.y + design.Height * scale * Mathf.Lerp(.10f, 1, progress), progress,
                u.Off ? .15f : u.Powered ? 1 : .57f);
            float diameterPixels = scale * cam.pixelHeight / cam.orthographicSize;
            bool small = diameterPixels < 27;
            bool close = !neutral && u.Ready && cam.orthographicSize < 59;
            Vector4 bodyPulse = default;
            foreach (var outlet in design.Fixed)
            {
                AttachWeapon(u, outlet.Slot, position, orientation, scale, outlet.Tips[0], outlet.Tips, outlet.Direction);
                if (!close) continue;
                Vector4 pulse = Respond(u, outlet.Slot, -1, outlet.Tips[0], outlet.Tips, outlet.Direction,
                    position, orientation, scale);
                if (Mathf.Abs(pulse.w) > Mathf.Abs(bodyPulse.w)) bodyPulse = pulse;
            }
            design.Body.Add(cam, Matrix4x4.TRS(position, orientation, size), livery, state, small, bodyPulse, u.Id,
                medium: diameterPixels < 84);
            if (world.FieldSupport && u.Layer == Layer.Air && u.Cargo.Count > 0)
                DrawSling(game, cam, u, position, orientation, scale, alpha, small);
            if (gear > 0 && !small && !design.Skids) DrawGear(cam, u.Def, position, orientation, size, livery, state, gear);
            HullPose last = close && !small && !u.Def.Building
                ? RememberPose(u.Id, design, orientation, position.y, gear) : null;
            FactoryCycle cycle = default;
            if (u.Def.Factory != Branch.None && world.FactoryLaunches && u.Ready)
            {
                cycle = ProductionCycle(u);
                var deck = new UnityEngine.Pose(position, orientation);
                if (!u.Def.Building && u.DoorOpenUntil >= world.Tick) deckPoses[u.Id] = deck;
                if (cycle.Product != null) DrawFactoryProject(cam, u, deck, cycle, livery, alpha);
            }
            int index = 0;
            // A traverse and its sliding barrels all use one solution. Keep it local
            // to this hull draw so another view, time or pose cannot reuse it.
            Span<Vector2?> sights = stackalloc Vector2?[6];
            sights.Clear();
            float nearestTool = float.PositiveInfinity;
            foreach (Part part in design.Parts)
            {
                Pose(part, u.Def, u, orientation, time, phase, movement, travel,
                    out Vector3 pivot, out Quaternion local, position, gear, stride, cycle, sights, drive);
                if (last != null) last.Parts[index++] = new UnityEngine.Pose(pivot, local);
                Vector3 localPosition = position + orientation * (pivot * scale);
                Quaternion rotation = orientation * local;
                Vector4 pulse = close && part.Motion == Motion.Gun
                    ? Respond(u, part.Index, part.Barrel, part.Tip, part.Tips, Vector3.forward, localPosition, rotation, scale)
                    : default;
                part.Batch.Add(cam, Matrix4x4.TRS(localPosition, rotation, size), livery, state, small, pulse, u.Id);
                if (part.Motion == Motion.Torso && u.Role == Role.Commander)
                    AttachCommanderUpgrades(u, part, localPosition, rotation, scale, close);
                if (part.Motion == Motion.Fabricator && cycle.Work > 0)
                    Attach(u.Id, part.Index < 0 ? LeftWelder : RightWelder, localPosition, rotation, scale, part.Tip, Vector3.forward);
                if (part.Motion == Motion.Tool)
                {
                    var tip = localPosition + rotation * (part.Tip * scale);
                    Unit target = ToolTarget(u);
                    float distance = target == null ? 0 : (target.Pos - P(tip.x, tip.z)).sqrMagnitude;
                    if (distance < nearestTool)
                    {
                        nearestTool = distance;
                        outlets[(u.Id, -1)] = new Outlet(-1, tip, rotation * Vector3.forward);
                    }
                }
                if (part.Motion == Motion.Pulse && part.Tip != Vector3.zero)
                    Attach(u.Id, -1, localPosition, rotation, scale, part.Tip, Vector3.up);
                if (part.Motion == Motion.Gun && FiredBarrel(u, part))
                    AttachWeapon(u, part.Index, localPosition, rotation, scale, part.Tip, part.Tips, Vector3.forward, part.Barrel);
            }

            if (!neutral && trailVisibility > 0 && !u.Def.Building && u.Ready)
            {
                // Counter-rotating belts throw dirt during a stationary turn as well.
                float effort = movement;
                if (design.Contact.Kind == Plume.Tread)
                {
                    float pivotSpeed = Mathf.Abs(Mathf.DeltaAngle(u.PrevFacing, u.Facing)) * Mathf.Deg2Rad *
                        design.Contact.Axle * scale / World.Dt;
                    effort = Mathf.Max(effort, Mathf.Clamp01(pivotSpeed / Mathf.Max(.1f, u.Def.Speed)));
                }
                if (stride != null || effort >= .02f)
                    Trail(game, cam, u, design, u.Launch == null && u.Layer != Layer.Air ? V(p.x, y, p.y) : position,
                        orientation, yaw, scale, effort, alpha, stride);
            }
            if (groundShadow != null && u.Def.Layer != Layer.Naval && u.Def.Layer != Layer.Sub)
                DrawContact(cam, u, design, p, scale, yaw, alpha);
        }

        Quaternion SurfaceTilt(Vector2 p, float radius, bool aboveWater = false)
        {
            var field = world.Map;
            float Height(Vector2 point) => aboveWater ? Mathf.Max(0, field.Height(point)) : field.Height(point);
            float dx = Height(p + P(radius, 0)) - Height(p - P(radius, 0));
            float dz = Height(p + P(0, radius)) - Height(p - P(0, radius));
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

            // The outer tracks of a wide chassis can be several metres above or below its centre.
            float weight = Mathf.InverseLerp(1.7f, 3.5f, scale) * (1 - Mathf.InverseLerp(36, 66, cam.orthographicSize));
            if (weight <= 0 || gap > 1 || !(design.Contact.Kind is Plume.Tread or Plume.Tire)) return;
            var bearing = Quaternion.Euler(0, yaw, 0);
            contact.x *= weight * .87f;
            size = V(design.Contact.Belt * 1.8f, 1, design.Length * .91f) * scale;
            for (int side = -1; side <= 1; side += 2)
            for (int end = -1; end <= 1; end += 2)
            {
                Vector3 offset = bearing * V(side * design.Contact.Axle, 0, end * design.Length * .39f) * scale;
                Vector2 foot = p + P(offset.x, offset.z);
                Vector3 center = V(foot.x, field.Height(foot) + .064f, foot.y);
                groundShadow.Add(cam, Matrix4x4.TRS(center, SurfaceTilt(foot, .6f) * bearing, size), Vector4.zero, contact);
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            DisposeTrails();
            DisposePortraits();
            DisposeFlightBodies();
            foreach (Batch batch in batches) batch.Dispose();
            batches.Clear();
            designs.Clear();
            UnityEngine.Object.Destroy(armorMaterial);
            if (shadowMaterial != null) UnityEngine.Object.Destroy(shadowMaterial);
        }
    }
}
