using System;
using System.IO;
using UnityEngine;
using Process = System.Diagnostics.Process;
using ProcessStartInfo = System.Diagnostics.ProcessStartInfo;

namespace Tide
{
    public partial class Game
    {
        string onlineRoomName = "", onlineRoomCode = "", onlineOverviewError = "";
        bool onlineOpenRival = true, onlineShowRatings, onlineOverviewBusy, onlineStartingServer;
        int onlineDirectoryPage;
        OnlineRoomSummary[] onlineDirectory = Array.Empty<OnlineRoomSummary>();
        OnlineRank[] onlineLadder = Array.Empty<OnlineRank>();
        double onlineOverviewAt, onlineLaunchCheckAt, onlineLaunchDeadline;

        public void DrawOnline(Rect r)
        {
            GUI.BeginGroup(r);
            const float margin = 12, gap = 16;
            float x = margin, y = 12;
            float left = Mathf.Min(360, r.width * .38f);
            float rightX = x + left + gap;
            float right = r.width - rightX - margin;

            Ink.Box(new Rect(x, y, r.width - 2 * margin, 46), Ink.Fade(Ink.Cyan, .075f));
            Ink.Box(new Rect(x, y, 3, 46), Ink.Cyan);
            Ink.Label(new Rect(x + 13, y + 1, 80, 44), Connected ? "LINKED" : "RELAY", 12, Ink.Cyan, bold: true);
            Ink.Label(new Rect(x + 89, y + 1, r.width - 2 * margin - 102, 44), onlineStatus, 15, Ink.White);
            y += 58;

            var leftPanel = new Rect(x, y, left, r.height - y - margin);
            var rightPanel = new Rect(rightX, y, right, r.height - y - margin);
            Ink.Box(leftPanel, Ink.Fade(Ink.Navy, .82f));
            Ink.Box(rightPanel, Ink.Fade(Ink.Navy, .82f));
            Ink.Border(leftPanel, Ink.Line);
            Ink.Border(rightPanel, Ink.Line);

            if (onlineRoom != null) OnlineDrawRoom(leftPanel);
            else OnlineDrawEntry(leftPanel);
            OnlineDrawDirectory(rightPanel);
            GUI.EndGroup();
        }

        void OnlineDrawEntry(Rect box)
        {
            float x = box.x + 13, y = box.y + 12, w = box.width - 26;
            bool idle = !onlineControlBusy && onlineQueue.Length == 0 && !onlineStartingServer;
            Ink.Label(new Rect(x, y, w, 24), "RELAY CONNECTION", 14, Ink.White, bold: true);
            y += 30;
            Hub.Url = OnlineInput(x, ref y, w, "SERVER ADDRESS", Hub.Url, 150, idle);
            Hub.Name = OnlineInput(x, ref y, w, "CALLSIGN", Hub.Name, 24, idle);

            bool hasPublic = Hub.PublicUrl.Length > 0;
            float relayWidth = hasPublic ? (w - 6) / 2 : w;
            if (hasPublic && OnlineButton(new Rect(x, y, relayWidth, 30), "Public relay", idle,
                "Use the shared Tidelock server", Hub.Url == Hub.PublicUrl))
            {
                Hub.Url = Hub.PublicUrl;
                Hub.SaveSettings();
                onlineStatus = "Using the public relay.";
                OnlineRefresh();
            }
            if (OnlineButton(new Rect(box.xMax - 13 - relayWidth, y, relayWidth, 30), onlineStartingServer ? "Starting relay…" : "Start local relay", idle,
                "Launch the included Python service on this computer")) OnlineStartLocalServer();
            y += 39;

            Ink.Box(new Rect(x, y, w, 1), Ink.Line);
            y += 8;
            if (onlineQueue.Length != 0)
            {
                Ink.Label(new Rect(x, y, w, 24), "RANKED MATCHMAKING", 14, Ink.White, bold: true);
                y += 32;
                Ink.Label(new Rect(x, y, w, 25), onlineQueue == "duel" ? "Duel   ·   1v1" : "Team   ·   2v2", 15, Ink.Cyan);
                y += 36;
                if (OnlineButton(new Rect(x, y, w, 32), "Leave queue", !onlineControlBusy)) Disconnect();
                return;
            }

            Ink.Label(new Rect(x, y, w, 24), "CUSTOM OPERATION", 14, Ink.White, bold: true);
            y += 26;
            onlineRoomName = OnlineInput(x, ref y, w, "ROOM TITLE", onlineRoomName, 40, idle);
            bool rivalSetting = OnlineRivalSetting(Options.Mode);
            bool openRival = rivalSetting && onlineOpenRival;
            if (OnlineButton(new Rect(x, y, w, 25), openRival ? "Rival seat open" : "Configured seats only", idle && rivalSetting,
                "With a single human configured, open the first opposing AI seat to a second pilot", openRival))
                onlineOpenRival = !onlineOpenRival;
            y += 30;
            if (OnlineButton(new Rect(x, y, w, 30), "Host with Match Setup", idle, "Host with your current map, factions, rules and enabled mods"))
                OnlineCreate(onlineRoomName, onlineOpenRival);
            y += 37;
            onlineRoomCode = OnlineInput(x, ref y, w, "ROOM CODE", onlineRoomCode, 24, idle);
            float half = (w - 6) * .5f;
            if (OnlineButton(new Rect(x, y, half, 28), "Join by code", idle)) OnlineEnter(onlineRoomCode, false);
            if (OnlineButton(new Rect(x + half + 6, y, half, 28), "Observe", idle)) OnlineEnter(onlineRoomCode, true);
            y += 39;

            Ink.Box(new Rect(x, y, w, 1), Ink.Line);
            y += 6;
            Ink.Label(new Rect(x, y, w, 24), "RANKED MATCHMAKING", 14, Ink.White, bold: true);
            y += 28;
            if (OnlineButton(new Rect(x, y, half, 30), "Duel   1v1", idle)) OnlineJoinQueue("duel");
            if (OnlineButton(new Rect(x + half + 6, y, half, 30), "Team   2v2", idle)) OnlineJoinQueue("team");
        }

