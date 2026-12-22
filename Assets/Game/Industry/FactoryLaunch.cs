using UnityEngine;

namespace Tide
{
    // Distances are in factory radii before the mobile foundry's hull profile is applied.
    internal readonly struct FactoryRamp
    {
        internal static readonly Vector3 FoundryProfile = new Vector3(.834f, 1, 1.091f);
        internal const float Runway = .222f;
        internal static float Level(bool rear) => rear ? .594f : .218f;
        internal static float Pivot(bool rear) => rear ? -1.33f : .918f;
        internal static float Length(bool rear) => rear ? -.87f : .49f;
        internal static float Angle(bool rear) => rear ? -39 : 25;
        internal static float Span(bool rear) => rear ? .259f : .391f;

        internal readonly Vector2 Forward, Hinge, Foot;
        internal readonly float Run, Ground, HalfWidth;

        internal FactoryRamp(Unit factory, Vector2 forward, Field map, bool surface = false)
        {
            bool rear = !factory.Def.Building;
            float scale = factory.Def.Radius * (rear ? FoundryProfile.z : 1);
            HalfWidth = Span(rear) * factory.Def.Radius * (rear ? FoundryProfile.x : 1);
            Forward = forward;
            Hinge = factory.Pos + forward * (Mathf.Abs(Pivot(rear)) * scale);
            Run = Mathf.Abs(Length(rear)) * scale * Mathf.Cos(Angle(rear) * Mathf.Deg2Rad);
            Foot = Hinge + forward * Run;
            Ground = surface ? Mathf.Max(0, map.Height(Foot)) : map.Height(Foot);
        }

        internal float Along(Vector2 point) => Vector2.Dot(point - Hinge, Forward);

        internal float DistanceSquared(Vector2 point)
        {
            Vector2 offset = point - Hinge;
            float across = Mathf.Abs(offset.x * Forward.y - offset.y * Forward.x);
            float dx = Mathf.Max(0, across - HalfWidth);
            float dz = Mathf.Max(0, Mathf.Abs(Along(point) - Run * .5f) - Run * .5f);
            return dx * dx + dz * dz;
        }

        internal bool Blocks(Vector2 from, Vector2 to, float radius)
        {
            float distance = DistanceSquared(to);
            return distance < radius * radius && distance < DistanceSquared(from);
        }
    }

    internal sealed class FactoryLaunch
    {
        internal readonly Vector2 Start, Gate;
        internal readonly float Deck, Scale;
        internal readonly int Ticks, FactoryId;
        internal readonly FactoryRamp? Ramp;

        internal FactoryLaunch(World.FactoryBay bay, Vector2 gate, int ticks, int factoryId, FactoryRamp? ramp)
        {
            Start = bay.Position;
            Gate = gate;
            Deck = bay.Height;
            Scale = bay.Scale;
            Ticks = ticks;
            FactoryId = factoryId;
            Ramp = ramp;
        }

        internal static Vector2 Position(Vector2 start, Vector2 gate, Vector2 end, float t) =>
            Vector2.Lerp(Vector2.Lerp(start, gate, t), Vector2.Lerp(gate, end, t), t);
    }

