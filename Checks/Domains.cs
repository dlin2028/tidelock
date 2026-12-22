using System;
using System.Linq;
using UnityEngine;

namespace Tide
{
    public static class Domains
    {
        public static void Run()
        {
            Duel("12.01", "0.arty1", "1.gen1", 35, 35, 48);
            Duel("12.02", "0.fighter1", "1.bomber1", 25, 25, 16);
            Duel("12.02", "0.bomber1", "1.gen1", 32, 32, 17);
            Duel("13.01", "0.frigate1", "1.frigate1", 105, 105, 26);
            Duel("13.02", "0.destroyer2", "1.naval1", 110, 110, 50);
            Duel("13.03", "0.cruiser2", "1.bomber1", 122, 122, 34);
            Duel("12.03 12.09 13.04 13.22", "0.battleship3", "1.gen1", 112, 205, 0);
            Duel("13.05", "0.battlecruiser3", "1.frigate1", 125, 125, 56);
            Duel("12.04 12.12 13.06", "0.submarine1", "1.frigate1", 116, 116, 25);
            Duel("12.10 13.09", "0.torpedobomber2", "1.submarine1", 128, 128, 24);
            Duel("13.10", "0.torpedobomber2", "1.destroyer2", 114, 114, 24);
            Duel("13.10", "0.navalbomber2", "1.naval1", 120, 120, 21);
            Duel("13.10 13.23", "0.navalbomber2", "1.submarine1", 120, 120, 21, false);
            Duel("12.11", "0.aa1", "1.bomber1", 35, 35, 22);
            Duel("13.11", "0.torpedo1", "1.submarine1", 130, 130, 24);
            Duel("13.23", "0.frigate1", "1.submarine1", 110, 110, 20, false);
            Duel("12.07", "2.supergun4", "1.gen1", 24, 415, 75);
            Missile();
            SiegeVictory();
            Sensors();
            Crossing();
            EngineerCrossings();
            Reposition();
            Salvage();
            DeflectTorpedo();
            Escort();
            Production();
            Expedition();
        }

        static World Channel(bool fog = false, int scale = 1)
        {
            float[] bed = { 3, 3, 3, 2, -4, -10, -10, -10, -4, 2, 3, 3, 3 };
            var map = new CustomMap
            {
                Size = 240 * scale, Resolution = bed.Length, Heights = new float[bed.Length * bed.Length],
                Starts = new[] { new Vector2(25, 20) * scale, new Vector2(210, 220) * scale },
                Rocks = Array.Empty<Vector2>(), Trees = Array.Empty<Vector2>(),
                Ruins = Array.Empty<Vector2>(), Deposits = Array.Empty<Deposit>()
            };
            for (int i = 0; i < map.Heights.Length; i++) map.Heights[i] = bed[i % bed.Length];
            var w = new World(new Setup
            {
                Mode = Rule.Sandbox, Fog = fog, Army = 0, Map = MapKind.Custom,
                Custom = JsonUtility.ToJson(map), StartMass = 1200, StartEnergy = 6000,
                Seats = new[] { new Seat { Name = "West" }, new Seat { Name = "East", Spawn = 1, Team = 1, Faction = 1 } }
            });
            foreach (var u in w.Units) w.Remove(u);
            return w;
        }

        static Unit Add(World w, string spec, int owner, float x, float y) =>
            w.Add(w.Specs[spec], owner, new Vector2(x,y));

        static void Order(World w, Unit who, ActionKind kind, Vector2 pos = default, int target = 0, string text = "")
        {
            w.Issue(new Command { Player = who.Owner, Kind = kind, Pos = pos, Target = target, Text = text, Ids = new[]{who.Id} });
        }

        static void Until(World w, int limit, Func<bool> condition)
        {
            for (int i = 0; i < limit && !condition(); i++) w.Step(null);
        }

        static void Duel(string ids, string attacker, string target, float x, float enemyX, float ahead, bool expectHit = true)
        {
            using var w = Channel(scale: attacker == "2.supergun4" ? 2 : 1);
            var a = Add(w, attacker, 0, x, 60);
            var b = Add(w, target, 1, enemyX, 60 + ahead);
            b.Stance = 2;
            float range = Vector2.Distance(a.Pos, b.Pos);
            Order(w, a, ActionKind.Attack, b.Pos, b.Id);
            if (a.Role == Role.Supergun) w.Add(w.Specs["3.reactor4"], a.Owner, new Vector2(25, 25));
            if (a.Role is Role.Bomber or Role.TorpedoBomber or Role.Supergun) Until(w, 300, () => b.HP < b.MaxHP);
            else for (int i = 0; i < 180 && b.HP == b.MaxHP; i++, w.Tick++) w.Combat();
            Test.Check(ids, (b.HP < b.MaxHP) == expectHit,
                $"{a.Def.Name} versus {b.Def.Name} at {range:F0} range dealt {b.MaxHP-b.HP:F1} of {b.MaxHP:F1} hull");
        }

