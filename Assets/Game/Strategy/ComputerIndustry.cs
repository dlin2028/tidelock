using UnityEngine;

namespace Tide
{
    public partial class World
    {
        bool StrategyMaintain(Unit worker,Player player,float harvest,StrategyBrain brain)
        {
            Unit repair=null, reclaim=null;
            float nearest=40*40, value=0;
            foreach (var unit in Nearby(worker.Pos,Mathf.Min(55,25*harvest)))
            {
                if (unit==worker) continue;
                float dist=(unit.Pos-worker.Pos).sqrMagnitude;
                if (Seen(worker.Owner,unit)!=Visibility.Visible ||
                    brain.Economy.Claimed.Contains(unit.Id) || worker.Def.Building && !IndustryReach(worker,unit)) continue;
                if (unit.Owner>=0 && Allies(unit.Owner,worker.Owner) && (unit.Def.Building ||
                    unit.Layer!=Layer.Air && unit.Velocity.sqrMagnitude<1) && unit.HP<unit.MaxHP*.72f && dist<nearest)
                {
                    nearest=dist;
                    repair=unit;
                }
                else if (unit.Def.Debris && unit.Salvage+unit.SalvageEnergy*.075f>0)
                {
                    if (unit.Salvage<=0 && player.Energy>player.EnergyCap*.45f ||
                        StrategyUnsafe(brain,unit.Pos)) continue;
                    float benefit=(unit.Salvage+unit.SalvageEnergy*.075f)/(10+dist*.06f);
                    if (benefit<=value) continue;
                    value=benefit;
                    reclaim=unit;
                }
            }
            if (repair!=null && player.Mass>60)
            {
                brain.Economy.Claimed.Add(repair.Id);
                StrategySend(worker,ActionKind.Repair,repair.Pos,repair.Id);
                return true;
            }
            if (reclaim!=null && (player.Mass<player.MassCap*.84f || player.Energy<player.EnergyCap*.68f))
            {
                brain.Economy.Claimed.Add(reclaim.Id);
                StrategySend(worker,ActionKind.Reclaim,reclaim.Pos,reclaim.Id);
                return true;
            }
            return false;
        }

        Enhancement StrategyEnhancement(Unit commander,int faction)
        {
            if (Simulation67 && CanEnhance(commander,Enhancement.Industry)) return Enhancement.Industry;
            if (!commander.Has(Enhancement.Engineering) && CanEnhance(commander,Enhancement.Engineering))
                return Enhancement.Engineering;
            if (!commander.Has(Enhancement.Resource) && CanEnhance(commander,Enhancement.Resource))
                return Enhancement.Resource;
            Enhancement tactical=faction==1 ? Enhancement.Stealth : faction==2 ? Enhancement.Range :
                faction==3 ? Enhancement.Regen : Enhancement.Shield;
            return CanEnhance(commander,tactical) ? tactical : Enhancement.None;
        }

        bool StrategyAdvancedConstruction(Unit worker,StrategyBrain brain,Vector2 home,Vector2 front,float tech)
        {
            if (ConstructionTier(worker)<3) return false;
            if (brain.Count(Role.Omni)==0 && (!CurrentBalance || brain.Economy.EnergyRoom>2000) &&
                StrategyBuild(worker,brain,Role.Omni,home-front*11,3)) return true;
            if (brain.Count(Role.Silo)==0 && StrategyBuild(worker,brain,Role.Silo,home-front*23,3)) return true;
            if (Tick<1400/tech) return false;
            int count=brain.Count(Role.Reactor)+brain.Count(Role.Walker)+brain.Count(Role.Behemoth)+
                brain.Count(Role.Ark)+brain.Count(Role.Supergun)+brain.Count(Role.FlyingCarrier);
            if (count>=2) return false;
            if (brain.Count(Role.Reactor)==0 && StrategyBuild(worker,brain,Role.Reactor,home-front*28,4)) return true;
            if (StrategyBuild(worker,brain,Role.Walker,home+front*29,4) ||
                StrategyBuild(worker,brain,Role.Behemoth,home+front*29,4) ||
                StrategyBuild(worker,brain,Role.Supergun,home-front*30,4)) return true;
            return StrategyBuild(worker,brain,Role.FlyingCarrier,home+front*31,4) ||
                StrategyBuild(worker,brain,Role.Ark,home+front*23,4);
        }

        bool StrategyDepositOrder(Unit worker,StrategyBrain brain,Role role,DepositKind kind,Vector2 anchor,float radius)
        {
            Spec d=StrategySpec(worker.Def.Faction,role);
            if (d==null || !CanMake(worker,d)) return false;
            Deposit site=null;
            float best=radius*radius;
            foreach (var deposit in Map.Deposits)
            {
                if (deposit.Kind!=kind || (deposit.Pos-anchor).sqrMagnitude>radius*radius) continue;
                float distance=(deposit.Pos-worker.Pos).sqrMagnitude;
                if (distance>=best || StrategyClaimed(brain,deposit.Pos,3)) continue;
                if (StrategyUnsafe(brain,deposit.Pos) || !StrategySiteFree(worker.Owner,d,deposit.Pos)) continue;
                // A deposit behind a factory ramp can be reachable but unusable.
                // Reject it before it displaces the next available site.
                if (AdaptiveStrategy && (brain.Economy.Overlaps(this,deposit.Pos,d) ||
                    !StrategyClearExit(brain,d,deposit.Pos) || ConflictsWithBuild(worker.Owner,d,deposit.Pos))) continue;
                if (!StrategyReachable(worker,brain,deposit.Pos,d.Radius)) continue;
                best=distance;
                site=deposit;
            }
            return site!=null && StrategyOrderBuild(worker,brain,d,site.Pos);
        }

