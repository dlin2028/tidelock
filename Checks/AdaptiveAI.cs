using System;
using System.Linq;
using UnityEngine;

namespace Tide
{
    public static class AdaptiveAI
    {
        public static void Run()
        {
            Opening();
            ExperimentalResponse();
            for (int difficulty = 0; difficulty < 4; difficulty++)
            {
                PreviousRecording(difficulty);
                Reconnaissance(difficulty);
                RecordedOpportunities(difficulty);
                Detachments(difficulty);
                ReserveScaling(difficulty);
                for (int faction = 0; faction < 4; faction++) Production(faction, difficulty);
                CounterShield(difficulty);
                FireControl(difficulty);
                Fleet(difficulty);
                Budget(difficulty);
                Spotting(difficulty);
                Drone(difficulty);
            }
            Raiders();
            RecordedShoreDefense();
        }

        static World Field(int faction, int difficulty, bool fog = false, int version = Tape.CurrentVersion)
        {
            var map = new CustomMap
            {
                Size = 600, Resolution = 41,
                Heights = Enumerable.Range(0, 41 * 41).Select(i => i % 41 > 24 ? -12f : 2f).ToArray(),
                Starts = new[] { new Vector2(40, 40), new Vector2(320, 540) },
                Rocks = Array.Empty<Vector2>(), Trees = Array.Empty<Vector2>(), Ruins = Array.Empty<Vector2>(),
                Deposits = Array.Empty<Deposit>()
            };
            var setup = new Setup { Map = MapKind.Custom, Custom = JsonUtility.ToJson(map), Fog = fog,
                Difficulty = difficulty, StartMass = 5000, StartEnergy = 100000 };
            setup.Seats[0].AI = true;
            setup.Seats[0].Faction = faction;
            setup.Seats[1].AI = false;
            return new World(setup, version);
        }

        static Unit Add(World w, string key, float x, float y, int owner = 0) =>
            w.Add(w.Specs[w.Players[owner].Seat.Faction + "." + key], owner, new Vector2(x, y));

        static void Decide(World w, int tick = 150)
        {
            w.Tick = tick;
            w.UpdateIntel();
            w.Think();
        }

        static void Opening()
        {
            var setup = new Setup { Map = MapKind.Highlands, Difficulty = 3, Seed = 144, Km = 10 };
            setup.Seats[0].AI = true;
            setup.Seats[1].Faction = 0;
            using var legacy = new World(setup, 64);
            using var current = new World(setup);
            for (int i = 0; i < 1800; i++) { legacy.Step(null); current.Step(null); }
            int checksum = legacy.Checksum();
            Test.Check("AI.replay", checksum == -1580596914, $"v64 Highlands tick 1800 checksum {checksum}");
            foreach (var player in current.Players)
            {
                int extractors = current.Units.Count(u => u.Owner == player.Id && u.Ready && u.Role == Role.Extractor);
                Test.Check("AI.opening", extractors >= 3, $"Seat {player.Id} has {extractors} operating extractors by minute three");
            }
        }

