using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tide
{
    internal sealed class FlightMesh : IDisposable
    {
        enum Sprite { Glow, Streak, Puff, Flame, Wake, Vapor }

        readonly Mesh mesh;
        readonly List<Vector3> positions;
        readonly List<Vector4> parameters;
        readonly List<Color> colors;
        readonly List<int> indices;
        Camera view;
        Vector3 right, up, forward;
        public int Count => positions.Count / 4;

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
            positions.Clear();
            parameters.Clear();
            colors.Clear();
        }

        public void Glow(Vector3 center, float radius, Color color)
        {
            if (radius <= 0 || color.a <= 0) return;
            Quad(center - up * radius, center + up * radius, right * radius, right * radius,
                color, color, Sprite.Glow, 0, 0);
        }

        public void Puff(Vector3 center, float radius, Color color, float seed, float age01)
        {
            if (radius <= 0 || color.a <= 0) return;
            // A stable lean and aspect per puff break up repeated silhouettes
            // without spawning more particles or advancing a random stream.
            float lean = Mathf.Repeat(seed * .618034f, 1) - .5f;
            float shape = Mathf.Repeat(seed * .414214f, 1) - .5f;
            Vector3 rise = (up * (1 + shape * .34f) + right * (lean * .48f)) * radius;
            Vector3 width = right * ((1 - shape * .34f) * radius);
            Quad(center - rise, center + rise, width * .92f, width * 1.08f, color, color, Sprite.Puff, seed, age01);
        }

        public void Streak(Vector3 from, Vector3 to, float startRadius, float endRadius, Color start, Color end)
        {
            if (start.a <= 0 && end.a <= 0) return;
            Vector3 side = Vector3.Cross(forward, to - from);
            if (side.sqrMagnitude < .0000001f) return;
            side.Normalize();
            Quad(from, to, side * startRadius, side * endRadius, start, end, Sprite.Streak, 0, 0);
        }

        // Both shoulders share one camera-facing strip. Carry signed width so
        // the shader can recover the cross-section even across a steep taper.
        public void VaporTrail(Vector3 from, Vector3 to, float startRadius, float endRadius,
            Color start, Color end, float seed, float phase)
        {
            if (start.a <= 0 && end.a <= 0 || startRadius <= 0 && endRadius <= 0) return;
            Vector3 side = Vector3.Cross(forward, to - from);
            if (side.sqrMagnitude < .0000001f) return;
            side.Normalize();
            startRadius = Mathf.Max(0, startRadius);
            endRadius = Mathf.Max(0, endRadius);
            // The final sprite range stores elapsed seconds without a wrap.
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
            // End-on flames keep their turbulent profile. Foreshorten around
            // the hot base instead of overlaying another circular flare.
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
            if (indices.Count > first / 4 * 6) return;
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
            mesh.Clear(true);
            mesh.SetVertices(positions);
            mesh.SetColors(colors);
            mesh.SetUVs(0, parameters);
            mesh.SetTriangles(indices, 0, positions.Count / 4 * 6, 0, true);
            Graphics.DrawMesh(mesh, Matrix4x4.identity, material, 0, view, 0, null,
                ShadowCastingMode.Off, false, null, LightProbeUsage.Off);
        }

        public void Dispose() => UnityEngine.Object.Destroy(mesh);
    }
}
