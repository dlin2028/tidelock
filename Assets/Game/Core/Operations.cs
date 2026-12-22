using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static Tide.Ink;

namespace Tide
{
    public partial class Game
    {
        readonly string[] sections = { "Multiplayer", "Match history", "Community", "Controls", "Command", "Analysis", "Unit guide" };
        Vector2? mapNote;
        string rebind, historySearch = "", chat = "";
        string[] recordings = Array.Empty<string>();
        int historyPage, bindingPage, guidePage, chartMode;
        bool broadcasting, observerCatchUp = true;
        int observerSeat, broadcastPage;

        public bool BroadcastView => Observing && broadcasting;
        public bool ObserverCatchUp => Observing && observerCatchUp;

        void ResetObserverView()
        {
            broadcasting = false;
            observerCatchUp = true;
            broadcastPage = observerSeat = 0;
        }

        void UseObserverPerspective(int seat, bool focus = false)
        {
            if (!Observing || seat < -1 || seat >= W.Players.Length) return;
            Viewer = seat;
            if (seat >= 0) observerSeat = seat;
            Selected.RemoveAll(id => W.Seen(Viewer, W.Get(id)) != Visibility.Visible);
            if (!focus || seat < 0) return;
            var commander = W.Get(W.Players[seat].Commander);
            if (commander == null) return;
            Selected.Clear();
            Selected.Add(commander.Id);
            Focus(commander.Pos);
        }

        void ToggleObserverFog()
        {
            if (Viewer >= 0) observerSeat = Viewer;
            UseObserverPerspective(Viewer >= 0 ? -1 : observerSeat);
        }

        static string Clock(float seconds) => $"{(int)seconds / 60:00}:{(int)seconds % 60:00}";

        void DrawPanel()
        {
            if (panel == 6 && guideExpanded && guideSelected != null)
            {
                Box(new Rect(0, 0, Width, Height), Panel);
                GuideDetail(new Rect(20, 18, Width - 40, Height - 36), guideSelected);
                return;
            }
            Box(new Rect(0, 0, Width, Height), Fade(Navy, .76f));
            float width = panel == 6 ? Mathf.Min(Width - 48, 1600) : 1120;
            float height = panel == 6 ? Mathf.Min(Height - 48, 1050) : 740;
            Rect frame = new Rect((Width - width) / 2, (Height - height) / 2, width, height);
            Box(frame, Panel);
            Border(frame, Line);
            Box(new Rect(frame.x, frame.y, frame.width, 3), Cyan);
            Glyph(new Rect(frame.x + 27, frame.y + 22, 34, 34), Role.Commander, Cyan);
            Label(new Rect(frame.x + 70, frame.y + 20, 125, 38), "TIDELOCK", 21, White, TextAnchor.MiddleLeft, true);
            int[] tabs = { 4, 6, 0, 1, 2, 3, 5 };
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = tabs[i];
                if (Button(new Rect(frame.x + 199 + 110 * i, frame.y + 22, 104, 35), sections[index], panel == index, "", 14))
                    ServicePanel(index);
            }
            if (Button(new Rect(frame.xMax - 142, frame.y + 22, 112, 35), Menu ? "Back" : "Resume")) { panel = -1; rebind = null; }
            Rect r = new Rect(frame.x + 30, frame.y + 80, 1060, 630);
            switch (panel)
            {
                case 0: DrawOnline(r); break;
                case 1: DrawHistory(r); break;
                case 2: DrawLibrary(r); break;
                case 3: DrawBindings(r); break;
                case 4: DrawSystem(r); break;
                case 5: DrawAnalysis(r); break;
                case 6: DrawUnitGuide(new Rect(frame.x + 20, frame.y + 73, width - 40, height - 92)); break;
            }
        }

