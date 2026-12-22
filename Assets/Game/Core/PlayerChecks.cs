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
            if (Array.IndexOf(args, "-tidelockGuide") >= 0)
            {
                OpenGuide();
                return;
            }
            bool impacts = Array.IndexOf(args, "-tidelockImpacts") >= 0;
            if (impacts || Array.IndexOf(args, "-tidelockWeapons") >= 0)
            {
                OpenGuide(W.Find(0, impacts ? Role.Artillery : Role.Tank));
                if (guideSelected?.Mounts.Length > 0)
                {
                    SelectGuideTab(GuideMode.Weapon);
                    if (impacts)
                    {
                        effectPhase = WeaponPhase.Impact;
                        PreviewPhase(new DemoCycle(guideSelected.Spec, guideSelected.Weapon.Gun));
                    }
                }
                return;
            }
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
            var lobby = LobbyCreateMatch(false).Config;
            if (lobby.StartMass != Setup.InitialMass || lobby.StartEnergy != Setup.InitialEnergy)
                throw new Exception("The scene's lobby reserves differ from a fresh match");
            Debug.Log($"TIDE PASS Lobby reserves {lobby.StartMass} mass, {lobby.StartEnergy} energy");
            if (!InLesson) Begin(Setup.GuidedMatch());
            yield return new WaitForSecondsRealtime(.8f);
            var commander = Lead;
            if (commander == null) throw new Exception("Missing commander");
            yield return Capture(directory, "opening");
            if (!Ranges || !Sensors) throw new Exception("Range and intel overlays should start enabled");
            ServicePanel(3);
            yield return Capture(directory, "shortcuts");
            ResumeMatch();
            OpenGuide();
            for (int i = 0; i < 24; i++) yield return null;
            yield return Capture(directory, "guide");
            if (guideExpanded || guideSelected == null || inspected != guideSelected.Spec)
                throw new Exception("The guide did not start with a visible unit beside the roster");
            ShowGuideGrid(true);
            for (int i = 0; i < 6; i++) yield return null;
            yield return Capture(directory, "guide-grid");
            ShowGuideGrid(false);
            guideQuery = "recon buggy";
            guideDirty = true;
            yield return null;
            yield return Capture(directory, "scout-guide");
            if (guideSelected?.Spec != W.Specs["0.scout1"] || guideSelected.Role != "Land scout")
                throw new Exception("The scout's class name did not find its new role");
            guideQuery = "tank";
            guideDirty = true;
            yield return null;
            yield return Capture(directory, "search");
            if (guideSelected?.Spec.Role != Role.Tank) throw new Exception("Searching the guide for tank returned the wrong type");
            if (GuideProducer(guideSelected.Spec, out _)?.Def.Factory != Branch.Land) throw new Exception("No route from tank to its factory");
            InspectEntry(guideSelected);
            if (guideMode != GuideMode.Movement || guideTarget != null) throw new Exception("Unexpected action on entry");
            demoTime = 5;
            yield return Capture(directory, "guide-movement");
            if (guideMode != GuideMode.Movement || guideTarget != null) throw new Exception("Movement started firing");
            SelectGuideTab(GuideMode.Weapon, 0);
            demoPaused = true;
            demoTime = 1.03f;
            yield return Capture(directory, "guide-flight");
            if (!inspection || inspected != W.Specs["0.tank1"]) throw new Exception("Guide did not open the selected tank");
            demoTime = 1.26f;
            yield return Capture(directory, "guide-impact");
            if (guideTarget == null || guideMode != GuideMode.Weapon) throw new Exception("Weapon tab lost its opponent");
            var mount = guideSelected.Weapon;
            effectPhase = WeaponPhase.Impact;
            PreviewPhase(new DemoCycle(inspected, mount.Gun));
            float pausedTime = demoTime;
            yield return Capture(directory, "guide-loop");
            if (!inspection || !demoPaused || demoTime != pausedTime || signals.GuideRounds.Count != 0)
                throw new Exception("Impact loop lost the paused frame or kept a spent projectile");
            var currentEntry = guideSelected;
            var currentTarget = guideTarget;
            float scroll = guideScroll;
            ToggleGuideFullScreen();
            yield return Capture(directory, "guide-full");
            GuideBack();
            yield return Capture(directory, "guide-restored");
            if (guideExpanded || guideSelected != currentEntry || guideTarget != currentTarget || guideScroll != scroll ||
                !demoPaused || demoTime != pausedTime || guideQuery != "tank" || effectPhase != WeaponPhase.Impact)
                throw new Exception("Returning to the roster lost the search, selection or weapon playback");
            GuideFocus(W.Specs["0.cruiser2"]);
            SelectGuideTab(GuideMode.Weapon, 2);
            yield return Capture(directory, "guide-mounts");
            if (guideExpanded || !guideResults.Contains(guideSelected) || inspected != W.Specs["0.cruiser2"])
                throw new Exception("A unit opened from outside the search was missing from the split view");
            Debug.Log("TIDE PASS Guide " + guideEntries.Count + " entries and tank producer");
            ResumeMatch();
            yield return null;
            void Press(KeyCode key, bool alt = false, bool shift = false, bool control = false)
                => HandleFieldKeys(new FieldKeys(this, alt, shift, control, code => code == key));
            Press(Binding("Build catalog", KeyCode.B));
            if (hudTab != HudTab.Equipment) throw new Exception("Catalog key ignored");
            yield return Capture(directory, "catalog");
            if (hudSpecs[0].Role != Role.Factory || hudSpecs[0].Factory != Branch.Land)
                throw new Exception("Construction should begin with land production");
            Rect orders = HudOrderBounds(true);
            Rect body = DeckBody(HudWorkbenchBounds(orders));
            HudToggleDrawer(HudDrawer.Upgrades);
            yield return Capture(directory, "commander-upgrades", new Vector2(body.xMax - 70, body.y + 12));
            DismissHudDrawer();
            Vector2 PlanPoint(int i) => PlanCell(StripInterior(PlanLane(body)), i).center;
            Vector2 OrderPoint(int x, int y) => OrderCell(orders, new OrderOptions(hudSelected, Local), x, y).center;
            yield return Capture(directory, "orders-hover", OrderPoint(2, 1));
            if (hoveredOrder?.Kind != ActionKind.Attack || Tool.HasValue || hudTab != HudTab.Equipment || Lead != commander)
                throw new Exception("Order hover changed the selection, tool or Build panel");
            HudToggleDrawer(HudDrawer.Map);
            yield return Capture(directory, "orders-map", new Vector2(orders.xMax - 34, orders.y + 12));
            if (hudDrawer != HudDrawer.Map || hudTab != HudTab.Equipment || HudDrawerRect.Overlaps(HudToolRect))
                throw new Exception("Map displaced the orders or build controls");
            DismissHudDrawer();
            Debug.Log("TIDE PASS Actions beside Build, attack preview and map");
            SelectCategory(BuildCategory.Eco);
            yield return Capture(directory, "catalog-eco");
            if (hudSpecs.Count == 0 || hudSpecs.Exists(d => HudCategory(d) != BuildCategory.Eco))
                throw new Exception("Eco filter returned unrelated plans");
            Press(Hot ? KeyCode.B : Binding("Main actions", KeyCode.Z));
            if (hudTab != HudTab.Equipment) throw new Exception("Main action key ignored");
            var site = LessonDeposit(commander);
            var extractor = W.Find(0, Role.Extractor);
            CollectDeckSpecs(commander);
            int extractorSlot = hudSpecs.IndexOf(extractor);
            if (extractorSlot < 0 || extractorSlot >= DeckSize) throw new Exception("Extractor missing from opening grid");
            if (Hot) Press(chords["Extraction"].key);
            else Press(Binding(deckSlots[extractorSlot].Name, deckSlots[extractorSlot].Key), alt: !DirectKeys);
            if (Blueprint != extractor || Tool != ActionKind.Build) throw new Exception("Grid did not arm the extractor");
            Press(Binding("Toggle weapon ranges", KeyCode.F10));
            if (Ranges || !Sensors) throw new Exception("Range shortcut should hide only weapon ranges");
            Press(Binding("Toggle intelligence ranges", KeyCode.F11));
            if (Ranges || Sensors) throw new Exception("Intel shortcut did not hide sensors");
            yield return Capture(directory, "placement");
            ToggleHudLayer(HudLayer.Ranges);
            if (!Ranges || Sensors) throw new Exception("Ranges toggle should restore only weapon ranges");
            ToggleHudLayer(HudLayer.Intel);
            Press(Binding("Map layers", KeyCode.M), alt: true);
            if (!Sensors || hudDrawer != HudDrawer.Layers) throw new Exception("Missing intel or Layers panel");
            Debug.Log("TIDE PASS Range defaults, shortcuts and independent layer toggles");
            yield return Capture(directory, "layers");
            DismissHudDrawer();
            Send(new Command { Kind = ActionKind.Build, Ids = new[] { commander.Id }, Text = extractor.Id, Pos = site.Pos });
            CancelTool();
            yield return new WaitForSecondsRealtime(.35f);
            if (lessonStep != 1) throw new Exception("Extractor order did not advance the lesson");
            var yard = W.Units.Find(u => u.Owner == 0 && u.Def.Factory == Branch.Land);
            Selected.Clear();
            Selected.Add(yard.Id);
            yield return null;
            yield return Capture(directory, "factory");
            int tankSlot = hudSpecs.IndexOf(W.Specs["0.tank1"]);
            if (lessonStep != 2 || hudTab != HudTab.Equipment || tankSlot != 2 || hudSpecs[0].Role != Role.Engineer)
                throw new Exception("Expected engineer first and tank third in the land factory");
            int scoutSlot = hudSpecs.IndexOf(W.Specs["0.scout1"]);
            yield return Capture(directory, "scout-hover", PlanPoint(scoutSlot));
            if (previewSpec != W.Specs["0.scout1"] || RoleTitle(previewSpec) != "Land scout" || Lead != yard || yard.Queue.Count != 0)
                throw new Exception("Land scout hover changed the selection or production");
            if (Hot) SelectBuildTier(2); else Press(KeyCode.Alpha2);
            SelectCategory(BuildCategory.Intel);
            hudDrawer = HudDrawer.Layers;
            yield return null;
            yield return Capture(directory, "locked-hover", PlanPoint(0));
            if (previewSpec != W.Specs["0.mobileradar2"] || !lockedPlans.Contains(previewSpec)) throw new Exception("Missing locked unit preview");
            DismissHudDrawer();
            Press(Binding("Build catalog", KeyCode.B));
            if (hudTab != HudTab.Equipment || hudTier != 0 || hudCategory != BuildCategory.All)
                throw new Exception("Build shortcut did not restore the full factory grid");
            HudToggleDrawer(HudDrawer.Dossier);
            yield return Capture(directory, "unit-hover", new Vector2(HudDrawerRect.x + 60, HudDrawerRect.y + 44));
            DismissHudDrawer();
            if (previewSpec != yard.Def || Lead != yard) throw new Exception("Selected factory preview missing");
            KeyCode tankKey = Binding(deckSlots[tankSlot].Name, deckSlots[tankSlot].Key);
            Press(Hot ? chords["Frontline"].key : tankKey, alt: !DirectKeys, shift: true);
            if (DirectKeys && !Hot) Press(tankKey, control: true);
            else HudSend(ActionKind.RemoveProduction, text: W.Find(0, Role.Tank).Id);
            yield return new WaitForSecondsRealtime(.3f);
            if (lessonStep != 3) throw new Exception("Training did not advance the lesson");
            if (yard.Queue.Count != 4) throw new Exception("Factory batch and undo left " + yard.Queue.Count);
            KeyCode groupKey = Binding(fieldGroupNames[0], KeyCode.Alpha1);
            Press(groupKey, control: true);
            Selected.Clear();
            Press(groupKey, alt: Hot);
            if (Lead != yard) throw new Exception("Control group did not recall the factory");
            toast = "";
            yield return Capture(directory, "production", new Vector2(Width * .5f, Height - DeckHeight + 4));
            if (previewSpec != null)
                throw new Exception("The unit preview persisted after the pointer left its tile");
            hudTab = HudTab.Queue;
            yield return Capture(directory, "queue-hover", new Vector2(body.x + 41, body.y + 120));
            if (previewSpec != W.Specs["0.tank1"] || yard.Queue.Count != 4) throw new Exception("Queue preview changed production");
            Press(Hot ? KeyCode.B : Binding("Main actions", KeyCode.Z));
            if (hudTab != HudTab.Equipment) throw new Exception("The main shortcut did not return to Build");
            yield return Capture(directory, "factory-catalog");
            SelectCategory(BuildCategory.Intel);
            yield return Capture(directory, "factory-intel", PlanPoint(0));
            if (previewSpec != W.Specs["0.scout1"] || yard.Queue.Count != 4)
                throw new Exception("Filtered factory tile did not preview the scout");
            OpenDeckTab(HudTab.Basics);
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
            yield return Capture(directory, "formation", new Vector2(Width * .5f, Height - DeckHeight + 4));
            yield return Capture(directory, "orders-patrol", OrderPoint(1, 0));
            if (hoveredOrder?.Kind != ActionKind.Patrol || Tool.HasValue || !OrdersFocused(Lead))
                throw new Exception("Patrol preview did not preserve field orders");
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
            hudTab = HudTab.Orders;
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
            Begin(new Setup { Mode = Rule.Sandbox, Army = 0, Seats = new[] { new Seat { Name = "Commander" } } });
            Vector2 home = Lead.Pos;
            Selected.Clear();
            Press(Binding("Build catalog", KeyCode.B));
            if (hudSpawnOwner != Local || hudTab != HudTab.Equipment) throw new Exception("Sandbox spawn defaults");
            CollectDeckSpecs(null);
            int tank = hudSpecs.IndexOf(W.Specs["0.tank1"]);
            hudPage = tank / DeckSize;
            ActivateSlot(null, tank % DeckSize, false);
            hudSpawnOwner = NextSpawnEnemy(-1);
            if (Tool != ActionKind.Spawn || hudSpawnOwner < 0) throw new Exception("Sandbox enemy unavailable");
            Cursor = home + Vector2.up * 15;
            IssueArmedOrder(Tool.Value);
            yield return new WaitForSecondsRealtime(.3f);
            var hostile = W.Units.Find(u => u.Owner == hudSpawnOwner && u.Role == Role.Tank);
            if (hostile == null || FieldSelectable(hostile) || W.Allies(Local, hostile.Owner))
                throw new Exception("Sandbox enemy ownership");
            ActivateSlot(null, tank % DeckSize, false);
            yield return Capture(directory, "sandbox-enemy");
            Debug.Log("TIDE PASS Sandbox enemy placement");
            CancelTool();
            Selected.Clear();
            var launcher = W.Add(W.Specs["0.missile2"], Local, home + Vector2.right * 9);
            Selected.Add(launcher.Id);
            SyncDeckSelection();
            yield return null;
            Vector2 launch = new Vector2(orders.xMax - 150, orders.y + 12);
            yield return Capture(directory, "launcher-empty", launch);
            if (hudTab != HudTab.Equipment || hoveredOrder?.Kind != ActionKind.Missile || GridVisible(launcher))
                throw new Exception("Empty launcher lost its action or opened the sandbox spawn grid");
            launcher.Ammo = 1;
            ActivateOrder(ActionKind.Missile);
            yield return Capture(directory, "launch-missile", launch);
            if (Tool != ActionKind.Missile || hudTab != HudTab.Equipment)
                throw new Exception("Launch missile should leave Build open");
            CancelTool();
            Selected.Clear();
            var generator = W.Add(W.Find(0, Role.Generator), Local, home + Vector2.left * 12);
            Selected.Add(generator.Id);
            yield return null;
            yield return Capture(directory, "structure-upgrade", new Vector2(body.xMax - 80, body.y + 40));
            if (hudTab != HudTab.Equipment || previewSpec?.Id != generator.Def.Upgrade)
                throw new Exception("The generator's upgrade is missing from Build");
            W.Refit(generator, W.Find(0, Role.Generator, 3));
            SyncDeckSelection();
            if (hudTab != HudTab.Orders) throw new Exception("Final upgrade did not return to Actions");
            Debug.Log("TIDE PASS Missile actions and structure upgrades in Build");
            Selected.Clear();
            Selected.Add(W.Add(W.Specs["0.frigate1"], 0, new Vector2(250, 250)).Id);
            Selected.Add(W.Add(W.Specs["0.submarine1"], 0, new Vector2(295, 310)).Id);
            Selected.Add(W.Add(W.Specs["0.arty1"], 0, new Vector2(320, 230)).Id);
            Selected.Add(W.Add(W.Specs["0.omni3"], 0, new Vector2(174, 277)).Id);
            chartPrimary.Center = chartPrimary.Destination = new Vector2(246, 259);
            chartPrimary.Zoom = chartPrimary.DesiredZoom = 120;
            yield return new WaitForSecondsRealtime(.25f);
            yield return Capture(directory, "ranges");
            Selected.Clear();
            chartPrimary.Center = chartPrimary.Destination = home + Vector2.up * 10;
            chartPrimary.Zoom = chartPrimary.DesiredZoom = 36;
            Unit engineer = W.Add(W.Find(0, Role.Engineer, 3, Branch.Land), Local, home + Vector2.left * 6);
            Selected.Add(engineer.Id);
            SyncDeckSelection();
            OpenDeckTab(HudTab.Equipment);
            yield return null;
            yield return Capture(directory, "build-categories");
            SelectCategory(BuildCategory.Offense);
            yield return null;
            yield return Capture(directory, "build-offense");
            Selected.Clear();
            Unit plant = W.Add(W.Find(0, Role.Factory, 3, Branch.Land), Local, home + Vector2.right * 15);
            Selected.Add(plant.Id);
            SyncDeckSelection();
            OpenDeckTab(HudTab.Equipment);
            yield return null;
            yield return Capture(directory, "units-categories");
            string[] batch = { "0.scout1", "0.tank1", "0.engineer1", "0.aa1", "0.arty1" };
            plant.Queue.AddRange(batch);
            OpenDeckTab(HudTab.Queue);
            if (!queueByCategory) throw new Exception("Build queues should open grouped by category");
            yield return Capture(directory, "queue-categories", new Vector2(body.x + 41, body.y + 120));
            if (previewSpec != W.Specs["0.tank1"] || !System.Linq.Enumerable.SequenceEqual(plant.Queue, batch))
                throw new Exception("Grouping changed the real production sequence or previewed the wrong slot");
            queueByCategory = false;
            yield return Capture(directory, "queue-sequence", new Vector2(body.x + 41, body.y + 106));
            if (previewSpec != W.Specs["0.scout1"]) throw new Exception("Sequence did not restore the first job");
            Debug.Log("TIDE PASS Build categories and original queue positions");
            Selected.Clear();
            Selected.Add(engineer.Id);
            Selected.Add(W.Add(W.Find(0, Role.Transport), Local, home + Vector2.up * 8).Id);
            SyncDeckSelection();
            yield return Capture(directory, "orders-transport", OrderPoint(8, 1));
            if (hoveredOrder?.Kind != ActionKind.Ferry)
                throw new Exception("Mixed engineer and transport selection hid the last transport order");
            HudToggleDrawer(HudDrawer.Map);
            Selected.Clear();
            yield return Capture(directory, "orders-deselected", new Vector2(205, Height - DeckHeight + 6));
            if (hudDrawer != HudDrawer.None) throw new Exception("Map remained open twice after deselection");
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

        IEnumerator Capture(string directory, string name, Vector2? pointer = null)
        {
            yield return null;
            if (pointer.HasValue)
            {
                windowInput = true;
                windowPoint = new Vector2(pointer.Value.x * UiScale, Screen.height - pointer.Value.y * UiScale);
            }
            yield return new WaitForEndOfFrame();
            Texture2D tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(directory, name + ".png"), tex.EncodeToPNG());
            Destroy(tex);
            Debug.Log("TIDE capture " + name);
        }
    }
}
