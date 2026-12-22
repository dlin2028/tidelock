using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Tide
{
    public static class CameraChecks
    {
        public static void Run()
        {
            var host = new GameObject("Camera and construction checks");
            host.SetActive(false);
            var game = host.AddComponent<Game>();
            try
            {
                using (var cameraWorld = MakeWorld())
                {
                    game.W = cameraWorld;
                    game.Local = game.Viewer = 0;
                    game.Alpha = 1;
                    game.SetupViews();
                    game.CheckOpeningView("inland");
                    game.CheckCameraNavigation();
                    game.CheckStrategicOrders();
                    game.CloseViews();
                }
                using (var skirmish = new World(new Setup { Army = 1 }))
                {
                    game.W = skirmish;
                    game.SetupViews();
                    game.CheckStartingBase();
                    game.CloseViews();
                }
                using (var coast = MakeWorld(coastal: true))
                {
                    game.W = coast;
                    game.SetupViews();
                    game.CheckOpeningView("coastal");
                    game.CheckMovementTrails();
                    game.CloseViews();
                }
                using (var buildWorld = MakeWorld())
                {
                    game.W = buildWorld;
                    game.SetupViews();
                    game.CheckConstruction();
                    game.CloseViews();
                    game.W = null;
                }
                using (var mountainWorld = MakeWorld(640))
                {
                    game.W = mountainWorld;
                    game.SetupViews();
                    game.CheckCameraSummit();
                    game.CloseViews();
                    game.W = null;
                }
            }
            finally
            {
                game.W = null;
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        static World MakeWorld(float elevation = 2, bool coastal = false)
        {
            const int resolution = 21;
            var heights = new float[resolution * resolution];
            for (int i = 0; i < heights.Length; i++)
                heights[i] = coastal && i % resolution > resolution / 2 ? -4 : elevation;
            var map = new CustomMap
            {
                Size = 250,
                Resolution = resolution,
                Heights = heights,
                Starts = new[] { new Vector2(37, 39), new Vector2(42, 205), new Vector2(212, 45) },
                Deposits = new[]
                {
                    new Deposit { Pos = new Vector2(80.37f, 88.21f), Kind = DepositKind.Mass },
                    new Deposit { Pos = new Vector2(98.15f, 88.12f), Kind = DepositKind.Mass },
                    new Deposit { Pos = new Vector2(117.32f, 87.83f), Kind = DepositKind.Mass },
                    new Deposit { Pos = new Vector2(140, 85), Kind = DepositKind.Hydro }
                },
                Rocks = Array.Empty<Vector2>(), Trees = Array.Empty<Vector2>(), Ruins = Array.Empty<Vector2>()
            };
            var world = new World(new Setup
            {
                Map = MapKind.Custom,
                Custom = JsonUtility.ToJson(map),
                Army = 0,
                Mode = Rule.Sandbox,
                Fog = false,
                StartMass = 1200,
                StartEnergy = 6000,
                Seats = new[]
                {
                    new Seat { Team = 0, Spawn = 0, Name = "Field" },
                    new Seat { Team = 0, Spawn = 1, Name = "Allied" },
                    new Seat { Team = 1, Spawn = 2, Faction = 1, Name = "Hostile" }
                }
            });
            foreach (Unit unit in world.Units) world.Remove(unit);
            world.Map.Deposits.Clear();
            world.Map.Deposits.AddRange(map.Deposits);
            return world;
        }

        internal static string Format(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);
    }

    public partial class Game
    {
        internal void CheckOpeningView(string terrain)
        {
            Camera camera = chartPrimary.Camera;
            Vector2 center = chartPrimary.Center;
            var focus = new Vector3(center.x, Mathf.Max(0, W.Map.Height(center)), center.y);
            Vector2 origin = camera.WorldToScreenPoint(focus);
            Vector2 front = (Vector2)camera.WorldToScreenPoint(focus + Vector3.forward) - origin;
            Vector2 side = (Vector2)camera.WorldToScreenPoint(focus + Vector3.right) - origin;
            float depth = -front.y / side.magnitude;
            Test.Check("01.13", Mathf.Abs(front.x) < .01f * side.magnitude && depth > .80f && depth < .88f
                && Mathf.Approximately(camera.orthographicSize, 30),
                $"At the {terrain} start the factory ramp projects down at {depth:P1} of its cross-map scale, half-span {camera.orthographicSize:F1}");
        }

        internal void CheckStartingBase()
        {
            var playable = Rect.MinMaxRect(0, FieldTop, Width, FieldBottom);
            Vector2 Ground(Unit unit) => ScreenPoint(chartPrimary.Camera, unit.Pos, Mathf.Max(0, W.Map.Height(unit.Pos)));
            Unit commander = W.Get(W.Players[Local].Commander);
            var army = W.Units.Where(unit => unit.Owner == Local).ToArray();
            int visible = army.Count(unit => playable.Contains(Ground(unit)));
            float offset = commander == null ? float.PositiveInfinity : Vector2.Distance(Ground(commander), playable.center);
            Test.Check("01.13", offset < 1 && visible == army.Length,
                $"Default skirmish opens {offset:F2} pixels from the commander with {visible}/{army.Length} starting positions inside the playable area");
        }

        internal void CheckCameraNavigation()
        {
            Camera camera = chartPrimary.Camera;
            Focus(new Vector2(120, 115));
            SmoothChart(chartPrimary, 1);
            Rect frame = camera.pixelRect;
            Vector2 anchor = new Vector2(frame.x + frame.width * .66f, frame.y + frame.height * .42f);
            Vector2 before = ChartSurface(camera, anchor);
            float first = camera.orthographicSize;
            float PerspectiveRatio()
            {
                Vector3 center = new Vector3(120, 2, 115);
                Vector3 axis = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized;
                float Span(Vector3 point) => Vector3.Distance(camera.WorldToScreenPoint(point),
                    camera.WorldToScreenPoint(point + camera.transform.right));
                return Span(center - axis * 9) / Span(center + axis * 9);
            }
            float openingRatio = PerspectiveRatio();
            ZoomChart(chartPrimary, anchor, 80);
            SmoothChart(chartPrimary, .025f);
            float middle = camera.orthographicSize, expected = chartPrimary.DesiredZoom;
            float error = Vector2.Distance(before, ChartSurface(camera, anchor));
            SmoothChart(chartPrimary, 1);
            float finished = camera.orthographicSize;
            Test.Check("01.02", error < .07f && Vector2.Distance(before, ChartSurface(camera, anchor)) < .1f,
                $"world point under the actual pixel ray drifted {CameraChecks.Format(error)} world units during zoom");
            Test.Check("01.08", first > middle && middle > finished && Mathf.Abs(finished - expected) < .02f,
                $"actual camera half-span eased from {first:F2} through {middle:F2} to {finished:F2}");

            float closeRatio = PerspectiveRatio();
            bool perspective = !camera.orthographic && openingRatio > 1.08f && closeRatio > openingRatio;
            chartPrimary.DesiredZoom = Mathf.Min(130, ChartFit(chartPrimary) * .8f);
            SmoothChart(chartPrimary, 1);
            Test.Check("01.01", !camera.orthographic && PerspectiveRatio() > 1.003f,
                $"near/far width ratio {PerspectiveRatio():F3} at intermediate zoom {chartPrimary.Zoom:F1}");
            FrameChart(chartPrimary);
            SmoothChart(chartPrimary, 1);
            float wide = camera.orthographicSize;
            Rect playable = Rect.MinMaxRect(0, FieldTop, Width, FieldBottom);
            int corners = 0;
            foreach (Vector2 p in new[] { Vector2.zero, new Vector2(W.Size, 0), new Vector2(0, W.Size), Vector2.one * W.Size })
                if (playable.Contains(ScreenPoint(camera, p, W.Map.Height(p)))) corners++;
            float mapRatio = PerspectiveRatio();
            Test.Check("01.01 01.18", perspective && camera.orthographic && Mathf.Abs(mapRatio - 1) < .002f
                && Mathf.Abs(finished - 6) < .05f && wide > W.Size / 2 && corners == 4,
                $"near/far apparent width ratio {openingRatio:F2} at opening, {closeRatio:F2} at zoom {finished:F1}, {mapRatio:F2} at map zoom {wide:F1}, {corners}/4 corners within the HUD");

            Focus(new Vector2(94, 114));
            chartPrimary.DesiredZoom = 47;
            RotateChart(chartPrimary, 26, 16);
            BookmarkChart(chartPrimary, 0, true);
            Vector2 saved = chartPrimary.Destination;
            float yaw = chartPrimary.DesiredYaw, pitch = chartPrimary.DesiredPitch;
            FrameChart(chartPrimary);
            RotateChart(chartPrimary, 38, -200);
            SmoothChart(chartPrimary, 1);
            float lowerPitch = chartPrimary.Pitch;
            Quaternion rotated = camera.transform.rotation;
            BookmarkChart(chartPrimary, 0, false);
            SmoothChart(chartPrimary, 1);
            Test.Check("01.12", chartPrimary.Destination == saved && Mathf.Abs(camera.orthographicSize - 47) < .01f
                && Mathf.Abs(Mathf.DeltaAngle(chartPrimary.Yaw, yaw)) < .05f && Mathf.Abs(chartPrimary.Pitch - pitch) < .05f,
                $"saved and recalled {saved.x:F0},{saved.y:F0}, half-span {camera.orthographicSize:F0}, yaw {chartPrimary.Yaw:F1}° and pitch {chartPrimary.Pitch:F1}°");
            Test.Check("01.13", Quaternion.Angle(rotated, camera.transform.rotation) > 20
                && Mathf.Abs(lowerPitch - 14) < .05f && Mathf.Abs(camera.transform.eulerAngles.x - pitch) < .05f,
                $"physical camera reached tilt floor {lowerPitch:F1}° and rotated {Quaternion.Angle(rotated, camera.transform.rotation):F1}° on recall");

            CycleChartLayout(false);
            Camera secondary = chartSecondary.Camera;
            Camera original = chartPrimary.Camera;
            Vector2 leftBefore = chartPrimary.Center;
            chartPilot = chartSecondary;
            Focus(new Vector2(195, 151));
            PanChart(chartSecondary, Vector2.up, .15f);
            ZoomChart(chartSecondary, secondary.pixelRect.center, -1);
            SmoothChart(chartSecondary, 1);
            Rect a = ViewRect(original), b = ViewRect(secondary);
            var testPoint = chartSecondary.Center;
            bool scoped = b.Contains(ScreenPoint(secondary, testPoint, W.Map.Height(testPoint)))
                && a.xMin == 0 && Mathf.Abs(a.xMax - b.xMin) < .01f && Mathf.Abs(b.xMax - Width) < .05f;
            Test.Check("01.09 01.10", Views.Count == 2 && original.targetDisplay == 0 && secondary.targetDisplay == 0
                && chartPrimary.Center == leftBefore && Vector2.Distance(chartPrimary.Center, chartSecondary.Center) > 40 && scoped,
                $"two independent camera centers are {Vector2.Distance(chartPrimary.Center, chartSecondary.Center):F1} world units apart and the split occupies widths {a.width:F0}+{b.width:F0}");

            bool physicalDisplay = Display.displays.Length > 1;
            if (physicalDisplay) CycleChartLayout(true);
            else
            {
                CycleChartLayout(true);
                Test.Check("01.11", secondary.targetDisplay == 0 && chartExternal == false,
                    "request on a one-display host preserved the active split");
                chartExternal = true;
                RelayoutCharts();
            }
            Test.Check("01.11", original.rect.width == 1 && secondary.rect.width == 1
                && original.targetDisplay == 0 && secondary.targetDisplay == 1 && Views[1] == secondary,
                $"external layout routes actual camera targets to display indices {original.targetDisplay} and {secondary.targetDisplay}");
            if (!physicalDisplay)
                Test.Partial("01.11", "Camera routing and fallback checked in Unity. A physical second display and its pointer input were unavailable.");

            CycleChartLayout(false);
            CycleChartLayout(false);
            Test.Check("01.09", Views.Count == 1 && chartPrimary.Camera.rect.width == 1 && secondary == null,
                $"closing operations retires the extra Camera and restores one full-width view, actual count {Views.Count}");
        }

        internal void CheckStrategicOrders()
        {
            ChartCamera chart = chartPrimary;
            Unit tank = W.Add(W.Find(0, Role.Tank), 0, new Vector2(139, 130));
            Unit engineer = W.Add(W.Find(0, Role.Engineer), 0, new Vector2(123, 137));
            Unit radar = W.Add(W.Find(0, Role.Radar), 0, new Vector2(112, 116));
            radar.Active = true;
            W.RebuildForCameraCheck();

            Focus(new Vector2(126, 128));
            chart.DesiredZoom = 35;
            SmoothChart(chart, 1);
            float closeDetail = Detail(chart.Camera);
            Selected.Clear();
            Selected.Add(tank.Id);
            Vector2 tacticalDestination = new Vector2(133, 151);
            SetCameraCheckPointer(chart.Camera, tacticalDestination);
            Arm(ActionKind.Move);
            IssueArmedOrder(ActionKind.Move);
            Command[] close = FlushCameraCommands();
            bool tactical = close.Length == 1 && tank.First?.Kind == ActionKind.Move
                && Vector2.Distance(tank.First.Pos, tacticalDestination) < .05f;

            FrameChart(chart);
            SmoothChart(chart, 1);
            float strategicDetail = Detail(chart.Camera);
            Vector2 macroDestination = new Vector2(226, 25);
            SetCameraCheckPointer(chart.Camera, macroDestination);
            Arm(ActionKind.Move);
            IssueArmedOrder(ActionKind.Move);
            Command[] wide = FlushCameraCommands();
            bool strategic = wide.Length == 1 && tank.First?.Kind == ActionKind.Move
                && Vector2.Distance(tank.First.Pos, macroDestination) < .05f;
            Test.Check("01.06", tactical && strategic, $"at tactical and strategic scale placed move commands at measured ground points {close.FirstOrDefault()?.Pos} and {wide.FirstOrDefault()?.Pos}");

            Vector2 site = new Vector2(174, 152);
            Selected.Clear();
            Selected.Add(engineer.Id);
            Arm(ActionKind.Build, W.Find(0, Role.Generator));
            SetCameraCheckPointer(chart.Camera, site);
            UpdateLeftButton(pressed: true, released: true, held: false);
            UpdateLeftButton(pressed: false, released: false, held: false);
            Command[] build = FlushCameraCommands();
            Test.Check("01.07", chart.Camera.orthographicSize > 132 && build.Length == 1
                && engineer.First?.Kind == ActionKind.Build && engineer.First.Pos == site,
                $"single-frame click at a strategic half-span of {chart.Camera.orthographicSize:F1} dispatched {build.Length} generator order at {engineer.First?.Pos}");

            using (var render = new Signals(W))
                render.CheckCameraSignals(this, chart.Camera, tank, engineer, closeDetail, strategicDetail);

            using var models = new Fleet(W);
            models.Draw(this, chart.Camera, strategicDetail);
            int strategicModels = models.CameraCheckModelCount;
            Focus(new Vector2(126, 128));
            chart.DesiredZoom = 35;
            SmoothChart(chart, 1);
            models.Draw(this, chart.Camera, Detail(chart.Camera));
            int tacticalModels = models.CameraCheckModelCount;
            Test.Check("01.03", strategicModels == 0 && tacticalModels == 3,
                $"the real Fleet draw pass prepared {tacticalModels} tactical hulls and {strategicModels} at strategic zoom");

            using (var render = new Signals(W, models))
            {
                Selected.Clear();
                Selected.Add(tank.Id);
                Selected.Add(radar.Id);
                Rect Box(Unit unit, float zoom)
                {
                    Focus(unit.Pos);
                    chart.DesiredZoom = zoom;
                    SmoothChart(chart, 1);
                    float detail = Detail(chart.Camera);
                    models.Draw(this, chart.Camera, detail);
                    return render.CheckSelectionBox(this, chart.Camera, unit, detail);
                }

                Rect closeBox = Box(tank, 12);
                Rect normalBox = Box(tank, 35);
                Rect fadingBox = Box(tank, 88);
                Rect radarBox = Box(radar, 35);
                float Drift(Rect box) => Mathf.Max(Vector2.Distance(box.min, closeBox.min), Vector2.Distance(box.max, closeBox.max));
                float drift = Mathf.Max(Drift(normalBox), Drift(fadingBox));
                Test.Check("01.08", drift < .01f,
                    $"Tank selection corners moved {drift:F5} world units relative to the hull across zoom 12, 35 and 88");
                Test.Check("01.08", normalBox.height > normalBox.width && radarBox.width > normalBox.width,
                    $"Selection follows the long tank {normalBox.size} and wider radar {radarBox.size}");
            }

            FrameChart(chart);
            SmoothChart(chart, 1);
            int identified = 0;
            var roster = W.Specs.Values.Where(d => !d.Debris).ToList();
            foreach (Spec d in roster)
            {
                var sample = W.Add(d, 0, new Vector2(174, 98));
                fieldPointerCamera = chart.Camera;
                fieldPointerPixel = FieldUnitPixel(sample, chart.Camera);
                var hit = PickFieldUnit(false);
                if (hit == sample && TryDescribeVisibleUnit(hit, out string name, out _) &&
                    name.Contains(d.Name) && name.Contains(HudTier(d.Tier)) &&
                    !string.IsNullOrEmpty(RoleTitle(hit.Def)) && !string.IsNullOrWhiteSpace(Purpose(hit.Def)))
                    identified++;
                W.Remove(sample);
            }
            Test.Check("01.04 01.05", chart.Camera.orthographicSize > 132 && identified == roster.Count && identified == 424,
                $"Pointed at each isolated visible icon without zooming in. The hover lookup returned the correct name, tier, role and role text for {identified}/{roster.Count} designs at half-span {chart.Camera.orthographicSize:F1}.");

            chart.DesiredZoom = 35;
            SmoothChart(chart, 1);
            using (var render = new Signals(W))
                render.CheckHealthBars(this, chart.Camera, tank);

            Selected.Clear();
            Selected.Add(tank.Id);
            HudCollectSelection();
            float fill = HudTallySelection(out float hp, out float cap);
            ChangeSpeed(0);
            AdvanceSimulation(.1f);
            float paused = HealthBarHP(tank);
            ChangeSpeed(1);
            float resumed = HealthBarHP(tank);
            Test.Check("23.14", Mathf.Abs(fill - .75f) < .001f && hp == cap && paused == cap && resumed == cap,
                $"HUD showed {fill:P0} during repair with {hp}/{cap} HP, then {paused} on pause and {resumed} on resume");
            Alpha = 1;
        }

        internal void CheckMovementTrails()
        {
            Focus(new Vector2(125, 125));
            chartPrimary.DesiredZoom = 38;
            SmoothChart(chartPrimary, 1);
            CycleChartLayout(false);
            using var fleet = new Fleet(W);
            fleet.CheckMovementTrails(this, chartPrimary.Camera, chartSecondary.Camera);
        }

        internal void CheckCameraSummit()
        {
            var point = new Vector2(133, 142);
            Camera camera = chartPrimary.Camera;
            float elevation = W.Map.Height(point);
            Vector3 summit = new Vector3(point.x, elevation, point.y);
            Vector3 viewport = camera.WorldToViewportPoint(summit);
            Vector2 pixel = camera.WorldToScreenPoint(summit);
            float closeError = Vector2.Distance(ChartSurface(camera, pixel), point);
            FrameChart(chartPrimary);
            SmoothChart(chartPrimary, 1);
            pixel = camera.WorldToScreenPoint(summit);
            float distantError = Vector2.Distance(ChartSurface(camera, pixel), point);
            Test.Check("01.06", elevation > 600 && closeError < .1f && distantError < .1f
                && viewport.z > camera.nearClipPlane && viewport.z < camera.farClipPlane,
                $"picking a {elevation:F0}-unit authored summit drifted {closeError:F3} close and {distantError:F3} strategic");
        }

        internal void CheckConstruction()
        {
            ChartCamera chart = chartPrimary;
            Vector2 nearby = new Vector2(124, 118);
            Focus(nearby);
            SmoothChart(chart, 1);
            Spec power = W.Find(0, Role.Generator);
            Spec wall = W.Find(0, Role.Wall);
            Spec extractor = W.Find(0, Role.Extractor);
            Spec storage = W.Find(0, Role.EnergyStorage);
            Unit left = W.Add(W.Find(0, Role.Engineer), 0, new Vector2(114, 113));
            Unit right = W.Add(W.Find(0, Role.Engineer), 0, new Vector2(142, 113));
            Unit existingPower = W.Add(power, 0, new Vector2(112, 153));
            Unit existingStorage = W.Add(storage, 0, existingPower.Pos + Vector2.right * W.SiteSpacing(power, storage));
            W.RebuildForCameraCheck();

            Selected.Clear();
            Selected.Add(existingPower.Id);
            SaveTemplate(0);
            int one = constructionLayouts[0]?.Pieces.Count ?? 0;
            Selected.Add(existingStorage.Id);
            SaveTemplate(0);
            int two = constructionLayouts[0]?.Pieces.Count ?? 0;
            Test.Check("22.01 22.02", HasTemplate(0) && one == 1 && two == 2 &&
                constructionLayouts[0].Pieces[1].Id == storage.Id,
                $"saving and replacing slot 1 captured {one} then {two} live structures with their catalog IDs");

            fieldPointerCamera = chart.Camera;
            Vector2 pixelLeft = FieldUnitPixel(left, chart.Camera);
            Vector2 pixelRight = FieldUnitPixel(right, chart.Camera);
            Vector2 lower = Vector2.Min(pixelLeft, pixelRight) - Vector2.one * 4;
            Vector2 upper = Vector2.Max(pixelLeft, pixelRight) + Vector2.one * 4;
            var gesture = new FieldGesture { Camera = chart.Camera, Kind = FieldGestureKind.Select, StartPixel = lower };
            fieldPointerPixel = upper;
            BoxSelect(gesture);
            Test.Check("22.13", Selected.Count == 2 && Selected.Contains(left.Id) && Selected.Contains(right.Id),
                $"one real camera drag box selected {Selected.Count} local engineers");

            ChooseTemplate(0);
            RotateTemplate();
            Vector2 templatePoint = new Vector2(140, 146);
            PlaceConstruction(templatePoint, templatePoint, false, false, false);
            ChooseTemplate(0);
            PlaceConstruction(templatePoint, templatePoint, false, true, false);
            int templateJobs = FlushCameraCommands().Length;
            Vector2 offset = left.Orders.Count > 1 ? left.Orders[1].Pos - left.Orders[0].Pos : Vector2.zero;
            Vector2 original = existingStorage.Pos - existingPower.Pos;
            Test.Check("22.03", templateJobs == 2 && offset == new Vector2(original.y, -original.x),
                $"quarter-turn template emitted {templateJobs} build commands and rotated the second footprint offset to {offset}");

            Vector2 lineStart = new Vector2(116, 128);
            Vector2 lineEnd = new Vector2(152, 128);
            Arm(ActionKind.Build, power);
            PlaceConstruction(lineStart, lineEnd, true, true, false);
            Command[] buildings = FlushCameraCommands();
            Test.Check("22.04", buildings.Length >= 4 && buildings.All(c => c.Text == power.Id && c.Ids.Length == 2)
                && buildings.FirstOrDefault()?.Pos == lineStart && buildings.LastOrDefault()?.Pos.x > 141,
                $"dragging a 36-unit row dispatched {buildings.Length} ordered generator footprints to both engineers");
            Test.Check("22.12", buildings.Length > 0 && buildings.All(c => c.Append)
                && left.Orders.Count == templateJobs + buildings.Length && left.Orders[0].Pos == templatePoint,
                $"holding append kept {templateJobs} template orders ahead of the {buildings.Length} new placements");

            Arm(ActionKind.Build, wall);
            Vector2 wallStart = new Vector2(118, 137), wallEnd = new Vector2(140, 140);
            PlaceConstruction(wallStart, wallEnd, true, false, true);
            Command[] walls = FlushCameraCommands();
            float maxGap = 0;
            for (int i = 1; i < walls.Length; i++)
                maxGap = Mathf.Max(maxGap, Vector2.Distance(walls[i - 1].Pos, walls[i].Pos));
            Test.Check("22.05", walls.Length >= 5 && walls.All(c => c.Text == wall.Id && c.Pos.y == wallStart.y)
                && Mathf.Abs(maxGap - 2 * wall.Radius) < .05f,
                $"grid-aligned wall drag queued {walls.Length} connected pieces with {maxGap:F1} units maximal spacing");

            var deposits = W.Map.Deposits.Where(d => d.Kind == DepositKind.Mass).Select(d => d.Pos).ToArray();
            Arm(ActionKind.Build, extractor);
            Vector2 offGrid = deposits[1] + new Vector2(.62f, 2.45f);
            PlanConstruction(offGrid, offGrid, false, false, null);
            Vector2 snapped = constructionSites[0].Position;
            bool snappedValid = constructionSites[0].Valid;
            Vector2 empty = new Vector2(91, 104);
            PlanConstruction(empty, empty, false, false, null);
            bool elsewhereValid = constructionSites[0].Valid;
            Arm(ActionKind.Build, extractor);
            Vector2 start = new Vector2(76, 87), end = new Vector2(121, 88);
            PlaceConstruction(start, end, true, false, false);
            Command[] extractors = FlushCameraCommands();
            Test.Check("22.06", extractors.Length == 3 && extractors.Select(c => c.Pos).SequenceEqual(deposits),
                $"one drag selected and queued {extractors.Length} exact mass deposits in travel order");

            Arm(ActionKind.Build, extractor);
            PlanConstruction(offGrid, offGrid, false, false, null);
            bool reserved = constructionSites[0].Issue == PlacementIssue.OverlappingPlan;
            Test.Check("22.11", reserved && snappedValid && snapped == deposits[1] && !elsewhereValid,
                $"offset extractor preview snapped from {offGrid} to {snapped}, rejecting a queued deposit and empty ground");

            Arm(ActionKind.Build, power);
            PlanConstruction(existingPower.Pos, existingPower.Pos, false, false, null);
            bool invalidGhost = constructionSites.Count == 1 && !constructionSites[0].Valid;
            PlanConstruction(lineStart, lineStart, false, false, null);
            bool validGhost = constructionSites.Count == 1 && constructionSites[0].Valid;
            Test.Check("22.07", invalidGhost && validGhost,
                $"active construction supplied a blocked ghost over live infrastructure and a valid ghost at {lineStart}");
            var queued = QueuedConstruction().ToList();
            Test.Check("22.08", queued.Count == 3 && queued.Select(job => job.Position).SequenceEqual(deposits),
                $"the queued ghost renderer receives {queued.Count} distinct deposit footprints from two engineers' duplicate orders");

            constructionDonorProbe.Pos = existingPower.Pos + Vector2.up * W.SiteSpacing(power, storage);
            constructionDonorProbe.Def = storage;
            constructionDonorProbe.Owner = 0;
            float edge = W.AdjacencyEdge(constructionDonorProbe, existingPower);
            bool neighboring = PreviewLinksTo(existingPower);
            constructionDonorProbe.Pos += Vector2.up * 2;
            Test.Check("22.10", neighboring && !PreviewLinksTo(existingPower) && edge > 0,
                $"construction preview detects adjacency at edge fraction {edge:F2} and removes it with a two-unit gap");

            Arm(ActionKind.Build, power);
            Distribute();
            PlaceConstruction(lineStart, lineEnd, true, false, false);
            Command[] distinct = FlushCameraCommands();
            int leftJobs = distinct.Count(c => c.Ids.Length == 1 && c.Ids[0] == left.Id);
            int rightJobs = distinct.Count(c => c.Ids.Length == 1 && c.Ids[0] == right.Id);
            Test.Check("22.14", leftJobs > 0 && rightJobs > 0 && leftJobs + rightJobs == distinct.Length,
                $"distributed placement assigned {leftJobs} exclusive jobs to the west engineer and {rightJobs} to the east engineer");

            Selected.Clear();
            Selected.Add(left.Id);
            ArmHotBuild(Role.Factory, Branch.Land);
            Test.Check("22.18", Tool == ActionKind.Build && Blueprint?.Factory == Branch.Land && Blueprint?.Tier == 1,
                $"hotbuild armed {Blueprint?.Id} as the faction's tier-one land factory");
            var binding = deckSlots.Single(slot => slot.Name == "Hotbuild land factory");
            string preference = "key." + binding.Name;
            bool hadPreference = PlayerPrefs.HasKey(preference);
            int previousPreference = PlayerPrefs.GetInt(preference);
            try
            {
                Bind(binding.Name, KeyCode.O);
                Keys.Clear();
                Key(binding.Name, binding.Key);
                Test.Check("22.20", Keys[binding.Name] == KeyCode.O && SlotKey(8) == "O" && PlayerPrefs.GetInt(preference) == (int)KeyCode.O,
                    $"the live {binding.Name} binding reloaded as {Keys[binding.Name]} instead of default {binding.Key}");
            }
            finally
            {
                if (hadPreference) PlayerPrefs.SetInt(preference, previousPreference);
                else PlayerPrefs.DeleteKey(preference);
                Keys.Clear();
            }

            CancelTool();
            Vector2 hydro = W.Map.Deposits.Single(d => d.Kind == DepositKind.Hydro).Pos;
            SetCameraCheckPointer(chart.Camera, hydro + Vector2.right * .5f);
            bool builtHydro = BuildContextDeposit(false);
            Command hydroOrder = FlushCameraCommands().FirstOrDefault();
            SetCameraCheckPointer(chart.Camera, deposits[0] + Vector2.up);
            bool builtMex = BuildContextDeposit(false);
            Command mexOrder = FlushCameraCommands().FirstOrDefault();
            Test.Check("22.19", builtHydro && builtMex && hydroOrder?.Text == W.Find(0, Role.Hydro).Id
                && mexOrder?.Text == extractor.Id && hydroOrder.Pos == hydro && mexOrder.Pos == deposits[0],
                $"context construction switched from {hydroOrder?.Text} at the hydro vent to {mexOrder?.Text} at the mass deposit");

            CheckProductionAndAssist(left, right);
        }

        void CheckProductionAndAssist(Unit left, Unit right)
        {
            Unit yard = W.Add(W.Find(0, Role.Factory, 1, Branch.Land), 0, new Vector2(129, 107));
            W.RebuildForCameraCheck();
            Spec tank = W.Find(0, Role.Tank);
            Spec scout = W.Find(0, Role.Scout);
            W.Issue(new Command { Kind = ActionKind.Train, Ids = new[] { yard.Id }, Text = tank.Id });
            W.Issue(new Command { Kind = ActionKind.Train, Ids = new[] { yard.Id }, Text = scout.Id });
            W.Issue(new Command { Kind = ActionKind.Train, Ids = new[] { yard.Id }, Text = tank.Id });
            W.Issue(new Command { Kind = ActionKind.RemoveProduction, Ids = new[] { yard.Id }, Value = 1 });
            Test.Check("22.16", yard.Queue.SequenceEqual(new[] { tank.Id, tank.Id }),
                $"deleting middle production left {yard.Queue.Count} orders, {string.Join(", ", yard.Queue)}");

            Selected.Clear();
            Selected.Add(right.Id);
            SetCameraCheckPointer(chartPrimary.Camera, yard.Pos);
            fieldPointerPixel = FieldUnitPixel(yard, chartPrimary.Camera);
            IssueContextOrder();
            var assist = FlushCameraCommands().FirstOrDefault();
            int assistTicks = 0;
            for (; assistTicks < 25 && right.Power <= 0; assistTicks++) W.Step(null);
            Test.Check("22.17", assist?.Kind == ActionKind.Assist && assist.Target == yard.Id &&
                right.First?.Kind == ActionKind.Assist && right.First.Target == yard.Id && right.Power > 0 && yard.Project > 0,
                $"context Assist targeted factory {yard.Id} and contributed {right.Power:F1} build power after {assistTicks} ticks");

            string beforeId = yard.Def.Id, desired = yard.Def.Upgrade;
            W.Issue(new Command { Kind = ActionKind.Stop, Ids = new[] { left.Id } });
            W.Issue(new Command { Kind = ActionKind.Upgrade, Ids = new[] { yard.Id }, Text = desired });
            int ticks = 0;
            for (; ticks < 1250 && yard.Def.Id != desired; ticks++)
            {
                W.Players[0].Mass = 1200;
                W.Players[0].Energy = 6000;
                W.Step(null);
            }
            Test.Check("22.15", yard.Def.Id == desired && yard.Def.Tier == 2 && yard.Upgrade.Length == 0 && beforeId != desired,
                $"factory refit completed in {ticks} ticks, changing {beforeId} to {yard.Def.Id} at tier {yard.Def.Tier}");
        }

        void SetCameraCheckPointer(Camera camera, Vector2 p)
        {
            fieldPointerCamera = camera;
            fieldPointerPixel = camera.WorldToScreenPoint(new Vector3(p.x, Mathf.Max(0, W.Map.Height(p)), p.y));
            fieldPointerInWorld = true;
            Cursor = W.Map.Clamp(ChartSurface(camera, fieldPointerPixel));
        }

        Command[] FlushCameraCommands()
        {
            Command[] result = pending.ToArray();
            pending.Clear();
            foreach (Command command in result) W.Issue(command);
            return result;
        }
    }

    public partial class World
    {
        internal void RebuildForCameraCheck() => Rebuild();
    }

    public sealed partial class Fleet
    {
        internal int CameraCheckModelCount => designs.Count;

        internal void CheckMovementTrails(Game game, Camera camera, Camera other)
        {
            Unit tank = world.Add(world.Specs["0.heavy2"], 0, new Vector2(110, 122));
            Unit rig = world.Add(world.Find(0, Role.Commander), 0, new Vector2(117, 122));
            Unit ship = world.Add(world.Find(0, Role.Frigate), 0, new Vector2(139, 122));
            Unit[] movers = { tank, rig, ship };
            void Advance(Vector2 direction, int ticks, float jump = 0)
            {
                for (int i = 0; i < ticks; i++)
                {
                    foreach (Unit u in movers)
                    {
                        u.Prev = u.Pos;
                        u.Velocity = direction * u.Def.Speed;
                        u.Pos += u.Velocity * World.Dt + Vector2.down * jump;
                        u.Facing = direction == Vector2.up ? 0 : 90;
                    }
                    world.Tick++;
                    Draw(game, camera, 1);
                }
            }

            Advance(Vector2.up, 7);
            var north = trailStamps.Take(trailCount).ToArray();
            int written = trailHead;
            Draw(game, other, 1);
            Test.Check("01.09", written > 0 && written == trailHead,
                $"Same frame produced {written} stamps in one view and {trailHead} total in two views");

            Advance(Vector2.right, 7);
            bool Turned(Unit u, Plume kind)
            {
                bool Match(TrailStamp s) => s.Source == u.Id && s.Kind == kind;
                var first = north.LastOrDefault(Match);
                var last = trailStamps.Take(trailCount).LastOrDefault(Match);
                return first.Lifetime > 0 && trailStamps.Take(trailCount).Contains(first)
                    && last.Born > first.Born && Quaternion.Angle(first.Rotation, last.Rotation) > 60;
            }
            bool wake = Turned(ship, Plume.Crest) && Turned(ship, Plume.Wash);
            bool tread = Turned(tank, Plume.Tread), step = Turned(rig, Plume.Step);
            Test.Check("01.03", wake && tread && step,
                $"Right turn left the original marks in place and rotated new ones. Wake {wake}, tread {tread}, step {step}");

            written = trailHead;
            Advance(Vector2.right, 1, 18);
            Advance(Vector2.zero, 1);
            var stateField = typeof(Batch).GetField("states", BindingFlags.Instance | BindingFlags.NonPublic);
            var states = (Vector4[])stateField.GetValue(trailBatch);
            Vector4 belt = states.FirstOrDefault(s => s.x == (int)Plume.Tread);
            var track = trailStamps.Take(trailCount).First(s => s.Kind == Plume.Tread && s.Seed == belt.w);
            float lastExpiry = trailStamps.Take(trailCount).Max(s => s.Born + s.Lifetime);
            world.Tick += Mathf.CeilToInt((track.Born + .78f * track.Lifetime - trailClock) / World.Dt);
            Draw(game, camera, 1);
            Vector4 faded = states.FirstOrDefault(s => s.x == belt.x && s.w == belt.w);
            world.Tick += Mathf.CeilToInt((lastExpiry - trailClock) / World.Dt) + 1;
            Draw(game, camera, 1);
            Test.Check("01.03", written == trailHead && faded.z > belt.z && faded.y > 0 && faded.y < belt.y && trailCount == 0,
                $"Jump and stop added {trailHead - written} stamps, tread opacity fell from {belt.y:F2} to {faded.y:F2}, {trailCount} marks remain");
        }
    }

    public sealed partial class Signals
    {
        static readonly FieldInfo cameraCheckCanvasMesh = typeof(SignalCanvas).GetField("mesh", BindingFlags.Instance | BindingFlags.NonPublic);
        static readonly FieldInfo cameraCheckVertices = typeof(SignalMesh).GetField("vertices", BindingFlags.Instance | BindingFlags.NonPublic);

        static List<Vector3> CheckVertices(SignalCanvas canvas) => (List<Vector3>)cameraCheckVertices.GetValue(cameraCheckCanvasMesh.GetValue(canvas));

        internal void CheckHealthBars(Game game, Camera camera, Unit tank)
        {
            using var frame = new CameraFrame();
            game.Health = true;
            world.Step(null);
            tank.Prev = tank.Pos;
            world.Hit(tank, tank.MaxHP * .5f);
            (float y, float fill) Bar(float alpha, bool selected = true, float detail = 1, bool crowded = false)
            {
                game.Alpha = alpha;
                frame.Begin(camera, game.ViewRect(camera));
                Vector3 position = Pose(tank, alpha);
                Vector2 point = frame.Canvas.Project(position);
                if (crowded) frame.SpaceFor(point);
                DrawVisibleUnit(game, detail, (1 - detail) * 1.45f, frame, tank, position, point, selected);
                var v = CheckVertices(frame.Canvas);
                return (v[^4].y, (v[^3].x - v[^4].x) / (v[^7].x - v[^8].x));
            }

            tank.PrevFacing = tank.Facing = camera.transform.eulerAngles.y;
            var straight = Bar(1);
            tank.Facing += 45;
            float turn = Mathf.Abs(Bar(1).y - straight.y);
            float selection = Mathf.Abs(Bar(1, selected: false).y - straight.y);
            float crowd = Mathf.Abs(Bar(1, false, .4f).y - Bar(1, false, .4f, crowded: true).y);
            Test.Check("01.08", turn < .01f && selection < .01f && crowd < .01f,
                $"Health bar shifted {turn:F2} pixels on a turn, {selection:F2} on deselection and {crowd:F2} when the icon compacted");

            tank.Y += 2;
            var start = Bar(0);
            var middle = Bar(.5f);
            var end = Bar(1);
            Test.Check("01.08", start.y > middle.y && middle.y > end.y && Mathf.Abs(start.y - 2 * middle.y + end.y) < .5f,
                $"Health bar rose through {start.y:F2}, {middle.y:F2}, {end.y:F2} across one tick");
            Test.Check("23.14", Mathf.Approximately(start.fill, 1) && Mathf.Abs(middle.fill - .75f) < .001f && Mathf.Abs(end.fill - .5f) < .001f,
                $"Health bar after damage measured {start.fill:P0}, {middle.fill:P0}, {end.fill:P0}");

            world.Step(null);
            tank.HP = tank.MaxHP;
            float repair = Bar(.5f, selected: false).fill;
            Test.Check("23.14", Mathf.Abs(repair - .75f) < .001f, $"Unselected bar stayed visible at {repair:P0} during repair");
        }

        internal Rect CheckSelectionBox(Game game, Camera camera, Unit unit, float detail)
        {
            using var frame = new CameraFrame();
            Rect area = game.ViewRect(camera);
            frame.Begin(camera, area);
            Vector3 position = Pose(unit, game.Alpha);
            Vector2 point = frame.Canvas.Project(position);
            DrawVisibleUnit(game, detail, IconOpacity(detail), frame, unit, position, point, false);
            int iconVertices = CheckVertices(frame.Canvas).Count;
            frame.Begin(camera, area);
            DrawVisibleUnit(game, detail, IconOpacity(detail), frame, unit, position, point, true);

            var model = fleet.SelectionPose(unit.Id).Value;
            var ground = new Plane(model.rotation * Vector3.up, model.position);
            var inverse = Quaternion.Inverse(model.rotation);
            Vector2 OnHull(Vector3 p)
            {
                Ray ray = camera.ViewportPointToRay(new Vector3(p.x / area.width, 1 - p.y / area.height, 0));
                if (!ground.Raycast(ray, out float distance)) throw new InvalidOperationException("Corner missed footprint plane");
                Vector3 offset = inverse * (ray.GetPoint(distance) - model.position);
                return new Vector2(offset.x, offset.z);
            }
            var vertices = CheckVertices(frame.Canvas).Skip(iconVertices).Select(OnHull).ToArray();
            var box = Rect.MinMaxRect(vertices.Min(v => v.x), vertices.Min(v => v.y), vertices.Max(v => v.x), vertices.Max(v => v.y));
            bool open = vertices.Length == 64 && vertices.All(v =>
                Mathf.Abs(v.x - box.center.x) > box.width * .1f && Mathf.Abs(v.y - box.center.y) > box.height * .1f);
            foreach (float x in new[] { box.xMin, box.xMax })
            foreach (float y in new[] { box.yMin, box.yMax })
                open &= vertices.Any(v => Mathf.Abs(v.x - x) < .002f && Mathf.Abs(v.y - y) < .002f);
            Test.Check("01.08", open, $"Selected {unit.Role} has four open corners at zoom {camera.orthographicSize:F1}");
            return box;
        }

        internal void CheckCameraSignals(Game game, Camera camera, Unit tank, Unit engineer, float closeDetail, float strategicDetail)
        {
            using var frame = new CameraFrame();
            Rect area = game.ViewRect(camera);
            game.Health = game.Labels = game.Ranges = game.Sensors = game.Paths = game.Economy = false;
            game.Selected.Clear();
            game.CancelTool();
            selectedIds.Clear();

            frame.Begin(camera, area);
            DrawUnits(game, closeDetail, frame);
            int closeIcons = CheckVertices(frame.Canvas).Count;
            frame.Begin(camera, area);
            DrawUnits(game, strategicDetail, frame);
            int farIcons = CheckVertices(frame.Canvas).Count;
            Test.Check("01.03", closeIcons == 0 && farIcons > 50,
                $"strategic signal pass contributes {farIcons} icon vertices after the tactical pass contributed {closeIcons}");

            Vector2 icon = new Vector2(120, 140);
            frame.Begin(camera, area);
            SignalGlyph.Unit(frame.Canvas, icon, tank.Def, 11, Teal, NearBlack);
            Vector3[] tankGlyph = CheckVertices(frame.Canvas).ToArray();
            frame.Begin(camera, area);
            SignalGlyph.Unit(frame.Canvas, icon, engineer.Def, 11, Teal, NearBlack);
            Vector3[] engineerGlyph = CheckVertices(frame.Canvas).ToArray();
            Test.Check("01.04", tankGlyph.Length > 30 && engineerGlyph.Length > 30 && !tankGlyph.SequenceEqual(engineerGlyph),
                $"actual strategic tank and engineer signs contain {tankGlyph.Length} and {engineerGlyph.Length} vertices with different silhouettes");

            Vector3[] Glyph(string id, bool compact)
            {
                frame.Begin(camera, area);
                SignalGlyph.Unit(frame.Canvas, icon, world.Specs[id], 7, Teal, NearBlack, compact: compact);
                return CheckVertices(frame.Canvas).ToArray();
            }
            var experimentals = world.Specs.Values.Where(d => d.Tier == 4).ToArray();
            var families = new[]
            {
                new[] { "0.land1", "0.air1", "0.naval1", "0.tidal2", "0.turret1" },
                new[] { "0.scout1", "0.tank1", "0.engineer1", "0.commander" },
                new[] { "0.frigate1", "0.submarine1", "1.destroyer2", "0.mobilesonar2" },
                new[] { "0.airscout1", "0.fighter1", "0.bomber1", "0.transport1" },
                experimentals.Select(d => d.Id).ToArray()
            };
            var outlines = families.Select(group => Glyph(group[0], true)).ToArray();
            bool distinct = true;
            for (int i = 0; i < families.Length; i++)
            {
                distinct &= outlines.Take(i).All(other => !outlines[i].SequenceEqual(other));
                distinct &= families[i].Skip(1).All(id => Glyph(id, true).SequenceEqual(outlines[i]));
            }
            Test.Check("01.04", distinct,
                "Compact markers distinguish buildings, land, sea, air and experimentals.");
            Test.Check("01.04", families.All(group => !Glyph(group[0], false).SequenceEqual(Glyph(group[1], false))) &&
                !Glyph("0.scout1", false).SequenceEqual(Glyph("0.airscout1", false)),
                "Full icons distinguish roles inside each silhouette and separate land and air scouts.");

            var rim = outlines[^1].Select(v => (Vector2)v - icon).Where(v => v.magnitude > 2.5f).Distinct().ToArray();
            Test.Check("01.04", rim.Length >= 12 && rim.All(v => Mathf.Abs(v.magnitude - 3) < .01f),
                "Every experimental shares a circular outline, including structures and mobile factories.");
            foreach (var faction in experimentals.GroupBy(d => d.Faction))
            {
                var marks = faction.Select(d => Glyph(d.Id, false).Skip(outlines[^1].Length).ToArray()).ToArray();
                Test.Check("01.04", marks.All(m => m.Length > 0 && m.All(v => ((Vector2)v - icon).magnitude < 7)) &&
                    marks.All(m => marks.Count(other => m.SequenceEqual(other)) == 1),
                    $"Faction {faction.Key} has {marks.Length} distinct experimental marks inside the circle.");
            }

            // Compare the sensor marks independently of their tier pips.
            Vector3[] SensorMark(string id) => Glyph(id, false).Skip(Glyph(id, true).Length)
                .Where(v => v.y <= icon.y + 7).ToArray();
            float MarkAspect(string id)
            {
                var mark = SensorMark(id);
                return (mark.Max(v => v.x) - mark.Min(v => v.x)) / (mark.Max(v => v.y) - mark.Min(v => v.y));
            }
            Test.Check("01.04", Glyph("0.radar1", true).SequenceEqual(Glyph("0.sonar1", true)) &&
                MarkAspect("0.sonar1") > 1.25f * MarkAspect("0.radar1"),
                "Radar and sonar share the building outline but the wave is wider than the upright antenna.");
            var omni = SensorMark("0.omni3");
            Test.Check("01.04", omni.Length > 0 && !omni.SequenceEqual(SensorMark("0.radar1")) &&
                !omni.SequenceEqual(SensorMark("0.sonar1")),
                "Omni has its own mark even without its tier pips.");

            Spec tierTwo = world.Find(0, Role.Tank, 2);
            frame.Begin(camera, area);
            SignalGlyph.Unit(frame.Canvas, icon, tierTwo, 11, Teal, NearBlack);
            int pipVertices = CheckVertices(frame.Canvas).Count(v => v.y > icon.y + 11);
            Test.Check("01.05", tankGlyph.Count(v => v.y > icon.y + 11) == 0 && pipVertices == 16,
                $"tier-two icon adds {pipVertices / 8} tier pips below its shape while tier one has none");

            game.Selected.Add(tank.Id);
            selectedIds.Add(tank.Id);
            (Vector3[] vertices, Color fill) StrategicIcon(float detail, bool selected, bool crowded)
            {
                frame.Begin(camera, area);
                var position = Pose(tank, game.Alpha);
                var point = frame.Canvas.Project(position);
                if (crowded) frame.SpaceFor(point);
                DrawVisibleUnit(game, detail, IconOpacity(detail), frame, tank, position, point, selected);
                var mesh = ((SignalMesh)cameraCheckCanvasMesh.GetValue(frame.Canvas)).Upload();
                return (mesh.vertices, mesh.colors32[0]);
            }
            foreach (float detail in new[] { .6f, strategicDetail })
            {
                var idleIcon = StrategicIcon(detail, false, false);
                var litIcon = StrategicIcon(detail, true, false);
                Test.Check("01.08", idleIcon.vertices.SequenceEqual(litIcon.vertices) && litIcon.fill.a == 1
                    && litIcon.fill.grayscale > idleIcon.fill.grayscale + .4f,
                    $"Selection lights the icon fill without adding corners at {IconOpacity(detail):P0} base icon opacity");
            }
            selectedIds.Add(engineer.Id);
            var idleDot = StrategicIcon(strategicDetail, false, true);
            var litDot = StrategicIcon(strategicDetail, true, true);
            selectedIds.Remove(engineer.Id);
            Test.Check("01.08", litDot.vertices.Length < tankGlyph.Length && idleDot.vertices.SequenceEqual(litDot.vertices)
                && litDot.fill.grayscale > idleDot.fill.grayscale + .4f,
                "Overlapping group members light their compact markers without adding corners");
            frame.Begin(camera, area);
            DrawTactical(game, camera, 0, frame);
            int noOverlay = CheckVertices(frame.Canvas).Count;
            frame.Begin(camera, area);
            game.Ranges = true;
            DrawTactical(game, camera, 0, frame);
            int weapons = CheckVertices(frame.Canvas).Count - noOverlay;
            frame.Begin(camera, area);
            game.Ranges = false;
            game.Sensors = true;
            DrawTactical(game, camera, 0, frame);
            int sensors = CheckVertices(frame.Canvas).Count - noOverlay;
            Test.Check("01.14 01.15", weapons >= 256 && sensors >= 256,
                $"weapon-only and intelligence-only toggles added {weapons} and {sensors} vertices to the actual tactical overlay mesh");

            game.Sensors = false;
            world.Issue(new Command { Kind = ActionKind.Move, Ids = new[] { tank.Id }, Pos = new Vector2(183, 135), Append = true });
            frame.Begin(camera, area);
            game.Paths = true;
            DrawTactical(game, camera, 0, frame);
            int paths = CheckVertices(frame.Canvas).Count - noOverlay;
            Test.Check("01.16", tank.Orders.Count == 2 && paths > 30,
                $"two real movement queue entries added {paths} vertices of rendered route and waypoint geometry");

            game.Selected.Clear();
            game.Selected.Add(engineer.Id);
            game.Paths = false;
            frame.Begin(camera, area);
            DrawSelectedCues(game, frame);
            int idle = CheckVertices(frame.Canvas).Count;
            game.Arm(ActionKind.Build, world.Find(0, Role.Generator));
            frame.Begin(camera, area);
            DrawSelectedCues(game, frame);
            int buildRange = CheckVertices(frame.Canvas).Count - idle;
            Test.Check("22.09", buildRange == 128,
                $"arming construction on an engineer created {buildRange / 4} dashes in the live build reach ring");
            game.CancelTool();

            Vector2 here = new Vector2(127, 142);
            world.Issue(new Command { Kind = ActionKind.Ping, Pos = here, Player = 0, Text = "Secure landing" });
            world.Issue(new Command { Kind = ActionKind.Ping, Pos = here + Vector2.right * 6, Player = 1, Text = "Future battery", Value = 1 });
            world.Issue(new Command { Kind = ActionKind.Ping, Pos = here + Vector2.up * 5, Player = 2, Text = "Opposing marker" });
            game.Labels = true;
            frame.Begin(camera, area);
            DrawPings(game, frame);
            string[] initial = frame.Labels.Select(label => label.Text).ToArray();
            int previousTick = world.Tick;
            world.Tick += 70;
            frame.Begin(camera, area);
            DrawPings(game, frame);
            string[] surviving = frame.Labels.Select(label => label.Text).ToArray();
            world.Tick = previousTick;
            Test.Check("01.17", initial.SequenceEqual(new[] { "Secure landing", "Future battery" })
                && surviving.SequenceEqual(new[] { "Future battery" }),
                $"initial labels were {string.Join(", ", initial)}; at seven seconds only {string.Join(", ", surviving)} remained, no hostile marker");
        }
    }
}
