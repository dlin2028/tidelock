using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Tide
{
    public partial class Game
    {
        const int LobbyJsonLimit = 16 * 1024 * 1024;

        ScenarioDefinition LobbyCurrentScenario()
        {
            if (Options.Scenario != lobbyCachedScenario)
            {
                lobbyCachedScenario = Options.Scenario;
                lobbyScenario = ScenarioDefinition.Read(lobbyCachedScenario);
            }
            return lobbyScenario;
        }

        public bool DismissLobbyEditor()
        {
            if (lobbyEditor == LobbyEditor.None) return false;
            lobbyEditor = LobbyEditor.None;
            lobbyMessage = "";
            return true;
        }

        void LobbyOpenJson(LobbyEditor editor)
        {
            lobbyEditor = editor;
            lobbyMessage = "";
            lobbyJsonPath = "";
            lobbyJsonScroll = Vector2.zero;
            if (editor == LobbyEditor.Terrain)
            {
                lobbyJsonText = string.IsNullOrWhiteSpace(Options.Custom)
                    ? JsonUtility.ToJson(new CustomMap { Size = Options.Km * 100 }, true)
                    : Options.Custom;
            }
            else
            {
                lobbyJsonText = string.IsNullOrWhiteSpace(Options.Scenario)
                    ? JsonUtility.ToJson(new ScenarioDefinition
                    {
                        Title = "Harbor watch",
                        Brief = "Keep an allied commander alive for three minutes.",
                        Goal = ScenarioGoal.Hold,
                        Team = Options.Seats[0].Team,
                        Seconds = 180
                    }, true)
                    : Options.Scenario;
            }
            GUI.FocusControl(null);
        }

        void LobbyOpenRestrictions()
        {
            lobbyEditor = LobbyEditor.Restrictions;
            lobbyRestrictionFilter = "";
            lobbyRestrictionStart = 0;
            lobbyBans = new HashSet<string>(Options.Banned ?? Array.Empty<string>(), StringComparer.Ordinal);
            lobbyRestrictionSpecs = new List<Spec>();
            foreach (Spec spec in Mods.CatalogSpecs().Values)
                if (spec.Faction >= 0 && spec.Role != Role.Commander)
                    lobbyRestrictionSpecs.Add(spec);
            lobbyRestrictionSpecs.Sort((a, b) =>
            {
                int group = a.Faction.CompareTo(b.Faction);
                if (group != 0) return group;
                group = a.Tier.CompareTo(b.Tier);
                return group != 0 ? group : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });
            LobbyRefreshFactions();
            GUI.FocusControl(null);
        }

        void LobbyDrawEditor()
        {
            Ink.Box(new Rect(0, 0, Width, Height), new Color32(3, 10, 17, 203));
            float width = 728, height = Mathf.Min(654, Height - 94);
            var panel = new Rect((Width - width) * .5f, (Height - height) * .5f, width, height);
            Ink.Box(panel, new Color32(12, 29, 42, 255));
            Ink.Border(panel, new Color32(63, 103, 119, 255), 2);
            Ink.Box(new Rect(panel.x, panel.y, 106, 2), Ink.Cyan);
            string name = lobbyEditor == LobbyEditor.Terrain ? "Custom terrain"
                : lobbyEditor == LobbyEditor.Scenario ? "Custom mission"
                : lobbyEditor == LobbyEditor.Factions ? "Faction restrictions" : "Unit restrictions";
            Ink.Label(new Rect(panel.x + 23, panel.y + 13, panel.width - 110, 47), name, 31, Ink.White,
                TextAnchor.MiddleLeft, true);
            if (LobbyPress(new Rect(panel.xMax - 63, panel.y + 20, 39, 33), "×", false, false, false, 20))
            {
                DismissLobbyEditor();
                return;
            }
            var body = new Rect(panel.x + 23, panel.y + 74, panel.width - 46, panel.height - 101);
            if (lobbyEditor == LobbyEditor.Restrictions) LobbyDrawRestrictions(body);
            else if (lobbyEditor == LobbyEditor.Factions) LobbyDrawFactionRestrictions(body);
            else LobbyDrawJson(body);
        }

        void LobbyDrawJson(Rect body)
        {
            bool terrain = lobbyEditor == LobbyEditor.Terrain;
            string help = terrain
                ? "Load a JSON chart or paste it below. Heights run west to east, row by row from south to north."
                : "Load a mission JSON or paste it below. Set the mission goal, objective, initial forces, and timed waves.";
            LobbyWrap(new Rect(body.x, body.y, body.width, 42), help, 15, Ink.Muted);

            float input = body.y + 46;
            lobbyJsonPath = Ink.InputBox(new Rect(body.x, input, body.width - 117, 33), lobbyJsonPath, 1400);
            if (LobbyPress(new Rect(body.xMax - 111, input, 111, 33), "Read file")) LobbyImportJson();
            Ink.Label(new Rect(body.x + 1, input + 35, body.width - 2, 17), "Absolute path or filename inside the Samples folder",
                11, Ink.Muted);

            float top = input + 60;
            float bottom = body.yMax - 98;
            var viewport = new Rect(body.x, top, body.width, bottom - top);
            Ink.Box(viewport, LobbyWell);
            Ink.Border(viewport, LobbyEdge);
            if (lobbyJsonStyle == null)
            {
                lobbyJsonStyle = new GUIStyle(GUI.skin.textArea)
                {
                    wordWrap = true, alignment = TextAnchor.UpperLeft, fontSize = 15, richText = false,
                    padding = new RectOffset(8, 8, 6, 6), clipping = TextClipping.Clip
                };
                lobbyJsonStyle.normal.textColor = lobbyJsonStyle.hover.textColor = lobbyJsonStyle.focused.textColor = Ink.White;
                lobbyJsonStyle.normal.background = lobbyJsonStyle.hover.background = lobbyJsonStyle.focused.background = null;
            }
            float textWidth = viewport.width - 18;
            float textHeight = Mathf.Max(viewport.height - 4,
                lobbyJsonStyle.CalcHeight(new GUIContent(lobbyJsonText), textWidth) + 28);
            var view = new Rect(0, 0, textWidth, textHeight);
            lobbyJsonScroll = GUI.BeginScrollView(viewport, lobbyJsonScroll, view, false, false, GUIStyle.none, GUI.skin.verticalScrollbar);
            lobbyJsonText = GUI.TextArea(view, lobbyJsonText, LobbyJsonLimit, lobbyJsonStyle);
            GUI.EndScrollView();

            Ink.Label(new Rect(body.x, bottom + 6, body.width, 30), lobbyMessage, 13, LobbyCopper);
            if (LobbyPress(new Rect(body.x, body.yMax - 40, 91, 39), "Paste JSON"))
            {
                string clipboard = GUIUtility.systemCopyBuffer;
                if (clipboard.Length <= LobbyJsonLimit)
                {
                    lobbyJsonText = clipboard;
                    lobbyJsonScroll = Vector2.zero;
                    lobbyMessage = "";
                    GUI.FocusControl(null);
                }
                else lobbyMessage = "Clipboard exceeds the 16 MB editor limit.";
            }
            if (LobbyPress(new Rect(body.x + 98, body.yMax - 40, 91, 39), "Copy JSON"))
            {
                GUIUtility.systemCopyBuffer = lobbyJsonText;
                lobbyMessage = "Copied to clipboard.";
            }
            if (LobbyPress(new Rect(body.xMax - 162, body.yMax - 42, 162, 42),
                terrain ? "APPLY TERRAIN" : "APPLY MISSION", false, true))
                LobbyApplyJson();
        }

        void LobbyImportJson()
        {
            if (string.IsNullOrWhiteSpace(lobbyJsonPath))
            {
                lobbyMessage = "Enter a file path.";
                return;
            }

            try
            {
                string path = lobbyJsonPath.Trim();
                if (!Path.IsPathRooted(path)) path = Path.Combine(Mods.SamplesFolder, path);
                var source = new FileInfo(path);
                if (source.Length > LobbyJsonLimit)
                {
                    lobbyMessage = "File exceeds the 16 MB editor limit.";
                    return;
                }
                lobbyJsonText = File.ReadAllText(source.FullName);
                lobbyJsonScroll = Vector2.zero;
                lobbyMessage = "Loaded " + source.Name + ".";
                GUI.FocusControl(null);
            }
            catch (IOException e) { lobbyMessage = e.Message; }
            catch (UnauthorizedAccessException e) { lobbyMessage = e.Message; }
            catch (ArgumentException e) { lobbyMessage = e.Message; }
        }

        void LobbyApplyJson()
        {
            string json = lobbyJsonText.Trim();
            if (json.Length == 0 || json[0] != '{' || json[json.Length - 1] != '}')
            {
                lobbyMessage = "Supply a complete JSON object.";
                return;
            }

            if (lobbyEditor == LobbyEditor.Terrain)
            {
                try
                {
                    var map = JsonUtility.FromJson<CustomMap>(json);
                    if (map == null)
                    {
                        lobbyMessage = "The chart could not be read.";
                        return;
                    }
                    if (map.Heights != null && map.Heights.Length != 0 &&
                        (map.Resolution < 2 || map.Resolution > 1025 || map.Heights.Length != map.Resolution * map.Resolution))
                    {
                        lobbyMessage = "Heights must contain Resolution × Resolution values (2–1025).";
                        return;
                    }
                    Options.Custom = json;
                    Options.Map = MapKind.Custom;
                }
                catch (ArgumentException) { lobbyMessage = "The chart is not valid JSON."; return; }
            }
            else
            {
                ScenarioDefinition mission = ScenarioDefinition.Read(json);
                if (mission == null || !Enum.IsDefined(typeof(ScenarioGoal), mission.Goal))
                {
                    lobbyMessage = "The mission is invalid. Use an Eliminate, Hold, Destroy, or Escort goal.";
                    return;
                }
                Options.Scenario = json;
                Options.Mode = Rule.Scenario;
            }
            DismissLobbyEditor();
        }

        void LobbyDrawRestrictions(Rect body)
        {
            var row = new Rect(body.x, body.y, body.width, 34);
            Ink.Label(new Rect(row.x, row.y, 68, 31), "Search", 14, Ink.White);
            string filter = Ink.InputBox(new Rect(row.x + 66, row.y, row.width - 66, 31), lobbyRestrictionFilter, 100);
            if (filter != lobbyRestrictionFilter)
            {
                lobbyRestrictionFilter = filter;
                lobbyRestrictionStart = 0;
            }

            const float rowHeight = 31;
            int visible = Mathf.FloorToInt((body.height - 112) / rowHeight);
            var list = new Rect(body.x, body.y + 42, body.width, visible * rowHeight);
            if (list.Contains(Event.current.mousePosition) && Event.current.type == EventType.ScrollWheel)
            {
                lobbyRestrictionStart += Mathf.RoundToInt(Event.current.delta.y);
                Event.current.Use();
            }

            Ink.Box(list, LobbyWell);
            int matching = 0, drawn = 0;
            foreach (Spec spec in lobbyRestrictionSpecs)
            {
                string faction = spec.Faction < lobbyFactions.Count ? lobbyFactions[spec.Faction] : "Custom";
                if (filter.Length > 0 && spec.Name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0
                    && faction.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0
                    && spec.Id.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                if (matching++ < lobbyRestrictionStart || drawn >= visible) continue;
                row.y = list.y + drawn++ * rowHeight;
                Ink.Box(new Rect(row.x, row.y, row.width, rowHeight - 1),
                    drawn % 2 == 0 ? (Color)new Color32(17, 37, 51, 255) : LobbyWell);
                Ink.Label(new Rect(row.x + 9, row.y, row.width - 304, rowHeight), spec.Name, 14, Ink.White);
                Ink.Label(new Rect(row.xMax - 258, row.y, 151, rowHeight),
                    faction + "  /  T" + spec.Tier.ToString(CultureInfo.InvariantCulture), 12, Ink.Muted);
                bool blocked = lobbyBans.Contains(spec.Id);
                if (LobbyPress(new Rect(row.xMax - 94, row.y + 3, 87, 24),
                    blocked ? "Restricted" : "Allowed", blocked, false, false, 11))
                {
                    if (blocked) lobbyBans.Remove(spec.Id);
                    else lobbyBans.Add(spec.Id);
                }
            }

            int maxStart = Mathf.Max(0, matching - visible);
            lobbyRestrictionStart = Mathf.Clamp(lobbyRestrictionStart, 0, maxStart);
            if (matching == 0)
                Ink.Label(new Rect(list.x, list.y, list.width, 38), "No units match this search.",
                    15, Ink.Muted, TextAnchor.MiddleCenter);
            float y = list.yMax + 7;
            Ink.Label(new Rect(body.x, y, 224, 26), lobbyBans.Count + " restricted  /  " + matching + " shown by filter",
                12, LobbyCopper);
            if (LobbyPress(new Rect(body.xMax - 71, y, 31, 24), "▲", false, false, false, 11))
                lobbyRestrictionStart = Mathf.Max(0, lobbyRestrictionStart - visible);
            if (LobbyPress(new Rect(body.xMax - 31, y, 31, 24), "▼", false, false, false, 11))
                lobbyRestrictionStart = Mathf.Min(maxStart, lobbyRestrictionStart + visible);
            if (LobbyPress(new Rect(body.x, body.yMax - 36, 124, 35), "Clear all")) lobbyBans.Clear();
            if (LobbyPress(new Rect(body.xMax - 160, body.yMax - 40, 160, 40), "APPLY", false, true))
            {
                var selected = new List<string>(lobbyBans);
                selected.Sort(StringComparer.Ordinal);
                Options.Banned = selected.ToArray();
                DismissLobbyEditor();
            }
        }
    }
}
