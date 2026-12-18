using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Tide
{
    public static class UnitClasses
    {
        public static void Run()
        {
            Catalogs();
            Burst(false);
            Burst(true);
            Conditions();
            DirectHits();
        }

        static void Catalogs()
        {
            var old = new Dictionary<string,Spec>();
            var live = new Dictionary<string,Spec>();
            Catalog.Fill(old,new List<string>(),24);
            Catalog.Fill(live,new List<string>());
            var mobile = live.Values.Where(d=>!d.Building && !d.Debris).ToArray();
            var missing = mobile.Where(d=>string.IsNullOrWhiteSpace(d.ClassName) || string.IsNullOrWhiteSpace(d.Description));
            Test.Check("classes.coverage",!missing.Any(),$"{mobile.Length} mobile blueprints. Missing {string.Join(", ",missing.Select(d=>d.Id))}");
            Test.Check("classes.legacy",old.Keys.All(live.ContainsKey) && old.Values.All(d=>string.IsNullOrEmpty(d.ClassName)
                && d.Guns.All(g=>g.Barrels==1 && !g.Linked && g.Debuff==Debuff.None)), "Version 24 retains its original classes and firing rules.");
            var guns=mobile.SelectMany(d=>d.Guns).ToArray();
            Test.Check("classes.profiles",guns.All(g=>g.Barrels is >=1 and <=8 && g.Range>=g.Min && g.Salvo>0 && g.Reload>0) &&
                guns.Any(g=>g.Debuff==Debuff.Slow) && guns.Any(g=>g.Debuff==Debuff.Corrode) &&
                !guns.Any(g=>g.Debuff is Debuff.Suppress or Debuff.Expose),
                $"{guns.Length} mounts, {guns.Count(g=>g.Linked)} linked, {guns.Count(g=>!g.Linked && g.Barrels>1)} alternating.");
            foreach(string key in new[]{"tank1","fighter2","battleship3"})
            {
                var group=Enumerable.Range(0,4).Select(f=>live[f+"."+key]).ToList();
                Test.Check("classes."+key,group.Select(d=>d.ClassName).Distinct().Count()==4 &&
                    group.Select(d=>string.Join(",",d.Guns.Select(g=>$"{g.Kind} {g.Range} {g.Reload} {g.Salvo} {g.Linked}"))).Distinct().Count()==4,
                    string.Join(" / ",group.Select(d=>d.ClassName)));
            }
        }

        static World Scenario(out Unit shooter,out Unit victim,Gun gun)
        {
            var map = new CustomMap { Size=300, Resolution=21, Heights=Enumerable.Repeat(2f,441).ToArray(),
                Starts=new[]{new Vector2(25,25),new Vector2(275,275)},Deposits=Array.Empty<Deposit>(),
                Rocks=Array.Empty<Vector2>(), Trees=Array.Empty<Vector2>(), Ruins=Array.Empty<Vector2>() };
            var world=new World(new Setup { Mode=Rule.Sandbox, Army=0, Map=MapKind.Custom, Custom=JsonUtility.ToJson(map),
                Fog=false, Seats=new[]{new Seat{Faction=0},new Seat{Faction=1,Team=1,Spawn=1}} });
            foreach(var u in world.Units) world.Remove(u);
            Spec Make(string id, int faction,params Gun[] guns) => new Spec { Id=id,Name=id,HP=10000,Speed=0,
                Role=Role.Heavy,Faction=faction,Vision=65,Guns=guns,Radius=1.25f };
            shooter=world.Add(Make("a",0,gun),0,new Vector2(80,70));
            victim=world.Add(Make("b",1),1,new Vector2(80,110));
            shooter.Facing=shooter.PrevFacing=shooter.Mounts[0].Yaw=shooter.Mounts[0].PrevYaw=0;
            return world;
        }

        static void Burst(bool linked)
        {
            var g=new Gun{Kind=ShotKind.Bolt,Range=50,Speed=22,Damage=90,Salvo=3,SalvoDelay=.2f,Reload=3,Barrels=3,Linked=linked};
            using var w=Scenario(out var source,out var victim,g);
            for(int j=0;j<15 && source.Mounts[0].Sequence<3;j++) w.Step(null);
            var shots=w.Shots.Where(s=>s.Source==source.Id).ToArray();
            var portGroups=shots.GroupBy(s=>s.Barrel).ToArray();
            Test.Check(linked?"classes.linked":"classes.alternating",
                shots.Length==(linked?9:3) && portGroups.Length==3 && portGroups.All(port=>port.Count()==(linked?3:1)) &&
                shots.Select(s=>s.Origin.x).Distinct().Count()==3 && shots.Select(s=>s.Age).Distinct().Count()==3 &&
                Math.Abs(shots.Sum(s=>s.Damage)-270)<.01f && source.Mounts[0].Sequence==3,
                $"{shots.Length} projectiles from {portGroups.Length} outlets, {shots.Sum(s=>s.Damage)} total potential damage across three beats.");
        }

        static void Conditions()
        {
            var gun=new Gun{Kind=ShotKind.Beam,Range=50,Damage=80,Reload=10,Splash=4,Debuff=Debuff.Slow,Duration=1};
            using var w=Scenario(out var source,out var victim,gun);
            var bystander=w.Add(victim.Def,1,victim.Pos+Vector2.right*2.5f);
            for(int i=0;i<6 && victim.SlowedUntil==0;i++) w.Step(null);
            Test.Check("classes.area",victim.SlowedUntil>w.Tick && victim.SlowedUntil==bystander.SlowedUntil && source.SlowedUntil==0,
                $"Slow expiry on primary and nearby units {victim.SlowedUntil}, {bystander.SlowedUntil}.");
            gun.Debuff=Debuff.Corrode;
            gun.Duration=2;
            source.Mounts[0].Cooldown=0;
            w.Step(null);
            float post=victim.HP;
            float pulse=victim.CorrosionDamage;
            for(int i=0;i<25;i++) w.Step(null);
            Test.Check("classes.expiry",w.Tick>victim.SlowedUntil && pulse>0 && Math.Abs(post-victim.HP-4*pulse)<.01f && victim.NextCorrosion==0,
                $"Four pulses over two seconds cost {post-victim.HP} HP. No pending tick.");
        }

        static void DirectHits()
        {
            var gun = new Gun { Kind=ShotKind.Beam, Range=50, Damage=80, Reload=5, Debuff=Debuff.Expose, Duration=1 };
            using var w = Scenario(out var source, out var victim, gun);
            victim.Shield = victim.Def.Shield = 200;
            for (int tick = 0; tick < 6 && source.Mounts[0].Sequence == 0; tick++) w.Step(null);
            Test.Check("classes.shield", victim.Shield < 200 && victim.HP == victim.MaxHP && victim.ExposedUntil == 0,
                "A shield absorbs the shot and prevents exposure.");
            victim.Shield = victim.Def.Shield = 0;
            source.Mounts[0].Cooldown = 0;
            w.Step(null);
            float start = victim.HP;
            w.Hit(victim, 100, source.Id);
            float first = start - victim.HP;
            source.Mounts[0].Cooldown = 0;
            w.Step(null);
            start = victim.HP;
            w.Hit(victim, 100, source.Id);
            Test.Check("classes.expose", Math.Abs(first - 110) < .01f && Math.Abs(start - victim.HP - 110) < .01f,
                "Repeated exposure refreshes a single multiplier.");
            gun.Debuff = Debuff.Suppress;
            source.Mounts[0].Cooldown = 0;
            w.Step(null);
            victim.Def.Guns = new[] { new Gun { Kind=ShotKind.Beam, Range=50, Damage=1, Reload=2 } };
            victim.Mounts = new[] { new Mount { Yaw=180, PrevYaw=180 } };
            victim.Facing = victim.PrevFacing = 180;
            for (int tick = 0; tick < 5 && victim.Mounts[0].Sequence == 0; tick++) w.Step(null);
            Test.Check("classes.suppress", Math.Abs(victim.Mounts[0].Cooldown - 2.4f) < .01f,
                $"Suppression affects the next reload. Cooldown {victim.Mounts[0].Cooldown}.");
        }
    }
}
