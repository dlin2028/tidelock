using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Tide
{
    public partial class Game
    {
#pragma warning disable CS0649
        [Serializable] class OnlineAccount { public string Name, Token; public int Rating; }
        [Serializable] class OnlineCredentials { public string Name, Token; }
        [Serializable] class OnlineToken { public string Token; }
        [Serializable] class OnlineHost { public string Token, Name; public Setup Setup; }
        [Serializable] class OnlineJoin { public string Token, Room; public bool Observe; }
        [Serializable] class OnlineQueue { public string Token, Mode; }
        [Serializable] class OnlinePacket { public string Token; public int Tick; public Command[] Commands; }
        [Serializable] class OnlineResult { public string Token; public int Winner; }
        [Serializable] class OnlineError { public string Error; }
        [Serializable] class OnlineAck { public bool Ok; }
        [Serializable] class OnlineRoomSummary { public string Room, Name, State, Mode; public int Players, Capacity, Observers; }
        [Serializable] class OnlineMember { public string Name; public int Seat, Rating; }
        [Serializable] class OnlineRoomStatus : OnlineRoomSummary
        {
            public int Local, Next, Winner, Rating;
            public bool Host, Active;
            public Setup Setup;
            public OnlineMember[] Members;
        }
        [Serializable] class OnlineQueueStatus { public bool Waiting; public int Queued, Need; public OnlineRoomStatus Status; }
        [Serializable] class OnlineFrames { public Frame[] Frames; public int Next; public string State; }
        [Serializable] class OnlineRooms { public OnlineRoomSummary[] Rooms; }
        [Serializable] class OnlineRank { public string Name; public int Rating, Matches; }
        [Serializable] class OnlineRanks { public OnlineRank[] Players; }
#pragma warning restore CS0649

        readonly Queue<Frame> onlineFrames = new Queue<Frame>();
        readonly Queue<(int tick, Command command)> onlineBuilds = new Queue<(int, Command)>();
        readonly Queue<Command> onlineOrders = new Queue<Command>();
        OnlineAccount onlineAccount;
        OnlineRoomStatus onlineRoom;
        string onlinePacket;
        string onlineEndpoint = "", onlineQueue = "", onlineStatus = "Enter a callsign and connect to a relay.";
        int onlineVersion, onlineSendTick, onlineReceiveTick, onlineWinner = -1, onlineTail = -1;
        double onlineControlAt, onlineSendAt, onlineReceiveAt, onlineResultAt, onlineLastFrameAt;
        bool onlineControlBusy, onlineSending, onlineReceiving, onlineReporting, onlineResultSent, onlineStall;

        public bool Connected { get; private set; }
        public int OnlineBufferedFrames => onlineFrames.Count;

        double OnlineNow => Time.realtimeSinceStartupAsDouble;
        string OnlineRoomPath => "/v1/rooms/" + Uri.EscapeDataString(onlineRoom.Room);

        public void PumpOnline()
        {
            Hub.Pump();
            OnlinePumpLocalServer();
            if (Connected)
            {
                if (onlineWinner != -1)
                {
                    if (!onlineResultSent && !onlineReporting && OnlineNow >= onlineResultAt) OnlineReportResult();
                    return;
                }

                if (W == null) return;
                if (onlineTail < 0 && onlineRoom.Local >= 0 && onlineRoom.Active && !onlineSending &&
                    OnlineNow >= onlineSendAt && onlineSendTick <= (long)W.Tick + 2)
                    OnlineSendPacket();
                if (!onlineReceiving && (onlineTail < 0 || onlineReceiveTick < onlineTail) &&
                    onlineFrames.Count < 96 && OnlineNow >= onlineReceiveAt)
                    OnlineReceiveFrames();
                if (onlineTail >= 0 && W.Tick >= onlineTail)
                {
                    onlineStatus = "The relay closed the operation.";
                    return;
                }
                if (!onlineStall && onlineFrames.Count == 0 && OnlineNow - onlineLastFrameAt >= 2.5)
                {
                    onlineStall = true;
                    Toast("Waiting for sealed network frames");
                }
                return;
            }

            if (onlineControlBusy || OnlineNow < onlineControlAt) return;
            if (onlineRoom != null) OnlineReadRoom();
            else if (onlineQueue.Length != 0) OnlineReadQueue();
        }

        public void SubmitOnline(Command c)
        {
            if (!Connected || onlineRoom.Local < 0 || !onlineRoom.Active || onlineWinner != -1 || onlineTail >= 0 || c == null) return;
            onlineOrders.Enqueue(c);
        }

        public bool NextOnline(out Frame f)
        {
            f = null;
            if (!Connected || W == null || onlineFrames.Count == 0 || onlineFrames.Peek().Tick != W.Tick) return false;
            f = onlineFrames.Dequeue();
            while (onlineBuilds.Count > 0 && onlineBuilds.Peek().tick <= f.Tick) onlineBuilds.Dequeue();
            return true;
        }

        public void EndOnline(int winningTeam)
        {
            if (!Connected || winningTeam == -1 || onlineWinner != -1) return;
            onlineWinner = winningTeam;
            onlineOrders.Clear();
            onlineStatus = winningTeam == -2 ? "The operation ended in a draw." : "The operation is complete.";
            onlineResultSent = onlineRoom.Local < 0 || !onlineRoom.Active;
            onlineResultAt = 0;
            if (!onlineResultSent) OnlineReportResult();
        }

        public void Disconnect()
        {
            ++onlineVersion;
            if (onlineAccount != null)
            {
                var token = JsonUtility.ToJson(new OnlineToken { Token = onlineAccount.Token });
                if (onlineRoom != null) Hub.Send(onlineEndpoint, OnlineRoomPath + "/leave", token, null, null);
                else if (onlineQueue.Length != 0) Hub.Send(onlineEndpoint, "/v1/queue/leave", token, null, null);
            }

            Connected = onlineControlBusy = onlineSending = onlineReceiving = onlineReporting = onlineStall = false;
            onlineRoom = null;
            onlinePacket = null;
            onlineQueue = "";
            onlineFrames.Clear();
            onlineBuilds.Clear();
            onlineOrders.Clear();
            onlineStatus = "Ready to join a relay operation.";
        }

        static string OnlineErrorText(string body)
        {
            if (string.IsNullOrWhiteSpace(body)) return "The relay did not respond.";
            if (body.StartsWith("{", StringComparison.Ordinal))
            {
                try { return JsonUtility.FromJson<OnlineError>(body)?.Error ?? "The relay rejected the request."; }
                catch (ArgumentException) { return "The relay returned an unreadable error."; }
            }
            return body.Length > 140 ? body.Substring(0, 137) + "…" : body;
        }

        void OnlineCall<T>(string path, object body, Action<T> receive, Action<string> fail) where T : class
        {
            int version = onlineVersion;
            var outgoing = body as string ?? (body == null ? null : JsonUtility.ToJson(body));
            Hub.Send(onlineEndpoint, path, outgoing, json =>
            {
                if (version != onlineVersion) return;
                T response;
                try { response = JsonUtility.FromJson<T>(json); }
                catch (ArgumentException) { response = null; }
                if (response == null) fail("The relay returned an unreadable response.");
                else receive(response);
            }, error =>
            {
                if (version == onlineVersion) fail(OnlineErrorText(error));
            });
        }

        static string OnlineCredentialKey(string endpoint, string name)
        {
            using var hash = SHA256.Create();
            var encoded = Encoding.UTF8.GetBytes(endpoint + "\n" + name.ToLowerInvariant());
            return "Tide.Hub.Session." + Convert.ToBase64String(hash.ComputeHash(encoded));
        }

        void OnlineWithAccount(Action<string> request)
        {
            if (onlineControlBusy || onlineRoom != null || onlineQueue.Length != 0) return;
            Hub.Url = Hub.Url?.Trim().TrimEnd('/') ?? "";
            Hub.Name = Hub.Name?.Trim() ?? "";
            if (Hub.Name.Length == 0)
            {
                onlineStatus = "Enter a callsign to join the relay.";
                return;
            }

            onlineControlBusy = true;
            onlineStatus = "Contacting relay…";
            if (onlineAccount != null && onlineEndpoint == Hub.Url && onlineAccount.Name == Hub.Name)
            {
                request(onlineAccount.Token);
                return;
            }

            onlineAccount = null;
            onlineEndpoint = Hub.Url;
            var credential = OnlineCredentialKey(Hub.Url, Hub.Name);
            OnlineCall<OnlineAccount>("/v1/session", new OnlineCredentials
            {
                Name = Hub.Name,
                Token = PlayerPrefs.GetString(credential, "")
            }, account =>
            {
                if (string.IsNullOrEmpty(account.Token) || string.IsNullOrEmpty(account.Name))
                {
                    OnlineControlFailure("The relay did not issue a session.");
                    return;
                }
                onlineAccount = account;
                Hub.Name = account.Name;
                if (peerCheck) { request(account.Token); return; }
                PlayerPrefs.SetString(credential, account.Token);
                PlayerPrefs.SetString(OnlineCredentialKey(Hub.Url, account.Name), account.Token);
                Hub.SaveSettings();
                request(account.Token);
            }, OnlineControlFailure);
        }

        void OnlineControlFailure(string error)
        {
            onlineControlBusy = false;
            onlineControlAt = OnlineNow + 1.5;
            onlineStatus = error;
        }

        void OnlineCreate(string caption, bool openRival)
        {
            var config = JsonUtility.FromJson<Setup>(JsonUtility.ToJson(Options));
            if (config?.Seats == null || config.Seats.Length == 0)
            {
                onlineStatus = "Add a seat in Match Setup before hosting.";
                return;
            }

            if (config.Mode == Rule.Scenario && ScenarioDefinition.Read(config.Scenario) == null)
            {
                onlineStatus = "Load a valid custom mission in Match Setup before hosting.";
                return;
            }

            var humans = Array.FindAll(config.Seats, seat => seat != null && !seat.AI);
            if (humans.Length == 0)
            {
                onlineStatus = "Set one seat to human in Match Setup before hosting.";
                return;
            }

            var opponent = Array.Find(config.Seats, seat => seat != null && seat.Team != humans[0].Team);
            if (opponent == null && config.Mode != Rule.Sandbox && config.Mode != Rule.Scenario)
            {
                onlineStatus = "Add an opposing combatant in Match Setup before hosting.";
                return;
            }
            if (config.Mode == Rule.Survival && !Array.Exists(config.Seats,
                seat => seat != null && seat.AI && seat.Team != humans[0].Team))
            {
                onlineStatus = "Survival needs an opposing AI combatant.";
                return;
            }

            if (openRival && OnlineRivalSetting(config.Mode) && humans.Length == 1)
            {
                var rival = Array.Find(config.Seats, seat => seat != null && seat.AI && seat.Team != humans[0].Team);
                if (rival != null) rival.AI = false;
            }

            config.Ranked = false;
            config.Guided = false;
            Mods.Prepare(config);
            try { World.ValidateSetup(config); }
            catch (ArgumentException e) { onlineStatus = e.Message; return; }
            var factions = Mods.FactionNames(config.Mods);
            if (Array.Exists(config.Seats, seat => (uint)seat.Faction >= (uint)factions.Count ||
                Catalog.FactionBanned(config, factions, seat.Faction)))
            {
                onlineStatus = "A configured faction is unavailable or banned. Recheck Match Setup and enabled mods.";
                return;
            }
            OnlineWithAccount(token => OnlineCall<OnlineRoomStatus>("/v1/rooms", new OnlineHost
            {
                Token = token,
                Name = string.IsNullOrWhiteSpace(caption) ? "Tidelock operation" : caption.Trim(),
                Setup = config
            }, OnlineApplyRoom, OnlineControlFailure));
        }

        static bool OnlineRivalSetting(Rule mode) => mode != Rule.Survival && mode != Rule.Scenario;

        void OnlineEnter(string room, bool observe)
        {
            if (string.IsNullOrWhiteSpace(room))
            {
                onlineStatus = "Enter a room code or choose a room from the directory.";
                return;
            }
            OnlineWithAccount(token => OnlineCall<OnlineRoomStatus>("/v1/rooms/join", new OnlineJoin
            {
                Token = token,
                Room = room.Trim(),
                Observe = observe
            }, OnlineApplyRoom, OnlineControlFailure));
        }

        void OnlineReadRoom()
        {
            onlineControlBusy = true;
            string path = OnlineRoomPath + "?token=" + Uri.EscapeDataString(onlineAccount.Token);
            OnlineCall<OnlineRoomStatus>(path, null, OnlineApplyRoom, OnlineControlFailure);
        }

        void OnlineLaunchRoom()
        {
            if (onlineControlBusy || onlineRoom?.Host != true) return;
            onlineControlBusy = true;
            OnlineCall<OnlineRoomStatus>(OnlineRoomPath + "/start", new OnlineToken { Token = onlineAccount.Token },
                OnlineApplyRoom, OnlineControlFailure);
        }

        void OnlineJoinQueue(string mode)
        {
            OnlineWithAccount(_ =>
            {
                onlineQueue = mode;
                OnlineReadQueue();
            });
        }

        void OnlineReadQueue()
        {
            onlineControlBusy = true;
            OnlineCall<OnlineQueueStatus>("/v1/queue", new OnlineQueue { Token = onlineAccount.Token, Mode = onlineQueue }, state =>
            {
                if (!state.Waiting && state.Status != null)
                {
                    onlineQueue = "";
                    OnlineApplyRoom(state.Status);
                    return;
                }
                onlineControlBusy = false;
                onlineControlAt = OnlineNow + .9;
                string format = onlineQueue == "team" ? "Ranked team" : "Ranked duel";
                onlineStatus = $"{format} queue   ·   {state.Queued} / {state.Need} ready";
            }, OnlineControlFailure);
        }

        void OnlineApplyRoom(OnlineRoomStatus room)
        {
            onlineControlBusy = false;
            onlineControlAt = OnlineNow + .65;
            if (string.IsNullOrEmpty(room.Room) || string.IsNullOrEmpty(room.State))
            {
                OnlineControlFailure("The relay returned an invalid room.");
                return;
            }

            onlineRoom = room;
            onlineAccount.Rating = room.Rating;
            if (room.State == "lobby")
            {
                onlineStatus = room.Host ? "Room open. Invite pilots using the room code." : "Waiting for the host to launch.";
                return;
            }
            if (room.Setup?.Seats == null || room.Local < -1 || room.Local >= room.Setup.Seats.Length)
            {
                OnlineControlFailure("The relay did not provide a valid match setup.");
                return;
            }

            onlineFrames.Clear();
            onlineBuilds.Clear();
            onlineOrders.Clear();
            onlinePacket = null;
            onlineSendTick = onlineReceiveTick = 0;
            onlineSendAt = onlineReceiveAt = 0;
            onlineWinner = onlineTail = -1;
            onlineLastFrameAt = OnlineNow;
            onlineStatus = room.Local < 0 ? "Receiving the operation from its opening frame." : "Operation linked. Frames are synchronized by the relay.";
            Connected = true;
            var previous = W;
            room.Setup.Guided = false;
            Begin(room.Setup, room.Local);
            if (W == previous)
            {
                Disconnect();
                onlineStatus = "The match setup could not be loaded.";
                return;
            }
            Toast(room.Local < 0 ? "Live observation linked" : "Multiplayer operation linked");
        }

        void OnlineSendPacket()
        {
            if (onlinePacket == null)
            {
                const int targetBytes = 96 * 1024;
                var commands = new List<Command>();
                int bytes = 0;
                while (commands.Count < 256 && onlineOrders.Count != 0)
                {
                    var command = onlineOrders.Peek();
                    int size = Encoding.UTF8.GetByteCount(JsonUtility.ToJson(command)) + (command.Text?.Length ?? 0) * 6 + 1;
                    if (commands.Count != 0 && bytes + size > targetBytes) break;
                    bytes += size;
                    commands.Add(onlineOrders.Dequeue());
                    if (command.Kind == ActionKind.Build || command.Kind == ActionKind.Edit && !string.IsNullOrEmpty(command.Text))
                        onlineBuilds.Enqueue((onlineSendTick, command));
                }
                onlinePacket = JsonUtility.ToJson(new OnlinePacket { Token = onlineAccount.Token, Tick = onlineSendTick, Commands = commands.ToArray() });
            }
            onlineSending = true;
            OnlineCall<OnlineAck>(OnlineRoomPath + "/frame", onlinePacket, ack =>
            {
                onlineSending = false;
                if (!ack.Ok)
                {
                    onlineSendAt = OnlineNow + .55;
                    onlineStatus = "The relay did not acknowledge this frame.";
                    return;
                }
                onlineSendTick++;
                onlinePacket = null;
            }, error =>
            {
                onlineSending = false;
                onlineSendAt = OnlineNow + .55;
                if (onlineWinner != -1) return;
                onlineStatus = error;
                OnlineCheckSeat();
            });
        }

        void OnlineCheckSeat()
        {
            if (onlineControlBusy || OnlineNow < onlineControlAt) return;
            onlineControlBusy = true;
            string path = OnlineRoomPath + "?token=" + Uri.EscapeDataString(onlineAccount.Token);
            OnlineCall<OnlineRoomStatus>(path, null, updated =>
            {
                onlineControlBusy = false;
                onlineControlAt = OnlineNow + 1;
                if (!updated.Active && onlineRoom.Active)
                {
                    onlineRoom.Active = false;
                    onlineOrders.Clear();
                    onlinePacket = null;
                    Toast("Relay seat expired. The operation continues in observation.");
                    Local = -1;
                    Viewer = -1;
                    Selected.Clear();
                    CancelTool();
                }
            }, OnlineControlFailure);
        }

        void OnlineReceiveFrames()
        {
            onlineReceiving = true;
            string path = OnlineRoomPath + "/frames?from=" + onlineReceiveTick + "&token=" + Uri.EscapeDataString(onlineAccount.Token);
            if (onlineRoom.Local < 0) path += "&observe=true";
            OnlineCall<OnlineFrames>(path, null, response =>
            {
                onlineReceiving = false;
                bool received = false;
                foreach (var frame in response.Frames ?? Array.Empty<Frame>())
                {
                    if (frame == null || frame.Tick != onlineReceiveTick || frame.Commands == null) break;
                    onlineFrames.Enqueue(frame);
                    onlineReceiveTick++;
                    received = true;
                }
                if (received)
                {
                    onlineLastFrameAt = OnlineNow;
                    if (onlineStall) Toast("Network frames resumed");
                    onlineStall = false;
                    if (onlineWinner == -1) onlineStatus = $"Linked   ·   frame {onlineReceiveTick:N0}";
                }
                if (response.State == "finished")
                {
                    onlineTail = response.Next;
                    onlineRoom.State = "finished";
                }
                onlineReceiveAt = OnlineNow + (received ? 0 : .045);
            }, error =>
            {
                onlineReceiving = false;
                onlineReceiveAt = OnlineNow + .55;
                if (onlineWinner == -1) onlineStatus = error;
            });
        }

        void OnlineReportResult()
        {
            onlineReporting = true;
            OnlineCall<OnlineRoomStatus>(OnlineRoomPath + "/result", new OnlineResult
            {
                Token = onlineAccount.Token,
                Winner = onlineWinner
            }, result =>
            {
                onlineReporting = false;
                onlineResultSent = true;
                onlineAccount.Rating = result.Rating;
                onlineStatus = "Result sent to the relay.";
            }, error =>
            {
                onlineReporting = false;
                onlineStatus = error;
                onlineResultAt = OnlineNow + 2;
            });
        }
    }
}
