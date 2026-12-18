using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public partial class Game
    {
        readonly struct HudAbility
        {
            public readonly ActionKind Kind;
            public readonly HudIcon Icon;
            public readonly string Label, Tip, Text;
            public readonly int Value;
            public readonly bool Active, Ready, LeadOnly;

            public HudAbility(ActionKind kind, HudIcon icon, string label, string tip, bool ready = true,
                bool active = false, int value = 0, string text = "", bool leadOnly = false)
            {
                Kind = kind;
                Icon = icon;
                Label = label;
                Tip = tip;
                Ready = ready;
                Active = active;
                Value = value;
                Text = text;
                LeadOnly = leadOnly;
            }
        }

        readonly List<HudAbility> hudAbilities = new List<HudAbility>();
        readonly List<Unit> hudBuilders = new List<Unit>();
        readonly HashSet<(Spec, bool)> hudBuilderTypes = new HashSet<(Spec, bool)>();

        static Rect PlanLane(Rect body) => new Rect(body.x, body.y + 30, body.width, (body.height - 34) / 2);
        static Rect StripInterior(Rect row) => new Rect(row.x + 27, row.y + 2, row.width - 54, row.height - 4);

        // Page each lane independently. Changing build filters never moves the queue.
        Rect HudStripRow(Rect row, ref int page, int pages)
        {
            page = Mathf.Clamp(page, 0, pages - 1);
            HudWheel(row, ref page, pages);
            Ink.Box(row, Ink.Fade(hudDeep, .87f));
            Ink.Border(row, hudRule);
            bool turn = pages > 1;
            string counter = turn ? (page + 1) + " / " + pages : "";
            bool Arrow(bool next)
            {
                Rect button = new Rect(next ? row.xMax - 23 : row.x, row.y, 23, row.height);
                bool clicked = HudPress(button, false, turn, turn ? (next ? "Next" : "Previous") + " page  •  " + counter : null);
                Vector2 c = button.center;
                float sign = next ? 1 : -1;
                var ink = turn ? hudGold : hudRule;
                Ink.LineTo(c + new Vector2(-3 * sign, -6), c + new Vector2(3 * sign, 0), ink, 2);
                Ink.LineTo(c + new Vector2(3 * sign, 0), c + new Vector2(-3 * sign, 6), ink, 2);
                return clicked;
            }
            if (Arrow(false)) page = (page + pages - 1) % pages;
            if (Arrow(true)) page = (page + 1) % pages;
            return StripInterior(row);
        }

        int hudStripPage;

        readonly System.Collections.Generic.List<int> runStarts = new();
        int dragFactory, dragIndex;
        string dragPlan;
        Vector2 queueDown;
        void HudBuildQueue(Rect r, Unit lead, bool training)
        {
            bool refit = training && (!string.IsNullOrEmpty(lead.Upgrade) || lead.Enhancing != Enhancement.None);
            runStarts.Clear();
            if (training)
                for (int i = 0; i < lead.Queue.Count; i++)
                    if (!Hot || i == 0 || lead.Queue[i] != lead.Queue[i-1]) runStarts.Add(i);
            int jobs = training ? runStarts.Count + (refit ? 1 : 0) : lead.Orders.Count;
            float x = r.x;
            void Control(ActionKind kind)
            {
                var option = DeckUtility(lead, kind);
                Rect button = new Rect(x, r.y, 37, r.height);
                string key = ActionKey(kind);
                if (HudPress(button, option.Active, option.Ready, option.Tip + (key == "" ? "" : "  •  " + key)))
                    ActivateUtility(lead, kind);
                HudMark(new Rect(x + 9, button.center.y - 10, 19, 19), option.Icon, option.Active ? hudGold : hudMute, 2);
                if (showKeyLabels && key.Length == 1) KeyBadge(new Rect(x + 20, button.yMax - 17, 16, 16), key, option.Active);
                x += 40;
            }
            if (training)
            {
                Control(ActionKind.Rally);
                Control(ActionKind.Repeat);
            }
            Control(ActionKind.Pause);
            var lane = new Rect(x, r.y, r.xMax - x, r.height);
            int columns = Mathf.Clamp(Mathf.FloorToInt((lane.width - 50) / (r.height + 4)), 1, 24);
            int pages = Mathf.Max(1, (jobs + columns - 1) / columns);
            Rect cells = HudStripRow(lane, ref hudStripPage, pages);
            if (jobs == 0)
                Ink.Label(cells, training ? "Production queue" : "Order queue", 13, hudMute, TextAnchor.MiddleCenter);
            float pitch = (cells.width + 4) / columns;
            bool draggable = Hot && training && lead.Owner == Local;
            var input = Event.current;
            if (input.rawType == EventType.MouseDown) dragFactory = 0;
            if (draggable && input.type == EventType.MouseUp && dragFactory == lead.Id)
            {
                dragFactory = 0;
                if (cells.Contains(Pointer) && (Pointer-queueDown).sqrMagnitude > 25)
                {
                    int destination = hudStripPage * columns + (int)((Pointer.x-cells.x)/pitch) - (refit?1:0);
                    if (destination>=0 && destination<runStarts.Count)
                    {
                        int index = runStarts[destination];
                        if (index!=dragIndex)
                            HudSend(ActionKind.PrioritizeProduction,dragPlan,dragIndex,Mathf.Max(1,index),lead);
                    }
                    GUIUtility.hotControl = 0;
                    input.Use();
                }
            }
            for (int i = 0; i < columns; i++)
            {
                int slot = hudStripPage * columns + i;
                if (slot >= jobs) break;
                Rect cell = new Rect(cells.x + i * pitch, cells.y, pitch - 4, cells.height);
                int run = refit ? slot - 1 : slot;
                int index = training && run >= 0 ? runStarts[run] : run;
                int last = training && run >= 0 ? (run+1 < runStarts.Count ? runStarts[run+1] : lead.Queue.Count)-1 : index;
                Order order = training ? null : lead.Orders[slot];
                string id = training ? (index < 0 ? lead.Upgrade : lead.Queue[index]) :
                    order.Kind == ActionKind.Build ? order.Text : null;
                Spec plan = null;
                if (!string.IsNullOrEmpty(id)) W.Specs.TryGetValue(id, out plan);
                string title = plan != null ? RoleTitle(plan) : order != null ? HudName(order.Kind.ToString()) :
                    index < 0 ? HudName(lead.Enhancing.ToString()) : "Ordnance";
                string tip = (slot + 1) + ". " + title + (training ? "\nClick to manage production." : "\nClick to focus this order.") +
                    " Right-click to remove." + (Hot && training && index > 1 ? " Shift-click to build next." : "");
                var ev = Event.current;
                if (draggable && last > 0)
                {
                    tip += " Drag to reorder pending jobs.";
                    if (ev.type == EventType.MouseDown && ev.button == 0 && cell.Contains(Pointer))
                    {
                        dragFactory = lead.Id;
                        dragIndex = Mathf.Max(1,index);
                        dragPlan = id;
                        queueDown = Pointer;
                    }
                }
                if (ev.type == EventType.MouseDown && ev.button == 1 && cell.Contains(Pointer))
                {
                    if (training) HudSend(ActionKind.RemoveProduction, value: last, unit: lead);
                    else HudSend(ActionKind.Delete, value: slot, target: order.Stamp, unit: lead);
                    ev.Use();
                }
                if (plan != null) PreviewPlan(cell, plan, tip, index < 0 ? lead : null, index < 0);
                if (HudPress(cell, slot == 0, true, plan == null ? tip : null))
                {
                    if (Hot && training && ev.shift && index > 1) HudSend(ActionKind.PrioritizeProduction, text:id, value:index, unit:lead);
                    else if (training) SelectDeckTab(HudTab.Queue, lead);
                    else Focus(order.Pos);
                }
                if (ev.type != EventType.Repaint) continue;
                if (plan != null) Portrait(cell, plan);
                else Ink.Label(cell, HudFit(title, cell.width - 6, 11), 11, hudText, TextAnchor.MiddleCenter, true);
                if (draggable && dragFactory == lead.Id && cell.Contains(Pointer)) Ink.Border(cell,hudGold,2);
                var number = new Rect(cell.x + 1, cell.y + 1, 27, 15);
                Ink.Box(number, Ink.Fade(hudDeep, .9f));
                Ink.Label(number, last > index ? "×"+(last-index+1) : (slot + 1).ToString(), 11, hudText, TextAnchor.MiddleCenter, true);
                if (slot == 0 && training) HudBar(new Rect(cell.x, cell.yMax - 4, cell.width, 4), lead.Project, hudGold);
                else if (order?.Kind == ActionKind.Build && W.Get(order.Target) is Unit site)
                    HudBar(new Rect(cell.x, cell.yMax - 4, cell.width, 4), site.Progress, hudGold);
            }
        }

        void HudEquipment(Rect r, Unit lead, bool owned)
        {
            bool sandbox = W.Config.Mode == Rule.Sandbox && (!owned || !lead.Def.Builder && lead.Def.Factory == Branch.None);
            bool training = owned && lead.Def.Factory != Branch.None;
            bool compact = r.width < 790;
            float start = r.x;
            for (int i = sandbox ? 0 : 1; i < hudTiers.Length; i++)
            {
                float w = compact ? (i == 4 ? 34 : 30) : i == 0 ? 36 : i == 4 ? 53 : 45;
                Rect cell = new Rect(start, r.y, w, 25);
                bool enabled = BuildTierAvailable(i);
                bool shortcut = enabled && i > 0 && TierShortcut(KeyCode.Alpha0 + i);
                string tip = i == 0 ? "Show all tiers" : i == 4 ? "Experimental" : "Tech " + i;
                if (shortcut) tip += "  •  " + i;
                if (!enabled) tip += "\nNo plans available at this tier.";
                else if (i != 0 && (training || sandbox)) tip += "\nChoose again to show all tiers.";
                if (HudPress(cell, hudTier == i, enabled, tip)) SelectBuildTier(i);
                if (!compact && shortcut && showKeyLabels)
                {
                    KeyBadge(new Rect(start + 4, r.y + 4, 16, 17), i.ToString(), hudTier == i);
                    cell.xMin += 19;
                }
                Ink.Label(cell, hudTiers[i], 12, hudTier == i ? hudTeal : enabled ? hudText : Ink.Fade(hudMute, .64f), TextAnchor.MiddleCenter, true);
                start += w + 3;
            }
            int pages = CollectDeckSpecs(lead);
            float upgradeWidth = training && (!string.IsNullOrEmpty(lead.Def.Upgrade) || !string.IsNullOrEmpty(lead.Def.SupportUpgrade))
                && r.xMax - start >= 710 ? 240 : 0;
            CategoryFilters(new Rect(start + 5, r.y, Mathf.Min(745, r.xMax - start - 12 - upgradeWidth), 25), sandbox);
            if (upgradeWidth > 0) HudUpgradeButtons(new Rect(r.x, r.y, r.width, 25), lead, r.xMax - upgradeWidth, r.y);
            Rect plans = PlanLane(r);
            var queued = new Rect(r.x, plans.yMax + 4, r.width, plans.height);
            Rect grid = HudStripRow(plans, ref hudPage, pages);
            BuildGrid(grid, lead, training, sandbox, hudPage * DeckSize);
            if (hudSpecs.Count == 0)
                Ink.Label(grid, "No plans match these filters.", 15, hudMute, TextAnchor.MiddleCenter);
            if (sandbox) HudSpawnControls(new Rect(queued.x, queued.y + 8, queued.width, 34));
            else HudBuildQueue(queued, lead, training);
        }

        int NextSpawnEnemy(int after)
        {
            for (int i = 1; i <= W.Players.Length; i++)
            {
                int owner = (after + i) % W.Players.Length;
                if (W.CanSpawnEnemy(Local, owner)) return owner;
            }
            return -1;
        }

        void HudSpawnControls(Rect r)
        {
            bool hostile = hudSpawnOwner != Local;
            int enemy = hostile ? hudSpawnOwner : NextSpawnEnemy(-1);
            int next = hostile ? NextSpawnEnemy(enemy) : enemy;
            bool cycle = next != enemy;
            float width = r.width < 255 ? 64 : 78;
            var friendlyButton = new Rect(r.x, r.y, width, r.height);
            var enemyButton = new Rect(friendlyButton.xMax + 3, r.y, width, r.height);
            if (HudPill(friendlyButton, "Friendly", !hostile, true, "Spawn units under your control."))
                hudSpawnOwner = Local;
            string tip = enemy < 0 ? "No active opponent. Set up a match with an opposing team." :
                $"Spawn for {W.Players[enemy].Seat.Name} (Team {W.Players[enemy].Seat.Team + 1})." +
                (cycle ? $" Click to switch to {W.Players[next].Seat.Name}." : "") +
                (W.Config.Fog ? "\nFog of war can hide enemies outside your vision." : "");
            if (HudPress(enemyButton, false, enemy >= 0, tip)) hudSpawnOwner = next;
            if (hostile)
            {
                Ink.Box(enemyButton, Ink.Fade(hudDanger, .15f));
                Ink.Border(enemyButton, Ink.Fade(hudDanger, .65f));
                Ink.Box(new Rect(enemyButton.x, r.y + 2, 3, r.height - 4), Team(enemy));
            }
            Ink.Label(enemyButton, cycle ? "Enemy  ›" : "Enemy", 13, hostile ? hudDanger : enemy < 0 ? hudMute : hudText,
                TextAnchor.MiddleCenter, true);
            HudSpawnFaction(new Rect(enemyButton.xMax + 3, r.y, Mathf.Min(210, r.xMax - enemyButton.xMax - 3), r.height));
        }

        void HudSpawnFaction(Rect r)
        {
            int next = hudSpawnFaction;
            do next = (next + 1) % W.Factions.Count;
            while (next != hudSpawnFaction && Catalog.FactionBanned(W.Config, W.Factions, next));

            string faction = W.Factions[hudSpawnFaction];
            bool canChange = next != hudSpawnFaction;
            string name = hudSpawnFaction == 0 && r.width < 190 ? "GEU" : faction;
            string label = HudFit(name, r.width - 19, 13) + (canChange ? "  ›" : "");
            string tip = canChange ? $"Showing {faction} units. Click to switch to {W.Factions[next]}."
                : $"{faction} is the only faction allowed in this match.";
            if (!HudPill(r, label, false, canChange, tip)) return;
            if (Tool == ActionKind.Spawn) CancelTool();
            hudSpawnFaction = next;
            hudPage = 0;
        }

        int highestBuildTier, buildTierMask;

        bool BuildTierAvailable(int tier) => buildTierMask == 0 || (buildTierMask & (1 << tier)) != 0;

        void CollectProducers(Unit lead)
        {
            hudBuilders.Clear();
            hudBuilderTypes.Clear();
            highestBuildTier = buildTierMask = 0;
            if (lead == null || lead.Owner != Local || Observing || Replay) return;
            bool training = lead.Def.Factory != Branch.None;
            if (!training && !lead.Def.Builder) return;
            foreach (Unit u in hudSelected)
            {
                if (u.Owner != Local || !u.CanPlan || (training ? u.Def.Factory == Branch.None : !u.Def.Builder)) continue;
                if (!hudBuilderTypes.Add((u.Def, u.Has(Enhancement.Engineering)))) continue;
                hudBuilders.Add(u);
                if (training) continue;

                // Use actual plans so enhancements, match restrictions and experimentals count.
                foreach (Spec d in W.Specs.Values)
                {
                    if (d.MadeAt != Branch.None || d.Faction != u.Def.Faction || d.Tier < 1 || d.Tier >= hudTiers.Length) continue;
                    int bit = 1 << d.Tier;
                    if ((buildTierMask & bit) != 0 || !W.CanMake(u, d)) continue;
                    buildTierMask |= bit;
                    highestBuildTier = Mathf.Max(highestBuildTier, d.Tier);
                }
            }
        }

        void CollectCatalog(Unit lead)
        {
            bool training = lead != null && lead.Def.Factory != Branch.None;
            bool sandbox = W.Config.Mode == Rule.Sandbox && !training && (lead == null || !lead.Def.Builder) && !Observing && !Replay;

            Array.Clear(categoryAvailable, 0, categoryAvailable.Length);
            foreach (Spec d in W.Specs.Values)
            {
                if (d.Debris || (hudTier != 0 && d.Tier != hudTier)) continue;
                if (sandbox)
                {
                    if (d.Faction != hudSpawnFaction || !W.Allowed(d)) continue;
                }
                else
                {
                    if (training != (d.MadeAt != Branch.None)) continue;
                    bool available = false;
                    foreach (Unit candidate in hudBuilders)
                    {
                        if (!W.CanMake(candidate, d)) continue;
                        available = true;
                        break;
                    }
                    if (!available)
                    {
                        // Explicit tier filters let players inspect future upgrades.
                        if (!training || hudTier == 0 || d.MadeAt != lead.Def.Factory || d.Faction != lead.Def.Faction ||
                            lead.Def.Id == "1.cell" || !W.Allowed(d)) continue;
                        lockedPlans.Add(d);
                    }
                }
                BuildCategory category = HudCategory(d);
                categoryAvailable[(int)category] = true;
                if (hudCategory == BuildCategory.All || hudCategory == category) hudSpecs.Add(d);
            }
            hudSpecs.Sort(CompareCatalogPlans);
        }

        void HudUpgradeButtons(Rect region, Unit u, float x, float y)
        {
            void Refit(Spec d, float width, string label)
            {
                var cell = new Rect(x, y, width, region.height);
                bool ready = W.CanUpgrade(u, d.Id);
                PreviewPlan(cell, d, ready ? "Click to refit in place." : "Refit unavailable with this selection.", u, refit: true);
                if (HudPill(cell, label + HudTier(d.Tier), false, ready, null))
                    HudSend(ActionKind.Upgrade, text: d.Id, unit: u);
            }
            if (!string.IsNullOrEmpty(u.Def.Upgrade) && W.Specs.TryGetValue(u.Def.Upgrade, out Spec main))
            {
                float w = Mathf.Min(126, region.xMax - x - 107);
                if (w >= 48) Refit(main, w, Hot && showKeyLabels ? HotLabel("Upgrade factory")+"  Upgrade " : "Upgrade ");
                x += w + 5;
            }
            if (!string.IsNullOrEmpty(u.Def.SupportUpgrade) && W.Specs.TryGetValue(u.Def.SupportUpgrade, out Spec support))
                Refit(support, 104, "Support ");
        }

        void HudTemplates(Rect r, Unit lead)
        {
            Ink.Label(new Rect(r.x, r.y, r.width, 22), "Save selected structures or queued plans. Select a builder to place a saved layout.", 12, hudMute);
            float w = (r.width - 5 * 5) / 6;
            for (int slot = 0; slot < 6; slot++)
            {
                Rect card = new Rect(r.x + slot * (w + 5), r.y + 29, w, 55);
                bool has = HasTemplate(slot);
                Ink.Box(card, Ink.Fade(hudDeep, .85f));
                Ink.Border(card, hudRule);
                Ink.Label(new Rect(card.x + 6, card.y + 3, card.width - 12, 19), "SLOT " + (slot + 1), 10, has ? hudTeal : hudMute, TextAnchor.MiddleLeft, true);
                float buttonW = (card.width - 15) * .5f;
                if (HudPill(new Rect(card.x + 5, card.y + 26, buttonW, 23), "Save", false, true,
                    has ? "Replace this template with selected structures or queued plans" : "Save a layout from selected structures or queued plans"))
                    SaveTemplate(slot);
                if (HudPill(new Rect(card.x + buttonW + 10, card.y + 26, buttonW, 23), "Place", false, has,
                    "Arm this template for placement"))
                    ChooseTemplate(slot);
            }
            if (HudPill(new Rect(r.x, r.y + 97, 93, 24), "Rotate layout", false, Tool == ActionKind.Build && Blueprint == null,
                "Rotate the active template clockwise" + HudShortcut("Rotate template", KeyCode.R))) RotateTemplate();
            if (HudPill(new Rect(r.x + 99, r.y + 97, 111, 24), "Distribute work", false, lead.Def.Builder || hudSelected.Exists(u => u.Def.Builder),
                "Spread placements across selected builders or assign them to nearby active projects" + HudShortcut("Distribute engineers", KeyCode.Semicolon))) Distribute();
        }

        static string HudWorkCost(float mass, float energy, float work) =>
            HudNumber(mass) + " mass  •  " + HudNumber(energy) + " energy  •  " + HudNumber(work) + " work";

        bool CommandButton(Rect r, ActionKind kind, HudIcon icon, string label, bool active, bool ready, string tip)
        {
            string key = ActionKey(kind);
            float badge = !showKeyLabels || !ready || string.IsNullOrEmpty(key) ? 0 : key.Length == 1 ? 20 : 44;
            bool click = HudPress(r, active, ready, ready && key != "" && r.Contains(Pointer) ? tip + "  •  " + key : tip);
            Color color = !ready ? Ink.Fade(hudMute, .5f) : active ? hudTeal : hudText;
            bool compact = r.width < 117 || r.width - badge < 109;
            if (!compact)
                HudMark(new Rect(r.x + 8, r.center.y - 7, 14, 14), icon, kind == ActionKind.Stop ? hudGold : hudTeal);
            float inset = compact ? 6 : 27;
            float width = r.width - badge - inset - 9;
            if (width < 92 && kind == ActionKind.Ground) label = "Ground fire";
            int size = compact ? 12 : 14;
            Ink.Label(new Rect(r.x + inset, r.y, width, r.height), HudFit(label, width, size), size, color, TextAnchor.MiddleLeft, true);
            if (badge > 0) KeyBadge(new Rect(r.xMax - badge - 5, r.center.y - 9, badge, 18), key, active);
            if (!ready) Ink.Box(r, Ink.Fade(hudDeep, .37f));
            return click;
        }

        HudAbility DeckUtility(Unit u, ActionKind kind) => kind switch
        {
            ActionKind.Pause => new HudAbility(kind, HudIcon.Pause, u.Paused ? "Resume" : "Pause", "Suspend work without clearing orders",
                u.Def.Power > 0 || AmmoForHud(u) > 0, u.Paused),
            ActionKind.Repeat => new HudAbility(kind, HudIcon.Repeat, "Repeat", "Continue cycling the production queue",
                u.Def.Factory != Branch.None || AmmoForHud(u) > 0, u.Repeat),
            ActionKind.Rally => new HudAbility(kind, HudIcon.Rally, "Rally", "Set a factory rally point", u.Def.Factory != Branch.None, Tool == kind),
            ActionKind.Stance => new HudAbility(kind, HudIcon.Guard, hudStances[u.Stance], "Cycle engagement stance",
                active: u.Stance != 0, value: (u.Stance + 1) % hudStances.Length),
            ActionKind.Priority => new HudAbility(kind, HudIcon.Capture, "Priority · " + hudPriorities[u.Priority],
                "Choose which targets your weapons prefer", active: hudDrawer == HudDrawer.Priorities),
            ActionKind.Dive => new HudAbility(kind, HudIcon.Dive, u.Diving ? "Surface" : "Dive", "Change between surface and submerged operation",
                u.Def.CanDive, u.Diving),
            ActionKind.Cloak => new HudAbility(kind, HudIcon.Cloak, u.Cloaked ? "Decloak" : "Cloak", "Toggle active cloaking",
                u.Def.Cloak || u.Has(Enhancement.Cloak), u.Cloaked),
            _ => default
        };

        void UtilityButton(Rect rect, Unit lead, ActionKind kind)
        {
            var option = DeckUtility(lead, kind);
            if (CommandButton(rect, kind, option.Icon, option.Label, option.Active, lead.Ready && option.Ready, option.Tip))
                ActivateUtility(lead, kind);
        }

        void ActivateUtility(Unit lead, ActionKind kind)
        {
            if (!FieldHasAuthority || lead == null || lead.Owner != Local || !lead.CanPlan) return;
            var option = DeckUtility(lead, kind);
            if (!option.Ready) { Toast("Unavailable for this selection"); return; }
            if (kind == ActionKind.Priority) HudToggleDrawer(HudDrawer.Priorities);
            else if (kind == ActionKind.Rally)
            {
                if (Tool == kind) CancelTool(); else ArmRally(ActionKind.Move);
            }
            else HudSend(kind, value: option.Value);
        }

        void CombatUtilities(Rect r, Unit u)
        {
            UtilityButton(new Rect(r.x, r.y, 181, r.height), u, ActionKind.Stance);
            UtilityButton(new Rect(r.x + 186, r.y, 252, r.height), u, ActionKind.Priority);
            float x = r.x + 443;
            bool cloak = u.Def.Cloak || u.Has(Enhancement.Cloak);
            float width = Mathf.Min(141, (r.xMax - x + 5) / (u.Def.CanDive && cloak ? 2 : 1) - 5);
            if (u.Def.CanDive)
            {
                UtilityButton(new Rect(x, r.y, width, r.height), u, ActionKind.Dive);
                x += width + 5;
            }
            if (cloak)
            {
                UtilityButton(new Rect(x, r.y, width, r.height), u, ActionKind.Cloak);
                x += width + 5;
            }
            if (r.xMax - x >= 280)
                Ink.Label(new Rect(x, r.y, r.xMax - x, r.height), "Shift queues orders    /    Right-click acts", 14, hudMute, TextAnchor.MiddleRight);
        }

        readonly struct OrderOptions
        {
            public readonly bool Builder, Transport, Mobile, Armed;
            public readonly Unit Factory;

            public OrderOptions(List<Unit> selected, int player)
            {
                Builder = Transport = Mobile = Armed = false;
                Factory = null;
                foreach (Unit u in selected)
                {
                    if (u.Owner != player || !u.CanPlan) continue;
                    Builder |= u.Def.Builder;
                    Transport |= u.Def.Capacity > 0;
                    Mobile |= !u.Def.Building;
                    Armed |= u.Def.Guns.Length > 0;
                    if (Factory == null && u.Def.Factory != Branch.None) Factory = u;
                }
            }

            public string Hint(HudOrder order)
            {
                if (Factory == null || Mobile) return order.Hint;
                return order.Kind switch
                {
                    ActionKind.Move => "Click a rally point for new units. Shift-click to extend their route.",
                    ActionKind.Guard => "Click an ally for new units to follow and protect.",
                    ActionKind.Patrol => "Choose a patrol route for new units. Shift-click to add stops.",
                    ActionKind.Advance => "Choose a rally point. New units engage enemies along the route.",
                    ActionKind.Formation => "Choose where newly built units should assemble.",
                    ActionKind.Stop => "Clear rally points and orders. Production continues.",
                    _ => order.Hint
                };
            }

            public bool Allows(ActionKind kind) => kind switch
            {
                ActionKind.Repair or ActionKind.Capture or ActionKind.Reclaim or ActionKind.AreaReclaim => Builder,
                ActionKind.Assist => Builder || Factory != null,
                ActionKind.Unload or ActionKind.Ferry => Transport,
                ActionKind.Load => Mobile || Transport,
                ActionKind.Attack or ActionKind.Ground or ActionKind.Coordinate => Armed,
                ActionKind.Stop or ActionKind.Ping => true,
                _ => Mobile || Factory != null
            };
        }

        void HudSystems(Rect r, Unit u)
        {
            UtilityButton(new Rect(r.x, r.y, 181, 25), u, ActionKind.Stance);
            UtilityButton(new Rect(r.x + 186, r.y, 252, 25), u, ActionKind.Priority);
            Ink.Label(new Rect(r.x + 454, r.y, r.width - 558, 24),
                u.Role == Role.Commander ? "ENHANCEMENTS  " + u.Enhancements.Count + " / " + u.Def.Slots :
                "UNIT SYSTEMS", 10, hudMute, TextAnchor.MiddleLeft, true);

            hudAbilities.Clear();
            void AddUtility(ActionKind kind)
            {
                HudAbility option = DeckUtility(u, kind);
                if (option.Ready) hudAbilities.Add(option);
            }
            AddUtility(ActionKind.Pause);
            if (u.Def.Drain > 0 || u.Def.Building || u.Def.Radar > 0 || u.Def.Shield > 0 || u.Def.Omni > 0 || u.Def.Sonar > 0)
                hudAbilities.Add(new HudAbility(ActionKind.Toggle, HudIcon.Power, u.Off ? "Power off" : "Power on", "Toggle this unit's powered systems", active: !u.Off));
            AddUtility(ActionKind.Repeat);
            AddUtility(ActionKind.Dive);
            AddUtility(ActionKind.Cloak);
            int ammoCap = AmmoForHud(u);
            if (ammoCap > 0)
            {
                int queued = 0;
                foreach (string id in u.Queue) if (id == "@ordnance") queued++;
                hudAbilities.Add(new HudAbility(ActionKind.Ammo, HudIcon.Missile, "Build ordnance", u.Ammo + " loaded, " + queued + " queued",
                    u.Repeat || u.Ammo + queued < ammoCap));
                bool manual = u.Has(Enhancement.Missile);
                foreach (Gun gun in u.Def.Guns)
                    manual |= gun.Kind == ShotKind.Nuke || gun.Kind == ShotKind.Tactical;
                if (manual)
                    hudAbilities.Add(new HudAbility(ActionKind.Missile, HudIcon.Ground, "Launch  " + u.Ammo,
                        "Launch at a chosen target location", u.Ammo > 0));
            }
            if (u.Has(Enhancement.Teleport))
                hudAbilities.Add(new HudAbility(ActionKind.Teleport, HudIcon.Teleport, "Teleport", "Choose a destination for teleportation", u.Cooldown <= 0));
            if (u.Role == Role.Commander)
            {
                hudAbilities.Add(new HudAbility(ActionKind.Overcharge, HudIcon.Energy, "Overcharge", "Spend stored energy on a high-damage shot", u.Cooldown <= 0));
                hudAbilities.Add(new HudAbility(ActionKind.AutoCharge, HudIcon.Repeat, "Auto-charge", "Fire overcharge when a target and energy are available", active: u.AutoCharge));
            }
            HudAddRefit(u, u.Def.Upgrade, "Upgrade");
            HudAddRefit(u, u.Def.SupportUpgrade, "Support refit");
            hudAbilities.Add(new HudAbility(ActionKind.SelfDestruct, HudIcon.X, "Self-destruct", "Destroy the selected units. Requires confirmation.", u.Ready));

            if (u.Role == Role.Commander)
            {
                foreach (Enhancement e in hudEnhancements)
                {
                    if (e == Enhancement.None || W.FieldSupport && e is Enhancement.Cloak or Enhancement.Teleport) continue;
                    string name = HudName(e.ToString());
                    HudIcon enhancementIcon = e == Enhancement.Shield ? HudIcon.Shield : HudIcon.Plus;
                    if (u.Has(e))
                    {
                        hudAbilities.Add(new HudAbility(ActionKind.RemoveEnhancement, HudIcon.X, name, "Installed. Click to remove this enhancement.",
                            active: true, value: (int)e, leadOnly: true));
                    }
                    else
                    {
                        bool active = u.Enhancing == e;
                        W.EnhancementCost(u, e, out float mass, out float energy, out float work);
                        string tip = EnhancementHelp(u, e) + "\n" + HudWorkCost(mass, energy, work);
                        if (!W.CanEnhance(u, e) && !active)
                        {
                            var installed = u.Enhancements.Find(t => World.IndustryEnhancementSlot(t) == World.IndustryEnhancementSlot(e));
                            tip += installed != Enhancement.None ? "\nRemove " + HudName(installed.ToString()) + " to free this slot." :
                                u.Enhancing != Enhancement.None ? "\nFinish the current upgrade first." : "\nUnavailable for this commander or ruleset.";
                        }
                        if (active) tip = name + " in progress. Open Queue to see progress or cancel.";
                        hudAbilities.Add(new HudAbility(ActionKind.Enhance, enhancementIcon, name, tip, W.CanEnhance(u, e), active,
                            value: (int)e, leadOnly: true));
                    }
                }
            }

            int cols = Mathf.Min(hudAbilities.Count, Mathf.Clamp(Mathf.FloorToInt(r.width / 139), 5, 10));
            cols = Mathf.Max(1, cols);
            int pageSize = cols * 3;
            int pages = Mathf.Max(1, Mathf.CeilToInt(hudAbilities.Count / (float)pageSize));
            HudPager(new Rect(r.xMax - 87, r.y, 87, 23), ref hudPage, pages);
            HudWheel(r, ref hudPage, pages);
            float w = Mathf.Min(192, (r.width - (cols - 1) * 4) / cols);
            for (int i = 0; i < pageSize && hudPage * pageSize + i < hudAbilities.Count; i++)
            {
                HudAbility ability = hudAbilities[hudPage * pageSize + i];
                Rect cell = new Rect(r.x + i % cols * (w + 4), r.y + 31 + i / cols * 31, w, 28);
                if (ability.Kind == ActionKind.Pause || ability.Kind == ActionKind.Repeat || ability.Kind == ActionKind.Dive || ability.Kind == ActionKind.Cloak)
                {
                    UtilityButton(cell, u, ability.Kind);
                    continue;
                }
                if (ability.Kind == ActionKind.Upgrade && W.Specs.TryGetValue(ability.Text, out Spec upgrade))
                    PreviewPlan(cell, upgrade, ability.Ready ? "Click to refit in place." : "Refit unavailable with this selection.", u, refit: true);
                if (!HudActionButton(cell, ability.Icon, ability.Label, ability.Active || Tool == ability.Kind, ability.Ready, ability.Tip)) continue;
                switch (ability.Kind)
                {
                    case ActionKind.Missile:
                    case ActionKind.Teleport:
                    case ActionKind.Overcharge:
                        if (Tool == ability.Kind) CancelTool(); else Arm(ability.Kind);
                        break;
                    case ActionKind.SelfDestruct:
                        CancelTool();
                        HudToggleDrawer(HudDrawer.Demolish);
                        break;
                    default:
                        HudSend(ability.Kind, text: ability.Text, value: ability.Value, unit: ability.LeadOnly ? u : null);
                        break;
                }
            }
        }

        static string EnhancementHelp(Unit u, Enhancement e) => e switch
        {
            Enhancement.Engineering => "Unlock advanced structures and experimental projects. Adds 75% build power.",
            Enhancement.Industry => "Multiply build power by 2.4. Faster construction also spends resources faster.",
            Enhancement.Resource => "Generates 7 more mass and 55 more energy per second before income modifiers.",
            Enhancement.Range when u.Def.Guns.Length > 0 && u.Def.Guns[0].UpgradedRange > 0 =>
                $"Extend main gun and overcharge reach to {GuideDistance(u.Def.Guns[0].UpgradedRange)}.",
            Enhancement.Range => "Extend commander range by 25%.",
            Enhancement.Damage => "Increase commander damage by 35%.",
            Enhancement.Regen => "Restore 13 extra health per second while stopped and clear of fire for five seconds.",
            Enhancement.Shield => "Absorb 650 damage. Uses 14 energy per second before discounts.",
            Enhancement.Stealth => "Hide from ordinary sensors. Uses 7 energy per second before discounts.",
            Enhancement.Cloak => "Unlock a toggle to disappear from normal sight. Uses 24 energy per second while on.",
            Enhancement.Teleport => "Unlock teleportation. Choose Teleport and click a destination.",
            Enhancement.Missile => "Unlock missile production. Queue ammunition before launch.",
            Enhancement.Torpedo => "Engage surface ships and submarines.",
            _ => u.Def.Faction switch
            {
                0 => "Add a 450-point personal shield with faster recharge.",
                1 => "Gain stealth and restore extra health while powered, stopped and clear of fire.",
                2 => "Reduce overcharge cost to 330 energy and recharge in 3.1 seconds.",
                _ => "Add a pair of rapid energy pulses."
            }
        };

        void HudAddRefit(Unit u, string id, string type)
        {
            if (string.IsNullOrEmpty(id) || !W.Specs.TryGetValue(id, out Spec d)) return;
            hudAbilities.Add(new HudAbility(ActionKind.Upgrade, HudIcon.Advance, type + " " + HudTier(d.Tier),
                null, W.CanUpgrade(u, id), text: id, leadOnly: true));
        }

        void HudQueues(Rect r, Unit u, bool owned)
        {
            Rect orderHead = new Rect(r.x, r.y, 91, 22);
            HudHeader(orderHead, "OPERATIONS");
            if (HudPill(new Rect(r.x + 94, r.y, 91, 21), "Orders  " + u.Orders.Count, !hudRallyQueue, true, "Unit orders"))
            {
                hudRallyQueue = false;
                hudOrderPage = 0;
            }
            if (u.Def.Factory != Branch.None && HudPill(new Rect(r.x + 190, r.y, 86, 21), "Rally  " + u.Rally.Count,
                hudRallyQueue, true, "Production rally route"))
            {
                hudRallyQueue = true;
                hudOrderPage = 0;
            }
            List<Order> orders = hudRallyQueue ? u.Rally : u.Orders;
            bool builds = u.Def.Builder || u.Def.Factory != Branch.None || u.Queue.Count > 0;
            if (builds)
            {
                bool previous = queueByCategory;
                if (HudPill(new Rect(r.xMax - 290, r.y, 86, 21), "Sequence", !queueByCategory, true, null)) queueByCategory = false;
                if (HudPill(new Rect(r.xMax - 201, r.y, 106, 21), "By category", queueByCategory, true, null)) queueByCategory = true;
                if (previous != queueByCategory) hudOrderPage = hudProductionPage = 0;
            }
            bool grouped = builds && queueByCategory;
            bool groupOrders = grouped && !hudRallyQueue && orders.Exists(o => o.Kind == ActionKind.Build);
            int cols = Mathf.Clamp(Mathf.FloorToInt(r.width / 114), 5, 12);
            int orderPages = Mathf.Max(1, Mathf.CeilToInt(orders.Count / (float)cols));
            float w = (r.width - (cols - 1) * 4) / cols;
            HudPager(new Rect(r.xMax - 87, r.y, 87, 21), ref hudOrderPage, orderPages);
            HudWheel(new Rect(r.x, r.y, r.width, 69), ref hudOrderPage, orderPages);
            if (orders.Count == 0)
                Ink.Label(new Rect(r.x + 4, r.y + 23, r.width, 31), hudRallyQueue ? "No rally points set." : "No orders queued.", 12, hudMute);
            if (groupOrders) GroupQueue(u, orders);
            for (int i = 0; i < cols && hudOrderPage * cols + i < orders.Count; i++)
            {
                Rect card = new Rect(r.x + i * (w + 4), r.y + (groupOrders ? 36 : 24), w, 31);
                int position = hudOrderPage * cols + i;
                int index = groupOrders ? GroupedSlot(position, i, card) : position;
                Order order = orders[index];
                string title = HudName(order.Kind.ToString());
                Spec plan = null;
                if (order.Kind == ActionKind.Build && W.Specs.TryGetValue(order.Text, out plan)) title = RoleTitle(plan);
                Unit target = W.Get(order.Target);
                float progress = order.Kind == ActionKind.Build && target != null ? target.Progress : -1;
                if (HudQueueCard(card, index + 1, title, progress, owned, index == 0, "Focus waypoint. Drag it on the map to edit.", out bool focusOrder, plan))
                    HudSend(ActionKind.Delete, value: hudRallyQueue ? -1 - index : index, target: order.Stamp, unit: u);
                else if (focusOrder) Focus(order.Pos);
            }

            float industry = r.y + (grouped ? 71 : 67);
            Ink.Box(new Rect(r.x, industry - 2, r.width, 1), hudRule);
            bool hasProject = !string.IsNullOrEmpty(u.Upgrade) || u.Enhancing != Enhancement.None;
            int jobs = u.Queue.Count + (hasProject ? 1 : 0);
            HudHeader(new Rect(r.x, industry, 142, 21), "INDUSTRY  /  " + jobs);
            if (grouped && (groupOrders || jobs > 1))
                Ink.Label(new Rect(r.xMax - 268, industry, 173, 21), "Numbers show build order", 11, hudMute, TextAnchor.MiddleRight);
            if (u.Repeat) Ink.Label(new Rect(r.x + 149, industry, 122, 21), "REPEAT ENABLED", 10, hudTeal, TextAnchor.MiddleLeft, true);
            if (u.Paused) Ink.Label(new Rect(r.x + 275, industry, 156, 21), "WORK PAUSED", 10, hudGold, TextAnchor.MiddleLeft, true);
            int productionPages = Mathf.Max(1, Mathf.CeilToInt(jobs / (float)cols));
            HudPager(new Rect(r.xMax - 87, industry, 87, 21), ref hudProductionPage, productionPages);
            HudWheel(new Rect(r.x, r.y + 69, r.width, r.height - 69), ref hudProductionPage, productionPages);
            if (jobs == 0)
                Ink.Label(new Rect(r.x + 4, r.y + 90, r.width, 31), "No projects in progress.", 12, hudMute);
            if (grouped) GroupQueue(u, null, hasProject);
            for (int i = 0; i < cols && hudProductionPage * cols + i < jobs; i++)
            {
                Rect card = new Rect(r.x + i * (w + 4), industry + (grouped ? 36 : 24), w, 31);
                int position = hudProductionPage * cols + i;
                int slot = grouped ? GroupedSlot(position, i, card) : position;
                int index = hasProject ? slot - 1 : slot;
                string title;
                Spec queued = null;
                if (index < 0 && u.Enhancing != Enhancement.None) title = HudName(u.Enhancing.ToString());
                else if (W.Specs.TryGetValue(index < 0 ? u.Upgrade : u.Queue[index], out queued))
                    title = HudTier(queued.Tier) + " " + RoleTitle(queued);
                else title = index < 0 ? "Upgrade" : u.Queue[index] == "@ordnance" ? "Ordnance" : u.Queue[index];
                float progress = slot == 0 ? u.Project : -1;
                if (HudQueueCard(card, slot + 1, title, progress, owned, slot == 0, $"Job {slot + 1} of {jobs} in production", out _, queued, index < 0 ? u : null))
                    HudSend(ActionKind.RemoveProduction, value: index, unit: u);
            }
        }

        bool HudQueueCard(Rect card, int number, string title, float progress, bool editable, bool first, string tip,
            out bool focus, Spec plan, Unit refit = null)
        {
            Rect main = new Rect(card.x, card.y, card.width - (editable ? 22 : 0), card.height);
            string percent = progress >= 0 ? "  " + Mathf.RoundToInt(progress * 100) + "%" : "";
            focus = HudPress(main, first, true, plan == null ? title + percent + "\n" + tip : null);
            Ink.Label(new Rect(main.x + 5, main.y + 1, 15, 25), number.ToString("00"), 9, hudTeal, TextAnchor.MiddleLeft, true);
            if (plan != null)
            {
                Portrait(new Rect(main.x + 20, main.y, 28, 27), plan);
                StrategicIcon(new Rect(main.x + 50, main.y + 3, 22, 22), plan, hudTeal);
                Ink.Label(new Rect(main.x + 73, main.y + 1, main.width - 74, 25), HudTier(plan.Tier), 10, hudMute);
                PreviewPlan(main, plan, tip + percent, refit, refit != null);
            }
            else Ink.Label(new Rect(main.x + 23, main.y + 1, main.width - 26, 25), HudFit(title, main.width - 25, 11),
                    11, hudText, TextAnchor.MiddleLeft, true);
            if (progress >= 0) HudBar(new Rect(main.x + 5, main.yMax - 5, main.width - 10, 2), progress, hudTeal);
            return editable && HudIconButton(new Rect(main.xMax + 2, card.y, 20, card.height), HudIcon.X, false, "Remove " + title);
        }

        void HudSend(ActionKind kind, string text = "", int value = 0, int target = 0, Unit unit = null)
        {
            if (Local < 0 || Observing || Replay) return;
            int[] ids;
            if (unit != null)
            {
                if (unit.Owner != Local) return;
                ids = new[] { unit.Id };
            }
            else
            {
                var list = new List<int>();
                foreach (Unit u in hudSelected)
                {
                    if (u.Owner != Local) continue;
                    if ((kind == ActionKind.Pause || kind == ActionKind.Repeat) && (!u.CanPlan || !DeckUtility(u, kind).Ready)) continue;
                    list.Add(u.Id);
                }
                ids = list.ToArray();
            }
            Send(new Command { Kind = kind, Ids = ids, Text = text, Value = value, Target = target });
        }

        int AmmoForHud(Unit u) => W.AmmoCapacity(u);
    }
}