        void OnlineDrawRoom(Rect box)
        {
            var room = onlineRoom;
            float x = box.x + 13, y = box.y + 12, w = box.width - 26;
            Ink.Label(new Rect(x, y, w - 108, 24), OnlineModeLabel(room.Mode).ToUpperInvariant(), 13, Ink.Cyan, bold: true);
            if (room.Rating > 0)
                Ink.Label(new Rect(x + w - 108, y, 108, 24), $"{room.Rating:N0} Elo", 13, Ink.Gold, TextAnchor.MiddleRight);
            y += 25;
            Ink.Label(new Rect(x, y, w, 35), room.Name, 21, Ink.White, bold: true);
            y += 42;
            if (Ink.Button(new Rect(x, y, w, 32), $"Copy room code   {room.Room}", false, "Copy this code to invite pilots and observers", 13))
            {
                GUIUtility.systemCopyBuffer = room.Room;
                onlineStatus = "Room code copied.";
            }
            y += 46;
            Ink.Label(new Rect(x, y, w, 24), $"PILOTS   {room.Players} / {room.Capacity}      OBSERVERS   {room.Observers}", 12, Ink.Muted, bold: true);
            y += 27;
            var members = room.Members ?? Array.Empty<OnlineMember>();
            float memberWidth = members.Length > 8 ? (w - 5) * .5f : w;
            int rows = Mathf.Min(members.Length, 8);
            for (int i = 0; i < Mathf.Min(members.Length, 16); i++)
            {
                var member = members[i];
                if (member == null) continue;
                float mx = x + (i / 8) * (memberWidth + 5);
                float my = y + (i % 8) * 28;
                Ink.Box(new Rect(mx, my, memberWidth, 23), Ink.Fade(Ink.Panel, .83f));
                Ink.Label(new Rect(mx + 6, my, 24, 23), (member.Seat + 1).ToString("00"), 11, Ink.Muted);
                Ink.Label(new Rect(mx + 30, my, memberWidth - 36, 23), member.Name, 13,
                    member.Seat == room.Local ? Ink.Cyan : Ink.White);
            }
            y += rows * 28 + 10;
            if (room.Setup != null)
            {
                string setup = $"{ChartPreset.Title(room.Setup.Map)}   /   {room.Setup.Km} km   /   {room.Setup.Mode}";
                Ink.Label(new Rect(x, y, w, 27), setup, 13, Ink.Muted);
                if (room.Setup.Map != MapKind.Custom)
                {
                    var generation = ChartPreset.SettingsFor(room.Setup);
                    y += 22;
                    Ink.Label(new Rect(x, y, w, 24),
                        $"{generation.Terrain}  /  {generation.Biome}  /  Seed {room.Setup.Seed}", 12, Ink.Muted);
                }
            }
            y += 35;
            if (room.Host && room.State == "lobby")
            {
                if (OnlineButton(new Rect(x, y, w, 33), "Launch operation", !onlineControlBusy)) OnlineLaunchRoom();
                y += 35;
                Ink.Label(new Rect(x, y, w, 23), "Unfilled human seats deploy as AI.", 12, Ink.Muted);
            }
            if (Ink.Button(new Rect(x, box.yMax - 46, w, 32), Connected ? "Leave online match" : "Leave room"))
            {
                if (Connected) Home();
                else Disconnect();
            }
        }

