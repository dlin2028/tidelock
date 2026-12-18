using UnityEngine;

namespace Tide
{
    public partial class World
    {
        public float AdjacencyEdge(Unit recipient, Unit donor)
        {
            if (recipient == null || donor == null || recipient == donor || !recipient.Ready || !donor.Ready
                || !recipient.Def.Building || !donor.Def.Building || recipient.Owner < 0 || donor.Owner < 0
                || !Allies(recipient.Owner, donor.Owner))
                return 0;
            float radius = SiteRadius(recipient.Def), other = SiteRadius(donor.Def);
            float sum = radius + other;
            Vector2 delta = donor.Pos - recipient.Pos;
            float x = Mathf.Abs(delta.x), z = Mathf.Abs(delta.y);
            float overlap = 0;
            if (Mathf.Abs(x - sum) <= .18f)
                overlap = Mathf.Max(overlap, Mathf.Min(2 * Mathf.Min(radius, other), sum - z));
            if (Mathf.Abs(z - sum) <= .18f)
                overlap = Mathf.Max(overlap, Mathf.Min(2 * Mathf.Min(radius, other), sum - x));
            return radius > 0 ? overlap / (2 * radius) : 0;
        }

        public bool IndustryAdjacency(Unit recipient, Unit donor)
        {
            if (recipient == null || donor == null || recipient.Off || donor.Off)
                return false;
            switch (donor.Role)
            {
                case Role.MassStorage:
                    return recipient.Role == Role.Extractor;
                case Role.EnergyStorage:
                    return recipient.Role == Role.Generator || recipient.Role == Role.Hydro;
                case Role.Extractor:
                    return recipient.Def.Power > 0 || AmmoCapacity(recipient) > 0;
                case Role.Generator:
                case Role.Hydro:
                case Role.Reactor:
                    return recipient.Def.Power > 0 || recipient.Def.Drain > 0 || recipient.Def.EnergyIn < 0
                        || AmmoCapacity(recipient) > 0 || recipient.Role == Role.Artillery || recipient.Role == Role.Supergun;
                default:
                    return false;
            }
        }

        void IndustryAdjacencyFor(Unit u, float largest)
        {
            u.MassBonus = u.EnergyBonus = u.DiscountMass = u.DiscountEnergy = 0;
            if (!u.Ready || !u.Def.Building || u.Owner < 0 || u.Off)
                return;
            if (u.Role != Role.Extractor && u.Role != Role.Generator && u.Role != Role.Hydro
                && u.Role != Role.Artillery && u.Role != Role.Supergun && u.Def.Power <= 0
                && u.Def.Drain <= 0 && u.Def.EnergyIn >= 0 && AmmoCapacity(u) <= 0)
                return;
            float radius = (SiteRadius(u.Def) + largest) * 1.42f + .25f;
            foreach (var donor in Near(u.Pos, radius))
            {
                if (!IndustryAdjacency(u, donor))
                    continue;
                float edge = AdjacencyEdge(u, donor);
                if (edge <= 0)
                    continue;
                switch (donor.Role)
                {
                    case Role.MassStorage:
                        u.MassBonus += u.Def.MassIn * .22f * edge;
                        break;
                    case Role.EnergyStorage:
                        u.EnergyBonus += u.Def.EnergyIn * .22f * edge;
                        break;
                    case Role.Extractor:
                        u.DiscountMass += .22f * edge;
                        break;
                    default:
                        u.DiscountEnergy += .24f * edge;
                        break;
                }
            }
            u.DiscountMass = Mathf.Min(.65f, u.DiscountMass);
            u.DiscountEnergy = Mathf.Min(.65f, u.DiscountEnergy);
        }

        void IndustrySources()
        {
            foreach (var p in Players)
            {
                p.MassCap = 1200;
                p.EnergyCap = 6000;
                p.MassRate = p.EnergyRate = p.MassSpend = p.EnergySpend = 0;
                p.MassDemand = p.EnergyDemand = p.OverflowMass = p.OverflowEnergy = 0;
                p.Efficiency = 1;
            }
            float largest = 0;
            foreach (var u in Units)
                if (u.Ready && u.Def.Building)
                    largest = Mathf.Max(largest, SiteRadius(u.Def));

            foreach (var u in Units)
            {
                // Interpolate the work actually delivered, including assists and resource stalls.
                if (u.Def.Factory != Branch.None) u.PrevProject = u.Project;
                u.Power = 0;
                u.PowerStarved = false;
                u.Active = u.Ready && !u.Off;
                if (!u.Ready || u.Owner < 0 || Players[u.Owner].Out)
                    continue;
                var p = Players[u.Owner];
                p.MassCap += u.Def.MassStore;
                p.EnergyCap += u.Def.EnergyStore;
                IndustryAdjacencyFor(u, largest);
                if (!u.Active)
                    continue;
                float mass = IndustryDrain(u) <= 0 || u.Role == Role.Commander ? IndustryMassYield(u) : 0;
                IndustryCredit(p, mass * Dt, IndustryEnergyYield(u) * Dt);
            }
            foreach (var p in Players)
            {
                if (p.Out)
                    continue;
                Mods.Economy(this, p, out float mass, out float energy);
                if (mass > 0 || energy > 0)
                    IndustryCredit(p, mass, energy);
            }
            foreach (var u in Units)
            {
                if (!u.Active || u.Owner < 0 || Players[u.Owner].Out)
                    continue;
                var p = Players[u.Owner];
                float mass = Mathf.Max(0, -u.Def.MassIn);
                float energy = IndustryDrain(u);
                if (energy <= 0 && mass <= 0)
                    continue;
                p.MassDemand += mass;
                p.EnergyDemand += energy;
                bool hasEnergy = p.Energy >= energy * Dt;
                u.PowerStarved = !hasEnergy;
                u.Active = hasEnergy && p.Mass >= mass * Dt;
                if (!u.Active)
                    continue;
                IndustryPay(p, mass * Dt, energy * Dt);
                if (u.Role != Role.Commander)
                    IndustryCredit(p, IndustryMassYield(u) * Dt, 0);
            }
        }

