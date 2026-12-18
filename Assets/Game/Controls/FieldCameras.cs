using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tide
{
    public partial class Game
    {
        public readonly List<Camera> Views = new List<Camera>(2);
        public Vector2 Cursor { get; private set; }

        sealed class ChartCamera
        {
            public Camera Camera;
            public Vector2 Center;
            public Vector2 Destination;
            public float Zoom = 30, DesiredZoom = 30;
            public float Yaw = 180, DesiredYaw = 180;
            public float Pitch = 60, DesiredPitch = 60;
            public Vector2 FireOffset;
            public float ShockZoom;
            public int FireFrame = -1;
            public bool ZoomPinned;
            public Vector2 ZoomPixel, ZoomAnchor;
        }

        readonly struct CameraMark
        {
            public readonly Vector2 Position;
            public readonly float Zoom, Yaw, Pitch;

            public CameraMark(ChartCamera chart)
            {
                Position = chart.Destination;
                Zoom = chart.DesiredZoom;
                Yaw = chart.DesiredYaw;
                Pitch = chart.DesiredPitch;
            }
        }

        readonly CameraMark?[] chartMarks = new CameraMark?[4];
        ChartCamera chartPrimary, chartSecondary, chartPilot, chartPan;
        bool chartExternal;
        Vector2 chartMousePrevious, chartPanAnchor;
        float FieldTop => BroadcastView ? 96 : 62;
        float FieldBottom => BroadcastView || Hot && !Replay && !Observing && !InLesson ? Height : HudBottom;

        public void SetupViews()
        {
            CloseViews();
            System.Array.Clear(chartMarks, 0, chartMarks.Length);
            ResetFieldOrders();
            if (W == null) return;

            var center = Vector2.one * (W.Size * .5f);
            int player = Local >= 0 ? Local : Mathf.Max(0, Viewer);
            if (player < W.Players.Length)
            {
                Unit start = W.Get(W.Players[player].Commander);
                if (start != null) center = start.Pos;
            }

            chartPrimary = MakeChartCamera("Field camera", center);
            chartPrimary.Camera.gameObject.tag = "MainCamera";
            chartPrimary.Camera.gameObject.AddComponent<AudioListener>();
            chartPilot = chartPrimary;
            RenderPipelineManager.beginCameraRendering += ApplyFireOffset;
            RenderPipelineManager.endCameraRendering += RestoreFieldView;
            RelayoutCharts();
        }

        ChartCamera MakeChartCamera(string name, Vector2 center)
        {
            var host = new GameObject(name);
            host.transform.SetParent(transform, false);
            var camera = host.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(16, 37, 52, 255);
            camera.nearClipPlane = 1;
            camera.farClipPlane = Mathf.Max(500, W.Size * 5);
            camera.allowMSAA = true;
            camera.allowHDR = false;
            camera.depth = Views.Count;
            Views.Add(camera);
            return new ChartCamera { Camera = camera, Center = center, Destination = center };
        }

        void CaptureFireOffset(Camera camera)
        {
            var chart = camera == chartPrimary?.Camera ? chartPrimary : chartSecondary;
            if (chart == null || chart.Camera != camera) return;
            chart.FireOffset = Vector2.zero;
            chart.ShockZoom = 0;
            chart.FireFrame = Time.frameCount;
            if (camera.orthographic || chart.Zoom >= 38 || Menu || panel >= 0 ||
                (fleet.Responses.Count == 0 && signals.Impacts.Count == 0) ||
                chartPan == chart || chart.ZoomPinned || fieldGesture != null || Blueprint != null || Tool.HasValue ||
                Mathf.Abs(chart.Zoom - chart.DesiredZoom) > .04f || (chart.Center - chart.Destination).sqrMagnitude > .01f ||
                Input.GetMouseButton(0) || Input.GetMouseButton(1)) return;

            float bottom = camera.targetDisplay == 0 ? 1 - FieldBottom / Height : 0;
            float top = camera.targetDisplay == 0 ? 1 - FieldTop / Height : 1;
            float Proximity(Vector3 point, out float u)
            {
                Vector3 projected = camera.WorldToViewportPoint(point);
                u = 2 * projected.x - 1;
                if (projected.z < camera.nearClipPlane || projected.z > camera.farClipPlane ||
                    projected.x <= 0 || projected.x >= 1 || projected.y <= bottom || projected.y >= top) return 0;
                float v = 2 * (projected.y - bottom) / (top - bottom) - 1;
                return Mathf.Clamp01(1 - Mathf.Max(u * u, v * v));
            }

            Vector3 right = camera.transform.right;
            Vector3 up = camera.transform.up;
            float energy = 0;
            Vector2 impulse = Vector2.zero;
            foreach (var (unit, port, pose) in fleet.Responses)
            {
                if (pose.Age >= .26f || pose.Force < .08f || unit.Cloaked ||
                    pose.Kind == ShotKind.Bomb || pose.Kind == ShotKind.Torpedo || pose.Kind == ShotKind.AntiTorpedo) continue;
                float proximity = Proximity(port.Point, out _);
                if (proximity <= 0) continue;
                float force = pose.Force * (.38f + .62f * pose.Force) * proximity;
                if (pose.Kind != ShotKind.Shell && pose.Kind != ShotKind.Bolt) force *= .52f;
                float envelope = Mathf.Exp(-15 * pose.Age) * (1 - Mathf.SmoothStep(0, 1, (pose.Age - .16f) * 10));
                Vector2 direction = new Vector2(Vector3.Dot(right, port.Direction), Vector3.Dot(up, port.Direction));
                impulse += (direction * .77f + Vector2.up * .43f) * (force * envelope * Mathf.Sin(41 * pose.Age));
                energy += force * envelope;
            }
            // Keep massed salvos bounded and let a distant gun's impact move only the view that saw it.
            Vector2 shock = Vector2.zero;
            if (!Paused)
                foreach (var (point, age, strength) in signals.Impacts)
                {
                    float falloff = strength * Proximity(point, out float side) * Mathf.Exp(-9 * age);
                    Vector2 offset = new Vector2(-side * Mathf.Sin(52 * age), Mathf.Sin(37 * age)) * (7.5f * falloff);
                    if (offset.sqrMagnitude > shock.sqrMagnitude) shock = offset;
                    // A short push followed by a weaker rebound. Overlapping impacts never stack.
                    float pulse = .026f * falloff * Mathf.Sin(2 * Mathf.PI * age / .32f);
                    if (Mathf.Abs(pulse) > Mathf.Abs(chart.ShockZoom)) chart.ShockZoom = pulse;
                }
            float zoom = Mathf.InverseLerp(38, 12, chart.Zoom);
            chart.ShockZoom *= zoom;
            Vector2 recoil = Vector2.ClampMagnitude(impulse * (7 / Mathf.Max(1, energy)), 4);
            chart.FireOffset = Vector2.ClampMagnitude(recoil + shock, 6) * zoom;
        }

        Camera offsetCamera;

        void ApplyFireOffset(ScriptableRenderContext context, Camera camera)
        {
            var chart = camera == chartPrimary?.Camera ? chartPrimary : chartSecondary;
            if (chart == null || chart.Camera != camera || chart.FireFrame != Time.frameCount ||
                (chart.FireOffset.sqrMagnitude < .001f && Mathf.Abs(chart.ShockZoom) < .0001f)) return;
            Matrix4x4 projection = camera.projectionMatrix;
            projection.m00 *= 1 + chart.ShockZoom;
            projection.m11 *= 1 + chart.ShockZoom;
            projection.m02 -= 2 * chart.FireOffset.x / (900 * camera.aspect);
            projection.m12 -= 2 * chart.FireOffset.y / 900;
            camera.projectionMatrix = projection;
            offsetCamera = camera;
        }

        void RestoreFieldView(ScriptableRenderContext context, Camera camera)
        {
            if (camera != offsetCamera) return;
            camera.ResetProjectionMatrix();
            offsetCamera = null;
        }

        public void CloseViews()
        {
            RenderPipelineManager.beginCameraRendering -= ApplyFireOffset;
            RenderPipelineManager.endCameraRendering -= RestoreFieldView;
            offsetCamera = null;
            foreach (Camera camera in Views)
            {
                if (camera == null) continue;
                RetireChart(camera);
            }

            Views.Clear();
            chartPilot = chartPrimary = chartSecondary = chartPan = null;
            chartExternal = false;
        }

        static void RetireChart(Camera camera)
        {
            camera.enabled = false;
            var listener = camera.GetComponent<AudioListener>();
            if (listener != null) listener.enabled = false;
            if (Application.isPlaying) Destroy(camera.gameObject);
            else DestroyImmediate(camera.gameObject);
        }

        void RelayoutCharts()
        {
            bool split = chartSecondary != null && !chartExternal;
            chartPrimary.Camera.rect = new Rect(0, 0, split ? .5f : 1, 1);
            if (chartSecondary != null)
            {
                chartSecondary.Camera.targetDisplay = chartExternal ? 1 : 0;
                chartSecondary.Camera.rect = split ? new Rect(.5f, 0, .5f, 1) : new Rect(0, 0, 1, 1);
                ApplyChart(chartSecondary);
            }

            ApplyChart(chartPrimary);
        }

        void CycleChartLayout(bool external)
        {
            if (external && Display.displays.Length < 2)
            {
                Toast("No second display detected");
                return;
            }

            chartPan = null;
            CancelFieldGesture();
            if (chartSecondary != null && chartExternal == external)
            {
                Camera retiring = chartSecondary.Camera;
                Views.Remove(retiring);
                RetireChart(retiring);
                chartSecondary = null;
                chartExternal = false;
                chartPilot = chartPrimary;
            }
            else
            {
                if (chartSecondary == null)
                {
                    chartSecondary = MakeChartCamera("Operations camera", chartPrimary.Center);
                    chartSecondary.Zoom = chartSecondary.DesiredZoom = Mathf.Max(43, chartPrimary.Zoom * 1.45f);
                    chartSecondary.Yaw = chartSecondary.DesiredYaw = chartPrimary.Yaw;
                    chartSecondary.Pitch = chartSecondary.DesiredPitch = chartPrimary.Pitch;
                }

                chartExternal = external;
                if (external && !Display.displays[1].active) Display.displays[1].Activate();
            }

            RelayoutCharts();
        }

        public void Focus(Vector2 pos)
        {
            if (chartPilot == null || W == null) return;
            chartPilot.Destination = W.Map.Clamp(pos);
            chartPilot.ZoomPinned = false;
        }

        float OverviewHeight => W.Map.PeakHeight > 160 ? W.Map.PeakHeight * .5f : 0;

        float ChartFit(ChartCamera chart)
        {
            float half = W.Size * .5f;
            float angle = chart.DesiredYaw * Mathf.Deg2Rad;
            float sides = Mathf.Abs(Mathf.Cos(angle)) + Mathf.Abs(Mathf.Sin(angle));
            float pitch = chart.DesiredPitch * Mathf.Deg2Rad;
            float projectedHeight = half * sides * Mathf.Sin(pitch);
            projectedHeight += (W.Map.PeakHeight - OverviewHeight) * Mathf.Cos(pitch);
            if (chart.Camera.targetDisplay == 0) projectedHeight *= Height / Mathf.Max(1, FieldBottom - FieldTop);
            return Mathf.Max(36, Mathf.Max(projectedHeight, half * sides / chart.Camera.aspect) * 1.1f + 18);
        }

        void ApplyChart(ChartCamera chart)
        {
            Camera camera = chart.Camera;
            int display = camera.targetDisplay;
            bool attached = display > 0 && display < Display.displays.Length;
            float width = attached ? Display.displays[display].renderingWidth : Screen.width;
            float height = attached ? Display.displays[display].renderingHeight : Screen.height;
            camera.aspect = Mathf.Max(.15f, width * camera.rect.width / Mathf.Max(1, height * camera.rect.height));
            camera.orthographicSize = chart.Zoom;
            float zoom = chart.Zoom;
            float fit = ChartFit(chart);
            float overview = Mathf.Min(190, fit);
            float flatten = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Mathf.Min(70, overview * .5f), overview, zoom));
            float slope = Mathf.Tan(Mathf.Min(24, chart.Pitch - 6) * Mathf.Deg2Rad) * (1 - flatten);
            camera.orthographic = slope < .0016f;

            Quaternion orientation = Quaternion.Euler(chart.Pitch, chart.Yaw, 0);
            Vector3 forward = orientation * Vector3.forward;
            Vector3 up = orientation * Vector3.up;
            float shift = display == 0 ? zoom * (Height - FieldBottom - FieldTop) / Mathf.Max(1, Height) : 0;
            float local = Mathf.Max(0, W.Map.Height(chart.Center)) + Mathf.Max(0, 23 - zoom) * .17f;
            float heightAtFocus = W.Map.PeakHeight > 160
                ? Mathf.Lerp(local, OverviewHeight, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(80, fit, zoom)))
                : Mathf.Lerp(local, 0, flatten);
            Vector3 target = new Vector3(chart.Center.x, heightAtFocus, chart.Center.y);
            Vector3 pivot = target - up * shift;
            float distance;
            if (camera.orthographic)
            {
                float clearPeak = (W.Map.PeakHeight - pivot.y + zoom * up.y + 2) / -forward.y;
                distance = Mathf.Max(360, clearPeak);
            }
            else
            {
                distance = zoom / slope;
                for (int i = 0; i < 3; i++)
                {
                    Vector3 eye = pivot - forward * distance;
                    float clearance = Mathf.Max(0, W.Map.Height(new Vector2(eye.x, eye.z))) + 5;
                    if (eye.y + .001f >= clearance) break;
                    if (i == 2) clearance = W.Map.PeakHeight + 5;
                    distance = (clearance - pivot.y) / -forward.y;
                }
                camera.fieldOfView = 2 * Mathf.Atan(zoom / distance) * Mathf.Rad2Deg;
            }
            float near = Mathf.Max(1, distance - (W.Map.PeakHeight + zoom * 2 + 45) / -forward.y);
            if (near < camera.nearClipPlane) camera.nearClipPlane = near;
            camera.farClipPlane = distance + Mathf.Max(500, W.Size * 5 + W.Map.PeakHeight);
            camera.nearClipPlane = near;
            camera.transform.SetPositionAndRotation(pivot - forward * distance, orientation);
        }

        ChartCamera ChartAtPointer(out Vector2 pixel)
        {
            pixel = WindowPixel;
            if (chartSecondary == null) return chartPrimary;
            if (!chartExternal) return chartSecondary.Camera.pixelRect.Contains(pixel) ? chartSecondary : chartPrimary;
            Vector3 relative = Display.RelativeMouseAt(Input.mousePosition);
            if (Mathf.RoundToInt(relative.z) != 1) return chartPrimary;

            pixel = relative;
            return chartSecondary;
        }

        Vector2 ChartSurface(Camera camera, Vector2 pixel)
        {
            Ray ray = camera.ScreenPointToRay(pixel);
            float far = -ray.origin.y / ray.direction.y;
            Vector3 sea = ray.GetPoint(far);
            float near = Mathf.Max(0, far - (W.Map.PeakHeight + .1f) / -ray.direction.y);
            float across = (far - near) * new Vector2(ray.direction.x, ray.direction.z).magnitude;
            int samples = Mathf.Clamp(Mathf.CeilToInt(across / Mathf.Max(.5f, W.Map.HeightSampleSpacing * .5f)), 9, 512);
            for (int i = 1; i <= samples; i++)
            {
                float distance = Mathf.Lerp(near, far, (float)i / samples);
                Vector3 probe = ray.GetPoint(distance);
                float altitude = Mathf.Max(0, W.Map.Height(new Vector2(probe.x, probe.z)));
                if (probe.y > altitude) continue;

                float lo = Mathf.Lerp(near, far, (float)(i - 1) / samples);
                float hi = distance;
                for (int j = 0; j < 11; j++)
                {
                    float mid = (lo + hi) * .5f;
                    probe = ray.GetPoint(mid);
                    altitude = Mathf.Max(0, W.Map.Height(new Vector2(probe.x, probe.z)));
                    if (probe.y > altitude) lo = mid;
                    else hi = mid;
                }

                sea = ray.GetPoint(hi);
                break;
            }

            return new Vector2(sea.x, sea.z);
        }

        bool ChartShift => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        bool ChartAlt => Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
        bool ChartControl => Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)
            || Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand);

        bool CameraChord(bool space) => !DirectKeys || space;
        KeyCode SplitKey => DirectKeys ? KeyCode.Backslash : KeyCode.Tab;

        void UpdateChartHotkeys()
        {
            if (Key("Toggle split view", SplitKey))
            {
                if (ChartControl && chartSecondary != null)
                    chartPilot = chartPilot == chartPrimary ? chartSecondary : chartPrimary;
                else if (!ChartControl)
                    CycleChartLayout(ChartShift);
            }

            if (Hot && (Input.GetKeyDown(KeyCode.Home) && chartSecondary == null || Input.GetKeyDown(KeyCode.End) && chartSecondary != null))
                CycleChartLayout(chartSecondary != null && chartExternal);
            if (Hot ? Input.GetKeyDown(KeyCode.Backspace) : Key("Frame battlefield", KeyCode.Home))
                FrameChart(chartPilot);

            for (int i = 0; i < chartMarks.Length; i++)
            {
                if (Hot && i < 2 && !ChartControl) continue;
                if (!Key("Camera bookmark " + (i + 1), KeyCode.Alpha1 + i) || !ChartAlt || ChartShift) continue;
                BookmarkChart(chartPilot, i, ChartControl);
            }
        }

        void FrameChart(ChartCamera chart)
        {
            chart.Destination = Vector2.one * (W.Size * .5f);
            chart.DesiredZoom = ChartFit(chart);
            chart.ZoomPinned = false;
        }

        void BookmarkChart(ChartCamera chart, int slot, bool save)
        {
            if (save)
            {
                chartMarks[slot] = new CameraMark(chart);
                Toast("Camera bookmark " + (slot + 1) + " saved");
            }
            else if (chartMarks[slot] is CameraMark mark)
            {
                chart.Destination = mark.Position;
                chart.DesiredYaw = mark.Yaw;
                chart.DesiredPitch = mark.Pitch;
                chart.DesiredZoom = Mathf.Clamp(mark.Zoom, 6, ChartFit(chart));
                chart.ZoomPinned = false;
            }
        }

        void DriveChart(ChartCamera hovered, Vector2 pixel, bool worldPointer, bool active)
        {
            if (!active)
            {
                chartPan = null;
                return;
            }

            if (worldPointer && (pixel != chartMousePrevious || Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)))
                chartPilot = hovered;
            chartMousePrevious = pixel;
            UpdateChartHotkeys();

            float dt = Time.unscaledDeltaTime;
            ChartCamera pilot = chartPilot;
            if (!ChartAlt && !ChartControl)
            {
                bool pan = CameraChord(Input.GetKey(KeyCode.Space));
                if (Input.GetKey(KeyCode.LeftArrow) || pan && ChartHeld("Pan west", KeyCode.A)) PanChart(pilot, -Vector2.right, dt);
                if (Input.GetKey(KeyCode.RightArrow) || pan && ChartHeld("Pan east", KeyCode.D)) PanChart(pilot, Vector2.right, dt);
                if (Input.GetKey(KeyCode.DownArrow) || pan && ChartHeld("Pan south", KeyCode.S)) PanChart(pilot, -Vector2.up, dt);
                if (Input.GetKey(KeyCode.UpArrow) || pan && ChartHeld("Pan north", KeyCode.W)) PanChart(pilot, Vector2.up, dt);
                float yaw = 0, pitch = 0;
                if (pan && ChartHeld("Orbit left", KeyCode.Q)) yaw -= 72 * dt;
                if (pan && ChartHeld("Orbit right", KeyCode.E)) yaw += 72 * dt;
                if (ChartHeld("Tilt up", KeyCode.RightBracket)) pitch += 52 * dt;
                if (ChartHeld("Tilt down", KeyCode.LeftBracket)) pitch -= 52 * dt;
                RotateChart(pilot, yaw, pitch);
            }

            if (chartPan != null && !Input.GetMouseButton(2)) chartPan = null;
            if (!worldPointer || hovered == null || !Views.Contains(hovered.Camera)) return;
            if (Input.GetMouseButtonDown(2))
            {
                chartPan = hovered;
                chartPilot = hovered;
                chartPanAnchor = ChartSurface(hovered.Camera, pixel);
                hovered.Center = hovered.Destination = W.Map.Clamp(hovered.Center);
                hovered.ZoomPinned = false;
            }

            if (chartPan == hovered) PinChart(hovered, pixel, chartPanAnchor);

            float wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) > .001f) ZoomChart(hovered, pixel, wheel * (Hot ? zoomFactor : 1));
        }

        void ZoomChart(ChartCamera chart, Vector2 pixel, float wheel)
        {
            chart.DesiredZoom = Mathf.Clamp(chart.DesiredZoom * Mathf.Exp(-wheel * .19f), 6, ChartFit(chart));
            chart.ZoomPinned = true;
            chart.ZoomPixel = pixel;
            chart.ZoomAnchor = ChartSurface(chart.Camera, pixel);
        }

        void PinChart(ChartCamera chart, Vector2 pixel, Vector2 anchor)
        {
            float altitude = Mathf.Max(0, W.Map.Height(anchor));
            for (int i = 0; i < 3; i++)
            {
                Ray ray = chart.Camera.ScreenPointToRay(pixel);
                Vector3 hit = ray.GetPoint((altitude - ray.origin.y) / ray.direction.y);
                Vector2 center = W.Map.Clamp(chart.Center + anchor - new Vector2(hit.x, hit.z));
                Vector2 delta = center - chart.Center;
                if (delta.sqrMagnitude < .000001f) break;
                chart.Center = center;
                chart.Destination = W.Map.Clamp(chart.Destination + delta);
                ApplyChart(chart);
            }
        }

        static void RotateChart(ChartCamera chart, float yaw, float pitch)
        {
            chart.DesiredYaw += yaw;
            chart.DesiredPitch = Mathf.Clamp(chart.DesiredPitch + pitch, 14, 88);
        }

        bool ChartHeld(string action, KeyCode fallback)
        {
            return Input.GetKey(Binding(action, fallback));
        }

        void PanChart(ChartCamera chart, Vector2 axis, float dt)
        {
            float yaw = chart.DesiredYaw * Mathf.Deg2Rad;
            Vector2 direction = new Vector2(axis.x * Mathf.Cos(yaw) + axis.y * Mathf.Sin(yaw),
                -axis.x * Mathf.Sin(yaw) + axis.y * Mathf.Cos(yaw));
            chart.Destination = W.Map.Clamp(chart.Destination + direction * (chart.Zoom * 1.65f + 7) * dt);
            chart.ZoomPinned = false;
        }

        void SmoothChart(ChartCamera chart, float dt)
        {
            if (chart == null) return;
            float smoothing = 1 - Mathf.Exp(-dt * 14);
            bool pin = chart.ZoomPinned && Mathf.Abs(chart.Zoom - chart.DesiredZoom) > .005f;
            bool moving = chart.Center != chart.Destination || Mathf.Abs(Mathf.DeltaAngle(chart.Yaw, chart.DesiredYaw)) > .001f
                || Mathf.Abs(chart.Pitch - chart.DesiredPitch) > .001f;
            chart.Yaw = Mathf.LerpAngle(chart.Yaw, chart.DesiredYaw, smoothing);
            chart.Pitch = Mathf.Lerp(chart.Pitch, chart.DesiredPitch, smoothing);
            chart.Center = Vector2.Lerp(chart.Center, chart.Destination, smoothing);
            if (pin && moving)
            {
                ApplyChart(chart);
                chart.ZoomAnchor = ChartSurface(chart.Camera, chart.ZoomPixel);
            }
            chart.Zoom = Mathf.Lerp(chart.Zoom, chart.DesiredZoom, smoothing);
            ApplyChart(chart);
            if (pin) PinChart(chart, chart.ZoomPixel, chart.ZoomAnchor);
            else chart.ZoomPinned = false;
        }

        void DrawChartChrome()
        {
            if (chartSecondary == null) return;
            if (!chartExternal)
            {
                float middle = Width * .5f;
                Ink.Box(new Rect(middle - 1, FieldTop, 2, FieldBottom - FieldTop), Ink.Fade(Ink.Cyan, .42f));
                DrawChartTag(new Vector2(BroadcastView ? 16 : HudCorner.xMax + 9, FieldTop + 14), "FIELD", chartPrimary == chartPilot);
                DrawChartTag(new Vector2(middle + 16, FieldTop + 14), "OPERATIONS", chartSecondary == chartPilot);
            }
            else
            {
                DrawChartTag(new Vector2(BroadcastView ? 16 : HudCorner.xMax + 9, FieldTop + 14), chartPilot == chartSecondary ? "OPERATIONS · DISPLAY 2" : "FIELD · DISPLAY 1", true);
            }
        }

        void DrawChartTag(Vector2 p, string name, bool active)
        {
            var r = new Rect(p.x, p.y, name.Length * 7 + 25, 25);
            Ink.Box(r, Ink.Fade(Ink.Navy, .87f));
            Ink.Box(new Rect(r.x, r.y, 2, r.height), active ? Ink.Cyan : Ink.Muted);
            Ink.Label(new Rect(r.x + 10, r.y, r.width - 10, r.height), name, 11, active ? Ink.White : Ink.Muted,
                TextAnchor.MiddleLeft, true);
        }
    }
}