    public partial class World
    {
        internal readonly struct FactoryBay
        {
            internal readonly Vector2 Position, Forward;
            internal readonly float Height, Facing, Scale;

            internal FactoryBay(Unit factory, Spec product, float alpha)
            {
                float radius = factory.Def.Radius;
                bool rear = !factory.Def.Building && factory.Def.Factory != Branch.Air;
                float yaw = Mathf.LerpAngle(factory.PrevFacing, factory.Facing, alpha);
                Facing = rear ? yaw + 180 : yaw;
                Forward = MotionDirection(Facing);
                float along = rear ? .86f : !factory.Def.Building ? 0 :
                    factory.Def.Factory == Branch.Naval ? Mathf.Clamp(1.8f * product.Radius / radius - .1f, .54f, .82f) : .38f;
                Position = Vector2.Lerp(factory.Prev, factory.Pos, alpha) + radius *
                    (Forward * along + MotionDirection(yaw + 90) * AircraftDeckSide(factory.Def));
                float baseY = Mathf.Lerp(factory.PrevHeight, factory.Y, alpha);
                Height = factory.Def.Factory switch
                {
                    Branch.Air when factory.Def.Building => baseY + FactoryRamp.Runway * radius +
                        (product.Layer == Layer.Air ? product.Radius * .32f : 0),
                    Branch.Air => baseY + (AircraftDeckHeight(product, factory) - factory.Y),
                    Branch.Naval when !rear && product.Pontoons => -Spec.PontoonDraft * product.Radius,
                    Branch.Naval when !rear && product.SharedEngineer => product.HoverClearance + .20f * product.Radius,
                    Branch.Naval when !rear => .12f,
                    _ => baseY + radius * FactoryRamp.Level(rear)
                };
                Scale = product.MadeAt == Branch.Naval ? Mathf.Min(product.Radius, .51f * radius) : product.Radius;
            }
        }

        internal float FactoryFacing(Spec d, Vector2 center)
        {
            if (d.Role != Role.Factory) return 0;
            Layer layer = d.Layer;
            float? passable = null;
            for (int side = 0; side < 4; side++)
            {
                float heading = side * 90;
                Vector2 apron = center + MotionDirection(heading) * (d.Radius + 3);
                if (!Map.Pass(apron, layer, 2)) continue;
                passable ??= heading;
                bool clear = true;
                foreach (var other in Nearby(apron, 18))
                    if ((other.Def.Building || other.Role == Role.Rock) &&
                        (other.Pos - apron).sqrMagnitude < (other.Def.Radius + 2) * (other.Def.Radius + 2))
                    {
                        clear = false;
                        break;
                    }
                if (clear) return heading;
            }
            // A boxed factory on the map edge still needs an in-bounds apron.
            return ReplayVersion >= Tape.FactoryDeploymentVersion ? passable ?? 0 : 0;
        }

        Unit IndustryProduce(Unit factory, Spec d)
        {
            if (d.Speed <= 0)
                return IndustryExit(factory, d, out var position) ? Add(d, factory.Owner, position) : null;

            var bay = new FactoryBay(factory, d, 1);
            FactoryRamp? ramp = null;
            Vector2 gate, end;
            bool blockedByBuilding;
            if (factory.Def.HasGroundRamp && d.Layer != Layer.Air)
            {
                if (RampInUse(factory)) return null;
                var track = new FactoryRamp(factory, bay.Forward, Map, d.SharedEngineer);
                ramp = track;
                gate = track.Hinge;
                end = track.Foot + bay.Forward * (MotionRadius(d) + .1f);
                int steps = Mathf.CeilToInt(Vector2.Distance(gate, end));
                for (int i = 0; i <= steps; i++)
                    if (!Map.Pass(Vector2.Lerp(gate, end, i / (float)steps), d.Layer, d.Radius)) return null;
                if (!RampClear(factory, d, bay.Position, end, track, out blockedByBuilding))
                    return blockedByBuilding ? DeployBesideFactory(factory, d, bay) : null;
            }
            else if (!FindLaunchRoute(factory, d, bay, out gate, out end, out blockedByBuilding))
                return blockedByBuilding ? DeployBesideFactory(factory, d, bay) : null;

            float distance = Vector2.Distance(bay.Position, gate) + Vector2.Distance(gate, end);
            float seconds = d.Layer == Layer.Air ? Mathf.Sqrt(2 * distance / Mathf.Max(1, d.Accel))
                : distance * 1.4f / d.Speed;
            int ticks = Mathf.CeilToInt(Mathf.Max(.7f, seconds) / Dt);
            Unit product = Add(d, factory.Owner, bay.Position);
            product.Launch = new FactoryLaunch(bay, gate, ticks, factory.Id, ramp);
            product.Goal = end;
            product.Facing = bay.Facing;
            product.Y = bay.Height;
            var previous = new FactoryBay(factory, d, 0);
            product.Prev = previous.Position;
            product.PrevFacing = previous.Facing;
            product.PrevHeight = previous.Height;
            foreach (var mount in product.Mounts) mount.Yaw = mount.PrevYaw = bay.Facing;
            factory.DoorOpenUntil = Tick + ticks;
            factory.RampUnitId = ramp.HasValue ? product.Id : 0;
            return product;
        }

