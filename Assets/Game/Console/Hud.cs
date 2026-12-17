using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public partial class Game
    {
        enum HudTab { Basics, Equipment, Orders, Systems, Queue, Templates }
        enum HudDrawer { None, Layers, Team, Selection, Priorities, Demolish, Map, Dossier }
        enum HudIcon { Tide, Mass, Energy, Pause, Run, Menu, Plus, Minus, Move, Attack, Advance, Patrol, Guard, Assist, Repair, Reclaim, Area, Capture, Load, Unload, Ferry, Stop, Ground, Formation, Coordinate, Rally, Power, Repeat, Dive, Cloak, Missile, Teleport, Shield, Paths, Economy, Label, Range, Radar, People, X, Ping, Chat }

        readonly struct HudOrder
        {
            public readonly ActionKind Kind;
            public readonly HudIcon Icon;
            public readonly string Label, Hint;
            public HudOrder(ActionKind kind, HudIcon icon, string label, string hint)
            {
                Kind = kind;
                Icon = icon;
                Label = label;
                Hint = hint;
            }
        }

        struct HudComposition
        {
            public Spec Def;
            public int Count;
        }

        readonly struct HudReadout
        {
            public readonly float ShieldMax, FuelMax, Construction, Project;
            public readonly int Rank, Ammo, AmmoMax;
            public readonly string Status;

            public HudReadout(Unit unit, float shieldMax, int ammoMax, string status)
            {
                ShieldMax = shieldMax;
                FuelMax = unit.Def.Fuel;
                Construction = unit.Progress < 1 ? unit.Progress : -1;
                Project = unit.Enhancing != Enhancement.None || !string.IsNullOrEmpty(unit.Upgrade) || unit.Queue.Count > 0 ? unit.Project : -1;
                Rank = unit.Level;
                Ammo = unit.Ammo;
                AmmoMax = ammoMax;
                Status = status;
            }
        }

        static readonly HudOrder[] hudOrders =
        {
            new HudOrder(ActionKind.Move, HudIcon.Move, "Move", "Travel to a point"),
            new HudOrder(ActionKind.Attack, HudIcon.Attack, "Attack", "Focus weapons on a target"),
            new HudOrder(ActionKind.Advance, HudIcon.Advance, "Attack-move", "Engage enemies along the route"),
            new HudOrder(ActionKind.Patrol, HudIcon.Patrol, "Patrol", "Patrol a route. Shift adds stops"),
            new HudOrder(ActionKind.Guard, HudIcon.Guard, "Guard", "Follow and defend an allied unit"),
            new HudOrder(ActionKind.Ground, HudIcon.Ground, "Fire at ground", "Fire at a position"),
            new HudOrder(ActionKind.Formation, HudIcon.Formation, "Formation", "Move the selection in formation"),
            new HudOrder(ActionKind.Coordinate, HudIcon.Coordinate, "Coordinate", "Synchronize an attack on a target"),
            new HudOrder(ActionKind.Assist, HudIcon.Assist, "Assist", "Contribute work to a friendly project"),
            new HudOrder(ActionKind.Repair, HudIcon.Repair, "Repair", "Restore a friendly unit's health"),
            new HudOrder(ActionKind.Reclaim, HudIcon.Reclaim, "Reclaim", "Salvage a unit, wreck, or prop"),
            new HudOrder(ActionKind.AreaReclaim, HudIcon.Area, "Area reclaim", "Salvage debris near a point"),
            new HudOrder(ActionKind.Capture, HudIcon.Capture, "Capture", "Take control of an enemy unit"),
            new HudOrder(ActionKind.Load, HudIcon.Load, "Load", "Board a transport or pick up a unit"),
            new HudOrder(ActionKind.Unload, HudIcon.Unload, "Unload", "Set down transported units"),
            new HudOrder(ActionKind.Ferry, HudIcon.Ferry, "Ferry", "Set a persistent transport destination"),
            new HudOrder(ActionKind.Stop, HudIcon.Stop, "Stop", "Clear current orders"),
            new HudOrder(ActionKind.Ping, HudIcon.Ping, "Ping", "Mark a position for allies. Hold Shift to add a note.")
        };

        static readonly Color hudSlate = new Color(.045f, .076f, .107f);
        static readonly Color hudDeep = new Color(.018f, .035f, .054f);
        static readonly Color hudRule = new Color(.18f, .29f, .36f);
        static readonly Color hudTeal = new Color(.30f, .92f, .87f);
        static readonly Color hudGold = new Color(.98f, .76f, .37f);
        static readonly Color hudText = new Color(.90f, .94f, .92f);
        static readonly Color hudMute = new Color(.58f, .70f, .74f);
        static readonly Color hudDanger = new Color(1f, .48f, .43f);
        static readonly float[] hudSpeeds = { .25f, .5f, 1, 2, 4, 8, 16 };
        static readonly string[] hudTiers = { "All", "T1", "T2", "T3", "Exp" };
        static readonly string[] hudCats = { "All", "Economy", "Factories", "Defense", "Intel", "Other" };
        static readonly string[] hudStances = { "Fire at will", "Return fire", "Hold fire" };
        static readonly string[] hudPriorities = { "Nearest", "Weakest", "Highest value", "Aircraft", "Structures", "Commanders" };
        static readonly Enhancement[] hudEnhancements = (Enhancement[])Enum.GetValues(typeof(Enhancement));

        World hudLastWorld;
        int hudLastLead = -1, hudTier, hudCategory, hudPage, hudOrderPage, hudProductionPage, hudDrawerPage, hudCompositionPage;
        int hudSpawnFaction;
        int hudAudience = -1;
        bool hudRallyQueue;
        HudTab hudTab;
        HudDrawer hudDrawer;
        readonly List<Unit> hudSelected = new List<Unit>();
        readonly List<Spec> hudSpecs = new List<Spec>();
        readonly List<HudComposition> hudComposition = new List<HudComposition>();
        readonly Dictionary<Spec, int> hudCompositionIndex = new Dictionary<Spec, int>();

        const float DeckHeight = 168, GroupHeight = 34;
        float HudBottom => Height - DeckHeight - (Observing || Replay ? 0 : GroupHeight);
        Rect HudToolRect => new Rect(12, HudBottom - 40, Mathf.Min(424, Width * .5f - 279), 32);
        Rect HudDrawerRect
        {
            get
            {
                switch (hudDrawer)
                {
                    case HudDrawer.Map: return new Rect(10, HudBottom - MapPixels - 124, MapPixels + 26, MapPixels + 76);
                    case HudDrawer.Dossier: return new Rect(Width - 374, Observing ? 116 : 70, 366, 195);
                    case HudDrawer.Layers: return new Rect(Width - 280, HudBottom - 192, 264, 182);
                    case HudDrawer.Team: return new Rect(Width - 494, 70, 480, 386);
                    case HudDrawer.Selection: return new Rect(Width - 508, HudBottom - 351, 496, 342);
                    case HudDrawer.Priorities: return new Rect(390, HudBottom - 227, 242, 218);
                    case HudDrawer.Demolish: return new Rect(Width * .5f - 186, HudBottom - 130, 372, 121);
                    default: return Rect.zero;
                }
            }
        }

        public bool OverHud()
        {
            if (Menu || W == null) return false;
            Vector2 mouse = Pointer;
            return InLesson && LessonRect.Contains(mouse) || mouse.y < 62 || mouse.y >= HudBottom || HudCorner.Contains(mouse) ||
                (Tool.HasValue && HudToolRect.Contains(mouse)) ||
                (hudDrawer != HudDrawer.None && HudDrawerRect.Contains(mouse));
        }

        public bool DismissHudDrawer()
        {
            if (hudDrawer == HudDrawer.None) return false;
            hudDrawer = HudDrawer.None;
            return true;
        }

        HudTab MainDeck(Unit lead)
        {
            if (lead == null) return HudTab.Basics;
            if (lead.Owner != Local || Observing || Replay) return HudTab.Queue;
            return lead.Def.Builder ? HudTab.Equipment : HudTab.Basics;
        }

        Unit SyncDeckSelection()
        {
            if (hudLastWorld != W)
            {
                hudLastWorld = W;
                hudLastLead = -1;
                hudDrawer = HudDrawer.None;
                hudAudience = -1;
                hudSpawnFaction = Observing ? -1 : W.Players[Local].Seat.Faction;
                hudTier = hudCategory = hudPage = hudOrderPage = hudProductionPage = hudCompositionPage = 0;
            }

            Unit lead = HudCollectSelection();
            int leadId = lead != null ? lead.Id : 0;
            int previousTier = highestBuildTier;
            CollectProducers(lead);
            if (leadId != hudLastLead)
            {
                hudLastLead = leadId;
                hudStripPage = 0;
                hudTab = MainDeck(lead);
                hudCategory = default;
                hudPage = hudOrderPage = hudProductionPage = hudCompositionPage = 0;
                hudTier = highestBuildTier;
                hudRallyQueue = false;
                if (hudDrawer == HudDrawer.Demolish || hudDrawer == HudDrawer.Priorities) hudDrawer = HudDrawer.None;
            }
            else if (highestBuildTier != previousTier || !BuildTierAvailable(hudTier))
            {
                // The selection may gain or lose a builder without changing its lead.
                hudTier = highestBuildTier;
                hudCategory = default;
                hudPage = 0;
            }

            return lead;
        }

        Rect HudOrderBounds(bool owned)
        {
            float width = owned ? Mathf.Clamp(Width * .22f, 320, 424) : MapPixels;
            return new Rect(9, Height - DeckHeight + 8, width, DeckHeight - 16);
        }

        Rect HudWorkbenchBounds(Rect orders) => new Rect(orders.xMax + 17, orders.y, Width - orders.xMax - 26, orders.height);

        public void DrawHud()
        {
            if (W == null) return;
            Unit lead = SyncDeckSelection();
            bool owned = lead != null && lead.Owner == Local && !Observing && !Replay;
            HudTop(lead);
            if (!Observing && !Replay) HudGroupBar(new Rect(0, HudBottom, Width, GroupHeight));
            if (!owned && hudDrawer == HudDrawer.Map) DismissHudDrawer();
            var options = owned ? new OrderOptions(hudSelected, Local) : default;
            Rect left = HudOrderBounds(owned);
            Rect work = HudWorkbenchBounds(left);
            Ink.Box(new Rect(0, Height - DeckHeight, Width, DeckHeight), hudDeep);
            HudPanel(new Rect(3, left.y - 5, left.width + 12, left.height + 10));
            HudPanel(new Rect(work.x - 6, work.y - 5, work.width + 12, work.height + 10));
            if (owned) HudOrderStrip(left, lead, options);
            else HudTacticalMap(left);
            HudWorkbench(work, lead, owned);
            if (InLesson && hudDrawer == HudDrawer.None) Lesson(lead);
            DescribeUnderPointer();
            if (Tool.HasValue) HudTool();
            if (hudDrawer != HudDrawer.None && Event.current.type == EventType.MouseDown &&
                !HudDrawerRect.Contains(Pointer) && !HudCorner.Contains(Pointer) && Pointer.y > 62 && Pointer.y < HudBottom)
                hudDrawer = HudDrawer.None;
            switch (hudDrawer)
            {
                case HudDrawer.Map:
                    Rect map = HudDrawerRect;
                    HudPopup(map, "TACTICAL MAP");
                    HudTacticalMap(new Rect(map.x + 13, map.y + 43, MapPixels, MapPixels));
                    break;
                case HudDrawer.Dossier:
                    Rect info = HudDrawerRect;
                    HudPanel(info);
                    HudDossier(new Rect(info.x + 12, info.y + 10, 342, 175), lead);
                    break;
                case HudDrawer.Layers: HudLayers(HudDrawerRect); break;
                case HudDrawer.Team: HudTeamPanel(HudDrawerRect); break;
                case HudDrawer.Selection: HudSelectionPanel(HudDrawerRect, lead); break;
                case HudDrawer.Priorities: if (owned) HudPriorities(HudDrawerRect, lead); break;
                case HudDrawer.Demolish: HudDemolish(HudDrawerRect, lead, owned); break;
            }
            if (owned && hudDrawer != HudDrawer.Map) draggingMap = false;
        }

        Unit HudCollectSelection()
        {
            hudSelected.Clear();
            foreach (int id in Selected)
            {
                Unit unit = W.Get(id);
                if (unit != null && FieldSelectable(unit)) hudSelected.Add(unit);
            }
            return hudSelected.Count == 0 ? null : hudSelected[0];
        }

        void HudStepSpeed(int direction)
        {
            if (direction > 0)
            {
                foreach (float speed in hudSpeeds)
                    if (speed > Speed + .001f) { ChangeSpeed(speed); return; }
                ChangeSpeed(hudSpeeds[hudSpeeds.Length - 1]);
            }
            else
            {
                for (int i = hudSpeeds.Length - 1; i >= 0; i--)
                    if (hudSpeeds[i] < Speed - .001f) { ChangeSpeed(hudSpeeds[i]); return; }
                ChangeSpeed(hudSpeeds[0]);
            }
        }

        // The corner is part of the HUD for hit testing, even in split view.
        Rect HudCorner => new Rect(8, 67, 213, 70);

        void HudCornerTools()
        {
            Rect r = HudCorner;
            HudPanel(r);
            Rect Cell(int i) => new Rect(r.x + 5 + i % 5 * 41, r.y + 5 + i / 5 * 31, 39, 29);
            bool Button(int slot, HudIcon icon, Color tint, string tip, bool active = false)
            {
                Rect b = Cell(slot);
                bool clicked = HudPress(b, active, true, tip);
                HudMark(new Rect(b.center.x - 8, b.center.y - 8, 16, 16), icon, tint, 1.7f);
                return clicked;
            }

            void Layer(int slot, HudLayer layer, HudIcon icon, Color tint, string description)
            {
                bool on = HudLayerSetting(layer);
                if (Button(slot, icon, on ? tint : hudMute, (on ? "Hide " : "Show ") + description, on))
                    ToggleHudLayer(layer);
            }
            Layer(0, HudLayer.Ranges, HudIcon.Range, hudGold, "weapon and construction ranges");
            Layer(1, HudLayer.Intel, HudIcon.Radar, hudTeal, "sensors and vision");
            Layer(2, HudLayer.Paths, HudIcon.Paths, hudText, "waypoints and build sites");
            Layer(3, HudLayer.Health, HudIcon.Repair, new Color(.55f, .91f, .58f), "health bars");
            Layer(4, HudLayer.Salvage, HudIcon.Reclaim, hudGold, "recoverable resources");

            if (Button(5, HudIcon.Area, hudTeal, "Map layers and range key  •  Alt+" + BindingLabel("Map layers", KeyCode.M),
                hudDrawer == HudDrawer.Layers)) HudToggleDrawer(HudDrawer.Layers);
            if (Button(6, HudIcon.People, hudGold, "Teams, transfers and chat", hudDrawer == HudDrawer.Team))
                HudToggleDrawer(HudDrawer.Team);
            if (Button(7, HudIcon.Formation, hudTeal, "Selection filters  •  Alt+" + BindingLabel("Selection filters", KeyCode.N),
                hudDrawer == HudDrawer.Selection)) HudToggleDrawer(HudDrawer.Selection);
            if (Button(8, HudIcon.Label, hudText, "Unit guide  •  /")) OpenGuide(Lead?.Def);
            if (HudPill(Cell(9), "F1", false, true, "Controls, key labels and bindings")) ServicePanel(3);
        }

        void HudTop(Unit lead)
        {
            HudRamp(new Rect(0, 0, Width, 61), hudSlate, hudDeep);
            Ink.Box(new Rect(0, 60, Width, 1), hudRule);
            Color accent = Mods.Accent(this, hudTeal);
            Player p = HudEconomyPlayer();
            float resources = Mathf.Clamp(Width * .30f, 370, 465);
            var economy = new Rect(8, 3, resources, 54);
            Ink.Border(economy, hudRule);
            HudResource(new Rect(economy.x + 4, 4, resources - 8, 25), false, p);
            Ink.Box(new Rect(economy.x + 4, 30, resources - 8, 1), hudRule);
            HudResource(new Rect(economy.x + 4, 31, resources - 8, 25), true, p);
            HudCornerTools();

            float x = economy.xMax + 10;
            Ink.Label(new Rect(x, 6, 93, 21), "Build speed", 13, hudMute, TextAnchor.MiddleCenter);
            Ink.Label(new Rect(x, 26, 93, 25), Mathf.RoundToInt(p.Efficiency * 100) + "%", 18,
                p.Efficiency < .98f ? hudDanger : accent, TextAnchor.MiddleCenter, true);
            Ink.Tip(new Rect(x, 5, 93, 47), "How much of your requested work gets done. If supplies run low, add income or pause a project.");
            Ink.Label(new Rect(x + 95, 6, 100, 21), "Units", 13, hudMute, TextAnchor.MiddleCenter);
            Ink.Label(new Rect(x + 95, 26, 100, 25), p.Count + " / " + W.Config.Cap, 16, hudText, TextAnchor.MiddleCenter, true);

            float edge = Width - 612;
            float titleX = x + 204, room = edge - titleX - 8;
            string title = HudBrand();
            if (room > 175)
            {
                HudMark(new Rect(titleX, 15, 30, 30), HudIcon.Tide, accent, 2);
                titleX += 38;
                room -= 38;
            }
            if (room < 74)
            {
                Ink.Label(new Rect(titleX, 6, room, 46), Clock(Elapsed), 12, hudText, TextAnchor.MiddleCenter, true);
            }
            else
            {
                Ink.Label(new Rect(titleX, 6, room, 23), HudFit(title, room, 15), 15, hudText, TextAnchor.MiddleLeft, true);
                Ink.Label(new Rect(titleX, 29, room, 22), room < 164 ? Clock(Elapsed) : W.Config.Map + "   " + Clock(Elapsed), 13, hudMute);
            }
            Ink.Tip(new Rect(titleX, 4, room, 50), title + "  •  " + W.Config.Map);
            if (HudIconButton(new Rect(edge, 12, 33, 36), HudIcon.Minus, false, "Slower simulation")) HudStepSpeed(-1);
            Rect play = new Rect(edge + 36, 12, 76, 36);
            if (HudPress(play, Paused, true, (Paused ? "Resume • " : "Pause • ") + (DirectKeys ? "P" : "Space")))
                ChangeSpeed(Paused ? Mathf.Max(.25f, Speed) : 0);
            HudMark(new Rect(play.x + 9, 23, 13, 13), Paused ? HudIcon.Run : HudIcon.Pause, hudTeal, 2);
            Ink.Label(new Rect(play.x + 24, 12, 47, 36), Speed.ToString("0.##") + "×", 15, hudText, TextAnchor.MiddleCenter, true);
            if (HudIconButton(new Rect(edge + 115, 12, 33, 36), HudIcon.Plus, false, "Faster simulation")) HudStepSpeed(1);
            if (Ink.Button(new Rect(edge + 156, 12, 69, 36), "Menu", false, "Match options and controls • Esc", 15)) SystemPanel();
            HudSelectionButton(new Rect(Width - 370, 4, 362, 52), lead);
        }

        void HudSelectionButton(Rect r, Unit lead)
        {
            if (HudPress(r, hudDrawer == HudDrawer.Dossier, true, hudDrawer == HudDrawer.Dossier ? "Close unit details" : "Show unit details, status and selection by type"))
                HudToggleDrawer(HudDrawer.Dossier);
            if (Event.current.type != EventType.Repaint) return;
            if (lead == null)
            {
                HudMark(new Rect(r.x + 16, r.y + 15, 22, 22), HudIcon.Formation, hudMute);
                Ink.Label(new Rect(r.x + 54, r.y, r.width - 72, r.height), "Select a unit or drag a box", 15, hudMute);
                return;
            }

            HudTallySelection(out float hp, out float cap);
            Portrait(new Rect(r.x + 4, r.y + 2, 50, 48), lead.Def);
            var status = ReadHudUnit(lead);
            string unit = hudComposition.Count == 1 ? (hudSelected.Count > 1 ? hudSelected.Count + " × " : "") + RoleTitle(lead.Def)
                : hudSelected.Count + " units";
            string label = hudComposition.Count > 1 ? hudComposition.Count + " types" : status.Status;
            float x = r.x + 59;
            Ink.Label(new Rect(x, r.y + 2, 161, 20), HudFit(unit, 161, 15), 15, hudText, TextAnchor.MiddleLeft, true);
            Ink.Label(new Rect(x + 163, r.y + 2, 114, 20), HudFit(label, 114, 12), 12, hudTeal, TextAnchor.MiddleRight);
            Ink.Label(new Rect(x, r.y + 23, 143, 20), HudNumber(hp) + " / " + HudNumber(cap) + " HP", 13, hudText);
            HudBar(new Rect(x + 143, r.y + 30, 134, 5), hp / Mathf.Max(cap, 1), hp < cap * .3f ? hudDanger : hudTeal);
            float progress = status.Construction >= 0 ? status.Construction : status.Project;
            if (progress >= 0) HudBar(new Rect(x, r.y + 45, 277, 3), progress, hudGold);
            Ink.Label(new Rect(r.xMax - 23, r.y, 20, r.height), hudDrawer == HudDrawer.Dossier ? "−" : "+", 16, hudGold, TextAnchor.MiddleCenter, true);
        }

        Player HudEconomyPlayer()
        {
            int seat = Local >= 0 ? Local : Viewer >= 0 ? Viewer : Mathf.Clamp(hudAudience, 0, W.Players.Length - 1);
            return W.Players[seat];
        }

        void HudResource(Rect r, bool energy, Player p)
        {
            float amount = energy ? p.Energy : p.Mass;
            float cap = energy ? p.EnergyCap : p.MassCap;
            float gain = energy ? p.EnergyRate : p.MassRate;
            float spend = energy ? p.EnergySpend : p.MassSpend;
            float demand = energy ? p.EnergyDemand : p.MassDemand;
            float overflow = energy ? p.OverflowEnergy : p.OverflowMass;
            float net = gain - spend;
            Color color = energy ? Mods.Accent(this, hudTeal) : hudGold;
            HudMark(new Rect(r.x + 3, r.y + 5, 15, 15), energy ? HudIcon.Energy : HudIcon.Mass, color, 1.8f);
            Ink.Label(new Rect(r.x + 24, r.y, 52, 25), energy ? "Energy" : "Mass", 13, color, TextAnchor.MiddleLeft, true);
            float span = r.width - 263;
            HudBar(new Rect(r.x + 79, r.y + 3, span, 4), amount / Mathf.Max(1, cap), color);
            Ink.Label(new Rect(r.x + 79, r.y + 7, span, 17), HudNumber(amount) + " / " + HudNumber(cap),
                12, hudText, TextAnchor.MiddleCenter, true);
            string change = (net >= 0 ? "+" : "−") + HudNumber(Mathf.Abs(net)) + "/s";
            Ink.Label(new Rect(r.xMax - 180, r.y, 78, 25), change, 15, net < -.05f ? hudDanger : color, TextAnchor.MiddleCenter, true);
            Ink.Label(new Rect(r.xMax - 101, r.y, 48, 25), "+" + HudNumber(gain), 12, hudText, TextAnchor.MiddleRight);
            Ink.Label(new Rect(r.xMax - 52, r.y, 49, 25), "−" + HudNumber(spend), 12, hudDanger, TextAnchor.MiddleRight);
            Ink.Tip(r, (energy ? "Energy powers your base. Build generators for more." : "Mass pays for units and buildings. Put extractors on gold diamonds.") +
                "\nIncome +" + HudNumber(gain) + "/s  •  Spending " + HudNumber(spend) + "/s  •  Demand " + HudNumber(demand) + "/s" +
                (overflow > .05f ? "\nStorage full" : ""));
        }

        void HudDossier(Rect r, Unit lead)
        {
            float x = r.x, y = r.y;
            if (lead == null)
            {
                Ink.Label(new Rect(x, y + 10, 320, 33), "Select a unit", 24, hudText, TextAnchor.MiddleLeft, true);
                Ink.Wrap(new Rect(x, y + 54, 327, 68), "Click a unit or drag a box around several. Hover over a unit to see what it does.", 16, hudMute);
                if (!Observing && Ink.Button(new Rect(x, y + 129, 190, 36), "Find commander", true, "Select and center • " + (DirectKeys ? QuickKey(QuickPick.Commander) : BindingLabel("Select commander", KeyCode.F4)), 16))
                    HudSelectCommander();
                return;
            }
            if (Ink.Button(new Rect(x + 241, y + 141, 98, 32), "Select…", hudDrawer == HudDrawer.Selection, "Select by type, tier or activity • Alt+" + BindingLabel("Selection filters", KeyCode.N)))
                HudToggleDrawer(HudDrawer.Selection);
            HudTallySelection(out float hp, out float cap);
            if (hudComposition.Count > 1)
            {
                const int pageSize = 4;
                int pages = Mathf.CeilToInt(hudComposition.Count / (float)pageSize);
                Ink.Label(new Rect(x, y, pages > 1 ? 245 : 330, 30), hudSelected.Count + " units selected", 21, hudText, TextAnchor.MiddleLeft, true);
                HudPager(new Rect(x + 253, y + 4, 87, 22), ref hudCompositionPage, pages);
                HudWheel(new Rect(x, y, r.width, 133), ref hudCompositionPage, pages);
                int first = hudCompositionPage * pageSize;
                for (int i = 0; i < pageSize && first + i < hudComposition.Count; i++)
                {
                    var group = hudComposition[first + i];
                    Rect box = new Rect(x + i % 2 * 171, y + 34 + i / 2 * 48, 166, 44);
                    if (HudPress(box, false, true, Purpose(group.Def) + "\nClick to isolate. Shift-click to remove."))
                        HudFilterComposition(group.Def, Event.current.shift);
                    Portrait(new Rect(box.x + 2, box.y, 46, 43), group.Def);
                    Ink.Label(new Rect(box.x + 50, box.y, 114, 44), HudFit(group.Count + " × " + RoleTitle(group.Def), 113, 12), 12, hudText, TextAnchor.MiddleLeft, true);
                }
                Ink.Label(new Rect(x, y + 142, 236, 30), hudComposition.Count + " types   •   " + Mathf.RoundToInt(100 * hp / Mathf.Max(1, cap)) + "% health", 15, hudMute);
                return;
            }
            var d = lead.Def;
            HudReadout status = ReadHudUnit(lead);
            Rect portrait = new Rect(x - 4, y - 6, 109, 102);
            Portrait(portrait, d);
            Ink.Tip(portrait, d.Description + "\n" + HudStatText(d) + "\nClick to open the unit guide.");
            if (status.Rank > 0)
            {
                Rect badge = new Rect(x + 72, y, 30, 19);
                Ink.Box(badge, Ink.Fade(hudDeep, .92f));
                Ink.Border(badge, hudGold);
                Ink.Label(badge, "V" + status.Rank, 12, hudGold, TextAnchor.MiddleCenter, true);
                Ink.Tip(badge, "Veterancy rank " + status.Rank);
            }
            if (status.AmmoMax > 0)
            {
                Rect ammo = new Rect(x + 2, y + 74, 100, 18);
                Ink.Box(ammo, Ink.Fade(hudDeep, .94f));
                Ink.Label(ammo, "Missiles  " + status.Ammo + " / " + status.AmmoMax, 12, hudGold, TextAnchor.MiddleCenter, true);
                Ink.Tip(ammo, "Loaded missile or interceptor ammunition");
            }
            if (GUI.Button(portrait, GUIContent.none, GUIStyle.none)) OpenGuide(d);
            string title = (hudSelected.Count > 1 ? hudSelected.Count + " × " : "") + RoleTitle(d);
            Ink.Label(new Rect(x + 111, y, 232, 30), title, title.Length > 17 ? 18 : 22, hudText, TextAnchor.MiddleLeft, true);
            string name = (d.Tier == 4 ? "Experimental" : "Tier " + d.Tier) + "   •   " + d.Name;
            Ink.Label(new Rect(x + 112, y + 28, 230, 21), HudFit(name, 230, 14), 14, hudMute);
            var health = new Rect(x + 112, y + 49, 225, 24);
            Ink.Label(health, "Health   " + HudNumber(hp) + " / " + HudNumber(cap), 14, hudText, TextAnchor.MiddleLeft, true);
            HudBar(new Rect(x + 112, y + 75, 225, 5), hp / Mathf.Max(cap, 1), hp < cap * .3f ? hudDanger : hudTeal);
            var vitals = new Rect(health.x, health.y, health.width, 43);
            if (status.ShieldMax > 0) HudBar(new Rect(x + 112, y + 81, 225, 4), lead.Shield / status.ShieldMax, new Color(.47f,.66f,1));
            if (status.FuelMax > 0) HudBar(new Rect(x + 112, y + 86, 225, 3), lead.Fuel / status.FuelMax, hudGold);
            Ink.Tip(vitals, HudStatText(d) + "\nKills " + lead.Kills + "   •   Rank " + status.Rank +
                (status.ShieldMax > 0 ? "\nShield " + HudNumber(lead.Shield) + " / " + HudNumber(status.ShieldMax) : "") +
                (status.FuelMax > 0 ? "\nFuel " + HudNumber(lead.Fuel) + " / " + HudNumber(status.FuelMax) : ""));
            Ink.Wrap(new Rect(x, y + 94, 340, 43), Purpose(d), 15, hudText);
            if (Ink.Button(new Rect(x, y + 141, 94, 32), "Details", false, "How to use this unit and how to counter it")) OpenGuide(d);
            Ink.Label(new Rect(x + 101, y + 141, 134, 28), HudFit(status.Status, 132, 14), 14, hudTeal, TextAnchor.MiddleCenter, true);
            float work = status.Construction >= 0 ? status.Construction : status.Project;
            if (work >= 0) HudBar(new Rect(x + 105, y + 168, 126, 3), work, hudGold);
        }

        HudReadout ReadHudUnit(Unit unit) => new HudReadout(unit, W.ShieldCapacity(unit), W.AmmoCapacity(unit), HudUnitStatus(unit));

        string HudBrand()
        {
            string label = Mods.Interface(this)?.Label;
            return string.IsNullOrWhiteSpace(label) ? "TIDELOCK" : label;
        }

        void HudFilterComposition(Spec blueprint, bool remove)
        {
            Selected.RemoveAll(id => (W.Get(id)?.Def == blueprint) == remove);
            CancelTool();
            if (!remove && Lead != null) Sounds?.Play("select", Lead.Def);
        }

        void HudTallySelection(out float hp, out float cap)
        {
            hudComposition.Clear();
            hudCompositionIndex.Clear();
            hp = cap = 0;
            foreach (Unit u in hudSelected)
            {
                if (!hudCompositionIndex.TryGetValue(u.Def, out int index))
                {
                    index = hudComposition.Count;
                    hudCompositionIndex.Add(u.Def, index);
                    hudComposition.Add(new HudComposition { Def = u.Def });
                }
                var group = hudComposition[index];
                group.Count++;
                hudComposition[index] = group;
                hp += u.HP;
                cap += u.MaxHP;
            }
        }
    }
}
