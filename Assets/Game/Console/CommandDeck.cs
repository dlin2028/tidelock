using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public partial class Game
    {
        readonly struct DeckPlan
        {
            public readonly Role Role;
            public readonly Branch Factory;
            public readonly int Tier, MinTier;
            public DeckPlan(Role role, int tier = 0, Branch factory = Branch.None, int minTier = 1)
            {
                Role = role;
                Factory = factory;
                Tier = tier;
                MinTier = minTier;
            }
        }

        static readonly DeckPlan[] landFavorites =
        {
            new(Role.Tank, 1), new(Role.Engineer), new(Role.Scout), new(Role.Artillery), new(Role.AA),
            new(Role.Heavy), new(Role.Shield), new(Role.Radar), new(Role.Tank, 2), new(Role.Jammer)
        };
        static readonly DeckPlan[] airFavorites =
        {
            new(Role.Fighter, 1), new(Role.Engineer), new(Role.Bomber), new(Role.Scout), new(Role.Transport, 1),
            new(Role.Gunship), new(Role.Radar), new(Role.TorpedoBomber), new(Role.Fighter, minTier: 2), new(Role.Transport, 2)
        };
        static readonly DeckPlan[] seaFavorites =
        {
            new(Role.Frigate), new(Role.Engineer), new(Role.Submarine), new(Role.Destroyer), new(Role.Cruiser),
            new(Role.Battleship), new(Role.Battlecruiser), new(Role.Carrier, factory: Branch.Air), new(Role.MissileSub), new(Role.Sonar)
        };
        static readonly Role[] findFavorites = { Role.Commander, Role.Engineer, Role.Factory, Role.Tank, Role.Scout };

        static Rect OrderCell(Rect r, OrderOptions options, int column, int row)
        {
            int columns = options.Builder ? options.Transport ? 9 : 8 : 7;
            float pitch = (r.width + 3) / columns, height = (r.height - 33) * .5f;
            return new Rect(r.x + column * pitch, r.y + 30 + row * (height + 3), pitch - 3, height);
        }

        // The left five columns follow the order keys on the keyboard.
        // Builders and transports get extra columns without moving the main commands.
        void HudOrderStrip(Rect r, Unit lead, OrderOptions options)
        {
            bool focused = hudTab == HudTab.Orders || hudTab == HudTab.Basics && lead.Def.Factory == Branch.None && !lead.Def.Building;
            bool alt = DirectKeys && ChartAlt && !ChartControl && !Input.GetKey(KeyCode.Space) && GridVisible(lead);
            var heading = new Rect(r.x, r.y, r.width - 78, 25);
            if (HudPress(heading, focused || alt, true, "Open order details")) SelectDeckTab(HudTab.Orders, lead);
            Ink.Label(heading, "Orders", 14, focused || alt ? hudTeal : hudText, TextAnchor.MiddleCenter, true);
            KeyBadge(new Rect(heading.x + 5, heading.y + 4, 26, 17), DeckTabKey(HudTab.Orders), focused);
            if (HudActionButton(new Rect(r.xMax - 74, r.y, 74, 25), HudIcon.Radar, "Map",
                hudDrawer == HudDrawer.Map, true, "Open tactical map")) HudToggleDrawer(HudDrawer.Map);

            Rect Cell(int column, int row) => OrderCell(r, options, column, row);
            int extra = 0;
            foreach (HudOrder order in hudOrders)
            {
                bool ready = options.Allows(order.Kind);
                int i = Array.IndexOf(directOrderGrid, order.Kind);
                if (i < 0 && !ready) continue;
                var cell = i >= 0 ? Cell(i % 5, i / 5) : Cell(5 + extra / 2, extra % 2);
                if (i < 0) extra++;
                bool active = Tool == order.Kind;
                string key = ready ? ActionKey(order.Kind) : "";
                if (HudPress(cell, active, ready, order.Label + "  " + key + "\n" + order.Hint))
                {
                    if (order.Kind == ActionKind.Stop) { CancelTool(); HudSend(ActionKind.Stop); }
                    else if (active) CancelTool();
                    else Arm(order.Kind);
                }
                Color tint = !ready ? Ink.Fade(hudMute, .38f) :
                    order.Kind is ActionKind.Attack or ActionKind.Advance or ActionKind.Ground ? hudDanger :
                    i < 0 || order.Kind == ActionKind.Stop ? hudGold : hudTeal;
                float size = Mathf.Min(26, cell.width - 6);
                HudMark(new Rect(cell.center.x - size / 2, cell.center.y - size / 2 - 6, size, size), order.Icon, tint, 2);
                float badge = Mathf.Min(cell.width - 2, key.Length > 1 ? 37 : 17);
                KeyBadge(new Rect(cell.xMax - badge - 1, cell.yMax - 17, badge, 16), key, active || alt);
            }
        }

        void HudDeckTabs(Rect r, Unit lead, bool owned, bool spawn)
        {
            float y = r.y;
            bool train = owned && lead.Def.Factory != Branch.None;
            float step = (r.height + 3) / (train && DeckAvailable(HudTab.Templates, lead) ? 5 : 4);
            void Tab(HudTab tab, HudIcon icon, string label, string hint)
            {
                Rect cell = new Rect(r.x, y, r.width, step - 3);
                bool active = hudTab == tab || tab == HudTab.Systems && hudTab == HudTab.Basics && lead.Def.Building && !train;
                string key = DeckTabKey(tab);
                if (HudPress(cell, active, true, hint + "  •  " + key)) SelectDeckTab(tab, lead);
                Color accent = active ? hudGold : hudMute;
                if (active)
                {
                    Ink.Box(cell, Ink.Fade(hudGold, .15f));
                    Ink.Border(cell, hudGold);
                }
                float size = Mathf.Min(16, cell.height - 18);
                HudMark(new Rect(cell.center.x - size / 2, y + 2, size, size), icon, accent, 1.8f);
                Ink.Label(new Rect(cell.x, cell.yMax - 16, cell.width, 16), label, 11, active ? hudGold : hudText, TextAnchor.MiddleCenter, true);
                if (showKeyLabels && key.Length == 1) KeyBadge(new Rect(cell.xMax - 17, y + 2, 15, 15), key, active);
                y += step;
            }

            if (train) Tab(HudTab.Basics, HudIcon.Ferry, "Train", "Common production plans");
            if (lead == null) Tab(HudTab.Basics, HudIcon.People, "Find", "Find units");
            if (DeckAvailable(HudTab.Equipment, lead))
                Tab(HudTab.Equipment, HudIcon.Repair, spawn ? "Spawn" : "Build", spawn ? "Place sandbox units" : "Build and train. Click again to reset filters");
            if (owned) Tab(HudTab.Systems, HudIcon.Power, "Systems", "Upgrades, abilities and behavior");
            if (lead != null) Tab(HudTab.Queue, HudIcon.Paths, "Queue", "Manage orders, rally routes and production");
            if (DeckAvailable(HudTab.Templates, lead)) Tab(HudTab.Templates, HudIcon.Area, "Templates", "Save and reuse a base layout");
        }

        static Rect DeckBody(Rect r) => new Rect(r.x + 79, r.y, r.width - 79, r.height);

        void HudWorkbench(Rect r, Unit lead, bool owned)
        {
            bool factory = owned && lead.Def.Factory != Branch.None;
            bool producer = factory || owned && lead.Def.Builder;
            bool spawn = !Observing && !Replay && W.Config.Mode == Rule.Sandbox && !producer;
            HudDeckTabs(new Rect(r.x, r.y, 70, r.height), lead, owned, spawn);
            Rect body = DeckBody(r);
            if (hudTab == HudTab.Equipment && (producer || spawn)) HudEquipment(body, lead, owned);
            else if (hudTab == HudTab.Orders && owned) HudOrderGrid(body, lead);
            else if (hudTab == HudTab.Systems && owned) HudSystems(body, lead);
            else if (hudTab == HudTab.Templates && owned) HudTemplates(body, lead);
            else if (hudTab == HudTab.Queue && lead != null) HudQueues(body, lead, owned);
            else if (lead == null) QuickFind(body);
            else if (!lead.Ready)
                Ink.Label(body, lead.Carrier != 0 ? "On board a transport. Select the transport to unload." :
                    "Under construction. Select an engineer and right-click here to help finish it.", 17, hudMute, TextAnchor.MiddleCenter);
            else if (factory) QuickTrain(body, lead);
            else if (lead.Def.Building && owned) { hudTab = HudTab.Systems; HudSystems(body, lead); }
            else if (owned) HudOrderGrid(body, lead);
        }

        static Rect DeckCell(Rect r, int index, int count)
        {
            float w = Mathf.Min(256, (r.width + 9) / count);
            return new Rect(r.x + index * w, r.y, w - 9, r.height);
        }

        static void DeckLabel(Rect r, string title, string subtitle)
        {
            Ink.Label(new Rect(r.x + 3, r.y + 54, r.width - 6, 26), title, r.width < 140 ? 14 : 17, hudText, TextAnchor.MiddleCenter, true);
            Ink.Label(new Rect(r.x + 3, r.y + 79, r.width - 6, 22), subtitle, 14, hudMute, TextAnchor.MiddleCenter);
        }

        void QuickFind(Rect r)
        {
            int owner = Local >= 0 ? Local : Mathf.Max(0, Viewer);
            bool Visible(Unit u) => u.Ready && W.Seen(Viewer, u) == Visibility.Visible;
            bool Plane(Unit u, int tier) => u.Owner == owner && u.Role == Role.Scout && u.Layer == Layer.Air && u.Def.Tier == tier;
            Unit basic = W.Units.Find(u => Plane(u, 1) && Visible(u));
            Unit elite = W.Units.Find(u => Plane(u, 3) && Visible(u));
            int columns = findFavorites.Length + (basic == null ? 0 : 1) + (elite == null ? 0 : 1);
            int index = 0;
            void Show(Unit unit, string label, Predicate<Unit> matches)
            {
                var cell = DeckCell(r, index++, columns);
                if (HudPress(cell, false, true, Purpose(unit.Def)))
                {
                    SelectFieldUnits(matches, false, false);
                    Focus(unit.Pos);
                }
                Portrait(new Rect(cell.x, cell.y, cell.width, 61), unit.Def);
                DeckLabel(cell, label, cell.width < 120 ? "Select" : "Select and center");
            }
            foreach (var role in findFavorites)
            {
                bool Matches(Unit u) => u.Owner == owner && u.Role == role && (role != Role.Scout || u.Layer != Layer.Air);
                var unit = W.Units.Find(u => Matches(u) && Visible(u));
                if (unit != null) Show(unit, role == Role.Factory ? "Factories" : RoleTitle(unit.Def), Matches);
            }
            if (basic != null) Show(basic, "T1 Scout plane", u => Plane(u, 1));
            if (elite != null) Show(elite, "T3 Scout plane", u => Plane(u, 3));
            if (index == 0) Ink.Label(r, "Select a visible unit to inspect it.", 18, hudMute, TextAnchor.MiddleCenter);
        }

        const int DeckSize = 10;
        readonly bool[] deckLocked = new bool[DeckSize];

        int CollectDeckSpecs(Unit lead, bool catalog)
        {
            hudSpecs.Clear();
            Array.Clear(deckLocked, 0, DeckSize);
            if (catalog)
            {
                CollectCatalog(lead);
                int pages = Mathf.Max(1, (hudSpecs.Count + DeckSize - 1) / DeckSize);
                hudPage = Mathf.Clamp(hudPage, 0, pages - 1);
                return pages;
            }

            Branch branch = lead.Def.Factory;
            var plans = branch switch
            {
                Branch.Air => airFavorites,
                Branch.Naval => seaFavorites,
                _ => landFavorites
            };
            for (int i = 0; i < DeckSize; i++) hudSpecs.Add(null);
            foreach (Spec d in W.Specs.Values)
            {
                if (d.Faction != lead.Def.Faction || d.Debris || d.MadeAt != branch) continue;
                for (int i = 0; i < plans.Length; i++)
                {
                    var plan = plans[i];
                    if (d.Role == Role.Factory && d.Support) continue;
                    if (d.Role != plan.Role || d.Factory != plan.Factory || plan.Tier != 0 && d.Tier != plan.Tier) continue;
                    if (d.Tier < plan.MinTier) continue;
                    var current = hudSpecs[i];
                    bool locked = !W.CanMake(lead, d);
                    if (current != null)
                    {
                        if (locked && (!deckLocked[i] || d.Tier >= current.Tier)) continue;
                        if (!locked && !deckLocked[i] && d.Tier <= current.Tier) continue;
                    }
                    hudSpecs[i] = d;
                    deckLocked[i] = locked;
                }
            }
            return 1;
        }

        void ActivateSlot(Unit lead, int slot, bool batch)
        {
            if (!FieldHasAuthority || slot < 0 || slot >= DeckSize) return;
            bool catalog = hudTab == HudTab.Equipment;
            bool training = lead != null && lead.Def.Factory != Branch.None;
            bool builder = lead != null && lead.Def.Builder;
            bool sandbox = catalog && W.Config.Mode == Rule.Sandbox && !training && !builder;
            if (!sandbox && (!training && !builder || !lead.Ready || lead.Owner != Local))
            {
                Toast("Select a builder or factory");
                return;
            }
            if (!catalog && (builder || hudTab != HudTab.Basics)) OpenDeckTab(HudTab.Basics);
            catalog = hudTab == HudTab.Equipment;
            CollectDeckSpecs(lead, catalog);
            int index = (catalog ? hudPage * DeckSize : 0) + slot;
            if (index >= hudSpecs.Count || hudSpecs[index] == null || deckLocked[slot])
            {
                Toast("Plan unavailable with this selection");
                return;
            }
            Spec plan = hudSpecs[index];
            ChoosePlan(plan, training, sandbox, batch);
        }

        void ChoosePlan(Spec d, bool train, bool sandbox, bool batch)
        {
            if (train)
            {
                for (int n = 0; n < (batch ? 5 : 1); n++) HudSend(ActionKind.Train, text: d.Id);
            }
            else Arm(sandbox ? ActionKind.Spawn : ActionKind.Build, d);
        }

        void PlanButton(Rect cell, Spec d, bool train, bool sandbox, bool chosen, bool locked, string tip)
        {
            var ev = Event.current;
            if (train && ev.type == EventType.MouseDown && ev.button == 1 && cell.Contains(Pointer))
            {
                HudSend(ActionKind.RemoveProduction, text: d.Id);
                ev.Use();
            }
            if (!HudPress(cell, chosen, !locked, tip)) return;
            if (chosen) CancelTool();
            else ChoosePlan(d, train, sandbox, ev.shift);
        }

        void PlanQueue(Rect cell, Unit lead, Spec d)
        {
            int count = 0;
            foreach (string id in lead.Queue) if (id == d.Id) count++;
            if (count == 0) return;
            var badge = new Rect(cell.x + 2, cell.y + Mathf.Min(21, cell.height - 16), 26, 15);
            Ink.Box(badge, hudTeal);
            Ink.Label(badge, "×" + count, 12, hudDeep, TextAnchor.MiddleCenter, true);
            if (lead.Queue[0] == d.Id && lead.Enhancing == Enhancement.None && string.IsNullOrEmpty(lead.Upgrade))
                HudBar(new Rect(cell.x, cell.yMax - 3, cell.width, 3), lead.Project, hudTeal);
        }

        static void PlanCost(float x, float y, Spec d, float space = 98)
        {
            float step = Mathf.Min(48, space * .5f);
            int size = step >= 44 ? 12 : 11;
            HudMark(new Rect(x, y + 4, 10, 10), HudIcon.Mass, hudGold);
            Ink.Label(new Rect(x + 12, y, step - 12, 18), HudNumber(d.Mass), size, hudGold);
            HudMark(new Rect(x + step, y + 4, 10, 10), HudIcon.Energy, hudTeal);
            Ink.Label(new Rect(x + step + 12, y, step - 12, 18), HudNumber(d.Energy), size, hudTeal);
        }

        static Rect PlanCell(Rect r, int index)
        {
            // Keep portraits compact on panoramic displays.
            float pitch = Mathf.Min(94, (r.width + 4) / DeckSize);
            return new Rect(r.x + index * pitch, r.y, pitch - 4, r.height);
        }

        void BuildGrid(Rect r, Unit lead, bool train, bool sandbox, int offset)
        {
            for (int i = 0; i < DeckSize && offset + i < hudSpecs.Count; i++)
            {
                Spec d = hudSpecs[offset + i];
                if (d == null) continue;
                Rect cell = PlanCell(r, i);
                bool locked = deckLocked[i];
                bool chosen = Blueprint == d && (Tool == ActionKind.Build || Tool == ActionKind.Spawn);
                string key = SlotLabel(i);
                string title = RoleTitle(d);
                bool hover = cell.Contains(Pointer);
                string tip = null;
                if (hover)
                {
                    tip = key + "    " + title + "  •  " + d.Name + "\n" + Purpose(d);
                    if (!sandbox)
                    {
                        float seconds = d.Work / Mathf.Max(1, lead.Def.Power);
                        tip += "\n" + HudNumber(d.Mass) + " mass   •   " + HudNumber(d.Energy) + " energy   •   about " + HudNumber(seconds) + "s";
                    }
                    tip += locked ? "\nRequires " + HudTier(d.Tier) + " production and permission under match rules." :
                        !train ? "\nClick the map to place. Shift queues. Esc cancels." :
                        DirectKeys ? "\nShift adds five. Ctrl removes one. Ctrl+Shift removes five.\nRight-click removes the last match per factory." :
                        "\nShift adds five. Right-click removes the last match per factory.";
                }

                PlanButton(cell, d, train, sandbox, chosen, locked, tip);
                if (Event.current.type != EventType.Repaint) continue;
                Ink.Box(cell, Ink.Fade(hudTeal, hover ? .12f : .035f));
                Portrait(new Rect(cell.x + 1, cell.y, cell.width - 2, cell.height - 12), d);
                Ink.Glyph(new Rect(cell.x + 2, cell.y + 2, 19, 19), d.Role, chosen || hover ? hudGold : hudTeal);
                Ink.Label(new Rect(cell.xMax - 24, cell.y + 1, 22, 15), HudTier(d.Tier), 11, hudText, TextAnchor.MiddleCenter, true);
                float badge = !showKeyLabels ? 0 : key.Length == 1 ? 18 : key.Length <= 5 ? 34 : 45;
                float space = cell.width - badge - 6;
                if (space >= 33)
                {
                    string name = locked ? "Locked" : title;
                    Ink.Label(new Rect(cell.x + 3, cell.yMax - 17, space, 16), HudFit(name, space, 11),
                        11, locked ? hudMute : hudText, TextAnchor.MiddleLeft, true);
                }
                KeyBadge(new Rect(cell.xMax - badge - 1, cell.yMax - 18, badge, 17), key, chosen || !DirectKeys && ChartAlt && !locked);
                if (locked) Ink.Box(cell, Ink.Fade(hudDeep, hover ? .18f : .48f));
                if (train) PlanQueue(cell, lead, d);
                bool recommended = InLesson && !locked && d.Tier == 1 && (lessonStep == 0 && d.Role == Role.Extractor || lessonStep == 2 && d.Role == Role.Tank);
                if (chosen || hover || recommended) Ink.Border(cell, chosen || recommended ? hudGold : hudTeal, 2);
            }
        }

        // The main scout key follows the highest unlocked tier. Keep the cheap plane
        // beside the factory controls once the grid switches to the T3 plane.
        void BasicScoutButton(Rect cell, Unit lead)
        {
            Spec scout = W.Find(lead.Def.Faction, Role.Scout, 1, Branch.Air);
            if (!W.CanMake(lead, scout) || hudSpecs.Contains(scout)) return;
            string tip = cell.Contains(Pointer)
                ? scout.Name + "\n" + Purpose(scout) + "\nShift adds five. Right-click removes the last match per factory."
                : null;
            PlanButton(cell, scout, train: true, sandbox: false, chosen: false, locked: false, tip: tip);
            Portrait(new Rect(cell.x + 1, cell.y, 35, cell.height), scout);
            Ink.Label(new Rect(cell.x + 36, cell.y, 101, cell.height), "T1 " + RoleTitle(scout), 13, hudText, TextAnchor.MiddleLeft, true);
            PlanCost(cell.x + 137, cell.y + 6, scout);
            PlanQueue(cell, lead, scout);
        }

        void QuickTrain(Rect r, Unit lead)
        {
            CollectDeckSpecs(lead, false);
            BuildGrid(new Rect(r.x, r.y, r.width, 59), lead, true, false, 0);
            HudBuildQueue(new Rect(r.x, r.y + 63, r.width, 54), lead, true);
            Rect foot = new Rect(r.x, r.yMax - 30, r.width, 30);
            if (lead.Def.Factory == Branch.Air && lead.Def.Tier >= 3 &&
                string.IsNullOrEmpty(lead.Def.Upgrade) && string.IsNullOrEmpty(lead.Def.SupportUpgrade))
                BasicScoutButton(new Rect(foot.x, foot.y, 235, 30), lead);
            else HudUpgradeButtons(foot, lead, foot.x, foot.y);
            string hint = DirectKeys ? "Shift +5    /    Ctrl −1" : "Shift ×5    /    Right-click −1";
            if (foot.width >= 850) Ink.Label(new Rect(foot.xMax - 205, foot.y, 205, 30), hint, 14, hudMute, TextAnchor.MiddleRight, true);
        }
    }
}
