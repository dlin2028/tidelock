using System;
using System.Linq;
using UnityEngine;

namespace Tide
{
    public static class IskurDoctrine
    {
        public static void Run()
        {
            Roster();
            GroundOrder();
            Anchors();
            Network();
            Fleet();
            Classes();
            Decoys();
            AutomaticSight();
            NewMounts();
        }

        static World Fixture(int version = 25, bool fog = true)
        {
            const int resolution = 145;
            var map = new CustomMap
            {
                Size = 720, Resolution = resolution, Heights = new float[resolution * resolution],
                Starts = new[] { new Vector2(54, 54), new Vector2(480, 54) },
                Deposits = Array.Empty<Deposit>(), Rocks = Array.Empty<Vector2>(),
                Trees = Array.Empty<Vector2>(), Ruins = Array.Empty<Vector2>()
            };
            for (int i = 0; i < map.Heights.Length; i++)
                map.Heights[i] = i / resolution > 100 ? -12 : i % resolution == 73 ? 38 : 2;
            var w = new World(new Setup
            {
                Km = 7, Map = MapKind.Custom, Custom = JsonUtility.ToJson(map), Mode = Rule.Sandbox, Army = 0,
                StartEnergy = 6000, Share = false, Fog = fog,
                Seats = new[] { new Seat { Faction = 2 }, new Seat { Team = 1, Spawn = 1 } }
            }, version);
            foreach (var u in w.Units) w.Remove(u);
            Add(w, "2.gen3", 61, 61);
            return w;
        }

        static Unit Add(World w, string key, float x, float z, int owner = 0)
            => w.Add(w.Specs[key], owner, new Vector2(x, z));

        static void Wait(World w, int ticks)
        {
            for (int i = 0; i < ticks; i++) w.Step(null);
        }

        static bool Fired(World w, Unit u)
        {
            int before = u.Mounts[0].Fired;
            for (int i = 0; i < 18 && before == u.Mounts[0].Fired; i++) w.Step(null);
            return before != u.Mounts[0].Fired;
        }

        static void Classes()
        {
            using var old = Fixture(24);
            using var w = Fixture();
            var mobile = w.Specs.Values.Where(d => d.Faction == 2 && !d.Building).ToArray();
            bool stable = mobile.All(d =>
            {
                Spec previous = old.Specs[d.Id];
                return !string.IsNullOrWhiteSpace(d.ClassName) && string.IsNullOrEmpty(previous.ClassName) &&
                    previous.Mass == d.Mass && previous.Energy == d.Energy && previous.Work == d.Work &&
                    previous.MadeAt == d.MadeAt && previous.Factory == d.Factory && previous.Tier == d.Tier;
            });
            Test.Check("08.23", stable && mobile.Length == old.Specs.Values.Count(d => d.Faction == 2 && !d.Building),
                $"All {mobile.Length} mobile slots use classes and keep their v24 prices, tiers and producers");
            Spec escort = w.Specs["2.fighter2"], shield = w.Specs["2.battleship3"];
            Test.Check("08.23 12.03", old.Specs[escort.Id].FixedWing && !escort.FixedWing && escort.Layer == Layer.Air &&
                escort.Guns.Any(g => g.Hits == Targets.Air) && escort.Guns.Any(g => g.Kind == ShotKind.AntiMissile) &&
                old.Specs[shield.Id].Bubble == 0 && shield.Bubble > 0 && shield.Guns.Length == 4 &&
                shield.Guns[0].Debuff == Debuff.Suppress && shield.Guns.All(g => g.Kind != ShotKind.Shell),
                $"Isofoil hovers with two systems, Prize Angle projects a {shield.Bubble * 10} m shield with four mounts");
        }

        static void Decoys()
        {
            using var w = Fixture();
            w.Add(new Spec { Role = Role.Radar, Vision = 0, Radar = 140 }, 1, new Vector2(210, 166));
            Unit drone = Add(w, "2.fighter2", 150, 166);
            Unit ally = Add(w, "2.tank1", 154, 170);
            w.UpdateIntel();
            var echoes = w.Contacts(1).Where(c => c.Id < 0).ToArray();
            bool masked = w.Seen(1, ally) == Visibility.Hidden;
            w.Tick += 30;
            w.UpdateIntel();
            bool moved = echoes.All(c => w.Contacts(1).Any(next => next.Id == c.Id && next.Pos != c.Pos));
            drone.Off = true;
            w.UpdateIntel();
            Test.Check("08.23 15.13", masked && echoes.Length == 2 && moved &&
                w.Seen(1, ally) >= Visibility.Unknown && !w.Contacts(1).Any(c => c.Id < 0),
                $"Isofoil masked an ally and projected {echoes.Length} moving returns. Disabling it restored the real contact.");
        }

