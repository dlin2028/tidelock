using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public partial class Game
    {
        string GuideUse(Spec d)
        {
            if (!string.IsNullOrEmpty(d.ClassName)) return ClassOrder(d);
            if ((d.Tier == 4 || DoctrineCard(d).Role != null) && !string.IsNullOrEmpty(d.Description)) return d.Description;
            return d.Role switch
            {
                Role.Commander => "Build your first factory, take nearby mass deposits and defend your expansion. The commander can fight, build and reclaim.",
                Role.Engineer when d.Tier == 2 => "Build opens on T2. Choose an extractor or factory HQ, or select T1 for cheaper structures.",
                Role.Engineer => "Build bases and claim deposits. Assist a factory for faster production, or reclaim wrecks to recover resources.",
                Role.Scout when d.Layer == Layer.Air && d.Tier == 1 =>
                    "Cross cliffs and water early to find enemy factories. Fly past radar contacts to identify them for your team.",
                Role.Scout when d.Layer == Layer.Air =>
                    "Use its wider view and longer flight time to patrol distant expansions and spot reinforcements before they arrive.",
                Role.Scout => "Find enemy expansions and undefended routes. Send one ahead of your army so the main force can choose its fight.",
                Role.Tank when d.Tier == 2 && d.Layer != Layer.Land => "Raid around the front line. Cross water to hit exposed engineers and resource sites.",
                Role.Tank => "Raid exposed extractors or group several tanks to hold ground. Bring scouts to find targets and anti-air for cover.",
                Role.Heavy => "Lead ground attacks and absorb fire while lighter units work the flanks. Keep repair and anti-air support nearby.",
                Role.Artillery => "Bombard slow units and buildings from outside their weapon range. Send a scout or use radar to find targets.",
                Role.Supergun => "Bombard fixed targets beyond the reach of ordinary artillery. Use radar coverage or scout the target before firing.",
                Role.AA => d.Building ? "Protect factories, generators and extractors from enemy aircraft." : "Escort ground troops. Move with the army so aircraft can't pick off the units in front.",
                Role.Shield => "Place the dome over fragile units or valuable buildings to absorb incoming fire. Keep enough energy to run it.",
                Role.Radar => "Track movement beyond visual range. Put its coverage over approaches to your base or in front of artillery.",
                Role.Transport => "Load friendly ground units and fly them across water or cliffs. Use Ferry to repeat a delivery between two locations.",
                Role.Fighter => "Intercept bombers, scouts and transports. Patrol a route where you expect enemy aircraft to enter.",
                Role.Bomber => "Hit buildings and groups of slow units in a bombing pass. Scout an approach that avoids anti-air defenses.",
                Role.Gunship => "Hunt tanks, builders and resource sites. It can stay on target to deal sustained damage.",
                Role.TorpedoBomber => "Fly torpedoes out to enemy ships and submarines. It can reach coastlines your own fleet can't get to quickly.",
                Role.Frigate => "Point the bow gun toward exposed ships and shore buildings. Patrol in groups to escort vulnerable ships.",
                Role.Destroyer when d.Tier == 3 => "Present a broadside to engage with both bow mounts and the stern mount. Torpedoes cover the channel.",
                Role.Destroyer => "The ship angles its broadside to bring both guns and forward torpedoes to bear on nearby ships. It faces submarines bow-first.",
                Role.Cruiser => "Turn broadside to use both surface guns or point the bow at aircraft. Separate interceptors defend against missiles and torpedoes.",
                Role.Battleship => "Keep a clear line of fire. The ship turns broadside so both bow turrets and the stern turret can fire directly.",
                Role.Battlecruiser => "Chase with two bow guns. Turn broadside to bring the stern turret into the fight.",
                Role.Submarine => "Dive to ambush ships. Patrol narrow channels and use sonar to find other submarines.",
                Role.MissileSub => "Move the threat of a strategic strike around the map. Build warheads first, then choose when and where to launch.",
                Role.Carrier => "Refuel aircraft away from land and produce replacements near your fleet. Keep the carrier behind its escorts.",
                Role.Extractor => "Produces mass to pay for construction and production. Place storage beside it to get more out of the deposit.",
                Role.Generator => "Makes energy for production and powered buildings. Put it next to factories to lower their energy costs.",
                Role.Hydro => "Produces energy from a fixed hydro deposit. Claim one near your base to support early factory production.",
                Role.Fabricator => "Turns energy into mass. Build one when you have extra power and need more mass for construction.",
                Role.MassStorage => "Raises your mass capacity. Place it alongside an extractor to increase the extractor's output.",
                Role.EnergyStorage when d.Layer == Layer.Sub && d.EnergyIn > 0 =>
                    "Produces and stores energy on the seabed. Build one near a naval yard to support a base with little room onshore.",
                Role.EnergyStorage => "Banks energy for bursts of spending. Place it next to a generator to improve output.",
                Role.Factory when d.HQ => "Build units and unlock higher-tier production for allied support factories in the same branch and faction.",
                Role.Factory when d.Support => "Add production capacity at lower cost. A matching allied headquarters unlocks its advanced units.",
                Role.Factory => "Queue units and set a rally point so they leave the factory ready to work. Upgrade it to unlock better units.",
                Role.Station => "Give it build, repair, reclaim or assist orders within its reach. Put it near a busy factory or construction site.",
                Role.Staging => "Refuel and repair aircraft. Place a pad near the routes your aircraft fly most often.",
                Role.Sonar => "Find submerged enemies early. Cover a harbor or keep it with the fleet so torpedo units can engage submarines.",
                Role.Omni => "Track enemies that ordinary radar can miss, including cloaked and stealth units inside its special detection range.",
                Role.Jammer => "Creates false radar contacts to mislead enemies. Use it near an army or base to disguise your real positions.",
                Role.Stealth => "Hide nearby allies from radar so they can approach unseen. Use it to cover a position beyond the enemy's line of sight.",
                Role.Wall => "Block useful ground approaches and protect fragile buildings. Leave gaps where your own army needs to move.",
                Role.Turret => "Cover a choke point or protect a vulnerable expansion against ground attacks.",
                Role.Torpedo => "Defend a harbor or crossing with torpedoes and sonar. Place it where enemy ships need to pass.",
                Role.Interceptor => "Automatically shoots down incoming tactical missiles. Cover factories and clusters of resource buildings.",
                Role.Silo => "Stockpile strategic warheads and launch manually. Aim at valuable clusters of production or resource buildings.",
                Role.AntiNuke => "Build defensive ammunition to intercept strategic warheads. Position it so its range covers your most important buildings.",
                Role.Missile => "Build ammunition and fire manually at a structure or a tight group. Tactical missiles are useful against targets behind the front.",
                _ => string.IsNullOrEmpty(d.Description) ? Purpose(d) : d.Description
            };
        }

        string GuideAcquire(Spec d)
        {
            if (W.UnitClasses && d.Id == "1.cell") return "Select a Threader. Open Build and place the T1 Brood Cell on land. Production starts without a relay.";
            if (d.Id == "1.cell") return "Select a Threader engineer. Open Build and choose Brood Cell at T1. Place the nest on land, then stop a Latch nearby.";
            if (d.Role == Role.Commander) return "Your commander deploys at the start of a match. Select it to open the build menu or install enhancements.";
            if (!W.UnitClasses && d.Role == Role.Scout && d.Layer == Layer.Air)
                return d.Tier == 1
                    ? "Select your air factory. In Build, choose Intel and T1 to find the basic air scout."
                    : "Select a T3 air HQ and choose Air scout. A T3 air support factory can train it with a matching allied T3 air HQ.";
            if (d.MadeAt != Branch.None)
            {
                Spec factory = GuideFactory(d, d.MadeAt, d.Tier);
                string name = factory == null ? $"a tier {d.Tier} {d.MadeAt.ToString().ToLowerInvariant()} factory" : $"a tier {d.Tier} {RoleTitle(factory).ToLowerInvariant()}";
                return $"Select {name}. In Build, choose {HudCategory(d)} and click this unit. " +
                    (d.Tier > 1 ? "A matching support factory can also make it while an allied HQ of that tier is standing." :
                    "Set the factory's rally point to send finished units where you need them.");
            }

            Spec previous = GuideUpgradeSource(d);
            if (d.Role == Role.Extractor && d.Tier == 2)
                return "Select a T2 or T3 engineer and place this on a free mass deposit. On an occupied deposit, upgrade your T1 extractor instead.";
            if (d.Role == Role.Extractor)
                return previous == null ? "Select a commander or engineer. Choose this in Build and place it on a mass deposit."
                    : $"Select {RoleTitle(previous).ToLowerInvariant()} and choose Upgrades. It refits in place and needs no factory research.";
            if (d.Role == Role.Hydro) return "Select a commander or engineer. Choose this under Build and place it on a hydro deposit.";
            if (d.HQ && d.Tier == 2)
            {
                string site = d.Factory == Branch.Naval ? "in clear water" : "on clear ground";
                return $"Select a T2 or T3 engineer and build this HQ {site}, or upgrade a T1 {d.Factory.ToString().ToLowerInvariant()} factory.";
            }
            if (d.HQ && previous != null) return $"Select {previous.Name} and choose its headquarters upgrade. The factory cannot train units during the refit.";
            if (d.Support)
            {
                string hq = GuideFactory(d, d.Factory, d.Tier)?.Name ?? $"a matching tier {d.Tier} headquarters";
                if (d.Tier == 2)
                    return $"Choose this in Build with a T2 or T3 engineer. Support refits and T2 production require {hq} or a matching T3 HQ.";
                return $"Your team needs {hq} or a higher HQ in the same branch. Build with a T{d.Tier} engineer or use a factory's support upgrade.";
            }
            if (d.Tier == 4)
                return "Select a tier 3 engineer or a commander with the Engineering enhancement. Choose this experimental project under Build.";
            string builder = d.Tier == 1 ? "a commander or engineer"
                : $"a tier {d.Tier} or higher engineer, or a commander with Engineering";
            if (d.Layer == Layer.Sub)
                return $"Select {builder} and place this seabed structure in deep water from Build.";
            if (d.Factory == Branch.Naval || d.Layer == Layer.Naval)
                return $"Select {builder} and place it in clear water from Build.";
            if (previous != null)
                return $"Select {builder} and open Build, or select {previous.Name} and choose Upgrade.";
            return $"Select {builder}. Choose this structure under Build and place it on clear ground.";
        }

        Spec GuideFactory(Spec d, Branch branch, int tier)
        {
            foreach (GuideEntry entry in guideEntries)
            {
                Spec factory = entry.Spec;
                if (factory.Role == Role.Factory && factory.Id != "1.cell" && factory.Faction == d.Faction &&
                    factory.Factory == branch && factory.Tier == tier && !factory.Support)
                    return factory;
            }
            return null;
        }

        Spec GuideUpgradeSource(Spec d)
        {
            foreach (GuideEntry entry in guideEntries)
                if (entry.Spec.Upgrade == d.Id && entry.Spec.Faction == d.Faction)
                    return entry.Spec;
            return null;
        }

        string GuideRisk(Spec d)
        {
            if (DoctrineCard(d).Risk is string risk) return risk;
            switch (d.Role)
            {
                case Role.Commander:
                    return "Loss of your commander defeats you in Assassination. Fall back from concentrated fire and keep an escape route.";
                case Role.Engineer:
                    return "It has no weapons. Escort it past the front line and use smaller build queues if you are running out of resources.";
                case Role.Scout when d.Layer == Layer.Air:
                    return "Scout planes are unarmed. Route around anti-air defenses and keep a repair pad or carrier nearby for refueling.";
                case Role.Scout:
                    return "Scouts are fragile. Give them a route out and send another route around known defenses.";
                case Role.Tank:
                case Role.Heavy:
                    return "Bombers and long-range artillery can break up a ground force. Bring anti-air and spread the formation before attacking.";
                case Role.Artillery:
                case Role.Supergun:
                    return "Protect it from flanking units. Guns with a minimum range cannot fire their long-range weapon at targets too close.";
                case Role.AA:
                    return "Ground attacks can get through unless you pair anti-air with tanks or a ground-defense turret.";
                case Role.Shield:
                    return "Heavy fire can drain a shield faster than it recharges. Energy shortages can drop coverage when you need it most.";
                case Role.Radar:
                case Role.Sonar:
                case Role.Omni:
                    return "Detection alone does no damage. Cover the sensor with nearby defenders and budget enough energy to keep it running.";
                case Role.Jammer:
                case Role.Stealth:
                    return "Direct sight and omni detection can expose the force. Use terrain and stay clear of enemy scouts.";
                case Role.Transport:
                    return "Fighters and anti-air can shoot down the transport and destroy the units aboard. Scout its route and landing zone.";
                case Role.Fighter:
                    return "Ground-based anti-air can shoot down fighters. Keep patrols out of enemy air-defense range and stage them near a refueling pad.";
                case Role.Bomber:
                case Role.Gunship:
                case Role.TorpedoBomber:
                case Role.FlyingCarrier:
                    return "Fighters and concentrated anti-air can intercept it. Plan a route around air defenses and leave fuel for the flight home.";
                case Role.Frigate:
                case Role.Battleship:
                    return "Watch for submerged attackers. Escort it with sonar and torpedo units, and use cruisers to cover it from aircraft.";
                case Role.Destroyer:
                case Role.Battlecruiser:
                    return "Stay clear of concentrated torpedo fire and shore artillery. Put cruisers between the fleet and enemy air attacks.";
                case Role.Cruiser:
                    return "Its main weapons defend the fleet. Keep it near heavier ships that can fight surface attackers.";
                case Role.Submarine:
                    return "Enemy sonar can locate it underwater. Torpedoes and torpedo bombers can still hit it after it dives.";
                case Role.MissileSub:
                case Role.Silo:
                    return "Loaded anti-nuclear defenses can stop a strike. Scout coverage before spending a warhead.";
                case Role.Carrier:
                    return "Enemy submarines and torpedo bombers can reach the carrier. Add sonar, anti-submarine escorts and air cover.";
                case Role.Extractor:
                    return "Raiders go after exposed deposits. Scout the approach before upgrading an extractor far from your defenses.";
                case Role.Generator when d.Explosive:
                case Role.Reactor when d.Explosive:
                    return "It explodes when destroyed. Space power plants apart so a single raid cannot start a chain reaction.";
                case Role.Fabricator:
                    return "It consumes energy continuously. Switch it off during a power shortage to keep shields, sensors and production online.";
                case Role.Factory when d.HQ:
                    return "If the team loses its only matching HQ, support factories lose access to units at those higher tiers.";
                case Role.Factory when d.Support:
                    return "It needs a matching allied HQ to keep producing higher-tier units. Defend the HQ as well as this factory.";
                case Role.Factory:
                case Role.Station:
                    return "Adding construction or production can drain your reserves. Start another queue only when your income can support it.";
                case Role.Staging:
                    return "Planes are vulnerable during service. Place the pad behind your air defenses and away from enemy fighter routes.";
                case Role.Wall:
                case Role.Turret:
                    return "Artillery can fire from beyond this position's defense range, and aircraft can fly over it. Support it with mobile units.";
                case Role.Torpedo:
                    return "It cannot protect your coast from aircraft or inland ground attacks. Cover the shore with anti-air and ground defenses.";
                case Role.Interceptor:
                    return "A burst of missiles can overwhelm one interceptor. Use separate strategic defenses against nuclear warheads.";
                case Role.AntiNuke:
                    return "An empty launcher cannot intercept anything. Preload its defensive ammunition and keep replacements queued.";
                case Role.Missile:
                    return "Tactical missile interceptors can shoot down your shot. Aim outside their coverage or launch several missiles in quick succession.";
                case Role.Walker when d.Explosive:
                    return "It explodes when destroyed. Leave room between it and the troops following it.";
                case Role.Walker:
                case Role.Behemoth:
                case Role.Ark:
                    return "One expensive unit can be isolated and surrounded. Protect the approach with scouts and keep an escort nearby.";
                default:
                    return d.Building ? "This structure depends on nearby defenders. Watch the approaches for enemy raids." : "Scout the route before committing and withdraw to repair heavily damaged units.";
            }
        }

        static string GuideFacts(Spec d)
        {
            var facts = new List<string>(6);
            Targets hits = Targets.None;
            Gun primary = null;
            float min = float.MaxValue;
            bool blast = false;
            foreach (Gun gun in d.Guns)
            {
                hits |= gun.Hits;
                if (primary == null && gun.Hits != Targets.None) primary = gun;
                if (gun.Min > 0) min = Mathf.Min(min, gun.Min);
                blast |= gun.FriendlyFire;
            }

            if (hits != Targets.None)
            {
                var targets = new List<string>(4);
                if ((hits & Targets.Ground) != 0) targets.Add("ground");
                if ((hits & Targets.Air) != 0) targets.Add("aircraft");
                if ((hits & Targets.Sea) != 0) targets.Add("ships");
                if ((hits & Targets.Sub) != 0) targets.Add("submarines");
                facts.Add("Attacks " + string.Join(", ", targets));
            }
            if (primary != null && string.IsNullOrEmpty(d.ClassName))
                facts.Add($"Primary weapon deals {GuideNumber(primary.Damage)} damage per hit");
            if (d.AmmoMax > 0) facts.Add($"Holds {d.AmmoMax} rounds");
            if (d.Capacity > 0) facts.Add($"{d.Capacity} cargo slots");
            if (d.Staging > 0) facts.Add($"Services {d.Staging} aircraft");
            if (d.Shield > 0) facts.Add($"{GuideDistance(d.Bubble)} shield radius");
            if (d.Role == Role.Scout)
            {
                facts.Add($"{GuideDistance(d.Vision)} vision radius, {GuideNumber(d.Speed * 10)} m/s");
                if (d.Fuel > 0) facts.Add($"{GuideNumber(d.Fuel)} s of fuel");
                if (d.Stealth) facts.Add("Radar stealth while powered");
            }
            if (d.Omni > 0) facts.Add($"{GuideDistance(d.Omni)} omni detection");
            if (d.Radar > 0 && facts.Count < 4) facts.Add($"{GuideDistance(d.Radar)} radar");
            if (d.Sonar > 0 && facts.Count < 4) facts.Add($"{GuideDistance(d.Sonar)} sonar");
            if (d.Jamming > 0 && facts.Count < 4) facts.Add($"{GuideDistance(d.Jamming)} jamming");
            if (d.Veil > 0 && facts.Count < 4) facts.Add($"{GuideDistance(d.Veil)} stealth field");
            if (d.WaterVision > 0 && facts.Count < 4) facts.Add($"{GuideDistance(d.WaterVision)} underwater sight");
            if (d.Builder && facts.Count < 4) facts.Add($"{GuideDistance(d.Reach)} construction reach");
            if (d.Drain > 0 && facts.Count < 4) facts.Add($"Uses {GuideNumber(d.Drain)} energy/s");
            if (d.MassStore > 0 && facts.Count < 3) facts.Add($"Stores {GuideNumber(d.MassStore)} mass");
            if (d.EnergyStore > 0 && facts.Count < 3) facts.Add($"Stores {GuideNumber(d.EnergyStore)} energy");
            if (d.Layer == Layer.Amphibious || d.Layer == Layer.Hover) facts.Add("Crosses land and water");
            if (d.CanDive && facts.Count < 4) facts.Add("Can dive");
            if (min < float.MaxValue && facts.Count < 4) facts.Add($"Some weapons need {GuideDistance(min)} clearance");
            if (blast && facts.Count < 4) facts.Add("Blast can hit allies");
            if (facts.Count == 0)
                return string.IsNullOrWhiteSpace(d.Description) ? $"Vision radius {GuideDistance(d.Vision)}." : d.Description;
            return string.Join("  ·  ", facts);
        }
    }
}
