using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tide
{
    // Tiles in the linear Emitters texture, in the order baked by Tools/Finish/Emitters.h.
    internal enum Motif
    {
        Flash, Flare, Halo, Shock, Arc, Ember, Spark, Dust,
        Smoke, Mist, Shard, Tracer, Jet, Fork, Filament, Plume
    }

    internal sealed class FlightMesh : IDisposable
    {
        internal enum Sprite { Atlas = -8, Glow = 0, Streak, Puff, Flame, Wake, Vapor }

        readonly Mesh mesh;
        readonly List<Vector3> positions;
        readonly List<Vector4> parameters;
        readonly List<Vector4> offsets = new List<Vector4>();
        readonly List<Color> colors;
        readonly List<int> indices;
        Camera view;
        Vector3 right, up, forward;
        public int Count { get; private set; }

        public FlightMesh(int quads = 1024)
        {
            positions = new List<Vector3>(quads * 4);
            parameters = new List<Vector4>(quads * 4);
            colors = new List<Color>(quads * 4);
            indices = new List<int>(quads * 6);
            mesh = new Mesh
            {
                name = "Tidelock flight effects",
                indexFormat = IndexFormat.UInt32,
                hideFlags = HideFlags.HideAndDontSave
            };
            mesh.MarkDynamic();
        }

        public void Begin(Camera camera)
        {
            view = camera;
            Transform basis = camera.transform;
            right = basis.right;
            up = basis.up;
            forward = basis.forward;
            Count = 0;
            offsets.Clear();
            indices.Clear();
            positions.Clear();
            parameters.Clear();
            colors.Clear();
        }

        public void Glow(Vector3 center, float radius, Color color, bool lens = false)
        {
            if (radius <= 0 || color.a <= 0) return;
            Quad(center - up * radius, center + up * radius, right * radius, right * radius,
                color, color, lens ? -7f : (float)Sprite.Glow, 0, 1, 1);
        }

        // Each shell carries its own faction, so multiple detonations can share a draw call.
        public int BlastFaction { get; set; }
        public float BlastFloor { get; set; }
        public enum Shell { Core = -1, Fire = -2, Smoke = -4, Torus = -6 }

        sealed class Sphere
        {
            public readonly Vector3[] Directions;
            public readonly int[] Triangles;

            public Sphere(int sides)
            {
                int rows = sides / 2;
                Directions = new Vector3[sides * (rows + 1)];
                Triangles = new int[sides * rows * 6];
                for (int row = 0; row <= rows; row++)
                {
                    float pitch = Mathf.PI * .5f - row * (2 * Mathf.PI / sides);
                    for (int col = 0; col < sides; col++)
                    {
                        float yaw = col * (2 * Mathf.PI / sides);
                        int i = row * sides + col;
                        Directions[i] = new Vector3(Mathf.Cos(yaw) * Mathf.Cos(pitch), Mathf.Sin(pitch),
                            Mathf.Sin(yaw) * Mathf.Cos(pitch));
                        if (row == rows) continue;
                        int next = row * sides + (col + 1) % sides;
                        int j = i * 6;
                        Triangles[j] = i;
                        Triangles[j + 1] = next;
                        Triangles[j + 2] = i + sides;
                        Triangles[j + 3] = next;
                        Triangles[j + 4] = next + sides;
                        Triangles[j + 5] = i + sides;
                    }
                }
            }
        }

        static readonly Sphere FireSurface = new Sphere(64);
        static readonly Sphere SmallSurface = new Sphere(32);
        static readonly Sphere VaporSurface = new Sphere(16);

        public void Volume(Shell shell, Vector3 center, float radius, Color color, int seed, float age, float aspect = 1)
        {
            if (radius <= 0 || color.a <= 0 || aspect <= 0) return;
            var shape = shell switch
            {
                Shell.Smoke => VaporSurface,
                Shell.Torus => SmallSurface,
                _ when view.orthographic && radius * view.pixelHeight < 86 * view.orthographicSize => SmallSurface,
                _ => FireSurface
            };
            int first = positions.Count;
            // Only allocate the additional stream for frames with strategic blasts.
            while (offsets.Count < first) offsets.Add(default);
            float height = (center.y - BlastFloor) / (radius * aspect);
            var data = new Vector4(BlastFaction, aspect,
                (int)shell + .5f * Mathf.Clamp01(age), seed);
            foreach (Vector3 direction in shape.Directions)
            {
                var offset = direction * radius;
                offsets.Add(new Vector4(offset.x, offset.y, offset.z, height));
                offset.y *= aspect;
                positions.Add(center + offset);
                colors.Add(color);
                parameters.Add(data);
            }
            foreach (int index in shape.Triangles) indices.Add(first + index);
        }

        // Apply the lens response after the shells, confined to the projected blast.
        public void BlastBloom(Vector3 center, float radius, Color tint, float age, float front)
        {
            float flash = 1 - Mathf.SmoothStep(0, 1, age / .8f);
            Quad(center - up * radius, center + up * radius, right * radius, right * radius,
                tint, tint, -5 + .5f * front, flash, 1, 1);
        }

        public void Puff(Vector3 center, float radius, Color color, float seed, float age01)
        {
            if (radius <= 0 || color.a <= 0) return;
            float lean = Mathf.Repeat(seed * .618034f, 1) - .5f;
            float shape = Mathf.Repeat(seed * .414214f, 1) - .5f;
            Vector3 rise = (up * (1 + shape * .34f) + right * (lean * .48f)) * radius;
            Vector3 width = right * ((1 - shape * .34f) * radius);
            Quad(center - rise, center + rise, width * .92f, width * 1.08f, color, color, Sprite.Puff, seed, age01);
        }

        public void Particle(Motif motif, Vector3 center, float radius, Color tint, float angle, float aspect)
        {
            if (radius <= 0 || tint.a <= .001f || aspect <= 0) return;
            float x = radius * Mathf.Cos(angle), y = radius * Mathf.Sin(angle);
            Vector3 width = right * x + up * y;
            Vector3 height = (up * x - right * y) * aspect;
            Quad(center - height, center + height, width, width, tint, tint, Sprite.Atlas, (int)motif, 0);
        }

        public void Strip(Motif motif, Vector3 from, Vector3 to, float startRadius, float endRadius, Color start, Color end)
        {
            if (start.a <= .001f && end.a <= .001f || startRadius <= 0 && endRadius <= 0) return;
            Vector3 side = Vector3.Cross(forward, to - from);
            if (side.sqrMagnitude < .0000001f) return;
            side.Normalize();
            Quad(from, to, side * startRadius, side * endRadius, start, end, Sprite.Atlas, (int)motif, 0);
        }

        public void Streak(Vector3 from, Vector3 to, float startRadius, float endRadius, Color start, Color end)
        {
            if (start.a <= 0 && end.a <= 0) return;
            Vector3 side = Vector3.Cross(forward, to - from);
            if (side.sqrMagnitude < .0000001f) return;
            side.Normalize();
            Quad(from, to, side * startRadius, side * endRadius, start, end, Sprite.Streak, 0, 0);
        }

        // Share the projected edge between consecutive spans so curved ribbons
        // neither separate nor double their brightness at every turn.
        public Vector3 RibbonEdge(Vector3 tangent, float width) =>
            Vector3.Cross(forward, tangent).normalized * width;

        public void Ribbon(Vector3 from, Vector3 to, Vector3 edgeA, Vector3 edgeB, Color start, Color end) =>
            Quad(from, to, edgeA, edgeB, start, end, Sprite.Streak, 0, 0);

        public void VaporTrail(Vector3 from, Vector3 to, float startRadius, float endRadius,
            Color start, Color end, float seed, float phase)
        {
            if (start.a <= 0 && end.a <= 0 || startRadius <= 0 && endRadius <= 0) return;
            Vector3 side = Vector3.Cross(forward, to - from);
            if (side.sqrMagnitude < .0000001f) return;
            side.Normalize();
            startRadius = Mathf.Max(0, startRadius);
            endRadius = Mathf.Max(0, endRadius);
            Quad(from, to, side * startRadius, side * endRadius, start, end,
                (float)Sprite.Vapor + Mathf.Max(0, phase), seed, startRadius, endRadius);
        }

        public void Wake(Vector3 from, Vector3 to, float startRadius, float endRadius, Color start, Color end)
        {
            Vector3 side = Vector3.Cross(Vector3.up, to - from);
            if (side.sqrMagnitude < .0000001f) return;
            side.Normalize();
            Quad(from, to, side * startRadius, side * endRadius, start, end, Sprite.Wake, 0, 0);
        }

        public void Flame(Vector3 from, Vector3 to, float radius, Color color, float seed, float age01)
        {
            if (radius <= 0 || color.a <= 0) return;
            Vector3 side = Vector3.Cross(forward, to - from);
            float span = side.magnitude;
            side = span > .0001f ? side / span : -right;
            if (span < radius)
            {
                Vector3 extension = Vector3.Cross(side, forward) * (radius - span);
                from -= extension * .34f;
                to += extension * .66f;
            }
            side *= radius;
            Quad(from, to, side, side, color, color, Sprite.Flame, seed, age01);
        }

        void Quad(Vector3 a, Vector3 b, Vector3 sideA, Vector3 sideB, Color start, Color end,
            Sprite sprite, float seed, float age) =>
            Quad(a, b, sideA, sideB, start, end, (int)sprite + .5f * Mathf.Clamp01(age), seed, 1, 1);

        void Quad(Vector3 a, Vector3 b, Vector3 sideA, Vector3 sideB, Color start, Color end,
            float mode, float seed, float widthA, float widthB)
        {
            int first = positions.Count;
            positions.Add(a - sideA);
            positions.Add(a + sideA);
            positions.Add(b + sideB);
            positions.Add(b - sideB);
            colors.Add(start);
            colors.Add(start);
            colors.Add(end);
            colors.Add(end);
            parameters.Add(new Vector4(-widthA, 0, mode, seed));
            parameters.Add(new Vector4(widthA, 0, mode, seed));
            parameters.Add(new Vector4(widthB, 1, mode, seed));
            parameters.Add(new Vector4(-widthB, 1, mode, seed));
            Count++;
            indices.Add(first);
            indices.Add(first + 1);
            indices.Add(first + 2);
            indices.Add(first);
            indices.Add(first + 2);
            indices.Add(first + 3);
        }

        public void Draw(Material material)
        {
            if (positions.Count == 0 || material == null || view == null) return;
            Graphics.DrawMesh(Upload(), Matrix4x4.identity, material, 0, view, 0, null,
                ShadowCastingMode.Off, false, null, LightProbeUsage.Off);
        }

        internal Mesh Upload()
        {
            bool volumes = offsets.Count > 0;
            mesh.Clear(volumes == mesh.HasVertexAttribute(VertexAttribute.TexCoord1));
            mesh.SetVertices(positions);
            mesh.SetColors(colors);
            mesh.SetUVs(0, parameters);
            if (volumes)
            {
                while (offsets.Count < positions.Count) offsets.Add(default);
                mesh.SetUVs(1, offsets);
            }
            mesh.SetTriangles(indices, 0, true);
            return mesh;
        }

        public void Dispose() => Signals.ReleaseOwned(mesh);
    }
}
