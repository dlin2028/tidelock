using UnityEngine;

namespace Tide
{
    public partial class Game
    {
        public void Portrait(Rect rect, Spec spec)
        {
            if (Event.current.type != EventType.Repaint || spec == null || fleet == null) return;
            var texture = fleet.Portrait(spec);
            if (texture.IsCreated()) GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit);
        }

        public void OpenGuide(Spec focus = null)
        {
            panel = 6;
            chatOpen = false;
            GuideFocus(focus);
        }

        public string RoleTitle(Spec d) => d.Role switch
        {
            Role.Engineer when d.Layer == Layer.Air => "Air engineer",
            Role.Engineer when d.MadeAt == Branch.Naval => "Naval engineer",
            Role.Scout when d.Layer == Layer.Air => "Scout plane",
            Role.Heavy => "Heavy tank",
            Role.Radar when !d.Building => d.Layer == Layer.Air ? "Radar plane" : "Mobile radar",
            Role.Shield => d.Building ? "Shield generator" : "Mobile shield",
            Role.Extractor => "Mass extractor",
            Role.Hydro => "Hydro plant",
            Role.Fabricator => "Mass fabricator",
            Role.Factory => d.Factory + (d.Support ? " support" : d.HQ ? " HQ" : " factory"),
            Role.Station => "Build station",
            Role.Staging => "Air repair pad",
            Role.Omni => "Omni sensor",
            Role.Stealth => "Stealth field",
            Role.Turret => "Defense turret",
            Role.Torpedo => "Torpedo defense",
            Role.Interceptor => "Missile defense",
            Role.Silo => "Strategic silo",
            Role.Missile => "Missile launcher",
            Role.Tank when d.Layer == Layer.Hover => "Hover tank",
            Role.Wreck => "Wreckage",
            _ => HudName(d.Role.ToString())
        };

        public string Purpose(Spec d) => d.Role switch
        {
            Role.Commander => "Builds and repairs your base. Keep your commander alive to stay in the fight.",
            Role.Engineer when d.Tier == 2 => "Builds every T1 and T2 structure, including mass extractors, factory HQs and support factories.",
            Role.Engineer when d.MadeAt == Branch.Air => "A ground builder from the air factory. Use a transport to cross water.",
            Role.Engineer => "Builds, repairs and recycles wrecks. Assist a factory to speed up production.",
            Role.Scout when d.Layer == Layer.Air && d.Tier == 1 =>
                $"Fly over water and cliffs to spot early expansions within {GuideDistance(d.Vision)}.",
            Role.Scout when d.Layer == Layer.Air =>
                $"Patrol distant bases with {GuideDistance(d.Vision)} vision and extra fuel. Avoid fighters.",
            Role.Scout => "Send ahead of your army to find enemies. Pull back when spotted.",
            Role.Tank => "Fights on the front line. Group tanks together and bring anti-air support.",
            Role.Heavy => "Absorbs damage so lighter units can attack from behind it.",
            Role.Artillery => "Hits distant buildings. Keep scouts ahead of it and tanks close by.",
            Role.AA => "Protects nearby units and buildings from aircraft.",
            Role.Shield => "Absorbs hits inside its dome. Keep it supplied with energy.",
            Role.Radar => "Tracks movement beyond sight. Send a scout to identify contacts.",
            Role.Transport => "Carries troops across water or cliffs. Load units, then choose Unload.",
            Role.Fighter => "Intercepts enemy aircraft. Patrol above your army to protect it.",
            Role.Bomber => "Strikes groups of ground targets. Scout first to avoid air defenses.",
            Role.Gunship => "Hunts exposed vehicles. Keep clear of anti-air defenses.",
            Role.TorpedoBomber => "Flies out to attack ships and submarines.",
            Role.Frigate => "Patrols the coast and protects your early fleet.",
            Role.Submarine => "Dives to ambush ships. Watch for enemy sonar.",
            Role.Extractor => "Collects mass on a gold diamond. Add storage beside it for more income.",
            Role.Generator => "Supplies energy. Build beside a factory to reduce production costs.",
            Role.Hydro => "Supplies energy from a blue hydro deposit.",
            Role.Fabricator => "Converts spare energy into mass. Switch off if energy runs low.",
            Role.Factory when d.HQ => $"Trains {d.Factory.ToString().ToLowerInvariant()} units. Unlocks advanced production at allied support factories of the same branch and faction.",
            Role.Factory when d.Support && d.Tier == 2 => $"T2 and T3 engineers can build this directly. Support refits and T2 units require a matching allied T2 or T3 {d.Factory.ToString().ToLowerInvariant()} HQ.",
            Role.Factory when d.Support => $"Requires a matching allied {HudTier(d.Tier)} or higher {d.Factory.ToString().ToLowerInvariant()} HQ to build and train advanced units.",
            Role.Factory when d.Factory == Branch.Land => "Trains ground units. Right-click the map to send new units there.",
            Role.Factory when d.Factory == Branch.Air => "Builds aircraft. Right-click the map to set a rally point.",
            Role.Factory => "Builds ships and submarines. Right-click the sea to set a rally point.",
            Role.Turret => "Fires automatically at nearby ground threats. Cover a route into your base.",
            Role.Wall => "Blocks ground movement. Leave room for your own units to pass.",
            _ => string.IsNullOrWhiteSpace(d.Description) ? RoleTitle(d) : d.Description
        };

