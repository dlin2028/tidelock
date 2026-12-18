using System;
using System.Linq;
using UnityEngine;

namespace Tide
{
    public static class FieldSupport
    {
        public static void Run()
        {
            var map = new CustomMap { Size=300, Resolution=21, Heights=Enumerable.Repeat(2f,441).ToArray(),
                Starts=new[]{new Vector2(25,25),new Vector2(275,275)},Deposits=Array.Empty<Deposit>(),
                Rocks=Array.Empty<Vector2>(), Trees=Array.Empty<Vector2>(), Ruins=Array.Empty<Vector2>() };
            using var w = new World(new Setup { Mode=Rule.Sandbox, Army=0, Map=MapKind.Custom, Custom=JsonUtility.ToJson(map),
                Fog=false, Seats=new[]{new Seat{Faction=0},new Seat{Faction=1,Team=1,Spawn=1}} });
            Unit Add(string key, float x, float y=100) => w.Add(w.Specs[key],0,new Vector2(x,y));
            void Step(int count) { for (int i=0; i<count; i++) w.Step(null); }
            Test.Check("field.catalog", w.Specs.Values.All(d=>!d.Cloak && d.Guns.All(g=>
                g.Kind is not (ShotKind.Tractor or ShotKind.Disruptor) && g.Debuff is not (Debuff.Suppress or Debuff.Expose))),
                "No invisible modifiers, cloak, forced displacement or shield multipliers in the current roster.");
            var truck=Add("0.mobileshield2",60);
            var tank=Add("0.tank1",64);
            var far=Add("0.tank1",72);
            tank.HP=far.HP=50;
            tank.LastHit=0;
            var nest=Add("1.cell",110);
            Add("1.scout1",116);
            var pack=Add("1.tank1",120);
            Add("1.tank1",124);
            Add("1.tank1",128);
            var ram=Add("1.heavy2",132);
            var nurse=Add("3.mobileshield2",170);
            var patient=Add("3.tank1",174);
            patient.HP=50;
            var collector=Add("3.tank2",198);
            var wreck=w.Add(w.Find(-1,Role.Wreck),-1,new Vector2(201,100));
            wreck.Salvage=80;
            Step(1);
            Test.Check("field.immediate",Mathf.Abs(tank.HP-56.8f)<.01f && !w.CanCarry(truck,tank),
                $"First tick after taking fire, armor {tank.HP}, repair target {truck.ServiceTarget}.");
            Step(14);
            Test.Check("field.shop",tank.HP>50 && far.HP==50 && truck.ServiceTarget==tank.Id,
                $"Stationary repair {tank.HP}, distant armor {far.HP}, tool {truck.ServiceTarget}.");
            Test.Check("field.pack",!pack.BrigadePack && pack.BrigadeGuard==0 && nest.BrigadeRelay==1 &&
                ram.Def.Guns.Any(g=>g.Kind==ShotKind.AntiMissile),"Physical screen and autonomous production.");
            Test.Check("field.local",collector.Biomass>0 && nurse.Biomass==0 && nurse.ServiceTarget==0,
                $"Collector holds {collector.Biomass}, remote nurse holds {nurse.Biomass}.");
            var delivery=Add("3.tank2",166);
            delivery.Biomass=40;
            float before=patient.HP;
            Step(8);
            Test.Check("field.delivery",delivery.Biomass<40 && patient.HP>before+5 && nurse.ServiceTarget==patient.Id,
                $"Patient {before} to {patient.HP}, cargo {delivery.Biomass}.");
            var cmd=Add("2.commander",50,180);
            Test.Check("field.optics",!w.CanEnhance(cmd,Enhancement.Teleport) && !w.CanEnhance(cmd,Enhancement.Cloak) &&
                w.Specs["2.silo4"].Vision==100*500f/256 && w.Specs["2.heavy2"].Guns[0].Range==20*500f/256,"Optical coverage replaces instant relocation.");
            var flight=Add("0.airscout3",112,225);
            var plane=Add("0.airscout1",119,225);
            flight.Fuel=flight.Def.Fuel;
            float fuel=plane.Fuel=plane.Def.Fuel*.45f;
            Step(10);
            Test.Check("field.patrol",flight.Def.Sonar>0 && plane.Fuel<=fuel, "Glacier provides sonar without fuel transfer.");
            var forge=Add("0.breakwater4",100,180);
            Test.Check("field.deck",w.CanMake(forge,w.Specs["0.tank1"]) && !w.CanMake(forge,w.Specs["0.heavy3"]),
                "Mobile decks accept light hulls only.");

            using var optics = new World(new Setup { Mode=Rule.Sandbox, Army=0, Map=MapKind.Custom, Custom=JsonUtility.ToJson(map),
                Fog=true, Seats=new[]{new Seat{Faction=2},new Seat{Faction=0,Team=1,Spawn=1}} });
            foreach (var u in optics.Units) optics.Remove(u);
            Unit Place(string key, float x, float y, int owner=0) => optics.Add(optics.Specs[key],owner,new Vector2(x,y));
            var battery=Place("2.heavy3",120,100);
            var target=Place("0.heavy3",120,150,1);
            target.Stance=2;
            Place("2.gen3",95,94);
            Place("2.radar2",80,94);
            for(int i=0;i<28;i++) optics.Step(null);
            var contact=optics.Seen(0,target);
            int initial=battery.Mounts[0].Sequence;
            Place("2.arty1",130,120);
            for(int i=0;i<28;i++) optics.Step(null);
            Test.Check("field.identification",contact is Visibility.Unknown or Visibility.Tracked && initial==0 && battery.Mounts[0].Sequence>0,
                $"At 500 m, {contact} contact received {initial} shots, then {battery.Mounts[0].Sequence} with an observer.");

            MovingRepairs(map, "0.mobileshield2", "0.heavy3");
            MovingRepairs(map, "0.engineer1", "0.heavy3");
            MovingRepairs(map, "3.mobileshield2", "3.heavy3");
            MovingRepairs(map, "3.mobilejammer2", "3.heavy3");
            MovingRepairs(map, "0.mobileshield2", "0.heavy3", guard:false);
            MovingRepairs(map, "3.mobileshield2", "3.heavy3", guard:false);
            MovingRepairs(map, "0.mobileshield2", "0.heavy3", version:43);
            map.Heights=Enumerable.Repeat(-12f,441).ToArray();
            MovingRepairs(map, "0.carrier3", "0.battleship3");
            MovingRepairs(map, "0.navalengineer2", "0.battleship3");
            MovingRepairs(map, "3.destroyer2", "3.battleship3");
        }

