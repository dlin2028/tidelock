using System.Collections.Generic;
using UnityEngine;

namespace Tide
{
    public sealed partial class Fleet
    {
        // Civilian landmarks belong to the terrain. They confer no vision, salvage,
        // cover or collision and never consume simulation IDs or random numbers.
        sealed class RoadSection
        {
            public Vector2 Center, Along;
            public bool Village, Built;
            public Batch Mesh;
        }

        List<RoadSection> roads;
        static readonly Alloy Pavement = new Alloy(.245f, .248f, .235f, -2);
        static readonly Alloy Concrete = new Alloy(.60f, .57f, .49f, -2);
        static readonly Alloy LanePaint = new Alloy(.84f, .72f, .46f, -2);
        const int RoadLength = 24;

        void PlanInfrastructure()
        {
            roads = new List<RoadSection>();
            var field = world.Map;
            if (world.Config.Map == MapKind.Custom || field.Planet || field.Size < 300) return;

            // Follow the existing traversable ford axes in FieldTerrain. Only
            // charts with raised crossing beds support a dry bridge deck.
            if (field.StrategicFords)
            {
                switch (field.Kind)
                {
                    case MapKind.Estuary: Crossing(-.205f, -.032f); Crossing(.169f, .070f); break;
                    case MapKind.Team: Crossing(-.265f); Crossing(0); Crossing(.265f); break;
                    case MapKind.Scarcity: Crossing(0); break;
                    case MapKind.Delta: Crossing(-.19f); Crossing(.18f); break;
                    case MapKind.Strait: Crossing(-.37f); break;
                }
            }

            // Place a roadside settlement outside the starting clearings.
            foreach (Seat seat in world.Config.Seats)
            {
                for (int i = 0; i < 16; i++)
                {
                    float angle = (i + seat.Spawn * 8) * Mathf.PI / 8;
                    Vector2 axis = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    Vector2 point = field.Starts[seat.Spawn] + axis * 51;
                    if (!Buildable(point) || roads.Exists(r => (r.Center - point).sqrMagnitude < 30 * 30)) continue;
                    roads.Add(new RoadSection { Center = point, Along = axis, Village = true });
                    break;
                }
            }

            // Retain the actual wreck at the edge of each abandoned hamlet.
            int villages = 0;
            foreach (Vector2 wreck in field.Ruins)
            {
                if (villages >= 12) break;
                Vector2 point = wreck + Vector2.right * 4;
                if (!Buildable(point) || roads.Exists(r => (r.Center - point).sqrMagnitude < 30 * 30)) continue;
                roads.Add(new RoadSection { Center = point, Along = Vector2.up, Village = true });
                villages++;
            }

            bool Buildable(Vector2 center)
            {
                if (center.x < 15 || center.y < 15 || center.x > world.Size - 15 || center.y > world.Size - 15) return false;
                float level = field.Height(center);
                if (level < 1) return false;
                foreach (Vector2 axis in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right })
                    if (Mathf.Abs(field.Height(center + axis * 6) - level) > .48f) return false;
                foreach (Deposit d in field.Deposits)
                    if ((d.Pos - center).sqrMagnitude < 11 * 11) return false;
                foreach (Vector2 rock in field.Rocks)
                    if ((rock - center).sqrMagnitude < 8 * 8) return false;
                foreach (Vector2 tree in field.Trees)
                    if ((tree - center).sqrMagnitude < 7 * 7) return false;
                foreach (Seat seat in world.Config.Seats)
                    if ((field.Starts[seat.Spawn] - center).sqrMagnitude < 36 * 36) return false;
                return true;
            }

            void Crossing(float station, float slope = 0)
            {
                Vector2 center = Vector2.one * ((.5f + station * .70710678f) * world.Size);
                Vector2 along = new Vector2(1 + slope, -1 + slope).normalized;
                int tiles = Mathf.CeilToInt(world.Size * .20f / RoadLength);
                for (int i = -tiles; i < tiles; i++)
                {
                    Vector2 at = center + along * ((i + .5f) * RoadLength);
                    if (field.Height(at) < 0) continue;
                    bool village = (i == -tiles || i == tiles - 1) && Buildable(at);
                    roads.Add(new RoadSection { Center = at, Along = along, Village = village });
                }
            }
        }

        void DrawInfrastructure(Game game, Camera cam, float detail)
        {
            if (detail < .06f) return;
            if (roads == null) PlanInfrastructure();
            foreach (var road in roads)
            {
                Vector2 p = road.Center;
                Vector3 center = V(p.x, game.SurfaceHeight(p), p.y);
                if (!InsideView(center, 16) || !world.Explored(game.Viewer, p)) continue;
                if (!road.Built)
                {
                    road.Mesh = MakeRoad(game, road, center.y);
                    road.Built = true;
                }
                if (road.Mesh == null) continue;
                float opacity = Mathf.Clamp01(detail * 3) * (world.Lit(game.Viewer, p) ? 1f : .52f);
                Quaternion rotation = Quaternion.LookRotation(V(road.Along.x, 0, road.Along.y));
                road.Mesh.Add(cam, Matrix4x4.TRS(center, rotation, Vector3.one), Vector4.zero,
                    new Vector4(opacity, 0, 1, 0), detail < .65f);
            }
        }

