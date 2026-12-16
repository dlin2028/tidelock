using System;
using UnityEngine;

namespace Tide
{
    public partial class World
    {
        ScenarioDefinition strategyScenario;
        ScenarioWave[] strategyWaves=Array.Empty<ScenarioWave>();
        int strategyNextWave, strategyObjective, strategyDoomed;
        int strategyHoldSeconds;
        int strategySurvivalWave;
        Vector2 strategyDestination;
        readonly int[] strategyWaveTimes={25,55,88,124,163,201,224};
        public string ObjectiveText { get; private set; }="";
        public Vector2 ObjectivePosition { get; private set; }
        public bool HasObjectivePosition { get; private set; }
        public int ObjectiveSeconds => strategyHoldSeconds>0 ? Mathf.Max(0,strategyHoldSeconds-Tick/10) : 0;

        bool StrategySurvival => Config.Mode==Rule.Survival || Config.Mode==Rule.Campaign && Config.Mission==2;
        int StrategyDefenderTeam => strategyScenario?.Team ?? Players[0].Seat.Team;
        bool StrategyRaiderSeat(int seat)
        {
            return StrategySurvival && Players[seat].Seat.AI && Players[seat].Seat.Team!=Players[0].Seat.Team;
        }

        void StrategyBeginMission()
        {
            if (Players.Length==0) return;
            if (StoryCampaign)
            {
                BeginOperation();
                return;
            }
            if (Config.Mode==Rule.Campaign)
            {
                int mission=Mathf.Clamp(Config.Mission,0,Campaign.LegacyBriefs.Length-1);
                ObjectiveText=Campaign.LegacyBriefs[mission];
                if (mission==1)
                    StrategyBeginConvoy();
                else if (mission==3)
                    StrategyBeginOrison();
            }
            if (StrategySurvival)
            {
                strategyHoldSeconds=240;
                ObjectiveText="Keep an allied commander operational until the evacuation window.";
            }
            if (Config.Mode==Rule.Scenario || Config.Mode==Rule.Campaign)
            {
                var custom=ScenarioDefinition.Read(Config.Scenario);
                if (custom!=null)
                {
                    strategyScenario=custom;
                    strategyObjective=0;
                }
                if (strategyScenario!=null)
                    StrategyBeginCustom();
                else if (Config.Mode==Rule.Scenario && !string.IsNullOrWhiteSpace(Config.Scenario))
                    ObjectiveText="Scenario could not be loaded. Destroy the opposing commanders.";
            }
            if (!string.IsNullOrEmpty(ObjectiveText)) StrategyTell(-1,ObjectiveText,strategyStarts[0]);
        }

        int StrategyFirstOpponent(int team)
        {
            for (int i=0;i<Players.Length;i++)
                if (Players[i].Seat.Team!=team) return i;
            return -1;
        }

        void StrategyBeginConvoy()
        {
            int opponent=StrategyFirstOpponent(Players[0].Seat.Team);
            if (opponent<0) return;

            Vector2 start=strategyStarts[0], remote=strategyStarts[opponent];
            Vector2 destination=remote+(start-remote).normalized*26;
            int faction=Players[0].Seat.Faction;
            Spec engineer=Find(faction,Role.Engineer,1,Branch.Land);
            Unit courier=StrategyPlaceStarter(0,engineer,start+new Vector2(0,-8),12);
            StrategyPlaceStarter(0,Find(faction,Role.Transport,1,Branch.Air),start+new Vector2(0,-14),14);
            var frigate=StrategyFactionSpec(0,Role.Frigate,1,Branch.Naval);
            if (frigate!=null && StrategyWaterPoint(remote,start,85,frigate.Radius,Layer.Naval,out var slip))
            {
                StrategyPlaceStarter(0,frigate,slip,12);
                StrategyPlaceStarter(0,StrategyFactionSpec(0,Role.Submarine,1,Branch.Naval),slip,28);
            }
            if (courier==null) return;

            strategyScenario=new ScenarioDefinition
            {
                Title=Campaign.Names[1], Brief=Campaign.LegacyBriefs[1], Goal=ScenarioGoal.Escort,
                Team=Players[0].Seat.Team, TargetSeat=0, Radius=16, Destination=destination,
                ObjectiveSpec=courier.Def.Id
            };
            if (StrategyFindSite(courier.Def,destination,28,false,out var clear)) strategyScenario.Destination=clear;
            strategyObjective=courier.Id;
            if (!StoryCampaign) StrategyTell(0,"Escort engineer marked.",courier.Pos,true);
        }