        static void MovingRepairs(CustomMap map, string provider, string ally, int version=Tape.CurrentVersion, bool guard=true)
        {
            using var w=new World(new Setup { Mode=Rule.Sandbox, Army=0, Map=MapKind.Custom,
                Custom=JsonUtility.ToJson(map), Fog=false, Seats=new[]{new Seat(),new Seat{Team=1,Spawn=1}} }, version);
            foreach(var u in w.Units) w.Remove(u);
            var patient=w.Add(w.Specs[ally],0,new Vector2(120,100));
            float HalfLength(Spec d) => d.HullLength > 0 ? d.HullLength * .51f : d.Radius;
            float spacing=HalfLength(patient.Def)+HalfLength(w.Specs[provider])+1;
            var healer=w.Add(w.Specs[provider],0,patient.Pos-(guard ? Vector2.up : Vector2.right)*spacing);
            bool organic=healer.Def.Faction==3;
            if (organic) healer.Biomass=100;
            patient.HP=patient.MaxHP*.5f;
            w.Issue(new Command { Kind=ActionKind.Move, Ids=new[]{patient.Id}, Pos=new Vector2(120,230) });
            w.Issue(guard
                ? new Command { Kind=ActionKind.Guard, Ids=new[]{healer.Id}, Target=patient.Id, Pos=patient.Pos }
                : new Command { Kind=ActionKind.Move, Ids=new[]{healer.Id}, Pos=healer.Pos+Vector2.up*130 });
            int moving=0;
            float healed=0;
            for (int i=0; i<35; i++)
            {
                w.Hit(patient,2);
                w.Hit(healer,1);
                float hp=patient.HP;
                w.Step(null);
                healed+=patient.HP-hp;
                if (healer.ServiceTarget==patient.Id && patient.HP>hp &&
                    healer.Velocity.sqrMagnitude>.01f && patient.Velocity.sqrMagnitude>.01f) moving++;
            }
            bool paid=!organic || Mathf.Abs((100-healer.Biomass)*8-healed)<.05f;
            Test.Check("field.moving",paid && (version==43 ? healed==0 : moving>0),
                $"v{version} {provider} {(guard ? "guarding" : "beside")} {ally}, {moving} moving heals under fire, {healed} HP restored, supply accounted {paid}.");
            healer.Paused=true;
            float before=patient.HP;
            w.Step(null);
            Test.Check("field.paused",patient.HP==before && healer.ServiceTarget==0,$"{provider} stops treating while paused.");
        }
    }
}
