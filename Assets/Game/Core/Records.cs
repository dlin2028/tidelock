using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace Tide
{
    [Serializable] public class Tape
    {
        internal const int ReinforcementsVersion = 63;
        internal const int BalanceVersion = 64;
        internal const int AdaptiveStrategyVersion = 65;
        internal const int UnifiedStrategyVersion = 66;
        internal const int SimulationVersion = 67;
        internal const int OpportunityVersion = 68;
        internal const int FactionBalanceVersion = 69;
        internal const int FactoryDeploymentVersion = 70;
        internal const int ReserveStrategyVersion = 71;
        internal const int PercentageReserveVersion = 72;
        internal const int OpeningResourcesVersion = 73;
        public const int CurrentVersion = OpeningResourcesVersion;
        public int Version = CurrentVersion;

        internal static void RequireSupportedVersion(int version)
        {
            if (version < 57 || version > CurrentVersion)
                throw new InvalidDataException($"Replay v{version} requires the matching game version. This build plays v57 through v{CurrentVersion}.");
        }

        public string Title;
        public Setup Setup;
        public int Duration, Winner = -1, Checksum;
        public List<Frame> Inputs = new List<Frame>();
        public List<Snapshot> Samples = new List<Snapshot>();

        public void Record(World w, Command[] commands)
        {
            if (commands.Length != 0)
                Inputs.Add(new Frame { Tick = w.Tick - 1, Commands = commands });
            Duration = w.Tick;
            Winner = w.Winner;
            if (w.Tick == 1 || w.Tick % 300 == 0 || w.Winner != -1)
                Capture(w);
        }

        internal void Capture(World w)
        {
            if (Samples.Count > 0 && Samples[Samples.Count - 1].Tick == w.Tick) return;
            foreach (var p in w.Players)
                Samples.Add(new Snapshot { Seat = p.Id, Tick = w.Tick, Count = p.Count, Built = p.Built, Kills = p.Kills,
                    Lost = p.Lost, Mass = p.MassRate, Energy = p.EnergyRate, Reclaim = p.Reclaimed, Damage = p.Damage });
        }

        public Command[] At(int tick, ref int cursor)
        {
            if (cursor < Inputs.Count && Inputs[cursor].Tick == tick) return Inputs[cursor++].Commands;
            return Array.Empty<Command>();
        }

        public bool Matches(World w)
        {
            return Version == w.ReplayVersion && w.Tick == Duration && w.Winner == Winner && w.Checksum() == Checksum;
        }
    }

    [Serializable] public class Snapshot
    {
        public int Tick, Seat, Count, Kills, Lost;
        public float Mass, Energy, Built, Reclaim, Damage;
    }

    public static class Records
    {
        const int MaxExpandedBytes = 64000000;
        const string SizeError = "Recording exceeds the 64 MB replay limit.";

        public static string Folder => Directory.CreateDirectory(Path.Combine(Application.persistentDataPath, "Replays")).FullName;

        public static string Save(Tape tape, World w, string path = null)
        {
            path ??= Path.Combine(Folder, DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss.fff") + " " + w.MapName + ".tide");
            tape.Version = w.ReplayVersion;
            Validate(tape);
            if (tape.Duration != w.Tick || tape.Winner != w.Winner)
                throw new InvalidDataException("Recording does not match the current match state.");
            tape.Capture(w);
            tape.Checksum = w.Checksum();
            string json = JsonUtility.ToJson(tape);
            if (Encoding.UTF8.GetByteCount(json) > MaxExpandedBytes) throw new InvalidDataException(SizeError);

            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            var file = new FileStream(temporary, FileMode.CreateNew);
            try
            {
                using (file)
                using (var gzip = new GZipStream(file, System.IO.Compression.CompressionLevel.Fastest))
                using (var writer = new StreamWriter(gzip, new UTF8Encoding(false)))
                    writer.Write(json);
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
            }
            finally
            {
                File.Delete(temporary);
            }
            return path;
        }

        public static Tape Load(string path)
        {
            using var file = File.OpenRead(path);
            return Load(file);
        }

        public static Tape Load(Stream file)
        {
            using var gzip = new GZipStream(file, CompressionMode.Decompress, leaveOpen: true);
            using var bytes = new MemoryStream();
            byte[] buffer = new byte[16384];
            int read;
            while ((read = gzip.Read(buffer, 0, buffer.Length)) > 0)
            {
                if (bytes.Length + read > MaxExpandedBytes) throw new InvalidDataException(SizeError);
                bytes.Write(buffer, 0, read);
            }
            Tape tape = JsonUtility.FromJson<Tape>(Encoding.UTF8.GetString(bytes.GetBuffer(), 0, (int)bytes.Length));
            Validate(tape);
            return tape;
        }

        static void Validate(Tape tape)
        {
            if (tape == null || tape.Inputs == null || tape.Duration <= 0 || tape.Duration > 8640000)
                throw new InvalidDataException("Invalid replay data or length.");
            Tape.RequireSupportedVersion(tape.Version);
            World.ValidateSetup(tape.Setup);
            int last = -1;
            foreach (var f in tape.Inputs)
            {
                if (f == null || f.Tick <= last || f.Tick >= tape.Duration || f.Commands == null || f.Commands.Length > 65536)
                    throw new InvalidDataException("Malformed replay frame.");
                last = f.Tick;
            }
            tape.Samples ??= new List<Snapshot>();
            int playerCount = World.PlayerCount(tape.Setup);
            last = 0;
            foreach (var s in tape.Samples)
            {
                if (s == null || s.Tick < last || s.Tick > tape.Duration || s.Seat < 0 || s.Seat >= playerCount)
                    throw new InvalidDataException("Malformed replay sample.");
                last = s.Tick;
            }
        }
    }
}