        Batch MakeRoad(Game game, RoadSection road, float level)
        {
            var b = new Forge();
            Vector2 across = new Vector2(road.Along.y, -road.Along.x);
            float Y(float x, float z) => game.SurfaceHeight(road.Center + across * x + road.Along * z) - level;
            Vector3 At(float x, float z, float lift = 0) => V(x, Y(x, z) + .025f + lift, z);
            void Strip(float left, float right, float a, float end, float lift, Alloy color)
            {
                b.Quad(At(left, a, lift), At(right, a, lift), At(right, end, lift), At(left, end, lift), color, Vector3.up);
            }
            // A nine metre carriageway. Short facets conform to the rendered
            // triangle surface even where the approach cuts across a slope.
            bool paved = false;
            for (int step = -RoadLength; step < RoadLength; step++)
            {
                float a = step * .5f, end = a + .5f;
                float altitude = level + Y(0, a);
                if (altitude < -.01f || Mathf.Abs(Y(0, a) - Y(0, end)) > .22f) continue;
                paved = true;
                Strip(-.45f, 0, a, end, 0, Pavement);
                Strip(0, .45f, a, end, 0, Pavement);
                if (step % 2 == 0) Strip(-.011f, .011f, a, a + .32f, .005f, LanePaint);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    float x = sign * .47f;
                    Strip(sign * .45f, sign * .52f, a, end, 0, Concrete);
                    if (altitude >= 1.1f)
                    {
                        if (step % 12 == 0) RoadLamp(b, x * 1.25f, a, Y(x * 1.25f, a));
                        continue;
                    }
                    // Exposed deck fascia, tubular guard rail and truss bays.
                    float edge = sign * .52f;
                    b.Quad(At(edge, a), At(edge, end), At(edge, end, -.24f), At(edge, a, -.24f),
                        OldSteel, Vector3.right * sign);
                    b.Tube(At(x, a, .11f), At(x, end, .11f), .009f, .009f, Steel, 4);
                    b.Tube(At(x, a), At(x, a, .11f), .011f, .011f, Rust, 4);
                    float low = step % 2 == 0 ? 0 : .37f;
                    b.Tube(At(x, a, low), At(x, end, .37f - low), .025f, .025f, Rust, 5);
                    b.Tube(At(x, a, .37f), At(x, end, .37f), .033f, .033f, OldSteel, 5);
                    if (step % 6 == 0)
                    {
                        b.Box(x, a, .12f, .15f, Y(x, a) - .66f, Y(x, a) + .04f, Concrete);
                        RoadLamp(b, x, a, Y(x, a));
                    }
                }
            }
            if (!paved) return null;
            if (road.Village)
            {
                for (int i = 0; i < 5; i++)
                {
                    float z = -4 + 2 * i;
                    float x = -1.55f - .17f * (i % 2);
                    Tenement(b, x, z, Y(x, z), i);
                }
                TankFarm(b, Y(2, 0));
            }
            return Register(b, "Old coast road");
        }

        static void RoadLamp(Forge b, float x, float z, float y)
        {
            b.Post(x, z, y - .04f, y + .78f, .012f, OldSteel);
            b.Post(x, z, y, y + .15f, .024f, Concrete);
            float tip = x - Mathf.Sign(x) * .18f;
            b.Tube(V(x, y + .77f, z), V(tip, y + .86f, z), .012f, .009f, OldSteel, 5);
            b.Box(tip, z, .05f, .021f, y + .837f, y + .868f, LanePaint);
        }

        static void Tenement(Forge b, float x, float z, float y, int index)
        {
            int floors = index % 3 + 1;
            float roof = y + .32f * floors;
            Alloy render = index % 2 == 0 ? Concrete : Concrete.Shade(.77f);
            b.Box(x, z, .51f, .73f, y - .24f, roof, render);
            b.Box(x, z, .536f, .764f, roof, roof + .038f, OldSteel);
            b.Box(x + .517f, z, .018f, .066f, y, y + .21f, Dark);
            for (int floor = 0; floor < floors; floor++)
            for (int pane = -2; pane <= 2; pane++)
            {
                if (pane == 0 && floor == 0) continue;
                float bottom = y + .32f * floor + .093f;
                b.Box(x + .51f, z + .26f * pane, .008f, .071f, bottom, bottom + .138f, Joint);
                if ((index + pane + floor) % 3 == 0)
                    b.Box(x + .526f, z + .26f * pane, .01f, .085f, bottom + .04f, bottom + .076f, Rust);
            }
            // Burned-out roof bays and remnants of chimneys.
            b.Box(x - .14f, z - .18f, .25f, .36f, roof + .038f, roof + .049f, Dark);
            b.Box(x + .3f, z + .54f, .07f, .09f, roof, roof + .21f, Rust);
        }

        static void TankFarm(Forge b, float y)
        {
            b.Box(2.1f, 0, 1.29f, 2.57f, y - .34f, y + .065f, Concrete);
            for (int i = -1; i <= 1; i++)
            {
                float z = i * 1.61f;
                b.Tube(V(2, y + .06f, z), V(2, y + 1.03f, z), .65f, .65f, OldSteel, 16, Concrete);
                b.Post(2, z, y + 1.03f, y + 1.11f, .128f, Rust);
                for (int j = 1; j < 4; j++)
                {
                    float h = y + j * .245f;
                    b.Tube(V(2, h, z), V(2, h + .032f, z), .661f, .661f, j == 3 ? Rust : Steel, 16);
                }
                b.Tube(V(1.1f, y + .25f, z), V(1.49f, y + .25f, z), .051f, .051f, Rust);
            }
            b.Tube(V(1.1f, y + .25f, -1.61f), V(1.1f, y + .25f, 1.61f), .061f, .061f, Steel);
            b.Tube(V(3, y, -2), V(3, y + 2.79f, -2), .19f, .108f, Rust, 10, Dark);
            for (int i = 0; i < 3; i++)
                b.Post(3, -2, y + 2.14f + i * .24f, y + 2.25f + i * .24f, .136f, Concrete);
        }
    }
}
