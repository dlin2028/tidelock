using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Tide
{
    public static class Packs
    {
        static readonly Command[] None=Array.Empty<Command>();

        public static void Run()
        {
            BlueprintsAndCombat();
            EconomyAndEnhancement();
            CustomAi();
            InterfaceAndDependencies();
            MapsAndMissions();
            VictoryLogic();
            VaultPayload();
        }

        static ModPack Example(string name)
        {
            return Mods.Read(Resources.Load<TextAsset>("TidelockLibrary/"+name).bytes);
        }

        static string With(params ModPack[] packs)
        {
            var requested=new HashSet<string>(packs.Select(p=>p.Id));
            var entries=Mods.Resolve(packs.Select(p=>new Mods.LocalPack{Pack=p,Requested=true}).ToList(),requested);
            Mods.ValidateActive(entries);
            foreach (var entry in entries)
                if (!entry.Active) throw new InvalidDataException(entry.Pack.Id+" could not load. "+entry.Error);
            return Mods.Embed(entries);
        }

        static ModPack Json(string text) => Mods.Read(Encoding.UTF8.GetBytes(text));

        static Setup Flat(string bundle="",bool ai=false)
        {
            return new Setup
            {
                Mods=bundle, Mode=Rule.Sandbox, Army=0, Fog=false, Map=MapKind.Custom, Income=0,
                StartMass=100, StartEnergy=200,
                Seats=new[]{new Seat{Name="West"}, new Seat{Name="East",Faction=1,Team=1,Spawn=1,AI=ai}},
                Custom=JsonUtility.ToJson(new CustomMap
                {
                    Size=320, Resolution=2, Heights=new[]{3f,3f,3f,3f},
                    Starts=new[]{new Vector2(45,45),new Vector2(275,275)},
                    Deposits=Array.Empty<Deposit>(), Rocks=Array.Empty<Vector2>(), Trees=Array.Empty<Vector2>(), Ruins=Array.Empty<Vector2>()
                })
            };
        }

        static void Advance(World world,int n)
        {
            for (int i=0;i<n;i++) world.Step(None);
        }

        static void Command(World world,Unit actor,ActionKind kind,int value=0,int target=0,string blueprint="")
        {
            world.Step(new[] { new Command { Player=actor.Owner, Ids=new[]{actor.Id}, Kind=kind, Value=value, Target=target, Text=blueprint } });
        }

        static void BlueprintsAndCombat()
        {
            var foundry=Example("harbor-foundry");
            var testOverrides=Json(@"{
                ""Id"":""foundry-probe"", ""Name"":""Foundry probe"", ""Version"":""1.0.0"",
                ""Requires"":[{""Id"":""harbor-foundry"",""AtLeast"":""1.0.0""}],
                ""Units"":[{""Id"":""deltaworks.sliprunner"",""Override"":""{\""Work\"":4,\""Energy\"":0,\""Mass\"":0}""}]
            }");
            string bundle=With(testOverrides,foundry);
            var setup=Flat(bundle);
            setup.Seats[0].Faction=4;
            using var world=new World(setup);
            using var cloned=new World(JsonUtility.FromJson<Setup>(JsonUtility.ToJson(setup)));
            using var vanilla=new World(Flat());
            var tank=world.Specs["deltaworks.tank1"];
            var stock=vanilla.Specs["0.tank1"];
            var commander=world.Get(world.Players[0].Commander);
            Test.Check("30.01",tank.Name=="Violet Bank" && tank.HP>stock.HP && tank.Guns[0].Range!=stock.Guns[0].Range,
                $"JSON blueprint spawned {tank.Name}, {tank.HP:0} hull and range {tank.Guns[0].Range:0}. Stock {stock.Name} has {stock.HP:0} hull and range {stock.Guns[0].Range:0}.");
            Test.Check("30.03",world.Factions.Count==5 && world.Factions[4]=="Deltaworks" && commander.Def.Faction==4 &&
                world.Find(4,Role.Factory,1,Branch.Land)!=null,
                $"The fifth faction {world.Factions[4]} deployed commander faction {commander.Def.Faction} and has a land factory.");
            Test.Check("30.15",cloned.Checksum()==world.Checksum() && Mods.Embed(new List<Mods.LocalPack>())=="",
                $"Two worlds reconstructed from the embedded {bundle.Length}-character simulation bundle have checksums {world.Checksum()} and {cloned.Checksum()}.");

            var factory=world.Add(world.Find(4,Role.Factory,1,Branch.Land),0,new Vector2(61,54));
            Command(world,factory,ActionKind.Train,blueprint:"deltaworks.sliprunner");
            Advance(world,15);
            var custom=world.Units.FirstOrDefault(u=>u.Owner==0 && u.Def.Id=="deltaworks.sliprunner");
            Test.Check("30.02",custom!=null && custom.Ready && custom.Def.HP==170,
                $"The land factory completed {custom?.Def.Name ?? "no custom unit"} with {custom?.Def.HP ?? 0:0} hull by tick {world.Tick}.");

            var shooter=world.Add(tank,0,new Vector2(143,153));
            var target=world.Add(world.Specs["1.tank1"],1,new Vector2(168,153));
            shooter.Facing=90;
            shooter.Mounts[0].Yaw=90;
            target.Stance=2;
            float hp=target.HP;
            Command(world,shooter,ActionKind.Attack,target:target.Id);
            Shot projectile=null;
            bool flash=false;
            for (int i=0;i<80 && target.HP==hp;i++)
            {
                projectile ??= world.Shots.Find(p=>p.Source==shooter.Id && p.Gun.Effect=="mod:harbor-foundry.pulse");
                world.Step(None);
                flash|=world.Flashes.Exists(f=>f.Kind=="mod:harbor-foundry.pulse");
            }
            var color=Mods.Effect(world,tank.Guns[0].Effect,Color.black);
            Test.Check("30.04",target.HP<hp && flash && color.r>.5f && color.b>.85f,
                $"The custom gun reduced a target from {hp:0} to {target.HP:0} hull, emitted its named impact {flash}, and resolved violet RGB {color.r:0.00}/{color.g:0.00}/{color.b:0.00}.");
            using (var signals=new Signals(world))
                Test.Check("30.04",projectile!=null && signals.Projectile(projectile.Emitter,projectile.Gun,projectile.Slot).Tint==color,
                    "The fired shell retained the authored violet tint in its flight effects.");
            using var previous = new World(Flat(bundle), 46);
            Test.Check("30.05",projectile?.Gun.Kind==ShotKind.Shell && Math.Abs(projectile.Gun.Speed-65)<.01f &&
                Math.Abs(projectile.Velocity.magnitude-65)<.01f && projectile.Gun.DirectProjectile &&
                world.Specs["deltaworks.sliprunner"].Guns[0].Speed == 65 && stock.Guns[0].Speed == 60 &&
                previous.Specs["deltaworks.tank1"].Guns[0].Speed == 60,
                $"Live projectile kind {projectile?.Gun.Kind} used authored speed {projectile?.Gun.Speed ?? 0:0} and splash {projectile?.Gun.Splash ?? 0:0.0}.");

            string map=Resources.Load<TextAsset>("TidelockLibrary/oxhead-reach").text;
            var chartSetup=Flat();
            chartSetup.Custom=map;
            var chart=new Field(chartSetup);
            var deep=new Vector2(240,109);
            Test.Check("30.06",shooter.Layer==Layer.Amphibious && chart.Pass(deep,shooter.Layer,tank.Radius) &&
                !chart.Pass(deep,stock.Layer,stock.Radius),
                $"The authored Amphibious layer accepts channel elevation {chart.Height(deep):0.0}. The stock Land layer rejects that point. Speeds {tank.Speed:0.0} and {stock.Speed:0.0}.");
        }

        static void EconomyAndEnhancement()
        {
            var pack=Json(@"{
                ""Id"":""dock-bonus"", ""Name"":""Dock bonus"", ""Version"":""1.0.0"",
                ""Economy"":[{""Faction"":""0"",""Blueprint"":""0.gen1"",""StartSecond"":1,""EveryTicks"":5,
                ""MinUnits"":2,""PerUnit"":true,""Mass"":7,""Energy"":19}],
                ""Enhancements"":[{""Faction"":""0"",""Slot"":1,""Mass"":2,""Energy"":3,""Work"":1,""Hull"":1.3}]
            }");
            using var world=new World(Flat(With(pack)));
            var p=world.Players[0];
            var gen=world.Specs["0.gen1"];
            world.Add(gen,0,new Vector2(60,44));
            Advance(world,11);
            float lone=p.Mass;
            var second=world.Add(gen,0,new Vector2(44,62));
            Advance(world,5);
            float earnedMass=p.Mass-lone;
            float earnedEnergy=p.Energy-200;
            second.Off=true;
            Advance(world,5);
            Test.Check("30.07",lone==100 && earnedMass==14 && earnedEnergy==38 && p.Mass==114 && world.Players[1].Mass==100,
                $"One plant grants {lone-100:0} mass. Two plants grant {earnedMass:0} mass and {earnedEnergy:0} energy. Disabling one stops later pulses at {p.Mass:0} mass.");

            var cmd=world.Get(p.Commander);
            float stock=cmd.MaxHP;
            cmd.HP=stock*.7f;
            world.EnhancementCost(cmd,Enhancement.Engineering,out float mass,out float energy,out float work);
            Command(world,cmd,ActionKind.Enhance,(int)Enhancement.Engineering);
            Advance(world,5);
            bool installed=cmd.Has(Enhancement.Engineering);
            float modified=cmd.MaxHP;
            float fraction=cmd.HP/cmd.MaxHP;
            world.Refit(cmd,cmd.Def);
            float refit=cmd.MaxHP;
            Command(world,cmd,ActionKind.RemoveEnhancement,(int)Enhancement.Engineering);
            Test.Check("30.08",installed && mass==2 && energy==3 && work==1 && Math.Abs(modified-stock*1.3f)<.01f &&
                refit==modified && !cmd.Has(Enhancement.Engineering) && Math.Abs(cmd.MaxHP-stock)<.01f && Math.Abs(fraction-.7f)<.015f,
                $"Custom Engineering cost {mass:0} mass, {energy:0} energy, and {work:0} work. Hull rose from {stock:0} to {modified:0}, survived refit at {refit:0}, and returned to {cmd.MaxHP:0} on removal.");
        }

        static void CustomAi()
        {
            var ai=Json(@"{
                ""Id"":""early-raiders"", ""Name"":""Early raiders"", ""Version"":""1.0.0"",
                ""AI"":[{""Faction"":""1"",""AssaultAt"":1,""Aggression"":3,""Focus"":1}]
            }");
            using var standard=new World(Flat(ai:true));
            using var edited=new World(Flat(With(ai),ai:true));
            int Baseline(World world)
            {
                var units=new List<Unit>();
                for (int i=0;i<4;i++) units.Add(world.Add(world.Specs["1.tank1"],1,new Vector2(250+i*4,259)));
                world.Tick=20;
                world.Step(None);
                return units.Count(u=>u.First?.Kind==ActionKind.Advance);
            }
            int vanilla=Baseline(standard), custom=Baseline(edited);
            Test.Check("30.09",vanilla==0 && custom==4,
                $"At second 2 the default AI issued {vanilla} advances. The JSON AI opening issued {custom} advances for four tanks.");
        }

        static void InterfaceAndDependencies()
        {
            var foundry=Example("harbor-foundry");
            var observer=Example("observer-lens");
            var themed=Json(@"{
                ""Id"":""chartroom"", ""Name"":""Chartroom"", ""Version"":""1.0.0"",
                ""UI"":{""Accent"":""#F09050"",""Label"":""Chartroom"",""Hide"":[""Ranges""],""Show"":[""Sensors""],
                    ""Keys"":[{""Action"":""Toggle weapon ranges"",""Key"":""G""}]}
            }");
            var node=new GameObject("Mod interface verification");
            node.SetActive(false);
            try
            {
                var game=node.AddComponent<Game>();
                game.Ranges=true;
                game.Sensors=false;
                game.Keys["Toggle weapon ranges"]=KeyCode.F10;
                Mods.Style(game,new[]{themed});
                var accent=Mods.Accent(game,Color.black);
                var label=Mods.Interface(game)?.Label;
                bool switched=game.Sensors && !game.Ranges;
                game.Keys.TryGetValue("Toggle weapon ranges",out var customKey);
                Mods.Style(game,Array.Empty<ModPack>());
                game.Keys.TryGetValue("Toggle weapon ranges",out var originalKey);
                Test.Check("30.10",label=="Chartroom" && accent.r>.9f && accent.b<.4f && switched &&
                    game.Ranges && !game.Sensors && Mods.Interface(game)==null,
                    $"Runtime interface selected {label}, orange RGB {accent.r:0.00}/{accent.g:0.00}/{accent.b:0.00}, and replaced then restored sensor and range visibility.");
                Test.Check("30.11",customKey==KeyCode.G && originalKey==KeyCode.F10,
                    $"The Controls dictionary bound Toggle weapon ranges to {customKey} and restored {originalKey} when the pack was removed.");
            }
            finally { UnityEngine.Object.DestroyImmediate(node); }

            string uiOnly=With(themed), mixed=With(observer,foundry);
            using var world=new World(Flat(uiOnly));
            Test.Check("30.16",uiOnly.Length==0 && world.Factions.Count==4 && !mixed.Contains(observer.Id,StringComparison.Ordinal),
                $"The UI-only package produced a {uiOnly.Length}-byte simulation bundle and left {world.Factions.Count} factions. A mixed bundle excludes the dependent UI pack.");

            var outdated=Json(@"{""Id"":""harbor-foundry"",""Name"":""Old foundry"",""Version"":""0.5.0""}");
            var requested=new HashSet<string>{foundry.Id,observer.Id};
            var oldEntries=Mods.Resolve(new List<Mods.LocalPack>{new Mods.LocalPack{Pack=observer},new Mods.LocalPack{Pack=outdated}},requested);
            var newEntries=Mods.Resolve(new List<Mods.LocalPack>{new Mods.LocalPack{Pack=observer},new Mods.LocalPack{Pack=outdated},new Mods.LocalPack{Pack=foundry}},requested);
            var failed=oldEntries.Find(x=>x.Pack==observer);
            Test.Check("30.17",!failed.Active && !string.IsNullOrEmpty(failed.Error) &&
                newEntries[0].Pack==foundry && newEntries[1].Pack==observer && newEntries[1].Active && !newEntries[2].Active,
                $"Foundry 0.5.0 blocked Observer Lens. Installing {foundry.Version} loads {newEntries[0].Pack.Id} before {newEntries[1].Pack.Id} and supersedes the old file.");
        }

        static void MapsAndMissions()
        {
            string authored=Resources.Load<TextAsset>("TidelockLibrary/oxhead-reach").text;
            var mission=new ScenarioDefinition
            {
                Title="Hold at Oxhead County",Brief="Keep the west bank.",
                Goal=ScenarioGoal.Hold,Team=0,Seconds=18,
                Waves=new[]{new ScenarioWave{Second=1,Units=new[]{new ScenarioUnit
                {
                    Seat=1,Count=2,Spec="1.tank1",Position=new Vector2(295,250)
                }}}}
            };
            var pack=new ModPack
            {
                Id="oxhead-pool",Name="Oxhead pool",
                Presets=new[]{
                    new ModPreset{Name="Oxhead",Map=authored},
                    new ModPreset{Name="Hold at Oxhead",Map=authored,Scenario=JsonUtility.ToJson(mission)}
                }
            };
            var restored=Json(JsonUtility.ToJson(pack));
            var presets=Mods.Presets(restored);
            var setup=Flat();
            bool staged=Mods.UsePreset(setup,presets[0],out _);
            var chart=new Field(setup);
            Test.Check("30.12",staged && presets.Length==2 && setup.Map==MapKind.Custom && chart.Size==500 &&
                chart.Deposits.Count==20 && chart.Height(new Vector2(250,250))>0 && chart.Height(new Vector2(240,109))<0,
                $"The imported two-preset map pool placed a {chart.Size:0}-unit chart with {chart.Deposits.Count} resource sites, a dry central ford and a submerged channel.");
            bool stagedMission=Mods.UsePreset(setup,presets[1],out _);
            using var world=new World(setup);
            Advance(world,12);
            int wave=world.Units.Count(u=>u.Owner==1 && u.Def.Id=="1.tank1");
            Test.Check("30.13",stagedMission && setup.Mode==Rule.Scenario && world.ObjectiveText==mission.Brief && wave==2,
                $"Custom scenario stated '{world.ObjectiveText}' and spawned {wave} attack tanks by tick {world.Tick}.");
        }

        static void VictoryLogic()
        {
            var pack=Json(@"{
                ""Id"":""shore-claim"", ""Name"":""Shore claim"", ""Version"":""1.0.0"",
                ""Victory"":[{""Name"":""Bank secured"",""Team"":0,""StartSecond"":0,""HoldSeconds"":1,""When"":[
                    {""Metric"":1,""Blueprint"":""0.tank1"",""Position"":{""x"":155,""y"":155},""Radius"":11,""Amount"":1},
                    {""Metric"":2,""Amount"":110}
                ]}]
            }");
            using var world=new World(Flat(With(pack)));
            var u=world.Add(world.Specs["0.tank1"],0,new Vector2(155,155));
            Advance(world,20);
            int below=world.Winner;
            world.Players[0].Mass=110;
            Advance(world,6);
            int early=world.Winner;
            world.Remove(u);
            Advance(world,2);
            world.Add(world.Specs["0.tank1"],0,new Vector2(155,155));
            Advance(world,8);
            int interrupted=world.Winner;
            Advance(world,3);
            Test.Check("30.14 30.19",below==-1 && early==-1 && interrupted==-1 && world.Winner==0 &&
                world.Notices.Exists(n=>n.Text=="Bank secured"),
                $"The JSON victory rule held team 0 at winner {below} before reserves and {interrupted} after interrupted control, then awarded winner {world.Winner} at tick {world.Tick}.");
        }

        static void VaultPayload()
        {
            var source=Resources.Load<TextAsset>("TidelockLibrary/harbor-foundry").bytes;
            using var hash=SHA256.Create();
            string hex=BitConverter.ToString(hash.ComputeHash(source)).Replace("-","").ToLowerInvariant();
            var decoded=Game.ReadVaultPayload(Convert.ToBase64String(source),hex,source.Length,Mods.PackLimit);
            string folder=Path.Combine(Path.GetTempPath(),"tide-packs-"+Guid.NewGuid().ToString("N"));
            try
            {
                var file=Mods.Install(decoded,folder);
                var imported=Mods.Read(Mods.ReadFile(Path.Combine(folder,file),Mods.PackLimit));
                bool rejected=false;
                try { Game.ReadVaultPayload(Convert.ToBase64String(source),new string('0',64),source.Length,Mods.PackLimit); }
                catch (InvalidDataException) { rejected=true; }
                Test.Check("30.18",imported.Id=="harbor-foundry" && decoded.SequenceEqual(source) && rejected,
                    $"The vault download path verified and installed {decoded.Length} bytes as {file}, then rejected a bad checksum.");
            }
            finally { if (Directory.Exists(folder)) Directory.Delete(folder,true); }
        }
    }
}
