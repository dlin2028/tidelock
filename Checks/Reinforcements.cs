using System;
using System.Linq;
using UnityEngine;

namespace Tide
{
    public static class Reinforcements
    {
        static readonly string[] Kits = { "assault3", "arty3", "raider1", "strike2", "specialist2", "gunship3", "escort3", "deputy3" };

        public static void Run()
        {
            for (int faction = 0; faction < 4; faction++)
            {
                Production(faction);
                foreach (string kit in Kits) Engagement(faction, kit);
                Refit(faction);
            }
            PursuitAndPull();
            Spotting("assault3");
            Spotting("arty3");
            Ambush();
            CounterShield();
            Legacy();
        }

        static World Field(int faction, bool fog = false, int version = Tape.CurrentVersion)
        {
            var map = new CustomMap
            {
                Size = 600, Resolution = 41,
                Heights = Enumerable.Range(0, 41 * 41).Select(i => i % 41 > 24 ? -12f : 2f).ToArray(),
                Starts = new[] { new Vector2(35, 35), new Vector2(310, 560) },
                Rocks = Array.Empty<Vector2>(), Trees = Array.Empty<Vector2>(), Ruins = Array.Empty<Vector2>(),
                Deposits = Array.Empty<Deposit>()
            };
            var setup = new Setup
            {
                Mode = Rule.Assassination, Army = 0, Fog = fog, Share = false, Income = 10,
                Map = MapKind.Custom, Custom = JsonUtility.ToJson(map),
                Seats = new[] { new Seat { Faction = faction }, new Seat { Team = 1, Spawn = 1, Faction = 0 } }
            };
            return new World(setup, version);
        }

        static void Issue(World w, Unit u, ActionKind kind, Unit target = null, string id = "", int value = 0) =>
            w.Issue(new Command
            {
                Player = u.Owner, Ids = new[] { u.Id }, Kind = kind, Text = id, Value = value,
                Target = target?.Id ?? 0, Pos = target?.Pos ?? u.Pos
            });

        static void Production(int f)
        {
            using var w = Field(f);
            string prefix = f + ".";
            var additions = w.Specs.Values.Where(d => d.Reinforcement && d.Faction == f).ToArray();
            bool complete = additions.Length == 8 && additions.All(d => !d.Building && d.Guns.Length > 0 &&
                d.Mass > 0 && d.Work > 0 && d.Speed > 0 && d.Name.Length > 0 &&
                d.ClassName.Length > 0 && d.Description.Length > 0 && Kits.Contains(d.Id.Substring(2)));
            Test.Check("roster.coverage", complete, $"Faction {f} added {additions.Length} complete blueprints.");
            var yards = new[] {
                w.Add(w.Specs[prefix + "land3hq"], 0, new Vector2(110, 125)),
                w.Add(w.Specs[prefix + "air3hq"], 0, new Vector2(230, 125)),
                w.Add(w.Specs[prefix + "naval3hq"], 0, new Vector2(490, 125))
            };
            w.Add(w.Specs[prefix + "gen3"], 0, new Vector2(65, 70));
            w.Add(w.Specs[prefix + "mex3"], 0, new Vector2(85, 70));
            foreach (var d in additions)
            {
                var yard = yards.Single(u => w.CanMake(u, d));
                var previous = w.Find(f, Role.Factory, Mathf.Max(1, d.Tier - 1), d.MadeAt);
                var lower = w.Add(previous, 0, new Vector2(80, 250));
                Test.Check("roster.tier", yard.Def.Factory == d.MadeAt && w.CanMake(lower, d) == (d.Tier == 1), d.Id);
                w.Remove(lower);
                Issue(w, yard, ActionKind.Train, id: d.Id);
            }
            for (int tick = 0; tick < 4000 && (yards.Any(u => u.Queue.Count > 0) ||
                w.Units.Any(u => u.Def.Reinforcement && u.Launch != null)); tick++) w.Step(null);
            var missing = additions.Where(d => !w.Units.Any(u => u.Def == d && u.Ready && u.Launch == null)).ToArray();
            Test.Check("roster.factory", missing.Length == 0,
                $"Faction {f} built and deployed {8 - missing.Length}/8 in {w.Tick} ticks. Missing {string.Join(", ", missing.Select(d => d.Id))}");
        }