        static void PreviousRecording(int difficulty)
        {
            // Captured before the controller merge, with the v65 game.
            int[] expected = { -301233055, -1767099590, 641714559, -1865447806 };
            var setup = new Setup { Map = MapKind.Highlands, Seed = 144, Difficulty = difficulty, Army = 1 };
            setup.Seats[0].AI = true;
            using var w = new World(setup, 65);
            for (int i = 0; i < 1200; i++) w.Step(null);
            int hash = w.Checksum();
            Test.Check("AI.v65", hash == expected[difficulty], $"Difficulty {difficulty} v65 tick 1200 checksum {hash}");
            if (difficulty is 1 or 3)
            {
                using var reserve = new World(setup, 67);
                for (int i = 0; i < 1200; i++) reserve.Step(null);
                int recorded = reserve.Checksum();
                Test.Check("AI.v67", recorded == (difficulty == 1 ? 540152414 : 354939476),
                    $"Difficulty {difficulty} v67 tick 1200 checksum {recorded}");
            }
            // Captured with v71 before replacing the fixed reserve limits.
            int[] fixedReserve = { 299619284, -1876435597, 424126726, 321268173 };
            var small = new Setup { Map = MapKind.Highlands, Seed = 144, Difficulty = difficulty, Army = 1, Km = 5 };
            small.Seats[0].AI = true;
            using (var replay = new World(small, 71))
            {
                for (int i = 0; i < 1800; i++) replay.Step(null);
                int recorded = replay.Checksum();
                Test.Check("AI.v71", recorded == fixedReserve[difficulty],
                    $"Difficulty {difficulty} v71 tick 1800 checksum {recorded}");
            }
            if (difficulty != 3) return;
            // Captured before restoring the reserve policy in v71.
            foreach (int version in new[] { 68, 69, 70 })
            {
                using var replay = new World(setup, version);
                for (int i = 0; i < 1200; i++) replay.Step(null);
                int recorded = replay.Checksum();
                Test.Check($"AI.v{version}", recorded == (version == 68 ? -279246100 : -1888649532),
                    $"Elite v{version} tick 1200 checksum {recorded}");
            }
        }

        static void Reconnaissance(int difficulty)
        {
            using var w = Field(0, difficulty, true);
            var bomber = Add(w, "bomber1", 70, 65);
            var engineer = Add(w, "engineer1", 262, 192, 1);
            var lastSeen = engineer.Pos;
            Decide(w, 1800);
            bool hidden = bomber.First?.Target != engineer.Id;
            var scout = Add(w, "scout1", 265, 190);
            int delay = 0;
            while (delay < 22 && bomber.First?.Target != engineer.Id) Decide(w, 1800 + ++delay);
            int[] intervals = { 18, 14, 11, 9 };
            Test.Check("AI.reaction", hidden && delay == intervals[difficulty],
                $"Difficulty {difficulty} reacted to a newly visible engineer after {delay} ticks");

            w.Remove(scout);
            engineer.Pos = new Vector2(160, 315);
            int expiry = w.Tick + 45 * (difficulty + 1);
            Decide(w, expiry - 20);
            bool searched = w.Seen(0, engineer) == Visibility.Hidden && bomber.First?.Kind == ActionKind.Advance &&
                Vector2.Distance(bomber.First.Pos, lastSeen) < 10;
            Decide(w, expiry);
            Test.Check("AI.memory", searched && bomber.First?.Target == 0 && Vector2.Distance(bomber.First.Pos, lastSeen) > 100,
                $"Difficulty {difficulty} searched the last sighting {searched}, then redirected to {bomber.First?.Pos}");
        }

