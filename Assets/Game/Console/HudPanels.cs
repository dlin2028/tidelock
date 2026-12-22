using System;
using UnityEngine;

namespace Tide
{
    public partial class Game
    {
        enum HudLayer { Ranges, Intel, Paths, Salvage, Health, Economy, Labels }

        ref bool HudLayerSetting(HudLayer layer)
        {
            switch (layer)
            {
                case HudLayer.Ranges: return ref Ranges;
                case HudLayer.Intel: return ref Sensors;
                case HudLayer.Paths: return ref Paths;
                case HudLayer.Salvage: return ref Salvage;
                case HudLayer.Health: return ref Health;
                case HudLayer.Economy: return ref Economy;
                default: return ref Labels;
            }
        }

        void ToggleHudLayer(HudLayer layer)
        {
            ref bool enabled = ref HudLayerSetting(layer);
            enabled = !enabled;
        }

        void HudLayers(Rect r)
        {
            HudPanel(r);
            HudHeader(new Rect(r.x + 10, r.y + 5, r.width - 20, 26), "MAP LAYERS");
            HudMark(new Rect(r.xMax - 24, r.y + 11, 12, 12), HudIcon.Radar, hudTeal);
            Ink.Box(new Rect(r.x + 9, r.y + 34, r.width - 18, 1), hudRule);
            float w = (r.width - 23) * .5f;
            Rect Cell(int column, int row) => new Rect(r.x + 9 + column * (w + 5), r.y + 42 + row * 26, w, 23);
            void Layer(HudLayer layer, HudIcon icon, string tip)
            {
                int index = (int)layer;
                if (HudActionButton(Cell(index % 2, index / 2), icon, layer.ToString(), HudLayerSetting(layer), true, tip))
                    ToggleHudLayer(layer);
            }
            Layer(HudLayer.Ranges, HudIcon.Range, "Selected units' weapons, shields and support fields");
            Layer(HudLayer.Intel, HudIcon.Radar, "Friendly sensors, jamming, stealth and selected units' sight");
            Layer(HudLayer.Paths, HudIcon.Paths, "Selected units' paths and build sites. Hold Shift to see all of yours.");
            Layer(HudLayer.Salvage, HudIcon.Reclaim, "Recoverable resources in debris");
            Layer(HudLayer.Health, HudIcon.Repair, "Health, shields, veterancy and fuel");
            Layer(HudLayer.Economy, HudIcon.Economy, "Economic output and adjacency overlay");
            Layer(HudLayer.Labels, HudIcon.Label, "Identification and technology labels");
            string ping = ActionKey(ActionKind.Ping);
            if (HudActionButton(Cell(1, 3), HudIcon.Ping, "Ping", Tool == ActionKind.Ping, !Observing && !Replay,
                "Ping • " + ping + "\nAdd a note at the pointer • Shift+" + ping))
            {
                if (Tool == ActionKind.Ping) CancelTool(); else Arm(ActionKind.Ping);
            }

            Rect comms = new Rect(r.x + 9, r.y + 148, r.width - 18, 20);
            if (HudActionButton(comms, HudIcon.Chat, "Team channels", hudDrawer == HudDrawer.Team, true, "Forces, transfers, and chat"))
                HudToggleDrawer(HudDrawer.Team);

            HudRangeKey(new Rect(r.x + 10, comms.yMax + 9, r.width - 20, 211));
        }

