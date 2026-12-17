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

        void HudBuildQueue(Rect r, Unit lead, bool training)
        {
            bool refit = training && (!string.IsNullOrEmpty(lead.Upgrade) || lead.Enhancing != Enhancement.None);
            int jobs = training ? lead.Queue.Count + (refit ? 1 : 0) : lead.Orders.Count;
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
            for (int i = 0; i < columns; i++)
            {
                int slot = hudStripPage * columns + i;
                if (slot >= jobs) break;
                Rect cell = new Rect(cells.x + i * pitch, cells.y, pitch - 4, cells.height);
                int index = refit ? slot - 1 : slot;
                Order order = training ? null : lead.Orders[slot];
                string id = training ? (index < 0 ? lead.Upgrade : lead.Queue[index]) :
                    order.Kind == ActionKind.Build ? order.Text : null;
                Spec plan = null;
                if (!string.IsNullOrEmpty(id)) W.Specs.TryGetValue(id, out plan);
                string title = plan != null ? RoleTitle(plan) : order != null ? HudName(order.Kind.ToString()) :
                    index < 0 ? HudName(lead.Enhancing.ToString()) : "Ordnance";
                string tip = (slot + 1) + ". " + title + (training ? "\nClick to manage production." : "\nClick to focus this order.") +
                    " Right-click to remove.";
                var ev = Event.current;
                if (ev.type == EventType.MouseDown && ev.button == 1 && cell.Contains(Pointer))
                {
                    if (training) HudSend(ActionKind.RemoveProduction, value: index, unit: lead);
                    else HudSend(ActionKind.Delete, value: slot, target: order.Stamp, unit: lead);
                    ev.Use();
                }
                if (HudPress(cell, slot == 0, true, tip))
                {
                    if (training) SelectDeckTab(HudTab.Queue, lead);
                    else Focus(order.Pos);
                }
                if (ev.type != EventType.Repaint) continue;
                if (plan != null) Portrait(cell, plan);
                else Ink.Label(cell, HudFit(title, cell.width - 6, 11), 11, hudText, TextAnchor.MiddleCenter, true);
                var number = new Rect(cell.x + 1, cell.y + 1, 27, 15);
                Ink.Box(number, Ink.Fade(hudDeep, .9f));
                Ink.Label(number, (slot + 1).ToString(), 11, hudText, TextAnchor.MiddleCenter, true);
                if (slot == 0 && training) HudBar(new Rect(cell.x, cell.yMax - 4, cell.width, 4), lead.Project, hudGold);
                else if (order?.Kind == ActionKind.Build && W.Get(order.Target) is Unit site)
                    HudBar(new Rect(cell.x, cell.yMax - 4, cell.width, 4), site.Progress, hudGold);
            }
        }

        void HudEquipment(Rect r, Unit lead, bool owned)
        {
            bool sandbox = W.Config.Mode == Rule.Sandbox && (!owned || !lead.Def.Builder && lead.Def.Factory == Branch.None);
            bool training = owned && lead.Def.Factory != Branch.None;
            float start = r.x;
            for (int i = sandbox ? 0 : 1; i < hudTiers.Length; i++)
            {
                float w = i == 0 ? 36 : i == 4 ? 53 : 45;
                Rect cell = new Rect(start, r.y, w, 25);
                bool enabled = BuildTierAvailable(i);
                bool shortcut = enabled && i > 0 && TierShortcut(KeyCode.Alpha0 + i);
                string tip = i == 0 ? "Show all tiers" : i == 4 ? "Experimental" : "Tech " + i;
                if (shortcut) tip += "  •  " + i;
                if (!enabled) tip += "\nNo plans available at this tier.";
                else if (i != 0 && (training || sandbox)) tip += "\nChoose again to show all tiers.";
                if (HudPress(cell, hudTier == i, enabled, tip)) SelectBuildTier(i);
                if (shortcut && showKeyLabels)
                {
                    KeyBadge(new Rect(start + 4, r.y + 4, 16, 17), i.ToString(), hudTier == i);
                    cell.xMin += 19;
                }
                Ink.Label(cell, hudTiers[i], 12, hudTier == i ? hudTeal : enabled ? hudText : Ink.Fade(hudMute, .64f), TextAnchor.MiddleCenter, true);
                start += w + 3;
            }
            start += 8;
            if (!training)
            {
                for (int i = sandbox ? 0 : 1; i < hudCats.Length; i++)
                {
                    float w = i == 0 ? 34 : r.width >= 785 ? 78 : i <= 2 ? 68 : i == 3 ? 59 : 45;
                    if (HudPill(new Rect(start, r.y, w, 25), hudCats[i], hudCategory == i, true, "Filter construction catalog"))
                    {
                        CancelTool();
                        hudCategory = hudCategory == i ? 0 : i;
                        hudPage = 0;
                    }
                    start += w + 3;
                }
            }
            int pages = CollectDeckSpecs(lead, true);
            if (training) HudUpgradeButtons(new Rect(r.x, r.y, r.width, 25), lead, start, r.y);
            Rect plans = PlanLane(r);
            var queued = new Rect(r.x, plans.yMax + 4, r.width, plans.height);
            Rect grid = HudStripRow(plans, ref hudPage, pages);
            BuildGrid(grid, lead, training, sandbox, hudPage * DeckSize);
            if (hudSpecs.Count == 0)
                Ink.Label(grid, "No plans match these filters.", 15, hudMute, TextAnchor.MiddleCenter);
            if (sandbox) HudSpawnFaction(new Rect(queued.x, queued.y + 8, 210, 34));
            else HudBuildQueue(queued, lead, training);
        }

        void HudSpawnFaction(Rect r)
        {
            int next = hudSpawnFaction;
            do next = (next + 1) % W.Factions.Count;
            while (next != hudSpawnFaction && Catalog.FactionBanned(W.Config, W.Factions, next));

            string faction = W.Factions[hudSpawnFaction];
            bool canChange = next != hudSpawnFaction;
            string label = HudFit(faction, r.width - 23, 13) + (canChange ? "  ›" : "");
            string tip = canChange ? $"Spawn {faction} units under your control. Click to switch to {W.Factions[next]}."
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
                if (u.Owner != Local || !u.Ready || (training ? u.Def.Factory == Branch.None : !u.Def.Builder)) continue;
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

            foreach (Spec d in W.Specs.Values)
            {
                if (d.Debris || (hudTier != 0 && d.Tier != hudTier)) continue;
                if (sandbox)
                {
                    if (d.Faction == hudSpawnFaction && (hudCategory == 0 || HudCategory(d) == hudCategory) && W.Allowed(d)) hudSpecs.Add(d);
                    continue;
                }
                if (training ? d.MadeAt == Branch.None : d.MadeAt != Branch.None ||
                    (hudCategory != 0 && HudCategory(d) != hudCategory)) continue;
                foreach (Unit candidate in hudBuilders)
                {
                    if (!W.CanMake(candidate, d)) continue;
                    hudSpecs.Add(d);
                    break;
                }
            }
            hudSpecs.Sort(HudCompareSpecs);
        }

        void HudUpgradeButtons(Rect region, Unit u, float x, float y)
        {
            if (!string.IsNullOrEmpty(u.Def.Upgrade) && W.Specs.TryGetValue(u.Def.Upgrade, out Spec main))
            {
                float w = Mathf.Min(126, region.xMax - x - 107);
                if (w >= 48 && HudPill(new Rect(x, y, w, region.height), "Upgrade " + HudTier(main.Tier), false,
                    W.CanUpgrade(u, main.Id), "Refit to " + main.Name + "\n" + HudRefitCost(u, main)))
                    HudSend(ActionKind.Upgrade, text: main.Id, unit: u);
                x += w + 5;
            }
            if (!string.IsNullOrEmpty(u.Def.SupportUpgrade) && W.Specs.TryGetValue(u.Def.SupportUpgrade, out Spec support) &&
                HudPill(new Rect(x, y, 104, region.height), "Support " + HudTier(support.Tier), false,
                    W.CanUpgrade(u, support.Id), "Refit to " + support.Name + "\n" + HudRefitCost(u, support)))
                HudSend(ActionKind.Upgrade, text: support.Id, unit: u);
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

        string HudRefitCost(Unit u, Spec d)
        {
            W.UpgradeCost(u, d, out float mass, out float energy, out float work);
            return HudWorkCost(mass, energy, work) + (d.Support ? "\n" + Purpose(d) : "");
        }

        static string HudWorkCost(float mass, float energy, float work) =>
            HudNumber(mass) + " mass  •  " + HudNumber(energy) + " energy  •  " + HudNumber(work) + " work";

        static int HudCategory(Spec d)
        {
            if (d.Factory != Branch.None) return 2;
            if (d.MassIn > 0 || d.EnergyIn > 0 || d.MassStore > 0 || d.EnergyStore > 0 || d.Role == Role.Station) return 1;
            if (d.Role == Role.Scout && d.Layer == Layer.Air) return 4;
            if (d.Radar > 0 || d.Sonar > 0 || d.Omni > 0 || d.Jamming > 0 || d.Veil > 0) return 4;
            if (d.Building && (d.Guns.Length > 0 || d.Shield > 0 || d.Role == Role.Wall)) return 3;
            return 5;
        }

        static int HudCompareSpecs(Spec a, Spec b)
        {
            int tier = a.Tier.CompareTo(b.Tier);
            if (tier != 0) return tier;
            int group = HudCategory(a).CompareTo(HudCategory(b));
            if (group != 0) return group;
            int role = a.Role.CompareTo(b.Role);
            if (role != 0) return role;
            int branch = a.Factory.CompareTo(b.Factory);
            return branch != 0 ? branch : string.CompareOrdinal(a.Id, b.Id);
        }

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

        void OrderButton(Rect rect, HudOrder order, bool ready = true)
        {
            if (!CommandButton(rect, order.Kind, order.Icon, order.Label, Tool == order.Kind, ready,
                ready ? order.Hint : "Unavailable for this selection")) return;
            if (order.Kind == ActionKind.Stop) { CancelTool(); HudSend(ActionKind.Stop); }
            else if (Tool == order.Kind) CancelTool();
            else Arm(order.Kind);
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
            if (!FieldHasAuthority || lead == null || lead.Owner != Local || !lead.Ready) return;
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

        static readonly ActionKind[] directOrderGrid =
        {
            ActionKind.Move, ActionKind.Patrol, ActionKind.Guard, ActionKind.Ground, ActionKind.Coordinate,
            ActionKind.Advance, ActionKind.Stop, ActionKind.Attack, ActionKind.Formation, ActionKind.Ping
        };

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
                    if (u.Owner != player || !u.Ready) continue;
                    Builder |= u.Def.Builder;
                    Transport |= u.Def.Capacity > 0;
                    Mobile |= !u.Def.Building;
                    Armed |= u.Def.Guns.Length > 0;
                    if (Factory == null && u.Def.Factory != Branch.None) Factory = u;
                }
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

        void HudOrderGrid(Rect r, Unit lead, bool temporary = false)
        {
            var options = new OrderOptions(hudSelected, Local);
            bool builder = options.Builder, transport = options.Transport, mobile = options.Mobile, armed = options.Armed;
            Unit factory = options.Factory;
            bool work = builder || factory != null;
            bool thirdRow = !temporary && (work || transport && (DirectKeys || armed));
            bool loadAtEnd = DirectKeys && mobile && !thirdRow && !temporary;
            int cols = DirectKeys ? 5 : work || armed ? 6 : 5;
            float w = (r.width + 4) / cols - 4;
            float height = thirdRow ? 31 : 48;
            int supportCount = (builder ? 5 : work ? 1 : 0) + (mobile || transport ? 1 : 0) + (transport ? 2 : 0);
            float supportWidth = (r.width + 4) / Mathf.Max(5, supportCount) - 4;
            Rect foot = new Rect(r.x, r.yMax - 30, r.width, 30);
            if (loadAtEnd) foot.width -= 114;
            int index = 0;
            for (int i = 0; i < hudOrders.Length; i++)
            {
                HudOrder action = hudOrders[i];
                bool ready = options.Allows(action.Kind);
                if (DirectKeys)
                {
                    int slot = Array.IndexOf(directOrderGrid, action.Kind);
                    if (slot >= 0)
                        OrderButton(new Rect(r.x + slot % cols * (w + 4), r.y + slot / cols * (height + 4), w, height), action, ready);
                    else if (temporary) continue;
                    else if (ready && loadAtEnd)
                        OrderButton(new Rect(foot.xMax + 4, foot.y, 110, 30), action);
                    else if (ready)
                        OrderButton(new Rect(r.x + index++ * (supportWidth + 4), r.y + 2 * (height + 4), supportWidth, height), action);
                }
                else if (ready)
                {
                    OrderButton(new Rect(r.x + index % cols * (w + 4), r.y + index / cols * (height + 4), w, height), action);
                    index++;
                }
            }
            if (temporary)
            {
                if (builder)
                    foreach (var plan in hotBuildTools)
                    {
                        string label = plan.Role == Role.Generator ? "T1 generator" : "T1 extractor";
                        if (showKeyLabels) label += "   Alt+" + BindingLabel(plan.Name, plan.Key);
                        if (HudPill(new Rect(foot.x, foot.y, 166, 30), label, false, true, "Choose the basic building"))
                            ArmHotBuild(plan.Role, plan.Branch);
                        foot.xMin += 170;
                    }
                Ink.Label(foot, "Release Alt to return to the build grid", 14, hudMute, TextAnchor.MiddleRight);
            }
            else if (factory != null)
            {
                UtilityButton(new Rect(foot.x, foot.y, 128, 30), factory, ActionKind.Rally);
                if (HudPill(new Rect(foot.x + 133, foot.y, 126, 30), "Patrol rally", false, true, "Send reinforcements on patrol")) ArmRally(ActionKind.Patrol);
                if (HudPill(new Rect(foot.x + 264, foot.y, 156, 30), "Attack-move rally", false, true, "Set an attack-move rally route")) ArmRally(ActionKind.Advance);
            }
            else CombatUtilities(foot, lead);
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
                    if (e == Enhancement.None) continue;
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
            Enhancement.Range => "Extend commander range by 25%.",
            Enhancement.Damage => "Increase commander damage by 35%.",
            Enhancement.Regen => "Restore 13 extra health per second.",
            Enhancement.Shield => "Absorb 650 damage. Uses 14 energy per second before discounts.",
            Enhancement.Stealth => "Hide from ordinary sensors. Uses 7 energy per second before discounts.",
            Enhancement.Cloak => "Unlock a toggle to disappear from normal sight. Uses 24 energy per second while on.",
            Enhancement.Teleport => "Unlock teleportation. Choose Teleport and click a destination.",
            Enhancement.Missile => "Unlock missile production. Queue ammunition before launch.",
            Enhancement.Torpedo => "Engage surface ships and submarines.",
            _ => u.Def.Faction switch
            {
                0 => "Add a 450-point personal shield with faster recharge.",
                1 => "Gain stealth and restore extra health while powered.",
                2 => "Reduce overcharge cost to 330 energy and recharge in 3.1 seconds.",
                _ => "Add a weapon that disrupts shields."
            }
        };

        void HudAddRefit(Unit u, string id, string type)
        {
            if (string.IsNullOrEmpty(id) || !W.Specs.TryGetValue(id, out Spec d)) return;
            hudAbilities.Add(new HudAbility(ActionKind.Upgrade, HudIcon.Advance, type + " " + HudTier(d.Tier),
                d.Name + "\n" + HudRefitCost(u, d), W.CanUpgrade(u, id), text: id, leadOnly: true));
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
            int cols = Mathf.Clamp(Mathf.FloorToInt(r.width / 114), 5, 12);
            int orderPages = Mathf.Max(1, Mathf.CeilToInt(orders.Count / (float)cols));
            float w = (r.width - (cols - 1) * 4) / cols;
            HudPager(new Rect(r.xMax - 87, r.y, 87, 21), ref hudOrderPage, orderPages);
            HudWheel(new Rect(r.x, r.y, r.width, 58), ref hudOrderPage, orderPages);
            if (orders.Count == 0)
                Ink.Label(new Rect(r.x + 4, r.y + 23, r.width, 31), hudRallyQueue ? "No rally points set." : "No orders queued.", 12, hudMute);
            for (int i = 0; i < cols && hudOrderPage * cols + i < orders.Count; i++)
            {
                int index = hudOrderPage * cols + i;
                Order order = orders[index];
                Rect card = new Rect(r.x + i * (w + 4), r.y + 24, w, 31);
                string title = HudName(order.Kind.ToString());
                if (order.Kind == ActionKind.Build && W.Specs.TryGetValue(order.Text, out Spec d)) title = RoleTitle(d);
                Unit target = W.Get(order.Target);
                float progress = order.Kind == ActionKind.Build && target != null ? target.Progress : -1;
                if (HudQueueCard(card, index + 1, title, progress, owned, index == 0, "Focus waypoint. Drag it on the map to edit.", out bool focusOrder))
                    HudSend(ActionKind.Delete, value: hudRallyQueue ? -1 - index : index, target: order.Stamp, unit: u);
                else if (focusOrder) Focus(order.Pos);
            }

            Ink.Box(new Rect(r.x, r.y + 62, r.width, 1), hudRule);
            HudHeader(new Rect(r.x, r.y + 67, 142, 21), "INDUSTRY  /  " + u.Queue.Count);
            bool hasProject = !string.IsNullOrEmpty(u.Upgrade) || u.Enhancing != Enhancement.None;
            int jobs = u.Queue.Count + (hasProject ? 1 : 0);
            if (u.Repeat) Ink.Label(new Rect(r.x + 149, r.y + 67, 122, 21), "REPEAT ENABLED", 10, hudTeal, TextAnchor.MiddleLeft, true);
            if (u.Paused) Ink.Label(new Rect(r.x + 275, r.y + 67, 156, 21), "WORK PAUSED", 10, hudGold, TextAnchor.MiddleLeft, true);
            int productionPages = Mathf.Max(1, Mathf.CeilToInt(jobs / (float)cols));
            HudPager(new Rect(r.xMax - 87, r.y + 66, 87, 21), ref hudProductionPage, productionPages);
            HudWheel(new Rect(r.x, r.y + 63, r.width, 66), ref hudProductionPage, productionPages);
            if (jobs == 0)
                Ink.Label(new Rect(r.x + 4, r.y + 90, r.width, 31), "No projects in progress.", 12, hudMute);
            for (int i = 0; i < cols && hudProductionPage * cols + i < jobs; i++)
            {
                int slot = hudProductionPage * cols + i;
                int index = hasProject ? slot - 1 : slot;
                string title;
                if (index < 0)
                    title = u.Enhancing != Enhancement.None ? HudName(u.Enhancing.ToString()) :
                        W.Specs.TryGetValue(u.Upgrade, out Spec d) ? d.Name : "Upgrade";
                else if (W.Specs.TryGetValue(u.Queue[index], out Spec queued))
                    title = queued.Role == Role.Scout && queued.Layer == Layer.Air
                        ? HudTier(queued.Tier) + " " + RoleTitle(queued) : RoleTitle(queued);
                else title = u.Queue[index] == "@ordnance" ? "Ordnance" : u.Queue[index];
                Rect card = new Rect(r.x + i * (w + 4), r.y + 91, w, 31);
                float progress = slot == 0 ? u.Project : -1;
                if (HudQueueCard(card, slot + 1, title, progress, owned, slot == 0, "Current production or refit", out _))
                    HudSend(ActionKind.RemoveProduction, value: index, unit: u);
            }
        }

        bool HudQueueCard(Rect card, int number, string title, float progress, bool editable, bool first, string tip, out bool focus)
        {
            Rect main = new Rect(card.x, card.y, card.width - (editable ? 22 : 0), card.height);
            focus = HudPress(main, first, true, title + (progress >= 0 ? "  " + Mathf.RoundToInt(progress * 100) + "%" : "") + "\n" + tip);
            Ink.Label(new Rect(main.x + 5, main.y + 1, 15, 25), number.ToString("00"), 9, hudTeal, TextAnchor.MiddleLeft, true);
            Ink.Label(new Rect(main.x + 23, main.y + 1, main.width - 26, 25), HudFit(title, main.width - 25, 11),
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
                    if ((kind == ActionKind.Pause || kind == ActionKind.Repeat) && (!u.Ready || !DeckUtility(u, kind).Ready)) continue;
                    list.Add(u.Id);
                }
                ids = list.ToArray();
            }
            Send(new Command { Kind = kind, Ids = ids, Text = text, Value = value, Target = target });
        }

        int AmmoForHud(Unit u) => W.AmmoCapacity(u);
    }
}
