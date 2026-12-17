using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public partial class Game
    {
        readonly struct LayoutPiece
        {
            public readonly string Id;
            public readonly Vector2 Offset;

            public LayoutPiece(string id, Vector2 offset) { Id = id; Offset = offset; }
        }

        sealed class BuildLayout
        {
            public readonly List<LayoutPiece> Pieces = new List<LayoutPiece>();
            public int QuarterTurns;
        }

        readonly struct ConstructionSite
        {
            public readonly Spec Spec;
            public readonly Vector2 Position;
            public readonly PlacementIssue Issue;
            public readonly int BlockedCells;
            public bool Valid => Issue == PlacementIssue.None;

            public ConstructionSite(Spec spec, Vector2 position, PlacementIssue issue = PlacementIssue.None, int blockedCells = 0)
            {
                Spec = spec;
                Position = position;
                Issue = issue;
                BlockedCells = blockedCells;
            }
        }

        readonly BuildLayout[] constructionLayouts = new BuildLayout[6];
        readonly List<ConstructionSite> constructionSites = new List<ConstructionSite>();
        readonly List<(float Along, Vector2 Point)> constructionDeposits = new List<(float, Vector2)>();
        readonly List<Unit> constructionBuilders = new List<Unit>();
        readonly List<Unit> constructionProjects = new List<Unit>();
        readonly Dictionary<int, float> constructionWorkloads = new Dictionary<int, float>();
        readonly HashSet<Vector2> constructionTileSet = new HashSet<Vector2>();
        readonly HashSet<int> constructionAssigned = new HashSet<int>();
        readonly List<int> constructionClean = new List<int>();
        readonly List<int> constructionAppend = new List<int>();
        readonly Unit constructionDonorProbe = new Unit();
        const int ConstructionLimit = 96;
        int constructionSlot = -1, constructionPreviewTick = -1;
        bool constructionAssignments;
        Vector2 constructionPreviewEnd, constructionPreviewStart;
        Spec constructionPreviewSpec;
        BuildLayout constructionPreviewLayout;
        bool constructionPreviewDragging, constructionPreviewAligned;
        int constructionPreviewTurn, constructionPreviewSelection;

        public bool HasTemplate(int slot) => slot >= 0 && slot < constructionLayouts.Length && constructionLayouts[slot] != null;

        public void SaveTemplate(int slot)
        {
            if (!FieldHasAuthority || W == null || slot < 0 || slot >= constructionLayouts.Length) return;
            var layout = new BuildLayout();
            Vector2 origin = Vector2.zero;
            constructionTileSet.Clear();
            foreach (int id in Selected)
            {
                Unit unit = W.Get(id);
                if (unit == null || unit.Owner != Local) continue;
                if (unit.Def.Building && unit.Def.MadeAt == Branch.None) Record(unit.Def, unit.Pos);
                if (!unit.Def.Builder) continue;
                foreach (Order order in unit.Orders)
                    if (order.Kind == ActionKind.Build && W.Specs.TryGetValue(order.Text, out Spec spec) && spec.Building)
                        Record(spec, order.Pos);
            }

            if (layout.Pieces.Count == 0)
            {
                Toast("Select structures or builders with queued construction");
                return;
            }

            constructionLayouts[slot] = layout;
            constructionPreviewTick = -1;
            Toast("Template " + (slot + 1) + " saved · " + layout.Pieces.Count + " structures");
            return;

            void Record(Spec spec, Vector2 position)
            {
                if (layout.Pieces.Count >= 48 || !constructionTileSet.Add(position)) return;
                if (layout.Pieces.Count == 0) origin = position;
                layout.Pieces.Add(new LayoutPiece(spec.Id, position - origin));
            }
        }

        public void ChooseTemplate(int slot)
        {
            if (!FieldHasAuthority || !HasTemplate(slot)) return;
            if (CollectConstructionBuilders() == 0)
            {
                Toast("Select a builder to position this template");
                return;
            }

            CancelTool();
            constructionSlot = slot;
            Tool = ActionKind.Build;
            constructionPreviewTick = -1;
        }

        public void RotateTemplate()
        {
            if (!FieldHasAuthority || Tool != ActionKind.Build || !HasTemplate(constructionSlot)) return;
            BuildLayout layout = constructionLayouts[constructionSlot];
            layout.QuarterTurns = (layout.QuarterTurns + 1) % 4;
            constructionPreviewTick = -1;
        }

        public void Distribute()
        {
            if (!FieldHasAuthority || W == null) return;
            if (CollectConstructionBuilders() == 0)
            {
                Toast("Select engineers to spread work");
                return;
            }

            if (Tool == ActionKind.Build)
            {
                constructionAssignments = !constructionAssignments;
                Toast(constructionAssignments ? "Placement spreads jobs across selected builders" : "Builders work together on each placement");
                return;
            }

            constructionProjects.Clear();
            constructionWorkloads.Clear();
            foreach (Unit unit in W.Units)
            {
                if (unit.Dead || unit.Carrier != 0 || unit.Owner < 0 || !W.Allies(Local, unit.Owner)
                    || Selected.Contains(unit.Id)) continue;
                if (unit.Progress < 1 || unit.Upgrade.Length > 0 || unit.Enhancing != Enhancement.None
                    || (unit.Def.Factory != Branch.None && unit.Queue.Count > 0)
                    || (unit.Def.Builder && unit.First?.Kind == ActionKind.Build))
                    constructionProjects.Add(unit);
            }

            int assigned = 0;
            foreach (Unit builder in constructionBuilders)
            {
                Unit favorite = null;
                float cost = float.PositiveInfinity;
                foreach (Unit project in constructionProjects)
                {
                    float distance = Vector2.Distance(builder.Pos, project.Pos);
                    if (distance > (builder.Def.Building ? builder.Def.Reach + project.Def.Radius : 170)) continue;
                    constructionWorkloads.TryGetValue(project.Id, out float existing);
                    float score = distance + existing * 46;
                    if (score >= cost) continue;
                    favorite = project;
                    cost = score;
                }

                if (favorite == null) continue;
                constructionWorkloads.TryGetValue(favorite.Id, out float workload);
                constructionWorkloads[favorite.Id] = workload + 1;
                Send(new Command
                {
                    Kind = favorite.Progress < 1 ? ActionKind.Repair : ActionKind.Assist,
                    Ids = new[] { builder.Id },
                    Pos = favorite.Pos,
                    Target = favorite.Id,
                    Append = ChartShift
                });
                assigned++;
            }

            Toast(assigned > 0 ? assigned + " builders assigned to nearby projects" : "No allied projects within reach");
        }

        int CollectConstructionBuilders()
        {
            constructionBuilders.Clear();
            foreach (int id in Selected)
            {
                Unit unit = W.Get(id);
                if (unit != null && unit.Owner == Local && unit.Ready && unit.Def.Builder)
                    constructionBuilders.Add(unit);
            }

            return constructionBuilders.Count;
        }

        void UpdateConstructionPreview()
        {
            if (!fieldPointerInWorld || Tool != ActionKind.Build) return;
            var gesture = fieldGesture?.Kind == FieldGestureKind.Construction ? fieldGesture : null;
            bool dragging = gesture != null && gesture.Camera == fieldPointerCamera && FieldDragged(gesture);
            Vector2 start = dragging ? gesture.StartWorld : Cursor;
            BuildLayout layout = HasTemplate(constructionSlot) ? constructionLayouts[constructionSlot] : null;
            int turn = layout?.QuarterTurns ?? 0;
            bool aligned = ChartControl;
            int selection = 0;
            foreach (int id in Selected) selection = unchecked(selection * 31 + id);
            if (constructionPreviewTick == W.Tick && constructionPreviewEnd == Cursor
                && constructionPreviewStart == start && constructionPreviewDragging == dragging
                && constructionPreviewAligned == aligned && constructionPreviewSelection == selection
                && Blueprint == constructionPreviewSpec && layout == constructionPreviewLayout && turn == constructionPreviewTurn)
                return;

            constructionPreviewTick = W.Tick;
            constructionPreviewEnd = Cursor;
            constructionPreviewStart = start;
            constructionPreviewDragging = dragging;
            constructionPreviewSpec = Blueprint;
            constructionPreviewLayout = layout;
            constructionPreviewTurn = turn;
            constructionPreviewAligned = aligned;
            constructionPreviewSelection = selection;
            PlanConstruction(start, Cursor, dragging, aligned, layout);
        }

        void PlanConstruction(Vector2 start, Vector2 end, bool dragging, bool aligned, BuildLayout layout)
        {
            constructionSites.Clear();
            constructionTileSet.Clear();
            CollectConstructionBuilders();

            if (layout != null)
            {
                // Move a template as one piece. A resource anchor can pull the entire
                // layout to a deposit, but individual extractors must not slide around.
                bool grid = W.Map.GridPlacement;
                if (grid)
                {
                    foreach (LayoutPiece piece in layout.Pieces)
                    {
                        if (!W.Specs.TryGetValue(piece.Id, out Spec anchor) ||
                            anchor.Role is not (Role.Extractor or Role.Hydro)) continue;
                        Vector2 offset = RotateLayoutOffset(piece.Offset, layout.QuarterTurns);
                        end = W.Snap(anchor, end + offset) - offset;
                        break;
                    }
                }
                foreach (LayoutPiece piece in layout.Pieces)
                    if (W.Specs.TryGetValue(piece.Id, out Spec part))
                        AddConstructionSite(part, end + RotateLayoutOffset(piece.Offset, layout.QuarterTurns), grid);
                return;
            }

            Spec spec = Blueprint;
            if (spec == null) return;
            if (!dragging || !spec.Building)
            {
                AddConstructionSite(spec, end);
                return;
            }

            if (spec.Role == Role.Extractor || spec.Role == Role.Hydro)
            {
                Vector2 axis = end - start;
                float length = axis.magnitude;
                if (length < .01f)
                {
                    AddConstructionSite(spec, end);
                    return;
                }

                Vector2 direction = axis / length;
                constructionDeposits.Clear();
                DepositKind resource = spec.Role == Role.Hydro ? DepositKind.Hydro : DepositKind.Mass;
                foreach (Deposit deposit in W.Map.Deposits)
                {
                    if (deposit.Kind != resource) continue;
                    float along = Vector2.Dot(deposit.Pos - start, direction);
                    Vector2 nearest = start + direction * Mathf.Clamp(along, 0, length);
                    if ((deposit.Pos - nearest).sqrMagnitude <= 64)
                        constructionDeposits.Add((along, deposit.Pos));
                }

                constructionDeposits.Sort((a, b) => a.Along.CompareTo(b.Along));
                foreach (var deposit in constructionDeposits)
                    AddConstructionSite(spec, deposit.Point);
                if (constructionSites.Count == 0) AddConstructionSite(spec, end);
                return;
            }

            if (W.Map.GridPlacement)
            {
                start = W.Snap(spec, start);
                end = W.Snap(spec, end);
            }
            Vector2 delta = end - start;
            if (aligned)
            {
                if (Mathf.Abs(delta.x) >= Mathf.Abs(delta.y)) delta.y = 0;
                else delta.x = 0;
            }

            float longestAxis = Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y));
            float spacing = Mathf.Max(1, Mathf.Ceil(spec.Radius * 2));
            int count = Mathf.FloorToInt(longestAxis / spacing);
            AddConstructionSite(spec, start);
            if (longestAxis < .01f) return;
            Vector2 stride = delta * (spacing / longestAxis);
            for (int i = 1; i <= count && i < ConstructionLimit; i++)
                AddConstructionSite(spec, start + i * stride);
        }

        static Vector2 RotateLayoutOffset(Vector2 offset, int turns)
        {
            switch (turns)
            {
                case 1: return new Vector2(offset.y, -offset.x);
                case 2: return -offset;
                case 3: return new Vector2(-offset.y, offset.x);
                default: return offset;
            }
        }

        void AddConstructionSite(Spec spec, Vector2 ideal, bool fixedOffset = false)
        {
            if (constructionSites.Count >= ConstructionLimit) return;
            Vector2 point = fixedOffset ? BuildingGrid.Center(ideal, spec.Radius) : W.Snap(spec, ideal);
            if (!constructionTileSet.Add(point)) return;
            PlacementIssue issue = ConstructionIssue(spec, ideal, point);
            constructionSites.Add(new ConstructionSite(spec, point, issue, W.Map.BlockedTerrainCells(point, spec, issue)));
        }

        PlacementIssue ConstructionIssue(Spec spec, Vector2 ideal, Vector2 point)
        {
            if (!(ideal.x >= 0 && ideal.x <= W.Size && ideal.y >= 0 && ideal.y <= W.Size)) return PlacementIssue.MapEdge;
            if (constructionBuilders.Count == 0) return PlacementIssue.NoBuilder;
            PlacementIssue issue = PlacementIssue.IncompatibleBuilder;
            foreach (Unit builder in constructionBuilders)
            {
                PlacementIssue candidate = BuilderIssue(builder, spec, point);
                if (candidate == PlacementIssue.IncompatibleBuilder) continue;
                issue = candidate;
                if (issue == PlacementIssue.None) break;
            }
            if (issue != PlacementIssue.None) return issue;
            issue = W.PlacementIssueAt(spec, point);
            if (issue != PlacementIssue.None) return issue;
            foreach (ConstructionSite existing in constructionSites)
            {
                if (!existing.Valid) continue;
                Vector2 delta = existing.Position - point;
                float width = existing.Spec.Radius + spec.Radius - .08f;
                if (Mathf.Abs(delta.x) >= width || Mathf.Abs(delta.y) >= width) continue;
                if (!spec.Building && !existing.Spec.Building && delta.sqrMagnitude >= width * width) continue;
                return PlacementIssue.OverlappingPlan;
            }
            return PlacementIssue.None;
        }

        void PlaceConstruction(FieldGesture gesture)
        {
            PlaceConstruction(gesture.StartWorld, Cursor, FieldDragged(gesture), ChartShift, ChartControl);
        }

        void PlaceConstruction(Vector2 start, Vector2 end, bool dragged, bool append, bool aligned)
        {
            BuildLayout layout = HasTemplate(constructionSlot) ? constructionLayouts[constructionSlot] : null;
            PlanConstruction(start, end, dragged, aligned, layout);
            constructionAssigned.Clear();
            constructionWorkloads.Clear();
            int placed = 0;
            foreach (ConstructionSite site in constructionSites)
            {
                if (!site.Valid) continue;
                if (IssueBuildSite(site, append)) placed++;
            }

            constructionPreviewTick = -1;
            if (placed == 0)
            {
                Toast(PlacementMessage(ConstructionFocus(end).Issue));
                return;
            }

            if (placed > 1) Toast(placed + " construction sites queued");
            if (!append) CancelTool();
        }

        PlacementIssue BuilderIssue(Unit builder, Spec spec, Vector2 point)
        {
            if (!W.CanMake(builder, spec)) return PlacementIssue.IncompatibleBuilder;
            float reach = builder.Def.Reach + spec.Radius + .1f;
            return !builder.Def.Building || (builder.Pos - point).sqrMagnitude <= reach * reach
                ? PlacementIssue.None : PlacementIssue.OutOfReach;
        }

        bool IssueBuildSite(ConstructionSite site, bool append)
        {
            constructionClean.Clear();
            constructionAppend.Clear();
            Unit nearest = null;
            float cheapest = float.PositiveInfinity;

            foreach (Unit builder in constructionBuilders)
            {
                if (BuilderIssue(builder, site.Spec, site.Position) != PlacementIssue.None) continue;
                float distance = Vector2.Distance(builder.Pos, site.Position);
                if (!constructionAssignments)
                {
                    EnqueueBuilder(builder);
                    continue;
                }

                constructionWorkloads.TryGetValue(builder.Id, out float workload);
                float cost = distance + workload * 1.5f;
                if (cost >= cheapest) continue;
                nearest = builder;
                cheapest = cost;
            }

            if (nearest != null)
            {
                constructionWorkloads.TryGetValue(nearest.Id, out float workload);
                constructionWorkloads[nearest.Id] = workload + site.Spec.Work / Mathf.Max(1, nearest.Def.Power);
                EnqueueBuilder(nearest);
            }

            Dispatch(constructionClean, false);
            Dispatch(constructionAppend, true);
            return constructionClean.Count + constructionAppend.Count > 0;

            void EnqueueBuilder(Unit builder)
            {
                bool first = constructionAssigned.Add(builder.Id);
                (first && !append ? constructionClean : constructionAppend).Add(builder.Id);
            }

            void Dispatch(List<int> group, bool append)
            {
                if (group.Count == 0) return;
                Send(new Command
                {
                    Kind = ActionKind.Build, Text = site.Spec.Id, Pos = site.Position,
                    Ids = group.ToArray(), Append = append
                });
            }
        }

        bool BuildContextDeposit(bool append)
        {
            if (CollectConstructionBuilders() == 0) return false;
            Deposit closest = null;
            float best = 4f * 4f;
            foreach (Deposit deposit in W.Map.Deposits)
            {
                float distance = (deposit.Pos - Cursor).sqrMagnitude;
                if (distance >= best) continue;
                closest = deposit;
                best = distance;
            }

            if (closest == null) return false;
            Role role = closest.Kind == DepositKind.Hydro ? Role.Hydro : Role.Extractor;
            foreach (Unit builder in constructionBuilders)
            {
                Spec spec = W.Find(builder.Def.Faction, role);
                if (spec == null || !W.CanMake(builder, spec) || !W.CanPlace(spec, closest.Pos)) continue;
                constructionAssigned.Clear();
                constructionWorkloads.Clear();
                return IssueBuildSite(new ConstructionSite(spec, closest.Pos), append);
            }

            return false;
        }

        public void DrawControls()
        {
            if (W == null || chartPrimary == null || Menu || Event.current.type != EventType.Repaint) return;
            DrawChartChrome();
            bool showAll = ShowAllOrders;
            foreach (Camera camera in Views)
            {
                if (camera.targetDisplay != 0) continue;
                Rect r = ViewRect(camera);
                Rect clip = Rect.MinMaxRect(r.xMin, Mathf.Max(r.yMin, FieldTop), r.xMax, Mathf.Min(r.yMax, FieldBottom));
                if (clip.height <= 0 || clip.width <= 0) continue;
                GUI.BeginClip(clip);
                if (Paths || showAll) DrawQueuedConstruction(camera, clip, showAll);
                if (fieldPointerInWorld && fieldPointerCamera == camera && !OrdersBlocked)
                    DrawFieldGesture(camera, clip);
                GUI.EndClip();
            }
        }

        void DrawFieldGesture(Camera camera, Rect clip)
        {
            Vector2 gui = Pointer - clip.position;
            var gesture = fieldGesture;
            if (gesture != null && gesture.Camera == camera)
            {
                if (gesture.Kind == FieldGestureKind.Select && FieldDragged(gesture))
                {
                    Vector2 start = new Vector2(gesture.StartPixel.x, Screen.height - gesture.StartPixel.y) / UiScale;
                    Rect box = FieldDragRect(start - clip.position, gui);
                    Ink.Box(box, Ink.Fade(Ink.Cyan, .09f));
                    Ink.Border(box, Ink.Fade(Ink.Cyan, .92f));
                    return;
                }

                if (gesture.Kind == FieldGestureKind.Waypoint)
                {
                    Vector2 mark = FieldProject(camera, FieldWaypointPosition(gesture.Waypoint), clip);
                    Ink.LineTo(mark, gui, Ink.Fade(Ink.Cyan, .73f), 1.4f);
                    Ink.Ring(gui, 7, Ink.Cyan, 1.2f, 20);
                    DrawFieldBadge(gui, clip, "Move waypoint", Ink.Cyan);
                    return;
                }

                if (gesture.Kind == FieldGestureKind.Area)
                {
                    int radius = FieldAreaRadius(gesture);
                    Vector2 center = gesture.StartWorld;
                    Vector2 from = FieldProject(camera, center + Vector2.right * radius, clip);
                    for (int i = 1; i <= 40; i++)
                    {
                        float angle = i * Mathf.PI / 20;
                        Vector2 to = FieldProject(camera, center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, clip);
                        Ink.LineTo(from, to, Ink.Gold, 1.7f);
                        from = to;
                    }

                    DrawFieldBadge(gui, clip, "Reclaim · " + radius * 10 + " m radius", Ink.Gold);
                    return;
                }
            }

            if (!Tool.HasValue) return;
            if (Tool == ActionKind.Build)
            {
                DrawConstructionPreview(camera, clip, gui);
                return;
            }

            Ink.LineTo(gui + new Vector2(-11, 0), gui + new Vector2(-5, 0), Ink.Cyan, 1.5f);
            Ink.LineTo(gui + new Vector2(5, 0), gui + new Vector2(11, 0), Ink.Cyan, 1.5f);
            Ink.LineTo(gui + new Vector2(0, -11), gui + new Vector2(0, -5), Ink.Cyan, 1.5f);
            Ink.LineTo(gui + new Vector2(0, 5), gui + new Vector2(0, 11), Ink.Cyan, 1.5f);
            string order = Tool == ActionKind.Rally ? "Rally · " + fieldRally : FieldOrderLabel(Tool.Value);
            DrawFieldBadge(gui, clip, order, Ink.Cyan);
        }

        static string FieldOrderLabel(ActionKind tool)
        {
            switch (tool)
            {
                case ActionKind.AreaReclaim: return "Drag a reclaim area";
                case ActionKind.Coordinate: return "Synchronized strike";
                case ActionKind.Ground: return "Fire on ground";
                case ActionKind.Formation: return "Formation move";
                case ActionKind.Ping: return "Team ping";
                default: return tool.ToString();
            }
        }

        static string ConstructionPrompt(Spec spec)
        {
            if (spec == null) return "Place template · Shift queues";
            if (spec.Role == Role.Extractor) return "Click a gold diamond";
            if (spec.Role == Role.Hydro) return "Click a blue hydro deposit";
            if (Field.NeedsDeepWater(spec)) return "Choose deep water";
            if (Field.ShoreStructure(spec)) return "Flat ground or seabed";
            return spec.Building ? "Level land · Shift queues" : "Click to place · Shift queues";
        }

        static string PlacementMessage(PlacementIssue issue) => issue switch
        {
            PlacementIssue.MapEdge => "Footprint crosses the map edge",
            PlacementIssue.Slope => "Slope too steep · Find flatter ground",
            PlacementIssue.Water => "Water in footprint · Move onto land",
            PlacementIssue.NeedsDeepWater => "Needs deep water across the whole site",
            PlacementIssue.TooDeep => "Water too deep · Move closer to shore",
            PlacementIssue.Shoreline => "Straddles shore · Move inland or offshore",
            PlacementIssue.NeedsMass => "Needs a gold mass deposit",
            PlacementIssue.NeedsHydro => "Needs a blue hydro deposit",
            PlacementIssue.CoversMass => "Keep the mass deposit clear",
            PlacementIssue.CoversHydro => "Keep the hydro deposit clear",
            PlacementIssue.Occupied => "Site occupied · Find open space",
            PlacementIssue.NoBuilder => "Select a builder",
            PlacementIssue.IncompatibleBuilder => "Selected builders cannot build this",
            PlacementIssue.OutOfReach => "Outside build station range",
            PlacementIssue.OverlappingPlan => "Overlaps another planned site",
            _ => "Choose a construction plan"
        };

        // In a mixed layout explain the blocked site closest to the pointer.
        ConstructionSite ConstructionFocus(Vector2 pointer)
        {
            ConstructionSite focus = default;
            float best = float.PositiveInfinity;
            foreach (ConstructionSite site in constructionSites)
            {
                if (!focus.Valid && site.Valid) continue;
                float distance = (site.Position - pointer).sqrMagnitude;
                if (focus.Valid == site.Valid && distance >= best) continue;
                focus = site;
                best = distance;
            }
            return focus;
        }

        float FootprintRadius(Camera camera, Spec spec) =>
            spec.Radius * camera.pixelHeight / (2 * camera.orthographicSize * UiScale);

        bool ShowConstructionModel(Camera camera, Spec spec) =>
            camera.orthographicSize <= 100 && FootprintRadius(camera, spec) >= 7;

        bool PreviewingConstruction(Camera camera) =>
            Tool == ActionKind.Build && !Menu && !OrdersBlocked && fieldPointerInWorld && fieldPointerCamera == camera;

        internal void QueueConstructionModels(Fleet renderer, Camera camera)
        {
            if (!PreviewingConstruction(camera)) return;
            foreach (ConstructionSite site in constructionSites)
                if (ShowConstructionModel(camera, site.Spec))
                    renderer.QueueConstructionModel(camera, site.Spec, site.Position, site.Valid ? Ink.Cyan : Ink.Red);
        }

        void DrawConstructionPreview(Camera camera, Rect clip, Vector2 pointer)
        {
            int valid = 0;
            foreach (ConstructionSite site in constructionSites)
                if (site.Valid) valid++;

            ConstructionSite focus = ConstructionFocus(Cursor);
            if (focus.Spec == null) return;
            string title = HudTier(focus.Spec.Tier) + " " + RoleTitle(focus.Spec);
            if (HasTemplate(constructionSlot))
                title += " · Template " + (constructionSlot + 1) + " · " + constructionLayouts[constructionSlot].QuarterTurns * 90 + "°";
            else if (constructionSites.Count == 1 && !string.IsNullOrEmpty(focus.Spec.Name))
                title += " · " + HudFit(focus.Spec.Name, 160, 14);
            if (W.Map.GridPlacement && focus.Spec.Building && !HasTemplate(constructionSlot))
            {
                int cells = BuildingGrid.Cells(focus.Spec.Radius);
                title += $" · {cells}×{cells}";
            }
            if (constructionSites.Count > 1) title += " · " + valid + "/" + constructionSites.Count + " buildable";
            string status = !focus.Valid ? PlacementMessage(focus.Issue) :
                constructionPreviewDragging ? "Release to build" : "Click to build";
            if (constructionAssignments) status += " · Spread";
            Color accent = focus.Valid ? Ink.Cyan : Ink.Red;

            const float height = 51, inset = 56;
            float width = Mathf.Min(clip.width - 10, inset + 12 + Mathf.Max(Ink.ButtonTextWidth(title, 14), Ink.ButtonTextWidth(status, 13)));
            float left = pointer.x - 20, right = pointer.x + 20;
            if (constructionSites.Count == 1)
            {
                float center = FieldProject(camera, focus.Position, clip).x;
                float gap = FootprintRadius(camera, focus.Spec) * 1.42f + 12;
                left = Mathf.Min(left, center - gap);
                right = Mathf.Max(right, center + gap);
            }
            float x = right + width <= clip.width - 5 ? right : left - width;
            Rect box = new Rect(Mathf.Max(5, x), Mathf.Clamp(pointer.y + 14, 5, clip.height - height - 5), width, height);
            Ink.Box(box, Ink.Fade(Ink.Navy, .96f));
            Ink.Box(new Rect(box.x, box.y, 3, box.height), accent);
            Portrait(new Rect(box.x + 8, box.y + 5, 41, 41), focus.Spec);
            Ink.Label(new Rect(box.x + inset, box.y + 4, width - inset, 22), title, 14, Ink.White, TextAnchor.MiddleLeft, true);
            Ink.Label(new Rect(box.x + inset, box.y + 25, width - inset, 21), status, 13, accent, TextAnchor.MiddleLeft, true);
        }

        bool DrawPreviewAdjacency(SignalCanvas canvas, ConstructionSite site, Vector2 from)
        {
            if (!site.Spec.Building) return false;
            constructionDonorProbe.Pos = site.Position;
            constructionDonorProbe.Def = site.Spec;
            constructionDonorProbe.Owner = Local;
            bool adjacent = false;
            foreach (Unit unit in W.Near(site.Position, site.Spec.Radius + 24))
            {
                if (!PreviewLinksTo(unit)) continue;
                Vector2 to = canvas.Project(ConstructionSurface(unit.Pos));
                canvas.Line(Vector2.Lerp(from, to, .24f), Vector2.Lerp(from, to, .76f), Ink.Fade(Ink.Gold, .9f), 2);
                Vector2 link = (from + to) * .5f;
                canvas.Ring(link, 4, 4, Ink.Gold, 10, 1.4f);
                adjacent = true;
            }

            return adjacent;
        }

        bool PreviewLinksTo(Unit unit)
        {
            if (!unit.Ready || !unit.Def.Building || unit.Owner < 0 || !W.Allies(Local, unit.Owner) || unit.Off
                || W.Seen(Viewer, unit) != Visibility.Visible) return false;
            return W.AdjacencyEdge(constructionDonorProbe, unit) > 0
                && (W.IndustryAdjacency(constructionDonorProbe, unit) || W.IndustryAdjacency(unit, constructionDonorProbe));
        }

        void DrawQueuedConstruction(Camera camera, Rect clip, bool showAll)
        {
            int count = 0;
            foreach (ConstructionSite site in QueuedConstruction(showAll))
            {
                Vector2 point = FieldProject(camera, site.Position, clip);
                if (point.x < -18 || point.y < -18 || point.x > clip.width + 18 || point.y > clip.height + 18)
                    continue;
                DrawFootprint(camera, clip, site, Ink.Fade(Ink.Cyan, showAll ? .74f : .49f), showAll);
                if (++count >= ConstructionLimit) return;
            }
        }

        IEnumerable<ConstructionSite> QueuedConstruction(bool showAll = false)
        {
            constructionTileSet.Clear();
            int count = showAll ? W.Units.Count : Selected.Count;
            for (int i = 0; i < count; i++)
            {
                Unit unit = showAll ? W.Units[i] : W.Get(Selected[i]);
                if (unit == null || unit.Orders.Count == 0 || !FieldSelectable(unit) || (showAll && !ViewerOwns(unit))) continue;
                foreach (Order order in unit.Orders)
                {
                    if (order.Kind != ActionKind.Build || order.Target != 0
                        || !W.Specs.TryGetValue(order.Text, out Spec spec) || !constructionTileSet.Add(order.Pos))
                        continue;
                    yield return new ConstructionSite(spec, order.Pos);
                }
            }
        }

        void DrawFootprint(Camera camera, Rect clip, ConstructionSite site, Color color, bool detailed)
        {
            float radius = site.Spec.Radius;
            Vector2 p = site.Position;
            Vector2 center = FieldProject(camera, p, clip);
            if (center.x < -80 || center.y < -80 || center.x > clip.width + 80 || center.y > clip.height + 80) return;
            bool symbolOnly = camera.orthographicSize > 100 || FootprintRadius(camera, site.Spec) < 2.8f;
            if (symbolOnly)
            {
                if (!detailed)
                {
                    Ink.Border(new Rect(center.x - 4, center.y - 4, 8, 8), color);
                    return;
                }

                var symbol = new Rect(center.x - 11, center.y - 11, 22, 22);
                Ink.Box(symbol, Ink.Fade(Ink.Navy, .85f));
                Ink.Border(symbol, color);
                Ink.Glyph(new Rect(center.x - 8, center.y - 8, 16, 16), site.Spec.Role, color);
                return;
            }

            Vector2 a = FieldProject(camera, p + new Vector2(-radius, -radius), clip);
            Vector2 b = FieldProject(camera, p + new Vector2(-radius, radius), clip);
            Vector2 c = FieldProject(camera, p + new Vector2(radius, radius), clip);
            Vector2 d = FieldProject(camera, p + new Vector2(radius, -radius), clip);
            float line = detailed ? 2f : 1f;
            Ink.LineTo(a, b, color, line);
            Ink.LineTo(b, c, color, line);
            Ink.LineTo(c, d, color, line);
            Ink.LineTo(d, a, color, line);
            if (!detailed) return;

            float ghostHeight = Mathf.Max(1, radius * .45f);
            float roof = Mathf.Max(0, W.Map.Height(p)) + ghostHeight;
            Vector2 roofA = ScreenPoint(camera, p + new Vector2(-radius, -radius), roof) - clip.position;
            Vector2 roofB = ScreenPoint(camera, p + new Vector2(-radius, radius), roof) - clip.position;
            Vector2 roofC = ScreenPoint(camera, p + new Vector2(radius, radius), roof) - clip.position;
            Vector2 roofD = ScreenPoint(camera, p + new Vector2(radius, -radius), roof) - clip.position;
            Color wire = Ink.Fade(color, .58f);
            Ink.LineTo(a, roofA, wire);
            Ink.LineTo(b, roofB, wire);
            Ink.LineTo(c, roofC, wire);
            Ink.LineTo(d, roofD, wire);
            Ink.LineTo(roofA, roofB, wire);
            Ink.LineTo(roofB, roofC, wire);
            Ink.LineTo(roofC, roofD, wire);
            Ink.LineTo(roofD, roofA, wire);
            Ink.LineTo(Vector2.Lerp(a, c, .23f), Vector2.Lerp(a, c, .77f), Ink.Fade(color, .48f), 1);
            Ink.LineTo(Vector2.Lerp(b, d, .23f), Vector2.Lerp(b, d, .77f), Ink.Fade(color, .48f), 1);
            var icon = new Rect(center.x - 9, center.y - 9, 18, 18);
            Ink.Box(icon, Ink.Fade(Ink.Navy, .8f));
            Ink.Glyph(icon, site.Spec.Role, color);
        }

        Vector2 FieldProject(Camera camera, Vector2 p, Rect clip)
        {
            return ScreenPoint(camera, p, Mathf.Max(0, W.Map.Height(p)) + .55f) - clip.position;
        }

        static void DrawFieldBadge(Vector2 pointer, Rect clip, string text, Color color)
        {
            float width = Mathf.Min(340, text.Length * 7.2f + 17);
            float x = pointer.x + 17;
            if (x + width > clip.width - 5) x = pointer.x - width - 17;
            var rect = new Rect(Mathf.Max(5, x), Mathf.Clamp(pointer.y + 14, 5, clip.height - 27), width, 23);
            Ink.Box(rect, Ink.Fade(Ink.Navy, .93f));
            Ink.Box(new Rect(rect.x, rect.y, 2, rect.height), color);
            Ink.Label(new Rect(rect.x + 8, rect.y, rect.width - 12, rect.height), text, 12, color,
                TextAnchor.MiddleLeft, true);
        }
    }
}
