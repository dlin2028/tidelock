using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tide
{
    public sealed class Understory : IDisposable
    {
        enum Cover { Meadow, Sedge, Flowers, Scrub, Gravel, Stone, Reeds }

        const int PatchSize = 24;
        const int Sites = 540;
        const int LushSites = 900;
        const int CacheSize = 192;
        readonly float farZoom;

        sealed class Patch
        {
            public readonly (Cover Species, Matrix4x4 Matrix)[] Plants;
            public readonly float[] FlattenedUntil;
            public readonly Vector2[] Direction;

            public Patch(int sites)
            {
                Plants = new (Cover, Matrix4x4)[sites];
                FlattenedUntil = new float[sites];
                Direction = new Vector2[sites];
            }

            public int Count;
            public int LastFrame;
        }

        sealed class Batch
        {
            public readonly Mesh Mesh;
            public readonly Matrix4x4[] Instances = new Matrix4x4[255];
            public int Count;

            public Batch(Cover cover) => Mesh = MakeMesh(cover);

            public void Flush(Camera cam, Material material)
            {
                if (Count == 0) return;
                Graphics.DrawMeshInstanced(Mesh, 0, material, Instances, Count, null, ShadowCastingMode.Off,
                    true, 0, cam, LightProbeUsage.Off);
                Count = 0;
            }
        }

        readonly Landscape landscape;
        readonly float size, peak;
        readonly int seed;
        readonly bool desert, alpine, barren, generated, lush;
        readonly Material material;
        readonly Dictionary<Vector2Int, Patch> patches = new Dictionary<Vector2Int, Patch>(CacheSize);
        readonly Plane[] planes = new Plane[6];
        readonly Batch[] batches;

        public Understory(World world, Landscape terrain)
        {
            if (!SystemInfo.supportsInstancing) return;
            landscape = terrain;
            size = world.Size;
            peak = world.Map.PeakHeight;
            seed = world.Config.Seed;
            desert = world.Map.PaletteKind is MapKind.Desert or MapKind.Ares;
            barren = world.Map.PaletteKind is MapKind.Nix or MapKind.Umbra or MapKind.Ares;
            alpine = world.Map.Alpine;
            generated = world.Map.Kind == MapKind.Procedural;
            lush = world.Map.Climate is Biome.Temperate or Biome.Tropical;
            material = new Material(Resources.Load<Shader>("TidelockLandscape/Understory"))
            {
                name = "Ground cover", enableInstancing = true, hideFlags = HideFlags.DontSave
            };
            material.SetTexture("_Visibility", terrain.Visibility);
            material.SetTexture("_Scars", terrain.Scars);
            material.SetFloat("_MapSize", size);
            material.SetFloat("_Aridity", desert ? 1 : 0);
            farZoom = lush ? 70 : 52;
            material.SetFloat("_FarZoom", farZoom);
            batches = new Batch[(int)(alpine || lush ? Cover.Reeds : Cover.Stone) + 1];
            for (int i = 0; i < batches.Length; i++) batches[i] = new Batch((Cover)i);
        }

        int lastViewer;
        float clock;

        internal void Press(Vector2 point, Vector2 forward, float width, float length, float until)
        {
            if (patches.Count == 0) return;
            float reach = width + length;
            for (int z = Mathf.FloorToInt((point.y - reach) / PatchSize); z * PatchSize <= point.y + reach; z++)
            for (int x = Mathf.FloorToInt((point.x - reach) / PatchSize); x * PatchSize <= point.x + reach; x++)
            {
                if (!patches.TryGetValue(new Vector2Int(x, z), out var patch)) continue;
                for (int i = 0; i < patch.Count; i++)
                {
                    ref var plant = ref patch.Plants[i];
                    if (plant.Species is Cover.Stone or Cover.Gravel) continue;
                    Vector2 delta = new Vector2(plant.Matrix.m03, plant.Matrix.m23) - point;
                    if (Mathf.Abs(Vector2.Dot(delta, forward)) > length ||
                        Mathf.Abs(delta.x * forward.y - delta.y * forward.x) > width + .045f) continue;
                    patch.FlattenedUntil[i] = until;
                    patch.Direction[i] = forward;
                }
            }
        }

        public void Draw(Camera cam, float time, int viewer)
        {
            if (viewer != lastViewer || time < clock) patches.Clear();
            lastViewer = viewer;
            clock = time;
            // The shader fades against unity_OrthoParams.y, the full viewport height.
            if (!material || !cam || 2 * cam.orthographicSize >= farZoom) return;
            GeometryUtility.CalculateFrustumPlanes(cam, planes);
            Vector2 low = Vector2.one * size, high = Vector2.zero;
            for (int i = 0; i < 4; i++)
            {
                Ray ray = cam.ViewportPointToRay(new Vector3(i & 1, i >> 1, 0));
                for (int j = 0; j < 2; j++)
                {
                    Vector3 corner = ray.GetPoint((j * peak - ray.origin.y) / ray.direction.y);
                    Vector2 p = new Vector2(corner.x, corner.z);
                    low = Vector2.Min(low, p);
                    high = Vector2.Max(high, p);
                }
            }

            int frame = Time.frameCount;
            int budget = 12;
            float fade = (farZoom - 2 * cam.orthographicSize) / 19;
            int x0 = Mathf.FloorToInt(Mathf.Max(0, low.x - 1) / PatchSize);
            int z0 = Mathf.FloorToInt(Mathf.Max(0, low.y - 1) / PatchSize);
            for (int z = z0; z * PatchSize < Mathf.Min(size, high.y + 1); z++)
            for (int x = x0; x * PatchSize < Mathf.Min(size, high.x + 1); x++)
            {
                Vector3 center = new Vector3((x + .5f) * PatchSize, peak * .5f, (z + .5f) * PatchSize);
                Bounds box = new Bounds(center, new Vector3(PatchSize + 2, peak + 2, PatchSize + 2));
                if (!GeometryUtility.TestPlanesAABB(planes, box)) continue;

                var key = new Vector2Int(x, z);
                if (!patches.TryGetValue(key, out Patch patch))
                {
                    if (budget == 0) continue;
                    patch = ReusePatch(frame);
                    if (patch == null) { budget = 0; continue; }
                    budget--;
                    Populate(patch, x, z);
                    patches.Add(key, patch);
                }

                patch.LastFrame = frame;
                for (int i = 0; i < patch.Count; i++)
                {
                    ref var plant = ref patch.Plants[i];
                    Matrix4x4 matrix = plant.Matrix;
                    // Skip instances already fully faded by CoverVertex at this zoom.
                    if (fade < 1 && Mathf.Repeat(matrix.m03 * .727f + matrix.m23 * .849f, 1) > fade) continue;
                    Batch batch = batches[(int)plant.Species];
                    float remaining = patch.FlattenedUntil[i] - time;
                    if (remaining > 0)
                    {
                        float bend = Mathf.SmoothStep(0, 1, remaining / 18) * matrix.m11;
                        Vector2 direction = patch.Direction[i];
                        matrix.m01 += direction.x * bend * .78f;
                        matrix.m21 += direction.y * bend * .78f;
                        matrix.m11 -= bend * .88f;
                    }
                    batch.Instances[batch.Count++] = matrix;
                    if (batch.Count == batch.Instances.Length) batch.Flush(cam, material);
                }
            }
            foreach (Batch batch in batches) batch.Flush(cam, material);
        }

        Patch ReusePatch(int frame)
        {
            if (patches.Count < CacheSize) return new Patch(lush ? LushSites : Sites);
            int oldestFrame = frame - 1;
            Vector2Int oldest = default;
            Patch patch = null;
            foreach (var entry in patches)
            {
                if (entry.Value.LastFrame >= oldestFrame) continue;
                oldest = entry.Key;
                patch = entry.Value;
                oldestFrame = patch.LastFrame;
            }
            if (patch != null) patches.Remove(oldest);
            return patch;
        }

        void Populate(Patch patch, int x, int z)
        {
            uint state = unchecked((uint)(seed ^ x * 73856093 ^ z * 19349663));
            float Next()
            {
                state = unchecked(state * 1664525u + 1013904223u);
                return (state >> 8) * (1f / 16777216f);
            }

            Array.Clear(patch.FlattenedUntil, 0, patch.Count);
            patch.Count = 0;
            for (int i = 0; i < patch.Plants.Length; i++)
            {
                Vector2 p = new Vector2((x + Next()) * PatchSize, (z + Next()) * PatchSize);
                const float span = .14f;
                if (p.x < span || p.y < span || p.x >= size - span || p.y >= size - span) continue;
                float h = landscape.SurfaceHeight(p);
                if (h < -.08f) continue;
                float patchiness = Mathf.PerlinNoise(p.x * .25f, p.y * .25f);
                float cover = Mathf.PerlinNoise(p.x * .93f, p.y * .93f);
                float density = Mathf.Clamp01((patchiness * .62f + cover * .38f - .39f) * 3.35f);
                bool beach = h < 1.15f;
                float grove = 0;
                if (lush)
                {
                    float soil = landscape.SoilAt(p);
                    grove = Mathf.Clamp01(-soil * 1.6f);
                    float moisture = 1 - Mathf.SmoothStep(0, 1, (h - 1) / 6);
                    float colony = Mathf.PerlinNoise(p.x * .081f + seed % 101, p.y * .081f);
                    density = Mathf.Clamp01(density * 1.38f + grove * .64f + moisture * .18f
                        + (colony - .47f) * 1.37f) * (1 - Mathf.Clamp01(soil * 1.65f));
                    if (h > 28) density *= 1 - Mathf.SmoothStep(0, 1, (h - 28) / 14);
                }
                if (Next() > density * (desert && !beach ? .32f : 1)) continue;

                float east = landscape.SurfaceHeight(p + Vector2.right * span);
                float west = landscape.SurfaceHeight(p - Vector2.right * span);
                float north = landscape.SurfaceHeight(p + Vector2.up * span);
                float south = landscape.SurfaceHeight(p - Vector2.up * span);
                if (Mathf.Abs(east + west - 2 * h) > .06f || Mathf.Abs(north + south - 2 * h) > .06f) continue;
                Vector3 up = new Vector3(west - east, span * 2, south - north).normalized;
                if (up.y < .68f) continue;
                float roll = Next();
                Cover species;
                if (barren)
                    species = roll < .84f ? Cover.Gravel : Cover.Stone;
                else if ((alpine || lush) && h > -.05f && h < .93f && patchiness > .45f && cover > .38f && roll < .76f)
                    species = Cover.Reeds;
                else if (beach || up.y < .88f || desert)
                    species = roll < .58f ? Cover.Gravel : roll < .85f || h < .12f ? Cover.Stone : Cover.Sedge;
                else if (roll < .075f) species = Cover.Gravel;
                else if (roll < (lush ? .25f + grove * .31f : .115f) && density > .48f) species = Cover.Scrub;
                else if (roll < (lush ? .33f : .21f) && cover > .55f) species = Cover.Flowers;
                else species = patchiness > .55f ? Cover.Meadow : Cover.Sedge;

                float scale = species switch
                {
                    Cover.Meadow or Cover.Sedge or Cover.Flowers => .9f + .2f * Next(),
                    Cover.Scrub or Cover.Reeds => .27f + .13f * Next(),
                    Cover.Gravel => .12f + .07f * Next(),
                    _ => .23f + .11f * Next()
                };
                if (generated)
                {
                    // Taller, denser colonies in sheltered spots. Leave exposed ground open.
                    scale *= species switch
                    {
                        Cover.Reeds => 1.6f + density * 1.66f,
                        Cover.Scrub => 1.56f + density * 2.15f + grove * 1.21f,
                        Cover.Stone or Cover.Gravel => 1.46f + density * 2.47f,
                        _ => 1.48f + density * 2.14f
                    };
                }
                else if (alpine)
                {
                    if (species == Cover.Stone) scale *= 1.13f + .87f * density;
                    if (species == Cover.Scrub) scale *= 1.58f;
                }
                Vector3 pos = new Vector3(p.x, h, p.y);
                Quaternion rot = Quaternion.FromToRotation(Vector3.up, up) * Quaternion.AngleAxis(Next() * 360, Vector3.up);
                patch.Plants[patch.Count++] = (species, Matrix4x4.TRS(pos, rot, Vector3.one * scale));
            }
        }

        static Mesh MakeMesh(Cover species)
        {
            var positions = new List<Vector3>();
            var colors = new List<Color32>();
            var triangles = new List<int>();
            var random = new System.Random(1277 + (int)species);
            float Next() => (float)random.NextDouble();
            Vector3 Radial(float angle) => new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            int Vertex(Vector3 p, Color color)
            {
                positions.Add(p);
                colors.Add(color);
                return positions.Count - 1;
            }
            void Face(int a, int b, int c)
            {
                triangles.Add(a);
                triangles.Add(b);
                triangles.Add(c);
            }
            void Blade(Vector3 root, Vector3 tip, Vector3 side, Color baseColor, Color tipColor)
            {
                Vector3 knee = Vector3.Lerp(root, tip, .52f) + Vector3.up * Mathf.Min(.047f, (tip.y - root.y) * .19f);
                Color mid = Color.Lerp(baseColor, tipColor, .67f);
                int a = Vertex(root - side, baseColor), b = Vertex(root + side, baseColor);
                int c = Vertex(knee - side * .73f, mid), d = Vertex(knee + side * .73f, mid);
                Face(a, b, c);
                Face(c, b, d);
                Face(c, d, Vertex(tip, tipColor));
            }

            if (species == Cover.Reeds)
            {
                Color root = new Color(.085f, .117f, .065f, 0);
                Color straw = new Color(.78f, .66f, .36f);
                Color leaf = new Color(.45f, .57f, .23f);
                for (int i = 0; i < 24; i++)
                {
                    Vector3 axis = Radial(Next() * Mathf.PI * 2);
                    Vector3 basePoint = axis * (.24f * Next()) - Vector3.up * .04f;
                    Vector3 side = Vector3.Cross(axis, Vector3.up) * .019f;
                    float rise = .19f + Next() * .36f;
                    Vector3 head = basePoint + axis * (.04f + Next() * .11f) + Vector3.up * rise;
                    Blade(basePoint, head, side, root, Color.Lerp(leaf, straw, Next()));
                    if (i % 4 == 0)
                        Blade(head - Vector3.up * .06f, head + Vector3.up * .095f, side, straw * .78f, straw);
                }
            }
            else if (species == Cover.Gravel || species == Cover.Stone)
            {
                bool gravel = species == Cover.Gravel;
                for (int i = 0; i < (gravel ? 7 : 3); i++)
                {
                    float radius = (gravel ? .045f : .105f) * (.68f + Next());
                    Vector3 center = Radial(Next() * 6.28f) * (.29f * Next());
                    Color rock = Color.Lerp(new Color(.31f, .30f, .28f), new Color(.59f, .54f, .44f), Next());
                    rock.a = 0;
                    int top = Vertex(center + Vector3.up * (.74f * radius), rock);
                    for (int k = 0; k < 6; k++)
                    {
                        Vector3 dir = Radial(1.0472f * k) * (radius * (.76f + .38f * Next()));
                        int lower = Vertex(center + dir - Vector3.up * (.55f * radius), rock * .41f);
                        int upper = Vertex(center + dir * .77f + Vector3.up * ((.27f + .31f * Next()) * radius), rock * .89f);
                        int next = k == 5 ? top + 1 : lower + 2;
                        Face(lower, upper, next);
                        Face(next, upper, next + 1);
                        Face(upper, top, next + 1);
                    }
                }
            }
            else
            {
                bool scrub = species == Cover.Scrub, sedge = species == Cover.Sedge;
                Color root = new Color(.095f, .128f, .062f, 0);
                Color tip = scrub ? new Color(.34f, .46f, .25f) : sedge
                    ? new Color(.70f, .625f, .37f) : new Color(.57f, .64f, .295f);
                for (int i = 0; i < (scrub ? 35 : 24); i++)
                {
                    Vector3 axis = Radial(i * 2.4f + Next() * .6f);
                    Vector3 basePoint = axis * ((scrub ? .14f : .115f) * Next()) - Vector3.up * (scrub ? .035f : .006f);
                    Vector3 side = Vector3.Cross(axis, Vector3.up) * (scrub ? .047f : .009f);
                    float rise = scrub ? .35f * (.56f + .58f * Next()) : .029f + .022f * Next();
                    Vector3 end = basePoint + axis * ((scrub ? .075f : .012f) * (1 + Next() * 2.5f)) + Vector3.up * rise;
                    Blade(basePoint, end, side, root, tip * (.71f + .34f * Next()));
                    if (sedge && i % 6 == 0)
                    {
                        var head = end + Vector3.up * .031f;
                        Blade(basePoint, head, side * .31f, root, tip);
                        Blade(head, head + axis * .01f + Vector3.up * .024f, side * .49f,
                            tip, new Color(.88f, .76f, .48f));
                    }
                }
                if (species == Cover.Flowers)
                {
                    for (int i = 0; i < 5; i++)
                    {
                        Vector3 stem = Radial(Next() * 6.28f);
                        Vector3 end = stem * (.094f * Next()) + Vector3.up * (.044f + Next() * .028f);
                        Blade(stem * .04f - Vector3.up * .006f, end, stem * .002f, root, tip);
                        int center = Vertex(end, new Color(.90f, .62f, .20f));
                        for (int petal = 0; petal < 5; petal++)
                        {
                            Vector3 point = end + Radial(petal * 1.25664f) * .008f + Vector3.up * .003f;
                            int edge = Vertex(point, new Color(.96f, .90f, .73f));
                            Face(center, edge, petal == 4 ? center + 1 : edge + 1);
                        }
                    }
                }
            }

            var mesh = new Mesh { name = species.ToString(), hideFlags = HideFlags.DontSave };
            mesh.SetVertices(positions);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.UploadMeshData(true);
            return mesh;
        }

        public void Dispose()
        {
            if (!material) return;
            foreach (Batch batch in batches) UnityEngine.Object.Destroy(batch.Mesh);
            UnityEngine.Object.Destroy(material);
            patches.Clear();
        }
    }
}