        void HudRangeKey(Rect r)
        {
            if (Event.current.type != EventType.Repaint) return;
            float y = r.y;
            void Heading(string title, string action, KeyCode key)
            {
                Ink.Box(new Rect(r.x, y, r.width, 1), hudRule);
                Rect line = new Rect(r.x, y + 3, r.width, 22);
                HudHeader(line, title);
                if (showKeyLabels) Ink.Label(line, BindingLabel(action, key), 11, hudMute, TextAnchor.MiddleRight, true);
                y += 26;
            }
            void Sample(float x, Color color, string label, bool dashed)
            {
                int count = dashed ? 3 : 1;
                for (int i = 0; i < count; i++)
                    Ink.Box(new Rect(x + 7 * i, y + 8, dashed ? 4 : 18, 3), color);
                Ink.Label(new Rect(x + 25, y, r.width / 2 - 25, 19), label, 12, hudText);
            }
            void Row(Color left, string first, Color right, string second, bool dashed = false, bool rightDashed = false)
            {
                Sample(r.x, left, first, dashed);
                Sample(r.center.x + 2, right, second, dashed || rightDashed);
                y += 19;
            }

            Heading("RANGES", "Toggle weapon ranges", KeyCode.F10);
            Row(RangeInk.Direct, "Direct fire", RangeInk.Indirect, "Indirect fire");
            Row(RangeInk.Torpedo, "Torpedo", RangeInk.AntiAir, "Anti-air");
            Row(RangeInk.Interception, "Interception", RangeInk.Shield, "Shield", rightDashed: true);
            Sample(r.x, RangeInk.Construction, "Build reach", dashed: true);
            y += 19;
            Ink.Label(new Rect(r.x, y, r.width, 19), "Dashed inner rings show minimum range.", 11, hudMute);
            y += 25;
            Heading("INTEL", "Toggle intelligence ranges", KeyCode.F11);
            Row(RangeInk.Radar, "Radar", RangeInk.Omni, "Omni");
            Row(RangeInk.Sonar, "Sonar", RangeInk.Vision, "Vision", dashed: true);
            Row(RangeInk.Jamming, "Jamming", RangeInk.Stealth, "Stealth", dashed: true);
        }

        void HudTool()
        {
            Rect r = HudToolRect;
            HudPanel(r);
            ActionKind kind = Tool.Value;
            bool enemy = kind == ActionKind.Spawn && hudSpawnOwner != Local;
            Color accent = enemy ? hudDanger : hudTeal;
            Ink.Box(new Rect(r.x, r.y, 2, r.height), accent);
            string name = Blueprint != null ? HudTier(Blueprint.Tier) + " " + RoleTitle(Blueprint) :
                kind == ActionKind.Missile ? launchMissile.Label :
                kind == ActionKind.Build ? "Template  •  " + BindingLabel("Rotate template", KeyCode.R) + " rotates" : HudName(kind.ToString());
            if (kind == ActionKind.Build && Blueprint != null && hudTab == HudTab.Equipment && showKeyLabels)
            {
                int slot = hudSpecs.IndexOf(Blueprint) - hudPage * DeckSize;
                if (Hot) name = FamilyLabel(Blueprint,false) + "   " + name;
                else if (slot >= 0 && slot < DeckSize) name = SlotLabel(slot) + "   " + name;
            }
            string prompt = kind == ActionKind.Spawn ? (enemy ? "Place enemy" : "Place friendly") :
                kind == ActionKind.Build ? ConstructionPrompt(Blueprint) :
                kind == ActionKind.AreaReclaim ? "Drag across the salvage area" :
                kind == ActionKind.Attack || kind == ActionKind.Capture || kind == ActionKind.Repair || kind == ActionKind.Assist ||
                kind == ActionKind.Load || kind == ActionKind.Reclaim || kind == ActionKind.Overcharge || kind == ActionKind.Guard
                ? "Choose a target" : "Choose a position";
            float titleWidth = (r.width - 54) * .48f;
            Ink.Label(new Rect(r.x + 12, r.y, titleWidth, r.height), HudFit(name, titleWidth, 13), 13, accent, TextAnchor.MiddleLeft, true);
            Ink.Label(new Rect(r.x + titleWidth + 19, r.y, r.width - titleWidth - 50, r.height), prompt, 13, hudMute);
            if (HudIconButton(new Rect(r.xMax - 30, r.y + 4, 25, 24), HudIcon.X, false, "Cancel command • Esc"))
                CancelTool();
        }

        void HudToggleDrawer(HudDrawer drawer)
        {
            hudDrawer = hudDrawer == drawer ? HudDrawer.None : drawer;
            hudDrawerPage = 0;
        }

