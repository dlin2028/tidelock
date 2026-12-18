using UnityEngine;

namespace Tide
{
    public partial class Game
    {
        Spec previewSpec;
        Rect previewSource;

        static void UnitTitle(Rect r, string title, int size)
        {
            if (Event.current.type != EventType.Repaint) return;
            while (size > 11 && Ink.ButtonTextWidth(title, size) > r.width) size--;
            if (Ink.ButtonTextWidth(title, size) > r.width) title = HudFit(title, r.width, size);
            Ink.Label(r, title, size, hudText, TextAnchor.MiddleLeft, true);
        }

        string ShortFaction(Spec d) => d.Faction < 0 || d.Faction >= W.Factions.Count ? "Independent" :
            W.Factions[d.Faction] == "Galactic Earth Union GEU" ? "GEU" : W.Factions[d.Faction];

        void StrategicIcon(Rect r, Spec spec, Color tint)
        {
            if (Event.current.type != EventType.Repaint) return;
            Texture mask = signals?.HudGlyph(spec);
            if (!mask)
            {
                Ink.Glyph(r, spec.Role, tint);
                return;
            }
            Color old = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(r, mask, ScaleMode.ScaleToFit);
            GUI.color = old;
        }

        // At the minimum logical width (1260) both side lanes clear the
        // centered 510-wide message strip. Never put the card under the cursor.
        const float PreviewWidth = 342;
        static Rect PreviewBounds(float width, float bottom, float height, Vector2 pointer, Rect drawer, Rect tool)
        {
            var card = new Rect(width - PreviewWidth - 14, bottom - 10 - height, PreviewWidth, height);
            if (card.Overlaps(drawer) || pointer.y < bottom && pointer.y > card.y - 40 && pointer.x > card.x - 40)
            {
                card.x = 14;
                if (card.Overlaps(tool)) card.y = tool.y - 10 - height;
            }
            return card;
        }

        Rect PreviewBounds(float height) => PreviewBounds(Width, HudBottom, height, Pointer,
            HudDrawerRect, Tool.HasValue ? HudToolRect : Rect.zero);

        bool Previewing(Rect r) => Event.current.type == EventType.Repaint && !chatOpen && r.Contains(Pointer);

        void PreviewPlan(Rect source, Spec d, string hint, Unit producer = null, bool refit = false)
        {
            if (!Previewing(source)) return;
            previewSpec = d;
            previewSource = source;
            float mass = d.Mass, energy = d.Energy, work = d.Work;
            if (refit) W.UpgradeCost(producer, d, out mass, out energy, out work);
            string time = producer == null ? "" : refit ? HudNumber(work) + " work" :
                "~" + HudNumber(work / Mathf.Max(1, producer.Def.Power)) + " s";
            UnitCard(d, hint, null, mass, energy, time);
        }

        void PreviewLive(Rect source, Unit u, string hint)
        {
            if (!Previewing(source) || !TryDescribeVisibleUnit(u, out _, out string work)) return;
            previewSpec = u.Def;
            previewSource = source;
            UnitCard(u.Def, hint, u, detail: work);
        }

