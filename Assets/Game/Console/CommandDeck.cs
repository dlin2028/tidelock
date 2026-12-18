using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public partial class Game
    {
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
            bool focused = OrdersFocused(lead);
            bool alt = AltOrders(lead);
            var heading = new Rect(r.x, r.y, r.width - 78, 25);
            if (HudPress(heading, focused || alt, true, "Open order details")) SelectDeckTab(HudTab.Orders, lead);
            Ink.Label(heading, "Orders", 14, focused || alt ? hudTeal : hudText, TextAnchor.MiddleCenter, true);
            KeyBadge(new Rect(heading.x + 5, heading.y + 4, 26, 17), DeckTabKey(HudTab.Orders), focused);
            if (HudActionButton(new Rect(r.xMax - 74, r.y, 74, 25), HudIcon.Radar, "Map",
                hudDrawer == HudDrawer.Map, true, "Open tactical map")) HudToggleDrawer(HudDrawer.Map);

            Rect Cell(int column, int row) => OrderCell(r, options, column, row);
            if (Event.current.type == EventType.Repaint) hoveredOrder = null;
            for (int i = 0; i < primaryOrders.Length; i++)
            {
                HudOrder order = primaryOrders[i];
                OrderTile(Cell(i % 5, i / 5), order, options.Allows(order.Kind), alt);
            }
            int extra = 0;
            foreach (HudOrder order in supportOrders)
            {
                if (!options.Allows(order.Kind)) continue;
                OrderTile(Cell(5 + extra / 2, extra % 2), order, true, false);
                extra++;
            }
            if ((!focused || Hot) && hoveredOrder is HudOrder hover) OrderPreview(hover, options);
        }

        void HudDeckTabs(Rect r, Unit lead, bool owned, bool spawn)
        {
            float y = r.y;
            float step = (r.height + 3) / 4;
            void Tab(HudTab tab, HudIcon icon, string label, string hint)
            {
                Rect cell = new Rect(r.x, y, r.width, step - 3);
                bool active = hudTab == tab || tab == HudTab.Systems && hudTab == HudTab.Basics && lead.Def.Building;
                string key = DeckTabKey(tab);
                if (HudPress(cell, active, true, hint + "  •  " + key)) SelectDeckTab(tab, lead);
                Color accent = active ? hudGold : hudMute;
                if (active)
                {
                    Ink.Box(cell, Ink.Fade(hudGold, .15f));
                    Ink.Border(cell, hudGold);
                }
                HudMark(new Rect(cell.center.x - 8, y + 3, 16, 16), icon, accent, 1.8f);
                Ink.Label(new Rect(cell.x, cell.yMax - 16, cell.width, 16), label, 11, active ? hudGold : hudText, TextAnchor.MiddleCenter, true);
                if (showKeyLabels && key.Length == 1) KeyBadge(new Rect(cell.xMax - 17, y + 2, 15, 15), key, active);
                y += step;
            }

            if (lead == null) Tab(HudTab.Basics, HudIcon.People, "Find", "Find units");
            else if (Hot && owned && !lead.Def.Building && !lead.Def.Builder && lead.Def.Factory == Branch.None)
                Tab(HudTab.Basics, HudIcon.People, "Units", "Show selected unit types");
            if (DeckAvailable(HudTab.Equipment, lead))
                Tab(HudTab.Equipment, HudIcon.Repair, spawn ? "Spawn" : "Build", spawn ? "Place sandbox units" : "Build and train. Click again to reset filters");
            if (owned) Tab(HudTab.Systems, HudIcon.Power, "Systems", "Upgrades, abilities and behavior");
            if (lead != null) Tab(HudTab.Queue, HudIcon.Paths, "Queue", "Manage orders, rally routes and production");
            if (DeckAvailable(HudTab.Templates, lead)) Tab(HudTab.Templates, HudIcon.Area, "Templates", "Save and reuse a base layout");
        }

        static Rect DeckBody(Rect r) => new Rect(r.x + 79, r.y, r.width - 79, r.height);

        void HudWorkbench(Rect r, Unit lead, bool owned, OrderOptions options)
        {
            bool factory = owned && lead.Def.Factory != Branch.None;
            bool producer = factory || owned && lead.Def.Builder;
            bool spawn = !Observing && !Replay && W.Config.Mode == Rule.Sandbox && !producer;
            HudDeckTabs(new Rect(r.x, r.y, 70, r.height), lead, owned, spawn);
            Rect body = DeckBody(r);
            if (hudTab == HudTab.Equipment && (spawn || producer && lead.CanPlan)) HudEquipment(body, lead, owned);
            else if (Hot && owned && hudTab == HudTab.Basics && !producer && !lead.Def.Building) ArmyStrip(body,lead);
            else if (owned && OrdersFocused(lead)) HudOrderSummary(body, lead, options);
            else if (hudTab == HudTab.Systems && owned) HudSystems(body, lead);
            else if (hudTab == HudTab.Templates && owned) HudTemplates(body, lead);
            else if (hudTab == HudTab.Queue && lead != null) HudQueues(body, lead, owned);
            else if (lead == null) QuickFind(body);
            else if (!lead.Ready)
                Ink.Label(body, lead.Carrier != 0 ? "On board a transport. Select the transport to unload." :
                    "Under construction. Select an engineer and right-click here to help finish it.", 17, hudMute, TextAnchor.MiddleCenter);
            else if (lead.Def.Building && owned) { hudTab = HudTab.Systems; HudSystems(body, lead); }
        }

        static Rect DeckCell(Rect r, int index, int count)
        {
            float w = Mathf.Min(256, (r.width + 9) / count);
            return new Rect(r.x + index * w, r.y, w - 9, r.height);
        }

        static void DeckLabel(Rect r, string title, string subtitle)
        {
            Ink.Label(new Rect(r.x + 3, r.y + 82, r.width - 6, 26), title, r.width < 140 ? 14 : 17, hudText, TextAnchor.MiddleCenter, true);
            Ink.Label(new Rect(r.x + 3, r.y + 108, r.width - 6, 22), subtitle, 14, hudMute, TextAnchor.MiddleCenter);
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
                PreviewPlan(cell, unit.Def, "Click to select and center this group.");
                if (HudPress(cell, false, true, null))
                {
                    SelectFieldUnits(matches, false, false);
                    Focus(unit.Pos);
                }
                Portrait(new Rect(cell.x, cell.y, cell.width, 86), unit.Def);
                StrategicIcon(new Rect(cell.x + 5, cell.y + 5, 26, 26), unit.Def, hudTeal);
                DeckLabel(cell, HudFit(label, cell.width - 6, cell.width < 140 ? 14 : 17), cell.width < 120 ? "Select" : "Select and center");
            }
            foreach (var role in findFavorites)
            {
                bool Matches(Unit u) => u.Owner == owner && u.Role == role && (role != Role.Scout || u.Layer != Layer.Air);
                var unit = W.Units.Find(u => Matches(u) && Visible(u));
                if (unit != null) Show(unit, role == Role.Factory ? "Factories" : RoleTitle(unit.Def), Matches);
            }
            if (basic != null) Show(basic, "T1 " + RoleTitle(basic.Def), u => Plane(u, 1));
            if (elite != null) Show(elite, "T3 " + RoleTitle(elite.Def), u => Plane(u, 3));
            if (index == 0) Ink.Label(r, "Select a visible unit to inspect it.", 18, hudMute, TextAnchor.MiddleCenter);
        }

        const int DeckSize = 10;
        readonly HashSet<Spec> lockedPlans = new();

        int CollectDeckSpecs(Unit lead)
        {
            hudSpecs.Clear();
            lockedPlans.Clear();
            CollectCatalog(lead);
            int pages = Mathf.Max(1, (hudSpecs.Count + DeckSize - 1) / DeckSize);
            hudPage = Mathf.Clamp(hudPage, 0, pages - 1);
            return pages;
        }

        void ActivateSlot(Unit lead, int slot, bool batch)
        {
            if (!FieldHasAuthority || slot < 0 || slot >= DeckSize) return;
            bool training = lead != null && lead.Def.Factory != Branch.None;
            bool builder = lead != null && lead.Def.Builder;
            bool sandbox = hudTab == HudTab.Equipment && W.Config.Mode == Rule.Sandbox && !training && !builder;
            if (!sandbox && (!training && !builder || !lead.CanPlan || lead.Owner != Local))
            {
                Toast("Select a builder or factory");
                return;
            }
            if (hudTab != HudTab.Equipment) OpenDeckTab(HudTab.Basics);
            CollectDeckSpecs(lead);
            int index = hudPage * DeckSize + slot;
            if (index >= hudSpecs.Count || hudSpecs[index] == null || lockedPlans.Contains(hudSpecs[index]))
            {
                Toast("Plan unavailable with this selection");
                return;
            }
            ChoosePlan(hudSpecs[index], training, sandbox, batch);
        }

        void ChoosePlan(Spec d, bool train, bool sandbox, bool batch)
        {
            if (train)
            {
                for (int n = 0; n < (batch ? 5 : 1); n++) HudSend(ActionKind.Train, text: d.Id);
            }
            else Arm(sandbox ? ActionKind.Spawn : ActionKind.Build, d);
        }

        void PlanButton(Rect cell, Spec d, bool train, bool sandbox, bool chosen, bool locked)
        {
            var ev = Event.current;
            if (train && !locked && ev.type == EventType.MouseDown && ev.button == 1 && cell.Contains(Pointer))
            {
                HudSend(ActionKind.RemoveProduction, text: d.Id);
                ev.Use();
            }
            if (!HudPress(cell, chosen, !locked, null)) return;
            if (chosen) CancelTool();
            else ChoosePlan(d, train, sandbox, ev.shift);
        }

        void PlanQueue(Rect cell, Unit lead, Spec d)
        {
            int count = 0;
            foreach (string id in lead.Queue) if (id == d.Id) count++;
            if (count == 0) return;
            var badge = new Rect(cell.x + 2, cell.y + 21, 26, 15);
            Ink.Box(badge, hudTeal);
            Ink.Label(badge, "×" + count, 12, hudDeep, TextAnchor.MiddleCenter, true);
            if (lead.Queue[0] == d.Id && lead.Enhancing == Enhancement.None && string.IsNullOrEmpty(lead.Upgrade))
                HudBar(new Rect(cell.x, cell.yMax - 3, cell.width, 3), lead.Project, hudTeal);
        }

        string PlanHint(Spec d, Unit lead, bool train, bool sandbox, bool locked)
        {
            if (locked)
            {
                if (!W.Allowed(d)) return "Disabled by the match rules.";
                if (lead.Def.Id == "1.cell") return "A Brood Cell can only train Latches and Needlebacks.";
                if (train && !lead.Def.Building && W.FieldSupport) return "This unit is too large or too advanced for the mobile factory.";
                if (train && lead.Def.Support) return $"Requires an allied {HudTier(d.Tier)} {d.MadeAt} HQ of the same faction.";
                if (train) return $"Upgrade to a {HudTier(d.Tier)} {d.MadeAt} factory to train this unit.";
                return "Choose a builder with access to this structure.";
            }
            if (sandbox) return "Click the map to spawn. Shift-click to place several.";
            if (train) return DirectKeys
                ? "Shift adds five. Right-click or Ctrl removes one.\nCtrl+Shift removes five.    ·    /  Unit guide"
                : "Shift adds five. Right-click removes one per factory.\n/  Unit guide";
            return "Click to place. Shift queues. Esc cancels.";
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
                bool locked = lockedPlans.Contains(d);
                bool chosen = Blueprint == d && (Tool == ActionKind.Build || Tool == ActionKind.Spawn);
                string key = Hot && !sandbox ? FamilyLabel(d, train) : SlotLabel(i);
                string title = RoleTitle(d);
                bool hover = cell.Contains(Pointer);
                PlanButton(cell, d, train, sandbox, chosen, locked);
                if (hover) PreviewPlan(cell, d, PlanHint(d, lead, train, sandbox, locked), sandbox ? null : lead);
                if (Event.current.type != EventType.Repaint) continue;
                Ink.Box(cell, Ink.Fade(hudTeal, hover ? .12f : .035f));
                Portrait(new Rect(cell.x + 1, cell.y, cell.width - 2, cell.height - 12), d);
                StrategicIcon(new Rect(cell.x + 2, cell.y + 2, 19, 19), d, chosen || hover ? hudGold : hudTeal);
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
    }
}
