using UnityEngine;

namespace Tide
{
    public partial class World
    {
        void StrategyEconomy(Player player,StrategyBrain brain,Vector2 home,Vector2 enemy)
        {
            int level=StrategyLevel;
            float tech=Mathf.Clamp(brain.Tuning?.Tech ?? 1,.3f,3);
            float expand=Mathf.Clamp(brain.Tuning?.Expand ?? 1,.3f,3);
            float defense=Mathf.Clamp(brain.Tuning?.Defense ?? 1,.3f,3);
            float harvest=Mathf.Clamp(brain.Tuning?.Harvest ?? 1,.3f,3);
            var commander=Get(player.Commander);
            if (commander!=null && !commander.AutoCharge)
                StrategySend(commander,ActionKind.AutoCharge);
            bool inDanger=commander!=null && brain.Threat!=null && commander.HP<commander.MaxHP*.38f &&
                commander.LastHit>Tick-120;
            if (inDanger && commander.First?.Kind!=ActionKind.Move)
            {
                Vector2 back=Map.Clamp(home+(home-brain.Threat.Pos).normalized*20);
                if (StrategyOpenGoal(commander,back,20,out back)) StrategySend(commander,ActionKind.Move,back);
            }

            foreach (var worker in brain.Workers)
            {
                if (worker.Paused || worker.Off || worker.Enhancing!=Enhancement.None) continue;
                if (ReferenceEquals(worker,commander) && inDanger) continue;
                if (worker.First?.Kind==ActionKind.Build && Tick-worker.First.Started>240 &&
                    worker.First.Target==0 && worker.Velocity.sqrMagnitude<.04f &&
                    (worker.Pos-worker.First.Pos).sqrMagnitude>worker.Def.Reach*worker.Def.Reach)
                {
                    StrategySend(worker,ActionKind.Stop);
                    continue;
                }
                if (worker.First!=null && worker.First.Kind!=ActionKind.Assist) continue;
                Vector2 anchor=(worker.Pos-home).sqrMagnitude>92*92 ? worker.Pos : home;
                Vector2 front=(enemy-anchor).normalized;
                bool atHome=(worker.Pos-home).sqrMagnitude<100*100;
                int faction=worker.Def.Faction;
                if (brain.Count(Role.Factory,Branch.Land)==0 &&
                    StrategyBuild(worker,brain,Role.Factory,anchor-front*13,branch:Branch.Land)) continue;

                if (brain.Count(Role.Extractor)<3 &&
                    StrategyDepositOrder(worker,brain,Role.Extractor,DepositKind.Mass,anchor,48*expand)) continue;
                if (brain.Count(Role.Generator)==0 || player.Energy<480 && player.EnergyRate<85+brain.Count(Role.Factory)*20)
                {
                    int tier=worker.Def.Tier>=2 || worker.Has(Enhancement.Engineering) ? 2 : 1;
                    if (StrategyAdjacentPower(worker,brain,tier) ||
                        StrategyBuild(worker,brain,Role.Generator,anchor-front*16,tier) ||
                        StrategyBuild(worker,brain,Role.Generator,anchor-front*13)) continue;
                }
                if (brain.Count(Role.Hydro)==0 && player.EnergyRate<170 &&
                    StrategyDepositOrder(worker,brain,Role.Hydro,DepositKind.Hydro,anchor,52*expand)) continue;
                if (brain.Threat!=null && brain.Count(Role.Turret)<(int)(2*defense)+1 &&
                    StrategyBuild(worker,brain,Role.Turret,anchor+front*17)) continue;
                if (brain.EnemyAir>=2/defense && brain.Count(Role.AA,Branch.None)-brain.Count(Role.AA,Branch.Land)<2 &&
                    StrategyBuild(worker,brain,Role.AA,anchor+front*11)) continue;
                if (brain.Count(Role.Radar)==0 && StrategyBuild(worker,brain,Role.Radar,anchor+front*16)) continue;

                int economyTarget=Mathf.Clamp(5+(int)(Tick/650*expand),4,18);
                if (brain.Count(Role.Extractor)<economyTarget &&
                    StrategyDepositOrder(worker,brain,Role.Extractor,DepositKind.Mass,anchor,
                        Mathf.Min(Size*.27f,55+Tick*.058f)*expand)) continue;

                if (brain.Count(Role.Factory,Branch.Air)==0 && (Tick>90 || brain.Tuning?.Focus==Branch.Air) &&
                    StrategyBuild(worker,brain,Role.Factory,anchor+new Vector2(13,-7),branch:Branch.Air)) continue;
                if (brain.Count(Role.Factory,Branch.Naval)==0 && brain.Coastal &&
                    Tick>(brain.Tuning?.Focus==Branch.Naval ? 75 : 250) &&
                    (player.Mass>145 || Tick>580 || Config.Map==MapKind.Islands || Config.Map==MapKind.Archipelago ||
                     Map.Kind==MapKind.Pelagos || Map.Kind is MapKind.Neris or MapKind.Vela) &&
                    StrategyShipyard(worker,brain,anchor,enemy)) continue;
                if (brain.Count(Role.Staging)==0 && brain.Count(Role.Factory,Branch.Air)>0 && Tick>260 &&
                    StrategyBuild(worker,brain,Role.Staging,anchor+new Vector2(18,8))) continue;
                if (brain.Sea>0 && brain.Count(Role.Sonar)==0 && brain.Coastal && (brain.EnemySea>0 || Tick>720) &&
                    StrategyNearShore(worker,brain,Role.Sonar,anchor,enemy)) continue;

                if (atHome && worker.Role==Role.Commander && Tick>380/tech && brain.Threat==null &&
                    player.Mass>220/tech && player.Energy>1150/tech)
                {
                    Enhancement next=StrategyEnhancement(worker,faction);
                    if (next!=Enhancement.None)
                    {
                        StrategySend(worker,ActionKind.Enhance,value:(int)next);
                        continue;
                    }
                }

                if (brain.Threat!=null && brain.Count(Role.Shield)<1 &&
                    StrategyBuild(worker,brain,Role.Shield,anchor+front*7,2)) continue;
                if (player.Mass>150 && player.MassRate>14 && brain.Count(Role.Station)<1 &&
                    StrategyBuild(worker,brain,Role.Station,anchor-front*7,2)) continue;
                if (player.EnergyRate>160 && player.Energy>player.EnergyCap*.6f && brain.Count(Role.Fabricator)<Mathf.Max(1,(int)(expand*2)) &&
                    StrategyBuild(worker,brain,Role.Fabricator,anchor-front*14,2)) continue;
                if (player.Mass>player.MassCap*.85f && brain.Count(Role.MassStorage)<3 &&
                    StrategyBuild(worker,brain,Role.MassStorage,anchor+new Vector2(18,-13))) continue;
                if (player.Energy>player.EnergyCap*.85f && brain.Count(Role.EnergyStorage)<2 &&
                    StrategyBuild(worker,brain,Role.EnergyStorage,anchor+new Vector2(-17,-15))) continue;
                if (brain.Count(Role.Factory,Branch.Land)<2 && Tick>550 && player.MassRate>=15 &&
                    player.Mass>140 && StrategyBuild(worker,brain,Role.Factory,anchor-front*21,branch:Branch.Land)) continue;
                if (brain.Count(Role.Generator)<6 && player.EnergyRate<240 && Tick>520 && player.Mass>90 &&
                    (StrategyBuild(worker,brain,Role.Generator,anchor-front*23,2) ||
                    StrategyBuild(worker,brain,Role.Generator,anchor-front*21))) continue;
                if (Tick>650 && player.MassRate>17 && brain.Count(Role.Missile)==0 &&
                    StrategyBuild(worker,brain,Role.Missile,anchor+front*13,2)) continue;
                if (Tick>1050 && player.MassRate>25 && brain.Count(Role.AntiNuke)==0 &&
                    StrategyBuild(worker,brain,Role.AntiNuke,anchor-front*12,3)) continue;
                if (Tick>940/tech && player.MassRate>21 && player.Mass>220 &&
                    StrategyAdvancedConstruction(worker,brain,anchor,front,tech)) continue;

                if (worker.First?.Kind==ActionKind.Assist) continue;
                if (atHome && brain.Threat!=null && worker.Role==Role.Commander && StrategyCanHit(worker,brain.Threat) &&
                    (worker.Pos-brain.Threat.Pos).sqrMagnitude<StrategyRange(worker)*StrategyRange(worker))
                {
                    StrategySend(worker,ActionKind.Attack,brain.Threat.Pos,brain.Threat.Id);
                    continue;
                }
                if (StrategyMaintain(worker,player,harvest)) continue;
                if (player.Mass>110 && player.Energy>520)
                {
                    foreach (var factory in brain.Factories)
                    {
                        if ((factory.Pos-worker.Pos).sqrMagnitude>32*32 || factory.Queue.Count+factory.Upgrade.Length==0) continue;
                        StrategySend(worker,ActionKind.Assist,factory.Pos,factory.Id);
                        break;
                    }
                }
            }

            if (player.MassRate>11 && player.Energy>870/tech && Tick>540/tech &&
                (player.Mass>245/tech || player.Efficiency>.47f && Tick>760/tech))
                StrategyUpgradeEconomy(player,tech);
        }

