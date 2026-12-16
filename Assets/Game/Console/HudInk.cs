using System;
using UnityEngine;

namespace Tide
{
    public partial class Game
    {
        void HudHeader(Rect r, string label) => Ink.Label(r, label, 11, hudMute, TextAnchor.MiddleLeft, true);

        static void HudPanel(Rect r)
        {
            HudRamp(r, hudSlate, hudDeep);
            Ink.Border(r, Ink.Fade(hudRule, .79f));
            Ink.Box(new Rect(r.x + 1, r.y + 1, r.width - 2, 1), new Color(.24f, .40f, .45f, .20f));
        }

        static void HudRamp(Rect r, Color start, Color end)
        {
            if (Event.current.type != EventType.Repaint) return;
            const int bands = 12;
            float h = r.height / bands;
            for (int i = 0; i < bands; i++)
                Ink.Box(new Rect(r.x, r.y + h * i, r.width, h + 1.5f), Color.Lerp(start, end, i / (bands - 1f)));
        }

        bool HudPress(Rect r, bool active, bool enabled, string tip)
        {
            bool hover = enabled && r.Contains(Pointer);
            Color fill = active
                ? new Color(.054f, .205f, .221f, .96f)
                : hover ? new Color(.100f, .176f, .218f, .97f) : new Color(.039f, .070f, .096f, .96f);
            if (!enabled) fill = new Color(.028f, .047f, .063f, .65f);
            Color edge = active ? Ink.Fade(hudTeal, .63f) : hover ? Ink.Fade(hudTeal, .32f) : Ink.Fade(hudRule, enabled ? .78f : .43f);
            Ink.Box(r, fill);
            Ink.Border(r, edge);
            if (active) Ink.Box(new Rect(r.x + 1, r.y + 2, 2, r.height - 4), Ink.Fade(hudTeal, .84f));
            if (!string.IsNullOrEmpty(tip)) Ink.Tip(r, tip);
            if (!enabled || !GUI.Button(r, GUIContent.none, GUIStyle.none)) return false;
            Click();
            return true;
        }

        bool HudPill(Rect r, string text, bool active, bool enabled, string tip)
        {
            bool click = HudPress(r, active, enabled, tip);
            Ink.Label(r, text, r.height >= 23 ? 13 : 11, !enabled ? Ink.Fade(hudMute, .50f) : active ? hudTeal : hudText, TextAnchor.MiddleCenter, true);
            return click;
        }

        bool HudActionButton(Rect r, HudIcon icon, string text, bool active, bool enabled, string tip)
        {
            bool click = HudPress(r, active, enabled, tip);
            Color color = enabled ? (active ? hudTeal : hudText) : Ink.Fade(hudMute, .49f);
            Color mark = enabled ? (active ? hudTeal : hudMute) : Ink.Fade(hudMute, .38f);
            if (icon == HudIcon.X) mark = Ink.Fade(hudDanger, enabled ? .95f : .50f);
            float y = r.y + (r.height - 13) * .5f;
            HudMark(new Rect(r.x + 6, y, 13, 13), icon, mark);
            Ink.Label(new Rect(r.x + 21, r.y, r.width - 22, r.height), HudFit(text, r.width - 23, r.height >= 26 ? 14 : 12),
                r.height >= 26 ? 14 : 12, color, TextAnchor.MiddleLeft, true);
            return click;
        }

        bool HudIconButton(Rect r, HudIcon icon, bool active, string tooltip)
        {
            bool click = HudPress(r, active, true, tooltip);
            HudMark(new Rect(r.center.x - 5.5f, r.center.y - 5.5f, 11, 11), icon, active ? hudTeal : hudMute);
            return click;
        }

        void HudPager(Rect r, ref int page, int pages)
        {
            page = Mathf.Clamp(page, 0, pages - 1);
            if (pages < 2) return;
            if (HudIconButton(new Rect(r.x, r.y, 20, r.height), HudIcon.Minus, false, "Previous page"))
                page = (page + pages - 1) % pages;
            Ink.Label(new Rect(r.x + 21, r.y, 45, r.height), (page + 1) + " / " + pages,
                10, hudMute, TextAnchor.MiddleCenter, true);
            if (HudIconButton(new Rect(r.xMax - 20, r.y, 20, r.height), HudIcon.Plus, false, "Next page"))
                page = (page + 1) % pages;
        }