        void DrawSystem(Rect r)
        {
            float x = r.x, y = r.y;
            Label(new Rect(x, y, 650, 50), W.MapName + "   /   " + W.Config.Mode, 32, White, TextAnchor.MiddleLeft, true);
            string status = Connected ? "LIVE ONLINE" : Replay ? "REPLAY" : Observing ? "OBSERVER" : "SKIRMISH";
            Label(new Rect(x, y + 54, 800, 26), $"{status}     {Clock(Elapsed)}     {W.Config.Km} KM     {W.Config.Cap:N0} UNIT CAP     SEED {W.Config.Seed}", 14, Cyan, TextAnchor.MiddleLeft, true);
            if (Button(new Rect(x, y + 112, 356, 52), "Resume battle", true, "Esc", 18)) ResumeMatch();
            if (Button(new Rect(x, y + 172, 356, 52), Connected ? "Leave session and set up match" : "Set up a match", false, "Skirmish, survival, co-op and custom rules", 17)) Home();
            if (Button(new Rect(x, y + 232, 356, 52), "Multiplayer", false, "Host, join, observe or queue for a ranked game", 17)) ServicePanel(0);
            if (Button(new Rect(x, y + 292, 356, 52), Replay ? "Restart replay" : "Save replay", false, "", 17))
            {
                if (Replay) Begin(tape.Setup, -1, tape);
                else SaveMatch(true);
            }
            if (Button(new Rect(x, y + 352, 356, 52), "Shortcuts and key bindings", false, "F1", 17)) ServicePanel(3);
            if (Button(new Rect(x, y + 412, 356, 52), "Battle report", false, "", 17)) ServicePanel(5);
            if (Button(new Rect(x, y + 472, 356, 52), "Quit Tidelock", false, "The current match is saved as a replay.", 17)) Application.Quit();
            Label(new Rect(x, y + 549, 230, 30), "Master volume", 16, Muted);
            if (Button(new Rect(x + 210, y + 545, 39, 36), "-")) Sounds.Volume = Mathf.Max(0, Sounds.Volume - .1f);
            Label(new Rect(x + 249, y + 545, 68, 36), Mathf.RoundToInt(Sounds.Volume * 100) + "%", 16, White, TextAnchor.MiddleCenter);
            if (Button(new Rect(x + 317, y + 545, 39, 36), "+")) Sounds.Volume = Mathf.Min(1, Sounds.Volume + .1f);
            PlayerPrefs.SetFloat("volume", Sounds.Volume);
            if (!Connected && Button(new Rect(x, y + 592, 356, 34), "Start a new guided match", false, "Saves this match as a replay and starts the four opening lessons.", 15))
            {
                Begin(Setup.GuidedMatch());
                return;
            }
            float left = x + 400;
            Label(new Rect(left, y + 103, 660, 26), "COMMANDERS", 14, Muted, TextAnchor.MiddleLeft, true);
            if (Observing && Button(new Rect(left + 430, y + 95, 230, 32), "Show all intelligence", Viewer == -1))
                UseObserverPerspective(-1);
            for (int i = 0; i < W.Players.Length; i++)
            {
                var p = W.Players[i];
                float top = y + 136 + i * 30;
                Box(new Rect(left, top, 660, 28), Fade(Navy, .75f));
                Box(new Rect(left, top, 4, 28), Team(i));
                Label(new Rect(left + 14, top, 198, 28), p.Seat.Name, 15, Team(i), TextAnchor.MiddleLeft, true);
                Label(new Rect(left + 213, top, 184, 28), W.Factions[p.Seat.Faction], 14, White);
                Label(new Rect(left + 397, top, 74, 28), "Team " + (p.Seat.Team + 1), 14, Muted);
                string control = i >= W.Config.Seats.Length ? "Sandbox" : p.Seat.AI ? "AI" : "Human";
                Label(new Rect(left + 471, top, 77, 28), p.Out ? "Defeated" : control, 14, p.Out ? Red : Muted);
                if (Observing && Button(new Rect(left + 548, top, 112, 28), "Perspective", Viewer == i, "Follow this player's fog of war", 13))
                {
                    UseObserverPerspective(i, focus: true);
                    ResumeMatch();
                }
            }
        }

        void RefreshHistory(string folder = null)
        {
            recordings = Directory.GetFiles(folder ?? Records.Folder, "*.tide");
            Array.Sort(recordings, (a, b) => File.GetLastWriteTimeUtc(b).CompareTo(File.GetLastWriteTimeUtc(a)));
            historyPage = 0;
        }

        string[] FindRecordings() => Array.FindAll(recordings, file => File.Exists(file) &&
            Path.GetFileName(file).IndexOf(historySearch.Trim(), StringComparison.OrdinalIgnoreCase) >= 0);

        void DrawHistory(Rect r)
        {
            Label(new Rect(r.x, r.y, 300, 46), "Match history", 28, White, TextAnchor.MiddleLeft, true);
            historySearch = InputBox(new Rect(r.x + 327, r.y + 6, 370, 36), historySearch);
            if (historySearch.Length == 0) Label(new Rect(r.x + 342, r.y + 6, 345, 36), "Filter by date or battlefield", 14, Muted);
            if (Button(new Rect(r.x + 711, r.y + 6, 151, 36), "Refresh")) RefreshHistory();
            if (Button(new Rect(r.x + 874, r.y + 6, 186, 36), "Open replay folder")) Application.OpenURL(new Uri(Records.Folder).AbsoluteUri);
            var files = FindRecordings();
            historyPage = Mathf.Clamp(historyPage, 0, Mathf.Max(0, (files.Length - 1) / 10));
            if (files.Length == 0)
                Label(new Rect(r.x, r.y + 70, 980, 55), string.IsNullOrWhiteSpace(historySearch)
                    ? "Save a replay in Command or get one from the community vault."
                    : "No recordings match this search.", 17, Muted);
            for (int i = historyPage * 10; i < Mathf.Min(files.Length, historyPage * 10 + 10); i++)
            {
                float y = r.y + 70 + i % 10 * 48;
                string file = files[i];
                Box(new Rect(r.x, y, r.width, 44), Navy);
                Label(new Rect(r.x + 15, y, 710, 44), Path.GetFileNameWithoutExtension(file), 16, White);
                if (File.Exists(file)) Label(new Rect(r.x + 710, y, 165, 44), new FileInfo(file).Length.ToString("N0") + " B", 14, Muted, TextAnchor.MiddleRight);
                if (Button(new Rect(r.xMax - 159, y + 4, 153, 36), "Watch match"))
                {
                    try
                    {
                        var saved = Records.Load(file);
                        if (Connected) Disconnect();
                        Begin(saved.Setup, -1, saved);
                    }
                    catch (Exception e) { Toast("Could not load recording. " + e.Message); }
                }
            }
            Label(new Rect(r.x, r.yMax - 48, 620, 38), $"{files.Length} recordings   /   page {historyPage+1}", 15, Muted);
            if (Button(new Rect(r.xMax - 248, r.yMax - 48, 119, 38), "Previous")) historyPage--;
            if (Button(new Rect(r.xMax - 119, r.yMax - 48, 119, 38), "Next")) historyPage++;
        }

        [Flags]
        enum KeyUse
        {
            Build = 1, Production = 2, Army = 4, BuilderOrders = 8, FactoryOrders = 16,
            Alt = 32, Camera = 64, Template = 128, Bookmark = 256, Rotate = 512,
            Grid = Build | Production,
            Orders = Army | BuilderOrders | FactoryOrders,
            Normal = Grid | Orders
        }