        void StrategyBeginOrison()
        {
            int opponent=StrategyFirstOpponent(Players[0].Seat.Team);
            if (opponent<0) return;
            Vector2 home=strategyStarts[opponent];
            int faction=Players[opponent].Seat.Faction;
            Spec objective=Find(faction,Role.Reactor,4) ?? Find(faction,Role.Generator,1);
            Unit target=StrategyPlaceStarter(opponent,objective,home+new Vector2(3,-19),30);
            if (target==null) return;

            var shield=StrategyPlaceStarter(opponent,StrategyFactionSpec(opponent,Role.Shield,2),home+new Vector2(8,-14),16);
            if (Operation!=null) Operation.Shield=shield?.Id ?? 0;
            StrategyPlaceStarter(opponent,StrategyFactionSpec(opponent,Role.Turret,2),home+new Vector2(-10,-23),16);
            StrategyPlaceStarter(opponent,StrategyFactionSpec(opponent,Role.Turret,2),home+new Vector2(13,-23),16);
            strategyScenario=new ScenarioDefinition
            {
                Title=Campaign.Names[3], Brief=Campaign.LegacyBriefs[3], Goal=ScenarioGoal.Destroy,
                Team=Players[0].Seat.Team, TargetSeat=opponent, ObjectiveSpec=target.Def.Id,
                Elimination=Rule.Annihilation
            };
            strategyObjective=target.Id;
        }

        void StrategyBeginCustom()
        {
            if (!string.IsNullOrWhiteSpace(strategyScenario.Brief)) ObjectiveText=strategyScenario.Brief;
            else if (string.IsNullOrEmpty(ObjectiveText)) ObjectiveText=strategyScenario.Title;
            if (strategyScenario.Units!=null)
                foreach (var deployment in strategyScenario.Units)
                    StrategyCustomSpawn(deployment,false);
            if (strategyScenario.Waves!=null)
            {
                var valid=new System.Collections.Generic.List<ScenarioWave>();
                foreach (var wave in strategyScenario.Waves)
                    if (wave!=null && wave.Second>=0) valid.Add(wave);
                strategyWaves=valid.ToArray();
                for (int i=1;i<strategyWaves.Length;i++)
                {
                    var wave=strategyWaves[i];
                    int j=i;
                    while (j>0 && strategyWaves[j-1].Second>wave.Second)
                        strategyWaves[j]=strategyWaves[--j];
                    strategyWaves[j]=wave;
                }
            }
            if (strategyScenario.Goal==ScenarioGoal.Hold)
                strategyHoldSeconds=Mathf.Clamp(strategyScenario.Seconds,1,86400);
            if (strategyScenario.Goal!=ScenarioGoal.Destroy && strategyScenario.Goal!=ScenarioGoal.Escort) return;
            if (strategyObjective==0)
            {
                foreach (var unit in Units)
                {
                    if (unit.OriginalOwner!=strategyScenario.TargetSeat || unit.Dead) continue;
                    if (string.IsNullOrEmpty(strategyScenario.ObjectiveSpec) ? unit.Role!=Role.Commander :
                        unit.Def.Id!=strategyScenario.ObjectiveSpec) continue;
                    strategyObjective=unit.Id;
                    break;
                }
            }
            if (strategyObjective==0)
            {
                strategyScenario.Goal=ScenarioGoal.Eliminate;
                ObjectiveText="Scenario objective is missing. Destroy the opposing forces.";
                return;
            }
            strategyDestination=Map.Clamp(strategyScenario.Destination);
            ObjectivePosition=strategyScenario.Goal==ScenarioGoal.Escort ? strategyDestination : Get(strategyObjective).Pos;
            HasObjectivePosition=true;
            StrategyTell(-1,strategyScenario.Goal==ScenarioGoal.Escort ? "Delivery beacon" : "Mission target",ObjectivePosition,true);
        }