        static void AutomaticSight()
        {
            using var w = Fixture();
            Unit rule = Add(w, "2.arty2", 120, 120);
            Unit target = Add(w, "0.gen3", 120, 180, 1);
            Add(w, "2.radar1", 110, 126);
            Wait(w, 23);
            Test.Check("08.23 15.13", w.Seen(0, target) == Visibility.Unknown && rule.Mounts[0].Sequence == 3,
                $"Radar alone triggered {rule.Mounts[0].Sequence} mortar rounds, with no order");
            Unit truss = Add(w, "2.heavy2", 240, 120);
            Unit depot = Add(w, "0.gen3", 240, 163, 1);
            Add(w, "2.engineer1", 250, 175);
            float reload = truss.Def.Guns[0].Reload;
            bool direct = Fired(w, truss) && Mathf.Approximately(truss.Mounts[0].Cooldown, reload * .92f);
            Unit relay = Add(w, "2.silo4", 300, 300);
            Wait(w, 3);
            truss.Mounts[0].Cooldown = 0;
            bool network = Fired(w, truss) && Mathf.Approximately(truss.Mounts[0].Cooldown, reload * .82f);
            relay.Off = true;
            truss.Mounts[0].Cooldown = 0;
            Test.Check("08.23 17.15", direct && network && Fired(w, truss) && depot.HP < depot.MaxHP &&
                Mathf.Approximately(truss.Mounts[0].Cooldown, reload * .92f),
                $"Ordinary engineer sight grants 8% shorter reload, Skyline grants 18%, offline restores {truss.Mounts[0].Cooldown:F2}s");
        }

        static void NewMounts()
        {
            using var w = Fixture(fog: false);
            Unit prism = Add(w, "2.arty1", 134, 130), depot = Add(w, "0.gen3", 134, 168, 1);
            Wait(w, 17);
            Test.Check("08.23 10.10", prism.Layer == Layer.Hover && depot.ExposedUntil > w.Tick,
                $"Prism exposed the target through tick {depot.ExposedUntil}");
            Unit hunter = Add(w, "2.submarine1", 190, 564);
            Unit target = Add(w, "0.battleship3", 190, 603, 1);
            target.Stance = 2;
            bool fired = Fired(w, hunter);
            var linked = w.Shots.Where(s => s.Source == hunter.Id).ToArray();
            Test.Check("08.23 10.11", fired && linked.Length == 2 && hunter.Mounts[0].Sequence == 1 &&
                Mathf.Approximately(linked.Sum(shot => shot.Damage), hunter.Def.Guns[0].Damage),
                $"One Blind Angle discharge launched {linked.Length} torpedoes sharing {hunter.Def.Guns[0].Damage} damage");
        }

        // The remaining fixtures exercise the original observer locks in old recordings.
        static void Roster()
        {
            using var old = Fixture(23);
            using var w = Fixture(24);
            Spec vane = w.Specs["2.tank1"], prism = w.Specs["2.arty1"];
            Unit skyline = Add(w, "2.silo4", 100, 100);
            Test.Check("08.23", old.Specs["2.arty1"].Role == Role.Artillery && old.Specs["2.silo4"].AmmoMax == 5 &&
                old.Specs["2.tank1"].Layer == Layer.Land && vane.Layer == Layer.Hover && vane.HP < old.Specs[vane.Id].HP &&
                prism.Name == "Prism" && prism.Guns.Length == 0 && prism.MadeAt == Branch.Land && prism.Vision > 60,
                $"v23 {old.Specs[prism.Id].Name} becomes {prism.Name}, Vane crosses water at {vane.HP} HP");
            Test.Check("08.23 17.15", skyline.Role == Role.Radar && skyline.Def.Building && skyline.Def.Guns.Length == 0 &&
                w.AmmoCapacity(skyline) == 0 && skyline.Def.Radar == 0 && skyline.Def.Drain > 0 &&
                w.Specs["2.mobilesonar2"].Sonar < old.Specs["2.mobilesonar2"].Sonar &&
                w.Specs["2.battleship3"].HP < old.Specs["2.battleship3"].HP &&
                w.Specs["2.heavy3"].Speed < old.Specs["2.heavy3"].Speed,
                $"Skyline has {w.AmmoCapacity(skyline)} capacity, Hydroline trades sonar, Prize Angle hull and Clockwork speed");
            Unit skimmer = Add(w, vane.Id, 150, 494);
            w.Issue(new Command { Kind = ActionKind.Move, Ids = new[] { skimmer.Id }, Pos = new Vector2(150, 516) });
            Wait(w, 48);
            Test.Check("08.23 12.06", w.Map.Height(skimmer.Pos) < 0 && !w.Map.Pass(skimmer.Pos, Layer.Land) &&
                w.Map.Pass(skimmer.Pos, skimmer.Layer), $"Vane crossed the beach and reached {skimmer.Pos}");
        }