        KeyUse DirectUse(string name)
        {
            if (name.StartsWith("Template ", StringComparison.Ordinal)) return KeyUse.Template;
            if (name.StartsWith("Camera bookmark ", StringComparison.Ordinal)) return KeyUse.Bookmark;
            if (name.StartsWith("Pan ", StringComparison.Ordinal) || name.StartsWith("Orbit ", StringComparison.Ordinal))
                return KeyUse.Camera;
            foreach (var slot in deckSlots) if (name == slot.Name) return KeyUse.Grid;
            foreach (var entry in fieldTools)
                if (entry.Name == name && Array.IndexOf(directOrderGrid, entry.Action) >= 0) return KeyUse.Orders | KeyUse.Alt;
            foreach (var build in hotBuildTools) if (name == build.Name) return KeyUse.Alt;
            return name switch
            {
                "Reclaim area" => KeyUse.Build | KeyUse.BuilderOrders,
                "Repeat queue" or "Set rally" => KeyUse.Production | KeyUse.FactoryOrders,
                "Cycle stance" => KeyUse.Army,
                "Target priority" => KeyUse.Army | KeyUse.Build | KeyUse.BuilderOrders,
                "Map layers" or "Selection filters" or "Dive or surface" or "Toggle cloak" => KeyUse.Alt,
                "Rotate template" => KeyUse.Rotate,
                _ => KeyUse.Normal
            };
        }

        bool DirectCollision(string action, string other)
        {
            KeyUse a = DirectUse(action), b = DirectUse(other);
            if ((a & b) != 0) return true;
            bool Global(string name) => name.StartsWith("Select ", StringComparison.Ordinal) && name != "Select army" ||
                name.StartsWith("Toggle ", StringComparison.Ordinal) && name != "Toggle cloak" ||
                name == "Frame battlefield" || name == "Cycle selected categories";
            if (Global(action) || Global(other)) return true;
            if (a == KeyUse.Rotate || b == KeyUse.Rotate)
                return (a | b) == (KeyUse.Rotate | KeyUse.Normal);
            if (a == KeyUse.Camera || b == KeyUse.Camera)
                return action.StartsWith("Tilt ", StringComparison.Ordinal) || other.StartsWith("Tilt ", StringComparison.Ordinal);
            bool BookmarkOverlap(KeyUse use) => (use & KeyUse.Alt) != 0;
            if (a == KeyUse.Bookmark || b == KeyUse.Bookmark) return BookmarkOverlap(a | b);
            if (a == KeyUse.Template || b == KeyUse.Template)
                return BookmarkOverlap(a | b) || (a | b) == (KeyUse.Template | KeyUse.Grid);
            return false;
        }

        string BindingPrefix(string name)
        {
            if (DirectKeys)
            {
                switch (DirectUse(name))
                {
                    case KeyUse.Camera: return "Space+";
                    case KeyUse.Alt: return "Alt+";
                    case KeyUse.Template: return "Alt/Ctrl+Shift+";
                    case KeyUse.Bookmark: return "Alt+";
                    default: return "";
                }
            }
            if (name.StartsWith("Template ", StringComparison.Ordinal)) return "Alt/Ctrl+Shift+";
            if (name.StartsWith("Camera bookmark ", StringComparison.Ordinal)) return "Alt+";
            if (name == "Map layers" || name == "Selection filters") return "Alt+";
            foreach (var slot in deckSlots) if (name == slot.Name) return "Alt+";
            foreach (var utility in deckUtilities) if (name == utility.Name) return "Alt+";
            foreach (var build in hotBuildTools) if (name == build.Name) return "Alt+";
            return "";
        }

        string BindingConflict(string action, KeyCode key) => BindingConflict(action, key, null, out _);

        string BindingConflict(string action, KeyCode key, string ignore, out string conflict)
        {
            conflict = null;
            if (BuildTierKey(key) && !action.StartsWith("Control group ", StringComparison.Ordinal) &&
                !action.StartsWith("Template ", StringComparison.Ordinal) && !action.StartsWith("Camera bookmark ", StringComparison.Ordinal))
                return "Reserved for tech tiers in the build catalog";
            if (key == KeyCode.Escape || key == KeyCode.Slash || key == KeyCode.F1 || key == KeyCode.Return || key == KeyCode.Space ||
                DirectKeys && key == KeyCode.P || key == KeyCode.Minus || key == KeyCode.Equals || key == KeyCode.KeypadPlus || key == KeyCode.KeypadMinus ||
                key >= KeyCode.UpArrow && key <= KeyCode.RightArrow || key >= KeyCode.Numlock && key <= KeyCode.Menu ||
                key >= KeyCode.Mouse0 || key == KeyCode.None)
                return "Reserved for game controls";
            bool AllModifiers(string name) => name.StartsWith("Select ", StringComparison.Ordinal) ||
                name.StartsWith("Toggle ", StringComparison.Ordinal) && name != "Toggle cloak" ||
                name == "Cycle selected categories" || name == "Frame battlefield";
            string prefix = BindingPrefix(action);
            foreach (var pair in Keys)
            {
                if (pair.Key == action || pair.Key == ignore || pair.Value != key) continue;
                if (DirectKeys)
                {
                    if (DirectCollision(action, pair.Key))
                    {
                        conflict = pair.Key;
                        return "Already used by " + pair.Key;
                    }
                    continue;
                }
                string other = BindingPrefix(pair.Key);
                bool overlapsTemplate = prefix == "Alt/Ctrl+Shift+" && other == "Alt+" || other == "Alt/Ctrl+Shift+" && prefix == "Alt+";
                if (overlapsTemplate && (action.StartsWith("Camera bookmark ", StringComparison.Ordinal) ||
                    pair.Key.StartsWith("Camera bookmark ", StringComparison.Ordinal))) continue;
                if (overlapsTemplate || other == prefix || AllModifiers(pair.Key) || AllModifiers(action))
                {
                    conflict = pair.Key;
                    return "Already used by " + pair.Key;
                }
            }
            return null;
        }

