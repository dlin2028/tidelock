using System;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tide
{
    internal readonly struct TerrainPalette
    {
        internal readonly Color Deep, Shelf, Beach, Lowland, Highland, Summit;

        TerrainPalette(int deep, int shelf, int beach, int low, int high, int summit)
        {
            Deep = Rgb(deep);
            Shelf = Rgb(shelf);
            Beach = Rgb(beach);
            Lowland = Rgb(low);
            Highland = Rgb(high);
            Summit = Rgb(summit);
        }

        static Color Rgb(int hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);

        internal static TerrainPalette For(MapKind kind) => kind switch
        {
            MapKind.Procedural => new TerrainPalette(0x06263b, 0x37958c, 0xdbc698, 0x687641, 0x796e55, 0xe4e9e8),
            MapKind.Ares    => new TerrainPalette(0x101c2c, 0x4c8185, 0x604d43, 0x994e31, 0x453531, 0x997660),
            MapKind.Nix     => new TerrainPalette(0x0a2a53, 0x40b0cf, 0xc2eeed, 0xa9c5d9, 0x70869d, 0xf5f9ff),
            MapKind.Pelagos => new TerrainPalette(0x042952, 0x1dbdac, 0xf4d796, 0x6d964a, 0x28644c, 0xd1c4a0),
            MapKind.Umbra   => new TerrainPalette(0x121327, 0x465579, 0x706984, 0x625f77, 0xb9afc5, 0xe5dbe7),
            MapKind.Viridia => new TerrainPalette(0x0f3442, 0x398f76, 0xceaa6a, 0x39774f, 0x8b9b56, 0xd3d5c0),
            MapKind.Neris   => new TerrainPalette(0x092c52, 0x3192a9, 0xe7cf96, 0x739454, 0x466c45, 0xd3c7ac),
            MapKind.Vela    => new TerrainPalette(0x06384e, 0x2cc5ad, 0xffe5ba, 0x4c9054, 0x256649, 0xcebf99),
            MapKind.Kestrel => new TerrainPalette(0x142e45, 0x337781, 0xc4b88e, 0x627f53, 0x9b865b, 0xe0d3b6),
            MapKind.Bastion => new TerrainPalette(0x111f37, 0x3d758c, 0xb5b6a7, 0x637969, 0x716c67, 0xe1e7eb),
            MapKind.Desert  => new TerrainPalette(0x143851, 0x367e80, 0xd9ae74, 0xc89662, 0x915e41, 0xf0d397),
            _ => new TerrainPalette(0x082136, 0x1c646c, 0xa3a37c, 0x58795e, 0x87846b, 0xcecab2)
        };
    }

    public sealed class Landscape : IDisposable
    {
        const int ChunkCells = 48;
        const int ApronCells = 12;
        const float ApronWidth = 64;
        const float WaterLevel = .016f;
        const int GrainSize = 128;
        const string ResourcesPath = "TidelockLandscape/";

        readonly struct Chunk
        {
            public readonly Mesh Ground;
            public readonly Mesh Water;

            public Chunk(Mesh ground, Mesh water)
            {
                Ground = ground;
                Water = water;
            }
        }

        readonly World world;
        readonly List<Chunk> chunks = new List<Chunk>();
        readonly Material groundMaterial;
        readonly Material waterMaterial;
        readonly Texture2D fog;
        readonly Texture2D scars;
        readonly Texture2D grain;
        readonly Texture2D reflection;
        readonly byte[] fogPixels;
        readonly int fogSize;
        readonly float[,] groundHeights;
        internal Texture Visibility => fog;
        internal Texture Scars => scars;
        int scarTick = -1;
        int fogViewer = int.MinValue;
        int fogTick = -1;
        bool fogEnabled;
        bool disposed;

        public Landscape(World w)
        {
            world = w;
            fogSize = Mathf.Clamp(Mathf.CeilToInt(w.Size / 3.1f), 64, 384);
            fogPixels = new byte[fogSize * fogSize];
            fog = new Texture2D(fogSize, fogSize, TextureFormat.R8, false, true)
            {
                name = "Tidelock visibility",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            int resolution = Mathf.Clamp(Mathf.CeilToInt(w.Size * 4), 512, 4096);
            scars = new Texture2D(resolution, resolution, TextureFormat.R8, false, true)
            {
                name = "Tidelock impact scars",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            scars.LoadRawTextureData(new byte[resolution * resolution]);
            scars.Apply(false, false);
            grain = MakeGrain(w.Config.Seed);
            groundMaterial = Surface("EstuaryGround");
            groundMaterial.SetTexture("_Scars", scars);
            groundMaterial.SetFloat("_Aridity", world.Map.PaletteKind is MapKind.Desert or MapKind.Ares ? 1 : 0);
            BindLayer("_Meadow", "rocky_terrain_02", "2k");
            BindLayer("_Soil", "grass_path_2");
            BindLayer("_Cliff", "aerial_rocks_02");
            BindLayer("_Beach", "coast_sand_03");
            waterMaterial = Surface("EstuaryWater");
            if (world.Map.Planet || world.Map.Kind == MapKind.Procedural)
            {
                var colors = TerrainPalette.For(world.Map.PaletteKind);
                groundMaterial.SetFloat("_Biome", (int)world.Map.Climate);
                groundMaterial.SetColor("_Strand", colors.Beach);
                groundMaterial.SetColor("_Lowland", colors.Lowland);
                groundMaterial.SetColor("_Highland", colors.Highland);
                groundMaterial.SetColor("_Summit", colors.Summit);
                waterMaterial.SetColor("_Deep", colors.Deep);
                waterMaterial.SetColor("_Shelf", colors.Shelf);
            }
            groundHeights = MakeMeshes();
            if (world.Map.Kind == MapKind.Procedural && chunks.Exists(chunk => chunk.Water != null))
            {
                reflection = MakeReflection();
                waterMaterial.SetTexture("_TerrainHeight", reflection);
                waterMaterial.SetColor("_ShoreColor", TerrainPalette.For(world.Map.PaletteKind).Highland);
            }
        }

        // The water can trace the reflected skyline without rendering another camera.
        // Compress heights near sea level with more precision than remote peaks.
        Texture2D MakeReflection()
        {
            int width = groundHeights.GetLength(0) - ApronCells * 2;
            var texture = new Texture2D(width, width, TextureFormat.R8, false, true)
            {
                name = "Tidelock coastal heights", filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave
            };
            var pixels = texture.GetRawTextureData<byte>();
            for (int z = 0; z < width; z++)
            for (int x = 0; x < width; x++)
            {
                float h = Mathf.Max(0, groundHeights[x + ApronCells, z + ApronCells] - WaterLevel);
                pixels[z * width + x] = (byte)(255 * h / (h + 12));
            }
            texture.Apply(false, true);
            return texture;
        }

        void BindLayer(string layer, string name, string resolution = "1k")
        {
            string path = ResourcesPath + name;
            groundMaterial.SetTexture(layer, Resources.Load<Texture2D>(path + "_diff_" + resolution));
            groundMaterial.SetTexture(layer + "Normal", Resources.Load<Texture2D>(path + "_nor_gl_1k"));
        }

        Material Surface(string name)
        {
            var material = new Material(Resources.Load<Shader>(ResourcesPath + name))
            {
                name = name,
                hideFlags = HideFlags.DontSave
            };
            material.SetFloat("_Alpine", world.Map.Alpine ? 1 : 0);
            material.SetTexture("_Visibility", fog);
            material.SetTexture("_Grain", grain);
            material.SetFloat("_MapSize", world.Size);
            return material;
        }

        public void Draw(int viewer, float clock, Signals signals)
        {
            if (disposed) return;
            UpdateFog(viewer);
            UpdateScars(clock, signals);
            foreach (Chunk chunk in chunks)
            {
                Graphics.DrawMesh(chunk.Ground, Matrix4x4.identity, groundMaterial, 0, null, 0, null,
                    ShadowCastingMode.On, true, null, LightProbeUsage.Off);
                if (chunk.Water != null)
                    Graphics.DrawMesh(chunk.Water, Matrix4x4.identity, waterMaterial, 0, null, 0, null,
                        ShadowCastingMode.Off, true, null, LightProbeUsage.Off);
            }
        }

        void UpdateScars(float clock, Signals signals)
        {
            int through = Mathf.Min(world.Tick - 1, Mathf.FloorToInt((clock - Signals.ContactTime) / World.Dt));
            if (through <= scarTick) return;
            using var marks = new NativeList<Scar>(Allocator.TempJob);
            for (int i = world.Flashes.Count - 1; i >= 0; i--)
            {
                Flash hit = world.Flashes[i];
                if (hit.Tick <= scarTick) break;
                if (hit.Tick > through || !hit.TerrainImpact.HasValue ||
                    hit.Gun == null || (hit.Gun.Hits & Targets.Ground) == 0 || hit.Gun.Kind == ShotKind.Tractor) continue;
                Vector3 origin = hit.TerrainImpact.Value;
                var point = new Vector2(origin.x, origin.z);
                bool splash = hit.Kind is "blast" or "nuke";
                if (!splash && world.Map.Height(point) <= WaterLevel) continue;

                marks.Add(new Scar
                {
                    Origin = origin, Tick = hit.Tick, Radius = signals.ScarRadius(hit),
                    SplashRadius = splash ? hit.Radius : 0
                });
            }
            scarTick = through;
            if (marks.Length == 0) return;

            using var changed = new NativeArray<byte>(1, Allocator.TempJob);
            new ScarJob
            {
                Marks = marks.AsArray(), Pixels = scars.GetRawTextureData<byte>(), Changed = changed,
                Width = scars.width, Scale = scars.width / world.Size,
                Geometry = world.Map.IntelSightGeometry, Terrain = world.SightTerrain
            }.Run();
            if (changed[0] != 0) scars.Apply(false, false);
        }

        struct Scar
        {
            public Vector3 Origin;
            public float Radius, SplashRadius;
            public int Tick;
        }

        [BurstCompile(FloatMode = FloatMode.Strict)]
        struct ScarJob : IJob
        {
            [ReadOnly] public NativeArray<Scar> Marks;
            public NativeArray<byte> Pixels, Changed;
            public int Width;
            public float Scale;
            public SightGeometry Geometry;
            public NativeSightSamples Terrain;

            public void Execute()
            {
                for (int i = 0; i < Marks.Length; i++) Stamp(Marks[i]);
            }

            void Stamp(Scar mark)
            {
                float footprint = mark.Radius * Scale;
                float radius = Mathf.Max(1, footprint);
                float splashRadius = mark.SplashRadius * Scale;
                float strength = (splashRadius > 0 ? 1 : .72f) * Mathf.Min(1, footprint);
                Vector2 center = new Vector2(mark.Origin.x, mark.Origin.z) * Scale - Vector2.one * .5f;
                int x0 = Mathf.Max(0, Mathf.CeilToInt(center.x - radius));
                int z0 = Mathf.Max(0, Mathf.CeilToInt(center.y - radius));
                int x1 = Mathf.Min(Width - 1, Mathf.FloorToInt(center.x + radius));
                int z1 = Mathf.Min(Width - 1, Mathf.FloorToInt(center.y + radius));
                for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = x - center.x, dz = z - center.y;
                    float d2 = dx * dx + dz * dz;
                    float reach2 = radius * radius;
                    if (d2 >= reach2) continue;
                    if (splashRadius > 0)
                    {
                        float ground = Geometry.Height(new Vector2((x + .5f) / Scale, (z + .5f) / Scale), Terrain);
                        if (ground <= WaterLevel) continue;
                        float dy = (mark.Origin.y - ground) * Scale;
                        reach2 = Mathf.Min(reach2, splashRadius * splashRadius - dy * dy);
                        if (d2 >= reach2) continue;
                    }
                    float depth = 1 - Mathf.Sqrt(d2 / reach2) * (1 + .32f * Hash(x, z, mark.Tick));
                    int index = z * Width + x;
                    int value = Mathf.RoundToInt(depth * strength * 255);
                    if (value <= Pixels[index]) continue;
                    Pixels[index] = (byte)value;
                    Changed[0] = 1;
                }
            }
        }

        void UpdateFog(int viewer)
        {
            bool enabled = world.Config.Fog && viewer >= 0;
            bool changed = viewer != fogViewer || enabled != fogEnabled;
            if (!changed && (!enabled || world.Tick / 2 == fogTick / 2)) return;

            fogViewer = viewer;
            fogTick = world.Tick;
            fogEnabled = enabled;
            world.FillVisibility(viewer, fogPixels, fogSize);

            fog.LoadRawTextureData(fogPixels);
            fog.Apply(false, false);
        }

        internal float SurfaceHeight(Vector2 point)
        {
            int cells = groundHeights.GetLength(0) - 1 - 2 * ApronCells;
            float x = Mathf.Clamp01(point.x / world.Size) * cells;
            float z = Mathf.Clamp01(point.y / world.Size) * cells;
            int i = Mathf.Min((int)x, cells - 1), j = Mathf.Min((int)z, cells - 1);
            float u = x - i, v = z - j;
            i += ApronCells;
            j += ApronCells;
            float b = groundHeights[i + 1, j], c = groundHeights[i, j + 1];
            return u + v <= 1
                ? groundHeights[i, j] * (1 - u - v) + b * u + c * v
                : groundHeights[i + 1, j + 1] * (u + v - 1) + b * (1 - v) + c * (1 - u);
        }

        // Share the baked forest floor and mineral clearings with instanced foliage.
        float[,] soil;
        internal float SoilAt(Vector2 point)
        {
            if (soil == null) return 0;
            float scale = (soil.GetLength(0) - 1) / world.Size;
            return soil[Mathf.RoundToInt(point.x * scale), Mathf.RoundToInt(point.y * scale)];
        }

        float[,] MakeMeshes()
        {
            bool generated = world.Map.Kind == MapKind.Procedural;
            int interior = generated ? Mathf.Clamp(Mathf.CeilToInt(world.Size / .76f), 32, 832)
                : Mathf.Clamp(Mathf.CeilToInt(world.Size / 1.12f), 32, 600);
            int cells = interior + ApronCells * 2;
            var coords = new float[cells + 1];
            for (int i = 0; i <= cells; i++)
            {
                float t = i - ApronCells;
                if (t < 0) coords[i] = -ApronDistance(-t / ApronCells);
                else if (t <= interior) coords[i] = t * world.Size / interior;
                else coords[i] = world.Size + ApronDistance((t - interior) / ApronCells);
            }

            var heights = new float[cells + 1, cells + 1];
            for (int z = 0; z <= cells; z++)
            for (int x = 0; x <= cells; x++)
            {
                Vector2 point = new Vector2(coords[x], coords[z]);
                Vector2 boundary = world.Map.Clamp(point);
                float offshore = Vector2.Distance(point, boundary);
                float depthBlend = Mathf.SmoothStep(0, 1, offshore / 48);
                heights[x, z] = Mathf.Lerp(world.Map.Height(boundary), -21, depthBlend);
            }

            var light = generated ? TerrainRelief.Bake(heights, ApronCells, world.Size / interior, world.Map.Seed) : null;
            soil = world.Map.Climate is Biome.Temperate or Biome.Tropical ?
                TerrainRelief.Soil(world.Map, interior) : null;
            for (int z = 0; z < cells; z += ChunkCells)
            for (int x = 0; x < cells; x += ChunkCells)
                chunks.Add(BuildChunk(x, z, Mathf.Min(ChunkCells, cells - x),
                    Mathf.Min(ChunkCells, cells - z), coords, heights, light, soil));
            return heights;
        }

        float ApronDistance(float t) => t * ApronWidth + Mathf.Pow(t, 9) * world.Size;

        Chunk BuildChunk(int startX, int startZ, int width, int height, float[] coords, float[,] heights,
            Vector2[,] light, float[,] soil)
        {
            int row = width + 1;
            int count = row * (height + 1);
            var vertices = new Vector3[count];
            var normals = new Vector3[count];
            var relief = new Vector4[count];
            var groundIndices = new List<int>(width * height * 6);
            var waterIndices = new List<int>();
            var ledges = new List<int>();
            int last = coords.Length - 1;
            int reach = Mathf.Clamp(Mathf.RoundToInt(8 / (coords[ApronCells + 1] - coords[ApronCells])), 1, ApronCells);
            for (int z = 0; z <= height; z++)
            for (int x = 0; x <= width; x++)
            {
                int sx = startX + x;
                int sz = startZ + z;
                int id = z * row + x;
                float h = heights[sx, sz];
                int loX = Mathf.Max(0, sx - 1), hiX = Mathf.Min(last, sx + 1);
                int loZ = Mathf.Max(0, sz - 1), hiZ = Mathf.Min(last, sz + 1);
                float west = heights[loX, sz], east = heights[hiX, sz];
                float south = heights[sx, loZ], north = heights[sx, hiZ];
                float slopeX = (east - west) / (coords[hiX] - coords[loX]);
                float slopeZ = (north - south) / (coords[hiZ] - coords[loZ]);
                float hollow = (west + east + south + north) * .25f - h;
                if (sx >= reach && sz >= reach && sx + reach <= last && sz + reach <= last)
                {
                    float rim = (heights[sx - reach, sz] + heights[sx + reach, sz]
                        + heights[sx, sz - reach] + heights[sx, sz + reach]) * .25f;
                    hollow += (rim - h) * .43f;
                }

                vertices[id] = new Vector3(coords[sx], h, coords[sz]);
                normals[id] = new Vector3(-slopeX, 1, -slopeZ).normalized;
                bool inside = sx >= ApronCells && sz >= ApronCells && sx <= last - ApronCells && sz <= last - ApronCells;
                Vector2 exposure = inside && light != null ? light[sx, sz] : Vector2.one;
                float wear = inside && soil != null ? soil[sx - ApronCells, sz - ApronCells] : 0;
                relief[id] = new Vector4(wear, Mathf.Clamp(hollow, -1.25f, 1.25f), exposure.x, exposure.y);

                if (x == width || z == height) continue;
                if (light != null && inside && h > -.65f)
                {
                    float up = normals[id].y;
                    float chance = h < 1.15f ? .049f : up > .48f && up < .83f ? .054f : 0;
                    if (chance > 0 && Hash(sx, sz, world.Map.Seed) < chance &&
                        ledges.Count < (ushort.MaxValue - count) / (Fragments * BlockVertices)) ledges.Add(id);
                }
                int a = id, b = id + 1, c = id + row, d = c + 1;
                AddTriangle(groundIndices, a, c, b);
                AddTriangle(groundIndices, b, c, d);
                float hB = heights[sx + 1, sz];
                float hC = heights[sx, sz + 1];
                if (Mathf.Min(h, hB, hC) < WaterLevel)
                    AddTriangle(waterIndices, a, c, b);
                if (Mathf.Min(hB, hC, heights[sx + 1, sz + 1]) < WaterLevel)
                    AddTriangle(waterIndices, b, c, d);
            }

            Mesh water = null;
            if (waterIndices.Count != 0)
            {
                var surface = new Vector3[count];
                var shelf = new Vector4[count];
                for (int i = 0; i < count; i++)
                {
                    surface[i] = new Vector3(vertices[i].x, WaterLevel, vertices[i].z);
                    // Magnitude of the seabed gradient, interpolated across the shoreline.
                    float y = normals[i].y;
                    shelf[i] = relief[i];
                    shelf[i].x = WaterLevel - vertices[i].y;
                    shelf[i].y = Mathf.Sqrt(Mathf.Max(0, 1 - y * y)) / Mathf.Max(.12f, y);
                }
                water = MakeMesh("Estuary water", surface, shelf, waterIndices);
            }
            if (ledges.Count != 0)
            {
                int total = count + ledges.Count * BlockVertices * Fragments;
                Array.Resize(ref vertices, total);
                Array.Resize(ref normals, total);
                Array.Resize(ref relief, total);
                foreach (int anchor in ledges)
                {
                    AddLedge(anchor, count, vertices, normals, relief, groundIndices, world.Map.Seed);
                    count += BlockVertices * Fragments;
                }
            }
            return new Chunk(MakeMesh("Estuary ground", vertices, relief, groundIndices, normals), water);
        }

        // Each outcrop is embedded in the slope and trails two smaller fragments.
        // Append them to the ground mesh so they cast shadows and share the cliff material.
        const int Sides = 6;
        const int BlockVertices = 2 * Sides + 1;
        const int Fragments = 3;

        static void AddLedge(int anchor, int start, Vector3[] vertices, Vector3[] normals,
            Vector4[] relief, List<int> triangles, int seed)
        {
            Vector3 p = vertices[anchor], up = normals[anchor];
            uint state = unchecked((uint)(seed ^ (int)(p.x * 92357) ^ (int)(p.z * 123479)));
            float Next()
            {
                state = unchecked(state * 1664525u + 1013904223u);
                return (state >> 8) * (1f / 16777216f);
            }

            float extent = (.41f + Next() * .93f) * Mathf.Lerp(1.92f, .67f, up.y);
            Vector3 strike = Vector3.Cross(up, Vector3.up).normalized;
            if (strike.sqrMagnitude < .01f) strike = Vector3.right;
            Vector3 down = Vector3.Cross(up, strike);
            for (int j = 0; j < Fragments; j++)
            {
                float scale = extent * (j == 0 ? 1 : .22f + .46f * Next());
                float angle = Next() * 1.44f - .72f;
                Vector3 axis = strike * Mathf.Cos(angle) + down * Mathf.Sin(angle);
                Vector3 cross = Vector3.Cross(up, axis);
                Vector3 center = p + strike * (extent * j * .49f) + down * (Next() * scale * .53f);
                float height = (.46f + .68f * Next()) * scale;
                Vector3 tip = center + axis * ((Next() - .5f) * scale) + up * height;
                int top = start + BlockVertices - 1;
                vertices[top] = tip;
                normals[top] = up;
                // Hollow values below the ground range identify bare stone in the shader.
                Vector4 sample = relief[anchor];
                sample.y = -2;
                relief[top] = sample;
                for (int k = 0; k < Sides; k++)
                {
                    float a = (k + .49f * Next()) * (Mathf.PI * 2 / Sides);
                    Vector3 ray = axis * Mathf.Cos(a) + cross * (.69f * Mathf.Sin(a));
                    Vector3 side = ray * (scale * (.78f + .44f * Next()));
                    int lower = start + k * 2, upper = lower + 1;
                    int next = k == Sides - 1 ? start : lower + 2;
                    vertices[lower] = Vector3.Lerp(center, p, .56f) + side - up * scale;
                    vertices[upper] = center + side * (.54f + Next() * .42f) + up * (height * (.24f + .65f * Next()));
                    normals[lower] = ray.normalized;
                    normals[upper] = (ray + up * (.27f + Next() * .77f)).normalized;
                    relief[upper] = relief[lower] = sample;
                    relief[lower].w *= .41f;
                    AddTriangle(triangles, lower, next, upper);
                    AddTriangle(triangles, next, next + 1, upper);
                    AddTriangle(triangles, upper, next + 1, top);
                }
                start += BlockVertices;
            }
        }

        static void AddTriangle(List<int> indices, int a, int b, int c)
        {
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
        }

        static Mesh MakeMesh(string name, Vector3[] vertices, Vector4[] relief, List<int> indices, Vector3[] normals = null)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave, vertices = vertices };
            mesh.SetUVs(0, relief);
            if (normals != null) mesh.normals = normals;
            mesh.SetTriangles(indices, 0, true);
            mesh.UploadMeshData(true);
            return mesh;
        }

        static Texture2D MakeGrain(int seed)
        {
            var texture = new Texture2D(GrainSize, GrainSize, TextureFormat.RGBA32, true, true)
            {
                name = "Tidelock sediment grain",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4,
                hideFlags = HideFlags.DontSave
            };
            var pixels = new Color32[GrainSize * GrainSize];
            for (int z = 0; z < GrainSize; z++)
            for (int x = 0; x < GrainSize; x++)
            {
                float u = (float)x / GrainSize, v = (float)z / GrainSize;
                float warp = GrainNoise(u, v, 5, seed + 71);
                float clouds = GrainNoise(u, v, 7, seed + 1) * .66f
                    + GrainNoise(u, v, 18, seed + 2) * .34f;
                float sediment = GrainNoise(u + warp * .095f, v, 16, seed + 3) * .61f
                    + GrainNoise(u, v, 39, seed + 4) * .39f;
                float grit = GrainNoise(u, v, 49, seed + 5) * .55f
                    + Hash(x, z, seed + 6) * .45f;
                pixels[z * GrainSize + x] = new Color32(
                    (byte)(clouds * 255), (byte)(sediment * 255), (byte)(grit * 255), (byte)(warp * 255));
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        static float GrainNoise(float u, float v, int frequency, int seed)
        {
            float x = u * frequency, z = v * frequency;
            int ix = Mathf.FloorToInt(x), iz = Mathf.FloorToInt(z);
            float tx = x - ix, tz = z - iz;
            tx = tx * tx * (3 - 2 * tx);
            tz = tz * tz * (3 - 2 * tz);
            int x0 = ix % frequency, x1 = (ix + 1) % frequency;
            int z0 = iz % frequency, z1 = (iz + 1) % frequency;
            return Mathf.Lerp(
                Mathf.Lerp(Hash(x0, z0, seed), Hash(x1, z0, seed), tx),
                Mathf.Lerp(Hash(x0, z1, seed), Hash(x1, z1, seed), tx), tz);
        }

        static float Hash(int x, int z, int seed)
        {
            unchecked
            {
                uint bits = (uint)x * 0x9e3779b9u ^ (uint)z * 0x85ebca77u ^ (uint)seed * 0xc2b2ae3du;
                bits ^= bits >> 16;
                bits *= 0x7feb352du;
                bits ^= bits >> 15;
                bits *= 0x846ca68bu;
                return ((bits ^ (bits >> 16)) & 0xffff) / 65535f;
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            foreach (Chunk chunk in chunks)
            {
                UnityEngine.Object.Destroy(chunk.Ground);
                if (chunk.Water != null) UnityEngine.Object.Destroy(chunk.Water);
            }
            chunks.Clear();
            UnityEngine.Object.Destroy(groundMaterial);
            UnityEngine.Object.Destroy(waterMaterial);
            UnityEngine.Object.Destroy(grain);
            if (reflection != null) UnityEngine.Object.Destroy(reflection);
            UnityEngine.Object.Destroy(fog);
            UnityEngine.Object.Destroy(scars);
        }
    }
}
