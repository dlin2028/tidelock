using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public partial class Game : MonoBehaviour
    {
        public World W;
        public int Local, Viewer;
        public bool Observing => Local < 0;
        public bool Menu, Paused, Replay;
        public float Speed = 1, Alpha;
        float aftermath;
        int settledHealthTick = -1;
        internal float VisualTime => Mathf.Max(0, (W.Tick - 1 + Alpha) * World.Dt) + aftermath;
        public float Elapsed => W.Tick * World.Dt;
        public Setup Options = new Setup();
        public bool Shift => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        public readonly List<int> Selected = new List<int>();
        public Unit Lead => Selected.Count == 0 ? null : W.Get(Selected[0]);
        public ActionKind? Tool;
        public Spec Blueprint;
        public bool Ranges = true, Sensors = true, Salvage, Paths = true, Health = true, Economy, Labels = true;
        public bool BlockInput, OrdersBlocked;
        public Dictionary<string, KeyCode> Keys = new Dictionary<string, KeyCode>();
        public Soundscape Sounds;
        internal Vector2 SoundFocus => chartPrimary?.Center ?? default;
        internal Spec InspectedUnit => panel == 6 && inspecting ? guideSelected?.Spec : null;
        public float UiScale => Mathf.Min(Screen.height / 900f, Screen.width / 1260f);
        public float Width => Screen.width / UiScale;
        public float Height => Screen.height / UiScale;
        public Vector2 Pointer => new Vector2(WindowPixel.x, Screen.height - WindowPixel.y) / UiScale;

        // Only the fill interpolates. Numbers and low-health warnings use current HP.
        internal float HealthBarHP(Unit unit)
        {
            if (unit.PrevHealthFraction < 0 || W.Tick == settledHealthTick || Paused || W.Winner != -1) return unit.HP;
            return Mathf.Lerp(unit.PrevHealthFraction * unit.MaxHP, unit.HP, Alpha);
        }

        public Vector2 ScreenPoint(Camera cam, Vector2 pos, float altitude)
        {
            Vector3 p = FieldPixel(cam, new Vector3(pos.x, altitude, pos.y));
            return new Vector2(p.x, Screen.height - p.y) / UiScale;
        }
        public Rect ViewRect(Camera cam)
        {
            Rect r = cam.rect;
            return new Rect(r.x * Width, (1 - r.yMax) * Height, r.width * Width, r.height * Height);
        }

        static readonly Color[] Colors =
        {
            new Color32(66,232,231,255), new Color32(255,94,77,255), new Color32(171,159,247,255), new Color32(255,193,80,255),
            new Color32(149,235,110,255), new Color32(255,126,178,255), new Color32(122,171,254,255), new Color32(219,211,107,255)
        };
        public Color Team(int player)
        {
            if (player < 0) return Ink.Muted;
            if (player == Local) return Colors[0];
            if (player == 0 && Local > 0) return Colors[Local % Colors.Length];
            return player < Colors.Length ? Colors[player] : Color.HSVToRGB((player * .3423f) % 1, .48f, .99f);
        }

        KeyCode Binding(string name, KeyCode fallback)
        {
            if (!Keys.TryGetValue(name, out KeyCode code))
                Keys[name] = code = (KeyCode)PlayerPrefs.GetInt(KeyPreference(name), (int)fallback);
            return code;
        }

        public bool Key(string name, KeyCode fallback)
        {
            KeyCode code = Binding(name, fallback);
            return !OrdersBlocked && code != KeyCode.None && Input.GetKeyDown(code);
        }

        public void Bind(string name, KeyCode key)
        {
            Keys[name] = key;
            PlayerPrefs.SetInt(KeyPreference(name), (int)key);
        }

        Landscape landscape;
        internal float SurfaceHeight(Vector2 point) => landscape?.SurfaceHeight(point) ?? W.Map.Height(point);
        Understory understory;
        internal Understory GroundCover => understory;
        Fleet fleet;
        Signals signals;
        Tape tape;
        string tapeFile, toast;
        int playbackIndex;
        float debt, toastEnd;
        bool endShown, chatOpen, askFocus, closing;
        readonly List<Command> pending = new List<Command>();
        int panel = -1;

        void Awake()
        {
            Hot = PlayerPrefs.GetInt("hotLayout", PlayerPrefs.GetInt("directKeys", 1)) != 0;
            DirectKeys = Hot || PlayerPrefs.GetInt("directKeys", 1) != 0;
            LoadChords();
            showKeyLabels = PlayerPrefs.GetInt("showKeyLabels", 1) != 0;
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 90;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.52f, .59f, .7f);
            var light = new GameObject("Morning sun").AddComponent<Light>();
            light.transform.SetParent(transform);
            light.type = LightType.Directional;
            light.color = new Color(1, .912f, .776f);
            light.intensity = 1.235f;
            light.transform.rotation = Quaternion.Euler(31, -57, 0);
            light.shadows = LightShadows.Soft;
            light.shadowStrength = .96f;
            RenderSettings.sun = light;
            Sounds = new Soundscape { Volume = PlayerPrefs.GetFloat("volume", .42f) };
            Ink.OnClick = Click;
            Begin(PlayerPrefs.GetInt("introComplete") == 0 ? Setup.GuidedMatch() : new Setup());
            StartWindowInput();
            StartDiagnostics();
        }

        void ReleaseWorld()
        {
            W?.Dispose();
            ReleaseTacticalMap();
            CloseViews();
            signals?.Dispose();
            fleet?.Dispose();
            understory?.Dispose();
            understory = null;
            landscape?.Dispose();
            signals = null;
            fleet = null;
            landscape = null;
        }

        public void Begin(Setup config, int local = 0, Tape playback = null, bool authoritative = false)
        {
            World next;
            try
            {
                Setup copy = JsonUtility.FromJson<Setup>(JsonUtility.ToJson(config));
                if (playback == null && !Connected && !authoritative) Mods.Prepare(copy);
                next = new World(copy, playback?.Version ?? Tape.CurrentVersion);
                if (local < -1 || local >= copy.Seats.Length) throw new ArgumentException("Invalid commander seat.");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (W == null) throw;
                Toast("Unable to start match. " + e.Message);
                return;
            }
            if (W != null) SaveMatch(false);
            ReleaseWorld();
            W = next;
            hoverId = lessonStep = 0;
            Local = Viewer = local;
            Replay = playback != null;
            ResetObserverView();
            Keys.Clear();
            RegisterDeckKeys();
            Selected.Clear();
            pending.Clear();
            if (local >= 0 && W.Get(W.Players[local].Commander) != null) Selected.Add(W.Players[local].Commander);
            Tool = null;
            Blueprint = null;
            playbackIndex = 0;
            tapeFile = null;
            tape = playback ?? new Tape { Title = W.Config.Mode + " / " + W.Config.Map, Setup = W.Config };
            panel = -1;
            chatOpen = Menu = Paused = endShown = OrdersBlocked = BlockInput = false;
            toast = "";
            Speed = 1;
            debt = 0;
            Alpha = 1;
            aftermath = 0;
            settledHealthTick = -1;
            Mods.Style(this);
            SetupViews();
            landscape = new Landscape(W);
            understory = new Understory(W, landscape);
            fleet = new Fleet(W);
            signals = new Signals(W, fleet);
        }

        void SaveMatch(bool explicitSave)
        {
            if (inCheck || Replay || tape == null || W == null || W.Tick < (explicitSave ? 1 : 10)) return;
            try
            {
                tapeFile = Records.Save(tape, W, tapeFile);
                if (explicitSave) Toast("Replay saved in Match history");
            }
            catch (Exception e) { Toast("Could not save replay. " + e.Message); Debug.LogWarning(e.Message); }
        }

        public void Send(Command c)
        {
            if (Observing || W.Winner != -1 || c == null) return;
            c.Player = Local;
            if (Connected) SubmitOnline(c);
            else pending.Add(c);
            if (c.Kind == ActionKind.Build) Sounds?.Play("build");
            else if (c.Kind == ActionKind.Ping) Sounds?.Play("ping");
            else Sounds?.Play("order", c.Ids != null && c.Ids.Length > 0 ? W.Get(c.Ids[0])?.Def : null);
        }

        public void Toast(string text) { toast = text; toastEnd = Time.unscaledTime + 3.5f; }
        public void Click() => Sounds?.Play("ui");
        public void ChangeSpeed(float value)
        {
            if (Connected && !Observing) { Toast("Online matches run at normal speed"); return; }
            Paused = value <= 0;
            if (!Paused) Speed = Mathf.Clamp(value, .25f, 16);
        }
        public void Home()
        {
            if (Connected) { Disconnect(); SaveMatch(false); }
            panel = -1;
            Menu = true;
            chatOpen = false;
        }
        public void ResumeMatch() { Menu = false; panel = -1; rebind = null; }
        public void SystemPanel() { panel = panel == 4 ? -1 : 4; chatOpen = false; }
        public void ServicePanel(int tab)
        {
            rebind = null;
            if (tab == 1) RefreshHistory();
            if (tab == 3 && panel != 3) guidePage = 0;
            if (tab == 6) GuideFocus(Lead?.Def);
            panel = tab;
            chatOpen = false;
        }
        public void OpenChat(Vector2? note = null)
        {
            if (Observing) return;
            mapNote = note;
            chat = "";
            chatOpen = true;
            askFocus = true;
        }

        void Update()
        {
            ReadWindowPointer();
            PumpOnline();
            if (W == null) return;
            bool escape = Input.GetKeyDown(KeyCode.Escape);
            if (escape)
            {
                if (rebind != null) rebind = null;
                else if (chatOpen) chatOpen = false;
                else if (panel == 3 && editingHot != "") editingHot = "";
                else if (panel == 6 && inspecting) inspecting = false;
                else if (panel >= 0) panel = -1;
                else if (Menu) { if (!DismissLobbyEditor()) ResumeMatch(); }
                else if (Hot && ChartShift && FieldHasAuthority && Lead != null && Lead.Def.Factory != Branch.None)
                    QueueAction("Finish current only");
                else if (Tool != null || Blueprint != null) CancelTool();
                else if (!DismissHudDrawer())
                {
                    if (Hot && FieldHasAuthority && Selected.Count > 0 && Lead?.Def.Factory == Branch.None && !Lead.Def.Building)
                        Send(new Command { Kind = ActionKind.Stop, Ids = Selected.ToArray() });
                    else if (!ReturnToMainDeck()) SystemPanel();
                }
            }
            if (Input.GetKeyDown(KeyCode.Slash) && !chatOpen && rebind == null)
            {
                if (panel == 6) panel = -1;
                else
                {
                    var u = W.Get(hoverId);
                    bool preview = previewSpec != null && hudLastWorld == W && previewSource.Contains(Pointer) &&
                        panel < 0 && !Menu && !BroadcastView;
                    OpenGuide(preview ? previewSpec :
                        u != null && !u.Def.Debris && W.Seen(Viewer, u) == Visibility.Visible ? u.Def : Lead?.Def);
                }
            }
            if (Input.GetKeyDown(KeyCode.F1) && !chatOpen && rebind == null) { if (panel == 3) panel = -1; else ServicePanel(3); }
            OrdersBlocked = Menu || panel >= 0 || chatOpen;
            BlockInput = OrdersBlocked || (BroadcastView ? OverBroadcast(Pointer) : OverHud()) || OverObserverBar(Pointer);
            if (!OrdersBlocked && !escape && Input.GetKeyDown(KeyCode.Return))
            {
                OpenChat();
                OrdersBlocked = BlockInput = chatOpen;
            }
            if (!OrdersBlocked && !escape)
            {
                if (Input.GetKeyDown(DirectKeys ? KeyCode.P : KeyCode.Space)) ChangeSpeed(Paused ? Speed : 0);
                if (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.KeypadPlus)) ChangeSpeed(Speed * 2);
                if (Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus)) ChangeSpeed(Speed * .5f);
                UpdateControls();
            }
            AdvanceSimulation(Time.unscaledDeltaTime);
            Selected.RemoveAll(id => W.Get(id) == null);
            if (W.Winner != -1 && !endShown)
            {
                endShown = true;
                if (Connected) EndOnline(W.Winner);
                SaveMatch(false);
                Sounds.Play(Observing || W.Winner == W.Players[Local].Seat.Team ? "victory" : "defeat");
                panel = 5;
            }
            Sounds.Draw(this);
        }

        void AdvanceSimulation(float unscaledDeltaTime)
        {
            bool blocked = (Paused || Menu || panel >= 0) && (!Connected || Observing);
            if (W.Winner != -1)
            {
                aftermath = Mathf.Min(12, aftermath + unscaledDeltaTime);
                return;
            }
            if (!blocked)
            {
                float rate = Connected && ObserverCatchUp && OnlineBufferedFrames >= 12 ? Mathf.Max(4, Speed) : Speed;
                debt = Mathf.Min(debt + unscaledDeltaTime * rate, 2);
                if (debt < World.Dt && rate <= 1 && pending.Count == 0)
                    W.PrepareMovement();
                for (int i = 0; i < 18 && debt >= World.Dt; i++)
                {
                    if (!AdvanceFrame()) { debt = Mathf.Min(debt, World.Dt); break; }
                    debt -= World.Dt;
                    if (W.Winner != -1 || Paused) break;
                }
                Alpha = Mathf.Clamp01(debt / World.Dt);
            }
            // Show exact health on pause and keep it there until the first tick after resume.
            else settledHealthTick = W.Tick;
        }

        bool AdvanceFrame()
        {
            Command[] commands;
            if (Replay)
            {
                if (W.Tick >= tape.Duration) { Paused = true; return false; }
                commands = tape.At(W.Tick, ref playbackIndex);
            }
            else if (Connected)
            {
                if (!NextOnline(out Frame frame)) return false;
                commands = frame.Commands ?? Array.Empty<Command>();
            }
            else
            {
                commands = pending.Count == 0 ? Array.Empty<Command>() : pending.ToArray();
                pending.Clear();
            }
            W.Step(commands);
            if (InLesson) foreach (var c in commands) LearnOrder(c);
            if (sessionProbe != null && Connected && W.Tick == 32) CaptureNetworkState();
            if (peerCheck && sessionProbe == null && Connected && W.Tick == 35)
            {
                int moving = 0;
                foreach (var player in W.Players)
                {
                    var commander = W.Get(player.Commander);
                    if ((commander.Pos - W.Map.Starts[player.Seat.Spawn]).magnitude > 2) moving++;
                }
                if (moving == 2) Debug.Log("TIDE PEER " + Local + " moved both commanders at tick 35 hash=" + W.Checksum());
                else Debug.LogError("PEER order failure, moving " + moving);
            }
            if (!Replay) tape.Record(W, commands);
            else if (W.Tick >= tape.Duration || W.Winner != -1)
            {
                Paused = true;
                Toast(tape.Matches(W) ? "Replay complete" : "The simulation diverged from this replay");
            }
            return true;
        }

        static float Detail(Camera cam) => Mathf.InverseLerp(132, 78, cam.orthographicSize);
        void LateUpdate()
        {
            if (W == null || landscape == null) return;
            Shader.SetGlobalFloat("_FleetClock", VisualTime);
            var livery = Team(Mathf.Max(0, Local));
            fleet.RenderPortraits(livery);
            UpdateInspection(livery);
            landscape.Draw(Viewer, VisualTime, signals);
            foreach (var cam in Views)
            {
                understory.Draw(cam, VisualTime, Viewer);
                fleet.Draw(this, cam, Detail(cam));
                signals.Draw(this, cam, Detail(cam));
                CaptureFireOffset(cam);
            }
        }

        void OnGUI()
        {
            if (W == null) return;
            var old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(UiScale, UiScale, 1));
            Ink.Start();
            if (windowInput) Event.current.mousePosition = Pointer;
            if (panel >= 0) DrawPanel();
            else if (Menu) DrawLobby();
            else
            {
                foreach (var cam in Views)
                    if (cam.targetDisplay == 0) signals.Overlay(this, cam, Detail(cam));
                DrawControls();
                DrawMessages();
                if (!BroadcastView) DrawHud();
            }
            if (!string.IsNullOrEmpty(toast) && Time.unscaledTime < toastEnd)
            {
                var r = new Rect(Width * .5f - 255, HudBottom - 56, 510, 36);
                if (hudDrawer != HudDrawer.None && r.Overlaps(HudDrawerRect)) r.y = HudDrawerRect.yMin - 48;
                Ink.Box(r, Ink.Navy);
                Ink.Label(r, toast, 15, Ink.Cyan, TextAnchor.MiddleCenter, true);
            }
            Ink.DrawTip(Width, Height);
            GUI.matrix = old;
        }

        void OnApplicationQuit()
        {
            if (closing) return;
            closing = true;
            SaveMatch(false);
            Disconnect();
            PlayerPrefs.Save();
        }
        void OnDestroy()
        {
            StopWindowInput();
            CloseLobby();
            Ink.OnClick = null;
            ReleaseWorld();
            Sounds?.Dispose();
        }
    }
}
