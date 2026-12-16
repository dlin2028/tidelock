using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using UnityEngine;

namespace Tide
{
    interface ISightSamples
    {
        float Read(int i);
    }

    struct ManagedSightSamples : ISightSamples
    {
        public float[] Heights;
        public float Read(int i) => Heights[i];
    }

    struct NativeSightSamples : ISightSamples
    {
        [ReadOnly] public NativeArray<float> Heights;
        public float Read(int i) => Heights[i];
    }

    struct SightGeometry
    {
        public int Samples;
        public float Spacing, Size, Highest;

        internal float Height<T>(Vector2 p, T terrain) where T : struct, ISightSamples
        {
            float x = ClampAxis(p.x) / Spacing, z = ClampAxis(p.y) / Spacing;
            int ix = Math.Min((int)x, Samples - 2), iz = Math.Min((int)z, Samples - 2);
            int i = iz * Samples + ix;
            float u = x - ix, v = z - iz;
            float lo = terrain.Read(i), hi = terrain.Read(i + Samples);
            float lower = lo + (terrain.Read(i + 1) - lo) * u;
            float upper = hi + (terrain.Read(i + Samples + 1) - hi) * u;
            return lower + (upper - lower) * v;
        }

        float ClampAxis(float x) => float.IsNaN(x) ? Size * .5f : Math.Min(Size, Math.Max(0, x));

        public bool Ray<T>(Vector2 a, Vector2 b, float lift, T terrain) where T : struct, ISightSamples
        {
            float origin = Math.Max(0, Height(a, terrain)) + Math.Max(.35f, lift);
            float target = Math.Max(0, Height(b, terrain)) + 1.25f;
            if (Math.Min(origin, target) >= Highest) return true;
            Vector2 difference = b - a;
            float distance = (float)Math.Sqrt(difference.x * difference.x + difference.y * difference.y);
            float interval = Math.Max(3, Math.Min(15, Spacing * 1.75f));
            int steps = Math.Max(1, Math.Min(200, (int)Math.Ceiling(distance / interval)));
            Vector2 delta = difference / steps;
            float rise = (target - origin) / steps;
            for (int i = 1; i < steps; i++)
                if (Height(a + delta * i, terrain) > origin + rise * i + .18f) return false;
            return true;
        }
    }

    public partial class World
    {
        const int IntelTileWords = IntelChunkArea * 2 + 1;
        const int IntelMaxLinks = 131072;
        int[] intelTileHeads;
        int[] intelTileKeys;

        readonly struct IntelSource
        {
            public readonly Vector2 Position;
            public readonly float Radius;
            public readonly uint Side;
            public readonly int Lift;

            public IntelSource(Vector2 position, uint side, float radius, int lift)
            {
                Position = position;
                Radius = radius;
                Side = side;
                Lift = lift;
            }

            public int TileLimit
            {
                get
                {
                    int width = 2 + (int)(2 * Radius / (IntelCellWidth * IntelChunkWidth));
                    return width * width;
                }
            }
        }

        struct IntelLink
        {
            public IntelSource Source;
            public int Previous;
        }

        struct IntelTile
        {
            public int X, Z, Head;
        }

        internal NativeSightSamples SightTerrain
        {
            get
            {
                if (!intelSightTerrain.Heights.IsCreated) intelSightTerrain = Map.IntelSightSnapshot();
                return intelSightTerrain;
            }
        }

        void IntelPaintTiles()
        {
            intelTileHeads ??= new int[intelChunkStride * intelChunkStride];
            intelTileKeys ??= new int[intelTileHeads.Length];
            int first = 0;
            while (first < intelVisionSources.Count)
            {
                int limit = 0, end = first;
                while (end < intelVisionSources.Count && limit < IntelMaxLinks)
                    limit += intelVisionSources[end++].TileLimit;
                IntelPaintBatch(first, end, limit);
                first = end;
            }
        }