        void UnitCard(Spec d, string hint, Unit unit, float mass = 0, float energy = 0, string detail = "")
        {
            const float inner = PreviewWidth - 28;
            if (unit != null && detail.Length > 0) hint = detail + "\n" + hint;
            string purpose = Purpose(d);
            float body = Mathf.Clamp(Ink.WrappedHeight(purpose, inner, 15), 36, 104);
            float foot = Mathf.Clamp(Ink.WrappedHeight(hint, inner, 13), 16, 52);
            Rect r = PreviewBounds(166 + body + foot);
            float x = r.x + 14, y = r.y, tx = x + 85;
            bool other = unit != null && unit.Owner != Local && !Observing;
            Color accent = other ? Team(unit.Owner) : hudTeal;

            Ink.Box(r, Ink.Navy);
            Ink.Border(r, hudRule);
            Ink.Box(new Rect(r.x, y, 3, r.height), accent);
            Ink.Box(new Rect(x, y + 10, 76, 76), hudSlate);
            Portrait(new Rect(x, y + 10, 76, 76), d);
            StrategicIcon(new Rect(tx, y + 9, 29, 29), d, accent);
            string category = categoryNames[(int)HudCategory(d)];
            float tag = Ink.ButtonTextWidth(category, 11);
            UnitTitle(new Rect(tx + 33, y + 8, inner - 126 - tag, 29), RoleTitle(d), 20);
            Ink.Label(new Rect(x + inner - tag, y + 8, tag, 29), category, 11, accent, TextAnchor.MiddleRight, true);
            string identity = $"{HudTier(d.Tier)}  ·  {d.Name}  ·  {ShortFaction(d)}";
            Ink.Label(new Rect(tx + 3, y + 37, inner - 88, 20), HudFit(identity, inner - 88, 13), 13, hudMute);
            if (unit == null)
            {
                int costSize = mass >= 1000 || energy >= 1000 ? 12 : 13;
                HudMark(new Rect(tx + 3, y + 64, 13, 13), HudIcon.Mass, hudGold);
                Ink.Label(new Rect(tx + 20, y + 58, 65, 24), HudNumber(mass) + " mass", costSize, hudGold);
                HudMark(new Rect(tx + 85, y + 64, 13, 13), HudIcon.Energy, hudTeal);
                Ink.Label(new Rect(tx + 102, y + 58, 74, 24), HudNumber(energy) + " energy", costSize, hudTeal);
                Ink.Label(new Rect(tx + 176, y + 58, 53, 24), detail, detail.Length > 8 ? 10 : 12, hudText, TextAnchor.MiddleRight);
            }
            else
            {
                string side = unit.Owner == Local && Local >= 0 ? "Yours" : W.Allies(unit.Owner, Viewer) ? "Ally" : Observing ? "Observed" : "Enemy";
                string health = $"{side}   ·   {HudNumber(unit.HP)} / {HudNumber(unit.MaxHP)} HP";
                Ink.Label(new Rect(tx + 3, y + 56, inner - 88, 20), health, 13, accent, TextAnchor.MiddleLeft, true);
                HudBar(new Rect(tx + 3, y + 79, inner - 88, 4), unit.HP / Mathf.Max(1, unit.MaxHP), accent);
            }

            Ink.FitParagraph(new Rect(x, y + 96, inner, body), purpose, 15, hudText);
            PreviewStats(new Rect(x, y + 105 + body, inner, 44), d, unit);
            Ink.Box(new Rect(x, y + 149 + body, inner, 1), hudRule);
            Ink.FitParagraph(new Rect(x, y + 157 + body, inner, foot), hint, 13, hudMute);
        }

        void PreviewStats(Rect r, Spec d, Unit u)
        {
            int column = 0;
            void Stat(string label, string value)
            {
                float width = r.width / 3;
                float x = r.x + column++ * width;
                Ink.Label(new Rect(x, r.y, width, 15), label, 10, hudMute, TextAnchor.MiddleLeft, true);
                Ink.Label(new Rect(x, r.y + 14, width, 23), value, 16, hudText, TextAnchor.MiddleLeft, true);
            }
            float range = 0;
            for (int i = 0; i < (u?.Mounts?.Length ?? d.Guns.Length); i++)
            {
                var gun = u == null ? d.Guns[i] : W.CombatGunAt(u, i);
                if (gun != null) range = Mathf.Max(range, u == null ? gun.Range : World.CombatRange(u, gun));
            }
            if (u == null) Stat("HEALTH", HudNumber(d.HP) + " HP");
            else if (!d.Building) Stat("SPEED", HudNumber(d.Speed * 10) + " m/s");
            else Stat("SIGHT", GuideDistance(W.VisualRange(u)));

            if (d.MassIn > 0 && d.Role != Role.Commander) Stat("MASS", "+" + HudNumber(d.MassIn) + " / s");
            else if (d.EnergyIn > 0 && d.Role != Role.Commander) Stat("ENERGY", "+" + HudNumber(d.EnergyIn) + " / s");
            else if (d.Power > 0) Stat("BUILD POWER", HudNumber(d.Power));
            else if (d.Capacity > 0) Stat("CARGO", d.Capacity + " slots");
            else if (d.Radar > 0) Stat("RADAR", GuideDistance(d.Radar));
            else if (d.Sonar > 0) Stat("SONAR", GuideDistance(d.Sonar));
            else if (d.Shield > 0) Stat("SHIELD", HudNumber(d.Shield));
            else if (d.Building && u != null) Stat("FOOTPRINT", GuideDistance(d.Radius * 2));
            else Stat("SIGHT", GuideDistance(u == null ? d.Vision : W.VisualRange(u)));

            if (range > 0) Stat("MAX RANGE", GuideDistance(range));
            else if (d.Builder) Stat("BUILD REACH", GuideDistance(d.Reach));
            else if (d.Drain > 0) Stat("POWER USE", HudNumber(d.Drain) + " / s");
            else if (!d.Building && u == null) Stat("SPEED", HudNumber(d.Speed * 10) + " m/s");
            else if (d.MassStore > 0) Stat("MASS STORAGE", HudNumber(d.MassStore));
            else if (d.EnergyStore > 0) Stat("ENERGY STORE", HudNumber(d.EnergyStore));
            else if (d.Fuel > 0) Stat("FUEL", HudNumber(d.Fuel) + " s");
            else if (!d.Building) Stat("WEAPONS", "Unarmed");
        }
    }
}
