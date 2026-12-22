using System;
using System.Linq;
using UnityEngine;

namespace Tide
{
    public static class Defenses
    {
        public static void Run()
        {
            PersonalShield();
            MobileShield();
            LayeredShields();
            EconomyRaid();
            LocalDefenses();
            MissileDefense();
            TorpedoDefense();
            MissileProduction();
            EconomyEscalation();
            CoordinatedArsenal();
            SiegeBatteries();
            ExperimentalEconomy();
            Bombing();
            Assault();
        }

        static void PersonalShield()
        {
            using var w = Arena();
            var attack = Beam(w, 0, 80, 68, 100);
            var commander = Place(w, "0.commander", 1, 80, 88);
            commander.Stance = 2;
            Place(w, "0.gen3", 1, 40, 140);
            Place(w, "0.mex3", 1, 65, 140);
            w.Issue(new Command { Player = 1, Kind = ActionKind.Enhance, Ids = new[] { commander.Id }, Value = (int)Enhancement.Shield });
            bool installed = WaitFor(w, () => commander.Has(Enhancement.Shield), 2200);
            Step(w, 250);
            float shield = commander.Shield, hull = commander.HP;
            Fire(w, attack, commander);
            Test.Check("16.01", installed && Close(shield, 19000) && Close(commander.Shield, 18900) && Close(commander.HP, hull),
                $"Commander absorbed 100 damage in its personal shield, charge {shield:F0} to {commander.Shield:F0}, hull {commander.HP:F0}");
        }

        static void MobileShield()
        {
            using var w = Arena();
            var escort = Place(w, "1.mobileshield2", 1, 90, 90);
            var first = Place(w, "0.tank1", 1, 88, 84);
            var second = Place(w, "0.tank1", 1, 92, 84);
            var west = Beam(w, 0, 88, 54, 100);
            var east = Beam(w, 0, 92, 54, 100);
            var north = Beam(w, 0, 88, 110, 100);
            first.Stance = second.Stance = 2;
            var initial = escort.Pos;
            w.Step(new[] { Order(1, ActionKind.Formation, new Vector2(90, 112), escort, first, second) });
            Step(w, 80);
            float travel = (escort.Pos - initial).magnitude;
            float shield = escort.Shield;
            var attackers = new[] { Order(0, ActionKind.Attack, first.Pos, west, first.Id),
                Order(0, ActionKind.Attack, second.Pos, east, second.Id) };
            w.Step(attackers);
            float spent = shield - escort.Shield;
            bool protectedAdvance = Covered(escort, first) && Covered(escort, second)
                && Close(first.HP, first.MaxHP) && Close(second.HP, second.MaxHP) && Close(spent, 200);
            Test.Check("16.02 16.12", travel > 14 && protectedAdvance,
                $"Mobile shield moved {travel:F1} units with two tanks, absorbed {spent:F0}, hulls {first.HP:F0}/{second.HP:F0}");

            float exposed = first.HP;
            w.Step(new[] { Order(1, ActionKind.Move, new Vector2(75, 126), first) });
            Step(w, 55);
            north.Pos = first.Pos + Vector2.up * 13;
            Step(w, 1);
            Fire(w, north, first);
            Step(w, 5);
            Test.Check("16.10", protectedAdvance && !Covered(escort, first) && first.HP < exposed,
                $"Tanks moved under the bubble; the one that exited took direct damage, hull {exposed:F0} to {first.HP:F0}");
        }