        bool StrategyMaintain(Unit worker,Player player,float harvest,StrategyBrain brain=null)
        {
            Unit repair=null, reclaim=null;
            float nearest=40*40, value=0;
            foreach (var unit in Nearby(worker.Pos,Mathf.Min(55,25*harvest)))
            {
                if (unit==worker) continue;
                float dist=(unit.Pos-worker.Pos).sqrMagnitude;
                if (brain!=null && (Seen(worker.Owner,unit)!=Visibility.Visible ||
                    brain.Economy.Claimed.Contains(unit.Id) || worker.Def.Building && !IndustryReach(worker,unit))) continue;
                if (unit.Owner>=0 && Allies(unit.Owner,worker.Owner) && (unit.Def.Building ||
                    brain!=null && unit.Layer!=Layer.Air && unit.Velocity.sqrMagnitude<1) && unit.HP<unit.MaxHP*.72f && dist<nearest)
                {
                    nearest=dist;
                    repair=unit;
                }
                else if (unit.Def.Debris && unit.Salvage+unit.SalvageEnergy*.075f>0)
                {
                    if (brain!=null && (unit.Salvage<=0 && player.Energy>player.EnergyCap*.45f ||
                        StrategyUnsafe(brain,unit.Pos))) continue;
                    float benefit=(unit.Salvage+unit.SalvageEnergy*.075f)/(10+dist*.06f);
                    if (benefit<=value) continue;
                    value=benefit;
                    reclaim=unit;
                }
            }
            if (repair!=null && player.Mass>60)
            {
                brain?.Economy.Claimed.Add(repair.Id);
                StrategySend(worker,brain!=null || repair.Ready ? ActionKind.Repair : ActionKind.Assist,repair.Pos,repair.Id);
                return true;
            }
            if (reclaim!=null && (player.Mass<player.MassCap*.84f || player.Energy<player.EnergyCap*.68f))
            {
                brain?.Economy.Claimed.Add(reclaim.Id);
                StrategySend(worker,ActionKind.Reclaim,reclaim.Pos,reclaim.Id);
                return true;
            }
            return false;
        }