        bool StrategyReachable(Unit worker,StrategyBrain brain,Vector2 pos,float radius)
        {
            float reach=worker.Def.Reach+radius;
            if ((worker.Pos-pos).sqrMagnitude<=reach*reach) return true;
            if (worker.Def.Building) return false;
            Vector2 approach=pos+(worker.Pos-pos).normalized*Mathf.Max(1,reach-1);
            if (!Map.Pass(approach,worker.Layer,worker.Def.Radius))
            {
                bool found=false;
                for (int i=0;i<12;i++)
                {
                    approach=Map.Clamp(pos+StrategyPolar(i*30,reach-1));
                    if (!Map.Pass(approach,worker.Layer,worker.Def.Radius)) continue;
                    found=true;
                    break;
                }
                if (!found) return false;
            }
            if (brain.Economy.Paths--<=0) return false;
            brain.Path.Clear();
            Map.Path(worker.Pos,approach,worker.Layer,worker.Def.Radius,brain.Path);
            if (brain.Path.Count==0) return false;
            Vector2 end=brain.Path[brain.Path.Count-1];
            return (end-pos).sqrMagnitude<=reach*reach &&
                (brain.Legacy || EliteRoadClear(brain.Operations,worker.Pos,brain.Path));
        }

        bool StrategyAdjacentPower(Unit worker,StrategyBrain brain,int tier)
        {
            var generator=StrategySpec(worker.Def.Faction,Role.Generator,tier);
            if (generator==null || !CanMake(worker,generator)) return false;
            foreach (var factory in brain.Factories)
            {
                if (factory.Layer!=Layer.Land || (factory.Pos-worker.Pos).sqrMagnitude>55*55) continue;
                for (int i=0;i<4;i++)
                {
                    if (Mathf.Abs(Mathf.DeltaAngle(180+i*90,factory.Facing))<45) continue;
                    Vector2 p=Snap(generator,factory.Pos+StrategyPolar(180+i*90,SiteSpacing(generator,factory.Def)));
                    if (StrategyOrderBuild(worker,brain,generator,p)) return true;
                }
            }
            return false;
        }

        bool StrategyShipyard(Unit worker,StrategyBrain brain,Vector2 home,Vector2 enemy)
            => StrategyNearShore(worker,brain,Role.Factory,home,enemy,Branch.Naval);

        bool StrategyNearShore(Unit worker,StrategyBrain brain,Role role,Vector2 home,Vector2 enemy,Branch branch=Branch.None)
        {
            var spec=StrategySpec(worker.Def.Faction,role,1,branch);
            if (spec==null || !CanMake(worker,spec)) return false;
            if (branch==Branch.Naval && Map.Harbors.Count>0)
            {
                Vector2 dock=Map.Harbors[0];
                foreach (var candidate in Map.Harbors)
                    if ((candidate-home).sqrMagnitude<(dock-home).sqrMagnitude) dock=candidate;
                if (StrategyReachable(worker,brain,dock,spec.Radius) &&
                    StrategyOrderBuild(worker,brain,spec,dock)) return true;
            }
            Vector2 direction=(enemy-home).normalized;
            float angle=Mathf.Atan2(direction.x,direction.y)*Mathf.Rad2Deg;
            for (float r=22;r<=Mathf.Min(140,Size*.4f);r+=6)
                for (int i=0;i<24;i++)
                {
                    float theta=angle+((i+1)/2)*15*(i%2==0 ? -1 : 1);
                    Vector2 p=Snap(spec,home+StrategyPolar(theta,r));
                    if (!Map.Site(p,spec) || !StrategyReachable(worker,brain,p,spec.Radius)) continue;
                    if (StrategyOrderBuild(worker,brain,spec,p)) return true;
                }
            return false;
        }

        bool StrategyClaimed(StrategyBrain brain,Vector2 pos,float radius)
        {
            foreach (var site in brain.Sites)
                if ((site-pos).sqrMagnitude<radius*radius) return true;
            return false;
        }

