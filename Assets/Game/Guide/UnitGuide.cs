using System;
using System.Collections.Generic;
using UnityEngine;
using static Tide.Ink;

namespace Tide
{
    public partial class Game
    {
        sealed class GuideEntry
        {
            public Spec Spec;
            public GuideMount[] Mounts;
            public GuideMount Weapon => Mounts[MountIndex];
            public string Role, Search, Acquire, Facts;
            public int Category, MountIndex, Group;
            public Rect Bounds;
        }

        static readonly string[] GuideCategories = { "All", "Land", "Air", "Naval", "Base" };
        static readonly string[] GuideTiers = { "T1", "T2", "T3", "EXP" };
        static readonly Color[] GuideColors = {
            new Color32(111, 181, 255, 255), new Color32(255, 125, 106, 255),
            new Color32(136, 226, 147, 255), new Color32(255, 202, 99, 255)
        };
        static readonly Color GuideCard = new Color32(13, 31, 44, 255);
        readonly List<GuideEntry> guideEntries = new();
        readonly List<GuideEntry> guideResults = new();
        readonly List<GuideEntry> guidePins = new();
        World guideWorld;
        GuideEntry guideSelected;
        string guideQuery = "";
        int guideCategory, guideFaction = -1, guideTier;
        bool guideDirty, guideComparing, guideExpanded, guideGrid, revealGuideSelection;
        float guideScroll;

        static Color GuideColor(int faction) => (uint)faction < GuideColors.Length ? GuideColors[faction] : Muted;

        public void GuideFocus(Spec focus)
        {
            GuideCatalog();
            GuideBack();
            GuideFind();
            if (focus == null) return;
            var entry = guideEntries.Find(e => e.Spec.Id == focus.Id);
            if (entry != null) InspectEntry(entry);
        }

        void GuideBack()
        {
            guideExpanded = false;
            // Comparing weapons can advance the mount on the selected card.
            if (guideComparing && guideSelected != null && guideMode == GuideMode.Weapon)
                SelectGuideTab(GuideMode.Weapon, guideSelected.MountIndex);
            guideComparing = false;
        }

        void InspectEntry(GuideEntry entry, bool keepWeapon = false)
        {
            // A pinned unit or a unit opened from the map can be outside the current search.
            if (!guideResults.Contains(entry))
            {
                GuideResetFilters();
                GuideFind();
            }
            guideSelected = entry;
            revealGuideSelection = true;
            guideComparing = false;
            bool weapon = entry.Mounts.Length > 0 && (entry.Spec.Building || keepWeapon);
            SelectGuideTab(weapon ? GuideMode.Weapon : GuideMode.Movement, entry.MountIndex);
        }

        void GuideResetFilters()
        {
            guideQuery = "";
            guideCategory = guideTier = 0;
            guideFaction = -1;
            guideDirty = true;
        }

        void GuideCatalog()
        {
            if (guideWorld == W) return;
            guideWorld = W;
            guideExpanded = guideComparing = false;
            guideSelected = null;
            GuideResetFilters();
            guidePins.Clear();
            guideEntries.Clear();
            if (W == null) return;

            foreach (Spec d in W.Specs.Values)
            {
                if (d.Debris) continue;
                string faction = d.Faction >= 0 && d.Faction < W.Factions.Count ? W.Factions[d.Faction] : "Independent";
                string role = RoleTitle(d);
                int category = d.Building ? 4 : d.Layer == Layer.Air ? 2
                    : d.MadeAt == Branch.Naval || d.Layer == Layer.Naval || d.Layer == Layer.Sub ? 3 : 1;
                var mounts = W.GuideMounts(d);
                var entry = new GuideEntry
                {
                    Spec = d, Role = role, Category = category, Mounts = mounts,
                    Search = string.Join(" ", d.Name, d.Id, role, faction, GuideCategories[category],
                        d.Layer, "tier " + d.Tier, "T" + d.Tier, d.Role, d.ClassName, ClassSearch(mounts),
                        d.Building ? "building structure" : category == 3 ? "sea" : "", d.Tier == 4 ? "experimental" : "")
                };
                entry.Group = GuideGroup(entry);
                guideEntries.Add(entry);
            }
            guideEntries.Sort((a, b) => a.Group != b.Group ? a.Group.CompareTo(b.Group) : ComparePlansByTier(a.Spec, b.Spec));
        }

