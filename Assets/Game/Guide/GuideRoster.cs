using UnityEngine;
using static Tide.Ink;

namespace Tide
{
    public partial class Game
    {
        static readonly string[] GuideGroups = {
            "Land", "Air", "Naval", "Construction", "Experimental",
            "Factories", "Weapons", "Support", "Intelligence", "Economy"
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

        const int GuideGroupHeight = 28;
        float guideContentHeight, guideContentWidth;
        bool guideLayoutDirty;

        void ShowGuideGrid(bool grid)
        {
            if (grid == guideGrid) return;
            guideGrid = grid;
            guideLayoutDirty = revealGuideSelection = true;
        }

        float LayoutRoster(float width)
        {
            if (!guideLayoutDirty && guideContentWidth == width) return guideContentHeight;
            guideLayoutDirty = false;
            guideContentWidth = width;
            int columns = guideGrid ? 4 : 1;
            float tile = width / columns;
            float stride = guideGrid ? Mathf.Min(100, Mathf.Floor(tile) + 22) : 61;
            int group = -1, column = 0;
            float top = 0;
            foreach (var entry in guideResults)
            {
                if (group != entry.Group)
                {
                    if (column != 0) top += stride;
                    group = entry.Group;
                    top += GuideGroupHeight;
                    column = 0;
                }
                entry.Bounds = new Rect(tile * column, top, tile - (guideGrid ? 4 : 0), stride - 4);
                if (++column == columns)
                {
                    top += stride;
                    column = 0;
                }
            }
            guideContentHeight = top + (column > 0 ? stride : 0);
            return guideContentHeight;
        }

        void GuideRoster(Rect area)
        {
            Box(area, Navy);
            Border(area, Line);
            Label(new Rect(area.x + 12, area.y, area.width - 132, 42),
                $"{guideResults.Count} / {guideEntries.Count} units", 14, White, bold: true);
            if (Button(new Rect(area.xMax - 122, area.y + 7, 54, 28), "List", !guideGrid, "Show names and roles", 13))
                ShowGuideGrid(false);
            if (Button(new Rect(area.xMax - 64, area.y + 7, 54, 28), "Grid", guideGrid, "Show more portraits", 13))
                ShowGuideGrid(true);
            var view = new Rect(area.x + 8, area.y + 43, area.width - 32, area.height - 78);
            float height = LayoutRoster(view.width);
            if (revealGuideSelection && guideSelected != null)
            {
                var bounds = guideSelected.Bounds;
                if (bounds.y < guideScroll || bounds.yMax > guideScroll + view.height)
                    guideScroll = bounds.y - (view.height - bounds.height) * .5f;
                revealGuideSelection = false;
            }
            var ev = Event.current;
            if (ev.type == EventType.ScrollWheel && area.Contains(ev.mousePosition))
            {
                guideScroll += ev.delta.y * 20;
                ev.Use();
            }
            guideScroll = Mathf.Clamp(guideScroll, 0, Mathf.Max(0, height - view.height));
            if (height > view.height)
                guideScroll = GUI.VerticalScrollbar(new Rect(area.xMax - 18, view.y, 14, view.height),
                    guideScroll, view.height, 0, height);

            bool inside = view.Contains(ev.mousePosition);
            int group = -1;
            GUI.BeginGroup(view);
            foreach (var entry in guideResults)
            {
                Rect tile = entry.Bounds;
                tile.y -= Mathf.Round(guideScroll);
                if (tile.y - GuideGroupHeight >= view.height) break;
                if (group != entry.Group)
                {
                    group = entry.Group;
                    if (tile.y > 0)
                    {
                        var header = new Rect(0, tile.y - GuideGroupHeight, view.width, GuideGroupHeight - 3);
                        Box(header, GuideCard);
                        Label(new Rect(8, header.y, header.width - 16, header.height), GuideGroups[group], 13, Cyan, bold: true);
                    }
                }
                if (tile.yMax > 0 && tile.y < view.height) GuideTile(tile, entry, inside);
            }
            GUI.EndGroup();
            Label(new Rect(area.x + 6, area.yMax - 33, area.width - 12, 30),
                "Shift-click to compare up to 4 units", 12, Muted, TextAnchor.MiddleCenter);
        }

        void GuideTile(Rect r, GuideEntry entry, bool inside)
        {
            var d = entry.Spec;
            var ev = Event.current;
            bool over = inside && r.Contains(ev.mousePosition);
            int pin = guidePins.IndexOf(entry);
            bool selected = entry == guideSelected;
            Color color = GuideColor(d.Faction);
            Box(r, selected ? Color.Lerp(Navy, Cyan, .16f) : over ? Color.Lerp(Navy, color, .21f) : GuideCard);
            if (selected || over) Border(r, selected ? Cyan : color, selected ? 2 : 1);
            if (Event.current.type == EventType.Repaint)
            {
                float side = guideGrid ? r.height - 30 : r.height - 4;
                var image = new Rect(guideGrid ? r.center.x - side * .5f : r.x + 5, r.y + 2, side, side);
                var texture = fleet.Thumbnail(d, color);
                if (texture) GUI.DrawTexture(image, texture, ScaleMode.ScaleToFit);
                else StrategicIcon(new Rect(image.center.x - 13, image.center.y - 13, 26, 26), d, color);
                if (guideGrid)
                {
                    GuideGridName(new Rect(r.x + 4, r.yMax - 30, r.width - 8, 28), d.Name, selected ? Cyan : White);
                    Box(new Rect(r.x + 2, r.y + 2, 21, 14), Fade(Navy, .8f));
                    Label(new Rect(r.x + 2, r.y + 2, 21, 14), GuideTiers[d.Tier - 1], 10, color, TextAnchor.MiddleCenter, true);
                }
                else
                {
                    float x = image.xMax + 7;
                    float width = r.xMax - x - 10;
                    UnitTitle(new Rect(x, r.y + 5, width - 43, 23), d.Name, 16);
                    Label(new Rect(r.xMax - 49, r.y + 6, 39, 21), GuideTiers[d.Tier - 1], 12, color, TextAnchor.MiddleRight, true);
                    string faction = HudFit(ShortFaction(d), 68, 12);
                    float space = ButtonTextWidth(faction, 12) + 9;
                    Label(new Rect(x, r.y + 28, space, 22), faction, 12, color, bold: true);
                    Label(new Rect(x + space, r.y + 28, width - space, 22),
                        HudFit(entry.Role, width - space, 13), 13, Muted);
                }
                if (pin >= 0)
                {
                    var badge = new Rect(guideGrid ? r.xMax - 19 : r.x + 3, r.y + 3, 16, 16);
                    Box(badge, Cyan);
                    Label(badge, (pin + 1).ToString(), 12, Navy, TextAnchor.MiddleCenter, true);
                }
                if (over)
                    Tip(r, $"{d.Name}   ·   {ShortFaction(d)}   ·   {entry.Role}   ·   {GuideNumber(d.HP)} HP");
            }
            bool compare = ev.shift;
            if (GUI.Button(r, GUIContent.none, GUIStyle.none) && over)
            {
                GUI.FocusControl(null);
                Click();
                if (compare) ToggleGuidePin(entry);
                else if (!selected) InspectEntry(entry, guideMode == GuideMode.Weapon);
            }
        }

        static void GuideGridName(Rect r, string name, Color color)
        {
            int size = r.width < 60 ? 11 : 12;
            if (ButtonTextWidth(name, size) > r.width)
            {
                int split = name.IndexOf(' ');
                if (split > 0) name = name.Substring(0, split) + "\n" + name.Substring(split + 1);
                while (size > 10 && ButtonTextWidth(name, size) > r.width) size--;
                if (ButtonTextWidth(name, size) > r.width)
                {
                    int length = name.Length;
                    while (length > 1 && ButtonTextWidth(name.Substring(0, length) + "…", size) > r.width) length--;
                    name = name.Substring(0, length).TrimEnd() + "…";
                }
            }
            Label(r, name, size, color, TextAnchor.MiddleCenter, true);
        }
    }
}