        Enhancement StrategyEnhancement(Unit commander,int faction)
        {
            if (!commander.Has(Enhancement.Engineering) && CanEnhance(commander,Enhancement.Engineering))
                return Enhancement.Engineering;
            if (!commander.Has(Enhancement.Resource) && CanEnhance(commander,Enhancement.Resource))
                return Enhancement.Resource;
            Enhancement tactical=faction==1 ? Enhancement.Stealth : faction==2 ? Enhancement.Range :
                faction==3 ? Enhancement.Regen : Enhancement.Shield;
            return CanEnhance(commander,tactical) ? tactical : Enhancement.None;
        }

        void StrategyUpgradeEconomy(Player player,float tech)
        {
            Unit best=null;
            int tier=5;
            foreach (var unit in Units)
            {
                if (unit.Owner!=player.Id || unit.Dead || unit.Role!=Role.Extractor) continue;
                if (!string.IsNullOrEmpty(unit.Upgrade)) return;
                if (unit.Def.Tier>=tier || unit.Def.Tier==2 && (Tick<1450/tech || player.MassRate<24) ||
                    !CanUpgrade(unit,unit.Def.Upgrade)) continue;
                best=unit;
                tier=unit.Def.Tier;
            }
            if (best!=null) StrategySend(best,ActionKind.Upgrade,id:best.Def.Upgrade);
        }