        static void LayeredShields()
        {
            using var w = Arena();
            var nearest = Place(w, "0.shield2", 1, 80, 101);
            var farthest = Place(w, "0.shield2", 1, 80, 113);
            var hull = w.Add(Dummy("overlapping bunker", 4000), 1, new Vector2(85, 111));
            float total = nearest.Shield + farthest.Shield;
            const float overflow = 400;
            var beam = Beam(w, 0, 85, 70, total + overflow);
            Fire(w, beam, hull);
            float damage = hull.MaxHP - hull.HP;
            Test.Check("16.03 16.04 16.09", nearest.Def.Building && farthest.Def.Building &&
                Covered(nearest, hull) && Covered(farthest, hull) && Close(nearest.Shield + farthest.Shield, 0)
                && Close(damage, overflow),
                $"Overlapping fixed domes spent {total:F0} shield points and the remaining {damage:F0} reached the bunker");
            Place(w, "0.gen3", 1, 140, 150);
            Step(w, 229);
            float delay = nearest.Shield;
            Step(w, 1);
            bool collapseDelay = Close(delay, 0) && Close(nearest.Shield, nearest.Def.Shield);
            Test.Check("16.05", collapseDelay, $"Collapsed shield returned with {nearest.Shield:F1} charge");

            using var comparison = Arena();
            var screen = Place(comparison, "0.shield2", 1, 100, 100);
            var normalTarget = comparison.Add(Dummy("normal target"), 1, new Vector2(100, 105));
            var beamNormal = Beam(comparison, 0, 100, 73, 100);
            Fire(comparison, beamNormal, normalTarget);
            float normal = screen.Def.Shield - screen.Shield;
            var beamDisruptor = Beam(comparison, 0, 100, 71, 100, ShotKind.Disruptor);
            Fire(comparison, beamDisruptor, normalTarget);
            float disruption = screen.Def.Shield - screen.Shield - normal;
            float before = screen.Shield;
            Step(comparison, 29);
            float waiting = screen.Shield;
            Step(comparison, 1);
            Test.Check("16.06", collapseDelay && Close(waiting, before) && screen.Shield > before,
                $"Collapsed and weakened shields held for 229 and 29 full ticks after an isolated collapse and a saturating volley before recharge resumed");
            Test.Check("16.11", Close(normal, 100) && Close(disruption, 280),
                $"Equal beam shots spent {normal:F0} shield charge with the ordinary beam and {disruption:F0} with the disruptor");
        }

        static void EconomyRaid()
        {
            using var w = Arena(energy: 0);
            var plant = Place(w, "0.gen3", 1, 55, 250);
            var shield = Place(w, "0.shield2", 1, 100, 100);
            var bunker = w.Add(Dummy("raid bunker"), 1, new Vector2(105, 105));
            var raider = Beam(w, 0, 55, 230, plant.MaxHP);
            var striker = Beam(w, 0, 105, 73, 170);
            Step(w, 1);
            bool powered = shield.Powered && w.Players[1].EnergyRate > shield.Def.Drain;
            Fire(w, raider, plant);
            bool exhausted = WaitFor(w, () => !shield.Powered, 40);
            float retained = shield.Shield, health = bunker.HP;
            Fire(w, striker, bunker);
            bool turnedOff = !shield.Powered && w.Players[1].EnergyRate == 0;
            float lost = health - bunker.HP;
            Place(w, "0.gen3", 1, 65, 250);
            Step(w, 51);
            var next = Beam(w, 0, 106, 73, 170);
            Fire(w, next, bunker);
            Test.Check("16.07 16.08", powered && plant.Dead && exhausted && turnedOff && Close(shield.Shield, retained - 170)
                && Close(lost, 170) && Close(health - bunker.HP, 170) && shield.Powered,
                $"The raid cut shield power; the bunker lost {lost:F0} hull with {retained:F0} stored shield. Restored power absorbed the next shot");
        }