        void HudTeamPanel(Rect r)
        {
            HudPopup(r, Observing || Replay ? "MATCH ROSTER" : "TEAM CHANNELS");
            int rows = 7;
            int pages = Mathf.Max(1, Mathf.CeilToInt(W.Players.Length / (float)rows));
            HudPager(new Rect(r.xMax - 101, r.y + 44, 87, 22), ref hudDrawerPage, pages);
            HudWheel(r, ref hudDrawerPage, pages);
            if (Observing || Replay)
            {
                if (HudPill(new Rect(r.x + 15, r.y + 44, 117, 22), "All perspectives", Viewer < 0, true, "Use omniscient battlefield vision")) Viewer = -1;
            }
            else
                Ink.Label(new Rect(r.x + 15, r.y + 43, 330, 22), "Transfer supplies or selected units to an active ally.", 12, hudMute);
            for (int i = 0; i < rows && hudDrawerPage * rows + i < W.Players.Length; i++)
            {
                Player p = W.Players[hudDrawerPage * rows + i];
                Rect row = new Rect(r.x + 13, r.y + 72 + i * 38, r.width - 26, 34);
                bool inspect = Observing || Replay || p.Id == Local;
                bool canShare = !Observing && !Replay && !p.Out && p.Id != Local && W.Allies(Local, p.Id);
                Color color = Team(p.Id);
                Ink.Box(row, Ink.Fade(hudDeep, .69f));
                Ink.Box(new Rect(row.x, row.y, 2, row.height), color);
                string playerName = p.Seat.Name;
                if (p.Id == Local) playerName += "  ·  YOU";
                Ink.Label(new Rect(row.x + 8, row.y, 174, 18), HudFit(playerName, 174, 12), 12, hudText, TextAnchor.MiddleLeft, true);
                string faction = p.Seat.Faction >= 0 && p.Seat.Faction < W.Factions.Count ? W.Factions[p.Seat.Faction] : "Unknown";
                string info = faction + "  ·  Team " + (p.Seat.Team + 1);
                if (p.Out) info += "  ·  Defeated";
                else if (inspect) info += "  ·  " + p.Count + " units";
                bool roleVisible = !p.Out && (inspect || W.Allies(Local, p.Id));
                if (roleVisible) info += "  ·  " + W.GetTeamRole(p.Id);
                float buttonsWidth = canShare ? 229 : Observing || Replay ? 160 : 0;
                var subtitle = new Rect(row.x + 8, row.y + 17, row.width - buttonsWidth - 14, 15);
                Ink.Label(subtitle, HudFit(info, subtitle.width, 10), 10, hudMute);
                Ink.Tip(subtitle, info);

                if (canShare)
                {
                    if (HudPill(new Rect(row.xMax - 229, row.y + 4, 73, 25), "100 mass", false, true, "Transfer up to 100 mass. Shift transfers up to 500."))
                        HudSend(ActionKind.ShareMass, value: p.Id, target: Event.current.shift ? 500 : 100);
                    if (HudPill(new Rect(row.xMax - 152, row.y + 4, 78, 25), "500 energy", false, true, "Transfer up to 500 energy. Shift transfers up to 2,500."))
                        HudSend(ActionKind.ShareEnergy, value: p.Id, target: Event.current.shift ? 2500 : 500);
                    if (HudPill(new Rect(row.xMax - 70, row.y + 4, 64, 25), "Gift units", false, hudSelected.Exists(u => u.Owner == Local && u.Role != Role.Commander),
                        "Transfer selected units except the commander"))
                        HudSend(ActionKind.Gift, value: p.Id);
                }
                else if (Observing || Replay)
                {
                    if (HudPill(new Rect(row.xMax - 160, row.y + 4, 74, 25), "Economy", hudAudience == p.Id, true, "Inspect this seat's economy in the top bar"))
                    {
                        hudAudience = p.Id;
                        Viewer = -1;
                    }
                    if (HudPill(new Rect(row.xMax - 80, row.y + 4, 74, 25), "View", Viewer == p.Id, true, "Use this seat's perspective"))
                    {
                        Viewer = p.Id;
                        hudAudience = p.Id;
                    }
                }
            }

            if (!Observing && !Replay && HudActionButton(new Rect(r.x + 13, r.yMax - 35, 106, 25),
                HudIcon.Chat, "Open chat", false, true, "Chat with your team"))
            {
                hudDrawer = HudDrawer.None;
                OpenChat();
            }
        }