        static void RecordedOpportunities(int difficulty)
        {
            using var w = Field(0, difficulty, true, version: 68);
            var home = w.Map.Starts[0];
            var tanks = Enumerable.Range(0, 12).Select(i => Add(w, "tank1", 65 + i * 4, 60)).ToArray();
            var bomber = Add(w, "bomber1", 85, 85);
            var ship = Add(w, "frigate1", 440, 140);
            var scout = Add(w, "scout1", 70, 90);
            var silo = Add(w, "silo3", 280, 260, 1);
            bool Home(Unit u) => u.First == null || u.First.Kind == ActionKind.Move &&
                Vector2.Distance(u.First.Pos, home) < 60;
            int Sent(Vector2 point) => tanks.Count(u => u.First?.Kind == ActionKind.Advance &&
                Vector2.Distance(u.First.Pos, point) < 20);

            Decide(w, 2000);
            Test.Check("AI.home", tanks.All(Home) && Home(bomber) && ship.First == null &&
                scout.First?.Kind == ActionKind.Move && Vector2.Distance(scout.First.Pos, home) > 100,
                $"Difficulty {difficulty} kept {tanks.Count(Home)} tanks home, bomber {bomber.First?.Kind}, scout {scout.First?.Pos}");

            scout.Pos = silo.Pos + Vector2.left * 10;
            Decide(w, 2020);
            Test.Check("AI.opportunity", Sent(silo.Pos) == tanks.Length && bomber.First?.Target == silo.Id,
                $"Difficulty {difficulty} committed {Sent(silo.Pos)} tanks to the exposed silo and bomber targeted {bomber.First?.Target}");
            var guards = Enumerable.Range(0, 8).Select(i => Add(w, "heavy3", 270 + i * 2, 268, 1)).ToArray();
            Decide(w, 2040);
            Test.Check("AI.outmatched", tanks.All(Home), $"Difficulty {difficulty} recalled {tanks.Count(Home)} tanks when armor arrived");
            foreach (var guard in guards) w.Remove(guard);
            Decide(w, 2060);
            bool resumed = Sent(silo.Pos) == tanks.Length;
            w.Remove(silo);
            Decide(w, 2080);
            Test.Check("AI.recall", resumed && tanks.All(Home) && Home(bomber),
                $"Difficulty {difficulty} resumed attack {resumed}, returned {tanks.Count(Home)} tanks after target disappeared");

            Add(w, "mex1", 190, 180);
            var attack = new Vector2(195, 185);
            for (int i = 0; i < 8; i++) Add(w, "heavy3", attack.x + i, attack.y, 1);
            Decide(w, 2100);
            // T1 extractors have no sight. The scout must actually reveal the armored column.
            bool hidden = tanks.All(Home);
            scout.Pos = attack + Vector2.up * 10;
            Decide(w, 2120);
            Test.Check("AI.response", hidden && Sent(attack) == tanks.Length,
                $"Difficulty {difficulty} held under fog {hidden}, sent {Sent(attack)} tanks after sighting the attack");
        }

        static void Detachments(int difficulty)
        {
            int[] limits = { 0, 1, 3, 5 };
            int[] reserves = { 1, 3, 4, 6 };
            int BlindAdvances(int version)
            {
                using var field = Field(0, difficulty, true, version);
                var line = Enumerable.Range(0, 30).Select(i => Add(field, "tank1", 65 + 5 * (i % 10), 55 + 5 * (i / 10))).ToArray();
                Decide(field, 2000);
                return line.Count(u => u.First?.Kind == ActionKind.Advance);
            }
            int previous = BlindAdvances(71), current = BlindAdvances(Tape.CurrentVersion);
            Test.Check("AI.reserve", BlindAdvances(67) == previous && previous == 30 - limits[difficulty] &&
                current == 30 - reserves[difficulty],
                $"Difficulty {difficulty} without sightings, {previous} of 30 advanced in v71, {current} now");
            foreach (int version in new[] { 68, 69, 70 })
            {
                int sent = BlindAdvances(version);
                Test.Check("AI.recordedReserve", sent == 0,
                    $"Difficulty {difficulty} v{version} replay advanced {sent} tanks without sightings");
            }

            using var w = Field(0, difficulty);
            var tanks = Enumerable.Range(0, 30).Select(i => Add(w, "tank1", 65 + 5 * (i % 10), 55 + 5 * (i / 10))).ToArray();
            var mine = Add(w, "mex1", 280, 150, 1);
            var silo = Add(w, "silo3", 300, 420, 1);
            Decide(w, 2000);
            int raid = tanks.Count(u => u.First?.Kind == ActionKind.Advance && Vector2.Distance(u.First.Pos, mine.Pos) < 20);
            int reserve = tanks.Count(u => u.First?.Kind == ActionKind.Move);
            int main = tanks.Count(u => u.First?.Kind == ActionKind.Advance && Vector2.Distance(u.First.Pos, silo.Pos) < 20);
            Test.Check("AI.groups", raid == limits[difficulty] && reserve == reserves[difficulty] &&
                raid + reserve + main == tanks.Length,
                $"Difficulty {difficulty} sent {main} to the silo, {raid} to the mine and kept {reserve} in reserve");

            var commander = w.Get(w.Players[1].Commander);
            commander.HP = 100;
            Decide(w, 2020);
            int redirected = tanks.Count(u => u.First?.Kind == ActionKind.Advance && Vector2.Distance(u.First.Pos, commander.Pos) < 20);
            Test.Check("AI.finish", redirected == (difficulty == 3 ? tanks.Length : 0),
                $"Difficulty {difficulty} redirected {redirected} tanks to finish a wounded commander");
        }

