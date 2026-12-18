using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Tide
{
    public static class Rules
    {
        public static void Run()
        {
            BaseVictory();
            SandboxSpawning();
            SeatAssignments();
            CooperativeAndSurvival();
            AiOperations();
            CapsAndBlueprints();
            ResourcesAndFog();
            CommunityVictory();
            WithLobby(game => game.RulesCheckSpeed(Fixture(Rule.Sandbox)));
        }

        static Setup Fixture(Rule mode = Rule.Assassination, int seats = 2)
        {
            var positions = new[]
            {
                new Vector2(43, 51), new Vector2(179, 169), new Vector2(52, 166),
                new Vector2(168, 52), new Vector2(109, 44), new Vector2(119, 177)
            };
            var deposits = new List<Deposit>();
            foreach (Vector2 p in positions)
            {
                deposits.Add(new Deposit { Pos = p + new Vector2(-12, 6), Kind = DepositKind.Mass });
                deposits.Add(new Deposit { Pos = p + new Vector2(11, -13), Kind = DepositKind.Mass });
            }
            return new Setup
            {
                Mode = mode, Map = MapKind.Custom, Km = 2, Army = 0, Seed = 913,
                Seats = Enumerable.Range(0, seats).Select(i => new Seat
                {
                    Name = "Commander " + (i + 1), Faction = i % 4, Spawn = i, Team = i
                }).ToArray(),
                Custom = JsonUtility.ToJson(new CustomMap
                {
                    Size = 220, Resolution = 2, Heights = new[] { 4f, 4f, 4f, 4f },
                    Starts = positions, Deposits = deposits.ToArray(), Rocks = Array.Empty<Vector2>(),
                    Trees = Array.Empty<Vector2>(), Ruins = Array.Empty<Vector2>()
                })
            };
        }

        static void WithLobby(Action<Game> action)
        {
            var host = new GameObject("Rules probe lobby");
            host.SetActive(false);
            try { action(host.AddComponent<Game>()); }
            finally { UnityEngine.Object.DestroyImmediate(host); }
        }

        static void Tick(World world, int amount = 1)
        {
            for (int i = 0; i < amount; i++) world.Step(Array.Empty<Command>());
        }

        static Unit Commander(World world, int seat) => world.Get(world.Players[seat].Commander);

        static void Casualty(World world, int seat) => world.Remove(Commander(world, seat));

        static void BaseVictory()
        {
            using (var world = new World(Fixture()))
            {
                var other = world.Add(world.Find(1, Role.Tank), 1, new Vector2(169, 140));
                Casualty(world, 1);
                bool stillStanding = world.Get(other.Id) != null;
                Tick(world);
                Test.Check("28.01", stillStanding && world.Winner == 0 && world.Players[1].Out,
                    $"A living enemy tank did not prevent assassination victory after commander loss. Winning team {world.Winner}.");
            }
            using (var world = new World(Fixture(Rule.Supremacy)))
            {
                var factory = world.Add(world.Find(1, Role.Factory, 1, Branch.Land), 1, new Vector2(165, 150));
                var tank = world.Add(world.Find(1, Role.Tank), 1, new Vector2(169, 140));
                Casualty(world, 1);
                Tick(world);
                int withFactory = world.Winner;
                world.Remove(factory);
                bool withTank = world.Get(tank.Id) != null;
                Tick(world);
                Test.Check("28.02", withFactory == -1 && withTank && world.Winner == 0 && world.Players[1].Out,
                    $"Supremacy stayed live at winner {withFactory} with the enemy factory. After the factory fell, a remaining tank could not prevent team {world.Winner} winning.");
            }
            using (var world = new World(Fixture(Rule.Annihilation)))
            {
                var tank = world.Add(world.Find(1, Role.Tank), 1, new Vector2(169, 140));
                Casualty(world, 1);
                Tick(world);
                int withTank = world.Winner;
                world.Remove(tank);
                Tick(world);
                Test.Check("28.03", withTank == -1 && world.Winner == 0 && world.Players[1].Count == 0,
                    $"Annihilation winner was {withTank} with an enemy tank and {world.Winner} after the last enemy unit fell.");
            }
            using (var world = new World(Fixture(Rule.Sandbox)))
            {
                var tank = world.Find(0, Role.Tank);
                Spawn(world, tank);
                Casualty(world, 1);
                Tick(world, 6);
                Test.Check("28.04", world.Winner == -1 && world.Tick == 6 && world.Players[0].Count == 2,
                    $"Sandbox spawned a tank and continued for {world.Tick} ticks with {world.Players[0].Count} local units after the rival commander fell.");
            }
        }

        static void SandboxSpawning()
        {
            Setup solo = Fixture(Rule.Sandbox, 1);
            solo.Cap = 2;
            var friendly = new Command { Kind = ActionKind.Spawn, Text = "0.tank1", Pos = new Vector2(100, 100) };
            var enemy = new Command { Kind = ActionKind.Spawn, Text = friendly.Text, Value = 2, Pos = new Vector2(100, 116) };
            using (var world = new World(solo))
            {
                var tape = new Tape { Setup = solo };
                var commands = new[] { friendly, enemy };
                world.Step(commands);
                tape.Record(world, commands);
                Unit own = world.Units.Single(u => u.Owner == 0 && u.Role == Role.Tank);
                Unit rival = world.Units.Single(u => u.Owner == 1);
                for (int i = 0; i < 30; i++)
                {
                    world.Step(null);
                    tape.Record(world, Array.Empty<Command>());
                }
                Test.Check("28.04", world.Players[0].Count == solo.Cap && world.Players[1].Commander == 0 &&
                    rival.Def == own.Def && !world.Allies(own.Owner, rival.Owner) && own.HP < own.MaxHP && rival.HP < rival.MaxHP,
                    $"A solo sandbox spawned opposing copies of the same unit. Health after combat was {own.HP} and {rival.HP}.");

                var saved = Records.Load(Records.Save(tape, world, System.IO.Path.GetFullPath(".audit/sandbox.tide")));
                using var replay = new World(saved.Setup, saved.Version);
                int cursor = 0;
                while (replay.Tick < saved.Duration) replay.Step(saved.At(replay.Tick, ref cursor));
                Test.Check("29.04", saved.Matches(replay), "Solo sandbox replay reconstructed both armies and their combat.");
            }
            using (var legacy = new World(solo, 26))
            {
                legacy.Issue(enemy);
                Test.Check("28.04", legacy.Players.Length == 1 && legacy.Players[0].Count == 2,
                    "Pre-v27 solo recordings keep the original roster and local spawn behavior.");
            }

            Setup teams = Fixture(Rule.Sandbox, 4);
            teams.Seats[2].Team = teams.Seats[1].Team;
            teams.Cap = 2;
            teams.Banned = new[] { "0.scout1" };
            using (var world = new World(teams))
            {
                world.Players[3].Out = true;
                void Place(int value, string id = "0.tank1") =>
                    world.Issue(new Command { Player = 2, Kind = ActionKind.Spawn, Value = value, Text = id, Pos = friendly.Pos });
                Place(1, "0.scout1");
                Place(1, "wreck");
                foreach (int value in new[] { -1, 2, 3, 4, 5 }) Place(value);
                bool rejected = world.Players.All(p => p.Count == 1);
                Place(1);
                Place(1);
                Place(0);
                Test.Check("28.04", rejected && world.Players[0].Count == 2 && world.Players[2].Count == 2,
                    "Spawn respected restrictions, active enemies, seat zero and separate unit caps.");
            }
            using (var match = new World(Fixture()))
            {
                match.Issue(enemy);
                Test.Check("28.04", match.Players.All(p => p.Count == 1), "Enemy spawn was blocked outside sandbox.");
            }
        }

        static void SeatAssignments()
        {
            WithLobby(game =>
            {
                Setup setup = Fixture(Rule.Assassination, 3);
                game.RulesSetupTeams(setup, true);
                using (var world = new World(setup))
                {
                    bool independent = !world.Allies(0, 1) && !world.Allies(0, 2) && !world.Allies(1, 2);
                    Casualty(world, 1);
                    Tick(world);
                    int afterFirst = world.Winner;
                    Casualty(world, 2);
                    Tick(world);
                    Test.Check("28.05", independent && afterFirst == -1 && world.Winner == 0,
                        $"Three free-for-all seats had no allies. Winner after the first loss was {afterFirst}, then team {world.Winner} after the second.");
                }

                setup = Fixture(Rule.Assassination, 5);
                setup.Seats[1].AI = setup.Seats[2].AI = setup.Seats[4].AI = true;
                game.RulesSetupTeams(setup, false);
                using (var world = new World(setup))
                {
                    int teamZero = world.Players.Count(p => p.Seat.Team == 0);
                    int teamOne = world.Players.Count(p => p.Seat.Team == 1);
                    bool humansSplit = !world.Allies(0, 3);
                    Test.Check("28.23", teamZero == 3 && teamOne == 2 && humansSplit,
                        $"Balance made teams of {teamZero} and {teamOne}, with one human on each.");
                    bool allies = world.Allies(0, 1) && world.Allies(3, 2) && !world.Allies(0, 3);
                    Casualty(world, 0);
                    Tick(world);
                    int withAllies = world.Winner;
                    Casualty(world, 2);
                    Casualty(world, 3);
                    Tick(world);
                    Test.Check("28.06", allies && withAllies == -1 && world.Winner == 0 &&
                        Commander(world, 1) != null && Commander(world, 4) != null,
                        $"Teams remained in play at winner {withAllies} after one allied commander died. Team {world.Winner} won when both opposing commanders fell.");
                }

                setup = Fixture();
                game.RulesMoveSpawn(setup, 0, 1);
                using (var world = new World(setup))
                {
                    var a = Commander(world, 0).Pos;
                    var b = Commander(world, 1).Pos;
                    Test.Check("28.22", setup.Seats[0].Spawn == 1 && setup.Seats[1].Spawn == 0 &&
                        Vector2.Distance(a, new Vector2(179, 169)) < .1f &&
                        Vector2.Distance(b, new Vector2(43, 51)) < .1f,
                        $"Selecting the occupied second spawn swapped the commanders to ({a.x:F0}, {a.y:F0}) and ({b.x:F0}, {b.y:F0}).");
                }
            });
        }

        static void CooperativeAndSurvival()
        {
            Setup setup = Fixture(Rule.Scenario, 3);
            setup.Seats[1].Team = 0;
            setup.Seats[2].AI = true;
            string enemyTank = Mods.CatalogSpecs("").Values.First(s => s.Faction == 2 && s.Role == Role.Tank && s.Tier == 1).Id;
            setup.Scenario = JsonUtility.ToJson(new ScenarioDefinition
            {
                Title = "Hold the relay", Brief = "Stay alive through the counterattack.",
                Goal = ScenarioGoal.Hold, Team = 0, Seconds = 3,
                Waves = new[]
                {
                    new ScenarioWave { Second = 1, Units = new[] { new ScenarioUnit
                        { Seat = 2, Count = 2, Spec = enemyTank, Position = new Vector2(109, 109) } } }
                }
            });
            using (var world = new World(setup))
            {
                Tick(world, 12);
                int wave = world.Units.Count(u => u.Owner == 2 && u.Def.Id == enemyTank);
                int before = world.Winner;
                Tick(world, 19);
                Test.Check("28.11", world.Allies(0, 1) && wave == 2 && before == -1 &&
                    world.Winner == 0 && world.Tick == 31,
                    $"The cooperative JSON operation spawned {wave} raiders at one second. Both humans won at tick {world.Tick} after the 3-second hold. Wave parse {ScenarioDefinition.Read(setup.Scenario)?.Waves?.Length} id {enemyTank}.");
            }

            setup = Fixture(Rule.Scenario);
            string objective = Mods.CatalogSpecs("").Values.First(s => s.Faction == 1 && s.Role == Role.Generator && s.Tier == 1).Id;
            setup.Scenario = JsonUtility.ToJson(new ScenarioDefinition
            {
                Title = "Cut the feed", Goal = ScenarioGoal.Destroy, Team = 0, TargetSeat = 1, ObjectiveSpec = objective,
                Units = new[] { new ScenarioUnit { Seat = 1, Spec = objective, Position = new Vector2(154, 147) } }
            });
            using (var world = new World(setup))
            {
                Tick(world);
                Unit target = world.Units.FirstOrDefault(u => u.Owner == 1 && u.Def.Id == objective);
                bool live = world.Winner == -1 && world.HasObjectivePosition;
                if (target != null) world.Remove(target);
                Tick(world);
                Test.Check("28.24", target != null && live && Commander(world, 1) != null && world.Winner == 0,
                    $"An authored generator target became the victory condition. Destroying it awarded team {world.Winner} while the enemy commander remained. Spawned {target != null} known {world.Specs.ContainsKey(objective)} id {objective} parsed {ScenarioDefinition.Read(setup.Scenario)?.Units?.Length} and {world.ObjectiveText}.");
            }

            setup = Fixture(Rule.Survival);
            setup.Seats[1].AI = true;
            using (var world = new World(setup))
            {
                Tick(world, 250);
                int before = world.Players[1].Count;
                Tick(world, 1);
                int wave = world.Players[1].Count;
                bool underAttack = world.Winner == -1 && world.Notices.Any(n => n.Text.Contains("Incoming wave"));
                world.Tick = 2399;
                Tick(world);
                int earlyWinner = world.Winner;
                Tick(world);
                Test.Check("28.12", before == 0 && wave > 0 && underAttack && earlyWinner == -1 &&
                    world.Winner == 0 && Commander(world, 0) != null,
                    $"Survival deployed {wave} raiders at 25 seconds and defended through the 240-second evacuation window for team {world.Winner}.");
            }
        }

        static void AiOperations()
        {
            WithLobby(game =>
            {
                Setup setup = Fixture();
                setup.Seats[1].AI = true;
                var result = game.RulesMakeMatch(setup, false);
                using (var world = new World(result.Config))
                {
                    Tick(world, 450);
                    int local = world.Players[0].Count;
                    int ai = world.Players[1].Count;
                    Test.Check("28.13", result.Problem == null && result.Player == 0 && local == 1 && ai > 1,
                        $"At tick {world.Tick} the untouched player had {local} unit and their AI opponent had built to {ai} units.");
                }

                setup.Seats[0].AI = true;
                result = game.RulesMakeMatch(setup, true);
                using (var world = new World(result.Config))
                {
                    Tick(world, 450);
                    int first = world.Players[0].Count;
                    int second = world.Players[1].Count;
                    Test.Check("28.14", result.Problem == null && result.Player == -1 && first > 1 && second > 1,
                        $"The all-AI launch used observer seat {result.Player}. Both opponents built from one unit to {first} and {second}. Orders {Commander(world,0)?.First?.Kind} / {Commander(world,1)?.First?.Kind}, built {world.Players[0].Built} / {world.Players[1].Built}.");
                }
            });
        }

        static void CapsAndBlueprints()
        {
            Setup setup = Fixture(Rule.Sandbox);
            setup.Cap = 3;
            using (var world = new World(setup))
            {
                Spec tank = world.Find(0, Role.Tank);
                for (int i = 0; i < 5; i++) Spawn(world, tank);
                int capped = world.Players[0].Count;
                Casualty(world, 0);
                Spawn(world, tank);
                Test.Check("28.16", capped == 3 && world.Players[0].Count == 3,
                    $"A three-unit cap held after five spawn orders, and a casualty freed exactly one slot.");
            }

            setup = Fixture(Rule.Sandbox);
            var roster = Mods.CatalogSpecs("");
            string banned = roster.Values.First(s => s.Faction == 0 && s.Role == Role.Tank && s.Tier == 1).Id;
            setup.Banned = new[] { banned };
            setup.MaxTier = 1;
            using (var world = new World(setup))
            {
                var forbidden = world.Specs[banned];
                var scout = world.Find(0, Role.Scout);
                var advanced = world.Specs.Values.First(s => s.Faction == 0 && s.Tier == 2 && s.Role == Role.Tank);
                Spawn(world, forbidden);
                int afterBan = world.Players[0].Count;
                Spawn(world, scout);
                int afterAllowed = world.Players[0].Count;
                Spawn(world, advanced);
                int afterTier = world.Players[0].Count;
                Test.Check("28.18", afterBan == 1 && afterAllowed == 2,
                    $"The banned {forbidden.Name} was rejected with {afterBan} local unit. An unrestricted scout raised the count to {afterAllowed}.");
                Test.Check("28.19", advanced.Tier == 2 && afterTier == afterAllowed,
                    $"A tier-{advanced.Tier} {advanced.Name} was blocked at a tier-{setup.MaxTier} ceiling after the tier-1 scout spawned.");
            }

            WithLobby(game =>
            {
                Setup setup = Fixture(Rule.Sandbox);
                string restricted = Mods.FactionNames("")[1];
                game.RulesLimitFactions(setup, restricted);
                using (var world = new World(setup))
                {
                    Spec forbidden = world.Find(1, Role.Tank);
                    Spec permitted = world.Find(0, Role.Tank);
                    Spawn(world, forbidden);
                    int blocked = world.Players[0].Count;
                    Spawn(world, permitted);
                    bool seatRejected = false;
                    Setup altered = JsonUtility.FromJson<Setup>(JsonUtility.ToJson(setup));
                    altered.Seats[1].Faction = 1;
                    try { using var invalidWorld = new World(altered); }
                    catch (ArgumentException) { seatRejected = true; }
                    Test.Check("28.20", setup.Seats[1].Faction != 1 && blocked == 1 &&
                        world.Players[0].Count == 2 && seatRejected,
                        $"{restricted} was skipped in the lobby, rejected as a forced seat, and barred from spawning. An allowed faction reached {world.Players[0].Count} units.");
                }
            });
        }

        static void Spawn(World world, Spec spec)
        {
            world.Issue(new Command { Kind = ActionKind.Spawn, Player = 0, Text = spec.Id, Pos = new Vector2(92, 82) });
        }

        static void ResourcesAndFog()
        {
            Setup setup = Fixture();
            setup.StartMass = 173.5f;
            setup.StartEnergy = 941.5f;
            using (var world = new World(setup))
            {
                bool loaded = world.Players.All(p => p.Mass == 173.5f && p.Energy == 941.5f);
                Test.Check("28.21", loaded,
                    $"Both seats began with {world.Players[0].Mass:F1} mass and {world.Players[0].Energy:F1} energy from setup.");
                using var clear = new World(Fixture());
                clear.Config.Fog = false;
                clear.UpdateIntel();
                var hidden = world.Seen(0, Commander(world, 1));
                var visible = clear.Seen(0, Commander(clear, 1));
                Test.Check("28.17", hidden == Visibility.Hidden && visible == Visibility.Visible,
                    $"The distant rival commander was {hidden} with fog enabled and {visible} with fog disabled.");
            }

            setup = Fixture(Rule.Assassination, 3);
            setup.Seats[1].Team = 0;
            setup.Income = 0;
            using var sharing = new World(setup);
            var isolatedSetup = Fixture(Rule.Assassination, 3);
            isolatedSetup.Seats[1].Team = 0;
            isolatedSetup.Share = false;
            isolatedSetup.Income = 0;
            using var isolated = new World(isolatedSetup);
            foreach (World world in new[] { sharing, isolated })
            {
                Tick(world);
                world.Players[0].Mass = world.Players[0].MassCap + 80;
                world.Players[0].Energy = world.Players[0].EnergyCap + 160;
                Tick(world);
            }
            float mass = sharing.Players[1].Mass - isolated.Players[1].Mass;
            float energy = sharing.Players[1].Energy - isolated.Players[1].Energy;
            float rivalMass = sharing.Players[2].Mass - isolated.Players[2].Mass;
            sharing.Issue(new Command { Player = 1, Value = 2, Target = 30, Kind = ActionKind.ShareMass });
            float rivalUnchanged = sharing.Players[2].Mass - isolated.Players[2].Mass;
            Test.Check("28.25", Mathf.Abs(mass - 80) < .01f && Mathf.Abs(energy - 160) < .01f &&
                rivalMass == 0 && rivalUnchanged == 0,
                $"Enabling overflow sharing sent {mass:F0} mass and {energy:F0} energy to an ally. Neither overflow nor a manual transfer paid the rival.");
        }

        static void CommunityVictory()
        {
            Setup setup = Fixture();
            var pack = new ModPack
            {
                Id = "relay-custodian", Name = "Relay Custodian", Author = "Community author",
                Victory = new[] { new ModWin
                {
                    Name = "Hold the relay", Team = 0, HoldSeconds = 2,
                    When = new[] { new ModCriterion { Metric = ModMetric.Zone, Position = new Vector2(94, 76), Radius = 8, Amount = 1 } }
                } }
            };
            setup.Mods = Mods.Embed(new[] { new Mods.LocalPack { Active = true, Pack = pack } });
            using var world = new World(setup);
            Tick(world, 26);
            bool outside = world.Winner == -1;
            var reactorGuard = world.Add(world.Find(0, Role.Tank), 0, new Vector2(94, 76));
            Tick(world, 20);
            int before = world.Winner;
            Tick(world);
            Test.Check("28.26", setup.Mods.Length > 0 && outside && before == -1 && world.Winner == 0 &&
                Commander(world, 1) != null && world.Get(reactorGuard.Id) != null,
                $"A community-authored zone rule stayed dormant outside the sector, then awarded team {world.Winner} at tick {world.Tick} after a 2-second occupation. Bundle {setup.Mods.Length} chars, {world.Near(new Vector2(94,76),8).Count()} units in zone, position {reactorGuard.Pos}.");
        }
    }

    public partial class Game
    {
        internal void RulesSetupTeams(Setup setup, bool ffa)
        {
            Options = setup;
            LobbyAssignTeams(ffa);
        }

        internal void RulesMoveSpawn(Setup setup, int seat, int spawn)
        {
            Options = setup;
            lobbySeat = seat;
            LobbyAssignSpawn(spawn);
        }

        internal (Setup Config, int Player, string Problem) RulesMakeMatch(Setup setup, bool observe)
        {
            Options = setup;
            return LobbyCreateMatch(observe);
        }

        internal void RulesLimitFactions(Setup setup, string faction)
        {
            Options = setup;
            LobbyRefreshFactions();
            LobbyApplyFactionRestrictions(new HashSet<string>(StringComparer.Ordinal) { faction });
        }

        internal void RulesCheckSpeed(Setup setup)
        {
            using var world = new World(setup);
            W = world;
            tape = new Tape { Setup = setup };
            ChangeSpeed(1);
            for (int i = 0; i < 20; i++) AdvanceSimulation(.1f);
            int regular = W.Tick;
            ChangeSpeed(2);
            for (int i = 0; i < 20; i++) AdvanceSimulation(.1f);
            int doubled = W.Tick - regular;
            ChangeSpeed(0);
            for (int i = 0; i < 20; i++) AdvanceSimulation(.1f);
            int paused = W.Tick - regular - doubled;
            Test.Check("28.15", regular == 20 && doubled == 40 && paused == 0,
                $"Identical frame durations advanced {regular} ticks at 1×, {doubled} at 2×, and {paused} while paused.");
            W = null;
        }
    }
}
