using System;
using UnityEngine;

namespace Tide
{
    public static class MotionProof
    {
        public static void Run()
        {
            using var world = MotionFixture();
            CheckSteering(world);
            CheckTransport(world);
            CheckFerry(world);
            CheckStaging(world);
        }

        private static World MotionFixture()
        {
            var map = new CustomMap
            {
                Size = 300,
                Resolution = 2,
                Heights = new[] { 2f, 2f, 2f, 2f },
                Starts = new[] { new Vector2(250, 250) },
                Deposits = Array.Empty<Deposit>(),
                Rocks = Array.Empty<Vector2>(),
                Trees = Array.Empty<Vector2>(),
                Ruins = Array.Empty<Vector2>()
            };
            return new World(new Setup
            {
                Army = 0,
                Map = MapKind.Custom,
                Mode = Rule.Sandbox,
                Fog = false,
                Custom = JsonUtility.ToJson(map),
                Seats = new[] { new Seat { Name = "Motion fixture" } }
            });
        }

        private static void CheckSteering(World world)
        {
            Unit tank = world.Add(world.Find(0, Role.Tank), 0, new Vector2(25, 40));
            Unit wall = world.Add(new Spec { Id = "motion.wall", Role = Role.Wall, Building = true, Speed = 0, Radius = 5 }, 0, new Vector2(40, 40));
            Vector2 goal = new Vector2(68, 40);
            Send(world, tank, ActionKind.Move, goal);
            for (int i = 0; i < 270 && tank.First != null; i++)
            {
                world.Step(null);
                Check(Vector2.Distance(tank.Pos, wall.Pos) >= tank.Def.Radius + wall.Def.Radius - .03f,
                    "Steering keeps the tank clear of the wall");
            }
            Check(tank.First == null && Vector2.Distance(tank.Pos, goal) < 2, "Tank reaches its waypoint around the wall");
        }

        private static void CheckTransport(World world)
        {
            Unit transport = world.Add(world.Find(0, Role.Transport), 0, new Vector2(20, 80));
            Unit first = world.Add(world.Find(0, Role.Engineer), 0, new Vector2(36, 80));
            Unit second = world.Add(world.Find(0, Role.Engineer), 0, new Vector2(36, 87));
            Vector2 goal = new Vector2(92, 100);
            Send(world, first, ActionKind.Load, transport.Pos, transport.Id);
            for (int i = 0; i < 160 && first.Carrier == 0; i++)
                world.Step(null);
            Check(first.Carrier == transport.Id, "Passenger-initiated load meets an idle transport");

            Send(world, transport, ActionKind.Load, second.Pos, second.Id);
            Send(world, transport, ActionKind.Move, goal, append: true);
            Send(world, transport, ActionKind.Unload, goal, append: true);
            for (int i = 0; i < 350 && transport.First != null; i++)
                world.Step(null);
            Check(transport.First == null && transport.Cargo.Count == 0 && first.Carrier == 0 && second.Carrier == 0,
                "Queued load, move and unload return both engineers to the ground");
            Check(Vector2.Distance(first.Pos, goal) < 10 && Vector2.Distance(second.Pos, goal) < 10
                && Vector2.Distance(first.Pos, second.Pos) >= first.Def.Radius + second.Def.Radius,
                "Passengers are unloaded at nonoverlapping positions at the destination");
        }

        private static void CheckFerry(World world)
        {
            Vector2 pickup = new Vector2(24, 180);
            Vector2 drop = new Vector2(124, 180);
            Unit transport = world.Add(world.Find(0, Role.Transport), 0, pickup);
            Unit first = world.Add(world.Find(0, Role.Engineer), 0, pickup + new Vector2(4, 2));
            Send(world, transport, ActionKind.Ferry, drop);
            for (int i = 0; i < 320 && Vector2.Distance(first.Pos, drop) > 10; i++)
                world.Step(null);
            for (int i = 0; i < 90 && first.Carrier != 0; i++)
                world.Step(null);
            Check(first.Carrier == 0 && Vector2.Distance(first.Pos, drop) < 10, "Ferry drops its first passenger");

            Unit second = world.Add(world.Find(0, Role.Engineer), 0, pickup + new Vector2(2, -4));
            for (int i = 0; i < 400 && (second.Carrier != 0 || Vector2.Distance(second.Pos, drop) > 10); i++)
                world.Step(null);
            Check(second.Carrier == 0 && Vector2.Distance(second.Pos, drop) < 10 && transport.First.Kind == ActionKind.Ferry,
                "Ferry persists and moves a later reinforcement");
        }

        private static void CheckStaging(World world)
        {
            world.Add(world.Find(0, Role.Staging, 2), 0, new Vector2(186, 55));
            Unit fighter = world.Add(world.Find(0, Role.Fighter), 0, new Vector2(146, 50));
            fighter.Fuel = 0;
            fighter.HP = fighter.MaxHP * .4f;
            float peakFuel = 0;
            for (int i = 0; i < 250; i++)
            {
                world.Step(null);
                peakFuel = Mathf.Max(peakFuel, fighter.Fuel);
            }
            Check(peakFuel >= fighter.Def.Fuel * .95f && fighter.HP >= fighter.MaxHP * .99f,
                "A damaged, empty aircraft returns to staging and leaves serviced");
        }

        private static void Send(World world, Unit unit, ActionKind kind, Vector2 pos, int target = 0, bool append = false) =>
            world.Issue(new Command { Player = 0, Ids = new[] { unit.Id }, Kind = kind, Pos = pos, Target = target, Append = append });

        private static void Check(bool result, string detail)
        {
            if (!result)
                throw new InvalidOperationException("Motion: " + detail);
        }
    }
}
