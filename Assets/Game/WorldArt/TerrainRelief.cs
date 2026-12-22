using UnityEngine;

namespace Tide
{
    // Shared by the landscape and the chart. Only operates on render samples, never Field's heights.
    internal static class TerrainRelief
    {
        internal static readonly Quaternion Morning = Quaternion.Euler(31, -57, 0);
        internal static readonly Vector3 Sun = Morning * Vector3.back;

        internal static float[,] Soil(Field field, int cells)
        {
            var soil = new float[cells + 1, cells + 1];
            float scale = cells / field.Size;
            void Patch(Vector2 p, float radius, float weight)
            {
                p *= scale;
                radius *= scale;
                int endX = Mathf.Min(cells, Mathf.CeilToInt(p.x + radius));
                int endZ = Mathf.Min(cells, Mathf.CeilToInt(p.y + radius));
                for (int x = Mathf.Max(0, (int)(p.x - radius)); x <= endX; x++)
                for (int z = Mathf.Max(0, (int)(p.y - radius)); z <= endZ; z++)
                {
                    float dx = x - p.x, dz = z - p.y;
                    float d = Mathf.Clamp01(1 - (dx * dx + dz * dz) / (radius * radius));
                    float value = d * d * weight;
                    if (Mathf.Abs(value) > Mathf.Abs(soil[x, z])) soil[x, z] = value;
                }
            }

            foreach (Vector2 tree in field.Trees) Patch(tree, 6.4f, -.91f);
            foreach (Vector2 rock in field.Rocks) Patch(rock, 3.7f, .85f);
            foreach (var site in field.Deposits)
            {
                if (field.Height(site.Pos) < 0) continue;
                Patch(site.Pos, 6.4f, 1);
                // Exposed sediment in the direction of the local vein.
                float angle = Mathf.PerlinNoise(site.Pos.x * .019f, site.Pos.y * .019f) * Mathf.PI * 2;
                var axis = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                for (int j = 1; j < 5; j++)
                {
                    Patch(site.Pos + axis * (j * 2.1f), 4.2f, .95f - j * .12f);
                    Patch(site.Pos - axis * (j * 1.6f), 3.2f, .86f - j * .14f);
                }
            }
            return soil;
        }

        internal static Vector2[,] Bake(float[,] heights, int border, float step, int seed)
        {
            int size = heights.GetLength(0);
            int last = size - border - 1;
            var light = new Vector2[size, size];
            float shift = (seed & 4095) * .37f;
            // Keep the slope stencil independent of scan order. Displace only the steep faces,
            // with broad gullies following the strike and smaller breaks in the exposed rock.
            var original = (float[,])heights.Clone();
            for (int x = border + 1; x < last; x++)
            for (int z = border + 1; z < last; z++)
            {
                float h = original[x, z];
                if (h < .1f) continue;
                float dx = original[x + 1, z] - original[x - 1, z];
                float dz = original[x, z + 1] - original[x, z - 1];
                float grade = Mathf.Sqrt(dx * dx + dz * dz) / (2 * step);
                if (grade < .34f) continue;
                float u = (x - border) * step + shift, v = (z - border) * step + shift;
                float fold = Mathf.PerlinNoise(u * .095f, v * .095f);
                float joint = Mathf.PerlinNoise(u * .246f + fold, v * .246f + h * .041f);
                float crack = Mathf.Abs(joint - .5f);
                float relief = (fold - .5f) * 1.95f + (crack - .14f) * 2.2f
                    + (Mathf.PerlinNoise(u * .57f, v * .57f) - .5f) * .56f;
                float reach = Mathf.Min(h * .26f, Mathf.Min(5.6f, (grade - .34f) * .91f));
                heights[x, z] += Mathf.Clamp(relief, -1, 1) * reach;
            }

            // Sweep the sunward horizon across the grid in linear time. The morning light
            // comes from +X, -Z. Projecting one column advances less than one row.
            float dzPerColumn = -Sun.z / Sun.x;
            float drop = step * Sun.y / Sun.x;
            int near = Mathf.Max(1, Mathf.RoundToInt(3 / step));
            int far = Mathf.Max(near + 1, Mathf.RoundToInt(15 / step));
            var horizon = new float[size];
            for (int x = last; x >= border; x--)
            for (int z = last; z >= border; z--)
            {
                float h = heights[x, z];
                float rim = z == border || x == last ? h :
                    Mathf.Lerp(horizon[z], horizon[z - 1], dzPerColumn) - drop;
                horizon[z] = Mathf.Max(h, rim);
                float sun = 1 - Mathf.SmoothStep(0, 1, (rim - Mathf.Max(h, 0)) / (step * 1.8f));
                float sky = 1;
                if (h > -2)
                {
                    float shelter = Shelter(heights, x, z, near, step, border, last) * .62f
                        + Shelter(heights, x, z, far, step, border, last) * .38f;
                    sky -= shelter * .15f;
                }
                light[x, z] = new Vector2(sun, sky);
            }
            return light;
        }

        static float Shelter(float[,] h, int x, int z, int r, float step, int start, int end)
        {
            float center = h[x, z];
            float scale = .83f / (r * step);
            return Mathf.Clamp01((h[Mathf.Max(start, x - r), z] - center) * scale)
                 + Mathf.Clamp01((h[Mathf.Min(end, x + r), z] - center) * scale)
                 + Mathf.Clamp01((h[x, Mathf.Max(start, z - r)] - center) * scale)
                 + Mathf.Clamp01((h[x, Mathf.Min(end, z + r)] - center) * scale);
        }
    }
}