        void IntelPaintBatch(int first, int end, int limit)
        {
            var links = new NativeArray<IntelLink>(limit, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
            using var releaseLinks = links;
            int count = 0, tiles = 0;
            for (int i = first; i < end; i++)
            {
                IntelSource s = intelVisionSources[i];
                int x0 = IntelCell(s.Position.x - s.Radius) / IntelChunkWidth;
                int x1 = IntelCell(s.Position.x + s.Radius) / IntelChunkWidth;
                int z0 = IntelCell(s.Position.y - s.Radius) / IntelChunkWidth;
                int z1 = IntelCell(s.Position.y + s.Radius) / IntelChunkWidth;
                for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    int key = z * intelChunkStride + x;
                    int previous = intelTileHeads[key];
                    if (previous == 0) intelTileKeys[tiles++] = key;
                    links[count++] = new IntelLink { Source = s, Previous = previous };
                    intelTileHeads[key] = count;
                }
            }

            var work = new NativeArray<IntelTile>(tiles, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
            using var releaseWork = work;
            for (int i = 0; i < tiles; i++)
            {
                int key = intelTileKeys[i];
                work[i] = new IntelTile
                {
                    X = key % intelChunkStride * IntelChunkWidth,
                    Z = key / intelChunkStride * IntelChunkWidth,
                    Head = intelTileHeads[key]
                };
                intelTileHeads[key] = 0;
            }

            using var masks = new NativeArray<uint>(tiles * IntelTileWords, Allocator.TempJob);
            new IntelSightJob
            {
                Geometry = Map.IntelSightGeometry, Terrain = SightTerrain, Cells = intelCells,
                Tiles = work, Links = links, Masks = masks
            }.Schedule(tiles, 1).Complete();
            for (int i = 0; i < tiles; i++)
            {
                int offset = i * IntelTileWords;
                if (masks[offset + IntelChunkArea * 2] == 0) continue;
                int key = intelTileKeys[i];
                uint[] coverage = IntelGetCoverage(key);
                uint[] explored = IntelGetExplored(key);
                for (int j = 0; j < IntelChunkArea; j++)
                {
                    uint visual = masks[offset + j];
                    coverage[j] |= visual;
                    coverage[IntelChunkArea + j] |= masks[offset + IntelChunkArea + j];
                    explored[j] |= visual;
                }
            }
        }

        [BurstCompile(FloatMode = FloatMode.Strict)]
        struct IntelSightJob : IJobParallelFor
        {
            public SightGeometry Geometry;
            public NativeSightSamples Terrain;
            public int Cells;
            [ReadOnly] public NativeArray<IntelTile> Tiles;
            [ReadOnly] public NativeArray<IntelLink> Links;
            [NativeDisableParallelForRestriction] public NativeArray<uint> Masks;

            public void Execute(int index)
            {
                IntelTile tile = Tiles[index];
                int offset = index * IntelTileWords;
                int lastX = Math.Min(Cells, tile.X + IntelChunkWidth) - 1;
                int lastZ = Math.Min(Cells, tile.Z + IntelChunkWidth) - 1;
                int head = tile.Head;
                while (head != 0)
                {
                    IntelLink link = Links[head - 1];
                    head = link.Previous;
                    IntelSource s = link.Source;
                    int z0 = Math.Max(tile.Z, Mathf.CeilToInt((s.Position.y - s.Radius) / IntelCellWidth - .5f));
                    int z1 = Math.Min(lastZ, Mathf.FloorToInt((s.Position.y + s.Radius) / IntelCellWidth - .5f));
                    for (int z = z0; z <= z1; z++)
                    {
                        float centerZ = IntelCenter(z), dz = centerZ - s.Position.y;
                        float width = Mathf.Sqrt(Mathf.Max(0, s.Radius * s.Radius - dz * dz));
                        int x0 = Math.Max(tile.X, Mathf.CeilToInt((s.Position.x - width) / IntelCellWidth - .5f));
                        int x1 = Math.Min(lastX, Mathf.FloorToInt((s.Position.x + width) / IntelCellWidth - .5f));
                        if (x0 > x1) continue;
                        Masks[offset + IntelChunkArea * 2] = 1;
                        int cell = offset + (z - tile.Z) * IntelChunkWidth + x0 - tile.X;
                        for (int x = x0; x <= x1; x++, cell++)
                        {
                            float centerX = IntelCenter(x), dx = centerX - s.Position.x;
                            bool close = dx * dx + dz * dz <= IntelRevealRange * IntelRevealRange;
                            if ((Masks[cell] & s.Side) != 0 && (!close || (Masks[cell + IntelChunkArea] & s.Side) != 0)) continue;
                            if (!Geometry.Ray(s.Position, new Vector2(centerX, centerZ), s.Lift, Terrain)) continue;
                            Masks[cell] |= s.Side;
                            if (close) Masks[cell + IntelChunkArea] |= s.Side;
                        }
                    }
                }
            }
        }
    }

    public sealed partial class Field
    {
        internal SightGeometry IntelSightGeometry => new SightGeometry
        {
            Samples = samples, Spacing = spacing, Size = Size, Highest = highest
        };

        internal bool SightKernel(Vector2 a, Vector2 b, float lift)
            => IntelSightGeometry.Ray(a, b, lift, new ManagedSightSamples { Heights = heights });

        internal NativeSightSamples IntelSightSnapshot()
            => new NativeSightSamples { Heights = new NativeArray<float>(heights, Allocator.Persistent) };
    }
}
