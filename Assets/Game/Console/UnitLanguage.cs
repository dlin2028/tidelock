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

        public string RoleTitle(Spec d) => DoctrineCard(d).Role ?? CommonRole(d);

        static string CommonRole(Spec d) => d.Role switch
        {
            Role.Engineer when d.Layer == Layer.Air => "Air engineer",
            Role.Engineer when d.Pontoons => "Amphibious engineer",
            Role.Engineer when d.Layer == Layer.Hover => "Hover engineer",
            Role.Scout when d.Layer == Layer.Air => "Air scout",
            Role.Scout when d.Layer == Layer.Hover => "Hover scout",
            Role.Scout when d.Layer == Layer.Amphibious => "Amphibious scout",
            Role.Scout => "Land scout",
            Role.Tank when d.Layer == Layer.Hover => "Hover tank",
            Role.Tank when d.Tier == 1 => "Light tank",
            Role.Heavy => "Heavy tank",
            Role.Artillery when d.Building => "Siege artillery",
            Role.Artillery => "Mobile artillery",
            Role.AA => d.Building ? "Anti-air turret" : "Mobile anti-air",
            Role.Radar when !d.Building => d.Layer == Layer.Air ? "Airborne radar" : "Mobile radar",
            Role.Jammer => d.Building ? "Radar jammer" : "Mobile jammer",
            Role.Sonar when !d.Building => "Sonar ship",
            Role.Shield => d.Building ? "Shield generator" : "Mobile shield",
            Role.Transport => d.Capacity >= 5 ? "Heavy airlift" : "Air transport",
            Role.Fighter => d.Tier == 1 ? "Interceptor" : "Air superiority fighter",
            Role.Bomber when d.Tier == 2 => "Naval bomber",
            Role.Bomber => d.Tier == 1 ? "Light bomber" : "Heavy bomber",
            Role.Gunship => "Attack gunship",
            Role.Submarine => d.Tier == 1 ? "Scout submarine" : "Attack submarine",
            Role.Carrier => "Aircraft carrier",
            Role.Cruiser => "Air defense cruiser",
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
            Role.Supergun => "Strategic artillery",
            Role.Reactor => "Resource reactor",
            Role.Wreck => "Wreckage",
            _ => HudName(d.Role.ToString())
        };

        string ClassRole(Spec d) => d.Id switch
        {
            "0.assault3" => "Siege breaker",
            "1.assault3" => "Fast assault",
            "2.assault3" => "Sniper",
            "3.assault3" => "Close assault",
            "0.specialist2" => "Frontline repair",
            "1.specialist2" => "One-way strike",
            "2.specialist2" => "Anti-shield",
            "3.specialist2" => "Ambush",
            "0.escort3" => "Fleet protection",
            "1.escort3" => "Shore bombardment",
            "2.escort3" => "Submarine hunter",
            "3.escort3" => "Close-range hunter",
            _ when d.Deputy => "Support commander",
            _ when d.Reinforcement && d.Role == Role.Tank => "Light raider",
            _ when d.Reinforcement && d.Role == Role.Bomber => "Fighter-bomber",
            _ when d.Reinforcement && d.Role == Role.Gunship => "Heavy gunship",
            "0.tank2" => "Troop carrier",
            "0.mobileshield2" => "Field repair",
            "0.mobilejammer2" => "Anti-missile",
            "0.heavy3" => "Radar tank",
            "0.airscout3" => "Sonar scout",
            "0.fighter2" => "Escort fighter",
            "0.frigate1" => "Landing escort",
            "0.carrier3" => "Repair ship",
            "0.bastion4" => "Siege factory",
            "0.breakwater4" => "Amphibious factory",
            "1.tank1" => "Light raider",
            "1.tank2" => "Stealth raider",
            "1.heavy2" => "Armored escort",
            "1.heavy3" => "Assault transport",
            "1.airscout3" => "Stealth scout",
            "1.fighter2" => "Anti-air gunship",
            "1.fighter3" => "Fleet escort",
            "1.destroyer2" => "Coastal scout",
            "1.battleship3" => "Shore bombardment",
            "1.carrier4" => "Diving carrier",
            "1.walker4" => "Stealth assault",
            "1.missile4" => "Radar concealment",
            "2.arty1" => "Forward observer",
            "2.tank2" => "Raider",
            "2.heavy2" => "Precision tank",
            "2.heavy3" => "Shielded tank",
            "2.airscout3" => "Stealth scout",
            "2.fighter2" => "Radar decoy",
            "2.battleship3" => "Fleet shield",
            "2.ark4" => "Mobile shipyard",
            "2.silo4" => "Target detection",
            "3.tank2" => "Wreck collector",
            "3.mobileshield2" => "Ground healer",
            "3.mobilejammer2" => "Salvage healer",
            "3.airscout3" => "Stealth detector",
            "3.fighter2" => "Air scavenger",
            "3.destroyer2" => "Fleet healer",
            "3.gunship4" => "Escort gunship",
            "3.walker4" => "Amphibious assault",
            "3.behemoth4" => "Heavy assault",
            _ => CommonRole(d)
        };

        string ClassOrder(Spec d)
        {
            return d.Id switch
            {
                "0.scout1" => "Move ahead of your tanks to spot targets for artillery. This scout is unarmed, so pull back when enemies approach.",
                "0.tank1" => "Keep these tanks between the enemy and your artillery. They can fire while moving.",
                "0.arty1" => "Fire over cover at groups of enemies. Keep tanks in front to stop attackers inside the gun's minimum range.",
                "0.aa1" => "Escort your tanks to shoot down passing aircraft. Keep behind the front line.",
                "0.airscout1" => "Fly over cliffs and water to find enemy bases. Patrol the approaches and avoid fighters.",
                "1.scout1" => "Patrol the crossings near your base. Sonar reveals submerged raiders before they reach your builders.",
                "1.airscout1" => "Make a quick pass over enemy territory to find exposed builders. Turn away before fighters arrive.",
                "2.scout1" => "Cross water to spot targets for precision weapons. Keep the enemy in sight to extend their range.",
                "2.airscout1" => "Fly over the target as your precision batteries fire. Direct sight lets them shoot farther.",
                "3.scout1" => "Find wrecks for scavengers and watch for ambushes while they collect salvage.",
                "3.airscout1" => "Fly a tight patrol around your landing zone to spot incoming defenders.",
                _ => d.Description
            };
        }

        public string Purpose(Spec d) => DoctrineCard(d).Order ?? d.Role switch
        {
            Role.Commander => "Builds and repairs your base. Keep your commander alive to stay in the fight.",
            Role.Engineer when d.Tier == 2 => "Builds every T1 and T2 structure, including mass extractors, factory HQs and support factories.",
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
            Role.Extractor => "Collects mass from a green deposit. Add storage beside it for more income.",
            Role.Generator => "Supplies energy. Build beside a factory to reduce production costs.",
            Role.Hydro => "Supplies energy from a gold hydro deposit.",
            Role.Fabricator => "Converts spare energy into mass. Switch off if energy runs low.",
            Role.Factory when d.HQ && d.Factory == Branch.Air => "Builds aircraft and engineers. Unlocks advanced production at allied air support factories of the same faction.",
            Role.Factory when d.HQ && d.Factory == Branch.Naval => "Builds ships, submarines and engineers. Unlocks advanced production at allied naval support factories of the same faction.",
            Role.Factory when d.HQ => $"Trains {d.Factory.ToString().ToLowerInvariant()} units. Unlocks advanced production at allied support factories of the same branch and faction.",
            Role.Factory when d.Support && d.Tier == 2 => $"T2 and T3 engineers can build this directly. Support refits and T2 units require a matching allied T2 or T3 {d.Factory.ToString().ToLowerInvariant()} HQ.",
            Role.Factory when d.Support => $"Requires a matching allied {HudTier(d.Tier)} or higher {d.Factory.ToString().ToLowerInvariant()} HQ to build and train advanced units.",
            Role.Factory when d.Factory == Branch.Land => "Trains ground units. Right-click the map to send new units there.",
            Role.Factory when d.Factory == Branch.Air => "Builds aircraft and engineers. Right-click the map to set a rally point.",
            Role.Factory => "Builds ships, submarines and engineers. Right-click the sea to set a rally point.",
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
            if (previewSpec != null || BlockInput || (Tool.HasValue && Tool != ActionKind.Reclaim) || !fieldPointerInWorld ||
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
            string hint = u.Owner == Local && Local >= 0 ? "Click to select    ·    /  Unit guide" : "/  Unit guide";
            UnitCard(d, hint, u, detail: work);
        }

        void DescribeSalvage(Unit unit, string identity)
        {
            const float height = 88;
            Rect r = PreviewBounds(height);
            float x = r.x, y = r.y;
            Ink.Box(r, Ink.Panel);
            Ink.Border(r, hudRule);
            Ink.Box(new Rect(x, y, 3, height), hudGold);
            HudMark(new Rect(x + 14, y + 11, 15, 15), HudIcon.Reclaim, hudGold);
            UnitTitle(new Rect(x + 37, y + 5, r.width - 51, 25), identity, 16);
            HudMark(new Rect(x + 14, y + 37, 14, 14), HudIcon.Mass, hudGold);
            Ink.Label(new Rect(x + 35, y + 32, 102, 24), HudNumber(unit.Salvage) + " mass", 14, hudGold, TextAnchor.MiddleLeft, true);
            HudMark(new Rect(x + 141, y + 37, 14, 14), HudIcon.Energy, hudTeal);
            Ink.Label(new Rect(x + 161, y + 32, 112, 24), HudNumber(unit.SalvageEnergy) + " energy", 14, hudTeal, TextAnchor.MiddleLeft, true);
            string hint = !FieldHasAuthority ? "Remaining salvage" :
                !HasSelectedBuilder() ? "Select an engineer, then right-click" :
                Tool == ActionKind.Reclaim ? "Click to reclaim    •    Shift to queue" :
                "Right-click to reclaim    •    Shift to queue";
            Ink.Label(new Rect(x + 14, y + 57, r.width - 28, 23), hint, 13, hudMute);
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
                work = "Refit to " + RoleTitle(upgrade) + "  •  " + HudTier(upgrade.Tier);
            else if (unit.Project > 0 && unit.Queue.Count > 0 && W.Specs.TryGetValue(unit.Queue[0], out Spec production))
                work = "Producing " + RoleTitle(production) + "  •  " + HudTier(production.Tier);
            return true;
        }
    }
}
