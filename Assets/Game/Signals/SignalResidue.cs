using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public sealed partial class Signals
    {
        // Leave only the last visible column of ionized air, even on a sweeping beam.
        // Do not keep following the emitter or the target once the beam shuts off.
        readonly struct BeamTrace
        {
            public readonly Vector3 A, B;
            public readonly Color Tint;
            public readonly float Time;
            public readonly int Seed, Owner;

            public BeamTrace(Vector3 a, Vector3 b, float time, Color tint, int seed, int owner)
            {
                A = a;
                B = b;
                Tint = tint;
                Time = time;
                Seed = seed;
                Owner = owner;
            }
        }

        readonly Dictionary<(int, int, int), BeamTrace> lastRays = new();
        readonly List<(int, int, int)> spentRays = new();

        void DrawRayTraces(CameraFrame frame, Camera camera, float clock, int viewer, float detail)
        {
            spentRays.Clear();
            foreach (var (key, trace) in lastRays)
            {
                if (clock - trace.Time >= WeaponTiming.TrailTime) spentRays.Add(key);
                else if (clock > trace.Time && detail > .03f && frame.Flight.Count < 7168 &&
                    (Friendly(viewer, trace.Owner) || world.Lit(viewer, Xz(trace.A))) && world.Lit(viewer, Xz(trace.B)))
                    DrawIonization(frame, camera, trace, clock, detail);
            }
            foreach (var key in spentRays) lastRays.Remove(key);
        }

        void DrawIonization(CameraFrame frame, Camera camera, in BeamTrace trace, float clock, float detail)
        {
            float t = Mathf.Clamp01((clock - trace.Time) / WeaponTiming.TrailTime);
            float width = frame == guideFrame ? guideSpan * .012f :
                Mathf.Max(.045f, 2.8f * camera.orthographicSize / Mathf.Max(1, camera.pixelHeight));
            var side = WakeNormal((trace.B - trace.A).normalized);
            float alpha = .42f * detail * (1 - t) * (1 - t);
            var tint = Color.Lerp(trace.Tint, Spindrift, t);
            const int steps = 7;
            var last = trace.A;
            for (int i = 1; i <= steps; i++)
            {
                float fraction = (float)i / steps;
                float drift = Hash01(trace.Seed, i);
                Vector3 gas = Vector3.up * (2 + drift * 5) + side * (4 * drift - 2);
                var next = Vector3.Lerp(trace.A, trace.B, fraction) + gas * (width * t);
                float radius = width * (1.3f + 2 * t);
                frame.Flight.Strip(Motif.Filament, last, next, radius, radius, Opacity(tint, alpha), Opacity(tint, alpha));
                frame.Flight.Particle(Motif.Mist, next, radius * (1.5f + drift), Opacity(tint, alpha * .54f), drift * 6 + t, 1);
                last = next;
            }
        }
    }
}