        struct HudCount
        {
            public int Value;
            public string Label;

            public void Set(int value)
            {
                if (value == Value && Label != null) return;
                Value = value;
                Label = value.ToString();
            }
        }

        (World World, int Tick, int Local, int Viewer) hudIdleSample;
        HudCount hudIdleEngineers, hudIdleFactories, hudReadyFactories;
        readonly HudCount[] hudGroupCounts = new HudCount[fieldGroupNames.Length];

        void HudGroupBar(Rect r)
        {
            if (!Hot)
            {
                Ink.Box(r, hudDeep);
                Ink.Box(new Rect(r.x, r.y, r.width, 1), hudRule);
            }
            if (hudIdleSample != (W, W.Tick, Local, Viewer))
            {
                hudIdleSample = (W, W.Tick, Local, Viewer);
                int engineers = 0, factories = 0, ready = 0;
                foreach (Unit u in W.Units)
                {
                    if (u.Role != Role.Engineer && u.Def.Factory == Branch.None) continue;
                    if (!FieldSelectable(u)) continue;
                    if (u.Def.Factory != Branch.None && u.Ready) ready++;
                    if (!FieldIdle(u)) continue;
                    if (u.Role == Role.Engineer) engineers++;
                    if (u.Def.Factory != Branch.None) factories++;
                }
                hudIdleEngineers.Set(engineers);
                hudIdleFactories.Set(factories);
                hudReadyFactories.Set(ready);
            }

            if (Hot) { HotGroups(); return; }
            float x = r.x + 12;
            bool Shortcut(float width, string label, string key, string tip, bool enabled, string count = null)
            {
                Rect cell = new Rect(x, r.y + 4, width, 26);
                x += width + 3;
                bool clicked = HudPress(cell, false, enabled, tip);
                float badge = !showKeyLabels ? 0 : key.Length == 1 ? 21 : 26;
                KeyBadge(new Rect(cell.x + 5, cell.y + 4, badge, 18), key);
                float room = width - badge - 13 - (count == null ? 0 : count.Length * 7 + 5);
                Ink.Label(new Rect(cell.x + badge + 10, cell.y, room, 26), HudFit(label, room, 13), 13,
                    enabled ? hudText : hudMute, TextAnchor.MiddleLeft, true);
                if (count != null)
                    Ink.Label(new Rect(cell.xMax - 35, cell.y, 29, 26), count, count.Length > 3 ? 11 : 13,
                        enabled ? hudGold : hudMute, TextAnchor.MiddleRight, true);
                return clicked;
            }

            if (DirectKeys)
            {
                if (Shortcut(121, "Commander", QuickKey(QuickPick.Commander), "Select and center your commander", true))
                    QuickSelect(QuickPick.Commander, false);
                if (Shortcut(135, "Idle engineer", QuickKey(QuickPick.Engineer),
                    "Jump to the next idle engineer. Shift selects all idle engineers.", hudIdleEngineers.Value > 0, hudIdleEngineers.Label))
                    QuickSelect(QuickPick.Engineer, Event.current.shift);
                if (Shortcut(118, "Factories", QuickKey(QuickPick.Factory),
                    "Cycle land, air and naval factories. Shift selects idle factories.", hudReadyFactories.Value > 0, hudReadyFactories.Label))
                    QuickSelect(QuickPick.Factory, Event.current.shift);
                if (Shortcut(81, "Army", QuickKey(QuickPick.Army),
                    "Select combat units. Shift limits selection to the view.", true))
                    QuickSelect(QuickPick.Army, Event.current.shift);
            }
            else
            {
                if (Shortcut(126, "Commander", BindingLabel("Select commander", KeyCode.F4), "Select and center the commander", true))
                    HudSelectCommander();
                if (Shortcut(158, "Idle engineers", BindingLabel("Select idle engineers", KeyCode.F2),
                    "Select idle engineers. Shift limits selection to the view.", hudIdleEngineers.Value > 0, hudIdleEngineers.Label))
                    SelectFieldMatch(FieldMatch.IdleEngineer, Event.current.shift);
                if (Shortcut(152, "Idle factories", BindingLabel("Select idle factories", KeyCode.F3),
                    "Select idle factories. Shift limits selection to the view.", hudIdleFactories.Value > 0, hudIdleFactories.Label))
                    SelectFieldMatch(FieldMatch.IdleFactory, Event.current.shift);
            }

            bool wide = r.width >= 1380;
            float right = r.xMax - 12 - 118 - 3 - 94 - (wide ? 117 : 0);
            x += 8;
            float pitch = (right - 8 - x) / fieldGroups.Length;
            bool paint = Event.current.type == EventType.Repaint;
            if (paint)
            {
                fieldSelectionSet.Clear();
                foreach (Unit u in hudSelected) fieldSelectionSet.Add(u.Id);
            }
            for (int i = 0; i < fieldGroups.Length; i++)
            {
                Rect cell = new Rect(x + i * pitch, r.y + 4, pitch - 3, 26);
                bool active = false;
                if (paint && fieldGroups[i] != null)
                {
                    int count = 0, selected = 0;
                    foreach (int id in fieldGroups[i])
                    {
                        Unit u = W.Get(id);
                        if (u == null || !FieldSelectable(u)) continue;
                        count++;
                        if (fieldSelectionSet.Contains(id)) selected++;
                    }
                    active = count > 0 && selected == count && count == fieldSelectionSet.Count;
                    hudGroupCounts[i].Set(count);
                }
                else if (fieldGroups[i] == null) hudGroupCounts[i] = default;
                var group = hudGroupCounts[i];
                var binding = Binding(fieldGroupNames[i], i == 9 ? KeyCode.Alpha0 : KeyCode.Alpha1 + i);
                bool tierKey = hudTab == HudTab.Equipment && BuildTierKey(binding) && TierShortcut(binding);
                string hint = group.Value == 0 ? "Ctrl/Cmd-click to assign the selection to this group." :
                    "Click to recall. Shift-click to add. Double-click to center.\nCtrl/Cmd-click to replace this group.";
                if (tierKey) hint += "\nWhile browsing plans, click to recall. The number key selects a tier.";
                if (HudPress(cell, active, true, hint))
                {
                    if (Event.current.control || Event.current.command) SetFieldGroup(i);
                    else RecallFieldGroup(i, Event.current.shift);
                }
                if (!paint) continue;
                string key = tierKey || !showKeyLabels ? ((i + 1) % 10).ToString() : ShortKey(binding);
                if (group.Value == 0)
                {
                    Ink.Label(new Rect(cell.x + 2, cell.y, cell.width * .5f, 26), key, 13, hudMute, TextAnchor.MiddleCenter, true);
                    Ink.Label(new Rect(cell.center.x, cell.y, cell.width * .5f, 26), "+", 14, hudRule, TextAnchor.MiddleCenter);
                    continue;
                }
                if (tierKey || !showKeyLabels)
                    Ink.Label(new Rect(cell.x + 4, cell.y + 4, 19, 18), key, 12, hudMute, TextAnchor.MiddleCenter);
                else KeyBadge(new Rect(cell.x + 4, cell.y + 4, 19, 18), key, active);
                Ink.Label(new Rect(cell.x + 24, cell.y, cell.width - 26, 26), group.Label, group.Value >= 1000 ? 10 : 13,
                    active ? hudTeal : hudText, TextAnchor.MiddleCenter, true);
            }

            x = right;
            if (wide && Shortcut(114, "Same type", BindingLabel("Select matching blueprint", KeyCode.F5),
                "Select matching units. Shift limits selection to the view.", hudSelected.Count > 0))
                SelectFieldMatch(FieldMatch.Blueprint, Event.current.shift);
            if (Shortcut(118, "All mobile", BindingLabel("Select all mobile units", KeyCode.F9),
                "Select mobile units. Shift limits selection to the view.", true))
                SelectFieldMatch(FieldMatch.Mobile, Event.current.shift);
            if (Shortcut(94, "Cycle", BindingLabel("Cycle selected categories", KeyCode.F8),
                "Bring the next category in this selection to the front.", hudSelected.Count > 1))
                CycleFieldCategory();
        }