        void OnlineDrawDirectory(Rect box)
        {
            float x = box.x + 13, y = box.y + 12, w = box.width - 26;
            if (Ink.Button(new Rect(x, y, 98, 30), "Rooms", !onlineShowRatings))
            {
                onlineShowRatings = false;
                onlineDirectoryPage = 0;
            }
            if (Ink.Button(new Rect(x + 104, y, 98, 30), "Ladder", onlineShowRatings))
            {
                onlineShowRatings = true;
                onlineDirectoryPage = 0;
            }
            if (OnlineButton(new Rect(x + w - 92, y, 92, 30), "Refresh", !onlineOverviewBusy)) OnlineRefresh();
            if (Event.current.type == EventType.Repaint && !onlineOverviewBusy && OnlineNow >= onlineOverviewAt) OnlineRefresh();
            y += 42;
            if (onlineOverviewError.Length != 0)
            {
                Ink.Label(new Rect(x, y, w, 26), onlineOverviewError, 13, Ink.Red);
                y += 31;
            }

            bool joinable = !Connected && onlineRoom == null && !onlineControlBusy && onlineQueue.Length == 0;
            int pageSize = Mathf.Max(1, Mathf.FloorToInt((box.yMax - y - 78) / 44));
            int itemCount = onlineShowRatings ? onlineLadder.Length : onlineDirectory.Length;
            int lastPage = Mathf.Max(0, (itemCount - 1) / pageSize);
            onlineDirectoryPage = Mathf.Clamp(onlineDirectoryPage, 0, lastPage);
            if (itemCount == 0)
            {
                string empty = onlineOverviewBusy ? "Reading relay directory…" : onlineShowRatings ? "This relay has no rated pilots yet." : "No discoverable rooms on this relay.";
                Ink.Label(new Rect(x, y + 10, w, 36), empty, 15, Ink.Muted, TextAnchor.MiddleCenter);
                if (!onlineShowRatings && !onlineOverviewBusy)
                    Ink.Label(new Rect(x, y + 47, w, 27), "Host an operation or connect to another relay.", 13, Ink.Muted, TextAnchor.MiddleCenter);
            }
            else
            {
                Ink.Label(new Rect(x + 8, y, w - 210, 24), onlineShowRatings ? "PILOT" : "OPERATION", 11, Ink.Muted, bold: true);
                if (onlineShowRatings)
                    Ink.Label(new Rect(x + w - 215, y, 200, 24), "MATCHES                ELO", 11, Ink.Muted, TextAnchor.MiddleRight, true);
                y += 28;
                int start = onlineDirectoryPage * pageSize;
                for (int i = start; i < Mathf.Min(start + pageSize, itemCount); i++, y += 44)
                {
                    Ink.Box(new Rect(x, y, w, 39), Ink.Fade(Ink.Panel, .78f));
                    if (onlineShowRatings) OnlineDrawRank(x, y, w, i);
                    else OnlineDrawBrowserRoom(x, y, w, onlineDirectory[i], joinable);
                }
            }

            float bottom = box.yMax - 43;
            if (lastPage > 0)
            {
                if (OnlineButton(new Rect(x, bottom, 77, 30), "Previous", onlineDirectoryPage > 0)) onlineDirectoryPage--;
                if (OnlineButton(new Rect(x + w - 77, bottom, 77, 30), "Next", onlineDirectoryPage < lastPage)) onlineDirectoryPage++;
                Ink.Label(new Rect(x + 80, bottom, w - 160, 30), $"{onlineDirectoryPage + 1} / {lastPage + 1}", 12, Ink.Muted, TextAnchor.MiddleCenter);
            }
            else Ink.Label(new Rect(x, bottom, w, 30), "Use a different callsign on each client.", 12, Ink.Muted, TextAnchor.MiddleCenter);
        }

