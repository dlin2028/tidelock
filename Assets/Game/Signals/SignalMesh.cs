using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tide
{
    internal sealed class SignalMesh : IDisposable
    {
        readonly Mesh mesh;
        readonly List<Vector3> vertices = new List<Vector3>(8192);
        readonly List<Color32> colors = new List<Color32>(8192);
        readonly List<int> triangles = new List<int>(12288);

        public SignalMesh(string name)
        {
            mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.HideAndDontSave };
            mesh.MarkDynamic();
        }

        public void Clear()
        {
            vertices.Clear();
            colors.Clear();
            triangles.Clear();
        }

        void Vertex(Vector3 p, Color color)
        {
            vertices.Add(p);
            colors.Add(color);
        }

        public void Triangle(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
        {
            int first = vertices.Count;
            Vertex(a, ca);
            Vertex(b, cb);
            Vertex(c, cc);
            triangles.Add(first);
            triangles.Add(first + 1);
            triangles.Add(first + 2);
        }

        public void Triangle(Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            Triangle(a, b, c, color, color, color);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd)
        {
            int first = vertices.Count;
            Vertex(a, ca);
            Vertex(b, cb);
            Vertex(c, cc);
            Vertex(d, cd);
            triangles.Add(first);
            triangles.Add(first + 1);
            triangles.Add(first + 2);
            triangles.Add(first);
            triangles.Add(first + 2);
            triangles.Add(first + 3);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            Quad(a, b, c, d, color, color, color, color);
        }

        public Vector2[] OverviewPositions()
        {
            var positions = new Vector2[vertices.Count];
            for (int i = 0; i < positions.Length; i++) positions[i] = vertices[i];
            Clear();
            return positions;
        }

        public Mesh Bake(Vector2[] offsets)
        {
            var baked = new Mesh { name = "Tactical glyph", hideFlags = HideFlags.HideAndDontSave };
            baked.SetVertices(vertices);
            baked.SetColors(colors);
            baked.SetUVs(0, offsets);
            baked.SetTriangles(triangles, 0);
            baked.UploadMeshData(true);
            Clear();
            return baked;
        }

        public void Draw(Material material, Camera camera, Matrix4x4 matrix)
        {
            if (vertices.Count == 0 || material == null) return;
            Graphics.DrawMesh(Upload(), matrix, material, 0, camera, 0, null, ShadowCastingMode.Off, false, null, LightProbeUsage.Off);
        }

        internal Mesh Upload()
        {
            mesh.Clear(true);
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0, true);
            return mesh;
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(mesh);
        }
    }

    internal sealed class GlyphBatch : IDisposable
    {
        readonly Mesh mesh;
        readonly Material ink;
        Matrix4x4[] matrices = new Matrix4x4[8];
        int count;

        public GlyphBatch(Mesh mesh, Material ink)
        {
            this.mesh = mesh;
            this.ink = ink;
        }

        public void Add(Camera camera, Matrix4x4 matrix)
        {
            if (count == matrices.Length)
            {
                if (count == 256) Flush(camera);
                else Array.Resize(ref matrices, count * 2);
            }
            matrices[count++] = matrix;
        }

        public void Flush(Camera camera)
        {
            if (count == 0) return;
            Graphics.DrawMeshInstanced(mesh, 0, ink, matrices, count, null, ShadowCastingMode.Off, false, 0,
                camera, LightProbeUsage.Off);
            count = 0;
        }

        public void Dispose() => UnityEngine.Object.Destroy(mesh);
    }

    internal sealed class SignalCanvas : IDisposable
    {
        readonly SignalMesh mesh = new SignalMesh("Tidelock tactical display");
        Matrix4x4 cameraPlane, projection;
        float marginX, marginY;
        Camera camera;
        public Rect View { get; private set; }
        public float UnitsPerPixelAtUnitDepth { get; private set; }

        public void Begin(Camera cam, Rect logicalView)
        {
            camera = cam;
            View = logicalView;
            Matrix4x4 lens = cam.projectionMatrix;
            projection = lens * cam.worldToCameraMatrix;
            UnitsPerPixelAtUnitDepth = 2 / (lens.m11 * View.height);
            marginY = 1 / Mathf.Max(.1f, cam.orthographicSize);
            marginX = marginY / cam.aspect;
            mesh.Clear();

            float z = cam.nearClipPlane + .05f;
            Vector3 origin = cam.ViewportToWorldPoint(new Vector3(0, 1, z));
            Vector3 horizontal = cam.ViewportToWorldPoint(new Vector3(1, 1, z)) - origin;
            Vector3 vertical = cam.ViewportToWorldPoint(new Vector3(0, 0, z)) - origin;
            cameraPlane = Matrix4x4.identity;
            cameraPlane.SetColumn(0, horizontal / View.width);
            cameraPlane.SetColumn(1, vertical / View.height);
            cameraPlane.SetColumn(2, cam.transform.forward);
            cameraPlane.SetColumn(3, new Vector4(origin.x, origin.y, origin.z, 1));
        }

        public Vector2 Project(Vector3 p)
        {
            Vector4 clip = projection * new Vector4(p.x, p.y, p.z, 1);
            float scale = .5f / (clip.w > 0 ? clip.w : camera.nearClipPlane);
            return new Vector2((.5f + clip.x * scale) * View.width, (.5f - clip.y * scale) * View.height);
        }

        public float UnitsPerPixel(Vector3 p) =>
            UnitsPerPixelAtUnitDepth * (projection * new Vector4(p.x, p.y, p.z, 1)).w;

        public bool InView(Vector3 p, float padding)
        {
            Vector4 clip = projection * new Vector4(p.x, p.y, p.z, 1);
            return clip.w > 0 && Mathf.Abs(clip.x) <= clip.w * (1 + padding * marginX)
                && Mathf.Abs(clip.y) <= clip.w * (1 + padding * marginY);
        }

        public Vector2[] OverviewPositions() => mesh.OverviewPositions();
        public Mesh Bake(Vector2[] offsets) => mesh.Bake(offsets);

        public void Stamp(GlyphBatch batch, Vector2 p)
        {
            Matrix4x4 matrix = cameraPlane;
            Vector3 center = matrix.MultiplyPoint3x4(p);
            matrix.m03 = center.x;
            matrix.m13 = center.y;
            matrix.m23 = center.z;
            batch.Add(camera, matrix);
        }

        public void Stamp(GlyphBatch batch, Matrix4x4 world) => batch.Add(camera, world);

        public bool Contains(Vector2 p, float padding = 0)
        {
            return p.x >= -padding && p.x <= View.width + padding && p.y >= -padding && p.y <= View.height + padding;
        }

        public void Draw(Material material) => mesh.Draw(material, camera, cameraPlane);
        public void Dispose() => mesh.Dispose();

        public void Fill(Vector2 p, float width, float height, Color color)
        {
            mesh.Quad(p, p + new Vector2(width, 0), p + new Vector2(width, height), p + new Vector2(0, height), color);
        }

        public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color) => mesh.Quad(a, b, c, d, color);

        public void SolidTriangle(Vector2 a, Vector2 b, Vector2 c, Color color) => mesh.Triangle(a, b, c, color);

        public void Line(Vector2 a, Vector2 b, Color color, float width = 1)
        {
            Vector2 along = b - a;
            float squaredLength = along.sqrMagnitude;
            if (squaredLength < .0001f) return;
            Vector2 offset = new Vector2(-along.y, along.x) * (.5f * width / Mathf.Sqrt(squaredLength));
            mesh.Quad(a - offset, b - offset, b + offset, a + offset, color);
        }

        public void Stipple(Vector2 a, Vector2 b, Color color, float width = 1)
        {
            Vector2 difference = b - a;
            float length = difference.magnitude;
            if (length < .5f) return;
            Vector2 direction = difference / length;
            float first = 0;
            float last = length;
            if (!ClipSegment(a.x, direction.x, -4, View.width + 4, ref first, ref last) ||
                !ClipSegment(a.y, direction.y, -4, View.height + 4, ref first, ref last)) return;
            float step = Mathf.Max(11, (last - first) / 160);
            for (float distance = Mathf.Ceil(first / step) * step; distance < last; distance += step)
                Line(a + direction * distance, a + direction * Mathf.Min(last, distance + step * .49f), color, width);
        }

        static bool ClipSegment(float origin, float direction, float minimum, float maximum, ref float first, ref float last)
        {
            if (Mathf.Abs(direction) < .0001f) return origin >= minimum && origin <= maximum;
            float a = (minimum - origin) / direction;
            float b = (maximum - origin) / direction;
            first = Mathf.Max(first, Mathf.Min(a, b));
            last = Mathf.Min(last, Mathf.Max(a, b));
            return first < last;
        }

        public void Polygon(Vector2 center, float x, float y, int sides, float rotation, Color fill, Color edge, float width = 1)
        {
            Vector2 a = Radial(center, x, y, rotation);
            for (int i = 1; i <= sides; i++)
            {
                Vector2 b = Radial(center, x, y, rotation + i * Mathf.PI * 2 / sides);
                if (fill.a > 0) SolidTriangle(center, a, b, fill);
                if (edge.a > 0) Line(a, b, edge, width);
                a = b;
            }
        }

        public void Ring(Vector2 center, float x, float y, Color color, int sides = 24, float width = 1)
        {
            Polygon(center, x, y, sides, 0, Color.clear, color, width);
        }

        static Vector2 Radial(Vector2 center, float x, float y, float angle)
        {
            return center + new Vector2(Mathf.Cos(angle) * x, Mathf.Sin(angle) * y);
        }
    }
}
