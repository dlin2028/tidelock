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
            public readonly OperationsPlan Operations;
            public readonly StrategySkill Skill;
            public readonly bool Legacy;

            public StrategyBrain(int level, bool legacy, ReservePolicy reserves)
            {
                Skill = new StrategySkill(level);
                Legacy = legacy;
                Operations = new OperationsPlan(reserves);
            }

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
        bool AdaptiveStrategy => ReplayVersion >= Tape.AdaptiveStrategyVersion;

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
                brain.NextThink=Tick+(brain.Legacy ? 12-brain.Skill.Level : brain.Skill.DecisionTicks);
                if (!brain.Tuned)
                {
                    brain.Tuning=Mods.AI(this,player.Seat.Faction);
                    brain.Tuned=true;
                }
                StrategySurvey(player,brain);
                Vector2 home=strategyStarts[player.Id], enemy=StrategyEnemyHome(player.Id);
                StrategyAssess(player,brain,home,enemy);
                bool wave=StrategyRaiderSeat(player.Id);
                if (!brain.Legacy) StrategyIntelligence(player,brain,home,enemy,wave);
                bool naval=brain.Count(Role.Factory,Branch.Naval)>0 || brain.Sea>0 ||
                    Config.Map==MapKind.Islands || Config.Map==MapKind.Archipelago || Config.Map==MapKind.Strait ||
                    Config.Map==MapKind.Delta || Config.Map==MapKind.Estuary || Config.Map==MapKind.Custom ||
                    Config.Map==MapKind.Procedural || Map.NavalChart ||
                    Map.Kind is MapKind.Procedural or MapKind.Ares or MapKind.Nix or MapKind.Pelagos;
                if (naval && Tick>=brain.NextCoast)
                {
                    brain.NextCoast=Tick+200;
                    brain.Coastal=StrategyCoastalPoint(brain,home,enemy,out brain.Coast);
                }
                if (!wave)
                {
                    StrategyPlanIndustry(player,brain,home,enemy);
                    StrategyFactories(player,brain);
                    StrategyFerry(player,brain,home,enemy);
                    StrategyMissiles(player,brain);
                }
                if (brain.Legacy) LegacyTactics(player,brain,home,enemy);
                else StrategyOrders(brain,home,enemy,wave);
            }
        }

        void StrategyTutorial(Player player,StrategyBrain brain)
        {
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
            brain.Economy.Reset(player,AdaptiveStrategy);
            foreach (var unit in Units)
            {
                if (unit.Dead || unit.Owner<0 || unit.Carrier!=0) continue;
                if (unit.Owner==player.Id)
                {
                    StrategyObserveProject(brain.Economy,unit);
                    brain.CountSpec(unit.Def);
                    foreach (var order in unit.Orders)
                    {
                        if (order.Kind!=ActionKind.Build || !Specs.TryGetValue(order.Text,out var build)) continue;
                        brain.Sites.Add(order.Pos);
                        if (order.Target==0)
                        {
                            brain.CountSpec(build);
                            brain.Economy.Pending(build,Config.Income);
                        }
                    }
                    if (!unit.Ready) continue;
                    if (unit.Def.Builder) brain.Workers.Add(unit);
                    if (unit.Def.Factory!=Branch.None)
                    {
                        brain.Factories.Add(unit);
                        foreach (var id in unit.Queue)
                            if (Specs.TryGetValue(id,out var making)) brain.CountSpec(making);
                    }
                    if (unit.Def.AmmoMax>0) brain.Launchers.Add(unit);
                    if (unit.Def.Building || unit.Def.Builder ||
                        (unit.Def.Guns.Length==0 && unit.Role!=Role.Scout && unit.Role!=Role.Transport && unit.Role!=Role.Shield &&
                        !(unit.Def.Id is "2.arty1" or "2.mobilesonar2" or "3.mobilejammer2" or "1.mobilejammer2"))) continue;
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
                }
            }
        }

        static bool StrategySea(Layer layer) => layer==Layer.Naval || layer==Layer.Sub;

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
                if (StrategyClaimed(brain,deposit.Pos,4) || (StrategyUnsafe(brain,deposit.Pos) || !StrategySiteFree(player.Id,extractor,deposit.Pos))) continue;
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
                    if (brain.Economy.Fund(mass,energy,work,Mathf.Max(12,launcher.Def.Power)))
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
                    if (!brain.Legacy)
                    {
                        if (gun.Kind==ShotKind.Nuke && EliteIntercepted(brain.Operations,target.Pos)) continue;
                        value+=EliteObjectiveValue(target.Def,brain.Operations.Rule)*20;
                        if (target.Id==brain.Operations.Finish) value+=50000;
                    }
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
