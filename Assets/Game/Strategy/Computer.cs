using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public partial class World
    {
        sealed class StrategyBrain
        {
            public readonly List<Unit> Workers=new List<Unit>(), Factories=new List<Unit>(),
                Army=new List<Unit>(), Launchers=new List<Unit>(), Contacts=new List<Unit>();
            public readonly List<Vector2> Sites=new List<Vector2>(), Path=new List<Vector2>();
            public readonly Dictionary<(Role,Branch),int> Planned=new Dictionary<(Role,Branch),int>();
            public readonly Dictionary<string,int> Blueprints=new Dictionary<string,int>();
            public int Total(string id) => Blueprints.TryGetValue(id,out int count) ? count : 0;
            public int NextThink, Ground, Air, Sea, EnemyAir, EnemySea, EnemyBuildings, NextCoast, NextFerry;
            public int AdvancedEngineers, EliteEngineers;
            public int NextStrike;
            public Unit Threat;
            public Vector2 Coast;
            public bool Coastal;
            public ModAI Tuning;
            public bool Tuned;
            public readonly EconomyPlan Economy=new EconomyPlan();
            public readonly BattlePlan Battle=new BattlePlan();

            public int Count(Role role,Branch branch=Branch.None)
                => Planned.TryGetValue((role,branch),out var count) ? count : 0;

            public void CountSpec(Spec spec)
            {
                Blueprints[spec.Id]=Total(spec.Id)+1;
                Planned[(spec.Role,Branch.None)]=Count(spec.Role)+1;
                Branch branch=spec.Factory!=Branch.None ? spec.Factory : spec.MadeAt;
                if (branch!=Branch.None) Planned[(spec.Role,branch)]=Count(spec.Role,branch)+1;
                if (spec.Role==Role.Engineer && spec.Tier>=2)
                {
                    AdvancedEngineers++;
                    if (spec.Tier>=3) EliteEngineers++;
                }
            }
        }

        void StrategySend(Unit unit,ActionKind action,Vector2 pos=default,int target=0,string id="",int value=0,bool append=false)
        {
            Issue(new Command { Player=unit.Owner, Ids=new[] {unit.Id}, Kind=action, Pos=pos,
                Target=target, Text=id, Value=value, Append=append });
        }

        Vector2 StrategyEnemyHome(int owner)
        {
            Vector2 point=strategyStarts[owner];
            float nearest=float.PositiveInfinity;
            foreach (var player in Players)
            {
                if (player.Out || Allies(owner,player.Id)) continue;
                Vector2 other=strategyStarts[player.Id];
                float d=(other-strategyStarts[owner]).sqrMagnitude;
                if (d>=nearest) continue;
                point=other;
                nearest=d;
            }
            return point;
        }

        int StrategyLevel => Mathf.Clamp(Config.Difficulty,0,3);

        public void Think()
        {
            if (Players.Length==0 || Winner!=-1) return;
            StrategyWaves();
            foreach (var player in Players)
            {
                if (player.Out || !player.Seat.AI || Tick<player.Id*2) continue;
                var brain=strategyBrains[player.Id];
                if (Tick<brain.NextThink) continue;
                if (tutorialOpponent)
                {
                    StrategyTutorial(player,brain);
                    continue;
                }
                brain.NextThink=Tick+Mathf.Max(7,12-StrategyLevel);
                if (!brain.Tuned)
                {
                    brain.Tuning=Mods.AI(this,player.Seat.Faction);
                    brain.Tuned=true;
                }
                StrategySurvey(player,brain);
                Vector2 home=strategyStarts[player.Id], enemy=StrategyEnemyHome(player.Id);
                if (adaptiveStrategy) StrategyAssess(player,brain,home,enemy);
                bool naval=brain.Count(Role.Factory,Branch.Naval)>0 || brain.Sea>0 ||
                    Config.Map==MapKind.Islands || Config.Map==MapKind.Archipelago || Config.Map==MapKind.Strait ||
                    Config.Map==MapKind.Delta || Config.Map==MapKind.Estuary || Config.Map==MapKind.Custom ||
                    Config.Map==MapKind.Procedural || Map.NavalChart || Map.Kind is MapKind.Ares or MapKind.Nix or MapKind.Pelagos;
                if (naval && Tick>=brain.NextCoast)
                {
                    brain.NextCoast=Tick+200;
                    brain.Coastal=StrategyCoastalPoint(brain,home,enemy,out brain.Coast);
                }
                if (!StrategyRaiderSeat(player.Id))
                {
                    if (adaptiveStrategy) StrategyPlanIndustry(player,brain,home,enemy);
                    else StrategyEconomy(player,brain,home,enemy);
                    StrategyFactories(player,brain);
                    StrategyFerry(player,brain,home,enemy);
                    StrategyMissiles(player,brain);
                }
                if (adaptiveStrategy) StrategyTactics(player,brain,home,enemy);
                else StrategyManeuver(player,brain,home,enemy);
            }
        }

        void StrategyTutorial(Player player,StrategyBrain brain)
        {
            // Think first runs after Start battle, however long the opening lessons took.
            const int minute=600;
            if (brain.NextThink==0)
            {
                brain.NextThink=Tick+minute;
                brain.NextStrike=Tick+3*minute;
                return;
            }
            brain.NextThink=Tick+minute;
            StrategySurvey(player,brain);
            if (brain.Count(Role.Tank)<4 && player.Count<Config.Cap)
            {
                Spec tank=StrategyFactionSpec(player.Id,Role.Tank,1,Branch.Land);
                foreach (var factory in brain.Factories)
                {
                    if (factory.Queue.Count>0 || !CanMake(factory,tank)) continue;
                    StrategySend(factory,ActionKind.Train,id:tank.Id);
                    break;
                }
            }

            if (Tick<brain.NextStrike) return;
            brain.NextStrike=Tick+3*minute;
            Vector2 enemy=StrategyEnemyHome(player.Id);
            int sent=0;
            foreach (var unit in brain.Army)
            {
                if (unit.Role!=Role.Tank || unit.First!=null) continue;
                StrategySend(unit,ActionKind.Advance,enemy);
                if (++sent==2) break;
            }
        }

        void StrategySurvey(Player player,StrategyBrain brain)
        {
            brain.Workers.Clear();
            brain.Factories.Clear();
            brain.Army.Clear();
            brain.Launchers.Clear();
            brain.Contacts.Clear();
            brain.Planned.Clear();
            brain.Blueprints.Clear();
            brain.Sites.Clear();
            brain.Ground=brain.Air=brain.Sea=0;
            brain.EnemyAir=brain.EnemySea=brain.EnemyBuildings=0;
            brain.AdvancedEngineers=brain.EliteEngineers=0;
            brain.Threat=null;
            if (adaptiveStrategy) brain.Economy.Reset(player);
            Vector2 home=strategyStarts[player.Id];
            float danger=(60+StrategyLevel*8)*(60+StrategyLevel*8);
            foreach (var unit in Units)
            {
                if (unit.Dead || unit.Owner<0 || unit.Carrier!=0) continue;
                if (unit.Owner==player.Id)
                {
                    if (adaptiveStrategy) StrategyObserveProject(brain.Economy,unit);
                    brain.CountSpec(unit.Def);
                    foreach (var order in unit.Orders)
                    {
                        if (order.Kind!=ActionKind.Build || !Specs.TryGetValue(order.Text,out var build)) continue;
                        brain.Sites.Add(order.Pos);
                        if (order.Target==0)
                        {
                            brain.CountSpec(build);
                            if (adaptiveStrategy) brain.Economy.Pending(build,Config.Income);
                        }
                    }
                    if (!unit.Ready) continue;
                    if (unit.Def.Builder) brain.Workers.Add(unit);
                    if (unit.Def.Factory!=Branch.None)
                    {
                        brain.Factories.Add(unit);
                        foreach (var id in unit.Queue)
                            if (Specs.TryGetValue(id,out var making) && (adaptiveStrategy || making.Role==Role.Engineer)) brain.CountSpec(making);
                    }
                    if (unit.Def.AmmoMax>0) brain.Launchers.Add(unit);
                    if (unit.Def.Building || unit.Def.Builder ||
                        (unit.Def.Guns.Length==0 && unit.Role!=Role.Scout && unit.Role!=Role.Transport && unit.Role!=Role.Shield &&
                        !(Doctrines && unit.Def.Id is "2.arty1" or "2.mobilesonar2" or "3.mobilejammer2" or "1.mobilejammer2"))) continue;
                    brain.Army.Add(unit);
                    if (unit.Layer==Layer.Air) brain.Air++;
                    else if (StrategySea(unit.Layer)) brain.Sea++;
                    else brain.Ground++;
                }
                else if (!Allies(player.Id,unit.Owner))
                {
                    var visibility=Seen(player.Id,unit);
                    if (visibility!=Visibility.Visible && visibility!=Visibility.Tracked) continue;
                    brain.Contacts.Add(unit);
                    if (unit.Layer==Layer.Air) brain.EnemyAir++;
                    if (StrategySea(unit.Layer)) brain.EnemySea++;
                    if (unit.Def.Building) brain.EnemyBuildings++;
                    if (adaptiveStrategy || unit.Def.Guns.Length==0 || !unit.Ready) continue;
                    float dist=(unit.Pos-home).sqrMagnitude;
                    if (dist>=danger) continue;
                    danger=dist;
                    brain.Threat=unit;
                }
            }
        }

        static bool StrategySea(Layer layer) => layer==Layer.Naval || layer==Layer.Sub;

        void StrategyManeuver(Player player,StrategyBrain brain,Vector2 home,Vector2 enemy)
        {
            float aggression=Mathf.Clamp(brain.Tuning?.Aggression ?? 1,.2f,3);
            int opening=brain.Tuning?.AssaultAt ?? 0;
            if (opening<=0) opening=(int)((27-StrategyLevel*5)/aggression);
            bool attack=Tick>=opening*10;
            bool raid=StrategyRaiderSeat(player.Id);
            int needed=Mathf.Max(3,(int)((7-StrategyLevel)/aggression));
            bool landAttack=raid || attack && (brain.Ground>=needed || Tick>1100);
            bool airAttack=raid || attack && (brain.Air>=Mathf.Max(2,needed/2) || Tick>650);
            Vector2 main=enemy, flank=enemy;
            Unit strategic=null;
            float best=float.PositiveInfinity;
            foreach (var contact in brain.Contacts)
            {
                if (contact.Layer==Layer.Air || contact.Layer==Layer.Sub) continue;
                float d=(contact.Pos-home).sqrMagnitude;
                if (contact.Role==Role.Extractor) d*=.55f;
                if (contact.Role==Role.Commander && contact.HP<contact.MaxHP*.58f) d*=.35f;
                if (contact.Role==Role.Radar) d*=.74f;
                if (d>=best) continue;
                strategic=contact;
                best=d;
            }
            if (strategic!=null) main=strategic.Pos;
            Vector2 delta=(enemy-home).normalized;
            flank=Map.Clamp(enemy+new Vector2(-delta.y,delta.x)*Mathf.Min(42,Size*.07f));
            for (int i=0;i<brain.Army.Count;i++)
            {
                Unit unit=brain.Army[i];
                if (unit.Paused || unit.Off || unit.Role==Role.Transport) continue;
                bool air=unit.Layer==Layer.Air, sea=StrategySea(unit.Layer);
                if (unit.HP<unit.MaxHP*.23f && !raid && unit.LastHit>Tick-90 &&
                    (unit.Pos-home).sqrMagnitude>35*35)
                {
                    if (unit.First?.Kind!=ActionKind.Move)
                    {
                        Vector2 fallback=home;
                        if (sea && !StrategyWaterPoint(unit.Pos,home,80,unit.Def.Radius,unit.Layer,out fallback)) continue;
                        StrategySend(unit,ActionKind.Move,fallback);
                    }
                    continue;
                }
                var current=unit.First;
                if (current!=null && (current.Kind==ActionKind.Move || current.Kind==ActionKind.Attack ||
                    current.Kind==ActionKind.Advance || current.Kind==ActionKind.Patrol) &&
                    Tick-current.Started<(brain.Threat!=null ? 43 : 180)) continue;

                if (unit.Role==Role.Shield && !air && !sea)
                {
                    Unit cover=null;
                    foreach (var partner in brain.Army)
                        if (partner.Role==Role.Heavy || partner.Role==Role.Walker || partner.Role==Role.Behemoth)
                        {
                            cover=partner;
                            break;
                        }
                    if (cover!=null)
                    {
                        StrategySend(unit,ActionKind.Guard,cover.Pos,cover.Id);
                        continue;
                    }
                }

                if (brain.Threat!=null && (unit.Pos-home).sqrMagnitude<90*90 &&
                    StrategyCanHit(unit,brain.Threat))
                {
                    if (!sea || (unit.Pos-brain.Threat.Pos).sqrMagnitude<StrategyRange(unit)*StrategyRange(unit))
                    {
                        StrategySend(unit,ActionKind.Attack,brain.Threat.Pos,brain.Threat.Id);
                        continue;
                    }
                }
                if (unit.Role==Role.Scout || unit.Def.Guns.Length==0 && unit.Def.Radar>0)
                {
                    Vector2 scout=StrategyScoutPoint(player.Id,home,flank,air,unit.Id);
                    if (air || StrategyOpenGoal(unit,scout,25,out scout))
                        StrategySend(unit,ActionKind.Move,scout);
                    continue;
                }
                if (unit.Role==Role.Fighter)
                {
                    Unit interceptorTarget=StrategyBestDomainTarget(unit,brain,Targets.Air);
                    if (interceptorTarget!=null) StrategySend(unit,ActionKind.Attack,interceptorTarget.Pos,interceptorTarget.Id);
                    else StrategySend(unit,ActionKind.Patrol,Map.Clamp(airAttack ? Vector2.Lerp(main,home,.26f) : home+StrategyPolar(i*137.508f,32)),append:false);
                    continue;
                }
                if (sea)
                {
                    if (!raid && Tick<opening*10 && brain.Sea<3) continue;
                    Unit target=StrategyBestDomainTarget(unit,brain,Targets.Sea|Targets.Sub);
                    if (target!=null) StrategySend(unit,ActionKind.Attack,target.Pos,target.Id);
                    else if (strategic!=null && StrategyCanHit(unit,strategic) &&
                        (strategic.Pos-unit.Pos).sqrMagnitude<StrategyRange(unit)*StrategyRange(unit))
                        StrategySend(unit,ActionKind.Attack,strategic.Pos,strategic.Id);
                    else if (brain.Coastal)
                        StrategySend(unit,ActionKind.Advance,brain.Coast);
                    continue;
                }

                if (air ? !airAttack : !landAttack) continue;
                if (unit.Def.Fuel>0 && unit.Fuel<unit.Def.Fuel*.25f) continue;
                if (air && unit.Role==Role.TorpedoBomber)
                {
                    var target=StrategyBestDomainTarget(unit,brain,Targets.Sea|Targets.Sub);
                    if (target!=null) StrategySend(unit,ActionKind.Attack,target.Pos,target.Id);
                    else StrategySend(unit,ActionKind.Patrol,brain.Coastal ? brain.Coast : Vector2.Lerp(home,enemy,.5f));
                    continue;
                }

                Vector2 destination=i%4==0 && strategic==null ? flank : main;
                if (strategic!=null && air && StrategyCanHit(unit,strategic))
                {
                    StrategySend(unit,ActionKind.Attack,strategic.Pos,strategic.Id);
                    continue;
                }
                destination=Map.Clamp(destination+StrategyPolar(i*137.508f,Mathf.Min(18,Mathf.Sqrt(i+1)*2)));
                if (air || StrategyOpenGoal(unit,destination,20,out destination))
                    StrategySend(unit,ActionKind.Advance,destination);
            }
        }

        bool StrategyOpenGoal(Unit unit,Vector2 candidate,float search,out Vector2 pos)
        {
            pos=candidate;
            if (Map.Pass(candidate,unit.Layer,unit.Def.Radius)) return true;
            for (float r=4;r<=search;r+=4)
                for (int i=0;i<12;i++)
                {
                    pos=Map.Clamp(candidate+StrategyPolar(i*30,r));
                    if (Map.Pass(pos,unit.Layer,unit.Def.Radius)) return true;
                }
            return false;
        }

        Vector2 StrategyScoutPoint(int player,Vector2 home,Vector2 toward,bool air,int id)
        {
            float spread=air ? 1 : .58f;
            Vector2 center=Vector2.Lerp(home,toward,spread);
            for (int i=0;i<8;i++)
            {
                float angle=(i*139+id*23+Tick/60*19)%360;
                Vector2 probe=Map.Clamp(center+StrategyPolar(angle,Mathf.Min(Size*.25f,10+i*6+Tick*.012f)));
                if (!Explored(player,probe)) return probe;
            }
            return center;
        }

        bool StrategyCoastalPoint(StrategyBrain brain,Vector2 home,Vector2 enemy,out Vector2 coast)
        {
            coast=enemy;
            foreach (var unit in brain.Army)
            {
                if (!StrategySea(unit.Layer)) continue;
                if (StrategyWaterPoint(unit.Pos,enemy,Mathf.Min(Size*.36f,200),unit.Def.Radius,unit.Layer,out coast))
                {
                    Map.Path(unit.Pos,coast,unit.Layer,unit.Def.Radius,brain.Path);
                    if (brain.Path.Count>0)
                    {
                        coast=brain.Path[brain.Path.Count-1];
                        return true;
                    }
                }
                return StrategyWaterPoint(unit.Pos,Vector2.Lerp(home,enemy,.45f),Mathf.Min(Size*.35f,180),2,Layer.Naval,out coast);
            }
            return StrategyWaterPoint(home,enemy,Mathf.Min(Size*.36f,200),2,Layer.Naval,out coast) ||
                   StrategyWaterPoint(enemy,home,Mathf.Min(Size*.36f,200),2,Layer.Naval,out coast);
        }

        bool StrategyWaterPoint(Vector2 origin,Vector2 target,float search,float radius,Layer layer,out Vector2 point)
        {
            point=target;
            Vector2 baseDirection=(origin-target).normalized;
            float angle=Mathf.Atan2(baseDirection.x,baseDirection.y)*Mathf.Rad2Deg;
            for (float r=0;r<=search;r+=7)
                for (int i=0;i<16;i++)
                {
                    point=Map.Clamp(target+StrategyPolar(angle+((i+1)/2)*22.5f*(i%2==0 ? -1 : 1),r));
                    if (Map.Pass(point,layer,radius)) return true;
                }
            return false;
        }

        static float StrategyRange(Unit unit)
        {
            float range=0;
            foreach (var gun in unit.Def.Guns) range=Mathf.Max(range,gun.Range);
            return range;
        }

        static Targets StrategyDomain(Unit unit)
            => unit.Layer==Layer.Air ? Targets.Air : unit.Layer==Layer.Sub ? Targets.Sub :
                unit.Layer==Layer.Naval ? Targets.Sea : Targets.Ground;

        static bool StrategyCanHit(Unit unit,Unit target)
        {
            Targets kind=StrategyDomain(target);
            foreach (var gun in unit.Def.Guns)
                if ((gun.Hits&kind)!=0 && gun.Kind!=ShotKind.AntiMissile && gun.Kind!=ShotKind.AntiNuke &&
                    gun.Kind!=ShotKind.AntiTorpedo) return true;
            return false;
        }

        static Unit StrategyBestDomainTarget(Unit unit,StrategyBrain brain,Targets domains)
        {
            Unit best=null;
            float distance=float.PositiveInfinity;
            foreach (var contact in brain.Contacts)
            {
                if ((domains&StrategyDomain(contact))==0 || !StrategyCanHit(unit,contact)) continue;
                float d=(contact.Pos-unit.Pos).sqrMagnitude;
                if (d>=distance) continue;
                distance=d;
                best=contact;
            }
            return best;
        }

        void StrategyFerry(Player player,StrategyBrain brain,Vector2 home,Vector2 enemy)
        {
            if (Tick<brain.NextFerry || Tick<450 || brain.Count(Role.Engineer)<3 || brain.Threat!=null) return;
            brain.NextFerry=Tick+125;
            Unit transport=null, engineer=null;
            foreach (var craft in brain.Army)
                if (craft.Role==Role.Transport && craft.First==null && craft.Cargo.Count==0)
                {
                    transport=craft;
                    break;
                }
            if (transport==null) return;
            var extractor=StrategyFactionSpec(player.Id,Role.Extractor);
            if (extractor==null) return;
            foreach (var candidate in brain.Workers)
                if (candidate.Role==Role.Engineer && (candidate.First==null || candidate.First.Kind==ActionKind.Assist) &&
                    (candidate.Pos-home).sqrMagnitude<70*70)
                {
                    engineer=candidate;
                    break;
                }
            if (engineer==null) return;
            Deposit landing=null;
            float best=float.PositiveInfinity;
            foreach (var deposit in Map.Deposits)
            {
                if (deposit.Kind!=DepositKind.Mass || (deposit.Pos-home).sqrMagnitude<Size*Size*.025f) continue;
                if ((deposit.Pos-enemy).sqrMagnitude<56*56) continue;
                float score=(deposit.Pos-Vector2.Lerp(home,enemy,.69f)).sqrMagnitude;
                if (score>=best) continue;
                if (StrategyClaimed(brain,deposit.Pos,4) || (adaptiveStrategy
                    ? StrategyUnsafe(brain,deposit.Pos) || !StrategySiteFree(player.Id,extractor,deposit.Pos)
                    : !CanPlace(extractor,deposit.Pos))) continue;
                landing=deposit;
                best=score;
            }
            if (landing==null) return;
            Vector2 goal=landing.Pos;
            StrategySend(engineer,ActionKind.Stop);
            StrategySend(transport,ActionKind.Load,engineer.Pos,engineer.Id);
            StrategySend(transport,ActionKind.Move,goal,append:true);
            StrategySend(transport,ActionKind.Unload,goal,append:true);
            StrategySend(transport,ActionKind.Move,home,append:true);
        }

        void StrategyMissiles(Player player,StrategyBrain brain)
        {
            if (brain.Launchers.Count==0) return;
            foreach (var launcher in brain.Launchers)
            {
                int stock=launcher.Role==Role.AntiNuke ? Mathf.Min(2,launcher.Def.AmmoMax) : 1;
                if (launcher.Ammo<stock && launcher.Queue.Count==0 && player.Energy>700 &&
                    (player.Mass>90 || player.MassRate>17 && player.Efficiency>.4f))
                {
                    IndustryAmmoPrice(launcher,out float work,out float mass,out float energy);
                    if (!adaptiveStrategy || brain.Economy.Fund(mass,energy,work,Mathf.Max(12,launcher.Def.Power)))
                        StrategySend(launcher,ActionKind.Ammo);
                }
                if (launcher.Ammo<=0 || Tick<brain.NextStrike) continue;
                Gun gun=null;
                foreach (var item in launcher.Def.Guns)
                    if (item.Kind==ShotKind.Tactical || item.Kind==ShotKind.Nuke) { gun=item; break; }
                if (gun==null) continue;
                Unit priority=null;
                float cost=0;
                foreach (var target in brain.Contacts)
                {
                    if (!target.Def.Building && target.Role!=Role.Commander && target.Def.Tier<4) continue;
                    if (!StrategyCanHit(launcher,target)) continue;
                    float d=(target.Pos-launcher.Pos).sqrMagnitude;
                    if (d<gun.Min*gun.Min || d>gun.Range*gun.Range) continue;
                    float value=target.Role==Role.Commander ? 1200 : target.Def.Mass;
                    if (value<=cost) continue;
                    bool clear=true;
                    foreach (var friend in Near(target.Pos,Mathf.Max(6,gun.Splash)*1.1f))
                        if (friend.Owner>=0 && Allies(player.Id,friend.Owner)) { clear=false; break; }
                    if (!clear) continue;
                    priority=target;
                    cost=value;
                }
                if (priority==null) continue;
                StrategySend(launcher,ActionKind.Missile,priority.Pos,priority.Id);
                brain.NextStrike=Tick+23;
            }
        }
    }
}