        static void Missile()
        {
            using var w = Channel(scale: 2);
            var sub = Add(w, "0.missilesub3", 0, 238, 25);
            var baseUnit = Add(w, "1.gen1", 1, 426, 311);
            sub.Ammo = 1;
            Order(w, sub, ActionKind.Missile, baseUnit.Pos);
            Until(w, 51, () => w.Shots.Any(s=>s.Gun.Kind == ShotKind.Nuke));
            bool launched = w.Shots.Any(s=>s.Gun.Kind == ShotKind.Nuke);
            Until(w, 200, ()=>baseUnit.Dead);
            Test.Check("12.07 13.07", launched && sub.Layer == Layer.Sub && sub.Ammo == 0 && baseUnit.Dead,
                $"Submerged launch spent {1-sub.Ammo} missile and left the inland target at {baseUnit.HP:F0} hull");
        }

        static void Sensors()
        {
            using var w = Channel(true, scale: 2);
            var enemy = Add(w, "0.submarine1", 1, 240, 315);
            var buoy = Add(w, "0.sonar1", 0, 240, 135);
            w.UpdateIntel();
            var buoyReturn = w.Seen(0, enemy);
            w.Remove(buoy);
            w.UpdateIntel();
            var silent = w.Seen(0, enemy);
            var ship = Add(w, "0.mobilesonar2", 0, 240, 22);
            Order(w, ship, ActionKind.Move, new Vector2(240, 91));
            Until(w, 250, ()=>w.Seen(0,enemy) != Visibility.Hidden);
            Test.Check("12.04 13.13", buoyReturn == Visibility.Unknown && silent == Visibility.Hidden,
                $"Stationary sonar tracked a submarine 180 units away as {buoyReturn}; removing the buoy gave {silent}");
            Test.Check("13.14", w.Seen(0, enemy) == Visibility.Unknown && ship.Pos.y > 35,
                $"Mobile sonar moved {ship.Pos.y-22:F1} units before acquiring a submerged contact");
            var stealth = Add(w, "1.submarine1", 1, 247, 300);
            w.UpdateIntel();
            var hidden = w.Seen(0,stealth);
            stealth.Off = true;
            w.UpdateIntel();
            Test.Check("12.08", hidden == Visibility.Hidden && w.Seen(0,stealth) == Visibility.Unknown,
                $"Submarine stealth changed its sonar contact from {w.Seen(0,stealth)} to {hidden} when powered");
            Add(w,"0.radar2",0,30,20);
            var tank = Add(w,"1.tank1",1,30,98);
            w.UpdateIntel();
            var baseline = w.Seen(0,tank);
            Add(w,"1.jammer2",1,33,98);
            w.UpdateIntel();
            int decoys = w.Contacts(0).Count(c=>c.Id<0);
            var masked = w.Seen(0,tank);
            Add(w,"0.scout1",0,35,84);
            w.UpdateIntel();
            Test.Check("12.08", baseline==Visibility.Unknown && masked==Visibility.Hidden && decoys>0 && w.Seen(0,tank)==Visibility.Visible,
                $"Jamming hid a radar contact and created {decoys} false returns; a nearby scout identified the tank as {w.Seen(0,tank)}");
        }

        static void SiegeVictory()
        {
            using var w = Channel(scale: 2);
            w.Config.Mode = Rule.Assassination;
            w.Add(w.Find(0,Role.Commander),0,new Vector2(22,21));
            var enemy = w.Add(w.Find(1,Role.Commander),1,new Vector2(415,188));
            var siege = Add(w,"2.supergun4",0,26,100);
            Add(w,"3.reactor4",0,60,60);
            Order(w,siege,ActionKind.Attack,enemy.Pos,enemy.Id);
            Until(w,700,()=>w.Winner>=0);
            Test.Check("12.07",enemy.Dead && w.Winner==0,
                $"The experimental artillery destroyed the opposing commander at {Vector2.Distance(enemy.Pos,siege.Pos):F0} range and team {w.Winner} won");
        }