        static void LocalDefenses()
        {
            using var w = Arena();
            var wall = Place(w, "0.wall1", 1, 88, 83);
            var backline = w.Add(Dummy("wall bunker"), 1, wall.Pos + Vector2.up * 8);
            var attacker = Beam(w, 0, wall.Pos.x, 65, 200);
            float wallHp = wall.HP, bunkerHp = backline.HP;
            Fire(w, attacker, backline);
            var tank = Place(w, "0.tank1", 0, 80, 83);
            tank.Stance = 2;
            w.Step(new[] { Order(0, ActionKind.Move, wall.Pos, tank) });
            float closest = (wall.Pos - tank.Pos).magnitude;
            for (int i = 0; i < 36; i++)
            {
                w.Step(null);
                closest = Mathf.Min(closest, (wall.Pos - tank.Pos).magnitude);
            }
            Test.Check("16.19", Close(wallHp - wall.HP, 200) && Close(bunkerHp, backline.HP)
                && closest >= wall.Def.Radius + tank.Def.Radius - .15f,
                $"Wall absorbed {wallHp-wall.HP:F0} of the direct shot and stopped the tank {closest:F1} units from its center");

            var defense = Place(w, "0.turret1", 1, 120, 120);
            var antiAir = Place(w, "0.aaturret2", 1, 170, 120);
            var dome = Place(w, "0.shield2", 1, 122, 126);
            var ground = w.Add(Dummy("ground incursion"), 0, new Vector2(120, 143));
            var plane = w.Add(new Spec { Id = "air intruder", Layer = Layer.Air, HP = 2000, Speed = 0 }, 0, new Vector2(170, 141));
            var trespass = Beam(w, 0, 122, 155, 110);
            var insured = w.Add(Dummy("turret support"), 1, new Vector2(122, 128));
            Fire(w, trespass, insured);
            Step(w, 16);
            Test.Check("16.13 16.14 16.15", ground.HP < ground.MaxHP && plane.HP < plane.MaxHP
                && dome.Shield < dome.Def.Shield && Close(insured.HP, insured.MaxHP),
                $"Defensive line fired at the ground and air attackers ({ground.MaxHP-ground.HP:F0}/{plane.MaxHP-plane.HP:F0}) and its dome protected support units");
        }

        static void MissileDefense()
        {
            using var w = Arena(defenseAlly: true);
            var launcher = Place(w, "0.missile2", 0, 100, 65);
            var silo = Place(w, "0.silo3", 0, 114, 65);
            var defender = Place(w, "0.interceptor2", 1, 92, 123);
            var strategic = Place(w, "0.antinuke3", 1, 116, 125);
            var objective = w.Add(Dummy("ordnance target", 1800), 1, new Vector2(108, 143));
            launcher.Ammo = silo.Ammo = 2;
            strategic.Ammo = 1;
            Step(w, 3);
            bool idle = w.Shots.Count == 0;
            int commandTick = w.Tick;
            w.Step(new[] { Order(0, ActionKind.Missile, objective.Pos, launcher, objective.Id) });
            bool atTarget = w.Shots.Any(s => s.Source == launcher.Id && s.Target == objective.Id && s.Gun.Kind == ShotKind.Tactical);
            bool tacticalCounter = WaitFor(w, () => defender.Mounts.Any(m => m.Fired >= commandTick && m.LastGun?.Kind == ShotKind.AntiMissile), 22);
            Step(w, 6);
            Test.Check("16.16 17.01 17.02 17.03", idle && atTarget && tacticalCounter && launcher.Ammo == 1
                && Close(objective.HP, objective.MaxHP),
                $"Tactical missile held fire until designated target {objective.Id}, then an interceptor preserved its {objective.HP:F0} hull");

            w.Step(new[] { Order(0, ActionKind.Missile, objective.Pos, silo) });
            Step(w, 49);
            var announcement = Resources.Load<AudioClip>("StrategicLaunch");
            bool silent = w.LastNukeLaunchTick == -1;
            bool held = silo.Ammo == 1 && strategic.Ammo == 1 && !w.Shots.Any(s => s.Source == silo.Id);
            w.Step(null);
            Test.Check("17.04", silent && w.LastNukeLaunchTick == w.Tick - 1 && announcement && announcement.length > 1,
                $"Global strategic announcement triggered on launch tick {w.LastNukeLaunchTick} with a {announcement?.length:F2}s voice clip");
            bool warhead = held && w.Shots.Any(s => s.Source == silo.Id && s.Gun.Kind == ShotKind.Nuke);
            bool noEarlyCall = w.Players.All(p => p.LastNukeInterceptTick == -1);
            Step(w, 100);
            var voice = Resources.Load<AudioClip>("StrategicIntercept");
            int intercepted = w.Players[1].LastNukeInterceptTick;
            Test.Check("17.05", noEarlyCall && voice && voice.length > 1 && intercepted > w.LastNukeLaunchTick
                && w.Players[2].LastNukeInterceptTick == intercepted && w.Players[0].LastNukeInterceptTick == -1,
                $"Anti-nuke owner and ally received the interception call on tick {intercepted}, attacker excluded");
            bool countered = !w.Shots.Any(s => s.Source == silo.Id) && strategic.Ammo == 0 && Close(objective.HP, objective.MaxHP);
            Step(w, 62);
            w.Step(new[] { Order(0, ActionKind.Missile, objective.Pos, silo) });
            Step(w, 50);
            var missile = w.Shots.Single(s => s.Source == silo.Id && s.Gun.Kind == ShotKind.Nuke);
            Unit Ring(float distance) => w.Add(Dummy("blast marker", 100000), 1,
                objective.Pos + Vector2.right * (distance * Catalog.MapScale));
            var inner = Ring(25);
            var outer = Ring(35);
            var beyond = Ring(45);
            Step(w, 20);
            bool rising = missile.Pos.y > missile.Origin.y && Close(missile.Pos.z, missile.Origin.z);
            Step(w, 35);
            bool cruising = missile.Pos.z > missile.Origin.z && missile.Pos.z < missile.Goal.z
                && Close(missile.Velocity.y, 0f);
            Step(w, 25);
            bool diving = Close(missile.Pos.z, missile.Goal.z) && missile.Velocity.y < 0 && !objective.Dead;
            Test.Check("17.04", rising && cruising && diving,
                $"Strategic missile climbed vertically ({rising}), cruised level ({cruising}) and dived over the target ({diving})");
            Step(w, 20);
            Test.Check("17.04", Close(inner.MaxHP - inner.HP, 70500) && Close(outer.MaxHP - outer.HP, 500)
                && beyond.HP == beyond.MaxHP,
                $"Nuclear damage at radii 25, 35 and 45 was {inner.MaxHP-inner.HP}, {outer.MaxHP-outer.HP} and {beyond.MaxHP-beyond.HP}.");
            Test.Check("16.17 17.04 17.05", warhead && countered && silo.Ammo == 0 && objective.Dead,
                $"Strategic round used the only defense round; a second launch exhausted the silo and destroyed the {objective.MaxHP:F0}-hull objective");
        }

