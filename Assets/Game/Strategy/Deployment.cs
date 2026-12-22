using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public partial class World
    {
        readonly Dictionary<(int,Role,int,Branch),Spec> strategySpecCache=new Dictionary<(int,Role,int,Branch),Spec>();
        Vector2[] strategyStarts;
        StrategyBrain[] strategyBrains;

        Spec StrategySpec(int faction, Role role, int tier=1, Branch branch=Branch.None)
        {
            var key=(faction,role,tier,branch);
            if (!strategySpecCache.TryGetValue(key,out var spec))
            {
                spec=faction==2 && tier==1 && role==Role.Artillery && branch==Branch.Land
                    ? Specs["2.arty1"] : Find(faction,role,tier,branch);
                if (spec!=null && !Allowed(spec)) spec=null;
                if (spec==null)
                {
                    foreach (var entry in Specs)
                    {
                        Spec candidate=entry.Value;
                        if (candidate.Faction!=faction || candidate.Role!=role || candidate.Tier!=tier || !Allowed(candidate)) continue;
                        if (branch==Branch.None || candidate.Factory==branch || candidate.MadeAtBranch(branch))
                        {
                            spec=candidate;
                            break;
                        }
                    }
                }
                strategySpecCache[key]=spec;
            }
            return spec;
        }

        public void Deploy()
        {
            strategyStarts=new Vector2[Players.Length];
            strategyBrains=new StrategyBrain[Players.Length];
            for (int i=0;i<Players.Length;i++)
            {
                var player=Players[i];
                int spawn=player.Seat.Spawn;
                if (spawn<0 || spawn>=Map.Starts.Length) spawn=i;
                Vector2 start=spawn<Map.Starts.Length ? Map.Starts[spawn] :
                    new Vector2(Size*.5f,Size*.5f)+StrategyPolar(i*137.508f,Size*.28f);
                strategyStarts[i]=start;
                // Earlier recordings recompute the original controller's decisions.
                bool legacy = ReplayVersion < Tape.UnifiedStrategyVersion &&
                    (ReplayVersion < 59 || StrategyLevel < 3 || !player.Seat.AI || tutorialOpponent || StrategyRaiderSeat(i));
                var reserves = ReservePolicy.Fixed;
                if (ReplayVersion >= Tape.PercentageReserveVersion)
                    reserves = ReservePolicy.Percentage;
                else if (ReplayVersion >= Tape.OpportunityVersion && ReplayVersion < Tape.ReserveStrategyVersion &&
                    !StrategyRaiderSeat(i))
                    reserves = ReservePolicy.DefenseFirst;
                strategyBrains[i] = new StrategyBrain(StrategyLevel, legacy, reserves);
            }
            for (int i=0;i<Config.Seats.Length;i++)
            {
                if (StrategyRaiderSeat(i)) continue;
                StrategyDeployBase(i,strategyStarts[i]);
            }
            StrategyBeginMission();
        }

        static Vector2 StrategyPolar(float degrees,float distance)
        {
            float angle=degrees*Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(angle),Mathf.Cos(angle))*distance;
        }

        Spec StrategyFactionSpec(int owner,Role role,int tier=1,Branch branch=Branch.None)
            => StrategySpec(Players[owner].Seat.Faction,role,tier,branch);

        void StrategyDeployBase(int owner,Vector2 home)
        {
            Player player=Players[owner];
            Spec commander=Find(player.Seat.Faction,Role.Commander) ?? Find(0,Role.Commander);
            Unit unit=StrategyPlaceStarter(owner,commander,home,24);
            if (unit!=null) player.Commander=unit.Id;
            if (Config.Army<=0) return;

            var nearby=new List<Deposit>();
            foreach (var deposit in Map.Deposits)
                if ((deposit.Pos-home).sqrMagnitude<=60*60) nearby.Add(deposit);
            nearby.Sort((a,b) =>
            {
                int c=(a.Pos-home).sqrMagnitude.CompareTo((b.Pos-home).sqrMagnitude);
                if (c!=0) return c;
                c=a.Pos.x.CompareTo(b.Pos.x);
                return c==0 ? a.Pos.y.CompareTo(b.Pos.y) : c;
            });
            Spec extractor=StrategyFactionSpec(owner,Role.Extractor);
            int extractors=0;
            foreach (var deposit in nearby)
            {
                if (extractors>=2) break;
                if (deposit.Kind==DepositKind.Mass && StrategyPlaceStarter(owner,extractor,deposit.Pos,0)!=null)
                    extractors++;
            }

            StrategyPlaceStarter(owner,StrategyFactionSpec(owner,Role.Factory,1,Branch.Land),home+new Vector2(-11,-5),16);
            StrategyPlaceStarter(owner,StrategyFactionSpec(owner,Role.Generator),home+new Vector2(-11,-13),12);
            StrategyPlaceStarter(owner,StrategyFactionSpec(owner,Role.Generator),home+new Vector2(-17,-13),12);
            StrategyPlaceStarter(owner,StrategyFactionSpec(owner,Role.Radar),home+new Vector2(11,-11),12);
            if (tutorialOpponent && player.Seat.AI)
            {
                for (int j=0;j<2;j++)
                    StrategyPlaceStarter(owner,StrategyFactionSpec(owner,Role.Tank,1,Branch.Land),home+new Vector2(-2+j*4,8),8);
                return;
            }
            StrategyPlaceStarter(owner,StrategyFactionSpec(owner,Role.Turret),home+new Vector2(-11,15),12);
            StrategyPlaceStarter(owner,StrategyFactionSpec(owner,Role.Turret),home+new Vector2(11,15),12);
            StrategyPlaceStarter(owner,StrategyFactionSpec(owner,Role.Engineer),home+new Vector2(-4,-4),8);
            StrategyPlaceStarter(owner,StrategyFactionSpec(owner,Role.Engineer),home+new Vector2(4,-4),8);
            for (int j=0;j<5;j++)
                StrategyPlaceStarter(owner,StrategyFactionSpec(owner,Role.Tank,1,Branch.Land),home+new Vector2(-8+j*4,8),8);
            StrategyPlaceStarter(owner,StrategyFactionSpec(owner,Role.Artillery,1,Branch.Land),home+new Vector2(-6,13),8);
            StrategyPlaceStarter(owner,StrategyFactionSpec(owner,Role.AA,1,Branch.Land),home+new Vector2(6,13),8);
            StrategyPlaceStarter(owner,StrategyFactionSpec(owner,Role.Scout,1,Branch.Land),home+new Vector2(0,17),8);
            StrategyPlaceStarter(owner,StrategyFactionSpec(owner,Role.Fighter,1,Branch.Air),home+new Vector2(-7,19),12);
            StrategyPlaceStarter(owner,StrategyFactionSpec(owner,Role.Bomber,1,Branch.Air),home+new Vector2(7,19),12);

            if (Config.Army<2) return;
            StrategyPlaceStarter(owner,StrategyFactionSpec(owner,Role.Factory,1,Branch.Air),home+new Vector2(11,-6),16);
            StrategyPlaceStarter(owner,StrategyFactionSpec(owner,Role.Staging),home+new Vector2(12,3),12);
            StrategyPlaceStarter(owner,StrategyFactionSpec(owner,Role.EnergyStorage),home+new Vector2(-14,-18),14);
            StrategyPlaceStarter(owner,StrategyFactionSpec(owner,Role.Turret),home+new Vector2(0,21),10);
            foreach (var deposit in nearby)
            {
                if (extractors>=4) break;
                if (deposit.Kind==DepositKind.Mass && StrategyPlaceStarter(owner,extractor,deposit.Pos,0)!=null)
                    extractors++;
            }

            var line=new[] { Role.Tank, Role.Tank, Role.Heavy, Role.AA, Role.Artillery, Role.Scout,
                Role.Engineer, Role.Fighter, Role.Gunship, Role.Bomber };
            int limit=Mathf.Min(Config.Cap, Config.Army>=3 ? 200 : 43);
            int attempts=Config.Army>=3 ? 400 : 65;
            for (int j=0;j<attempts && player.Count<limit;j++)
            {
                Role role=line[j%line.Length];
                var spec=StrategyFactionSpec(owner,role,j%5==2 ? 2 : 1)
                    ?? StrategyFactionSpec(owner,role) ?? StrategyFactionSpec(owner,Role.Tank);
                Vector2 pos=home+StrategyPolar(j*137.508f,10+Mathf.Sqrt(j+1)*2.8f);
                StrategyPlaceStarter(owner,spec,pos,12);
            }
        }

        Unit StrategyPlaceStarter(int owner,Spec spec,Vector2 ideal,float search)
        {
            if (spec==null || Players[owner].Count>=Config.Cap) return null;
            if (!StrategyFindSite(spec,ideal,search,out var pos)) return null;
            var unit=Add(spec,owner,pos);
            if (unit!=null)
            {
                unit.Facing=0;
                if (unit.Mounts!=null)
                    foreach (var mount in unit.Mounts) mount.Yaw=0;
            }
            return unit;
        }

        bool StrategyFindSite(Spec spec, Vector2 ideal, float search, out Vector2 pos)
        {
            pos=spec.Building ? Snap(spec,Map.Clamp(ideal)) : Map.Clamp(ideal);
            if (StrategySiteFits(spec,pos)) return true;
            if (spec.Role==Role.Extractor || spec.Role==Role.Hydro) return false;
            float stride=Mathf.Max(2,Mathf.Min(4,spec.Radius));
            for (float r=stride;r<=search;r+=stride)
            {
                int lanes=Mathf.Max(8,Mathf.CeilToInt(r*6.28f/stride));
                for (int i=0;i<lanes;i++)
                {
                    Vector2 p=Map.Clamp(ideal+StrategyPolar(i*360f/lanes,r));
                    pos=spec.Building ? Snap(spec,p) : p;
                    if (StrategySiteFits(spec,pos)) return true;
                }
            }
            return false;
        }

        bool StrategySiteFits(Spec spec, Vector2 pos)
        {
            if (spec.Building ? !CanPlace(spec,pos) : !Map.Pass(pos,spec.Layer,spec.Radius)) return false;
            if (pos.x<spec.Radius || pos.y<spec.Radius || pos.x>Size-spec.Radius || pos.y>Size-spec.Radius) return false;
            foreach (var unit in Units)
            {
                if (unit.Dead || unit.Carrier!=0 || unit.Def.Debris || (unit.Layer==Layer.Air)!=(spec.Layer==Layer.Air)) continue;
                float d=unit.Def.Radius+spec.Radius+(unit.Def.Building || spec.Building ? 0 : .4f);
                if ((unit.Pos-pos).sqrMagnitude<d*d) return false;
            }
            return true;
        }
    }
}
