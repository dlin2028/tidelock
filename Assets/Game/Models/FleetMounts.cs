using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        void PoseMount(Part part, Spec spec, Unit unit, Quaternion orientation, float time, Vector3 position,
            ref Vector3 pivot, out Quaternion local)
        {
            float yaw = part.Index < spec.Guns.Length ? spec.Guns[part.Index].Bearing : 0;
            float pitch = 0;
            float recoil = 0;
            bool ventral = spec.Layer == Layer.Air && part.Pivot.y < 0;
            if (unit == null)
            {
                yaw += 19 * Mathf.Sin(time + part.Index);
                pitch = (ventral ? -1 : 1) * (9 - 8 * Mathf.Cos(time));
            }
            else if (unit.Mounts != null && part.Index < unit.Mounts.Length && unit.Mounts[part.Index] is Mount mount)
            {
                float weight = BeamWeight(mount);
                bool tracking = weight > 0 || mount.Tracking || unit.First?.Kind == ActionKind.Ground ||
                    unit.First?.Kind == ActionKind.Coordinate;
                if (tracking)
                {
                    var aim = Quaternion.Euler(-AimPitch(mount), AimYaw(mount), 0) * Vector3.forward;
                    var direction = Quaternion.Inverse(orientation) * aim;
                    yaw = Bearing(direction, 0);
                    pitch = Mathf.Asin(Mathf.Clamp(direction.y, -1, 1)) * Mathf.Rad2Deg;
                    if (weight > 0)
                    {
                        Vector3 contact = Quaternion.Inverse(orientation) * (mount.BeamPoint(PoseAlpha) - position) / ScaleOf(unit);
                        Vector3 fromBase = contact - (part.Pivot - part.Axis);
                        float bearing = Bearing(fromBase, part.Axis.x + part.Tip.x);
                        Vector3 fromHinge = Quaternion.AngleAxis(-bearing, Vector3.up) * fromBase - part.Axis;
                        float elevation = Mathf.Atan2(fromHinge.y, fromHinge.z) * Mathf.Rad2Deg;
                        yaw = Mathf.LerpAngle(yaw, bearing, weight);
                        pitch = Mathf.LerpAngle(pitch, elevation, weight);
                    }
                }
                else pitch = Mount.RestPitch(spec.Role, part.Index);

                if (part.Motion == Motion.Gun && mount.Fired >= 0)
                {
                    float slide = FiringPose.Barrel(unit, part.Index, part.Barrel, world.Tick, PoseAlpha);
                    float span = Mathf.Min(part.Batch.Bounds.size.z, Mathf.Abs(part.Tip.z));
                    float stroke = Waterborne(unit) ? Mathf.Min(.067f, span * .131f) :
                        spec.Layer == Layer.Air ? Mathf.Min(.14f, span * .173f) : Mathf.Min(.212f, span * .226f);
                    recoil = stroke * slide;
                }
            }

            if (part.Index < spec.Guns.Length && spec.Guns[part.Index].Deck.Active)
            {
                Gun deckGun = spec.Guns[part.Index];
                float limit = deckGun.Arc * .5f;
                yaw = deckGun.Bearing + Mathf.Clamp(Mathf.DeltaAngle(deckGun.Bearing, yaw), -limit, limit);
                pitch = Mathf.Max(pitch, -deckGun.Deck.Depression);
            }
            local = Quaternion.AngleAxis(yaw, Vector3.up);
            if (part.Motion == Motion.Traverse) return;
            pivot += local * part.Axis - part.Axis;
            yaw = Mathf.DeltaAngle(0, yaw);
            if (ventral)
                pitch = Mathf.Clamp(pitch, -88, 0);
            else if (spec.Layer == Layer.Air || spec.Role == Role.AA || spec.Role == Role.Interceptor)
                pitch = Mathf.Clamp(pitch, 0, 86);
            else
            {
                float low = part.Index < spec.Guns.Length && spec.Guns[part.Index].Deck.Active
                    ? -spec.Guns[part.Index].Deck.Depression : spec.Layer == Layer.Naval ? -2 : -5;
                if (spec.Layer == Layer.Naval && part.Pivot.z > 0)
                    low = Mathf.Lerp(low, 30, Mathf.InverseLerp(Catalog.BowClearance, 168, Mathf.Abs(yaw)));
                else if (part.Index == 0 && (spec.Role == Role.Ark || spec.Role == Role.Behemoth))
                    low = Mathf.Lerp(low, 38, Mathf.InverseLerp(Catalog.CrawlerClearance, 150, Mathf.Abs(yaw)));
                pitch = Mathf.Clamp(pitch, low, part.Axis == Vector3.zero ? 18 : 78);
            }
            local *= Quaternion.AngleAxis(-pitch, Vector3.right);
            pivot -= local * Vector3.forward * recoil;
        }
    }
}