        static void Crossing()
        {
            foreach (string entry in new[] { "0.tank2", "2.tank2", "1.destroyer2" })
            {
                using var w = Channel();
                var u = Add(w, entry, 0, 49, 100);
                var goal = new Vector2(198,100);
                Unit tower = null, industry = null;
                if (entry == "0.tank2")
                {
                    tower = Add(w,"1.turret1",1,190,190);
                    industry = Add(w,"1.gen1",1,212,100);
                    u.Stance = 2;
                }
                Order(w, u, ActionKind.Move, goal);
                bool sampled = false;
                float waterHeight = 0;
                for (int i = 0; i < 640 && u.Pos.x < goal.x-3; i++)
                {
                    w.Step(null);
                    if (u.Pos.x > 110 && u.Pos.x < 130) { sampled = true; waterHeight = u.Y; }
                }
                bool hover = u.Layer == Layer.Hover;
                string ids = entry == "0.tank2" ? "12.05 12.13" : hover ? "12.06" : "13.16";
                Test.Check(ids, sampled && (hover ? waterHeight > 0 : waterHeight < -2) && w.Map.Height(u.Pos) > 0 && u.Pos.x > 190,
                    $"{u.Def.Name} crossed a deep channel at height {waterHeight:F1} and reached x={u.Pos.x:F1} on the far bank");
                if (industry != null)
                {
                    Order(w,u,ActionKind.Attack,industry.Pos,industry.Id);
                    Until(w,280,()=>industry.Dead);
                    Test.Check("12.01 12.13", industry.Dead && u.HP==u.MaxHP && tower.HP==tower.MaxHP,
                        $"Amphibious flank destroyed the coastal generator beyond the point defense with {u.HP:F0}/{u.MaxHP:F0} raider hull");
                }
            }
        }

        static void EngineerCrossings()
        {
            using var w = Channel();
            using var fleet = new Fleet(w);
            for (int faction = 0; faction < 4; faction++)
            for (int tier = 1; tier <= 3; tier++)
            {
                Spec spec = w.Find(faction, Role.Engineer, tier);
                var unit = w.Add(spec, 0, new Vector2(49, 100));
                unit.Facing = unit.PrevFacing = 90;
                Order(w, unit, ActionKind.Move, new Vector2(198, 100));
                bool deep = false, afloat = true, opening = false, closing = false;
                float previous = 0;
                for (int tick = 0; tick < 550 && unit.Pos.x < 194; tick++)
                {
                    w.Step(null);
                    float bed = w.Map.Height(unit.Pos);
                    float extension = fleet.SampleFloats(unit);
                    if (bed < -8)
                    {
                        deep = true;
                        afloat &= unit.Y >= 0 && unit.Y < .5f && (faction == 2 || extension == 1);
                    }
                    if (extension > 0 && extension < 1)
                    {
                        opening |= extension > previous;
                        closing |= extension < previous;
                    }
                    previous = extension;
                }
                Test.Check("12.06", deep && afloat && unit.Pos.x >= 194 && previous == 0 &&
                    (faction == 2 || opening && closing),
                    $"{spec.Id} crossed the channel at the surface and reached the far bank with its floats stowed.");
                w.Remove(unit);
            }
        }

        static void Salvage()
        {
            using var w = Channel();
            var victim = Add(w,"1.frigate1",1,120,120);
            w.Kill(victim);
            var wreck = w.Units.FirstOrDefault(u=>!u.Dead && u.Role==Role.Wreck);
            var engineer = Add(w,"0.engineer1",0,122,130);
            if (wreck != null) Order(w, engineer, ActionKind.Reclaim,wreck.Pos,wreck.Id);
            Until(w,400,()=>wreck==null || wreck.Dead);
            Test.Check("13.21", wreck != null && wreck.Y < 0 && wreck.Dead && w.Players[0].Reclaimed > 0,
                $"Salvaging the sunken frigate at height {wreck?.Y:F1} recovered {w.Players[0].Reclaimed:F1} mass");
        }

        static void Reposition()
        {
            using var w = Channel(scale: 2);
            var battleship = Add(w,"0.battleship3",0,238,29);
            var outpost = Add(w,"1.gen1",1,416,440);
            float startRange = Vector2.Distance(battleship.Pos,outpost.Pos);
            Order(w,battleship,ActionKind.Move,new Vector2(238,300));
            Until(w,720,()=>outpost.Dead);
            Test.Check("12.03",startRange>battleship.Def.Guns[0].Range && outpost.Dead && battleship.Pos.y>90,
                $"The battleship started {startRange:F0} units offshore from the outpost, advanced {battleship.Pos.y-29:F0} along the coast and destroyed it");

            var escort = Add(w,"0.aa1",0,27,47);
            Order(w,escort,ActionKind.Move,new Vector2(29,130));
            Until(w,260,()=>escort.Pos.y>124);
            var bomber = Add(w,"1.bomber1",1,27,145);
            Order(w,escort,ActionKind.Attack,bomber.Pos,bomber.Id);
            Until(w,50,()=>bomber.HP<bomber.MaxHP);
            Test.Check("12.11",escort.Pos.y>120 && bomber.HP<bomber.MaxHP,
                $"Mobile air defense traveled {escort.Pos.y-47:F0} units and dealt {bomber.MaxHP-bomber.HP:F0} hull damage at its new position");
        }

