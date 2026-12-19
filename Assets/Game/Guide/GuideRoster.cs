using System.Collections.Generic;
using UnityEngine;
using static Tide.Ink;

namespace Tide
{
    public partial class Game
    {
        // Each tier has the width of its longest faction row. Missing units leave space
        // so equivalent designs line up vertically even when a faction has extra units.
        sealed class GuideBlock
        {
            public readonly string Title;
            public List<GuideEntry>[,] Cells;
            public readonly int[] Columns = new int[4];
            public Rect Bounds;
            public int Count, Width;
            public GuideBlock(string title) => Title = title;

            public void Clear(int factions)
            {
                if (Cells == null || Cells.GetLength(1) != factions) Cells = new List<GuideEntry>[4, factions];
                Count = Width = 0;
                System.Array.Clear(Columns, 0, Columns.Length);
                foreach (var cell in Cells) cell?.Clear();
            }

            public void Add(GuideEntry entry)
            {
                int tier = entry.Spec.Tier - 1;
                var cell = Cells[tier, entry.Spec.Faction] ??= new List<GuideEntry>();
                cell.Add(entry);
                Count++;
                if (cell.Count > Columns[tier])
                {
                    Columns[tier]++;
                    Width++;
                }
            }
        }

        readonly GuideBlock[] guideBlocks = {
            new("Land"), new("Air"), new("Naval"), new("Construction"), new("Experimental"),
            new("Factories"), new("Weapons"), new("Support"), new("Intelligence"), new("Economy")
        };

        static int GuideGroup(GuideEntry entry)
        {
            var d = entry.Spec;
            if (d.Tier == 4) return 4;
            if (d.Role is Role.Commander or Role.Engineer or Role.Station) return 3;
            if (!d.Building) return entry.Category - 1;
            return HudCategory(d) switch
            {
                BuildCategory.Production => 5,
                BuildCategory.Eco => 9,
                BuildCategory.Intel => 8,
                _ => d.Guns.Length > 0 ? 6 : 7
            };
        }

        const float GuidePadding = 78;
        float guideScrollX;
        readonly List<GuideBlock> guideLayout = new();
        readonly List<int> guideRows = new();
        float LayoutRoster(float width, out float cell, out float contentWidth)
        {
            guideLayout.Clear();
            int longest = 1;
            foreach (var block in guideBlocks)
            {
                if (block.Count == 0) continue;
                guideLayout.Add(block);
                longest = Mathf.Max(longest, block.Width);
            }

            // The built-in land and support groups span 18 columns together.
            cell = Mathf.Clamp(Mathf.Floor((width - 2 * GuidePadding - 10) / 18), 52, 66);
            cell = Mathf.Clamp(Mathf.Floor((width - GuidePadding) / longest), 44, cell);
            contentWidth = Mathf.Max(width, longest * cell + GuidePadding);
            float y = 0, height = 43 + cell * guideRows.Count;
            for (int first = 0; first < guideLayout.Count;)
            {
                int end = first;
                float used = 0;
                while (end < guideLayout.Count)
                {
                    int fit = end;
                    while (fit < guideLayout.Count && used + guideLayout[fit].Width * cell + GuidePadding > contentWidth) fit++;
                    if (fit == guideLayout.Count) break;
                    var block = guideLayout[fit];
                    guideLayout.RemoveAt(fit);
                    guideLayout.Insert(end++, block);
                    used += block.Width * cell + GuidePadding + 10;
                }
                float extra = Mathf.Min(80, (contentWidth - used + 10) / (end - first));
                float x = 0;
                for (; first < end; first++)
                {
                    var block = guideLayout[first];
                    block.Bounds = new Rect(x, y, block.Width * cell + GuidePadding + extra, height);
                    x += block.Bounds.width + 10;
                }
                y += height + 10;
            }
            return Mathf.Max(0, y - 10);
        }