        static void TorpedoDefense()
        {
            using var w = Arena(height: -9);
            var shore = Place(w, "0.torpedo2", 1, 120, 112);
            var cargo = w.Add(new Spec { Id = "freighter", Layer = Layer.Naval, HP = 700, Speed = 0 }, 1, new Vector2(115, 115));
            var battery = w.Add(new Spec { Id = "torpedo source", Layer = Layer.Sub, Speed = 0, HP = 800, Guns = new[]
            {
                new Gun { Kind = ShotKind.Torpedo, Hits = Targets.Sea, Range = 55, Damage = 250, Speed = 20, Reload = 999, Traverse = 1500 }
            } }, 0, new Vector2(115, 77));
            Fire(w, battery, cargo);
            bool torpedo = w.Shots.Any(s => s.Source == battery.Id && s.Gun.Kind == ShotKind.Torpedo);
            bool counter = WaitFor(w, () => w.Flashes.Any(f => f.Kind == "launch" && f.Owner == shore.Owner), 23);
            Step(w, 14);
            Test.Check("16.18", torpedo && counter && Close(cargo.HP, cargo.MaxHP),
                $"Incoming torpedo {torpedo}, counter-launch {counter}, freighter hull {cargo.HP:F0}/{cargo.MaxHP:F0}");
        }

        static void MissileProduction()
        {
            using var w = Arena(energy: 0, mass: 0);
            var launcher = Place(w, "0.missile2", 0, 110, 112);
            for (int i = 0; i < 8; i++) w.Issue(Order(0, ActionKind.Ammo, launcher.Pos, launcher));
            Step(w, 50);
            int waiting = launcher.Queue.Count;
            float stalled = launcher.Project;
            Place(w, "3.reactor4", 0, 80, 110);
            float spent = 0;
            for (int i = 0; i < 1850 && launcher.Ammo < 6; i++)
            {
                w.Step(null);
                spent += w.Players[0].EnergySpend * World.Dt;
            }
            Test.Check("17.06 17.07", waiting == 6 && Close(stalled, 0)
                && launcher.Queue.Count == 0 && launcher.Ammo == 6 && Mathf.Abs(spent - 21600) < 1,
                $"No resources stalled six queued rounds at {stalled:F2}; restored income paid {spent:F0} energy and filled all {launcher.Ammo} slots");
        }