        static void DeflectTorpedo()
        {
            using var w = Channel();
            var sub = Add(w,"0.submarine1",0,119,57);
            var yard = Add(w,"1.naval1",1,119,87);
            var cruiser = Add(w,"1.cruiser2",1,125,83);
            Order(w,sub,ActionKind.Attack,yard.Pos,yard.Id);
            bool launched = false, intercepted = false;
            for (int i=0;i<24;i++,w.Tick++)
            {
                w.Combat();
                launched |= w.Shots.Any(s=>s.Source == sub.Id && s.Gun.Kind==ShotKind.Torpedo);
                intercepted |= cruiser.Mounts[2].Cooldown > 0;
            }
            Test.Check("13.12", launched && intercepted && yard.HP == yard.MaxHP,
                $"The escort fired its anti-torpedo mount={intercepted} and the yard retained {yard.HP:F0}/{yard.MaxHP:F0} hull");
        }

        static void Escort()
        {
            using var w = Channel();
            var tank=Add(w,"1.tank1",1,36,83);
            var shield=Add(w,"1.mobileshield2",1,40,81);
            var engineer=Add(w,"1.engineer1",1,32,82);
            var gun=Add(w,"0.arty1",0,36,45);
            tank.Stance=2;
            Order(w,gun,ActionKind.Attack,tank.Pos,tank.Id);
            for (int i=0;i<70 && shield.Shield==shield.Def.Shield;i++,w.Tick++) w.Combat();
            Test.Check("12.15",shield.Shield < shield.Def.Shield && tank.HP==tank.MaxHP && engineer.HP==engineer.MaxHP,
                $"Mobile shield took {shield.Def.Shield-shield.Shield:F0} charge damage while the tank and engineer kept full hull");
        }

        static void Production()
        {
            using var w = Channel();
            var yard = Add(w,"0.naval1",0,120,50);
            Order(w,yard,ActionKind.Train,text:"0.frigate1");
            Until(w,750,()=>w.Units.Any(u=>u.Ready && u.Role==Role.Frigate));
            var ship = w.Units.FirstOrDefault(u=>u.Ready && u.Role==Role.Frigate);
            Test.Check("13.15", ship!=null && w.Map.Height(ship.Pos)<0,
                $"Naval yard completed {w.Units.Count(u=>u.Ready && u.Role==Role.Frigate)} frigate in open water by tick {w.Tick}");
            var carrier=Add(w,"2.carrier3",0,128,155);
            Order(w,carrier,ActionKind.Train,text:"2.fighter1");
            Until(w,250,()=>w.Units.Any(u=>u.Ready && u.Role==Role.Fighter));
            var fighter=w.Units.FirstOrDefault(u=>u.Ready && u.Role==Role.Fighter);
            Test.Check("13.08",fighter!=null, $"Carrier produced {w.Units.Count(u=>u.Ready && u.Role==Role.Fighter)} fighter by tick {w.Tick}");
            if (fighter!=null)
            {
                fighter.Fuel=0; fighter.HP=fighter.MaxHP*.4f;
                Until(w,300,()=>fighter.Fuel>fighter.Def.Fuel*.95f && fighter.HP>=fighter.MaxHP*.98f);
            }
            Test.Check("12.16 13.18",fighter!=null && fighter.Fuel>fighter.Def.Fuel*.95f && fighter.HP>=fighter.MaxHP*.98f,
                $"Carrier serviced the damaged fighter to {fighter?.Fuel:F0} fuel and {fighter?.HP:F0}/{fighter?.MaxHP:F0} hull");
            var deep=Add(w,"1.carrier4",0,120,205);
            Order(w,deep,ActionKind.Dive);
            Until(w,40,()=>deep.Y < -1);
            float depth=deep.Y;
            Order(w,deep,ActionKind.Dive);
            Until(w,50,()=>deep.Y>=0);
            Test.Check("13.17 13.19", depth < -1 && deep.Def.Tier == 4 && deep.Layer==Layer.Naval && deep.Y>=0,
                $"Experimental carrier submerged to {depth:F1} and resurfaced to {deep.Y:F1}");
        }