        static void ReserveScaling(int difficulty)
        {
            using var w = Field(0, difficulty, true);
            var tanks = new System.Collections.Generic.List<Unit>();
            // Scouts, builders and aircraft must not increase the ground reserve.
            Add(w, "scout1", 72, 48);
            Add(w, "engineer1", 80, 48);
            Add(w, "bomber1", 90, 48);
            int tick = 2000;
            int[] percentages = { 5, 10, 15, 20 };
            foreach (int count in new[] { 6, 7, 19, 20, 100, 20, 6 })
            {
                while (tanks.Count < count)
                {
                    int i = tanks.Count;
                    tanks.Add(Add(w, "tank1", 105 + 5 * (i % 10), 55 + 5 * (i / 10)));
                }
                // Remove the oldest troops first so the existing reserves survive the losses.
                while (tanks.Count > count)
                {
                    w.Remove(tanks[0]);
                    tanks.RemoveAt(0);
                }
                Decide(w, tick);
                tick += 20;
                int expected = count < 7 ? 0 : count * percentages[difficulty] / 100;
                int reserve = tanks.Count(u => u.First?.Kind == ActionKind.Move &&
                    Vector2.Distance(u.First.Pos, w.Map.Starts[0]) < 60);
                int advance = tanks.Count(u => u.First?.Kind == ActionKind.Advance);
                Test.Check("AI.scaling", reserve == expected && reserve + advance == count,
                    $"Difficulty {difficulty} kept {reserve} of {count} home and sent {advance} forward");
            }
        }

        static void Production(int faction, int difficulty)
        {
            using var w = Field(faction, difficulty);
            Add(w, "gen3", 80, 40);
            Add(w, "mex3", 100, 40);
            Add(w, "mex3", 120, 40);
            for (int i = 0; i < 10; i++) Add(w, i < 2 ? "engineer3" : "engineer1", 70 + 5 * i, 80);
            for (int i = 0; i < 4; i++) Add(w, "tank1", 100 + 5 * i, 100);
            Add(w, "arty2", 100, 120);
            Add(w, "arty2", 110, 120);
            Add(w, "scout1", 130, 120);
            Add(w, "airscout1", 120, 140);
            Add(w, "fighter1", 120, 150);
            Add(w, "frigate1", 450, 100);
            Add(w, "frigate1", 450, 125);
            Add(w, "turret2", 300, 400, 1);
            if (faction == 2) Add(w, "shield2", 300, 420, 1);
            if (faction >= 2)
            {
                Add(w, "submarine1", 480, 280, 1);
                Add(w, "torpedobomber2", 150, 160);
            }
            // Concurrent factories should cover different roles from the same survey.
            Add(w, "land1", 40, 120);
            if (faction != 1) Add(w, "land2hq", 60, 120);
            for (int i = 0; i < 3; i++) Add(w, "land3hq", 40 + i * 20, 150);
            if (faction == 1) Add(w, "air2hq", 40, 180);
            Add(w, "air2hq", 60, 180);
            Add(w, "air3hq", 80, 180);
            Add(w, "naval3hq", 460, 70);
            Decide(w);
            var orders = w.Units.Where(u => u.Owner == 0).SelectMany(u => u.Queue).ToList();
            foreach (var d in w.Specs.Values.Where(d => d.Faction == faction && d.Reinforcement))
                Test.Check("AI.production", orders.Count(id => id == d.Id) == 1,
                    $"Difficulty {difficulty} expected one {d.Id} in {string.Join(" ", orders)}");
        }