        void DrawShortcutGuide(Rect r)
        {
            if (Event.current.type != EventType.Repaint) return;
            float x = r.x, y = r.y + 59;
            void Row(string keys, string label)
            {
                Box(new Rect(x, y + 31, 514, 1), Line);
                int size = 15;
                while (size > 10 && Ink.ButtonTextWidth(keys, size) > 187) size--;
                Label(new Rect(x, y, 188, 32), keys, size, Cyan, TextAnchor.MiddleLeft, true);
                Label(new Rect(x + 204, y, 310, 32), label, 15, White);
                y += 33;
            }
            void Heading(string title)
            {
                Label(new Rect(x, y, 510, 30), title, 14, Gold, TextAnchor.MiddleLeft, true);
                y += 32;
            }
            string TabKey(HudTab tab) => DeckTabKey(tab);
            string Grid(int start) => SlotKey(start) + "   " + SlotKey(start + 1) + "   " + SlotKey(start + 2) + "   " + SlotKey(start + 3) + "   " + SlotKey(start + 4);
            void CatalogRows()
            {
                Row("Select a builder", "Open Build at its highest available tier");
                Row(TabKey(HudTab.Equipment) + "   /   1–4", "Open Build, filter by tier if unassigned");
                Row(BindingLabel("Previous catalog page", KeyCode.PageUp) + "   /   " + BindingLabel("Next catalog page", KeyCode.PageDown),
                    "Previous or next page, or scroll the grid");
            }
            if (DirectKeys)
            {
                string Order(ActionKind kind)
                {
                    foreach (var entry in fieldTools)
                        if (entry.Action == kind) return BindingLabel(entry.Name, entry.Direct);
                    foreach (var utility in deckUtilities)
                        if (utility.Action == kind) return BindingLabel(utility.Name, utility.Direct);
                    return "";
                }
                string Trio(ActionKind a, ActionKind b, ActionKind c) => Order(a) + "    " + Order(b) + "    " + Order(c);
                Heading("SELECTION");
                Row(QuickKey(QuickPick.Commander) == "`" ? "Backtick" : QuickKey(QuickPick.Commander), "Focus commander");
                Row(QuickKey(QuickPick.Engineer) + "   /   Shift+" + QuickKey(QuickPick.Engineer), "Next idle engineer, all idle engineers");
                Row(QuickKey(QuickPick.Factory) + "   /   Shift+" + QuickKey(QuickPick.Factory), "Cycle factory types, all idle factories");
                Row(QuickKey(QuickPick.Army) + "   /   Shift+" + QuickKey(QuickPick.Army), "Army, army on screen");
                Row("Ctrl + number", "Save group. Double-tap to center.");
                Row("Number   /   Shift + number", "Recall group, add group to selection");
                Heading("BUILD AND PRODUCTION");
                Row(Grid(0), "First five plans on this page");
                Row(Grid(5), "Next five plans on this page");
                Row("Shift + key", "Queue five at each compatible factory");
                Row("Ctrl + key   /   Ctrl + Shift + key", "Remove one or five matching units");
                Row(Trio(ActionKind.Rally, ActionKind.Repeat, ActionKind.Pause), "Set rally, repeat queue, pause work");
                CatalogRows();
                Row(TabKey(HudTab.Basics) + "   /   " + TabKey(HudTab.Orders) + "   /   " + TabKey(HudTab.Queue), "Main grid, actions, queue");
                x = r.x + 546;
                y = r.y + 59;
                Heading("FIELD ORDERS");
                Row(Trio(ActionKind.Advance, ActionKind.Stop, ActionKind.Attack), "Attack-move, stop, attack a target");
                Row(Trio(ActionKind.Move, ActionKind.Patrol, ActionKind.Guard), "Move, patrol, guard");
                Row(Trio(ActionKind.Ground, ActionKind.Coordinate, ActionKind.Formation), "Ground fire, coordinate, formation");
                Row(Order(ActionKind.Ping) + "   /   Shift+" + Order(ActionKind.Ping), "Ping, write a team note");
                Row(Order(ActionKind.Stance) + "   /   " + Order(ActionKind.Priority), "Troop stance, priority picker");
                Row("Alt + order   (Mac Option)", "Use field orders over a build grid");
                Row(Trio(ActionKind.Assist, ActionKind.Repair, ActionKind.AreaReclaim), "Assist, repair, area reclaim");
                Row(Trio(ActionKind.Load, ActionKind.Unload, ActionKind.Ferry), "Load, unload, ferry");
                Row("Right-click   /   Shift + click", "Context order, append to route");
                Row(TabKey(HudTab.Equipment) + "   /   " + TabKey(HudTab.Templates), "Build and upgrades, templates");
                Heading("CAMERA AND MATCH");
                Row("Map beside Actions", "Drag to pan. Right-click to move units.");
                Row("Space + " + BindingLabel("Pan north", KeyCode.W) + BindingLabel("Pan west", KeyCode.A) +
                    BindingLabel("Pan south", KeyCode.S) + BindingLabel("Pan east", KeyCode.D), "Pan, or use arrows or middle drag");
                Row("Space + " + BindingLabel("Orbit left", KeyCode.Q) + " " + BindingLabel("Orbit right", KeyCode.E) + "   /   Wheel", "Rotate, zoom to cursor");
                Row(BindingLabel("Toggle split view", SplitKey) + "   /   Shift+" + BindingLabel("Toggle split view", SplitKey), "Split view, use a second display");
                Row("P   /   Return   /   Esc", "Pause, chat, cancel or go back");
                return;
            }
            Heading("BUILD AND PRODUCTION  /  ALT IS OPTION ON MAC");
            Row("Alt + " + Grid(0), "First five plans on this page");
            Row("Alt + " + Grid(5), "Next five plans on this page");
            Row("Shift + key or click", "Queue five units at each factory");
            Row("Right-click unit tile", "Remove the last matching unit");
            Row(ActionKey(ActionKind.Repeat) + "  /  " + ActionKey(ActionKind.Pause) + "  /  " + ActionKey(ActionKind.Rally), "Repeat queue, pause work, set rally");
            Row("Ctrl + right-click", "Build directly on a deposit");
            Heading("PANELS");
            CatalogRows();
            Row(TabKey(HudTab.Basics), "Main actions");
            Row(TabKey(HudTab.Orders) + "  /  " + TabKey(HudTab.Equipment), "Actions, Build and upgrades");
            Row(TabKey(HudTab.Queue) + "  /  " + TabKey(HudTab.Templates), "Queue, templates");
            Row("Alt+" + BindingLabel("Map layers", KeyCode.M) + "  /  Alt+" + BindingLabel("Selection filters", KeyCode.N), "Map layers, selection filters");
            Row("Slash  /  Esc", "Unit guide, cancel or open menu");
            x = r.x + 546;
            y = r.y + 59;
            Heading("SELECTION AND ORDERS");
            Row("Ctrl/Cmd + 1–0", "Save group. Double-tap to center.");
            Row("1–0  /  Shift + 1–0", "Recall a group, add to selection");
            Row(BindingLabel("Select idle engineers", KeyCode.F2) + "  /  " + BindingLabel("Select idle factories", KeyCode.F3) +
                "  /  " + BindingLabel("Select commander", KeyCode.F4), "Idle engineers, idle factories, commander");
            Row("Right-click  /  Shift", "Context order, append to route");
            Row(ActionKey(ActionKind.Attack) + "  /  " + ActionKey(ActionKind.Advance) + "  /  " + ActionKey(ActionKind.Stop), "Attack, attack-move, stop");
            Row(ActionKey(ActionKind.Assist) + "  /  " + ActionKey(ActionKind.Repair) + "  /  " + ActionKey(ActionKind.AreaReclaim), "Assist, repair, area reclaim");
            Row(ActionKey(ActionKind.Stance) + "  /  " + ActionKey(ActionKind.Priority), "Cycle stance, choose targeting priority");
            if (cloakAvailable)
                Row(ActionKey(ActionKind.Dive) + "  /  " + ActionKey(ActionKind.Cloak), "Dive or surface, toggle cloak");
            else
                Row(ActionKey(ActionKind.Dive), "Dive or surface");
            Heading("CAMERA AND MATCH");
            Row("Map beside Actions", "Drag to pan. Right-click to move units.");
            Row("Wheel  /  Middle drag", "Zoom to cursor, drag the map");
            Row(BindingLabel("Pan north", KeyCode.W) + BindingLabel("Pan west", KeyCode.A) + BindingLabel("Pan south", KeyCode.S) +
                BindingLabel("Pan east", KeyCode.D) + "  /  " + BindingLabel("Orbit left", KeyCode.Q) + " " + BindingLabel("Orbit right", KeyCode.E) +
                "  /  " + BindingLabel("Tilt down", KeyCode.LeftBracket) + " " + BindingLabel("Tilt up", KeyCode.RightBracket), "Pan, rotate, tilt");
            string split = BindingLabel("Toggle split view", KeyCode.Tab);
            Row(split + "  /  Shift + " + split, "Split view, use a second display");
            Row("Space  /  + −  /  Return", "Pause, change speed, team chat");
        }