        bool StrategyAdvancedConstruction(Unit worker,StrategyBrain brain,Vector2 home,Vector2 front,float tech)
        {
            if (!worker.Has(Enhancement.Engineering) && worker.Def.Tier<3) return false;
            if (brain.Count(Role.Omni)==0 && StrategyBuild(worker,brain,Role.Omni,home-front*11,3)) return true;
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
                if (adaptiveStrategy ? StrategyUnsafe(brain,deposit.Pos) || !StrategySiteFree(worker.Owner,d,deposit.Pos)
                    : !CanPlace(d,deposit.Pos)) continue;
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
            if (!adaptiveStrategy && (worker.Pos-approach).sqrMagnitude<19*19) return true;
            if (adaptiveStrategy && brain.Economy.Paths--<=0) return false;
            brain.Path.Clear();
            Map.Path(worker.Pos,approach,worker.Layer,worker.Def.Radius,brain.Path);
            if (brain.Path.Count==0) return false;
            Vector2 end=brain.Path[brain.Path.Count-1];
            return adaptiveStrategy ? (end-pos).sqrMagnitude<=reach*reach : (end-approach).sqrMagnitude<13*13;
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
                    if (adaptiveStrategy && Mathf.Abs(Mathf.DeltaAngle(180+i*90,factory.Facing))<45) continue;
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
            if (adaptiveStrategy && spec.Tier>=2 && spec.Role!=Role.Turret &&
                !brain.Economy.Affordable(spec,IndustryBuildPower(worker))) return false;
            if (StrategyOrderBuild(worker,brain,spec,Snap(spec,ideal))) return true;
            for (float r=4;r<=22;r+=4)
                for (int i=0;i<12;i++)
                    if (StrategyOrderBuild(worker,brain,spec,Snap(spec,ideal+StrategyPolar(i*30,r)))) return true;
            return false;
        }

        bool StrategyOrderBuild(Unit worker,StrategyBrain brain,Spec spec,Vector2 p)
        {
            if (adaptiveStrategy)
            {
                if (!StrategySiteFree(worker.Owner,spec,p) || brain.Economy.Overlaps(this,p,spec)) return false;
                if (spec.Role is not (Role.Extractor or Role.Hydro or Role.Sonar) && spec.Factory!=Branch.Naval &&
                    !StrategyReachable(worker,brain,p,spec.Radius)) return false;
                if (ConflictsWithBuild(worker.Owner,spec,p)) return false;
                brain.Economy.Reserve(spec,IndustryBuildPower(worker));
                brain.Economy.Pending(spec,Config.Income);
                brain.Economy.Sites.Add((p,spec));
            }
            else if (StrategyClaimed(brain,p,spec.Radius+4) || !CanPlace(spec,p)) return false;
            if (worker.Def.Building && (worker.Pos-p).sqrMagnitude>Mathf.Pow(worker.Def.Reach+spec.Radius,2)) return false;
            StrategySend(worker,ActionKind.Build,p,id:spec.Id);
            brain.CountSpec(spec);
            brain.Sites.Add(p);
            return true;
        }

        void StrategyFactories(Player player,StrategyBrain brain)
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
                if (Doctrines && factory.Def.Id=="1.cell" && factory.BrigadeRelay==0) continue;
                if (factory.Rally.Count==0)
                {
                    Vector2 exit=Map.Clamp(factory.Pos+(adaptiveStrategy ? MotionDirection(factory.Facing) : Vector2.up)*(factory.Def.Radius+6));
                    if (branch==Branch.Naval && StrategyWaterPoint(factory.Pos,exit,21,2,Layer.Naval,out var water) &&
                        (water-factory.Pos).sqrMagnitude>Mathf.Pow(factory.Def.Radius+3,2))
                        exit=water;
                    StrategySend(factory,ActionKind.Rally,exit);
                }
                bool focus=brain.Tuning?.Focus==branch;
                if (adaptiveStrategy && !upgrading && StrategyTechFactory(player,brain,factory,tech))
                {
                    upgrading=true;
                    continue;
                }
                if (!adaptiveStrategy && !upgrading && tier<3 && CanUpgrade(factory,factory.Def.Upgrade) &&
                    Tick>(tier==1 ? (focus ? 320 : 520) : 1380)/tech &&
                    player.Energy>(tier==1 ? 650 : 1800)/tech &&
                    player.MassRate>=(tier==1 ? 10 : 20) && player.Efficiency>.39f && brain.Threat==null)
                {
                    bool duplicate=false;
                    foreach (var other in brain.Factories)
                        if (other!=factory && other.Def.Factory==branch &&
                            (other.Def.Tier>tier || !string.IsNullOrEmpty(other.Upgrade))) { duplicate=true; break; }
                    if (!duplicate)
                    {
                        StrategySend(factory,ActionKind.Upgrade,id:factory.Def.Upgrade);
                        upgrading=true;
                        continue;
                    }
                }
                if (factory.Queue.Count>0) continue;
                if (!adaptiveStrategy && player.Efficiency<.32f && player.Mass<10 && brain.Army.Count>5) continue;