        static void CounterShield(int difficulty)
        {
            using var w = Field(2, difficulty, true);
            var disruptor = Add(w, "specialist2", 140, 140);
            var decoy = Add(w, "tank1", 145, 145, 1);
            var shield = Add(w, "shield2", 140, 190, 1);
            Decide(w);
            bool hidden = w.Seen(0, shield) == Visibility.Hidden && disruptor.First?.Target != shield.Id;
            Add(w, "scout1", 154, 196);
            Decide(w, 170);
            Test.Check("AI.shield", hidden && disruptor.First?.Target == shield.Id,
                $"Difficulty {difficulty} ignored hidden shield {hidden}, selected {disruptor.First?.Target} over tank {decoy.Id}");
        }

        static void FireControl(int difficulty)
        {
            using var w = Field(0, difficulty);
            var gun = Add(w, "arty3", 110, 130);
            var danger = Add(w, "turret2", 110, 255, 1);
            var ally = Add(w, "tank1", 114, 255);
            var clear = Add(w, "land1", 140, 280, 1);
            Decide(w, 2000);
            bool safe = gun.First?.Target == clear.Id;
            w.Remove(ally);
            w.Remove(clear);
            Decide(w, 2020);
            bool aimed = gun.First?.Target == danger.Id;
            for (int i = 0; i < 60 && gun.Mounts[0].Fired < 0; i++) w.Step(null);
            Test.Check("AI.siege", safe && aimed && gun.Mounts[0].Fired >= 2020,
                $"Difficulty {difficulty} avoided allied splash {safe}, fired on turret at tick {gun.Mounts[0].Fired}");
        }

        static void Fleet(int difficulty)
        {
            using var w = Field(0, difficulty);
            Add(w, "gen2", 70, 60);
            var shield = Add(w, "escort3", 450, 170);
            Add(w, "frigate1", 460, 155);
            var ship = Add(w, "battleship3", 455, 205);
            var pioneer = Add(w, "specialist2", 115, 110);
            for (int i = 0; i < 3; i++) Add(w, "tank1", 110 + i * 6, 125);
            Decide(w, 2000);
            Test.Check("AI.escort", shield.First?.Kind == ActionKind.Guard && shield.First.Target == ship.Id &&
                pioneer.First?.Kind == ActionKind.Guard && w.Get(pioneer.First.Target)?.Role == Role.Tank,
                $"Difficulty {difficulty} shieldboat {shield.First?.Kind}, Pioneer {pioneer.First?.Kind}");
        }

        static void ExperimentalResponse()
        {
            Role Response(int version, string contact)
            {
                using var w = Field(0, 3, version: version);
                var factory = Add(w, "air3hq", 80, 70);
                Add(w, "engineer3", 110, 100);
                Add(w, "engineer3", 120, 100);
                Add(w, "airscout1", 140, 120);
                Add(w, "gen3", 120, 40);
                Add(w, "mex3", 140, 40);
                for (int i = 0; i < 8; i++) Add(w, "fighter3", 80 + 5 * i, 110);
                w.Add(w.Specs[contact], 1, new Vector2(210, 180));
                Decide(w);
                return w.Specs[factory.Queue.First()].Role;
            }

            var old = Response(68, "2.flyingcarrier4");
            var transport = Response(Tape.CurrentVersion, "0.bomber4");
            var sunline = Response(Tape.CurrentVersion, "2.flyingcarrier4");
            var crown = Response(Tape.CurrentVersion, "3.gunship4");
            Test.Check("AI.interception", old != Role.Fighter && transport != Role.Fighter &&
                sunline == Role.Fighter && crown == Role.Fighter,
                $"With eight fighters, queued {old} in v68, {transport} against an airlift, {sunline} against Sunline and {crown} against Scoriac Crown.");
        }

        static void Budget(int difficulty)
        {
            using var w = Field(0, difficulty);
            var factory = Add(w, "air3hq", 80, 70);
            Add(w, "engineer3", 110, 100);
            Add(w, "engineer3", 120, 100);
            Add(w, "fighter1", 130, 100);
            Add(w, "fighter1", 140, 100);
            Add(w, "airscout1", 140, 120);
            Add(w, "gen2", 120, 40);
            w.Players[0].Energy = 1500;
            Decide(w);
            var id = factory.Queue.FirstOrDefault();
            Test.Check("AI.budget", id != null && w.Specs[id].Tier < 3 && w.CanMake(factory, w.Specs[id]) &&
                w.Specs[id].Guns.Any(g => (g.Hits & (Targets.Air | Targets.Ground)) != 0),
                $"Difficulty {difficulty} selected {id} on a 520 energy/s grid");
        }