        static void EconomyEscalation()
        {
            using var w = Arena(energy: 0, mass: 0);
            const string batteryId = "0.supergun4";
            var target = new Vector2(176, 140);
            var junior = Place(w, "0.engineer1", 0, 150, 137);
            var senior = Place(w, "0.engineer3", 0, 162, 140);
            var helper = Place(w, "0.engineer3", 0, 166, 148);
            var build = Order(0, ActionKind.Build, target, junior);
            build.Text = batteryId;
            w.Issue(build);
            bool techLocked = junior.First == null;
            build.Ids = new[] { senior.Id, helper.Id };
            w.Step(new[] { build });
            Step(w, 25);
            var battery = w.Units.FirstOrDefault(u => u.Def.Id == batteryId);
            float initial = battery?.Progress ?? 0;
            if (battery == null)
            {
                Test.Check("17.20", false, "Advanced engineers produced no experimental foundation");
                return;
            }
            Place(w, "3.reactor4", 0, 80, 140);
            float mass = 0, energy = 0;
            int builtIn = 0;
            while (!battery.Ready && builtIn++ < 16000)
            {
                w.Step(null);
                mass += w.Players[0].MassSpend * World.Dt;
                energy += w.Players[0].EnergySpend * World.Dt;
            }
            Test.Check("17.20", techLocked && initial < .01f && battery.Ready && Mathf.Abs(mass / battery.Def.Mass - 1) < .002f && Mathf.Abs(energy / battery.Def.Energy - 1) < .002f,
                $"Tier-one builder was gated; advanced builders held at {initial:P1} without income, then paid {mass:F0} mass and {energy:F0} energy for the battery over {builtIn} ticks");
        }

        static void CoordinatedArsenal()
        {
            using var w = Arena(height: -9, allies: true, inland: true);
            var north = Place(w, "0.missilesub3", 0, 100, 82);
            var south = Place(w, "1.missilesub3", 1, 127, 82);
            var target = new Vector2(120, 405);
            float origin = south.Pos.y;
            w.Step(new[] { Order(1, ActionKind.Move, new Vector2(127, 110), south) });
            Step(w, 55);
            Vector2 firingPosition = south.Pos;
            north.Ammo = south.Ammo = 2;
            int readyTick = w.Tick + 30;
            w.Step(new[] { Order(0, ActionKind.Coordinate, target, north) });
            Step(w, 12);
            w.Step(new[] { Order(1, ActionKind.Coordinate, target, south) });
            Step(w, readyTick - w.Tick);
            bool waited = w.Shots.Count == 0 && north.Ammo == 2 && south.Ammo == 2;
            w.Step(null);
            Step(w, 49);
            waited &= w.Shots.Count == 0 && north.Ammo == 1 && south.Ammo == 1;
            w.Step(null);
            var order = w.Shots.Where(s => s.Gun.Kind == ShotKind.Nuke && (s.Source == north.Id || s.Source == south.Id)).ToArray();
            bool coordinated = w.LastNukeLaunchTick == readyTick + 50 && order.Length == 2 && order.All(s => Close(s.Goal.x, target.x) && Close(s.Goal.z, target.y));
            float drift = (south.Pos - firingPosition).magnitude;
            Step(w, 172);
            Test.Check("17.08 17.09", firingPosition.y - origin > 12 && drift < 5f && w.Map.Height(target) > 0
                && waited && coordinated && north.Ammo == 1 && south.Ammo == 1,
                $"Submarine advanced {firingPosition.y-origin:F1}, then held station for the allied inland volley of {order.Length} launches on tick {readyTick + 50}, leaving {north.Ammo}/{south.Ammo} rounds");
        }

