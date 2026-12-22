using System;
using UnityEngine;

namespace Tide
{
    public static class CombatProof
    {
        public static void Run()
        {
            ProjectileTravelAndVeterancy();
            TerrainAndBallistics();
            ShieldOverspill();
            DiveAndTorpedoes();
            StrategicInterception();
        }

        private static void ProjectileTravelAndVeterancy()
        {
            using var w = Fixture();
            Unit shooter = w.Add(Platform("proof-bolt", new Gun
            {
                Kind = ShotKind.Bolt, Range = 80f, Damage = 75f, Speed = 40f, Reload = 999f, Traverse = 1500f
            }), 0, new Vector2(44f, 62f));
            Spec soft = Platform("proof-light");
            soft.HP = 63f;
            soft.Mass = 110f;
            Unit victim = w.Add(soft, 1, new Vector2(75f, 62f));

            w.Step(new[] { new Command { Kind = ActionKind.Attack, Ids = new[] { shooter.Id }, Target = victim.Id } });
            Check(w.Shots.Count == 1 && !victim.Dead && victim.HP == soft.HP, "bolt has a physical flight interval");
            Step(w, 10);
            Check(victim.Dead && shooter.Kills == 1 && shooter.Level == 1, "impact awards a kill and mass-based veterancy");

            Spec oneShot = Platform("proof-independent", new Gun
            {
                Kind = ShotKind.Bolt, Range = 80f, Damage = 75f, Speed = 40f, Reload = 999f, Traverse = 1500f
            });
            Unit expendable = w.Add(oneShot, 0, new Vector2(44f, 85f));
            Unit second = w.Add(soft, 1, new Vector2(75f, 85f));
            w.Step(new[] { new Command { Kind = ActionKind.Attack, Ids = new[] { expendable.Id }, Target = second.Id } });
            w.Remove(expendable);
            Step(w, 10);
            Check(second.Dead && w.Players[0].Kills == 2, "a fired projectile survives its source and credits its player");
        }

        private static void TerrainAndBallistics()
        {
            using var w = Fixture(ridge: true);
            Unit battery = w.Add(Platform("proof-ridge-guns",
                new Gun { Kind = ShotKind.Bolt, Range = 75f, Damage = 125f, Reload = 999f, Traverse = 1500f },
                new Gun { Kind = ShotKind.Shell, Range = 75f, Damage = 20f, Speed = 27f, Reload = 999f, Traverse = 1500f }),
                0, new Vector2(42f, 68f));
            Unit victim = w.Add(Platform("proof-ridge-fort"), 1, new Vector2(98f, 68f));
            w.Step(null);
            Check(w.Shots.Count == 1 && w.Shots[0].Gun.Kind == ShotKind.Shell && battery.Mounts[0].Cooldown == 0f,
                "terrain blocks direct fire while artillery fires above it");
            Step(w, 26);
            Check(Near(victim.HP, 80f), "ballistic artillery clears the ridge and hits the intended target");
        }

        private static void ShieldOverspill()
        {
            using var w = Fixture();
            Unit source = w.Add(Platform("proof-shield-striker", new Gun
            {
                Kind = ShotKind.Bolt, Range = 63f, Damage = 75f, Speed = 65f, Reload = 999f, Traverse = 1500f
            }), 0, new Vector2(45f, 60f));
            Unit victim = w.Add(Platform("proof-shielded"), 1, new Vector2(79f, 60f));
            Spec emitter = Platform("proof-shield");
            emitter.Role = Role.Shield;
            emitter.Shield = 50f;
            emitter.Bubble = 9f;
            Unit shield = w.Add(emitter, 1, new Vector2(78f, 65f));
            w.Step(new[] { new Command { Kind = ActionKind.Attack, Ids = new[] { source.Id }, Target = victim.Id } });
            Step(w, 8);
            Check(Near(shield.Shield, 0f) && Near(victim.HP, 75f) && Near(shield.HP, shield.MaxHP),
                $"a powered bubble absorbs 50 of 75 damage (charge {shield.Shield}, protected hull {victim.HP}, emitter hull {shield.HP})");
        }

