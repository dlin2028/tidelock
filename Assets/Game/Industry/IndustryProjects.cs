using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public partial class World
    {
        enum IndustryTask { Foundation, Repair, Reclaim, Capture, Train, Ammunition, Upgrade, Enhance }

        sealed class IndustryJob
        {
            public IndustryTask Kind;
            public Unit Site;
            public Spec Product;
            public int Owner;
            public float Work, Mass, Energy, Power, Amount;
            public readonly List<Unit> Workers = new List<Unit>(4);
        }

        sealed class IndustryClearance : Order
        {
            public readonly Order Build;

            public IndustryClearance(Order build) => Build = build;
        }

        readonly List<IndustryJob> industryJobs = new List<IndustryJob>();
        readonly Dictionary<int, IndustryJob> industryByActor = new Dictionary<int, IndustryJob>();
        readonly Dictionary<int, IndustryJob> industryFoundations = new Dictionary<int, IndustryJob>();
        readonly Dictionary<int, IndustryJob> industryRepairs = new Dictionary<int, IndustryJob>();
        readonly Dictionary<int, IndustryJob> industryCaptures = new Dictionary<int, IndustryJob>();
        readonly Dictionary<int, int> industryClaimants = new Dictionary<int, int>();
        readonly Dictionary<int, float> industrySuspended = new Dictionary<int, float>();
        readonly List<Unit> industryAssistants = new List<Unit>();
        readonly HashSet<int> industryAssistPath = new HashSet<int>();
        readonly List<int> industryForget = new List<int>();
        readonly float[] industryCapturePower = new float[16];
        readonly int[] industryCaptureLeader = new int[16];
        float[] industryMassBudget, industryEnergyBudget, industryFraction;
        int industryJobCount;

        public void Industry()
        {
            IndustrySources();
            UpdateBroodCells();
            for (int i = 0; i < industryJobCount; i++)
            {
                industryJobs[i].Workers.Clear();
                industryJobs[i].Site = null;
                industryJobs[i].Product = null;
            }
            industryJobCount = 0;
            industryByActor.Clear();
            industryFoundations.Clear();
            industryRepairs.Clear();
            industryCaptures.Clear();
            industryAssistants.Clear();

            int count = Units.Count;
            for (int i = 0; i < count; i++)
                IndustryPlan(Units[i]);
            foreach (var assistant in industryAssistants)
                IndustryAssist(assistant);

            for (int i = 0; i < industryJobCount; i++)
                if (industryJobs[i].Kind == IndustryTask.Reclaim)
                    IndustryReclaim(industryJobs[i]);

            IndustryBudget();
            for (int i = 0; i < industryJobCount; i++)
            {
                var job = industryJobs[i];
                if (job.Site.Dead || job.Kind == IndustryTask.Reclaim || job.Kind == IndustryTask.Capture)
                    continue;
                IndustryAdvance(job, industryFraction[job.Owner]);
            }
            for (int i = 0; i < industryJobCount; i++)
                if (industryJobs[i].Kind == IndustryTask.Capture && !industryJobs[i].Site.Dead)
                    IndustryCapture(industryJobs[i]);
            IndustryCaptureDecay(count);
            IndustryOverflow();
        }

        void IndustryPlan(Unit u)
        {
            if (!u.Ready || u.Launch != null || u.Owner < 0 || u.Paused || u.Off || Players[u.Owner].Out
                || (u.Role == Role.Station && !u.Active))
                return;
            IndustryJob job;
            float power = IndustryBuildPower(u);
            if (!string.IsNullOrEmpty(u.Upgrade))
            {
                if (IndustryUpgradeSpec(u, u.Upgrade, out var upgrade))
                {
                    UpgradeCost(u, upgrade, out float mass, out float energy, out float work);
                    job = IndustryNewJob(IndustryTask.Upgrade, u, upgrade, u.Owner, work, mass, energy);
                    IndustryAssign(job, u, IndustryRefitPower(u));
                }
                return;
            }
            if (u.Enhancing != Enhancement.None)
            {
                EnhancementCost(u, u.Enhancing, out float mass, out float energy, out float work);
                job = IndustryNewJob(IndustryTask.Enhance, u, u.Def, u.Owner, work, mass, energy);
                IndustryAssign(job, u, Mathf.Max(1, power));
                return;
            }

            var order = u.First;
            if (power > 0 && order != null)
            {
                if (order.Kind == ActionKind.Assist && (u.Def.Builder || u.Def.Factory != Branch.None))
                {
                    industryAssistants.Add(u);
                    return;
                }
                if (u.Def.Builder)
                {
                    job = IndustryWorkerOrder(u, order);
                    if (job != null)
                    {
                        IndustryAssign(job, u, power);
                        return;
                    }
                }
            }
            if (u.Queue.Count > 0)
                IndustryQueue(u, power);
            else if (u.Role == Role.Station && order == null)
                industryAssistants.Add(u);
        }

        internal float IndustryBuildPower(Unit u)
        {
            float power = u.Def.Power;
            if (u.Has(Enhancement.Engineering))
                power *= CurrentBalance ? 4.2f : 1.75f;
            if (u.Has(Enhancement.Industry))
                power *= CurrentBalance && !u.Def.Deputy ? 10 : 2.4f;
            return power;
        }

        float IndustryRefitPower(Unit u)
        {
            return Mathf.Max(8 + 2 * u.Def.Tier, IndustryBuildPower(u));
        }

        IndustryJob IndustryNewJob(IndustryTask kind, Unit site, Spec product, int owner, float work, float mass, float energy)
        {
            if (industryJobCount == industryJobs.Count)
                industryJobs.Add(new IndustryJob());
            var job = industryJobs[industryJobCount++];
            job.Kind = kind;
            job.Site = site;
            job.Product = product;
            job.Owner = owner;
            job.Work = Mathf.Max(.01f, work);
            job.Mass = Mathf.Max(0, mass);
            job.Energy = Mathf.Max(0, energy);
            job.Power = job.Amount = 0;
            return job;
        }

        void IndustryAssign(IndustryJob job, Unit worker, float power)
        {
            job.Power += power;
            job.Workers.Add(worker);
            industryByActor[worker.Id] = job;
        }

        IndustryJob IndustryWorkerOrder(Unit u, Order order)
        {
            if (order.Kind == ActionKind.Build)
                return IndustryBuild(u, order);
            if (order.Kind != ActionKind.Repair && order.Kind != ActionKind.Reclaim
                && order.Kind != ActionKind.AreaReclaim && order.Kind != ActionKind.Capture)
                return null;
            var target = Get(order.Target);
            if (target == null)
            {
                if (order.Kind == ActionKind.AreaReclaim)
                    order.Target = 0;
                else
                    IndustryPop(u);
                return null;
            }
            if (order is IndustryClearance clearance && (u.Orders.Count < 2 || u.Orders[1] != clearance.Build
                || !Specs.TryGetValue(clearance.Build.Text, out var plan)
                || !IndustryOverlap(plan, clearance.Build.Pos, target)))
            {
                IndustryPop(u);
                return null;
            }
            if (target.Ruin?.ImpactTick > Tick || !IndustryReach(u, target))
                return null;
            bool allied = target.Owner >= 0 && Allies(u.Owner, target.Owner);
            if (order.Kind == ActionKind.Repair && allied)
            {
                if (target.Progress < 1)
                    return target.Paused || target.Off ? null : IndustryFoundation(target);
                if (target.HP < target.MaxHP - .01f)
                {
                    if (!industryRepairs.TryGetValue(target.Id, out var repair))
                    {
                        repair = IndustryNewJob(IndustryTask.Repair, target, target.Def, target.Owner,
                            Simulation67 ? target.Def.Work : target.Def.ServiceWork * .6f,
                            target.Def.Mass * (Simulation67 ? .75f : .6f), target.Def.Energy * (Simulation67 ? .75f : .4f));
                        industryRepairs.Add(target.Id, repair);
                    }
                    return repair;
                }
            }
            if ((order.Kind == ActionKind.Reclaim || order.Kind == ActionKind.AreaReclaim)
                && target.Role != Role.Commander && target.Carrier == 0 && target.Cargo.Count == 0)
                return IndustryNewJob(IndustryTask.Reclaim, target, target.Def, u.Owner,
                    Simulation67 ? ReclaimWork(target) :
                    target.Def.Debris ? Mathf.Max(15, target.Salvage * 1.2f + target.SalvageEnergy * .08f)
                        : Mathf.Max(100, target.Def.ServiceWork * 2), 0, 0);
            if (order.Kind == ActionKind.Capture && !allied && target.Ready
                && !target.Def.Debris && target.Role != Role.Commander && target.Cargo.Count == 0)
            {
                if (!industryCaptures.TryGetValue(target.Id, out var capture))
                {
                    int claim = industryClaimants.TryGetValue(target.Id, out int prior)
                        && !Players[prior].Out ? prior : u.Owner;
                    capture = IndustryNewJob(IndustryTask.Capture, target, target.Def, claim,
                        Mathf.Max(120, target.Def.ServiceWork * .9f + target.MaxHP * .25f), 0, 0);
                    industryCaptures.Add(target.Id, capture);
                }
                return capture;
            }
            if (order.Kind == ActionKind.AreaReclaim)
                order.Target = 0;
            else
                IndustryPop(u);
            return null;
        }

        IndustryJob IndustryBuild(Unit u, Order order)
        {
            if (order.Target != 0)
            {
                var current = Get(order.Target);
                if (current == null || current.Progress >= 1 || current.Owner < 0 || !Allies(u.Owner, current.Owner))
                {
                    IndustryPop(u);
                    return null;
                }
                return !current.Paused && !current.Off && IndustryReach(u, current)
                    ? IndustryFoundation(current) : null;
            }
            if (string.IsNullOrEmpty(order.Text) || !Specs.TryGetValue(order.Text, out var d) || !CanMake(u, d))
            {
                IndustryPop(u);
                return null;
            }
            order.Pos = Snap(d, order.Pos);
            if (!IndustryReach(u, order.Pos, d.Radius))
                return null;
            foreach (var other in Near(order.Pos, .255f))
            {
                if (other.Def == d && other.Owner >= 0 && Allies(u.Owner, other.Owner))
                {
                    if (other.Progress >= 1)
                    {
                        IndustryPop(u);
                        return null;
                    }
                    order.Target = other.Id;
                    return other.Paused || other.Off ? null : IndustryFoundation(other);
                }
            }
            if (Players[u.Owner].Count >= Config.Cap || !CanPlace(d, order.Pos))
                return null;
            if (d.Building && IndustryFoundationDebris(d, order.Pos) is Unit debris)
            {
                u.Orders.Insert(0, new IndustryClearance(order)
                {
                    Kind = ActionKind.Reclaim, Target = debris.Id, Pos = debris.Pos, Origin = u.Pos, Started = Tick, Stamp = NextOrderStamp()
                });
                return null;
            }
            var site = Add(d, u.Owner, order.Pos, 0);
            order.Target = site.Id;
            return IndustryFoundation(site);
        }

        Unit IndustryFoundationDebris(Spec d, Vector2 p)
        {
            foreach (var other in Units)
                if (!other.Dead && other.Carrier == 0 && (other.Role == Role.Tree || other.Role == Role.Wreck)
                    && IndustryOverlap(d, p, other))
                    return other;
            return null;
        }

        IndustryJob IndustryFoundation(Unit target)
        {
            if (industryFoundations.TryGetValue(target.Id, out var job))
                return job;
            var d = target.Def;
            job = IndustryNewJob(IndustryTask.Foundation, target, d, target.Owner, d.Work, d.Mass, d.Energy);
            industryFoundations.Add(target.Id, job);
            return job;
        }

        void IndustryAssist(Unit u)
        {
            if (u.Def.Id == "1.cell") return;
            var first = u.First;
            if (first == null)
            {
                IndustryAutoStation(u);
                return;
            }

            industryAssistPath.Clear();
            industryAssistPath.Add(u.Id);
            Unit worker = u;
            for (var order = first; order != null && order.Kind == ActionKind.Assist;)
            {
                var target = Get(order.Target);
                if (target == null || target.Owner < 0 || target.Carrier != 0 || target.Paused || target.Off
                    || !Allies(worker.Owner, target.Owner) || !IndustryReach(worker, target)
                    || !industryAssistPath.Add(target.Id))
                    return;
                if (target.Progress < 1)
                {
                    IndustryAssign(IndustryFoundation(target), u, IndustryBuildPower(u));
                    return;
                }
                if (industryByActor.TryGetValue(target.Id, out var job))
                {
                    if (job.Kind != IndustryTask.Capture)
                        IndustryAssign(job, u, IndustryBuildPower(u));
                    return;
                }
                worker = target;
                order = target.First;
            }
        }

        internal Unit AssignedWorkSite(Unit worker)
        {
            if (!industryByActor.TryGetValue(worker.Id, out var job)) return null;
            return job.Site == worker || job.Site.Dead ? null : job.Site;
        }

        internal Unit AutomaticStationTarget(Unit station) =>
            station.Role == Role.Station && station.First == null && station.Powered && !station.Paused
                ? AssignedWorkSite(station) : null;

        void IndustryAutoStation(Unit station)
        {
            foreach (var target in Near(station.Pos, station.Def.Reach + 12))
            {
                if (target.Id == station.Id || target.Owner != station.Owner || target.Paused
                    || target.Off || !IndustryReach(station, target))
                    continue;
                IndustryJob job;
                if (target.Progress < 1)
                    job = IndustryFoundation(target);
                else if (!industryByActor.TryGetValue(target.Id, out job))
                    continue;
                if (job.Kind != IndustryTask.Capture)
                {
                    IndustryAssign(job, station, IndustryBuildPower(station));
                    return;
                }
            }
        }

        void IndustryQueue(Unit u, float power)
        {
            if (u.Def.Factory == Branch.Air && u.Layer == Layer.Sub)
                return;
            string id = u.Queue[0];
            if (id == IndustryAmmo)
            {
                int capacity = AmmoCapacity(u);
                if (capacity <= 0)
                {
                    IndustryShiftProduction(u, false);
                    return;
                }
                if (u.Ammo >= capacity)
                    return;
                IndustryAmmoPrice(u, out float work, out float mass, out float energy);
                var ammo = IndustryNewJob(IndustryTask.Ammunition, u, u.Def, u.Owner, work, mass, energy);
                IndustryAssign(ammo, u, power > 0 ? power : 12);
                return;
            }
            if (!Specs.TryGetValue(id, out var d) || !Allowed(d)
                || !d.ProducedBy(u.Def) || d.Faction != u.Def.Faction || d.Tier > u.Def.Tier)
            {
                IndustryShiftProduction(u, false);
                return;
            }
            // Clear the shared runway before switching between flight and ground operations.
            if (u.Def.Factory == Branch.Air && RampInUse(u))
            {
                bool departingOnRamp = u.RampUnitId != 0;
                if (departingOnRamp != d.SharedEngineer) return;
            }
            if (!u.Def.Building && (u.Layer == Layer.Sub ||
                u.Def.Factory != Branch.Air && (u.Velocity.sqrMagnitude > .01f ||
                u.Def.Id == "0.breakwater4" && Map.Height(u.Pos) < 0))) return;
            if (Players[u.Owner].Count >= Config.Cap || !CanMake(u, d))
                return;
            if (u.Def.Id == "1.cell" && !u.CellOperational) return;
            var train = IndustryNewJob(IndustryTask.Train, u, d, u.Owner, d.Work, d.Mass, d.Energy);
            IndustryAssign(train, u, Mathf.Max(1, power));
        }

        internal void IndustryAmmoPrice(Unit u, out float work, out float mass, out float energy)
        {
            if (CurrentBalance)
            {
                (work, mass, energy) = u.Role switch
                {
                    Role.Commander => (700, 250, 3600),
                    Role.Silo => (450000, 12000, 1500000),
                    Role.MissileSub => (324000, 12000, 1500000),
                    Role.AntiNuke => (259200, 3600, 360000),
                    _ => (2400, 250, 3600)
                };
                return;
            }
            work = 420;
            mass = 130;
            energy = 1650;
            foreach (var gun in u.Def.Guns)
            {
                if (gun.Kind == ShotKind.Nuke)
                {
                    work = 1450;
                    mass = 680;
                    energy = 12000;
                    return;
                }
                if (gun.Kind == ShotKind.AntiNuke)
                {
                    work = 970;
                    mass = 430;
                    energy = 7200;
                }
            }
        }

        void IndustryBudget()
        {
            if (industryMassBudget == null || industryMassBudget.Length != Players.Length)
            {
                industryMassBudget = new float[Players.Length];
                industryEnergyBudget = new float[Players.Length];
                industryFraction = new float[Players.Length];
            }
            System.Array.Clear(industryMassBudget, 0, Players.Length);
            System.Array.Clear(industryEnergyBudget, 0, Players.Length);
            for (int i = 0; i < industryJobCount; i++)
            {
                var job = industryJobs[i];
                if (job.Site.Dead || job.Kind == IndustryTask.Reclaim || job.Kind == IndustryTask.Capture)
                    continue;
                float remaining = 1 - IndustryProgress(job);
                job.Amount = Mathf.Clamp(job.Power * Dt / job.Work, 0, Mathf.Max(0, remaining));
                job.Mass *= 1 - job.Site.DiscountMass;
                job.Energy *= 1 - job.Site.DiscountEnergy;
                industryMassBudget[job.Owner] += job.Mass * job.Amount;
                industryEnergyBudget[job.Owner] += job.Energy * job.Amount;
            }
            foreach (var p in Players)
            {
                float mass = industryMassBudget[p.Id], energy = industryEnergyBudget[p.Id];
                industryFraction[p.Id] = Mathf.Clamp01(Mathf.Min(
                    mass > 0 ? p.Mass / mass : 1, energy > 0 ? p.Energy / energy : 1));
                p.MassDemand += mass / Dt;
                p.EnergyDemand += energy / Dt;
            }
        }

        static float IndustryProgress(IndustryJob job)
        {
            if (job.Kind == IndustryTask.Foundation)
                return job.Site.Progress;
            if (job.Kind == IndustryTask.Repair)
                return job.Site.HP / Mathf.Max(1, job.Site.MaxHP);
            return job.Site.Project;
        }

        void IndustryAdvance(IndustryJob job, float fraction)
        {
            var u = job.Site;
            float before = IndustryProgress(job);
            float step = job.Amount * fraction;
            IndustryPay(Players[job.Owner], job.Mass * step, job.Energy * step);
            IndustryReportPower(job, step * job.Work / Dt);
            float after = before + step;
            bool complete = after >= .999999f;
            if (complete)
                after = 1;
            switch (job.Kind)
            {
                case IndustryTask.Foundation:
                    u.Progress = after;
                    u.HP = Mathf.Min(u.MaxHP, u.HP + u.MaxHP * step);
                    if (complete)
                        IndustryCompleteFoundation(job);
                    return;
                case IndustryTask.Repair:
                    u.HP = u.MaxHP * after;
                    if (complete)
                        IndustryCompleteOrders(job, ActionKind.Repair);
                    return;
            }
            u.Project = after;
            if (!complete)
                return;
            switch (job.Kind)
            {
                case IndustryTask.Train:
                    if (Players[u.Owner].Count < Config.Cap && IndustryProduce(u, job.Product) is Unit product)
                    {
                        IndustryRally(u, product);
                        IndustryShiftProduction(u, u.Repeat);
                        IndustryBuilt(u, product);
                    }
                    break;
                case IndustryTask.Ammunition:
                    u.Ammo = Mathf.Min(AmmoCapacity(u), u.Ammo + 1);
                    IndustryShiftProduction(u, u.Repeat);
                    break;
                case IndustryTask.Upgrade:
                    if (!IndustryUpgradeRoom(u, job.Product))
                        break;
                    Refit(u, job.Product);
                    u.Upgrade = "";
                    IndustryResumeProduction(u);
                    IndustryBuilt(u, u);
                    break;
                case IndustryTask.Enhance:
                    var enhancement = u.Enhancing;
                    if (u.Def.StagedEngineering && enhancement == Enhancement.Industry)
                    {
                        u.Enhancements.Remove(Enhancement.Engineering);
                        Mods.EnhancementApplied(this, u, Enhancement.Engineering, false);
                    }
                    u.Enhancements.Add(enhancement);
                    Mods.EnhancementApplied(this, u, enhancement, true);
                    if (CurrentBalance && enhancement == Enhancement.Shield && !u.Def.Deputy)
                        u.Shield = ShieldCapacity(u);
                    u.Enhancing = Enhancement.None;
                    IndustryResumeProduction(u);
                    Fx("build", new Vector3(u.Pos.x, u.Y, u.Pos.y), u.Def.Radius, u.Owner);
                    Notify(u.Owner, UpgradeName(u.Def, enhancement) + " installed", u.Pos);
                    break;
            }
        }

        void IndustryReportPower(IndustryJob job, float total)
        {
            if (job.Power <= 0)
                return;
            float fraction = total / job.Power;
            foreach (var worker in job.Workers)
            {
                float power = IndustryBuildPower(worker);
                if (worker == job.Site)
                {
                    if (job.Kind == IndustryTask.Upgrade)
                        power = IndustryRefitPower(worker);
                    else if (power <= 0)
                        power = job.Kind == IndustryTask.Ammunition ? 12 : 1;
                }
                worker.Power = power * fraction;
            }
        }

        void IndustryCompleteFoundation(IndustryJob job)
        {
            IndustryBuilt(job.Workers.Count > 0 ? job.Workers[0] : job.Site, job.Site);
            IndustryCompleteOrders(job, ActionKind.Build);
            IndustryCompleteOrders(job, ActionKind.Repair);
        }

        void IndustryBuilt(Unit builder, Unit product)
        {
            Players[product.Owner].Built++;
            Fx("build", new Vector3(product.Pos.x, product.Y, product.Pos.y), product.Def.Radius, builder.Owner);
        }

        static void IndustryCompleteOrders(IndustryJob job, ActionKind kind)
        {
            foreach (var u in job.Workers)
                if (u.First != null && u.First.Kind == kind && u.First.Target == job.Site.Id)
                    IndustryPop(u);
        }

        static float ReclaimWork(Unit target)
        {
            if (!target.Def.Debris)
                return .1f * Mathf.Max(target.Def.Mass, target.Def.Energy);
            // Salvage falls during reclamation. Base the work on the original amount.
            if (target.ReclaimWork <= 0)
                target.ReclaimWork = .1f * Mathf.Max(target.Salvage, target.SalvageEnergy)
                    * (target.Ruin?.Def.ReclaimTime ?? 1) * target.MaxHP / Mathf.Max(.01f, target.HP);
            return target.ReclaimWork;
        }

        void IndustryReclaim(IndustryJob job)
        {
            var target = job.Site;
            if (target.Dead)
                return;
            float hp = Mathf.Min(target.HP, target.MaxHP * (job.Power * Dt / job.Work));
            float fraction = hp / Mathf.Max(.01f, target.HP);
            float mass, energy;
            if (target.Def.Debris)
            {
                IndustryTakeSalvage(target, fraction, out mass, out energy);
            }
            else
            {
                float construction = Mathf.Min(1, target.Progress);
                float reclaimed = Mathf.Min(construction, hp / Mathf.Max(1, target.MaxHP));
                mass = target.Def.Mass * (Simulation67 ? (target.Ready ? 0 : 1) : .45f) * reclaimed;
                energy = target.Def.Energy * (Simulation67 ? (target.Ready ? 0 : 1) : .15f) * reclaimed;
                if (Simulation67 && !target.Ready) target.Progress = Mathf.Max(0, target.Progress - reclaimed);
            }
            target.HP -= hp;
            var p = Players[job.Owner];
            IndustryCredit(p, mass, energy);
            p.Reclaimed += mass;
            IndustryReportPower(job, job.Power * Mathf.Clamp01(hp / Mathf.Max(.01f, target.MaxHP * job.Power * Dt / job.Work)));
            if (target.HP > .01f)
                return;
            if (Simulation67 && target.Ready && !target.Def.Debris) Kill(target);
            else Remove(target);
            IndustryCompleteOrders(job, ActionKind.Reclaim);
            foreach (var u in job.Workers)
                if (u.First != null && u.First.Kind == ActionKind.AreaReclaim && u.First.Target == target.Id)
                    u.First.Target = 0;
        }

        static void IndustryTakeSalvage(Unit wreck, float fraction, out float mass, out float energy)
        {
            mass = wreck.Salvage * fraction;
            energy = wreck.SalvageEnergy * fraction;
            wreck.Salvage -= mass;
            wreck.SalvageEnergy -= energy;
        }

        void IndustryCapture(IndustryJob job)
        {
            var target = job.Site;
            System.Array.Clear(industryCapturePower, 0, industryCapturePower.Length);
            foreach (var worker in job.Workers)
            {
                if (worker.First?.Kind != ActionKind.Capture || worker.First.Target != target.Id)
                    continue;
                float power = IndustryBuildPower(worker);
                worker.Power = power;
                int team = Players[worker.Owner].Seat.Team;
                if (industryCapturePower[team] == 0)
                    industryCaptureLeader[team] = worker.Owner;
                industryCapturePower[team] += power;
            }
            int claimant = Players[job.Owner].Seat.Team;
            float claim = industryCapturePower[claimant], resistance = 0;
            int rival = -1;
            for (int team = 0; team < industryCapturePower.Length; team++)
                if (team != claimant && industryCapturePower[team] > resistance)
                {
                    rival = team;
                    resistance = industryCapturePower[team];
                }
            target.Capture += (claim - resistance) * Dt / job.Work;
            if (target.Capture <= 0 && rival >= 0)
            {
                target.Capture = -target.Capture;
                job.Owner = industryCaptureLeader[rival];
            }
            industryClaimants[target.Id] = job.Owner;
            if (target.Capture < 1)
                return;
            target.Project = 0;
            target.Upgrade = "";
            target.Enhancing = Enhancement.None;
            target.Queue.Clear();
            industrySuspended.Remove(target.Id);
            industryClaimants.Remove(target.Id);
            Transfer(target, job.Owner);
            target.OriginalOwner = job.Owner;
            Notify(job.Owner, target.Def.Name + " captured", target.Pos);
            IndustryCompleteOrders(job, ActionKind.Capture);
        }

        void IndustryCaptureDecay(int count)
        {
            for (int i = 0; i < count; i++)
            {
                var u = Units[i];
                if (u.Capture <= 0 || industryCaptures.ContainsKey(u.Id))
                    continue;
                u.Capture = Mathf.Max(0, u.Capture - .08f * Dt);
                if (u.Capture == 0)
                    industryClaimants.Remove(u.Id);
            }
            if (Tick % 40 != 0)
                return;
            industryForget.Clear();
            foreach (var entry in industryClaimants)
                if (Get(entry.Key) == null)
                    industryForget.Add(entry.Key);
            foreach (int id in industryForget)
                industryClaimants.Remove(id);

            industryForget.Clear();
            foreach (var entry in industrySuspended)
                if (Get(entry.Key) == null)
                    industryForget.Add(entry.Key);
            foreach (int id in industryForget)
                industrySuspended.Remove(id);
        }

        bool IndustryExit(Unit factory, Spec d, out Vector2 position)
        {
            Vector2 direction = factory.Rally.Count > 0 ? factory.Rally[0].Pos - factory.Pos : Vector2.zero;
            float bearing = direction.sqrMagnitude > 1 ? Mathf.Atan2(direction.x, direction.y) : factory.Facing * Mathf.Deg2Rad;
            float distance = factory.Def.Radius + d.Radius + 1.1f;
            for (int ring = 0; ring < 2; ring++)
            {
                for (int i = 0; i < 12; i++)
                {
                    float angle = bearing + (i % 2 == 0 ? -i : i + 1) * Mathf.PI / 12;
                    Vector2 candidate = factory.Pos + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * distance;
                    if (!Map.Pass(candidate, d.Layer, d.Radius))
                        continue;
                    bool blocked = false;
                    foreach (var other in Units)
                    {
                        if (other.Dead || other.Carrier != 0 || other.Role == Role.Tree || other.Role == Role.Wreck
                            || !IndustryOverlap(d, candidate, other))
                            continue;
                        blocked = true;
                        break;
                    }
                    if (!blocked)
                    {
                        position = candidate;
                        return true;
                    }
                }
                distance += Mathf.Max(2, d.Radius * .7f);
            }
            position = default;
            return false;
        }

        void IndustryRally(Unit factory, Unit product)
        {
            foreach (var order in factory.Rally)
            {
                var next = order.Copy();
                next.Origin = product.Goal;
                next.Started = Tick;
                product.Orders.Add(next);
            }
        }

        static void IndustryShiftProduction(Unit u, bool repeat)
        {
            string id = u.Queue[0];
            u.Queue.RemoveAt(0);
            if (repeat)
                u.Queue.Add(id);
            u.Project = 0;
        }

        void IndustrySuspendProduction(Unit u)
        {
            if (u.Queue.Count > 0 && u.Project > 0)
                industrySuspended[u.Id] = u.Project;
            u.Project = 0;
        }

        void IndustryResumeProduction(Unit u)
        {
            u.Project = industrySuspended.TryGetValue(u.Id, out float previous) ? previous : 0;
            industrySuspended.Remove(u.Id);
        }

        static bool IndustryReach(Unit worker, Unit target)
        {
            return IndustryReach(worker, target.Pos, target.Def.Radius);
        }

        static bool IndustryReach(Unit worker, Vector2 pos, float radius)
        {
            float reach = worker.Def.Reach + radius + .1f;
            return (pos - worker.Pos).sqrMagnitude <= reach * reach;
        }

        static void IndustryPop(Unit u)
        {
            if (u.Orders.Count > 0)
                u.Orders.RemoveAt(0);
            u.Route.Clear();
            u.NextPath = 0;
        }
    }
}
