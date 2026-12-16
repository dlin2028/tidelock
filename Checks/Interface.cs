using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Tide
{
    public static class Interface
    {
        public static void Run()
        {
            var host = new GameObject("Interface fixture");
            host.SetActive(false);
            var game = host.AddComponent<Game>();
            var camera = host.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 39;
            camera.aspect = 1.6f;
            camera.pixelRect = new Rect(0, 0, 1200, 750);
            try
            {
                using (var world = NewWorld())
                {
                    game.W = world;
                    game.VerifyInterfaceSelection(camera);
                }
                using (var world = NewWorld())
                {
                    game.W = world;
                    game.VerifyInterfaceReadouts(camera);
                    game.VerifyInterfaceConfiguration();
                }
                using (var world = NewWorld())
                {
                    game.W = world;
                    game.VerifyEngineerPlans();
                }
                using (var world = NewWorld())
                {
                    game.W = world;
                    game.VerifyDeckCommands();
                }
                using (var world = NewWorld())
                {
                    game.W = world;
                    game.VerifyDirectKeys();
                }
            }
            finally
            {
                game.W = null;
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        static World NewWorld() => new World(new Setup
        {
            Army = 0, Cap = 1000, Fog = false, StartMass = 20000, StartEnergy = 100000,
            Seats = new[] { new Seat { Name = "Harbor" }, new Seat { Name = "Crest", Team = 1, Faction = 1, Spawn = 1 } }
        });
    }

    public partial class Game
    {
        public void VerifyInterfaceSelection(Camera camera)
        {
            Unit commander = W.Get(W.Players[0].Commander);
            Vector2 home = commander.Pos;
            Vector2 remote = W.Map.Starts[1];
            PrepareInterfaceCamera(camera, home);
            Spec tankSpec = W.Find(0, Role.Tank);
            Unit closeTank = W.Add(tankSpec, 0, home + Vector2.right * 8);
            Unit farTank = W.Add(tankSpec, 0, remote);
            Unit scout = W.Add(W.Find(0, Role.Scout), 0, home + Vector2.right * 13);
            Unit engineer = W.Add(W.Find(0, Role.Engineer), 0, home + Vector2.up * 8);
            Unit busyEngineer = W.Add(engineer.Def, 0, home + Vector2.up * 14);
            Unit idleFactory = W.Add(W.Find(0, Role.Factory, 1, Branch.Land), 0, home + Vector2.one * 18);
            Unit busyFactory = W.Add(idleFactory.Def, 0, home + new Vector2(12, -10));
            Unit upgraded = W.Add(W.Find(0, Role.Factory, 2, Branch.Land), 0, home + new Vector2(25, 7));
            busyEngineer.Orders.Add(new Order { Kind = ActionKind.Move, Pos = busyEngineer.Pos + Vector2.right * 8 });
            W.Issue(new Command { Kind = ActionKind.Train, Ids = new[] { busyFactory.Id }, Text = tankSpec.Id });
            W.Issue(new Command { Kind = ActionKind.Upgrade, Ids = new[] { upgraded.Id }, Text = upgraded.Def.Upgrade });
            Selected.Clear();
            Selected.Add(closeTank.Id);
            SelectFieldMatch(FieldMatch.Blueprint);
            Test.Check("23.03 23.11", Selected.SequenceEqual(new[] { closeTank.Id, farTank.Id }),
                $"Matching blueprint found {Selected.Count} tanks on opposite sides of the estuary, {Vector2.Distance(closeTank.Pos, farTank.Pos):0} world units apart");

            SelectFieldMatch(FieldMatch.Blueprint, true);
            Test.Check("23.10", Selected.SequenceEqual(new[] { closeTank.Id }),
                $"On-screen selection retained {Selected.Count} nearby tank and omitted the distant tank");

            Selected.Clear();
            Selected.Add(upgraded.Id);
            SelectFieldMatch(FieldMatch.Tier);
            Test.Check("23.04", Selected.SequenceEqual(new[] { upgraded.Id }),
                $"Tier {upgraded.Def.Tier} filter selected {Selected.Count} matching factory");

            Selected.Clear();
            Selected.Add(closeTank.Id);
            SelectFieldMatch(FieldMatch.Category);
            Test.Check("23.05", Selected.SequenceEqual(new[] { closeTank.Id, farTank.Id, scout.Id }),
                $"Land combat category selected {Selected.Count} units across tank and scout blueprints");

            SelectFieldMatch(FieldMatch.IdleEngineer);
            Test.Check("23.06", Selected.SequenceEqual(new[] { engineer.Id }),
                $"Found {Selected.Count} idle engineer and excluded engineer {busyEngineer.Id} with a move order");
            SelectFieldMatch(FieldMatch.IdleFactory);
            Test.Check("23.07", Selected.SequenceEqual(new[] { idleFactory.Id }) && busyFactory.Queue.Count == 1 && upgraded.Upgrade.Length > 0,
                $"Found {Selected.Count} idle factory, excluded a factory with {busyFactory.Queue.Count} queued tank and one refitting to {upgraded.Upgrade}");

            SelectFieldMatch(FieldMatch.Commander);
            Test.Check("23.08", Selected.SequenceEqual(new[] { commander.Id }) && chartPilot.Destination == home,
                $"Selected commander {commander.Id} and centered orders on ({home.x:0}, {home.y:0})");

            Selected.Add(idleFactory.Id);
            Selected.Add(closeTank.Id);
            CycleFieldCategory();
            Unit firstCycle = Lead;
            CycleFieldCategory();
            Unit secondCycle = Lead;
            CycleFieldCategory();
            Test.Check("23.09", firstCycle == idleFactory && secondCycle == closeTank && Lead == commander && Selected.Count == 3,
                $"Cycle led with {firstCycle.Role}, {secondCycle.Role}, then {Lead.Role}; kept all {Selected.Count} units");

            int[] mixed = Selected.ToArray();
            SetFieldGroup(0);
            Selected.Clear();
            Selected.Add(farTank.Id);
            RecallFieldGroup(0, true);
            bool additive = Selected.SequenceEqual(new[] { farTank.Id }.Concat(mixed));
            W.Transfer(idleFactory, 1);
            RecallFieldGroup(0, false);
            Test.Check("23.02", additive && Selected.SequenceEqual(new[] { commander.Id, closeTank.Id }),
                $"Saved 3 units, added them to another selection, then recalled {Selected.Count} after ownership transfer");

            Selected.Add(farTank.Id);
            W.Hit(closeTank, 20);
            HudCollectSelection();
            HudTallySelection(out float health, out float max);
            int blueprints = hudComposition.Count;
            int tanks = hudComposition.Count > 1 ? hudComposition[1].Count : 0;
            HudRemoveUnit(closeTank.Id);
            Test.Check("23.13", Selected.SequenceEqual(new[] { commander.Id, farTank.Id }),
                $"Removed tank {closeTank.Id}; kept commander and tank {farTank.Id}");
            HudFilterComposition(tankSpec, false);
            Test.Check("23.12", blueprints == 2 && tanks == 2 && max - health == 20 && Selected.SequenceEqual(new[] { farTank.Id }),
                $"Dossier tallied {blueprints} blueprints, {tanks} tanks and {health:0}/{max:0} health, then isolated tank {farTank.Id}");

            while (W.Players[0].Count < W.Config.Cap) W.Add(tankSpec, 0, remote);
            SelectFieldMatch(FieldMatch.All);
            HudCollectSelection();
            HudTallySelection(out _, out _);
            Test.Check("23.01", Selected.Count == W.Config.Cap && hudSelected.Count == W.Config.Cap &&
                hudComposition.Sum(group => group.Count) == W.Config.Cap && !Selected.Contains(idleFactory.Id),
                $"Selected and tallied {hudSelected.Count} owned units with a {W.Config.Cap}-unit cap");
        }

        public void VerifyInterfaceReadouts(Camera camera)
        {
            Unit commander = W.Get(W.Players[0].Commander);
            Vector2 home = commander.Pos;
            PrepareInterfaceCamera(camera, home);
            Unit construction = W.Add(W.Find(0, Role.Generator), 0, home + new Vector2(-10, 5), .42f);
            Unit fighter = W.Add(W.Find(0, Role.Fighter), 0, home + new Vector2(7, 9));
            Unit radar = W.Add(W.Find(0, Role.Radar), 0, home + new Vector2(-7, 11));
            Unit shielded = W.Add(W.Find(0, Role.Shield, 2), 0, home + new Vector2(13, 13));
            Unit launcher = W.Add(W.Find(0, Role.Missile, 2), 0, home + new Vector2(10, 18));
            Spec target = W.Find(1, Role.Tank);
            for (int i = 0; i < 3; i++)
            {
                Unit combatant = W.Add(target, 1, home + new Vector2(18, i * 3));
                W.Hit(combatant, combatant.MaxHP * 2, commander.Id);
            }

            W.Hit(commander, 70);
            W.Issue(new Command { Kind = ActionKind.Enhance, Ids = new[] { commander.Id }, Value = (int)Enhancement.Regen });
            W.Issue(new Command { Kind = ActionKind.Move, Ids = new[] { fighter.Id }, Pos = home + Vector2.one * 22 });
            W.Issue(new Command { Kind = ActionKind.Ammo, Ids = new[] { launcher.Id } });
            Selected.Clear();
            Selected.Add(commander.Id);
            HudCollectSelection();
            HudSetPriority(3);
            var request = pending.SingleOrDefault();
            W.Step(pending.ToArray());
            pending.Clear();
            for (int i = 0; i < 8; i++) W.Step(Array.Empty<Command>());

            HudTallySelection(out float hp, out float max);
            HudReadout commanderReadout = ReadHudUnit(commander);
            HudReadout constructionReadout = ReadHudUnit(construction);
            HudReadout fighterReadout = ReadHudUnit(fighter);
            HudReadout shieldReadout = ReadHudUnit(shielded);
            HudReadout missileReadout = ReadHudUnit(launcher);

            Test.Check("23.14", hp > 0 && hp < max && hp == commander.HP && max == commander.MaxHP,
                $"Selected commander health meter reads {hp:0}/{max:0} after damage");
            Test.Check("23.15", shieldReadout.ShieldMax > 0 && shielded.Shield > 0 && shielded.Shield <= shieldReadout.ShieldMax,
                $"Shield meter uses real charge {shielded.Shield:0}/{shieldReadout.ShieldMax:0}");
            Test.Check("23.16", commanderReadout.Rank > 0 && commander.Kills == 3 && commanderReadout.Rank == commander.Level,
                $"Three kills produced dossier veterancy rank {commanderReadout.Rank}");
            Test.Check("23.17", Mathf.Approximately(constructionReadout.Construction, .42f) && constructionReadout.Status.Contains("42%"),
                $"Generator construction meter reads {constructionReadout.Construction:P0} with status {constructionReadout.Status}");
            Test.Check("23.18", commanderReadout.Project > 0 && commanderReadout.Project < 1 && commanderReadout.Status.StartsWith("Enhancement"),
                $"Active regeneration enhancement shows {commanderReadout.Project:P0} and status {commanderReadout.Status}");
            Test.Check("23.20", fighterReadout.FuelMax > 0 && fighter.Fuel < fighterReadout.FuelMax,
                $"Airborne fighter fuel reads {fighter.Fuel:0.0}/{fighterReadout.FuelMax:0.0} after movement");
            Test.Check("23.27", request?.Kind == ActionKind.Priority && request.Value == 3 && commander.Priority == 3,
                $"Targeting choice {hudPriorities[3]} dispatched through the HUD and set priority {commander.Priority}");

            using (var signals = new Signals(W))
            {
                Ranges = Sensors = Economy = Salvage = false;
                var baseline = signals.InterfaceOverlayGeometry(this, camera);
                ToggleHudLayer(HudLayer.Economy);
                var economy = signals.InterfaceOverlayGeometry(this, camera);
                ToggleHudLayer(HudLayer.Economy);
                ToggleHudLayer(HudLayer.Salvage);
                var salvage = signals.InterfaceOverlayGeometry(this, camera);
                ToggleHudLayer(HudLayer.Salvage);
                ToggleHudLayer(HudLayer.Intel);
                var intel = signals.InterfaceOverlayGeometry(this, camera);
                ToggleHudLayer(HudLayer.Intel);
                ToggleHudLayer(HudLayer.Ranges);
                var ranges = signals.InterfaceOverlayGeometry(this, camera);
                Test.Check("23.21", economy.labels > baseline.labels,
                    $"Economy overlay added {economy.labels - baseline.labels} deposit or economy labels");
                Test.Check("23.22", salvage.vertices > baseline.vertices && salvage.labels > baseline.labels,
                    $"Reclaim overlay added {salvage.labels - baseline.labels} salvage labels and {salvage.vertices - baseline.vertices} mesh vertices");
                Test.Check("23.23", intel.vertices > baseline.vertices && radar.Ready,
                    $"Radar and vision overlay added {intel.vertices - baseline.vertices} mesh vertices");
                Test.Check("23.24", ranges.vertices > baseline.vertices,
                    $"Selected commander weapon range added {ranges.vertices - baseline.vertices} mesh vertices");
            }

            for (int i = 0; i < 420 && launcher.Ammo == 0; i++) W.Step(Array.Empty<Command>());
            HudReadout loadedReadout = ReadHudUnit(launcher);
            W.Issue(new Command { Kind = ActionKind.Missile, Ids = new[] { launcher.Id }, Pos = launcher.Pos + Vector2.right * 25 });
            HudReadout firedReadout = ReadHudUnit(launcher);
            Test.Check("23.19", missileReadout.AmmoMax > 0 && missileReadout.Ammo == 0 && loadedReadout.Ammo == 1 &&
                firedReadout.Ammo == 0 && W.Shots.Any(shot => shot.Source == launcher.Id && shot.Gun.Kind == ShotKind.Tactical),
                $"Tactical launcher indicator advanced {missileReadout.Ammo} to {loadedReadout.Ammo} to {firedReadout.Ammo} out of {loadedReadout.AmmoMax} as a round was built and fired");
        }

        public void VerifyEngineerPlans()
        {
            Vector2 Site(Spec plan)
            {
                if (plan.Role == Role.Extractor)
                    return W.Map.Deposits.First(d => d.Kind == DepositKind.Mass && W.CanPlace(plan, d.Pos)).Pos;
                for (int x = 15; x < W.Size; x += 20)
                for (int z = 15; z < W.Size; z += 20)
                {
                    var point = W.Snap(plan, new Vector2(x, z));
                    if (W.CanPlace(plan, point)) return point;
                }
                throw new InvalidOperationException("No legal site for " + plan.Id);
            }

            var failures = new List<string>();
            pending.Clear();
            var branches = new[] { Branch.Land, Branch.Air, Branch.Naval };
            var home = W.Get(W.Players[Local].Commander).Pos;
            int orders = 0, shortcuts = 0;
            for (int faction = 0; faction < W.Factions.Count; faction++)
            {
                var plans = W.Specs.Values.Where(d => d.Faction == faction && d.Building && d.Tier <= 2).ToArray();
                var workers = branches.Select(branch => W.Add(W.Find(faction, Role.Engineer, 2, branch), Local, home)).ToArray();
                foreach (bool supports in new[] { false, true })
                {
                    if (supports)
                        foreach (Spec hq in plans.Where(d => d.HQ)) W.Add(hq, Local, Site(hq));
                    foreach (Unit worker in workers)
                    {
                        Selected.Clear();
                        Selected.Add(worker.Id);
                        CancelTool();
                        SyncDeckSelection();
                        foreach (var (slot, branch) in new[] { (0, Branch.None), (5, Branch.Air), (6, Branch.Naval), (8, Branch.Land) })
                        {
                            var expected = branch == Branch.None ? W.Find(faction, Role.Extractor, 2)
                                : plans.Single(d => d.HQ && d.Factory == branch);
                            ActivateSlot(worker, slot, false);
                            bool armed = Blueprint == expected;
                            ActivateSlot(worker, slot, false);
                            if (armed && Tool == ActionKind.Build && Blueprint == expected) shortcuts++;
                            else failures.Add(worker.Def.Id + " quick " + expected.Id);
                        }

                        BrowseCatalog(worker, 1);
                        int pages = CollectDeckSpecs(worker, true);
                        var expectedPlans = plans.Where(d => supports || !d.Support).ToHashSet();
                        if (!expectedPlans.SetEquals(hudSpecs) || hudSpecs.Count != expectedPlans.Count)
                            failures.Add(worker.Def.Id + " catalog " + string.Join(",", expectedPlans.Except(hudSpecs).Select(d => d.Id)));
                        for (int page = 0; page < pages; page++)
                        {
                            if (page > 0) BrowseCatalog(worker, 1);
                            for (int slot = 0; slot < DeckSize && page * DeckSize + slot < hudSpecs.Count; slot++)
                            {
                                Spec d = hudSpecs[page * DeckSize + slot];
                                if (d.Support != supports) continue;
                                CancelTool();
                                ActivateSlot(worker, slot, false);
                                if (Blueprint != d || Tool != ActionKind.Build)
                                {
                                    failures.Add(worker.Def.Id + " slot " + d.Id);
                                    continue;
                                }
                                if (d.Tier != 2) continue;
                                Vector2 site = Site(d);
                                PlaceConstruction(site, site, false, false, false);
                                if (pending.Count == 1) W.Issue(pending[0]);
                                if (pending.Count == 1 && pending[0].Ids.SequenceEqual(new[] { worker.Id }) &&
                                    worker.First?.Kind == ActionKind.Build && worker.First.Text == d.Id && worker.First.Pos == site)
                                    orders++;
                                else failures.Add(worker.Def.Id + " order " + d.Id);
                                pending.Clear();
                            }
                        }
                    }
                }
            }
            CancelTool();
            Test.Check("20.08 22.18", failures.Count == 0 && orders >= 4 * 3 * 21,
                failures.Count > 0 ? string.Join(", ", failures) :
                $"All three engineer branches across four factions placed {orders} T2 orders via All buildings, including supports after HQs. {shortcuts} repeated quick slots retained the T2 plan");
        }

        public void VerifyDeckCommands()
        {
            Unit commander = W.Get(W.Players[Local].Commander);
            void Select(Unit u)
            {
                Selected.Clear();
                Selected.Add(u.Id);
                CancelTool();
                SyncDeckSelection();
            }

            Select(commander);
            bool builds = true;
            var roles = new[] { Role.Extractor, Role.Wall, Role.Generator, Role.Radar, Role.Turret,
                Role.Factory, Role.Factory, Role.AA, Role.Factory, Role.Hydro };
            for (int i = 0; i < roles.Length; i++)
            {
                CancelTool();
                ActivateSlot(commander, i, false);
                builds &= Tool == ActionKind.Build && Blueprint?.Role == roles[i] && W.CanMake(commander, Blueprint);
                if (roles[i] == Role.Factory) builds &= Blueprint?.Factory == (i == 5 ? Branch.Air : i == 6 ? Branch.Naval : Branch.Land);
            }
            Test.Check("22.18", builds, "Ten builder slots selected on the commander, including land, sea and air production");
            CancelTool();
            BrowseCatalog(commander, 1);
            BrowseCatalog(commander, 1);
            ActivateSlot(commander, 0, false);
            bool second = hudPage == 1 && hudSpecs.Count > DeckSize && Blueprint == hudSpecs[DeckSize];
            BrowseCatalog(commander, -1);
            ActivateSlot(commander, 0, false);
            Test.Check("22.20", second && hudPage == 0 && Blueprint == hudSpecs[0],
                "Next and previous catalog shortcuts armed the first visible blueprint on each page");

            int available = 0, locked = 0;
            var failures = new List<string>();
            for (int faction = 0; faction < 4; faction++)
            foreach (Branch branch in new[] { Branch.Land, Branch.Air, Branch.Naval })
            for (int tier = 1; tier <= 3; tier++)
            {
                Unit yard = W.Add(W.Find(faction, Role.Factory, tier, branch), Local, commander.Pos + new Vector2(10 * tier, 10 + faction));
                Select(yard);
                CollectDeckSpecs(yard, false);
                if (hudTab != HudTab.Basics || hudSpecs.Count != DeckSize || hudSpecs.Distinct().Count() != DeckSize)
                    failures.Add(yard.Def.Id + " layout");
                for (int slot = 0; slot < DeckSize; slot++)
                {
                    Spec shown = hudSpecs[slot];
                    ActivateSlot(yard, slot, false);
                    if (W.CanMake(yard, shown))
                    {
                        available++;
                        if (pending.Count != 1 || pending[0].Kind != ActionKind.Train || pending[0].Text != shown.Id ||
                            !pending[0].Ids.SequenceEqual(new[] { yard.Id })) failures.Add(yard.Def.Id + " train " + slot);
                    }
                    else
                    {
                        locked++;
                        if (shown == null || pending.Count != 0) failures.Add(yard.Def.Id + " locked/empty " + slot);
                    }
                    pending.Clear();
                }
            }
            Test.Check("22.18", failures.Count == 0 && available > 0 && locked > 0,
                failures.Count > 0 ? string.Join(", ", failures) :
                $"Checked four factions, three branches and three tiers. {available} slots queued the displayed unit and {locked} locked slots did nothing");

            Unit land = W.Add(W.Find(0, Role.Factory, 1, Branch.Land), Local, commander.Pos + Vector2.left * 13);
            Unit other = W.Add(land.Def, Local, commander.Pos + Vector2.up * 13);
            Unit tank = W.Add(W.Find(0, Role.Tank), Local, commander.Pos + Vector2.right * 13);
            Select(land);
            Selected.Add(other.Id);
            Selected.Add(tank.Id);
            ActivateSlot(SyncDeckSelection(), 0, true);
            ActivateSlot(land, 1, false);
            HudSend(ActionKind.RemoveProduction, text: tank.Def.Id);
            HudSend(ActionKind.RemoveProduction, text: tank.Def.Id);
            ActivateUtility(land, ActionKind.Repeat);
            ActivateUtility(land, ActionKind.Pause);
            foreach (var command in pending) W.Issue(command);
            pending.Clear();
            bool QueueOK(Unit u) => u.Queue.Count == 4 && u.Queue.Take(3).All(t => t == tank.Def.Id) &&
                W.Specs[u.Queue.Last()].Role == Role.Engineer && u.Repeat && u.Paused;
            Test.Check("22.16 21.30", QueueOK(land) && QueueOK(other) && !tank.Paused && !tank.Repeat && tank.Queue.Count == 0,
                $"Batched five tanks and one engineer, then removed two tanks before simulation advanced. Factory queues have {land.Queue.Count} and {other.Queue.Count} units. The selected tank ignored work controls");
            ActivateUtility(land, ActionKind.Rally);
            bool rally = Tool == ActionKind.Rally;
            Select(tank);
            ActivateUtility(tank, ActionKind.Stance);
            foreach (var command in pending) W.Issue(command);
            pending.Clear();
            ActivateUtility(tank, ActionKind.Priority);
            Test.Check("23.27", rally && Tool == null && tank.Stance == 1 && hudDrawer == HudDrawer.Priorities,
                "Switching from a factory to a tank cleared the rally tool. The tank switched to return fire and opened target priorities");
            Select(land);
            Replay = true;
            ActivateSlot(land, 0, true);
            ActivateUtility(land, ActionKind.Pause);
            Test.Check("29.18", pending.Count == 0, "During replay the production and pause shortcuts issued no commands");
            Replay = false;
            void Press(KeyCode key, bool alt = false, bool shift = false, bool control = false)
                => HandleFieldKeys(new FieldKeys(this, alt, shift, control, code => code == key));
            Keys.Clear();
            RegisterDeckKeys();
            Select(commander);
            Press(KeyCode.Alpha1, control: true);
            Select(land);
            Press(KeyCode.Alpha2, control: true);
            Press(KeyCode.Alpha1);
            Press(KeyCode.Q, alt: true);
            bool extractor = Lead == commander && Tool == ActionKind.Build && Blueprint?.Role == Role.Extractor;
            Press(KeyCode.Alpha2);
            Press(KeyCode.Q, alt: true, shift: true);
            bool batch = Lead == land && pending.Count == 5 && pending.All(c => c.Kind == ActionKind.Train &&
                c.Text == tank.Def.Id && c.Ids.SequenceEqual(new[] { land.Id }));
            pending.Clear();
            Press(KeyCode.Z, alt: true);
            Press(KeyCode.C, alt: true);
            Press(KeyCode.V, alt: true);
            bool utilities = Tool == ActionKind.Rally && pending.Select(c => c.Kind).SequenceEqual(new[] { ActionKind.Repeat, ActionKind.Pause });
            pending.Clear();
            CancelTool();
            Press(KeyCode.B);
            bool catalog = hudTab == HudTab.Equipment;
            Press(KeyCode.Period);
            bool queue = hudTab == HudTab.Queue;
            Press(KeyCode.Comma);
            bool systems = hudTab == HudTab.Systems;
            Press(KeyCode.Z);
            Test.Check("22.18 23.02", extractor && batch && utilities && catalog && queue && systems && hudTab == HudTab.Basics,
                "Recalled commander and factory in sequence, armed an extractor, queued five tanks, toggled repeat and pause, armed rally, then switched between four panels");
            chatOpen = true;
            Press(KeyCode.Q, alt: true);
            chatOpen = false;
            panel = 3;
            Press(KeyCode.X);
            panel = -1;
            OrdersBlocked = true;
            Press(KeyCode.Alpha1);
            OrdersBlocked = false;
            Press(KeyCode.Q, alt: true, control: true);
            bool blocked = pending.Count == 0 && Tool == null && Lead == land;
            Select(tank);
            Press(KeyCode.X);
            bool attack = Tool == ActionKind.Attack;
            Press(KeyCode.F);
            Test.Check("23.25", blocked && attack && Tool == ActionKind.Advance,
                "Suppressed grid, selection and field orders in chat, controls and blocked input. X armed attack, F armed attack-move");

            Keys["Camera bookmark 1"] = KeyCode.Alpha1;
            Keys[fieldTemplateNames[4]] = KeyCode.Alpha5;
            Test.Check("23.25", BindingConflict(deckSlots[0].Name, KeyCode.Alpha5) != null &&
                BindingConflict(fieldTemplateNames[4], Keys[deckSlots[0].Name]) != null &&
                BindingConflict(fieldTemplateNames[0], KeyCode.Alpha1) == null &&
                BindingConflict("Grid 1 · Extractor", Binding("Grid 3 · Generator", KeyCode.E)) != null &&
                BindingConflict("Attack order", KeyCode.Return) != null && ActionKey(ActionKind.Attack) == BindingLabel("Attack order", KeyCode.X),
                "Rejected duplicate Alt slots, Shift conflicts with templates and the chat key. Kept bookmarks compatible. Attack badge matches its field order");
        }

        public void VerifyDirectKeys()
        {
            SetKeyLayout(true);
            string[] preferences = Keys.Keys.Select(KeyPreference).ToArray();
            var previous = preferences.Where(PlayerPrefs.HasKey).ToDictionary(key => key, key => PlayerPrefs.GetInt(key));
            try
            {
                foreach (var key in previous.Keys) PlayerPrefs.DeleteKey(key);
                SetKeyLayout(true);
                CheckDefaultLayout();
            }
            finally
            {
                foreach (string key in preferences)
                    if (previous.TryGetValue(key, out int value)) PlayerPrefs.SetInt(key, value);
                    else if (PlayerPrefs.HasKey(key)) PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }

        void CheckDefaultLayout()
        {
            void Tap(KeyCode key, bool shift = false, bool ctrl = false, bool alt = false, bool pan = false)
                => HandleFieldKeys(new FieldKeys(this, alt, shift, ctrl, code => code == key, pan));

            var conflicts = Keys.Where(p => BindingConflict(p.Key, p.Value) != null)
                .Select(p => p.Key + " " + p.Value + " " + BindingConflict(p.Key, p.Value)).ToArray();
            Test.Check("23.25", conflicts.Length == 0,
                conflicts.Length == 0 ? "Direct bindings have no overlapping defaults within a context" : string.Join(", ", conflicts));

            Unit commander = W.Get(W.Players[Local].Commander);
            Unit Make(Role role, int x, Branch branch = Branch.None, int owner = 0) =>
                W.Add(W.Find(owner, role, 1, branch), owner, commander.Pos + Vector2.right * x);
            Unit yard = Make(Role.Factory, 10, Branch.Land), second = Make(Role.Factory, 14, Branch.Land);
            Unit air = Make(Role.Factory, 18, Branch.Air), sea = Make(Role.Factory, 22, Branch.Naval);
            Unit tank = Make(Role.Tank, 25);
            Unit left = Make(Role.Engineer, -5), right = Make(Role.Engineer, -10);
            Make(Role.Tank, 32, owner: 1);
            Make(Role.Engineer, 34, owner: 1);

            Tap(KeyCode.BackQuote);
            Tap(KeyCode.Q);
            bool placement = Lead == commander && Blueprint?.Role == Role.Extractor && SlotLabel(0) == "Q";
            Tap(KeyCode.E);
            placement &= Blueprint?.Role == Role.Generator;
            Tap(KeyCode.F);
            placement &= Blueprint?.Factory == Branch.Land;
            Tap(KeyCode.O);
            Tap(KeyCode.A);
            bool orders = Tool == ActionKind.Advance && Blueprint == null && ActionKey(ActionKind.Advance) == "A";
            Tap(KeyCode.Tab);
            Tap(KeyCode.A);
            bool grid = Blueprint?.Factory == Branch.Air && ActionKey(ActionKind.Advance) == "Alt+A";
            Tap(KeyCode.A, alt: true);
            Test.Check("22.18 23.25", placement && orders && grid && Tool == ActionKind.Advance,
                "Q E F armed the displayed projects. A changed from attack-move in Orders to air factory on the main grid. Alt+A armed attack-move over the grid");

            Tap(KeyCode.Z);
            int first = Lead.Id;
            Tap(KeyCode.Z);
            bool cycle = Lead.Id != first && Lead.Role == Role.Engineer && Selected.Count == 1;
            Tap(KeyCode.Z, shift: true);
            Test.Check("23.06 23.25", cycle && Selected.Contains(left.Id) && Selected.Contains(right.Id) &&
                Selected.All(id => W.Get(id).Role == Role.Engineer && W.Get(id).Owner == Local && FieldIdle(W.Get(id))),
                "Z cycled idle engineers and Shift+Z selected all ready local idle engineers");

            Tap(KeyCode.X);
            bool land = Lead.Def.Factory == Branch.Land && Selected.Contains(yard.Id) && Selected.Contains(second.Id);
            Tap(KeyCode.Alpha1, ctrl: true);
            Tap(KeyCode.Q, shift: true);
            Tap(KeyCode.Q, ctrl: true);
            Tap(KeyCode.N);
            Tap(KeyCode.M);
            Tap(KeyCode.V);
            bool rally = Tool == ActionKind.Rally;
            foreach (var command in pending) W.Issue(command);
            pending.Clear();
            Test.Check("22.16 21.30", land && rally && yard.Queue.Count == 4 && second.Queue.Count == 4 && yard.Paused && yard.Repeat,
                $"X selected land factories. Shift+Q then Ctrl+Q left {yard.Queue.Count} and {second.Queue.Count} tanks. N M V controlled repeat, pause and rally");
            Tap(KeyCode.X);
            bool branches = Selected.Contains(air.Id) && Lead.Def.Factory == Branch.Air;
            Tap(KeyCode.X);
            branches &= Selected.Contains(sea.Id) && Lead.Def.Factory == Branch.Naval;
            Tap(KeyCode.X);
            branches &= Selected.Contains(yard.Id);
            Tap(KeyCode.X, shift: true);
            Test.Check("23.07 23.25", branches && !Selected.Contains(yard.Id) && Selected.Contains(air.Id) && Selected.Contains(sea.Id),
                "X cycled through air, naval and busy land factories. Shift+X excluded the busy factory");

            Tap(KeyCode.C);
            bool army = Selected.Contains(tank.Id) && Selected.All(id => W.Get(id).Owner == Local &&
                W.Get(id).Def.Guns.Length > 0 && !W.Get(id).Def.Building && !W.Get(id).Def.Builder && W.Get(id).Role != Role.Commander);
            Tap(KeyCode.A);
            bool advance = Tool == ActionKind.Advance && ActionKey(ActionKind.Advance) == "A";
            Tap(KeyCode.S);
            bool stop = Tool == null && pending.Count == 1 && pending[0].Kind == ActionKind.Stop;
            pending.Clear();
            Tap(KeyCode.D);
            Test.Check("23.25", army && advance && stop && Tool == ActionKind.Attack,
                "C selected local combat units and left builders behind. A armed attack-move, S issued one stop and D armed attack");
            CancelTool();
            Tap(KeyCode.N);
            Tap(KeyCode.R);
            Test.Check("23.27", hudDrawer == HudDrawer.None && Tool == null && pending.Count == 1 &&
                pending[0].Kind == ActionKind.Priority && pending[0].Value == 3,
                "N then R picked the fourth priority without arming a ground order");
            pending.Clear();
            Tap(KeyCode.Alpha1);
            Tap(KeyCode.Q, shift: true, ctrl: true);
            foreach (var command in pending) W.Issue(command);
            pending.Clear();
            Test.Check("22.16 23.02", Lead.Def.Factory == Branch.Land && yard.Queue.Count == 0 && second.Queue.Count == 0,
                "Group 1 restored land factories. Ctrl+Shift+Q removed up to five matching entries per queue");

            Tap(KeyCode.C);
            Cursor = commander.Pos + Vector2.right * 20;
            int cycles = 0;
            void SubmitPending()
            {
                foreach (var command in pending) W.Issue(command);
                pending.Clear();
            }
            for (; cycles < 100; cycles++)
            {
                Tap(KeyCode.X);
                Tap(KeyCode.Q, shift: true);
                Tap(KeyCode.C);
                Tap(KeyCode.A);
                if (Tool != ActionKind.Advance) break;
                IssueArmedOrder(Tool.Value);
                SubmitPending();
                if (yard.Queue.Count != 5 || second.Queue.Count != 5 || air.Queue.Count != 0 || sea.Queue.Count != 0 ||
                    tank.Orders.Count != 1 || tank.Orders[0].Kind != ActionKind.Advance || commander.Orders.Count != 0) break;
                Tap(KeyCode.S);
                Tap(KeyCode.Alpha1);
                Tap(KeyCode.Q, shift: true, ctrl: true);
                Tap(KeyCode.C);
                SubmitPending();
                if (yard.Queue.Count != 0 || second.Queue.Count != 0 || tank.Orders.Count != 0 ||
                    !Selected.Contains(tank.Id) || Tool != null) break;
            }
            Test.Check("22.16 23.25", cycles == 100,
                $"{cycles}/100 consecutive input cycles queued five tanks per land factory, issued attack-move, stopped and cleared the batch without changing other branches");

            Tap(KeyCode.BackQuote);
            Tap(KeyCode.Q, pan: true);
            Tap(KeyCode.W, pan: true);
            bool safe = Tool == null && !CameraChord(false) && CameraChord(true);
            chatOpen = true;
            Tap(KeyCode.C);
            chatOpen = false;
            panel = 3;
            Tap(KeyCode.X);
            panel = -1;
            Replay = true;
            Tap(KeyCode.Q);
            Replay = false;
            Test.Check("23.25 29.18", safe && Tool == null && Lead == commander && pending.Count == 0,
                "Space camera input, chat, controls and replay suppressed Direct actions");

            Tap(KeyCode.C);
            Tap(KeyCode.L);
            Test.Check("23.25", Tool == null, "Ferry did not arm for a combat group without transport capacity");
            Tap(KeyCode.BackQuote);
            string slot = deckSlots[0].Name;
            Test.Check("22.20 23.25", BindingConflict(slot, KeyCode.W) != null &&
                BindingConflict(slot, KeyCode.Z) != null && BindingConflict(slot, KeyCode.P) != null &&
                BindingConflict(slot, KeyCode.Q) == null && BindingConflict("Cycle stance", KeyCode.V) == null,
                "Direct rejects a duplicate tile, selection key or pause key but allows reuse across contexts");
            string alternate = deckSlots[1].Name;
            rebind = slot;
            ChangeBinding(KeyCode.W);
            bool offered = swapWith == alternate && SlotKey(0) == "Q";
            ChangeBinding(KeyCode.W);
            SetKeyLayout(true);
            Tap(KeyCode.W);
            Test.Check("22.20 23.25", offered && SlotKey(0) == "W" && SlotKey(1) == "Q" &&
                Blueprint?.Role == Role.Extractor && Binding("Patrol order", KeyCode.W) == KeyCode.W,
                "A confirmed Q/W swap survived a layout reload and still left combat W bound to patrol");
            Keys[slot] = KeyCode.F13;
            Tap(KeyCode.F13);
            bool rebound = SlotLabel(0) == "F13" && Blueprint?.Role == Role.Extractor;
            SetKeyLayout(false);
            Tap(KeyCode.Q, alt: true);
            Test.Check("22.20", rebound && SlotLabel(0) == "Alt+Q" && Blueprint?.Role == Role.Extractor && CameraChord(false),
                "A rebound Direct tile and its badge switched together. Classic restored Alt+Q and unmodified camera keys");
        }

        public void VerifyInterfaceConfiguration()
        {
            const string action = "Select matching blueprint";
            const string key = "key." + action;
            bool exists = PlayerPrefs.HasKey(key);
            int original = PlayerPrefs.GetInt(key, 0);
            try
            {
                Bind(action, KeyCode.F10);
                Keys.Clear();
                Key(action, KeyCode.F5);
                string hint = HudShortcut(action, KeyCode.F5);
                Test.Check("23.25", Keys[action] == KeyCode.F10 && hint.EndsWith("F10"),
                    $"Persisted {action} as {Keys[action]} and updated the actual selection tooltip");
            }
            finally
            {
                if (exists) PlayerPrefs.SetInt(key, original);
                else PlayerPrefs.DeleteKey(key);
            }

            Mods.Style(this, new[] { new ModPack
            {
                Id = "interface-fixture", Name = "Interface Fixture", UI = new ModInterface
                {
                    Accent = "#EDB848", Label = "Harbor Watch", Show = new[] { "Economy" },
                    Keys = new[] { new ModKey { Action = action, Key = "F8" } }
                }
            } });
            Color32 accent = Mods.Accent(this, hudTeal);
            Test.Check("23.26", HudBrand() == "Harbor Watch" && accent.r == 0xED && accent.g == 0xB8 && accent.b == 0x48 &&
                Economy && Keys[action] == KeyCode.F8,
                $"UI pack set the HUD title to {HudBrand()}, accent #{accent.r:X2}{accent.g:X2}{accent.b:X2}, economy layer {Economy} and hotkey {Keys[action]}");
            Mods.Style(this, Array.Empty<ModPack>());
        }

        void PrepareInterfaceCamera(Camera camera, Vector2 home)
        {
            Alpha = 1;
            camera.transform.SetPositionAndRotation(new Vector3(home.x, 130, home.y), Quaternion.Euler(90, 0, 0));
            chartPilot = chartPrimary = new ChartCamera { Camera = camera, Center = home, Destination = home };
        }
    }

    public sealed partial class Signals
    {
        public (int vertices, int labels) InterfaceOverlayGeometry(Game game, Camera camera)
        {
            using var frame = new CameraFrame();
            selectedIds.Clear();
            foreach (int id in game.Selected) selectedIds.Add(id);
            frame.Begin(camera, new Rect(0, 0, 1200, 750));
            DrawTactical(game, camera, 1f, frame);
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var buffer = (SignalMesh)typeof(SignalCanvas).GetField("mesh", flags).GetValue(frame.Canvas);
            var vertices = (List<Vector3>)typeof(SignalMesh).GetField("vertices", flags).GetValue(buffer);
            return (vertices.Count, frame.Labels.Count);
        }
    }
}
