using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        static void DrawRelease(FlightMesh fx, Vector3 pos, float size, float t, ImpactLook look, Color tint, int count)
        {
            bool collapse = look.Style == ImpactStyle.Singularity;
            bool sweep = look.Style == ImpactStyle.Condensation;
            float u = t / (collapse ? .78f : sweep ? .93f : .37f);
            if (u >= 1) return;
            float fade = (1 - u) * (1 - u);
            fx.Glow(pos, size * (sweep ? 1.63f : .68f), Opacity(sweep ? Ivory : tint, tint.a * fade));

            // The tractor kicks up a loose cloud that contracts into its intake
            // stream. A sweep leaves a short-lived column at each real pulse.
            int seed = Mathf.RoundToInt(pos.x * 19 + pos.z * 41);
            int wisps = Mathf.Min(count, collapse ? 3 : sweep ? 4 : 2);
            float extent = collapse ? 1 - u * u : u * (2 - u);
            float radius = size * (.15f + (sweep || collapse ? .72f : .29f) * extent);
            Color vapor = Opacity(Color.Lerp(Vapor, tint, collapse ? .42f : .21f), (sweep ? .53f : .36f) * (1 - u));
            for (int i = 0; i < wisps; i++)
            {
                Vector3 offset = Radial(Hash01(seed, i) * 2 * Mathf.PI) * (.22f + .48f * Hash01(seed + 1, i));
                offset.y = look.Rise * (.15f + (sweep ? 1.57f : .28f) * Hash01(seed + 2, i));
                if (collapse) offset *= 2.27f;
                Vector3 center = pos + offset * (size * extent);
                fx.Puff(center, radius, vapor, seed + i, u);
                if (sweep)
                    fx.Streak(pos, center, size * .21f, size * .036f,
                        Opacity(CutHeat, fade * .73f), Opacity(CutHeat, 0));
            }
        }

        static void DrawDischarge(FlightMesh fx, Camera camera, Vector3 pos, float size, float t, ImpactLook look,
            Color tint, int seed, int count, bool close)
        {
            bool arc = look.Style == ImpactStyle.Lightning;
            float u = t / (arc ? .51f : .36f);
            if (u >= 1) return;
            int stamp = seed + Mathf.FloorToInt(u * 4);
            float strength = (1 - u) * (.61f + .39f * Hash01(stamp, 2));
            fx.Glow(pos, size * (arc ? .98f : .53f), Opacity(tint, strength * .81f));
            if (!close) return;

            // Secondary shorts crawl only across the struck material. Longer arcs
            // between actual victims are drawn separately from the simulation.
            int shorts = Mathf.Min(count, arc && size > .65f ? 3 : 1);
            for (int i = 0; i < shorts; i++)
            {
                Vector3 axis = Radial(Hash01(seed, i) * 2 * Mathf.PI);
                axis.y = .17f * look.Rise * Hash01(stamp, i);
                float reach = (arc ? .87f : .43f) * (.61f + .39f * Hash01(stamp + 1, i));
                Vector3 tip = pos + axis * (reach * size);
                Lightning(fx, camera, pos, tip, .061f * size, .019f * size, tint, strength, stamp + i);
            }
        }

        static void DrawFizz(FlightMesh fx, Vector3 pos, float size, float t, ImpactLook look, Color tint, int seed, int count)
        {
            if (t >= .64f) return;
            fx.Glow(pos, size * .27f, Opacity(tint, .51f * (1 - Mathf.Clamp01(t * 4))));
            // Hot specks cool in flight. Each is emitted once and drops back under gravity.
            for (int i = 0; i < Mathf.Min(count, 5); i++)
            {
                float u = (t - .11f * Hash01(seed, i)) / (.29f + .24f * Hash01(seed + 1, i));
                if (u <= 0 || u >= 1) continue;
                Vector3 velocity = Radial(2 * Mathf.PI * Hash01(seed + 2, i)) * (.26f + .42f * Hash01(seed + 3, i));
                velocity.y = look.Rise * (.3f + .54f * Hash01(seed + 4, i));
                Vector3 tip = pos + (velocity - Vector3.up * (.51f * u)) * (size * u);
                Vector3 tail = tip - (velocity - Vector3.up * (1.02f * u)) * (size * Mathf.Min(u, .21f));
                fx.Streak(tail, tip, 0, size * .035f, Opacity(tint, 0), Opacity(Ivory, tint.a * .76f * (1 - u)));
            }
        }
    }
}
