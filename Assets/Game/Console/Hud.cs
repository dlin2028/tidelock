using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public partial class Game
    {
        enum HudTab { Basics, Equipment, Orders, Systems, Queue, Templates }
        enum HudDrawer { None, Layers, Team, Selection, Priorities, Demolish }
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

        const float DeckHeight = 196, GroupHeight = 34;
        float HudBottom => Height - DeckHeight - (Observing || Replay ? 0 : GroupHeight);
        Rect HudToolRect => new Rect(12, HudBottom - 40, Mathf.Min(424, Width * .5f - 279), 32);
        Rect HudDrawerRect
        {
            get
            {
                switch (hudDrawer)
                {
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
            return InLesson && LessonRect.Contains(mouse) || mouse.y < 62 || mouse.y >= HudBottom ||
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

        public void DrawHud()
        {
            if (W == null) return;
            Unit lead = SyncDeckSelection();
            bool owned = lead != null && lead.Owner == Local && !Observing && !Replay;
            HudTop();
            if (!Observing && !Replay) HudGroupBar(new Rect(0, HudBottom, Width, GroupHeight));
            HudRamp(new Rect(0, Height - DeckHeight, Width, DeckHeight), hudSlate, hudDeep);
            Ink.Box(new Rect(0, HudBottom, Width, 1), Ink.Fade(hudTeal, .44f));
            HudTacticalMap(new Rect(10, Height - DeckHeight + 8, MapPixels, MapPixels));
            Rect dossier = new Rect(Width - 356, Height - DeckHeight + 10, 342, 175);
            Ink.Box(new Rect(dossier.x - 12, dossier.y, 1, 175), hudRule);
            Rect work = new Rect(204, dossier.y, dossier.x - 228, dossier.height);
            HudDossier(dossier, lead);
            HudWorkbench(work, lead, owned);
            if (InLesson && hudDrawer == HudDrawer.None) Lesson(lead);
            DescribeUnderPointer();
            if (Tool.HasValue) HudTool();
            if (hudDrawer != HudDrawer.None && Event.current.type == EventType.MouseDown &&
                !HudDrawerRect.Contains(Pointer) && Pointer.y > 62 && Pointer.y < HudBottom)
                hudDrawer = HudDrawer.None;
            switch (hudDrawer)
            {
                case HudDrawer.Layers: HudLayers(HudDrawerRect); break;
                case HudDrawer.Team: HudTeamPanel(HudDrawerRect); break;
                case HudDrawer.Selection: HudSelectionPanel(HudDrawerRect, lead); break;
                case HudDrawer.Priorities: if (owned) HudPriorities(HudDrawerRect, lead); break;
                case HudDrawer.Demolish: HudDemolish(HudDrawerRect, lead, owned); break;
            }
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

        void HudTop()
        {
            HudRamp(new Rect(0, 0, Width, 61), hudSlate, hudDeep);
            Ink.Box(new Rect(0, 60, Width, 1), hudRule);
            Color accent = Mods.Accent(this, hudTeal);
            string title = HudBrand();
            HudMark(new Rect(18, 14, 32, 32), HudIcon.Tide, accent, 2);
            Ink.Label(new Rect(59, 6, 124, 28), HudFit(title, 124, 19), 19, hudText, TextAnchor.MiddleLeft, true);
            Ink.Tip(new Rect(18, 5, 164, 50), title);
            Ink.Label(new Rect(60, 31, 129, 22), W.Config.Map + "   " + Clock(Elapsed), 13, hudMute);
            Player p = HudEconomyPlayer();
            float edge = Width - 708, span = (edge - 194) / 2;
            HudResource(new Rect(184, 4, span, 51), false, p);
            HudResource(new Rect(184 + span, 4, span, 51), true, p);
            var rate = new Rect(edge, 8, 100, 44);
            Ink.Label(new Rect(edge, 6, 100, 21), "Build speed", 13, hudMute, TextAnchor.MiddleCenter);
            Ink.Label(new Rect(edge, 26, 100, 25), Mathf.RoundToInt(p.Efficiency * 100) + "%", 18,
                p.Efficiency < .98f ? hudDanger : accent, TextAnchor.MiddleCenter, true);
            Ink.Tip(rate, "How much of your requested work gets done. If supplies run low, add income or pause a project.");
            var seats = new Rect(edge + 106, 8, 116, 44);
            if (HudPress(seats, hudDrawer == HudDrawer.Team, true, "Open teams and share resources or units"))
                HudToggleDrawer(HudDrawer.Team);
            Ink.Label(new Rect(seats.x, 9, 116, 19), "Units   /   Team", 13, hudMute, TextAnchor.MiddleCenter);
            Ink.Label(new Rect(seats.x, 26, 116, 24), p.Count + " / " + W.Config.Cap, 16, hudText, TextAnchor.MiddleCenter, true);
            if (HudIconButton(new Rect(edge + 240, 12, 33, 36), HudIcon.Minus, false, "Slower simulation")) HudStepSpeed(-1);
            Rect play = new Rect(edge + 276, 12, 76, 36);
            if (HudPress(play, Paused, true, (Paused ? "Resume • " : "Pause • ") + (DirectKeys ? "P" : "Space")))
                ChangeSpeed(Paused ? Mathf.Max(.25f, Speed) : 0);
            HudMark(new Rect(play.x + 9, 23, 13, 13), Paused ? HudIcon.Run : HudIcon.Pause, hudTeal, 2);
            Ink.Label(new Rect(play.x + 24, 12, 47, 36), Speed.ToString("0.##") + "×", 15, hudText, TextAnchor.MiddleCenter, true);
            if (HudIconButton(new Rect(edge + 355, 12, 33, 36), HudIcon.Plus, false, "Faster simulation")) HudStepSpeed(1);
            if (Ink.Button(new Rect(edge + 400, 12, 103, 36), "Unit guide", false, "Browse units and find out what they do. Press / over a unit.", 15))
                OpenGuide(Lead?.Def);
            if (Ink.Button(new Rect(edge + 511, 12, 106, 36), "F1  Controls", true,
                "See shortcuts, toggle key labels or change bindings. Alt is Option on Mac.", 15)) ServicePanel(3);
            if (Ink.Button(new Rect(edge + 625, 12, 69, 36), "Menu", false, "Match options and controls • Esc", 15)) SystemPanel();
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
            HudMark(new Rect(r.x + 7, r.y + 5, 17, 17), energy ? HudIcon.Energy : HudIcon.Mass, color, 1.8f);
            Ink.Label(new Rect(r.x + 29, r.y + 1, 85, 24), energy ? "Energy" : "Mass", 16, color, TextAnchor.MiddleLeft, true);
            Ink.Label(new Rect(r.x + 7, r.y + 23, r.width - 25, 21), HudNumber(amount) + " / " + HudNumber(cap),
                15, hudText, TextAnchor.MiddleLeft, true);
            string change = (net >= 0 ? "+" : "−") + HudNumber(Mathf.Abs(net)) + "/s";
            Ink.Label(new Rect(r.xMax - 125, r.y, 106, 25), change, 16, net < -.05f ? hudDanger : color, TextAnchor.MiddleRight, true);
            string detail = overflow > .05f ? "Storage full" : "+" + HudNumber(gain) + "   −" + HudNumber(spend);
            if (r.width > 246) Ink.Label(new Rect(r.xMax - 144, r.y + 23, 125, 21), detail, 13, hudMute, TextAnchor.MiddleRight);
            HudBar(new Rect(r.x + 7, r.yMax - 4, r.width - 26, 4), amount / Mathf.Max(1, cap), color);
            Ink.Tip(r, (energy ? "Energy powers your base. Build generators for more." : "Mass pays for units and buildings. Put extractors on gold diamonds.") +
                "\nIncome +" + HudNumber(gain) + "/s  •  Spending " + HudNumber(spend) + "/s  •  Demand " + HudNumber(demand) + "/s");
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