        static void Engagement(int faction, string kit)
        {
            using var w = Field(faction);
            var d = w.Specs[faction + "." + kit];
            bool sea = d.MadeAt == Branch.Naval;
            Vector2 pos = new Vector2(sea ? 490 : 160, 165);
            var unit = w.Add(d, 0, pos);
            float distance = d.Role == Role.Bomber ? 95 : Mathf.Lerp(d.Guns[0].Min, d.Guns[0].Range, .55f);
            var mark = w.Add(w.Specs[sea ? "0.battleship3" : "0.land3hq"], 1, pos + Vector2.up * distance);
            mark.Stance = 2;
            Issue(w, unit, ActionKind.Attack, mark);
            float low = unit.Y;
            for (int i = 0; i < 330 && mark.HP == mark.MaxHP; i++)
            {
                w.Step(null);
                low = Mathf.Min(low, unit.Y);
            }
            bool fired = unit.Mounts[0].Fired >= 0 && mark.HP < mark.MaxHP;
            if (d.Id == "1.specialist2") fired &= unit.Dead && mark.MaxHP - mark.HP <= 1301;
            if (d.Id == "3.strike2") fired &= low < d.Altitude - 2 && mark.CorrodedUntil > w.Tick;
            if (d.Id == "3.specialist2") fired &= mark.SuppressedUntil > w.Tick;
            Test.Check("roster.fire", fired, $"{d.Id} {d.Name} at {distance:F1}, fire {unit.Mounts[0].Fired}, " +
                $"damage {mark.MaxHP - mark.HP:F1}, lowest Y {low:F1}.");
            if (d.Id is "0.assault3" or "0.arty3")
            {
                var gun = d.Guns[0];
                bool siege = gun.Stationary && gun.Min > 0 && (kit == "arty3"
                    ? gun.HighArc && gun.FriendlyFire : gun.DirectProjectile && !gun.HighArc);
                Test.Check("roster.siege", siege, $"{d.Name} fired a {gun.Trajectory} trajectory with a {gun.Min:F1} minimum range.");
            }
            if (d.Id == "1.arty3")
                Test.Check("roster.barrage", unit.Mounts[0].Sequence == 8 && unit.Mounts[0].Burst == 0,
                    $"Rattleback launched {unit.Mounts[0].Sequence} rockets in its opening salvo.");
            if (d.Id == "3.arty3")
                Test.Check("roster.spores", mark.CorrodedUntil > w.Tick && !d.Guns[0].Stationary && !d.Guns[0].FriendlyFire,
                    $"Fumarole applied corrosion until tick {mark.CorrodedUntil}.");
            if (d.Role != Role.Bomber) return;
            var wing = w.Add(w.Specs["0.transport2"], 1, unit.Pos + unit.Velocity.normalized * 26);
            Issue(w, unit, ActionKind.Attack, wing);
            for (int i = 0; i < 120 && wing.HP == wing.MaxHP; i++) w.Step(null);
            Test.Check("roster.escort", unit.Mounts[1].Fired >= 0 && wing.HP < wing.MaxHP,
                $"{d.Id} attacked an air target for {wing.MaxHP - wing.HP:F1}.");
        }

        static void PursuitAndPull()
        {
            foreach (int faction in new[] { 1, 3 })
            {
                using var w = Field(faction);
                var hunter = w.Add(w.Specs[faction + ".assault3"], 0, new Vector2(140, 140));
                var prey = w.Add(w.Specs["0.tank2"], 1, new Vector2(140, faction == 1 ? 170 : 149));
                prey.Stance = 2;
                var start = prey.Pos;
                Issue(w, hunter, ActionKind.Attack, prey);
                for (int i = 0; i < 25 && prey.SlowedUntil == 0; i++) w.Step(null);
                float pulled = start.y - prey.Pos.y;
                Test.Check("roster.pursuit", !prey.Dead && prey.SlowedUntil > w.Tick &&
                    (faction == 1 ? hunter.Mounts[1].Fired >= 0 && Mathf.Abs(pulled) < .1f : pulled > 2),
                    $"{hunter.Def.Name} slowed the target until tick {prey.SlowedUntil} and pulled it {pulled:F1}.");
            }
        }