        bool RampInUse(Unit factory) => factory.Def.HasGroundRamp &&
            factory.DoorOpenUntil > 0 && factory.DoorOpenUntil >= Tick;

        Unit DeployBesideFactory(Unit factory, Spec d, FactoryBay bay)
        {
            if (ReplayVersion < Tape.FactoryDeploymentVersion || d.Layer == Layer.Air) return null;

            // Follow square perimeters so a second unit can deploy alongside the first
            // on the rally-facing edge, even when several rows of buildings surround the bay.
            Vector2 rally = factory.Rally.Count > 0 ? factory.Rally[0].Pos - factory.Pos : Vector2.zero;
            float bearing = rally.sqrMagnitude > 1 ? MotionHeading(rally) : bay.Facing;
            float radius = MotionRadius(d);
            float first = MotionRadius(factory) + radius + .1f;
            for (float distance = first; distance < Size; distance += BuildingGrid.Cell)
            {
                bool occupied = false;
                int count = 4 * Mathf.CeilToInt(2 * distance / BuildingGrid.Cell);
                for (int i = 0; i < count; i++)
                {
                    int offset = (i + 1) / 2 * (i % 2 == 0 ? -1 : 1);
                    float facing = bearing + offset * (360f / count);
                    Vector2 direction = MotionDirection(facing);
                    float side = Mathf.Max(Mathf.Abs(direction.x), Mathf.Abs(direction.y));
                    Vector2 point = factory.Pos + direction * (distance / side);
                    if (!Map.Pass(point, d.Layer, d.Radius)) continue;
                    if (LaunchSiteBlocker(d, point, radius) != null)
                    {
                        occupied = true;
                        continue;
                    }
                    if (!Map.SegmentPass(factory.Pos, point, d.Layer, d.Radius, endKnown: true)) continue;

                    // Deploy at the clear site itself. Interpolation must never drag the unit through a wall.
                    Unit product = Add(d, factory.Owner, point);
                    product.Y = product.PrevHeight = MotionSurfaceHeight(product, point);
                    product.Facing = product.PrevFacing = facing;
                    foreach (var mount in product.Mounts) mount.Yaw = mount.PrevYaw = facing;
                    Fx("deploy", new Vector3(bay.Position.x, bay.Height, bay.Position.y), d.Radius, factory.Owner,
                        new Vector3(point.x, Mathf.Max(0, product.Y) + d.Radius * .71f, point.y), emitter: factory.Def);
                    return product;
                }
                if (!occupied) break;
            }
            return null;
        }

        bool RampClear(Unit mover, Spec product, Vector2 start, Vector2 end, FactoryRamp ramp, out bool blockedByBuilding)
        {
            blockedByBuilding = false;
            Vector2 forward = ramp.Forward;
            float radius = MotionRadius(product);
            float length = Vector2.Distance(start, end);
            Vector2 right = new Vector2(forward.y, -forward.x);
            bool clear = true, deploying = mover.Launch == null;
            foreach (Unit other in Nearby(start, length + radius + 18))
            {
                if (other == mover || other.Id == mover.Launch?.FactoryId ||
                    other.Layer == Layer.Air || !MotionSolid(other)) continue;
                Vector2 offset = other.Pos - start;
                float along = Vector2.Dot(offset, forward);
                Vector2 closest = start + forward * Mathf.Clamp(along, 0, length);
                float otherRadius = MotionRadius(other);
                float gap = radius + otherRadius;
                if (deploying && other.Launch?.Ramp != null && (other.Goal - end).sqrMagnitude < gap * gap)
                    return false;
                if ((other.Pos - closest).sqrMagnitude >= gap * gap && !IndustryOverlap(product, closest, other) &&
                    (!deploying || ramp.DistanceSquared(other.Pos) >= otherRadius * otherRadius)) continue;
                blockedByBuilding |= other.Def.Building;
                clear = false;
                if (!MotionYieldable(other) || !Allies(mover.Owner, other.Owner) ||
                    motionLoadRequests.ContainsKey(other.Id)) continue;

                // A parked unit should stay beside the exit instead of returning to the next vehicle's path.
                float side = Vector2.Dot(offset, right);
                bool goRight = Mathf.Abs(side) < .01f ? other.Id % 2 == 0 : side > 0;
                Vector2 outward = goRight ? right : -right;
                int budget = 14;
                if (MotionYield(other, mover, outward, forward, 0, ref budget))
                {
                    var state = motionStates[other.Id];
                    state.Stand = other.Pos;
                    if (deploying) MotionHeight(other, state);
                }
            }
            return clear;
        }

