using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tide
{
    public sealed partial class Fleet
    {
        enum Plume { Crest, Exhaust, Dust, Step, Wash, Bubbles, Tread, Tire, Mist, Stack }

        struct TrailStamp
        {
            public int Source;
            public Plume Kind;
            public Vector3 Position, Drift;
            public Quaternion Rotation;
            public float Born, Lifetime, Width, Length, Opacity, Seed;
            public Color32 Drive;
        }

        struct TrailSource
        {
            public int Id;
            public int NextExhaust;
            public Plume Kind;
            public Vector3 Position;
            public Quaternion Attitude;
            public float Clock, Yaw, Residual, RightResidual, VentTime;
        }

        const int SourceCapacity = 8192;
        readonly Dictionary<int, int> trailIndex = new Dictionary<int, int>(SourceCapacity);
        readonly TrailSource[] trailSources = new TrailSource[SourceCapacity];
        readonly TrailStamp[] trailStamps = new TrailStamp[16384];
        int trailHead, trailCount, nextSource, trailViewer, trailBudget;
        float trailClock, previousClock, trailVisibility;
        Vector3 trailEye;
        Material trailMaterial;
        Batch trailBatch;

        void BeginTrails(Camera camera, Game game)
        {
            float clock = game.VisualTime;
            if (trailViewer != game.Viewer || clock < trailClock)
            {
                trailViewer = game.Viewer;
                trailIndex.Clear();
                trailHead = trailCount = nextSource = 0;
            }
            if (clock != trailClock)
            {
                previousClock = trailClock;
                trailClock = clock;
            }
            trailVisibility = Mathf.InverseLerp(88, 43, camera.orthographicSize);
            if (trailVisibility <= 0) return;
            trailBudget = 1024 + (int)(3072 * trailVisibility);
            trailEye = camera.transform.position;
            while (trailCount > 0)
            {
                ref TrailStamp first = ref trailStamps[(trailHead + trailStamps.Length - trailCount) % trailStamps.Length];
                if (trailClock < first.Born + first.Lifetime) break;
                trailCount--;
            }
            if (trailBatch != null) return;
            trailMaterial = MakeMaterial(Resources.Load<Shader>("TideFleet/Trail"), "Fleet trails");
            trailMaterial.SetTexture("_Weather", weather);
            var patch = new Forge();
            patch.Quad(V(-1, 0, 1), V(1, 0, 1), V(1, 0, -1), V(-1, 0, -1), Dark, Vector3.up);
            trailBatch = new Batch(patch.Finish("Trail patch"), trailMaterial, ShadowCastingMode.Off);
        }

        int TrailCursor(int id)
        {
            if (trailIndex.TryGetValue(id, out int slot)) return slot;
            for (int attempt = 0; attempt < 4; attempt++)
            {
                slot = nextSource;
                nextSource = (slot + 1) % trailSources.Length;
                ref TrailSource old = ref trailSources[slot];
                if (trailIndex.Count == trailSources.Length)
                {
                    if (old.Clock == trailClock || old.Clock == previousClock) continue;
                    trailIndex.Remove(old.Id);
                }
                trailIndex.Add(id, slot);
                old = new TrailSource { Id = id, Clock = float.NegativeInfinity };
                return slot;
            }
            return -1;
        }

        static Quaternion PrintSlope(Game game, Vector2 point, float radius)
        {
            float span = Mathf.Max(.21f, radius);
            float dx = game.SurfaceHeight(point + Vector2.right * span) - game.SurfaceHeight(point - Vector2.right * span);
            float dz = game.SurfaceHeight(point + Vector2.up * span) - game.SurfaceHeight(point - Vector2.up * span);
            return Quaternion.FromToRotation(Vector3.up, V(-dx, 2 * span, -dz));
        }

        void Trail(Game game, Camera camera, Unit u, Design design, Vector3 position, Quaternion orientation,
            float yaw, float scale, float movement, float alpha, Stride stride)
        {
            if (u.Cloaked && !world.Allies(trailViewer, u.Owner)) return;
            Color drive = PowerColor(u.Def.Faction);
            drive.a = u.Enabled ? movement : 0;
            if (stride != null)
            {
                void Touchdown(ref Leg leg)
                {
                    if (leg.Touch != trailClock) return;
                    leg.Touch = -1;
                    if (game.SurfaceHeight(leg.Print) < .01f) return;
                    Deposit(game, u, design, Plume.Step, V(leg.Print.x, 0, leg.Print.y), leg.Yaw, trailClock,
                        scale, movement, alpha, drive, 0);
                }
                Touchdown(ref stride.Left);
                Touchdown(ref stride.Right);
                return;
            }
            Plume kind;
            if (u.Layer == Layer.Air)
            {
                if (drive.a <= 0 || design.Exhausts == null || design.Exhausts.Count == 0) return;
                Exhaust(camera, u, design, position, orientation, scale, drive, alpha);
                kind = Plume.Mist;
            }
            else if (game.SurfaceHeight(P(position.x, position.z)) < 0)
            {
                if (u.Launch != null && position.y > .15f) return;
                if (position.y < -design.Draft * scale - .15f)
                {
                    if (u.Layer != Layer.Sub && u.Def.Layer is not (Layer.Sub or Layer.Naval)
                        && u.Role != Role.Destroyer) return;
                    kind = Plume.Bubbles;
                }
                else kind = Plume.Crest;
            }
            else kind = design.Contact.Kind;

            int slot = TrailCursor(u.Id);
            if (slot < 0) return;
            ref TrailSource source = ref trailSources[slot];
            if (source.Clock == trailClock) return;
            float dt = trailClock - source.Clock;
            float distance = Vector2.Distance(P(source.Position.x, source.Position.z), P(position.x, position.z));
            bool continuous = source.Clock == previousClock && source.Kind == kind && dt <= .4f &&
                distance <= .35f * scale + 1.7f * u.Def.Speed * dt;
            if (kind == Plume.Step)
            {
                if (!tracks.TryGetValue(u, out var walker) || walker.Estuary == null) return;
                foreach (Leg pad in walker.Estuary.Pads)
                {
                    if (pad.Touch != trailClock) continue;
                    Deposit(game, u, design, kind, V(pad.Print.x, 0, pad.Print.y), pad.Yaw,
                        trailClock, scale, movement, alpha, drive, design.Contact.Belt);
                }
            }
            else if (continuous)
            {
                float spacing = scale * (kind switch
                {
                    Plume.Crest => .29f,
                    Plume.Bubbles => .39f,
                    Plume.Mist => .48f,
                    _ => .60f
                });
                bool rolling = kind == Plume.Tread || kind == Plume.Tire;
                if (rolling && u.Def.Tier == 4 && u.Def.Faction == 0 && trailClock >= source.VentTime)
                {
                    source.VentTime = trailClock + .21f;
                    float top = u.Role == Role.Ark ? .847f : .938f;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 vent = Vector3.Scale(design.Profile, V(side * .69f, top + .05f, -.184f));
                        Deposit(game, u, design, Plume.Stack, position + orientation * (vent * scale),
                            yaw, trailClock, scale, movement, alpha, drive, 0);
                    }
                }
                float axle = design.Contact.Axle, belt = design.Contact.Belt;
                for (int rail = 0; rail < (rolling ? 2 : 1); rail++)
                {
                    Vector3 from = source.Position, to = position;
                    float advance = distance;
                    float start = source.Residual;
                    if (rolling)
                    {
                        float rear = design.Length * (kind == Plume.Tire ? .55f : .60f);
                        Vector3 offset = V(rail == 0 ? -axle : axle, 0, -rear) * scale;
                        from += source.Attitude * offset;
                        to += orientation * offset;
                        advance = Vector2.Distance(P(from.x, from.z), P(to.x, to.z));
                        if (rail == 1) start = source.RightResidual;
                    }
                    if (advance < .000001f) continue;
                    int count = Mathf.FloorToInt((advance + start) / spacing);
                    for (int i = 1; i <= count; i++)
                    {
                        float f = (i * spacing - start) / advance;
                        Vector3 center = Vector3.Lerp(from, to, f);
                        float angle = rolling ? Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg
                            : Mathf.LerpAngle(source.Yaw, yaw, f);
                        float born = Mathf.Lerp(source.Clock, trailClock, f);
                        Quaternion attitude = default;
                        if (kind == Plume.Mist)
                        {
                            if (source.NextExhaust >= design.Exhausts.Count) source.NextExhaust = 0;
                            var outlet = design.Exhausts[source.NextExhaust++];
                            attitude = Quaternion.Slerp(source.Attitude, orientation, f);
                            center += attitude * (outlet.Point * scale);
                        }
                        Deposit(game, u, design, kind, center, angle, born, scale, movement, alpha, drive, belt, attitude);
                    }
                    float residual = advance + start - count * spacing;
                    if (rail == 0) source.Residual = residual;
                    else source.RightResidual = residual;
                }
            }
            else source.Residual = source.RightResidual = 0;
            source.Position = position;
            source.Attitude = orientation;
            source.Yaw = yaw;
            source.Clock = trailClock;
            source.Kind = kind;
        }

        void Deposit(Game game, Unit u, Design design, Plume kind, Vector3 center, float yaw, float born,
            float scale, float movement, float alpha, Color drive, float belt, Quaternion attitude = default)
        {
            Quaternion heading = kind == Plume.Mist ? attitude : Quaternion.Euler(0, yaw, 0);
            Vector3 right = heading * Vector3.right;
            Vector3 ahead = heading * Vector3.forward;
            float opacity = alpha * Mathf.Sqrt(movement);
            float length = design.Length * scale;
            void Mark(Plume plume, Vector3 at, Quaternion rotation, float w, float l, float life, float strength, Vector3 drift)
            {
                ref TrailStamp stamp = ref trailStamps[trailHead];
                uint hash = unchecked((uint)(u.Id * 173 + trailHead) * 2654435761u);
                stamp = new TrailStamp
                {
                    Source = u.Id, Kind = plume, Position = at, Rotation = rotation, Drift = drift,
                    Width = w * scale, Length = l * scale, Born = born, Lifetime = life,
                    Opacity = strength, Seed = (hash >> 8) / 16777216f, Drive = drive
                };
                trailHead = (trailHead + 1) % trailStamps.Length;
                if (trailCount < trailStamps.Length) trailCount++;
            }

            if (kind == Plume.Crest)
            {
                center.y = .044f;
                Vector2 keels = design.TwinKeels * (design.Profile.x * scale);
                center += right * keels.x;
                float bowSpan = keels.y > 0 ? keels.y : design.Width * .52f * scale;
                float sternSpan = keels.y > 0 ? keels.y : design.Width * .22f * scale;
                float life = 3.6f + .82f * design.Length;
                float speed = u.Def.Speed * movement;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 outward = right * side;
                    Vector3 bow = center + ahead * (.75f * length) + outward * bowSpan;
                    Vector3 stern = center - ahead * (.98f * length) + outward * sternSpan;
                    Mark(Plume.Crest, bow, Quaternion.Euler(0, yaw - side * 18, 0), .40f, .64f, life,
                        opacity, outward * (.31f * speed * life));
                    float swirl = Mathf.Repeat(trailHead * .618034f, 1);
                    Mark(Plume.Wash, stern, Quaternion.Euler(0, yaw - side * 7 * swirl, 0), .43f + .19f * swirl, .70f, life,
                        opacity * .53f, (outward * (.019f + .042f * swirl) - ahead * .045f) * (speed * life));
                }
                return;
            }
            if (kind == Plume.Bubbles)
            {
                Vector2 keels = design.TwinKeels * (design.Profile.x * scale);
                center += right * keels.x - ahead * length + Vector3.up * (design.Draft * scale);
                Vector3 rise = Vector3.up * Mathf.Clamp(-center.y - .10f, 0, 1.4f);
                if (keels.y > 0)
                {
                    for (int side = -1; side <= 1; side += 2)
                        Mark(kind, center + right * (side * keels.y), heading, .19f, .63f, 2.65f, opacity, rise);
                }
                else Mark(kind, center, heading, .29f, .63f, 2.65f, opacity, rise);
                return;
            }
            if (kind == Plume.Stack)
            {
                Mark(kind, center, heading, .13f, .16f, 4.6f, opacity,
                    V(1.75f, .79f * scale, -1.1f) - ahead * (scale * .24f));
                return;
            }
            if (kind == Plume.Mist)
            {
                Vector3 plume = center - ahead * (.51f * scale);
                Mark(kind, plume, heading, .27f, .51f, 1.25f, opacity, -ahead * (.44f * scale));
                return;
            }

            void Print(Vector3 at, float width, float halfLength)
            {
                Vector2 p = P(at.x, at.z);
                float ground = game.SurfaceHeight(p);
                if (ground < .01f) return;
                at.y = ground + .017f + .003f * scale;
                Quaternion slope = PrintSlope(game, p, halfLength * scale);
                float life = u.Def.Tier == 4 ? 90 : 50;
                game.GroundCover?.Press(p, P(ahead.x, ahead.z), width * scale, halfLength * scale, born + life);
                Mark(kind, at, slope * heading, width, halfLength, life, alpha, Vector3.zero);
            }

            if (kind == Plume.Step && design.Contact.Kind == Plume.Step)
                Print(center, belt, EstuaryPadLength);
            else if (kind == Plume.Step)
                Print(center, u.Role == Role.Walker ? .215f : .18f, u.Def.Faction == 1 ? .37f : .33f);
            else if (kind != Plume.Dust) Print(center, belt, .36f);

            float floor = game.SurfaceHeight(P(center.x, center.z));
            if (floor < 0) return;
            center.y = floor + .13f * scale;
            bool hover = kind == Plume.Dust;
            float size = hover ? design.Width * 1.4f : kind == Plume.Step ? .35f : .40f;
            Mark(Plume.Dust, center, heading, size, size * 1.13f, hover ? 2.2f : u.Def.Tier == 4 ? 5.1f : 3.25f,
                opacity * (hover ? .93f : .78f), (V(.36f, .24f, -.19f) - ahead * .19f) * scale);
        }

        void Downwash(Game game, Camera camera, Unit u, Vector3 position, float scale, float alpha)
        {
            if (trailVisibility <= 0 || u.Cloaked && !world.Allies(trailViewer, u.Owner)) return;
            var center = P(position.x, position.z);
            float clearance = (position.y - Mathf.Max(0, game.SurfaceHeight(center))) / scale;
            float strength = Mathf.SmoothStep(1, 0, (clearance - 2.4f) / 2.7f) * trailVisibility * alpha;
            if (strength <= .01f) return;
            var billboard = camera.transform.rotation * Quaternion.AngleAxis(-90, Vector3.right);
            for (int i = 0; i < 24 && trailBudget > 0; i++)
            {
                float phase = trailClock * 1.28f + i * .618034f;
                float age = Mathf.Repeat(phase, 1);
                float angle = i * 2.4f + Mathf.Floor(phase) * .73f + u.Id;
                Vector2 point = center + P(Mathf.Cos(angle), Mathf.Sin(angle)) * ((.6f + 1.65f * age) * scale);
                float ground = game.SurfaceHeight(point);
                bool water = ground < 0;
                float width = scale * (.44f + .74f * age);
                float opacity = strength * Mathf.Sin(age * Mathf.PI) * (water ? .49f : .79f);
                var at = V(point.x, water ? .055f : ground + (.14f + .22f * age) * width, point.y);
                var rotation = water ? Quaternion.Euler(0, -angle * Mathf.Rad2Deg, 0) : billboard;
                var size = V(width, 1, width * (water ? 1.63f : .67f));
                trailBatch.Add(camera, Matrix4x4.TRS(at, rotation, size), Vector4.zero,
                    new Vector4((int)(water ? Plume.Wash : Plume.Dust), opacity, age, i * .173f));
                trailBudget--;
            }
        }

        void Exhaust(Camera camera, Unit u, Design design, Vector3 position, Quaternion orientation, float scale, Color drive, float alpha)
        {
            Vector3 axis = orientation * Vector3.forward;
            Vector3 normal = Vector3.ProjectOnPlane(trailEye - position, axis);
            Quaternion plane = normal.sqrMagnitude > .0001f ? Quaternion.LookRotation(axis, normal) : orientation;
            float opacity = alpha * trailVisibility * Mathf.Sqrt(drive.a) * .36f;
            foreach (var outlet in design.Exhausts)
            {
                if (trailBudget <= 0) return;
                trailBudget--;
                float length = outlet.Radius * (.4f + 1.21f * drive.a);
                Vector3 at = position + orientation * ((outlet.Point - Vector3.forward * length) * scale);
                var matrix = Matrix4x4.TRS(at, plane, V(outlet.Radius * 1.55f, 1, length) * scale);
                trailBatch.Add(camera, matrix, drive, new Vector4((int)Plume.Exhaust, opacity, trailClock + u.Id * .1564f, 0));
            }
        }

        void FlushTrails(Camera camera)
        {
            if (trailVisibility <= 0) return;
            int puffBudget = trailBudget / 4;
            Quaternion billboard = camera.transform.rotation * Quaternion.AngleAxis(-90, Vector3.right);
            for (int i = 1; i <= trailCount && trailBudget > 0; i++)
            {
                ref TrailStamp stamp = ref trailStamps[(trailHead + trailStamps.Length - i) % trailStamps.Length];
                float age = (trailClock - stamp.Born) / stamp.Lifetime;
                if (age < 0 || age >= 1) continue;
                bool print = stamp.Kind == Plume.Tread || stamp.Kind == Plume.Tire || stamp.Kind == Plume.Step;
                bool puff = stamp.Kind is Plume.Dust or Plume.Mist or Plume.Stack;
                if (puff && puffBudget <= 0) continue;
                float fade = 1 - Mathf.SmoothStep(0, 1, print ? (age - .55f) / .45f : age);
                float opacity = stamp.Opacity * fade * trailVisibility;
                if (opacity < .012f) continue;
                Vector3 pos = stamp.Position + stamp.Drift * (age * (1.35f - .35f * age));
                float spread = stamp.Kind == Plume.Wash ? 2.28f : puff ? 1.65f : 1.14f;
                float width = stamp.Width * (print ? 1 : 1 + age * spread);
                float length = stamp.Length * (puff ? 1 + age * .82f : 1);
                if (!InsideView(pos, width + length)) continue;
                Vector2 p = P(pos.x, pos.z);
                if (!world.Lit(trailViewer, p)) continue;
                if ((stamp.Kind == Plume.Crest || stamp.Kind == Plume.Wash) && world.Map.Height(p) >= 0) continue;
                if (puff) puffBudget--;
                trailBudget--;
                var rotation = stamp.Kind is Plume.Stack or Plume.Dust ? billboard : stamp.Rotation;
                var matrix = Matrix4x4.TRS(pos, rotation, V(width, 1, length));
                trailBatch.Add(camera, matrix, (Color)stamp.Drive, new Vector4((int)stamp.Kind, opacity, age, stamp.Seed));
            }
            trailBatch.Flush(camera);
        }

        private void DisposeTrails()
        {
            trailBatch?.Dispose();
            if (trailMaterial) Object.Destroy(trailMaterial);
        }
    }
}