        void ChooseLayout(bool direct, bool hot = false)
        {
            if (direct == DirectKeys && Hot == hot) return;
            Hot = hot;
            PlayerPrefs.SetInt("hotLayout", hot ? 1 : 0);
            SetKeyLayout(direct);
            PlayerPrefs.SetInt("directKeys", direct ? 1 : 0);
            PlayerPrefs.Save();
            Mods.Style(this);
        }

        static readonly string[] bindingSections = { "Combat", "Production", "Selection", "Camera", "Panels" };
        int bindingSection;
        string swapWith, bindingFeedback = "";

        static int BindingSection(string name)
        {
            foreach (var order in fieldTools) if (order.Name == name) return 0;
            foreach (var utility in deckUtilities)
                if (utility.Name == name) return utility.Action is ActionKind.Rally or ActionKind.Pause or ActionKind.Repeat ? 1 : 0;
            foreach (var slot in deckSlots) if (slot.Name == name) return 1;
            foreach (var build in hotBuildTools) if (build.Name == name) return 1;
            foreach (var pick in quickPickKeys) if (pick.Name == name) return 2;
            if (name.StartsWith("Select ", StringComparison.Ordinal) || name.StartsWith("Control group ", StringComparison.Ordinal) ||
                name == "Cycle selected categories") return 2;
            if (name.StartsWith("Camera ", StringComparison.Ordinal) || name.StartsWith("Pan ", StringComparison.Ordinal) ||
                name.StartsWith("Orbit ", StringComparison.Ordinal) || name.StartsWith("Tilt ", StringComparison.Ordinal) ||
                name.StartsWith("Toggle ", StringComparison.Ordinal) || name == "Frame battlefield") return 3;
            if (name == "Rotate template" || name == "Distribute engineers") return 1;
            return 4;
        }

        void ChangeBinding(KeyCode key)
        {
            if (rebind == null || key == KeyCode.None) return;
            if (key == KeyCode.Escape)
            {
                rebind = swapWith = null;
                bindingFeedback = "";
                return;
            }
            string error = BindingConflict(rebind, key, null, out var other);
            if (error != null)
            {
                if (other == null || BindingConflict(rebind, key, other, out _) != null ||
                    BindingConflict(other, Keys[rebind], rebind, out _) != null)
                {
                    swapWith = null;
                    bindingFeedback = error;
                    return;
                }
                if (swapWith != other)
                {
                    swapWith = other;
                    bindingFeedback = "Press " + ShortKey(key) + " again to swap with " + other;
                    return;
                }
                Bind(other, Keys[rebind]);
            }
            Bind(rebind, key);
            PlayerPrefs.Save();
            rebind = swapWith = null;
            bindingFeedback = "";
        }