        void HudSelectionPanel(Rect r, Unit lead)
        {
            HudPopup(r, "SELECT UNITS");
            Rect Cell(int col, int row) => new Rect(r.x + 13 + col * 118, r.y + 42 + row * 28, 114, 24);
            void Pick(int col, int row, string label, FieldMatch filter, string key, KeyCode fallback,
                bool enabled = true, bool inView = false)
            {
                if (HudPill(Cell(col, row), label, false, enabled, key.Length == 0 ? "" : key + HudShortcut(key, fallback)))
                {
                    SelectFieldMatch(filter, inView);
                    hudDrawerPage = 0;
                }
            }

            Pick(0, 0, "Commander", FieldMatch.Commander, "Select commander", KeyCode.F4);
            Pick(1, 0, "Idle engineers", FieldMatch.IdleEngineer, "Select idle engineers", KeyCode.F2);
            Pick(2, 0, "Idle factories", FieldMatch.IdleFactory, "Select idle factories", KeyCode.F3);
            Pick(3, 0, "Map-wide", FieldMatch.All, "", KeyCode.None);
            Pick(0, 1, "Same type", FieldMatch.Blueprint, "Select matching blueprint", KeyCode.F5, lead != null);
            Pick(1, 1, "Same tier", FieldMatch.Tier, "Select matching tech tier", KeyCode.F6, lead != null);
            Pick(2, 1, "Same category", FieldMatch.Category, "Select matching category", KeyCode.F7, lead != null);
            Pick(3, 1, "On screen", FieldMatch.All, "", KeyCode.None, Views.Count > 0, true);

            HudHeader(new Rect(r.x + 13, r.y + 100, 125, 21), "CONTROL GROUPS");
            if (HudPill(new Rect(r.xMax - 127, r.y + 99, 114, 23), "Next category", false, hudSelected.Count > 1,
                "Bring the next category to the front" + HudShortcut("Cycle selected categories", KeyCode.F8)))
            {
                CycleFieldCategory();
                hudDrawerPage = 0;
            }

            for (int slot = 0; slot < fieldGroups.Length; slot++)
            {
                string number = ((slot + 1) % 10).ToString();
                int count = fieldGroups[slot]?.Length ?? 0;
                string hint = count > 0 ? count + " assigned. Click to recall. Shift-click adds them." : "Group " + number + " is empty.";
                if (HudPill(new Rect(r.x + 13 + slot * 47, r.y + 124, 43, 22), number, count > 0, true,
                    hint + "\nCmd/Ctrl-click to save the selection" + HudShortcut(fieldGroupNames[slot], slot == 9 ? KeyCode.Alpha0 : KeyCode.Alpha1 + slot)))
                {
                    if (Event.current.control || Event.current.command) SetFieldGroup(slot);
                    else { RecallFieldGroup(slot, Event.current.shift); hudDrawerPage = 0; }
                }
            }

            HudHeader(new Rect(r.x + 14, r.y + 152, 212, 22), "IN SELECTION  /  " + hudSelected.Count);
            const int pageSize = 6;
            int pages = Mathf.Max(1, Mathf.CeilToInt(hudSelected.Count / (float)pageSize));
            HudPager(new Rect(r.xMax - 101, r.y + 152, 87, 22), ref hudDrawerPage, pages);
            HudWheel(new Rect(r.x + 8, r.y + 151, r.width - 16, r.height - 157), ref hudDrawerPage, pages);
            for (int i = 0; i < pageSize && hudDrawerPage * pageSize + i < hudSelected.Count; i++)
            {
                Unit unit = hudSelected[hudDrawerPage * pageSize + i];
                Rect item = new Rect(r.x + 13, r.y + 180 + i * 25, r.width - 55, 22);
                PreviewLive(item, unit, "Click to focus. Double-click to isolate this unit.");
                if (HudPress(item, i == 0 && hudDrawerPage == 0, true, null))
                {
                    Focus(unit.Pos);
                    if (Event.current.clickCount > 1)
                    {
                        Selected.Clear();
                        Selected.Add(unit.Id);
                        CancelTool();
                        Sounds?.Play("select", unit.Def);
                    }
                }
                StrategicIcon(new Rect(item.x + 3, item.y, 22, 22), unit.Def, Team(unit.Owner));
                Ink.Label(new Rect(item.x + 29, item.y, 152, 22), HudFit(RoleTitle(unit.Def), 148, 13), 13, hudText, TextAnchor.MiddleLeft, true);
                Ink.Label(new Rect(item.x + 182, item.y, 164, 22), HudFit(unit.Def.Name, 161, 12), 12, hudMute);
                HudBar(new Rect(item.xMax - 85, item.y + 9, 73, 3), HealthBarHP(unit) / Mathf.Max(1, unit.MaxHP), hudTeal);
                if (HudIconButton(new Rect(item.xMax + 4, item.y, 25, 22), HudIcon.X, false, "Remove from selection"))
                    HudRemoveUnit(unit.Id);
            }
        }

