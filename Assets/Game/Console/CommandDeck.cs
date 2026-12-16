using System;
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

        static readonly DeckPlan[] buildFavorites =
        {
            new(Role.Extractor), new(Role.Wall), new(Role.Generator, 1), new(Role.Radar), new(Role.Turret, 1),
            new(Role.Factory, factory: Branch.Air), new(Role.Factory, factory: Branch.Naval), new(Role.AA),
            new(Role.Factory, factory: Branch.Land), new(Role.Hydro)
        };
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

        void HudWorkbench(Rect r, Unit lead, bool owned)
        {
            bool factory = owned && lead.Def.Factory != Branch.None;
            bool builder = owned && lead.Def.Builder;
            bool sandbox = !Observing && !Replay && W.Config.Mode == Rule.Sandbox;
            bool orders = owned && lead.Ready && !lead.Def.Building && !builder && !factory;
            int count = owned ? lead.Queue.Count + lead.Orders.Count : 0;
            float x = r.x;
            void Tab(HudTab tab, string text, float width, string hint)
            {
                Rect cell = new Rect(x, r.y - 2, width, 32);
                bool active = hudTab == tab || (orders && tab == HudTab.Basics && hudTab == HudTab.Orders);
                bool hover = cell.Contains(Pointer);
                if (active || hover)
                {
                    Ink.Box(cell, Ink.Fade(hudTeal, active ? .095f : .045f));
                    Ink.Box(new Rect(x, cell.yMax - 2, width, 2), active ? hudTeal : hudRule);
                }
                string key = DeckTabKey(tab);
                float badge = key.Length > 2 ? 35 : 20;
                KeyBadge(new Rect(x + 6, r.y + 5, badge, 18), key, active);
                Ink.Label(new Rect(x + badge + 11, cell.y, width - badge - 11, 31), text, badge > 20 ? 12 : 14, active || hover ? hudTeal : hudMute, TextAnchor.MiddleLeft, true);
                Ink.Tip(cell, hint);
                if (GUI.Button(cell, GUIContent.none, GUIStyle.none))
                {
                    Click();
                    OpenDeckTab(tab);
                }
                x += width + 3;
            }

            if (factory || builder || orders || lead == null || owned && !lead.Ready)
                Tab(HudTab.Basics, factory ? "Train units" : builder ? "Build" : lead == null ? "Find units" : "Actions",
                    builder ? 80 : 109, "Common actions for the selection");
            if (factory || builder || sandbox)
                Tab(HudTab.Equipment, factory ? "All units" : builder ? "All buildings" : "Spawn", builder ? 123 : 98, "Browse all available choices by tier");
            if (owned)
            {
                if (!orders) Tab(HudTab.Orders, "Orders", 89, "Move, attack, repair, reclaim and more");
                Tab(HudTab.Systems, lead.Role == Role.Commander || !string.IsNullOrEmpty(lead.Def.Upgrade) ? "Upgrades" : "Abilities", 108, "Upgrades, abilities and behavior");
            }
            if (lead != null) Tab(HudTab.Queue, "Queue" + (count > 0 ? " " + count : ""), 106, "Change production or planned orders");
            if (owned && (builder || lead.Def.Building)) Tab(HudTab.Templates, "Templates", 113, "Save and reuse a base layout");
            if (Ink.Button(new Rect(r.xMax - 192, r.y, 72, 28), "F1  Keys", false,
                "Controls and key bindings. Alt is Option on Mac.", 13)) ServicePanel(3);
            if (Ink.Button(new Rect(r.xMax - 116, r.y, 116, 28), "Layers  Alt+" + BindingLabel("Map layers", KeyCode.M),
                hudDrawer == HudDrawer.Layers, "Map layers, ranges, salvage and health", 13)) HudToggleDrawer(HudDrawer.Layers);

            var body = new Rect(r.x, r.y + 36, r.width, r.height - 36);
            if (hudTab == HudTab.Equipment && (factory || builder || sandbox)) HudEquipment(body, lead, owned);
            else if (hudTab == HudTab.Orders && owned) HudOrderGrid(body, lead);
            else if (hudTab == HudTab.Systems && owned) HudSystems(body, lead);
            else if (hudTab == HudTab.Templates && owned) HudTemplates(body, lead);
            else if (hudTab == HudTab.Queue && lead != null) HudQueues(body, lead, owned);
            else if (lead == null) QuickFind(body);
            else if (!lead.Ready)
                Ink.Label(body, lead.Carrier != 0 ? "On board a transport. Select the transport to unload." :
                    "Under construction. Select an engineer and right-click here to help finish it.", 17, hudMute, TextAnchor.MiddleCenter);
            else if (factory || builder) QuickBuild(body, lead, factory);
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
                Branch.Land => landFavorites,
                _ => buildFavorites
            };
            for (int i = 0; i < DeckSize; i++) hudSpecs.Add(null);
            foreach (Spec d in W.Specs.Values)
            {
                if (d.Faction != lead.Def.Faction || d.Debris || d.MadeAt != branch) continue;
                if (d.Role == Role.Factory && d.Support) continue;
                for (int i = 0; i < plans.Length; i++)
                {
                    var plan = plans[i];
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
            if (!catalog && hudTab != HudTab.Basics) OpenDeckTab(HudTab.Basics);
            CollectDeckSpecs(lead, catalog);
            int index = (catalog ? hudPage * DeckSize : 0) + slot;
            if (index >= hudSpecs.Count || hudSpecs[index] == null || deckLocked[slot])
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

        void PlanQueue(Rect cell, float art, Unit lead, Spec d)
        {
            int count = 0;
            foreach (string id in lead.Queue) if (id == d.Id) count++;
            if (count == 0) return;
            var badge = new Rect(cell.x + 2, cell.yMax - 19, art - 2, 16);
            Ink.Box(badge, hudTeal);
            Ink.Label(badge, "×" + count, 12, hudDeep, TextAnchor.MiddleCenter, true);
            if (lead.Queue[0] == d.Id && lead.Enhancing == Enhancement.None && string.IsNullOrEmpty(lead.Upgrade))
                HudBar(new Rect(cell.x, cell.yMax - 3, cell.width, 3), lead.Project, hudTeal);
        }

        static void PlanCost(float x, float y, Spec d)
        {
            HudMark(new Rect(x, y + 4, 10, 10), HudIcon.Mass, hudGold);
            Ink.Label(new Rect(x + 13, y, 35, 18), HudNumber(d.Mass), 12, hudGold);
            HudMark(new Rect(x + 47, y + 4, 10, 10), HudIcon.Energy, hudTeal);
            Ink.Label(new Rect(x + 59, y, 39, 18), HudNumber(d.Energy), 12, hudTeal);
        }

        void BuildGrid(Rect r, Unit lead, bool train, bool sandbox, int offset)
        {
            float width = (r.width - 16) / 5;
            float height = (r.height - 4) / 2;
            for (int i = 0; i < DeckSize && offset + i < hudSpecs.Count; i++)
            {
                Spec d = hudSpecs[offset + i];
                Rect cell = new Rect(r.x + i % 5 * (width + 4), r.y + i / 5 * (height + 4), width, height);
                if (d == null) continue;
                bool locked = deckLocked[i];
                bool chosen = Blueprint == d && (Tool == ActionKind.Build || Tool == ActionKind.Spawn);
                bool recommended = InLesson && !locked && d.Tier == 1 && (lessonStep == 0 && d.Role == Role.Extractor || lessonStep == 2 && d.Role == Role.Tank);
                bool hover = cell.Contains(Pointer);
                string title = RoleTitle(d);
                string key = SlotLabel(i);
                string tip = null;
                if (hover)
                {
                    tip = key + "    " + title + "  •  " + d.Name + "\n" + Purpose(d);
                    if (!sandbox)
                    {
                        float seconds = d.Work / Mathf.Max(1, lead.Def.Power);
                        tip += "\n" + HudNumber(d.Mass) + " mass   •   " + HudNumber(d.Energy) + " energy   •   about " + HudNumber(seconds) + "s";
                        if (hudTab == HudTab.Basics && d.Tier == 2 && (d.HQ || d.Role == Role.Extractor))
                            tip += "\nFor T1, open All buildings (" + DeckTabKey(HudTab.Equipment) + ") and choose I.";
                    }
                    tip += locked ? "\nRequires " + HudTier(d.Tier) + " production and permission under match rules." :
                        !train ? "\nClick the map to place. Shift queues. Esc cancels." :
                        DirectKeys ? "\nShift adds five. Ctrl removes one. Ctrl+Shift removes five.\nRight-click removes the last match per factory." :
                        "\nShift adds five. Right-click removes the last match per factory.";
                }

                PlanButton(cell, d, train, sandbox, chosen, locked, tip);

                float art = width < 190 ? 35 : 43;
                Portrait(new Rect(cell.x + 1, cell.y, art, height), d);
                float badgeWidth = key.Length == 1 ? 22 : key.Length <= 5 ? 40 : 56;
                float x = cell.x + art + 1, nameWidth = cell.xMax - x - badgeWidth - 7;
                int size = nameWidth < 102 ? 12 : 14;
                Ink.Label(new Rect(x, cell.y + 3, nameWidth, 20), HudFit(title, nameWidth, size), size, hudText, TextAnchor.MiddleLeft, true);
                KeyBadge(new Rect(cell.xMax - badgeWidth - 4, cell.y + 4, badgeWidth, 18), key, chosen || !DirectKeys && ChartAlt && !locked);
                float y = cell.yMax - 23;
                Ink.Label(new Rect(x, y, 22, 18), HudTier(d.Tier), 12, hudMute, TextAnchor.MiddleLeft, true);
                PlanCost(x + 23, y, d);
                if (locked) Ink.Box(cell, Ink.Fade(hudDeep, .52f));
                if (train) PlanQueue(cell, art, lead, d);
                if (recommended) Ink.Border(cell, hudGold, 2);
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
            PlanQueue(cell, 35, lead, scout);
        }

        void QuickBuild(Rect r, Unit lead, bool train)
        {
            CollectDeckSpecs(lead, false);
            BuildGrid(new Rect(r.x, r.y, r.width, r.height - 36), lead, train, false, 0);
            Rect foot = new Rect(r.x, r.yMax - 30, r.width, 30);
            if (train)
            {
                UtilityButton(new Rect(foot.x, foot.y, 130, 30), lead, DirectKeys ? ActionKind.Rally : ActionKind.Repeat);
                UtilityButton(new Rect(foot.x + 134, foot.y, 138, 30), lead, DirectKeys ? ActionKind.Repeat : ActionKind.Pause);
                UtilityButton(new Rect(foot.x + 276, foot.y, 126, 30), lead, DirectKeys ? ActionKind.Pause : ActionKind.Rally);
                if (lead.Def.Factory == Branch.Air && lead.Def.Tier >= 3 &&
                    string.IsNullOrEmpty(lead.Def.Upgrade) && string.IsNullOrEmpty(lead.Def.SupportUpgrade))
                    BasicScoutButton(new Rect(foot.x + 406, foot.y, 235, 30), lead);
                else HudUpgradeButtons(new Rect(foot.x, foot.y, foot.width - 210, 30), lead, foot.x + 406, foot.y);
                string hint = DirectKeys ? "Shift +5    /    Ctrl −1" : "Shift ×5    /    Right-click −1";
                Ink.Label(new Rect(foot.xMax - 205, foot.y, 205, 30), hint, 14, hudMute, TextAnchor.MiddleRight, true);
                return;
            }

            float w = (foot.width - 20) / 6;
            int index = 0;
            foreach (HudOrder order in hudOrders)
            {
                if (order.Kind != ActionKind.Assist && order.Kind != ActionKind.Repair && order.Kind != ActionKind.Reclaim &&
                    order.Kind != ActionKind.AreaReclaim && order.Kind != ActionKind.Capture && order.Kind != ActionKind.Stop) continue;
                OrderButton(new Rect(foot.x + index++ * (w + 4), foot.y, w, 30), order);
            }
        }
    }
}
