using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public readonly struct CampaignMarker
    {
        public readonly string Name;
        public readonly Vector2 Position;
        public readonly float Radius;

        public CampaignMarker(string name, Vector2 position, float radius=0)
        {
            Name=name;
            Position=position;
            Radius=radius;
        }
    }

    public sealed class CampaignOperation
    {
        public readonly List<string> Radio=new List<string>();
        public CampaignMarker Primary, Secondary;
        public bool Bonus;
        internal int Enemy, Stage, Deadline, HeldSince=-1, NextSupply, Shield;
        internal Vector2 First, Second;
    }

    public partial class World
    {
        public CampaignOperation Operation { get; private set; }
        bool StoryCampaign => Config.Mode==Rule.Campaign && (Config.History&CampaignHistory.NinthFerry)!=0;
        // Rook and Vale command small scripted detachments. Neither can inherit
        // a player's army or keep a defeated team in the game.
        bool CampaignSupport(int seat) => StoryCampaign && Config.Mission is 2 or 3 &&
            seat==Players.Length-1 && Players[seat].Seat.AI && Allies(0,seat);

        bool Recovered(CampaignHistory choice) => (Config.History&choice)!=0;

        void Radio(string line) => Operation.Radio.Add(line);

        void SetMissionOrder(string order, CampaignMarker primary, CampaignMarker secondary=default)
        {
            ObjectiveText=order;
            HasObjectivePosition=true;
            ObjectivePosition=primary.Position;
            Operation.Primary=primary;
            Operation.Secondary=secondary;
        }

        void Resolve(bool success, string line)
        {
            Radio(line);
            Winner=Players[success ? 0 : Operation.Enemy].Seat.Team;
        }

        Unit CampaignUnit(int owner, Role role, Vector2 point, int tier=1, Branch branch=Branch.None)
        {
            if (Players[owner].Out) return null;
            var spec=StrategyFactionSpec(owner,role,tier,branch);
            return StrategyPlaceStarter(owner,spec,point,28);
        }

        void AirCover(int owner, Vector2 from, Vector2 to, int size)
        {
            for (int i=0;i<size;i++)
            {
                var craft=i%3==0 ? CampaignUnit(owner,Role.Fighter,from,1,Branch.Air) :
                    CampaignUnit(owner,Role.Gunship,from,2,Branch.Air) ?? CampaignUnit(owner,Role.Bomber,from,1,Branch.Air);
                if (craft!=null) StrategySend(craft,ActionKind.Advance,to);
            }
        }

        // Only deployed forces count. Passengers, buildings and passing aircraft
        // cannot take a pass. Submarines and naval units with amphibious drives
        // count in the channels.
        int Control(Vector2 point, float radius, bool naval, bool friendly=true)
        {
            int count=0;
            foreach (var u in Nearby(point,radius))
            {
                if (!u.Ready || u.Owner<0 || Allies(0,u.Owner)!=friendly || CampaignSupport(u.Owner) ||
                    u.Def.Building || u.Layer==Layer.Air) continue;
                if (naval ? u.Def.MadeAt==Branch.Naval && u.Def.Guns.Length>0 : !StrategySea(u.Layer)) count++;
            }
            return count;
        }

        Vector2 GroundSite(Vector2 aim)
        {
            var tank=Find(Players[0].Seat.Faction,Role.Tank,1,Branch.Land);
            return tank!=null && StrategyFindSite(tank,aim,52,false,out var p) ? p : strategyStarts[0];
        }

        void BeginOperation()
        {
            int enemy=StrategyFirstOpponent(Players[0].Seat.Team);
            if (enemy<0 || Config.Mission<0 || Config.Mission>=Campaign.Names.Length) return;
            var op=Operation=new CampaignOperation { Enemy=enemy };
            Vector2 home=strategyStarts[0], far=strategyStarts[enemy];
            Vector2 front=(far-home).normalized;
            Vector2 side=new Vector2(-front.y,front.x);
            int wing=Players.Length-1;
            switch (Config.Mission)
            {
                case 0:
                    CampaignUnit(0,Role.Scout,home,1,Branch.Air);
                    op.First=Vector2.Lerp(home,far,.45f)+side*42;
                    SetMissionOrder("Reach the recorder with any unit for air support, or strike Vigil directly.",
                        new CampaignMarker("Recorder",op.First,22),new CampaignMarker("Vigil",far));
                    Radio("Rook   /   Nine missed roll call. Fly a scout over the wreck and bring me its last transmission.");
                    break;

                case 1:
                    StrategyBeginConvoy();
                    var courier=Get(strategyObjective);
                    if (courier==null) { DirectAssault(); break; }
                    strategyDestination=strategyScenario.Destination;
                    if (Recovered(CampaignHistory.Manifest))
                        AirCover(0,home,strategyDestination,3);
                    Radio(Recovered(CampaignHistory.Manifest)
                        ? "Rook   /   The recording gave us a patrol gap. My wing is crossing with Nia."
                        : "Nia   /   The glass is in my pack. Put me down at the beacon, even if the harbor lights go out.");
                    ConvoyTask(courier);
                    break;

                case 2:
                    strategyHoldSeconds=240;
                    var mast=CampaignSupport(wing) ? CampaignUnit(wing,Role.Radar,home+front*29+side*9) : null;
                    if (mast!=null)
                    {
                        strategyObjective=mast.Id;
                        mast.HP=mast.MaxHP*.23f;
                        mast.Off=true;
                        op.Deadline=900;
                        Radio("Rook   /   My pilots are running on fumes. Repair my mast and keep it standing for their approach.");
                    }
                    Holdfast();
                    break;

                case 3:
                    StrategyBeginOrison();
                    var reactor=Get(strategyObjective);
                    if (reactor==null) { DirectAssault(); break; }
                    op.First=GroundSite(home+front*62-side*47);
                    if (CampaignSupport(wing)) AirCover(wing,home+front*25,op.First,5);
                    Radio("Vale   /   My pilots will cover the flank. Destroy the reactor. Leave the signal line alone.");
                    Orison(0,reactor);
                    break;

                case 4:
                    BeginBlockade(home,far);
                    break;

                case 5:
                    // Viridia rotates with the seed. Its two outer passes lie on
                    // either side of the long axis between the starting banks.
                    Vector2 across=Mathf.Abs(front.x)>Mathf.Abs(front.y) ? Vector2.up : Vector2.right;
                    Vector2 center=Vector2.one*Size*.5f;
                    op.First=GroundSite(center+across*Size*.29f);
                    op.Second=GroundSite(center-across*Size*.29f);
                    var exchange=CampaignUnit(enemy,Role.Radar,center,2) ?? CampaignUnit(enemy,Role.Radar,center);
                    strategyObjective=exchange?.Id ?? 0;
                    foreach (var pass in new[] {op.First,op.Second})
                    {
                        CampaignUnit(enemy,Role.Tank,pass,1,Branch.Land);
                        CampaignUnit(enemy,Role.Tank,pass,1,Branch.Land);
                    }
                    for (int i=0;i<2;i++) CampaignUnit(0,Role.Transport,home,1,Branch.Air);
                    SetMissionOrder("Send ground units through both outer passes. Take either one first.",
                        new CampaignMarker("Bell I",op.First,22),new CampaignMarker("Bell II",op.Second,22));
                    Radio("Nia   /   Sound both bells within 45 seconds of each other and Rook can slip past their patrols.");
                    break;

                case 6:
                    var uplink=CampaignUnit(enemy,Role.Radar,Vector2.Lerp(home,far,.53f)+side*53);
                    strategyObjective=uplink?.Id ?? 0;
                    if (uplink!=null)
                    {
                        SetMissionOrder("Capture the uplink for 45 extra seconds, or destroy it to trace Vale.",
                            new CampaignMarker("Uplink",uplink.Pos));
                        Radio("Nia   /   Let the engineers take it intact and I can delay his broadcast. Hold your fire near the mast.");
                    }
                    else StartTrace(0,false);
                    break;
            }
        }

        // Some mod packs remove a required blueprint. Keep the operation
        // finishable without silently treating a missing objective as a win.
        void DirectAssault()
        {
            Operation.Stage=-1;
            SetMissionOrder("Destroy the opposing commander.",new CampaignMarker("Enemy base",strategyStarts[Operation.Enemy]));
            Radio("Command   /   Mission equipment unavailable. Fall back to a direct assault.");
        }

        void UpdateOperation()
        {
            int leader=-1;
            for (int i=0;i<Players.Length;i++)
                if (!Players[i].Out && Allies(0,i) && !CampaignSupport(i)) { leader=i; break; }
            if (leader<0)
            {
                Resolve(false,"Command   /   Coalition forces lost. The evacuation has stalled.");
                return;
            }
            var op=Operation;
            Unit commander=Get(Players[op.Enemy].Commander);
            Unit target=Get(strategyObjective);
            if (op.Stage<0)
            {
                if (commander==null) Resolve(true,"Command   /   Enemy command has fallen. Passage secured.");
                return;
            }
            switch (Config.Mission)
            {
                case 0:
                    if (commander==null)
                    {
                        Resolve(true,op.Bonus
                            ? "Nia   /   I know that voice on the recording. My brother worked the ramp on Nine."
                            : "Nia   /   We lost the recording. If Nine sailed empty, why did the port charge for 312 meals?");
                        break;
                    }
                    if (!op.Bonus)
                    {
                        foreach (var unit in Nearby(op.First,22))
                        {
                            if (!unit.Ready || unit.Def.Building || !Allies(0,unit.Owner)) continue;
                            op.Bonus=true;
                            break;
                        }
                        if (!op.Bonus) break;
                        Radio("Rook   /   Three hundred and twelve aboard. I have Vigil's position. My planes are on their way.");
                        AirCover(leader,strategyStarts[leader],commander.Pos,4);
                    }
                    SetMissionOrder("Destroy Vigil's commander. The recorder is tracking the rig.",
                        new CampaignMarker("Vigil",commander.Pos));
                    break;
                case 1:
                    if (target==null || !Allies(0,target.Owner))
                        Resolve(false,"Rook   /   Nia's signal is gone. We lost our only copy of the ledger.");
                    else if (target.Ready && (target.Pos-strategyDestination).sqrMagnitude<=16*16)
                        Resolve(true,"Nia   /   The names are here, filed under freight. Rook, check the camp at Holdfast.");
                    else ConvoyTask(target);
                    break;
                case 2: Holdfast(); break;
                case 3: Orison(leader,target); break;
                case 4: Blockade(leader); break;
                case 5: Bells(leader,target); break;
                case 6: RollCall(leader,commander,target); break;
            }
        }

        void ConvoyTask(Unit courier)
        {
            var lift=Get(courier.Carrier);
            if (lift!=null && Operation.Stage==0)
            {
                Operation.Stage=1;
                Radio("Nia   /   I'm aboard. The harbor patrol can see us now. Send the fighters ahead.");
            }
            SetMissionOrder(lift!=null ? "Unload Nia inside the beacon ring. Losing her ends the mission."
                : "Load Nia into your transport or walk her to the beacon. Keep her alive.",
                new CampaignMarker("Beacon",strategyDestination,16),new CampaignMarker("Nia",lift?.Pos ?? courier.Pos));
        }

        void Holdfast()
        {
            var op=Operation;
            Unit mast=Get(strategyObjective);
            if (op.Stage<2)
            {
                if (mast==null || !Allies(0,mast.Owner) || op.Stage==0 && Tick>=op.Deadline)
                {
                    op.Stage=2;
                    Radio("Rook   /   No signal. I've told the pilots to ditch. Keep a commander alive until the last boat clears.");
                }
                else if (op.Stage==0 && mast.HP>=mast.MaxHP*.8f)
                {
                    mast.Off=false;
                    op.Stage=1;
                    op.Deadline=Tick+450;
                    Radio("Rook   /   I hear them! Forty-five seconds to land. Don't let that mast fall.");
                }
                else if (op.Stage==1 && Tick>=op.Deadline)
                {
                    op.Stage=2;
                    op.Bonus=true;
                    AirCover(mast.Owner,mast.Pos,strategyStarts[0],6);
                    Radio("Rook   /   All six home. They'll cover your base now and fly with us at Orison.");
                }
            }
            if (Tick>=strategyHoldSeconds*10)
                Resolve(true,"Nia   /   We got the camp out. Someone at Orison just sent a message in my brother's code.");
            else if (op.Stage<2)
            {
                int seconds=(op.Deadline-Tick+9)/10;
                string objective=op.Stage==0 ? $"Repair mast to 80% ({(int)(100*mast.HP/mast.MaxHP)}%) in {seconds}s"
                    : $"Protect mast for {seconds}s";
                SetMissionOrder(objective+"  •  Keep a commander alive",new CampaignMarker("Rook",mast.Pos));
            }
            else SetMissionOrder("Keep a commander alive until the evacuation ends.",new CampaignMarker("Camp",strategyStarts[0]));
        }

        void Orison(int leader, Unit reactor)
        {
            var op=Operation;
            if (reactor==null || Allies(0,reactor.Owner))
            {
                Resolve(true,"Nia   /   The reactor hid a departure board. Vale sent Nine's passengers to his fleet at Pelagos.");
                return;
            }
            if (!op.Bonus && Control(op.First,18,false)>0)
            {
                op.Bonus=true;
                var shield=Get(op.Shield);
                if (shield!=null && !Allies(0,shield.Owner)) { shield.Off=true; shield.Shield=0; }
                Radio("Nia   /   I'm inside their grid. Shield link cut. I copied the fleet frequencies for Pelagos.");
            }
            if (op.Stage==0 && (Tick>=300 || reactor.HP<reactor.MaxHP))
            {
                op.Stage=1;
                int wing=Players.Length-1;
                if (CampaignSupport(wing))
                {
                    foreach (var unit in Units)
                    {
                        if (unit.Dead || unit.Owner!=wing) continue;
                        if (unit.OriginalOwner!=wing) { Transfer(unit,leader); continue; }
                        Transfer(unit,op.Enemy);
                        StrategySend(unit,ActionKind.Advance,strategyStarts[leader]);
                    }
                    Players[wing].Out=true;
                }
                Radio("Vale   /   Wing, turn on the coalition. No one takes that ledger off Orison.");
                if (Recovered(CampaignHistory.Pilots))
                {
                    AirCover(leader,strategyStarts[leader],op.First,6);
                    Radio("Rook   /   Vale's wing has turned on us. The pilots you saved are moving to intercept.");
                }
            }
            string order=op.Stage==0 ? "Destroy the reactor." : "Vale's wing is hostile. Destroy the reactor.";
            if (!op.Bonus) order+=" Take the tap by land for intel.";
            SetMissionOrder(order,new CampaignMarker("Reactor",reactor.Pos),op.Bonus ? default : new CampaignMarker("Tap",op.First,18));
        }

        void BeginBlockade(Vector2 home, Vector2 far)
        {
            var op=Operation;
            // Avoid the central reef. Use deep-water searches on the path
            // between islands so either seeded rotation has room for a fleet.
            if (!StrategyWaterPoint(home,Vector2.Lerp(home,far,.33f),65,8,Layer.Sub,out op.First) ||
                !StrategyWaterPoint(far,Vector2.Lerp(home,far,.67f),65,8,Layer.Sub,out op.Second))
            {
                DirectAssault();
                return;
            }
            Vector2 front=(far-home).normalized;
            Vector2 harbor=op.First+new Vector2(-front.y,front.x)*65;
            if (!StrategyWaterPoint(op.First,harbor,60,10,Layer.Sub,out var slip)) slip=op.First;
            CampaignUnit(0,Role.Factory,slip,1,Branch.Naval);
            for (int i=0;i<5;i++) Warship(0,slip,i);
            if (Recovered(CampaignHistory.Signals))
                for (int i=0;i<2;i++) Warship(0,slip,i);
            if (Control(slip,85,true)<2)
            {
                DirectAssault();
                return;
            }
            for (int i=0;i<3;i++) Warship(op.Enemy,op.Second,i,op.First);
            Warship(op.Enemy,op.First,1);
            Radio(Recovered(CampaignHistory.Signals)
                ? "Rook   /   Nia's frequencies fooled two patrols. They're ours now. Take the inner channel first."
                : "Rook   /   Nine is under tow. Bring at least two warships into each ring and outnumber the patrol.");
            Blockade(0);
        }

        void Warship(int owner, Vector2 from, int index, Vector2? to=null)
        {
            Unit ship=index==0 ? CampaignUnit(owner,Role.Destroyer,from,2,Branch.Naval) : null;
            if (ship==null && index%2==1) ship=CampaignUnit(owner,Role.Submarine,from,1,Branch.Naval);
            ship??=CampaignUnit(owner,Role.Frigate,from,1,Branch.Naval) ??
                CampaignUnit(owner,Role.Submarine,from,1,Branch.Naval);
            if (ship!=null && to.HasValue) StrategySend(ship,ActionKind.Advance,to.Value);
        }

        void Blockade(int leader)
        {
            var op=Operation;
            Vector2 zone=op.Stage==0 ? op.First : op.Second;
            const float radius=34;
            int friends=Control(zone,radius,true), rivals=Control(zone,radius,true,false);
            if (friends<2 || friends<=rivals) op.HeldSince=-1;
            else if (op.HeldSince<0) op.HeldSince=Tick;
            int held=op.HeldSince<0 ? 0 : (Tick-op.HeldSince)/10;
            if (held>=12)
            {
                if (op.Stage==1)
                {
                    Resolve(true,"Rook   /   Nine is through. The passengers want to testify. Take us to the bell keepers.");
                    return;
                }
                op.Stage=1;
                op.HeldSince=-1;
                for (int i=0;i<3+StrategyLevel;i++)
                    Warship(op.Enemy,Vector2.Lerp(strategyStarts[op.Enemy],op.Second,.8f),i,op.Second);
                Radio("Rook   /   Inner channel clear. A second patrol is closing on the outer ring. Move the fleet up.");
                Blockade(leader);
                return;
            }
            // If a dock goes down, an island start must still have a way back
            // into the water. This reserve only replaces a lost minimum force.
            if (Tick>=op.NextSupply)
            {
                op.NextSupply=Tick+300;
                int hulls=0;
                foreach (var u in Units)
                    if (u.Ready && Allies(0,u.Owner) && u.Def.MadeAt==Branch.Naval && u.Def.Guns.Length>0) hulls++;
                for (int i=hulls;i<2;i++) Warship(leader,op.First,i);
            }
            SetMissionOrder($"Channel {op.Stage+1}/2   •   Hold with 2+ ships and outnumber patrol   •   {friends} vs {rivals}   •   {held}/12s",
                new CampaignMarker(op.Stage==0 ? "Inner" : "Outer",zone,radius));
        }

        void Bells(int leader, Unit exchange)
        {
            var op=Operation;
            if (op.Stage==0)
            {
                if (Control(op.First,22,false)>0) op.First=op.Second;
                else if (Control(op.Second,22,false)==0) return;
                op.Stage=1;
                op.Deadline=Tick+450;
                Radio("Rook   /   First bell. Their patrols are turning. Get a second ground team across while they're looking away.");
            }
            if (op.Stage==1)
            {
                bool timely=Tick<=op.Deadline;
                if (Control(op.First,22,false)==0)
                {
                    int left=(op.Deadline-Tick+9)/10;
                    SetMissionOrder(timely ? $"Take the other pass with a ground unit in {left}s for air support."
                        : "The patrol is back. Take the other pass with a ground unit.",
                        new CampaignMarker("Last bell",op.First,22));
                    return;
                }
                op.Stage=2;
                if (timely)
                {
                    AirCover(leader,op.First,strategyStarts[op.Enemy],5);
                    Radio("Rook   /   Both bells. We'll draw the guard away. Use Capture with an engineer to get the witnesses out.");
                }
                else
                {
                    AirCover(op.Enemy,strategyStarts[op.Enemy],op.First,3);
                    Radio("Nia   /   Patrol inbound! Capture the exchange for the witnesses or destroy it to break the link.");
                }
                if (exchange!=null)
                    SetMissionOrder("Capture the exchange to save the witnesses, or destroy it.",
                        new CampaignMarker("Exchange",exchange.Pos));
            }
            if (exchange!=null && !Allies(0,exchange.Owner)) return;
            op.Bonus=exchange!=null;
            Resolve(true,op.Bonus
                ? "Nia   /   The bell keepers are aboard. They have Vale's voice on tape. We can play it to his crews."
                : "Rook   /   The exchange is silent. We'll have to face Vale without the bell keepers' testimony.");
        }

        void StartTrace(int leader, bool captured)
        {
            var op=Operation;
            op.Stage=1;
            op.Deadline=Tick+(captured ? 1650 : 1200);
            var vale=Get(Players[op.Enemy].Commander);
            if (vale==null) return;
            // A live marker gives coordinates. Ordinary fog still governs
            // targeted attacks, so the strike needs an actual scout.
            if (Recovered(CampaignHistory.Witnesses))
            {
                AirCover(leader,strategyStarts[leader],vale.Pos,6);
                Radio("Rook   /   They heard the recording. Half his escort just joined us. Get a scout on Vale!");
            }
            else Radio("Nia   /   I have Vale's coordinates. Bring a scout for visual contact and focus on his rig.");
            for (int i=0;i<2;i++) CampaignUnit(leader,Role.Scout,strategyStarts[leader],1,Branch.Air);
            TraceTask(vale);
        }

        void TraceTask(Unit vale)
        {
            int left=(Operation.Deadline-Tick+9)/10;
            SetMissionOrder($"Stop the broadcast   •   Scout and destroy Vale's commander within {left}s.",
                new CampaignMarker("Vale",vale.Pos));
        }

        void RollCall(int leader, Unit vale, Unit uplink)
        {
            if (vale==null)
            {
                Resolve(true,Recovered(CampaignHistory.Witnesses) && Recovered(CampaignHistory.Manifest)
                    ? "Nia   /   The court heard both tapes. All 312 names are back on the rolls. My brother signed off last."
                    : "Rook   /   Vale's signal is dead. At dawn Nine came in under her own flag. I counted 312 on the ramp.");
                return;
            }
            if (Operation.Stage==0)
            {
                if (uplink==null || Allies(0,uplink.Owner)) StartTrace(leader,uplink!=null);
                return;
            }
            if (Tick>=Operation.Deadline)
                Resolve(false,"Vale   /   Order authenticated. All ships carrying deserters are now hostile.");
            else TraceTask(vale);
        }
    }
}