        static void Raiders()
        {
            using var w = Field(3, 3);
            for (int i = 0; i < 7; i++) Add(w, "tank1", 80 + i * 5, 90);
            var raider = Add(w, "raider1", 120, 90);
            var mine = Add(w, "mex1", 270, 200, 1);
            var silo = Add(w, "silo3", 280, 450, 1);
            Decide(w, 2000);
            Test.Check("AI.raids", raider.First?.Kind == ActionKind.Advance && (raider.First.Pos - mine.Pos).magnitude < 20,
                $"Fresh raider headed for {raider.First?.Pos} near the expansion at {mine.Pos}");
            w.Remove(silo);
            Decide(w, 2020);
            int sent = w.Units.Count(u => u.Owner == 0 && u.Role == Role.Tank && u.First?.Kind == ActionKind.Advance);
            Test.Check("AI.raidReserve", sent == 7 && raider.First?.Kind == ActionKind.Advance,
                $"After the silo fell, {sent} of eight tanks advanced and {8 - sent} stayed in reserve");
        }

        static void RecordedShoreDefense()
        {
            using var w = Field(0, 3, true, version: 70);
            var yard = Add(w, "naval1", 425, 110);
            var frigate = Add(w, "frigate1", 430, 190);
            var submarine = Add(w, "submarine1", 435, 195);
            var target = Add(w, "silo3", 348, 330, 1);
            bool Guarding(Unit ship) => ship.First?.Kind == ActionKind.Move &&
                Vector2.Distance(ship.First.Pos, yard.Pos) <= 20;
            Decide(w, 2000);
            bool guarded = Guarding(frigate) && Guarding(submarine);
            Add(w, "scout1", 338, 325);
            Decide(w, 2020);
            bool firingPosition = frigate.First?.Kind == ActionKind.Advance &&
                Vector2.Distance(frigate.First.Pos, target.Pos) <= frigate.Def.Guns[0].Range;
            Test.Check("AI.shore", guarded && firingPosition && Guarding(submarine),
                $"Guarded port {guarded}, frigate approached shore {firingPosition}, submarine {submarine.First?.Kind}");
        }

        static void Spotting(int difficulty)
        {
            using var w = Field(2, difficulty, true);
            var gun = Add(w, "assault3", 110, 140);
            var target = Add(w, "land1", 110, 262, 1);
            var scout = Add(w, "scout1", 100, 110);
            Add(w, "radar2", 210, 260);
            var observer = Add(w, "scout1", 110, 250);
            w.UpdateIntel();
            w.Remove(observer);
            Decide(w, 1600);
            Test.Check("AI.spotter", w.Seen(0, target) == Visibility.Tracked && scout.First?.Kind == ActionKind.Move &&
                Vector2.Distance(scout.First.Pos, target.Pos) < scout.Def.Vision && scout.First.Pos.y < target.Pos.y,
                $"Difficulty {difficulty} sent a spotter to {scout.First?.Pos} for a {w.Seen(0, target)} target at {target.Pos}");
        }

        static void Drone(int difficulty)
        {
            using var w = Field(1, difficulty);
            var drone = Add(w, "specialist2", 110, 130);
            var turret = Add(w, "turret2", 110, 215, 1);
            var flak = Add(w, "aa2", 120, 210, 1);
            Add(w, "aa2", 260, 460, 1);
            Decide(w, 1600);
            bool held = drone.First?.Kind != ActionKind.Attack && drone.Stance == 2;
            w.Remove(flak);
            Decide(w, 1620);
            Test.Check("AI.drone", held && drone.First?.Target == turret.Id,
                $"Difficulty {difficulty} held the drone under AA cover {held}, attack target {drone.First?.Target}");
        }
    }
}
