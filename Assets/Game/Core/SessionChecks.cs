using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Tide
{
    public partial class Game
    {
        string sessionProbe;
        int sessionSize, checkpoint;
        bool sessionAgreed;

        bool StartNetworkCheck(string[] args)
        {
            int start = Array.IndexOf(args, "-tidelockNetwork");
            if (start < 0 || !Application.isBatchMode || args.Length <= start + 4) return false;
            if (!int.TryParse(args[start+2], out int seat) || !ushort.TryParse(args[start+3], out ushort port)) return false;
            sessionProbe = args[start+1];
            sessionSize = sessionProbe == "wide" ? 16 : sessionProbe == "team" ? 4 : 2;
            Hub.Url = "http://127.0.0.1:" + port;
            Hub.Name = seat >= 0 ? "Pilot" + seat : "Viewer";
            inCheck = peerCheck = true;
            StartCoroutine(SessionCheck(seat, args[start+4]));
            return true;
        }

        void CaptureNetworkState()
        {
            checkpoint = W.Checksum();
            var notices = W.Notices.Where(n => n.Ping && n.Text == "Check in").Select(n => n.Owner).Distinct().Count();
            var commands = tape.Inputs.SelectMany(f => f.Commands).Where(c => c.Kind == ActionKind.Move).Select(c => c.Player).Distinct().Count();
            sessionAgreed = commands == sessionSize && notices == sessionSize;
            Debug.Log($"TIDE FRAME seat={Local} tick={W.Tick} hash={checkpoint} senders={commands} pings={notices} mode={W.Config.Mode}");
        }

        void SessionFailure(string state)
        {
            Debug.LogError("TIDE SESSION ERROR " + state + " at " + W.Tick + " " + onlineStatus + " " + libraryStatus);
            Application.Quit(4);
        }

        IEnumerator SessionCheck(int index, string room)
        {
            var deadline = OnlineNow + 85;
            if (sessionProbe == "team") OnlineJoinQueue("team");
            else if (index == 0)
            {
                bool coOp = sessionProbe != "wide";
                Options = new Setup { Km=coOp?5:12, Army=1, Map=MapKind.Team, Seats=new Seat[sessionSize+(coOp?1:0)] };
                for(int i=0;i<sessionSize;i++)
                    Options.Seats[i]=new Seat { Spawn=i, Team=coOp ? 0 : i%2, Faction=i%4, Name="Guest"+i };
                if(coOp)
                {
                    Options.Seats[2]=new Seat {Spawn=2, Team=1, AI=true, Name="Rival", Faction=3};
                    if(sessionProbe=="campaign") Campaign.Configure(Options,1);
                    else
                    {
                        Options.Mode=Rule.Scenario;
                        Options.Scenario=JsonUtility.ToJson(new ScenarioDefinition {Title="Watch the inlet", Goal=ScenarioGoal.Hold, Team=0, Seconds=6});
                    }
                }
                OnlineCreate("Inlet",false);
                while (onlineRoom==null && onlineControlBusy && OnlineNow<deadline) yield return null;
                if (onlineRoom==null) { SessionFailure("host"); yield break; }
                Debug.Log("TIDE CODE " + onlineRoom.Room);
                while (onlineRoom.Players<sessionSize && OnlineNow<deadline) yield return null;
                while (onlineControlBusy && OnlineNow<deadline) yield return null;
                if (onlineRoom.Players!=sessionSize) {SessionFailure("roster"); yield break;}
                OnlineLaunchRoom();
            }
            else OnlineEnter(room, index<0);
            while (!Connected && OnlineNow<deadline) yield return null;
            if (!Connected || Observing != (index<0)) {SessionFailure("connect"); yield break;}
            Debug.Log($"TIDE LINK seat={Local} players={W.Players.Length} mode={W.Config.Mode}");
            if (!Observing)
            {
                var u=W.Get(W.Players[Local].Commander);
                Send(new Command { Kind=ActionKind.Move, Ids=new[]{u.Id}, Pos=u.Pos+Vector2.up*10 });
                Send(new Command { Kind=ActionKind.Ping, Pos=u.Pos, Text="Check in", Value=1 });
            }
            while (W.Tick<48 && OnlineNow<deadline) yield return null;
            if (!sessionAgreed || W.Tick<48) {SessionFailure("checkpoint");yield break;}
            Unit courier=null;
            if (sessionProbe=="campaign")
            {
                if (W.Config.Mission!=1 || !W.HasObjectivePosition) { SessionFailure("convoy"); yield break; }
                courier=W.Units.Last(u=>u.Owner==0 && u.Role==Role.Engineer);
                if (Local==0)
                {
                    int lift=W.Units.First(u=>u.Owner==Local && u.Role==Role.Transport).Id;
                    Send(new Command { Kind=ActionKind.Load, Ids=new[]{lift}, Target=courier.Id, Pos=courier.Pos });
                    Send(new Command { Kind=ActionKind.Unload, Ids=new[]{lift}, Pos=W.ObjectivePosition, Append=true });
                }
                foreach (Unit plane in W.Units.Where(u=>u.Owner==Local && u.Layer==Layer.Air && u.Role!=Role.Transport))
                    Send(new Command { Kind=ActionKind.Advance, Ids=new[]{plane.Id}, Pos=W.ObjectivePosition });
            }
            else if (!Observing && sessionProbe!="scenario" && W.Players[Local].Seat.Team==1)
                Send(new Command {Kind=ActionKind.Resign});
            while ((W.Winner==-1 || !onlineResultSent) && OnlineNow<deadline) yield return null;
            if (!onlineResultSent || W.Winner!=0)
            { SessionFailure("outcome");yield break; }
            if (courier!=null)
            {
                float remaining=Vector2.Distance(W.ObjectivePosition,courier.Pos);
                if (!courier.Ready || remaining>16) { SessionFailure("delivery"); yield break; }
                Debug.Log($"TIDE DELIVERY mission=1 seat={Local} distance={remaining:F1} tick={W.Tick}");
            }
            Debug.Log($"TIDE FINAL seat={Local} frame={checkpoint} hash={W.Checksum()} tick={W.Tick} winner={W.Winner} confirmed={onlineResultSent}");
            if (sessionProbe=="scenario" && index==0)
            {
                yield return VaultCheck();
                if (!vaultPassed) { SessionFailure("vault"); yield break; }
            }
            yield return new WaitForSecondsRealtime(.5f);
            Debug.Log("TIDE OK Session");
            Application.Quit();
        }

        bool vaultPassed;
        IEnumerator VaultCheck()
        {
            string folder=Path.Combine(Application.temporaryCachePath, "Tidelock-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                foreach(bool replay in new[]{ true, false })
                {
                    libraryTab = replay ? 2 : 1;
                    libraryUploadName = replay ? "Inlet session" : "Harbor pack";
                    libraryUpload = Path.Combine(folder,replay ? "match.tide" : "harbor.json");
                    if(replay) Records.Save(tape,W,libraryUpload);
                    else File.WriteAllBytes(libraryUpload,LibraryResource("harbor-foundry").bytes);
                    var original=File.ReadAllBytes(libraryUpload);
                    LibraryPublish();
                    while(libraryBusy) yield return null;
                    if(!libraryStatus.StartsWith("Published")) yield break;
                    librarySearch=libraryUploadName;
                    LibraryBrowse(false);
                    while(libraryBusy) yield return null;
                    if(libraryItems.Count!=1 || libraryItems[0].Name!=libraryUploadName) yield break;
                    LibraryDownload(libraryItems[0],folder);
                    while(libraryBusy) yield return null;
                    if(replay) RefreshHistory(folder);
                    var saved=replay?recordings.SingleOrDefault(p=>Path.GetFileName(p).StartsWith("vault-")):libraryMod;
                    if(!File.Exists(saved) || !File.ReadAllBytes(saved).SequenceEqual(original)) yield break;
                    if(replay)
                    {
                        var read=Records.Load(saved);
                        using var reconstructed=new World(read.Setup);
                        int cursor=0;
                        for(int i=0;i<read.Duration;i++) reconstructed.Step(read.At(i,ref cursor));
                        if(!read.Matches(reconstructed) || reconstructed.Checksum()!=W.Checksum()) yield break;
                    }
                    else if(Mods.Read(File.ReadAllBytes(saved)).Id!=Mods.Read(original).Id) yield break;
                    Debug.Log($"TIDE VAULT kind={LibraryKind(libraryTab)} published=1 found=1 downloaded=1 exact={original.Length} verified=True");
                }
                vaultPassed=true;
            }
            finally { Directory.Delete(folder,true); }
        }
    }
}