        bool FindLaunchRoute(Unit factory, Spec d, FactoryBay bay, out Vector2 gate, out Vector2 end,
            out bool blockedByBuilding)
        {
            blockedByBuilding = false;
            float radius = MotionRadius(d);
            float reach = MotionRadius(factory) + radius + Mathf.Min(radius + 1, 3);
            bool shortExit = factory.Def.Building && d.Layer != Layer.Air &&
                SiteRadius(factory.Def) > MotionRadius(factory) + radius;
            for (int side = 0; side < 2; side++)
            for (int ring = 0; ring < (shortExit ? 3 : 2); ring++)
            for (int i = side == 0 ? 0 : 5; i < (side == 0 ? 5 : 12); i++)
            {
                int offset = (i + 1) / 2 * (i % 2 == 0 ? -1 : 1);
                Vector2 direction = MotionDirection(bay.Facing + offset * 30);
                float distance = ring == 2 ? SiteRadius(factory.Def) : reach + ring * (2 * radius + .5f);
                end = factory.Pos + direction * distance;
                if (!Map.Pass(end, d.Layer, d.Radius)) continue;
                gate = side == 0 ? bay.Position + bay.Forward * (factory.Def.Radius * .58f)
                    : Vector2.Lerp(bay.Position, end, .5f);
                if (LaunchRouteClear(factory, d, bay.Position, gate, end, radius, ref blockedByBuilding)) return true;
            }
            gate = end = default;
            return false;
        }

        Unit LaunchSiteBlocker(Spec d, Vector2 end, float radius, Unit ignore = null)
        {
            foreach (var other in Nearby(end, radius + 18 + Cell))
            {
                if (other == ignore || other.Role is Role.Tree or Role.Wreck ||
                    (other.Layer == Layer.Air) != (d.Layer == Layer.Air)) continue;
                float gap = radius + MotionRadius(other);
                Vector2 delta = other.Pos - end;
                if (other.Def.Building && ReplayVersion >= Tape.FactoryDeploymentVersion &&
                    IndustryOutsideSquare(Mathf.Abs(delta.x), Mathf.Abs(delta.y), other.Def.Radius, radius)) return other;
                if (delta.sqrMagnitude < gap * gap || IndustryOverlap(d, end, other) ||
                    other.Launch != null && (other.Goal - end).sqrMagnitude < gap * gap) return other;
            }
            return null;
        }

        bool LaunchRouteClear(Unit factory, Spec d, Vector2 start, Vector2 gate, Vector2 end, float radius,
            ref bool blockedByBuilding)
        {
            if (LaunchSiteBlocker(d, end, radius, factory) is Unit obstacle)
            {
                blockedByBuilding |= obstacle.Def.Building;
                return false;
            }
            if (d.Layer == Layer.Air) return true;
            int steps = Mathf.CeilToInt(Vector2.Distance(start, gate) + Vector2.Distance(gate, end));
            for (int i = 1; i < steps; i++)
            {
                Vector2 point = FactoryLaunch.Position(start, gate, end, i / (float)steps);
                if ((point - factory.Pos).sqrMagnitude <= factory.Def.Radius * factory.Def.Radius) continue;
                if (!Map.Pass(point, d.Layer, d.Radius)) return false;
                foreach (var other in Nearby(point, d.Radius + 18))
                    if (other != factory && MotionSolid(other) && IndustryOverlap(d, point, other))
                    {
                        blockedByBuilding |= other.Def.Building;
                        return false;
                    }
            }
            return true;
        }

