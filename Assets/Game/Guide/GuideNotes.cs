using System.Collections.Generic;

namespace Tide
{
    public partial class Game
    {
        string GuideAcquire(Spec d)
        {
            if (d.Role == Role.Commander) return "Deploys at the start of the match.";
            if (W.Doctrines && d.Id == "1.cell") return "Built by a Threader on land.";
            if (d.MadeAt != Branch.None)
            {
                string factory = d.MadeAt.ToString().ToLowerInvariant();
                string source = $"T{d.Tier}+ {factory} factory  ·  Build  ›  {HudCategory(d)}";
                if (W.Doctrines && d.Id is "1.scout1" or "1.tank1") source += "  ·  Also produced by the Brood Cell";
                if (d.Tier > 1) source += $"  ·  Support factories use a matching allied T{d.Tier}+ HQ.";
                return source;
            }

            Spec previous = GuideUpgradeSource(d);
            if ((d.HQ || d.Role == Role.Extractor) && d.Tier > 2 && previous != null)
                return $"Upgrade from {previous.Name}.";
            string builder = d.Tier == 1 ? "Commander or engineer" :
                d.Tier == 2 && (d.HQ || d.Role == Role.Extractor || d.Support) ? "T2+ engineer" :
                d.Tier == 2 ? "T2+ engineer or commander with Engineering" : "T3 engineer or commander with Engineering";
            string site = d.Role == Role.Extractor ? "Mass deposit" : d.Role == Role.Hydro ? "Hydro deposit" :
                d.Layer == Layer.Sub ? "Seabed" : d.Factory == Branch.Naval || d.Layer == Layer.Naval ? "Water" : "";
            string route = $"{builder}  ·  Build  ›  {HudCategory(d)}";
            if (site.Length != 0) route += "  ·  " + site;
            if (previous != null) route += $"  ·  Upgrade from {previous.Name}";
            if (d.Support) route += $"  ·  Advanced production uses a matching allied T{d.Tier}+ HQ.";
            return route;
        }

        Spec GuideUpgradeSource(Spec d)
        {
            foreach (GuideEntry entry in guideEntries)
                if (entry.Spec.Upgrade == d.Id && entry.Spec.Faction == d.Faction)
                    return entry.Spec;
            return null;
        }

        string GuideFacts(Spec d)
        {
            var facts = new List<string>();
            Targets hits = Targets.None;
            bool blast = false;
            foreach (Gun gun in d.Guns)
            {
                hits |= gun.Hits;
                blast |= gun.FriendlyFire;
                if (gun.Kind is ShotKind.AntiMissile or ShotKind.AntiTorpedo or ShotKind.AntiNuke)
                {
                    string defense = gun.Kind switch
                    {
                        ShotKind.AntiMissile => "Missile interception",
                        ShotKind.AntiTorpedo => "Torpedo interception",
                        _ => "Strategic missile interception"
                    };
                    if (!facts.Contains(defense)) facts.Add(defense);
                }
            }
            if (hits != Targets.None)
            {
                var targets = new List<string>(4);
                if ((hits & Targets.Ground) != 0) targets.Add("ground");
                if ((hits & Targets.Air) != 0) targets.Add("aircraft");
                if ((hits & Targets.Sea) != 0) targets.Add("ships");
                if ((hits & Targets.Sub) != 0) targets.Add("submarines");
                facts.Insert(0, "Attacks " + string.Join(", ", targets));
            }
            if (W.FieldSupport)
            {
                if (d.Id == "0.mobileshield2" || d.Faction == 0 && d.Role == Role.Engineer && d.MadeAt != Branch.Naval)
                    facts.Add("Automatic armor repair");
                if (d.Id == "0.carrier3" || d.Faction == 0 && d.Role == Role.Engineer && d.MadeAt == Branch.Naval)
                    facts.Add("Automatic ship repair");
                if (d.Id is "3.tank2" or "3.fighter2") facts.Add("Collects and transports salvage");
                if (d.Id is "3.mobilejammer2" or "3.mobileshield2" or "3.destroyer2") facts.Add("Repairs with salvage");
                if (World.PrecisionBattery(d)) facts.Add("Extended range against visible targets");
                if (d.Id == "1.cell") facts.Add("Produces Latches and Needlebacks");
            }
            if (d.AmmoMax > 0) facts.Add($"Holds {d.AmmoMax} rounds");
            if (d.Capacity > 0) facts.Add($"{d.Capacity} cargo slots");
            if (d.Staging > 0) facts.Add($"Services {d.Staging} aircraft");
            if (d.Shield > 0 && d.Bubble > 0) facts.Add($"{GuideDistance(d.Bubble)} shield radius");
            if (d.Fuel > 0) facts.Add($"{GuideNumber(d.Fuel)} s of fuel");
            if (d.Stealth) facts.Add("Radar stealth");
            if (d.Cloak) facts.Add("Cloaking");
            if (d.Jamming > 0) facts.Add($"{GuideDistance(d.Jamming)} jamming");
            if (d.Veil > 0) facts.Add($"{GuideDistance(d.Veil)} stealth field");
            if (d.WaterVision > 0) facts.Add($"{GuideDistance(d.WaterVision)} underwater sight");
            if (d.Builder) facts.Add($"{GuideDistance(d.Reach)} construction reach");
            if (d.Factory != Branch.None && d.Id != "1.cell") facts.Add($"{d.Factory} production");
            if (d.Drain > 0) facts.Add($"Uses {GuideNumber(d.Drain)} energy/s");
            if (d.MassStore > 0) facts.Add($"Stores {GuideNumber(d.MassStore)} mass");
            if (d.EnergyStore > 0) facts.Add($"Stores {GuideNumber(d.EnergyStore)} energy");
            if (d.Layer is Layer.Amphibious or Layer.Hover) facts.Add("Crosses land and water");
            if (d.CanDive) facts.Add("Can dive");
            if (blast) facts.Add("Blast can hit allies");
            if (d.Explosive) facts.Add("Explodes on destruction");
            if (d.Role == Role.Wall) facts.Add("Blocks ground movement");
            return string.Join("  ·  ", facts);
        }
    }
}
