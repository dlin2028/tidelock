using UnityEngine;

namespace Tide
{
    public partial class World
    {
        const int PowerRecoveryVersion = 62;
        const float RestartReserveSeconds = 1f;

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
                    return recipient.Role == Role.Extractor || CurrentBalance && recipient.Role == Role.Fabricator;
                case Role.EnergyStorage:
                    return recipient.Role == Role.Generator || recipient.Role == Role.Hydro;
                case Role.Fabricator when Simulation67:
                case Role.Extractor:
                    return (recipient.Def.Power > 0 && recipient.Role != Role.Extractor) || AmmoCapacity(recipient) > 0;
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
            u.MaintenanceDiscount = u.WeaponDiscount = u.ReloadDiscount = 0;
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
                if (Simulation67)
                {
                    ApplyAdjacency(u, donor);
                    continue;
                }
                switch (donor.Role)
                {
                    case Role.MassStorage:
                        u.MassBonus += u.Def.MassIn * (CurrentBalance ? .125f : .22f) * edge;
                        break;
                    case Role.EnergyStorage:
                        u.EnergyBonus += u.Def.EnergyIn * (CurrentBalance ? .25f : .22f) * edge;
                        break;
                    case Role.Extractor:
                        u.DiscountMass += (CurrentBalance ? .05f * (donor.Def.Tier + 1) : .22f) * edge;
                        break;
                    default:
                        if (!CurrentBalance) u.DiscountEnergy += .24f * edge;
                        else if (donor.Role == Role.Hydro || donor.Def.Tier >= 2)
                            u.DiscountEnergy += donor.Def.Tier >= 3 ? .1875f : .125f;
                        else u.DiscountEnergy += .0625f * edge;
                        break;
                }
            }
            if (Simulation67)
            {
                u.DiscountMass = Mathf.Min(.75f, u.DiscountMass);
                u.DiscountEnergy = Mathf.Min(.75f, u.DiscountEnergy);
                u.MaintenanceDiscount = Mathf.Min(.75f, u.MaintenanceDiscount);
                u.WeaponDiscount = Mathf.Min(.75f, u.WeaponDiscount);
                u.ReloadDiscount = Mathf.Min(.75f, u.ReloadDiscount);
                return;
            }
            u.DiscountMass = Mathf.Min(.65f, u.DiscountMass);
            u.DiscountEnergy = Mathf.Min(.65f, u.DiscountEnergy);
        }

        // Each touching structure contributes once. The receiver's footprint selects the bonus.
        static void ApplyAdjacency(Unit u, Unit donor)
        {
            int size = u.Def.AdjacencySize;
            float BySize(float a, float b, float c, float d, float e) =>
                size <= 4 ? a : size <= 8 ? b : size <= 12 ? c : size <= 16 ? d : e;
            int tier = donor.Role == Role.Hydro ? 2 : donor.Def.Tier;
            switch (donor.Role)
            {
                case Role.MassStorage:
                    u.MassBonus += u.Def.MassIn * BySize(.125f, .0625f, .03f, .03125f, .025f);
                    return;
                case Role.EnergyStorage:
                    u.EnergyBonus += u.Def.EnergyIn * BySize(.25f, .125f, .083334f, .0625f, .05f);
                    return;
                case Role.Extractor:
                    u.DiscountMass += tier == 1 ? BySize(.1f,.05f,.0333f,.075f,.075f)
                        : tier == 2 ? BySize(.15f,.075f,.05f,.1f,.1f) : BySize(.2f,.1f,.0667f,.125f,.125f);
                    return;
                case Role.Fabricator:
                    u.DiscountMass += tier == 3 ? BySize(.2f,.2f,.125f,.2f,.0375f)
                        : BySize(.025f,.0125f,.008333f,.0125f,.0075f);
                    return;
            }
            if (tier == 1)
            {
                u.DiscountEnergy += BySize(.0625f,.03125f,.0208f,.01563f,.0025f);
                u.MaintenanceDiscount += BySize(.0625f,.03125f,.0208f,.01563f,.0125f);
                u.WeaponDiscount += BySize(.025f,.0125f,.0083f,.00625f,.005f);
                u.ReloadDiscount += BySize(.04f,.0125f,.0083f,.00625f,.005f);
            }
            else
            {
                u.DiscountEnergy += tier == 2 ? .125f : BySize(.1875f,.1875f,.1875f,.1562f,.05f);
                u.MaintenanceDiscount += tier == 2 ? .125f : .1875f;
                u.WeaponDiscount += tier == 2 ? .05f : .075f;
                u.ReloadDiscount += (tier == 2 ? .0625f : .1f) * (size > 16 ? .4f : 1f);
            }
        }

        // Extra starting reserves selected in the lobby must fit before storage is built.
        static float StartingCapacity(float start, float standard) => Mathf.Max(standard, start);

        void IndustrySources()
        {
            foreach (var p in Players)
            {
                p.MassCap = CurrentBalance ? StartingCapacity(Config.StartMass, Setup.InitialMass) : 1200;
                p.EnergyCap = CurrentBalance ? StartingCapacity(Config.StartEnergy, Setup.InitialEnergy) : 6000;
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
                if (u.Def.Factory != Branch.None) u.PrevProject = u.Project;
                u.Power = 0;
                u.Active = u.Enabled;
                if (!u.Ready || u.Owner < 0 || Players[u.Owner].Out)
                    continue;
                var p = Players[u.Owner];
                // The starting rig's storage is already included in the seat's initial reserves.
                if (!CurrentBalance || u.Id != p.Commander)
                {
                    p.MassCap += u.Def.MassStore;
                    p.EnergyCap += u.Def.EnergyStore;
                }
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
                bool restarting = u.PowerStarved;
                u.PowerStarved = false;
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
                // If income can't sustain this consumer, buffer a second of upkeep before restarting.
                // Still pay one tick at a time and restart immediately when generation recovers.
                if (restarting && ReplayVersion >= PowerRecoveryVersion && p.EnergyRate < p.EnergySpend + energy)
                    hasEnergy &= p.Energy >= Mathf.Min(p.EnergyCap, energy * RestartReserveSeconds);
                u.PowerStarved = !hasEnergy;
                u.Active = hasEnergy && p.Mass >= mass * Dt;
                if (!u.Active)
                    continue;
                IndustryPay(p, mass * Dt, energy * Dt);
                if (u.Role != Role.Commander)
                    IndustryCredit(p, IndustryMassYield(u) * Dt, 0);
            }
            if (Simulation67) ChargeBatteries();
        }

        void ChargeBatteries()
        {
            foreach (Unit unit in Units)
            {
                if (!unit.Powered || !unit.Def.Building || unit.Owner < 0 || unit.Paused) continue;
                for (int i = 0; i < unit.Def.Guns.Length; i++)
                {
                    var gun = unit.Def.Guns[i];
                    if (gun.ChargeCost <= 0) continue;
                    var mount = unit.Mounts[i];
                    if (mount.Charged >= gun.ChargeCost) continue;
                    float amount = Mathf.Min(gun.ChargeRate * Dt, gun.ChargeCost - mount.Charged);
                    float factor = 1 - unit.WeaponDiscount;
                    var player = Players[unit.Owner];
                    player.EnergyDemand += amount * factor / Dt;
                    amount = Mathf.Min(amount, player.Energy / factor);
                    IndustryPay(player, 0, amount * factor);
                    mount.Charged += amount;
                }
            }
        }

        internal (int mass, int energy) ResourceBonus(Unit u)
        {
            if (!CurrentBalance || u.Def.Deputy) return (7, 55);
            return u.Def.Faction switch { 1 => (12, 2700), 2 => (18, 1700), 3 => (16, 2000), _ => (14, 2500) };
        }

        internal (int capacity, int drain) PersonalShield(Unit u)
        {
            if (!CurrentBalance || u.Def.Deputy) return (650, 14);
            return u.Def.Faction == 2 ? (8000, 150) : (19000, 250);
        }

        float IndustryMassYield(Unit u)
        {
            return Mathf.Max(0, u.Def.MassIn + u.MassBonus + (u.Has(Enhancement.Resource) ? ResourceBonus(u).mass : 0))
                * Mathf.Max(0, Config.Income);
        }

        float IndustryEnergyYield(Unit u)
        {
            return Mathf.Max(0, u.Def.EnergyIn + u.EnergyBonus + (u.Has(Enhancement.Resource) ? ResourceBonus(u).energy : 0))
                * Mathf.Max(0, Config.Income);
        }

        float IndustryDrain(Unit u)
        {
            float drain = Mathf.Max(0, u.Def.Drain) + Mathf.Max(0, -u.Def.EnergyIn);
            if (u.Has(Enhancement.Shield))
                drain += PersonalShield(u).drain;
            if (u.Has(Enhancement.Stealth))
                drain += Simulation67 && u.Def.Faction == 1 ? 50 : 7;
            if (u.Cloaked && u.Def.Cloak)
                drain += 24;
            if (u.Def.Faction <= 1 && u.Has(Enhancement.Special))
                drain += 10;
            return drain * (1 - (Simulation67 ? u.MaintenanceDiscount : u.DiscountEnergy));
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