        void HudRemoveUnit(int id)
        {
            if (Selected.Remove(id) && Selected.Count == 0) CancelTool();
        }

        void HudSelectCommander()
        {
            if (Local >= 0 && W.Get(W.Players[Local].Commander) == null)
            {
                Toast("Your commander is out of action.");
                return;
            }
            SelectFieldMatch(FieldMatch.Commander);
        }

        string HudShortcut(string name, KeyCode fallback)
        {
            string label = BindingLabel(name, fallback);
            return label == "" ? "" : " • " + label;
        }

        void HudPriorities(Rect r, Unit lead)
        {
            HudPopup(r, "TARGETING PRIORITY");
            for (int i = 0; i < hudPriorities.Length; i++)
            {
                Rect cell = new Rect(r.x + 13, r.y + 41 + i * 28, r.width - 26, 25);
                if (HudActionButton(cell, HudIcon.Capture, hudPriorities[i], i == lead.Priority, true, "Apply to selected units"))
                {
                    HudSetPriority(i);
                    hudDrawer = HudDrawer.None;
                }
                if (DirectKeys)
                    KeyBadge(new Rect(cell.xMax - 41, cell.y + 3, 36, 18), SlotKey(i), i == lead.Priority);
            }
        }

        void HudSetPriority(int priority)
        {
            if (priority >= 0 && priority < hudPriorities.Length) HudSend(ActionKind.Priority, value: priority);
        }