        static void GroundOrder()
        {
            using var w = Fixture(24);
            Unit rule = Add(w, "2.arty2", 120, 120), target = Add(w, "0.gen3", 120, 180, 1);
            Add(w, "2.radar1", 110, 126);
            Wait(w, 12);
            bool radar = w.Seen(0, target) == Visibility.Unknown && rule.Mounts[0].Fired < 0;
            w.Issue(new Command { Kind = ActionKind.Ground, Pos = target.Pos, Ids = new[] { rule.Id } });
            Wait(w, 12);
            Test.Check("08.23 15.13", radar && rule.First?.Kind == ActionKind.Ground && rule.Mounts[0].Fired < 0,
                $"Rule of Three waits on {w.Seen(0, target)} contact even with ground orders");
            Unit prism = Add(w, "2.arty1", 129, 136);
            bool linked = Fired(w, rule);
            Test.Check("08.23 15.15", linked && w.Seen(0, target) == Visibility.Visible &&
                Mathf.Approximately(rule.Mounts[0].Cooldown, rule.Def.Guns[0].Reload),
                $"Prism opens the ground order at tick {rule.Mounts[0].Fired}, local reload {rule.Mounts[0].Cooldown:F2}");
            prism.Off = true;
            rule.Mounts[0].Cooldown = 0;
            Test.Check("08.23 15.26", !Fired(w, rule), "Switching Prism off closes the ground order immediately");
        }

        static void Anchors()
        {
            using var w = Fixture(24, fog: false);
            Unit truss = Add(w, "2.heavy2", 120, 120), clock = Add(w, "2.heavy3", 240, 120);
            Unit a = Add(w, "0.gen3", 120, 167, 1), b = Add(w, "0.gen3", 240, 175, 1);
            Wait(w, 12);
            Test.Check("08.23", w.Seen(0, a) == Visibility.Visible && w.Seen(0, b) == Visibility.Visible &&
                truss.Mounts[0].Fired < 0 && clock.Mounts[0].Fired < 0, "Unrestricted map vision alone grants no precision reach");
            Add(w, "2.scout1", 130, 141);
            Add(w, "2.scout1", 250, 141);
            Wait(w, 10);
            Test.Check("08.23 10.10", a.HP < a.MaxHP && b.HP < b.MaxHP && clock.Shield > 0 && clock.Def.Bubble == 0,
                $"Both linked anchors hit at extended range, Clockwork has {clock.Shield} personal shield");
            w.Issue(new Command { Kind = ActionKind.Move, Ids = new[] { truss.Id }, Pos = new Vector2(148, 120) });
            Wait(w, 5);
            int fired = truss.Mounts[0].Fired;
            truss.Mounts[0].Cooldown = 0;
            Wait(w, 6);
            Test.Check("08.23 10.20", truss.Velocity.sqrMagnitude > 1 && (a.Pos - truss.Pos).magnitude < 51 &&
                truss.Mounts[0].Fired == fired, $"Truss gives up extended reach at speed {truss.Velocity.magnitude:F1}");
            Unit rule = Add(w, "2.arty2", 339, 245), scout = Add(w, "2.arty1", 352, 255);
            Unit hidden = Add(w, "0.gen3", 390, 245, 1);
            Test.Check("08.23 15.01", !w.Map.Sight(scout.Pos, hidden.Pos) && !Fired(w, rule),
                "An intervening ridge blocks Prism even when the whole map is visible");
        }

        static void Network()
        {
            using var w = Fixture(24);
            Unit rule = Add(w, "2.arty2", 120, 120), target = Add(w, "0.gen3", 120, 185, 1);
            Unit scout = Add(w, "2.scout1", 130, 173);
            Wait(w, 12);
            bool distant = w.Seen(0, target) == Visibility.Visible && rule.Mounts[0].Fired < 0;
            Unit relay = Add(w, "2.silo4", 300, 300);
            Test.Check("08.23 17.15", distant && Fired(w, rule) &&
                Mathf.Approximately(rule.Mounts[0].Cooldown, rule.Def.Guns[0].Reload * .88f),
                $"Skyline shares a distant scout and cuts reload to {rule.Mounts[0].Cooldown:F2}");
            relay.Off = true;
            rule.Mounts[0].Cooldown = 0;
            bool offline = !Fired(w, rule);
            relay.Off = false;
            w.Remove(scout);
            Add(w, "2.engineer1", 130, 173);
            Test.Check("08.23 17.15", offline && !Fired(w, rule) && w.Seen(0, target) == Visibility.Visible,
                "A disabled relay or a lost scout interrupts the link even when an engineer sees the target");
        }

        static void Fleet()
        {
            using var w = Fixture(24);
            Unit director = Add(w, "2.battleship3", 130, 536);
            Unit target = Add(w, "0.battleship3", 130, 648, 1);
            target.Stance = 2;
            Add(w, "2.scout1", 142, 632);
            Wait(w, 12);
            bool noLink = w.Seen(0, target) == Visibility.Visible && director.Mounts[0].Fired < 0;
            Add(w, "2.mobilesonar2", 142, 592);
            Test.Check("08.23 12.03", noLink && Fired(w, director),
                $"Prize Angle reaches the distant hull with Hydroline at tick {director.Mounts[0].Fired}");
            Unit escort = Add(w, "2.destroyer2", 142, 565);
            Unit second = Add(w, "0.battleship3", 142, 622, 1);
            second.Stance = 2;
            Test.Check("08.23 10.11", Fired(w, escort) && escort.Mounts[0].Target == second.Id &&
                Mathf.Approximately(escort.Mounts[0].Cooldown, escort.Def.Guns[0].Reload * .88f),
                $"Director and Hydroline cut a nearby escort's reload to {escort.Mounts[0].Cooldown:F2}");
        }
    }
}
