using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Tide
{
    internal sealed class LobbyChart : IDisposable
    {
        const int Pixels = 512;
        static readonly Color[] Heraldry =
        {
            new Color32(98, 246, 239, 255), new Color32(255, 124, 118, 255),
            new Color32(255, 211, 110, 255), new Color32(182, 161, 255, 255),
            new Color32(147, 236, 149, 255), new Color32(249, 168, 219, 255),
            new Color32(156, 196, 255, 255), new Color32(227, 171, 124, 255)
        };

        Texture2D relief;
        MapKind kind;
        StartFormation formation;
        int seed, km, occupiedSpawns;
        ulong spawnTeams;
        bool ranked;
        GenerationSettings generation;
        Rule mode;
        bool guided;
        Task<(Field, Color32[], int)> pending;
        public string Error { get; private set; }
        string custom;
        public Field Field { get; private set; }
        public int WaterPercent { get; private set; }

        public void Refresh(Setup setup)
        {
            int newSpawns = 0;
            ulong newTeams = 0;
            foreach (Seat seat in setup.Seats)
            {
                int spawn = Mathf.Clamp(seat.Spawn, 0, 15);
                newSpawns |= 1 << spawn;
                newTeams |= (ulong)(seat.Team & 15) << (spawn * 4);
            }

            string newCustom = setup.Map == MapKind.Custom ? setup.Custom : "";
            if (Event.current.type != EventType.Repaint) return;
            bool changed = (Field == null && pending == null && Error == null) || kind != setup.Map || formation != setup.Formation || seed != setup.Seed || km != setup.Km
                || ranked != setup.Ranked || custom != newCustom || occupiedSpawns != newSpawns || spawnTeams != newTeams;
            changed |= mode != setup.Mode || guided != setup.Guided ||
                setup.Map == MapKind.Procedural && !generation.Equals(setup.Generation);
            if (!changed && pending == null) return;

            Color32[] pixels = null;
            int water = 0;
            if (pending != null)
            {
                if (!pending.IsCompleted && setup.Map != MapKind.Custom) return;
                if (pending.IsCompleted && !changed)
                {
                    if (pending.IsFaulted) Error = pending.Exception.GetBaseException().Message;
                    else (Field, pixels, water) = pending.Result;
                }
                pending = null;
                if (!changed && Field == null) return;
            }
            if (changed)
            {
                Error = null;
                if (setup.Map != MapKind.Custom)
                {
                    Field = null;
                    var snapshot = JsonUtility.FromJson<Setup>(JsonUtility.ToJson(setup));
                    pending = Task.Run(() => Preview(snapshot));
                }
                else (Field, pixels, water) = Preview(setup);
            }
            generation = setup.Generation;
            mode = setup.Mode;
            guided = setup.Guided;
            kind = setup.Map;
            formation = setup.Formation;
            seed = setup.Seed;
            km = setup.Km;
            ranked = setup.Ranked;
            custom = newCustom;
            occupiedSpawns = newSpawns;
            spawnTeams = newTeams;
            if (Field == null) return;

            if (relief == null)
            {
                relief = new Texture2D(Pixels, Pixels, TextureFormat.RGB24, false)
                {
                    name = "Lobby chart relief",
                    hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
            }

            WaterPercent = Mathf.RoundToInt(100f * water / pixels.Length);
            relief.SetPixels32(pixels);
            relief.Apply(false);
        }

        static (Field, Color32[], int) Preview(Setup setup)
        {
            var field = new Field(setup);
            var pixels = SampleRelief(field, Pixels, out int water);
            return (field, pixels, water);
        }

        internal static Color32[] SampleRelief(Field field, int resolution, out int water)
        {
            float spacing = field.Size / (resolution - 1);
            var palette = TerrainPalette.For(field.PaletteKind);
            water = 0;
            var heights = new float[resolution, resolution];
            var pixels = new Color32[heights.Length];
            for (int y = 0; y < resolution; y++)
            for (int x = 0; x < resolution; x++)
                heights[x, y] = field.Height(new Vector2(x * spacing, y * spacing));

            bool generated = field.Kind == MapKind.Procedural;
            var light = generated ? TerrainRelief.Bake(heights, 0, spacing, field.Seed) : null;
            float shift = (field.Seed & 4095) * .37f;
            bool polar = field.Climate == Biome.Frozen;
            bool green = field.Climate is Biome.Temperate or Biome.Tropical;
            for (int y = 0; y < resolution; y++)
            for (int x = 0; x < resolution; x++)
            {
                float h = heights[x, y];
                float dx = heights[Mathf.Max(0, x - 1), y] - heights[Mathf.Min(resolution - 1, x + 1), y];
                float dz = heights[x, Mathf.Max(0, y - 1)] - heights[x, Mathf.Min(resolution - 1, y + 1)];
                Vector3 normal = new Vector3(dx, 2 * spacing, dz).normalized;
                Vector2 exposure = light == null ? Vector2.one : light[x, y];
                float u = x * spacing + shift, v = y * spacing + shift;
                float basin = Mathf.PerlinNoise(u * .022f, v * .022f);
                float patch = Mathf.PerlinNoise(u * .097f + basin, v * .097f);
                float grain = Mathf.PerlinNoise(x * .634f + shift, y * .634f) - .5f;
                float cover = (basin - .5f) * .63f + (patch - .5f) * .37f + grain * .24f;
                Color c;
                if (h < 0)
                {
                    water++;
                    float gradient = Mathf.Sqrt(dx * dx + dz * dz) / (2 * spacing);
                    float depth = -h / Mathf.Max(1, gradient * 1.6f);
                    c = Color.Lerp(palette.Deep, palette.Shelf, Mathf.Exp(-depth * (.21f + cover * .15f)));
                    float edge = 1 - Mathf.Clamp01(depth / Mathf.Max(.68f, spacing * .46f));
                    c = Color.Lerp(c, new Color(.77f,.88f,.85f), edge * (.61f + grain * .5f));
                    c *= (.69f + .31f * exposure.x) * (1 + .28f * cover);
                }
                else
                {
                    float rock = Mathf.Clamp01((1 - normal.y) * 4 + Mathf.Clamp01((h - 10) / 18));
                    float sand = Mathf.Clamp01((1.74f - h) * .93f + cover * 1.5f);
                    c = palette.Lowland;
                    if (green) c = Color.Lerp(c, palette.Beach, Mathf.Clamp01(.15f + cover * 1.17f));
                    c = Color.Lerp(c, palette.Beach, sand);
                    c = Color.Lerp(c, palette.Highland, rock);
                    float frost = polar ? Mathf.Clamp01(.86f + cover * 1.6f) * normal.y :
                        Mathf.Clamp01((h - 23 + cover * 17) / 32) * normal.y;
                    c = Color.Lerp(c, palette.Summit, frost);
                    float sun = Mathf.Max(0, Vector3.Dot(normal, TerrainRelief.Sun)) * exposure.x;
                    Color direct = new Color(1.09f, 1, .84f) * sun;
                    Color sky = new Color(.435f, .51f, .623f) * exposure.y;
                    c *= (direct + sky) * (1 + cover * .54f + grain * .28f);
                }
                c.a = 1;
                pixels[y * resolution + x] = c;
            }

            // Mark actual groves on the large chart, leaving the tactical overlay uncluttered.
            if (resolution >= Pixels && generated)
            {
                foreach (Vector2 tree in field.Trees)
                {
                    int x = Mathf.RoundToInt(tree.x / spacing), y = Mathf.RoundToInt(tree.y / spacing);
                    if (x < 1 || x >= resolution - 1 || y < 1 || y >= resolution - 1) continue;
                    int i = y * resolution + x;
                    pixels[i + resolution - 1] = Color.Lerp(pixels[i + resolution - 1], palette.Deep, .52f);
                    pixels[i] = Color.Lerp(pixels[i], palette.Deep, .41f);
                    pixels[i - resolution] = Color.Lerp(pixels[i - resolution], palette.Summit, .24f);
                }
            }

            return pixels;
        }

        public int Draw(Rect chartArea, Setup setup, bool assignSpawn, int selectedSeat)
        {
            if (Field == null || relief == null) return -1;
            Ink.Box(new Rect(chartArea.x - 8, chartArea.y - 8, chartArea.width + 16, chartArea.height + 16),
                new Color32(8, 18, 28, 255));
            GUI.DrawTexture(chartArea, relief, ScaleMode.StretchToFill, false);
            Color mesh = new Color(0.62f, 0.85f, 0.85f, 0.16f);
            const int Grid = 8;
            for (int i = 1; i < Grid; i++)
            {
                float px = chartArea.x + chartArea.width * i / Grid;
                float py = chartArea.y + chartArea.height * i / Grid;
                Ink.Box(new Rect(px, chartArea.y, 1, chartArea.height), mesh);
                Ink.Box(new Rect(chartArea.x, py, chartArea.width, 1), mesh);
            }

            for (int i = 0; i < Grid; i++)
            {
                float px = chartArea.x + chartArea.width * (i + .5f) / Grid;
                float py = chartArea.y + chartArea.height * (i + .5f) / Grid;
                Ink.Label(new Rect(px - 9, chartArea.y - 17, 18, 14), ((char)('A' + i)).ToString(),
                    10, Ink.Muted, TextAnchor.MiddleCenter, true);
                Ink.Label(new Rect(chartArea.x - 22, py - 7, 17, 14), (i + 1).ToString(),
                    10, Ink.Muted, TextAnchor.MiddleCenter, true);
            }

            foreach (Deposit deposit in Field.Deposits)
            {
                if (deposit == null) continue;
                Vector2 p = Project(chartArea, deposit.Pos);
                bool hydro = deposit.Kind == DepositKind.Hydro;
                float r = hydro ? 2.1f : 1.35f;
                Ink.Box(new Rect(p.x - r - 1, p.y - r - 1, r * 2 + 2, r * 2 + 2), new Color(0, 0, 0, .45f));
                Ink.Box(new Rect(p.x - r, p.y - r, r * 2, r * 2), hydro ? Ink.HydroDeposit : Ink.MassDeposit);
            }

            foreach (var dock in Field.Harbors)
            {
                Vector2 p = Project(chartArea, dock);
                Ink.Ring(p, 4, Ink.Cyan, 1.5f, 10);
                Ink.Tip(new Rect(p.x - 5, p.y - 5, 10, 10), "Naval factory site with a route to open water");
            }

            Color frame = new Color32(80, 146, 151, 255);
            Ink.Border(chartArea, frame);
            DrawCompass(new Vector2(chartArea.xMax - 23, chartArea.y + 29));
            int clicked = -1;
            int count = Mathf.Min(Field.Starts.Length, 16);
            for (int i = 0; i < count; i++)
            {
                int occupant = -1;
                for (int j = 0; j < setup.Seats.Length; j++)
                {
                    if (setup.Seats[j].Spawn != i) continue;
                    occupant = j;
                    break;
                }
                if (occupant < 0 && !assignSpawn) continue;
                Vector2 p = Project(chartArea, Field.Starts[i]);
                var hit = new Rect(p.x - 11, p.y - 11, 22, 22);
                bool selected = assignSpawn && occupant >= 0 && occupant == selectedSeat;
                bool hot = assignSpawn && hit.Contains(Event.current.mousePosition);
                Color c = occupant >= 0 ? TeamColor(setup.Seats[occupant].Team) : Ink.Muted;
                Color bg = occupant >= 0 ? new Color32(9, 28, 38, 255) : new Color32(11, 32, 43, 187);
                Ink.Box(hit, hot ? Ink.White : bg);
                Ink.Border(hit, c, selected ? 2 : 1);
                Ink.Label(hit, (i + 1).ToString("00"), 13, hot ? Ink.Navy : c, TextAnchor.MiddleCenter, true);
                if (occupant >= 0)
                    Ink.Tip(hit, setup.Seats[occupant].Name + "  •  Team " + (setup.Seats[occupant].Team + 1));
                if (assignSpawn && GUI.Button(hit, GUIContent.none, GUIStyle.none)) clicked = i;
            }

            return clicked;
        }

        Vector2 Project(Rect area, Vector2 p) =>
            new Vector2(area.x + area.width * p.x / Field.Size, area.yMax - area.height * p.y / Field.Size);

        static void DrawCompass(Vector2 p)
        {
            Ink.Ring(p, 14, new Color(0, .05f, .08f, .62f), 2, 20);
            Ink.Label(new Rect(p.x - 11, p.y - 21, 22, 11), "N", 11, Ink.White, TextAnchor.MiddleCenter, true);
            Ink.LineTo(p + new Vector2(0, -8), p + new Vector2(-5, 4), Ink.White);
            Ink.LineTo(p + new Vector2(0, -8), p + new Vector2(5, 4), Ink.White);
            Ink.LineTo(p + new Vector2(-5, 4), p + new Vector2(0, 1), Ink.White);
            Ink.LineTo(p + new Vector2(5, 4), p + new Vector2(0, 1), Ink.White);
        }

        public static Color TeamColor(int team) => Heraldry[Mathf.Abs(team % Heraldry.Length)];

        public void Dispose()
        {
            if (relief != null) UnityEngine.Object.Destroy(relief);
            relief = null;
            pending = null;
            Error = null;
            Field = null;
        }
    }
}
