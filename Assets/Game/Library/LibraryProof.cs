using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Tide
{
    public static partial class Mods
    {
        public static void VerifyLibrary()
        {
            VerifyCrosswindReach();
            var foundry=Read(Example("harbor-foundry").bytes);
            var observer=Read(Example("observer-lens").bytes);
            var entries=new List<LocalPack>
            {
                new LocalPack{Pack=observer,Requested=true}, new LocalPack{Pack=foundry,Requested=true}
            };
            var requested=new HashSet<string>{observer.Id,foundry.Id};
            var resolved=Resolve(entries,requested);
            ValidateActive(resolved);
            Require(resolved[0].Pack==foundry && resolved[1].Active,"Dependencies must load before the observer pack.");

            var orphan=new LocalPack{Pack=observer,Requested=true};
            Require(!Resolve(new List<LocalPack>{orphan},new HashSet<string>{observer.Id})[0].Active,
                "A package with a missing dependency must be blocked.");
            var loopA=new LocalPack{Pack=new ModPack{Id="loop-a",Requires=new[]{new ModRequirement{Id="loop-b"}}}};
            var loopB=new LocalPack{Pack=new ModPack{Id="loop-b",Requires=new[]{new ModRequirement{Id="loop-a"}}}};
            Resolve(new List<LocalPack>{loopA,loopB},new HashSet<string>{"loop-a","loop-b"});
            Require(!loopA.Active && !loopB.Active,"Both sides of a dependency cycle must be blocked.");

            var bundle=JsonUtility.ToJson(new Bundle { Packs=new[]{Simulation(foundry)} });
            var config=new Setup
            {
                Mods=bundle, Army=0, Map=MapKind.Custom, Custom=Example("oxhead-reach").text,
                Mode=Rule.Scenario, Scenario=Example("hold-at-oxhead").text,
                Seats=new[]{new Seat { Team=0,Faction=4 }, new Seat { Team=1,Faction=1,Spawn=1,AI=true }}
            };
            using var world=new World(JsonUtility.FromJson<Setup>(JsonUtility.ToJson(config)));
            Require(world.Factions.Count==5 && world.Factions[4]=="Deltaworks","The replay setup must reconstruct the fifth faction.");
            Require(world.Get(world.Players[0].Commander)?.Def.Faction==4,"The fifth faction must deploy a commander.");
            var tank=world.Find(4,Role.Tank);
            Require(tank!=null && tank.Name=="Violet Bank" && tank.Layer==Layer.Amphibious && tank.Guns[0].Splash==1.5f,
                "The blueprint override must change name, movement, and ammunition.");
            Require(world.Specs["deltaworks.sliprunner"].HP==170 && AI(world,4)?.Focus==Branch.Land &&
                Enhance(world,4,Enhancement.Engineering)?.Work==95,
                "The same replay bundle must restore the additional unit, AI profile and enhancement price.");
            Require(Effect(world,tank.Guns[0].Effect,Color.black).r>.5f,"A gun must use the pack's custom effect color.");
            Require(world.Map.Height(new Vector2(250,250))>=.1f && world.Map.Height(new Vector2(240,109))<0,
                "The authored map must contain a dry ford and deep channel.");
            Require(world.Units.Exists(u=>u.Owner==0 && u.Def.Id=="0.tank1"),"The authored scenario must deploy its extra allies.");
        }

        static void VerifyCrosswindReach()
        {
            var preset=new ModPreset { Name="Crosswind Reach", Km=10, Map=Example("crosswind-reach").text };
            var setup=new Setup { Mode=Rule.Scenario, Seats=new Seat[8], Army=2 };
            for (int i=0;i<setup.Seats.Length;i++)
                setup.Seats[i]=new Seat { Spawn=i, Team=i%2, Faction=i%4 };
            Require(UsePreset(setup,preset,out string status),status);
            Require(setup.Mode==Rule.Assassination && setup.Map==MapKind.Custom && setup.Km==10,
                "Selecting the valley must leave the previous scenario and load the 10 km map.");
            using var match=new World(JsonUtility.FromJson<Setup>(JsonUtility.ToJson(setup)));
            var field=match.Map;
            Require(field.Alpine && field.Size==1000 && field.PeakHeight>50,
                "The replay setup must preserve the alpine landscape.");
            foreach (var player in match.Players)
                Require(match.Get(player.Commander)!=null,"Each team needs a playable starting position.");
            var path=new List<Vector2>();
            foreach (float ford in new[] { -265f,0f,265f })
            {
                Vector2 middle=Vector2.one*(500+ford*Mathf.Sqrt(.5f));
                Vector2 approach=new Vector2(1,-1).normalized*76;
                field.Path(middle-approach,middle+approach,Layer.Land,1.65f,path);
                Require(path.Count==1 && Vector2.Distance(path[0],middle+approach)<.01f,
                    "Land units must be able to cross each of the three fords directly.");
            }
        }

        static TextAsset Example(string name) => Resources.Load<TextAsset>("TidelockLibrary/"+name);
        static void Require(bool pass,string error)
        {
            if (!pass) throw new InvalidDataException(error);
        }
    }
}
