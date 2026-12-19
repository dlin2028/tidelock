using System.Runtime.CompilerServices;
using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        Batch sling, shackle;
        readonly ConditionalWeakTable<Unit, Suspension> suspensions = new();

        // Only the rig reacts to acceleration. A suspended load does not bank rigidly with the aircraft.
        sealed class Suspension
        {
            public Suspension() { }
            float last = float.NegativeInfinity;
            Vector2 velocity;
            public Vector2 Offset, Swing;
            public Stride Legs;

            public void Follow(Vector2 station, Vector2 acceleration, float time, bool lowering)
            {
                float dt = time - last;
                last = time;
                if (dt < 0 || dt > .35f)
                {
                    Offset = station;
                    Swing = velocity = default;
                    return;
                }
                // Keep the remaining lines over their original stations during staggered release.
                if (!lowering) Offset = Vector2.Lerp(Offset, station, 1 - Mathf.Exp(-5 * dt));
                // Damped pendulum, substepped for fast-forward playback.
                while (dt > 0)
                {
                    float h = Mathf.Min(dt, .025f);
                    velocity -= (Swing * 22 + velocity * 4 + acceleration) * h;
                    Swing = Vector2.ClampMagnitude(Swing + velocity * h, .42f);
                    dt -= h;
                }
            }
        }

        // A stroke starts with the hooks stowed. Pay out the lines, take up slack,
        // then lift clear before drawing the vehicle in beneath its suspension point.
        readonly struct SlingPose
        {
            public readonly Vector3 Position;
            public readonly Quaternion Rotation;
            public readonly float Extension, Rise;
            readonly Vector3 origin, mount, grip;
            readonly Quaternion aircraft;
            readonly float span;

            public SlingPose(Vector3 origin, Quaternion aircraft, float span, Vector2 station, Vector2 swing,
                Design load, float size, Vector3 site, Quaternion rest, float stroke)
            {
                this.origin = origin;
                this.aircraft = aircraft;
                this.span = span;
                Rise = Mathf.SmoothStep(0, 1, (stroke - .28f) / .72f);
                float gather = Mathf.SmoothStep(0, 1, (stroke - .39f) / .58f);
                Extension = Mathf.SmoothStep(0, 1, stroke / .24f);
                mount = V(station.x, 0, station.y);
                var body = load.Body.Bounds;
                grip = V(Mathf.Min(.49f, body.extents.x * .85f), body.center.y + .42f * body.extents.y,
                    Mathf.Min(.48f, body.extents.z * .68f)) * size;

                float drop = size * load.Height + .68f * span + .22f;
                var yaw = Quaternion.Euler(0, aircraft.eulerAngles.y, 0);
                Vector3 line = V(swing.x, -1, swing.y).normalized;
                var hanging = origin + yaw * mount + line * drop;
                Position = Vector3.Lerp(site, hanging, gather);
                Position.y = Mathf.Lerp(site.y, hanging.y, Rise);
                var lean = Quaternion.FromToRotation(Vector3.down, line);
                Rotation = Quaternion.Slerp(rest, Quaternion.Slerp(Quaternion.identity, lean, .37f) * yaw, gather);
            }

            public void Cable(int corner, Vector3 position, out Vector3 hook, out Quaternion rotation, out float length)
            {
                int side = (corner & 1) == 0 ? -1 : 1, end = corner < 2 ? -1 : 1;
                var winch = V(Mathf.Clamp(mount.x * .24f, -.10f * span, .10f * span), -.12f * span,
                    Mathf.Clamp(mount.z * .52f, -.43f * span, .43f * span));
                // The rotating head keeps the four leads from crossing when the vehicle turns.
                Vector3 anchor = origin + aircraft * winch + Rotation * V(side * .085f * span, 0, end * .18f * span);
                Vector3 fitting = position + Rotation * V(side * grip.x, grip.y, end * grip.z);
                hook = Vector3.Lerp(anchor, fitting, Extension);
                length = Vector3.Distance(anchor, hook);
                rotation = Quaternion.FromToRotation(Vector3.up, anchor - fitting);
            }
        }

        void Rigging()
        {
            if (sling != null) return;
            var line = new Forge();
            line.Tube(Vector3.zero, Vector3.up, .016f, .016f, Steel, 6);
            sling = Register(line, "Hoist cable");
            var hook = new Forge();
            hook.Box(0, 0, .058f, .047f, -.054f, .06f, Dark);
            hook.Box(0, 0, .061f, .05f, .011f, .048f, Warning);
            hook.Tube(V(0, .06f, 0), V(0, .133f, 0), .045f, .023f, Steel, 8);
            shackle = Register(hook, "Sling shackle");
        }

        void DrawSlungWalker(Camera camera, Unit passenger, Design design, Matrix4x4 frame, Color tint,
            Vector4 state, Stride legs, float rise)
        {
            // Let the knees flex and toes hang, then return both soles to the landing attitude.
            float rail = LegRail(passenger.Role);
            float bend = KneeOffset(passenger.Def.Faction);
            void Suspend(ref Leg leg, float side)
            {
                leg.Foot = V(side * rail, Ankle + .11f * rise, (-.16f + side * .08f) * rise);
                leg.Sole = Quaternion.Euler(16 * rise, 0, 0);
                leg.Bend(side * rail, bend);
            }
            Suspend(ref legs.Left, -1);
            Suspend(ref legs.Right, 1);
            design.Body.Add(camera, frame, tint, state, unitId: passenger.Id);
            foreach (var part in design.Parts)
            {
                Pose(part, passenger.Def, null, Quaternion.identity, 0, 0, 0, 0, out var pivot, out var local, stride: legs);
                part.Batch.Add(camera, frame * Matrix4x4.TRS(pivot, local, Vector3.one), tint, state, unitId: passenger.Id);
            }
        }

        void DrawSling(Game game, Camera camera, Unit lift, Vector3 origin, Quaternion rotation,
            float scale, float alpha, bool small)
        {
            Rigging();
            var layout = new SlingLayout(world, lift);
            Vector2 acceleration = Vector2.ClampMagnitude((lift.Velocity - lift.PrevVelocity) / World.Dt, 9);
            float tick = world.Tick - 1 + PoseAlpha;
            for (int i = 0; i < lift.Cargo.Count; i++)
            {
                Unit passenger = world.Get(lift.Cargo[i]);
                if (passenger == null || passenger.Carrier != lift.Id) continue;
                Design design = GetDesign(passenger.Def, passenger.Id);
                float size = ScaleOf(passenger);
                var suspension = suspensions.GetOrCreateValue(passenger);
                var hoist = passenger.Hoist;
                suspension.Follow(layout.Station(i), acceleration, tick * World.Dt, hoist?.Lowering == true);
                var site = Vector3.zero;
                var rest = Quaternion.identity;
                float floats = 0;
                if (hoist != null)
                {
                    Vector2 p = hoist.Site;
                    float ground = world.Map.Height(p);
                    bool hover = passenger.Layer == Layer.Hover;
                    float liftHeight = passenger.Def.Pontoons ? 0 : .35f + size * .13f;
                    site = V(p.x, hover ? Mathf.Max(0, ground) + liftHeight : ground, p.y);
                    if (passenger.Def.Pontoons)
                    {
                        site.y = Mathf.Max(ground, -design.Draft * size);
                        floats = FloatExtension(p, ground, size);
                    }
                    var slope = ground > .02f || hover ? SurfaceTilt(p, Mathf.Max(.42f, size * .65f), hover) : Quaternion.identity;
                    rest = slope * Quaternion.Euler(0, hoist.Facing, 0);
                }
                var pose = new SlingPose(origin, rotation, scale, suspension.Offset, suspension.Swing,
                    design, size, site, rest, hoist?.Stroke(tick) ?? 1);
                var position = pose.Position;
                Vector2 point = P(position.x, position.z);
                position.y = Mathf.Max(position.y, world.Map.Height(point));
                var tint = game.Team(passenger.Owner);
                var state = new Vector4(alpha, position.y + design.Height * size, 1, .57f);
                var frame = Matrix4x4.TRS(position, pose.Rotation, Vector3.one * size);
                if (!small && Biped(passenger.Def))
                    DrawSlungWalker(camera, passenger, design, frame, tint, state, suspension.Legs ??= new Stride(), pose.Rise);
                else DrawConstruction(camera, design, frame, tint, state, small, unitId: passenger.Id,
                    floats: floats * Mathf.SmoothStep(1, 0, pose.Rise));
                if (!small && groundShadow != null && pose.Rise < 1)
                    DrawContact(camera, passenger, design, point, size, pose.Rotation.eulerAngles.y, alpha * (1 - pose.Rise), position.y);
                if (pose.Extension < .01f) continue;
                float gauge = small ? 2 : Mathf.Clamp(size, .88f, 2);
                for (int corner = 0; corner < 4; corner += small ? 3 : 1)
                {
                    pose.Cable(corner, position, out var hook, out var facing, out float length);
                    sling.Add(camera, Matrix4x4.TRS(hook, facing, V(gauge, length, gauge)), tint, state);
                    if (!small) shackle.Add(camera, Matrix4x4.TRS(hook, facing, Vector3.one * gauge), tint, state);
                }
            }
        }
    }
}
