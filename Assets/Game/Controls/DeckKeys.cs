using System.Linq;
using UnityEngine;

namespace Tide
{
    public partial class Game
    {
        readonly struct FieldKeys
        {
            public readonly bool Alt, Shift, Control, Camera;
            readonly Game game;
            readonly System.Func<KeyCode, bool> down;

            public FieldKeys(Game game, bool alt, bool shift, bool control, System.Func<KeyCode, bool> down, bool camera = false)
            {
                this.game = game;
                Alt = alt;
                Camera = camera;
                Shift = shift;
                Control = control;
                this.down = down;
            }

            public bool Pressed(string action, KeyCode fallback)
            {
                KeyCode key = game.Binding(action, fallback);
                return key != KeyCode.None && down(key);
            }

            public bool Down(KeyCode key) => down(key);
            public bool Bare(KeyCode key) => !Alt && !Control && !Shift && down(key);
        }

        static readonly System.Func<KeyCode, bool> fieldKeyDown = Input.GetKeyDown;

        void HandleFieldKeys(FieldKeys keys)
        {
            if (OrdersBlocked || Menu || chatOpen || panel >= 0 || rebind != null || DirectKeys && keys.Camera) return;
            if (Hot && FieldHasAuthority)
            {
                bool spawning = hudTab == HudTab.Equipment && W.Config.Mode == Rule.Sandbox &&
                    (Lead == null || !Lead.Def.Builder && Lead.Def.Factory == Branch.None);
                if (PickPriority(keys) || (!spawning || keys.Control || keys.Alt) && HotInput(keys)) return;
            }
            if (FieldHasAuthority && hudTab == HudTab.Equipment)
            {
                for (int tier = 1; tier < hudTiers.Length; tier++)
                {
                    if (!keys.Bare(KeyCode.Alpha0 + tier)) continue;
                    SyncDeckSelection();
                    if (hudTab != HudTab.Equipment || !TierShortcut(KeyCode.Alpha0 + tier)) break;
                    SelectBuildTier(tier);
                    return;
                }
            }
            UpdateSelectionHotkeys(keys);
            if (!FieldHasAuthority) return;
            if (DirectKeys && !Hot) UpdateQuickSelection(keys);
            UpdateOrderHotkeys(keys);
        }

        static readonly (string Name, KeyCode Key)[] deckTabs =
        {
            ("Main actions", KeyCode.Z),
            ("Build catalog", KeyCode.B),
            ("Orders panel", KeyCode.O),
            ("Systems panel", KeyCode.Comma),
            ("Queue panel", KeyCode.Period),
            ("Templates panel", KeyCode.BackQuote)
        };

        static readonly (string Name, KeyCode Key)[] deckSlots =
        {
            ("Grid 1 · Extractor", KeyCode.Q),
            ("Hotbuild wall", KeyCode.W),
            ("Grid 3 · Generator", KeyCode.E),
            ("Grid 4 · Radar", KeyCode.R),
            ("Hotbuild turret", KeyCode.T),
            ("Grid 6 · Air factory", KeyCode.A),
            ("Grid 7 · Naval factory", KeyCode.S),
            ("Grid 8 · Anti-air", KeyCode.D),
            ("Hotbuild land factory", KeyCode.F),
            ("Grid 10 · Hydro", KeyCode.G)
        };

        static readonly (string Name, KeyCode Key, KeyCode Direct, ActionKind Action)[] deckUtilities =
        {
            ("Repeat queue", KeyCode.Z, KeyCode.N, ActionKind.Repeat),
            ("Pause work", KeyCode.C, KeyCode.M, ActionKind.Pause),
            ("Set rally", KeyCode.V, KeyCode.V, ActionKind.Rally),
            ("Cycle stance", KeyCode.H, KeyCode.V, ActionKind.Stance),
            ("Target priority", KeyCode.J, KeyCode.N, ActionKind.Priority),
            ("Dive or surface", KeyCode.U, KeyCode.U, ActionKind.Dive),
            ("Toggle cloak", KeyCode.L, KeyCode.L, ActionKind.Cloak)
        };