        void DrawBindings(Rect r)
        {
            if (Button(new Rect(r.x, r.y, 180, 38), "Shortcuts", guidePage == 0)) { guidePage = 0; rebind = null; }
            if (Button(new Rect(r.x + 190, r.y, 180, 38), "Key bindings", guidePage == 1)) guidePage = 1;
            if (Button(new Rect(r.x + 380, r.y, 174, 38), showKeyLabels ? "Key labels on" : "Key labels off",
                showKeyLabels, "Show or hide shortcut badges on the command deck"))
            {
                showKeyLabels = !showKeyLabels;
                PlayerPrefs.SetInt("showKeyLabels", showKeyLabels ? 1 : 0);
                PlayerPrefs.Save();
            }
            if (Button(new Rect(r.x + 690, r.y, 116, 38), "Hotbuild", Hot)) ChooseLayout(true,true);
            if (Button(new Rect(r.x + 814, r.y, 118, 38), "Direct", DirectKeys && !Hot, "Single-key command grid")) ChooseLayout(true);
            if (Button(new Rect(r.x + 942, r.y, 118, 38), "Classic", !DirectKeys, "WASD camera and Alt grid")) ChooseLayout(false);
            if (Hot) { HotGuide(r); return; }
            if (guidePage == 0) { DrawShortcutGuide(r); return; }
            Label(new Rect(r.x + 568, r.y, 167, 38), "Click a key to edit", 14, Muted);
            var ev = Event.current;
            if (rebind != null && ev.type == EventType.KeyDown && ev.keyCode != KeyCode.None)
            {
                ChangeBinding(ev.keyCode);
                ev.Use();
            }
            for (int i = 0; i < bindingSections.Length; i++)
            {
                if (!Button(new Rect(r.x + i * 213, r.y + 51, 207, 32), bindingSections[i], i == bindingSection)) continue;
                bindingSection = i;
                bindingPage = 0;
                ChangeBinding(KeyCode.Escape);
            }
            string Title(string name)
            {
                if (name == "Orders panel") return "Actions panel";
                for (int i = 0; i < deckSlots.Length; i++)
                    if (name == deckSlots[i].Name) return "Grid slot " + (i + 1).ToString("00");
                foreach (var build in hotBuildTools)
                    if (name == build.Name) return "Build " + build.Role.ToString().ToLowerInvariant();
                return name;
            }
            var names = new List<string>();
            foreach (string action in Keys.Keys)
                if (BindingSection(action) == bindingSection) names.Add(action);
            names.Sort((a, b) => string.CompareOrdinal(Title(a), Title(b)));
            int pages = Mathf.Max(1, (names.Count + 23) / 24);
            bindingPage = Mathf.Clamp(bindingPage, 0, pages - 1);
            for (int i = bindingPage * 24; i < Mathf.Min(names.Count, (bindingPage + 1) * 24); i++)
            {
                string name = names[i];
                float x = r.x + i % 24 / 12 * 542, y = r.y + 94 + i % 12 * 39;
                Label(new Rect(x, y, 335, 40), Title(name), 16, White);
                string binding = BindingPrefix(name) + ShortKey(Keys[name]);
                if (Button(new Rect(x + 337, y + 3, 175, 34), rebind == name ? "Press a key" : binding, rebind == name))
                {
                    swapWith = null;
                    bindingFeedback = "";
                    rebind = name;
                }
            }
            if (Button(new Rect(r.x, r.yMax - 45, 165, 38), "Reset layout"))
            {
                foreach (string name in Keys.Keys) PlayerPrefs.DeleteKey(KeyPreference(name));
                SetKeyLayout(DirectKeys);
                PlayerPrefs.Save();
                Mods.Style(this);
            }
            if (rebind != null)
                Label(new Rect(r.x + 178, r.yMax - 45, 500, 38), bindingFeedback.Length == 0 ? "Esc cancels" : bindingFeedback, 14, Gold);
            if (pages == 1) return;
            Label(new Rect(r.xMax - 385, r.yMax - 45, 110, 38), "Page " + (bindingPage + 1) + " / " + pages, 15, Muted);
            if (Button(new Rect(r.xMax - 250, r.yMax - 45, 120, 38), "Previous")) { rebind = null; bindingPage = (bindingPage + pages - 1) % pages; }
            if (Button(new Rect(r.xMax - 120, r.yMax - 45, 120, 38), "Next")) { rebind = null; bindingPage = (bindingPage + 1) % pages; }
        }

        enum BattleMetric { Army, Built, Mass, Energy, Kills, Lost, Reclaim, Damage }
        static readonly string[] metricNames = { "Army", "Built", "Mass / s", "Energy / s", "Kills", "Losses", "Reclaim", "Damage" };

        static float Measure(Snapshot s, BattleMetric metric) => metric switch
        {
            BattleMetric.Army => s.Count,
            BattleMetric.Built => s.Built,
            BattleMetric.Mass => s.Mass,
            BattleMetric.Energy => s.Energy,
            BattleMetric.Kills => s.Kills,
            BattleMetric.Lost => s.Lost,
            BattleMetric.Reclaim => s.Reclaim,
            BattleMetric.Damage => s.Damage,
            _ => 0
        };

        bool CanInspectReport(int seat) => Observing || W.Winner != -1 || W.Allies(Local, seat);

