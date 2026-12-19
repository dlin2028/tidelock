using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Tide
{
    internal sealed class LobbyChart : IDisposable
    {
        const int Pixels = 360;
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
        Task<Field> pending;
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
                if (setup.Map is MapKind.Team or MapKind.Procedural || setup.Map >= MapKind.Ares)
                    newTeams |= (ulong)(seat.Team & 15) << (spawn * 4);
            }

            string newCustom = setup.Map == MapKind.Custom ? setup.Custom : "";
            if (Event.current.type != EventType.Repaint) return;
            bool changed = (Field == null && pending == null && Error == null) || kind != setup.Map || formation != setup.Formation || seed != setup.Seed || km != setup.Km
                || ranked != setup.Ranked || custom != newCustom || occupiedSpawns != newSpawns || spawnTeams != newTeams;
            changed |= mode != setup.Mode || guided != setup.Guided ||
                setup.Map == MapKind.Procedural && !generation.Equals(setup.Generation);
            if (!changed && pending == null) return;

            if (pending != null)
            {
                if (!pending.IsCompleted && setup.Map == MapKind.Procedural) return;
                if (pending.IsCompleted && !changed)
                {
                    if (pending.IsFaulted) Error = pending.Exception.GetBaseException().Message;
                    else Field = pending.Result;
                }
                pending = null;
                if (!changed && Field == null) return;
            }
            if (changed)
            {
                Error = null;
                if (setup.Map == MapKind.Procedural)
                {
                    Field = null;
                    var snapshot = JsonUtility.FromJson<Setup>(JsonUtility.ToJson(setup));
                    pending = Task.Run(() => new Field(snapshot));
                }
                else Field = new Field(setup);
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

            var pixels = SampleRelief(Field, Pixels, out int water);
            WaterPercent = Mathf.RoundToInt(100f * water / pixels.Length);
            relief.SetPixels32(pixels);
            relief.Apply(false);
        }

        internal static Color32[] SampleRelief(Field field, int resolution, out int water)
        {
            float spacing = field.Size / (resolution - 1);
            var palette = TerrainPalette.For(field.PaletteKind);
            water = 0;
            var heights = new float[resolution * resolution];
            var pixels = new Color32[heights.Length];
            for (int y = 0; y < resolution; y++)
            for (int x = 0; x < resolution; x++)
                heights[y * resolution + x] = field.Height(new Vector2(x * spacing, y * spacing));

            for (int y = 0; y < resolution; y++)
            for (int x = 0; x < resolution; x++)
            {
                int i = y * resolution + x;
                float h = heights[i];
                float west = heights[y * resolution + Mathf.Max(0, x - 1)];
                float east = heights[y * resolution + Mathf.Min(resolution - 1, x + 1)];
                float south = heights[Mathf.Max(0, y - 1) * resolution + x];
                float north = heights[Mathf.Min(resolution - 1, y + 1) * resolution + x];
                float shade = (west - east + south - north) / Mathf.Max(1, spacing * 1.3f);
                float grain = (((x * 39147 ^ y * 56957 ^ (x * y * 67)) & 63) / 63f - .5f) * .035f;

                Color c;
                if (h < 0)
                {
                    water++;
                    c = Color.Lerp(palette.Deep, palette.Shelf, Mathf.Exp(h * .19f));
                    float gradient = Mathf.Max(Mathf.Abs(west - east), Mathf.Abs(south - north));
                    float band = 1 - Mathf.Clamp01(Mathf.Abs(h / 5f - Mathf.Round(h / 5f)) * 12);
                    c *= 1 + band * .14f + Mathf.Clamp(shade * .10f, -.16f, .18f) + grain;
                    if (h + gradient * .54f > 0) c = Color.Lerp(c, palette.Beach, .45f);
                }
                else
                {
                    c = h < 2f ? Color.Lerp(palette.Beach, palette.Lowland, Mathf.Clamp01(h * .5f))
                        : Color.Lerp(palette.Lowland, palette.Highland, Mathf.Clamp01((h - 2f) / 19f));
                    c = Color.Lerp(c, palette.Summit, Mathf.Clamp01((h - 23) / 39f));
                    float line = 1 - Mathf.Clamp01(Mathf.Abs(h / 4f - Mathf.Round(h / 4f)) * 16);
                    c *= 1 - line * .12f + Mathf.Clamp(shade * .22f, -.34f, .37f) + grain;
                }
                pixels[i] = new Color(c.r, c.g, c.b, 1);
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
