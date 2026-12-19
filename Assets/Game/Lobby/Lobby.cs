using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public partial class Game
    {
        enum LobbyTab { Chart, Generate, Seats, Rules }
        enum LobbyEditor { None, Terrain, Scenario, Restrictions, Factions }
        static readonly Color LobbySurface = new Color32(11, 26, 39, 241);
        static readonly Color LobbyWell = new Color32(7, 18, 28, 207);
        static readonly Color LobbyEdge = new Color32(42, 71, 87, 255);
        static readonly Color LobbyCopper = new Color32(220, 177, 114, 255);
        static readonly string[] LobbyMapNames =
        {
            "Siltreach Estuary", "Glasswake Islands", "Bracken Strait", "Sundered Highlands",
            "Cinder Desert", "The Empty March", "Nacre Frontier", "Copper Bounty",
            "Stormmouth Delta", "Kite Archipelago", "Twin Harbors", "Last Anchorage",
            "Orison Cut", "Procedural Field", "Custom Chart",
            "Ares Causeway", "Nix Caldera", "Pelagos Reefs", "Umbra Craters", "Viridia Ranges", "Random planet",
            "Neris Shoals", "Vela Atolls", "Kestrel Narrows", "Bastion Gates"
        };
        static readonly string[] LobbyMapNotes =
        {
            "A winding tidal channel divides green highlands, with fords linking the banks.",
            "Detached islands favor ferry routes, staging bases, and control of the water.",
            "Two opposing coasts face a deep, navigable channel.",
            "Terraced slopes and a narrow valley funnel heavy armor toward the passes.",
            "Dry canyons separate exposed plateaus and sparse stands of cover.",
            "Scattered deposits make control of the supply lines decisive.",
            "Room to spread out and build forward bases along the edge of the frontier.",
            "Rich central deposits reward an early push for the middle.",
            "Multiple bends, channels, and flats force a choice between the inland and coastal routes.",
            "A loose chain of small landmasses leaves long approaches for surface fleets.",
            "Opposing sides share a mirrored coastal layout.",
            "An exposed position must hold against repeated attacks.",
            "One force holds the heights above a winding approach from the coast.",
            "Choose Generate for terrain, biome, resources and route settings.",
            "Paste or load a heightfield and its deployment positions.",
            "One narrow land bridge crosses the brine between two red mesa plateaus.",
            "A deep glacial lake fills the center. Flank around the rim or launch a fleet.",
            "Open ocean separates four home islands. Use the small reefs as stepping stones.",
            "Dry lunar craters shield advances. A fault cuts through the largest rim.",
            "Three jungle valleys cut across twin ridges. Hold the passes to control the ravine.",
            "The seed chooses from Ares, Nix, Pelagos, Umbra and Viridia.",
            "Small islands dot the open sea. Ferry builders to the rich central shoals.",
            "Two broken atolls shelter shipyards. Guard the lagoon entrances and take the outer cays.",
            "A single neck of land divides two seas. Hold the crossing and contest both naval flanks.",
            "Twin mountain passes guard each home coast. Sail through the harbor mouths to flank the gates."
        };
        static readonly string[] LobbyFormationNames = { "Map default", "Clustered", "Spread" };
        static readonly (Rule Mode, string Name, string Note)[] LobbyRules =
        {
            (Rule.Assassination, "Assassination", "Eliminate enemy commanders."),
            (Rule.Supremacy, "Supremacy", "Destroy enemy builders and factories."),
            (Rule.Annihilation, "Annihilation", "Destroy every hostile unit."),
            (Rule.Sandbox, "Sandbox", "Experiment without a win condition."),
            (Rule.Survival, "Survival", "Hold against escalating waves."),
            (Rule.Scenario, "Custom mission", "Play a mission authored in JSON.")
        };
        static readonly int[] LobbyCaps = { 25, 50, 100, 200, 250, 500, 750, 1000, 1500, 2500, 5000 };
        static readonly float[] LobbyIncome = { .25f, .5f, .75f, 1, 1.25f, 1.5f, 2, 3, 5, 10 };
        static readonly string[] LobbyInherit = { "Full share", "Until death", "Destroy" };
        static readonly string[] LobbyArmy = { "Commander only", "Forward base", "Expedition", "200-unit deployment" };
        static readonly string[] LobbyDifficulties = { "Recruit", "Standard", "Veteran", "Elite" };

        readonly LobbyChart lobbyChart = new LobbyChart();
        LobbyTab lobbyTab;
        LobbyEditor lobbyEditor;
        int lobbySeat, lobbyLocal, lobbyFirstSeat;
        List<string> lobbyFactions;
        int lobbyModRevision = -1;
        string lobbyJsonText = "", lobbyJsonPath = "", lobbyMessage = "", lobbyRestrictionFilter = "";
        string lobbySeedDraft = "";
        int lobbyPreviousSeed = int.MinValue;
        int lobbyRestrictionStart;
        List<Spec> lobbyRestrictionSpecs;
        HashSet<string> lobbyBans;
        GUIStyle lobbyParagraph, lobbyJsonStyle;
        string lobbyCachedScenario;
        ScenarioDefinition lobbyScenario;
        Vector2 lobbyJsonScroll;

        public void CloseLobby() => lobbyChart.Dispose();

        public void DrawLobby()
        {
            LobbyEnsureSetup();
            LobbyRefreshFactions();
            bool overlay = lobbyEditor != LobbyEditor.None;
            bool enabled = GUI.enabled;
            if (overlay) GUI.enabled = false;

            Ink.Box(new Rect(0, 0, Width, Height), new Color32(6, 16, 26, 226));
            Ink.Box(new Rect(0, 0, Width, 139), new Color32(8, 19, 31, 235));
            for (float x = 0; x < Width; x += 72)
                Ink.Box(new Rect(x, 140, 1, Height - 140), new Color(0.35f, 0.65f, 0.74f, .045f));
            for (float y = 140; y < Height; y += 72)
                Ink.Box(new Rect(0, y, Width, 1), new Color(0.35f, 0.65f, 0.74f, .045f));

            float margin = Mathf.Max(30, (Width - 1450) * .5f);
            float contentWidth = Width - margin * 2;
            float leftWidth = Mathf.Clamp(contentWidth * .196f, 228, 274);
            float rightWidth = Mathf.Clamp(contentWidth * .295f, 342, 404);
            float top = 163, bottom = Height - 94;
            float h = bottom - top;
            float rightX = Width - margin - rightWidth;
            var modes = new Rect(margin, top, leftWidth, h);
            var atlas = new Rect(modes.xMax + 16, top, rightX - modes.xMax - 32, h);
            var ops = new Rect(rightX, top, rightWidth, h);

            LobbyDrawHeader(margin);
            LobbyDrawModes(modes);
            LobbyDrawAtlas(atlas);
            LobbyDrawOrders(ops);
            LobbyDrawFooter(margin, bottom + 15);
            GUI.enabled = enabled;
            if (overlay) LobbyDrawEditor();
        }

        void LobbyEnsureSetup()
        {
            if (Options == null) Options = new Setup();
            if (Options.Seats == null || Options.Seats.Length == 0) Options.Seats = new Setup().Seats;
            lobbySeat = Mathf.Clamp(lobbySeat, 0, Options.Seats.Length - 1);
            lobbyLocal = Mathf.Clamp(lobbyLocal, 0, Options.Seats.Length - 1);
            if (Options.Seats[lobbyLocal].AI)
            {
                int firstHuman = Array.FindIndex(Options.Seats, seat => !seat.AI);
                if (firstHuman >= 0) lobbyLocal = firstHuman;
            }
        }

        void LobbyDrawHeader(float margin)
        {
            Vector2 mark = new Vector2(margin + 26, 71);
            Ink.Ring(mark, 22, Ink.Cyan, 1.4f, 6);
            Ink.LineTo(mark + new Vector2(-18, 3), mark + new Vector2(18, -4), Ink.Cyan, 2);
            Ink.LineTo(mark + new Vector2(-13, 12), mark + new Vector2(15, 6), Ink.Cyan, 2);
            Ink.LineTo(mark + new Vector2(-14, -7), mark + new Vector2(12, -13), Ink.Cyan, 2);
            Ink.Label(new Rect(margin + 62, 32, 440, 65), "TIDELOCK", 58, Ink.White, TextAnchor.MiddleLeft, true);
            Ink.Label(new Rect(margin + 66, 98, 440, 23), "MATCH SETUP", 15, Ink.Cyan, TextAnchor.MiddleLeft, true);

            float end = Width - margin;
            if (W != null && LobbyPress(new Rect(end - 172, 49, 172, 44), "Resume match", false, true, true))
                ResumeMatch();
            float x = end - (W != null ? 368 : 184);
            if (LobbyPress(new Rect(x, 49, 180, 44), "Multiplayer", false, false, true))
                ServicePanel(0);

            Ink.Box(new Rect(margin, 137, Width - 2 * margin, 1), LobbyEdge);
            Ink.Box(new Rect(margin, 136, 112, 2), Ink.Cyan);
        }

        void LobbyDrawModes(Rect panel)
        {
            LobbyPanel(panel);
            Ink.Label(new Rect(panel.x + 16, panel.y + 10, panel.width - 32, 32), "OPERATION", 13, Ink.Cyan,
                TextAnchor.MiddleLeft, true);

            float itemH = 52;
            for (int i = 0; i < LobbyRules.Length; i++)
            {
                var (mode, name, note) = LobbyRules[i];
                bool active = Options.Mode == mode;
                var row = new Rect(panel.x + 10, panel.y + 50 + i * itemH, panel.width - 20, itemH - 4);
                bool hot = GUI.enabled && row.Contains(Event.current.mousePosition);
                Ink.Box(row, active ? (Color)new Color32(20, 56, 67, 255) : (hot ? Ink.Panel : LobbyWell));
                Ink.Box(new Rect(row.x, row.y, 2, row.height), active ? Ink.Cyan : LobbyEdge);
                var icon = new Rect(row.x + 9, row.y + 13, 20, 20);
                Ink.Glyph(icon, LobbyModeGlyph(mode), active ? Ink.Cyan : Ink.Muted);
                Ink.Label(new Rect(row.x + 36, row.y + 3, row.width - 41, 22), name,
                    16, active ? Ink.Cyan : Ink.White, TextAnchor.MiddleLeft, true);
                Ink.Label(new Rect(row.x + 36, row.y + 25, row.width - 37, 17), note,
                    11, Ink.Muted);
                if (GUI.Button(row, GUIContent.none, GUIStyle.none))
                {
                    Click();
                    LobbyChooseMode(mode);
                }
            }

            float y = panel.yMax - 58;
            Ink.Box(new Rect(panel.x + 16, y - 7, panel.width - 32, 1), LobbyEdge);
            if (LobbyPress(new Rect(panel.x + 16, y + 4, panel.width - 32, 32), "Reset match settings"))
            {
                Options = new Setup();
                lobbySeat = lobbyFirstSeat = lobbyLocal = 0;
                lobbyTab = LobbyTab.Chart;
            }
        }

        static Role LobbyModeGlyph(Rule mode)
        {
            switch (mode)
            {
                case Rule.Assassination: return Role.Commander;
                case Rule.Supremacy: return Role.Factory;
                case Rule.Annihilation: return Role.Heavy;
                case Rule.Sandbox: return Role.Engineer;
                case Rule.Survival: return Role.Shield;
                default: return Role.Walker;
            }
        }

        void LobbyChooseMode(Rule mode)
        {
            if (Options.Mode == mode)
            {
                if (mode == Rule.Scenario) LobbyOpenJson(LobbyEditor.Scenario);
                return;
            }
            Options.Mode = mode;
            if (mode == Rule.Survival)
            {
                Options.Map = MapKind.Survival;
                lobbyTab = LobbyTab.Chart;
            }
            else if (mode == Rule.Scenario)
                lobbyTab = LobbyTab.Chart;
        }

        void LobbyDrawAtlas(Rect panel)
        {
            LobbyPanel(panel);
            lobbyChart.Refresh(Options);
            var field = lobbyChart.Field;
            int chartIndex = LobbyChartIndex();
            bool generated = Options.Map == MapKind.Procedural;
            bool clustered = field != null && field.Clustered;
            bool autoStarts = generated && Options.Formation != StartFormation.Custom;
            bool editSpawns = lobbyTab == LobbyTab.Seats;
            string header = Options.Map == MapKind.RandomPlanet ? "RANDOM PLANET" : "FIELD CHART";
            if (field != null)
            {
                header += "    /    " + lobbyChart.WaterPercent + "% WATER";
                if (generated) header += "    /    " + field.Symmetry.ToString().ToUpperInvariant();
                else if (field.Planet) header += clustered ? "    /    TEAM CLUSTERS" : "    /    SPREAD STARTS";
            }
            Ink.Label(new Rect(panel.x + 17, panel.y + 8, panel.width - 34, 17), header,
                11, Ink.Cyan, TextAnchor.MiddleLeft, true);
            string title = generated && field != null ? $"{field.Climate} {field.TerrainType}" : LobbyMapNames[chartIndex];
            Ink.Label(new Rect(panel.x + 17, panel.y + 25, panel.width - 34, 36), title,
                panel.width > 510 ? 33 : 27, Ink.White, TextAnchor.MiddleLeft, true);

            float size = Mathf.Min(panel.width - 58, panel.height - 143);
            var chart = new Rect(panel.center.x - size * .5f, panel.y + 76, size, size);
            if (generated && field == null)
                Ink.Label(chart, lobbyChart.Error ?? "Generating terrain…", 14, Ink.Cyan, TextAnchor.MiddleCenter);
            int spawn = lobbyChart.Draw(chart, Options, editSpawns && !clustered && !autoStarts, lobbySeat);
            if (spawn >= 0) LobbyAssignSpawn(spawn);

            float legendY = chart.yMax + 10;
            LobbyLegend(new Rect(chart.x, legendY, 80, 20), Ink.MassDeposit, "Mass");
            LobbyLegend(new Rect(chart.x + 65, legendY, 92, 20), Ink.HydroDeposit, "Hydro");
            LobbyLegend(new Rect(chart.x + 139, legendY, 107, 20), Ink.White, "Deployment");
            var metrics = new Rect(chart.x + 235, legendY, chart.width - 235, 20);
            float width = lobbyChart.Field == null ? Options.Km : lobbyChart.Field.Size / 100;
            Ink.Label(metrics, width.ToString("0.#") + " km × " + width.ToString("0.#") + " km", 12, Ink.White,
                TextAnchor.MiddleRight, true);
            Ink.Box(new Rect(panel.x + 16, legendY + 24, panel.width - 32, 1), LobbyEdge);
            Ink.Label(new Rect(panel.x + 17, legendY + 27, panel.width - 34, 22),
                editSpawns
                    ? autoStarts ? "Choose Custom starts under Generate to assign markers."
                    : clustered ? "Starts follow teams. Choose Spread under Chart to move markers."
                        : "Select a deployment marker to move the highlighted seat."
                    : "Seed " + Options.Seed + "  /  " + Options.Seats.Length + " combatants" +
                        (field?.OceanMap == true ? "  /  Cyan rings mark shipyard sites" : ""),
                12, Ink.Muted);
        }

        int LobbyChartIndex()
        {
            MapKind map = Options.Map;
            if (map == MapKind.RandomPlanet && lobbyChart.Field != null)
                map = lobbyChart.Field.Kind;
            return Mathf.Clamp((int)map, 0, LobbyMapNames.Length - 1);
        }

        static void LobbyLegend(Rect r, Color color, string text)
        {
            Ink.Box(new Rect(r.x, r.center.y - 2.5f, 5, 5), color);
            Ink.Label(new Rect(r.x + 10, r.y, r.width - 10, r.height), text, 12, Ink.Muted);
        }

        void LobbyDrawOrders(Rect panel)
        {
            LobbyPanel(panel);
            float tabWidth = (panel.width - 24) / 4;
            for (int i = 0; i < 4; i++)
            {
                LobbyTab tab = (LobbyTab)i;
                if (LobbyPress(new Rect(panel.x + 10 + i * tabWidth, panel.y + 10, tabWidth - 3, 33),
                    tab.ToString(), lobbyTab == tab, font: 13))
                {
                    lobbyTab = tab;
                    if (tab == LobbyTab.Generate) Options.Map = MapKind.Procedural;
                }
            }

            Ink.Box(new Rect(panel.x + 10, panel.y + 49, panel.width - 20, 1), LobbyEdge);
            var body = new Rect(panel.x + 12, panel.y + 61, panel.width - 24, panel.height - 73);
            switch (lobbyTab)
            {
                case LobbyTab.Chart: LobbyDrawChartConfig(body); break;
                case LobbyTab.Generate: LobbyDrawGenerator(body); break;
                case LobbyTab.Seats: LobbyDrawRoster(body); break;
                case LobbyTab.Rules: LobbyDrawRules(body); break;
            }
        }

        void LobbyDrawChartConfig(Rect body)
        {
            float y = LobbyChartGroup(body, body.y, "PLANETS", (int)MapKind.Ares, LobbyMapNames.Length);
            y = LobbyChartGroup(body, y + 4, "FIELDS", 0, (int)MapKind.Ares);
            LobbyWrap(new Rect(body.x + 1, y + 6, body.width - 2, 43), LobbyMapNotes[LobbyChartIndex()], 14, Ink.Muted);

            y += 52;
            if (Options.Map >= MapKind.Ares)
            {
                int formation = Mathf.Clamp((int)Options.Formation, 0, LobbyFormationNames.Length - 1);
                var row = new Rect(body.x, y, body.width, 31);
                Options.Formation = (StartFormation)LobbyStep(row, "Allied starts", LobbyFormationNames[formation],
                    formation, 0, LobbyFormationNames.Length - 1);
                Ink.Tip(row, "All planets except Nix and Umbra group teammates by default. Spread enables manual markers.");
                y += 37;
            }
            Options.Km = LobbyStep(new Rect(body.x, y, body.width, 31), "Map width", Options.Km + " km", Options.Km, 2, 81, Shift ? 10 : 1);
            y += 37;
            LobbyDrawSeed(body, y);
            y += 36;
            if (Options.Map == MapKind.Custom)
            {
                if (LobbyPress(new Rect(body.x, y, body.width, 28), "Edit custom terrain", false, false, true))
                    LobbyOpenJson(LobbyEditor.Terrain);
                y += 34;
            }

            if (Options.Mode == Rule.Scenario)
            {
                ScenarioDefinition scenario = LobbyCurrentScenario();
                string title = scenario == null || string.IsNullOrWhiteSpace(scenario.Title) ? "Load custom mission" : scenario.Title;
                if (LobbyPress(new Rect(body.x, y, body.width, 28), title, false, false, true))
                    LobbyOpenJson(LobbyEditor.Scenario);
            }
        }

        float LobbyChartGroup(Rect body, float y, string title, int first, int end)
        {
            Ink.Label(new Rect(body.x + 1, y, body.width, 18), title, 11, Ink.Cyan, TextAnchor.MiddleLeft, true);
            y += 21;
            float half = (body.width - 7) * .5f;
            for (int i = first; i < end; i++)
            {
                int row = (i - first) / 2, col = (i - first) % 2;
                var rect = new Rect(body.x + col * (half + 7), y + row * 25, half, 22);
                var selected = (MapKind)i;
                if (!LobbyPress(rect, LobbyMapNames[i], Options.Map == selected, false, true, 12)) continue;
                if (selected == MapKind.Custom && string.IsNullOrWhiteSpace(Options.Custom))
                    LobbyOpenJson(LobbyEditor.Terrain);
                else
                {
                    Options.Map = selected;
                    if (selected == MapKind.Procedural) lobbyTab = LobbyTab.Generate;
                    else if (Options.Formation > StartFormation.Spread) Options.Formation = StartFormation.Automatic;
                }
            }
            return y + ((end - first + 1) / 2) * 25;
        }

        void LobbyDrawSeed(Rect body, float y)
        {
            if (Options.Seed != lobbyPreviousSeed)
            {
                lobbyPreviousSeed = Options.Seed;
                lobbySeedDraft = Options.Seed.ToString();
            }
            Ink.Label(new Rect(body.x, y, 56, 29), "Seed", 14, Ink.White);
            const string seedField = "Tidelock chart seed";
            bool enter = GUI.GetNameOfFocusedControl() == seedField && Event.current.type == EventType.KeyDown
                && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
            GUI.SetNextControlName(seedField);
            lobbySeedDraft = Ink.InputBox(new Rect(body.x + 59, y + 1, body.width - 185, 26), lobbySeedDraft, 11);
            bool apply = LobbyPress(new Rect(body.xMax - 118, y, 56, 28), "Apply", false, false, false, 12);
            if (apply || enter)
            {
                if (int.TryParse(lobbySeedDraft, out int number)) Options.Seed = number;
                else Toast("Seed must be a whole number.");
                if (enter && Event.current.type != EventType.Used) Event.current.Use();
                GUI.FocusControl(null);
            }
            if (LobbyPress(new Rect(body.xMax - 56, y, 56, 28), "Reroll", false, false, false, 12))
                Options.Seed = Environment.TickCount & int.MaxValue;
        }

        void LobbyDrawRoster(Rect body)
        {
            const float rowHeight = 28;
            int visible = Mathf.Clamp(Mathf.FloorToInt((body.height - 214) / rowHeight), 3, 12);
            var list = new Rect(body.x, body.y + 31, body.width, visible * rowHeight);
            if (Event.current.type == EventType.ScrollWheel && list.Contains(Event.current.mousePosition) && GUI.enabled)
            {
                lobbyFirstSeat += (int)Mathf.Sign(Event.current.delta.y);
                Event.current.Use();
            }
            int maxFirst = Mathf.Max(0, Options.Seats.Length - visible);
            lobbyFirstSeat = Mathf.Clamp(lobbyFirstSeat, 0, maxFirst);

            Ink.Label(new Rect(body.x, body.y, body.width - 86, 26),
                "COMBATANTS  " + Options.Seats.Length + " / 16", 12, Ink.Cyan, TextAnchor.MiddleLeft, true);
            if (LobbyPress(new Rect(body.xMax - 70, body.y, 32, 23), "▲", false, false, false, 11))
                lobbyFirstSeat = Mathf.Max(0, lobbyFirstSeat - 1);
            if (LobbyPress(new Rect(body.xMax - 32, body.y, 32, 23), "▼", false, false, false, 11))
                lobbyFirstSeat = Mathf.Min(maxFirst, lobbyFirstSeat + 1);

            var seats = Options.Seats;
            Ink.Box(list, LobbyWell);
            for (int i = lobbyFirstSeat; i < seats.Length && i < lobbyFirstSeat + visible; i++)
            {
                Seat seat = seats[i];
                var row = new Rect(list.x, list.y + (i - lobbyFirstSeat) * rowHeight, list.width, rowHeight - 2);
                bool focused = i == lobbySeat, hot = row.Contains(Event.current.mousePosition);
                Color c = LobbyChart.TeamColor(seat.Team);
                Ink.Box(row, focused ? (Color)new Color32(20, 52, 64, 255) : hot ? Ink.Panel : LobbySurface);
                Ink.Box(new Rect(row.x, row.y + 3, 2, row.height - 6), c);
                Ink.Label(new Rect(row.x + 9, row.y, 24, row.height), (i + 1).ToString("00"), 11, c, TextAnchor.MiddleLeft, true);
                Ink.Label(new Rect(row.x + 38, row.y, row.width - 148, row.height), seat.Name,
                    13, Ink.White, TextAnchor.MiddleLeft, focused);
                Ink.Label(new Rect(row.xMax - 112, row.y, 48, row.height), "TEAM " + (seat.Team + 1), 11, c,
                    TextAnchor.MiddleRight, true);
                Ink.Label(new Rect(row.xMax - 58, row.y, 49, row.height),
                    seat.AI ? "AI" : i == lobbyLocal ? "YOU" : "OPEN", 11, Ink.Muted, TextAnchor.MiddleRight, true);
                if (GUI.Button(row, GUIContent.none, GUIStyle.none))
                {
                    Click();
                    lobbySeat = i;
                    GUI.FocusControl(null);
                }
            }

            float y = list.yMax + 6;
            float width = (body.width - 10) / 3;
            if (LobbyEnabledPress(new Rect(body.x, y, width, 25), "Add seat", seats.Length < 16))
            {
                LobbyAddSeat();
                lobbyFirstSeat = Mathf.Max(0, lobbySeat - visible + 1);
                GUI.FocusControl(null);
                return;
            }
            if (LobbyEnabledPress(new Rect(body.x + width + 5, y, width, 25), "Remove", seats.Length > 1))
            {
                LobbyRemoveSeat();
                GUI.FocusControl(null);
                return;
            }
            if (LobbyPress(new Rect(body.x + (width + 5) * 2, y, width, 25), "Balance", font: 12))
                LobbyAssignTeams(false);

            Seat selected = seats[lobbySeat];
            y += 33;
            Ink.Label(new Rect(body.x, y, 65, 25), "Callsign", 13, Ink.White);
            selected.Name = Ink.InputBox(new Rect(body.x + 67, y, body.width - 67, 24), selected.Name ?? "", 28);
            y += 30;
            float half = (body.width - 8) * .5f;
            var factionRow = new Rect(body.x, y, body.width, 26);
            string factionName = selected.Faction >= 0 && selected.Faction < lobbyFactions.Count
                ? lobbyFactions[selected.Faction] : "Unknown";
            if (LobbyPress(factionRow, "Faction     " + factionName, left: true, font: 12))
                selected.Faction = LobbyNextFaction(Options, selected.Faction);
            y += 29;
            if (LobbyPress(new Rect(body.x, y, half, 25), "Team " + (selected.Team + 1), font: 12))
                selected.Team = (selected.Team + 1) % 16;
            bool automatic = Options.Map == MapKind.Procedural && Options.Formation != StartFormation.Custom;
            bool clustered = lobbyChart.Field?.Clustered == true;
            if (LobbyEnabledPress(new Rect(body.x + half + 8, y, half, 25),
                clustered ? "Auto · Team cluster" : automatic ? "Auto · Generated" : "Spawn " + (selected.Spawn + 1).ToString("00"), !clustered && !automatic))
                LobbyAssignSpawn((selected.Spawn + 1) % 16);

            y += 29;
            if (LobbyPress(new Rect(body.x, y, half, 25), selected.AI ? "AI controlled" : "Human seat", font: 12))
                selected.AI = !selected.AI;
            if (LobbyEnabledPress(new Rect(body.x + half + 8, y, half, 25),
                lobbySeat == lobbyLocal ? "Local seat" : "Play this seat", !selected.AI, false, lobbySeat == lobbyLocal))
                lobbyLocal = lobbySeat;

            y += 29;
            if (LobbyPress(new Rect(body.x, y, half, 25), "Free-for-all", false, false, false, 12))
                LobbyAssignTeams(true);
            if (LobbyPress(new Rect(body.x + half + 8, y, half, 25), "All AI", false, false, false, 12))
                foreach (Seat seat in seats) seat.AI = true;
        }

        void LobbyAddSeat()
        {
            var seats = Options.Seats;
            int spawn = 0;
            while (Array.Exists(seats, seat => seat.Spawn == spawn)) spawn++;
            int i = seats.Length;
            var list = new List<Seat>(seats)
            {
                new Seat
                {
                    Name = "Commander " + (i + 1),
                    Spawn = spawn,
                    Team = i % 2,
                    Faction = LobbyNextFaction(Options, (i - 1) % lobbyFactions.Count),
                    AI = true
                }
            };
            Options.Seats = list.ToArray();
            lobbySeat = i;
        }

        void LobbyRemoveSeat()
        {
            var list = new List<Seat>(Options.Seats);
            list.RemoveAt(lobbySeat);
            if (lobbyLocal > lobbySeat) lobbyLocal--;
            Options.Seats = list.ToArray();
            lobbySeat = Mathf.Clamp(lobbySeat, 0, Options.Seats.Length - 1);
            lobbyLocal = Mathf.Clamp(lobbyLocal, 0, Options.Seats.Length - 1);
        }

        void LobbyAssignTeams(bool freeForAll)
        {
            var seats = Options.Seats;
            if (freeForAll)
            {
                for (int i = 0; i < seats.Length; i++) seats[i].Team = i;
                return;
            }

            int next = 0;
            foreach (Seat seat in seats)
                if (!seat.AI) seat.Team = next++ % 2;
            foreach (Seat seat in seats)
                if (seat.AI) seat.Team = next++ % 2;
        }

        void LobbyAssignSpawn(int spawn)
        {
            Seat seat = Options.Seats[lobbySeat];
            Seat occupant = Array.Find(Options.Seats, other => other != seat && other.Spawn == spawn);
            if (occupant != null) occupant.Spawn = seat.Spawn;
            seat.Spawn = spawn;
        }

        void LobbyDrawRules(Rect body)
        {
            Rect row = new Rect(body.x, body.y, body.width, 29);
            Options.Cap = LobbyCycle(row, "Unit cap per seat", Options.Cap.ToString(), Options.Cap, LobbyCaps);
            row.y += 34;
            Options.MaxTier = LobbyStep(row, "Technology ceiling", "Tier " + Options.MaxTier, Options.MaxTier, 1, 4);
            row.y += 34;
            int difficulty = Mathf.Clamp(Options.Difficulty, 0, LobbyDifficulties.Length - 1);
            Options.Difficulty = LobbyStep(row, "AI difficulty", LobbyDifficulties[difficulty], difficulty, 0, LobbyDifficulties.Length - 1);
            row.y += 34;
            int army = Mathf.Clamp(Options.Army, 0, LobbyArmy.Length - 1);
            Options.Army = LobbyStep(row, "Deployment", LobbyArmy[army], army, 0, LobbyArmy.Length - 1);
            row.y += 34;
            Options.StartMass = LobbyStep(row, "Starting mass", Options.StartMass.ToString("0"), Mathf.RoundToInt(Options.StartMass),
                0, 1200, Shift ? 500 : 50);
            row.y += 34;
            Options.StartEnergy = LobbyStep(row, "Starting energy", Options.StartEnergy.ToString("0"), Mathf.RoundToInt(Options.StartEnergy),
                0, 6000, Shift ? 2500 : 250);
            row.y += 34;
            Options.Income = LobbyCycle(row, "Income multiplier", Options.Income.ToString("0.##") + "×", Options.Income, LobbyIncome);
            row.y += 34;
            Options.Fog = LobbyToggle(row, "Fog of war", Options.Fog);
            row.y += 34;
            Options.Share = LobbyToggle(row, "Share resource overflow", Options.Share);
            Ink.Tip(row, "Distribute excess mass and energy to allies with space in storage.");
            row.y += 34;
            int inherit = Mathf.Clamp((int)Options.Inherit, 0, LobbyInherit.Length - 1);
            Options.Inherit = (Inheritance)LobbyStep(row, "On commander loss", LobbyInherit[inherit], inherit, 0, LobbyInherit.Length - 1);
            row.y += 41;
            int bans = Options.Banned?.Length ?? 0;
            var units = new Rect(row.x, row.y, row.width * .5f - 3, row.height);
            var factions = new Rect(units.xMax + 6, row.y, units.width, row.height);
            if (LobbyPress(units, bans > 0 ? "Unit restrictions (" + bans + ")" : "Unit restrictions", false, false, true, 12))
                LobbyOpenRestrictions();
            int factionBans = Options.BannedFactions?.Length ?? 0;
            if (LobbyPress(factions, factionBans > 0 ? "Faction restrictions (" + factionBans + ")" : "Faction restrictions", left: true, font: 12))
                LobbyOpenFactionRestrictions();
        }

        void LobbyDrawFooter(float margin, float top)
        {
            var footer = new Rect(margin, top, Width - margin * 2, 61);
            Ink.Box(footer, LobbySurface);
            Ink.Box(new Rect(footer.x, footer.y, footer.width, 1), LobbyEdge);
            string[] labels = { "Replays", "Mods & community", "Controls" };
            float x = footer.x + 12;
            for (int i = 0; i < labels.Length; i++)
            {
                float width = i == 1 ? 160 : 99;
                if (LobbyPress(new Rect(x, footer.y + 11, width, 37), labels[i], false, false, true))
                    ServicePanel(i + 1);
                x += width + 7;
            }

            bool playable = Array.Exists(Options.Seats, seat => !seat.AI);
            float deploy = playable ? 190 : 219;
            if (playable && LobbyPress(new Rect(footer.xMax - deploy - 146, footer.y + 11, 126, 37), "Spectate"))
            {
                LobbyLaunch(true);
                return;
            }
            if (LobbyPress(new Rect(footer.xMax - deploy - 11, footer.y + 7, deploy, 46),
                playable ? "DEPLOY" : "WATCH AI", false, true, false, 17))
                LobbyLaunch(!playable);
        }

        void LobbyLaunch(bool observe)
        {
            if (Options.Mode == Rule.Scenario && LobbyCurrentScenario() == null)
            {
                LobbyOpenJson(LobbyEditor.Scenario);
                lobbyMessage = "Load a mission to deploy.";
                return;
            }
            if (Options.Map == MapKind.Procedural && lobbyChart.Field == null)
            {
                Toast(lobbyChart.Error ?? "Generating terrain…");
                return;
            }
            var (config, player, problem) = LobbyCreateMatch(observe);
            if (problem != null)
            {
                lobbyTab = LobbyTab.Seats;
                Toast(problem);
                return;
            }
            Begin(config, player);
        }

        (Setup Config, int Player, string Problem) LobbyCreateMatch(bool observe)
        {
            Setup config = LobbyCopy(Options);
            if (config.Mode != Rule.Sandbox && config.Mode != Rule.Scenario
                && !Array.Exists(config.Seats, seat => seat.Team != config.Seats[0].Team))
                return (config, -1, "Assign a combatant to an opposing team.");
            if (config.Mode == Rule.Survival
                && !Array.Exists(config.Seats, seat => seat.AI && seat.Team != config.Seats[0].Team))
                return (config, -1, "Survival needs an opposing AI combatant to lead the waves.");

            foreach (Seat seat in config.Seats)
                if (string.IsNullOrWhiteSpace(seat.Name)) seat.Name = "Commander";
            int player = Mathf.Clamp(lobbyLocal, 0, config.Seats.Length - 1);
            if (config.Seats[player].AI)
                player = Array.FindIndex(config.Seats, seat => !seat.AI);
            return (config, observe ? -1 : player, null);
        }

        static Setup LobbyCopy(Setup setup) => JsonUtility.FromJson<Setup>(JsonUtility.ToJson(setup));

        void LobbyPanel(Rect panel)
        {
            Ink.Box(panel, LobbySurface);
            Ink.Border(panel, LobbyEdge);
        }

        bool LobbyPress(Rect r, string text, bool active = false, bool primary = false, bool left = false, int font = 14)
        {
            bool usable = GUI.enabled;
            bool hot = usable && r.Contains(Event.current.mousePosition);
            Color back = primary ? (hot ? Ink.White : Ink.Cyan) : active ? (Color)new Color32(20, 59, 68, 255)
                : hot ? (Color)new Color32(28, 52, 68, 255) : LobbyWell;
            Color ink = primary ? Ink.Navy : !usable ? Ink.Muted : active ? Ink.Cyan : Ink.White;
            Color trim = primary || active ? Ink.Cyan : hot ? (Color)new Color32(82, 143, 150, 255) : LobbyEdge;
            Ink.Box(r, back);
            Ink.Border(r, trim);
            if (active && !primary) Ink.Box(new Rect(r.x, r.y + 2, 2, r.height - 4), Ink.Cyan);
            Rect label = left ? new Rect(r.x + 10, r.y, r.width - 18, r.height) : r;
            Ink.Label(label, text, font, ink, left ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter, true);
            if (!GUI.Button(r, GUIContent.none, GUIStyle.none)) return false;
            Click();
            return true;
        }

        bool LobbyEnabledPress(Rect r, string text, bool available, bool left = false, bool active = false)
        {
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && available;
            bool result = LobbyPress(r, text, active, false, left, 12);
            GUI.enabled = enabled;
            return result;
        }

        int LobbyStep(Rect row, string name, string display, int value, int min, int max, int step = 1)
        {
            int motion = LobbyStepper(row, name, display);
            return motion == 0 ? value : Mathf.Clamp(value + step * motion, min, max);
        }

        T LobbyCycle<T>(Rect row, string name, string display, T current, T[] choices)
        {
            int motion = LobbyStepper(row, name, display);
            if (motion == 0) return current;
            int index = Array.IndexOf(choices, current);
            return choices[Mathf.Clamp(index + motion, 0, choices.Length - 1)];
        }

        int LobbyStepper(Rect r, string name, string text)
        {
            float label = r.width * .48f;
            Ink.Label(new Rect(r.x + 1, r.y, label - 2, r.height), name, 13, Ink.White);
            var field = new Rect(r.x + label, r.y, r.width - label, r.height);
            Ink.Box(field, LobbyWell);
            Ink.Border(field, LobbyEdge);
            Ink.Label(new Rect(field.x + 24, field.y, field.width - 48, field.height), text, 12, Ink.White,
                TextAnchor.MiddleCenter, true);
            bool less = LobbyPress(new Rect(field.x, field.y, 22, r.height), "‹", false, false, false, 19);
            bool more = LobbyPress(new Rect(field.xMax - 22, field.y, 22, r.height), "›", false, false, false, 19);
            return less ? -1 : more ? 1 : 0;
        }

        bool LobbyToggle(Rect r, string name, bool value)
        {
            Ink.Label(new Rect(r.x + 1, r.y, r.width - 96, r.height), name, 13, Ink.White);
            if (LobbyPress(new Rect(r.xMax - 92, r.y, 92, r.height), value ? "Enabled" : "Disabled", value))
                value = !value;
            return value;
        }

        void LobbyWrap(Rect r, string content, int size, Color color)
        {
            if (lobbyParagraph == null)
                lobbyParagraph = new GUIStyle(GUI.skin.label)
                {
                    wordWrap = true, alignment = TextAnchor.UpperLeft, clipping = TextClipping.Clip,
                    padding = new RectOffset(0, 0, 0, 0)
                };
            lobbyParagraph.fontSize = size;
            lobbyParagraph.normal.textColor = color;
            GUI.Label(r, content, lobbyParagraph);
        }
    }
}
