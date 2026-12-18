using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public static class Ink
    {
        public static readonly Color Navy = new Color32(7, 17, 26, 255);
        public static readonly Color Panel = new Color32(13, 29, 41, 249);
        public static readonly Color Line = new Color32(48, 78, 93, 255);
        public static readonly Color Cyan = new Color32(89, 238, 225, 255);
        public static readonly Color White = new Color32(235, 244, 246, 255);
        public static readonly Color Muted = new Color32(154, 181, 196, 255);
        public static readonly Color Gold = new Color32(255, 201, 106, 255);
        public static readonly Color Red = new Color32(255, 111, 97, 255);
        static readonly Dictionary<int, GUIStyle> Styles = new Dictionary<int, GUIStyle>();
        static GUIStyle field;
        static Font font;
        static string hover;
        public static System.Action OnClick;
        public static Color Fade(Color c, float alpha) { c.a = alpha; return c; }
        static Vector2 rootOrigin;
        public static void Start()
        {
            hover = null;
            if (Event.current.type == EventType.Repaint)
                rootOrigin = GUIUtility.GUIToScreenPoint(Vector2.zero);
        }

        static GUIStyle Style(int size, TextAnchor align, bool bold)
        {
            int hash = (size << 5) | ((int)align << 1) | (bold ? 1 : 0);
            if (!Styles.TryGetValue(hash, out var style))
            {
                if (!font) font = Font.CreateDynamicFontFromOSFont(new[] { "Helvetica Neue", "Arial", "Liberation Sans" }, 18);
                style = new GUIStyle
                {
                    font = font, fontSize = size, alignment = align,
                    fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                    clipping = TextClipping.Clip, richText = false
                };
                style.normal.textColor = Color.white;
                Styles.Add(hash, style);
            }
            return style;
        }

        internal static float ButtonTextWidth(string text, int size)
            => Style(size, TextAnchor.MiddleCenter, true).CalcSize(new GUIContent(text)).x;

        internal static float WrappedHeight(string text, float width, int size)
        {
            var style = Style(size, TextAnchor.UpperLeft, false);
            style.wordWrap = true;
            float height = style.CalcHeight(new GUIContent(text), width);
            style.wordWrap = false;
            return Mathf.Ceil(height);
        }

        public static void Box(Rect r, Color color)
        {
            if (Event.current.type != EventType.Repaint || r.width <= 0 || r.height <= 0) return;
            Color saved = GUI.color;
            GUI.color = saved * color;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = saved;
        }

        public static void Border(Rect r, Color color, float thickness = 1)
        {
            Box(new Rect(r.x, r.y, r.width, thickness), color);
            Box(new Rect(r.x, r.yMax - thickness, r.width, thickness), color);
            Box(new Rect(r.x, r.y, thickness, r.height), color);
            Box(new Rect(r.xMax - thickness, r.y, thickness, r.height), color);
        }

        public static void Label(Rect r, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft, bool bold = false)
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(text) || r.width <= 0) return;
            Color old = GUI.contentColor;
            GUI.contentColor = color;
            GUI.Label(r, text, Style(size, align, bold));
            GUI.contentColor = old;
        }

        public static void Wrap(Rect r, string text, int size, Color color, bool bold = false)
        {
            if (Event.current.type != EventType.Repaint) return;
            var style = Style(size, TextAnchor.UpperLeft, bold);
            style.wordWrap = true;
            Label(r, text, size, color, TextAnchor.UpperLeft, bold);
            style.wordWrap = false;
        }

        internal static void FitParagraph(Rect r, string text, int size, Color color, bool brief = false)
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(text)) return;
            while (size > 12 && WrappedHeight(text, r.width, size) > r.height)
            {
                int stop = brief ? text.IndexOf(". ", System.StringComparison.Ordinal) : -1;
                if (stop >= 0) text = text.Substring(0, stop + 1);
                else size--;
            }
            Wrap(r, text, size, color);
        }

        public static bool Button(Rect r, string text, bool active = false, string tip = "", int size = 14)
        {
            bool over = r.Contains(Event.current.mousePosition) && GUI.enabled;
            Box(r, active ? Fade(Cyan, .17f) : over ? (Color)new Color32(34, 67, 82, 255) : (Color)new Color32(20, 40, 54, 255));
            Border(r, active || over ? Cyan : Fade(Line, .86f));
            if (active) Box(new Rect(r.x, r.y, 3, r.height), Cyan);
            if (over) Tip(r, tip);
            Label(r, text, size, active || over ? Cyan : White, TextAnchor.MiddleCenter, true);
            if (!GUI.Button(r, GUIContent.none, GUIStyle.none)) return false;
            OnClick?.Invoke();
            return true;
        }

        public static string InputBox(Rect r, string value, int limit = 100)
        {
            if (field == null)
            {
                field = new GUIStyle(Style(15, TextAnchor.MiddleLeft, false)) { padding = new RectOffset(9, 9, 0, 0) };
                field.focused.textColor = Cyan;
                field.hover.textColor = White;
            }
            Box(r, Navy);
            Border(r, r.Contains(Event.current.mousePosition) ? Cyan : Line);
            return GUI.TextField(r, value ?? "", limit, field);
        }

        static Rect? strokeBounds;
        public readonly struct StrokeClip : System.IDisposable
        {
            readonly Rect? previous;
            public StrokeClip(Rect rect)
            {
                previous = strokeBounds;
                GUI.BeginClip(rect);
                strokeBounds = new Rect(Vector2.zero, rect.size);
            }
            public void Dispose()
            {
                strokeBounds = previous;
                GUI.EndClip();
            }
        }

        // Clip the centerline in panel coordinates, before rotating the source texture.
        static bool ClipAxis(float start, float delta, float limit, ref float low, ref float high)
        {
            if (delta == 0) return start >= 0 && start <= limit;
            float a = -start / delta, b = (limit - start) / delta;
            low = Mathf.Max(low, Mathf.Min(a, b));
            high = Mathf.Min(high, Mathf.Max(a, b));
            return low < high;
        }

        public static void LineTo(Vector2 from, Vector2 to, Color color, float thickness = 1)
        {
            if (Event.current.type != EventType.Repaint) return;
            Vector2 d = to - from;
            if (d.sqrMagnitude < .01f) return;
            float half = thickness * .5f;
            if (d.y == 0)
            {
                Box(new Rect(Mathf.Min(from.x, to.x), from.y - half, Mathf.Abs(d.x), thickness), color);
                return;
            }
            if (d.x == 0)
            {
                Box(new Rect(from.x - half, Mathf.Min(from.y, to.y), thickness, Mathf.Abs(d.y)), color);
                return;
            }

            if (strokeBounds is Rect bounds)
            {
                float low = 0, high = 1;
                if (!ClipAxis(from.x, d.x, bounds.width, ref low, ref high) ||
                    !ClipAxis(from.y, d.y, bounds.height, ref low, ref high)) return;
                from += d * low;
                d *= high - low;
            }
            // IMGUI adds the group/clip offset before applying GUI.matrix. Rotate the
            // stroke around its root-space start so the offset itself never rotates.
            Vector2 origin = GUIUtility.ScreenToGUIPoint(rootOrigin);
            var saved = GUI.matrix;
            try
            {
                // IMGUI clips the untransformed texture first. Stretch an interior
                // square along the line so long diagonals retain both endpoints.
                Vector2 across = Vector2.Perpendicular(d.normalized) * thickness;
                var stroke = Matrix4x4.identity;
                stroke.SetColumn(0, new Vector4(d.x / 8, d.y / 8, 0, 0));
                stroke.SetColumn(1, new Vector4(across.x / 8, across.y / 8, 0, 0));
                Vector2 start = from - origin - across * .5f;
                stroke.SetColumn(3, new Vector4(start.x, start.y, 0, 1));
                GUI.matrix = saved * stroke
                    * Matrix4x4.Translate(origin);
                Box(new Rect(0, 0, 8, 8), color);
            }
            finally { GUI.matrix = saved; }
        }

        public static void Ring(Vector2 center, float radius, Color color, float thickness = 1, int segments = 32)
        {
            if (Event.current.type != EventType.Repaint) return;
            var from = center + Vector2.right * radius;
            for (int i = 1; i <= segments; i++)
            {
                float a = 2 * Mathf.PI * i / segments;
                var to = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                LineTo(from, to, color, thickness);
                from = to;
            }
        }

        public static void Tip(Rect rect, string text)
        {
            if (!string.IsNullOrEmpty(text) && rect.Contains(Event.current.mousePosition)) hover = text;
        }

        public static void DrawTip(float width, float height)
        {
            if (string.IsNullOrEmpty(hover) || Event.current.type != EventType.Repaint) return;
            var st = Style(15, TextAnchor.MiddleLeft, false);
            var content = new GUIContent(hover);
            float w = Mathf.Min(420, st.CalcSize(content).x + 26);
            st.wordWrap = true;
            float h = st.CalcHeight(content, w - 24) + 18;
            var p = Event.current.mousePosition;
            var r = new Rect(Mathf.Clamp(p.x + 15, 8, width - w - 8), Mathf.Clamp(p.y - h - 15, 8, height - h - 8), w, h);
            Box(r, Navy);
            Border(r, Line);
            Box(new Rect(r.x, r.y, 2, h), Cyan);
            Label(new Rect(r.x + 12, r.y + 7, w - 24, h - 14), hover, 15, White);
            st.wordWrap = false;
        }

        public static void Glyph(Rect rect, Role role, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            var c = rect.center;
            float s = Mathf.Min(rect.width, rect.height) / 20;
            float t = Mathf.Clamp(s * 1.6f, 1.2f, 3);
            Vector2 P(float x, float y) => c + new Vector2(x, y) * s;
            void L(float x, float y, float x2, float y2) => LineTo(P(x, y), P(x2, y2), color, t);
            void B(float x, float y, float w, float h) => Box(new Rect(c.x + x * s, c.y + y * s, w * s, h * s), color);
            void Diamond(float x, float y)
            {
                L(-x, 0, 0, -y); L(0, -y, x, 0); L(x, 0, 0, y); L(0, y, -x, 0);
            }
            switch (role)
            {
                case Role.Commander:
                    L(-8,-6,-5,4); L(-5,4,5,4); L(5,4,8,-6); L(-8,-6,-3,-1); L(8,-6,3,-1);
                    L(-3,-1,0,-7); L(3,-1,0,-7); B(-5,6,10,2); break;
                case Role.Engineer: B(-2,-8,4,16); B(-8,-2,16,4); break;
                case Role.Factory: case Role.Station: case Role.Staging:
                    L(-8,7,-8,-1); L(-8,-1,-2,-5); L(-2,-5,-2,-1); L(-2,-1,4,-5); L(4,-5,4,0);
                    B(5,-8,3,16); B(-8,6,16,2); B(-5,1,3,3); B(0,1,3,3); break;
                case Role.Extractor: case Role.MassStorage: case Role.Fabricator:
                    Diamond(8,8); B(-2,-2,4,4); if(role!=Role.Extractor) B(-8,8,16,2); break;
                case Role.Generator: case Role.Hydro: case Role.Reactor: case Role.EnergyStorage:
                    L(4,-9,-5,1); L(-5,1,4,-1); L(4,-1,-3,9); break;
                case Role.Shield: case Role.AntiNuke:
                    L(-7,-6,0,-8); L(0,-8,7,-6); L(-7,-6,-6,3); L(7,-6,6,3); L(-6,3,0,8); L(0,8,6,3); B(-1,-5,2,9); break;
                case Role.Omni: case Role.Radar: case Role.Sonar: case Role.Stealth: case Role.Jammer:
                    Ring(c, 7*s, color, t, 14); L(0,0,7,-7); B(-2,-2,4,4); break;
                case Role.Fighter: case Role.Gunship: case Role.Bomber: case Role.Transport: case Role.TorpedoBomber: case Role.FlyingCarrier:
                    L(-9,4,0,-8); L(0,-8,9,4); L(-9,4,0,1); L(0,1,9,4); B(-1,-6,2,14); break;
                case Role.Frigate: case Role.Destroyer: case Role.Cruiser: case Role.Battleship: case Role.Carrier:
                case Role.Submarine: case Role.MissileSub: case Role.Battlecruiser: case Role.Ark:
                    L(-9,0,-5,6); L(9,0,5,6); L(-5,6,5,6); L(-9,0,9,0); B(-4,-4,8,4); B(-1,-8,2,6); break;
                case Role.Wall: B(-8,-7,7,4); B(1,-7,7,4); B(-8,-2,16,4); B(-8,3,7,4); B(1,3,7,4); break;
                case Role.Silo: case Role.Missile: case Role.AA: case Role.Interceptor:
                    L(0,-8,-5,-1); L(0,-8,5,-1); B(-1,-7,2,15); B(-6,5,12,2); break;
                case Role.Turret: case Role.Artillery: case Role.Supergun: case Role.Torpedo:
                    B(-7,5,14,3); B(-5,-1,10,5); L(0,1,7,-8); L(-3,1,4,-8); break;
                case Role.Scout: Diamond(6,8); break;
                default: B(-8,-6,3,13); B(5,-6,3,13); B(-4,-3,8,8); B(-1,-9,2,9); break;
            }
        }
    }
}