        void OnlineDrawBrowserRoom(float x, float y, float w, OnlineRoomSummary room, bool joinable)
        {
            if (room == null) return;
            bool waiting = room.State == "lobby";
            string state = waiting ? "Open" : room.State == "finished" ? "Complete" : "Live";
            Ink.Box(new Rect(x, y, 2, 39), waiting ? Ink.Cyan : Ink.Gold);
            Ink.Label(new Rect(x + 9, y + 1, w - 167, 19), room.Name, 14, Ink.White, bold: true);
            string detail = $"{OnlineModeLabel(room.Mode)}   ·   {state}   ·   {room.Players}/{room.Capacity} pilots";
            Ink.Label(new Rect(x + 9, y + 19, w - 167, 17), detail, 11, Ink.Muted);
            if (OnlineButton(new Rect(x + w - 149, y + 6, 62, 27), "Join", joinable && waiting && room.Players < room.Capacity))
                OnlineEnter(room.Room, false);
            if (OnlineButton(new Rect(x + w - 81, y + 6, 74, 27), "Observe", joinable)) OnlineEnter(room.Room, true);
        }

        void OnlineDrawRank(float x, float y, float w, int i)
        {
            var pilot = onlineLadder[i];
            if (pilot == null) return;
            Ink.Label(new Rect(x + 9, y, 35, 39), (i + 1).ToString("00"), 12, Ink.Muted);
            Ink.Label(new Rect(x + 46, y, w - 237, 39), pilot.Name, 15, Ink.White, bold: true);
            Ink.Label(new Rect(x + w - 217, y, 108, 39), pilot.Matches.ToString("N0"), 14, Ink.Muted, TextAnchor.MiddleRight);
            Ink.Label(new Rect(x + w - 104, y, 88, 39), pilot.Rating.ToString("N0"), 16, Ink.Gold, TextAnchor.MiddleRight, true);
        }

        void OnlineRefresh()
        {
            string endpoint = Hub.Url;
            onlineOverviewBusy = true;
            onlineOverviewError = "";
            onlineOverviewAt = OnlineNow + 4;
            Hub.Send(endpoint, "/v1/rooms", null, json =>
            {
                onlineOverviewBusy = false;
                if (endpoint != Hub.Url) return;
                try { onlineDirectory = JsonUtility.FromJson<OnlineRooms>(json)?.Rooms ?? Array.Empty<OnlineRoomSummary>(); }
                catch (ArgumentException) { onlineOverviewError = "The relay returned an unreadable room directory."; }
            }, error =>
            {
                onlineOverviewBusy = false;
                if (endpoint != Hub.Url) return;
                onlineDirectory = Array.Empty<OnlineRoomSummary>();
                onlineOverviewError = OnlineErrorText(error);
            });
            Hub.Send(endpoint, "/v1/rankings", null, json =>
            {
                if (endpoint != Hub.Url) return;
                try { onlineLadder = JsonUtility.FromJson<OnlineRanks>(json)?.Players ?? Array.Empty<OnlineRank>(); }
                catch (ArgumentException) { onlineLadder = Array.Empty<OnlineRank>(); }
            }, _ =>
            {
                if (endpoint == Hub.Url) onlineLadder = Array.Empty<OnlineRank>();
            });
        }

        string OnlineInput(float x, ref float y, float w, string label, string value, int limit, bool enabled)
        {
            Ink.Label(new Rect(x, y, w, 17), label, 11, Ink.Muted, bold: true);
            bool restore = GUI.enabled;
            GUI.enabled = restore && enabled;
            value = Ink.InputBox(new Rect(x, y + 18, w, 27), value, limit);
            GUI.enabled = restore;
            y += 51;
            return value;
        }