        void StrategyTell(int owner,string text,Vector2 pos,bool ping=false)
        {
            if (owner>=0)
                Notify(owner,text,pos,ping);
            else
                for (int i=0;i<Players.Length;i++) Notify(i,text,pos,ping);
        }

        void StrategyCustomSpawn(ScenarioUnit deployment,bool advance)
        {
            if (deployment==null || deployment.Seat<0 || deployment.Seat>=Players.Length ||
                Players[deployment.Seat].Out || string.IsNullOrEmpty(deployment.Spec) ||
                !Specs.TryGetValue(deployment.Spec,out var spec) || spec.Debris || !Allowed(spec)) return;
            for (int i=0;i<Mathf.Clamp(deployment.Count,0,200);i++)
            {
                Vector2 ideal=deployment.Position+StrategyPolar(i*137.508f,Mathf.Sqrt(i)*spec.Radius*1.8f);
                var unit=StrategyPlaceStarter(deployment.Seat,spec,ideal,24);
                if (unit!=null && advance && !spec.Building && !spec.Builder && Players[deployment.Seat].Seat.AI)
                    StrategySend(unit,ActionKind.Advance,StrategyEnemyHome(deployment.Seat));
            }
        }

        void StrategyWaves()
        {
            while (strategyNextWave<strategyWaves.Length && Tick/10>=strategyWaves[strategyNextWave].Second)
            {
                var wave=strategyWaves[strategyNextWave++];
                if (wave.Units==null) continue;
                foreach (var deployment in wave.Units) StrategyCustomSpawn(deployment,true);
            }
            if (!StrategySurvival || strategySurvivalWave>=strategyWaveTimes.Length || Tick/10<strategyWaveTimes[strategySurvivalWave]) return;
            int level=++strategySurvivalWave;
            for (int owner=0;owner<Players.Length;owner++)
            {
                if (!StrategyRaiderSeat(owner) || Players[owner].Out) continue;
                Vector2 home=StrategyEnemyHome(owner);
                Vector2 camp=strategyStarts[owner];
                Vector2 direction=(camp-home).normalized;
                Vector2 ingress=home+direction*Mathf.Min((camp-home).magnitude*.50f,85+level*3);
                int amount=3+2*level+2*Mathf.Clamp(Config.Difficulty,0,3);
                for (int i=0;i<amount;i++)
                {
                    Role role=StrategyRaiderRole(level,i,out var branch);
                    int tier=level>=6 && (role==Role.Heavy || role==Role.Fighter) ? 3 : level>=3 ? 2 : 1;
                    Spec spec=StrategyFactionSpec(owner,role,tier,branch) ?? StrategyFactionSpec(owner,role,1,branch);
                    if (spec==null) continue;
                    Vector2 pos=ingress+StrategyPolar(i*137.508f,4+Mathf.Sqrt(i)*spec.Radius*2);
                    var unit=StrategyPlaceStarter(owner,spec,pos,30);
                    if (unit==null) unit=StrategyPlaceStarter(owner,spec,camp+StrategyPolar(i*137.508f,14),24);
                    if (unit!=null && unit.Layer!=Layer.Naval && unit.Layer!=Layer.Sub)
                        StrategySend(unit,ActionKind.Advance,home);
                }
                StrategyTell(-1,"Incoming wave "+level+" of "+strategyWaveTimes.Length,ingress,true);
            }
        }

        static Role StrategyRaiderRole(int wave,int index,out Branch branch)
        {
            branch=Branch.Land;
            if (wave>=2 && index%5==0)
            {
                branch=Branch.Air;
                return wave>=4 && index%10==0 ? Role.Gunship : Role.Bomber;
            }
            if (wave>=3 && index%5==1)
            {
                branch=Branch.Naval;
                return wave>=5 && index%10==1 ? Role.Destroyer : Role.Frigate;
            }
            if (index%5==2) return Role.Artillery;
            if (index%6==3) return Role.AA;
            return wave>=4 ? Role.Heavy : Role.Tank;
        }

