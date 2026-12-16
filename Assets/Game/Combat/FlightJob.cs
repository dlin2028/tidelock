using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace Tide
{
    internal struct CombatFlight
    {
        public float3 Position, Velocity, Course;
        public float Seconds, StartAge, Gravity, Turn;
        public byte Planar;
    }

    [BurstCompile(FloatMode = FloatMode.Strict)]
    internal struct CombatFlightJob : IJobParallelFor
    {
        public NativeArray<CombatFlight> Flights;

        public void Execute(int index)
        {
            CombatFlight flight = Flights[index];
            if (flight.Seconds <= 0f) return;

            if (flight.Turn > 0f && math.lengthsq(flight.Course) > .000001f)
            {
                if (flight.Planar != 0)
                {
                    float3 flat = new float3(flight.Velocity.x, 0f, flight.Velocity.z);
                    float3 guided = Guide(flat, new float3(flight.Course.x, 0f, flight.Course.z), flight.Turn);
                    flight.Velocity.xz = guided.xz;
                }
                else
                {
                    flight.Velocity = Guide(flight.Velocity, flight.Course, flight.Turn);
                }
            }

            // Free flights are sampled from release to avoid accumulating drift. Guided
            // rounds begin each step at their current state with StartAge equal to zero.
            float dt = flight.StartAge + flight.Seconds;
            flight.Position += flight.Velocity * dt;
            flight.Position.y -= .5f * flight.Gravity * dt * dt;
            flight.Velocity.y -= flight.Gravity * dt;
            Flights[index] = flight;
        }

        private static float3 Guide(float3 velocity, float3 course, float limit)
        {
            float speed = math.length(velocity);
            if (speed <= .00001f || math.lengthsq(course) < .000001f) return velocity;

            float3 direction = velocity / speed;
            float3 goal = math.normalize(course);
            float alignment = math.clamp(math.dot(direction, goal), -1f, 1f);
            if (alignment >= math.cos(limit) || limit >= math.PI) return goal * speed;

            float3 tangent = goal - direction * alignment;
            if (math.lengthsq(tangent) < .000001f)
            {
                float3 axis = math.abs(direction.y) < .9f ? new float3(0f, 1f, 0f) : new float3(1f, 0f, 0f);
                tangent = math.cross(direction, axis);
            }
            tangent = math.normalize(tangent);
            math.sincos(limit, out float sin, out float cos);
            return (direction * cos + tangent * sin) * speed;
        }
    }
}