        static void SiegeBatteries()
        {
            using var w = Arena(fog: true);
            Place(w, "3.reactor4", 0, 40, 40);
            var battery = Place(w, "0.howitzer3", 0, 100, 120);
            var radar = Place(w, "0.radar2", 0, 100, 185);
            var redoubt = w.Add(Dummy("distant redoubt", 4000), 1, new Vector2(100, 450));
            radar.Off = true;
            Step(w, 12);
            bool hidden = w.Seen(0, redoubt) == Visibility.Hidden;
            bool idle = w.Shots.Count == 0;
            w.Step(new[] { Order(0, ActionKind.Toggle, radar.Pos, radar) });
            bool fired = WaitFor(w, () => w.Shots.Any(s => s.Source == battery.Id), 250);
            var sight = w.Seen(0, redoubt);
            Step(w, 200);
            Test.Check("16.20 16.21 17.10", hidden && idle && sight >= Visibility.Unknown && fired && redoubt.HP < redoubt.MaxHP,
                $"A powered radar detected the approach as {sight}; artillery damaged the redoubt 330 units beyond the battery");

            using var siege = Arena();
            Place(siege, "3.reactor4", 0, 40, 40);
            var quick = Place(siege, "0.supergun4", 0, 125, 120);
            var longGun = Place(siege, "2.supergun4", 0, 290, 120);
            var closeFort = siege.Add(Dummy("quick battery target", 10000), 1, new Vector2(125, 450));
            var remoteFort = siege.Add(Dummy("siege target", 10000), 1, new Vector2(290, 540));
            siege.Issue(Order(0, ActionKind.Attack, closeFort.Pos, quick, closeFort.Id));
            siege.Issue(Order(0, ActionKind.Attack, remoteFort.Pos, longGun, remoteFort.Id));
            var launchTicks = new System.Collections.Generic.List<int>();
            Shot prior = null;
            for (int i = 0; i < 200; i++)
            {
                siege.Step(null);
                Shot latest = siege.Shots.LastOrDefault(s => s.Source == quick.Id);
                if (latest == null || latest == prior) continue;
                prior = latest;
                launchTicks.Add(i);
            }
            int reload = launchTicks.Count >= 2 ? launchTicks[1] - launchTicks[0] : -1;
            float longDamage = remoteFort.MaxHP - remoteFort.HP;
            Test.Check("17.11 17.12 17.19", quick.Def.Tier == 4 && longGun.Def.Tier == 4
                && reload == 31 && closeFort.HP < closeFort.MaxHP && longDamage > 0,
                $"Copper Rain fired single shells {reload} ticks apart. Experimental artillery dealt {longDamage:F0} damage across 420 units");

            var observatory = Place(siege, "2.silo4", 0, 370, 120);
            siege.Step(new[] { Order(0, ActionKind.Missile, remoteFort.Pos, observatory) });
            Test.Check("17.13", siege.AmmoCapacity(observatory) == 0 && observatory.Def.Guns.Length == 0 &&
                !siege.Shots.Any(s => s.Source == observatory.Id), "The optical observatory cannot launch a missile.");
        }

        static void ExperimentalEconomy()
        {
            using var w = Arena(fog: true, energy: 0, mass: 0);
            var reactor = Place(w, "3.reactor4", 0, 110, 110);
            var array = Place(w, "1.omni4", 0, 180, 180);
            var raider = Place(w, "1.walker4", 1, 180, 271);
            Step(w, 2);
            float mass = w.Players[0].MassRate, energy = w.Players[0].EnergyRate;
            float cap = w.Players[0].EnergyCap;
            var revealed = w.Seen(0, raider);
            w.Step(new[] { Order(0, ActionKind.Toggle, array.Pos, array) });
            Step(w, 2);
            Test.Check("17.14", reactor.Def.Tier == 4 && mass == 10000 && energy == 1000000 && cap > 18000,
                $"Experimental reactor produced {mass:F0} mass and {energy:F0} energy per second, increasing storage to {cap:F0}");
            Test.Check("17.15", array.Def.Tier == 4 && revealed == Visibility.Visible && w.Seen(0, raider) == Visibility.Hidden,
                $"Experimental Omni identified a stealth walker beyond visual range; contact changed from {revealed} to {w.Seen(0, raider)} when switched off");
        }

        static void Bombing()
        {
            using var w = Arena();
            var bomber = Place(w, "0.bomber3", 0, 290, 275);
            var power = Place(w, "0.gen2", 1, 290, 307);
            var factory = Place(w, "0.gen2", 1, 295, 307);
            w.Step(new[] { Order(0, ActionKind.Ground, power.Pos, bomber) });
            bool bomb = WaitFor(w, () => w.Shots.Any(s => s.Source == bomber.Id && s.Gun.Kind == ShotKind.Bomb), 17);
            Step(w, 30);
            Test.Check("17.17", bomb && power.HP < power.MaxHP && factory.HP < factory.MaxHP,
                $"T3 bomber struck an industrial district, damaging both generators by {power.MaxHP-power.HP:F0}/{factory.MaxHP-factory.HP:F0}");
        }