        private static void StrategicInterception()
        {
            using var w = Fixture();
            Spec silo = Platform("proof-silo", new Gun
            {
                Kind = ShotKind.Nuke, Range = 150f, Speed = 29f, Damage = 550f, Reload = .5f, Splash = 9f
            });
            silo.Role = Role.Silo;
            silo.AmmoMax = 2;
            Unit launcher = w.Add(silo, 0, new Vector2(25f, 65f));
            launcher.Ammo = 2;
            Spec interception = Platform("proof-interceptor", new Gun
            {
                Kind = ShotKind.AntiNuke, Hits = Targets.None, Range = 50f, Speed = 140f,
                Damage = 1f, Reload = .4f, Traverse = 1500f
            });
            interception.Role = Role.AntiNuke;
            interception.AmmoMax = 1;
            Unit defender = w.Add(interception, 1, new Vector2(75f, 58f));
            defender.Ammo = 1;
            Unit target = w.Add(Platform("proof-strategic-target"), 1, new Vector2(98f, 65f));
            var launch = new Command { Kind = ActionKind.Missile, Ids = new[] { launcher.Id }, Pos = target.Pos };
            w.Step(new[] { launch });
            Check(launcher.Ammo == 1 && w.Shots.Count == 0, "a strategic order spends one round and starts the countdown");
            const int countdownTicks = 50, flightTicks = 100;
            Step(w, countdownTicks - 1);
            Check(w.Shots.Count == 0 && defender.Ammo == 1, "the warhead stays in the silo during the countdown");
            w.Step(null);
            Check(w.Shots.Exists(s => s.Source == launcher.Id && s.Gun.Kind == ShotKind.Nuke),
                "the warhead launches after five seconds");
            Step(w, flightTicks);
            Check(defender.Ammo == 0 && !target.Dead && Near(target.HP, target.MaxHP),
                $"a strategic interceptor consumes its round and protects the target (ammo {defender.Ammo}, hull {target.HP})");
            w.Step(new[] { launch });
            Step(w, countdownTicks + flightTicks);
            Check(launcher.Ammo == 0 && target.Dead,
                $"an unopposed strategic missile detonates at the designated coordinates (ammo {launcher.Ammo}, hull {target.HP})");
        }

        private static void DiveAndTorpedoes()
        {
            using var w = Fixture(height: -9f);
            Spec sub = Platform("proof-submarine", new Gun
            {
                Kind = ShotKind.Torpedo, Hits = Targets.Sea | Targets.Sub, Range = 48f,
                Damage = 44f, Speed = 32f, Reload = 999f, Turn = 110f, Traverse = 1500f
            });
            sub.Role = Role.Submarine;
            sub.Layer = Layer.Sub;
            sub.CanDive = true;
            Unit submarine = w.Add(sub, 0, new Vector2(42f, 72f));

            Spec frigate = Platform("proof-frigate", new Gun
            {
                Kind = ShotKind.Bolt, Hits = Targets.Surface, Damage = 99f, Range = 48f
            });
            frigate.Role = Role.Frigate;
            frigate.Layer = Layer.Naval;
            Unit ship = w.Add(frigate, 1, new Vector2(72f, 72f));
            Check(submarine.Layer == Layer.Sub, "a submarine spawns submerged");
            var toggle = new Command { Kind = ActionKind.Dive, Ids = new[] { submarine.Id } };
            w.Issue(toggle);
            Check(submarine.Layer == Layer.Naval, "a submarine can surface in navigable deep water");
            w.Issue(toggle);
            Check(submarine.Layer == Layer.Sub, "a submarine can dive again");
            Step(w, 14);
            Check(Near(ship.HP, 56f) && Near(submarine.HP, submarine.MaxHP),
                $"a submerged torpedo hits surface shipping without returning surface fire (ship hull {ship.HP}, submarine hull {submarine.HP})");
        }

        private static World Fixture(bool ridge = false, float height = 2f)
        {
            const int res = 11;
            var map = new CustomMap
            {
                Size = 140f, Resolution = res, Heights = new float[res * res],
                Starts = new[] { new Vector2(22f, 24f), new Vector2(118f, 116f) },
                Deposits = Array.Empty<Deposit>(), Rocks = Array.Empty<Vector2>(),
                Trees = Array.Empty<Vector2>(), Ruins = Array.Empty<Vector2>()
            };
            for (int i = 0; i < map.Heights.Length; i++)
                map.Heights[i] = ridge && i % res == 5 ? 9f : height;
            var w = new World(new Setup
            {
                Map = MapKind.Custom, Custom = JsonUtility.ToJson(map), Mode = Rule.Sandbox, Army = 0, Fog = false,
                Seats = new[] { new Seat { Name = "West" }, new Seat { Name = "East", Faction = 1, Team = 1, Spawn = 1 } }
            });
            for (int i = 0; i < w.Units.Count; i++) w.Remove(w.Units[i]);
            return w;
        }

        private static Spec Platform(string id, params Gun[] guns)
        {
            return new Spec
            {
                Id = id, Name = id, Role = Role.Tank, Layer = Layer.Land, Speed = 0f,
                Faction = 0, HP = 100f, Mass = 55f, Radius = 1.2f, Guns = guns
            };
        }

        private static void Step(World w, int count)
        {
            for (int i = 0; i < count; i++) w.Step(null);
        }

        private static bool Near(float a, float b) => Mathf.Abs(a - b) < .05f;

        private static void Check(bool result, string requirement)
        {
            if (!result) throw new InvalidOperationException("Combat proof failed: " + requirement);
        }
    }
}