        bool Hot;
        bool DirectKeys, showKeyLabels = true;
        string KeyPreference(string name) => (Hot ? "hot." : DirectKeys ? "direct." : "key.") + name;

        void SetKeyLayout(bool direct)
        {
            CancelTool();
            hudDrawer = HudDrawer.None;
            rebind = swapWith = null;
            bindingFeedback = "";
            bindingPage = bindingSection = 0;
            DirectKeys = direct;
            Keys.Clear();
            RegisterDeckKeys();
        }

        bool ReturnToMainDeck()
        {
            if (!FieldHasAuthority) return false;
            var lead = Lead;
            if (hudTab == MainDeck(lead) && (hudTab != HudTab.Equipment ||
                hudPage == 0 && hudTier == highestBuildTier && hudCategory == BuildCategory.All)) return false;
            if (lead != null && lead.Def.Building && !lead.Def.Builder && lead.Def.Factory == Branch.None && hudTab == HudTab.Systems)
                return false;
            OpenDeckTab(HudTab.Basics);
            return true;
        }

        bool cloakAvailable;

        void RegisterDeckKeys()
        {
            cloakAvailable = W != null && W.Specs.Values.Any(d => d.Cloak);
            if (DirectKeys)
            {
                foreach (var pick in quickPickKeys) Binding(pick.Name, pick.Key);
                Binding("Main actions", KeyCode.Tab);
                Binding("Templates panel", KeyCode.Quote);
            }
            foreach (var tab in deckTabs) Binding(tab.Name, tab.Key);
            foreach (var slot in deckSlots) Binding(slot.Name, slot.Key);
            foreach (var utility in deckUtilities)
                if (utility.Action != ActionKind.Cloak || cloakAvailable)
                    Binding(utility.Name, DirectKeys ? utility.Direct : utility.Key);
            foreach (var build in hotBuildTools) Binding(build.Name, build.Key);
            foreach (var order in fieldTools)
            {
                KeyCode key = DirectKeys ? order.Direct : order.Key;
                if (key != KeyCode.None) Binding(order.Name, key);
            }
            Binding("Toggle split view", SplitKey);
            Binding("Frame battlefield", KeyCode.Home);
            Binding("Pan west", KeyCode.A);
            Binding("Pan east", KeyCode.D);
            Binding("Pan north", KeyCode.W);
            Binding("Pan south", KeyCode.S);
            Binding("Orbit left", KeyCode.Q);
            Binding("Orbit right", KeyCode.E);
            Binding("Tilt up", KeyCode.RightBracket);
            Binding("Tilt down", KeyCode.LeftBracket);
            Binding("Rotate template", KeyCode.R);
            Binding("Distribute engineers", KeyCode.Semicolon);
            Binding("Select idle engineers", KeyCode.F2);
            Binding("Select idle factories", KeyCode.F3);
            Binding("Select commander", KeyCode.F4);
            Binding("Select matching blueprint", KeyCode.F5);
            Binding("Select matching tech tier", KeyCode.F6);
            Binding("Select matching category", KeyCode.F7);
            Binding("Cycle selected categories", KeyCode.F8);
            Binding("Select all mobile units", KeyCode.F9);
            Binding("Toggle weapon ranges", KeyCode.F10);
            Binding("Toggle intelligence ranges", KeyCode.F11);
            Binding("Toggle salvage labels", KeyCode.F12);
            for (int i = 0; i < fieldGroupNames.Length; i++)
                Binding(fieldGroupNames[i], i == 9 ? KeyCode.Alpha0 : KeyCode.Alpha1 + i);
            for (int i = 0; i < fieldTemplateNames.Length; i++) Binding(fieldTemplateNames[i], KeyCode.Alpha1 + i);
            for (int i = 0; i < chartMarks.Length; i++) Binding("Camera bookmark " + (i + 1), KeyCode.Alpha1 + i);
            Binding("Previous catalog page", KeyCode.PageUp);
            Binding("Next catalog page", KeyCode.PageDown);
            Binding("Map layers", KeyCode.M);
            Binding("Selection filters", KeyCode.N);
        }

