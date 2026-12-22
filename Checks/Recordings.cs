using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Tide
{
    public static class Recordings
    {
        static void ProceduralReplay(string folder)
        {
            // Golden tick-one checksums recorded on v57, before procedural charts and the ford fix.
            foreach (var (map, checksum) in new[] { (MapKind.Procedural, 1854872116), (MapKind.Estuary, 1958533081) })
            {
                var legacy = new Setup { Seed = 147, Ranked = true, Km = 5, Map = map, StartMass = 600, StartEnergy = 3000 };
                using var playback = new World(legacy, 57);
                playback.Step(null);
                Test.Check("29.01", playback.Checksum() == checksum,
                    $"v57 {map} reconstructed checksum {playback.Checksum()} (expected {checksum})");
            }

            // Recorded before named charts moved to the new generator in v60.
            foreach (var (map, checksum) in new[] { (MapKind.Estuary, 1583502631), (MapKind.Procedural, -2022119020),
                (MapKind.RandomPlanet, -1039453650), (MapKind.Bastion, 917674943) })
            {
                using var playback = new World(new Setup { Seed = 147, Ranked = true, Km = 5, Map = map, StartMass = 600, StartEnergy = 3000 }, 59);
                playback.Step(null);
                Test.Check("29.01", playback.Checksum() == checksum,
                    $"v59 {map} reconstructed checksum {playback.Checksum()} (expected {checksum})");
            }

            // Captured on the final pre-watershed generator with the same seats and seed.
            foreach (var (map, checksum) in new[] { (MapKind.Estuary, -1736880665), (MapKind.Procedural, -2022119020),
                (MapKind.RandomPlanet, 827165536), (MapKind.Bastion, -1966942406) })
            {
                using var playback = new World(new Setup { Seed = 147, Ranked = true, Km = 5, Map = map, StartMass = 600, StartEnergy = 3000 }, 60);
                playback.Step(null);
                Test.Check("29.01", playback.Checksum() == checksum,
                    $"v60 {map} reconstructed checksum {playback.Checksum()} (expected {checksum})");
            }

            // The original Kingfisher Run opening had a fifth mass site and a distant hydro.
            var field = new Field(new Setup { Map = MapKind.Estuary, Km = 10, Seed = 144 }, 72);
            var home = field.Starts[0];
            Test.Check("29.01", field.Deposits.Count(d => d.Kind == DepositKind.Mass &&
                Vector2.Distance(d.Pos, home) < 33) == 5 && field.Deposits.Any(d =>
                d.Kind == DepositKind.Hydro && d.Pos == home + new Vector2(-7, -29)),
                "v72 keeps five opening mass sites and the original hydro position on Kingfisher Run");

            var setup = new Setup { Map = MapKind.Procedural, Km = 5, Seed = -147 };
            setup.Generation.Terrain = TerrainStyle.Rivers;
            setup.Generation.Biome = Biome.Tropical;
            setup.Generation.WaterPercent = 27;
            setup.Generation.Chokes = Chokepoints.Restricted;
            setup.Generation.Symmetry = MapSymmetry.Mirrored;
            using var original = new World(setup);
            var tape = new Tape { Setup = setup };
            original.Step(null);
            tape.Record(original, Array.Empty<Command>());
            var restored = Records.Load(Records.Save(tape, original, Path.Combine(folder, "Procedural.tide")));
            using var replica = new World(restored.Setup, restored.Version);
            replica.Step(null);
            Test.Check("29.04", restored.Matches(replica) && replica.Config.Generation.Equals(setup.Generation) &&
                replica.Map.Starts.SequenceEqual(original.Map.Starts) && replica.Map.Rocks.SequenceEqual(original.Map.Rocks),
                $"Procedural replay v{restored.Version} preserved settings, starts, reclaim and checksum {replica.Checksum()}");
        }

        public static void Run()
        {
            string folder = Path.Combine(Path.GetTempPath(), "tidelock-replay-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                ProceduralReplay(Directory.CreateDirectory(Path.Combine(folder, "generation")).FullName);
                using var source = new World(new Setup
                {
                    Army = 1,
                    Seats = new[]
                    {
                        new Seat { Name = "Harbor Pilot", Team = 0 },
                        new Seat { Name = "Island Pilot", Team = 1, Faction = 1, Spawn = 1 }
                    }
                });
                var factory = source.Units.First(u => u.Owner == 0 && u.Def.Factory == Branch.Land);
                int scout = source.Units.First(u => u.Owner == 0 && u.Role == Role.Scout).Id;
                string tank = source.Find(0, Role.Tank).Id;
                var start = source.Get(scout).Pos;
                var opening = new[]
                {
                    new Command { Kind = ActionKind.Move, Pos = start + new Vector2(8, 11), Ids = new[] { scout } },
                    new Command { Kind = ActionKind.Train, Text = tank, Ids = new[] { factory.Id } }
                };
                var tape = new Tape { Setup = source.Config, Title = "Harbor Tournament" };
                string ongoing = Path.Combine(folder, "Harbor ongoing.tide");
                for (int i = 0; i < 330; i++)
                {
                    Command[] commands = i == 0 ? opening : i == 329
                        ? new[] { new Command { Kind = ActionKind.Resign, Player = 1 } }
                        : Array.Empty<Command>();
                    source.Step(commands);
                    tape.Record(source, commands);
                    if (source.Tick == 313) Records.Save(tape, source, ongoing);
                }
                string finish = Records.Save(tape, source, Path.Combine(folder, "Harbor final.tide"));
                File.SetLastWriteTimeUtc(ongoing, DateTime.UtcNow.AddMinutes(-1));
                var loaded = Records.Load(finish);
                var unfinished = Records.Load(ongoing);
                Test.Check("29.02", loaded.Inputs.Count == 2 && loaded.Inputs[0].Tick == 0 &&
                    loaded.Inputs[0].Commands[0].Ids.Single() == scout && loaded.Inputs[0].Commands[1].Text == tank &&
                    loaded.Inputs[1].Tick == 329 && loaded.Inputs[1].Commands.Single().Kind == ActionKind.Resign,
                    $"{loaded.Inputs.Count} sparse input frames from {loaded.Duration} ticks with movement, production and resignation commands");
                long packed = new FileInfo(finish).Length;
                using (var file = File.OpenRead(finish))
                using (var gzip = new GZipStream(file, CompressionMode.Decompress))
                using (var reader = new StreamReader(gzip))
                {
                    int raw = Encoding.UTF8.GetByteCount(reader.ReadToEnd());
                    Test.Check("29.03", packed > 0 && packed * 2 < raw,
                        $"{packed} compressed bytes for {raw} serialized bytes over {loaded.Duration} ticks");
                }

                using var first = new World(loaded.Setup, loaded.Version);
                using var second = new World(loaded.Setup);
                int a = 0, b = 0;
                for (int tick = 0; tick < loaded.Duration; tick++)
                {
                    first.Step(loaded.At(tick, ref a));
                    second.Step(loaded.At(tick, ref b));
                }
                Test.Check("29.01", first.Checksum() == second.Checksum(),
                    $"independent simulations produced digests {first.Checksum()} and {second.Checksum()}");
                Test.Check("29.04", a == 2 && b == 2 && loaded.Matches(first) && loaded.Matches(second) &&
                    first.Winner == 0 && first.Tick == 330 && source.Get(scout).Pos != start,
                    $"both replays reconstructed {first.Tick} ticks, winner {first.Winner} and command digests {loaded.Checksum}");

                byte[] bytes = File.ReadAllBytes(finish);
                using var hash = SHA256.Create();
                string digest = BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
                byte[] received = Game.ReadVaultPayload(Convert.ToBase64String(bytes), digest, bytes.Length, 16 * 1024 * 1024);
                using var sharedFile = new MemoryStream(received, false);
                Tape shared = Records.Load(sharedFile);
                Test.Check("29.17", bytes.SequenceEqual(received) && shared.Matches(first),
                    $"sharing payload preserved all {received.Length} replay bytes and reconstructed the winner at tick {shared.Duration}");

                var legacy = Records.Load(finish);
                legacy.Version = 1;
                bool rejected = false;
                try { using var incompatible = new World(legacy.Setup, legacy.Version); }
                catch (InvalidDataException e) { rejected = e.Message.Contains("Replay v1"); }
                using var oldFile = new MemoryStream();
                using (var gzip = new GZipStream(oldFile, CompressionMode.Compress, leaveOpen: true))
                using (var writer = new StreamWriter(gzip, new UTF8Encoding(false)))
                    writer.Write(JsonUtility.ToJson(legacy));
                oldFile.Position = 0;
                bool loadRejected = false;
                try { Records.Load(oldFile); }
                catch (InvalidDataException e) { loadRejected = e.Message.Contains("Replay v1"); }
                Test.Check("29.21", rejected && loadRejected && !legacy.Matches(second),
                    "Retired rules are rejected before playback begins.");

                var host = new GameObject("Recording checks");
                host.SetActive(false);
                try
                {
                    var game = host.AddComponent<Game>();
                    game.CheckRecordingViewer(loaded, unfinished, folder, factory.Id, scout, tank);
                    game.CheckRecordingLiveFeed(loaded.Setup, opening[0]);
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(host);
                }

                Test.Partial("29.14", "The client decoded and verified the real sharing payload. HTTP publish and download require the separate relay and player checks.");
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }
    }

    public partial class Game
    {
        internal void CheckRecordingViewer(Tape finished, Tape unfinished, string history, int factoryId, int scoutId, string tank)
        {
            W = new World(finished.Setup);
            tape = finished;
            Replay = true;
            Local = Viewer = -1;
            ResetObserverView();
            SetupViews();

            ChangeSpeed(2);
            AdvanceSimulation(.15f);
            int faster = W.Tick;
            Test.Check("29.05", Speed == 2 && faster == 3 && ObserverClock() == "00:00 / 00:33",
                $"{Speed:0.##}x speed stepped {faster} frames in 0.15 seconds, clock {ObserverClock()}");
            ChangeSpeed(0);
            AdvanceSimulation(1f);
            Test.Check("29.06", Paused && W.Tick == faster, $"pause held at frame {W.Tick}, retaining {Speed:0.##}x");
            ChangeSpeed(.5f);
            AdvanceSimulation(.21f);
            var yard = W.Get(factoryId);
            SelectFieldUnits(u => u.Id == factoryId, false, false);
            Test.Check("29.11", Lead == yard && yard.Queue.SequenceEqual(new[] { tank }) && yard.Project > 0 && !FieldHasAuthority,
                $"read-only factory inspection showed {yard.Queue.Count} queued {tank} at {yard.Project:P1}");

            var before = chartPilot.Destination;
            Vector2 destination = Vector2.one * 200;
            Focus(destination);
            Test.Check("29.07", chartPilot.Destination == destination && before != destination && W.Tick > faster,
                $"observer moved the camera target from {before} to {chartPilot.Destination}");

            var enemy = W.Get(W.Players[1].Commander);
            UseObserverPerspective(0);
            Visibility fogged = W.Seen(Viewer, enemy);
            ToggleObserverFog();
            Visibility open = W.Seen(Viewer, enemy);
            ToggleObserverFog();
            Test.Check("29.09", fogged < Visibility.Visible && open == Visibility.Visible && Viewer == 0,
                $"enemy commander changed from {fogged} to {open}; restoring fog returned to pilot {Viewer}");
            UseObserverPerspective(1, focus: true);
            Test.Check("29.08", Viewer == 1 && Lead == enemy && chartPilot.Destination == enemy.Pos,
                $"switched to pilot {Viewer}, selected commander {Lead?.Id} and targeted their position");
            Player economy = HudEconomyPlayer();
            Test.Check("29.10", economy.Id == 1 && economy.Mass > 0 && economy.Energy > 0 && economy.MassRate > 0,
                $"economy view reads pilot {economy.Id} with {economy.Mass:0.#} mass, {economy.Energy:0.#} energy and {economy.MassRate:0.#} mass/s");

            UseObserverPerspective(-1);
            SelectFieldUnits(u => u.Id == factoryId || u.Id == scoutId, false, false);
            HudCollectSelection();
            HudTallySelection(out _, out _);
            Test.Check("29.12", hudComposition.Count == 2 && hudComposition.Sum(group => group.Count) == 2,
                $"selection inspection tallied {hudComposition.Sum(group => group.Count)} units over {hudComposition.Count} blueprint groups");

            int visibleSamples = ReportSamples().Count();
            var partial = unfinished.Samples.Where(s => s.Tick == unfinished.Duration).ToArray();
            Test.Check("29.20", visibleSamples == 2 && partial.Length == 2 && partial.Any(s => s.Seat == 0 && Measure(s, BattleMetric.Built) > 0) &&
                finished.Samples.Count(s => s.Tick == 330) == 2,
                $"early analysis exposes {visibleSamples} samples; partial save tick {unfinished.Duration} has {partial.Length} terminal samples and victory tick has 2");

            broadcasting = true;
            Test.Check("29.18", BroadcastView && OverBroadcast(new Vector2(20, 88)) && !OverBroadcast(new Vector2(20, 150)),
                "broadcast profile reserves the top 96 pixels and leaves field controls active below it");
            var standings = BroadcastStandings();
            Test.Check("29.19", standings.Count == 2 && standings.Sum(t => t.Units) == W.Players.Sum(p => p.Count) &&
                standings.All(t => t.Active == 1) && ObserverClock().EndsWith("/ 00:33"),
                $"casting scoreboard reports {standings.Count} teams, {standings.Sum(t => t.Units)} total units and replay time {ObserverClock()}");

            RefreshHistory(history);
            bool newestFirst = Path.GetFileNameWithoutExtension(recordings[0]) == "Harbor final";
            historySearch = "  ONGOING ";
            var results = FindRecordings();
            Test.Check("29.15", results.Length == 1 && Path.GetFileNameWithoutExtension(results[0]) == "Harbor ongoing",
                $"trimmed case-insensitive local replay search found {results.Length} matching file");
            Test.Check("29.16", recordings.Length == 2 && newestFirst && Records.Load(recordings[0]).Winner == 0,
                $"history listed {recordings.Length} saved matches newest first and opened the selected final replay");

            while (!Paused && W.Tick < finished.Duration) AdvanceFrame();
            Test.Check("29.04", Paused && toast == "Replay complete" && W.Tick == finished.Duration,
                $"viewer stopped at tick {W.Tick} with result message {toast}");
            CloseViews();
            W.Dispose();
            W = null;
        }

        internal void CheckRecordingLiveFeed(Setup setup, Command opening)
        {
            W = new World(setup);
            using var expected = new World(setup);
            Connected = true;
            Replay = false;
            Paused = false;
            broadcastPage = 0;
            observerCatchUp = false;
            onlineRoom = new OnlineRoomStatus { Local = -1 };
            tape = new Tape { Setup = setup };
            debt = 0;
            ChangeSpeed(1);
            for (int i = 0; i < 13; i++)
            {
                Command[] commands = i == 0 ? new[] { opening } : Array.Empty<Command>();
                onlineFrames.Enqueue(new Frame { Tick = i, Commands = commands });
                expected.Step(commands);
            }
            AdvanceSimulation(.11f);
            int delayed = W.Tick;
            ChangeSpeed(0);
            AdvanceSimulation(.25f);
            int held = W.Tick;
            ChangeSpeed(1);
            observerCatchUp = true;
            AdvanceSimulation(.11f);
            int caughtUp = W.Tick - held;
            for (int i = 0; OnlineBufferedFrames > 0 && i < 20; i++) AdvanceSimulation(.11f);
            Test.Check("29.13", Observing && delayed == 1 && held == delayed && caughtUp == 4 && W.Tick == 13 && tape.Inputs.Single().Tick == 0 &&
                W.Checksum() == expected.Checksum(),
                $"live observer reproduced {W.Tick} sealed frames after pause at {held} and consumed {caughtUp} frames during automatic catch-up");
            Disconnect();
            W.Dispose();
            W = null;
        }
    }
}
