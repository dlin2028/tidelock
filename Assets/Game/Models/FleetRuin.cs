using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        readonly Batch brokenPlate;

        sealed class HullPose
        {
            public Design Design;
            public int Tick;
            public Quaternion Rotation;
            public float Y, Gear;
            public UnityEngine.Pose[] Parts;
        }

        readonly Dictionary<int, HullPose> poses = new();
        readonly ConditionalWeakTable<Ruin, HullPose> wreckPoses = new();
        readonly List<int> expiredPoses = new();
        int sweepTick;

        HullPose RememberPose(int id, Design design, Quaternion rotation, float y, float gear)
        {
            if (!poses.TryGetValue(id, out var pose) || pose.Design != design)
            {
                pose = new HullPose { Design = design, Parts = new UnityEngine.Pose[design.Parts.Count] };
                poses[id] = pose;
            }
            pose.Tick = world.Tick;
            pose.Y = y;
            pose.Rotation = rotation;
            pose.Gear = gear;
            return pose;
        }

        void ExpirePoses()
        {
            if (world.Tick < sweepTick) return;
            sweepTick = world.Tick + 10;
            expiredPoses.Clear();
            foreach (var entry in poses)
                if (entry.Value.Tick + 6 < world.Tick) expiredPoses.Add(entry.Key);
            foreach (int id in expiredPoses) poses.Remove(id);
        }

        HullPose LastPose(Ruin ruin, Design design)
        {
            if (design.KeepWreckPose && wreckPoses.TryGetValue(ruin, out var last)) return last;
            if (!poses.TryGetValue(ruin.Id, out last) || last.Design != design || last.Tick + 2 < ruin.Tick)
                return null;
            // The short-lived animation cache expires well before a ship finishes sinking.
            if (design.KeepWreckPose) wreckPoses.Add(ruin, last);
            return last;
        }

        static void BlendJoint(HullPose last, int index, float weight, ref Vector3 pivot, ref Quaternion tilt)
        {
            var prior = last.Parts[index];
            pivot = Vector3.Lerp(pivot, prior.position, weight);
            tilt = Quaternion.Slerp(tilt, prior.rotation, weight);
        }

        Batch MakeBrokenPlate()
        {
            var b = new Forge();
            b.Hull(Wedge, 0, 0, .146f, .25f, -.035f, .023f, Steel, OldSteel);
            b.Box(0, -.072f, .12f, .034f, .016f, .044f, Rust);
            b.Tube(V(-.11f, .025f, -.212f), V(.08f, .041f, .093f), .022f, .018f, Steel, 6);
            b.Tube(V(.08f, .041f, .093f), V(.167f, .103f, .132f), .018f, .016f, Steel, 6);
            return Register(b, "Broken cladding");
        }

        void DrawBreakingHulls(Game game, Camera cam, float detail)
        {
            float time = game.VisualTime;
            for (int i = world.Flashes.Count - 1; i >= 0; i--)
            {
                Flash flash = world.Flashes[i];
                float elapsed = time - flash.Tick * World.Dt;
                if (elapsed >= 1) break;
                if (flash.Kind != "shatter" || flash.Ruin == null) continue;
                float t = elapsed / (.55f + .45f * flash.Ruin.Weight);
                if (t >= 1) continue;
                float fade = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.26f, 1, t));
                DrawRuin(game, cam, flash.Ruin, null, Mathf.Lerp(.55f, 1, detail) * (1 - fade), time, fade);
            }
        }

        void DrawRuin(Game game, Camera cam, Ruin r, Unit wreck, float alpha, float time, float breakup = 0)
        {
            int viewer = game.Viewer;
            float age = Mathf.Max(0, time - r.Tick * World.Dt);
            Vector3 center = r.Center(age);
            float scale = r.Radius * (r.Def.Role == Role.Commander ? Fleet.CommanderScale : 1);
            if (!InsideView(center, scale * 3)) return;
            Vector2 point = P(center.x, center.z);
            if (age < r.Settle)
            {
                if (!world.Allies(viewer, r.Owner) && !world.Lit(viewer, point)) return;
            }
            else if (wreck == null ? !world.Lit(viewer, point) : world.Seen(viewer, wreck) != Visibility.Visible) return;

            float build = Mathf.Clamp01(r.Progress);
            float completion = (wreck == null ? r.IntegrityAtBreak : Mathf.Clamp01(wreck.HP / wreck.MaxHP)) * build;
            float t = Mathf.InverseLerp(r.Drop, r.Settle, age);
            float sink = r.SinkFraction(age);
            float side = (r.Id & 1) == 0 ? -1 : 1;
            float seed = ((r.Id * 137) & 255) / 255f;
            float heat = 1 - Mathf.SmoothStep(0, 1, Mathf.Max(0, age - r.Drop) / (3.2f + r.Radius * 1.3f));
            scale *= Mathf.Lerp(1, Mathf.Lerp(.46f, 1, Mathf.Sqrt(completion)), t);
            float diameter = scale * cam.pixelHeight / cam.orthographicSize;
            if (diameter < 1.5f) return;

            Design design = GetDesign(r.Def, r.Id);
            bool mech = Biped(r.Def);
            bool falling = r.Drop > 0;
            bool airframe = r.Def.Layer == Layer.Air;
            float blend = 1 - Mathf.SmoothStep(0, 1, age / (mech ? .32f : .42f));
            HullPose last = blend > 0 || design.KeepWreckPose ? LastPose(r, design) : null;
            float yaw = r.Facing, pitch = 0, roll = 0, crush = 1;
            float fold = Mathf.SmoothStep(0, 1, t * 1.45f);
            if (airframe)
            {
                float impact = Mathf.Max(0, age - r.Drop);
                float arrest = Mathf.SmoothStep(0, 1, impact / (.17f + .17f * r.Weight));
                float fall = falling ? Mathf.Clamp01(age / r.Drop) : 0;
                if (falling)
                {
                    float down = Mathf.Lerp(-r.VerticalSpeed, 2 * (r.Start.y - r.Impact.y) / r.Drop + r.VerticalSpeed, fall);
                    float dive = Mathf.Atan2(down, Mathf.Max(2, r.Velocity.magnitude)) * Mathf.Rad2Deg;
                    pitch = Mathf.Clamp(dive, -19, 72) * Mathf.SmoothStep(.24f, 1, fall * 1.65f);
                    roll = side * ((28 + 43 * seed) * fall * fall + 9 * Mathf.Sin(fall * 4.6f));
                    yaw += side * (5 + seed * 7) * fall * fall;
                }
                pitch = Mathf.Lerp(pitch, 3, arrest);
                roll = Mathf.Lerp(roll, side * (4 + 4 * seed), arrest);
                yaw += side * (8 + seed * 19) * fold;
                crush -= .25f * arrest;
                if (!r.Sinks)
                {
                    float nose = design.Length * Mathf.Abs(Mathf.Sin(pitch * Mathf.Deg2Rad));
                    float wing = design.Width * Mathf.Abs(Mathf.Sin(roll * Mathf.Deg2Rad)) * Mathf.Cos(pitch * Mathf.Deg2Rad);
                    float support = Mathf.Max(.14f, Mathf.Max(nose, wing));
                    float rebound = falling ? .11f * Mathf.Sin(Mathf.PI * Mathf.InverseLerp(.16f, .53f, impact)) : 0;
                    center.y += scale * (support * (falling ? fall * fall * fall : arrest) + rebound);
                }
            }
            else if (r.Sinks && !mech && !r.Def.Building)
            {
                if (design.Vessel)
                {
                    // Carry the visible draft (including a dive in progress) into the descent.
                    float afloat = last?.Y ?? Mathf.Min(r.Start.y, -design.Draft * r.Radius);
                    center.y = Mathf.Max(world.Map.Height(point), Mathf.Lerp(afloat, r.Land.y, sink));
                }
                bool submerged = r.Start.y < -.35f;
                float list = Mathf.SmoothStep(0, 1, t * 1.97f);
                float bottom = Mathf.SmoothStep(0, 1, (sink - .6f) / .4f);
                float trim = (r.Id & 2) == 0 ? 1 : -1;
                float angle = submerged ? 8 : 15 + 12 * seed;
                pitch = trim * list * Mathf.Lerp(angle, 1, bottom);
                roll = side * list * Mathf.Lerp(submerged ? 17 : 27 + 23 * seed, 14, bottom);
                yaw += side * (4 + 6 * seed) * fold;
                center.y += .11f * scale * bottom;
            }
            else if (r.Def.Building)
            {
                float buckle = Mathf.SmoothStep(0, 1, t * 1.16f);
                crush -= .67f * buckle;
                roll = side * (6 + 10 * seed) * buckle;
                pitch = 5 * buckle;
                center.y -= scale * .032f * buckle;
            }
            else if (!mech)
            {
                float speed = Mathf.Clamp01(r.Velocity.magnitude / Mathf.Max(.1f, r.Def.Speed));
                float jolt = Mathf.Sin(Mathf.PI * Mathf.Min(1, t * 3));
                float rebound = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(.33f, .71f, t));
                pitch = (3 + 6 * speed) * jolt - 3 * rebound + 2 * fold;
                roll = side * ((3 + 3 * seed) * fold + 3 * jolt);
                yaw += side * (6 + 17 * seed) * speed * fold;
                crush -= .16f * fold;
                if (r.Def.Layer == Layer.Hover && !r.Def.Pontoons) center.y += scale * .13f * (1 - fold) * (last == null ? 1 : 1 - blend);
            }

            float contact = r.Sinks ? Mathf.SmoothStep(0, 1, (sink - .78f) / .22f)
                : falling ? Mathf.SmoothStep(0, 1, (age - r.Drop) * 5) : 1;
            Quaternion slope = Quaternion.identity;
            if (!r.Def.Building && contact > 0)
                slope = Quaternion.Slerp(Quaternion.identity, SurfaceTilt(point, Mathf.Max(.42f, scale * .65f)), contact);
            Quaternion facing = slope * Quaternion.Euler(pitch, yaw, roll);
            if (last != null && blend > 0)
            {
                facing = Quaternion.Slerp(facing, last.Rotation, blend);
                if (!design.Vessel || !r.Sinks) center.y += (last.Y - r.Start.y) * blend;
            }
            crush *= 1 - .76f * breakup;
            Matrix4x4 frame = Matrix4x4.TRS(center, facing, V(scale, scale * crush, scale));
            float height = mech ? Mathf.Lerp(design.Height, 1.14f, fold) : design.Height * crush;
            float cut = center.y + scale * height * Mathf.Lerp(.05f, 1, Mathf.Sqrt(completion));
            float burn = Mathf.SmoothStep(0, 1, (age - r.Drop) / .68f);
            Vector4 livery = Color.Lerp(r.Owner < 0 ? Color.gray : game.Team(r.Owner), new Color(.19f, .15f, .12f), burn);
            livery.w = burn;
            Vector4 state = new Vector4(alpha, cut, completion, -.125f - heat * (1 - sink));
            bool small = diameter < 31;
            if (mech)
            {
                point = DrawFallenStrider(cam, design, frame, r.Def.Faction, t, side, seed, livery, state, small, last, blend, r.Id);
            }
            else
            {
                design.Body.Add(cam, frame, livery, state, small, unitId: r.Id);
                if (last != null && blend > 0 && last.Gear > 0 && !small && !design.Skids)
                    DrawGear(cam, r.Def, center, facing, Vector3.one * scale, livery, state, last.Gear * blend);
                if (diameter >= 7)
                    for (int i = 0; i < design.Parts.Count; i++)
                    {
                        Part part = design.Parts[i];
                        if (small && (part.Motion == Motion.Fan || part.Motion == Motion.Drive)) continue;
                        Matrix4x4 local = DamagedPart(r, part, side, r.Def.Building ? t : fold, seed, last, i, blend);
                        part.Batch.Add(cam, frame * local, livery, state, small, unitId: r.Id);
                    }
            }
            if (wreck != null && groundShadow != null && !r.Sinks && age >= r.Drop)
                DrawContact(cam, wreck, design, point, scale, yaw, alpha);
            if (!r.Sinks && diameter > 16 && t > 0 && build > .45f)
                ScatterPlates(cam, r, scale, t, seed, livery, state);
        }

        static Vector2 DrawFallenStrider(Camera cam, Design design, Matrix4x4 frame, int faction, float t,
            float side, float seed, Vector4 livery, Vector4 state, bool small, HullPose last, float blend, int unitId)
        {
            float bend = KneeOffset(faction);
            float direction = -Mathf.Sign(bend);
            float buckle = Mathf.SmoothStep(0, 1, t * 2.9f);
            float hit = Mathf.Clamp01(t / .74f);
            float recoil = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(.74f, .95f, t));
            float tip = hit * hit - .055f * recoil;
            float squat = (.29f + .14f * seed) * buckle - .1f * tip;
            float half = LegHalf - squat * .5f;
            float reach = Mathf.Sign(bend) * Mathf.Sqrt(LegHalf * LegHalf + bend * bend - half * half);
            float knee = (Mathf.Atan2(reach, half) - Mathf.Atan2(bend, LegHalf)) * Mathf.Rad2Deg;
            float footAngle = direction * 23 * tip;
            float footHeight = Ankle + (direction > 0 ? .13f : .086f) * tip;
            Vector3 ankle = V(0, footHeight, -direction * .17f * tip * tip);
            Quaternion legs = Quaternion.AngleAxis(direction * 77 * tip, Vector3.right);
            Vector3 hip = ankle + legs * V(0, 2 * half, 0);
            Quaternion torso = Quaternion.Euler(direction * (77 * tip + 4 * buckle), side * seed * 12 * tip, side * 5 * tip);
            design.Body.Add(cam, frame * Matrix4x4.TRS(hip - legs * (Vector3.up * Hip), legs, Vector3.one), livery, state, small, unitId: unitId);

            for (int i = 0; i < design.Parts.Count; i++)
            {
                Part part = design.Parts[i];
                Vector3 pivot = part.Pivot;
                Quaternion tilt;
                if (part.Motion == Motion.Foot)
                {
                    pivot = ankle + Vector3.right * pivot.x;
                    tilt = Quaternion.AngleAxis(footAngle, Vector3.right);
                }
                else if (part.Motion == Motion.Shin)
                {
                    pivot = ankle + legs * V(pivot.x, half, reach);
                    tilt = legs * Quaternion.AngleAxis(knee, Vector3.right);
                }
                else if (part.Motion == Motion.Stride)
                {
                    pivot = hip + Vector3.right * pivot.x;
                    tilt = legs * Quaternion.AngleAxis(-knee, Vector3.right);
                }
                else
                {
                    pivot = hip + torso * (pivot - Vector3.up * Hip);
                    tilt = torso;
                    if (part.Motion == Motion.Tool || part.Motion == Motion.Flap || part.Motion == Motion.Gun && part.Index == 0)
                    {
                        float outward = Mathf.Sign(part.Pivot.x);
                        float spread = 4 + (34 + 24 * seed + 11 * side * outward) * tip;
                        float droop = Mathf.Lerp(13 + 28 * buckle, direction > 0 ? 1 : 22, tip);
                        tilt = Quaternion.Euler(droop, spread * outward, side * 7 * tip);
                    }
                }
                if (last != null) BlendJoint(last, i, blend, ref pivot, ref tilt);
                part.Batch.Add(cam, frame * Matrix4x4.TRS(pivot, tilt, Vector3.one), livery, state, small, unitId: unitId);
            }
            Vector3 contact = frame.MultiplyPoint3x4(Vector3.forward * hip.z);
            return P(contact.x, contact.z);
        }

        static Matrix4x4 DamagedPart(Ruin ruin, Part part, float side, float fold, float seed,
            HullPose last, int index, float blend)
        {
            Vector3 pivot = part.Pivot;
            Quaternion rotation = Quaternion.identity;
            if (part.Gimbal != null)
            {
                if (last != null)
                {
                    var held = last.Parts[index];
                    pivot = held.position;
                    rotation = held.rotation;
                }
                else if (part.Index < ruin.MountAngles.Length)
                {
                    Vector2 aim = ruin.MountAngles[part.Index];
                    AimCarriage(part, aim.x, aim.y, ref pivot, out rotation);
                }
            }
            else if (!ruin.Def.Building)
            {
                if (part.Motion == Motion.Aileron) rotation = Quaternion.AngleAxis(side * 31 * fold, part.Axis);
                else if (part.Motion == Motion.Tool || part.Motion == Motion.Flap) rotation = Quaternion.Euler(18 * fold, 0, 0);
                else if (part.Motion == Motion.Sweep || part.Motion == Motion.Beacon)
                    rotation = Quaternion.Euler(15 * fold, seed * 270 * fold, side * 21 * fold);
                if (last != null && blend > 0) BlendJoint(last, index, blend, ref pivot, ref rotation);
            }
            return ruin.Def.Building ? BrokenPart(part, side, fold, seed, pivot, rotation)
                : Matrix4x4.TRS(pivot, rotation, Vector3.one);
        }

        static Matrix4x4 BrokenPart(Part part, float side, float t, float seed, Vector3 pivot, Quaternion rotation)
        {
            if (part.Motion == Motion.Wheel || part.Motion == Motion.Drive || t <= 0)
                return Matrix4x4.TRS(pivot, rotation, Vector3.one);
            bool mount = part.Gimbal != null;
            bool loose = mount || part.Motion == Motion.Sweep || part.Motion == Motion.Beacon || part.Motion == Motion.Rotor;
            Vector3 hinge = mount ? pivot - part.Gimbal.Root : Vector3.zero;
            pivot -= hinge;
            float sign = Mathf.Abs(pivot.x) > .14f ? Mathf.Sign(pivot.x) : side;
            float slide = 1 - (1 - t) * (1 - t);
            float lift = loose ? .27f + .56f * seed : .15f;
            pivot.y = Mathf.Lerp(pivot.y, .135f, t * t) + 4 * lift * t * (1 - t);
            pivot.x += sign * slide * (loose ? .61f + seed * .19f : .22f);
            pivot.z -= slide * (.21f + .22f * seed);
            Quaternion tilt = Quaternion.Euler(t * (loose ? 8 : 21), sign * slide * (52 + 36 * seed), sign * t * (loose ? 117 : 42));
            return Matrix4x4.TRS(pivot + tilt * hinge, tilt * rotation, Vector3.one);
        }

        void ScatterPlates(Camera cam, Ruin ruin, float scale, float t, float seed, Vector4 livery, Vector4 state)
        {
            int count = ruin.Radius > 3 ? 8 : 4;
            for (int i = 0; i < count; i++)
            {
                float weight = Mathf.Repeat(seed + .38197f * i, 1);
                float f = Mathf.Clamp01(t * (1.02f + weight * .45f));
                float angle = 2.39996f * i + seed * 6.28f;
                float distance = (.88f + .56f * weight) * (1 - (1 - f) * (1 - f)) * scale;
                Vector3 position = Vector3.Lerp(ruin.Impact, ruin.Land, f) + SceneryDirection(angle) * distance;
                float ground = world.Map.Height(P(position.x, position.z));
                float arc = 4 * f * (1 - f) * (.55f + .64f * weight);
                position.y = Mathf.Lerp(ruin.Impact.y, ground, f) + scale * (.044f + .34f * (1 - f) + arc);
                Quaternion spin = Quaternion.Euler(369 * f, angle * Mathf.Rad2Deg, (365 + 12 * weight) * f);
                brokenPlate.Add(cam, Matrix4x4.TRS(position, spin, Vector3.one * (scale * (.43f + weight * .56f))), livery, state);
            }
        }
    }
}