        void GuideRoster(Rect view)
        {
            if (guideResults.Count == 0)
            {
                Label(view, "No matching units. Try a shorter search or reset the filters.", 18, Muted, TextAnchor.MiddleCenter);
                return;
            }
            float height = LayoutRoster(view.width - 18, out float cell, out float contentWidth);
            if (contentWidth > view.width - 18)
            {
                view.height -= 18;
                guideScrollX = GUI.HorizontalScrollbar(new Rect(view.x, view.yMax + 4, view.width - 18, 14),
                    guideScrollX, view.width - 18, 0, contentWidth);
            }
            else guideScrollX = 0;
            var ev = Event.current;
            if (ev.type == EventType.ScrollWheel && view.Contains(ev.mousePosition))
            {
                guideScroll += ev.delta.y * 19;
                ev.Use();
            }
            guideScroll = Mathf.Clamp(guideScroll, 0, Mathf.Max(0, height - view.height));
            if (height > view.height)
                guideScroll = GUI.VerticalScrollbar(new Rect(view.xMax - 14, view.y, 14, view.height), guideScroll, view.height, 0, height);

            view.width -= 18;
            GuideEntry hover = null;
            bool inside = view.Contains(ev.mousePosition);
            GUI.BeginGroup(view);
            foreach (var block in guideLayout)
            {
                Rect r = block.Bounds;
                r.x -= Mathf.Round(guideScrollX);
                r.y -= Mathf.Round(guideScroll);
                if (r.yMax <= 0 || r.y >= view.height) continue;
                Box(r, Navy);
                Border(r, Line);
                Label(new Rect(r.x, r.y + 1, r.width, 25), block.Title, 16, White, TextAnchor.MiddleCenter, true);
                float start = r.center.x - block.Width * cell * .5f + 29;
                for (int i = 0; i < guideRows.Count; i++)
                {
                    int faction = guideRows[i];
                    string label = faction == 0 ? "GEU" : W.Factions[faction];
                    Label(new Rect(start - 66, r.y + 39 + i * cell, 58, cell), HudFit(label, 58, 12),
                        12, GuideColor(faction), TextAnchor.MiddleCenter, true);
                }
                float x = start;
                for (int t = 0; t < 4; t++)
                {
                    int columns = block.Columns[t];
                    if (columns == 0) continue;
                    Label(new Rect(x, r.y + 22, columns * cell, 16), GuideTiers[t], 11, Muted, TextAnchor.MiddleCenter, true);
                    if (x > start)
                        for (float y = r.y + 27; y < r.yMax - 10; y += 7)
                            Box(new Rect(x - 1, y, 1, 4), Line);
                    float top = r.y + 39;
                    foreach (int faction in guideRows)
                    {
                        var entries = block.Cells[t, faction];
                        if (entries != null && top < view.height && top + cell > 0)
                            for (int i = 0; i < entries.Count; i++)
                            {
                                Rect tile = new Rect(x + i * cell + 3, top + 2, cell - 6, cell - 5);
                                if (tile.xMax > 0 && tile.x < view.width && GuideTile(tile, entries[i], inside)) hover = entries[i];
                            }
                        top += cell;
                    }
                    x += columns * cell;
                }
            }
            GUI.EndGroup();
            if (hover != null) GuideTooltip(view, hover);
        }

        bool GuideTile(Rect r, GuideEntry entry, bool inside)
        {
            var d = entry.Spec;
            bool over = inside && r.Contains(Event.current.mousePosition);
            bool pinned = guidePins.Contains(entry);
            Color color = GuideColor(d.Faction);
            Box(r, Color.Lerp(Navy, color, over ? .32f : pinned ? .24f : .1f));
            Border(r, pinned ? Cyan : over ? White : Fade(color, .54f), pinned || over ? 2 : 1);
            if (Event.current.type == EventType.Repaint)
            {
                var texture = fleet.Thumbnail(d, color);
                if (texture) GUI.DrawTexture(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), texture, ScaleMode.ScaleToFit);
                else StrategicIcon(new Rect(r.center.x - 13, r.center.y - 13, 26, 26), d, color);
                StrategicIcon(new Rect(r.x + 1, r.y + 1, 15, 15), d, color);
                if (pinned)
                {
                    var badge = new Rect(r.xMax - 16, r.yMax - 16, 16, 16);
                    Box(badge, Cyan);
                    Label(badge, (guidePins.IndexOf(entry) + 1).ToString(), 12, Navy, TextAnchor.MiddleCenter, true);
                }
            }
            bool addToComparison = Event.current.shift;
            if (GUI.Button(r, GUIContent.none, GUIStyle.none) && over)
            {
                GUI.FocusControl(null);
                Click();
                if (addToComparison) ToggleGuidePin(entry);
                else InspectEntry(entry);
            }
            return over;
        }

        void GuideTooltip(Rect view, GuideEntry entry)
        {
            if (Event.current.type != EventType.Repaint) return;
            var d = entry.Spec;
            var p = Event.current.mousePosition;
            var r = new Rect(p.x + 18, p.y + 16, 306, 98);
            if (r.xMax > view.xMax) r.x = p.x - 18 - r.width;
            if (r.yMax > view.yMax) r.y = p.y - 16 - r.height;
            Box(r, GuideCard);
            Border(r, GuideColor(d.Faction));
            UnitTitle(new Rect(r.x + 11, r.y + 6, 284, 23), d.Name, 18);
            Label(new Rect(r.x + 11, r.y + 30, 284, 20), $"{ShortFaction(d)}   ·   {HudTier(d.Tier)}   ·   {entry.Role}", 14, GuideColor(d.Faction));
            string cost = d.Role == Role.Commander ? "Starting unit" : $"{GuideNumber(d.Mass)} mass    ·    {GuideNumber(d.Energy)} energy";
            Label(new Rect(r.x + 11, r.y + 51, 284, 20), $"{GuideNumber(d.HP)} HP    ·    {cost}", 13, White);
            Label(new Rect(r.x + 11, r.y + 74, 284, 17), "Click to inspect    ·    Shift-click to compare", 13, Muted);
        }
    }
}