        public void Defeat(int player)
        {
            if (player<0 || player>=Players.Length || Players[player].Out) return;
            var defeated=Players[player];
            defeated.Out=true;
            int successor=-1;
            if (Config.Inherit==Inheritance.FullShare)
            {
                for (int i=0;i<Players.Length;i++)
                {
                    if (i==player || Players[i].Out || (strategyDoomed&(1<<i))!=0 || !Allies(i,player) || CampaignSupport(i)) continue;
                    if (successor<0 || Players[i].Count<Players[successor].Count) successor=i;
                }
            }
            int end=Units.Count;
            for (int i=0;i<end;i++)
            {
                var unit=Units[i];
                if (unit.Dead) continue;
                if (unit.Owner!=player && (Config.Inherit!=Inheritance.UntilDeath || unit.OriginalOwner!=player)) continue;
                if (successor>=0) Transfer(unit,successor);
                else Kill(unit,-1);
            }
            string name=string.IsNullOrWhiteSpace(defeated.Seat.Name) ? "Commander "+(player+1) : defeated.Seat.Name;
            StrategyTell(-1,name+" has been defeated.",strategyStarts[player]);
        }

        public void Victory()
        {
            if (Winner!=-1 || Players.Length==0) return;
            Mods.Victory(this);
            if (Winner!=-1 || Config.Mode==Rule.Sandbox) return;
            Rule rule=Config.Mode;
            if (rule==Rule.Scenario || rule==Rule.Campaign)
                rule=strategyScenario?.Elimination ?? Rule.Assassination;
            if (StrategySurvival) rule=Rule.Assassination;
            if (rule!=Rule.Annihilation && rule!=Rule.Supremacy) rule=Rule.Assassination;

            strategyDoomed=0;
            int supremacy=0;
            if (rule==Rule.Supremacy)
                foreach (var unit in Units)
                    if (!unit.Dead && unit.Owner>=0 && (unit.Def.Builder || unit.Def.Factory!=Branch.None))
                        supremacy|=1<<unit.Owner;
            for (int i=0;i<Players.Length;i++)
            {
                var player=Players[i];
                if (player.Out || StrategyRaiderSeat(i) || CampaignSupport(i)) continue;
                bool lose=rule==Rule.Annihilation ? player.Count<=0 :
                    rule==Rule.Supremacy ? (supremacy&(1<<i))==0 : Get(player.Commander)==null;
                if (lose) strategyDoomed|=1<<i;
            }

            var objectiveUnit=strategyObjective!=0 ? Get(strategyObjective) : null;
            for (int i=0;i<Players.Length;i++)
                if ((strategyDoomed&(1<<i))!=0) Defeat(i);
            strategyDoomed=0;

            if (Operation!=null)
            {
                UpdateOperation();
                return;
            }

            bool timed=StrategySurvival || strategyScenario?.Goal==ScenarioGoal.Hold;
            bool custom=timed || strategyScenario?.Goal==ScenarioGoal.Destroy || strategyScenario?.Goal==ScenarioGoal.Escort;
            if (custom)
            {
                bool live=false;
                int rival=-2;
                for (int i=0;i<Players.Length;i++)
                {
                    if (Players[i].Out) continue;
                    if (Players[i].Seat.Team==StrategyDefenderTeam) live=true;
                    else if (rival<0) rival=Players[i].Seat.Team;
                }
                if (!live)
                {
                    Winner=rival;
                    return;
                }
                if (timed && Tick/10>=strategyHoldSeconds ||
                    strategyScenario?.Goal==ScenarioGoal.Destroy && objectiveUnit==null)
                {
                    Winner=StrategyDefenderTeam;
                    return;
                }
                if (strategyScenario?.Goal==ScenarioGoal.Escort)
                {
                    if (objectiveUnit==null || objectiveUnit.Dead || objectiveUnit.Owner<0 ||
                        Players[objectiveUnit.Owner].Seat.Team!=StrategyDefenderTeam) Winner=rival;
                    else if (objectiveUnit.Carrier==0 &&
                        (objectiveUnit.Pos-strategyDestination).sqrMagnitude<=Mathf.Pow(Mathf.Max(2,strategyScenario.Radius),2))
                        Winner=StrategyDefenderTeam;
                }
                return;
            }

            int team=-1;
            foreach (var player in Players)
            {
                if (player.Out) continue;
                if (team>=0 && team!=player.Seat.Team) return;
                team=player.Seat.Team;
            }
            Winner=team<0 ? -2 : team;
        }
    }
}