        static string ShortKey(KeyCode key) => key switch
        {
            KeyCode.None => "",
            KeyCode.BackQuote => "`",
            KeyCode.Quote => "'",
            KeyCode.Backslash => "\\",
            KeyCode.Comma => ",",
            KeyCode.Period => ".",
            KeyCode.Semicolon => ";",
            KeyCode.Backspace => "Bksp",
            KeyCode.PageUp => "PgUp",
            KeyCode.PageDown => "PgDn",
            KeyCode.LeftBracket => "[",
            KeyCode.RightBracket => "]",
            _ => key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9
                ? ((int)key - (int)KeyCode.Alpha0).ToString() : key.ToString()
        };

        string BindingLabel(string name, KeyCode fallback)
        {
            if (Hot && FieldHasAuthority)
            {
                switch (name)
                {
                    case "Select matching blueprint": return HotLabel("Same blueprint");
                    case "Select matching tech tier": return HotLabel("Same tier");
                    case "Select matching category": return HotLabel("Same category");
                    case "Cycle selected categories": return HotLabel("Next category");
                }
            }
            return ShortKey(Binding(name, fallback));
        }

        string DeckTabKey(HudTab tab)
        {
            if (Hot && tab is HudTab.Systems or HudTab.Basics) return "";
            var binding = deckTabs[(int)tab];
            return BindingLabel(binding.Name, binding.Key);
        }

        string SlotKey(int index) => BindingLabel(deckSlots[index].Name, deckSlots[index].Key);

        string SlotLabel(int index) => (DirectKeys ? "" : "Alt+") + SlotKey(index);

        static bool BuildTierKey(KeyCode key) => key >= KeyCode.Alpha1 && key <= KeyCode.Alpha4;

        bool TierShortcut(KeyCode key)
        {
            if (Hot && (key == KeyCode.Alpha1 || key == KeyCode.Alpha2)) return false;
            if (Lead == null || !Lead.Def.Builder && Lead.Def.Factory == Branch.None) return true;
            for (int i = 0; i < fieldGroups.Length; i++)
                if (fieldGroups[i] != null && Binding(fieldGroupNames[i], i == 9 ? KeyCode.Alpha0 : KeyCode.Alpha1 + i) == key)
                    return false;
            return true;
        }

        bool GridVisible(Unit lead)
        {
            bool producer = lead != null && lead.Owner == Local && (lead.Def.Factory != Branch.None || lead.Def.Builder);
            if (producer) return lead.CanPlan && hudTab == HudTab.Equipment;
            return hudTab == HudTab.Equipment && W.Config.Mode == Rule.Sandbox;
        }

        bool OrderNeedsAlt(ActionKind kind, Unit lead) =>
            DirectKeys && GridVisible(lead) && System.Array.IndexOf(directOrderGrid, kind) >= 0;

        bool UtilityNeedsAlt(ActionKind kind) => !DirectKeys || kind == ActionKind.Cloak || kind == ActionKind.Dive;

        bool DirectUtility(Unit lead, ActionKind kind)
        {
            if (lead == null) return false;
            bool factory = lead.Def.Factory != Branch.None;
            return kind switch
            {
                ActionKind.Repeat or ActionKind.Rally => factory,
                ActionKind.Stance => !factory && !lead.Def.Builder,
                ActionKind.Priority => !factory,
                _ => true
            };
        }

