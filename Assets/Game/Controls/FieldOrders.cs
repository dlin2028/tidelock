using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public partial class Game
    {
        enum FieldGestureKind { Select, Waypoint, Area, Construction }

        sealed class FieldGesture
        {
            public Camera Camera;
            public FieldGestureKind Kind;
            public Vector2 StartPixel, StartWorld;
            public Unit PressedUnit;
            public Unit WaypointOwner;
            public Order Waypoint;
            public bool Rally;
        }

        static readonly (string Name, KeyCode Key, KeyCode Direct, ActionKind Action)[] fieldTools =
        {
            ("Move order", KeyCode.M, KeyCode.Q, ActionKind.Move),
            ("Attack order", KeyCode.X, KeyCode.D, ActionKind.Attack),
            ("Advance order", KeyCode.F, KeyCode.A, ActionKind.Advance),
            ("Patrol order", KeyCode.P, KeyCode.W, ActionKind.Patrol),
            ("Guard order", KeyCode.G, KeyCode.E, ActionKind.Guard),
            ("Assist order", KeyCode.J, KeyCode.Y, ActionKind.Assist),
            ("Repair order", KeyCode.H, KeyCode.U, ActionKind.Repair),
            ("Reclaim target", KeyCode.Y, KeyCode.I, ActionKind.Reclaim),
            ("Reclaim area", KeyCode.U, KeyCode.V, ActionKind.AreaReclaim),
            ("Capture order", KeyCode.C, KeyCode.H, ActionKind.Capture),
            ("Load transport", KeyCode.L, KeyCode.J, ActionKind.Load),
            ("Unload transport", KeyCode.I, KeyCode.K, ActionKind.Unload),
            ("Fire on ground", KeyCode.T, KeyCode.R, ActionKind.Ground),
            ("Formation move", KeyCode.V, KeyCode.F, ActionKind.Formation),
            ("Synchronize strike", KeyCode.K, KeyCode.T, ActionKind.Coordinate),
            ("Ferry route", KeyCode.None, KeyCode.L, ActionKind.Ferry),
            ("Clear orders", KeyCode.Backspace, KeyCode.S, ActionKind.Stop),
            ("Map ping", KeyCode.N, KeyCode.G, ActionKind.Ping)
        };

        static readonly (string Name, KeyCode Key, Role Role, Branch Branch)[] hotBuildTools =
        {
            ("Hotbuild generator", KeyCode.B, Role.Generator, Branch.None),
            ("Hotbuild extractor", KeyCode.X, Role.Extractor, Branch.None)
        };

        static readonly string[] fieldGroupNames =
        {
            "Control group 1", "Control group 2", "Control group 3", "Control group 4", "Control group 5",
            "Control group 6", "Control group 7", "Control group 8", "Control group 9", "Control group 0"
        };

        static readonly string[] fieldTemplateNames =
        {
            "Template 1", "Template 2", "Template 3", "Template 4", "Template 5", "Template 6"
        };

        readonly int[][] fieldGroups = new int[10][];
        readonly HashSet<int> fieldSelectionSet = new HashSet<int>();
        readonly List<int> fieldIds = new List<int>();
        FieldGesture fieldGesture;
        float fieldLastTap, fieldLastGroupTap;
        int fieldLastUnit, fieldLastGroup = -1;
        ActionKind fieldRally = ActionKind.Move;
        Camera fieldPointerCamera;
        Vector2 fieldPointerPixel;
        bool fieldPointerInWorld;

        bool FieldHasAuthority => Local >= 0 && !Replay && W != null && W.Winner == -1;
        internal bool ShowAllOrders => Application.isFocused && !OrdersBlocked && Shift;
        internal bool ViewerOwns(Unit unit) => unit.Owner >= 0 && (Viewer < 0 || unit.Owner == Viewer);

        float FieldPixelScale(Camera camera) => camera.targetDisplay == 0 || camera.targetDisplay >= Display.displays.Length
            ? Mathf.Max(1, Screen.height) / Mathf.Max(1, Height)
            : Mathf.Max(1, Display.displays[camera.targetDisplay].renderingHeight) / 900f;

        void ResetFieldOrders()
        {
            CancelTool();
            savedOrders.Clear();
            Array.Clear(fieldGroups, 0, fieldGroups.Length);
            fieldLastUnit = 0;
            fieldLastGroup = -1;
            constructionAssignments = false;
            lineCamera = null;
            fieldPointerCamera = null;
            fieldPointerInWorld = false;
        }

        public void Arm(ActionKind kind, Spec blueprint = null)
        {
            if (!FieldHasAuthority) return;
            CancelTool();
            if (kind == ActionKind.Build && blueprint == null) return;
            Tool = kind;
            Blueprint = blueprint;
        }

        public void ArmRally(ActionKind kind)
        {
            if (kind != ActionKind.Move && kind != ActionKind.Patrol && kind != ActionKind.Advance) return;
            Arm(ActionKind.Rally);
            fieldRally = kind;
        }

        public void CancelTool()
        {
            Tool = null;
            Blueprint = null;
            constructionSlot = -1;
            CancelFieldGesture();
        }

        void CancelFieldGesture() => fieldGesture = null;

        public void UpdateControls()
        {
            if (W == null || chartPrimary == null) return;
            for (int i = Selected.Count - 1; i >= 0; i--)
            {
                Unit unit = W.Get(Selected[i]);
                if (unit == null || unit.Carrier != 0 || (!FieldSelectable(unit) && !FieldHasAuthority)
                    || (FieldHasAuthority && unit.Owner != Local))
                    Selected.RemoveAt(i);
            }

            bool active = Application.isFocused && !Menu && !OrdersBlocked;
            ChartCamera hovered = ChartAtPointer(out Vector2 pixel);
            bool worldPointer = WorldPointerAvailable(hovered.Camera, pixel);
            DriveChart(hovered, pixel, worldPointer, active);
            SmoothChart(chartPrimary, Time.unscaledDeltaTime);
            SmoothChart(chartSecondary, Time.unscaledDeltaTime);

            hovered = ChartAtPointer(out pixel);
            fieldPointerCamera = hovered.Camera;
            fieldPointerPixel = pixel;
            fieldPointerInWorld = active && WorldPointerAvailable(hovered.Camera, pixel);
            if (fieldPointerInWorld)
                Cursor = W.Map.Clamp(ChartSurface(hovered.Camera, pixel));

            if (!active)
            {
                lineCamera = null;
                CancelFieldGesture();
                return;
            }

            HandleFieldKeys(new FieldKeys(this, ChartAlt, ChartShift, ChartControl, fieldKeyDown, Input.GetKey(KeyCode.Space)));
            UpdateFieldPointer();
            UpdateConstructionPreview();
        }

        bool WorldPointerAvailable(Camera camera, Vector2 pixel)
        {
            if (!camera.pixelRect.Contains(pixel)) return false;
            if (camera.targetDisplay > 0) return true;
            return !BlockInput && Pointer.y >= FieldTop && Pointer.y < FieldBottom;
        }

        bool FieldSelectable(Unit unit)
        {
            if (unit.Dead || unit.Carrier != 0 || unit.Owner < 0) return false;
            return FieldHasAuthority ? unit.Owner == Local : W.Seen(Viewer, unit) == Visibility.Visible;
        }

        bool FieldInView(Unit unit, Camera camera)
        {
            if (camera == null) return false;
            Vector2 pixel = FieldUnitPixel(unit, camera);
            if (!camera.pixelRect.Contains(pixel)) return false;
            return camera.targetDisplay != 0 || pixel.y >= (Height - FieldBottom) * UiScale && pixel.y < Screen.height - FieldTop * UiScale;
        }

        public void SelectGroup(Role role, bool screenOnly = false)
        {
            if (W != null) SelectFieldUnits(unit => unit.Role == role, screenOnly, false);
        }

        void SelectFieldUnits(Predicate<Unit> predicate, bool screenOnly, bool additive)
        {
            Camera camera = chartPilot?.Camera ?? chartPrimary?.Camera;
            fieldIds.Clear();
            foreach (Unit unit in W.Units)
                if (FieldSelectable(unit) && predicate(unit) && (!screenOnly || FieldInView(unit, camera)))
                    fieldIds.Add(unit.Id);
            if (fieldIds.Count > 0) SelectFieldIds(fieldIds, additive);
        }

        void SelectFieldIds(List<int> ids, bool additive)
        {
            if (!additive) Selected.Clear();
            fieldSelectionSet.Clear();
            foreach (int id in Selected) fieldSelectionSet.Add(id);
            int first = Selected.Count;
            foreach (int id in ids)
                if (fieldSelectionSet.Add(id)) Selected.Add(id);
            CancelTool();
            if (first < Selected.Count) Sounds?.Play("select", W.Get(Selected[first])?.Def);
        }

        enum QuickPick { Commander, Engineer, Factory, Army }

        static readonly (string Name, KeyCode Key)[] quickPickKeys =
        {
            ("Focus commander", KeyCode.BackQuote),
            ("Cycle idle engineers", KeyCode.Z),
            ("Cycle factories", KeyCode.X),
            ("Select army", KeyCode.C)
        };

        string QuickKey(QuickPick pick)
        {
            if (Hot) return HotLabel(pick switch {
                QuickPick.Commander=>"Commander", QuickPick.Engineer=>"Cycle engineers",
                QuickPick.Factory=>"Cycle factories", _=>"Select army" });
            var binding = quickPickKeys[(int)pick];
            return BindingLabel(binding.Name, binding.Key);
        }

        void UpdateQuickSelection(FieldKeys keys)
        {
            if (keys.Control || keys.Alt) return;
            for (int i = 0; i < quickPickKeys.Length; i++)
            {
                var binding = quickPickKeys[i];
                if (keys.Pressed(binding.Name, binding.Key)) QuickSelect((QuickPick)i, keys.Shift);
            }
        }

        void QuickSelect(QuickPick pick, bool shift)
        {
            if (!DirectKeys || !FieldHasAuthority || OrdersBlocked || Menu || panel >= 0 || chatOpen) return;
            fieldIds.Clear();
            switch (pick)
            {
                case QuickPick.Commander:
                    Unit commander = W.Get(W.Players[Local].Commander);
                    if (commander != null && FieldSelectable(commander)) fieldIds.Add(commander.Id);
                    break;
                case QuickPick.Engineer:
                    foreach (Unit u in W.Units)
                        if (u.Role == Role.Engineer && FieldSelectable(u) && FieldIdle(u)) fieldIds.Add(u.Id);
                    if (!shift && fieldIds.Count > 1)
                    {
                        int current = Selected.Count == 1 ? fieldIds.IndexOf(Selected[0]) : -1;
                        int next = fieldIds[(current + 1) % fieldIds.Count];
                        fieldIds.Clear();
                        fieldIds.Add(next);
                    }
                    break;
                case QuickPick.Factory:
                    if (shift)
                    {
                        foreach (Unit u in W.Units)
                            if (u.Def.Factory != Branch.None && FieldSelectable(u) && FieldIdle(u)) fieldIds.Add(u.Id);
                    }
                    else CollectNextFactories();
                    break;
                case QuickPick.Army:
                    Camera camera = chartPilot?.Camera ?? chartPrimary?.Camera;
                    int front = -1;
                    foreach (Unit u in W.Units)
                    {
                        if (!u.Ready || !FieldSelectable(u) || u.Def.Building || u.Def.Builder || u.Def.Guns.Length == 0 ||
                            u.Role == Role.Commander || u.Role == Role.Transport || u.Def.Capacity > 0) continue;
                        if (shift && !FieldInView(u, camera)) continue;
                        if (front < 0 && u.Def.Factory == Branch.None) front = fieldIds.Count;
                        fieldIds.Add(u.Id);
                    }
                    if (front > 0) (fieldIds[0], fieldIds[front]) = (fieldIds[front], fieldIds[0]);
                    break;
            }

            if (fieldIds.Count == 0)
            {
                Toast(pick switch
                {
                    QuickPick.Commander => "Commander unavailable",
                    QuickPick.Engineer => "No idle engineers",
                    QuickPick.Factory => shift ? "No idle factories" : "No factories ready",
                    _ => shift ? "No combat units in view" : "No combat units ready"
                });
                return;
            }
            SelectFieldIds(fieldIds, false);
            Unit lead = SyncDeckSelection();
            OpenDeckTab(pick == QuickPick.Army && lead.Def.Factory != Branch.None ? HudTab.Orders : HudTab.Basics);
            if (pick == QuickPick.Commander || pick == QuickPick.Engineer && !shift) Focus(lead.Pos);
        }

        static readonly Branch[] factoryCycle = { Branch.Land, Branch.Air, Branch.Naval };

        void CollectNextFactories()
        {
            int current = Array.IndexOf(factoryCycle, Lead?.Def.Factory ?? Branch.None);
            int first = int.MaxValue, tier = 0, front = 0;
            foreach (Unit u in W.Units)
            {
                if (u.Def.Factory == Branch.None || !u.CanPlan || !FieldSelectable(u)) continue;
                int rank = Array.IndexOf(factoryCycle, u.Def.Factory);
                if (rank <= current) rank += factoryCycle.Length;
                if (rank > first) continue;
                if (rank < first)
                {
                    fieldIds.Clear();
                    first = rank;
                    tier = 0;
                    front = 0;
                }
                if (u.Def.Tier > tier)
                {
                    tier = u.Def.Tier;
                    front = fieldIds.Count;
                }
                fieldIds.Add(u.Id);
            }
            if (front > 0) (fieldIds[0], fieldIds[front]) = (fieldIds[front], fieldIds[0]);
        }

        void UpdateSelectionHotkeys(FieldKeys keys)
        {
            if (keys.Control && keys.Shift)
                for (int slot = 0; slot < fieldTemplateNames.Length; slot++)
                    if (keys.Pressed(fieldTemplateNames[slot], KeyCode.Alpha1 + slot)) return;
            for (int i = 0; i < fieldGroups.Length; i++)
            {
                KeyCode fallback = i == 9 ? KeyCode.Alpha0 : KeyCode.Alpha1 + i;
                if (!keys.Pressed(fieldGroupNames[i], fallback) || (Hot && i < 2 && !keys.Control ? !keys.Alt : keys.Alt))
                    continue;
                if (keys.Control) SetFieldGroup(i);
                else RecallFieldGroup(i, keys.Shift);
            }

            bool screenOnly = keys.Shift;
            if (keys.Pressed("Select idle engineers", KeyCode.F2)) SelectFieldMatch(FieldMatch.IdleEngineer, screenOnly);
            if (keys.Pressed("Select idle factories", KeyCode.F3)) SelectFieldMatch(FieldMatch.IdleFactory, screenOnly);
            if (keys.Pressed("Select commander", KeyCode.F4)) SelectFieldMatch(FieldMatch.Commander, screenOnly);
            if (Hot && FieldHasAuthority)
            {
                if (keys.Down(KeyCode.F9)) SelectFieldMatch(FieldMatch.Mobile, screenOnly);
                return;
            }
            if (keys.Pressed("Select matching blueprint", KeyCode.F5)) SelectFieldMatch(FieldMatch.Blueprint, screenOnly);
            if (keys.Pressed("Select matching tech tier", KeyCode.F6)) SelectFieldMatch(FieldMatch.Tier, screenOnly);
            if (keys.Pressed("Select matching category", KeyCode.F7)) SelectFieldMatch(FieldMatch.Category, screenOnly);
            if (keys.Pressed("Cycle selected categories", KeyCode.F8)) CycleFieldCategory();
            if (keys.Pressed("Select all mobile units", KeyCode.F9)) SelectFieldMatch(FieldMatch.Mobile, screenOnly);
        }

        void SetFieldGroup(int slot)
        {
            fieldGroups[slot] = Selected.Count == 0 ? null : Selected.ToArray();
            Toast(fieldGroups[slot] == null ? "Group " + ((slot + 1) % 10) + " cleared" :
                "Group " + ((slot + 1) % 10) + " · " + Selected.Count + " units");
        }

        void RecallFieldGroup(int slot, bool additive)
        {
            if (fieldGroups[slot] == null) return;
            fieldIds.Clear();
            Vector2 midpoint = Vector2.zero;
            foreach (int id in fieldGroups[slot])
            {
                Unit unit = W.Get(id);
                if (unit == null || !FieldSelectable(unit)) continue;
                fieldIds.Add(id);
                midpoint += unit.Pos;
            }
            if (fieldIds.Count == 0) return;
            SelectFieldIds(fieldIds, additive);
            if (DirectKeys && FieldHasAuthority) OpenDeckTab(HudTab.Basics);
            float now = Time.unscaledTime;
            if (slot == fieldLastGroup && now - fieldLastGroupTap < .37f) Focus(midpoint / fieldIds.Count);
            fieldLastGroup = slot;
            fieldLastGroupTap = now;
        }

        enum FieldMatch { All, Mobile, Commander, IdleEngineer, IdleFactory, Blueprint, Tier, Category }

        void SelectFieldMatch(FieldMatch match, bool screenOnly = false)
        {
            Unit lead = Lead;
            bool usesLead = match == FieldMatch.Blueprint || match == FieldMatch.Tier || match == FieldMatch.Category;
            if (usesLead && lead == null) return;
            if (match == FieldMatch.Commander)
            {
                int seat = Local >= 0 ? Local : Viewer;
                if (seat < 0) { SelectGroup(Role.Commander, screenOnly); return; }
                Unit commander = W.Get(W.Players[seat].Commander);
                if (commander == null || !FieldSelectable(commander)) return;
                fieldIds.Clear();
                fieldIds.Add(commander.Id);
                SelectFieldIds(fieldIds, false);
                Focus(commander.Pos);
                return;
            }
            SelectFieldUnits(u => (!usesLead || u.Owner == lead.Owner) && Matches(u), screenOnly, false);

            bool Matches(Unit u)
            {
                return match switch
                {
                    FieldMatch.Mobile => !u.Def.Building,
                    FieldMatch.IdleEngineer => u.Role == Role.Engineer && FieldIdle(u),
                    FieldMatch.IdleFactory => u.Def.Factory != Branch.None && FieldIdle(u),
                    FieldMatch.Blueprint => u.Def.Id == lead.Def.Id,
                    FieldMatch.Tier => u.Def.Tier == lead.Def.Tier,
                    FieldMatch.Category => FieldCategory(u) == FieldCategory(lead),
                    _ => true
                };
            }
        }

        static bool FieldIdle(Unit unit) => unit.Ready && !unit.Paused && !unit.Off && unit.Orders.Count == 0 &&
            unit.Queue.Count == 0 && string.IsNullOrEmpty(unit.Upgrade) && unit.Enhancing == Enhancement.None;

        void CycleFieldCategory()
        {
            Unit lead = Lead;
            if (lead == null) return;
            int category = FieldCategory(lead), first = int.MaxValue, next = int.MaxValue;
            foreach (int id in Selected)
            {
                Unit unit = W.Get(id);
                if (unit == null || !FieldSelectable(unit)) continue;
                int current = FieldCategory(unit);
                first = Mathf.Min(first, current);
                if (current > category) next = Mathf.Min(next, current);
            }

            int target = next == int.MaxValue ? first : next;
            if (target == category) return;
            fieldIds.Clear();
            foreach (int id in Selected)
            {
                Unit unit = W.Get(id);
                if (unit != null && FieldSelectable(unit) && FieldCategory(unit) == target) fieldIds.Add(id);
            }
            if (fieldIds.Count == 0) return;
            fieldSelectionSet.Clear();
            foreach (int id in fieldIds) fieldSelectionSet.Add(id);
            Selected.RemoveAll(fieldSelectionSet.Contains);
            Selected.InsertRange(0, fieldIds);
            Sounds?.Play("select", Lead?.Def);
        }

        static int FieldCategory(Unit unit)
        {
            if (unit.Def.Builder) return 0;
            if (unit.Def.Factory != Branch.None) return 1;
            if (unit.Def.Building) return unit.Def.Guns.Length == 0 ? 2 : 3;
            return 4 + (int)unit.Layer;
        }

        void UpdateOrderHotkeys(FieldKeys keys)
        {
            if (PickPriority(keys)) return;
            if (Tool == ActionKind.Build && constructionSlot >= 0 && !keys.Alt && !keys.Control && keys.Pressed("Rotate template", KeyCode.R))
            {
                RotateTemplate();
                return;
            }
            UpdateDeckHotkeys(keys);
            if (keys.Pressed("Distribute engineers", KeyCode.Semicolon) && !keys.Alt && !keys.Control) Distribute();
            for (int i = 0; i < fieldTemplateNames.Length; i++)
            {
                if (!keys.Pressed(fieldTemplateNames[i], KeyCode.Alpha1 + i) || !keys.Shift) continue;
                if (keys.Alt) ChooseTemplate(i);
                else if (keys.Control) SaveTemplate(i);
            }

            if (!keys.Control)
            {
                foreach (var entry in fieldTools)
                {
                    if (Hot && hotOrders.ContainsKey(entry.Action)) continue;
                    KeyCode key = DirectKeys ? entry.Direct : entry.Key;
                    if (key == KeyCode.None || !keys.Pressed(entry.Name, key)) continue;
                    if (DirectKeys)
                    {
                        var selected = SyncDeckSelection();
                        if (keys.Alt != OrderNeedsAlt(entry.Action, selected)) continue;
                        if (!new OrderOptions(hudSelected, Local).Allows(entry.Action)) continue;
                        if (entry.Action == ActionKind.AreaReclaim && selected?.Def.Builder != true) continue;
                    }
                    else if (keys.Alt) continue;
                    if (Selected.Count == 0 && entry.Action != ActionKind.Ping) continue;
                    if (entry.Action == ActionKind.Stop)
                    {
                        CancelTool();
                        Send(new Command { Kind = ActionKind.Stop, Ids = Selected.ToArray() });
                    }
                    else if (entry.Action == ActionKind.Ping && keys.Shift && fieldPointerInWorld)
                    {
                        CancelTool();
                        OpenChat(Cursor);
                        return;
                    }
                    else Arm(entry.Action);
                }
            }

            if (!Hot) foreach (var entry in hotBuildTools)
                if (keys.Pressed(entry.Name, entry.Key) && keys.Alt && !keys.Control) ArmHotBuild(entry.Role, entry.Branch);

            if (keys.Pressed("Toggle weapon ranges", KeyCode.F10)) Ranges = !Ranges;
            if (keys.Pressed("Toggle intelligence ranges", KeyCode.F11)) Sensors = !Sensors;
            if (keys.Pressed("Toggle salvage labels", KeyCode.F12)) Salvage = !Salvage;
        }

        void ArmHotBuild(Role role, Branch branch = Branch.None)
        {
            foreach (int id in Selected)
            {
                Unit builder = W.Get(id);
                if (builder == null || !builder.Def.Builder || builder.Owner != Local) continue;
                Spec spec = W.Find(builder.Def.Faction, role, 1, branch);
                if (spec == null || !W.CanMake(builder, spec)) continue;
                Arm(ActionKind.Build, spec);
                return;
            }

            Toast("Select a builder with the required technology");
        }

        void UpdateFieldPointer()
        {
            if (Input.GetMouseButtonDown(1) && fieldPointerInWorld)
            {
                if (Tool.HasValue) CancelTool();
                else if (FieldHasAuthority && Selected.Count > 0)
                {
                    var waypoint = ChartShift ? PickWaypoint(true) : null;
                    if (waypoint != null) EditFieldOrder(waypoint, true);
                    else if (ChartControl && BuildContextDeposit(ChartShift)) return;
                    else if (!BeginLine()) IssueContextOrder();
                }
            }

            UpdateLine();
            UpdateLeftButton(Input.GetMouseButtonDown(0), Input.GetMouseButtonUp(0), Input.GetMouseButton(0));
        }

        void UpdateLeftButton(bool pressed, bool released, bool held)
        {
            if (released && held) EndFieldGesture();
            if (pressed && fieldPointerInWorld && !Input.GetMouseButton(2)) BeginFieldGesture();
            if (released && !held) EndFieldGesture();
            else if (!held) CancelFieldGesture();
        }

        void EndFieldGesture()
        {
            FieldGesture gesture = fieldGesture;
            fieldGesture = null;
            if (gesture != null && fieldPointerInWorld && fieldPointerCamera == gesture.Camera) FinishFieldGesture(gesture);
        }

        void BeginFieldGesture()
        {
            if (FieldHasAuthority && Tool.HasValue)
            {
                if (Tool is ActionKind.Build or ActionKind.AreaReclaim or ActionKind.Ground)
                    fieldGesture = NewFieldGesture(Tool == ActionKind.Build ? FieldGestureKind.Construction : FieldGestureKind.Area);
                else IssueArmedOrder(Tool.Value);
                return;
            }

            fieldGesture = ChartShift && FieldHasAuthority ? PickWaypoint(false) : null;
            if (fieldGesture != null) return;
            fieldGesture = NewFieldGesture(FieldGestureKind.Select);
            fieldGesture.PressedUnit = PickFieldUnit(true);
        }

        FieldGesture NewFieldGesture(FieldGestureKind kind) => new FieldGesture
        {
            Camera = fieldPointerCamera,
            Kind = kind,
            StartPixel = fieldPointerPixel,
            StartWorld = Cursor
        };

        void FinishFieldGesture(FieldGesture gesture)
        {
            switch (gesture.Kind)
            {
                case FieldGestureKind.Select:
                    if (FieldDragged(gesture)) BoxSelect(gesture);
                    else TapSelect(gesture.PressedUnit);
                    break;
                case FieldGestureKind.Waypoint:
                    if (FieldDragged(gesture)) EditFieldOrder(gesture, false);
                    break;
                case FieldGestureKind.Area:
                    if (Tool == ActionKind.Ground)
                        SendFieldOrder(ActionKind.Ground, gesture.StartWorld, null, FieldDragged(gesture) ? FieldAreaRadius(gesture) : 0);
                    else if (Tool == ActionKind.AreaReclaim)
                        SendFieldOrder(ActionKind.AreaReclaim, gesture.StartWorld, null, FieldAreaRadius(gesture));
                    if (!ChartShift) CancelTool();
                    break;
                case FieldGestureKind.Construction:
                    PlaceConstruction(gesture);
                    break;
            }
        }

        bool FieldDragged(FieldGesture gesture)
        {
            float threshold = (gesture.PressedUnit != null ? 9 : 5) * FieldPixelScale(gesture.Camera);
            return (fieldPointerPixel - gesture.StartPixel).sqrMagnitude >= threshold * threshold;
        }

        int FieldAreaRadius(FieldGesture gesture)
        {
            return FieldDragged(gesture) ? Mathf.Clamp(Mathf.RoundToInt((Cursor - gesture.StartWorld).magnitude), 3, 250) : 25;
        }

        static Rect FieldDragRect(Vector2 a, Vector2 b)
        {
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        Vector3 FieldUnitPixel(Unit unit, Camera camera)
        {
            if (unit.Ruin != null) return FieldPixel(camera, unit.Ruin.Marker);
            Vector2 p = Vector2.LerpUnclamped(unit.Prev, unit.Pos, Alpha);
            float y = Mathf.Lerp(unit.PrevHeight, unit.Y, Alpha);
            float lift = unit.Role == Role.Commander && !camera.orthographic ? unit.Def.Radius : .45f;
            return FieldPixel(camera, new Vector3(p.x, y + lift, p.y));
        }

        static Vector3 FieldPixel(Camera camera, Vector3 position)
        {
            Vector3 p = camera.WorldToScreenPoint(position);
            return p.z > 0 ? p : new Vector3(-100000, -100000, p.z);
        }

        Unit PickFieldUnit(bool selecting)
        {
            Unit nearest = null;
            Camera camera = fieldPointerCamera;
            bool pickModels = selecting && fleet != null && Detail(camera) > .35f;
            Ray ray = pickModels ? camera.ScreenPointToRay(fieldPointerPixel) : default;
            Unit modelHit = null;
            float modelDistance = float.PositiveInfinity;
            float pixelScale = FieldPixelScale(camera);
            // Give selection a five-pixel margin without snapping ground orders to nearby units.
            float padding = selecting ? 5 * pixelScale : 0;
            bool perspective = !camera.orthographic;
            float worldScale = camera.pixelRect.height * .5f * camera.projectionMatrix.m11;
            float wreckAspect = Mathf.Clamp(Mathf.Abs(camera.transform.forward.y) + .14f, .55f, 1);
            float bestScore = float.PositiveInfinity;
            foreach (Unit unit in W.Units)
            {
                if (unit.Dead || unit.Carrier != 0) continue;
                if (selecting && !FieldSelectable(unit)) continue;
                var seen = W.Seen(Viewer, unit);
                if (seen < Visibility.Visible && (selecting || seen < Visibility.Unknown)) continue;
                if (seen == Visibility.Visible && unit.Def.Debris && camera.orthographicSize > 105
                    && !Salvage && Tool != ActionKind.Reclaim) continue;

                Vector3 projected = seen == Visibility.Visible
                    ? FieldUnitPixel(unit, camera)
                    : FieldPixel(camera, FieldWaypointWorld(unit.Pos) + Vector3.up * .2f);
                Vector2 point = projected;
                if (projected.z < camera.nearClipPlane || (selecting && projected.z > camera.farClipPlane)) continue;
                float pixelsPerUnit = worldScale / (perspective ? projected.z : 1);
                bool nearModel = false;
                if (pickModels && fleet.HitModel(unit, Alpha, ray, padding / pixelsPerUnit, out float distance, out nearModel)
                    && distance < modelDistance)
                {
                    modelDistance = distance;
                    modelHit = unit;
                }
                if (modelHit != null || !camera.pixelRect.Contains(point)) continue;
                float radius = (unit.Role == Role.Commander && seen == Visibility.Visible ? 14 : 11) * pixelScale;
                Vector2 offset = point - fieldPointerPixel;
                if (seen == Visibility.Visible && camera.orthographicSize < 120)
                {
                    float reach = unit.Ruin?.Reach ?? unit.Def.Radius;
                    float min = (unit.Def.Debris ? 7 : 11) * pixelScale;
                    radius = Mathf.Max(min, reach * pixelsPerUnit);
                    if (unit.Ruin != null) offset.y *= radius / Mathf.Max(min, radius * wreckAspect);
                }
                // Rank by the original radius so a near miss cannot steal an existing hit.
                float distanceSquared = offset.sqrMagnitude;
                if (!nearModel && distanceSquared >= (radius + padding) * (radius + padding)) continue;
                float score = distanceSquared / (radius * radius);
                if (unit.Def.Debris && Tool != ActionKind.Reclaim) score += 1;
                if (score >= bestScore) continue;
                nearest = unit;
                bestScore = score;
            }

            return modelHit ?? nearest;
        }

        bool PickFalseContact(out Vector2 position)
        {
            position = Cursor;
            if (!W.Config.Fog) return false;
            float radius = 11 * FieldPixelScale(fieldPointerCamera), best = radius * radius;
            bool found = false;
            foreach (Contact contact in W.Contacts(Viewer))
            {
                if (contact.Def != null) continue;
                Vector2 pixel = FieldPixel(fieldPointerCamera, FieldWaypointWorld(contact.Pos) + Vector3.up * .2f);
                float distance = (fieldPointerPixel - pixel).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                position = contact.Pos;
                found = true;
            }

            return found;
        }

        void TapSelect(Unit unit)
        {
            // Follow the unit pressed even if it moved away before the button came up.
            if (unit == null || !FieldSelectable(unit) || W.Get(unit.Id) != unit) unit = PickFieldUnit(true);
            if (unit == null)
            {
                if (!ChartShift) Selected.Clear();
                fieldLastUnit = 0;
                return;
            }

            float now = Time.unscaledTime;
            bool twice = now - fieldLastTap < .32f && fieldLastUnit == unit.Id && !ChartShift;
            fieldLastTap = now;
            fieldLastUnit = unit.Id;
            if (twice)
            {
                SelectFieldUnits(other => other.Def.Id == unit.Def.Id && other.Owner == unit.Owner, true, false);
                return;
            }

            fieldIds.Clear();
            fieldIds.Add(unit.Id);
            if (ChartShift && Selected.Remove(unit.Id))
            {
                Click();
                return;
            }

            SelectFieldIds(fieldIds, ChartShift);
        }

        void BoxSelect(FieldGesture gesture)
        {
            var rect = FieldDragRect(gesture.StartPixel, fieldPointerPixel);
            fieldIds.Clear();
            bool includeAll = ChartAlt;
            int bestPriority = 0;
            foreach (Unit unit in W.Units)
            {
                if (!FieldSelectable(unit) || !rect.Contains(FieldUnitPixel(unit, gesture.Camera))) continue;
                int priority = includeAll ? 0 : BoxPriority(unit);
                if (priority < bestPriority) continue;
                if (priority > bestPriority)
                {
                    fieldIds.Clear();
                    bestPriority = priority;
                }
                fieldIds.Add(unit.Id);
            }

            SelectFieldIds(fieldIds, ChartShift);
        }

        static int BoxPriority(Unit unit)
        {
            if (unit.Def.Building) return 0;
            if (unit.Role == Role.Commander) return 2;
            if (unit.Role is Role.Engineer or Role.Transport) return 1;
            return unit.Def.Guns.Length > 0 ? 2 : 1;
        }

        void IssueArmedOrder(ActionKind action)
        {
            Unit target = null;
            Vector2 position = Cursor;
            int value = 0;
            switch (action)
            {
                case ActionKind.Build:
                    return;
                case ActionKind.Rally:
                    value = (int)fieldRally;
                    break;
                case ActionKind.Spawn:
                    if (W.Players[hudSpawnOwner].Count >= W.Config.Cap)
                    {
                        Toast(hudSpawnOwner == Local ? "Unit cap reached" : "Enemy unit cap reached");
                        return;
                    }
                    if (hudSpawnOwner != Local)
                    {
                        value = hudSpawnOwner + 1;
                        if (!W.Lit(Local, position)) Toast("Fog of war may hide enemies here");
                    }
                    break;
                case ActionKind.Attack:
                case ActionKind.Coordinate:
                    target = PickFieldUnit(false);
                    if (target != null && (target.Owner < 0 || W.Allies(Local, target.Owner))) target = null;
                    if (target == null && PickFalseContact(out Vector2 echo)) position = echo;
                    if (target == null && action == ActionKind.Attack) action = ActionKind.Ground;
                    break;
                case ActionKind.Reclaim:
                case ActionKind.Overcharge:
                case ActionKind.Missile:
                    target = PickFieldUnit(false);
                    if (target == null && (action == ActionKind.Reclaim || action == ActionKind.Overcharge))
                    {
                        Toast("Choose a unit or structure");
                        return;
                    }

                    break;
                case ActionKind.Capture:
                case ActionKind.Repair:
                case ActionKind.Assist:
                case ActionKind.Guard:
                case ActionKind.Load:
                    target = PickFieldUnit(false);
                    bool allied = target != null && target.Owner >= 0 && W.Allies(Local, target.Owner);
                    if (target == null || (action == ActionKind.Capture ? allied || target.Owner < 0 : !allied)
                        || (action == ActionKind.Load && target.Def.Capacity <= 0 && !HasSelectedTransport()))
                    {
                        Toast(action == ActionKind.Capture ? "Choose a hostile unit" : "Choose an allied unit");
                        return;
                    }

                    break;
            }

            SendFieldOrder(action, position, target, value);
            if (!ChartShift) CancelTool();
        }

        internal bool HasSelectedBuilder()
        {
            if (!FieldHasAuthority) return false;
            foreach (int id in Selected)
            {
                Unit unit = W.Get(id);
                if (unit != null && unit.Owner == Local && unit.Ready && unit.Def.Builder) return true;
            }
            return false;
        }

        bool HasSelectedTransport()
        {
            foreach (int id in Selected)
            {
                Unit unit = W.Get(id);
                if (unit != null && unit.Def.Capacity > 0) return true;
            }

            return false;
        }

        void IssueContextOrder()
        {
            Unit target = PickFieldUnit(false);
            if (target == null || Selected.Contains(target.Id))
            {
                if (target == null && PickFalseContact(out Vector2 echo)) SendFieldOrder(ActionKind.Ground, echo);
                else SendFieldOrder(ActionKind.Move, Cursor);
                return;
            }

            bool builders = false, factories = false;
            foreach (int id in Selected)
            {
                Unit selected = W.Get(id);
                if (selected == null) continue;
                builders |= selected.Def.Builder;
                factories |= selected.Def.Factory != Branch.None;
            }

            if (target.Def.Debris)
            {
                if (builders) SendFieldOrder(ActionKind.Reclaim, Cursor, target);
                else SendFieldOrder(ActionKind.Move, Cursor);
                return;
            }

            if (!W.Allies(Local, target.Owner))
            {
                SendFieldOrder(ActionKind.Attack, Cursor, target);
                return;
            }

            if (target.Def.Capacity > 0) SendFieldOrder(ActionKind.Load, Cursor, target);
            else if (builders && target.Progress < 1) SendFieldOrder(ActionKind.Repair, Cursor, target);
            else if ((builders && target.Def.Building && !string.IsNullOrEmpty(target.Upgrade)) ||
                     ((builders || factories) && (target.Def.Factory != Branch.None || target.Def.Builder)))
                SendFieldOrder(ActionKind.Assist, Cursor, target);
            else if (builders && target.HP < target.MaxHP) SendFieldOrder(ActionKind.Repair, Cursor, target);
            else SendFieldOrder(ActionKind.Guard, Cursor, target);
        }

        void SendFieldOrder(ActionKind action, Vector2 position, Unit target = null, int value = 0)
        {
            if (!FieldHasAuthority) return;
            fieldIds.Clear();
            foreach (int id in Selected)
            {
                Unit unit = W.Get(id);
                if (unit == null || unit.Owner != Local || !unit.CanPlan || unit == target) continue;
                if (action == ActionKind.Rally && unit.Def.Factory == Branch.None) continue;
                if ((action == ActionKind.Reclaim || action == ActionKind.AreaReclaim
                    || action == ActionKind.Repair || action == ActionKind.Capture) && !unit.Def.Builder) continue;
                if (action == ActionKind.Assist && !unit.Def.Builder && unit.Def.Factory == Branch.None) continue;
                if ((action == ActionKind.Unload || action == ActionKind.Ferry) && unit.Def.Capacity <= 0) continue;
                if (action == ActionKind.Load && unit.Def.Building && unit.Def.Capacity <= 0) continue;
                fieldIds.Add(id);
            }

            if (fieldIds.Count == 0 && action != ActionKind.Ping && action != ActionKind.Spawn)
            {
                Toast("No selected unit can carry out this order");
                return;
            }

            Send(new Command
            {
                Kind = action,
                Ids = fieldIds.ToArray(),
                Pos = position,
                Target = target?.Id ?? 0,
                Text = action == ActionKind.Ping ? "Attention" : Blueprint?.Id ?? "",
                Append = ChartShift,
                Value = value
            });
        }

        FieldGesture PickWaypoint(bool deleting)
        {
            FieldGesture result = null;
            float hit = 11 * FieldPixelScale(fieldPointerCamera);
            float nearest = hit * hit;
            foreach (int id in Selected)
            {
                Unit unit = W.Get(id);
                if (unit == null || unit.Owner != Local) continue;
                for (int list = 0; list <= 1; list++)
                {
                    bool rally = list == 1;
                    List<Order> queue = rally ? unit.Rally : unit.Orders;
                    foreach (Order node in queue)
                    {
                        if (node.Target != 0 && node.Kind != ActionKind.AreaReclaim && !deleting) continue;
                        Vector2 point = FieldWaypointPosition(node);
                        Vector2 pixel = FieldPixel(fieldPointerCamera, FieldWaypointWorld(point));
                        float distance = (fieldPointerPixel - pixel).sqrMagnitude;
                        if (distance >= nearest) continue;
                        nearest = distance;
                        result = NewFieldGesture(FieldGestureKind.Waypoint);
                        result.WaypointOwner = unit;
                        result.Waypoint = node;
                        result.Rally = rally;
                    }
                }
            }

            return result;
        }

        Vector3 FieldWaypointWorld(Vector2 point)
        {
            return new Vector3(point.x, Mathf.Max(0, W.Map.Height(point)) + .55f, point.y);
        }

        Vector2 FieldWaypointPosition(Order node)
        {
            if (node.Kind == ActionKind.AreaReclaim) return node.Pos;
            Unit target = W.Get(node.Target);
            return target != null && W.Seen(Viewer, target) == Visibility.Visible ? target.Pos : node.Pos;
        }

        void EditFieldOrder(FieldGesture gesture, bool deleting)
        {
            Unit unit = gesture.WaypointOwner;
            Order waypoint = gesture.Waypoint;
            if (unit == null || unit.Dead || unit.Owner != Local || waypoint == null) return;
            List<Order> queue = gesture.Rally ? unit.Rally : unit.Orders;
            int index = queue.IndexOf(waypoint);
            if (index < 0) return;
            Vector2 point = Cursor;
            if (!deleting && waypoint.Kind == ActionKind.Build && W.Specs.TryGetValue(waypoint.Text, out Spec spec))
            {
                point = W.Snap(spec, point);
                PlacementIssue issue = W.PlacementIssueAt(spec, point);
                if (issue != PlacementIssue.None)
                {
                    Toast(PlacementMessage(issue));
                    return;
                }
            }

            Send(new Command
            {
                Kind = deleting ? ActionKind.Delete : ActionKind.Edit,
                Ids = new[] { unit.Id },
                Value = gesture.Rally ? -1 - index : index,
                Target = waypoint.Stamp,
                Pos = point
            });
        }
    }
}