                Role choice;
                int sequence=(player.Count+factory.Id+Tick/11)%12;
                int engineers=brain.Count(Role.Engineer);
                if (adaptiveStrategy)
                    choice=StrategyReinforcement(brain,factory,sequence);
                else if (branch==Branch.Land && (engineers<3 || engineers<Mathf.Min(8,3+Tick/420) && sequence<=1 ||
                    tier>=2 && brain.AdvancedEngineers<2 || tier>=3 && brain.EliteEngineers<1))
                    choice=Role.Engineer;
                else if (branch==Branch.Air)
                {
                    if (brain.Count(Role.Fighter)<Mathf.Max(2,brain.EnemyAir/2) || sequence<=3)
                        choice=Role.Fighter;
                    else if (brain.Count(Role.Transport)<1 && Tick>430 && engineers>=3 &&
                        (brain.Coastal || Tick>1300))
                        choice=Role.Transport;
                    else if (brain.EnemySea>=2 && sequence<7) choice=Role.TorpedoBomber;
                    else if (brain.Count(Role.Scout,Branch.Air)==0 && sequence==7) choice=Role.Scout;
                    else if (tier>=2 && sequence%2==0) choice=Role.Gunship;
                    else choice=Role.Bomber;
                }
                else if (branch==Branch.Naval)
                {
                    if (brain.Count(Role.Submarine)<1 || sequence<3) choice=Role.Submarine;
                    else if (tier>=3 && brain.Count(Role.Carrier)==0 && sequence==7) choice=Role.Carrier;
                    else if (tier>=3) choice=Role.Battleship;
                    else if (tier==2 && brain.EnemyAir>brain.EnemySea && sequence<7) choice=Role.Cruiser;
                    else if (tier==2) choice=Role.Destroyer;
                    else choice=Role.Frigate;
                }
                else
                {
                    if (brain.Count(Role.AA,Branch.Land)<Mathf.Max(1,brain.EnemyAir/2) || sequence==1) choice=Role.AA;
                    else if (brain.Count(Role.Artillery,Branch.Land)<Mathf.Max(1,brain.EnemyBuildings/3) || sequence<4)
                        choice=Role.Artillery;
                    else if (tier>=2 && brain.Count(Role.Shield,Branch.Land)==0 && sequence==4) choice=Role.Shield;
                    else if (brain.Count(Role.Scout,Branch.Land)==0 && sequence==5) choice=Role.Scout;
                    else if (tier>=2) choice=Role.Heavy;
                    else choice=Role.Tank;
                }
                Spec unit=Doctrines ? StrategySpecialist(brain,factory,choice,sequence) : null;
                for (int t=tier;unit==null && t>0;t--)
                {
                    var candidate=StrategySpec(factory.Def.Faction,choice,t,branch);
                    if (CanMake(factory,candidate)) { unit=candidate; break; }
                }
                if (unit==null)
                {
                    Role fallback=branch==Branch.Land ? Role.Tank : branch==Branch.Air ? Role.Bomber : Role.Frigate;
                    unit=StrategySpec(factory.Def.Faction,fallback,1,branch);
                }
                if (unit==null || !CanMake(factory,unit)) continue;
                if (adaptiveStrategy && !StrategyFundProduction(brain,factory,unit)) continue;
                StrategySend(factory,ActionKind.Train,id:unit.Id);
                brain.CountSpec(unit);
            }
        }
    }
}
