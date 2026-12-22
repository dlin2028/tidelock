using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Tide
{
    public static class SiegeChecks
    {
        public static void Run()
        {
            Maps();
            Weight();
            Dodge(false);
            Dodge(true);
            Defense();
            CalderaArms();
            BlindSpots();
            AirRaid();
            TierRanges();
            FireLimits();
            EngagementRanges();
            Radar();
            Batteries();
            SiegeShells();
            Area();
            Spotting();
            Reservations();
            Systems();
            Fleet();
        }

        static World Plain(bool fog = false, float height = 2)
        {
            var map = new CustomMap { Size = 1600, Resolution = 33, Heights = Enumerable.Repeat(height, 33*33).ToArray(),
                Starts = new[] { new Vector2(40,40), new Vector2(1450,1450) }, Deposits = Array.Empty<Deposit>(),
                Trees = Array.Empty<Vector2>(), Rocks = Array.Empty<Vector2>(), Ruins = Array.Empty<Vector2>() };
            var w = new World(new Setup { Mode = Rule.Sandbox, Army = 0, Map = MapKind.Custom, Fog = fog,
                Custom = JsonUtility.ToJson(map), Seats = new[] { new Seat(), new Seat { Team = 1, Spawn = 1 } } });
            foreach (Unit u in w.Units) w.Remove(u);
            return w;
        }

        static void Step(World w, int count)
        {
            for (int i = 0; i < count; i++) w.Step(null);
        }

        static Unit Add(World w, string id, float x, float z, int owner = 0)
        {
            Unit u = w.Add(w.Specs[id], owner, new Vector2(x, z));
            if (owner == 1) u.Stance = 2;
            return u;
        }

        static void Order(World w, Unit u, ActionKind kind, Vector2 p, int radius = 0) =>
            w.Issue(new Command { Kind = kind, Ids = new[] { u.Id }, Pos = p, Value = radius, Player = u.Owner });

        static void Maps()
        {
            foreach (int km in new[] {5,10,15,20})
            {
                var field = new Field(new Setup { Km = km, Seed = 144 });
                var path = new List<Vector2>();
                Vector2 a = field.Starts[0], b = field.Starts[1];
                field.Path(a, b, Layer.Land, 1.3f, path);
                float gap = (a-b).magnitude / 100;
                int clusters = field.Deposits.Count(d => (d.Pos-a).magnitude > 60 && (d.Pos-b).magnitude > 60 &&
                    field.Deposits.Count(o => (d.Pos-o.Pos).magnitude < 15) >= 3);
                bool linked = path.Count > 0 && path.Last() == b;
                int crossings = 0;
                foreach (var expansion in field.Expansions)
                {
                    if (expansion.Kind != Field.ExpansionKind.Contested) continue;
                    field.Path(a, expansion.Center, Layer.Land, 6.8f, path);
                    if (path.Count > 0 && path.Last() == expansion.Center) crossings++;
                }
                Test.Check("26.01", linked && gap > km*.53f && clusters >= 4 && crossings == 2,
                    $"{km} km Kingfisher Run, bases {gap:0.00} km apart, {clusters} clustered deposits, {crossings} central mines reachable by heavy armor.");

                // Recordings with fixed bridge coordinates must still route heavy units across both fords.
                field = new Field(new Setup { Km = km, Seed = 144 }, 59);
                crossings = 0;
                for (int i=0; i+1<field.Bridgeheads.Count; i+=2)
                {
                    Vector2 exit = field.Bridgeheads[i+1];
                    path.Clear();
                    field.Path(field.Bridgeheads[i], exit, Layer.Land, 6.8f, path);
                    if (path.Count>0 && path.Last()==exit) crossings++;
                }
                Test.Check("26.01", crossings == (km == 5 ? 0 : 2),
                    $"v59 {km} km Estuary, {crossings} heavy crossing routes.");
            }
        }

        static void Weight()
        {
            using var w = Plain();
            Unit u = Add(w, "0.bastion4", 100, 100);
            Order(w,u,ActionKind.Move,new Vector2(100,400));
            while (u.Velocity.magnitude < u.Def.Speed*.99f && w.Tick < 60) w.Step(null);
            float accel = w.Tick*World.Dt;
            float start = u.Pos.y;
            Order(w,u,ActionKind.Stop,u.Pos);
            Step(w,50);
            float glide = u.Pos.y-start;
            Order(w,u,ActionKind.Move,new Vector2(100,20));
            int turn = w.Tick;
            while (Mathf.Abs(Mathf.DeltaAngle(u.Facing,180)) > 1 && w.Tick-turn < 90) w.Step(null);
            float half = (w.Tick-turn)*World.Dt;
            Test.Check("02.10", Mathf.Abs(accel - u.Def.Speed / u.Def.Accel) < .15f && Mathf.Abs(half - 180 / u.Def.Turn) < .2f && glide > 1 && glide < 2,
                $"Foundry reached cruise in {accel:0.0}s, rolled {10*glide:0}m braking, turned in {half:0.0}s.");
        }

        static void Dodge(bool move)
        {
            using var w = Plain();
            Unit gun = Add(w,"0.bastion4",300,200);
            Gun main = gun.Def.Guns[0];
            Unit tank = Add(w,"0.tank1",300,200+main.Range,1);
            tank.Facing = tank.PrevFacing = 90;
            while (gun.Mounts[0].Fired < 0 && w.Tick < 90) w.Step(null);
            Shot shell = w.Shots.FirstOrDefault(s => s.Source == gun.Id);
            float flight = shell?.Launch?.AimTime ?? 0;
            Step(w,29);
            if (move) Order(w,tank,ActionKind.Move,tank.Pos+Vector2.right*90);
            Step(w,40);
            Test.Check("17.10", tank.Dead == !move && flight > 3 && main.Battery,
                $"{main.Range*10} m, flight {flight:0.00}s, reload {main.Reload}s, moved at 3s {move}, destroyed {tank.Dead}.");
        }

        static void Defense()
        {
            using var w = Plain();
            Unit u = Add(w,"0.bastion4",200,200);
            Add(w,"0.gen3",140,160);
            var left = Add(w,"0.tank1",185,200,1);
            var right = Add(w,"0.tank1",215,200,1);
            Add(w,"0.gunship2",200,223,1);
            Order(w,u,ActionKind.Ground,new Vector2(200,380));
            Step(w,40);
            bool fired = u.Mounts.All(m => m.Fired >= 0);
            int defenders = u.Mounts[1].Sequence + u.Mounts[3].Sequence;
            u.Stance = 2;
            Step(w,95);
            Test.Check("09.01", fired && left.HP < left.MaxHP && right.HP < right.MaxHP &&
                defenders == u.Mounts[1].Sequence + u.Mounts[3].Sequence && u.Mounts[0].Sequence == 7,
                $"Ground fire and hold fire, mount events {string.Join(",",u.Mounts.Select(m=>m.Sequence))}, flank HP {left.HP}, {right.HP}.");
        }

        static void CalderaArms()
        {
            using var w = Plain();
            Unit walker = Add(w, "3.walker4", 200, 200);
            var left = Add(w, "0.heavy3", 185, 221, 1);
            var right = Add(w, "0.heavy3", 215, 221, 1);
            Order(w, walker, ActionKind.Ground, new Vector2(200, 247));
            Step(w, 12);
            var guns = walker.Def.Guns;
            Test.Check("09.01 17.18", guns.Length == 3 &&
                guns[0].Linked && guns[0].Barrels == 2 && guns[1].Kind == ShotKind.Torpedo &&
                walker.Mounts[0].Fired >= 0 && walker.Mounts[2].Sequence == 12 &&
                left.HP < left.MaxHP && right.HP == right.MaxHP,
                $"Caldera firing forward, mount events {string.Join(",", walker.Mounts.Select(m => m.Sequence))}, " +
                $"left and right damage {left.MaxHP-left.HP:0}/{right.MaxHP-right.HP:0}.");
        }

        static void BlindSpots()
        {
            using var w = Plain();
            var gun = Add(w, "0.bastion4", 150, 150);
            Order(w, gun, ActionKind.Ground, new Vector2(150, 325));
            var flanker = Add(w, "0.tank1", 150, 135, 1);
            Step(w, 32);
            bool blind = gun.Mounts.Skip(1).All(m => m.Fired < 0) && flanker.HP == flanker.MaxHP;
            var attacker = Add(w, "0.tank1", 150, 165, 1);
            Step(w, 20);
            Test.Check("09.01", blind && gun.Mounts[0].Fired >= 0 && gun.Mounts.Skip(1).Any(m => m.Fired >= 0) && flanker.HP == flanker.MaxHP && attacker.HP < attacker.MaxHP,
                $"150 m stern safe {blind}, attacker at bow {attacker.HP:0} HP, main battery engaged {gun.Mounts[0].Fired >= 0}.");

            using var sea = Plain(height:-12);
            var ship = Add(sea, "0.battleship3", 240, 240);
            var sub = Add(sea, "0.submarine1", 240, 261, 1);
            sub.Diving = true;
            Step(sea, 48);
            Test.Check("13.22", sub.Layer == Layer.Sub && ship.Mounts.All(m=>m.Fired < 0) && sub.HP==sub.MaxHP,
                $"Hinterland against submerged contact, shots {ship.Mounts.Sum(m=>m.Sequence)}, sub HP {sub.HP:0}.");
        }

        static void AirRaid()
        {
            using var w = Plain();
            Add(w,"0.gen3",90,130);
            Unit factory = Add(w,"0.bastion4",300,280);
            float start = factory.HP;
            for (int i = 0; i < 10; i++)
            {
                Unit bomber = Add(w,"0.bomber3",282+4*i,208,1);
                bomber.Stance = 0;
                w.Issue(new Command { Kind=ActionKind.Attack, Player=1, Ids=new[]{bomber.Id}, Target=factory.Id, Pos=factory.Pos });
            }
            bool defended = false;
            for (int i = 0; i < 160; i++)
            {
                w.Step(null);
                defended |= factory.Powered && factory.Mounts[2].Sequence > 0;
            }
            Test.Check("12.11", defended && factory.HP < start,
                $"Raid on unescorted Foundry, AA fired {factory.Mounts[2].Sequence}, shield {factory.Shield:0}, hull damage {start-factory.HP:0}.");
        }

        static void TierRanges()
        {
            using var w = Plain();
            const float scale = 500f / 256f;
            for (int f = 0; f < 4; ++f)
            {
                Spec Read(string name) => w.Specs[f + "." + name];
                float Max(string name) => Read(name).Guns[0].Range / scale;
                float Min(string name) => Read(name).Guns[0].Min / scale;
                bool sensors = Read("radar1").Radar == 116 * scale && Read("radar2").Radar == 200 * scale &&
                    Read("omni3").Radar == 600 * scale && Read("omni3").Omni == 200 * scale &&
                    Read("sonar1").Sonar == (f == 3 ? 180 : 160) * scale &&
                    Read("sonar2").Sonar == (f == 3 ? 348 : 288) * scale &&
                    Read("airscout1").Vision == 42 * scale && Read("airscout3").Vision == 64 * scale;
                bool weapons = Max("tank1") == (f == 2 ? 23 : 18) && Max("commander") == 22 &&
                    Max("fighter1") == 25 && Max("fighter3") == 30 && Max("arty2") == 65 &&
                    Max("turret1") == 26 && Max("turret2") == 50 && Max("aaturret3") == 60 &&
                    Min("missile2") == 25 && Max("missile2") == 256 &&
                    Min("howitzer3") == 150 && Max("howitzer3") == 825 &&
                    Max("battleship3") == new[] { 150, 128, 110, 128 }[f] &&
                    Max("missilesub3") == 410 && Min("missilesub3") == 128 && Max("antinuke3") == 90;
                Test.Check("10.10 15.08", sensors && weapons, $"Faction {f} weapon profiles {weapons}, sensors {sensors}.");
            }
            foreach (var d in w.Specs.Values.Where(d => !d.Debris))
                foreach (var g in d.Guns)
                    if (g.Min < 0 || !(g.Range > g.Min)) throw new InvalidOperationException(d.Id);
        }

        static void FireLimits()
        {
            using (var w = Plain(true))
            {
                var turret = Add(w, "0.turret2", 150, 100);
                var target = Add(w, "1.land1", 150, 195, 1);
                Step(w, 20);
                bool hidden = w.Seen(0, target) == Visibility.Hidden && turret.Mounts[0].Fired < 0;
                Add(w, "0.radar1", 165, 100);
                Step(w, 40);
                Test.Check("15.13", hidden && w.Seen(0, target) == Visibility.Unknown && target.HP < target.MaxHP,
                    $"Stationary T2 point defense at 950 m, blind {hidden}, damage with radar {target.MaxHP-target.HP}.");
            }

            using var field = Plain();
            Add(field, "3.reactor4", 40, 40);
            var battery = Add(field, "0.howitzer3", 100, 100);
            var close = Add(field, "1.land1", 100, 390, 1);
            Step(field, 50);
            bool held = battery.Mounts[0].Fired < 0;
            var distant = Add(field, "1.land1", 1200, 1270, 1);
            var cannon = battery.Def.Guns[0];
            float distance = Vector2.Distance(battery.Pos, distant.Pos);
            int limit = Mathf.CeilToInt(6 * cannon.Range / (cannon.Speed * .6f * World.Dt));
            for (int i = 0; i < limit && distant.HP == distant.MaxHP; ++i) field.Step(null);
            Test.Check("17.10", held && close.HP == close.MaxHP && distance > 1600 && distance <= cannon.Range &&
                distant.HP < distant.MaxHP && battery.Mounts[0].Sequence <= 6,
                $"T3 artillery held at 2.9 km {held}, damage at {distance/100:0.00} km {distant.MaxHP-distant.HP}, salvos {battery.Mounts[0].Sequence}, speed {battery.Def.Guns[0].Speed}, target {battery.Mounts[0].Target}.");
        }

        static void EngagementRanges()
        {
            using (var w = Plain(true))
            {
                var tank = Add(w, "0.tank1", 200, 100);
                var near = Add(w, "1.gen1", 200, 134, 1);
                var far = Add(w, "1.gen1", 200, 138, 1);
                Step(w, 30);
                Test.Check("10.10 15.01", tank.Def.Guns[0].Range == 18 * 500f / 256f &&
                    w.Seen(0, far) == Visibility.Visible && near.HP < near.MaxHP && far.HP == far.MaxHP,
                    $"Patrol gun at rest, 340 m damage {near.MaxHP-near.HP}, 380 m contact {w.Seen(0, far)}.");
            }

            using var sea = Plain(true, height: -12);
            var hunter = Add(sea, "0.submarine2", 200, 100);
            var sub = Add(sea, "2.submarine2", 200, 185, 1);
            Step(sea, 70);
            Test.Check("13.09 15.03", sea.VisualRange(hunter) == 32 * 500f / 256f && sea.Seen(0, sub) == Visibility.Unknown &&
                hunter.Mounts[0].Fired >= 0 && sub.HP < sub.MaxHP,
                $"Hunter on sonar at 850 m, contact {sea.Seen(0, sub)}, damage {sub.MaxHP-sub.HP}.");
        }

        static void Radar()
        {
            using var w = Plain(true);
            Add(w, "0.gen3", 160, 110);
            var gun = Add(w, "0.bastion4", 200, 110);
            var target = Add(w, "0.land1", 200, 300, 1);
            Step(w, 50);
            bool blind = gun.Powered && w.Seen(0, target) == Visibility.Hidden && gun.Mounts[0].Fired < 0;
            var radar = Add(w, "0.radar2", 220, 110);
            Step(w, 50);
            Visibility fix = w.Seen(0, target);
            radar.Off = true;
            Step(w, 130);
            Test.Check("17.19", blind && fix == Visibility.Unknown && gun.Mounts[0].Sequence == 1 &&
                w.Seen(0, target) == Visibility.Hidden && target.HP < target.MaxHP,
                $"At 1.9 km, blind {blind}, radar contact {fix}, volleys {gun.Mounts[0].Sequence}, damage after radar loss {target.MaxHP-target.HP}.");
        }

        static void Batteries()
        {
            foreach (var (id, range, reload, flight) in new[] {
                ("0.battleship3", 150, 20f, 4.66f), ("3.battleship3", 128, 4f, 3.03f),
                ("0.supergun4", 4000, 3.1f, 6.83f), ("2.supergun4", 4000, 8f, 6.4f) })
            {
                bool ship = id.EndsWith("battleship3");
                using var w = Plain(height:ship ? -12 : 2);
                var u = Add(w, id, 100, 100);
                var g = u.Def.Guns[0];
                if (!ship)
                {
                    Add(w, "3.reactor4", 40, 40);
                    Step(w, 50);
                }
                Order(w, u, ActionKind.Ground, new Vector2(100, 100 + (ship ? g.Range : 1200)));
                int braced = 0;
                while (u.Mounts[0].Fired < 0 && w.Tick < 320)
                {
                    w.Step(null);
                    if (u.Mounts[0].BraceStart >= 0) braced++;
                }
                float seconds = w.Shots.FirstOrDefault(s=>s.Source==u.Id)?.Launch?.AimTime ?? 0;
                Test.Check("17.10", g.Range == range * 500f / 256f && Mathf.Approximately(g.Reload, reload) &&
                    Mathf.Abs(seconds - flight) < .2f && braced == (ship ? 0 : 6) && g.DirectProjectile == ship,
                    $"{u.Def.Name} {g.Range*10}m max, {braced*World.Dt:0.0}s brace, {seconds:0.00}s flight, {g.Reload}s reload.");
            }
        }

        static void SiegeShells()
        {
            foreach (var id in new[] { "0.howitzer3", "1.howitzer3", "2.howitzer3", "3.howitzer3",
                "0.supergun4", "2.supergun4", "0.bastion4", "0.arty1", "1.arty1", "2.arty2", "3.arty1", "3.arty2" })
            {
                using var w = Plain();
                var unit = Add(w, id, 100, 100);
                var gun = unit.Def.Guns[0];
                if (unit.Def.Building) Add(w, "3.reactor4", 40, 40);
                float distance = unit.Def.Building ? 400 : unit.Role == Role.Behemoth ? 175 : 42;
                Order(w, unit, ActionKind.Ground, unit.Pos + Vector2.up * distance);
                var shells = new HashSet<Shot>();
                int first = -1;
                int cycle = Mathf.RoundToInt(gun.Reload / World.Dt);
                while (first < 0 ? w.Tick < 300 : w.Tick < first + cycle - 1)
                {
                    w.Step(null);
                    foreach (var shot in w.Shots)
                    {
                        if (shot.Source != unit.Id || shot.Slot != 0) continue;
                        if (first < 0) first = w.Tick;
                        shells.Add(shot);
                    }
                }
                Test.Check("17.10", shells.Count == 1 && shells.Single().Gun.Kind == ShotKind.Shell,
                    $"{unit.Def.Name} launched {shells.Count} shell in its first firing cycle.");
            }
        }

        static void Area()
        {
            using var w = Plain();
            Add(w,"0.gen3",40,100);
            Unit gun = Add(w,"0.bastion4",100,100);
            var center = new Vector2(100,240);
            Order(w,gun,ActionKind.Ground,center,27);
            var marks = new List<Vector3>();
            var launches = new List<int>();
            for (int i=0;i<350;i++)
            {
                w.Step(null);
                if (gun.Mounts[0].Fired != w.Tick-1) continue;
                launches.Add(w.Tick);
                marks.Add(w.Shots.Last(s => s.Source == gun.Id && s.Slot == 0).Goal);
            }
            bool cadence = launches.Skip(1).Select((tick, i) => tick - launches[i]).All(delay => delay == 20);
            Test.Check("17.10",marks.Count >= 3 && cadence && (marks[1]-marks[0]).magnitude > 10 &&
                marks.All(m => (new Vector2(m.x,m.z)-center).magnitude < 31), $"Launch ticks {string.Join(",",launches)}, area salvo marks {string.Join(", ",marks)}.");
        }

        static void Spotting()
        {
            using var w = Plain(true);
            Add(w,"3.reactor4",40,40);
            Unit gun = Add(w,"2.supergun4",230,100);
            Unit target = Add(w,"0.land1",230,1090,1);
            Step(w,60);
            bool blind = w.Shots.Count==0;
            Unit scout = Add(w,"0.scout1",240,1090);
            for (int i=0;i<300 && gun.Mounts[0].Fired<0;i++) w.Step(null);
            Shot shot = w.Shots.FirstOrDefault(s=>s.Source==gun.Id);
            w.Remove(scout);
            Step(w,350);
            bool sector = w.Notices.Any(n=>n.Ping && n.Owner==1 && (n.Pos-gun.Pos).magnitude<24 && n.Pos!=gun.Pos);
            Test.Check("17.19",blind && shot!=null && target.HP<target.MaxHP && gun.Mounts[0].Sequence==1 && sector,
                $"Blind {blind}, after spotter loss {gun.Mounts[0].Sequence} launches, damage {target.MaxHP-target.HP}, sector reported {sector}.");
        }

        static void Reservations()
        {
            using var w = Plain();
            var a = Add(w,"0.bastion4",200,200);
            var b = Add(w,"0.bastion4",225,200);
            var tank = Add(w,"0.tank1",212,380,1);
            Step(w,40);
            int count = a.Mounts[0].Sequence + b.Mounts[0].Sequence;
            Test.Check("17.10",count==1 && !tank.Dead,$"{count} automatic volleys committed to one stationary tank before impact.");
        }

        static void Systems()
        {
            using var w = Plain();
            var unit = Add(w,"0.bastion4",250,250,1);
            w.ProbeDamage(unit);
        }

        static void Fleet()
        {
            using var w = Plain(true, height:-12);
            var barge = Add(w,"0.battleship3",150,130);
            var contact = Add(w,"0.battleship3",440,130,1);
            Step(w,20);
            bool blind = w.Seen(0, contact) == Visibility.Hidden && barge.Mounts[0].Fired < 0;
            Add(w,"0.cruiser2",155,140);
            Step(w,55);
            bool broadside = blind && w.Seen(0, contact) == Visibility.Unknown &&
                barge.Mounts[0].Fired >= 0 && barge.Mounts[3].Fired >= 0;
            Step(w,85);
            Test.Check("13.22",broadside && contact.HP<contact.MaxHP, $"Broadside on cruiser radar at 2.9 km, dual batteries {broadside}, damage {contact.MaxHP-contact.HP}.");
        }
    }

    public partial class World
    {
        internal void ProbeDamage(Unit u)
        {
            float Penetration(string design)
            {
                float start = u.HP;
                DamageAndDebuff(u,100,0,0,Specs[design].Guns[0]);
                return start - u.HP;
            }
            bool armor = Enumerable.Range(0, 4).All(f => Penetration($"{f}.tank1") == 25 &&
                Penetration($"{f}.heavy2") == 100);
            CombatAbsorb(u,100,1,CombatCenter(u));
            CombatAbsorb(u,100,1,CombatCenter(u));
            bool absorbed = u.LastAbsorbed == Tick && u.SaturatedUntil <= Tick;
            DamageAndDebuff(u,u.MaxHP*.03f,0,0,Specs["0.bastion4"].Guns[0]);
            bool operational = u.Mounts.All(m=>m.DisabledUntil<=Tick) && TravelSpeed(u)>0;
            for(int i=0;i<=u.Mounts.Length;i++) DamageAndDebuff(u,u.MaxHP*.11f,0,0,Specs["0.bastion4"].Guns[0]);
            bool disabled = u.Mounts.All(m=>m.DisabledUntil>Tick) && TravelSpeed(u)==0;
            for(int i=0;i<81;i++) Step(null);
            Test.Check("16.06",armor && absorbed && operational && disabled && u.Mounts.All(m=>m.DisabledUntil<=Tick) && TravelSpeed(u)>0 &&
                u.SaturatedUntil<=Tick,$"Light rounds mitigated {armor}, shield absorption {absorbed}, operational after small hits {operational}, drive and turret interruptions {disabled}.");
        }
    }
}
