using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tide
{
    public sealed partial class Signals : IDisposable
    {
        readonly World world;
        readonly Dictionary<Camera, CameraFrame> cameras = new Dictionary<Camera, CameraFrame>();
        readonly List<Camera> released = new List<Camera>();
        readonly HashSet<int> selectedIds = new HashSet<int>();
        readonly Dictionary<(Spec, Gun, int), ProjectileLook> projectiles = new();
        readonly Dictionary<(Spec, Gun, int), (RayLook look, Color tint)> rays = new();
        internal readonly List<(Vector3 point, float age, float strength)> Impacts = new(24);
        readonly Material worldInk, flightInk, submergedInk;
        readonly Material screenInk;
        readonly SignalCanvas glyph;
        readonly Dictionary<(Role, int, SignalGlyph.Form, Branch, bool), RenderTexture> hudGlyphs = new();
        readonly Dictionary<ActionKind, RenderTexture> orderGlyphs = new();
        readonly float largestBuilding;
        int lastFrame = -1;

        static readonly Color NearBlack = new Color(.027f, .065f, .09f);
        static readonly Color Ivory = new Color(.90f, .94f, .88f);
        static readonly Color Teal = new Color(.36f, .95f, .92f);
        static readonly Color Blue = new Color(.36f, .72f, .96f);
        static readonly Color Gold = new Color(1f, .77f, .39f);
        static readonly Color Coral = new Color(1f, .47f, .35f);
        static readonly Color Violet = new Color(.73f, .59f, 1f);
        static readonly Color Green = new Color(.63f, .91f, .59f);

        readonly struct ScreenLabel
        {
            public readonly Vector2 Position;
            public readonly string Text;
            public readonly Color Color;
            public readonly int Size;

            public ScreenLabel(Vector2 position, string text, Color color, int size)
            {
                Position = position;
                Text = text;
                Color = color;
                Size = size;
            }
        }

        sealed class CameraFrame : IDisposable
        {
            public readonly SignalCanvas Canvas = new SignalCanvas();
            public readonly Plane[] Frustum = new Plane[6];
            public readonly FlightMesh Flight = new FlightMesh();
            public readonly FlightMesh Submerged = new FlightMesh(256);
            public readonly FlightLights Lights = new FlightLights();
            public readonly SignalMesh Effects = new SignalMesh("Tidelock combat effects");
            public readonly List<ScreenLabel> Labels = new List<ScreenLabel>(128);
            public readonly HashSet<Vector2> PlannedDeposits = new();
            public readonly Dictionary<(Spec, Color, bool selected, bool full), GlyphBatch> Glyphs = new();
            public readonly Dictionary<Color, GlyphBatch> Corners = new();
            public readonly Material GlyphInk, SelectedInk, CornerInk;
            public Vector3 GroundForward { get; private set; }
            static readonly int GlyphStyle = Shader.PropertyToID("_GlyphStyle");
            int[] marked = Array.Empty<int>();
            int columns, rows, stamp;

            public CameraFrame(Material screenInk = null)
            {
                if (screenInk == null || !SystemInfo.supportsInstancing) return;
                CornerInk = new Material(screenInk) { name = "Selection corners", renderQueue = 3998, enableInstancing = true };
                GlyphInk = new Material(screenInk) { name = "Strategic icons", renderQueue = 3996, enableInstancing = true };
                SelectedInk = new Material(screenInk) { name = "Selected icons", renderQueue = 3997, enableInstancing = true };
            }

            public void SetGlyphStyle(float detail, float transition)
            {
                float selectedOpacity = SelectedIconOpacity(transition);
                GlyphInk.SetVector(GlyphStyle, new Vector4(detail, transition, 0, 0));
                SelectedInk.SetVector(GlyphStyle, new Vector4(detail, selectedOpacity, 0, 0));
                CornerInk.SetVector(GlyphStyle, new Vector4(0, 1 - selectedOpacity, Canvas.UnitsPerPixelAtUnitDepth, MaxCornerPixel));
            }

            public void Begin(Camera camera, Rect view)
            {
                Canvas.Begin(camera, view);
                GeometryUtility.CalculateFrustumPlanes(camera, Frustum);
                GroundForward = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized;
                Effects.Clear();
                Flight.Begin(camera);
                Submerged.Begin(camera);
                Lights.Clear();
                Labels.Clear();
                PlannedDeposits.Clear();
                columns = Mathf.CeilToInt(view.width / 14) + 1;
                rows = Mathf.CeilToInt(view.height / 14) + 1;
                if (marked.Length < columns * rows) marked = new int[columns * rows];
                if (++stamp == int.MaxValue)
                {
                    Array.Clear(marked, 0, marked.Length);
                    stamp = 1;
                }
            }

            public bool SpaceFor(Vector2 position)
            {
                int col = Mathf.Clamp((int)(position.x / 14), 0, columns - 1);
                int row = Mathf.Clamp((int)(position.y / 14), 0, rows - 1);
                int index = col + row * columns;
                if (marked[index] == stamp) return false;
                marked[index] = stamp;
                return true;
            }

            public void Dispose()
            {
                Canvas.Dispose();
                Effects.Dispose();
                Flight.Dispose();
                Submerged.Dispose();
                foreach (GlyphBatch batch in Glyphs.Values) batch.Dispose();
                Glyphs.Clear();
                foreach (GlyphBatch batch in Corners.Values) batch.Dispose();
                Corners.Clear();
                if (CornerInk != null) ReleaseOwned(CornerInk);
                if (GlyphInk != null) ReleaseOwned(GlyphInk);
                if (SelectedInk != null) ReleaseOwned(SelectedInk);
            }
        }

        readonly Fleet fleet;

        // Guide and weapon checks also allocate transient render objects in edit mode.
        internal static void ReleaseOwned(UnityEngine.Object resource)
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(resource);
            else UnityEngine.Object.DestroyImmediate(resource);
        }

        public Signals(World w, Fleet fleet = null)
        {
            this.fleet = fleet;
            world = w;
            foreach (Spec spec in world.Specs.Values)
                if (spec.Building) largestBuilding = Mathf.Max(largestBuilding, world.SiteRadius(spec));
            Shader shader = Resources.Load<Shader>("Tidelock/SignalInk");
            if (shader == null) shader = Shader.Find("Tidelock/SignalInk");
            if (shader == null) return;
            worldInk = new Material(shader) { name = "World signals", hideFlags = HideFlags.HideAndDontSave };
            worldInk.SetFloat("_DepthTest", (float)CompareFunction.LessEqual);
            screenInk = new Material(shader)
            {
                name = "Tactical signals",
                renderQueue = 3999,
                hideFlags = HideFlags.HideAndDontSave
            };
            screenInk.SetFloat("_DepthTest", (float)CompareFunction.Always);
            glyph = new SignalCanvas();
            var flightShader = Resources.Load<Shader>("Tidelock/Flight");
            if (flightShader != null)
            {
                flightInk = new Material(flightShader) { name = "Flight", hideFlags = HideFlags.HideAndDontSave };
                var atlas = Resources.Load<Texture2D>("Tidelock/Emitters");
                flightInk.SetTexture("_Emitters", atlas);
                submergedInk = new Material(flightInk)
                {
                    name = "Submerged flight", renderQueue = (int)RenderQueue.Transparent - 126,
                    hideFlags = HideFlags.HideAndDontSave
                };
            }
            RenderPipelineManager.beginCameraRendering += BindLights;
        }

        public void Draw(Game game, Camera cam, float detail)
        {
            Impacts.Clear();
            if (cam == null) return;
            if (lastFrame != Time.frameCount)
            {
                lastFrame = Time.frameCount;
                selectedIds.Clear();
                for (int i = 0; i < game.Selected.Count; i++) selectedIds.Add(game.Selected[i]);

                released.Clear();
                foreach (Camera camera in cameras.Keys)
                    if (camera == null) released.Add(camera);
                foreach (Camera camera in released)
                {
                    cameras[camera].Dispose();
                    cameras.Remove(camera);
                }
            }

            if (!cameras.TryGetValue(cam, out CameraFrame frame))
            {
                frame = new CameraFrame(screenInk);
                cameras.Add(cam, frame);
            }
            Rect view = cam.targetDisplay == 0 ? game.ViewRect(cam) : new Rect(0, 0, game.Height * cam.aspect, game.Height);
            if (view.width < 1 || view.height < 1) return;
            frame.Begin(cam, view);

            DrawEffects(game, cam, detail, frame);
            DrawTactical(game, cam, detail, frame);

            frame.Effects.Draw(worldInk, cam, Matrix4x4.identity);
            fleet?.FlushSignalModels(cam);
            frame.Submerged.Draw(submergedInk);
            frame.Flight.Draw(flightInk);
            foreach (GlyphBatch batch in frame.Corners.Values) batch.Flush(cam);
            foreach (GlyphBatch batch in frame.Glyphs.Values) batch.Flush(cam);
            frame.Canvas.Draw(screenInk);
        }

        public void Overlay(Game game, Camera cam, float detail)
        {
            if (cam == null || cam.targetDisplay != 0 || Event.current.type != EventType.Repaint ||
                !cameras.TryGetValue(cam, out CameraFrame frame) || frame.Labels.Count == 0) return;

            GUI.BeginGroup(frame.Canvas.View);
            foreach (ScreenLabel label in frame.Labels)
            {
                float width = Mathf.Min(260, Mathf.Max(54, label.Text.Length * label.Size * .58f + 8));
                var text = new Rect(label.Position.x - width * .5f, label.Position.y, width, label.Size + 6);
                Ink.Label(new Rect(text.x + 1, text.y + 1, text.width, text.height), label.Text, label.Size,
                    Ink.Fade(NearBlack, .94f * label.Color.a), TextAnchor.MiddleCenter, true);
                Ink.Label(text, label.Text, label.Size, label.Color, TextAnchor.MiddleCenter, true);
            }
            GUI.EndGroup();
        }

        internal Texture HudGlyph(Spec spec)
        {
            if (screenInk == null) return null;
            var key = (SignalGlyph.Symbol(spec), spec.Tier, SignalGlyph.Silhouette(spec), spec.Factory, spec.HQ);
            if (!hudGlyphs.TryGetValue(key, out var texture))
                hudGlyphs.Add(key, texture = NewHudGlyph("Strategic icon"));
            if (texture.IsCreated()) return texture;
            SignalGlyph.Unit(glyph, new Vector2(12, 11), spec, 9, Color.white, Color.black);
            return RenderHudGlyph(texture);
        }

        internal Texture OrderIcon(ActionKind kind)
        {
            if (screenInk == null) return null;
            if (!orderGlyphs.TryGetValue(kind, out var texture))
                orderGlyphs.Add(kind, texture = NewHudGlyph("Order icon"));
            if (texture.IsCreated()) return texture;
            OrderGlyph.Draw(glyph, kind);
            return RenderHudGlyph(texture);
        }

        static RenderTexture NewHudGlyph(string name) => new RenderTexture(96, 96, 0, RenderTextureFormat.ARGB32)
        {
            name = name, useMipMap = true, filterMode = FilterMode.Trilinear,
            wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave
        };

        Texture RenderHudGlyph(RenderTexture texture)
        {
            Mesh shape = glyph.Bake(null);
            var previous = RenderTexture.active;
            GL.PushMatrix();
            try
            {
                RenderTexture.active = texture;
                GL.Clear(false, true, Color.clear);
                GL.LoadPixelMatrix(0, 24, 24, 0);
                if (screenInk.SetPass(0)) Graphics.DrawMeshNow(shape, Matrix4x4.identity);
            }
            finally
            {
                GL.PopMatrix();
                RenderTexture.active = previous;
                ReleaseOwned(shape);
            }
            return texture;
        }

        public void Dispose()
        {
            foreach (var mask in hudGlyphs.Values) ReleaseOwned(mask);
            hudGlyphs.Clear();
            foreach (var mask in orderGlyphs.Values) ReleaseOwned(mask);
            orderGlyphs.Clear();
            guideFrame?.Dispose();
            foreach (CameraFrame frame in cameras.Values) frame.Dispose();
            RenderPipelineManager.beginCameraRendering -= BindLights;
            FlightLights.Disable();
            if (flightInk != null) ReleaseOwned(flightInk);
            if (submergedInk != null) ReleaseOwned(submergedInk);
            cameras.Clear();
            glyph?.Dispose();
            projectiles.Clear();
            rays.Clear();
            if (worldInk != null) ReleaseOwned(worldInk);
            if (screenInk != null) ReleaseOwned(screenInk);
        }

        internal ProjectileLook Projectile(Spec emitter, Gun gun, int slot)
        {
            var key = (emitter, gun, slot);
            if (projectiles.TryGetValue(key, out var look)) return look;
            look = ProjectileLook.For(emitter, gun, slot, fleet?.OutletRadius(emitter, slot) ?? 0);
            if (!string.IsNullOrEmpty(gun?.Effect))
                look = look.WithTint(Mods.Effect(world, gun.Effect, look.Tint));
            projectiles.Add(key, look);
            return look;
        }

        internal RayLook Ray(Spec emitter, Gun gun, int slot, out Color tint)
        {
            var key = (emitter, gun, slot);
            if (!rays.TryGetValue(key, out var entry))
            {
                var look = RayLook.For(emitter, gun, fleet?.OutletRadius(emitter, slot) ?? 0);
                entry = (look, Mods.Effect(world, gun?.Effect, look.Tint));
                rays.Add(key, entry);
            }
            tint = entry.tint;
            return entry.look;
        }

        Color ShotTint(Spec emitter, Gun gun, int slot)
        {
            if (gun?.Kind is not (ShotKind.Beam or ShotKind.Disruptor or ShotKind.Tractor))
                return Projectile(emitter, gun, slot).Tint;
            Ray(emitter, gun, slot, out var tint);
            return tint;
        }

        bool Friendly(int viewer, int owner) => viewer < 0 || (owner >= 0 && (owner == viewer || world.Allies(viewer, owner)));

        static Vector2 Xz(Vector3 point) => new Vector2(point.x, point.z);
        static Color Opacity(Color color, float alpha)
        {
            color.a *= Mathf.Clamp01(alpha);
            return color;
        }

        Vector3 Surface(Vector2 p, float lift = .21f) => new Vector3(p.x, Mathf.Max(0, world.Map.Height(p)) + lift, p.y);

        Vector3 Pose(Unit unit, float alpha)
        {
            Vector2 p = Vector2.LerpUnclamped(unit.Prev, unit.Pos, alpha);
            float height = Mathf.Lerp(unit.PrevHeight, unit.Y, alpha);
            return new Vector3(p.x, Mathf.Max(.10f, height), p.y);
        }

        float Clock(Game game) => game.VisualTime;
        float Age(Game game, int tick) => Mathf.Max(0, Clock(game) - tick * World.Dt);
    }
}
