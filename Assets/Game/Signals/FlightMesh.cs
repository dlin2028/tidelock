using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tide
{
    internal sealed class FlightMesh : IDisposable
    {
        enum Sprite { Glow, Streak, Puff, Flame, Wake }

        readonly Mesh mesh;
        readonly List<Vector3> positions = new List<Vector3>(4096);
        readonly List<Vector4> parameters = new List<Vector4>(4096);
        readonly List<Color> colors = new List<Color>(4096);
        readonly List<int> indices = new List<int>(6144);
        Camera view;
        Vector3 right, up, forward;

        public FlightMesh()
        {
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
            Quad(center - up * radius, center + up * radius, right * radius, right * radius,
                color, color, Sprite.Puff, seed, age01);
        }

        public void Streak(Vector3 from, Vector3 to, float startRadius, float endRadius, Color start, Color end)
        {
            if (start.a <= 0 && end.a <= 0) return;
            Vector3 side = Vector3.Cross(forward, to - from);
            if (side.sqrMagnitude < .0000001f) return;
            side.Normalize();
            Quad(from, to, side * startRadius, side * endRadius, start, end, Sprite.Streak, 0, 0);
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
            if (span < radius)
            {
                Color core = color;
                core.a *= 1 - span / radius;
                Glow(from, radius, core);
            }
            if (span < .0001f) return;
            side *= radius / span;
            Quad(from, to, side, side, color, color, Sprite.Flame, seed, age01);
        }

        void Quad(Vector3 a, Vector3 b, Vector3 sideA, Vector3 sideB, Color start, Color end,
            Sprite sprite, float seed, float age)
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
            float mode = (int)sprite + .5f * Mathf.Clamp01(age);
            parameters.Add(new Vector4(-1, 0, mode, seed));
            parameters.Add(new Vector4(1, 0, mode, seed));
            parameters.Add(new Vector4(1, 1, mode, seed));
            parameters.Add(new Vector4(-1, 1, mode, seed));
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