        int hoverId;
        float hoverSince, hoverNext;
        Vector2 hoverAt;

        void DescribeUnderPointer()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (BlockInput || (Tool.HasValue && Tool != ActionKind.Reclaim) || !fieldPointerInWorld ||
                fieldGesture != null || hudDrawer != HudDrawer.None)
            {
                hoverId = 0;
                return;
            }
            float now = Time.unscaledTime;
            if (now >= hoverNext || (Pointer - hoverAt).sqrMagnitude > 100)
            {
                hoverAt = Pointer;
                hoverNext = now + .10f;
                var unit = PickFieldUnit(false);
                int next = unit?.Id ?? 0;
                if (next != hoverId) hoverSince = now;
                hoverId = next;
            }
            var u = W.Get(hoverId);
            if (u == null || (Tool.HasValue && !u.Def.Debris) || now - hoverSince < (u.Def.Debris ? .10f : .22f) ||
                !TryDescribeVisibleUnit(u, out string identity, out string work)) return;
            var d = u.Def;
            if (d.Debris)
            {
                DescribeSalvage(u, identity);
                return;
            }
            bool own = u.Owner == Local && Local >= 0;
            string side = own ? "Yours" : W.Allies(u.Owner, Viewer) ? "Ally" : Observing ? "Observed" : "Enemy";
            var accent = own || Observing ? hudTeal : Team(u.Owner);
            float x = Pointer.x + 26;
            if (x + 338 > Width) x = Pointer.x - 364;
            const float height = 162;
            var r = new Rect(x, Mathf.Clamp(Pointer.y - 51, 69, HudBottom - height - 8), 338, height);
            Ink.Box(r, Ink.Panel);
            Ink.Border(r, hudRule);
            Ink.Box(new Rect(x, r.y, 3, r.height), accent);
            Portrait(new Rect(x + 7, r.y + 1, 70, 63), d);
            Ink.Label(new Rect(x + 82, r.y + 5, 244, 26), RoleTitle(d), 19, hudText, TextAnchor.MiddleLeft, true);
            Ink.Label(new Rect(x + 82, r.y + 31, 240, 19), HudFit(identity, 240, 13), 13, accent, TextAnchor.MiddleLeft, true);
            float range = 0;
            foreach (Gun gun in d.Guns) range = Mathf.Max(range, gun.Range);
            string stats = side + "  •  " + HudNumber(u.HP) + " HP";
            if (range > 0) stats += "  •  " + HudNumber(range * (u.Has(Enhancement.Range) ? 12.5f : 10f)) + " m range";
            Ink.Label(new Rect(x + 82, r.y + 50, 242, 19), stats, 13, hudMute);
            Ink.Wrap(new Rect(x + 15, r.y + 74, 310, 40), Purpose(d), 14, hudText);
            if (work.Length > 0)
                Ink.Label(new Rect(x + 15, r.y + 115, 310, 18), HudFit(work, 310, 13), 13, hudGold);
            string hint = own ? "Click to select    •    Press / for the unit guide" : "Press / for the unit guide";
            Ink.Label(new Rect(x + 15, r.y + 134, 310, 22), hint, 13, hudMute);
        }

        void DescribeSalvage(Unit unit, string identity)
        {
            const float width = 280, height = 88;
            float x = Pointer.x + width + 26 > Width ? Pointer.x - width - 26 : Pointer.x + 26;
            float y = Mathf.Clamp(Pointer.y - 32, 69, HudBottom - height - 8);
            Rect r = new Rect(x, y, width, height);
            Ink.Box(r, Ink.Panel);
            Ink.Border(r, hudRule);
            Ink.Box(new Rect(x, y, 3, height), hudGold);
            HudMark(new Rect(x + 14, y + 11, 15, 15), HudIcon.Reclaim, hudGold);
            Ink.Label(new Rect(x + 37, y + 5, 235, 25), HudFit(identity, 235, 16), 16, hudText, TextAnchor.MiddleLeft, true);
            HudMark(new Rect(x + 14, y + 37, 14, 14), HudIcon.Mass, hudGold);
            Ink.Label(new Rect(x + 35, y + 32, 102, 24), HudNumber(unit.Salvage) + " mass", 14, hudGold, TextAnchor.MiddleLeft, true);
            HudMark(new Rect(x + 141, y + 37, 14, 14), HudIcon.Energy, hudTeal);
            Ink.Label(new Rect(x + 161, y + 32, 112, 24), HudNumber(unit.SalvageEnergy) + " energy", 14, hudTeal, TextAnchor.MiddleLeft, true);
            string hint = !FieldHasAuthority ? "Remaining salvage" :
                !HasSelectedBuilder() ? "Select an engineer, then right-click" :
                Tool == ActionKind.Reclaim ? "Click to reclaim    •    Shift to queue" :
                "Right-click to reclaim    •    Shift to queue";
            Ink.Label(new Rect(x + 14, y + 57, 259, 23), hint, 13, hudMute);
        }

        bool TryDescribeVisibleUnit(Unit unit, out string identity, out string work)
        {
            identity = work = "";
            if (unit == null || W.Seen(Viewer, unit) != Visibility.Visible) return false;
            Spec definition = unit.Def;
            if (definition.Debris)
            {
                identity = unit.Ruin == null ? definition.Name : "Wreck  •  " + unit.Ruin.Def.Name;
                return true;
            }
            identity = definition.Name + "  •  " + HudTier(definition.Tier);
            if (unit.Progress < 1) work = "Under construction  " + Mathf.RoundToInt(unit.Progress * 100) + "%";
            else if (unit.Enhancing != Enhancement.None) work = "Installing " + HudName(unit.Enhancing.ToString());
            else if (!string.IsNullOrEmpty(unit.Upgrade) && W.Specs.TryGetValue(unit.Upgrade, out Spec upgrade))
                work = "Refit to " + upgrade.Name + "  •  " + HudTier(upgrade.Tier);
            else if (unit.Project > 0 && unit.Queue.Count > 0 && W.Specs.TryGetValue(unit.Queue[0], out Spec production))
                work = "Producing " + production.Name + "  •  " + HudTier(production.Tier);
            return true;
        }
    }
}