        float IndustryMassYield(Unit u)
        {
            return Mathf.Max(0, u.Def.MassIn + u.MassBonus + (u.Has(Enhancement.Resource) ? 7 : 0))
                * Mathf.Max(0, Config.Income);
        }

        float IndustryEnergyYield(Unit u)
        {
            return Mathf.Max(0, u.Def.EnergyIn + u.EnergyBonus + (u.Has(Enhancement.Resource) ? 55 : 0))
                * Mathf.Max(0, Config.Income);
        }

        static float IndustryDrain(Unit u)
        {
            float drain = Mathf.Max(0, u.Def.Drain) + Mathf.Max(0, -u.Def.EnergyIn);
            if (u.Has(Enhancement.Shield))
                drain += 14;
            if (u.Has(Enhancement.Stealth))
                drain += 7;
            if (u.Cloaked)
                drain += 24;
            if (u.Def.Faction <= 1 && u.Has(Enhancement.Special))
                drain += 10;
            return drain * (1 - u.DiscountEnergy);
        }

        static void IndustryCredit(Player p, float mass, float energy)
        {
            p.Mass += mass;
            p.Energy += energy;
            p.MassRate += mass / Dt;
            p.EnergyRate += energy / Dt;
        }

        static void IndustryPay(Player p, float mass, float energy)
        {
            p.Mass = Mathf.Max(0, p.Mass - mass);
            p.Energy = Mathf.Max(0, p.Energy - energy);
            p.MassSpend += mass / Dt;
            p.EnergySpend += energy / Dt;
        }

        void IndustryOverflow()
        {
            foreach (var p in Players)
            {
                p.OverflowMass = Mathf.Max(0, p.Mass - p.MassCap);
                p.OverflowEnergy = Mathf.Max(0, p.Energy - p.EnergyCap);
                p.Mass -= p.OverflowMass;
                p.Energy -= p.OverflowEnergy;
                float mass = p.MassDemand > .001f ? p.MassSpend / p.MassDemand : 1;
                float energy = p.EnergyDemand > .001f ? p.EnergySpend / p.EnergyDemand : 1;
                bool building = industryMassBudget[p.Id] > 0 || industryEnergyBudget[p.Id] > 0;
                p.Efficiency = building ? industryFraction[p.Id] : Mathf.Clamp01(Mathf.Min(mass, energy));
            }
            if (!Config.Share)
                return;
            foreach (var p in Players)
            {
                if (p.Out)
                    continue;
                p.OverflowMass = IndustryShareOverflow(p, p.OverflowMass, true);
                p.OverflowEnergy = IndustryShareOverflow(p, p.OverflowEnergy, false);
            }
        }

        float IndustryShareOverflow(Player from, float overflow, bool mass)
        {
            while (overflow > .001f)
            {
                int recipients = 0;
                foreach (var p in Players)
                    if (p.Id != from.Id && !p.Out && Allies(from.Id, p.Id) && IndustrySpace(p, mass) > .001f)
                        recipients++;
                if (recipients == 0)
                    break;
                float share = overflow / recipients;
                float distributed = 0;
                foreach (var p in Players)
                {
                    if (p.Id == from.Id || p.Out || !Allies(from.Id, p.Id))
                        continue;
                    float transfer = Mathf.Min(share, IndustrySpace(p, mass));
                    if (mass)
                        p.Mass += transfer;
                    else
                        p.Energy += transfer;
                    distributed += transfer;
                }
                if (distributed <= .001f)
                    break;
                overflow = Mathf.Max(0, overflow - distributed);
            }
            return overflow;
        }

        static float IndustrySpace(Player p, bool mass)
        {
            return mass ? Mathf.Max(0, p.MassCap - p.Mass) : Mathf.Max(0, p.EnergyCap - p.Energy);
        }
    }
}
