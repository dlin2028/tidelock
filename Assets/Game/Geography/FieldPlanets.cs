using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public sealed partial class Field
    {
        // Keep both random pools stable for saved setups and replays.
        static readonly MapKind[] Planets =
        {
            MapKind.Ares, MapKind.Nix, MapKind.Pelagos, MapKind.Umbra, MapKind.Viridia
        };

        readonly bool rotatePlanet;
        internal bool NavalChart => kind is MapKind.Neris or MapKind.Vela or MapKind.Kestrel or MapKind.Bastion;
        internal bool Planet => NavalChart || kind is >= MapKind.Ares and <= MapKind.Viridia;
        internal bool Clustered { get; }

        float PlanetTerrain(float x, float z)
        {
            if (rotatePlanet) (x, z) = (z, 1 - x);
            float dx = x - .5f, dz = z - .5f;
            float u = Mathf.Abs(dx), v = Mathf.Abs(dz);
            float n = Fractal(x, z);
            float rough = Noise(x * 19, z * 19, 608) - .5f;
            float phase = Scatter(476, 17) * 6.28f;
            float plain = 3.2f + n * 3;
            float relief = Mathf.Min(1, Size / 420);
            switch (kind)
            {
                case MapKind.Neris:
                case MapKind.Vela:
                case MapKind.Kestrel:
                case MapKind.Bastion:
                    return NavalTerrain(dx, dz, n, rough, plain, relief);
                case MapKind.Ares:
                {
                    // The isthmus is the only dry route between two long, deep bays.
                    float channel = u - .135f + .025f * Mathf.Cos(17 * v + phase) + .07f * n;
                    float bend = dx * (.25f * Mathf.Cos(phase)) + .014f * Mathf.Sin(17 * dx);
                    float bridge = Mathf.Max(.032f, 10 / Size) - Mathf.Abs(dz - bend) + .009f * rough;
                    float bank = Mathf.Max(channel, bridge);
                    float mesa = Smooth(.38f, .486f, v + .066f * n) * Smooth(.12f, .25f, u);
                    float steps = 8 * Smooth(.05f, .34f, mesa) + 13 * Smooth(.55f, .78f, mesa);
                    return Shore(bank, -20, plain + relief * steps);
                }
                case MapKind.Nix:
                {
                    // Leave a continuous low shelf around the crater lake, with ice peaks beyond it.
                    float radius = new Vector2(dx * 1.10f, dz * .88f).magnitude;
                    float rim = radius - .26f + .04f * n + .009f * rough + .008f * Mathf.Cos(v * 40 + phase);
                    float ice = Smooth(.51f, .64f, radius + .045f * n) * (27 + 44 * n);
                    return Shore(rim, -26 + n * 8, plain + relief * ice);
                }
                case MapKind.Pelagos:
                {
                    // Four large home islands and a staggered chain of smaller reef outposts.
                    float island = .144f - new Vector2(u - .315f, (v - .225f) * .76f).magnitude;
                    float reef = .056f - new Vector2(dx + .087f * Mathf.Sin(11 * dz), dz).magnitude;
                    float offset = .048f + .034f * Mathf.Sin(phase);
                    float cay = .062f - new Vector2(dx - Mathf.Sign(dz) * offset, (v - .292f) * .78f).magnitude;
                    float bank = Mathf.Max(island, Mathf.Max(cay, reef)) + .042f * n + .013f * rough;
                    return Shore(bank, -24 + 6 * n, plain + relief * 6 * Smooth(.065f, .145f, bank));
                }
                case MapKind.Umbra:
                {
                    // Impact rims break along a fault, allowing a push through the main bowl.
                    float fault = Mathf.Abs(dz + dx * Mathf.Sin(phase) * .54f);
                    float main = Crater(new Vector2(dx, dz).magnitude + .027f * n, .178f);
                    float p = Mathf.Sign(dz) * dx;
                    float satellite = Crater(new Vector2(p - .135f, v - .32f).magnitude + .024f * n, .106f);
                    float pit = Crater(new Vector2(p + .099f, v - .362f).magnitude + .015f * n, .065f);
                    return plain + relief * (main * Smooth(.035f, .085f, fault) + satellite + pit);
                }
                default: // Viridia
                {
                    // Twin folded ranges with three broad valleys and a long central ravine.
                    float fold = u - .105f + .021f * Mathf.Sin(22 * v + phase) + .042f * n;
                    float ridge = 1 - Smooth(.009f, .079f, Mathf.Abs(fold));
                    float pass = Mathf.Min(v, Mathf.Abs(v - .29f));
                    float spine = ridge * Smooth(.035f, .113f, pass + .028f * n);
                    return plain + relief * spine * (56 + 30 * n + 7 * rough);
                }
            }
        }

        static float Crater(float distance, float radius)
        {
            float r = distance / radius;
            float rim = 1 - Smooth(.04f, .36f, Mathf.Abs(r - 1));
            return radius * (108 * rim - 7 * (1 - Smooth(.46f, .90f, r)));
        }

        // The two banks each contain two groups of four build sites. Opposite
        // slots always share a pair index so their local deposits mirror too.
        static readonly int[] SpreadSlots = { 0, 4, 3, 7, 1, 5, 2, 6 };

        Vector2[] PlanetStarts(int[] spawnOrder)
        {
            var starts = new Vector2[spawnOrder.Length];
            for (int i = 0; i < starts.Length; i += 2)
            {
                int slot = Clustered ? i / 2 : SpreadSlots[i / 2];
                Vector2 point = PlanetPoint(PlanetSite(slot));
                starts[spawnOrder[i]] = point;
                starts[spawnOrder[i + 1]] = Vector2.one * Size - point;
            }
            return starts;
        }

        Vector2 PlanetSite(int slot)
        {
            if (NavalChart) return NavalStarts[slot];
            float x = (slot & 1) == 0 ? .115f : .255f;
            float z = (slot & 2) == 0 ? .20f : .35f;
            if (kind is not (MapKind.Nix or MapKind.Pelagos))
            {
                z = Clustered ? z + .07f : z - .065f;
                if (kind == MapKind.Umbra) x += .025f;
            }
            if (slot >= 4) z = 1 - z;
            return new Vector2(x, z);
        }

        Vector2 PlanetPoint(Vector2 site) =>
            (rotatePlanet ? new Vector2(1 - site.y, site.x) : site) * Size;

        static int[] ClusterSpawns(SortedDictionary<int, List<int>> teams, bool[] assigned)
        {
            var order = new int[assigned.Length];
            var used = new int[4];
            var groups = new List<int>(teams.Keys);
            groups.Sort((a, b) => teams[a].Count != teams[b].Count
                ? teams[b].Count.CompareTo(teams[a].Count) : a.CompareTo(b));

            // Give the largest teams first choice of opposite sectors. A fifth
            // ally takes the adjacent sector on the same side before crossing.
            foreach (int team in groups)
            {
                int sector = 0;
                for (int s = 1; s < 4; s++)
                    if (used[s] < used[sector]) sector = s;
                teams[team].Sort();
                foreach (int spawn in teams[team])
                {
                    if (used[sector] == 4) sector ^= 2;
                    if (used[sector] == 4) sector ^= 1;
                    if (used[sector] == 4) sector ^= 2;
                    order[SectorSlot(sector, used[sector]++)] = spawn;
                }
            }
            int unused = 0;
            for (int sector = 0; sector < 4; sector++)
            for (int i = used[sector]; i < 4; i++)
            {
                while (assigned[unused]) unused++;
                order[SectorSlot(sector, i)] = unused++;
            }
            return order;
        }

        static int SectorSlot(int sector, int index) => (sector / 2) * 8 + (sector & 1) + index * 2;
    }
}
