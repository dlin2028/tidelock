using System.Linq;
using UnityEngine;

namespace Tide
{
    public static class RangeChecks
    {
        public static void Run()
        {
            var host = new GameObject("Combined ranges");
            host.SetActive(false);
            var game = host.AddComponent<Game>();
            var camera = host.AddComponent<Camera>();
            try
            {
                using var world = new World(new Setup { Mode = Rule.Sandbox, Army = 0, Fog = false });
                game.W = world;
                game.Alpha = 1;
                camera.orthographic = true;
                camera.orthographicSize = 200;
                camera.aspect = 1;
                camera.transform.SetPositionAndRotation(new Vector3(200, 200, 200), Quaternion.Euler(90, 0, 0));
                using var signals = new Signals(world);
                signals.CheckCombinedRanges(game, camera);
            }
            finally
            {
                game.W = null;
                Object.DestroyImmediate(host);
            }
        }
    }

    public sealed partial class Signals
    {
        internal void CheckCombinedRanges(Game game, Camera camera)
        {
            using var frame = new CameraFrame();
            var center = new Vector2(200, 200);
            frame.Begin(camera, new Rect(0, 0, 400, 400));

            Vector2[] Points()
            {
                var mesh = frame.Canvas.OverviewPositions();
                Vector2 Ground(int a, int b)
                {
                    var pos = (mesh[a] + mesh[b]) * .5f;
                    return new Vector2(pos.x, 400 - pos.y) - center;
                }
                return Enumerable.Range(0, mesh.Length / 4)
                    .SelectMany(i => new[] { Ground(4*i, 4*i+3), Ground(4*i+1, 4*i+2) }).ToArray();
            }

            void Ring(float x, float y, float radius, float min = 0, float bearing = 0, float sweep = 360) =>
                AddRange(center + new Vector2(x, y), radius, RangeInk.Direct, .82f, 1.55f, false, min, bearing, sweep);

            Vector2[] Outline()
            {
                DrawCombinedRanges(frame);
                return Points();
            }

            Ring(-6, 0, 10);
            Ring(6, 0, 10);
            var joined = Outline();
            Test.Check("23.24", joined.All(p => (p - Vector2.left * 6).magnitude >= 9.999f &&
                (p - Vector2.right * 6).magnitude >= 9.999f) && joined.Count(p => Mathf.Abs(p.x) < .001f &&
                Mathf.Abs(Mathf.Abs(p.y) - 8) < .001f) == 4, "Both arcs meet exactly at the two circle crossings");

            Ring(0, 0, 20);
            Ring(0, 0, 20);
            Ring(0, 10, 10);
            Ring(45, 0, 10);
            Test.Check("23.24", Outline().Length == 256, "Coincident and nested disks leave one outline plus the separate disk");

            Ring(0, 0, 15);
            AddRange(center, 8, RangeInk.AntiAir, .82f, 1.55f, false);
            var mixed = Outline();
            Test.Check("23.24", mixed.Any(p => p.magnitude < 9) && mixed.Any(p => p.magnitude > 14),
                "A shorter anti-air range stays visible inside direct-fire coverage");

            Ring(0, 0, 30, 10);
            Ring(0, 0, 5);
            var hole = Outline();
            Ring(0, 0, 30, 10);
            Ring(0, 0, 10);
            var filled = Outline();
            Test.Check("23.24", hole.Length == 320 && filled.Length == 128 && filled.All(p => p.magnitude > 29.99f),
                "Minimum range survives only where the other weapon cannot reach");

            Ring(0, 0, 20, 0, 0, 120);
            Ring(0, 0, 20, 0, 90, 120);
            var sector = Outline();
            Test.Check("23.24", sector.Count(p => p.magnitude < 1) == 2 && sector.Any(p => p.x < -17) &&
                sector.Any(p => p.y < -17) && sector.All(p => p.y > -18),
                "Overlapping firing arcs retain the exposed flanks and open stern");

            Ring(0, 0, 20, 0, 90, 180);
            Ring(0, 0, 20, 0, -90, 180);
            var halves = Outline();
            Test.Check("23.24", halves.Length > 0 && halves.All(p => p.magnitude > 19.99f),
                "Adjacent half circles have no internal diameter");

            Ring(0, 0, 30, 10);
            Ring(15, 0, 10);
            var partial = Outline();
            Test.Check("23.24", partial.Any(p => p.magnitude < 6) && partial.All(p => p.magnitude < 10.001f || p.magnitude > 29.99f)
                && partial.All(p => (p - Vector2.right * 15).magnitude >= 9.999f),
                "A second weapon fills only part of the minimum-range gap");

            Ring(205, 0, 10);
            Ring(340, 0, 20);
            var offscreen = Outline();
            Test.Check("23.24", offscreen.Any(p => p.x < 200) && offscreen.All(p => p.x < 220),
                "An offscreen source contributes when its coverage reaches the camera");

            var tank = world.Specs["0.tank1"];
            for (int i = 0; i < 8; i++)
                game.Selected.Add(world.Add(tank, 0, center + Vector2.right * (i * 5)).Id);
            DrawSelectedCues(game, frame);
            var group = Points();
            Test.Check("23.24", group.Max(p => p.x) > tank.Guns[0].Range + 34.99f && group.Length < 256,
                "The outermost tank beyond the first six extends the group boundary");

            foreach (var unit in world.Units) unit.Off = true;
            var radar = world.Find(0, Role.Radar);
            Vector2 first = world.Snap(radar, center);
            for (int i = 0; i < 41; i++) world.Add(radar, 0, first + Vector2.right * (i * BuildingGrid.Cell));
            float left = first.x - center.x, right = left + 40 * BuildingGrid.Cell;
            var inactive = world.Add(radar, 0, first + Vector2.right * 100);
            inactive.Off = true;
            DrawSensorNetwork(game, frame);
            var network = Points();
            Test.Check("23.23", Mathf.Abs(network.Max(p => p.x) - radar.Radar - right) < .001f &&
                network.All(p => p.x < left || p.x > right || Mathf.Abs(p.y - (first.y - center.y)) >= radar.Radar - .01f),
                $"With 41 active radars and one off, the outline reached {network.Max(p => p.x):F3}, expected {radar.Radar + right}");
        }
    }
}
