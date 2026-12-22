using System;
using System.IO;
using System.Linq;
using Tide;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class TideBuild
{
    const string SceneFile = "Assets/Tidelock.unity";

    static void Scene()
    {
        if (!File.Exists(SceneFile))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Tidelock").AddComponent<Game>();
            if (!EditorSceneManager.SaveScene(scene, SceneFile)) throw new Exception("Cannot save scene.");
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(SceneFile, true) };
    }

    [MenuItem("Tidelock/Verify")]
    public static void Verify()
    {
        Scene();
        var suites = new (string Name, Action Run)[] {
            ("Catalog", CatalogCheck), ("Geography", GeographyProof.Run), ("Industry", IndustryProof.Run), ("Foundation", SalvageCheck.Verify),
            ("Motion", MotionProof.Run), ("Intel", IntelProof.Run), ("Combat", CombatProof.Run),
            ("Strategy", StrategyProof.Verify), ("Mods", Mods.VerifyLibrary),
            ("Replay", ReplayCheck), ("Lesson", LessonCheck), ("Scale", ScaleCheck), ("Production load", ProductionLoad)
        };
        int failures = 0;
        foreach (var suite in suites)
        {
            Debug.Log("TIDE running " + suite.Name);
            try { suite.Run(); Debug.Log("TIDE PASS " + suite.Name); }
            catch (Exception e) { Debug.LogError("TIDE FAIL " + suite.Name + " " + e); failures++; }
        }
        if (failures != 0) throw new Exception(failures + " failed of " + suites.Length);
        Debug.Log("TIDE OK Verify " + suites.Length + "/" + suites.Length);
    }

    static void CatalogCheck()
    {
        using var w = new World(new Setup());
        foreach (Role role in Enum.GetValues(typeof(Role)))
            if (!w.Specs.Values.Any(d => d.Role == role)) throw new Exception("No blueprint for " + role);
        foreach (var d in w.Specs.Values)
        {
            if (!(d.HP > 0 && d.Radius > 0) || d.Tier > 4 || d.Tier < 1 || d.Guns == null) throw new Exception(d.Id);
            foreach (string upgrade in new[] { d.Upgrade, d.SupportUpgrade })
                if (!string.IsNullOrEmpty(upgrade) && !w.Specs.ContainsKey(upgrade)) throw new Exception("Missing " + upgrade);
        }
        if (w.Factions.Count != 4 || w.Units.Count(u => u.Role == Role.Commander) != 2) throw new Exception("Deployment mismatch.");
        Debug.Log("TIDE catalog " + w.Specs.Count + " specs across " + w.Factions.Count + " factions");
    }

    static void ReplayCheck()
    {
        var config = new Setup { Army = 1 };
        using var w = new World(config);
        var tape = new Tape { Setup = config };
        var factory = w.Units.First(u => u.Owner == 0 && u.Def.Factory == Branch.Land);
        var scout = w.Units.First(u => u.Owner == 0 && u.Role == Role.Scout);
        var before = scout.Pos;
        int tankCount = w.Units.Count(u => u.Owner == 0 && u.Role == Role.Tank);
        for (int i = 0; i < 370; i++)
        {
            var commands = i == 3 ? new[] {
                new Command { Ids = new[]{scout.Id}, Kind = ActionKind.Move, Pos = before + new Vector2(8, 11) },
                new Command { Ids = new[]{factory.Id}, Kind = ActionKind.Train, Text = w.Find(0, Role.Tank).Id }
            } : i == 369 ? new[] {
                new Command { Ids = new[]{factory.Id}, Kind = ActionKind.Rally, Pos = before + new Vector2(12, 12) }
            } : Array.Empty<Command>();
            w.Step(commands);
            tape.Record(w, commands);
        }
        if ((scout.Pos - before).magnitude < 5 || w.Units.Count(u => u.Owner == 0 && u.Role == Role.Tank) <= tankCount)
            throw new Exception("Recorded orders produced no movement or additional tank");
        string path = Path.GetFullPath(".audit/probe.tide");
        var input = Records.Load(Records.Save(tape, w, path));
        using var other = new World(input.Setup);
        int cursor = 0;
        for (int i = 0; i < input.Duration; i++) other.Step(input.At(i, ref cursor));
        if (cursor != 2 || input.Version != Tape.CurrentVersion || !input.Matches(other))
            throw new Exception("Replay diverged " + w.Checksum() + " vs " + other.Checksum());

        var rally = other.Get(factory.Id).Rally.Single();
        Vector2 rallyPoint = rally.Pos;
        rally.Pos += Vector2.right;
        if (input.Matches(other)) throw new Exception("Replay accepted a changed rally waypoint.");
        rally.Pos = rallyPoint;

        other.Tick--;
        if (input.Matches(other)) throw new Exception("Replay accepted an early ending.");
        other.Tick++;
        other.Winner = input.Winner == 0 ? 1 : 0;
        if (input.Matches(other)) throw new Exception("Replay accepted the wrong winner.");
        other.Winner = input.Winner;

        byte[] previous = File.ReadAllBytes(path);
        tape.Title = new string('漢', 21_333_334);
        try
        {
            Records.Save(tape, w, path);
            throw new Exception("Replay saved data beyond the reader's expanded size limit.");
        }
        catch (InvalidDataException e) when (e.Message.Contains("64 MB")) { }
        if (!previous.SequenceEqual(File.ReadAllBytes(path)) || !Records.Load(path).Matches(other))
            throw new Exception("An oversized save damaged the existing recording.");

        Debug.Log("TIDE reconstructed " + other.Tick + " ticks, checksum " + w.Checksum());
    }

    static void LessonCheck()
    {
        var config = Setup.GuidedMatch();
        using var w = new World(config);
        var tape = new Tape { Setup = config };
        var start = w.Players[1].Count;
        const int endLesson = 99;
        int graceTicks = Mathf.RoundToInt(60 / World.Dt);
        for (int i = 0; i < endLesson + graceTicks + 150; i++)
        {
            Command[] frame = i == endLesson ? new[] {new Command { Kind = ActionKind.EndLesson, Player = 0 } } :
                i == 15 ? new[] { new Command { Kind = ActionKind.Ping, Player = 0, Value = 1, Text = "Meet here", Pos = new Vector2(30,30) } } :
                Array.Empty<Command>();
            w.Step(frame);
            tape.Record(w, frame);
            if (i == endLesson - 1 && (!w.Coaching || w.Players[1].Count != start || !w.Notices.Exists(n => n.Annotation && n.Text == "Meet here")))
                throw new Exception("Training should hold enemy orders and allow map notes");
            if (i == endLesson + graceTicks && (w.Coaching || w.Players[1].Count != start))
                throw new Exception("The tutorial opponent must wait one minute after the lesson");
        }
        if (w.Coaching || w.Players[1].Count <= start) throw new Exception("Opponent stayed idle after lesson");
        var replay = Records.Load(Records.Save(tape, w, Path.GetFullPath(".audit/lesson.tide")));
        using var copy = new World(replay.Setup);
        int index = 0;
        for (int i = 0; i < replay.Duration; i++) copy.Step(replay.At(i, ref index));
        if (!replay.Matches(copy)) throw new Exception("Lesson replay diverged");
    }

    static void ProductionLoad()
    {
        using var w = new World(new Setup { Mode = Rule.Sandbox, Km = 20, Cap = 5000, Fog = false });
        LoadFactories(w, 4);
    }

    static void LoadFactories(World w, int ticks)
    {
        var factory = w.Find(0, Role.Factory, 1, Branch.Land);
        var yards = new System.Collections.Generic.List<Unit>();
        for (int y = 25; y < 1950 && yards.Count < 256; y += 24)
            for (int x = 25; x < 1950 && yards.Count < 256; x += 24)
            {
                var point = w.Snap(factory, new Vector2(x, y));
                if (w.CanPlace(factory, point)) yards.Add(w.Add(factory, 0, point));
            }
        var tank = w.Find(0, Role.Tank);
        var gun = tank.Guns[0];
        if (yards.Count != 256) throw new Exception("Missing construction sites");
        var ids = yards.Select(u => u.Id).ToArray();
        var orders = new[] {
            new Command { Player = 0, Kind = ActionKind.Train, Ids = ids, Text = tank.Id },
            new Command { Player = 0, Kind = ActionKind.Repeat, Ids = ids }
        };
        int minFlying = int.MaxValue, productive = 0, serial = 0;
        int before = w.Players[0].Count;
        var timer = System.Diagnostics.Stopwatch.StartNew();
        for (int tick = 0; tick < ticks; tick++)
        {
            while (w.Shots.Count < (ticks == 4 ? 2500 : 2700))
            {
                int i = serial++ % 2500;
                var origin = new Vector3(200 + i % 50 * 30, 120, 200 + i / 50 * 30);
                w.Shots.Add(new Shot { Owner = 0, Source = yards[0].Id, Pos = origin, Prev = origin,
                    Goal = origin + Vector3.right * 200, Velocity = Vector3.right * gun.Speed,
                    Gun = gun, Damage = gun.Damage, Life = tick == 0 && ticks > 4 ? 1 + i % 20 * .1f : 3 });
            }
            w.Step(tick == 0 ? orders : null);
            minFlying = Math.Min(minFlying, w.Shots.Count(shot => shot.Age > 0 && shot.Pos.x > shot.Prev.x));
            if (yards.All(u => u.Project > 0 && u.Queue.Contains(tank.Id))) productive++;
            if (w.Tick % 100 == 0)
                Debug.Log($"TIDE tick {w.Tick}, actors {w.Players.Sum(p => p.Count)}, min moving shots {minFlying}, all factories active for {productive} ticks");
        }
        int created = w.Players[0].Count - before;
        if (minFlying < 2500 || productive < ticks * .9f || (ticks >= 600 && created < 256))
            throw new Exception($"Only {productive} production ticks, {minFlying} moving shots, {created} more units");
        Debug.Log($"TIDE concurrent 256 factories producing and at least {minFlying} projectiles in flight, net {created} units, {timer.Elapsed.TotalSeconds:F2}s wall time");
    }

    static Setup LargeMap()
    {
        var setup = new Setup { Km = 81, Mode = Rule.Sandbox, Army = 3, Seats = new Seat[16] };
        for (int i = 0; i < 16; i++) setup.Seats[i] = new Seat { Name = "Test " + i, Spawn = i, Team = i % 2, Faction = i % 4 };
        return setup;
    }

    [MenuItem("Tidelock/Combined load")]
    public static void Combined()
    {
        var setup = LargeMap();
        setup.Cap = 5000;
        setup.Income = 100;
        using var w = new World(setup);
        int initial = w.Players.Sum(p => p.Count);
        if (initial < 3200 || w.Size != 8100) throw new Exception("Full map did not deploy");
        LoadFactories(w, 600);
        Debug.Log($"TIDE OK Combined {initial} initial actors, {w.Tick} ticks, {w.Players.Length} seats, {w.Size / 100} km");
    }

    static void ScaleCheck()
    {
        using var world = new World(LargeMap());
        int actors = world.Players.Sum(p => p.Count);
        if (actors < 3000 || world.Size != 8100) throw new Exception("Large deployment had " + actors + " actors on " + world.Size);
        for (int i = 0; i < 4; i++) world.Step(null);
        if (world.Tick != 4 || world.Players.Sum(p => p.Count) != actors || !world.Units.Any(u=>u.Layer==Layer.Air && u.Pos!=u.Prev)) throw new Exception("Simulated motion or unit count mismatch");
        Debug.Log("TIDE advanced " + actors + " units at 16 seats on 81 km map");
    }

    [MenuItem("Tidelock/Watch simulation")]
    public static void Duel()
    {
        var config = new Setup();
        config.Seats[0].AI = true;
        using var world = new World(config);
        int peak = 0;
        var tape = new Tape { Setup = config };
        const int oneHour = 60 * 60 * 10;
        while (world.Winner == -1 && world.Tick < oneHour)
        {
            world.Step(null);
            tape.Record(world, Array.Empty<Command>());
            peak = Math.Max(peak, world.Shots.Count);
            if (world.Tick % 600 == 0)
                Debug.Log($"TIDE duel {world.Tick} ticks, {world.Players[0].Count}/{world.Players[1].Count} units, {world.Players.Sum(p => p.Kills)} kills, peak {peak} simultaneous shots");
        }
        if (world.Winner == -1 || world.Players.Sum(p => p.Kills) < 1 || peak == 0) throw new Exception("No completed skirmish observed");
        Records.Save(tape, world, Path.GetFullPath(".audit/duel.tide"));
        Debug.Log($"TIDE OK Duel tick {world.Tick}, winner {world.Winner}, peak {peak} shots");
    }

    [MenuItem("Tidelock/Build Mac")]
    public static void Player() => BuildClient(BuildTarget.StandaloneOSX, "Build/Tidelock.app");

    [MenuItem("Tidelock/Build Windows")]
    public static void Windows() => BuildClient(BuildTarget.StandaloneWindows64, "Build/Windows/Tidelock.exe");

    static void BuildClient(BuildTarget target, string output)
    {
        Scene();
        if (GraphicsSettings.defaultRenderPipeline is not UniversalRenderPipelineAsset pipeline)
            throw new InvalidOperationException("Assign the Tidelock URP asset in Graphics Settings before building.");
        var levels = QualitySettings.names;
        for (int level = 0; level < levels.Length; level++)
        {
            var custom = QualitySettings.GetRenderPipelineAssetAt(level);
            if (custom && custom != pipeline)
                throw new InvalidOperationException($"Quality level {levels[level]} overrides the Tidelock renderer.");
        }
        Debug.Log($"TIDE URP {pipeline.name} on {levels.Length} quality levels");
        PlayerSettings.companyName = "Tidelock Studio";
        PlayerSettings.productName = "Tidelock";
        PlayerSettings.defaultScreenWidth = 1440;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        var directory = Path.GetDirectoryName(output);
        Directory.CreateDirectory(directory);
        var build = BuildPipeline.BuildPlayer(new[] { SceneFile }, output, target, BuildOptions.None);
        if (build.summary.result != BuildResult.Succeeded) throw new Exception("Player build failed");
        var services = Path.Combine(directory, "Services");
        Directory.CreateDirectory(services);
        foreach (string name in new[] { "tidelock_service.py", "test_service.py", "relay-url.txt" })
        {
            string file = Path.Combine("Services", name);
            if (name == "relay-url.txt" && !File.Exists(file)) continue;
            File.Copy(file, Path.Combine(services, name), true);
        }
        Debug.Log("TIDE OK Player " + build.summary.outputPath);
    }
}
