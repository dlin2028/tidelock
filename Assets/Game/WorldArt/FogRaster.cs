using System;

namespace Tide
{
    public partial class World
    {
        internal void FillVisibility(int viewer, byte[] pixels, int size)
        {
            if (viewer < 0 || !Config.Fog)
            {
                Array.Fill(pixels, (byte)255);
                return;
            }
            Array.Clear(pixels, 0, pixels.Length);
            if (intelSides == null || viewer >= intelPlayerSide.Length) return;
            uint bit = IntelPlayerBit(viewer);
            float step = Size / size;
            Span<int> local = stackalloc int[size];
            Span<int> first = stackalloc int[intelChunkStride + 1];
            int next = 0;
            for (int i = 0; i < size; i++)
            {
                int cell = IntelCell((i + .5f) * step);
                local[i] = cell % IntelChunkWidth;
                while (next <= cell / IntelChunkWidth) first[next++] = i;
            }
            while (next <= intelChunkStride) first[next++] = size;

            foreach (var chunk in intelExplored)
            {
                int column = chunk.Key % intelChunkStride;
                int row = chunk.Key / intelChunkStride;
                int x0 = first[column], x1 = first[column + 1];
                uint[] explored = chunk.Value;
                intelCoverage.TryGetValue(chunk.Key, out var coverage);
                for (int z = first[row]; z < first[row + 1]; z++)
                {
                    int start = local[z] * IntelChunkWidth;
                    int dest = z * size;
                    for (int x = x0; x < x1; x++)
                    {
                        int offset = start + local[x];
                        if ((explored[offset] & bit) == 0) continue;
                        bool lit = coverage != null && ((IntelRead(coverage, offset, IntelBand.Visual)
                            | IntelRead(coverage, offset, IntelBand.Omni)) & bit) != 0;
                        pixels[dest + x] = lit ? (byte)255 : (byte)137;
                    }
                }
            }
        }
    }
}