        bool StrategyBuild(Unit worker,StrategyBrain brain,Role role,Vector2 ideal,int tier=1,Branch branch=Branch.None)
        {
            Spec spec=StrategySpec(worker.Def.Faction,role,tier,branch);
            if (spec!=null && (!spec.Building && spec.Tier!=4 || role==Role.AA && !spec.Building))
            {
                spec=null;
                foreach (var entry in Specs)
                {
                    var candidate=entry.Value;
                    if (candidate.Role==role && candidate.Tier==tier && candidate.Faction==worker.Def.Faction &&
                        candidate.Building && CanMake(worker,candidate))
                    {
                        spec=candidate;
                        break;
                    }
                }
            }
            if (spec==null || !CanMake(worker,spec)) return false;
            if (spec.Tier>=2 && spec.Role!=Role.Turret && !(CurrentBalance && spec.Role==Role.Generator) &&
                !brain.Economy.Affordable(spec,IndustryBuildPower(worker))) return false;
            if (StrategyOrderBuild(worker,brain,spec,Snap(spec,ideal))) return true;
            for (float r=4;r<=22;r+=4)
                for (int i=0;i<12;i++)
                    if (StrategyOrderBuild(worker,brain,spec,Snap(spec,ideal+StrategyPolar(i*30,r)))) return true;
            return false;
        }

        bool StrategyClearExit(StrategyBrain brain,Spec spec,Vector2 p)
        {
            foreach (var factory in brain.Factories)
            {
                if (!factory.Def.Building || !factory.Def.HasGroundRamp) continue;
                Vector2 forward = MotionDirection(factory.Facing);
                var ramp = new FactoryRamp(factory, forward, Map);
                float clearance = spec.Radius + 2;
                if (ramp.DistanceSquared(p) < clearance * clearance ||
                    (ramp.Foot + forward * 2 - p).sqrMagnitude < clearance * clearance) return false;
            }
            return true;
        }

        bool StrategyOrderBuild(Unit worker,StrategyBrain brain,Spec spec,Vector2 p)
        {
            if (!StrategySiteFree(worker.Owner,spec,p) || brain.Economy.Overlaps(this,p,spec)) return false;
            if (spec.Role is not (Role.Extractor or Role.Hydro or Role.Sonar) && spec.Factory!=Branch.Naval &&
                !StrategyReachable(worker,brain,p,spec.Radius)) return false;
            if (ConflictsWithBuild(worker.Owner,spec,p)) return false;
            if (CurrentBalance && spec.Building && !StrategyClearExit(brain,spec,p)) return false;
            brain.Economy.Reserve(spec,IndustryBuildPower(worker));
            brain.Economy.Pending(spec,Config.Income);
            brain.Economy.Sites.Add((p,spec));
            if (worker.Def.Building && (worker.Pos-p).sqrMagnitude>Mathf.Pow(worker.Def.Reach+spec.Radius,2)) return false;
            StrategySend(worker,ActionKind.Build,p,id:spec.Id);
            brain.CountSpec(spec);
            brain.Sites.Add(p);
            return true;
        }

        void StrategyFactories(Player player,StrategyBrain brain,bool advanced=false)
        {
            if (player.Count>=Config.Cap) return;
            float tech=Mathf.Clamp(brain.Tuning?.Tech ?? 1,.3f,3);
            bool upgrading=false;
            foreach (var factory in brain.Factories)
                if (!string.IsNullOrEmpty(factory.Upgrade)) { upgrading=true; break; }
            foreach (var factory in brain.Factories)
            {
                Branch branch=factory.Def.Factory;
                if (factory.Paused || factory.Off || !string.IsNullOrEmpty(factory.Upgrade)) continue;
                int tier=factory.Def.Tier;
                if (AdaptiveStrategy && (tier>=2)!=advanced) continue;
                if (factory.Def.Id=="1.cell" && !factory.CellOperational) continue;
                if (factory.Rally.Count==0)
                {
                    Vector2 exit=Map.Clamp(factory.Pos+MotionDirection(factory.Facing)*(factory.Def.Radius+6));
                    if (branch==Branch.Naval && StrategyWaterPoint(factory.Pos,exit,21,2,Layer.Naval,out var water) &&
                        (water-factory.Pos).sqrMagnitude>Mathf.Pow(factory.Def.Radius+3,2))
                        exit=water;
                    StrategySend(factory,ActionKind.Rally,exit);
                }
                if (!AdaptiveStrategy && (!upgrading || !brain.Legacy && brain.Economy.Mass>=50) &&
                    StrategyTechFactory(player,brain,factory,tech))
                {
                    upgrading=true;
                    continue;
                }
                if (factory.Queue.Count>0) continue;

                int sequence=(player.Count+factory.Id+Tick/11)%12;
                Role choice=brain.Legacy ? LegacyReinforcement(brain,factory,sequence) :
                    StrategyReinforcement(brain,factory,sequence);
                if (AdaptiveStrategy && tier==1 && factory.Def.Faction==2 && choice==Role.Artillery &&
                    brain.Total("2.arty1")>=Mathf.Max(1,brain.Count(Role.Tank,Branch.Land)/8)) choice=Role.Tank;
                Spec unit=brain.Legacy ? LegacyProduct(brain,factory,choice,sequence) :
                    StrategyProduct(brain,factory,choice,sequence);
                if (AdaptiveStrategy) unit=StrategyBudgetProduct(brain,factory,choice,unit);
                else if (unit==null || !CanMake(factory,unit) || !StrategyFundProduction(brain,factory,unit)) continue;
                if (unit==null) continue;
                StrategySend(factory,ActionKind.Train,id:unit.Id);
                brain.CountSpec(unit);
            }
        }
    }
}