        static void Assault()
        {
            using var w = Arena();
            var walker = Place(w, "3.walker4", 0, 140, 150);
            var defense = Place(w, "0.turret1", 1, 140, 189);
            w.Step(new[] { Order(0, ActionKind.Attack, defense.Pos, walker, defense.Id) });
            bool destroyed = WaitFor(w, () => defense.Dead, 85);
            Test.Check("17.18", walker.Def.Tier == 4 && destroyed && !walker.Dead,
                $"Mobile experimental assault walker destroyed the point defense and survived with {walker.HP:F0}/{walker.MaxHP:F0} hull");
        }

        static World Arena(float height = 2, bool fog = false, float energy = 6000, float mass = 1200,
            bool allies = false, bool inland = false, bool defenseAlly = false)
        {
            const int res = 19;
            var map = new CustomMap
            {
                Size = 650, Resolution = res,
                Heights = Enumerable.Range(0, res * res).Select(i => inland && i / res >= 6 ? 2f : height).ToArray(),
                Starts = new[] { new Vector2(50, 50), new Vector2(600, 600) },
                Deposits = Array.Empty<Deposit>(), Rocks = Array.Empty<Vector2>(),
                Trees = Array.Empty<Vector2>(), Ruins = Array.Empty<Vector2>()
            };
            var seats = new[] { new Seat { Name = "West" }, new Seat { Name = "East", Spawn = 1, Team = allies ? 0 : 1 } };
            if (defenseAlly)
            {
                map.Starts = map.Starts.Append(new Vector2(50, 600)).ToArray();
                seats = seats.Append(new Seat { Name = "North", Spawn = 2, Team = 1 }).ToArray();
            }
            var w = new World(new Setup
            {
                Map = MapKind.Custom, Custom = JsonUtility.ToJson(map), Mode = Rule.Sandbox, Army = 0,
                Fog = fog, StartEnergy = energy, StartMass = mass,
                Seats = seats
            });
            foreach (Unit u in w.Units) w.Remove(u);
            return w;
        }

        static Unit Place(World w, string spec, int owner, float x, float y) =>
            w.Add(w.Specs[spec], owner, new Vector2(x, y));

        static Spec Dummy(string id, float hp = 1000) =>
            new Spec { Id = id, Building = true, HP = hp, Speed = 0, Vision = 0 };

        static Unit Beam(World w, int owner, float x, float y, float damage, ShotKind kind = ShotKind.Beam)
        {
            var spec = Dummy("beam fixture");
            spec.Guns = new[] { new Gun { Kind = kind, Range = 100, Damage = damage, Reload = 999, Traverse = 1500 } };
            Unit unit = w.Add(spec, owner, new Vector2(x, y));
            unit.Stance = 2;
            return unit;
        }

        static bool Covered(Unit shield, Unit unit) => (unit.Pos - shield.Pos).sqrMagnitude < shield.Def.Bubble * shield.Def.Bubble;
        static void Fire(World w, Unit source, Unit victim) =>
            w.Step(new[] { Order(source.Owner, ActionKind.Attack, victim.Pos, source, victim.Id) });
        static Command Order(int player, ActionKind kind, Vector2 pos, Unit source, int target) =>
            new Command { Player = player, Kind = kind, Pos = pos, Ids = new[] { source.Id }, Target = target };
        static Command Order(int player, ActionKind kind, Vector2 pos, params Unit[] actors) =>
            new Command { Player = player, Kind = kind, Pos = pos, Ids = actors.Select(u => u.Id).ToArray() };

        static bool Close(float a, float b) => Mathf.Abs(a - b) < .12f;
        static void Step(World w, int count)
        {
            for (int i = 0; i < count; i++) w.Step(null);
        }

        static bool WaitFor(World w, Func<bool> condition, int maxTicks)
        {
            for (int i = 0; i < maxTicks && !condition(); i++) w.Step(null);
            return condition();
        }
    }
}
