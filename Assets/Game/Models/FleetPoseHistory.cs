using System;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // Store only the last rendered joint transforms. Targets and orders can change immediately.
        readonly ConditionalWeakTable<Unit, PoseHistory> poseHistories = new();

        sealed class PoseHistory
        {
            struct MountPose
            {
                public Vector2 Angles;
                public float Loader;
            }

            public PoseHistory() { }

            Design model;
            double last;
            float elapsed;
            UnityEngine.Pose[] joints;
            MountPose[] mounts;
            int solved;
            Quaternion torso;
            public Quaternion Waist { get; private set; }

            public void Begin(Design design, double tick, Quaternion body, Quaternion waist)
            {
                elapsed = (float)(tick - last) * World.Dt;
                last = tick;
                if (model != design)
                {
                    model = design;
                    joints = design.JointCount == 0 ? Array.Empty<UnityEngine.Pose>() : new UnityEngine.Pose[design.JointCount];
                    mounts = design.Spec.Guns.Length == 0 ? Array.Empty<MountPose>() : new MountPose[design.Spec.Guns.Length];
                    elapsed = -1;
                }
                // Like Travel, start fresh on a seek or after the unit has been out of view.
                if (elapsed > .4f) elapsed = -1;
                solved = 0;
                // Bound the visible turn of the chest and hands, even when the hips also turn.
                if (design.Strider)
                {
                    torso = Follow(torso, body * waist, 180);
                    Waist = Quaternion.Inverse(body) * torso;
                }
            }

            Quaternion Follow(Quaternion from, Quaternion to, float speed)
            {
                if (elapsed < 0) return to;
                // RotateTowards can round a small angle down to zero and return the new pose.
                return elapsed == 0 ? from : Quaternion.RotateTowards(from, to, elapsed * speed);
            }

            public void Move(Part part, ref Vector3 pivot, ref Quaternion local)
            {
                ref var prior = ref joints[part.Joint];
                if (elapsed >= 0) pivot = Vector3.MoveTowards(prior.position, pivot, elapsed * 2);
                bool hand = part.Forearm || part.Motion == Motion.Tool && model.Strider;
                var turn = hand ? Follow(prior.rotation, torso * local, 225) : Follow(prior.rotation, local, 180);
                prior = new UnityEngine.Pose(pivot, turn);
                local = hand ? Quaternion.Inverse(torso) * turn : turn;
            }

            public Vector2? Sight(int slot) => (solved & (1 << slot)) != 0 ? mounts[slot].Angles : null;

            public float Loader(int slot, float stroke)
            {
                ref float prior = ref mounts[slot].Loader;
                prior = elapsed < 0 ? stroke : Mathf.MoveTowards(prior, stroke, 5 * elapsed);
                return prior;
            }

            // Solve the shared axes before deriving the moving pivots of the carriage and barrels.
            public void Aim(int slot, Gun gun, ref float yaw, ref float pitch)
            {
                if (elapsed >= 0)
                {
                    Vector2 prior = mounts[slot].Angles;
                    // Leave room for hull motion and parallax on top of normal gun traverse.
                    float step = Mathf.Clamp(gun.Traverse * 1.5f, 120, 270) * elapsed;
                    // A deck mount must stay inside its arc even if the shorter route crosses the stern.
                    yaw = gun.Deck.Active ? Mathf.MoveTowards(prior.x, yaw, step)
                        : Mathf.MoveTowardsAngle(prior.x, yaw, step);
                    pitch = Mathf.MoveTowards(prior.y, pitch, step);
                }
                mounts[slot].Angles = new Vector2(yaw, pitch);
                solved |= 1 << slot;
            }
        }

        PoseHistory BeginPose(Unit u, Design design, Quaternion body, float time, float phase, float movement)
        {
            if (!design.Strider && design.JointCount == 0 && u.Def.Guns.Length == 0) return null;
            var history = poseHistories.GetOrCreateValue(u);
            var waist = design.Strider ? WaistRotation(u, body, time, phase, movement) : Quaternion.identity;
            history.Begin(design, world.Tick + (double)PoseAlpha, body, waist);
            return history;
        }
    }
}
