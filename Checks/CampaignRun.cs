using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    // Two scripted allies. All orders enter through World.Step. Leave both armies,
    // resources, objective state and the opposing computer under normal game rules.
    public static class CampaignRun
    {
        public static void Run()
        {
            for (int mission=0; mission<Campaign.Names.Length; mission++) Play(mission);
        }

        static Command Order(Unit u, ActionKind action, Unit target=null, Vector2? position=null, Spec design=null)
            => new Command { Player=u.Owner, Ids=new[]{u.Id}, Kind=action,
                Pos=position ?? target?.Pos ?? u.Pos, Target=target?.Id ?? 0, Text=design?.Id ?? "" };

        static void Play(int mission)
        {
            var setup = new Setup { Seats = new[]{ new Seat {Name="South"}, new Seat {Name="North",Faction=2} } };
            Campaign.Configure(setup,mission);
            using var w = new World(setup);
            var objective = mission==1 ? w.Units.Last(u=>u.Owner==0 && u.Role==Role.Engineer) :
                mission==3 ? w.Units.Single(u=>u.Owner==2 && u.Role==Role.Reactor) : w.Get(w.Players[2].Commander);
            Vector2 destination = mission==1 ? w.ObjectivePosition : objective?.Pos ?? default;
            var commands=new List<Command>();
            int delivered=0;
            int participants=0;
            var tape=new Tape { Setup=setup, Title=Campaign.Names[mission] };
            for (int seat=0;seat<2;seat++)
            {
                var commander=w.Get(w.Players[seat].Commander);
                if (mission==1)
                {
                    if (seat==0)
                    {
                        var lift=w.Units.First(u=>u.Owner==0 && u.Role==Role.Transport);
                        commands.Add(Order(lift,ActionKind.Load,objective));
                        var drop=Order(lift,ActionKind.Unload,position:destination);
                        drop.Append=true;
                        commands.Add(drop);
                    }
                    foreach(var plane in w.Units.Where(u=>u.Owner==seat && u.Layer==Layer.Air && u.Role!=Role.Transport))
                        commands.Add(Order(plane,ActionKind.Advance,position:destination));
                    continue;
                }
                var factory=mission==3?Branch.Air:Branch.Land;
                foreach(var yard in w.Units.Where(u=>u.Owner==seat && u.Def.Factory==factory))
                {
                    var role=mission==3 ? Role.Bomber : Role.Tank;
                    commands.Add(Order(yard,ActionKind.Train,design:w.Find(yard.Def.Faction,role,1,factory)));
                    commands.Add(Order(yard,ActionKind.Repeat));
                    var project=yard;
                    if (mission==3)
                    {
                        project=w.Units.First(u=>u.Owner==seat && u.Role==Role.Generator);
                        commands.Add(Order(project,ActionKind.Upgrade));
                        commands.Add(Order(commander,ActionKind.Assist,project));
                    }
                    foreach(var eng in w.Units.Where(u=>u.Owner==seat && u.Role==Role.Engineer))
                        commands.Add(Order(eng,ActionKind.Assist,project));
                }
                if (mission==2)
                {
                    // Keep a commander clear of the besieged starting bases.
                    var retreat=new Vector2(seat==0 ? 38 : w.Size-38, w.Size-40);
                    commands.Add(Order(commander,ActionKind.Move,position:retreat));
                }
                if (mission==3)
                {
                    foreach(var u in w.Units.Where(u=>u.Owner==seat && u.Layer!=Layer.Air && !u.Def.Building && u.Def.Guns.Length>0 && !u.Def.Builder))
                        commands.Add(Order(u,ActionKind.Advance,position:destination));
                }
                if (mission==0) commands.Add(Order(commander,ActionKind.Advance,position:destination));
            }
            while(w.Winner==-1 && w.Tick<4500)
            {
                if(mission==3 && w.Tick==160)
                {
                    foreach(var yard in w.Units.Where(u=>u.Owner>=0 && u.Owner<2 && u.Def.Factory==Branch.Air))
                        foreach(var builder in w.Units.Where(u=>u.Owner==yard.Owner && u.Def.Builder))
                            commands.Add(Order(builder,ActionKind.Assist,yard));
                }
                if(mission==3 && w.Tick%40==0)
                {
                    foreach(var u in w.Units.Where(u=>u.Owner>=0 && u.Owner<2 && u.Ready && !u.Def.Building && u.Def.Guns.Length>0))
                    {
                        if(u.Layer!=Layer.Air || w.Tick<920 || u.First!=null && w.Tick!=920) continue;
                        if(u.Role!=Role.Fighter)
                            commands.Add(Order(u,ActionKind.Ground,position:destination));
                        else
                        {
                            var bomber=w.Units.FirstOrDefault(b=>b.Owner==u.Owner && b.Ready && b.Role==Role.Bomber);
                            if(bomber!=null) commands.Add(Order(u,ActionKind.Guard,bomber));
                        }
                    }
                }
                if (mission==0 && w.Tick%120==0)
                {
                    foreach(var u in w.Units.Where(u=>u.Owner>=0 && u.Owner<2 && u.Ready && !u.Def.Building && u.Def.Guns.Length>0))
                    {
                        bool sighted=w.Seen(u.Owner,objective)==Visibility.Visible;
                        if(sighted && (u.Role==Role.Bomber || u.Role==Role.Tank || u.Role==Role.Gunship))
                            commands.Add(Order(u,ActionKind.Attack,objective));
                        else if (u.First==null && u.Role!=Role.Commander)
                            commands.Add(Order(u,ActionKind.Advance,position:destination));
                    }
                }
                foreach(var cmd in commands) participants|=1<<cmd.Player;
                var frame=commands.ToArray();
                w.Step(frame);
                tape.Record(w,frame);
                commands.Clear();
                if (mission==1 && objective.Carrier!=0) delivered++;
            }
            bool finished = mission switch
            {
                1 => delivered>0 && !objective.Dead && objective.Carrier==0 && Vector2.Distance(destination,objective.Pos)<=16,
                2 => w.Tick>=2400 && w.ObjectiveSeconds==0,
                _ => objective.Dead
            };
            string outcome=mission==1 ? $"Courier in transit {delivered} ticks, ended {Vector2.Distance(destination,objective.Pos):0.0} from beacon." :
                mission==2 ? $"Clock reached {w.ObjectiveSeconds}s." : $"Objective hull {objective.HP:F0}.";
            Test.Check("28.10", finished && participants==3 && w.Winner==0,
                $"{Campaign.Names[mission]} with two scripted allies and default settings. Winner {w.Winner} at tick {w.Tick}. {outcome}");
            string directory=Environment.GetEnvironmentVariable("TIDE_EVIDENCE");
            string path=Path.Combine(directory,$"Campaign-{mission+1}.tide");
            var recording=Records.Load(Records.Save(tape,w,path));
            using var copy=new World(recording.Setup);
            int cursor=0;
            for (int i=0; i<recording.Duration; i++) copy.Step(recording.At(i,ref cursor));
            Test.Check("29.01 29.04", copy.Winner==0 && recording.Matches(copy) && cursor==recording.Inputs.Count,
                $"{recording.Title} reconstructed all {copy.Tick} ticks from {cursor} command frames. Final checksum {copy.Checksum()}.");
        }
    }
}
