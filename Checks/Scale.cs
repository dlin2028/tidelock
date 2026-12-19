using System;
using System.Linq;
using UnityEngine;

namespace Tide
{
    public static class Scale
    {
        public static void Run()
        {
            using (var w = new World(new Setup { Mode = Rule.Sandbox, Cap = 2, Army = 0, Km = 1 }))
            {
                var spawn = new Command { Kind = ActionKind.Spawn, Text = "0.tank1", Pos = new Vector2(25,25) };
                w.Issue(spawn);
                w.Issue(spawn);
                int capped = w.Players[0].Count;
                w.Config.Cap = 50000;
                w.Issue(spawn);
                Test.Check("02.03", capped==2 && w.Players[0].Count==3,
                    $"Second spawn stopped at {capped}, increasing the unit cap to {w.Config.Cap} admitted the next unit.");
                Test.Check("02.04", w.Size==100, $"Small map measured {w.Size * .01f} km.");
            }
            CombinedArms();
            CrossMap();
        }

        static void CombinedArms()
        {
            var map = new CustomMap { Size = 500, Resolution = 51, Heights = new float[51*51],
                Starts = new[] { new Vector2(28,28), new Vector2(28,465) }, Deposits = Array.Empty<Deposit>(),
                Trees = Array.Empty<Vector2>(), Rocks = Array.Empty<Vector2>(), Ruins = Array.Empty<Vector2>() };
            for (int i=0;i<map.Heights.Length;i++) map.Heights[i]=i%51<25 ? 2 : -7;
            using var w = new World(new Setup { Mode=Rule.Sandbox, Map=MapKind.Custom, Army=0,
                Fog=false, Custom=JsonUtility.ToJson(map), Seats=new[]{new Seat(),new Seat { Team=1, Spawn=1, Faction=1 }} });
            Unit Pair(string a, string b, float x, float y)
            {
                var attacker=w.Add(w.Specs[a],0,new Vector2(x,y));
                var target=w.Add(w.Specs[b],1,new Vector2(x,y+16));
                w.Issue(new Command { Kind=ActionKind.Attack, Ids=new[]{attacker.Id}, Target=target.Id, Pos=target.Pos });
                return target;
            }
            var fronts=new[] { Pair("0.tank1","1.gen1",90,95), Pair("0.fighter1","1.bomber1",90,350),
                Pair("0.frigate1","1.frigate1",393,95), Pair("0.submarine1","1.submarine1",393,350) };
            var scout=w.Add(w.Specs["0.scout1"],0,new Vector2(115,230));
            var same=w.Add(scout.Def,0,new Vector2(125,230));
            w.Issue(new Command {Kind=ActionKind.Move,Ids=new[]{scout.Id},Pos=new Vector2(115,305)});
            for(int i=0;i<35;i++) w.Step(null);
            Test.Check("02.05 02.08",fronts.All(u=>u.HP<u.MaxHP),
                "Simultaneous damage in four distant engagements in 35 ticks, "+string.Join(", ",fronts.Select(u=>u.Layer+" "+(u.MaxHP-u.HP).ToString("0.0"))));
            Test.Check("02.09 02.13",scout.Pos.y>236 && scout.Pos.y<300 && same.Pos.y==230,
                $"Moving one scout advanced it {scout.Pos.y-230:0.0} of 75 world units in 3.5 s. Its neighbor stayed at {same.Pos.y}.");
            var large=w.Add(w.Specs["0.bastion4"],0,new Vector2(195,245));
            Test.Check("02.10",large.Def.Radius>scout.Def.Radius*6 && !w.CanPlace(w.Specs["0.gen1"],large.Pos+Vector2.up*4),
                $"Scout radius {scout.Def.Radius}, Marching Foundry radius {large.Def.Radius}. The larger footprint blocks nearby construction.");
            w.Kill(same);
            for(int i=0;i<610;i++) w.Step(null);
            var wreck=w.Units.Find(u=>u.Role==Role.Wreck && u.Pos==same.Pos && u.Salvage>0 && !u.Dead);
            Test.Check("02.11",wreck!=null,$"Wreck still held {wreck?.Salvage:0.0} mass after 61 simulated seconds.");
            Test.Check("02.13",Vector2.Distance(scout.Pos,new Vector2(115,305))<2,"The scout reached its individual destination at "+scout.Pos);
        }

        static void CrossMap()
        {
            var map = new CustomMap { Size=8100, Resolution=33, Heights=Enumerable.Repeat(2f,33*33).ToArray(),
                Starts=new[]{new Vector2(100,4000),new Vector2(8000,4000)}, Deposits=Array.Empty<Deposit>(),
                Trees=Array.Empty<Vector2>(), Rocks=Array.Empty<Vector2>(), Ruins=Array.Empty<Vector2>() };
            using var w=new World(new Setup { Km=81, Army=0, Fog=false, Mode=Rule.Sandbox, Map=MapKind.Custom,
                Custom=JsonUtility.ToJson(map),Seats=new[]{new Seat(), new Seat{Team=1,Spawn=1}}});
            var silo=w.Add(w.Find(0,Role.Silo,3),0,new Vector2(20,20));
            var depot=w.Add(w.Specs["1.land1"],1,new Vector2(8080,8080));
            Test.Check("02.04",w.Size==8100,"Largest custom map measured "+w.Size/100+" km.");
            silo.Ammo=1;
            w.Issue(new Command {Kind=ActionKind.Missile,Ids=new[]{silo.Id},Pos=depot.Pos});
            int live=0;
            float travelTicks=(7f + Vector2.Distance(depot.Pos,silo.Pos)/silo.Def.Guns[0].Speed)/World.Dt;
            for(int i=0; i<travelTicks+55 && !depot.Dead;i++)
            {
                w.Step(null);
                if(w.Shots.Count>0) live++;
            }
            var distance=Vector2.Distance(depot.Pos,silo.Pos);
            Test.Check("02.12 02.14 02.15",silo.Ammo==0 && depot.Dead && Mathf.Abs(live-travelTicks)<2 && distance>11000 && w.Specs["0.tank1"].Guns[0].Range==18*500f/256,
                $"From one corner to another, a tier 3 silo destroyed the distant factory across {distance/100:0.0} km after {live} in-flight ticks. The tier 1 tank covers {w.Specs["0.tank1"].Guns[0].Range/100:0.00} km.");
        }
    }
}