        void GuideFind()
        {
            if (!guideDirty) return;
            guideDirty = false;
            guideLayoutDirty = true;
            guideScroll = 0;
            guideResults.Clear();
            string[] words = guideQuery.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (GuideEntry entry in guideEntries)
            {
                if (guideCategory > 0 && entry.Category != guideCategory ||
                    guideFaction >= 0 && entry.Spec.Faction != guideFaction ||
                    guideTier > 0 && entry.Spec.Tier != guideTier) continue;
                bool match = true;
                foreach (string word in words)
                    if (entry.Search.IndexOf(word, StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        match = false;
                        break;
                    }
                if (!match) continue;
                guideResults.Add(entry);
            }
            if (guideResults.Count == 0)
            {
                guideSelected = null;
                guideTarget = guidePassenger = null;
            }
            else if (!guideResults.Contains(guideSelected))
                InspectEntry(guideResults[0], guideMode == GuideMode.Weapon);
            revealGuideSelection = true;
        }

        public void DrawUnitGuide(Rect r)
        {
            GuideCatalog();
            if (W == null)
            {
                Label(r, "Start a match to browse the unit roster.", 20, White, TextAnchor.MiddleCenter);
                return;
            }
            if (guideComparing)
            {
                GuideComparison(r);
                return;
            }
            float left = Mathf.Clamp(Mathf.Round(r.width * .24f), 288, 374);
            GuideFilters(new Rect(r.x, r.y, r.width, 36), left);
            GuideFind();
            var roster = new Rect(r.x, r.y + 47, left, r.height - 47);
            var details = new Rect(roster.xMax + 14, roster.y, r.width - left - 14, roster.height);
            GuideRoster(roster);
            if (guideSelected != null) GuideDetail(details, guideSelected);
            else
            {
                Box(details, Navy);
                Border(details, Line);
                Label(new Rect(details.x, details.center.y - 47, details.width, 32),
                    "No matching units", 21, White, TextAnchor.MiddleCenter, true);
                if (Button(new Rect(details.center.x - 91, details.center.y + 2, 182, 34), "Reset search and filters"))
                {
                    GUI.FocusControl(null);
                    GuideResetFilters();
                }
            }
        }

        void GuideFilters(Rect r, float left)
        {
            var search = new Rect(r.x, r.y, left - 68, r.height);
            GUI.SetNextControlName("TideGuideSearch");
            string next = InputBox(search, guideQuery, 64);
            if (next != guideQuery)
            {
                guideQuery = next;
                guideDirty = true;
            }
            if (string.IsNullOrEmpty(next) && GUI.GetNameOfFocusedControl() != "TideGuideSearch")
                Label(new Rect(search.x + 10, search.y, search.width - 15, search.height), "Search name, role, weapon", 14, Muted);
            if (Button(new Rect(search.xMax + 6, r.y, 62, r.height), "Reset", false, "Clear search and filters"))
            {
                GUI.FocusControl(null);
                GuideResetFilters();
            }

            float x = r.x + left + 14;
            float available = r.xMax - x - 150 - 36;
            Rect Next(float width)
            {
                var cell = new Rect(x, r.y, width - 4, r.height);
                x += width;
                return cell;
            }

            int factions = Mathf.Min(5, W.Factions.Count);
            float factionWidth = available * .39f / factions;
            for (int i = 0; i < Mathf.Min(4, factions); i++)
            {
                var tab = Next(factionWidth);
                bool active = guideFaction == i;
                Color color = GuideColor(i);
                if (Button(tab, "", active, W.Factions[i]))
                {
                    guideFaction = active ? -1 : i;
                    guideDirty = true;
                }
                Box(new Rect(tab.x, tab.yMax - 2, tab.width, 2), color);
                int size = tab.width < 63 ? 12 : 14;
                Label(tab, HudFit(i == 0 ? "GEU" : W.Factions[i], tab.width - 4, size), size, color, TextAnchor.MiddleCenter, true);
            }
            if (W.Factions.Count > 4)
            {
                bool mod = guideFaction >= 4;
                string caption = mod ? W.Factions[guideFaction] : "Mods";
                if (Button(Next(factionWidth), HudFit(caption, factionWidth - 10, 13), mod, caption + " · Cycle mod factions", 13))
                {
                    guideFaction = !mod ? 4 : guideFaction + 1 == W.Factions.Count ? -1 : guideFaction + 1;
                    guideDirty = true;
                }
            }
            x += 12;
            for (int i = 1; i < GuideCategories.Length; i++)
                if (Button(Next(available * .0875f), GuideCategories[i], guideCategory == i))
                {
                    guideCategory = guideCategory == i ? 0 : i;
                    guideDirty = true;
                }
            x += 12;
            for (int i = 1; i <= GuideTiers.Length; i++)
                if (Button(Next(available * .065f), GuideTiers[i - 1], guideTier == i))
                {
                    guideTier = guideTier == i ? 0 : i;
                    guideDirty = true;
                }
            x += 12;
            if (Button(Next(116), $"Compare  {guidePins.Count}", guidePins.Count > 0, "Shift-click units to add up to four."))
            {
                if (guidePins.Count == 0) Toast("Shift-click units to add them to the comparison.");
                else if (guidePins.Count == 1) InspectEntry(guidePins[0]);
                else guideComparing = true;
            }
            if (Button(Next(38), "×", false, "Clear comparison", 19)) guidePins.Clear();
        }

        void ToggleGuidePin(GuideEntry entry)
        {
            if (guidePins.Remove(entry)) return;
            if (guidePins.Count == 4) Toast("Remove a unit from the comparison before adding another.");
            else guidePins.Add(entry);
        }

        Unit GuideProducer(Spec d, out string label)
        {
            Unit own = null, builder = null;
            foreach (var u in W.Units)
            {
                if (u.Owner != Local || !u.Ready) continue;
                if (u.Def == d) own = u;
                if ((d.MadeAt != Branch.None || d.Building || d.Tier == 4) && W.CanMake(u, d))
                {
                    if (builder == null || builder.First != null && u.First == null) builder = u;
                }
            }
            if (builder != null)
            {
                label = "Select " + RoleTitle(builder.Def).ToLowerInvariant();
                return builder;
            }
            label = "Find this unit";
            return own;
        }

        static string GuideNumber(float value) => value.ToString("#,##0.#");
        static string GuideDistance(float world)
        {
            float meters = world * 10;
            return meters >= 1000 ? $"{(meters / 1000):0.##} km" : $"{GuideNumber(meters)} m";
        }
    }
}