        IEnumerable<Snapshot> ReportSamples()
        {
            foreach (var sample in tape.Samples)
                if (sample.Tick <= W.Tick && CanInspectReport(sample.Seat))
                    yield return sample;
        }

        void DrawAnalysis(Rect r)
        {
            string heading = W.Winner == -1 ? "Battle report" : W.Winner == -2 ? "Draw" : "Team " + (W.Winner + 1) + " wins";
            Label(new Rect(r.x, r.y, 277, 44), heading, 30, White, TextAnchor.MiddleLeft, true);
            for (int i = 0; i < metricNames.Length; i++)
                if (Button(new Rect(r.x + 276 + i * 98, r.y + 4, 94, 34), metricNames[i], chartMode == i, "", 13))
                    chartMode = i;
            BattleMetric metric = (BattleMetric)chartMode;
            var chart = new Rect(r.x, r.y + 60, r.width, 172);
            Box(chart, Navy);
            float max = 1;
            foreach (var sample in ReportSamples()) max = Mathf.Max(max, Measure(sample, metric));
            for (int i = 1; i < 4; i++) Box(new Rect(chart.x, chart.y + i * 43, chart.width, 1), Line);
            Vector2[] last = new Vector2[W.Players.Length];
            foreach (var s in ReportSamples())
            {
                var point = new Vector2(chart.x + chart.width * s.Tick / Mathf.Max(1, W.Tick), chart.yMax - 5 - 153 * Measure(s, metric) / max);
                if (last[s.Seat] != Vector2.zero) LineTo(last[s.Seat], point, Team(s.Seat), 2);
                last[s.Seat] = point;
            }
            Label(new Rect(chart.x + 8, chart.y + 2, 200, 20), max.ToString("N0"), 13, White);
            Label(new Rect(chart.xMax - 135, chart.yMax - 25, 125, 20), Clock(Elapsed), 13, White, TextAnchor.MiddleRight);
            string[] headers = { "COMMANDER", "ARMY", "MASS / S", "ENERGY / S", "RECLAIM", "KILLS", "LOSSES", "DAMAGE" };
            for (int col = 0; col < 8; col++)
                Label(new Rect(r.x + (col == 0 ? 0 : 115 + col * 117), r.y + 242, 117, 22), headers[col], 12, Muted, TextAnchor.MiddleLeft, true);
            int row = 0;
            foreach (var p in W.Players)
            {
                if (!CanInspectReport(p.Id)) continue;
                string[] data = {p.Seat.Name, p.Count.ToString(), p.MassRate.ToString("N1"), p.EnergyRate.ToString("N0"), p.Reclaimed.ToString("N0"), p.Kills.ToString(), p.Lost.ToString(), p.Damage.ToString("N0")};
                for (int col = 0; col < 8; col++)
                    Label(new Rect(r.x + (col == 0 ? 0 : 115 + col * 117), r.y + 269 + 22 * row, col == 0 ? 222 : 116, 22), data[col], 15, col == 0 ? Team(p.Id) : White);
                row++;
            }
        }

        Rect ObserverBar => new Rect(Width - 524, 74, 508, 34);
        bool OverObserverBar(Vector2 point) => Observing && !BroadcastView && ObserverBar.Contains(point);
        bool OverBroadcast(Vector2 point) => point.y < 96;

        string ObserverClock() => Replay ? Clock(Elapsed) + " / " + Clock(tape.Duration * World.Dt) : Clock(Elapsed);

        void DrawObserverButtons(Rect bar, bool compact)
        {
            string perspective = Viewer >= 0 ? W.Players[Viewer].Seat.Name : "All vision";
            if (Button(new Rect(bar.x, bar.y, 192, bar.height), perspective + "   >", false, "Cycle tracked pilot and use their perspective", 14))
                UseObserverPerspective(Viewer < 0 ? observerSeat : (Viewer + 1) % W.Players.Length);
            if (Button(new Rect(bar.x + 197, bar.y, 98, bar.height), Viewer >= 0 ? "Fog on" : "Fog off", Viewer >= 0, "Toggle the viewed pilot's fog of war", 13))
                ToggleObserverFog();
            if (Connected && Button(new Rect(bar.x + 300, bar.y, 94, bar.height), observerCatchUp ? "Catch up" : "Delayed",
                observerCatchUp, "Toggle automatic catch-up when live frames are buffered", 13))
                observerCatchUp = !observerCatchUp;
            if (Button(new Rect(bar.x + 399, bar.y, 109, bar.height), compact ? "Full HUD" : "Broadcast", compact,
                compact ? "Restore the full observation and inspection interface" : "Show a compact scoreboard and open the battlefield view", 13))
            {
                broadcasting = !broadcasting;
                DismissHudDrawer();
            }
        }

        struct BroadcastTeam
        {
            public int Team, FocusSeat, Pilots, Active, Units, Kills;
        }

        List<BroadcastTeam> BroadcastStandings()
        {
            var teams = new SortedDictionary<int, BroadcastTeam>();
            foreach (Player p in W.Players)
            {
                int id = p.Seat.Team;
                if (!teams.TryGetValue(id, out var team))
                    team = new BroadcastTeam { Team = id, FocusSeat = p.Id };
                if (!p.Out && W.Players[team.FocusSeat].Out) team.FocusSeat = p.Id;
                team.Pilots++;
                if (!p.Out) team.Active++;
                team.Units += p.Count;
                team.Kills += p.Kills;
                teams[id] = team;
            }
            return new List<BroadcastTeam>(teams.Values);
        }

