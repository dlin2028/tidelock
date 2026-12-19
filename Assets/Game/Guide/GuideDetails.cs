using UnityEngine;
using static Tide.Ink;

namespace Tide
{
    public partial class Game
    {
        void GuideDetail(Rect area, GuideEntry entry)
        {
            var d = entry.Spec;
            if (Button(new Rect(area.x, area.y, 128, 34), "‹   Unit list", false, "Esc")) GuideBack();
            bool pinned = guidePins.Contains(entry);
            if (Button(new Rect(area.x + 136, area.y, 182, 34), pinned ? "Remove from comparison" : "+   Add to comparison", pinned))
                ToggleGuidePin(entry);
            if (guidePins.Count > 1 && Button(new Rect(area.x + 326, area.y, 120, 34), $"Compare  {guidePins.Count}"))
            {
                inspecting = false;
                guideComparing = true;
            }

            var action = new Rect(area.xMax - 298, area.y, 298, 34);
            if (!W.Allowed(d)) Label(action, "Unavailable under this match's rules", 14, Gold, TextAnchor.MiddleRight);
            else if (Local >= 0 && !Menu && !Replay && W.Winner == -1)
            {
                var producer = GuideProducer(d, out string label);
                if (producer != null && Button(action, label, true, "Select and center without issuing an order."))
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

            var card = new Rect(area.x, area.y + 46, Mathf.Min(490, area.width * .37f), area.height - 46);
            GuideCardStats(card, entry, false);
            var stage = new Rect(card.xMax + 14, card.y, area.xMax - card.xMax - 14, card.height - 88);
            GuideModel(stage, entry);
            var notes = new Rect(stage.x, stage.yMax + 12, stage.width, 76);
            Box(notes, GuideCard);
            Border(notes, Line);
            GuideBrief(notes, "PRODUCTION", entry.Acquire ??= GuideAcquire(d), Cyan);
        }

        void GuideComparison(Rect area)
        {
            if (Button(new Rect(area.x, area.y, 128, 34), "‹   Unit list", false, "Esc")) GuideBack();
            Label(new Rect(area.x + 144, area.y, 600, 34), "Unit comparison", 19, White, bold: true);
            if (Button(new Rect(area.xMax - 116, area.y, 116, 34), "Clear all"))
            {
                guidePins.Clear();
                GuideBack();
                return;
            }
            float width = (area.width + 10) / guidePins.Count - 10;
            for (int i = 0; i < guidePins.Count; i++)
                GuideCardStats(new Rect(area.x + i * (width + 10), area.y + 46, width, area.height - 46), guidePins[i], true);
        }

        static void GuideBrief(Rect r, string title, string text, Color accent)
        {
            Box(new Rect(r.x + 14, r.y, r.width - 28, 1), Fade(Line, .72f));
            Label(new Rect(r.x + 15, r.y + 5, r.width - 30, 20), title, 12, accent, bold: true);
            FitParagraph(new Rect(r.x + 15, r.y + 27, r.width - 30, r.height - 29), text, 15, White);
        }

        void GuideCardStats(Rect r, GuideEntry entry, bool compare)
        {
            Spec d = entry.Spec;
            Color tint = GuideColor(d.Faction);
            Box(r, GuideCard);
            Border(r, Fade(tint, .62f));
            Box(new Rect(r.x + 1, r.y + 1, r.width - 2, 98), Fade(tint, .065f));
            Portrait(new Rect(r.x + 7, r.y + 8, 81, 81), d);
            float x = r.x + 95, w = r.width - 105;
            Label(new Rect(x, r.y + 8, w, 18), $"{ShortFaction(d)}   /   {GuideTiers[d.Tier - 1]}", 13, tint, bold: true);
            UnitTitle(new Rect(x, r.y + 26, w, 28), d.Name, 22);
            UnitTitle(new Rect(x, r.y + 54, w, 20), entry.Role, 15);
            Label(new Rect(x, r.y + 74, w, 19), HudFit(d.ClassName, w, 13), 13, Muted);
            if (compare && GUI.Button(new Rect(r.x, r.y, r.width, 98), GUIContent.none, GUIStyle.none)) InspectEntry(entry);

            float col = (r.width - 24) / 3;
            void Stat(int index, string label, string value, Color ink)
            {
                float left = r.x + 12 + index * col;
                Label(new Rect(left, r.y + 105, col, 17), label, 11, Muted, bold: true);
                Label(new Rect(left, r.y + 121, col, 24), value, 17, ink, bold: true);
            }
            Spec source = d.Tier > 2 && (d.HQ || d.Role == Role.Extractor) ? GuideUpgradeSource(d) : null;
            if (d.Role == Role.Commander)
            {
                Stat(0, "MASS / S", "+" + GuideNumber(d.MassIn), Gold);
                Stat(1, "ENERGY / S", "+" + GuideNumber(d.EnergyIn), Cyan);
                Stat(2, "BUILD POWER", GuideNumber(d.Power), White);
            }
            else
            {
                Stat(0, source == null ? "MASS" : "REFIT MASS", GuideNumber(source == null ? d.Mass : Mathf.Max(d.Mass * .25f, d.Mass - source.Mass)), Gold);
                Stat(1, source == null ? "ENERGY" : "REFIT ENERGY", GuideNumber(source == null ? d.Energy : Mathf.Max(d.Energy * .25f, d.Energy - source.Energy)), Cyan);
                Stat(2, "WORK", GuideNumber(source == null ? d.Work : d.Work * .8f), White);
            }
            var hp = new Rect(r.x + 12, r.y + 152, r.width - 24, 24);
            Box(hp, new Color32(27, 91, 76, 255));
            Border(hp, new Color32(71, 155, 116, 255));
            Label(hp, GuideNumber(d.HP) + " HP" + (d.Shield > 0 ? $"    +    {GuideNumber(d.Shield)} shield" : ""), 14, White, TextAnchor.MiddleCenter, true);

            void Section(float top, string text)
            {
                Box(new Rect(r.x + 1, r.y + top, r.width - 2, 30), Fade(tint, .11f));
                Label(new Rect(r.x + 12, r.y + top, r.width - 24, 30), text, 15, White, bold: true);
            }
            void Row(float top, string a, string b, string c, string e)
            {
                float half = (r.width - 40) * .5f;
                void Pair(float left, string name, string value)
                {
                    int size = half < 165 ? 12 : 14;
                    Label(new Rect(left, r.y + top, half * .53f, 24), name, size, Muted);
                    Label(new Rect(left + half * .45f, r.y + top, half * .55f, 24), value, size, White, TextAnchor.MiddleRight, true);
                }
                Pair(r.x + 12, a, b);
                Pair(r.xMax - 12 - half, c, e);
            }
            if (d.Guns.Length > 0)
            {
                var gun = d.Guns[entry.MountIndex];
                string weapon = GuideWeaponName(gun);
                Section(188, compare ? weapon : $"{entry.MountIndex + 1}  ·  {weapon}");
                if (compare && d.Guns.Length > 1 && Button(new Rect(r.xMax - 124, r.y + 190, 118, 26),
                    $"Mount {entry.MountIndex + 1}/{d.Guns.Length}   ›", false, "Show the next weapon", 13))
                    entry.MountIndex = (entry.MountIndex + 1) % d.Guns.Length;
                float Ticks(float seconds) => Mathf.Max(1, Mathf.Ceil((seconds - .001f) / World.Dt)) * World.Dt;
                float cycle = Ticks(gun.Reload) + (gun.Salvo - 1) * Ticks(gun.SalvoDelay);
                float dps = gun.ContinuousBeam ? gun.Damage / World.Dt : gun.Damage * gun.Salvo / cycle;
                bool defense = gun.Hits == Targets.None;
                Row(222, defense ? "Action" : "DPS", defense ? "Intercept" : GuideNumber(dps), "Range", GuideDistance(gun.Range));
                Row(246, "Cycle", gun.ContinuousBeam ? "Held" : $"{cycle:0.##} s", "Splash", GuideDistance(gun.Splash));
                FitParagraph(new Rect(r.x + 12, r.y + 275, r.width - 24, 64), WeaponFacts(gun), 14, White);
            }
            else
            {
                Section(188, d.Builder || d.Factory != Branch.None ? "Construction" : "Systems");
                Row(222, "Build power", GuideNumber(d.Power), "Upkeep", $"{GuideNumber(d.Drain)}/s");
                Row(246, "Mass / s", GuideNumber(d.MassIn), "Energy / s", GuideNumber(d.EnergyIn));
                Row(270, "Capacity", GuideNumber(d.Capacity), "Recharge", $"{GuideNumber(d.Recharge)}/s");
                Label(new Rect(r.x + 12, r.y + 300, r.width - 24, 28), "Unarmed", 14, Muted);
            }
            Section(342, "Movement & intelligence");
            Row(378, "Speed", $"{GuideNumber(d.Speed * 10)} m/s", "Vision", GuideDistance(d.Vision));
            Row(402, "Turn", d.Building ? "—" : $"{GuideNumber(d.Turn)}°/s", "Radar", GuideDistance(d.Radar));
            Row(426, "Regen", $"{GuideNumber(d.Regen)}/s", "Sonar", GuideDistance(d.Sonar));
            Row(450, "Layer", d.Layer.ToString(), "Omni", GuideDistance(d.Omni));
            entry.Facts ??= GuideFacts(d);
            if (entry.Facts.Length > 0)
                GuideBrief(new Rect(r.x, r.y + 486, r.width, r.height - 486 - (compare ? 44 : 0)),
                    "CAPABILITIES", entry.Facts, tint);
            if (compare && Button(new Rect(r.x + 10, r.yMax - 40, r.width - 20, 31), "Inspect unit")) InspectEntry(entry);
        }
    }
}
