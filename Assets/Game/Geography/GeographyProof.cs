using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public static class GeographyProof
    {
        public static void Run()
        {
            VerifyGeneratedCharts();
            VerifyCustomMap();
        }

        static void VerifyGeneratedCharts()
        {
            var field = new Field(new Setup { Seed = 144, Km = 5 });
            Check(field.Size == 500 && field.Kind == MapKind.Procedural && field.TerrainType == TerrainStyle.Rivers,
                "The starting chart is a generated five-kilometer river map");
            var factory = new Spec { Role = Role.Factory, Building = true, Radius = 5, Factory = Branch.Land };
            for (int i = 0; i < 2; i++)
            {
                Vector2 start = field.Starts[i];
                Check(field.Site(start, factory), "Start admits a factory");
                int resources = 0, hydro = 0;
                foreach (Deposit deposit in field.Deposits)
                {
                    float d = (deposit.Pos - start).sqrMagnitude;
                    if (deposit.Kind == DepositKind.Mass && d <= 32 * 32) resources++;
                    if (deposit.Kind == DepositKind.Hydro && d <= 50 * 50) hydro++;
                }
                Check(resources >= 4 && hydro >= 1, "Start has mass and hydro within reach");
                foreach (Vector2 prop in field.Trees) Check((prop - start).sqrMagnitude >= 32 * 32, "Start is clear of trees");
            }

            var waypoints = new List<Vector2>();
            field.Path(field.Starts[0], field.Starts[1], Layer.Land, 1.3f, waypoints);
            Check(waypoints.Count > 0 && waypoints[waypoints.Count - 1] == field.Starts[1], "Land route connects the bases");
            VerifyRoute(field, field.Starts[0], Layer.Land, 1.3f, waypoints);
            var ocean = new Setup { Km = 5 };
            ChartPreset.Oceans[0].Select(ocean);
            var islands = new Field(ocean);
            Check(islands.Harbors.Count == 2, "Both islands have a harbor");
            Vector2 open = Vector2.one * (islands.Size * .5f);
            Check(islands.Pass(open, Layer.Naval, 3) && islands.Pass(open, Layer.Sub, 3)
                && !islands.Pass(open, Layer.Land, 1.3f), "Basin has wholly submerged fleet lanes");
            Vector2 anchorage = islands.Harbors[0];
            islands.Path(open, anchorage, Layer.Naval, 3, waypoints);
            Check(waypoints.Count > 0 && waypoints[waypoints.Count - 1] == anchorage,
                "A ship can reach the anchorage in the central basin");
            VerifyRoute(islands, open, Layer.Naval, 3, waypoints);
            field.Path(field.Starts[0], field.Starts[1], Layer.Air, 3, waypoints);
            Check(waypoints.Count == 1 && waypoints[0] == field.Starts[1], "Air route is direct");

            var ranked = new Field(new Setup { Ranked = true, Km = 5 });
            Check(Vector2.Distance(ranked.Starts[0] + ranked.Starts[1], new Vector2(500, 500)) < .01f,
                "Ranked starts are opposite each other");
            Check(Mathf.Abs(ranked.Height(new Vector2(216, 375)) - ranked.Height(new Vector2(284, 125))) < .001f,
                "Ranked terrain is rotation symmetric");
            var largest = new Field(new Setup { Km = 81 });
            Check(largest.Size == 8100 && largest.Site(largest.Starts[0], factory), "Largest map preserves a buildable start");
        }

        static void VerifyCustomMap()
        {
            const int resolution = 61;
            var custom = new CustomMap
            {
                Size = 300,
                Resolution = resolution,
                Heights = new float[resolution * resolution],
                Starts = new[] { new Vector2(75, 100), new Vector2(180, 100) },
                Deposits = new[] { new Deposit { Pos = new Vector2(90, 100), Kind = DepositKind.Mass } },
                Trees = new[] { new Vector2(170, 150) },
                Rocks = Array.Empty<Vector2>(),
                Ruins = Array.Empty<Vector2>()
            };
            for (int z = 0; z < resolution; z++)
            for (int x = 0; x < resolution; x++)
                custom.Heights[z * resolution + x] = x >= 46 ? -8 : x >= 23 && x <= 26 && z < 37 ? 32 : 2;
            var field = new Field(new Setup { Map = MapKind.Custom, Custom = JsonUtility.ToJson(custom) });
            Check(field.Size == 300 && field.Deposits.Count == 1 && field.Trees.Count == 1
                && field.Rocks.Count == 0 && field.Ruins.Count == 0, "Custom size, economy and scenery import");
            Check(field.Starts[0] == custom.Starts[0] && field.Height(new Vector2(120, 100)) == 32,
                "Authored starts and elevations are preserved");
            Check(!field.Sight(field.Starts[0], field.Starts[1]), "The central ridge blocks line of sight");
            Check(field.Sight(field.Starts[0], new Vector2(75, 160)), "The valley remains visible");
            Check(field.Height(new Vector2(230, 100)) == -8, "Signed water depth is preserved");
            Check(!field.Site(new Vector2(113, 100), new Spec { Building = true, Radius = 5 }),
                "A foundation cannot straddle a steep ridge");

            var route = new List<Vector2>();
            field.Path(field.Starts[0], field.Starts[1], Layer.Land, 1.3f, route);
            Check(route.Count >= 2 && route[route.Count - 1] == field.Starts[1], "Land route finds the pass around a ridge");
            VerifyRoute(field, field.Starts[0], Layer.Land, 1.3f, route);
            field.Path(field.Starts[0], new Vector2(280, 100), Layer.Land, 1.3f, route);
            Check(route.Count != 0 && route[route.Count - 1].x < 230, "A blocked goal stops at its reachable shore");
            VerifyRoute(field, field.Starts[0], Layer.Land, 1.3f, route);
        }

        static void VerifyRoute(Field field, Vector2 start, Layer layer, float radius, List<Vector2> waypoints)
        {
            foreach (Vector2 next in waypoints)
            {
                int samples = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(start, next)));
                for (int i = 1; i <= samples; i++)
                    Check(field.Pass(Vector2.Lerp(start, next, (float)i / samples), layer, radius), "Every route leg respects terrain");
                start = next;
            }
        }

        static void Check(bool result, string reason)
        {
            if (!result) throw new InvalidOperationException("Geography: " + reason);
        }
    }
}