        string ActionKey(ActionKind kind)
        {
            if (kind == ActionKind.Cloak && !cloakAvailable) return "";
            if (Hot && kind == ActionKind.Ping) return HotLabel("Alert");
            if (Hot && kind == ActionKind.Pause && Lead != null && Lead.Def.Factory != Branch.None) return "";
            if (Hot && hotOrders.TryGetValue(kind, out var label)) return HotLabel(label);
            foreach (var order in fieldTools)
                if (order.Action == kind)
                {
                    var key = DirectKeys ? order.Direct : order.Key;
                    if (key == KeyCode.None) return "";
                    if (DirectKeys && kind == ActionKind.AreaReclaim && Lead?.Def.Builder != true) return "";
                    return (OrderNeedsAlt(kind, Lead) ? "Alt+" : "") + BindingLabel(order.Name, key);
                }
            foreach (var utility in deckUtilities)
                if (utility.Action == kind)
                {
                    if (DirectKeys && !DirectUtility(Lead, kind)) return "";
                    return (UtilityNeedsAlt(kind) ? "Alt+" : "") + BindingLabel(utility.Name, DirectKeys ? utility.Direct : utility.Key);
                }
            return "";
        }

        void KeyBadge(Rect rect, string key, bool active = false)
        {
            if (!showKeyLabels || Event.current.type != EventType.Repaint || string.IsNullOrEmpty(key)) return;
            Color ink = active ? hudGold : hudTeal;
            Ink.Box(rect, active ? new Color(.22f, .16f, .075f) : new Color(.055f, .139f, .165f));
            Ink.Border(rect, Ink.Fade(ink, active ? .76f : .33f));
            int size = key.Length < 4 ? 12 : 11;
            if (key.Length > 5 || key.Length > 2 && rect.width < 30)
                while (size > 9 && Ink.ButtonTextWidth(key, size) > rect.width - 2) size--;
            Ink.Label(rect, key, size, ink, TextAnchor.MiddleCenter, true);
        }

        void OpenDeckTab(HudTab tab)
        {
            if (tab == HudTab.Basics) tab = MainDeck(Lead);
            if (hudTab != tab && Tool.HasValue) CancelTool();
            if (tab == HudTab.Equipment)
            {
                hudTier = highestBuildTier;
                hudCategory = default;
            }
            hudDrawer = HudDrawer.None;
            hudTab = tab;
            hudPage = 0;
        }

        void SelectBuildTier(int tier)
        {
            if (!BuildTierAvailable(tier)) return;
            CancelTool();
            hudDrawer = HudDrawer.None;
            if (highestBuildTier != 0 && tier != hudTier) hudCategory = default;
            hudTier = highestBuildTier == 0 && hudTier == tier ? 0 : tier;
            hudPage = 0;
        }

        void SelectDeckTab(HudTab tab, Unit lead)
        {
            if (!DeckAvailable(tab, lead))
            {
                if (tab == HudTab.Equipment) Toast("Select a builder or factory to open Build");
                return;
            }
            bool defaultOrders = !Hot && tab == HudTab.Orders && lead.Ready && !lead.Def.Building &&
                !lead.Def.Builder && lead.Def.Factory == Branch.None;
            OpenDeckTab(defaultOrders || tab == HudTab.Equipment && hudTab == tab ? HudTab.Basics : tab);
        }

        bool DeckAvailable(HudTab tab, Unit lead)
        {
            bool owned = lead != null && lead.Owner == Local && !Observing && !Replay;
            switch (tab)
            {
                case HudTab.Basics: return true;
                case HudTab.Equipment: return owned && (lead.Def.Builder || lead.Def.Factory != Branch.None)
                    || !Observing && !Replay && W.Config.Mode == Rule.Sandbox;
                case HudTab.Templates: return owned && (lead.Def.Builder || lead.Def.Building);
                case HudTab.Queue: return lead != null;
                default: return owned;
            }
        }

