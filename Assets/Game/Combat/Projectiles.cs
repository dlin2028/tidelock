using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace Tide
{
    public partial class World
    {
        private readonly Dictionary<Shot, Shot> combatInterceptors = new Dictionary<Shot, Shot>();
        private readonly HashSet<Shot> combatReservedTargets = new HashSet<Shot>();
        private readonly Dictionary<Shot, int> combatThreatFlights = new Dictionary<Shot, int>();

        private const float TerrainTraceSpacing = 1.4f;

        private static float ArtilleryHorizontalSpeed(Gun gun) => Mathf.Max(1f, gun.Speed * .6f);

        private float CombatGravity(Gun gun, float flight = 0f)
        {
            if (gun.HighArc && flight > 0f)
            {
                // Rise one quarter of the nominal travel distance above the sight line at mid-flight.
                // Limit the height of map-spanning shots and use the same acceleration through impact.
                float rise = Mathf.Min(100f, ArtilleryHorizontalSpeed(gun) * flight * .25f);
                return 8f * rise / (flight * flight);
            }
            switch (gun.Kind)
            {
                // Keep the missile arcs and interception windows at the same heights.
                // At a fixed range, rise scales with gravity times flight time squared.
                case ShotKind.Nuke:
                    float gravity = scaledProjectiles ? 9f : 25f;
                    return flight > 0f ? Mathf.Min(gravity, 1280f / (flight * flight)) : gravity;
                case ShotKind.Tactical: return scaledProjectiles ? 6.7f : 19f;
                case ShotKind.Shell: return gun.DirectProjectile ? 0f : 17f;
                case ShotKind.Bomb: return 32f;
                default: return 0f;
            }
        }

        private float BombFallTime(Gun gun, float height) =>
            Mathf.Max(.3f, Mathf.Sqrt(Mathf.Max(0f, 2f * height / CombatGravity(gun))));

        private Vector3 CombatVelocity(Gun gun, Vector3 origin, Vector3 point, Unit target, bool disperse)
        {
            return CombatVelocity(gun, origin, point, target, disperse, out _);
        }

        private Vector3 CombatVelocity(Gun gun, Vector3 origin, Vector3 point, Unit target, bool disperse, out float flight)
        {
            Vector3 offset = point - origin;
            float speed = gun.HighArc ? ArtilleryHorizontalSpeed(gun) : Mathf.Max(1f, gun.Speed);
            float minimumFlight = gun.HighArc ? .8f : .2f;
            if (scaledProjectiles) minimumFlight *= 1.5f;
            bool ballistic = CombatBallistic(gun);
            ShotKind trajectory = gun.Trajectory;
            switch (trajectory)
            {
                case ShotKind.Nuke:
                    flight = Mathf.Max(scaledProjectiles ? 2.5f : 1.5f, new Vector2(offset.x, offset.z).magnitude / speed);
                    break;
                case ShotKind.Tactical:
                    flight = Mathf.Max(scaledProjectiles ? 1f : .6f, new Vector2(offset.x, offset.z).magnitude / speed);
                    break;
                case ShotKind.Bomb:
                    flight = BombFallTime(gun, -offset.y);
                    break;
                case ShotKind.Shell:
                    flight = Mathf.Max(minimumFlight, new Vector2(offset.x, offset.z).magnitude / speed);
                    break;
                default:
                    flight = offset.magnitude / speed;
                    break;
            }

            bool free = FreeProjectile(gun);
            if (target != null && !CombatRay(gun) && gun.Kind != ShotKind.Nuke && (free || gun.Kind != ShotKind.Tactical))
            {
                Vector3 lead = new Vector3(target.Velocity.x, 0f, target.Velocity.y);
                if (free && target.Layer == Layer.Air) lead.y = (target.Y - target.PrevHeight) / Dt;
                // Movement has already run. A newly fired round and its target sweep
                // the same interval this tick. Manual launches can precede movement.
                float elapsed = free && !CombatManual(gun) ? Dt : 0f;
                bool planar = trajectory is ShotKind.Shell or ShotKind.Tactical;
                if (trajectory == ShotKind.Tactical) minimumFlight = 1f;
                bool leadArc = scaledProjectiles && gun.HighArc;
                float maxLead = free || leadArc ? Mathf.Max(4f, 2f * flight) : 4f;
                if (planar || !ballistic)
                {
                    // Shell speed is horizontal. Solve the vertical component below,
                    // once we know the time and height of the predicted contact.
                    Vector3 bearing = free ? offset - lead * elapsed : offset;
                    Vector3 motion = lead;
                    if (planar) bearing.y = motion.y = 0f;
                    float contact = CombatLeadTime(bearing, motion, speed);
                    if (contact > 0f && contact <= maxLead)
                        flight = planar ? Mathf.Max(minimumFlight, contact) : contact;
                }
                Vector3 forecast = point + lead * (Mathf.Min(maxLead, flight) - elapsed);
                Vector2 planarPoint = Map.Clamp(new Vector2(forecast.x, forecast.z));
                if (CombatCategory(target) == Targets.Ground)
                    forecast.y += Map.Height(planarPoint) - Map.Height(target.Pos);
                offset = new Vector3(planarPoint.x, forecast.y, planarPoint.y) - origin;
                // Keep the configured speed even when the forecast reaches a map
                // boundary or a faster target has no positive intercept.
                if (leadArc || free && planar)
                    flight = Mathf.Max(minimumFlight, new Vector2(offset.x, offset.z).magnitude / speed);
                else if (free && !ballistic)
                    flight = offset.magnitude / speed;
            }

            if (disperse && gun.Spread > 0f)
            {
                float turn = (Rand() * 2f - 1f) * gun.Spread * Mathf.Deg2Rad;
                float cos = Mathf.Cos(turn);
                float sin = Mathf.Sin(turn);
                float x = offset.x * cos + offset.z * sin;
                offset.z = offset.z * cos - offset.x * sin;
                offset.x = x;
                float jitter = (Rand() * 2f - 1f) * gun.Spread * Mathf.Deg2Rad * .25f;
                if (ballistic)
                {
                    offset.x *= 1f + jitter;
                    offset.z *= 1f + jitter;
                }
                else
                {
                    offset.y += new Vector2(offset.x, offset.z).magnitude * jitter;
                }
            }

            if (!ballistic) return offset.sqrMagnitude > .00001f ? offset.normalized * speed : Vector3.down * speed;
            Vector3 velocity = offset / Mathf.Max(.1f, flight);
            velocity.y += CombatGravity(gun, flight) * flight * .5f;
            return velocity;
        }

        private static float CombatLeadTime(Vector3 bearing, Vector3 velocity, float speed)
        {
            float a = velocity.sqrMagnitude - speed * speed;
            float b = Vector3.Dot(bearing, velocity);
            float c = bearing.sqrMagnitude;
            if (Mathf.Abs(a) < .001f) return b < -.001f ? -c / (2f * b) : 0f;
            float discriminant = b * b - a * c;
            if (discriminant < 0f) return 0f;

            float root = Mathf.Sqrt(discriminant);
            float first = (-b - root) / a;
            float second = (-b + root) / a;
            if (first <= 0f) return Mathf.Max(0f, second);
            return second > 0f ? Mathf.Min(first, second) : first;
        }

        private static bool CombatGuided(Gun gun) =>
            gun.Turn > 0f && (gun.Kind == ShotKind.Rocket || gun.Kind == ShotKind.Torpedo || gun.Kind == ShotKind.Tactical);

        private bool FreeProjectile(Gun gun) => freeProjectiles && !CombatRay(gun) &&
            !CombatGuided(gun) && !CombatIntercepts(gun);

        private Vector3 CombatAimOffset(int tick, int source, int slot, Gun gun, Unit target, Vector3 origin, Vector3 point)
        {
            uint seed = math.hash(new int4(tick, source, slot, target.Id));
            var sampler = Unity.Mathematics.Random.CreateFromIndex(seed == uint.MaxValue ? 0u : seed);
            float2 sample = sampler.NextFloat2(new float2(-1), new float2(1));
            sample.y *= Mathf.Sqrt(1f - sample.x * sample.x);

            Vector3 incoming = point - origin;
            if (CombatBallistic(gun))
            {
                incoming = CombatVelocity(gun, origin, point, target, false, out float flight);
                incoming.y -= CombatGravity(gun, flight) * flight;
            }
            Vector3 across = Vector3.Cross(Vector3.up, incoming).normalized;
            if (across == Vector3.zero) across = Vector3.right;
            Vector3 rise = Vector3.Cross(incoming.normalized, across);
            bool water = gun.Kind == ShotKind.Torpedo || CombatCategory(target) is Targets.Sea or Targets.Sub;
            rise.y *= water ? 0f : target.Layer == Layer.Air ? .16f : .3f;

            float radius = target.Def.Radius;
            float depth = point.y - CombatCenter(target).y;
            float reach = Mathf.Sqrt(Mathf.Max(0, radius * radius - depth * depth));
            return (across * sample.x + rise * sample.y) * (.62f * reach);
        }

        private void CombatFire(Unit u, Gun gun, Unit target, Vector3 origin, Vector3 point, float damage, int slot)
        {
            Mount mount = slot >= 0 && slot < u.Mounts.Length ? u.Mounts[slot] : null;
            int barrels = Mathf.Clamp(gun.Barrels, 1, 8);
            int count = gun.Linked ? barrels : 1;
            int first = gun.Linked ? 0 : (mount?.Sequence ?? 0) % barrels;
            Vector3 side = Vector3.zero;
            if (barrels > 1 && !gun.Deck.Active)
                side = Vector3.Cross(Vector3.up, point - origin).normalized * (u.Def.Radius * .48f / (barrels - 1));
            // One mount advances its cycle once, even when several rounds leave this tick.
            for (int i = 0; i < count; i++)
            {
                int barrel = first + i;
                Vector3 start = origin + side * (barrel - (barrels - 1) * .5f);
                CombatRound(u, gun, target, start, point, damage / count, slot, barrel, i == 0 ? mount : null);
            }
        }

        private void CombatRound(Unit u, Gun gun, Unit target, Vector3 origin, Vector3 point,
            float damage, int slot, int barrel, Mount mount)
        {
            int targetId = target == null ? 0 : target.Id;
            Vector3 localOffset = default;
            if (gun.Kind == ShotKind.Bomb && UsesBomberRuns(u))
            {
                // A dropped bomb carries the plane's velocity. Don't lead the target a second time.
                float fall = BombFallTime(gun, origin.y - point.y);
                point.x = origin.x + u.Velocity.x * fall;
                point.z = origin.z + u.Velocity.y * fall;
                target = null;
            }
            Vector3 nominal = point;
            if (!UseCenterAim && target != null && gun.Kind != ShotKind.Nuke)
            {
                Vector3 offset = CombatAimOffset(Tick, u.Id, gun == combatOvercharge ? -1 : slot, gun, target, origin, point);
                point += offset;
                if (CombatGuided(gun)) localOffset = Quaternion.AngleAxis(-target.Facing, Vector3.up) * offset;
            }
            if (gun.Deck.Active)
            {
                // A random point on a large target may lie outside the clear
                // sector even when its center was a valid firing solution.
                Vector3 aim = CombatVelocity(gun, origin, point, target, false);
                if (!DeckClear(u, gun, aim))
                {
                    point = nominal;
                    localOffset = default;
                    aim = CombatVelocity(gun, origin, point, target, false);
                }
                origin = DeckOutlet(u, gun, origin, aim, barrel, barrels: gun.Barrels);
                if (Vector3.Dot(aim, point - origin) <= 0 || CombatRay(gun) && !DeckClear(u, gun, point - origin)) return;
            }
            if (CombatRay(gun))
            {
                Vector3 end = CombatTrace(origin, point, gun, u.Id, u.Owner, ref damage, out Unit victim, out _);
                Vector3 contact = ImpactEffectPoint(victim, end);
                if (mount != null)
                {
                    FiringPose.Fire(mount, gun, Tick, contact - origin);
                    mount.BeamEnd = contact;
                    mount.BeamVictim = victim?.Id ?? 0;
                    if (!gun.TracksBeam && victim != null)
                    {
                        // Keep the visual contact on the hull we struck, even if the mount retargets.
                        var center = new Vector3(victim.Pos.x, victim.Y, victim.Pos.y);
                        mount.BeamLocalOffset = Quaternion.AngleAxis(-victim.Facing, Vector3.up) * (contact - center);
                    }
                }
                Fx("beam", origin, Mathf.Max(.2f, gun.Splash * .2f), u.Owner, contact, u.Id, slot, gun: gun, emitter: u.Def,
                    barrel: barrel, terrainImpact: damage > 0f && gun.Splash <= 0f ? DirectTerrainImpact(end, victim, target == null) : null);
                CombatModEffect(gun, contact, u.Owner);
                if (damage > 0f && (victim != null || gun.Splash > 0f)) CombatImpact(gun, end, damage, u.Id, u.Owner, victim, slot: slot);
                if (mount != null && gun.Kind == ShotKind.Tractor && victim != null && !victim.Dead) CombatPull(u, victim);
                return;
            }

            Vector3 velocity = CombatVelocity(gun, origin, point, target, true, out float flight);
            if (gun.Deck.Active && !DeckClear(u, gun, velocity))
            {
                // Dispersion is applied at release. Never scatter into the next turret.
                point = nominal;
                localOffset = default;
                velocity = CombatVelocity(gun, origin, point, target, false, out flight);
                if (!DeckClear(u, gun, velocity)) return;
            }
            if (gun == combatOvercharge)
                Fx("launch", origin, 1.5f, u.Owner, point, u.Id, slot, gun: gun, emitter: u.Def);
            else if (CombatManual(gun))
                Fx("launch", origin, gun.Kind == ShotKind.Nuke ? 4f : 2f, u.Owner, point, u.Id, slot, gun: gun, emitter: u.Def);
            else
                Fx("fire", origin, 1f, u.Owner, point, u.Id, slot, gun: gun, emitter: u.Def, barrel: barrel);

            // Preserve a visual sight on the launch tangent, including lead and elevation.
            if (mount != null) FiringPose.Fire(mount, gun, Tick, velocity, origin + velocity * flight);
            float life = CombatBallistic(gun) ? flight : Mathf.Max(.2f, Mathf.Max(flight, CombatRange(u, gun) / Mathf.Max(1f, gun.Speed)) * 1.19f + .12f);
            FreeFlight? launch = null;
            if (FreeProjectile(gun))
            {
                float gravity = CombatGravity(gun, flight);
                var path = new FreeFlight(velocity, gravity, flight);
                launch = path;
                point = path.Position(origin, flight);
                if (gravity > 0f && !CombatManual(gun))
                {
                    // A missed shell continues past the predicted contact. Allow it to
                    // descend below the waterline before retiring it without a blast.
                    float fall = Mathf.Sqrt(Mathf.Max(0f, velocity.y * velocity.y + 2f * gravity * (origin.y + .1f)));
                    life = Mathf.Max(flight, (velocity.y + fall) / gravity) + Dt;
                }
            }
            Shots.Add(new Shot
            {
                Emitter = u.Def, Source = u.Id, Slot = slot, Barrel = barrel, Origin = origin, Owner = u.Owner, Target = targetId, Gun = gun, Pos = origin, Prev = origin,
                Goal = point, TargetLocalOffset = localOffset, Velocity = velocity, Damage = damage, Life = life, Launch = launch
            });
            if (assigningSalvos) ReserveSalvo(Shots[Shots.Count - 1]);
        }

        private void CombatPull(Unit source, Unit target)
        {
            if (target.Def.Building || target.Layer == Layer.Air || target.Def.Tier >= 4 ||
                target.Def.Mass > source.Def.Mass * .48f) return;

            Vector2 delta = source.Pos - target.Pos;
            float distance = delta.magnitude;
            float step = Mathf.Min(3f, distance - source.Def.Radius - target.Def.Radius - .6f);
            if (step <= 0f) return;

            Vector2 point = target.Pos + delta * (step / distance);
            if (!Map.Pass(point, target.Layer, target.Def.Radius) ||
                !Map.Pass(Vector2.Lerp(target.Pos, point, .5f), target.Layer, target.Def.Radius)) return;
            foreach (Unit other in Nearby(point, target.Def.Radius + combatLargestRadius + 1f))
            {
                if (other == target || other.Layer == Layer.Air || other.Dead || other.Carrier != 0) continue;
                float separation = target.Def.Radius + other.Def.Radius;
                if ((other.Pos - point).sqrMagnitude < separation * separation) return;
            }
            target.Pos = point;
            target.Y = CombatAltitude(target, point);
            target.Route.Clear();
            target.NextPath = 0;
        }

        private void CombatAdvanceShots()
        {
            int count = Shots.Count;
            if (count == 0) return;
            using var allocation = new NativeArray<CombatFlight>(count, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
            var flights = allocation;
            combatThreatFlights.Clear();
            for (int i = 0; i < count; i++)
            {
                Shot shot = Shots[i];
                flights[i] = CombatPrepareFlight(shot);
                if (combatReservedTargets.Contains(shot)) combatThreatFlights.Add(shot, i);
            }
            new CombatFlightJob { Flights = flights }.Schedule(count, 64).Complete();
            for (int i = 0; i < count; i++)
            {
                Shot shot = Shots[i];
                if (!shot.Dead && CombatIntercepts(shot.Gun)) CombatAdvanceInterceptor(shot, flights[i], flights);
            }
            combatThreatFlights.Clear();
            // After interception, only damage and shield absorption can change the
            // trace. Resolve both in shot order, rechecking a victim killed earlier.
            // Legacy replays can introduce solid wrecks and always trace serially.
            bool batch = wrecksTakeSplashOnly && count >= 512;
            if (batch) FindContacts(flights, count);
            for (int i = 0; i < count; i++)
            {
                Shot shot = Shots[i];
                if (!shot.Dead && !CombatIntercepts(shot.Gun))
                    CombatAdvanceProjectile(shot, flights[i], batch ? contacts[i] : default);
            }

            if (batch) Array.Clear(contacts, 0, count);
            int write = 0;
            for (int i = 0; i < count; i++)
            {
                Shot shot = Shots[i];
                if (!shot.Dead)
                {
                    Shots[write++] = shot;
                }
                else if (combatInterceptors.TryGetValue(shot, out Shot threat))
                {
                    combatInterceptors.Remove(shot);
                    combatReservedTargets.Remove(threat);
                }
            }
            if (write < count) Shots.RemoveRange(write, count - write);
        }

        private CombatFlight CombatPrepareFlight(Shot shot)
        {
            if (shot.Dead) return default;
            Gun gun = shot.Gun;
            float elapsed = Mathf.Min(Dt, shot.Life - shot.Age);
            if (elapsed <= 0f) return default;
            if (shot.Launch is FreeFlight launch)
            {
                return new CombatFlight
                {
                    Position = CombatFloat(shot.Origin), Velocity = CombatFloat(launch.Velocity),
                    Seconds = elapsed, StartAge = shot.Age, Gravity = launch.Gravity
                };
            }
            var flight = new CombatFlight
            {
                Position = CombatFloat(shot.Pos), Velocity = CombatFloat(shot.Velocity),
                Seconds = elapsed, Gravity = CombatGravity(gun, shot.Life)
            };
            if (CombatIntercepts(gun))
            {
                if (!combatInterceptors.TryGetValue(shot, out Shot threat) || threat.Dead) return default;
                float speed = shot.Velocity.magnitude;
                Vector3 relative = threat.Pos - shot.Pos;
                Vector3 lead = threat.Velocity * Mathf.Min(.8f, relative.magnitude / Mathf.Max(1f, speed));
                flight.Course = CombatFloat(relative + lead);
                flight.Turn = (gun.Turn > 0f ? gun.Turn : 290f) * Mathf.Deg2Rad * elapsed;
                shot.Goal = threat.Pos;
            }
            else if (CombatGuided(gun))
            {
                Unit target = Get(shot.Target);
                if (target != null && target.Carrier == 0 && (gun.Hits & CombatCategory(target)) != 0)
                {
                    shot.Goal = CombatTargetPoint(gun, target);
                    if (!UseCenterAim) shot.Goal += Quaternion.AngleAxis(target.Facing, Vector3.up) * shot.TargetLocalOffset;
                    flight.Course = CombatFloat(shot.Goal - shot.Pos);
                    flight.Turn = gun.Turn * Mathf.Deg2Rad * elapsed;
                    flight.Planar = gun.HighArc || gun.Kind == ShotKind.Tactical ? (byte)1 : (byte)0;
                }
            }
            return flight;
        }

        private static float3 CombatFloat(Vector3 vector) => new float3(vector.x, vector.y, vector.z);
        private static Vector3 CombatVector(float3 vector) => new Vector3(vector.x, vector.y, vector.z);

        struct ContactTrace
        {
            public Unit Victim;
            public Vector3 End;
            public float Fraction, Sweep;
            public bool Ready;
        }

        ContactTrace[] contacts;

        void FindContacts(NativeArray<CombatFlight> flights, int count)
        {
            if (contacts == null || contacts.Length < count) contacts = new ContactTrace[Mathf.NextPowerOfTwo(count)];
            for (int i = 0; i < count; i++)
            {
                contacts[i].End = CombatVector(flights[i].Position);
                if (Shots[i].Launch.HasValue) contacts[i].Sweep = flights[i].Seconds / Dt;
            }

            // Keep the same managed float operations on every peer. Burst float
            // reductions can round sphere intersections differently from Mono.
            const int batch = 128;
            Parallel.For(0, (count + batch - 1) / batch, slice =>
            {
                int end = Math.Min(count, (slice + 1) * batch);
                for (int i = slice * batch; i < end; i++)
                {
                    Shot s = Shots[i];
                    if (s.Dead || CombatIntercepts(s.Gun)) continue;
                    ref ContactTrace trace = ref contacts[i];
                    trace.Fraction = CombatFirstContact(s.Pos, trace.End, s.Gun,
                        s.Source, s.Owner, out trace.Victim, trace.Sweep);
                    trace.Ready = true;
                }
            });
        }

        private void CombatAdvanceProjectile(Shot shot, CombatFlight flight, ContactTrace contact)
        {
            if (flight.Seconds <= 0f)
            {
                shot.Dead = true;
                return;
            }

            Gun gun = shot.Gun;
            shot.Prev = shot.Pos;
            Vector3 end = CombatVector(flight.Position);
            shot.Velocity = CombatVector(flight.Velocity);
            shot.Age += flight.Seconds;
            if (shot.Launch.HasValue) contact.Sweep = flight.Seconds / Dt;
            shot.Pos = CombatTrace(shot.Prev, end, gun, shot.Source, shot.Owner, ref shot.Damage,
                out Unit victim, out float fraction, contact);
            if (SiegeRules && gun.Battery && shot.Barrel == 0 && Config.Fog) ObserveShell(shot);
            bool impacted = (shot.Pos - end).sqrMagnitude > .000001f || victim != null || shot.Damage <= 0f;
            bool expired = shot.Age >= shot.Life - .00001f;
            bool beyondMap = !CombatOnMap(new Vector2(shot.Pos.x, shot.Pos.z));
            if (impacted || expired || beyondMap)
            {
                shot.Dead = true;
                if (shot.Launch is FreeFlight launch)
                {
                    shot.ContactSeconds = fraction * flight.Seconds;
                    shot.Age -= flight.Seconds - shot.ContactSeconds;
                    shot.Velocity.y = launch.Velocity.y - launch.Gravity * shot.Age;
                }
                bool timed = expired && CombatBallistic(gun) && (!shot.Launch.HasValue || CombatManual(gun));
                if (shot.Damage > 0f && (impacted || timed) && !beyondMap)
                    CombatImpact(gun, shot.Pos, shot.Damage, shot.Source, shot.Owner, victim, shot);
                else if (shot.Source > 0 && impacted && !beyondMap)
                    Fx("tracer", shot.Pos, .13f, shot.Owner, flight: shot);
            }
        }

        static bool DeckClear(Unit unit, Gun gun, Vector3 direction)
        {
            SolveAngles(direction, unit.Facing + gun.Bearing, out float yaw, out float pitch);
            return pitch >= -gun.Deck.Depression && CombatInArc(unit, gun, yaw);
        }

        static Vector3 DeckOutlet(Unit unit, Gun gun, Vector3 pivot, Vector3 aim, int barrel, int barrels)
        {
            Vector3 forward = new Vector3(aim.x, 0, aim.z).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, forward);
            DeckMount seat = gun.Deck;
            return pivot + unit.Def.Radius * (forward * seat.Hinge + aim.normalized * seat.Length +
                side * seat.Lane(barrel, Mathf.Clamp(barrels, 1, 8)));
        }

        private void CombatIntercept(Unit u, Mount mount, Gun gun, int slot)
        {
            if (gun.Kind == ShotKind.AntiNuke && u.Ammo <= 0) return;
            Shot threat = null;
            float best = float.PositiveInfinity;
            Vector3 origin = CombatMuzzle(u, gun);
            if (gun.Kind == ShotKind.AntiTorpedo) origin.y = Mathf.Min(-.25f, origin.y);

            int count = Shots.Count;
            for (int i = 0; i < count; i++)
            {
                Shot candidate = Shots[i];
                if (candidate.Dead || candidate.Owner < 0 || Allies(u.Owner, candidate.Owner) ||
                    combatReservedTargets.Contains(candidate) || !CombatCompatibleInterception(gun.Kind, candidate.Gun.Kind)) continue;
                Vector2 position = new Vector2(candidate.Pos.x, candidate.Pos.z);
                if (!CombatInRange(u, gun, position)) continue;

                float distance = (candidate.Pos - origin).sqrMagnitude;
                float reach = CombatRange(u, gun) * 1.3f;
                if (distance > reach * reach) continue;
                if (distance >= best) continue;
                best = distance;
                threat = candidate;
            }
            if (threat == null) return;

            Vector3 offset = threat.Pos - origin;
            float speed = Mathf.Max(10f, gun.Speed);
            Vector3 aim = offset + threat.Velocity * Mathf.Min(1.5f, offset.magnitude / speed);
            SolveAngles(aim, mount.Yaw, out float yaw, out float pitch);
            bool aligned = AimAngles(u, mount, gun, yaw, pitch);
            FiringPose.TrackInterceptor(mount, gun, Tick, u.Facing, yaw, pitch);
            if (!aligned) return;
            if (gun.Deck.Active) origin = DeckOutlet(u, gun, origin, aim, 0, 1);
            Vector3 velocity = aim.normalized * speed;
            Shot interceptor = new Shot
            {
                Emitter = u.Def, Source = u.Id, Slot = slot, Origin = origin, Owner = u.Owner, Gun = gun, Pos = origin, Prev = origin, Velocity = velocity,
                Goal = threat.Pos, Damage = gun.Damage, Life = Mathf.Clamp(CombatRange(u, gun) / speed * 2.75f, .85f, 8f)
            };
            if (gun.Kind == ShotKind.AntiNuke) u.Ammo--;
            mount.Cooldown = CombatReload(u, gun);
            combatReservedTargets.Add(threat);
            combatInterceptors.Add(interceptor, threat);
            Shots.Add(interceptor);
            FiringPose.Fire(mount, gun, Tick, velocity, origin + aim);
            Fx("launch", origin, 1f, u.Owner, threat.Pos, u.Id, slot, gun: gun, emitter: u.Def);
        }

        private static bool CombatCompatibleInterception(ShotKind defender, ShotKind threat)
        {
            switch (defender)
            {
                case ShotKind.AntiMissile: return threat == ShotKind.Tactical || threat == ShotKind.Rocket;
                case ShotKind.AntiTorpedo: return threat == ShotKind.Torpedo;
                case ShotKind.AntiNuke: return threat == ShotKind.Nuke;
                default: return false;
            }
        }

        private void CombatAdvanceInterceptor(Shot interceptor, CombatFlight flight, NativeArray<CombatFlight> flights)
        {
            if (flight.Seconds <= 0f || !combatInterceptors.TryGetValue(interceptor, out Shot threat) ||
                threat.Dead || !combatThreatFlights.TryGetValue(threat, out int targetIndex))
            {
                interceptor.Dead = true;
                return;
            }

            interceptor.Velocity = CombatVector(flight.Velocity);
            interceptor.Prev = interceptor.Pos;
            interceptor.Pos = CombatVector(flight.Position);
            interceptor.Age += flight.Seconds;

            CombatFlight threatFlight = flights[targetIndex];
            float terrain = CombatTerrainFraction(interceptor.Prev, interceptor.Pos, interceptor.Gun, 1f);
            if (threatFlight.Seconds <= 0f)
            {
                interceptor.Dead = true;
                return;
            }

            float overlap = Mathf.Min(flight.Seconds, threatFlight.Seconds);
            float interceptorPortion = overlap / flight.Seconds;
            Vector3 interceptorEnd = Vector3.Lerp(interceptor.Prev, interceptor.Pos, interceptorPortion);
            Vector3 threatEnd = Vector3.Lerp(threat.Pos, CombatVector(threatFlight.Position), overlap / threatFlight.Seconds);
            float radius = threat.Gun.Kind == ShotKind.Nuke ? 3.5f : 1.55f;
            if (CombatSphere(interceptor.Prev - threat.Pos, interceptorEnd - threatEnd, Vector3.zero, radius, out float fraction) &&
                fraction * interceptorPortion <= terrain)
            {
                interceptor.Dead = threat.Dead = true;
                // Both shots retire before the normal projectile pass. Preserve their
                // final segments for interpolation, including same-tick launches.
                threat.Prev = threat.Pos;
                threat.Pos = Vector3.Lerp(threat.Prev, threatEnd, fraction);
                threat.Velocity = CombatVector(threatFlight.Velocity);
                threat.ContactSeconds = overlap * fraction;
                threat.Age += threat.ContactSeconds;
                Fx("tracer", threat.Pos, .13f, threat.Owner, flight: threat);
                Fx("blast", Vector3.Lerp(interceptor.Prev, interceptorEnd, fraction), radius, interceptor.Owner,
                    slot: interceptor.Slot, flight: interceptor, gun: interceptor.Gun);
            }
            else if (terrain < 1f) interceptor.Dead = true;
        }

        private void CombatSweep(Unit source, int slot, Gun gun, Unit target, Vector3 origin, Vector3 point,
            bool aligned, float pulseDamage = 0)
        {
            Mount mount = source.Mounts[slot];
            if (mount.BeamEnd.HasValue)
            {
                // Only a real discharge can ignite the beam. Later pulses keep the same animation clock.
                mount.Sweep ??= new BeamSweep();
                mount.Sweep.Miss = false;
                if (!mount.Sweep.Previous.HasValue || gun.BeamTicks > 0 &&
                    (!gun.Sweeping || Tick - mount.Sweep.Started >= gun.BeamTicks))
                    mount.Sweep.Started = Tick;
            }
            else
            {
                if (mount.Sweep?.Previous == null) return;
                if (!aligned)
                {
                    Vector3 direction = Quaternion.Euler(-mount.Pitch, mount.Yaw, 0) * Vector3.forward;
                    float reach = CombatRange(source, gun);
                    if (gun.BeamTicks == 0) reach = Mathf.Max(reach, (point - origin).magnitude);
                    point = origin + direction * reach;
                }
                else if (!UseCenterAim && target != null)
                {
                    // Follow the same spot on a moving target until the next pulse.
                    Vector3 offset = CombatAimOffset(mount.Fired, source.Id, slot, gun, target, origin, point);
                    if (!gun.Deck.Active || DeckClear(source, gun, point + offset - origin)) point += offset;
                }

                if (gun.Deck.Active)
                {
                    Vector3 aim = point - origin;
                    if (!DeckClear(source, gun, aim)) return;
                    origin = DeckOutlet(source, gun, origin, aim, 0, 1);
                    if (Vector3.Dot(aim, point - origin) <= 0 || !DeckClear(source, gun, point - origin)) return;
                }

                // Resolve a pulse against the first thing the moving beam actually
                // crosses. Between pulses the same trace is purely visual.
                Vector3 end;
                Unit victim;
                if (pulseDamage > 0)
                {
                    end = CombatTrace(origin, point, gun, source.Id, source.Owner, ref pulseDamage, out victim, out float fraction);
                    // An aligned ground order has an impact even without a unit at its endpoint.
                    mount.Sweep.Miss = !aligned && victim == null && fraction >= 1f;
                    if (!mount.Sweep.Miss && pulseDamage > 0)
                        CombatImpact(gun, end, pulseDamage, source.Id, source.Owner, victim, slot: slot);
                }
                else
                {
                    float nearest = CombatFirstContact(origin, point, gun, source.Id, source.Owner, out victim);
                    Unit shield = CombatFindBubble(origin, point, source.Owner, -1, nearest, out float contact);
                    mount.Sweep.Miss = !aligned && shield == null && victim == null && nearest >= 1f;
                    if (shield != null) victim = null;
                    end = Vector3.Lerp(origin, point, shield != null ? contact : nearest);
                }
                mount.BeamVictim = victim?.Id ?? 0;
                mount.BeamEnd = ImpactEffectPoint(victim, end);
            }
            SweepingBeams.Add((source, slot));
        }

        private float CombatFirstContact(Vector3 start, Vector3 end, Gun gun, int source, int owner, out Unit victim, float sweep = 0f)
        {
            float nearest = CombatTerrainFraction(start, end, gun, TerrainTraceSpacing);
            victim = null;
            if (gun.Kind != ShotKind.Nuke)
            {
                Vector2 center = new Vector2((start.x + end.x) * .5f, (start.z + end.z) * .5f);
                float search = new Vector2(end.x - start.x, end.z - start.z).magnitude * .5f;
                if (sweep > 0f) search += combatLargestStep;
                foreach (Unit candidate in Nearby(center, search + combatLargestRadius + 2.6f))
                {
                    if (wrecksTakeSplashOnly && candidate.Role == Role.Wreck) continue;
                    if (candidate.Id == source || candidate.Dead || candidate.Carrier != 0 ||
                        !CombatDamageEligible(owner, candidate, gun.Hits, gun.FriendlyFire)) continue;
                    float radius = Mathf.Max(.35f, candidate.Def.Radius);
                    Vector3 body = CombatCenter(candidate);
                    // In the moving body's frame its sphere is stationary for the tick.
                    Vector3 relativeStart = start, relativeEnd = end;
                    if (sweep > 0f)
                    {
                        Vector3 step = body - CombatCenter(candidate, candidate.Prev, candidate.PrevHeight);
                        relativeStart += step;
                        if (sweep < 1f) relativeEnd += step * (1f - sweep);
                    }
                    if (!CombatSphere(relativeStart, relativeEnd, body, radius, out float t) || t > nearest ||
                        t == nearest && victim != null && candidate.Id >= victim.Id) continue;
                    nearest = t;
                    victim = candidate;
                }
            }

            return nearest;
        }

        private Vector3 CombatTrace(Vector3 start, Vector3 end, Gun gun, int source, int owner, ref float damage,
            out Unit victim, out float nearest, ContactTrace trace = default)
        {
            victim = trace.Victim;
            nearest = !trace.Ready || victim?.Dead == true
                ? CombatFirstContact(start, end, gun, source, owner, out victim, trace.Sweep) : trace.Fraction;
            float shieldMultiplier = gun.Kind == ShotKind.Disruptor ? 2.8f : 1f;
            float traced = -1f;
            while (damage > 0f)
            {
                Unit shield = CombatFindBubble(start, end, owner, traced, nearest, out float contact);
                if (shield == null) break;
                damage = CombatAbsorb(shield, damage, shieldMultiplier, Vector3.Lerp(start, end, contact));
                if (damage <= .001f)
                {
                    damage = 0f;
                    victim = null;
                    nearest = contact;
                    return Vector3.Lerp(start, end, contact);
                }
                traced = contact;
            }
            return Vector3.Lerp(start, end, nearest);
        }

        private Unit CombatFindBubble(Vector3 start, Vector3 end, int owner, float after, float before, out float contact)
        {
            Unit best = null;
            contact = before;
            foreach (Unit shield in combatBubbles)
            {
                if (shield.Dead || !shield.Powered || shield.Shield <= 0f || owner >= 0 && Allies(owner, shield.Owner)) continue;
                Vector3 center = CombatCenter(shield);
                float radius = shield.Def.Bubble;
                if ((start - center).sqrMagnitude < radius * radius ||
                    !CombatSphere(start, end, center, radius, out float t) || t < after || t > contact ||
                    t == contact && best != null && shield.Id >= best.Id) continue;
                contact = t;
                best = shield;
            }
            return best;
        }

        private static bool CombatSphere(Vector3 start, Vector3 end, Vector3 center, float radius, out float fraction)
        {
            fraction = 0f;
            Vector3 offset = start - center;
            float c = offset.sqrMagnitude - radius * radius;
            if (c <= 0f) return true;
            Vector3 delta = end - start;
            float a = delta.sqrMagnitude;
            float b = Vector3.Dot(offset, delta);
            if (a < .0000001f || b >= 0f) return false;
            float discriminant = b * b - a * c;
            if (discriminant < 0f) return false;
            fraction = (-b - Mathf.Sqrt(discriminant)) / a;
            return fraction >= 0f && fraction <= 1f;
        }

        private enum ShotPath { Unavailable, Obstructed, Clear }

        // Trace the nominal shot, without consuming any of the salvo's random spread.
        // Guided shots steer back to the contact. Shells follow the same chords as the flight job.
        private ShotPath CombatShotPath(Vector3 origin, Gun gun, Unit target)
        {
            Vector3 point = CombatTargetPoint(gun, target);
            Vector3 center = CombatCenter(target);
            Vector3 velocity = CombatVelocity(gun, origin, point, target, false, out float flight);
            if (gun.Elevation < 90f && Mathf.Abs(CombatPitch(velocity, out _)) > gun.Elevation + .01f)
                return ShotPath.Unavailable;
            float gravity = CombatGravity(gun, flight);
            bool predict = gravity > 0f || !CombatRay(gun) && !CombatGuided(gun);
            if (predict)
            {
                Vector3 end = origin + velocity * flight;
                end.y -= .5f * gravity * flight * flight;
                center += end - point;
                point = end;
            }

            Vector3 start = origin;
            int steps = predict ? Mathf.Max(1, Mathf.CeilToInt(flight / Dt)) : 1;
            for (int i = 1; i <= steps; i++)
            {
                Vector3 end = point;
                if (i < steps)
                {
                    float seconds = i * Dt;
                    end = origin + velocity * seconds;
                    end.y -= .5f * gravity * seconds * seconds;
                }
                float terrain = CombatTerrainFraction(start, end, gun, TerrainTraceSpacing);
                if (terrain < 1f)
                {
                    // A hit on the near face of the hull, or within splash reach, is still effective.
                    float radius = Mathf.Max(.35f, target.Def.Radius);
                    if (gun.Splash > 0f) radius = Mathf.Max(radius, gun.Splash + .7f * target.Def.Radius);
                    return (Vector3.Lerp(start, end, terrain) - center).sqrMagnitude < radius * radius
                        ? ShotPath.Clear : ShotPath.Obstructed;
                }
                start = end;
            }
            return ShotPath.Clear;
        }

        private float CombatTerrainFraction(Vector3 start, Vector3 end, Gun gun, float resolution)
        {
            float span = new Vector2(end.x - start.x, end.z - start.z).magnitude;
            int steps = Mathf.Max(1, Mathf.CeilToInt(span / resolution));
            bool water = gun.Kind != ShotKind.Torpedo && gun.Kind != ShotKind.AntiTorpedo && (gun.Hits & Targets.Sub) == 0;
            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps;
                if (!CombatBuried(Vector3.Lerp(start, end, t), water)) continue;
                float previous = (i - 1f) / steps;
                for (int refine = 0; refine < 4; refine++)
                {
                    float mid = (t + previous) * .5f;
                    if (CombatBuried(Vector3.Lerp(start, end, mid), water)) t = mid;
                    else previous = mid;
                }
                return t;
            }
            return 1f;
        }

        private bool CombatBuried(Vector3 point, bool water)
        {
            float ground = Map.Height(new Vector2(point.x, point.z));
            return point.y < (water ? Mathf.Max(0f, ground) : ground) - .025f;
        }

        private bool CombatDamageEligible(int owner, Unit victim, Targets hits, bool friendlyFire)
        {
            return (hits & CombatCategory(victim)) != 0 && (friendlyFire || owner < 0 ||
                victim.Owner < 0 || !Allies(owner, victim.Owner));
        }

        private Vector3 ImpactEffectPoint(Unit target, Vector3 hit)
        {
            if (target == null || target.Shield > 0) return hit;
            float radius = target.Def.Radius;
            var center = new Vector3(target.Pos.x, FloatingDeck(target, target.Y) ? .4f : target.Y, target.Pos.y);
            Quaternion facing = Quaternion.AngleAxis(target.Facing, Vector3.up);
            Vector3 local = Quaternion.Inverse(facing) * (hit - center) / Mathf.Max(.01f, radius);
            if (target.Role == Role.Factory)
            {
                local.x = Mathf.Clamp(local.x, -.66f, .66f);
                local.z = Mathf.Clamp(local.z, -.71f, -.14f);
                local.y = Mathf.Clamp(local.y, .2f, target.Def.FactoryRoof);
            }
            else if (target.Layer != Layer.Air && target.Role is
                (Role.Heavy or Role.Tank or Role.Artillery or Role.AA or Role.Engineer))
            {
                local = GroundFrame.For(target.Role, target.Def.Tier, target.Def.Faction).Contact(local);
            }
            else if (target.Role == Role.Commander || target.Role == Role.Walker)
            {
                float scale = target.Role == Role.Commander ? 1.28f : 1;
                local = new Vector3(local.x * .32f, Mathf.Clamp(local.y, .87f, 1.61f), local.z * .28f) * scale;
            }
            else
            {
                bool ship = !UseCenterAim && !target.Def.Building && (target.Def.Layer is Layer.Naval or Layer.Sub || target.Role == Role.Destroyer);
                local.x *= ship ? target.Role switch
                {
                    Role.Carrier or Role.Battleship => .32f,
                    Role.Cruiser or Role.Destroyer => .24f,
                    Role.Submarine or Role.MissileSub => .16f,
                    _ => .20f
                } : .46f;
                local.z *= ship ? 1.18f : .52f;
                local.y = target.Layer switch
                {
                    Layer.Air or Layer.Sub => Mathf.Clamp(local.y, -.10f, .10f),
                    Layer.Naval => Mathf.Clamp(local.y, -.09f, .22f),
                    Layer.Amphibious when FloatingDeck(target, target.Y) => Mathf.Clamp(local.y, -.09f, .22f),
                    _ => Mathf.Clamp(local.y, .19f, target.Def.Building ? .59f : .42f)
                };
            }
            local.y *= Mathf.Lerp(.1f, 1, target.Progress);
            return center + facing * (local * radius);
        }

        private Vector3? DirectTerrainImpact(Vector3 point, Unit victim, bool groundAim)
        {
            if (victim != null) return null;
            float height = Map.Height(new Vector2(point.x, point.z));
            // Ground orders end just above the surface. Allow for flight integration rounding only there.
            if (groundAim) height += GroundAimOffset + .001f;
            return point.y <= height ? point : null;
        }

        private static float OverchargeLimit(Unit victim, float damage)
        {
            if (victim.Role == Role.Commander) return Mathf.Min(400f, damage);
            return victim.Def.Building ? Mathf.Min(800f, damage) : damage;
        }

        private void CombatImpact(Gun gun, Vector3 point, float damage, int source, int owner, Unit victim, Shot flight = null, int slot = 0)
        {
            Vector3 contact = ImpactEffectPoint(victim, point);
            Spec emitter = flight?.Emitter ?? Get(source)?.Def;
            slot = flight?.Slot ?? slot;
            if (Doctrines && !FieldSupport && emitter?.Id == "3.arty1" && gun == emitter.Guns[0])
            {
                Fx("blast", contact, gun.Splash, owner, flight: flight, gun: gun,
                    slot: slot, emitter: emitter, terrainImpact: point);
                SeedSpores(new Vector2(point.x, point.z), source, owner);
                return;
            }
            float shieldMultiplier = gun.Kind == ShotKind.Disruptor ? 2.8f : 1f;
            if (gun.Splash > 0f)
            {
                // Keep the visual chain on actual splash victims, even when the shot kills them.
                Unit[] arcs = gun.Kind == ShotKind.Disruptor && emitter?.Tier >= 3
                    ? new Unit[emitter.Tier == 4 ? 5 : 3] : null;
                Fx(gun.Kind == ShotKind.Nuke ? "nuke" : "blast", contact, gun.Splash, owner, flight: flight, gun: gun,
                    slot: slot, emitter: emitter, arcTargets: arcs, terrainImpact: point);
                CombatArea(point, gun.Splash, damage, source, owner, gun.Hits, gun.FriendlyFire, victim, shieldMultiplier, arcs, gun);
            }
            else
            {
                Fx("hit", contact, Mathf.Clamp(Mathf.Sqrt(damage) * .085f, .35f, 2f), owner,
                    slot: slot, flight: flight, gun: gun, emitter: emitter,
                    terrainImpact: DirectTerrainImpact(point, victim, flight?.Target == 0));
            }
            if (victim != null)
            {
                if (useCombatProfiles && gun == combatOvercharge) damage = OverchargeLimit(victim, damage);
                float remainder = CombatAbsorb(victim, damage, shieldMultiplier, point);
                DamageAndDebuff(victim, remainder, source, owner, gun);
            }
            if (!CombatRay(gun)) CombatModEffect(gun, contact, owner);
        }

        private void CombatModEffect(Gun gun, Vector3 point, int owner)
        {
            if (gun.Effect != null && gun.Effect.StartsWith("mod:", StringComparison.Ordinal))
                Fx(gun.Effect, point, Mathf.Max(.45f, gun.Splash), owner);
        }

        private void CombatArea(Vector3 point, float radius, float damage, int source, int owner,
            Targets hits, bool friendlyFire, Unit excluded, float shieldMultiplier, Unit[] arcs = null, Gun gun = null)
        {
            Vector2 center = new Vector2(point.x, point.z);
            int arcCount = 0;
            // A moving victim can leave a wreck in a cell this blast hasn't visited yet.
            int firstNewId = nextId;
            foreach (Unit victim in Nearby(center, radius + combatLargestRadius + 2.5f))
            {
                if (victim.Id == source && gun != null && gun.Deck.Active) continue;
                if (victim.Role == Role.Wreck && (!wrecksTakeSplashOnly || victim.Id >= firstNewId)) continue;
                if (victim == excluded || victim.Dead || victim.Carrier != 0 ||
                    !CombatDamageEligible(owner, victim, hits, friendlyFire)) continue;
                Vector3 body = CombatCenter(victim);
                float distance = Mathf.Max(0f, (body - point).magnitude - victim.Def.Radius * .7f);
                if (distance >= radius) continue;
                float power = damage * (1f - .78f * distance / radius);
                if (useCombatProfiles && gun == combatOvercharge) power = OverchargeLimit(victim, power);
                float previous = -1f;
                while (power > .001f)
                {
                    Unit bubble = CombatFindBubble(point, body, owner, previous, 1f, out float contact);
                    if (bubble == null) break;
                    if ((body - CombatCenter(bubble)).sqrMagnitude < bubble.Def.Bubble * bubble.Def.Bubble)
                        power = CombatAbsorb(bubble, power, shieldMultiplier, Vector3.Lerp(point, body, contact));
                    previous = contact + .00001f;
                }
                if (arcs != null && arcCount < arcs.Length && power > .001f && !victim.Def.Debris)
                    arcs[arcCount++] = victim;
                power = CombatAbsorb(victim, power, shieldMultiplier, body);
                DamageAndDebuff(victim, power, source, owner, gun);
            }
        }
    }
}