        void HudWheel(Rect r, ref int page, int pages)
        {
            if (pages <= 1 || Event.current.type != EventType.ScrollWheel || !r.Contains(Pointer)) return;
            page = Mathf.Clamp(page + (Event.current.delta.y > 0 ? 1 : -1), 0, pages - 1);
            Event.current.Use();
        }

        static void HudBar(Rect r, float ratio, Color color, bool ticks = false)
        {
            Ink.Box(r, new Color(.10f, .18f, .22f));
            Ink.Box(new Rect(r.x, r.y, r.width * Mathf.Clamp01(ratio), r.height), Ink.Fade(color, .94f));
            if (ticks)
                for (int i = 1; i < 8; i++)
                    Ink.Box(new Rect(r.x + r.width * i / 8, r.y, 1, r.height), Ink.Fade(hudDeep, .86f));
        }

        static string HudNumber(float value)
        {
            float magnitude = Mathf.Abs(value);
            if (magnitude >= 1e6f) return (value / 1e6f).ToString("0.#") + "m";
            if (magnitude >= 1e4f) return (value / 1e3f).ToString("0.#") + "k";
            return magnitude < 100 ? value.ToString("0.#") : value.ToString("0");
        }

        static string HudTier(int tier) => tier == 4 ? "X" : tier > 0 && tier < 4 ? "T" + tier : "—";

        static string HudFit(string text, float width, int size)
        {
            if (string.IsNullOrEmpty(text)) return "";
            float space = width;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                float charWidth = c == 'i' || c == 'l' || c == 't' || c == ' ' || c == 'I' ? .30f :
                    c == 'W' || c == 'M' || c == 'w' || c == 'm' ? .78f :
                    char.IsUpper(c) ? .64f : .57f;
                space -= size * charWidth;
                if (space < 0) return text.Substring(0, Mathf.Max(0, i - 1)).TrimEnd() + "…";
            }
            return text;
        }

        static string HudName(string name)
        {
            switch (name)
            {
                case "AA": return "Anti-air";
                case "TorpedoBomber": return "Torpedo bomber";
                case "MissileSub": return "Missile submarine";
                case "AutoCharge": return "Auto-charge";
                case "AreaReclaim": return "Area reclaim";
                case "Ground": return "Ground fire";
                case "Advance": return "Attack-move";
                case "Rally": return "Rally route";
                case "Regen": return "Regeneration";
                case "AntiNuke": return "Strategic defense";
                case "FlyingCarrier": return "Flying carrier";
                case "MassStorage": return "Mass storage";
                case "EnergyStorage": return "Energy storage";
                default: return name;
            }
        }

        internal bool ShowPowerWarning(Unit unit) => unit.PowerStarved && (Viewer < 0 || W.Allies(Viewer, unit.Owner));

        string HudUnitStatus(Unit u)
        {
            if (u.Progress < 1) return "Construction  " + Mathf.RoundToInt(u.Progress * 100) + "%";
            if (u.Carrier > 0) return "Embarked";
            if (ShowPowerWarning(u)) return "No power";
            if (u.Paused) return "Work paused";
            if (u.Off) return "Powered down";
            if (u.Diving) return "Submerged";
            if (u.Cloaked) return "Cloaked";
            if (u.Enhancing != Enhancement.None) return "Enhancement  " + Mathf.RoundToInt(u.Project * 100) + "%";
            if (!string.IsNullOrEmpty(u.Upgrade)) return "Refit  " + Mathf.RoundToInt(u.Project * 100) + "%";
            if (u.Queue.Count > 0) return "Producing  " + Mathf.RoundToInt(u.Project * 100) + "%";
            if (u.Role == Role.Fighter)
            {
                switch (W.FighterPhase(u))
                {
                    case World.FighterMode.Parked: return "Landed";
                    case World.FighterMode.Approach: return "Landing";
                    case World.FighterMode.Launch: return "Taking off";
                    case World.FighterMode.Search: return "Searching";
                    case World.FighterMode.Pursue:
                    case World.FighterMode.Extend: return "Intercepting";
                }
            }
            if (u.First != null) return HudName(u.First.Kind.ToString());
            return "Ready";
        }

