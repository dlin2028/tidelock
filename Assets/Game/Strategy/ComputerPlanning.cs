using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public partial class World
    {
        sealed class EconomyPlan
        {
            public readonly List<Unit> Buildings=new List<Unit>();
            public readonly HashSet<int> Claimed=new HashSet<int>();
            public readonly List<(Vector2 point,Spec spec)> Sites=new List<(Vector2,Spec)>();
            public float Mass, Energy, Drain, PendingPower, MassRoom, EnergyRoom, Production, AirPower;
            float massReserve, energyReserve;
            public int Extracting, PowerProjects, Paths, BusyFactories, NextShore;
            public bool LandRoute, Surveyed, UpgradingMass;
            public bool Spare => MassRoom>4 && EnergyRoom>35;
            public bool AirPowerReady => Energy-Drain>=80;

            public void Reset(Player player,bool adaptive)
            {
                Buildings.Clear();
                Claimed.Clear();
                Sites.Clear();
                Mass=Energy=Drain=PendingPower=Production=AirPower=0;
                MassRoom=(player.Mass-45)/12-player.MassDemand;
                EnergyRoom=(player.Energy-320)/12-player.EnergyDemand;
                massReserve=adaptive ? Mathf.Max(0,player.Mass-45) : 0;
                energyReserve=adaptive ? Mathf.Max(0,player.Energy-320) : 0;
                Extracting=PowerProjects=BusyFactories=0;
                UpgradingMass=false;
                Paths=8;
            }

            public void Pending(Spec product,float income)
            {
                if (product.Role==Role.Extractor) Extracting++;
                if (product.EnergyIn>0)
                {
                    PendingPower+=product.EnergyIn*income;
                    PowerProjects++;
                }
                Drain+=product.Drain+Mathf.Max(0,-product.EnergyIn);
            }

            public bool Overlaps(World world,Vector2 point,Spec spec)
            {
                foreach (var site in Sites)
                {
                    var delta=point-site.point;
                    float width=world.SiteSpacing(site.spec,spec)-.08f;
                    if (Mathf.Abs(delta.x)<width && Mathf.Abs(delta.y)<width) return true;
                }
                return false;
            }

            public bool Affordable(Spec product,float power)
            {
                float rate=Rate(product.Work,power);
                return CanSpend(product.Mass,product.Energy,rate,0);
            }

            static float Rate(float work,float power) => 1/Mathf.Max(12,work/Mathf.Max(1,power));

            bool CanSpend(float mass,float energy,float rate,float upkeep)
            {
                // Spread reserves over longer orders. A full energy store can
                // hide a shortfall for a few seconds of a 100-second bomber.
                float excess=1f/12-Mathf.Max(rate,1f/45);
                return MassRoom>=mass*rate+massReserve*excess && EnergyRoom>=energy*rate+energyReserve*excess+upkeep;
            }

            public bool Fund(float mass,float energy,float work,float power,bool essential=false,float upkeep=0)
            {
                float rate=Rate(work,power);
                if (!essential && !CanSpend(mass,energy,rate,upkeep)) return false;
                MassRoom-=mass*rate;
                EnergyRoom-=energy*rate+upkeep;
                return true;
            }

            public void Reserve(Spec spec,float power) => Fund(spec.Mass,spec.Energy,spec.Work,power,true);
        }

        void StrategyObserveProject(EconomyPlan plan,Unit unit)
        {
            if (unit.Def.Building) plan.Buildings.Add(unit);
            if (!unit.Ready)
            {
                plan.Pending(unit.Def,Config.Income);
                return;
            }
            if (!unit.Off)
            {
                if (unit.Active || unit.Role==Role.Commander) plan.Mass+=IndustryMassYield(unit);
                plan.Energy+=IndustryEnergyYield(unit);
                plan.Drain+=IndustryDrain(unit);
            }
            if (unit.Def.Factory!=Branch.None)
            {
                plan.Production+=unit.Def.Power;
                if (unit.Def.Factory==Branch.Air) plan.AirPower+=unit.Def.Power;
                if (unit.Queue.Count>0 && unit.Upgrade.Length==0) plan.BusyFactories++;
            }
            if (unit.Role==Role.Extractor && unit.Upgrade.Length>0) plan.UpgradingMass=true;
            if (!unit.Def.Builder) return;
            foreach (var order in unit.Orders)
            {
                if (order.Target!=0) plan.Claimed.Add(order.Target);
                if (order.Kind!=ActionKind.Build || order.Target!=0 || !Specs.TryGetValue(order.Text,out var spec)) continue;
                plan.Sites.Add((order.Pos,spec));
                plan.Reserve(spec,IndustryBuildPower(unit));
            }
        }

        float strategyLargestRadius;
        bool StrategySiteFree(int owner,Spec spec,Vector2 point)
        {
            if (IndustrySiteIssue(spec,point)!=PlacementIssue.None) return false;
            if (strategyLargestRadius==0)
                foreach (var d in Specs.Values) strategyLargestRadius=Mathf.Max(strategyLargestRadius,SiteRadius(d));
            foreach (var u in Nearby(point,(SiteRadius(spec)+strategyLargestRadius)*1.42f))
                if (u.Role is not (Role.Tree or Role.Wreck) && Seen(owner,u)==Visibility.Visible && IndustryOverlap(spec,point,u))
                    return false;
            return true;
        }

        void StrategyPlanIndustry(Player player,StrategyBrain brain,Vector2 home,Vector2 enemy)
        {
            var plan=brain.Economy;
            if (!plan.Surveyed)
            {
                Map.Path(home,enemy,Layer.Land,1.3f,brain.Path);
                plan.LandRoute=home==enemy || brain.Path.Count>0 && (brain.Path[brain.Path.Count-1]-enemy).sqrMagnitude<28*28;
                plan.Surveyed=true;
            }
            plan.MassRoom+=plan.Mass;
            plan.EnergyRoom+=plan.Energy;
            StrategyBalanceGrid(player,brain);
            float tech=Mathf.Clamp(brain.Tuning?.Tech ?? 1,.3f,3);
            float expand=Mathf.Clamp(brain.Tuning?.Expand ?? 1,.3f,3);
            float defense=Mathf.Clamp(brain.Tuning?.Defense ?? 1,.3f,3);
            float harvest=Mathf.Clamp(brain.Tuning?.Harvest ?? 1,.3f,3);
            Vector2 front=(enemy-home).normalized;
            var commander=Get(player.Commander);
            if (commander!=null && !commander.AutoCharge) StrategySend(commander,ActionKind.AutoCharge);

            bool surplus=!brain.Legacy && plan.Mass>35 && player.Mass>player.MassCap*.6f &&
                player.MassDemand<plan.Mass*.8f;
            if (AdaptiveStrategy && player.Count<Config.Cap)
            {
                StrategyResearch(player,brain,tech);
                // Use the new production lines before spending their budget on
                // more extractors, assistants or lower-tier replacements.
                StrategyFactories(player,brain,advanced:true);
            }
            bool invest=AdaptiveStrategy ? plan.Mass>=13 || player.Mass>800 : !surplus;
            if (invest && !plan.UpgradingMass && Tick>180/tech && plan.Spare &&
                player.Energy>350 && brain.Threat==null) StrategyInvest(brain,home,tech);

            foreach (var worker in brain.Workers)
            {
                if (worker.Launch!=null || worker.Paused || worker.Off || worker.Enhancing!=Enhancement.None) continue;
                if (worker.Def.Deputy && worker.First == null && plan.Spare && brain.Threat == null &&
                    player.Energy > 1700 && player.Mass > 400)
                {
                    Enhancement upgrade = worker.Enhancements.Count switch
                    {
                        0 => Enhancement.Industry,
                        1 => Enhancement.Shield,
                        _ => Enhancement.Range
                    };
                    if (CanEnhance(worker, upgrade) && (!AdaptiveStrategy || StrategyFundEnhancement(worker,upgrade,plan)))
                    {
                        StrategySend(worker, ActionKind.Enhance, value:(int)upgrade);
                        continue;
                    }
                }
                bool leader=worker.Role==Role.Commander;
                bool local=(worker.Pos-home).sqrMagnitude<65*65;
                if (leader && !brain.Legacy && EliteCommander(worker,brain,player,home,enemy)) continue;
                var order=worker.First;
                if (!worker.Def.Building && worker.LastHit>Tick-40 && (!leader || worker.HP<worker.MaxHP*.55f))
                {
                    if (order?.Kind!=ActionKind.Move || Tick-order.Started>25)
                        StrategyWithdraw(worker,brain,home,null,leader ? 19 : 15);
                    continue;
                }
                if (order!=null && order.Kind!=ActionKind.Assist)
                {
                    bool blocked=order.Kind==ActionKind.Build && order.Target==0 && worker.Velocity.sqrMagnitude<.04f;
                    bool idle=order.Kind is ActionKind.Repair or ActionKind.Reclaim && worker.Orders.Count==1 && worker.Power==0;
                    if ((blocked || idle) && Tick-order.Started>95)
                        StrategySend(worker,ActionKind.Stop);
                    continue;
                }
                if (order!=null && (!plan.Spare || Get(order.Target) is not Unit partner ||
                    partner.Ready && partner.Queue.Count==0 && partner.Upgrade.Length==0))
                    StrategySend(worker,ActionKind.Stop);

                if (AdaptiveStrategy && worker.Def.Reinforcement && StrategyFieldEngineer(worker,brain)) continue;
                if (StrategyResume(worker,brain)) continue;
                if (player.Count>=Config.Cap || worker.Def.Building)
                {
                    if (order==null) StrategyMaintain(worker,player,harvest,brain);
                    continue;
                }
                int land=brain.Count(Role.Factory,Branch.Land)-(brain.Total("1.cell")), air=brain.Count(Role.Factory,Branch.Air);
                if (land==0 && local && StrategyBuild(worker,brain,Role.Factory,home-front*13,branch:Branch.Land)) continue;

                float grid=plan.Energy+plan.PendingPower-plan.Drain;
                float demand=Mathf.Max(85,7*plan.Mass+20);
                if (!brain.Legacy)
                    demand=Mathf.Max(110,Mathf.Max(plan.Mass*5.8f,player.EnergyDemand*1.13f));
                // Include the larger aircraft and strategic production loads, even during a stall.
                if (CurrentBalance)
                    demand=Mathf.Max(demand,Mathf.Max(12*plan.Mass,1.15f*player.EnergyDemand-plan.Drain));
                // Combat aircraft draw several times the energy per build power of armor.
                if (AdaptiveStrategy) demand=Mathf.Max(demand,8*plan.Mass+6*plan.AirPower);
                bool crisis=plan.EnergyRoom<0 && player.Energy<600 || grid<45;
                int mines=brain.Count(Role.Extractor);
                if (AdaptiveStrategy && local && mines<3 && grid>=30 && player.Energy>500 &&
                    StrategyDepositOrder(worker,brain,Role.Extractor,DepositKind.Mass,home,55)) continue;
                // The first air factory needs 80 energy/s from a commander and
                // about as much again to run a bomber line after completion.
                bool airOpening=!AdaptiveStrategy || plan.AirPowerReady &&
                    (mines>=3 && plan.Mass>=7 || Tick>1400 && plan.MassRoom>8);
                if (leader && local && air==0 && airOpening && !crisis && mines>=2 && land>0 && player.Mass>320 &&
                    player.Energy>1300 && StrategyBuild(worker,brain,Role.Factory,home+new Vector2(13,-7),branch:Branch.Air)) continue;
                if (!brain.Legacy && leader && local && !crisis && land+air>=2 && plan.Mass>=16 &&
                    brain.Threat==null && EliteEnhance(worker,plan)) continue;
                bool advancedPower=AdaptiveStrategy && ConstructionTier(worker)>=2 &&
                    demand-grid>90 && plan.PowerProjects<2;
                if (local && (plan.PowerProjects==0 || advancedPower) && (crisis || grid<demand && plan.MassRoom>0) &&
                    StrategyPower(worker,brain,home,front,demand-grid,crisis)) continue;

                if (local && brain.Threat!=null && plan.MassRoom>0)
                {
                    Vector2 facing=(brain.Threat.Pos-home).normalized;
                    if (brain.Threat.Layer!=Layer.Air && brain.Count(Role.Turret)<1+2*defense &&
                        StrategyBuild(worker,brain,Role.Turret,home+facing*17)) continue;
                    if (brain.Count(Role.Shield)-brain.Count(Role.Shield,Branch.Land)==0 && grid>125 &&
                        StrategyBuild(worker,brain,Role.Shield,home+facing*6,2)) continue;
                }

                if (!brain.Legacy)
                {
                    if (local && !crisis && worker.Def.Tier>=2 && grid<demand+60 && plan.PowerProjects<2 &&
                        plan.EnergyRoom>50 && StrategyBuild(worker,brain,Role.Generator,home-front*24,2)) continue;
                    if (local && !crisis && worker.Def.Tier>=3 && EliteSiege(worker,brain,home,front)) continue;
                    if (local && !crisis && mines>=3 && EliteCapacity(worker,player,brain,home,front,land,air)) continue;
                    if (order?.Kind==ActionKind.Assist && worker.First!=null) continue;
                    if (local && !crisis && (worker.Def.Tier>=2 || surplus) && EliteAccelerate(worker,brain)) continue;
                    if (!leader && mines>=3 && player.Mass<160 && StrategyMaintain(worker,player,harvest*1.6f,brain)) continue;
                }
                int limit=Mathf.Clamp(Mathf.CeilToInt((6+Tick*.012f)*expand),5,32);
                int parallel=brain.Legacy ? (mines<5 ? 3 : 2) :
                    Mathf.Min(brain.Skill.ExpansionLimit,Mathf.Max(3,brain.Workers.Count/2));
                bool expandWorker=!AdaptiveStrategy || worker.Def.Tier==1 || mines<5 || !local;
                if (expandWorker && (!surplus || !local) && mines<limit && plan.Extracting<parallel && (mines<5 || plan.MassRoom>0) &&
                    (!leader || brain.Count(Role.Engineer)==0 || mines<3) &&
                    StrategyDepositOrder(worker,brain,Role.Extractor,DepositKind.Mass,local ? home : worker.Pos,
                        leader ? 33 : Mathf.Min(Size*.5f,Mathf.Max(42,(60+Tick*.12f)*expand)))) continue;

                if (local && air==0 && airOpening && (mines>=3 || Tick>110 || brain.Tuning?.Focus==Branch.Air) &&
                    plan.MassRoom>6 && plan.EnergyRoom>45 &&
                    StrategyBuild(worker,brain,Role.Factory,home+new Vector2(13,-7),branch:Branch.Air)) continue;
                if (local && brain.EnemyAir>=2/defense && brain.Count(Role.AA)-brain.Count(Role.AA,Branch.Land)<2 &&
                    plan.MassRoom>0 && StrategyBuild(worker,brain,Role.AA,home+front*12)) continue;
                if (worker.Def.Id=="1.engineer1" && land>0 && mines>=3 && plan.Spare &&
                    brain.Total("1.cell")==0 && CanMake(worker,Specs["1.cell"]) &&
                    StrategyOrderBuild(worker,brain,Specs["1.cell"],Snap(Specs["1.cell"],home+front*25))) continue;
                if (local && plan.Spare && StrategyInfrastructure(worker,player,brain,home,enemy,front,tech,grid)) continue;
                if (worker.First!=null) continue;
                if (StrategyMaintain(worker,player,harvest,brain)) continue;

                if (!local && !leader && StrategyOpenGoal(worker,home,20,out var back))
                {
                    StrategySend(worker,ActionKind.Move,back);
                    continue;
                }
                if (plan.Spare && player.Mass>120 && player.Energy>750)
                    StrategyAssist(worker,brain);
            }
        }

        bool StrategyFundEnhancement(Unit worker,Enhancement upgrade,EconomyPlan plan)
        {
            EnhancementCost(worker,upgrade,out var mass,out var energy,out var work);
            return plan.Fund(mass,energy,work,IndustryBuildPower(worker));
        }

        void StrategyBalanceGrid(Player player,StrategyBrain brain)
        {
            var plan=brain.Economy;
            foreach (var fab in plan.Buildings)
            {
                if (fab.Role!=Role.Fabricator || !fab.Ready) continue;
                float drain=IndustryDrain(fab);
                if (!fab.Off && (plan.EnergyRoom<0 && player.Energy<player.EnergyCap*.28f || plan.Energy<plan.Drain))
                {
                    StrategySend(fab,ActionKind.Toggle);
                    plan.Drain-=drain;
                    plan.EnergyRoom+=drain;
                    plan.MassRoom-=IndustryMassYield(fab);
                }
                else if (fab.Off && player.Energy>player.EnergyCap*.62f && plan.EnergyRoom>drain+65 &&
                    plan.Energy-plan.Drain>drain+7*plan.Mass+50)
                {
                    StrategySend(fab,ActionKind.Toggle);
                    plan.Drain+=drain;
                    plan.EnergyRoom-=drain;
                }
            }
        }

        bool StrategyResume(Unit worker,StrategyBrain brain)
        {
            var plan=brain.Economy;
            foreach (var site in plan.Buildings)
            {
                if (site.Ready || site.Paused || site.Off || plan.Claimed.Contains(site.Id) ||
                    (site.Pos-worker.Pos).sqrMagnitude>54*54 || StrategyUnsafe(brain,site.Pos)) continue;
                if (!plan.Spare && site.Role is not (Role.Hydro or Role.Generator or Role.Extractor or Role.Factory)) continue;
                if (!StrategyReachable(worker,brain,site.Pos,site.Def.Radius)) continue;
                plan.Claimed.Add(site.Id);
                StrategySend(worker,ActionKind.Repair,site.Pos,site.Id);
                return true;
            }
            return false;
        }

        bool StrategyPower(Unit worker,StrategyBrain brain,Vector2 home,Vector2 front,float deficit,bool crisis)
        {
            if (CurrentBalance)
            {
                // A worker can start a generator on a stalled grid. Waiting for spare
                // power here leaves an advanced base permanently short of energy.
                if (deficit>500 && StrategyBuild(worker,brain,Role.Generator,home-front*27,3)) return true;
                if (deficit>90 && StrategyBuild(worker,brain,Role.Generator,home-front*24,2)) return true;
                if (AdaptiveStrategy && brain.Economy.PowerProjects>0) return false;
            }
            // A basic engineer spends 80 seconds on a hydro plant. Keep building
            // short generators until the grid can carry the first air factory.
            if (!crisis && (!AdaptiveStrategy || brain.Economy.AirPowerReady) &&
                StrategyDepositOrder(worker,brain,Role.Hydro,DepositKind.Hydro,home,56)) return true;
            if (deficit>90 && brain.Economy.MassRoom>8 && !crisis &&
                StrategyBuild(worker,brain,Role.Generator,home-front*24,2)) return true;
            return StrategyAdjacentPower(worker,brain,1) || StrategyBuild(worker,brain,Role.Generator,home-front*15);
        }

        bool StrategyInfrastructure(Unit worker,Player player,StrategyBrain brain,Vector2 home,Vector2 enemy,
            Vector2 front,float tech,float grid)
        {
            var plan=brain.Economy;
            if (brain.Count(Role.Radar)==0 && StrategyBuild(worker,brain,Role.Radar,home+front*16)) return true;
            if (brain.Count(Role.Factory,Branch.Air)>0 && brain.Count(Role.Staging)==0 && brain.Air>=2 &&
                StrategyBuild(worker,brain,Role.Staging,home+new Vector2(18,8))) return true;
            if (brain.Coastal && Tick>=plan.NextShore && worker.Role==Role.Engineer && player.Mass>130)
            {
                if (brain.Count(Role.Factory,Branch.Naval)==0 && (!plan.LandRoute ||
                    brain.Tuning?.Focus==Branch.Naval || brain.EnemySea>0 || plan.Mass>26))
                {
                    plan.NextShore=Tick+120;
                    if (StrategyShipyard(worker,brain,home,enemy)) return true;
                }
                else if (brain.Sea>0 && brain.Count(Role.Sonar)==0)
                {
                    plan.NextShore=Tick+120;
                    if (StrategyNearShore(worker,brain,Role.Sonar,home,enemy)) return true;
                }
            }
            if (worker.Role==Role.Commander && brain.Threat==null && Tick>260/tech && plan.Mass>=13)
            {
                var upgrade=CanEnhance(worker,Enhancement.Resource) ? Enhancement.Resource :
                    StrategyEnhancement(worker,worker.Def.Faction);
                if (upgrade!=Enhancement.None)
                {
                    EnhancementCost(worker,upgrade,out var mass,out var energy,out var work);
                    if (plan.Fund(mass,energy,work,IndustryBuildPower(worker)))
                    {
                        StrategySend(worker,ActionKind.Enhance,value:(int)upgrade);
                        return true;
                    }
                }
            }
            // A starter stockpile can look full even while the grid is short.
            // Save the build power for generators before adding storage or lines.
            if (ReplayVersion>=Tape.UnifiedStrategyVersion && !plan.AirPowerReady && brain.Count(Role.Factory,Branch.Air)==0)
                return false;
            if (brain.Count(Role.MassStorage)<Mathf.Min(8,1+(int)(plan.Mass/16)) &&
                (player.Mass>player.MassCap*.75f || plan.Mass>=24) && StrategyStore(worker,brain,true)) return true;
            if (brain.Count(Role.EnergyStorage)<2 && player.Energy>player.EnergyCap*.78f && StrategyStore(worker,brain,false)) return true;
            if (plan.MassRoom<(CurrentBalance ? 5 : 10) || plan.EnergyRoom<75 || player.Mass<135) return false;
            // A basic tank line spends about 3.7 mass/s at 20 build power.
            if (plan.Production<plan.Mass*(CurrentBalance ? 3.5f : 1.15f) && brain.Count(Role.Factory)<8 &&
                brain.Count(Role.Factory)==brain.Factories.Count)
            {
                Branch branch=brain.Tuning?.Focus ?? Branch.None;
                if (branch==Branch.None || branch==Branch.Naval && !brain.Coastal)
                    branch=!plan.LandRoute || brain.EnemyAir>brain.Air ? Branch.Air : Branch.Land;
                if (branch==Branch.Naval && worker.Role==Role.Engineer && Tick>=plan.NextShore)
                {
                    plan.NextShore=Tick+120;
                    if (StrategyShipyard(worker,brain,home,enemy)) return true;
                }
                else if (branch!=Branch.Naval && StrategyBuild(worker,brain,Role.Factory,home-front*21,branch:branch)) return true;
            }
            var fab=StrategySpec(worker.Def.Faction,Role.Fabricator,2);
            if (fab!=null && grid>7*plan.Mass+fab.Drain+55 && brain.Count(Role.Fabricator)<3 &&
                player.Energy>player.EnergyCap*.62f && StrategyBuild(worker,brain,Role.Fabricator,home-front*14,2)) return true;
            if (plan.Mass<30 || plan.EnergyRoom<130) return false;
            if (brain.Count(Role.Station)==0 && StrategyBuild(worker,brain,Role.Station,home-front*7,2)) return true;
            if (Tick>650 && brain.Count(Role.Missile)==0 && StrategyBuild(worker,brain,Role.Missile,home+front*13,2)) return true;
            if (Tick>1050 && brain.Count(Role.AntiNuke)==0 && StrategyBuild(worker,brain,Role.AntiNuke,home-front*12,3)) return true;
            return Tick>940/tech && player.Mass>300 && StrategyAdvancedConstruction(worker,brain,home,front,tech);
        }

        bool StrategyStore(Unit worker,StrategyBrain brain,bool mass)
        {
            Spec storage=StrategySpec(worker.Def.Faction,mass ? Role.MassStorage : Role.EnergyStorage);
            if (!CanMake(worker,storage)) return false;
            float best=0;
            Vector2 point=default;
            foreach (var source in brain.Economy.Buildings)
            {
                if (!source.Ready || (mass ? source.Role!=Role.Extractor : source.Role is not (Role.Generator or Role.Hydro))) continue;
                float distance=(source.Pos-worker.Pos).sqrMagnitude;
                if (distance>45*45) continue;
                float value=(mass ? source.Def.MassIn : source.Def.EnergyIn)/source.Def.Radius/(1+distance*.0004f);
                if (value<=best) continue;
                for (int i=0;i<4;i++)
                {
                    Vector2 edge=Snap(storage,source.Pos+StrategyPolar(i*90,SiteSpacing(source.Def,storage)));
                    if (brain.Economy.Overlaps(this,edge,storage) || !StrategySiteFree(worker.Owner,storage,edge)) continue;
                    point=edge;
                    best=value;
                    break;
                }
            }
            return best>0 && StrategyOrderBuild(worker,brain,storage,point);
        }

        void StrategyAssist(Unit worker,StrategyBrain brain)
        {
            var plan=brain.Economy;
            Unit best=null;
            float score=0;
            foreach (var site in plan.Buildings)
            {
                if (site.Paused || site.Off || plan.Claimed.Contains(site.Id)) continue;
                float distance=(site.Pos-worker.Pos).sqrMagnitude;
                if (distance>32*32) continue;
                float priority=!site.Ready ? 4 : site.Upgrade.Length>0 ? 3 : site.Def.Factory!=Branch.None && site.Queue.Count>0 ? 1 : 0;
                float value=priority/(1+distance*.001f);
                if (value>score) { best=site; score=value; }
            }
            if (best==null) return;
            if (!StrategyFundAssist(plan,worker,best,false)) return;
            plan.Claimed.Add(best.Id);
            StrategySend(worker,best.Ready ? ActionKind.Assist : ActionKind.Repair,best.Pos,best.Id);
        }

        bool StrategyFundAssist(EconomyPlan plan,Unit worker,Unit site,bool elite)
        {
            float power=IndustryBuildPower(worker);
            if (!AdaptiveStrategy)
            {
                if (!elite && site.Ready && (plan.MassRoom<power*.8f || plan.EnergyRoom<power*6)) return false;
                plan.MassRoom-=power*(elite ? .65f : .8f);
                plan.EnergyRoom-=power*6;
                return true;
            }
            float mass,energy,work;
            if (site.Upgrade.Length>0)
                UpgradeCost(site,Specs[site.Upgrade],out mass,out energy,out work);
            else
            {
                Spec d=site.Def;
                if (site.Ready && (site.Queue.Count==0 || !Specs.TryGetValue(site.Queue[0],out d))) return false;
                mass=d.Mass;
                energy=d.Energy;
                work=d.Work;
            }
            return plan.Fund(mass*(1-site.DiscountMass),energy*(1-site.DiscountEnergy),work,power);
        }

        void StrategyInvest(StrategyBrain brain,Vector2 home,float tech)
        {
            Unit best=null;
            float value=0;
            foreach (var mine in brain.Economy.Buildings)
            {
                if (mine.Role!=Role.Extractor || mine.Paused || mine.Off || !CanUpgrade(mine,mine.Def.Upgrade) ||
                    mine.Def.Tier>=2 && (Tick<800/tech || brain.Economy.Mass<26) || StrategyUnsafe(brain,mine.Pos)) continue;
                var next=Specs[mine.Def.Upgrade];
                UpgradeCost(mine,next,out var cost,out _,out _);
                float score=(next.MassIn-mine.Def.MassIn)/Mathf.Max(1,cost)/(1+(mine.Pos-home).sqrMagnitude*.00012f);
                if (score>value) { best=mine; value=score; }
            }
            if (best!=null && StrategyRefit(brain,best,best.Def.Upgrade)) brain.Economy.UpgradingMass=true;
        }

        bool StrategyRefit(StrategyBrain brain,Unit unit,string id)
        {
            UpgradeCost(unit,Specs[id],out var mass,out var energy,out var work);
            if (!brain.Economy.Fund(mass,energy,work,IndustryRefitPower(unit))) return false;
            StrategySend(unit,ActionKind.Upgrade,id:id);
            return true;
        }

        bool StrategyTechFactory(Player player,StrategyBrain brain,Unit factory,float tech)
        {
            var plan=brain.Economy;
            int tier=factory.Def.Tier;
            if (!brain.Legacy && !EliteUpgradeWindow(brain,factory)) return false;
            if (AdaptiveStrategy && (factory.Queue.Count!=0 || tier==2 && brain.AdvancedEngineers==0)) return false;
            if (tier>=3 || factory.Role!=Role.Factory || brain.Threat!=null && (brain.Legacy || plan.Mass<60) ||
                brain.Count(Role.Engineer)<2 ||
                plan.Mass<(tier==1 ? 15 : 32) || player.Energy<(tier==1 ? 620 : 1550) || player.Mass<125) return false;
            Branch focus=brain.Tuning?.Focus ?? Branch.None;
            if (focus==Branch.None) focus=plan.LandRoute ? Branch.Land : Branch.Air;
            if (Tick<(tier==1 ? 310 : 980)*(factory.Def.Factory==focus ? 1 : 1.4f)/tech) return false;
            string id=factory.Def.Upgrade;
            foreach (var other in brain.Factories)
                if (other.Def.Factory==factory.Def.Factory && other.Def.HQ && other.Def.Tier>tier &&
                    (!AdaptiveStrategy || other.Def.Faction==factory.Def.Faction))
                {
                    if (tier==1 || AdaptiveStrategy && factory.Def.HQ) id=factory.Def.SupportUpgrade;
                    break;
                }
            return !string.IsNullOrEmpty(id) && CanUpgrade(factory,id) && StrategyRefit(brain,factory,id);
        }

        // Give headquarters the first chance at the budget, ahead of storage,
        // extra production lines and extractor refits. Upgrade one factory at a time.
        void StrategyResearch(Player player,StrategyBrain brain,float tech)
        {
            if (brain.Economy.Mass<15 || brain.Count(Role.Engineer)<2 || Config.MaxTier<2) return;
            if (brain.AdvancedEngineers>0 && brain.Economy.MassRoom<20) return;
            Branch focus=brain.Tuning?.Focus ?? Branch.None;
            if (focus==Branch.None) focus=brain.Economy.LandRoute ? Branch.Land : Branch.Air;
            foreach (var factory in brain.Factories)
                if (factory.Upgrade.Length>0) return;
            for (int pass=0;pass<2;pass++)
                foreach (var factory in brain.Factories)
                {
                    if (factory.Paused || factory.Off || factory.Def.Tier>=Config.MaxTier ||
                        (factory.Def.Factory==focus)!=(pass==0)) continue;
                    if (StrategyTechFactory(player,brain,factory,tech)) return;
                }
        }

        bool StrategyFundProduction(StrategyBrain brain,Unit factory,Spec unit)
        {
            var plan=brain.Economy;
            if (!brain.Legacy)
            {
                if (!plan.LandRoute && factory.Def.Factory==Branch.Land && unit.Layer==Layer.Land &&
                    unit.Role!=Role.Engineer && brain.Threat==null) return false;
                bool priority=plan.BusyFactories==0 || unit.Role==Role.Engineer || brain.Threat!=null;
                if (!plan.Fund(unit.Mass*(1-factory.DiscountMass),unit.Energy*(1-factory.DiscountEnergy),
                    unit.Work,IndustryBuildPower(factory),priority)) return false;
                plan.BusyFactories++;
                return true;
            }
            if (!plan.LandRoute && factory.Def.Factory==Branch.Land && factory.Def.Tier==1 &&
                unit.Role!=Role.Engineer && brain.Ground>=8 && brain.Threat==null) return false;
            if (plan.BusyFactories>0 && brain.Threat==null && unit.Role!=Role.Engineer &&
                !plan.UpgradingMass && Players[factory.Owner].Mass<125 && plan.MassRoom<16) return false;
            bool essential=plan.BusyFactories==0 && (brain.Threat!=null || brain.Count(Role.Engineer)==0 ||
                plan.Extracting==0 && plan.PowerProjects==0);
            if (!plan.Fund(unit.Mass*(1-factory.DiscountMass),unit.Energy*(1-factory.DiscountEnergy),
                unit.Work,IndustryBuildPower(factory),essential)) return false;
            plan.BusyFactories++;
            return true;
        }
    }
}