        bool OnlineButton(Rect box, string text, bool enabled, string tip = "", bool active = false)
        {
            bool restore = GUI.enabled;
            Color tint = GUI.color;
            GUI.enabled = restore && enabled;
            if (!enabled) GUI.color = Ink.Fade(tint, tint.a * .48f);
            bool pressed = Ink.Button(box, text, active, tip, 13) && GUI.enabled;
            GUI.enabled = restore;
            GUI.color = tint;
            return pressed;
        }

        static string OnlineModeLabel(string mode) => mode == "team" ? "Ranked team" : mode == "duel" ? "Ranked duel" : "Custom";

        void OnlineStartLocalServer()
        {
            onlineStartingServer = true;
            onlineLaunchDeadline = OnlineNow + 8;
            onlineLaunchCheckAt = double.PositiveInfinity;
            onlineStatus = "Checking for the local relay…";
            Hub.Send(Hub.LocalUrl, "/v1/health", null, json =>
            {
                if (!onlineStartingServer) return;
                if (OnlineHealthy(json)) OnlineLocalReady();
                else
                {
                    onlineStartingServer = false;
                    onlineStatus = "Port 8741 is answering with a different service.";
                }
            }, _ =>
            {
                if (onlineStartingServer) OnlineSpawnLocalServer();
            });
        }

        void OnlineSpawnLocalServer()
        {
            var script = Path.Combine(Hub.ServicesDirectory, "tidelock_service.py");
            if (!File.Exists(script))
            {
                onlineStatus = "The bundled Services folder is missing.";
                onlineStartingServer = false;
                return;
            }
            var data = Path.Combine(Application.persistentDataPath, "Relay");
            try
            {
                Directory.CreateDirectory(data);
                string python = "/usr/bin/env";
                string prefix = "python3 ";
                if (Application.platform == RuntimePlatform.WindowsPlayer || Application.platform == RuntimePlatform.WindowsEditor)
                {
                    python = "py";
                    prefix = "-3 ";
                }
                else
                {
                    foreach (var candidate in new[] { "/opt/homebrew/bin/python3", "/usr/local/bin/python3" })
                        if (File.Exists(candidate)) { python = candidate; prefix = ""; break; }
                }

                using var server = Process.Start(new ProcessStartInfo
                {
                    FileName = python,
                    Arguments = prefix + OnlineQuotePath(script) + " --data-dir " + OnlineQuotePath(data),
                    WorkingDirectory = Path.GetDirectoryName(script),
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
                onlineStatus = "Starting the local relay…";
                onlineLaunchDeadline = OnlineNow + 8;
                onlineLaunchCheckAt = OnlineNow + .15;
            }
            catch (Exception e)
            {
                onlineStartingServer = false;
                onlineStatus = "Unable to start Python 3. " + e.Message;
            }
        }

        static string OnlineQuotePath(string path) => "\"" + path.Replace("\"", "\\\"") + "\"";

        void OnlinePumpLocalServer()
        {
            if (!onlineStartingServer) return;
            if (OnlineNow >= onlineLaunchDeadline)
            {
                onlineStartingServer = false;
                onlineStatus = "Local relay did not answer. Check Python 3 and port 8741.";
                return;
            }
            if (OnlineNow < onlineLaunchCheckAt) return;
            onlineLaunchCheckAt = double.PositiveInfinity;
            Hub.Send(Hub.LocalUrl, "/v1/health", null, json =>
            {
                if (!onlineStartingServer) return;
                if (OnlineHealthy(json)) OnlineLocalReady();
                else onlineLaunchCheckAt = OnlineNow + .4;
            }, _ => onlineLaunchCheckAt = OnlineNow + .4);
        }

        static bool OnlineHealthy(string json)
        {
            try { return JsonUtility.FromJson<OnlineAck>(json)?.Ok == true; }
            catch (ArgumentException) { return false; }
        }

        void OnlineLocalReady()
        {
            onlineStartingServer = false;
            Hub.Url = Hub.LocalUrl;
            Hub.SaveSettings();
            onlineStatus = "Local relay ready. Host here or open another client to join.";
            OnlineRefresh();
        }
    }
}
