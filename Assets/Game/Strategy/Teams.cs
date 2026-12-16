using UnityEngine;

namespace Tide
{
    public enum TeamDuty { Frontline, Air, Navy, Economy, Expansion, Experimental, Artillery, Support, Intelligence }

    public partial class World
    {
        const int StrategyDutyCount=9;
        readonly float[,] strategyTeamScores=new float[16,StrategyDutyCount];

        public bool CanReadNotice(Notice notice,int viewer)
            => viewer<0 || notice.Owner<0 || Allies(viewer,notice.Owner);

        public int TeamVolleyTick(int player,Unit target,Vector2 location)
        {
            int scheduled=Tick+30;
            foreach (var unit in Units)
            {
                if (!unit.Ready || !Allies(unit.Owner,player)) continue;
                foreach (var order in unit.Orders)
                {
                    if (order.Kind!=ActionKind.Coordinate || order.Started<=Tick || order.Started>=scheduled) continue;
                    if (target!=null ? order.Target!=target.Id : order.Target!=0 || (order.Pos-location).sqrMagnitude>4) continue;
                    scheduled=order.Started;
                }
            }
            return scheduled;
        }

        public TeamDuty GetTeamRole(int seat)
        {
            if (seat<0 || seat>=Players.Length) return TeamDuty.Frontline;
            RefreshTeamScores();
            return StrategyStrongestDuty(seat);
        }

        int strategyTeamScoresAt=-1;
        void RefreshTeamScores()
        {
            if (strategyTeamScoresAt==Tick) return;
            strategyTeamScoresAt=Tick;
            System.Array.Clear(strategyTeamScores,0,strategyTeamScores.Length);
            foreach (var unit in Units)
            {
                if (unit.Dead || unit.Owner<0 || Players[unit.Owner].Out || unit.Progress<.2f) continue;
                StrategyScoreTeamUnit(unit);
            }
        }

        TeamDuty StrategyStrongestDuty(int seat)
        {
            int best=0;
            for (int i=1;i<StrategyDutyCount;i++)
                if (strategyTeamScores[seat,i]>strategyTeamScores[seat,best]) best=i;
            return (TeamDuty)best;
        }

        void StrategyScoreTeamUnit(Unit unit)
        {
            Spec spec=unit.Def;
            Role role=spec.Role;
            int seat=unit.Owner;
            float weight=Mathf.Clamp01(unit.Progress)*(1+(spec.Tier-1)*.36f);
            float frontierDistance=(unit.Pos-strategyStarts[seat]).sqrMagnitude;
            void Score(TeamDuty duty,float points) => strategyTeamScores[seat,(int)duty]+=points*weight;

            if (spec.Factory==Branch.Air) Score(TeamDuty.Air,5);
            if (spec.Factory==Branch.Naval) Score(TeamDuty.Navy,6);
            if (role==Role.Fighter || role==Role.Bomber || role==Role.Gunship || role==Role.TorpedoBomber)
                Score(TeamDuty.Air,2.7f);
            if (StrategySea(spec.Layer) && !spec.Building && !spec.Builder) Score(TeamDuty.Navy,3.6f);
            if (role==Role.Commander || !spec.Builder && !spec.Building && spec.Guns.Length>0 &&
                !StrategySea(spec.Layer) && spec.Layer!=Layer.Air && role!=Role.Artillery)
                Score(TeamDuty.Frontline,2);

            if (role==Role.Extractor || role==Role.Fabricator || role==Role.Generator || role==Role.Hydro || role==Role.Reactor)
                Score(TeamDuty.Economy,1.4f+Mathf.Min(10,spec.MassIn*.55f+spec.EnergyIn*.025f));
            if (frontierDistance>48*48 && (role==Role.Extractor || role==Role.Engineer || spec.Factory==Branch.Land && spec.Building))
                Score(TeamDuty.Expansion,6);
            if (spec.Tier==4) Score(TeamDuty.Experimental,9+Mathf.Min(12,Mathf.Sqrt(spec.Mass/50)));
            if (role==Role.Artillery || role==Role.Supergun)
            {
                float range=StrategyRange(unit);
                Score(TeamDuty.Artillery,range>=85 ? 10+Mathf.Min(19,range*.042f) : 2);
            }

            if (role==Role.Shield || role==Role.Station || role==Role.Transport || role==Role.Staging ||
                spec.Builder && (unit.First?.Kind==ActionKind.Repair || unit.First?.Kind==ActionKind.Assist))
                Score(TeamDuty.Support,4);
            if (role==Role.Radar || role==Role.Sonar || role==Role.Omni || role==Role.Jammer || role==Role.Stealth)
                Score(TeamDuty.Intelligence,1.5f+Mathf.Min(8,(spec.Radar+spec.Sonar+spec.Omni+spec.Jamming+spec.Veil)*.04f));
        }
    }
}
