using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace Tide
{
    public partial class World
    {
        private const float MotionCrowdCellSize = 16;
        private const int MotionPossibleContact = 1 << 30;
        private readonly List<MotionIntent> motionIntents = new List<MotionIntent>();

        private readonly struct MotionIntent
        {
            public readonly Unit Unit;
            public readonly Vector2 Direction;
            public readonly float Remaining, Look;

            public MotionIntent(Unit unit, Vector2 direction, float remaining, float look)
            {
                Unit = unit;
                Direction = direction;
                Remaining = remaining;
                Look = look;
            }
        }

        private struct MotionBody
        {
            public float2 Position, Axis;
            public float Height, Radius, HalfWidth, SweptRadius;
            public int Id;
            public byte InTransit;

            public float Reach(float2 normal) =>
                HalfWidth + (Radius - HalfWidth) * math.abs(math.dot(normal, Axis));
        }

        private struct MotionProbe
        {
            public MotionBody Body;
            public float2 Direction;
            public float Look;
        }

        private static int MotionCrowdKey(int x, int y) => (x * 73856093) ^ (y * 19349663);

        private static int2 MotionCrowdCell(float2 position) => (int2)math.floor(position / MotionCrowdCellSize);

        private static float2 MotionXY(Vector2 v) => new float2(v.x, v.y);

        private static MotionBody MotionReadBody(Unit u)
        {
            float radius = MotionRadius(u);
            bool ship = !u.Def.Building && (u.Def.Layer == Layer.Naval || u.Def.Layer == Layer.Sub || u.Role == Role.Destroyer);
            return new MotionBody
            {
                Position = MotionXY(u.Pos),
                Height = u.Y,
                Radius = radius,
                HalfWidth = ship ? u.Def.Radius : radius,
                Axis = ship ? MotionXY(MotionDirection(u.Facing)) : float2.zero,
                Id = u.Id
            };
        }

        private static float MotionClearance(MotionBody a, MotionBody b, float2 relative)
        {
            if (a.HalfWidth == a.Radius && b.HalfWidth == b.Radius) return a.Radius + b.Radius;
            float2 normal = math.normalizesafe(relative, new float2(0, 1));
            return a.Reach(normal) + b.Reach(normal);
        }

        private static float MotionMaxStep(Unit u) => Mathf.Max(u.Def.Speed, u.Velocity.magnitude) * Dt;

        private static MotionBody MotionSweptBody(Unit u)
        {
            MotionBody body = MotionReadBody(u);
            float sidestep = u.First == null ? Mathf.Min(u.Def.Radius * .25f, u.Def.Speed * Dt * .76f) : 0;
            if (u.First != null && u.Ready && CommandMobile(u)) body.InTransit = 1;
            body.SweptRadius = body.Radius + MotionMaxStep(u) + sidestep + .01f;
            return body;
        }

        int[] motionMasks;

        private void MotionCommitSteering()
        {
            MotionProbeSteering();
            MotionApplyMasks();
        }

        private void MotionProbeSteering()
        {
            int count = motionIntents.Count;
            if (count == 0)
                return;

            var probes = new NativeArray<MotionProbe>(count, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
            using var probeAllocation = probes;
            using var masks = new NativeArray<int>(count, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
            var turns = new NativeArray<float2>(motionSteeringAngles.Length, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
            using var turnAllocation = turns;
            using var bodies = new NativeParallelMultiHashMap<int, MotionBody>(Units.Count, Allocator.TempJob);
            float largestBody = 0;
            foreach (Unit u in Units)
            {
                if (!MotionSolid(u) || u.Layer == Layer.Air)
                    continue;
                MotionBody body = MotionSweptBody(u);
                int2 cell = MotionCrowdCell(body.Position);
                bodies.Add(MotionCrowdKey(cell.x, cell.y), body);
                largestBody = math.max(largestBody, body.SweptRadius);
                // Cross traffic can see the end of the lowered ramp before the vehicle reaches it.
                if (u.Launch?.Ramp is FactoryRamp ramp)
                {
                    var foot = new MotionBody
                    {
                        Position = MotionXY(ramp.Foot), Height = ramp.Ground, Id = u.Id,
                        Radius = ramp.HalfWidth, HalfWidth = ramp.HalfWidth, SweptRadius = ramp.HalfWidth + ramp.Run
                    };
                    cell = MotionCrowdCell(foot.Position);
                    bodies.Add(MotionCrowdKey(cell.x, cell.y), foot);
                    largestBody = math.max(largestBody, foot.SweptRadius);
                }
            }
            for (int i = 0; i < count; i++)
            {
                MotionIntent intent = motionIntents[i];
                probes[i] = new MotionProbe
                {
                    Body = MotionSweptBody(intent.Unit),
                    Direction = new float2(intent.Direction.x, intent.Direction.y),
                    Look = intent.Look
                };
            }
            for (int i = 0; i < turns.Length; i++)
            {
                math.sincos(math.radians(motionSteeringAngles[i]), out float sine, out float cosine);
                turns[i] = new float2(cosine, sine);
            }

            new MotionCrowdJob
            {
                Probes = probes,
                Bodies = bodies,
                Turns = turns,
                Blocked = masks,
                LargestBody = largestBody
            }.Schedule(count, 32).Complete();

            if (motionMasks == null || motionMasks.Length < count) motionMasks = new int[count];
            NativeArray<int>.Copy(masks, motionMasks, count);
        }

        private void MotionApplyMasks()
        {
            for (int i = 0; i < motionIntents.Count; i++)
                MotionApplySteering(motionIntents[i], motionMasks[i]);
        }

        [BurstCompile(FloatMode = FloatMode.Strict)]
        private struct MotionCrowdJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<MotionProbe> Probes;
            [ReadOnly] public NativeParallelMultiHashMap<int, MotionBody> Bodies;
            [ReadOnly] public NativeArray<float2> Turns;
            [WriteOnly] public NativeArray<int> Blocked;
            public float LargestBody;

            public void Execute(int index)
            {
                MotionProbe probe = Probes[index];
                float reach = probe.Look + probe.Body.SweptRadius + LargestBody;
                int2 low = MotionCrowdCell(probe.Body.Position - reach);
                int2 high = MotionCrowdCell(probe.Body.Position + reach);
                int allTurns = (1 << Turns.Length) - 1;
                int blocked = 0, contact = 0;
                for (int y = low.y; y <= high.y; y++)
                for (int x = low.x; x <= high.x; x++)
                {
                    if (!Bodies.TryGetFirstValue(MotionCrowdKey(x, y), out MotionBody neighbor, out var iterator))
                        continue;
                    do
                    {
                        if (probe.Body.Id == neighbor.Id) continue;
                        float range = probe.Body.SweptRadius + neighbor.SweptRadius;
                        if (neighbor.InTransit == 0) range += probe.Look;
                        if (math.lengthsq(probe.Body.Position - neighbor.Position) <= range * range)
                            contact = MotionPossibleContact;
                        if (blocked != allTurns) blocked |= BlockedTurns(probe, neighbor, blocked);
                    }
                    while (Bodies.TryGetNextValue(out neighbor, ref iterator));
                }
                Blocked[index] = blocked | contact;
            }

            private int BlockedTurns(MotionProbe probe, MotionBody neighbor, int blocked)
            {
                MotionBody source = probe.Body;
                if (math.abs(neighbor.Height - source.Height) > math.max(1.6f, math.min(source.Radius, neighbor.Radius)))
                    return 0;
                float2 relative = neighbor.Position - source.Position;
                float separation = math.lengthsq(relative);
                float clearance = MotionClearance(source, neighbor, relative);
                float reach = clearance + probe.Look;
                if (separation >= reach * reach)
                    return 0;
                int hit = 0;
                for (int i = 0; i < Turns.Length; i++)
                {
                    int bit = 1 << i;
                    if ((blocked & bit) != 0)
                        continue;
                    float2 rotation = Turns[i];
                    float2 direction = new float2(
                        probe.Direction.x * rotation.x + probe.Direction.y * rotation.y,
                        probe.Direction.y * rotation.x - probe.Direction.x * rotation.y);
                    float projection = math.clamp(math.dot(relative, direction), 0, probe.Look);
                    float closest = math.lengthsq(relative - projection * direction);
                    if (closest < clearance * clearance && closest + .001f < separation)
                        hit |= bit;
                }
                return hit;
            }
        }
    }
}