        static void Expedition()
        {
            using var w = Channel();
            var air = Add(w,"0.transport1",0,40,62);
            var engineer = Add(w,"0.engineer2",0,43,65);
            var destination = new Vector2(201,62);
            Order(w,air,ActionKind.Load,engineer.Pos,engineer.Id);
            Until(w,160,()=>engineer.Carrier==air.Id);
            bool boarded=engineer.Carrier==air.Id;
            Order(w,air,ActionKind.Unload,destination);
            Until(w,450,()=>engineer.Carrier==0);
            Test.Check("12.14",boarded && engineer.Pos.x>180,
                $"Transport boarded the engineer={boarded} and delivered it from x=43 to x={engineer.Pos.x:F1} across the channel");
            Order(w,engineer,ActionKind.Build,engineer.Pos+Vector2.up*9,text:"0.gen1");
            Until(w,300,()=>w.Units.Any(u=>u.Def.Id=="0.gen1" && u.Ready));
            w.Step(null);
            var power=w.Units.FirstOrDefault(u=>u.Def.Id=="0.gen1" && u.Ready);
            Test.Check("12.17",power!=null && power.Pos.x>180 && w.Players[0].EnergyRate>0,
                $"Island construction produced {power?.Def.Name} at x={power?.Pos.x:F1} delivering {w.Players[0].EnergyRate:F0} energy per second");
            if (power != null)
            {
                var site = power.Pos + Vector2.right * w.SiteSpacing(power.Def, w.Specs["0.land1"]);
                Order(w,engineer,ActionKind.Build,site,text:"0.land1");
            }
            Until(w,700,()=>w.Units.Any(u=>u.Def.Id=="0.land1" && u.Ready));
            var islandYard = w.Units.FirstOrDefault(u=>u.Def.Id=="0.land1" && u.Ready);
            if (islandYard!=null) Order(w,islandYard,ActionKind.Train,text:"0.tank1");
            Until(w,180,()=>w.Units.Any(u=>u.Def.Id=="0.tank1" && u.Ready));
            var islandTank = w.Units.FirstOrDefault(u=>u.Def.Id=="0.tank1" && u.Ready);
            Test.Check("12.17",islandTank!=null && islandTank.Pos.x>180,
                $"The new island factory produced {islandTank?.Def.Name} at x={islandTank?.Pos.x:F1}");
            Add(w,"0.gen2",0,195,105);
            Add(w,"0.mex2",0,214,105);
            var builder=Add(w,"0.engineer2",0,120,128);
            Order(w,builder,ActionKind.Build,new Vector2(120,138),text:"0.tidal2");
            Until(w,1900,()=>w.Units.Any(u=>u.Def.Id=="0.tidal2" && u.Ready));
            w.Step(null);
            var tidal=w.Units.FirstOrDefault(u=>u.Def.Id=="0.tidal2" && u.Ready);
            Test.Check("13.20",tidal!=null && tidal.Layer==Layer.Sub && tidal.Y<0 && w.Players[0].EnergyRate>200 && w.Players[0].EnergyCap>=7800,
                $"Subsea plant at height {tidal?.Y:F1} brought generation to {w.Players[0].EnergyRate:F0} and storage to {w.Players[0].EnergyCap:F0}");
        }
    }

    public sealed partial class Fleet
    {
        internal float SampleFloats(Unit unit)
        {
            var design = GetDesign(unit.Def, 0);
            float movement = 1, heading = unit.Facing;
            Travel(unit, design, unit.Pos, ScaleOf(unit), world.Tick * World.Dt, ref heading, ref movement,
                out _, out _, out var drive);
            var pair = design.Parts.FindAll(p => p.Motion == Motion.Pontoon);
            if (pair.Count != (unit.Def.Faction == 2 ? 0 : 2))
                throw new InvalidOperationException("Unexpected float assembly on " + unit.Def.Id);
            foreach (var part in pair)
            {
                Pose(part, unit.Def, unit, Quaternion.identity, 0, 0, movement, 0, out _, out var local, drive: drive);
                if (Mathf.Abs(2 * Mathf.Atan2(new Vector3(local.x, local.y, local.z).magnitude, Mathf.Abs(local.w)) * Mathf.Rad2Deg - 110 * drive.FloatExtension) > .05f)
                    throw new InvalidOperationException("Float angle did not follow the shoreline on " + unit.Def.Id);
            }
            return drive.FloatExtension;
        }
    }
}
