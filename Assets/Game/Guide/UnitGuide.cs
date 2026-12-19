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
            public string Role, Search, Acquire, Facts;
            public int Category, MountIndex;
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
        bool guideDirty, guideComparing, inspecting;
        float guideScroll;

        static Color GuideColor(int faction) => (uint)faction < GuideColors.Length ? GuideColors[faction] : Muted;

        public void GuideFocus(Spec focus)
        {
            GuideBack();
            GuideCatalog();
            if (focus == null) return;
            var entry = guideEntries.Find(e => e.Spec.Id == focus.Id);
            if (entry != null) InspectEntry(entry);
        }

        void GuideBack()
        {
            inspecting = guideComparing = false;
        }

        void InspectEntry(GuideEntry entry)
        {
            guideSelected = entry;
            inspecting = true;
            guideComparing = false;
            SelectGuideTab(entry.Spec.Building && entry.Spec.Guns.Length > 0 ? GuideMode.Weapon : GuideMode.Movement,
                entry.MountIndex);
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
            GuideBack();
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
                guideEntries.Add(new GuideEntry
                {
                    Spec = d, Role = role, Category = category,
                    Search = string.Join(" ", d.Name, d.Id, role, faction, GuideCategories[category],
                        d.Layer, "tier " + d.Tier, "T" + d.Tier, d.Role, d.ClassName, ClassSearch(d),
                        d.Building ? "building structure" : category == 3 ? "sea" : "", d.Tier == 4 ? "experimental" : "")
                });
            }
            guideEntries.Sort((a, b) => ComparePlansByTier(a.Spec, b.Spec));
        }

        void GuideFind()
        {
            if (!guideDirty) return;
            guideDirty = false;
            guideScrollX = guideScroll = 0;
            guideResults.Clear();
            foreach (var block in guideBlocks) block.Clear(W.Factions.Count);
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
                guideBlocks[GuideGroup(entry)].Add(entry);
            }
            guideRows.Clear();
            for (int i = 0; i < W.Factions.Count; i++)
                if (guideResults.Exists(e => e.Spec.Faction == i)) guideRows.Add(i);
            if (!guideResults.Contains(guideSelected))
                guideSelected = guideResults.Count == 0 ? null : guideResults[0];
        }

        public void DrawUnitGuide(Rect r)
        {
            GuideCatalog();
            if (W == null)
            {
                Label(r, "Start a match to browse the unit roster.", 20, White, TextAnchor.MiddleCenter);
                return;
            }
            if (inspecting) GuideDetail(r, guideSelected);
            else if (guideComparing) GuideComparison(r);
            else
            {
                GuideFilters(new Rect(r.x, r.y, r.width, 36));
                GuideFind();
                GuideRoster(new Rect(r.x, r.y + 47, r.width, r.height - 76));
                Label(new Rect(r.x, r.yMax - 25, 170, 26), $"{guideResults.Count} / {guideEntries.Count} units", 14, Muted, bold: true);
                Label(new Rect(r.x + 175, r.yMax - 25, r.width - 175, 26),
                    "Click to inspect    ·    Shift-click to compare up to 4 units    ·    Scroll to browse", 14, Muted, TextAnchor.MiddleRight);
            }
        }

        void GuideFilters(Rect r)
        {
            float x = r.x;
            Rect Next(float width)
            {
                var cell = new Rect(x, r.y, width, r.height);
                x += width + 4;
                return cell;
            }
            if (Button(Next(112), $"Compare  {guidePins.Count}", guidePins.Count > 0, "Shift-click portraits to select units.", 14))
            {
                if (guidePins.Count == 0) Toast("Shift-click portraits to add them to the comparison.");
                else if (guidePins.Count == 1) InspectEntry(guidePins[0]);
                else guideComparing = true;
            }
            if (Button(Next(32), "×", false, "Clear comparison", 19)) guidePins.Clear();
            x += 8;
            var search = Next(r.width - 1000);
            GUI.SetNextControlName("TideGuideSearch");
            string next = InputBox(search, guideQuery, 64);
            if (next != guideQuery)
            {
                guideQuery = next;
                guideDirty = true;
            }
            if (string.IsNullOrEmpty(next) && GUI.GetNameOfFocusedControl() != "TideGuideSearch")
                Label(new Rect(search.x + 10, search.y, search.width - 15, search.height),
                    search.width < 205 ? "Search units" : "Search name, role, weapon", 14, Muted);
            x += 8;
            for (int i = 0; i < Mathf.Min(4, W.Factions.Count); i++)
            {
                var tab = Next(W.Factions.Count > 4 ? 53 : 69);
                bool active = guideFaction == i;
                Color color = GuideColor(i);
                if (Button(tab, "", active, W.Factions[i]))
                {
                    guideFaction = active ? -1 : i;
                    guideDirty = true;
                }
                Box(new Rect(tab.x, tab.yMax - 2, tab.width, 2), color);
                Label(tab, i == 0 ? "GEU" : W.Factions[i], 14, color, TextAnchor.MiddleCenter, true);
            }
            if (W.Factions.Count > 4)
            {
                bool mod = guideFaction >= 4;
                string caption = mod ? W.Factions[guideFaction] : "Mods";
                if (Button(Next(60), HudFit(caption, 52, 13), mod, caption + " · Cycle mod factions", 13))
                {
                    guideFaction = !mod ? 4 : guideFaction + 1 == W.Factions.Count ? -1 : guideFaction + 1;
                    guideDirty = true;
                }
            }
            x += 8;
            for (int i = 1; i < GuideCategories.Length; i++)
                if (Button(Next(62), GuideCategories[i], guideCategory == i))
                {
                    guideCategory = guideCategory == i ? 0 : i;
                    guideDirty = true;
                }
            x += 8;
            for (int i = 1; i <= GuideTiers.Length; i++)
                if (Button(Next(42), GuideTiers[i - 1], guideTier == i))
                {
                    guideTier = guideTier == i ? 0 : i;
                    guideDirty = true;
                }
            if (Button(new Rect(r.xMax - 60, r.y, 60, r.height), "Reset", false, "Clear search and filters"))
            {
                GUI.FocusControl(null);
                GuideResetFilters();
            }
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