        void DrawBroadcast()
        {
            Box(new Rect(0, 0, Width, 96), Fade(Navy, .92f));
            Box(new Rect(0, 95, Width, 1), Line);
            string status = Replay ? "REPLAY" : Connected ? "LIVE" : "OBSERVER";
            Label(new Rect(16, 4, 247, 17), W.MapName, 14, Cyan, TextAnchor.MiddleLeft, true);
            Label(new Rect(16, 21, 247, 15), status + "   •   " + ObserverClock(), 12, Muted);
            if (Button(new Rect(268, 5, 34, 31), "−", false, "Decrease playback speed", 15)) ChangeSpeed(Speed * .5f);
            bool finished = W.Winner != -1 || Replay && W.Tick >= tape.Duration;
            if (Button(new Rect(307, 5, 100, 31), finished ? "Finished" : Paused ? "Resume" : Speed.ToString("0.##") + "×  Pause",
                Paused, "Enter or exit playback pause", 13) && !finished)
                ChangeSpeed(Paused ? Speed : 0);
            if (Button(new Rect(412, 5, 34, 31), "+", false, "Increase playback speed", 15)) ChangeSpeed(Speed * 2);
            if (Button(new Rect(451, 5, 81, 31), "Analysis", false, "View the battle report", 13)) ServicePanel(5);
            if (Button(new Rect(537, 5, 72, 31), "Menu", false, "Open commands and settings", 13)) SystemPanel();
            DrawObserverButtons(new Rect(Width - 524, 5, 508, 31), true);

            List<BroadcastTeam> teams = BroadcastStandings();
            const int pageSize = 4;
            int pages = Mathf.Max(1, (teams.Count + pageSize - 1) / pageSize);
            broadcastPage = Mathf.Clamp(broadcastPage, 0, pages - 1);
            int count = Mathf.Min(teams.Count - broadcastPage * pageSize, pageSize);
            float span = (Width - 32 - (pages > 1 ? 66 : 0)) / Mathf.Max(1, count);
            for (int i = 0; i < count; i++)
            {
                var team = teams[broadcastPage * pageSize + i];
                var rect = new Rect(16 + span * i, 43, span - 6, 43);
                string name = team.Pilots == 1 ? W.Players[team.FocusSeat].Seat.Name : "Team " + (team.Team + 1);
                string totals = $"   ·   {team.Units:N0} unit{(team.Units == 1 ? "" : "s")}   ·   {team.Kills:N0} kill{(team.Kills == 1 ? "" : "s")}";
                if (team.Pilots > 1 && rect.width >= 400) totals += $"   ·   {team.Active}/{team.Pilots} pilots";
                if (W.Winner == team.Team) totals += "   ·   Winner";
                string record = HudFit(name, Mathf.Max(58, rect.width - 36 - Ink.ButtonTextWidth(totals, 14)), 14) + totals;
                if (Button(rect, record, Viewer == team.FocusSeat, "View and focus a commander from this team", 14))
                    UseObserverPerspective(team.FocusSeat, focus: true);
                Box(new Rect(rect.x, rect.y, 3, rect.height), Team(team.FocusSeat));
            }
            if (pages > 1 && Button(new Rect(Width - 76, 43, 60, 43), (broadcastPage + 1) + "/" + pages + " >", false, "Next teams", 13))
                broadcastPage = (broadcastPage + 1) % pages;
        }

        void DrawMessages()
        {
            if (BroadcastView)
            {
                DrawBroadcast();
                return;
            }
            float noticeX = HudCorner.xMax + 9;
            float noticeTop = chartSecondary == null ? 76 : 108;
            float noticeWidth = Width - noticeX - (Observing ? 536 : InLesson ? 376 : 16);
            int row = 0;
            if (!string.IsNullOrWhiteSpace(W.ObjectiveText))
            {
                var objective = new Rect(noticeX, noticeTop, Mathf.Min(790, noticeWidth), 32);
                Box(objective, Fade(Navy, .88f));
                Label(new Rect(objective.x + 10, objective.y, objective.width - 20, 32), W.ObjectiveText + (W.ObjectiveSeconds > 0 ? "   " + Clock(W.ObjectiveSeconds) : ""), 14, Gold, TextAnchor.MiddleLeft, true);
                row++;
            }
            for (int i = W.Notices.Count - 1; i >= 0 && row < 5; i--)
            {
                var n = W.Notices[i];
                if (n.Tick + 78 < W.Tick || !W.CanReadNotice(n, Viewer)) continue;
                if (string.IsNullOrWhiteSpace(n.Text)) continue;
                var rect = new Rect(noticeX, noticeTop + 35 * row++, Mathf.Min(520, noticeWidth), 30);
                Box(rect, Fade(Navy, .78f));
                Label(new Rect(rect.x + 10, rect.y, rect.width - 18, 30), n.Text, 14, n.Ping ? Gold : White);
            }
            if (Observing) DrawObserverButtons(ObserverBar, false);
            if (!chatOpen) return;
            var e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Return && !askFocus)
            {
                if (chat.Trim().Length > 0)
                {
                    if (mapNote.HasValue)
                        Send(new Command { Kind = ActionKind.Ping, Pos = mapNote.Value, Text = chat.Trim(), Value = 1 });
                    else Send(new Command { Kind = ActionKind.Chat, Text = W.Players[Local].Seat.Name + "  /  " + chat });
                }
                chat = "";
                chatOpen = false;
                e.Use();
                return;
            }
            var hint = new Rect(18, Height - 302, 510, 31);
            Box(hint, Navy);
            Label(new Rect(30, hint.y, 490, 31), mapNote.HasValue ? "Map note for allies   •   Return to pin for 60 seconds   •   Esc to cancel"
                : "Team chat   •   Return to send   •   Esc to cancel", 14, Cyan);
            GUI.SetNextControlName("Team chat");
            chat = InputBox(new Rect(18, Height - 271, 510, 38), chat, mapNote.HasValue ? 40 : 180);
            if (askFocus && e.type == EventType.Repaint) { GUI.FocusControl("Team chat"); askFocus = false; }
        }
    }
}
