using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Tide
{
    public partial class Game
    {
        bool inCheck, peerCheck;
        IEnumerator CheckPeer(string name, int port)
        {
            peerCheck = true;
            Hub.Url = "http://127.0.0.1:" + port;
            Hub.Name = name;
            OnlineJoinQueue("duel");
            float end = Time.realtimeSinceStartup + 28;
            while (!Connected && Time.realtimeSinceStartup < end) yield return null;
            if (Connected)
            {
                var u = W.Get(W.Players[Local].Commander);
                var destination = u.Pos + new Vector2(10, 1);
                Send(new Command { Kind = ActionKind.Move, Ids = new[] { u.Id }, Pos = destination });
            }
            while (Connected && W.Tick < 35 && Time.realtimeSinceStartup < end) yield return null;
            if (!Connected || W.Tick < 35)
            {
                Debug.LogError("PEER failed " + onlineStatus + " tick " + W.Tick);
                Application.Quit(2);
                yield break;
            }
            while (Connected && W.Tick < 60 && Time.realtimeSinceStartup < end) yield return null;
            if (Connected && Local == 1)
                Send(new Command { Kind = ActionKind.SelfDestruct, Ids = new[] { W.Players[Local].Commander } });
            while (Connected && (W.Winner == -1 || !onlineResultSent) && Time.realtimeSinceStartup < end) yield return null;
            if (!Connected || W.Winner != 0 || !onlineResultSent)
            {
                Debug.LogError("PEER result failure " + onlineStatus + " at " + W.Tick);
                Application.Quit(3);
                yield break;
            }
            Debug.Log($"TIDE RESULT seat={Local} tick={W.Tick} winner={W.Winner} reported={onlineResultSent} hash={W.Checksum()}");
            yield return new WaitForSecondsRealtime(.5f);
            Application.Quit();
        }

        void StartDiagnostics()
        {
            var args = Environment.GetCommandLineArgs();
            int art = Array.IndexOf(args, "-tidelockArt");
            if (art >= 0 && art + 1 < args.Length)
            {
                inCheck = true;
                StartCoroutine(ArtReview(args[art + 1]));
                return;
            }
            if (StartNetworkCheck(args)) return;
            int screen = Array.IndexOf(args, "-tidelockDisplays");
            if (screen >= 0 && args.Length > screen + 1)
            {
                inCheck = true;
                StartCoroutine(CheckSecondDisplay(args[screen + 1]));
                return;
            }
            int peer = Array.IndexOf(args, "-tidelockPeer");
            if (peer >= 0 && args.Length > peer + 2 && int.TryParse(args[peer + 2], out int port))
            {
                inCheck = true;
                StartCoroutine(CheckPeer(args[peer+1], port));
                return;
            }
            int at = Array.IndexOf(args, "-tidelockCheck");
            inCheck = at >= 0 || Array.IndexOf(args, "-tidelockTry") >= 0;
            if (at >= 0 && at + 1 < args.Length) StartCoroutine(CaptureRun(args[at + 1]));
        }

        static bool CheckRendering()
        {
            static bool Fail(string reason)
            {
                Debug.LogError(reason);
                Application.Quit(1);
                return false;
            }

            if (RenderPipelineManager.currentPipeline is not UniversalRenderPipeline ||
                GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset pipeline)
                return Fail("The active player renderer must be URP");
            string[] shaders = {
                "TideFleet/Armor", "TideFleet/Contact", "TideFleet/Trail", "Tidelock/SignalInk", "Tidelock/Flight",
                "TidelockLandscape/EstuaryGround", "TidelockLandscape/EstuaryWater", "TidelockLandscape/Understory"
            };
            foreach (var path in shaders)
            {
                var shader = Resources.Load<Shader>(path);
                if (!shader || !shader.isSupported)
                    return Fail($"Missing or unsupported URP shader {path}");
            }
            Debug.Log($"TIDE PASS URP {pipeline.name} shaders={shaders.Length} MSAA={pipeline.msaaSampleCount} device={SystemInfo.graphicsDeviceType}");
            return true;
        }

        IEnumerator CaptureRun(string directory)
        {
            Directory.CreateDirectory(directory);
            Application.targetFrameRate = 40;
            for (int i = 0; i < 12; i++) yield return null;
            if (!CheckRendering()) yield break;
            if (!InLesson) Begin(new Setup { Guided = true });
            yield return new WaitForSecondsRealtime(.8f);
            var commander = Lead;
            if (commander == null) throw new Exception("Missing commander");
            yield return Capture(directory, "opening");
            if (Ranges) throw new Exception("Range overlay obscures first lesson");
            ServicePanel(3);
            yield return Capture(directory, "shortcuts");
            ResumeMatch();
            OpenGuide(commander.Def);
            yield return Capture(directory, "guide");
            guideQuery = "tank";
            guideDirty = true;
            yield return Capture(directory, "search");
            if (guideSelected?.Spec.Role != Role.Tank) throw new Exception("Searching the guide for tank returned the wrong type");
            if (GuideProducer(guideSelected.Spec, out _)?.Def.Factory != Branch.Land) throw new Exception("No route from tank to its factory");
            Debug.Log("TIDE PASS Guide " + guideEntries.Count + " entries and tank producer");
            ResumeMatch();
            yield return null;
            void Press(KeyCode key, bool alt = false, bool shift = false, bool control = false)
                => HandleFieldKeys(new FieldKeys(this, alt, shift, control, code => code == key));
            Press(Binding("Build catalog", KeyCode.B));
            if (hudTab != HudTab.Equipment) throw new Exception("Catalog key ignored");
            yield return Capture(directory, "catalog");
            Press(Binding("Main actions", KeyCode.Z));
            if (hudTab != HudTab.Equipment) throw new Exception("Main action key ignored");
            var site = LessonDeposit(commander);
            var extractor = W.Find(0, Role.Extractor);
            KeyCode firstSlot = Binding(deckSlots[0].Name, deckSlots[0].Key);
            CollectDeckSpecs(commander, true);
            int extractorSlot = hudSpecs.IndexOf(extractor);
            if (extractorSlot < 0 || extractorSlot >= DeckSize) throw new Exception("Extractor missing from opening grid");
            Press(Binding(deckSlots[extractorSlot].Name, deckSlots[extractorSlot].Key), alt: !DirectKeys);
            if (Blueprint != extractor || Tool != ActionKind.Build) throw new Exception("Grid did not arm the extractor");
            yield return Capture(directory, "placement");
            Ranges = Sensors = true;
            yield return Capture(directory, "layers");
            Ranges = Sensors = false;
            Send(new Command { Kind = ActionKind.Build, Ids = new[] { commander.Id }, Text = extractor.Id, Pos = site.Pos });
            CancelTool();
            yield return new WaitForSecondsRealtime(.35f);
            if (lessonStep != 1) throw new Exception("Extractor order did not advance the lesson");
            var yard = W.Units.Find(u => u.Owner == 0 && u.Def.Factory == Branch.Land);
            Selected.Clear();
            Selected.Add(yard.Id);
            yield return Capture(directory, "factory");
            if (lessonStep != 2) throw new Exception("Factory selection did not advance the lesson");
            Press(firstSlot, alt: !DirectKeys, shift: true);
            if (DirectKeys) Press(firstSlot, control: true);
            else HudSend(ActionKind.RemoveProduction, text: W.Find(0, Role.Tank).Id);
            yield return new WaitForSecondsRealtime(.3f);
            if (lessonStep != 3) throw new Exception("Training did not advance the lesson");
            if (yard.Queue.Count != 4) throw new Exception("Factory batch and undo left " + yard.Queue.Count);
            KeyCode groupKey = Binding(fieldGroupNames[0], KeyCode.Alpha1);
            Press(groupKey, control: true);
            Selected.Clear();
            Press(groupKey);
            if (Lead != yard) throw new Exception("Control group did not recall the factory");
            toast = "";
            yield return Capture(directory, "production");
            Debug.Log("TIDE PASS Grid placement, factory batch and undo");
            var units = W.Units.FindAll(u => u.Owner == 0 && u.Role == Role.Tank);
            var ids = units.ConvertAll(u => u.Id).ToArray();
            Selected.Clear();
            Selected.AddRange(ids);
            var before = units[0].Pos;
            Send(new Command { Ids = ids, Kind = ActionKind.Formation, Pos = commander.Pos + new Vector2(4, 28) });
            Send(new Command { Ids = ids, Kind = ActionKind.Patrol, Pos = commander.Pos + new Vector2(-20, 35), Append = true });
            yield return new WaitForSecondsRealtime(1.6f);
            if (units[0].Pos == before || units[0].Orders.Count == 0) throw new Exception("Native order did not move the formation");
            yield return Capture(directory, "formation");
            if (lessonStep != 4) throw new Exception("Movement did not advance the lesson");
            StartBattle();
            yield return new WaitForSecondsRealtime(.3f);
            if (W.Coaching) throw new Exception("Failed to start battle");
            Debug.Log("TIDE PASS First orders");
            Selected.Add(commander.Id);
            Selected.Add(yard.Id);
            hudDrawer = HudDrawer.Selection;
            yield return Capture(directory, "selection");
            hudDrawer = HudDrawer.Priorities;
            hudTab = HudTab.Systems;
            yield return Capture(directory, "priorities");
            DismissHudDrawer();
            hudTab = HudTab.Basics;
            var wreck = W.Add(W.Find(-1, Role.Wreck), -1, commander.Pos + new Vector2(4, 6));
            wreck.Salvage = 180;
            wreck.SalvageEnergy = 60;
            Economy = Salvage = true;
            yield return Capture(directory, "salvage");
            Economy = Salvage = false;
            W.Add(W.Specs["0.heavy3"], 0, commander.Pos + Vector2.right * 20);
            W.Add(W.Specs["0.bastion4"], 0, commander.Pos + Vector2.up * 46);
            W.Notify(0, "Rally here", commander.Pos + Vector2.up * 62, true, true);
            CycleChartLayout(false);
            chartSecondary.Center = chartSecondary.Destination = Vector2.one * W.Size / 2;
            chartSecondary.Zoom = chartSecondary.DesiredZoom = ChartFit(chartSecondary);
            yield return Capture(directory, "split");
            CycleChartLayout(false);
            chartPrimary.Center = chartPrimary.Destination = Vector2.one * W.Size / 2;
            chartPrimary.Zoom = chartPrimary.DesiredZoom = ChartFit(chartPrimary);
            yield return Capture(directory, "strategic");
            toast = "";
            Home();
            yield return Capture(directory, "setup");
            toast = "";
            ServicePanel(0);
            yield return Capture(directory, "online");
            ServicePanel(2);
            yield return Capture(directory, "community");
            Begin(new Setup { Mode = Rule.Sandbox, Fog = false }, -1);
            var basePos = W.Get(W.Players[0].Commander).Pos;
            for (int i = 0; i < 14; i++)
                W.Add(W.Find(1, Role.Tank), 1, basePos + new Vector2(-16 + i % 7 * 5, 24 + i / 7 * 5));
            chartPrimary.Zoom = chartPrimary.DesiredZoom = 32;
            chartPrimary.Center = chartPrimary.Destination = basePos + Vector2.up * 10;
            yield return new WaitForSecondsRealtime(2);
            yield return Capture(directory, "contact");
            broadcasting = true;
            yield return Capture(directory, "broadcast");
            UseObserverPerspective(0);
            yield return Capture(directory, "perspective");
            Debug.Log("TIDE OK Player tick=" + W.Tick + " shots=" + W.Shots.Count + " actors=" + W.Units.Count);
            tape = null;
            Application.Quit();
        }

        IEnumerator Capture(string directory, string name)
        {
            yield return null;
            yield return new WaitForEndOfFrame();
            Texture2D tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(directory, name + ".png"), tex.EncodeToPNG());
            Destroy(tex);
            Debug.Log("TIDE capture " + name);
        }
    }
}