        void BrowseCatalog(Unit lead, int direction)
        {
            if (!DeckAvailable(HudTab.Equipment, lead)) return;
            if (hudTab != HudTab.Equipment) OpenDeckTab(HudTab.Equipment);
            else
            {
                int pages = Mathf.Max(1, CollectDeckSpecs(lead));
                hudPage = (hudPage + direction + pages) % pages;
            }
        }

        void UpdateDeckHotkeys(FieldKeys keys)
        {
            if (!keys.Alt && !keys.Control)
            {
                for (int i = 0; i < deckTabs.Length; i++)
                {
                    var binding = deckTabs[i];
                    if (!keys.Pressed(binding.Name, binding.Key)) continue;
                    Unit selected = SyncDeckSelection();
                    var tab = (HudTab)i;
                    SelectDeckTab(tab, selected);
                }
                if (keys.Pressed("Previous catalog page", KeyCode.PageUp)) BrowseCatalog(SyncDeckSelection(), -1);
                if (keys.Pressed("Next catalog page", KeyCode.PageDown)) BrowseCatalog(SyncDeckSelection(), 1);
            }
            if (keys.Alt && !keys.Control)
            {
                if (keys.Pressed("Map layers", KeyCode.M)) HudToggleDrawer(HudDrawer.Layers);
                if (keys.Pressed("Selection filters", KeyCode.N)) HudToggleDrawer(HudDrawer.Selection);
            }

            if ((!Hot || Lead == null || !Lead.Def.Builder && Lead.Def.Factory == Branch.None && W.Config.Mode == Rule.Sandbox) && (DirectKeys ? !keys.Alt : keys.Alt && !keys.Control))
            {
                for (int i = 0; i < deckSlots.Length; i++)
                {
                    var binding = deckSlots[i];
                    if (!keys.Pressed(binding.Name, binding.Key)) continue;
                    Unit lead = SyncDeckSelection();
                    if (DirectKeys && !GridVisible(lead)) continue;
                    hudDrawer = HudDrawer.None;
                    if (keys.Control) RemoveSlot(lead, i, keys.Shift);
                    else ActivateSlot(lead, i, keys.Shift);
                }
            }
            if (keys.Control) return;
            foreach (var utility in deckUtilities)
            {
                if (utility.Action == ActionKind.Cloak && !cloakAvailable) continue;
                if (Hot && (utility.Action == ActionKind.Repeat || utility.Action == ActionKind.Pause && Lead != null && Lead.Def.Factory != Branch.None)) continue;
                if (keys.Alt != UtilityNeedsAlt(utility.Action) || !keys.Pressed(utility.Name, DirectKeys ? utility.Direct : utility.Key)) continue;
                Unit lead = SyncDeckSelection();
                if (DirectKeys && !DirectUtility(lead, utility.Action)) continue;
                if (lead != null && lead.CanPlan && lead.Owner == Local) ActivateUtility(lead, utility.Action);
            }
        }

        void RemoveSlot(Unit lead, int slot, bool batch)
        {
            if (lead == null || !lead.CanPlan || lead.Owner != Local || lead.Def.Factory == Branch.None) return;
            CollectDeckSpecs(lead);
            int index = hudPage * DeckSize + slot;
            if (index >= hudSpecs.Count || lockedPlans.Contains(hudSpecs[index])) return;
            for (int n = 0; n < (batch ? 5 : 1); n++)
                HudSend(ActionKind.RemoveProduction, text: hudSpecs[index].Id);
        }

        bool PickPriority(FieldKeys keys)
        {
            if (!DirectKeys || hudDrawer != HudDrawer.Priorities || keys.Control || keys.Alt) return false;
            if (SyncDeckSelection() == null || hudDrawer != HudDrawer.Priorities) return false;
            for (int i = 0; i < hudPriorities.Length; i++)
            {
                if (!keys.Pressed(deckSlots[i].Name, deckSlots[i].Key)) continue;
                HudSetPriority(i);
                hudDrawer = HudDrawer.None;
                return true;
            }
            return false;
        }
    }
}
