using System;
using UnityEngine;

namespace Tide
{
    public static class StrategyProof
    {
        public static void Verify()
        {
            CheckDeployment();
            CheckVictoryRules();
            CheckCampaign();
            CheckSurvival();
            CheckComputerOpening();
        }

        static void CheckDeployment()
        {
            using var world=new World(new Setup());
            foreach (var player in world.Players)
            {
                Require(world.Get(player.Commander)?.Facing==0,"north-facing commander");
                Require(world.Units.Exists(u=>u.Owner==player.Id && u.Def.Factory==Branch.Land),"starter land factory");
                Require(world.Units.FindAll(u=>u.Owner==player.Id && u.Role==Role.Extractor).Count>=2,"starter deposits");
            }
            using var stress=new World(new Setup { Army=3 });
            foreach (var player in stress.Players) Require(player.Count==200,"stress army size");
        }

        static void CheckVictoryRules()
        {
            var seats=new[]
            {
                new Seat { Team=0, Spawn=0 },
                new Seat { Team=0, Spawn=2 },
                new Seat { Team=1, Spawn=1, Faction=1 }
            };
            using var share=new World(new Setup { Seats=seats, Inherit=Inheritance.FullShare });
            var unit=share.Units.Find(u=>u.Owner==0 && u.Role==Role.Engineer);
            share.Remove(share.Get(share.Players[0].Commander));
            share.Victory();
            Require(share.Players[0].Out && unit.Owner==1 && share.Winner==-1,"living ally inherits the defeated army");

            using var shortShare=new World(new Setup { Seats=seats, Inherit=Inheritance.UntilDeath });
            unit=shortShare.Units.Find(u=>u.Owner==0 && u.Role==Role.Engineer);
            shortShare.Transfer(unit,1);
            shortShare.Remove(shortShare.Get(shortShare.Players[0].Commander));
            shortShare.Victory();
            Require(unit.Dead,"gifts expire with their original owner");

            using var supremacy=new World(new Setup { Mode=Rule.Supremacy });
            foreach (var enemy in supremacy.Units)
                if (enemy.Owner==1 && (enemy.Def.Builder || enemy.Def.Factory!=Branch.None)) supremacy.Remove(enemy);
            supremacy.Victory();
            Require(supremacy.Winner==0,"supremacy checks industrial capacity");

            using var annihilation=new World(new Setup { Mode=Rule.Annihilation });
            annihilation.Remove(annihilation.Get(annihilation.Players[1].Commander));
            annihilation.Victory();
            Require(annihilation.Winner==-1,"annihilation allows play after commander loss");
            foreach (var enemy in annihilation.Units)
                if (enemy.Owner==1) annihilation.Remove(enemy);
            annihilation.Victory();
            Require(annihilation.Winner==0,"annihilation requires all opposing assets");
        }

        static void CheckCampaign()
        {
            var config=new Setup();
            Campaign.Configure(config,1);
            using var convoy=new World(config);
            Require(convoy.HasObjectivePosition && convoy.Units.Exists(u=>u.Owner==0 && u.Role==Role.Transport),"convoy beacon and lift");
            Unit engineer=convoy.Units.FindLast(u=>u.Owner==0 && u.Role==Role.Engineer);
            engineer.Pos=convoy.ObjectivePosition;
            convoy.Victory();
            Require(convoy.Winner==0,"convoy delivery");

            Campaign.Configure(config,3);
            using var orison=new World(config);
            Unit reactor=orison.Units.Find(u=>u.Owner==1 && u.Role==Role.Reactor);
            Require(orison.HasObjectivePosition && reactor!=null,"reactor objective");
            orison.Remove(reactor);
            orison.Victory();
            Require(orison.Winner==0,"reactor destruction");
        }

        static void CheckSurvival()
        {
            using var world=new World(new Setup { Mode=Rule.Survival, Map=MapKind.Survival });
            world.Tick=250;
            world.Think();
            Require(world.Players[1].Count>=3 && world.Winner==-1,"first survival assault");
            world.Tick=2400;
            world.Victory();
            Require(world.Winner==0,"hold until evacuation");
        }

        static void CheckComputerOpening()
        {
            var config=new Setup { Mode=Rule.Sandbox };
            config.Seats[0].AI=true;
            config.Seats[1].Team=0;
            using var world=new World(config);
            int before=world.Players[0].Count;
            for (int i=0;i<310;i++) world.Step(null);
            Require(world.Players[0].Count>before && world.Players[0].MassRate>10,"streaming bot economy");
            Require(world.Units.Exists(u=>u.Owner==0 && u.Def.Factory==Branch.Air && u.Ready),"bot air production");
        }

        static void Require(bool condition,string feature)
        {
            if (!condition) throw new InvalidOperationException("Strategy verification: "+feature);
        }
    }
}
