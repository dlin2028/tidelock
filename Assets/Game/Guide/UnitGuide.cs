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
            public string Role, Faction, Search, Use, Acquire, Risk, Facts;
            public int Category, MountIndex;
        }

        static readonly string[] GuideCategories = { "All", "Land", "Air", "Sea", "Buildings" };
        static readonly string[] GuideTierNames = { "Any tier", "Tier 1 · Basic", "Tier 2 · Advanced", "Tier 3 · Elite", "Tier 4 · Experimental" };
        static readonly Color GuideCard = new Color32(13, 31, 44, 255);
        readonly List<GuideEntry> guideEntries = new List<GuideEntry>();
        readonly List<GuideEntry> guideResults = new List<GuideEntry>();
        World guideWorld;
        GuideEntry guideSelected;
        string guideQuery = "";
        int guideCategory, guideFaction = -1, guideTier, guideResultPage;
        bool guideDirty;
        bool inspecting, spinning, comparing;
        float viewTilt, viewYaw, viewScale;

        public void GuideFocus(Spec focus)
        {
            inspecting = comparing = false;
            GuideCatalog();
            if (focus == null) return;
            GuideResetFilters();
            guideSelected = guideEntries.Find(entry => entry.Spec.Id == focus.Id);
        }

        void GuideResetFilters()
        {
            guideQuery = "";
            guideCategory = guideTier = guideResultPage = 0;
            guideFaction = -1;
            guideDirty = true;
        }

        void GuideCatalog()
        {
            if (guideWorld == W) return;
            guideWorld = W;
            guideSelected = null;
            GuideResetFilters();
            guideEntries.Clear();
            if (W == null) return;

            int home = Local >= 0 && Local < W.Players.Length ? W.Players[Local].Seat.Faction : -1;
            foreach (Spec d in W.Specs.Values)
            {
                if (d.Debris) continue;
                string faction = d.Faction >= 0 && d.Faction < W.Factions.Count ? W.Factions[d.Faction] : "Independent";
                string role = RoleTitle(d);
                int category = d.Building ? 4 : d.Layer == Layer.Air ? 2
                    : d.MadeAt == Branch.Naval || d.Layer == Layer.Naval || d.Layer == Layer.Sub ? 3 : 1;
                var entry = new GuideEntry
                {
                    Spec = d, Role = role, Faction = faction, Category = category,
                    Search = string.Join(" ", d.Name, d.Id, role, faction, GuideCategories[category],
                        d.Layer, "tier " + d.Tier, d.Role, d.ClassName, ClassSearch(d))
                };
                guideEntries.Add(entry);
                if (d.Role == Role.Commander && d.Faction == home) guideSelected = entry;
            }
            guideEntries.Sort((a, b) =>
            {
                int local = (b.Spec.Faction == home).CompareTo(a.Spec.Faction == home);
                if (local != 0) return local;
                int tier = a.Spec.Tier.CompareTo(b.Spec.Tier);
                return tier != 0 ? tier : string.Compare(a.Spec.Name, b.Spec.Name, StringComparison.OrdinalIgnoreCase);
            });
        }

        void GuideFind(int rows)
        {
            if (!guideDirty) return;
            guideDirty = false;
            guideResults.Clear();
            string[] words = guideQuery.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (GuideEntry entry in guideEntries)
            {
                if (guideCategory > 0 && entry.Category != guideCategory ||
                    guideFaction >= 0 && entry.Spec.Faction != guideFaction ||
                    guideTier > 0 && entry.Spec.Tier != guideTier)
                    continue;
                bool match = true;
                foreach (string word in words)
                    if (entry.Search.IndexOf(word, StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        match = false;
                        break;
                    }
                if (match) guideResults.Add(entry);
            }
            if (!guideResults.Contains(guideSelected))
                guideSelected = guideResults.Count == 0 ? null : guideResults[0];
            guideResultPage = guideSelected == null ? 0 : guideResults.IndexOf(guideSelected) / rows;
        }

        public void DrawUnitGuide(Rect r)
        {
            GuideCatalog();
            if (W == null)
            {
                Label(r, "Start a match to browse the unit roster.", 20, White, TextAnchor.MiddleCenter);
                return;
            }

            const int rowHeight = 46;
            float listWidth = Mathf.Clamp(r.width * .35f, 300, 375);
            var list = new Rect(r.x, r.y, listWidth, r.height);
            var detail = new Rect(list.xMax + 18, r.y, r.width - listWidth - 18, r.height);
            Box(list, Fade(Navy, .74f));
            Border(list, Line);
            GuideFilters(new Rect(list.x + 10, list.y + 10, list.width - 20, 128));
            int rows = Mathf.Max(1, Mathf.FloorToInt((list.height - 208) / rowHeight));
            GuideFind(rows);

            var results = new Rect(list.x + 10, list.y + 164, list.width - 20, rows * rowHeight);
            Label(new Rect(results.x + 3, list.y + 140, results.width, 22),
                guideResults.Count == 1 ? "1 unit" : $"{guideResults.Count} units", 14, Muted, bold: true);
            int pages = Mathf.Max(1, Mathf.CeilToInt(guideResults.Count / (float)rows));
            guideResultPage = Mathf.Clamp(guideResultPage, 0, pages - 1);
            if (Event.current.type == EventType.ScrollWheel && results.Contains(Event.current.mousePosition))
            {
                guideResultPage = Mathf.Clamp(guideResultPage + Math.Sign(Event.current.delta.y), 0, pages - 1);
                Event.current.Use();
            }

            int first = rows * guideResultPage;
            GuideEntry preview = null;
            for (int i = first; i < Mathf.Min(guideResults.Count, first + rows); i++)
            {
                var row = new Rect(results.x, results.y + (i - first) * rowHeight, results.width, rowHeight - 4);
                GuideRow(row, guideResults[i]);
                if (row.Contains(Event.current.mousePosition)) preview = guideResults[i];
            }
            if (guideResults.Count == 0)
                Wrap(new Rect(results.x + 8, results.y + 12, results.width - 16, 75),
                    "No matching units. Try a shorter search or reset the filters.", 17, Muted);
            GuidePageBar(new Rect(results.x, list.yMax - 39, results.width, 30), pages);

            if (guideSelected != null)
            {
                if (inspecting) GuideModel(detail, guideSelected);
                else GuideDetail(detail, preview ?? guideSelected);
            }
            else
            {
                Box(detail, GuideCard);
                Border(detail, Line);
                Label(detail, "No unit selected", 20, Muted, TextAnchor.MiddleCenter);
            }
        }

        void GuideFilters(Rect r)
        {
            var search = new Rect(r.x, r.y, r.width - 60, 38);
            GUI.SetNextControlName("TideGuideSearch");
            string next = InputBox(search, guideQuery, 64);
            if (next != guideQuery)
            {
                guideQuery = next;
                guideDirty = true;
            }
            if (string.IsNullOrEmpty(next) && GUI.GetNameOfFocusedControl() != "TideGuideSearch")
                Label(new Rect(search.x + 10, search.y, search.width - 15, search.height), "Search unit name or role", 15, Muted);
            if (Button(new Rect(search.xMax + 6, search.y, 54, search.height), "Reset", false,
                "Clear the search and all filters.", 12))
            {
                GUI.FocusControl(null);
                GuideResetFilters();
            }

            float cell = r.width / GuideCategories.Length;
            for (int i = 0; i < GuideCategories.Length; i++)
            {
                var tab = new Rect(r.x + i * cell, r.y + 46, cell - (i == GuideCategories.Length - 1 ? 0 : 4), 32);
                if (Button(tab, GuideCategories[i], guideCategory == i, "", 13) && guideCategory != i)
                {
                    guideCategory = i;
                    guideDirty = true;
                }
            }

            float factionWidth = (r.width - 6) * .54f;
            string faction = guideFaction < 0 ? "All factions" : W.Factions[guideFaction];
            if (Button(new Rect(r.x, r.y + 85, factionWidth, 32), faction + "  ›", guideFaction >= 0, "Cycle through faction filters.", 12))
            {
                guideFaction = (guideFaction + 2) % (W.Factions.Count + 1) - 1;
                guideDirty = true;
            }
            if (Button(new Rect(r.x + factionWidth + 6, r.y + 85, r.width - factionWidth - 6, 32), GuideTierNames[guideTier] + "  ›",
                guideTier > 0, "Cycle through technology tiers.", 13))
            {
                guideTier = (guideTier + 1) % GuideTierNames.Length;
                guideDirty = true;
            }
        }

        void GuideRow(Rect r, GuideEntry entry)
        {
            bool selected = entry == guideSelected;
            bool over = r.Contains(Event.current.mousePosition);
            Color accent = selected || over ? Cyan : Muted;
            Box(r, selected ? Fade(Cyan, .14f) : over ? Fade(Cyan, .08f) : GuideCard);
            if (selected || over) Border(r, Fade(Cyan, selected ? .68f : .38f));
            if (selected) Box(new Rect(r.x, r.y, 3, r.height), Cyan);
            var icon = new Rect(r.x + 4, r.y + 1, 40, 40);
            Box(icon, Fade(Navy, .81f));
            Portrait(icon, entry.Spec);
            StrategicIcon(new Rect(r.x + 48, r.y + 8, 25, 25), entry.Spec, accent);
            Label(new Rect(r.x + 79, r.y + 3, r.width - 117, 19), entry.Role, 15, White, bold: true);
            Label(new Rect(r.x + 79, r.y + 21, r.width - 85, 18), entry.Spec.Name + " · " + ShortFaction(entry.Spec), 13, Muted);
            Label(new Rect(r.xMax - 37, r.y + 3, 29, 18), "T" + entry.Spec.Tier, 13, accent, TextAnchor.MiddleRight, true);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none))
            {
                guideSelected = entry;
                GUI.FocusControl(null);
                Click();
            }
        }

        void GuidePageBar(Rect r, int pages)
        {
            var previous = new Rect(r.x, r.y, 79, r.height);
            var next = new Rect(r.xMax - 79, r.y, 79, r.height);
            if (guideResultPage > 0 && Button(previous, "‹  Previous", false, "", 13)) guideResultPage--;
            if (guideResultPage + 1 < pages && Button(next, "Next  ›", false, "", 13)) guideResultPage++;
            Label(r, $"{guideResultPage + 1} / {pages}", 14, Muted, TextAnchor.MiddleCenter);
        }

        void ResetModelView()
        {
            viewTilt = comparing ? 20 : 26;
            viewYaw = comparing ? 110 : 143;
            viewScale = 1;
            spinning = false;
        }

        Spec inspected;
        Texture inspection;

        void UpdateInspection(Color livery)
        {
            inspected = panel == 6 && inspecting ? guideSelected?.Spec : null;
            if (inspected == null) return;
            if (spinning) viewYaw += 24 * Time.unscaledDeltaTime;
            inspection = fleet.Inspect(inspected, livery, viewYaw, viewTilt, viewScale, Time.unscaledTime, comparing);
        }

        void ComparisonGrid(Rect stage, Spec subject)
        {
            // One game unit is ten metres. Match the camera's letterboxed orthographic projection.
            float step = Mathf.Min(stage.width, stage.height * inspection.width / inspection.height) / Fleet.ComparisonWidth;
            float depth = step * Mathf.Sin(viewTilt * Mathf.Deg2Rad);
            float floor = stage.center.y + Fleet.FloorDrop * step;
            Color Grid(int i) => Fade(Line, i % 5 == 0 ? .63f : .24f);
            int columns = Mathf.FloorToInt(stage.width / (2 * step));
            for (int i = -columns; i <= columns; i++)
                Box(new Rect(stage.center.x + step * i, stage.y + 35, 1, stage.height - 70), Grid(i));
            int first = Mathf.CeilToInt((stage.y + 35 - floor) / depth);
            int last = Mathf.FloorToInt((stage.yMax - 35 - floor) / depth);
            for (int i = first; i <= last; i++)
                Box(new Rect(stage.x, floor + depth * i, stage.width, 1), Grid(i));

            Label(new Rect(stage.x + 14, stage.y + 5, 120, 24), "10 m grid", 14, Muted);
            Label(new Rect(stage.center.x + Fleet.ReferenceX * step - 50, stage.yMax - 31, 100, 24),
                "Hearth", 14, Cyan, TextAnchor.MiddleCenter, true);
            Label(new Rect(stage.center.x + Fleet.SubjectX * step - 135, stage.yMax - 31, 270, 24),
                subject.Name, 14, White, TextAnchor.MiddleCenter, true);
        }

        void GuideModel(Rect area, GuideEntry entry)
        {
            Spec d = entry.Spec;
            Box(area, GuideCard);
            Border(area, Line);
            Label(new Rect(area.x + 19, area.y + 10, area.width - 313, 22),
                $"{entry.Faction}  /  {entry.Role}  /  Tier {d.Tier}", 14, Cyan, bold: true);
            Label(new Rect(area.x + 18, area.y + 31, area.width - 313, 34), d.Name, 23, White, bold: true);
            if (Button(new Rect(area.xMax - 285, area.y + 18, 130, 34), "Shared scale", comparing,
                "Compare with a Hearth on a 10 m grid.", 14))
            {
                comparing = !comparing;
                ResetModelView();
            }
            if (Button(new Rect(area.xMax - 147, area.y + 18, 131, 34), "‹  Unit details")) inspecting = comparing = false;
            var stage = new Rect(area.x + 1, area.y + 73, area.width - 2, area.height - 196);
            Box(stage, Navy);
            if (comparing && inspection) ComparisonGrid(stage, d);
            else
                for (int i = 1; i < 12; i++)
                    Box(new Rect(stage.x, stage.y + i * stage.height / 12, stage.width, 1), Fade(Line, .17f));
            var ev = Event.current;
            if (stage.Contains(ev.mousePosition))
            {
                if (ev.type == EventType.MouseDrag && ev.button == 0)
                {
                    spinning = false;
                    viewYaw -= ev.delta.x * .47f;
                    viewTilt = Mathf.Clamp(viewTilt + ev.delta.y * .31f, comparing ? 12 : -18, comparing ? 55 : 87);
                    ev.Use();
                }
                else if (ev.type == EventType.ScrollWheel)
                {
                    if (!comparing) viewScale = Mathf.Clamp(viewScale * Mathf.Exp(-ev.delta.y * .07f), .70f, 2.3f);
                    ev.Use();
                }
            }
            if (ev.type == EventType.Repaint && inspected == d && inspection)
                GUI.DrawTexture(stage, inspection, ScaleMode.ScaleToFit);
            Label(new Rect(area.x + 17, stage.yMax + 11, area.width - 358, 32),
                comparing ? "Drag to rotate  ·  Fixed scale" : "Drag to rotate  ·  Scroll to zoom", 14, Muted);
            if (Button(new Rect(area.xMax - (comparing ? 236 : 338), stage.yMax + 11, 122, 32),
                spinning ? "Stop rotation" : "Auto-rotate", spinning, "", 14)) spinning = !spinning;
            if (!comparing && Button(new Rect(area.xMax - 208, stage.yMax + 11, 43, 32), "−"))
                viewScale = Mathf.Max(.70f, viewScale / 1.2f);
            if (!comparing && Button(new Rect(area.xMax - 157, stage.yMax + 11, 43, 32), "+"))
                viewScale = Mathf.Min(2.3f, viewScale * 1.2f);
            if (Button(new Rect(area.xMax - 106, stage.yMax + 11, 90, 32), "Reset", false, "", 14))
                ResetModelView();
            GuideStats(new Rect(area.x + 10, area.yMax - 65, area.width - 20, 55), d);
        }

        void GuideDetail(Rect r, GuideEntry entry)
        {
            Spec d = entry.Spec;
            float heroHeight = Mathf.Clamp(r.height * .265f, 140, 172);
            var hero = new Rect(r.x, r.y, r.width, heroHeight);
            Box(hero, GuideCard);
            Border(hero, Line);
            float artWidth = Mathf.Min(hero.width * .36f, 236);
            var art = new Rect(hero.x + 1, hero.y + 1, artWidth, hero.height - 2);
            Box(art, Fade(Cyan, .045f));
            for (float x = art.x + 14; x < art.xMax; x += 18)
                Box(new Rect(x, art.y, 1, art.height), Fade(Line, .28f));
            for (float y = art.y + 12; y < art.yMax; y += 18)
                Box(new Rect(art.x, y, art.width, 1), Fade(Line, .28f));
            Portrait(new Rect(art.x + 9, art.y + 1, art.width - 18, art.height - 32), d);
            var open = new Rect(art.center.x - 77, art.yMax - 32, 154, 27);
            if (Button(open, "Inspect in 3D", false, "Rotate and zoom the animated model.", 14) ||
                GUI.Button(new Rect(art.x, art.y, art.width, art.height - 32), GUIContent.none, GUIStyle.none))
            {
                inspecting = true;
                ResetModelView();
            }
            Box(new Rect(art.xMax, art.y, 1, art.height), Line);

            float headX = art.xMax + 17, headWidth = hero.xMax - headX - 14;
            string tier = d.Tier <= 4 && d.Tier > 0 ? GuideTierNames[d.Tier] : "Tier " + d.Tier;
            Label(new Rect(headX, hero.y + 12, headWidth, 22), $"{entry.Faction}  /  {tier}", 14, Cyan, bold: true);
            Wrap(new Rect(headX, hero.y + 40, headWidth, 48), entry.Role, entry.Role.Length > 22 ? 22 : entry.Role.Length > 17 ? 25 : 30, White, true);
            string model = string.IsNullOrEmpty(d.ClassName) ? d.Name : d.Name + "  ·  " + d.ClassName;
            Label(new Rect(headX, hero.y + 79, headWidth, 26), model, model.Length > 38 ? 15 : 17, Muted);
            if (!W.Allowed(d))
                Label(new Rect(headX, hero.yMax - 43, headWidth, 23), "Unavailable under this match's rules", 14, Gold);
            else if (Local >= 0 && !Menu && !Replay && W.Winner == -1)
            {
                var location = new Rect(headX, hero.yMax - 46, 237, 34);
                var producer = GuideProducer(d, out string label);
                if (producer != null && Button(location, label, true, "Select and center without issuing an order.", 15))
                {
                    CancelTool();
                    Selected.Clear();
                    Selected.Add(producer.Id);
                    Sounds?.Play("select", producer.Def);
                    SyncDeckSelection();
                    OpenDeckTab(HudTab.Basics);
                    if (W.CanMake(producer, d))
                    {
                        hudTab = HudTab.Equipment;
                        hudTier = d.Tier;
                        hudCategory = HudCategory(d);
                    }
                    Focus(producer.Pos);
                    ResumeMatch();
                }
            }

            var stats = new Rect(r.x, hero.yMax + 10, r.width, 55);
            GuideStats(stats, d);

            float bodyTop = stats.yMax + 12;
            var body = new Rect(r.x, bodyTop, r.width, r.yMax - bodyTop);
            Box(body, GuideCard);
            Border(body, Line);
            float row = body.height / 4;
            GuideBrief(new Rect(body.x, body.y, body.width, row), "WHAT IT DOES", entry.Use ??= GuideUse(d), Cyan);
            GuideBrief(new Rect(body.x, body.y + row, body.width, row), "HOW TO GET IT", entry.Acquire ??= GuideAcquire(d), Cyan);
            Rect third = new Rect(body.x, body.y + 2 * row, body.width, row);
            if (W.UnitClasses && d.Guns.Length > 0 && !string.IsNullOrEmpty(d.ClassName))
            {
                if (d.Guns.Length > 1 && Button(new Rect(third.xMax - 112, third.y + 3, 97, 24), "Next mount", false, "", 13))
                    entry.MountIndex = (entry.MountIndex + 1) % d.Guns.Length;
                var gun = d.Guns[entry.MountIndex];
                GuideBrief(third, $"MOUNT {entry.MountIndex + 1} / {d.Guns.Length}    {gun.Kind.ToString().ToUpperInvariant()}",
                    WeaponFacts(gun), Gold);
            }
            else GuideBrief(third, "WATCH OUT FOR", entry.Risk ??= GuideRisk(d), Gold);
            GuideBrief(new Rect(body.x, body.y + 3 * row, body.width, row), "FIELD NOTES",
                entry.Facts ??= GuideFacts(d), Cyan);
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

        static void GuideBrief(Rect r, string title, string text, Color accent)
        {
            Box(new Rect(r.x + 14, r.y, r.width - 28, 1), Fade(Line, .72f));
            Label(new Rect(r.x + 15, r.y + 6, r.width - 30, 21), title, 13, accent, bold: true);
            FitParagraph(new Rect(r.x + 15, r.y + 29, r.width - 30, r.height - 31), text, 16, White);
        }

        void GuideStats(Rect r, Spec d)
        {
            float width = (r.width - 18) / 4;
            GuideStat(new Rect(r.x, r.y, width, r.height), "HEALTH", GuideNumber(d.HP), White);
            Rect massTile = new Rect(r.x + width + 6, r.y, width, r.height);
            Rect energyTile = new Rect(r.x + 2 * (width + 6), r.y, width, r.height);
            if (d.Role == Role.Commander)
            {
                GuideStat(massTile, "MASS OUTPUT", $"+{GuideNumber(d.MassIn)} / s", Gold);
                GuideStat(energyTile, "POWER OUTPUT", $"+{GuideNumber(d.EnergyIn)} / s", Cyan);
            }
            else
            {
                Spec source = d.Tier > 2 && (d.HQ || d.Role == Role.Extractor) ? GuideUpgradeSource(d) : null;
                float mass = source == null ? d.Mass : Mathf.Max(d.Mass * .25f, d.Mass - source.Mass);
                float energy = source == null ? d.Energy : Mathf.Max(d.Energy * .25f, d.Energy - source.Energy);
                GuideStat(massTile, source == null ? "MASS COST" : "REFIT MASS", GuideNumber(mass), Gold);
                GuideStat(energyTile, source == null ? "ENERGY COST" : "REFIT ENERGY", GuideNumber(energy), Cyan);
            }
            Rect fourth = new Rect(r.x + 3 * (width + 6), r.y, width, r.height);
            float reach = 0;
            foreach (Gun gun in d.Guns) reach = Mathf.Max(reach, gun.Range);
            if (reach > 0) GuideStat(fourth, "LONGEST RANGE", GuideDistance(reach), Cyan);
            else if (d.Radar > 0) GuideStat(fourth, "RADAR", GuideDistance(d.Radar), Cyan);
            else if (d.Sonar > 0) GuideStat(fourth, "SONAR", GuideDistance(d.Sonar), Cyan);
            else if (d.Jamming > 0) GuideStat(fourth, "JAMMING", GuideDistance(d.Jamming), Cyan);
            else if (d.Veil > 0) GuideStat(fourth, "STEALTH FIELD", GuideDistance(d.Veil), Cyan);
            else if (d.MassIn > 0) GuideStat(fourth, "MASS OUTPUT", $"+{GuideNumber(d.MassIn)} / s", Gold);
            else if (d.EnergyIn > 0) GuideStat(fourth, "POWER OUTPUT", $"+{GuideNumber(d.EnergyIn)} / s", Cyan);
            else if (d.Power > 0) GuideStat(fourth, "BUILD POWER", GuideNumber(d.Power), Cyan);
            else if (d.Shield > 0) GuideStat(fourth, "SHIELD", GuideNumber(d.Shield), Cyan);
            else if (d.Speed > 0) GuideStat(fourth, "TOP SPEED", $"{GuideNumber(d.Speed * 10)} m/s", Cyan);
            else GuideStat(fourth, "FOOTPRINT", GuideDistance(d.Radius * 2), Cyan);
        }

        static void GuideStat(Rect r, string label, string value, Color color)
        {
            Box(r, GuideCard);
            Border(r, Line);
            Label(new Rect(r.x + 10, r.y + 5, r.width - 20, 17), label, 11, Muted, bold: true);
            Label(new Rect(r.x + 10, r.y + 20, r.width - 20, 28), value, value.Length > 11 ? 16 : 22, color, bold: true);
        }

        static string GuideNumber(float value) => value.ToString("#,##0.#");
        static string GuideDistance(float world)
        {
            float meters = world * 10;
            return meters >= 1000 ? $"{(meters / 1000):0.##} km" : $"{GuideNumber(meters)} m";
        }
    }
}