        // Keep the occupied departure path clear only while a unit is using it.
        bool LaunchCrossesSite(Unit unit, Vector2 center, float halfSide)
        {
            var launch = unit.Launch;
            float reach = halfSide + MotionRadius(unit);
            if (launch.Ramp is FactoryRamp ramp)
            {
                float along = Mathf.Clamp(ramp.Along(center), ramp.Along(unit.Pos), ramp.Along(unit.Goal));
                Vector2 delta = center - (ramp.Hinge + ramp.Forward * along);
                return Mathf.Abs(delta.x) < reach && Mathf.Abs(delta.y) < reach;
            }

            // A ship can turn as it leaves the slipway. Follow the same curve as its launch.
            float length = Vector2.Distance(launch.Start, launch.Gate) + Vector2.Distance(launch.Gate, unit.Goal);
            float range = length + reach * 1.42f;
            if ((center - launch.Start).sqrMagnitude > range * range) return false;
            int steps = Mathf.Max(1, Mathf.CeilToInt(length));
            float progress = Mathf.SmoothStep(0, 1, (Tick - unit.Birth) / (float)launch.Ticks);
            for (int i = Mathf.CeilToInt(progress * steps); i <= steps; i++)
            {
                Vector2 delta = center - FactoryLaunch.Position(launch.Start, launch.Gate, unit.Goal, i / (float)steps);
                if (Mathf.Abs(delta.x) < reach && Mathf.Abs(delta.y) < reach) return true;
            }
            return false;
        }

        bool AdvanceLaunch(Unit u)
        {
            FactoryLaunch launch = u.Launch;
            if (launch.Ramp is FactoryRamp ramp)
            {
                if (u.LaunchStep >= launch.Ticks)
                {
                    u.Launch = null;
                    return false;
                }
                float progress = Mathf.SmoothStep(0, 1, (u.LaunchStep + 1f) / launch.Ticks);
                Vector2 point = Vector2.Lerp(launch.Start, u.Goal, progress);
                if (!RampClear(u, u.Def, u.Pos, point, ramp, out _))
                {
                    u.Velocity = Vector2.zero;
                    if (Get(launch.FactoryId) is Unit factory) factory.DoorOpenUntil++;
                    return true;
                }
                u.LaunchStep++;
                u.Velocity = (point - u.Pos) / Dt;
                u.Pos = point;
                float along = ramp.Along(point);
                u.Y = along < ramp.Run ? Mathf.Lerp(launch.Deck, ramp.Ground, along / ramp.Run)
                    : MotionSurfaceHeight(u, point);
                return true;
            }
            int age = Tick - u.Birth;
            if (age > launch.Ticks)
            {
                u.Launch = null;
                return false;
            }
            bool air = u.Layer == Layer.Air;
            float elapsed = age / (float)launch.Ticks;
            float t = air ? elapsed * elapsed : Mathf.SmoothStep(0, 1, elapsed);
            Vector2 next = Map.Clamp(FactoryLaunch.Position(launch.Start, launch.Gate, u.Goal, t));
            u.Velocity = (next - u.Pos) / Dt;
            if (u.Velocity.sqrMagnitude > .0001f) u.Facing = MotionHeading(u.Velocity);
            u.Pos = next;
            if (air)
            {
                float rise = Mathf.Max(0, t - .3f) * Vector2.Distance(launch.Start, u.Goal) * .55f;
                u.Y = Mathf.Max(Map.Height(next) + .32f * u.Def.Radius, launch.Deck + rise);
            }
            else
            {
                float surface = MotionSurfaceHeight(u, next);
                u.Y = Mathf.Lerp(launch.Deck, surface, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.35f, .94f, t)));
            }
            return true;
        }
    }
}
