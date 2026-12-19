using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Tide
{
    public static class Test
    {
        // Historical wire values must never activate another ability.
        public const Enhancement RetiredCloak = (Enhancement)8;
        public const Enhancement RetiredTeleport = (Enhancement)9;
        public const ActionKind RetiredTeleportOrder = (ActionKind)23;

        static StreamWriter log;
        public static void Invoke(string suite, string output)
        {
            using (log = File.CreateText(output))
            {
                var method = typeof(Test).Assembly.GetType("Tide." + suite, true).GetMethod("Run", BindingFlags.Static | BindingFlags.Public);
                method.Invoke(null, null);
            }
        }
        public static void Check(string ids, bool ok, string observed, [CallerLineNumber]int line = 0)
            => Log(ids, ok ? "PASS" : "FAIL", observed, line);
        public static void Partial(string ids, string reason, [CallerLineNumber]int line = 0)
            => Log(ids, "PARTIAL", reason, line);
        public static void Missing(string ids, string reason, [CallerLineNumber]int line = 0)
            => Log(ids, "MISSING", reason, line);
        static void Log(string ids, string status, string text, int line)
        {
            foreach (string id in ids.Split(new[] {' ', ','}, StringSplitOptions.RemoveEmptyEntries))
                log.WriteLine($"{status}\t{id}\t{line}\t{text.Replace('\n', ' ').Replace('\r', ' ').Replace('\t', ' ')}");
        }
    }
}