        void HudDemolish(Rect r, Unit lead, bool owned)
        {
            if (!owned) { hudDrawer = HudDrawer.None; return; }
            HudPopup(r, "SELF-DESTRUCT");
            Ink.Label(new Rect(r.x + 13, r.y + 45, r.width - 26, 25),
                hudSelected.Count == 1 ? "Destroy " + lead.Def.Name + "?" : "Destroy " + hudSelected.Count + " selected units?", 14, hudText);
            if (HudPill(new Rect(r.xMax - 207, r.yMax - 36, 91, 25), "Cancel", false, true, "Keep the selection intact"))
                hudDrawer = HudDrawer.None;
            if (HudActionButton(new Rect(r.xMax - 111, r.yMax - 36, 97, 25), HudIcon.X, "Destroy", true, true, "Confirm self-destruct"))
            {
                HudSend(ActionKind.SelfDestruct);
                hudDrawer = HudDrawer.None;
            }
        }

        void HudPopup(Rect r, string title)
        {
            Ink.Box(new Rect(r.x + 3, r.y + 5, r.width, r.height), new Color(0, 0, 0, .44f));
            HudPanel(r);
            Ink.Box(new Rect(r.x, r.y, 55, 2), hudTeal);
            HudHeader(new Rect(r.x + 14, r.y + 7, r.width - 51, 24), title);
            Ink.Box(new Rect(r.x + 13, r.y + 36, r.width - 26, 1), hudRule);
            if (HudIconButton(new Rect(r.xMax - 36, r.y + 7, 23, 22), HudIcon.X, false, "Close panel")) hudDrawer = HudDrawer.None;
        }
    }
}