        static void Spotting(string kit)
        {
            using var w = Field(2, true);
            var battery = w.Add(w.Specs["2." + kit], 0, new Vector2(140, 160));
            var target = w.Add(w.Specs["0.land3hq"], 1, battery.Pos + Vector2.up * (.96f * battery.Def.Guns[0].Range));
            w.Add(w.Specs["2.radar2"], 0, target.Pos + Vector2.left * 90);
            for (int i = 0; i < 20; i++) w.Step(null);
            var contact = w.Seen(0, target);
            bool held = battery.Mounts[0].Fired < 0 && contact >= Visibility.Unknown && contact < Visibility.Visible;
            w.Add(w.Specs["2.scout1"], 0, target.Pos + Vector2.left * 24);
            for (int i = 0; i < 20 && battery.Mounts[0].Fired < 0; i++) w.Step(null);
            Test.Check("roster.spotting", held && w.Seen(0, target) == Visibility.Visible && battery.Mounts[0].Fired >= 20,
                $"{battery.Def.Name} held fire on {contact} contact and fired on tick {battery.Mounts[0].Fired} with a spotter.");
        }

        static void Refit(int f)
        {
            using var w = Field(f);
            int leader = w.Players[0].Commander;
            var deputy = w.Add(w.Specs[f + ".deputy3"], 0, new Vector2(100, 120));
            bool available = w.CanMake(deputy, w.Specs[f + ".howitzer3"]) &&
                !w.CanEnhance(deputy, Enhancement.Special) && !w.CanEnhance(deputy, Enhancement.Missile);
            foreach (var e in new[] { Enhancement.Industry, Enhancement.Damage, Enhancement.Shield })
            {
                Issue(w, deputy, ActionKind.Enhance, value: (int)e);
                for (int i = 0; i < 450 && !deputy.Has(e); i++) w.Step(null);
                available &= deputy.Has(e);
            }
            w.Kill(deputy);
            w.Step(null);
            Test.Check("roster.deputy", available && w.Players[0].Commander == leader && w.Winner == -1,
                $"Faction {f} deputy installed {deputy.Enhancements.Count} upgrades and left the original commander in charge.");
        }

        static void Ambush()
        {
            using var w = Field(3, true);
            var lurker = w.Add(w.Specs["3.specialist2"], 0, new Vector2(150, 250));
            var prey = w.Add(w.Specs["0.tank1"], 1, new Vector2(150, 274));
            prey.Stance = lurker.Stance = 2;
            for (int i = 0; i < 45; i++) w.Step(null);
            bool hidden = lurker.Cloaked && w.Seen(1, lurker) == Visibility.Hidden;
            lurker.Stance = 0;
            Issue(w, lurker, ActionKind.Attack, prey);
            for (int i = 0; i < 15 && lurker.Cloaked; i++) w.Step(null);
            Test.Check("roster.ambush", hidden && !lurker.Cloaked && lurker.Mounts[0].Fired >= 0,
                $"Pitfang hidden {hidden}, emerged on shot {lurker.Mounts[0].Fired}.");
        }

        static void CounterShield()
        {
            using var w = Field(2);
            var emitter = w.Add(w.Specs["2.specialist2"], 0, new Vector2(140, 140));
            var shield = w.Add(w.Specs["0.shield2"], 1, new Vector2(140, 175));
            float charge = shield.Shield;
            Issue(w, emitter, ActionKind.Attack, shield);
            for (int i = 0; i < 12 && emitter.Mounts[0].Fired < 0; i++) w.Step(null);
            Test.Check("roster.shields", Mathf.Abs(charge - shield.Shield - 252) < .1f && shield.HP == shield.MaxHP,
                $"Dark Fringe removed {charge - shield.Shield:F1} shield charge without hull damage.");
        }

        static void Legacy()
        {
            using var w = Field(0, version: 62);
            Test.Check("roster.legacy", w.Specs.Count == 392 && w.Specs.Values.All(d => !d.Reinforcement),
                $"Replay v62 kept {w.Specs.Count} catalog entries including debris.");
        }
    }
}