        static string HudStatText(Spec d)
        {
            string s = HudNumber(d.HP) + " health";
            if (d.Speed > 0 && !d.Building) s += "  •  " + HudNumber(d.Speed * 10) + " m/s";
            if (d.Power > 0) s += "  •  " + HudNumber(d.Power) + " build power";
            foreach (Gun gun in d.Guns)
                s += "\n" + gun.Kind + "  •  " + HudNumber(gun.Damage) + " dmg  •  " + HudNumber(gun.Range * 10) + " m";
            return s;
        }

        static void HudMark(Rect r, HudIcon icon, Color color, float thickness = 1.25f)
        {
            if (Event.current.type != EventType.Repaint) return;
            Vector2 Point(float x, float y) => new Vector2(r.x + x * r.width / 16f, r.y + y * r.height / 16f);
            void Line(float x, float y, float a, float b) => Ink.LineTo(Point(x, y), Point(a, b), color, thickness);
            void Ring(float x, float y, float radius, int steps = 20) => Ink.Ring(Point(x, y), radius * r.width / 16f, color, thickness, steps);
            void RectLine(float x, float y, float a, float b)
            {
                Line(x, y, a, y); Line(a, y, a, b); Line(a, b, x, b); Line(x, b, x, y);
            }
            void Arrow(float x, float y, float a, float b)
            {
                Line(x, y, a, b);
                Vector2 v = new Vector2(a - x, b - y).normalized * 3.4f;
                Line(a, b, a - v.x + v.y, b - v.y - v.x);
                Line(a, b, a - v.x - v.y, b - v.y + v.x);
            }
            void Diamond(float x, float y, float radius)
            {
                Line(x - radius, y, x, y - radius); Line(x, y - radius, x + radius, y);
                Line(x + radius, y, x, y + radius); Line(x, y + radius, x - radius, y);
            }

            switch (icon)
            {
                case HudIcon.Tide:
                    Line(1, 6, 8, 1); Line(8, 1, 15, 6); Line(2, 8, 8, 4); Line(8, 4, 14, 8);
                    Line(1, 10, 4, 12); Line(4, 12, 8, 9); Line(8, 9, 12, 12); Line(12, 12, 15, 10);
                    Line(4, 14, 8, 16); Line(8, 16, 12, 14); break;
                case HudIcon.Mass:
                    Diamond(8, 8, 6); Line(4, 6, 12, 6); Line(4, 10, 12, 10); Line(8, 3, 8, 13); break;
                case HudIcon.Energy:
                    Line(10, 1, 3, 9); Line(3, 9, 8, 9); Line(8, 9, 6, 15); Line(6, 15, 13, 6); Line(13, 6, 8, 6); Line(8, 6, 10, 1); break;
                case HudIcon.Pause:
                    Line(5, 2, 5, 14); Line(11, 2, 11, 14); break;
                case HudIcon.Run:
                    Line(4, 2, 13, 8); Line(13, 8, 4, 14); Line(4, 14, 4, 2); break;
                case HudIcon.Menu:
                    Line(2, 3, 14, 3); Line(2, 8, 14, 8); Line(2, 13, 14, 13); break;
                case HudIcon.Plus:
                case HudIcon.Assist:
                case HudIcon.Repair:
                    Line(2, 8, 14, 8); Line(8, 2, 8, 14);
                    if (icon == HudIcon.Assist) Diamond(8, 8, 5);
                    else if (icon == HudIcon.Repair) RectLine(4, 4, 12, 12);
                    break;
                case HudIcon.Minus: Line(2, 8, 14, 8); break;
                case HudIcon.X: Line(3, 3, 13, 13); Line(3, 13, 13, 3); break;
                case HudIcon.Move: Arrow(3, 12, 13, 3); break;
                case HudIcon.Attack:
                case HudIcon.Capture:
                case HudIcon.Ground:
                    Ring(8, 8, icon == HudIcon.Ground ? 4 : 5, icon == HudIcon.Capture ? 4 : 20);
                    Line(8, 0, 8, 4); Line(8, 12, 8, 16); Line(0, 8, 4, 8); Line(12, 8, 16, 8); break;
                case HudIcon.Advance:
                    Line(3, 4, 8, 8); Line(8, 8, 3, 12); Line(8, 4, 13, 8); Line(13, 8, 8, 12); break;
                case HudIcon.Patrol:
                case HudIcon.Repeat:
                    Arrow(2, 5, 14, 5); Arrow(14, 12, 2, 12);
                    if (icon == HudIcon.Repeat) { Line(14, 6, 14, 10); Line(2, 7, 2, 11); }
                    break;
                case HudIcon.Guard:
                case HudIcon.Shield:
                    Line(3, 3, 13, 3); Line(13, 3, 13, 9); Line(13, 9, 8, 14); Line(8, 14, 3, 9); Line(3, 9, 3, 3);
                    if (icon == HudIcon.Guard) Line(8, 5, 8, 10);
                    break;
                case HudIcon.Reclaim:
                    Arrow(4, 3, 11, 3); Arrow(13, 5, 13, 12); Arrow(10, 14, 3, 14); Arrow(3, 11, 3, 5); break;
                case HudIcon.Area:
                    RectLine(2, 2, 14, 14); Diamond(8, 8, 3); break;
                case HudIcon.Load:
                    Arrow(8, 2, 8, 11); Line(3, 13, 13, 13); break;
                case HudIcon.Unload:
                    Arrow(8, 11, 8, 2); Line(3, 13, 13, 13); break;
                case HudIcon.Dive:
                    Line(2, 4, 14, 4); Arrow(8, 4, 8, 14); break;
                case HudIcon.Ferry:
                    Line(1, 9, 14, 9); Line(14, 9, 11, 13); Line(11, 13, 4, 13); Line(4, 13, 1, 9);
                    Arrow(4, 4, 12, 4); break;
                case HudIcon.Stop:
                    RectLine(3, 3, 13, 13); break;
                case HudIcon.Formation:
                    Diamond(8, 4, 2); Diamond(3, 11, 2); Diamond(8, 11, 2); Diamond(13, 11, 2); break;
                case HudIcon.Coordinate:
                    Arrow(2, 3, 8, 8); Arrow(14, 3, 8, 8); Arrow(8, 14, 8, 8); break;
                case HudIcon.Rally:
                    Line(3, 2, 3, 14); Line(3, 2, 13, 2); Line(13, 2, 11, 5); Line(11, 5, 13, 8); Line(13, 8, 3, 8); break;
                case HudIcon.Ping:
                    Ring(8, 6, 4); Ring(8, 6, 1.2f, 8); Line(6, 9, 8, 15); Line(10, 9, 8, 15); break;
                case HudIcon.Power:
                    Ring(8, 9, 5); Line(8, 1, 8, 8); break;
                case HudIcon.Cloak:
                    Diamond(8, 8, 6); Line(3, 13, 13, 3); break;
                case HudIcon.Missile:
                    Arrow(4, 12, 13, 3); Line(8, 7, 4, 7); Line(9, 8, 9, 12); Line(3, 14, 6, 11); break;
                case HudIcon.Teleport:
                    Ring(8, 8, 5); Arrow(8, 14, 8, 2); break;
                case HudIcon.Paths:
                    Ring(3, 13, 1.6f, 8); Ring(13, 3, 1.6f, 8); Line(3, 11, 3, 6); Line(3, 6, 11, 6); Line(11, 6, 13, 4); break;
                case HudIcon.Economy:
                    Line(3, 13, 3, 10); Line(8, 13, 8, 7); Line(13, 13, 13, 3); Line(2, 14, 14, 14); break;
                case HudIcon.Label:
                    RectLine(2, 4, 14, 12); Line(5, 7, 11, 7); Line(5, 9, 9, 9); break;
                case HudIcon.Range:
                    Ring(8, 8, 6); Ring(8, 8, 2.4f); Arrow(8, 8, 14, 2); break;
                case HudIcon.Radar:
                    Ring(8, 8, 6); Ring(8, 8, 3); Line(8, 8, 13, 3); Line(8, 2, 8, 6); break;
                case HudIcon.People:
                    Ring(6, 5, 2.5f); Ring(12, 6, 2); Line(2, 13, 3, 10); Line(3, 10, 9, 10); Line(9, 10, 10, 13); Line(11, 10, 14, 10); Line(14, 10, 15, 13); break;
                case HudIcon.Chat:
                    Line(2, 3, 14, 3); Line(14, 3, 14, 11); Line(14, 11, 8, 11); Line(8, 11, 4, 14); Line(4, 14, 4, 11); Line(4, 11, 2, 11); Line(2, 11, 2, 3); Line(5, 6, 11, 6); break;
            }
        }
    }
}
